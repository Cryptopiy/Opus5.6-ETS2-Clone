"""Быстрый просмотр людей без видеокарты: свой растеризатор, солнце с тенью, небо, карта нормалей."""
import numpy as np
from PIL import Image
from people_lib import raster, sample, normals


def look(eye, at, up=(0, 1, 0)):
    f = np.array(at, float)-np.array(eye, float); f /= np.linalg.norm(f)
    r = np.cross(f, up); r /= np.linalg.norm(r)
    return np.stack([r, np.cross(r, f), f])


def lin(c): return np.power(np.maximum(c, 0), 2.2)


def render(parts, eye, at, fov=30, size=(700, 900), ss=1, sun=(-.55, .75, .6), sunc=2.6, bg=(.62, .66, .70), ground=None):
    """parts: dict v,n,uv,f,tex(0..1 sRGB h,w,3|4), nrm?, ao?, rough?, alpha? Координаты любые, y вверх."""
    W, H = size[0]*ss, size[1]*ss
    if ground is not None:
        s = 6.
        gv = np.array([[-s, ground, -s], [s, ground, -s], [s, ground, s], [-s, ground, s]], float)+np.array([at[0], 0, at[2]])
        parts = parts+[dict(v=gv, f=np.array([[0, 2, 1], [0, 3, 2]]), n=np.tile([0., 1, 0], (4, 1)), uv=np.zeros((4, 2)), tex=np.full((2, 2, 3), .55))]
    V = np.concatenate([p['v'] for p in parts]); N = np.concatenate([p['n'] for p in parts])
    UV = np.concatenate([p['uv'] for p in parts])
    AO = np.concatenate([p['ao'] if p.get('ao') is not None else np.ones(len(p['v'])) for p in parts])
    o = np.cumsum([0]+[len(p['v']) for p in parts])
    F = np.concatenate([p['f']+o[i] for i, p in enumerate(parts)]).astype(np.int32)
    M = np.concatenate([np.full(len(p['f']), i) for i, p in enumerate(parts)])
    R = look(eye, at); k = H/2/np.tan(np.radians(fov)/2)
    c = (V-np.array(eye))@R.T
    P = np.stack([W/2+c[:, 0]/c[:, 2]*k, H/2-c[:, 1]/c[:, 2]*k, -1/np.maximum(c[:, 2], 1e-6), np.where(c[:, 2] > .02, 1/np.maximum(c[:, 2], 1e-6), -1)], 1)
    ids, B, zb = raster(P, F, W, H, False)
    # непрозрачность волос: повторные проходы без отброшенных точек
    img = np.tile(lin(np.array(bg)), (H, W, 1)).astype(np.float64)
    L = np.array(sun, float); L /= np.linalg.norm(L)
    S = look(np.array(at)+L*10, at) if abs(L[1]) < .99 else look(np.array(at)+L*10, at, (0, 0, 1))
    sc = 512.
    q = (V-np.array(at))@S.T
    SP = np.stack([1024+q[:, 0]*sc, 1024-q[:, 1]*sc, q[:, 2], np.ones(len(q))], 1)
    _, _, sz = raster(SP, F, 2048, 2048, False)
    F0 = F
    for layer in range(6):
        y, x = np.nonzero(ids >= 0)
        if not len(y): break
        t = ids[y, x]; a = F[t]
        l1, l2 = B[y, x, 0].astype(float), B[y, x, 1].astype(float); l0 = 1-l1-l2
        w = np.stack([l0*P[a[:, 0], 3], l1*P[a[:, 1], 3], l2*P[a[:, 2], 3]], 1); w /= w.sum(1, keepdims=True)
        ip = lambda A: (A[a]*(w[:, :, None] if A.ndim == 2 else w)).sum(1)
        n = ip(N); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-9
        p = ip(V); uv = ip(UV); ao = ip(AO)
        col = np.ones((len(y), 4)); rough = np.full(len(y), .7); m = M[t]
        vd = np.array(eye)-p; vd /= np.linalg.norm(vd, axis=1, keepdims=True)
        flip = (n*vd).sum(1) < 0
        gn = np.cross(V[a[:, 1]]-V[a[:, 0]], V[a[:, 2]]-V[a[:, 0]])
        n[(gn*vd).sum(1) < 0] *= -1
        for i, pt in enumerate(parts):
            s = m == i
            if not s.any(): continue
            tx = sample(pt['tex'], uv[s]); col[s, :tx.shape[1]] = tx
            if 'tint' in pt: col[s, :3] *= pt['tint']
            if pt.get('nrm') is not None:
                nm = sample(pt['nrm'], uv[s])[:, :3]*2-1
                tr = a[s]; e1 = V[tr[:, 1]]-V[tr[:, 0]]; e2 = V[tr[:, 2]]-V[tr[:, 0]]
                d1 = UV[tr[:, 1]]-UV[tr[:, 0]]; d2 = UV[tr[:, 2]]-UV[tr[:, 0]]
                T = e1*d2[:, 1:2]-e2*d1[:, 1:2]; Bt = e2*d1[:, 0:1]-e1*d2[:, 0:1]
                sg = np.sign(d1[:, 0]*d2[:, 1]-d1[:, 1]*d2[:, 0])[:, None]
                T *= sg; Bt *= sg
                nn = n[s]
                if 'T' in pt:
                    T = (pt['T'][a[s]-o[i]]*w[s][:, :, None]).sum(1); Bt = np.cross(nn, T)
                T -= nn*(T*nn).sum(1, keepdims=True); T /= np.linalg.norm(T, axis=1, keepdims=True)+1e-12
                Bt -= nn*(Bt*nn).sum(1, keepdims=True); Bt /= np.linalg.norm(Bt, axis=1, keepdims=True)+1e-12
                g = pt.get('nk', 1.)
                r = T*nm[:, :1]*g+Bt*nm[:, 1:2]*g+nn*np.maximum(nm[:, 2:3], .1)
                n[s] = r/np.linalg.norm(r, axis=1, keepdims=True)
        keep = col[:, 3] > .5
        q = (p+n*.006-np.array(at))@S.T
        sx, sy = 1024+q[:, 0]*sc, 1024-q[:, 1]*sc
        sh = np.zeros(len(y))
        for dx in (-1.2, 0, 1.2):
            for dy in (-1.2, 0, 1.2):
                xi = np.clip((sx+dx).astype(int), 0, 2047); yi = np.clip((sy+dy).astype(int), 0, 2047)
                sh += (sz[yi, xi] > q[:, 2]-.008)/9
        nl = np.clip((n*L).sum(1), 0, 1)
        alb = lin(col[:, :3])
        up = n[:, 1:2]*.5+.5
        amb = (np.array([.42, .50, .62])*up+np.array([.20, .18, .16])*(1-up))*ao[:, None]*1.15
        h = L+vd; h /= np.linalg.norm(h, axis=1, keepdims=True)
        sp = np.power(np.clip((n*h).sum(1), 0, 1), 24)*.10*sh
        rgb = alb*(amb+np.array([1., .95, .86])[None]*(sunc*nl*sh)[:, None]*.5)+sp[:, None]
        img[y[keep], x[keep]] = rgb[keep]
        if keep.all(): break
        # следующий слой под прозрачными точками
        bad = np.zeros((H, W), bool); bad[y[~keep], x[~keep]] = True
        if layer == 0: hide = np.full((H, W), -1e30)
        hide[bad] = zb[bad]
        ids, B, zb = raster2(P, F, W, H, hide, bad)
    im = np.clip(img, 0, None); im = im*(1+im/4)/(1+im)
    im = np.power(np.clip(im*1.35, 0, 1), 1/2.2)
    return Image.fromarray((im*255).astype(np.uint8)).resize(size, Image.LANCZOS)


from people_lib import njit


@njit(cache=True)
def raster2(P, F, W, H, hide, bad):
    zb = np.full((H, W), 1e30); ids = np.full((H, W), -1, np.int32); B = np.zeros((H, W, 2), np.float32)
    for t in range(F.shape[0]):
        a = P[F[t, 0]]; b = P[F[t, 1]]; c = P[F[t, 2]]
        if a[3] <= 0 or b[3] <= 0 or c[3] <= 0: continue
        ar = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if ar == 0: continue
        x0 = max(0, int(np.floor(min(a[0], b[0], c[0])))); x1 = min(W-1, int(np.ceil(max(a[0], b[0], c[0]))))
        y0 = max(0, int(np.floor(min(a[1], b[1], c[1])))); y1 = min(H-1, int(np.ceil(max(a[1], b[1], c[1]))))
        for y in range(y0, y1+1):
            for x in range(x0, x1+1):
                if not bad[y, x]: continue
                px = x+.5; py = y+.5
                l1 = ((px-a[0])*(c[1]-a[1])-(py-a[1])*(c[0]-a[0]))/ar
                l2 = ((b[0]-a[0])*(py-a[1])-(b[1]-a[1])*(px-a[0]))/ar
                if l1 < -1e-6 or l2 < -1e-6 or l1+l2 > 1.000001: continue
                z = a[2]+(b[2]-a[2])*l1+(c[2]-a[2])*l2
                if z > hide[y, x]+1e-7 and z < zb[y, x]: zb[y, x] = z; ids[y, x] = t; B[y, x, 0] = l1; B[y, x, 1] = l2
    return ids, B, zb


def img(path, size=None):
    im = Image.open(path)
    im = im.convert('RGBA' if im.mode in ('RGBA', 'LA', 'P') else 'RGB')
    if size: im = im.resize((size, size), Image.LANCZOS)
    return np.asarray(im, np.float32)/255.


def unify(m, v, smooth=None):
    """Сетка с раздельными индексами -> одна вершина на пару (позиция, uv). Возвращает v,n,uv,f,src."""
    n = normals(v, m['fv'])
    key = m['fv'].astype(np.int64)*(len(m['vt'])+1)+m['ft']
    u, inv = np.unique(key, return_inverse=True)
    pi = u//(len(m['vt'])+1); ti = u % (len(m['vt'])+1)
    return dict(v=v[pi], n=n[pi], uv=m['vt'][ti], f=inv.reshape(-1, 3).astype(np.int32), src=pi)
