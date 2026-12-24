"""Люди Nordspur: чтение данных MakeHuman (CC0), морфы, скелет, посадка одежды, растеризатор.

Свой код, из программы MakeHuman ничего не запускается и не копируется, читаются только файлы данных.
Исходники лежат в work/dl_people/x (см. work/sources_people.md).
"""
import json, sys
from functools import lru_cache
from pathlib import Path
import numpy as np
ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT/'work/pymod_people'))
from numba import njit, prange
X = ROOT/'work/dl_people/x'
MH = X/'makehuman-master/makehuman-master/makehuman/data'
SYS = X/'makehuman_system_assets_cc0'
CACHE = ROOT/'work/people_cache'
CACHE.mkdir(parents=True, exist_ok=True)


# ---------------------------------------------------------------- OBJ
def load_obj(path):
    path = Path(path)
    key = CACHE/(path.stem+'_%d.npz' % (abs(hash_path(path)) % 10**8))
    if key.exists():
        z = np.load(key, allow_pickle=True)
        return dict(v=z['v'], vt=z['vt'], fv=z['fv'], ft=z['ft'], g=z['g'], names=list(z['names']))
    v, vt, fv, ft, g, names = [], [], [], [], [], []
    cur = 0
    for l in path.open('r', errors='replace'):
        s = l.split()
        if not s: continue
        if s[0] == 'v': v.append([float(x) for x in s[1:4]])
        elif s[0] == 'vt': vt.append([float(x) for x in s[1:3]])
        elif s[0] in 'go' and len(s) > 1:
            if s[1] not in names: names.append(s[1])
            cur = names.index(s[1])
        elif s[0] == 'f':
            q = [p.split('/') for p in s[1:]]
            a = [int(p[0]) for p in q]
            b = [int(p[1]) if len(p) > 1 and p[1] else 1 for p in q]
            a = [x-1 if x > 0 else len(v)+x for x in a]
            b = [x-1 if x > 0 else len(vt)+x for x in b]
            for i in range(1, len(a)-1):
                fv.append([a[0], a[i], a[i+1]]); ft.append([b[0], b[i], b[i+1]]); g.append(cur)
    r = dict(v=np.array(v, np.float64), vt=np.array(vt if vt else [[0, 0]], np.float64), fv=np.array(fv, np.int32),
             ft=np.array(ft, np.int32), g=np.array(g, np.int32), names=names or [''])
    np.savez(key, **{k: (np.array(x, object) if k == 'names' else x) for k, x in r.items()})
    return r


def hash_path(p):
    import zlib
    return zlib.crc32(str(p).replace('\\', '/').split('dl_people')[-1].encode())


@lru_cache(None)
def base():
    return load_obj(MH/'3dobjs/base.obj')


@lru_cache(None)
def target(name):
    """Морф: индексы и смещения."""
    p = MH/'targets'/(name+'.target')
    if not p.exists(): raise FileNotFoundError(name)
    a = [l.split() for l in p.open('r', errors='replace') if l.strip() and l[0] not in '#"']
    a = [r for r in a if len(r) == 4]
    return np.array([int(r[0]) for r in a], np.int64), np.array([[float(x) for x in r[1:]] for r in a]).reshape(-1, 3)


def macro(gender, age, weight, muscle, height, prop=.5, race=(1., 0., 0.)):
    """Веса макроморфов по правилам MakeHuman. age 0..1 (.5 это 25 лет, 1 это 90)."""
    G = {'male': gender, 'female': 1-gender}
    if age < .5:
        young = max(0., (age-.1875)*3.2)
        baby = max(0., 1-age*5.333)
        child = max(0., min(1., 5.333*age)-young)
        A = {'baby': baby, 'child': child, 'young': young}
    else:
        o = max(0., age*2-1)
        A = {'young': 1-o, 'old': o}
    tri = lambda x, n: {'min'+n: max(0., 1-2*x), 'max'+n: max(0., 2*x-1), 'average'+n: 1-abs(2*x-1)}
    M, W = tri(muscle, 'muscle'), tri(weight, 'weight')
    H = {'maxheight': max(0., 2*height-1), 'minheight': max(0., 1-2*height)}
    P = {'idealproportions': max(0., 2*prop-1), 'uncommonproportions': max(0., 1-2*prop)}
    out = {}
    for g, gw in G.items():
        for a, aw in A.items():
            for r, rw in zip(('caucasian', 'african', 'asian'), race):
                out[f'macrodetails/{r}-{g}-{a}'] = gw*aw*rw
            for m, mw in M.items():
                for w, ww in W.items():
                    k = gw*aw*mw*ww
                    out[f'macrodetails/universal-{g}-{a}-{m}-{w}'] = k
                    for h, hw in H.items(): out[f'macrodetails/height/{g}-{a}-{m}-{w}-{h}'] = k*hw
                    for p, pw in P.items(): out[f'macrodetails/proportions/{g}-{a}-{m}-{w}-{p}'] = k*pw
    return {k: v for k, v in out.items() if v > 1e-4}


def shape(macros, details):
    """Вершины базовой сетки (дм, лицом к +Z) после морфов."""
    v = base()['v'].copy()
    for k, w in {**macros, **details}.items():
        if abs(w) < 1e-4: continue
        try: i, d = target(k)
        except FileNotFoundError:
            print('нет морфа', k); continue
        v[i] += d*w
    return v


# ---------------------------------------------------------------- скелет
@lru_cache(None)
def rig():
    s = json.loads((MH/'rigs/default.mhskel').read_text('utf-8'))
    w = json.loads((MH/'rigs/default_weights.mhw').read_text('utf-8'))['weights']
    return s, w


FING = [f'f{i}{j}' for i in range(1, 6) for j in range(1, 4)]
# имя, родитель, кости MakeHuman, которые в неё сливаются (первая задаёт начало)
BONES = [('hips', None, ['root', 'pelvis.L', 'pelvis.R']), ('spine1', 'hips', ['spine05']), ('spine2', 'spine1', ['spine04']),
         ('spine3', 'spine2', ['spine03']), ('spine4', 'spine3', ['spine02', 'breast.L', 'breast.R']), ('spine5', 'spine4', ['spine01']),
         ('neck1', 'spine5', ['neck01']), ('neck2', 'neck1', ['neck02', 'neck03']), ('head', 'neck2', ['head', '*head']),
         ('jaw', 'head', ['jaw', '*jaw'])]
for S in 'LR':
    BONES += [('eye'+S, 'head', ['eye.'+S]), ('lid'+S, 'head', ['orbicularis03.'+S])]
for S in 'LR':
    BONES += [('clav'+S, 'spine5', ['clavicle.'+S, 'shoulder01.'+S]), ('arm'+S, 'clav'+S, ['upperarm01.'+S, 'upperarm02.'+S]),
              ('fore'+S, 'arm'+S, ['lowerarm01.'+S]), ('twist'+S, 'fore'+S, ['lowerarm02.'+S]),
              ('hand'+S, 'twist'+S, ['wrist.'+S]+[f'metacarpal{i}.{S}' for i in range(1, 5)])]
    for i in range(1, 6):
        for j in range(1, 4):
            BONES.append((f'f{i}{j}{S}', f'f{i}{j-1}{S}' if j > 1 else 'hand'+S, [f'finger{i}-{j}.{S}']))
for S in 'LR':
    BONES += [('leg'+S, 'hips', ['upperleg01.'+S, 'upperleg02.'+S]), ('shin'+S, 'leg'+S, ['lowerleg01.'+S, 'lowerleg02.'+S]),
              ('foot'+S, 'shin'+S, ['foot.'+S]), ('toe'+S, 'foot'+S, ['toe1-1.'+S]+[f'toe{i}-{j}.{S}' for i in range(1, 6) for j in range(1, 4)])]
BN = [b[0] for b in BONES]
BI = {n: i for i, n in enumerate(BN)}
PAR = np.array([-1 if b[1] is None else BI[b[1]] for b in BONES])
NB = len(BONES)


@lru_cache(None)
def bone_weights():
    """Плотная матрица весов базовой сетки (nv, NB)."""
    s, w = rig()
    par = {k: v['parent'] for k, v in s['bones'].items()}
    own = {}
    for i, b in enumerate(BONES):
        for m in b[2]:
            if m[0] != '*': own[m] = i
    def find(k):
        while k not in own: k = par[k]
        return own[k]
    W = np.zeros((len(base()['v']), NB))
    for k, l in w.items():
        b = find(k)
        a = np.array(l, dtype=np.float64)
        np.add.at(W, (a[:, 0].astype(int), b), a[:, 1])
    t = W.sum(1, keepdims=True)
    return W/np.maximum(t, 1e-9)


def joints(v):
    """Начала костей и их концы (дм)."""
    s, _ = rig()
    J = {k: v[i].mean(0) for k, i in s['joints'].items()}
    h = np.array([J[s['bones'][b[2][0]]['head']] for b in BONES])
    t = np.array([J[s['bones'][b[2][0]]['tail']] for b in BONES])
    return h, t


def rot(axis, a):
    axis = np.asarray(axis, float); axis = axis/np.linalg.norm(axis)
    K = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
    return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K


def between(a, b):
    """Кратчайший поворот направления a в b."""
    a = a/np.linalg.norm(a); b = b/np.linalg.norm(b)
    c = np.cross(a, b); s = np.linalg.norm(c); d = a@b
    if s < 1e-8: return np.eye(3)
    return rot(c/s, np.arctan2(s, d))


def fk(heads, G, root=None):
    """Глобальные повороты G (NB,3,3) -> новые начала костей. Возвращает (повороты, начала)."""
    P = np.zeros_like(heads)
    for i in range(NB):
        p = PAR[i]
        P[i] = heads[i]+(0 if root is None else root) if p < 0 else P[p]+G[p]@(heads[i]-heads[p])
    return P


def skin(v, W, heads, G, P):
    """Обычный линейный скиннинг. v (n,3), W (n,NB)."""
    out = np.zeros_like(v)
    for b in range(NB):
        w = W[:, b]
        k = np.nonzero(w > 1e-5)[0]
        if len(k): out[k] += w[k, None]*((v[k]-heads[b])@G[b].T+P[b])
    return out


# ---------------------------------------------------------------- одежда и прочие накладные сетки
@lru_cache(None)
def proxy(path):
    p = Path(path)
    r = dict(scale=[None]*3, delete=[], rigid=False, z=50)
    mode = None; rows = []
    for l in p.open('r', errors='replace'):
        s = l.split()
        if not s or s[0][0] == '#': continue
        if s[0] in ('verts',): mode = 'v'; continue
        if s[0] == 'delete_verts': mode = 'd'; continue
        if s[0] in ('weights',): mode = None; continue
        if mode == 'v' and (s[0].lstrip('-').isdigit()):
            if len(s) == 1: rows.append([int(s[0])]*3+[1., 0., 0., 0., 0., 0.])
            else: rows.append([int(x) for x in s[:3]]+[float(x) for x in s[3:9]]+[0.]*(9-len(s)))
            continue
        if mode == 'd':
            k = 0
            while k < len(s):
                if k+2 < len(s) and s[k+1] == '-': r['delete'] += list(range(int(s[k]), int(s[k+2])+1)); k += 3
                elif s[k].isdigit(): r['delete'].append(int(s[k])); k += 1
                else: break
            continue
        if s[0] == 'obj_file': r['obj'] = p.parent/s[1]
        elif s[0] == 'material': r['mat'] = p.parent/' '.join(s[1:])
        elif s[0] == 'z_depth': r['z'] = int(s[1])
        elif s[0] in ('x_scale', 'y_scale', 'z_scale'): r['scale']['xyz'.index(s[0][0])] = (int(s[1]), int(s[2]), float(s[3]))
    a = np.array(rows, dtype=np.float64)
    r['i'] = a[:, :3].astype(int); r['w'] = a[:, 3:6]; r['o'] = a[:, 6:9]
    r['mesh'] = load_obj(r['obj'])
    r['tex'] = {}
    if 'mat' in r and r['mat'].exists():
        for l in r['mat'].open('r', errors='replace'):
            s = l.split()
            if len(s) > 1 and s[0].endswith('Texture') and s[0] != 'litsphereTexture':
                q = r['mat'].parent/' '.join(s[1:])
                if q.exists(): r['tex'][s[0].replace('Texture', '').lower()] = q
    return r


def find(name):
    c = [p for p in X.rglob(name+'.mhclo')]
    if not c: raise FileNotFoundError(name)
    return str(c[0])


def fit(px, v):
    """Посадка накладной сетки на вершины базовой."""
    sc = np.ones(3)
    for k, s in enumerate(px['scale']):
        if s: sc[k] = abs(v[s[0], k]-v[s[1], k])/s[2]
    return (v[px['i']]*px['w'][:, :, None]).sum(1)+px['o']*sc


def fit_weights(px, W):
    w = (W[px['i']]*px['w'][:, :, None]).sum(1)
    w = np.maximum(w, 0)
    return w/np.maximum(w.sum(1, keepdims=True), 1e-9)


# ---------------------------------------------------------------- геометрия
def normals(v, f):
    n = np.cross(v[f[:, 1]]-v[f[:, 0]], v[f[:, 2]]-v[f[:, 0]])
    out = np.zeros_like(v)
    for k in range(3): np.add.at(out, f[:, k], n)
    return out/np.maximum(np.linalg.norm(out, axis=1, keepdims=True), 1e-12)


@njit(cache=True)
def raster(P, F, W, H, front):
    """Буфер номеров треугольников. P (n,4): x,y в пикселях, z глубина, 1/w. Возвращает id, l1, l2 (линейные в экране)."""
    zb = np.full((H, W), 1e30); ids = np.full((H, W), -1, np.int32); B = np.zeros((H, W, 2), np.float32)
    for t in range(F.shape[0]):
        a = P[F[t, 0]]; b = P[F[t, 1]]; c = P[F[t, 2]]
        if a[3] <= 0 or b[3] <= 0 or c[3] <= 0: continue
        ar = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if ar == 0 or (front and ar > 0): continue
        x0 = max(0, int(np.floor(min(a[0], b[0], c[0])))); x1 = min(W-1, int(np.ceil(max(a[0], b[0], c[0]))))
        y0 = max(0, int(np.floor(min(a[1], b[1], c[1])))); y1 = min(H-1, int(np.ceil(max(a[1], b[1], c[1]))))
        for y in range(y0, y1+1):
            for x in range(x0, x1+1):
                px = x+.5; py = y+.5
                l1 = ((px-a[0])*(c[1]-a[1])-(py-a[1])*(c[0]-a[0]))/ar
                l2 = ((b[0]-a[0])*(py-a[1])-(b[1]-a[1])*(px-a[0]))/ar
                if l1 < -1e-6 or l2 < -1e-6 or l1+l2 > 1.000001: continue
                z = a[2]+(b[2]-a[2])*l1+(c[2]-a[2])*l2
                if z < zb[y, x]: zb[y, x] = z; ids[y, x] = t; B[y, x, 0] = l1; B[y, x, 1] = l2
    return ids, B, zb


def sample(tex, uv):
    """Билинейная выборка с повтором, tex (h,w,c) float, v снизу вверх."""
    h, w = tex.shape[:2]
    x = uv[:, 0]*w-.5; y = (1-uv[:, 1])*h-.5
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int)
    fx = (x-x0)[:, None]; fy = (y-y0)[:, None]
    g = lambda yy, xx: tex[yy % h, xx % w]
    return (g(y0, x0)*(1-fx)+g(y0, x0+1)*fx)*(1-fy)+(g(y0+1, x0)*(1-fx)+g(y0+1, x0+1)*fx)*fy


# ---------------------------------------------------------------- поза покоя (в ней игра и держит сетку)
def relaxed(heads, tails, spread=11., elbow=.20):
    """Глобальные повороты из позы MakeHuman (руки разведены) в спокойную стойку."""
    G = np.tile(np.eye(3), (NB, 1, 1))
    for s, S in ((1., 'L'), (-1., 'R')):
        H = lambda n: heads[BI[n+S]]
        A = between(H('fore')-H('arm'), np.array([s*np.sin(np.radians(spread)), -1., .02]))
        c = rot([0, 0, s], np.radians(-6))  # ключица чуть опускается
        d = np.array([s*.07, -1., elbow]); d /= np.linalg.norm(d)
        F = between(A@(H('hand')-H('fore')), d)@A
        # доворот кисти: ладонь к бедру и немного назад
        palm = np.cross(F@(H('f31')-H('hand')), F@(H('f51')-H('f21')))*-s
        palm -= d*(palm@d); want = np.array([-s, 0., -.35]); want -= d*(want@d)
        a = np.arctan2(np.cross(palm, want)@d, palm@want)
        tw = lambda k: rot(d, a*k)
        hand = tw(1.)@F
        for i, b in enumerate(BONES):
            n = b[0]
            if n[-1] != S: continue
            if n.startswith('clav'): G[i] = c
            elif n.startswith('arm'): G[i] = A
            elif n.startswith('fore'): G[i] = tw(.25)@F
            elif n.startswith('twist'): G[i] = tw(.65)@F
            elif n.startswith('hand') or n[0] == 'f' and n[1].isdigit(): G[i] = hand
        # пальцы чуть согнуты и собраны
        across = hand@(H('f51')-H('f21')); across /= np.linalg.norm(across)
        out = np.cross(across, hand@(H('f31')-H('hand'))); out /= np.linalg.norm(out)
        for k in range(2, 6):
            own = hand@(H(f'f{k}2')-H(f'f{k}1')); mid = hand@(H('f32')-H('f31'))
            g = between(own-out*(own@out), (own-out*(own@out))*.35+(mid-out*(mid@out))*.65)
            for j in range(1, 4):
                i = BI[f'f{k}{j}{S}']
                G[i] = rot(across, s*np.radians([14, 28, 34][j-1]*(1+.14*(k-2))))@g@hand
        t = hand@(H('f13')-H('f11')); t /= np.linalg.norm(t)
        mid = hand@(H('f32')-H('f31')); mid /= np.linalg.norm(mid)
        for j, q in ((1, .42), (2, .55), (3, .70)):
            G[BI[f'f1{j}{S}']] = between(t, t*(1-q)+mid*q)@hand
        # ноги почти вертикально
        L = H('shin')-H('leg'); K = H('foot')-H('shin')
        G[BI['leg'+S]] = between(L, np.array([s*-.005, -1., L[2]/abs(L[1])]))
        G[BI['shin'+S]] = between(K, np.array([s*.004, -1., K[2]/abs(K[1])]))
    return G


def drop_doubles(p):
    """Объединяет вершины с одинаковым местом (для расчётов по поверхности)."""
    k = np.round(p*1e5).astype(np.int64)
    u, i, inv = np.unique(k, axis=0, return_index=True, return_inverse=True)
    return i, inv.reshape(-1)


def memo(tag, args, fn):
    """Кэш тяжёлых расчётов по содержимому входа."""
    import hashlib
    h = hashlib.blake2b(digest_size=12)
    for a in args: h.update(np.ascontiguousarray(a).tobytes() if isinstance(a, np.ndarray) else repr(a).encode())
    f = CACHE/f'{tag}_{h.hexdigest()}.npy'
    if f.exists(): return np.load(f)
    r = fn(); np.save(f, r); return r
