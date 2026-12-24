"""Второй заход по листве: общие функции.  Лист — скан с альфой и нормалью, ветка — трёхмерная сборка листьев,
плитка атласа — её ортогональный снимок с глубиной.

Система координат плитки: x вправо, y вверх (основание ветки внизу по центру), z к зрителю. Метры.
Линейный свет во всех расчётах, в sRGB переводится только при записи.
"""
import numpy as np, cv2 as cv
from pathlib import Path
from PIL import Image
from scipy.ndimage import label, find_objects, gaussian_filter
cv.setNumThreads(1)
root = Path(__file__).resolve().parents[2]
tex = root/'Source'/'Textures'
blatt = Path(__file__).parent/'blatt'
karten = Path(__file__).parent/'karten'   # исходные карты, в игру идут готовые .res из mips.py
Tau = 2*np.pi

def lin(c):
    c = np.asarray(c, 'float32')
    return np.where(c <= .04045, c/12.92, ((c+.055)/1.055)**2.4)
def srgb(c):
    c = np.clip(np.asarray(c, 'float32'), 0, 1)
    return np.where(c <= .0031308, c*12.92, 1.055*c**(1/2.4)-.055)
def hexl(v): return lin(np.array([(v >> 16) & 255, (v >> 8) & 255, v & 255], 'float32')/255)
def mix(a, b, t): return a+(b-a)*t
def smooth(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def unit(v): return v/np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)

class Leaf:
    """Скан одного листа. Черешок внизу, кончик вверху. rgb линейный, n — нормаль в касательных осях, a — покрытие."""
    def __init__(s, rgb, n, a, name=''):
        s.rgb, s.n, s.a, s.name = rgb, n, a, name
        s.h, s.w = a.shape
        s.aspect = s.w/s.h
    def turned(s, k):
        rgb, n, a = np.rot90(s.rgb, k), np.rot90(s.n, k).copy(), np.rot90(s.a, k)
        for _ in range(k % 4):   # поворот против часовой: x' = -y, y' = x
            x, y = n[..., 0].copy(), n[..., 1].copy(); n[..., 0], n[..., 1] = -y, x
        return Leaf(rgb.copy(), n, a.copy(), s.name)
    def sample(s, u, v):
        """u 0..1 слева направо, v 0..1 от черешка к кончику."""
        x = np.clip(u*(s.w-1), 0, s.w-1.001); y = np.clip((1-v)*(s.h-1), 0, s.h-1.001)
        x0, y0 = x.astype('int32'), y.astype('int32'); fx, fy = (x-x0)[..., None], (y-y0)[..., None]
        def at(t):
            t = t if t.ndim == 3 else t[..., None]
            return (t[y0, x0]*(1-fx)+t[y0, x0+1]*fx)*(1-fy)+(t[y0+1, x0]*(1-fx)+t[y0+1, x0+1]*fx)*fy
        return at(s.rgb), at(s.n), at(s.a)[..., 0]
def scans(i, turn=0, least=.004, bend=1.):
    """Все листья одного набора ambientCG."""
    p = lambda m: np.asarray(Image.open(blatt/f'LeafSet{i}_1K-JPG_{m}.jpg').convert('RGB' if m != 'Opacity' else 'L')).astype('float32')/255
    c, n, o = lin(p('Color')), p('NormalGL')*2-1, p('Opacity')
    o = smooth(.30, .74, o)
    lab, k = label(gaussian_filter(o, 1.2) > .45); out = []
    for j, box in enumerate(find_objects(lab)):
        if (lab[box] == j+1).sum() < least*o.size: continue
        y, x = box; q = 3
        y = slice(max(0, y.start-q), y.stop+q); x = slice(max(0, x.start-q), x.stop+q)
        a = o[y, x]*(gaussian_filter((lab[y, x] == j+1).astype('float32'), 1.4) > .05)
        rgb = c[y, x].copy(); m = a > .75
        # Кромка снимка светлая, под маску протягивается цвет самого листа.
        w = m.astype('float32')[..., None]; acc, aw = rgb*w, w
        for r in (3, 7, 17, 41):
            b, bw = cv.blur(acc, (r, r)), cv.blur(aw, (r, r))[..., None]
            miss = np.clip(1-aw, 0, 1); acc, aw = acc+b*miss, aw+bw*miss
        rgb = np.where(m[..., None], rgb, acc/np.maximum(aw, 1e-4))
        l = Leaf(rgb, unit(n[y, x]*[bend, bend, 1]).astype('float32'), a, f'{i}/{len(out)}')
        out.append(l.turned(turn))
    out.sort(key=lambda l: -l.h*l.w)
    return out
def outline(l, half, serrate=(0, 0), stalk=0.):
    """Вырезать другой контур из того же рисунка жилок. half(v) — полуширина в долях высоты, v от черешка."""
    H = 300; W = int(H*1.02); y, x = np.mgrid[0:H, 0:W]
    v = 1-(y+.5)/H; u = (x+.5-W/2)/H
    b = np.clip((v-stalk)/(1-stalk), 0, 1)
    h = half(b)
    if serrate[0]: h = h*(1+serrate[1]*(np.abs(((b*serrate[0]) % 1)-.5)*2-.5))
    a = np.clip((h-np.abs(u))*H*.8+.5, 0, 1)*(v > stalk*.9)
    a = np.maximum(a, np.clip((.011-np.abs(u))*H*.8+.5, 0, 1)*(v < stalk+.05))
    # Поперечная координата растягивается так, чтобы край исходного листа совпал с новым.
    src = np.array([np.nonzero(r > .5)[0][[0, -1]] if (r > .5).any() else [l.w*.5, l.w*.5] for r in l.a], 'float32')
    rows = np.clip((1-(.10+.88*b))*(l.h-1), 0, l.h-1).astype(int)
    c0, c1 = src[rows, 0], src[rows, 1]
    t = np.clip(u/np.maximum(h, 1e-3), -1, 1)*.90
    xs = np.clip((c0+c1)/2+t*(c1-c0)/2, 0, l.w-1).astype(int)
    rgb, n = l.rgb[rows, xs], l.n[rows, xs]
    return Leaf(rgb.astype('float32'), n.astype('float32'), a.astype('float32'), l.name+'*')
def dye(leaves, target, spread=.35):
    """Привести средний цвет набора к заданному альбедо, рисунок жилок сохранить."""
    target = np.asarray(target, 'float32'); out = []
    for l in leaves:
        w = l.a[..., None]; m = (l.rgb*w).sum((0, 1))/w.sum()
        k = mix(target/m, (target/m).mean(), 0.)
        g = l.rgb*k; own = g.sum(-1, keepdims=True)/target.sum()
        out.append(Leaf((g*np.maximum(own, .05)**.25).astype('float32'), l.n, l.a, l.name))
    return out

class Canvas:
    """Буфер глубины из точек. Каждый кусок поверхности задаётся плотной сеткой точек."""
    def __init__(s, width, height, ppm, foot=.0):
        s.w, s.h, s.ppm, s.foot = int(round(width*ppm)), int(round(height*ppm)), ppm, foot
        n = s.w*s.h
        s.z = np.full(n, -1e9, 'float32'); s.rgb = np.zeros((n, 3), 'float32'); s.n = np.zeros((n, 3), 'float32')
        s.a = np.zeros(n, bool); s.id = np.zeros(n, 'float32'); s.kind = np.zeros(n, 'uint8'); s.wait = []; s.load = 0
    def splat(s, p, rgb, n, ident, kind):
        s.wait.append((p.astype('float32'), rgb.astype('float32'), n.astype('float32'), np.full(len(p), ident, 'float32'), np.full(len(p), kind, 'uint8')))
        s.load += len(p)
        if s.load > 5_000_000: s.flush()
    def flush(s):
        if not s.wait: return
        p, rgb, n, ident, kind = (np.concatenate(q) for q in zip(*s.wait)); s.wait = []; s.load = 0
        x = np.floor(p[:, 0]*s.ppm+s.w*.5).astype('int32'); y = np.floor(s.h-(p[:, 1]+s.foot)*s.ppm).astype('int32')
        ok = np.nonzero((x >= 0) & (x < s.w) & (y >= 0) & (y < s.h))[0]
        i = y[ok].astype('int64')*s.w+x[ok]; o = np.argsort(p[ok, 2], kind='stable'); ok, i = ok[o], i[o]
        # Последняя запись в ячейку — ближайшая к зрителю.
        last = np.full(s.w*s.h, -1, 'int32'); last[i] = np.arange(len(i), dtype='int32')
        c = np.nonzero(last >= 0)[0]; src = ok[last[c]]
        win = p[src, 2] > s.z[c]; c, src = c[win], src[win]
        s.z[c] = p[src, 2]; s.rgb[c] = rgb[src]; s.n[c] = n[src]; s.a[c] = True; s.id[c] = ident[src]; s.kind[c] = kind[src]
    def leaf(s, l, base, along, face, size, bow=.35, fold=.30, wave=.03, tone=1., tint=None, ident=0., rng=None, over=1.5, width=1.):
        """Лист от черешка base вдоль along, лицом к face. bow — провисание к кончику, fold — желоб по жилке."""
        d = unit(np.asarray(along, float)); f = np.asarray(face, float); f = unit(f-d*f.dot(d)); r = np.cross(d, f)
        L = size; W = size*l.aspect*width
        nv = max(8, int(L*s.ppm*over)); nu = max(6, int(W*s.ppm*over))
        v = (np.arange(nv)+.5)/nv; u = (np.arange(nu)+.5)/nu
        ang = bow*v**1.25
        st = L/nv; ax = np.cumsum(np.cos(ang))*st; az = -np.cumsum(np.sin(ang))*st
        U, V = np.meshgrid(u, v); X = (U-.5)*W
        ph = 0 if rng is None else rng.uniform(0, 6.28)
        rip = wave*L*np.sin(V*11+ph+np.sign(X)*.8)*np.abs(U-.5)*2
        lift = np.abs(X)*np.tan(fold)*(1-.35*V)+rip
        cx = np.cos(fold)
        P = (np.asarray(base, float)+ax[:, None, None]*d+az[:, None, None]*f)
        nf = np.cos(ang)[:, None, None]*f+np.sin(ang)[:, None, None]*d; tf = np.cos(ang)[:, None, None]*d-np.sin(ang)[:, None, None]*f
        P = P+(X*cx)[..., None]*r+lift[..., None]*nf
        rgb, nt, a = l.sample(U, V)
        k = a > .5
        side = np.sign(X)[..., None]
        tu = unit(r*np.cos(fold)+nf*np.sin(fold)*side); nn = unit(np.cross(tf*np.ones_like(tu), tu)*-1)
        nn = np.where((nn*nf).sum(-1, keepdims=True) < 0, -nn, nn)
        N = unit(tu*nt[..., :1]*1.1+tf*nt[..., 1:2]*1.1+nn*np.maximum(.2, nt[..., 2:]))
        under = N[..., 2] < 0
        c = rgb*tone
        if tint is not None: c = c*np.asarray(tint)
        # Изнанка светлее и матовее, без блеска жилок.
        g = c.sum(-1, keepdims=True)/3
        c = np.where(under[..., None], mix(c, g*np.array([.98, 1.12, .82]), .45)*1.18, c)
        N = np.where(under[..., None], -N, N)
        s.splat(P[k].astype('float32'), c[k].astype('float32'), N[k].astype('float32'), float(ident), 2)
    def stem(s, a, b, ra, rb, rgb, ident=0., over=1.6):
        a, b = np.asarray(a, float), np.asarray(b, float); d = b-a; L = np.linalg.norm(d)
        if L < 1e-6: return
        n = max(2, int(L*s.ppm*over)); m = max(4, int(max(ra, rb)*2*s.ppm*over)+2)
        t = (np.arange(n)+.5)/n; q = (np.arange(m)+.5)/m*2-1
        side = np.cross(d/L, [0, 0, 1.]); k = np.linalg.norm(side); side = side/k if k > .05 else np.array([1., 0, 0])
        up = np.cross(side, d/L)
        T, Q = np.meshgrid(t, q, indexing='ij'); R = np.maximum(ra+(rb-ra)*T, .62/s.ppm)
        lift = np.sqrt(np.maximum(0, 1-Q*Q))
        P = a+T[..., None]*d+(Q*R)[..., None]*side+(lift*R)[..., None]*up
        N = Q[..., None]*side+lift[..., None]*up
        c = np.asarray(rgb)*(.70+.42*lift[..., None])
        s.splat(P.reshape(-1, 3).astype('float32'), np.broadcast_to(c, P.shape).reshape(-1, 3).astype('float32'), N.reshape(-1, 3).astype('float32'), float(ident), 1)
    def rod(s, pts, r0, r1, rgb, ident=0.):
        n = len(pts)-1
        for i in range(n): s.stem(pts[i], pts[i+1], mix(r0, r1, i/n), mix(r0, r1, (i+1)/n), rgb, ident)
    def shade(s, reach=(.012, .03, .07, .15, .28), dirs=12, back=.06):
        """Открытость неба по горизонту в карте глубин. Пустота за листвой считается полутёмной глубиной кроны."""
        z = s.z.reshape(s.h, s.w).copy(); hole = ~s.a.reshape(s.h, s.w)
        k = 2 if s.ppm > 900 else 1
        if k > 1:
            z = np.where(hole, -1e9, z); H, W = s.h//k*k, s.w//k*k
            z = z[:H, :W].reshape(H//k, k, W//k, k).max((1, 3)); hole = z < -1e8
        z = np.where(hole, -back, z); ppm = s.ppm/k
        occ = np.zeros_like(z)
        for i in range(dirs):
            th = Tau*(i+.5)/dirs; best = np.zeros_like(z)
            for d in reach:
                dx, dy = int(round(np.cos(th)*d*ppm)), int(round(np.sin(th)*d*ppm))
                if dx == 0 and dy == 0: continue
                q = cv.warpAffine(z, np.float32([[1, 0, -dx], [0, 1, -dy]]), (z.shape[1], z.shape[0]), flags=cv.INTER_NEAREST, borderMode=cv.BORDER_CONSTANT, borderValue=-back)
                e = (q-z)/np.hypot(dx/ppm, dy/ppm); e = np.maximum(e, 0)
                best = np.maximum(best, e/np.sqrt(1+e*e)*(1 if d < .2 else .8))
            occ += best
        ao = .16+.84*np.clip(1-occ/dirs, 0, 1)**1.55
        ao = cv.resize(ao, (s.w, s.h), interpolation=cv.INTER_LINEAR) if k > 1 else ao
        return ao
    def maps(s, size):
        """Свести к плитке size: альбедо, покрытие, нормаль, открытость, номер."""
        s.flush(); ao = s.shade().reshape(-1); w = s.a.astype('float32')
        def down(x):
            x = x.reshape(s.h, s.w, -1).astype('float32')
            return cv.resize(x, size, interpolation=cv.INTER_AREA).reshape(size[1], size[0], -1)
        a = down(w); aa = np.maximum(a, 1e-5)
        rgb = down(s.rgb*w[:, None])/aa; n = down(s.n*w[:, None])/aa
        o = down((ao*w)[:, None])/aa; i = down((s.id*w)[:, None])/aa; leaf = down(((s.kind == 2)*w)[:, None])/aa
        return dict(rgb=rgb, a=a[..., 0], n=n, ao=o[..., 0], id=i[..., 0], leaf=leaf[..., 0])

def spill(c, a, rounds=(3, 7, 15, 31, 63, 127)):
    """Протянуть значения под прозрачное, чтобы мип-уровни и сжатие не тянули фон."""
    w = (a > .35).astype('float32')[..., None]; acc = c*w; aw = w.copy(); base = acc.sum((0, 1))/max(1, w.sum())
    for r in rounds:
        b, bw = cv.blur(acc, (r, r)), cv.blur(aw, (r, r))
        b = b.reshape(c.shape); bw = bw.reshape(w.shape); miss = np.clip(1-aw*6, 0, 1); acc = acc+b*miss; aw = aw+bw*miss
    return np.where(a[..., None] > .35, c, np.where(aw > 1e-3, acc/np.maximum(aw, 1e-3), base))
def pack(tiles, cols, name, folder=karten, normal_gain=1., rows=0):
    """Две карты: цвет+покрытие в sRGB, нормаль xy + открытость + номер листа."""
    rows = rows or (len(tiles)+cols-1)//cols; h, w = tiles[0]['a'].shape
    C = np.zeros((rows*h, cols*w, 4), 'float32'); D = np.zeros_like(C)
    for k, t in enumerate(tiles):
        y, x = k//cols*h, k % cols*w; a = t['a'].copy()
        a[:2] = 0; a[-1:] = 0; a[:, :2] = 0; a[:, -2:] = 0
        rgb = spill(t['rgb'], a); d = np.stack([t['n'][..., 0]*normal_gain, t['n'][..., 1]*normal_gain], -1)
        q = np.concatenate([np.clip(d, -1, 1)*.5+.5, t['ao'][..., None], t['id'][..., None]], -1)
        q = spill(q, a)
        C[y:y+h, x:x+w] = np.concatenate([srgb(rgb), a[..., None]], -1); D[y:y+h, x:x+w] = q
    f = lambda v: Image.fromarray((np.clip(v, 0, 1)*255+.5).astype('uint8'), 'RGBA')
    f(C).save(Path(folder)/(name+'.png'))
    half = cv.resize(D, (D.shape[1]//2, D.shape[0]//2), interpolation=cv.INTER_AREA); f(half).save(Path(folder)/(name+'_d.png'))
    print(name, C.shape, 'покрытие', [round(float((t['a'] > .42).mean()), 2) for t in tiles])
    return C, D
