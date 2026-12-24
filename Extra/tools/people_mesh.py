"""Упрощение сетки (квадрики ошибок, швы развёртки и края сохраняются), укладка островов и запекание в общий атлас."""
import numpy as np
from people_lib import njit, normals, raster, drop_doubles, sample
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy import ndimage


# ---------------------------------------------------------------- упрощение
@njit(cache=True)
def _csr(f, n, m):
    c = np.zeros(n+1, np.int64)
    for t in range(f.shape[0]):
        for k in range(3): c[m[f[t, k]]+1] += 1
    for i in range(n): c[i+1] += c[i]
    o = c.copy(); a = np.empty(f.shape[0]*3, np.int64)
    for t in range(f.shape[0]):
        for k in range(3):
            p = m[f[t, k]]; a[o[p]] = t; o[p] += 1
    return c, a


@njit(cache=True)
def _open(f, c, a, m):
    """Для каждой полурёберной стороны: 0 обычная, 1 край, 2 шов развёртки, 3 сложная."""
    r = np.zeros((f.shape[0], 3), np.int8)
    for t in range(f.shape[0]):
        for k in range(3):
            u = f[t, k]; v = f[t, (k+1) % 3]; same = 0; pos = 0; dup = 0
            for q in range(c[m[v]], c[m[v]+1]):
                g = a[q]
                for j in range(3):
                    x = f[g, j]; y = f[g, (j+1) % 3]
                    if x == v and y == u: same += 1
                    elif m[x] == m[v] and m[y] == m[u]: pos += 1
                    if m[x] == m[u] and m[y] == m[v]: dup += 1
            if dup > 1 or same+pos > 1: r[t, k] = 3
            elif same == 1: r[t, k] = 0
            elif pos == 1: r[t, k] = 2
            else: r[t, k] = 1
    return r


@njit(cache=True)
def _kinds(f, op, m, n, nw):
    """0 обычная вершина, 1 край, 2 шов, 3 заперта."""
    wc = np.zeros(n, np.int32); seen = np.zeros(nw, np.uint8)
    e1 = np.zeros(n, np.int32); e2 = np.zeros(n, np.int32); bad = np.zeros(n, np.uint8)
    for t in range(f.shape[0]):
        for k in range(3):
            u = f[t, k]; v = f[t, (k+1) % 3]
            if not seen[u]: seen[u] = 1; wc[m[u]] += 1
            o = op[t, k]
            if o == 3: bad[m[u]] = 1; bad[m[v]] = 1
            elif o == 1: e1[m[u]] += 1; e1[m[v]] += 1
            elif o == 2: e2[m[u]] += 1; e2[m[v]] += 1
    K = np.zeros(n, np.int8)
    for i in range(n):
        if bad[i]: K[i] = 3
        elif e1[i] == 0 and e2[i] == 0 and wc[i] <= 1: K[i] = 0
        elif e1[i] == 2 and e2[i] == 0 and wc[i] == 1: K[i] = 1
        elif e2[i] == 4 and e1[i] == 0 and wc[i] == 2: K[i] = 2
        else: K[i] = 3
    return K


@njit(cache=True)
def _quadrics(P, f, m, op, bw, vw):
    n = P.shape[0]; Q = np.zeros((n, 10))
    for t in range(f.shape[0]):
        a, b, c = m[f[t, 0]], m[f[t, 1]], m[f[t, 2]]
        N = np.cross(P[b]-P[a], P[c]-P[a]); l = np.sqrt((N*N).sum())
        if l < 1e-14: continue
        N = N/l; d = -(N*P[a]).sum(); w = l*.5
        for i in (a, b, c):
            _add(Q, i, N, d, w*vw[i])
        for k in range(3):
            if op[t, k] in (1, 2):
                u = m[f[t, k]]; v = m[f[t, (k+1) % 3]]; e = P[v]-P[u]
                M = np.cross(e, N); s = np.sqrt((M*M).sum())
                if s < 1e-12: continue
                M = M/s; dd = -(M*P[u]).sum(); ww = (e*e).sum()*bw*(1. if op[t, k] == 1 else .35)
                _add(Q, u, M, dd, ww*vw[u]); _add(Q, v, M, dd, ww*vw[v])
    return Q


@njit(cache=True)
def _add(Q, i, N, d, w):
    Q[i, 0] += w*N[0]*N[0]; Q[i, 1] += w*N[0]*N[1]; Q[i, 2] += w*N[0]*N[2]; Q[i, 3] += w*N[0]*d
    Q[i, 4] += w*N[1]*N[1]; Q[i, 5] += w*N[1]*N[2]; Q[i, 6] += w*N[1]*d; Q[i, 7] += w*N[2]*N[2]; Q[i, 8] += w*N[2]*d; Q[i, 9] += w*d*d


@njit(cache=True)
def _ev(q, p):
    x, y, z = p
    return q[0]*x*x+2*q[1]*x*y+2*q[2]*x*z+2*q[3]*x+q[4]*y*y+2*q[5]*y*z+2*q[6]*y+q[7]*z*z+2*q[8]*z+q[9]


@njit(cache=True)
def _cands(P, f, m, op, K, Q, lam):
    n = f.shape[0]*6; C = np.empty(n); U = np.empty((n, 4), np.int64); c = 0
    for t in range(f.shape[0]):
        for k in range(3):
            for r in range(2):
                x = f[t, k]; y = f[t, (k+1) % 3]
                if r: x, y = y, x
                u, v = m[x], m[y]; o = op[t, k]
                if u == v: continue
                if K[u] == 3 or (K[u] == 1 and o != 1) or (K[u] == 2 and o != 2) or (K[u] == 0 and o != 0): continue
                d = ((P[u]-P[v])**2).sum()
                C[c] = max(_ev(Q[u], P[v]), 0.)+max(_ev(Q[v], P[v]), 0.)*.5+d*d*lam
                U[c, 0] = u; U[c, 1] = v; U[c, 2] = x; U[c, 3] = y; c += 1
    return C[:c], U[:c]


@njit(cache=True)
def _pass(P, f, m, op, K, Q, C, U, order, c, a, limit, nw):
    n = P.shape[0]; touch = np.zeros(n, np.uint8); remap = np.arange(nw); done = 0
    mark = np.full(n, -1, np.int64)
    for q in order:
        u, v, x, y = U[q]
        if touch[u] or touch[v]: continue
        # пары вершин развёртки: x->y, а для шва и вторая сторона
        x2 = -1; y2 = -1
        if K[u] == 2:
            for i in range(c[u], c[u+1]):
                t = a[i]
                for k in range(3):
                    s = f[t, k]; e = f[t, (k+1) % 3]
                    if m[s] == u and m[e] == v and s != x: x2, y2 = s, e
                    if m[e] == u and m[s] == v and e != x: x2, y2 = e, s
            if x2 < 0: continue
        # общие соседи
        for i in range(c[v], c[v+1]):
            for k in range(3): mark[m[f[a[i], k]]] = q
        shared = 0; com = 0; ok = True
        for i in range(c[u], c[u+1]):
            t = a[i]; has = False
            for k in range(3):
                if m[f[t, k]] == v: has = True
            if has: shared += 1; continue
            p0, p1, p2 = P[m[f[t, 0]]], P[m[f[t, 1]]], P[m[f[t, 2]]]
            n0 = np.cross(p1-p0, p2-p0)
            q0 = P[v] if m[f[t, 0]] == u else p0; q1 = P[v] if m[f[t, 1]] == u else p1; q2 = P[v] if m[f[t, 2]] == u else p2
            n1 = np.cross(q1-q0, q2-q0)
            l0 = np.sqrt((n0*n0).sum()); l1 = np.sqrt((n1*n1).sum())
            if l1 < 1e-12 or (n0*n1).sum() < .35*l0*l1: ok = False; break
            # не плодить иглы
            e = max(((q1-q0)**2).sum(), ((q2-q1)**2).sum(), ((q0-q2)**2).sum())
            if l1 < e*.04 and l1/e < l0/max(((p1-p0)**2).sum(), ((p2-p1)**2).sum(), ((p0-p2)**2).sum()): ok = False; break
        if not ok or shared == 0: continue
        cnt = 0
        for i in range(c[u], c[u+1]):
            for k in range(3):
                w = m[f[a[i], k]]
                if w != u and w != v and mark[w] == q: cnt += 1; mark[w] = -2-q
        if cnt != shared: continue
        remap[x] = y
        if x2 >= 0: remap[x2] = y2
        for j in range(10): Q[v, j] += Q[u, j]
        touch[u] = 1; touch[v] = 1
        for i in range(c[u], c[u+1]):
            for k in range(3): touch[m[f[a[i], k]]] = 1
        done += shared
        if done >= limit: break
    out = f.copy()
    for t in range(f.shape[0]):
        for k in range(3): out[t, k] = remap[f[t, k]]
    return out, done


def simplify(V, f, target, vw=None, bw=6., lam=.002, m=None):
    """V (nw,3) с повторами на швах, f треугольники. Возвращает новые треугольники по тем же вершинам."""
    if m is None: i, m = drop_doubles(V)
    else: i = np.zeros(m.max()+1, int); i[m] = np.arange(len(m))
    P = V[i]*1.
    c0 = P.mean(0); P = P-c0
    f = f.astype(np.int64); m = m.astype(np.int64)
    w = np.ones(len(P)) if vw is None else np.maximum.reduceat(vw[np.argsort(m, kind='stable')], np.r_[0, np.cumsum(np.bincount(m))[:-1]])
    g = m[f]; f = f[(g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2])]
    Q = None; part = .45
    for it in range(140):
        if len(f) <= target: break
        c, a = _csr(f, len(P), m); op = _open(f, c, a, m); K = _kinds(f, op, m, len(P), len(V))
        if Q is None: Q = _quadrics(P, f, m, op, bw, w)
        C, U = _cands(P, f, m, op, K, Q, lam)
        if not len(C): break
        o = np.argsort(C); need = len(f)-target
        o = o[:max(200, int(len(o)*part))]
        g, d = _pass(P, f, m, op, K, Q, C, U, o, c, a, need, len(V))
        q = m[g]; g = g[(q[:, 0] != q[:, 1]) & (q[:, 1] != q[:, 2]) & (q[:, 0] != q[:, 2])]
        if len(f)-len(g) < max(2, len(f)*.01):
            if part == 1. and len(g) == len(f): break
            part = 1.
        f = g
    return f.astype(np.int32)


# ---------------------------------------------------------------- острова и укладка
def islands(f, n):
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]]])
    c = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False)[1]
    return c[f[:, 0]]


def split_overlaps(uv, f, isl):
    """Острова, где развёртка сложена вдвое, режутся по стороне обхода."""
    a = uv[f]; s = (a[:, 1, 0]-a[:, 0, 0])*(a[:, 2, 1]-a[:, 0, 1])-(a[:, 1, 1]-a[:, 0, 1])*(a[:, 2, 0]-a[:, 0, 0])
    return s


def pack(sizes, W, H, pad):
    """Полочная укладка по контуру (skyline). sizes (n,2) в пикселях. Возвращает позиции или None."""
    sky = [(0, 0, W)]; pos = np.zeros((len(sizes), 2), int)
    for i in np.argsort(-sizes[:, 1]*1.0-sizes[:, 0]*.01):
        w, h = sizes[i]+pad; best = None
        for k in range(len(sky)):
            x = sky[k][0]
            if x+w > W: break
            y = 0; r = w; j = k
            while r > 0:
                y = max(y, sky[j][1]); r -= sky[j][2]; j += 1
                if j == len(sky): break
            if r > 0 or y+h > H: continue
            if best is None or (y+h, x) < best[:2]: best = (y+h, x, y, k)
        if best is None: return None
        _, x, y, _ = best; pos[i] = x, y
        n = []
        for a, b, c in sky:
            if a+c <= x or a >= x+w: n.append((a, b, c)); continue
            if a < x: n.append((a, b, x-a))
            if a+c > x+w: n.append((x+w, b, a+c-x-w))
        n.append((x, y+h, w)); n.sort(); sky = []
        for a, b, c in n:
            if sky and sky[-1][1] == b and sky[-1][0]+sky[-1][2] == a: sky[-1] = (sky[-1][0], b, sky[-1][2]+c)
            else: sky.append((a, b, c))
    return pos


def layout(parts, W, H, pad=4):
    """parts: dict v,uv,f,dens (плотность по вершинам или число). Новая развёртка uv2 в пикселях (y вниз) с разрезом вершин по островам.
    Возвращает список (vidx, faces, px) на часть."""
    R = []; boxes = []
    for pi, p in enumerate(parts):
        isl = islands(p['f'], len(p['v'])); u, isl = np.unique(isl, return_inverse=True)
        d = p.get('dens', 1.); d = np.full(len(p['v']), d, float) if np.isscalar(d) else d
        for k in range(len(u)):
            F = p['f'][isl == k]; vi, inv = np.unique(F, return_inverse=True); inv = inv.reshape(-1, 3)
            q = p['uv'][vi].copy(); x = p['v'][vi]
            a3 = np.linalg.norm(np.cross(x[inv[:, 1]]-x[inv[:, 0]], x[inv[:, 2]]-x[inv[:, 0]]), axis=1).sum()/2
            e1 = q[inv[:, 1]]-q[inv[:, 0]]; e2 = q[inv[:, 2]]-q[inv[:, 0]]
            a2 = np.abs(e1[:, 0]*e2[:, 1]-e1[:, 1]*e2[:, 0]).sum()/2
            if a2 < 1e-10:
                q = x[:, :2].copy(); a2 = max(np.ptp(q[:, 0])*np.ptp(q[:, 1]), 1e-9)
            q *= np.sqrt(a3/a2)*d[vi].mean(); q[:, 1] *= -1; q -= q.min(0)
            s = q.max(0)
            if s[1] > s[0]*1.02 and not p.get('norot'): q = np.stack([q[:, 1], s[0]-q[:, 0]], 1); s = q.max(0)  # ложим набок
            R.append((pi, vi, inv, q)); boxes.append(s)
    boxes = np.array(boxes); lo, hi = 50., 6000.
    for _ in range(26):
        mid = np.sqrt(lo*hi); sz = np.ceil(boxes*mid).astype(int)+1
        if pack(sz, W, H, pad) is None: hi = mid
        else: lo = mid
    sz = np.ceil(boxes*lo).astype(int)+1; pos = pack(sz, W, H, pad)
    out = [[[], [], [], 0] for _ in parts]
    for (pi, vi, inv, q), p in zip(R, pos):
        o = out[pi]; o[0].append(vi); o[1].append(inv+o[3]); o[2].append(q*lo+p+pad/2); o[3] += len(vi)
    return [(np.concatenate(o[0]), np.concatenate(o[1]).astype(np.int32), np.concatenate(o[2])) for o in out], lo


# ---------------------------------------------------------------- лучи
class Rays:
    S = 10.

    def __init__(self, v, f):
        from embreex import rtcore_scene as rs
        from embreex.mesh_construction import TriangleMesh
        self.s = rs.EmbreeScene(); self.f = f
        self.m = TriangleMesh(self.s, (v[f]*self.S).astype(np.float32))

    def hit(self, o, d, far=1e6):
        r = self.s.run((o*self.S).astype(np.float32), d.astype(np.float32), dists=np.full(len(o), far*self.S, np.float32), output=1)
        return r['primID'], r['u'], r['v'], r['tfar']/self.S

    def occluded(self, o, d, far):
        return self.s.run((o*self.S).astype(np.float32), d.astype(np.float32), dists=np.full(len(o), far*self.S, np.float32), query='OCCLUDED')


def hemi(n, seed=1):
    i = np.arange(n)+.5; r = np.sqrt(i/n); a = i*2.399963+seed
    return np.stack([r*np.cos(a), r*np.sin(a), np.sqrt(1-i/n)], 1)


def occlusion(v, n, scene, rays=64, far=.55, eps=.0015):
    t = np.where(np.abs(n[:, 1:2]) < .9, np.array([[0., 1, 0]]), np.array([[1., 0, 0]]))
    x = np.cross(t, n); x /= np.linalg.norm(x, axis=1, keepdims=True)+1e-9; y = np.cross(n, x)
    acc = np.zeros(len(v)); D = hemi(rays)
    for d in D:
        w = x*d[0]+y*d[1]+n*d[2]
        h = scene.hit(v+n*eps, w, far)
        acc += np.where(h[0] >= 0, np.clip(h[3]/far, 0, 1)**.7, 1.)
    return acc/rays


def fill(img, mask):
    """Растягивает края островов на пустоту."""
    i = ndimage.distance_transform_edt(~mask, return_distances=False, return_indices=True)
    return img[i[0], i[1]]


def fragmented(v, f):
    """Доля вершин, запертых швами развёртки."""
    i, m = drop_doubles(v); f = f.astype(np.int64); m = m.astype(np.int64)
    c, a = _csr(f, len(i), m); K = _kinds(f, _open(f, c, a, m), m, len(i), len(v)); u = np.unique(m[f]); return ((K[u] == 3).mean()+.5*(K[u] == 2).mean())


def charts(V, F, lim=.52):
    """Своя развёртка упрощённой сетки: куски растут, пока нормали близки, каждый кладётся на свою плоскость.
    Возвращает номер куска на треугольник и плоские координаты на угол (n,3,2)."""
    n = np.cross(V[F[:, 1]]-V[F[:, 0]], V[F[:, 2]]-V[F[:, 0]]); ar = np.linalg.norm(n, axis=1); n = n/np.maximum(ar, 1e-15)[:, None]
    ed = {}
    for t in range(len(F)):
        for k in range(3): ed.setdefault((min(F[t, k], F[t, (k+1) % 3]), max(F[t, k], F[t, (k+1) % 3])), []).append(t)
    nb = [[] for _ in F]
    for q in ed.values():
        for a in q:
            for b in q:
                if a != b: nb[a].append(b)
    lab = np.full(len(F), -1); c = 0; import heapq
    order = np.argsort(-ar)
    for s in order:
        if lab[s] >= 0: continue
        av = n[s]*ar[s]; h = [(0., int(s))]
        while h:
            d, t = heapq.heappop(h)
            if lab[t] >= 0: continue
            u = av/np.linalg.norm(av)
            if n[t]@u < lim: continue
            lab[t] = c; av = av+n[t]*ar[t]
            for b in nb[t]:
                if lab[b] < 0: heapq.heappush(h, (1-float(n[b]@u), b))
        c += 1
    # крошечные куски прилипают к соседям
    for _ in range(4):
        sz = np.bincount(lab, weights=ar, minlength=c); cn = np.bincount(lab, minlength=c); ch = False
        av = np.zeros((c, 3)); np.add.at(av, lab, n*ar[:, None]); av /= np.linalg.norm(av, axis=1, keepdims=True)+1e-12
        for t in range(len(F)):
            if cn[lab[t]] > 3: continue
            w = [(n[t]@av[lab[b]], lab[b]) for b in nb[t] if lab[b] != lab[t] and cn[lab[b]] > 3]
            if w and max(w)[0] > .12: lab[t] = max(w)[1]; ch = True
        if not ch: break
    _, lab = np.unique(lab, return_inverse=True); c = lab.max()+1
    av = np.zeros((c, 3)); np.add.at(av, lab, n*ar[:, None]); av /= np.linalg.norm(av, axis=1, keepdims=True)+1e-12
    up = np.where(np.abs(av[:, 1:2]) < .9, np.array([[0., 1, 0]]), np.array([[0., 0, 1]])); x = np.cross(up, av); x /= np.linalg.norm(x, axis=1, keepdims=True); y = np.cross(av, x)
    return lab, np.stack([(V[F]*x[lab][:, None]).sum(2), (V[F]*y[lab][:, None]).sum(2)], 2)
