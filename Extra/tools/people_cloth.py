"""Складки: сетка одежды дробится до ~1 см и оседает под весом на теле (XPBD, свой код на numba)."""
import numpy as np
from people_lib import njit, normals, drop_doubles
from scipy.spatial import cKDTree


def refine(v, f, attrs, edge):
    """Дробит рёбра длиннее edge пополам (до 3 проходов). attrs: список массивов по вершинам."""
    for _ in range(4):
        e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]])
        es = np.sort(e, 1); u, inv = np.unique(es, axis=0, return_inverse=True); inv = inv.reshape(-1)
        L = np.linalg.norm(v[u[:, 0]]-v[u[:, 1]], axis=1)
        cut = L > edge*1.35
        if not cut.any(): break
        mid = np.full(len(u), -1); mid[cut] = len(v)+np.arange(cut.sum())
        # середина ребра ложится на гладкую поверхность, грани исходника не видны
        wi, wm = drop_doubles(v); nn = normals(v[wi], wm[f])[wm]; A, B = u[cut].T; q = (v[A]+v[B])/2
        ok = ((nn[A]*nn[B]).sum(1) > .55)[:, None]*.72
        pa = q-nn[A]*((q-v[A])*nn[A]).sum(1, keepdims=True); pb = q-nn[B]*((q-v[B])*nn[B]).sum(1, keepdims=True)
        v = np.concatenate([v, q*(1-ok)+(pa+pb)/2*ok])
        attrs = [np.concatenate([a, a[u[cut]].mean(1)]) for a in attrs]
        n = len(f); m = mid[inv].reshape(3, n).T  # m[:,0] середина 01, 1: 12, 2: 20
        k = (m >= 0).sum(1); out = [f[k == 0]]
        a = k == 3
        F, M = f[a], m[a]
        out += [np.stack(x, 1) for x in ((F[:, 0], M[:, 0], M[:, 2]), (M[:, 0], F[:, 1], M[:, 1]), (M[:, 2], M[:, 1], F[:, 2]), (M[:, 0], M[:, 1], M[:, 2]))]
        for i in range(3):
            j, l = (i+1) % 3, (i+2) % 3
            a = (k == 1) & (m[:, i] >= 0); F, M = f[a], m[a]
            out += [np.stack((F[:, i], M[:, i], F[:, l]), 1), np.stack((M[:, i], F[:, j], F[:, l]), 1)]
            a = (k == 2) & (m[:, i] < 0); F, M = f[a], m[a]  # целое ребро i-j, вершина l
            out += [np.stack((F[:, l], M[:, l], M[:, j]), 1), np.stack((M[:, l], F[:, i], F[:, j]), 1), np.stack((M[:, l], F[:, j], M[:, j]), 1)]
        f = np.concatenate(out).astype(np.int32)
    return v, f, attrs


@njit(cache=True)
def solve(x, xp, inv, e, L, ke, b, Lb, kb, it, near, nrm, off, mu):
    for _ in range(it):
        for q in range(e.shape[0]):
            i, j = e[q, 0], e[q, 1]
            w = inv[i]+inv[j]
            if w == 0: continue
            d0 = x[i, 0]-x[j, 0]; d1 = x[i, 1]-x[j, 1]; d2 = x[i, 2]-x[j, 2]
            l = np.sqrt(d0*d0+d1*d1+d2*d2)+1e-12
            s = (l-L[q])/l/w*(ke if l > L[q] else ke*.75)
            x[i, 0] -= inv[i]*s*d0; x[i, 1] -= inv[i]*s*d1; x[i, 2] -= inv[i]*s*d2
            x[j, 0] += inv[j]*s*d0; x[j, 1] += inv[j]*s*d1; x[j, 2] += inv[j]*s*d2
        for q in range(b.shape[0]):
            i, j = b[q, 0], b[q, 1]
            w = inv[i]+inv[j]
            if w == 0: continue
            d0 = x[i, 0]-x[j, 0]; d1 = x[i, 1]-x[j, 1]; d2 = x[i, 2]-x[j, 2]
            l = np.sqrt(d0*d0+d1*d1+d2*d2)+1e-12
            s = (l-Lb[q])/l/w*kb[q]
            x[i, 0] -= inv[i]*s*d0; x[i, 1] -= inv[i]*s*d1; x[i, 2] -= inv[i]*s*d2
            x[j, 0] += inv[j]*s*d0; x[j, 1] += inv[j]*s*d1; x[j, 2] += inv[j]*s*d2
        for i in range(x.shape[0]):
            if inv[i] == 0: continue
            d = (x[i, 0]-near[i, 0])*nrm[i, 0]+(x[i, 1]-near[i, 1])*nrm[i, 1]+(x[i, 2]-near[i, 2])*nrm[i, 2]-off[i]
            if d < 0:
                for k in range(3): x[i, k] -= d*nrm[i, k]
                # трение
                t0 = x[i, 0]-xp[i, 0]; t1 = x[i, 1]-xp[i, 1]; t2 = x[i, 2]-xp[i, 2]
                p = t0*nrm[i, 0]+t1*nrm[i, 1]+t2*nrm[i, 2]
                x[i, 0] -= mu*(t0-p*nrm[i, 0]); x[i, 1] -= mu*(t1-p*nrm[i, 1]); x[i, 2] -= mu*(t2-p*nrm[i, 2])


def comps(f, n):
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]]])
    return connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False)[1]


def drape(v, f, body, bodyn, slack, axis, along=1., around=.35, hold=.03, pin=None, steps=70, it=14, kb=.12, mu=.15, grav=4., seed=0, small=250, mingap=None, follow=.16, stitch=.009):
    """v,f в метрах, склеенная сетка. slack (n,) избыток длины, axis (n,3) ось конечности: складки ложатся поперёк неё.
    hold: мягкое удержание на исходном месте, даёт шаг складок и не даёт ткани уползти. Мелкие детали едут за основной тканью."""
    c = comps(f, len(v)); q = np.bincount(c); big = q[c] >= max(small, q.max()*follow)
    vi = np.nonzero(big)[0]; mp = np.full(len(v), -1); mp[vi] = np.arange(len(vi)); full = v
    f = mp[f[big[f[:, 0]]]]; v = v[vi]; slack = slack[vi]; axis = axis[vi]
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); o = np.concatenate([f[:, 2], f[:, 0], f[:, 1]])
    s = np.sort(e, 1); r = np.lexsort((s[:, 1], s[:, 0])); s = s[r]; o = o[r]
    same = (s[1:] == s[:-1]).all(1)
    b = np.stack([o[1:][same], o[:-1][same]], 1); b = b[b[:, 0] != b[:, 1]]
    e = np.unique(s, axis=0)
    rng = np.random.default_rng(seed); rng.shuffle(e); rng.shuffle(b)
    # неровность: избыток гуляет пятнами, ось складок местами косая
    p1 = rng.uniform(0, 6.28, (7, 1)); f1 = rng.normal(0, 16, (7, 3)); m1 = np.sin(v@f1.T+p1.T).sum(1)/2.6
    p2 = rng.uniform(0, 6.28, (7, 1)); f2 = rng.normal(0, 9, (7, 3)); m2 = np.sin(v@f2.T+p2.T).sum(1)/2.6
    slack = slack*np.clip(1+.75*m1, .1, 2.4)
    nv = normals(v, f); axis = axis+np.cross(nv, axis)*np.clip(m2, -1.2, 1.2)[:, None]*.75
    def rest(q):
        d = v[q[:, 0]]-v[q[:, 1]]; l = np.linalg.norm(d, axis=1)+1e-12
        a = axis[q].mean(1); a /= np.linalg.norm(a, axis=1, keepdims=True)+1e-9
        k = ((d/l[:, None]*a).sum(1))**2
        return l*(1+slack[q].mean(1)*(along*k+around*(1-k)))
    L, Lb = rest(e), rest(b)
    # края соседних деталей сшиты: молния, наколенник, манжета не расходятся
    cc = comps(f, len(v)); key = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1); uq, ct = np.unique(key, axis=0, return_counts=True); rim = np.unique(uq[ct == 1])
    if cc.max() > 0 and len(rim):
        d8, j8 = cKDTree(v).query(v[rim], k=24, distance_upper_bound=stitch); ok8 = np.isfinite(d8) & (cc[np.minimum(j8, len(v)-1)] != cc[rim][:, None]); h8 = ok8.any(1); a8 = ok8.argmax(1)
        se = np.stack([rim[h8], j8[h8, a8[h8]]], 1); se = np.unique(np.sort(se, 1), axis=0)
        e = np.concatenate([e]+[se]*3); L = np.concatenate([L]+[np.linalg.norm(v[se[:, 0]]-v[se[:, 1]], axis=1)]*3)
    T = cKDTree(body)
    d, i = T.query(v)
    sd = ((v-body[i])*bodyn[i]).sum(1)
    off = np.clip(sd*.6, .002 if mingap is None else mingap[i], .03)
    inv = np.ones(len(v))
    if pin is not None: inv[pin[vi]] = 0
    # мелкий плавный шум задаёт, куда ткань выпучится
    ph = rng.uniform(0, 6.28, (6, 1)); fr = rng.normal(0, 55, (6, 3))
    nz = np.sin(v@fr.T+ph.T).sum(1)*.0010
    n = normals(v, f)
    x = v+n*(nz*np.clip(slack*18, 0, 1.5)*inv)[:, None]; vel = np.zeros_like(x); g = np.array([0, -grav, 0]); dt = 1/60.
    e = e.astype(np.int64); b = b.astype(np.int64); kbv = np.full(len(b), kb)
    for st in range(steps):
        xp = x.copy(); vel += g*dt
        q = x+vel*dt*inv[:, None]
        q += (v-q)*hold*inv[:, None]
        if st % 2 == 0:
            _, i = T.query(q, workers=8); near = body[i]; nrm = bodyn[i]
        solve(q, xp, inv, e, L, .9, b, Lb, kbv, it, near, nrm, off, mu)
        vel = (q-xp)/dt*(.95 if st < steps*.6 else .8)
        sp = np.linalg.norm(vel, axis=1, keepdims=True); vel *= np.minimum(1, 1./np.maximum(sp, 1e-9))
        x = q
    x = smooth(x, f, 1)
    out = full.copy(); out[vi] = x
    r = np.nonzero(~big)[0]
    if len(r):
        # каждая мелкая деталь едет целиком
        d, i = cKDTree(v).query(full[r], k=6); w = 1/(d+.002); w /= w.sum(1, keepdims=True)
        mv = ((x-v)[i]*w[:, :, None]).sum(1)
        for k in np.unique(c[r]):
            q = c[r] == k; ext = np.ptp(full[r][q], axis=0).max()
            if ext < .05: out[r[q]] += mv[q].mean(0)
            else:
                e_, w_ = cKDTree(full[r[q]]).query(full[r[q]], k=min(40, q.sum())); out[r[q]] += mv[q][w_].mean(1)
    return out


def smooth(v, f, n=1, k=.5):
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]])
    c = np.bincount(e[:, 0], minlength=len(v))[:, None]
    for i in range(n):
        for w in (k, -k*1.04):
            s = np.zeros_like(v); np.add.at(s, e[:, 0], v[e[:, 1]])
            v = v+(s/np.maximum(c, 1)-v)*w
    return v


def trim_edge(v, f, n=10):
    """Сглаживает срезанный край вдоль него самого."""
    key = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); sk = np.sort(key, 1); uq, ct = np.unique(sk, axis=0, return_counts=True); e = uq[ct == 1]
    a = np.concatenate([e[:, 0], e[:, 1]]); b = np.concatenate([e[:, 1], e[:, 0]]); c = np.bincount(a, minlength=len(v)); m = c == 2; v = v.copy()
    for _ in range(n):
        q = np.zeros_like(v); np.add.at(q, a, v[b]); v[m] = v[m]*.5+q[m]/2*.5
    return v
