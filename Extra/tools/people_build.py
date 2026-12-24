"""Сборка людей Nordspur: тело, одежда со складками, упрощение, атлас, запекание, запись game/data/people.

  python tools/people_build.py            все
  python tools/people_build.py 0,6 -p     выбранные, плюс просмотр в work/people_view
"""
import sys, json, struct, zlib, time
sys.stdout.reconfigure(encoding='utf-8', line_buffering=True)
import numpy as np
from people_lib import *
from people_mesh import *
import people_cloth as cloth
from people_prev import img, unify, render, lin
from people_paint import *
from PIL import Image
from scipy.spatial import cKDTree
OUT = ROOT/'work/people_out'  # отсюда game/people_pack.gd собирает game/data/people
OUT.mkdir(parents=True, exist_ok=True)
VIEW = ROOT/'work/people_view'
VIEW.mkdir(parents=True, exist_ok=True)
TW, TH = 2048, 1024
KIND = dict(skin=0, cloth=1, hair=2, leather=3, plastic=4, eye=5, metal=6, knit=7, denim=8)


@lru_cache(8)
def source(path, name, normal=False):
    """Текстура одежды с растянутыми краями, чтобы фон не просвечивал в швах."""
    a = img(path)
    if a.shape[0] > 2048: a = np.asarray(Image.open(path).convert('RGBA' if a.shape[2] == 4 else 'RGB').resize((2048, 2048), Image.LANCZOS), np.float32)/255
    m = proxy(find(name))['mesh']; h, w = a.shape[:2]
    P = np.stack([m['vt'][:, 0] % 1.000001*w, (1-m['vt'][:, 1] % 1.000001)*h, np.zeros(len(m['vt'])), np.ones(len(m['vt']))], 1)
    ids, _, _ = raster(P, m['ft'], w, h, False)
    return fill(a, ndimage.binary_erosion(ids >= 0, iterations=1) if (ids >= 0).mean() < .97 else np.ones((h, w), bool))


class Person:
    def __init__(self, i, c):
        self.i, self.c = i, c; t0 = time.time()
        ma = dict(weight=.5, muscle=.5, height=.5, prop=.6, race=(1., 0., 0.)); ma.update(c['body'])
        v = shape(macro(**ma), c.get('face', {})); W = bone_weights(); b = base(); body = b['g'] == 0
        ub = np.unique(b['fv'][body]); s = c['height']/np.ptp(v[ub][:, 1])
        self.v = v; self.s = s; self.W = W
        h, t = joints(v); self.h = h; self.G = relaxed(h, t, c.get('spread', 11.)); self.P = fk(h, self.G)
        self.pose = lambda x, w: skin(x, w, h, self.G, self.P)*s
        self.bv = self.pose(v, W); self.J = self.P*s
        bn = normals(self.bv, b['fv'][body])
        x, f, (w,) = cloth.refine(self.bv, b['fv'][body], [W], .008)
        u = np.unique(f); self.cl = [(x[u], normals(x, f)[u])]
        self.parts = []; self.dele = set(); self.hats = None
        for g in c['wear']: g(self) if callable(g) else self.garment(**({'name': g} if isinstance(g, str) else g))
        self.skin(b, body)
        self.eyes()
        for g in c.get('hats', []):
            if callable(g): g(self)
            else:
                g = dict(g); g.pop('hat'); q = self.garment(**g); self.hats = Rays(q['v'], q['f'])
        for g in c.get('hair', []): self.garment(**({'name': g, 'hair': True, 'fold': None} if isinstance(g, str) else {'hair': True, 'fold': None, **g}))
        for g in c.get('extra', []): g(self)
        # подошвы на землю
        y0 = min(p['v'][:, 1].min() for p in self.parts if p['name'] != 'skin')
        off = np.array([0, y0, 0]); hx = self.J[BI['hips']]*[1, 0, 1]
        for p in self.parts: p['v'] = p['v']-off-hx
        self.J = self.J-off-hx
        print(i, c['id'], 'части', [(p['name'], len(p['f'])) for p in self.parts], round(time.time()-t0, 1), 'с')

    # складки: ось и избыток длины
    def axes(self, w):
        d = np.tile([0., 1, 0], (NB, 1))
        for S in 'LR':
            for a, c in (('arm', 'fore'), ('fore', 'hand'), ('leg', 'shin'), ('shin', 'foot')):
                q = self.J[BI[c+S]]-self.J[BI[a+S]]; d[BI[a+S]] = -q/np.linalg.norm(q)
            d[BI['twist'+S]] = d[BI['fore'+S]]; d[BI['hand'+S]] = d[BI['fore'+S]]
        return w@d

    def slack(self, x, base, amp, k):
        s = np.full(len(x), base)
        for S in 'LR':
            for n, r, a in (('fore', .11, 1.), ('shin', .14, .8), ('foot', .17, 1.3), ('hand', .08, .8), ('leg', .15, .7), ('arm', .10, .6)):
                s += amp*k.get(n, 1.)*a*np.exp(-((x-self.J[BI[n+S]])**2).sum(1)/(r*r)*1.6)
        y = self.J[BI['spine2']][1]
        return s+amp*k.get('waist', .35)*np.exp(-((x[:, 1]-y)/.07)**2)

    def garment(self, name, paint=None, fold=(.012, .11), kf={}, kb=.3, edge=.011, tris=1200, kind='cloth', rough=.85, dens=1., slot=0, hair=False, pin='top',
                inflate=0., edit=None, post=None, gap=.006, over=0., soft=None, outer=False, layers=False, cull=True, tint=None, tag=None, nk=1., solid=True, cut=None, tex=None, lod=1., along=1., around=.35, hold=.03, pd=.08, bw=6., mirror=False):
        px = proxy(find(name)); w = fit_weights(px, self.W)
        self.dele |= set(px['delete'])
        m = px['mesh']; x = fit(px, self.v)
        if edit: x, w = edit(self, x, w)
        p = unify(m, self.pose(x, w)); w = w[p['src']]
        v, f, uv = p['v'], p['f'], p['uv']
        if post: v = post(self, v, w)
        frag = 0 if hair else fragmented(v, f)
        if not hair:
            i, inv = drop_doubles(v)
            if inflate: v = v+normals(v[i], inv[f])[inv]*inflate
            v, f, (uv, w) = cloth.refine(v, f, [uv, w], edge)
            w = w/w.sum(1, keepdims=True)
            if kind != 'leather':
                # штанина и рукав не тянутся за носком и пальцами
                for S in 'LR':
                    for a_, b_, k_ in ((['foot'+S, 'toe'+S], 'shin'+S, .9), (['hand'+S]+[f'f{x}{y}{S}' for x in range(1, 6) for y in (1, 2, 3)], 'twist'+S, .85)):
                        a_ = [BI[x] for x in a_]; w[:, BI[b_]] += w[:, a_].sum(1)*k_; w[:, a_] *= 1-k_
            if soft:
                # юбка и полы пальто: голень не тянет подол, левая и правая сторона сходятся плавно
                L_ = [BI[x+S] for S in 'LR' for x in ('leg', 'shin', 'foot', 'toe')]; T_ = w[:, L_].sum(1); kn = np.clip(w[:, [BI['shinL'], BI['shinR'], BI['footL'], BI['footR']]].sum(1)/np.maximum(T_, 1e-6), 0, 1); w[:, L_] = 0
                q_ = np.clip((v[:, 0]-self.J[BI['hips']][0]+soft[2])/(2*soft[2]), 0, 1); q_ = q_*q_*(3-2*q_); lg = T_*(1-soft[0]); sh = lg*kn*soft[1]; lg = lg-sh; w[:, BI['hips']] += T_*soft[0]
                w[:, BI['legL']] += lg*q_; w[:, BI['legR']] += lg*(1-q_); w[:, BI['shinL']] += sh*q_; w[:, BI['shinR']] += sh*(1-q_)
            if cut is not None:
                k = cut(self, v, w); f = f[k[f].all(1)]; q = np.unique(f); mp = np.full(len(v), -1); mp[q] = np.arange(len(q)); v, uv, w, f = v[q], uv[q], w[q], mp[f]
                i, inv = drop_doubles(v); v = cloth.trim_edge(v[i], inv[f])[inv]
        i, inv = drop_doubles(v); g = inv[f]; ok = (g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2]); f = f[ok]; g = g[ok]
        V = v[i]
        if not hair:
            k3 = np.sort(g, 1); _, i3, n3 = np.unique(k3, axis=0, return_inverse=True, return_counts=True); i3 = i3.reshape(-1)
            if (n3 > 1).any():
                c = V[g].mean(1); _, j3 = cKDTree(self.cl[0][0]).query(c); o3 = (np.cross(V[g[:, 1]]-V[g[:, 0]], V[g[:, 2]]-V[g[:, 0]])*(c-self.cl[0][0][j3])).sum(1)
                r3 = np.lexsort((-o3, i3)); keep = np.zeros(len(g), bool); keep[r3[np.r_[True, i3[r3][1:] != i3[r3][:-1]]]] = True; f = f[keep]; g = g[keep]
                q = np.unique(f); mp = np.full(len(v), -1); mp[q] = np.arange(len(q)); v, uv, w, f = v[q], uv[q], w[q], mp[f]; i, inv = drop_doubles(v); g = inv[f]; V = v[i]
        under = np.zeros(len(V), bool)
        if not hair:
            nv = normals(V, g)
            if outer:
                # изнанка вязаного ворота и подгиба не нужна
                j = cKDTree(self.cl[0][0]).query(V[g].mean(1))[1]; fn = np.cross(V[g[:, 1]]-V[g[:, 0]], V[g[:, 2]]-V[g[:, 0]]); fn /= np.linalg.norm(fn, axis=1, keepdims=True)+1e-12
                mc = V[g].mean(1); dt_ = (fn*self.cl[0][1][j]).sum(1); keep = dt_ > -.5 if outer == 'all' else (dt_ > -.25) | (np.abs(mc[:, 0]) > .095) | (mc[:, 1] < self.J[BI['armL']][1]-.05); f = f[keep]; g = g[keep]
                q = np.unique(f); mp = np.full(len(v), -1); mp[q] = np.arange(len(q)); v, uv, w, f = v[q], uv[q], w[q], mp[f]; i, inv = drop_doubles(v); g = inv[f]; V = v[i]; under = np.zeros(len(V), bool); nv = normals(V, g)
            # что лежит под другой деталью той же вещи, видно только до посадки складок
            if layers: c_ = cloth.comps(g, len(V)); h_ = Rays(V, g).hit(V+nv*.0006, nv, .045)[0]; under = (h_ >= 0) & (c_[g[np.maximum(h_, 0), 0]] != c_)
        if over and not hair:
            T = cKDTree(np.concatenate([a for a, _ in self.cl])); N_ = np.concatenate([a for _, a in self.cl])
            for _ in range(4):
                j = T.query(V)[1]; d = ((V-T.data[j])*N_[j]).sum(1); m = d < over; V[m] += N_[j[m]]*(over-d[m])[:, None]
            V = cloth.smooth(V, g, 2)
        if fold:
            o = np.concatenate([a for a, _ in self.cl]); n = np.concatenate([a for _, a in self.cl]); mg = np.r_[np.full(len(self.cl[0][0]), .005), np.full(len(o)-len(self.cl[0][0]), gap)]
            top = V[:, 1].max(); pn = V[:, 1] > top-pd if pin == 'top' else np.zeros(len(V), bool)
            sl, ax = self.slack(V, fold[0], fold[1], kf), self.axes(w[i]); kw = dict(mingap=mg, pin=pn, kb=kb, seed=self.i*7+len(self.parts), along=along, around=around, hold=hold)
            X = memo('drape', [V, g, o, sl, ax, pn, kb, kw['seed'], along, around, hold, gap, 'v4'], lambda: cloth.drape(V, g, o, n, sl, ax, **kw))
        else:
            X = V
        if under.any(): X = X-normals(X, g)*(under*.0045)[:, None]
        nn = normals(X, g)
        if solid and not hair: self.cl.append((X, nn))
        tx = dict(px['tex']); tx.update(tex or {})
        p = dict(name=tag or name, src=name, v=X[inv], n=nn[inv], uv=uv, f=f, W=w, tex=tx, paint=paint, kind=kind, rough=rough, dens=dens, slot=slot, hair=hair, tris=tris,
                 nk=nk, tint=tint, lod=lod, bw=bw, frag=frag, under=under[inv] if layers else (None if cull else np.zeros(len(inv), bool)))
        if hair and self.hats is not None: self.under_hat(p)
        self.parts.append(p)
        return p

    def under_hat(self, p):
        c = self.J[BI['head']]*.4+self.eye*.6+np.array([0, .03, -.055])
        q = p['v'][p['f']].mean(1); d = q-c; l = np.linalg.norm(d, axis=1, keepdims=True)
        h = self.hats.hit(np.tile(c, (len(q), 1)), d/l)
        p['f'] = p['f'][(h[0] < 0) | (h[3] > l[:, 0]+.002)]

    def mesh(self, name, v, f, n=None, uv=None, bone='head', paint=None, kind='plastic', rough=.4, dens=1., tris=400, col=(.5, .5, .5), smooth=40, slot=0, W=None, raw=None, edge=None):
        """Своя сетка, жёстко на одной кости."""
        v = np.asarray(v, float); f = np.asarray(f, np.int32)
        if uv is None: uv = np.stack([np.arctan2(v[:, 0]-v[:, 0].mean(), v[:, 2]-v[:, 2].mean())/6.283+.5, (v[:, 1]-v[:, 1].min())*2], 1)
        if n is None:
            i, inv = drop_doubles(v); n = normals(v[i], inv[f])[inv]
        if W is None: W = np.zeros((len(v), NB)); W[:, BI[bone]] = 1
        c = np.array(col, np.float32)
        self.parts.append(dict(name=name, src=None, v=v, n=n, uv=uv, f=f, W=W, tex={'diffuse': np.tile(c, (4, 4, 1))}, paint=paint, kind=kind, rough=rough, dens=dens,
                               slot=slot, hair=False, tris=tris, nk=0, tint=None, lod=1., bw=6.))

    @property
    def eye(self): return (self.J[BI['eyeL']]+self.J[BI['eyeR']])/2

    def skin(self, b, body):
        d = np.zeros(len(self.v), bool); d[list(self.dele)] = True
        f = body & ~d[b['fv']].any(1)
        # что закрыто одеждой со всех сторон, не нужно
        sc = [(p['v'], p['f']) for p in self.parts]
        o = np.cumsum([0]+[len(a) for a, _ in sc]); R = Rays(np.concatenate([a for a, _ in sc]), np.concatenate([q+o[i] for i, (_, q) in enumerate(sc)]))
        i, inv = drop_doubles(self.bv); nn = normals(self.bv, b['fv'][body])
        ao = memo('ao', [self.bv, sum(len(q) for _, q in sc)], lambda: occlusion(self.bv, nn, R, 40, .5))
        ub = np.unique(b['fv'][body]); hit = np.zeros(len(self.bv), bool); hit[ub] = R.hit(self.bv[ub]-nn[ub]*.012, nn[ub], .045)[0] >= 0
        ok = (ao > .03) & ~hit
        e = b['fv'][f]
        for _ in range(3):
            t = ok[e].any(1); ok[np.unique(e[t])] = True
        f &= ok[b['fv']].all(1)
        # полость рта, ноздри и глазницы изнутри не видны
        R = Rays(self.bv, b['fv'][body]); a2 = memo('ao', [self.bv, 'self'], lambda: occlusion(self.bv, nn, R, 40, .3)); ok = a2 > .06
        self.inner = a2 < .05
        for _ in range(2):
            t = ok[b['fv']].any(1) & body; ok[np.unique(b['fv'][t])] = True
        d_ = np.minimum(np.linalg.norm(self.bv-self.J[BI['eyeL']], axis=1), np.linalg.norm(self.bv-self.J[BI['eyeR']], axis=1)); ok &= ~((d_ < .034) & (a2 < .10) & (self.bv[:, 2] < self.J[BI['eyeL']][2]+.010))
        f &= ok[b['fv']].all(1)
        fi = np.nonzero(f)[0]; cq = cloth.comps(b['fv'][fi], len(self.bv)); hh = self.W[:, [BI['head'], BI['handL'], BI['handR']]].max(1) > .6
        cnt = np.bincount(cq[b['fv'][fi, 0]], minlength=cq.max()+1); has = np.zeros(cq.max()+1, bool); has[np.unique(cq[hh])] = True; f[fi[~((cnt > 130) | has)[cq[b['fv'][fi, 0]]]]] = False
        sink = np.where(hit | (ao <= .03), 1., 0.)*(~hh); bv0 = self.bv; self.bv = self.bv-nn*(sink*.009)[:, None]
        p = unify(dict(fv=b['fv'][f], ft=b['ft'][f], vt=b['vt']), self.bv); self.bv = bv0
        n = nn[p['src']]; w = self.W[p['src']]
        v, f, (uv, w) = cloth.refine(p['v'], p['f'], [p['uv'], w], .0085)
        i, inv = drop_doubles(v); n = normals(v[i], inv[f])[inv]
        hand = w[:, [BI[k+S] for S in 'LR' for k in ['hand']+[f'f{i}{j}' for i in range(1, 6) for j in (1, 2, 3)]]].sum(1) > .5
        tu, tv = uv[:, 0], 1-uv[:, 1]; dk = (tu > .74) & (tv > .855) | (tu < .16) & (tv > .355) & (tv < .47)
        dens = np.where(self.is_head(w), np.where(dk, .30, 2.35), np.where(hand, 1.45, .8))
        self.parts.append(dict(name='skin', src=None, v=v, n=n, uv=uv, f=f, W=w/w.sum(1, keepdims=True), tex={'diffuse': next((SYS/'skins'/self.c['skin']).glob('*diffuse*.png'))},
                               paint=self.c.get('paintskin', paint_skin), kind='skin', rough=.5, dens=dens, slot=0, hair=False, tris=self.c.get('skintris', 3000), nk=1, tint=None, lod=1., bw=3.))
        # брови накладываются на кожу при запекании
        px = proxy(find(self.c.get('brow', 'eyebrow001'))); q = unify(px['mesh'], self.pose(fit(px, self.v), fit_weights(px, self.W))); self.brow = (q, img(px['tex']['diffuse']))

    def hairline(self, x, nl=None):
        if not hasattr(self, 'hpts'):
            q = []
            for p in self.parts:
                if not p['hair']: continue
                rng = np.random.default_rng(1); f = p['f']; k = rng.integers(0, len(f), 60000); a = rng.random((60000, 2)); a[a.sum(1) > 1] = 1-a[a.sum(1) > 1]
                w = np.stack([1-a.sum(1), a[:, 0], a[:, 1]], 1)[:, :, None]; t = source(p['tex']['diffuse'], p['src']); m = sample(t, (p['uv'][f[k]]*w).sum(1)); q.append((p['v'][f[k]]*w).sum(1)[m[:, 3] > .5 if m.shape[1] == 4 else slice(None)])
            self.hpts = cKDTree(np.concatenate(q)) if q else None
        if self.hpts is None: return np.zeros(len(x))
        k = np.zeros(len(x))
        if nl is not None:
            if not hasattr(self, 'hray'):
                q = [p for p in self.parts if p['hair']]; o = np.cumsum([0]+[len(p['v']) for p in q]); self.hray = Rays(np.concatenate([p['v'] for p in q]), np.concatenate([p['f']+o[i] for i, p in enumerate(q)]))
            h = self.hray.hit(x-nl*.004, nl, .07); k = np.zeros(len(x)); q = [p for p in self.parts if p['hair']]; b0 = np.cumsum([0]+[len(p['f']) for p in q])
            for i, p in enumerate(q):
                m = np.nonzero((h[0] >= b0[i]) & (h[0] < b0[i+1]))[0]
                if not len(m): continue
                f_ = p['f'][h[0][m]-b0[i]]; w_ = np.stack([1-h[1][m]-h[2][m], h[1][m], h[2][m]], 1)[:, :, None]; t_ = sample(source(p['tex']['diffuse'], p['src']), (p['uv'][f_]*w_).sum(1)); k[m] = (t_[:, 3] > .5)*.85 if t_.shape[1] == 4 else .85
        return np.maximum(k, ss(.0125, .003, self.hpts.query(x, distance_upper_bound=.03, workers=4)[0]))

    def is_head(self, w): return w[:, [BI[k] for k in ('head', 'jaw', 'eyeL', 'eyeR', 'lidL', 'lidR')]].sum(1) > .4

    def eyes(self):
        px = proxy(find('high-poly')); p = unify(px['mesh'], self.pose(fit(px, self.v), fit_weights(px, self.W)))
        w = fit_weights(px, self.W)[p['src']]
        w = np.zeros((len(p['v']), NB)); L = p['v'][:, 0] > 0; w[L, BI['eyeL']] = 1; w[~L, BI['eyeR']] = 1
        # задняя половина глаза не видна
        c = np.where(L[:, None], self.J[BI['eyeL']], self.J[BI['eyeR']]); d_ = p['v']-c; f = p['f'][(d_[:, 2] > np.linalg.norm(d_, axis=1)*.42)[p['f']].all(1)]
        # прозрачная роговица отбрасывается, блик даёт гладкость
        t = img(SYS/'eyes/materials/brown_eye.png'); f = f[sample(t, p['uv'][f].mean(1))[:, 3] > .5]
        self.parts.append(dict(name='eyes', src=None, v=p['v'], n=p['n'], uv=p['uv'], f=f, W=w, tex={'diffuse': SYS/f"eyes/materials/{self.c.get('eye', 'brown')}_eye.png"},
                               paint=paint_eye, kind='eye', rough=.12, dens=3.2, slot=0, hair=False, tris=260, nk=0, tint=None, lod=.6, bw=2.))

    # ------------------------------------------------------------ запекание
    def bake(self):
        t0 = time.time(); parts = self.parts
        sc = [(p['v'], p['f']) for p in parts if not p['hair']]
        o = np.cumsum([0]+[len(a) for a, _ in sc]); every = Rays(np.concatenate([a for a, _ in sc]), np.concatenate([q+o[i] for i, (_, q) in enumerate(sc)]))
        low = []; srcs = []; total = self.c.get('tris', 8650); want = sum(p['tris'] for p in parts); k = min(1., total/want)
        # общая сцена одежды с номерами связных деталей
        ot = [p for p in parts if p['src'] and not p['hair']]+[p for p in parts if not p['src'] and p['name'] not in ('skin', 'eyes')]; LB = {}; GL = []; nx = 0; sc2 = []
        for p in ot:
            i, inv = drop_doubles(p['v']); c = cloth.comps(inv[p['f']], len(i)); LB[id(p)] = np.arange(c.max()+1)+nx; GL.append(c[inv][p['f'][:, 0]]+nx); nx += c.max()+1; sc2.append((p['v'], p['f']))
        GL = np.concatenate(GL); oo = np.cumsum([0]+[len(x) for x, _ in sc2]); RO = Rays(np.concatenate([x for x, _ in sc2]), np.concatenate([y+oo[j] for j, (_, y) in enumerate(sc2)]))
        for p in parts:
            p['ao'] = memo('ao', [p['v'], p['n'], sum(len(q) for _, q in sc)], lambda: occlusion(p['v'], p['n'], every, 48, .5))
            if p['name'] == 'elvs_male_coveralls_1':
                m = (np.abs(p['v'][:, 0]) < .022) & (p['v'][:, 2] > self.J[BI['spine1']][2]); p['ao'] = np.where(m, np.maximum(p['ao'], .72), p['ao'])
            if p['name'] == 'skin':
                q = p['v']-self.eye; m = np.exp(-(q[:, 0]/.034)**2-((q[:, 1]+.070)/.016)**2)*(q[:, 2] > -.03); p['ao'] = np.maximum(p['ao'], .62*m)
            f = p['f']
            # детали мельче 2.4 см остаются только на картинке
            if p['hair'] and self.hats is not None: f = f[(p['ao'] > .035)[f].any(1)]
            if p['src'] and not p['hair']:
                i, inv = drop_doubles(p['v']); c = cloth.comps(inv[f], len(i))[inv]
                lo = np.full((c.max()+1, 3), 1e9); hi = -lo; np.minimum.at(lo, c, p['v']); np.maximum.at(hi, c, p['v'])
                f = f[(np.sort(hi-lo, 1)[:, 1:].max(1) > .024)[c[f[:, 0]]]]
                # и то, что закрыто другой деталью снаружи: рубашка под курткой
                # чужая вещь закрывает и при лёгком прокалывании, деталь той же вещи только сверху
                own = LB[id(p)]; h_ = RO.hit(p['v']-p['n']*.006, p['n'], .045)[0]; g_ = GL[np.maximum(h_, 0)]; ok = (h_ < 0) | (g_ >= own.min()) & (g_ <= own.max())
                if p['under'] is not None: ok &= ~p['under']
                else: h_ = RO.hit(p['v']+p['n']*.0012, p['n'], .040)[0]; g_ = GL[np.maximum(h_, 0)]; ok &= (h_ < 0) | (g_ == own[c]) | (g_ < own.min()) | (g_ > own.max())
                # карман, клапан, лямка: целиком есть или целиком нет
                us = np.unique(f); num = np.bincount(c[us], minlength=len(own)); vis = np.bincount(c[us], weights=ok[us], minlength=len(own))/np.maximum(num, 1); sm = num < num.max()*.16
                ok[us] = np.where(sm[c[us]], vis[c[us]] > .4, ok[us]); keep_ = sm[c]
                for _ in range(3):
                    t = ok[f].any(1); ok[np.unique(f[t])] = True
                f = f[ok[f].all(1)]
            if p['name'] == 'skin':
                q = p['v']-self.eye; m = np.exp(-(q[:, 0]/.034)**2-((q[:, 1]+.070)/.016)**2)*(q[:, 2] > -.03); p['ao'] = np.maximum(p['ao'], .62*m)
            f = p['f']
            # детали мельче 2.4 см остаются только на картинке
            if p['hair'] and self.hats is not None: f = f[(p['ao'] > .035)[f].any(1)]
            if p['src'] and not p['hair']:
                i, inv = drop_doubles(p['v']); c = cloth.comps(inv[f], len(i))[inv]
                lo = np.full((c.max()+1, 3), 1e9); hi = -lo; np.minimum.at(lo, c, p['v']); np.maximum.at(hi, c, p['v'])
                f = f[(np.sort(hi-lo, 1)[:, 1:].max(1) > .024)[c[f[:, 0]]]]
                # и то, чего не видно: изнанка, рубашка под курткой
                a = p['ao']; ok = a > .02
                ot = [(q['v'], q['f']) for q in parts if q is not p and not q['hair'] and q['name'] not in ('skin', 'eyes')]
                if ot:
                    oo = np.cumsum([0]+[len(x) for x, _ in ot]); RO = Rays(np.concatenate([x for x, _ in ot]), np.concatenate([y+oo[j] for j, (_, y) in enumerate(ot)]))
                    ok &= RO.hit(p['v']-p['n']*.006, p['n'], .045)[0] < 0
                for _ in range(3):
                    t = ok[f].any(1); ok[np.unique(f[t])] = True
                f = f[ok[f].all(1)]
            vw = np.ones(len(p['v']))
            if p['name'] == 'skin':
                e = self.eye; q = p['v']-e; hd = self.is_head(p['W'])
                front = np.exp(-((q[:, 0]/.055)**2+((q[:, 1]+.028)/.075)**2))*(q[:, 2] > -.06)
                vw = np.where(hd, 1.6+9*front, 1.3)
            goal = max(8, int(p['tris']*k)); q = p
            if p['src'] and not p['hair']: vw = np.where(keep_, 2.6, 1.)
            if p.get('frag', 0) > .3:
                # развёртка исходника раздроблена: форма упрощается без швов и получает новую
                i, inv = drop_doubles(p['v']); g = simplify(p['v'][i], inv[f], goal, vw=vw[i], bw=p['bw'], m=np.arange(len(i)))
                lab, co = charts(p['v'][i], g); key = g.astype(np.int64)*(lab.max()+1)+lab[:, None]; uq, fi, iv = np.unique(key, return_index=True, return_inverse=True)
                sv = i[uq//(lab.max()+1)]; q = dict(v=p['v'][sv], n=p['n'][sv], uv=co.reshape(-1, 2)[fi], W=p['W'][sv], ao=p['ao'][sv], hi=sv); vw = vw[sv]; LO = [iv.reshape(-1, 3).astype(np.int32)]
                print('  своя развёртка', p['name'], 'кусков', lab.max()+1)
            else: LO = [simplify(p['v'], f, goal, vw=vw, bw=p['bw'])]
            i, inv = drop_doubles(q['v'])
            for r, sz in ((.46, .034), (.22, .06), (.10, .09)):
                g = LO[-1]
                if p['name'] != 'eyes' and len(g):
                    c = cloth.comps(inv[g], len(i))[inv]; u = np.unique(g); lo = np.full((c.max()+1, 3), 1e9); hi = -lo; np.minimum.at(lo, c[u], q['v'][u]); np.maximum.at(hi, c[u], q['v'][u]); big = np.linalg.norm(hi-lo, axis=1) > sz
                    if big[c[u]].any(): g = g[big[c[g[:, 0]]]]
                LO.append(simplify(q['v'], g, max(8, int(p['tris']*k*r*(p['lod'] if r < .3 else 1))), vw=vw, bw=p['bw']*.6))
            low.append(LO); srcs.append(q)
        print('  упрощение', [(p['name'], [len(x) for x in l]) for p, l in zip(parts, low)], round(time.time()-t0, 1))
        # вершины уровня 0 и атлас
        lp = []
        for p, l, q in zip(parts, low, srcs):
            u, inv = np.unique(l[0], return_inverse=True); mp = np.full(len(q['v']), -1); mp[u] = np.arange(len(u))
            lp.append(dict(v=q['v'][u], n=q['n'][u], uv=q['uv'][u], W=q['W'][u], ao=q['ao'][u], f=mp[l[0]], lods=[mp[x] for x in l[1:]], src=q['hi'][u] if 'hi' in q else u, own='hi' in q,
                           dens=(p['dens'][u] if not np.isscalar(p['dens']) else p['dens']), norot=p['hair']))
        lay, ppm = layout(lp, TW, TH, 4)
        SS = 1 if '-fast' in sys.argv else 2; W_, H_ = TW*SS, TH*SS
        A = np.zeros((H_, W_, 4), np.float32); N = np.zeros((H_, W_, 3), np.float32); Rg = np.zeros((H_, W_, 2), np.float32); M = np.zeros((H_, W_), bool)
        res = dict(v=[], n=[], t=[], uv=[], ao=[], kind=[], slot=[], W=[], f=[[], [], [], []], h=[[], [], [], []]); off = 0
        for p, q, (vi, f, px) in zip(parts, lp, lay):
            v, n = q['v'][vi], q['n'][vi]
            T = tangents(v, n, px, f)
            P = np.stack([px[:, 0]*SS, px[:, 1]*SS, np.zeros(len(px)), np.ones(len(px))], 1)
            ids, B, _ = raster(P, f, W_, H_, False)
            ys, xs = np.nonzero(ids >= 0); CH = 500000
            if not p['hair']:
                i, inv = drop_doubles(p['v']); cm = cloth.comps(inv[p['f']], len(i))
                lo = np.full((cm.max()+1, 3), 1e9); hi = -lo; np.minimum.at(lo, cm, p['v'][i]); np.maximum.at(hi, cm, p['v'][i]); big = np.sort(hi-lo, 1)[:, 1:].max(1) > .024
                if big.any() and not big.all():
                    bi = np.nonzero(big[cm])[0]; _, j = cKDTree(p['v'][i][bi]).query(p['v'][i]); cm = np.where(big[cm], cm, cm[bi[j]])
                cm = cm[inv]; hc = cm[p['f'][:, 0]]; lab = np.unique(hc); RR = {k: (Rays(p['v'], p['f'][hc == k]), np.nonzero(hc == k)[0]) for k in lab}
                lc = cm[q['src'][vi]][f[:, 0]]
            if p['name'] == 'skin': RB = Rays(self.brow[0]['v']-self.shift, self.brow[0]['f'])
            for c0 in range(0, len(ys), CH):
                y, x = ys[c0:c0+CH], xs[c0:c0+CH]; tr = f[ids[y, x]]; l1, l2 = B[y, x].astype(float).T; w3 = np.stack([1-l1-l2, l1, l2], 1)[:, :, None]
                pt = (v[tr]*w3).sum(1); nl = (n[tr]*w3).sum(1); nl /= np.linalg.norm(nl, axis=1, keepdims=True)+1e-9
                tl = (T[tr]*w3).sum(1); suv = (q['uv'][vi][tr]*w3).sum(1)
                aol = (q['ao'][vi][tr]*w3[:, :, 0]).sum(1)
                nh = nl.copy(); aoh = aol; hid = np.full(len(pt), -1)
                if not p['hair']:
                    cage = .012 if p['name'] not in ('skin', 'eyes') else .0035
                    h = [np.full(len(pt), -1), np.zeros(len(pt)), np.zeros(len(pt))]; tc = lc[ids[y, x]]
                    for k in np.unique(tc):
                        r_, id_ = RR[k]; m_ = np.nonzero(tc == k)[0]; hh = r_.hit(pt[m_]+nl[m_]*cage, -nl[m_], cage*2.4); h[0][m_] = np.where(hh[0] >= 0, id_[np.maximum(hh[0], 0)], -1); h[1][m_] = hh[1]; h[2][m_] = hh[2]
                    hid = h[0].astype(int); good = np.zeros(len(pt), bool); hn = nl.copy(); hw = np.zeros((len(pt), 3, 1)); g = np.zeros((len(pt), 3), int)
                    def take(m_, hh, id_):
                        t_ = np.where(hh[0] >= 0, id_[np.maximum(hh[0], 0)], -1); g_ = p['f'][np.maximum(t_, 0)]; w_ = np.stack([1-hh[1]-hh[2], hh[1], hh[2]], 1)[:, :, None]
                        n_ = (p['n'][g_]*w_).sum(1); n_ /= np.linalg.norm(n_, axis=1, keepdims=True)+1e-9; o_ = (t_ >= 0) & ((n_*nl[m_]).sum(1) > .15); q_ = m_[o_]
                        hid[q_] = t_[o_]; hn[q_] = n_[o_]; hw[q_] = w_[o_]; g[q_] = g_[o_]; good[q_] = True
                    take(np.arange(len(pt)), h, np.arange(len(p['f'])))
                    for up_, far_ in ((.35, .7), (-1., 2.2), (2.2, 4.)):
                        for k in np.unique(tc):
                            m_ = np.nonzero((tc == k) & ~good)[0]
                            if len(m_): sd = 1. if up_ < 0 else -1.; take(m_, RR[k][0].hit(pt[m_]+nl[m_]*cage*up_, nl[m_]*sd, cage*far_), RR[k][1])
                    nh[good] = hn[good]; suv[good] = (p['uv'][g]*hw).sum(1)[good]
                    if (~good).any() and p['src']:
                        # ближайшая точка исходника вместо промаха
                        if not hasattr(self, '_t') or self._t[0] is not p: self._t = (p, cKDTree(p['v']))
                        b_ = np.nonzero(~good)[0]; suv[b_] = p['uv'][self._t[1].query(pt[b_])[1]]
                    aoh = aol.copy(); aoh[good] = (p['ao'][g]*hw[:, :, 0]).sum(1)[good]; hid[~good] = -1
                    pt[good] = (p['v'][g]*hw).sum(1)[good]
                d = p['tex'].get('diffuse')
                tex = d if isinstance(d, np.ndarray) else (source(d, p['src']) if p['src'] else img(d))
                rgb = sample(tex, suv); a = rgb[:, 3].copy() if rgb.shape[1] == 4 and p['hair'] else np.ones(len(rgb)); rgb = rgb[:, :3].copy()
                src = rgb.copy()
                if p['tint'] is not None: rgb = tint(rgb, *p['tint'])
                nm = p['tex'].get('normalmap')
                if nm is not None and p['nk'] and (hid >= 0).any():
                    k3 = sample(source(nm, p['src']), suv)[:, :3]*2-1
                    g = p['f'][np.maximum(hid, 0)]; V, UV = p['v'], p['uv']
                    e1, e2 = V[g[:, 1]]-V[g[:, 0]], V[g[:, 2]]-V[g[:, 0]]; d1, d2 = UV[g[:, 1]]-UV[g[:, 0]], UV[g[:, 2]]-UV[g[:, 0]]
                    Tt = e1*d2[:, 1:2]-e2*d1[:, 1:2]; Bt = e2*d1[:, :1]-e1*d2[:, :1]; sg = np.sign(d1[:, :1]*d2[:, 1:2]-d1[:, 1:2]*d2[:, :1]); Tt *= sg; Bt *= sg
                    for z in (Tt, Bt): z -= nh*(z*nh).sum(1, keepdims=True); z /= np.linalg.norm(z, axis=1, keepdims=True)+1e-12
                    r = Tt*k3[:, :1]*p['nk']+Bt*k3[:, 1:2]*p['nk']+nh*np.maximum(k3[:, 2:3], .1); r /= np.linalg.norm(r, axis=1, keepdims=True)
                    nh = np.where((hid >= 0)[:, None], r, nh)
                ctx = Ctx(rgb=rgb, src=src, a=a, uv=suv, p=pt, n=nh, J=self.J, eye=self.eye, rough=np.full(len(rgb), p['rough']), refl=np.zeros(len(rgb)), ao=aoh, al=aol, person=self, wt=lambda names: (q['W'][vi][:, [BI[k] for k in names]].sum(1)[tr]*w3[:, :, 0]).sum(1), nl=nl)
                if p['name'] == 'skin':
                    bq, bt = self.brow; h = RB.hit(pt+nl*.006, -nl, .012); hh = h[0] >= 0
                    g = bq['f'][np.maximum(h[0], 0)]; hw = np.stack([1-h[1]-h[2], h[1], h[2]], 1)[:, :, None]
                    ctx.brow = np.zeros((len(pt), 4)); ctx.brow[hh] = sample(bt, (bq['uv'][g]*hw).sum(1))[hh]
                    ctx.hairk = self.hairline(pt, nl)
                if p['paint']: p['paint'](ctx)
                # впадины чуть темнее: мелкое затенение от складок остаётся в цвете
                rgb = np.clip(ctx.rgb, 0, 1)*(np.clip(ctx.ao/np.maximum(aol, .05), .55, 1.15)**.6)[:, None]
                B3 = np.cross(nl, tl); nh = ctx.n
                z = (nh*nl).sum(1); q3 = np.stack([(nh*tl).sum(1), (nh*B3).sum(1), np.maximum(z, .05)], 1); q3 /= np.linalg.norm(q3, axis=1, keepdims=True)
                A[y, x] = np.concatenate([rgb, ctx.a[:, None]], 1); N[y, x] = q3; Rg[y, x] = np.stack([ctx.rough, ctx.refl], 1); M[y, x] = True
            uv = px/np.array([TW, TH])
            res['v'].append(v); res['n'].append(n); res['t'].append(T); res['uv'].append(uv); res['ao'].append(q['ao'][vi]); res['W'].append(q['W'][vi])
            res['kind'].append(np.full(len(v), KIND[p['kind']])); res['slot'].append(np.full(len(v), p['slot']))
            key = 'h' if p['hair'] else 'f'
            res[key][0].append(f+off)
            # уровни: старые номера вершин -> после разреза по островам. Остров выбирается по треугольнику
            back = remap_lods(q['f'], vi, f, q['lods'])
            for j, x3 in enumerate(back): res[key][j+1].append(x3+off)
            off += len(v)
        ii = ndimage.distance_transform_edt(~M, return_distances=False, return_indices=True); A = A[ii[0], ii[1]]; N = N[ii[0], ii[1]]; Rg = Rg[ii[0], ii[1]]
        box = lambda a: a.reshape(TH, SS, TW, SS, -1).mean((1, 3))
        # альфа краёв волос не должна терять покрытие, цвет усредняем с весом альфы
        wa = np.maximum(A[..., 3:4], 1e-3); al = box(wa); A = np.concatenate([box(lin(A[..., :3])*wa)/al, al], 2); A[..., :3] = np.power(np.clip(A[..., :3], 0, 1), 1/2.2)
        N = box(N); N /= np.linalg.norm(N, axis=2, keepdims=True); Rg = box(Rg)
        self.atlas = A; self.nr = np.dstack([N[..., 0]*.5+.5, N[..., 1]*.5+.5, Rg[..., 1], np.maximum(Rg[..., 0], .09)])
        cat = lambda k: np.concatenate(res[k])
        self.res = dict(v=cat('v'), n=cat('n'), t=cat('t'), uv=cat('uv'), ao=cat('ao'), kind=cat('kind'), slot=cat('slot'), W=cat('W'),
                        f=[np.concatenate(x) if x else np.zeros((0, 3), int) for x in res['f']], h=[np.concatenate(x) if x else np.zeros((0, 3), int) for x in res['h']])
        print('  атлас', round(ppm), 'точек/м, вершин', off, 'треугольники', [len(a)+len(b) for a, b in zip(self.res['f'], self.res['h'])], round(time.time()-t0, 1), 'с')

    @property
    def shift(self): return self.P[BI['hips']]*self.s-self.J[BI['hips']]

    def save(self):
        r = self.res; n = len(r['v']); Fl = np.array([-1., 1., -1.])
        w = r['W']; i = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, i, 1); ww[ww < .02] = 0; ww /= ww.sum(1, keepdims=True)
        col = np.stack([r['ao'], r['kind']/8., r['slot']/4., np.ones(n)], 1)
        J = self.J*Fl
        bl = [('v', (r['v']*Fl).astype('<f4')), ('n', (r['n']*Fl).astype('<f4')), ('t', np.concatenate([r['t']*Fl, np.ones((n, 1))], 1).astype('<f4')), ('uv', r['uv'].astype('<f4')),
              ('c', col.astype('<f4')), ('b', i.astype('<i4')), ('w', ww.astype('<f4')), ('j', J.astype('<f4'))]
        for k in 'fh':
            for j, f in enumerate(r[k]): bl.append((f'{k}{j}', f[:, [0, 2, 1]].astype('<i4')))
        head = {}; o = 0; data = b''
        for k, a in bl: head[k] = [o, a.nbytes]; data += a.tobytes(); o += a.nbytes
        z = zlib.compress(data, 9)
        meta = json.dumps(dict(id=self.c['id'], verts=n, size=len(data), blocks=head, height=float(r['v'][:, 1].max()), bones=BN, parents=PAR.tolist())).encode()
        (OUT/f'p{self.i:02d}.bin').write_bytes(struct.pack('<II', len(meta), len(z))+meta+z)
        im = lambda a: Image.fromarray((np.clip(a, 0, 1)*255+.5).astype(np.uint8))
        im(self.atlas).save(OUT/f'p{self.i:02d}.png', optimize=True)
        Image.merge('RGBA', [c.resize((1280, 640), Image.LANCZOS) for c in im(self.nr).split()]).save(OUT/f'p{self.i:02d}_n.png', optimize=True)

    def preview(self, name=None):
        r = self.res; al = self.atlas; nr = self.nr
        z = np.sqrt(np.maximum(0, 1-(nr[..., 0]*2-1)**2-(nr[..., 1]*2-1)**2)); nm = np.dstack([nr[..., 0], nr[..., 1], z*.5+.5])
        uv = np.stack([r['uv'][:, 0], 1-r['uv'][:, 1]], 1)
        # касательные растеризатора считаются по развёртке: ось y там вверх, а карта хранит y вдоль N x T
        def mk(lod): return [dict(v=r['v'], n=r['n'], uv=uv, f=np.concatenate([r['f'][lod], r['h'][lod]]), tex=al, nrm=nm, ao=r['ao'], T=r['t'])]
        p = mk(0); e = self.eye; c = r['v'][:, 1].max()/2
        out = [render(p, (1.0, c+.45, 3.3), (0, c, 0), 33, (430, 900), ground=0), render(p, (-1.5, c+.35, -3.0), (0, c, 0), 33, (430, 900), ground=0),
               render(p, (.22, e[1]+.03, .95), (0, e[1]-.035, .0), 21, (640, 900)), render(p, (.95, e[1]+.05, .25), (0, e[1]-.03, -.02), 21, (560, 900)),
               render(p, (1.3, .95, 1.0), (.25, .80, .05), 22, (440, 900))]
        im = Image.new('RGB', (sum(i.width for i in out), 900)); x = 0
        for i in out: im.paste(i, (x, 0)); x += i.width
        im.save(VIEW/f'p{self.i:02d}.jpg', quality=91)


def tangents(v, n, px, f):
    e1, e2 = v[f[:, 1]]-v[f[:, 0]], v[f[:, 2]]-v[f[:, 0]]; d1, d2 = px[f[:, 1]]-px[f[:, 0]], px[f[:, 2]]-px[f[:, 0]]
    s = np.sign(d1[:, :1]*d2[:, 1:2]-d1[:, 1:2]*d2[:, :1]); t = (e1*d2[:, 1:2]-e2*d1[:, 1:2])*s
    T = np.zeros_like(v)
    for k in range(3): np.add.at(T, f[:, k], t)
    T -= n*(T*n).sum(1, keepdims=True); l = np.linalg.norm(T, axis=1, keepdims=True)
    bad = l[:, 0] < 1e-12
    if bad.any(): T[bad] = np.cross(n[bad], np.array([.3, .9, .2])); l = np.linalg.norm(T, axis=1, keepdims=True)
    return T/np.maximum(l, 1e-12)


def remap_lods(f0, vi, f1, lods):
    """Вершины одинаковы внутри острова, поэтому хватает словаря (старая вершина) -> новая: острова не делят вершин."""
    mp = np.full(f0.max()+1, -1); mp[vi] = np.arange(len(vi))
    return [mp[x] for x in lods]


if __name__ == '__main__':
    import faulthandler, os
    if os.environ.get('TRACE'): faulthandler.dump_traceback_later(float(os.environ['TRACE']), exit=True)
    from people_cast import CAST
    ids = [int(x) for x in sys.argv[1].split(',')] if len(sys.argv) > 1 and sys.argv[1][0].isdigit() else range(len(CAST))
    more = VIEW/'more.json'  # к номеру можно дописать попутные: {"1":[9]}
    if more.exists(): ids = [k for i in ids for k in [i]+json.loads(more.read_text()).get(str(i), [])]
    for i in ids:
        p = Person(i, CAST[i]); p.bake(); p.save()
        if '-p' in sys.argv: p.preview()
