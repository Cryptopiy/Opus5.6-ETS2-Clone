"""Движение людей: захват CMU (mocap.cs.cmu.edu) переносится на скелет из people_lib, чистится и режется на циклы.

  python tools/people_anim.py        -> work/people_out/clips.bin + clips.json
Стопы держатся на земле обратной кинематикой, у походки записана длина цикла, по ней игра ведёт фазу.
"""
import sys, json
sys.stdout.reconfigure(encoding='utf-8', line_buffering=True)
import numpy as np
from scipy.spatial.transform import Rotation as Ro, Slerp
from scipy.ndimage import gaussian_filter1d
from people_lib import *
CMU = ROOT/'work/dl_people/cmu'
OUTW = ROOT/'work/people_out'
OUTW.mkdir(exist_ok=True)
FPS = 30


def bvh(name):
    """Глобальные повороты и места суставов, кадр 0 это поза T."""
    L = (CMU/(name+'.bvh')).read_text('latin1').split('\n')
    J, par, off, ch, st = [], [], [], [], []; i = 0
    while 'MOTION' not in L[i]:
        s = L[i].split()
        if s and s[0] in ('ROOT', 'JOINT', 'End'):
            J.append(s[1] if s[0] != 'End' else 'End'); par.append(st[-1] if st else -1); off.append(None); ch.append([])
        elif s and s[0] == '{': st.append(len(J)-1)
        elif s and s[0] == '}': st.pop()
        elif s and s[0] == 'OFFSET': off[-1] = [float(x) for x in s[1:4]]
        elif s and s[0] == 'CHANNELS': ch[-1] = s[2:]
        i += 1
    dt = float(L[i+2].split()[-1]); D = np.array([[float(x) for x in l.split()] for l in L[i+3:] if l.strip()])
    step = 1/(FPS*dt); k = np.r_[0, 1+np.arange(0, len(D)-2, step)].astype(int); D = D[k]
    n = len(D); G = np.zeros((n, len(J), 3, 3)); P = np.zeros((n, len(J), 3)); c = 0
    for j in range(len(J)):
        R = np.tile(np.eye(3), (n, 1, 1)); t = np.tile(np.array(off[j]), (n, 1))
        for x in ch[j]:
            v = D[:, c]; c += 1
            if x.endswith('position'): t[:, 'XYZ'.index(x[0])] += v
            else: R = R@Ro.from_euler(x[0].lower(), v[:, None], degrees=True).as_matrix()
        p = par[j]
        if p < 0: G[:, j] = R; P[:, j] = t
        else: G[:, j] = G[:, p]@R; P[:, j] = P[:, p]+np.einsum('nij,nj->ni', G[:, p], t)
    return {a: k for k, a in reversed(list(enumerate(J)))}, G, P*.056444


def qmat(G): return Ro.from_matrix(G.reshape(-1, 3, 3)).as_quat().reshape(G.shape[:-2]+(4,))


def nlerp(A, B, k):
    """Среднее двух массивов матриц поворота."""
    a, b = qmat(A), qmat(B); s = np.sign((a*b).sum(-1, keepdims=True)); s[s == 0] = 1
    q = a*(1-k)+b*s*k; return Ro.from_quat((q/np.linalg.norm(q, axis=-1, keepdims=True)).reshape(-1, 4)).as_matrix().reshape(A.shape)


def smooth_rot(G, s):
    q = qmat(G); d = (q[1:]*q[:-1]).sum(-1); f = np.cumprod(np.where(d < 0, -1, 1), axis=0); q[1:] *= f[..., None]
    q = gaussian_filter1d(q, s, axis=0, mode='nearest'); q /= np.linalg.norm(q, axis=-1, keepdims=True)
    return Ro.from_quat(q.reshape(-1, 4)).as_matrix().reshape(G.shape)


# ---------------------------------------------------------------- эталонный скелет
class Ref:
    def __init__(s):
        v = shape(macro(.75, .56, .54, .5, .52, .6), {}); h, t = joints(v)
        k = 1.74/np.ptp(v[np.unique(base()['fv'][base()['g'] == 0])][:, 1]); G = relaxed(h, t); s.J = fk(h, G)*k
        bv = skin(v, bone_weights(), h, G, fk(h, G))*k
        y0 = bv[np.unique(base()['fv'][base()['g'] == 0])][:, 1].min()-.018  # подошва 18 мм
        s.J = s.J-np.array([s.J[0, 0], y0, s.J[0, 2]])
        s.O = np.array([s.J[i]-(s.J[PAR[i]] if PAR[i] >= 0 else 0) for i in range(NB)])
        a = s.J[BI['footL']]; s.sole = [np.array([.004, -a[1], -.052]), np.array([.012, -a[1], .142])]  # пятка, носок относительно лодыжки
        s.toe = s.J[BI['toeL']]-a
        hd = s.J[BI['head']]; e = (s.J[BI['eyeL']]+s.J[BI['eyeR']])/2; s.ear = e+[.078, -.030, -.085]-hd; s.mouth = e+[0, -.070, .005]-hd

    def fk(s, G, root):
        P = np.zeros(G.shape[:2]+(3,)); P[:, 0] = root
        for i in range(1, NB): P[:, i] = P[:, PAR[i]]+np.einsum('nij,j->ni', G[:, PAR[i]], s.O[i])
        return P


REF = Ref()
SRC = dict(hips=('Hips', 'Hips', 0), spine1=('Hips', 'LowerBack', .5), spine2=('Hips', 'LowerBack', 1), spine3=('LowerBack', 'Spine', 1), spine4=('Spine', 'Spine1', .5),
           spine5=('Spine', 'Spine1', 1), neck1=('Neck', 'Neck', 0), neck2=('Neck1', 'Neck1', 0), head=('Head', 'Head', 0))
for S, N in (('L', 'Left'), ('R', 'Right')):
    SRC.update({'clav'+S: (N+'Shoulder',)*2+(0,), 'arm'+S: (N+'Arm',)*2+(0,), 'fore'+S: (N+'ForeArm',)*2+(0,), 'hand'+S: (N+'Hand',)*2+(0,),
                'leg'+S: (N+'UpLeg',)*2+(0,), 'shin'+S: (N+'Leg',)*2+(0,), 'foot'+S: (N+'Foot',)*2+(0,), 'toe'+S: (N+'ToeBase',)*2+(0,)})
DIR = {}
for S, N in (('L', 'Left'), ('R', 'Right')):
    DIR.update({'arm'+S: ('fore'+S, N+'Arm', N+'ForeArm'), 'fore'+S: ('hand'+S, N+'ForeArm', N+'Hand'), 'leg'+S: ('shin'+S, N+'UpLeg', N+'Leg'), 'shin'+S: ('foot'+S, N+'Leg', N+'Foot')})


def retarget(name, a=None, b=None, sm=1.):
    J, G, P = bvh(name)
    T = np.linalg.inv(G[0]); g = G[1:]; p = P[1:]
    a = 0 if a is None else int(a*FPS); b = len(g) if b is None else int(b*FPS); g, p = g[a:b], p[a:b]; n = len(g)
    out = np.tile(np.eye(3), (n, NB, 1, 1))
    for k, (x, y, w) in SRC.items():
        D = g[:, J[x]]@T[J[x]]
        if w: D = nlerp(D, g[:, J[y]]@T[J[y]], w)
        if k in DIR:
            c, u, v = DIR[k]; D = D@between(REF.J[BI[c]]-REF.J[BI[k]], P[0, J[v]]-P[0, J[u]])
        elif k[:4] == 'hand': D = D@between(REF.J[BI['hand'+k[-1]]]-REF.J[BI['fore'+k[-1]]], np.array([1. if k[-1] == 'L' else -1., 0, 0]))
        out[:, BI[k]] = D
    out = smooth_rot(out, sm)
    for S in 'LR': out[:, BI['clav'+S]] = nlerp(out[:, BI['spine5']], out[:, BI['clav'+S]], .8)
    leg = np.linalg.norm(P[0, J['LeftUpLeg']]-P[0, J['LeftLeg']])+np.linalg.norm(P[0, J['LeftLeg']]-P[0, J['LeftFoot']])
    rl = np.linalg.norm(REF.O[BI['shinL']])+np.linalg.norm(REF.O[BI['footL']]); k = rl/leg
    root = gaussian_filter1d(p[:, J['Hips']]*k, sm, axis=0, mode='nearest')
    # центр таза у CMU выше начала бёдер, у нашего скелета своё смещение: берём середину бёдер
    hips = gaussian_filter1d((p[:, J['LeftUpLeg']]+p[:, J['RightUpLeg']])/2*k, sm, axis=0, mode='nearest')
    m = (REF.O[BI['legL']]+REF.O[BI['legR']])/2; root = hips-np.einsum('nij,j->ni', out[:, 0], m)
    return posture(finish(out)), root


def finish(G):
    """Пальцы и лицо едут за своими костями, предплечье делит поворот кисти."""
    for S in 'LR':
        F, H = G[:, BI['fore'+S]], G[:, BI['hand'+S]]
        # доля скручивания вокруг оси предплечья
        ax = REF.J[BI['hand'+S]]-REF.J[BI['fore'+S]]; ax /= np.linalg.norm(ax)
        q = qmat(np.swapaxes(F, 1, 2)@H); t = (q[:, :3]@ax); a = 2*np.arctan2(t, q[:, 3]); a = (a+np.pi) % (2*np.pi)-np.pi
        G[:, BI['twist'+S]] = F@Ro.from_rotvec(ax*(a*.6)[:, None]).as_matrix()
    for i, b in enumerate(BONES):
        n = b[0]
        if n[0] == 'f' and n[1].isdigit(): G[:, i] = G[:, PAR[i]]
        elif n in ('jaw', 'eyeL', 'eyeR', 'lidL', 'lidR'): G[:, i] = G[:, BI['head']]
    return G


def yaw_free(G, root, deg=None):
    """Разворачивает клип лицом к +Z."""
    f = G[:, 0, :, 2].mean(0) if deg is None else None
    a = np.arctan2(f[0], f[2]) if deg is None else np.radians(deg); R = rot([0, 1, 0], -a)
    return R@G, root@R.T


def posture(G, look=-3., lean=2.5, k=1.):
    """У актёров голова и спина записаны с постоянным наклоном от разметки: средний наклон приводится к живой стойке."""
    X = np.array([1., 0, 0]); fw = G[:, 0, :, 2]*[1, 0, 1]; fw = fw/np.maximum(np.linalg.norm(fw, axis=1, keepdims=True), 1e-6)
    up = REF.J[BI['neck1']]-REF.J[BI['spine2']]; u = np.einsum('nij,j->ni', G[:, BI['spine4']], up/np.linalg.norm(up)); cur = np.median(np.degrees(np.arctan2((u*fw).sum(1), u[:, 1]))); d = np.clip(lean-cur, -18, 18)*k
    w = dict(spine1=.15, spine2=.35, spine3=.6, spine4=.85, spine5=1.)
    R = lambda a, B: np.einsum('nij->nij', B)@rot(X, np.radians(a))
    arms = [b for b in BN if b[-1] in 'LR' and b[:3] in ('cla',)]
    for b, q in w.items(): G[:, BI[b]] = R(d*q, G[:, BI[b]])
    for b in arms: G[:, BI[b]] = R(d, G[:, BI[b]])
    g = G[:, BI['head'], :, 2]; h = np.median(np.degrees(np.arcsin(np.clip(-g[:, 1], -1, 1)))); e = np.clip(-look-h, -25, 25)*k
    for b, q in (('neck1', .25), ('neck2', .6), ('head', 1.)): G[:, BI[b]] = R(e*q, G[:, BI[b]])
    # завал головы набок от разметки убирается, поворот остаётся
    Y = np.arctan2(fw[:, 0], fw[:, 2]); Q = Ro.from_euler('y', -Y[:, None]).as_matrix()
    for b, kr in (('neck1', .7), ('neck2', .45), ('head', .3)):
        a = Ro.from_matrix(Q@G[:, BI[b]]).as_euler('YXZ'); a[:, 2] *= kr; a[:, 1] = np.clip(a[:, 1], -.45, .5); a[:, 0] = np.clip(a[:, 0], -1.05, 1.05); G[:, BI[b]] = np.swapaxes(Q, 1, 2)@Ro.from_euler('YXZ', a).as_matrix()
    return finish(G)


# ---------------------------------------------------------------- ноги
def leg_ik(G, P, S, want):
    """Лодыжка в точку want (n,3), поворот стопы не меняется, колено остаётся в своей плоскости."""
    l, s, f = BI['leg'+S], BI['shin'+S], BI['foot'+S]
    a, k, c = P[:, l], P[:, s], P[:, f]; L1 = np.linalg.norm(REF.O[s]); L2 = np.linalg.norm(REF.O[f])
    d = want-a; r = np.linalg.norm(d, axis=1); mx = (L1+L2)*.9985
    rr = np.minimum(r, mx); d = d/r[:, None]
    pole = k-(a+c)/2; fw = np.einsum('nij,j->ni', G[:, 0], np.array([0, 0, 1.]))*.04; pole = pole+fw; pole -= d*(pole*d).sum(1, keepdims=True); pole /= np.linalg.norm(pole, axis=1, keepdims=True)
    x = (rr**2+L1**2-L2**2)/(2*rr); y = np.sqrt(np.maximum(L1**2-x**2, 0)); K = a+d*x[:, None]+pole*y[:, None]; C = a+d*rr[:, None]
    for b, (o0, o1), (n0, n1) in ((l, (a, k), (a, K)), (s, (k, c), (K, C))):
        for i in range(len(G)): G[i, b] = between(o1[i]-o0[i], n1[i]-n0[i])@G[i, b]


def segs(m, mn=3):
    r = []; i = 0
    while i < len(m):
        if m[i]:
            j = i
            while j < len(m) and m[j]: j += 1
            if j-i >= mn: r.append((i, j))
            i = j
        else: i += 1
    return r


def plant(G, root, vthr=.32, hthr=.035, drop=True, flat=True):
    """Пятка и носок стоят на месте, пока касаются земли."""
    # подошва в опоре лежит плоско: постоянный перекос стопы от разметки убирается
    if flat:
        P = REF.fk(G, root)
        for S in 'LR':
            s = 1 if S == 'L' else -1; F, T = BI['foot'+S], BI['toe'+S]
            h, b = [P[:, F]+np.einsum('nij,j->ni', G[:, F], o*[s, 1, 1]) for o in REF.sole]; m = (h+b)/2; v = np.linalg.norm(np.gradient(gaussian_filter1d(m, 1, axis=0), axis=0), axis=1)*FPS
            k = v < max(.12, np.percentile(v, 22)); a = np.median(np.arcsin(np.clip((b[k, 1]-h[k, 1])/np.linalg.norm(REF.sole[1]-REF.sole[0]), -1, 1)))
            R = rot([1, 0, 0], np.clip(a, -.3, .3)); G[:, F] = G[:, F]@R; G[:, T] = G[:, T]@R
    P = REF.fk(G, root)
    pts = {}
    for S in 'LR':
        s = 1 if S == 'L' else -1
        pts[S] = [P[:, BI['foot'+S]]+np.einsum('nij,j->ni', G[:, BI['foot'+S]], o*[s, 1, 1]) for o in REF.sole]
    low = np.minimum.reduce([q[:, 1] for S in 'LR' for q in pts[S]])
    if drop: root = root-[0, np.percentile(low, 12), 0]; P = REF.fk(G, root)
    n = len(G); info = {}; aim_ = {}
    for S in 'LR':
        s = 1 if S == 'L' else -1; acc = np.zeros((n, 3)); w = np.zeros(n); con = []
        F = P[:, BI['foot'+S]]
        for o in REF.sole:
            q = F+np.einsum('nij,j->ni', G[:, BI['foot'+S]], o*[s, 1, 1]); v = np.linalg.norm(np.gradient(gaussian_filter1d(q, 1, axis=0), axis=0), axis=1)*FPS
            m = (v < vthr) & (q[:, 1] < hthr+np.percentile(q[:, 1], 8)); con.append(m)
            for a, b in segs(m):
                t = np.median(q[a:b], axis=0); t[1] = 0; e = np.minimum(1, np.minimum(np.arange(b-a)+1, np.arange(b-a)[::-1]+1)/3.)
                acc[a:b] += (t-q[a:b])*e[:, None]; w[a:b] += e
        k = np.nonzero(w > 0)[0]
        if not len(k): continue
        off = np.zeros((n, 3))
        for j in range(3): off[:, j] = np.interp(np.arange(n), k, acc[k, j]/w[k])
        off = gaussian_filter1d(off, .8, axis=0, mode='nearest')
        A = F+off
        # никакая точка подошвы не уходит под землю
        ly = np.minimum.reduce([(A+np.einsum('nij,j->ni', G[:, BI['foot'+S]], o*[s, 1, 1]))[:, 1] for o in REF.sole]); A[:, 1] += gaussian_filter1d(np.maximum(0, -ly), .7)
        aim_[S] = (A, np.interp(np.arange(n), k, np.ones(len(k)), left=1, right=1)*(w > 0)); info[S] = con
    # таз опускается ровно настолько, чтобы опорная нога доставала до земли
    from scipy.ndimage import maximum_filter1d
    L = (np.linalg.norm(REF.O[BI['shinL']])+np.linalg.norm(REF.O[BI['footL']]))*.9965; dn = np.zeros(n)
    for S, (A, on) in aim_.items():
        d = A-P[:, BI['leg'+S]]; dn = np.maximum(dn, np.maximum(0, -d[:, 1]-np.sqrt(np.maximum(L*L-d[:, 0]**2-d[:, 2]**2, 1e-4)))*(on > 0))
    dn = gaussian_filter1d(maximum_filter1d(dn, 5), 1.6); root = root-np.stack([dn*0, dn, dn*0], 1); P = REF.fk(G, root)
    for S, (A, on) in aim_.items(): leg_ik(G, P, S, A)
    return G, root, info


def loop(G, root, a, b, bl=10, lin=False):
    """Отрезок a..b, хвост плавно переходит в кадры перед началом."""
    g, r = G[a:b].copy(), root[a:b].copy(); n = b-a; bl = min(bl, a)
    if lin: r0 = root[a:b+1].copy()
    for i in range(bl):
        k = (i+1)/(bl+1); k = k*k*(3-2*k); j = n-bl+i; g[j] = nlerp(g[j], G[a-bl+i], k)
        d = root[a-bl+i]-(root[a]-root[b] if lin else 0); r[j] = r[j]*(1-k)+d*k
    return g, r


def best(G, root, lo, hi, a0=12, step=2, calm=1., steady=1.):
    """Отрезок с похожими концами. calm: штраф за суету и наклоны, steady: за развороты корпуса."""
    q = qmat(G)[:, [BI[k] for k in ('hips', 'spine4', 'head', 'armL', 'armR', 'foreL', 'foreR', 'handL', 'handR', 'legL', 'legR', 'shinL', 'shinR')]]; n = len(G); bs = None
    P = REF.fk(G, root); H = P[:, [BI['handL'], BI['handR'], BI['head']]]-P[:, :1]; F = P[:, [BI['footL'], BI['footR'], 0]]
    e = np.r_[0, np.linalg.norm(np.diff(gaussian_filter1d(P[:, [BI['handL'], BI['handR'], BI['head'], 0]], 2, axis=0), axis=0), axis=2).mean(1)*FPS]
    u = G[:, BI['spine4'], :, 1]; tl = np.degrees(np.arccos(np.clip(u[:, 1], -1, 1))); up = np.maximum(0, H[:, :2, 1].max(1)-.12)*6
    y = np.unwrap(np.arctan2(G[:, 0, 0, 2], G[:, 0, 2, 2])); C = lambda x: np.r_[0, np.cumsum(x)]; ce, ct, cy, c2 = C(e+up), C(np.maximum(tl-6, 0)), C(y), C(y*y)
    for a in range(a0, n-lo-3, step):
        b = np.arange(a+lo, min(n-3, a+hi), step)
        if not len(b): continue
        L = b-a; d = (1-np.abs((q[a]*q[b]).sum(-1))).sum(1)*8+(1-np.abs((q[a+2]*q[b+2]).sum(-1))).sum(1)*4+np.linalg.norm(F[a]-F[b], axis=2).sum(1)*3
        d = d+calm*((ce[b]-ce[a])/L*9+(ct[b]-ct[a])/L*.12)+steady*np.sqrt(np.maximum((c2[b]-c2[a])/L-((cy[b]-cy[a])/L)**2, 0))*6
        j = d.argmin()
        if bs is None or d[j] < bs[0]: bs = (d[j], a, b[j])
    return bs


def walk(name, a=None, b=None, sm=.9, vmin=.5, vmax=2.):
    G, root = retarget(name, a, b, sm)
    P = REF.fk(G, root); fw = gaussian_filter1d(G[:, 0, :, 2], 12, axis=0); fw[:, 1] = 0; fw /= np.linalg.norm(fw, axis=1, keepdims=True)
    d = gaussian_filter1d(((P[:, BI['footL']]-P[:, BI['footR']])*fw).sum(1), 1)
    st = [i for i in range(9, len(d)-9) if d[i] == d[i-5:i+6].max() and d[i] > .1]  # левая впереди: начало цикла
    bs = None; q = qmat(G)
    for i, x in enumerate(st):
        for y in st[i+1:i+2]:
            v = root[y]-root[x]; v[1] = 0; sp = np.linalg.norm(v)*FPS/(y-x)
            if not 24 <= y-x <= 50 or not vmin < sp < vmax or x < 10 or y+10 > len(G): continue
            h = v/np.linalg.norm(v); mid = root[(x+y)//2]-(root[x]+root[y])/2; bend = np.linalg.norm(np.cross(mid, h)[[1]])
            for yy in (y-1, y, y+1):
                e = (1-np.abs((q[x]*q[yy]).sum(-1))).sum()+abs(root[x, 1]-root[yy, 1])*2+np.linalg.norm(P[x, BI['footL']]-P[x, 0]-P[yy, BI['footL']]+P[yy, 0])+bend*3+(1-fw[x]@h)+(1-fw[y]@h)
                if bs is None or e < bs[0]: bs = (e, x, yy)
    if bs is None: print(name, 'нет цикла', len(st)); return None
    e, x, y = bs; v = root[y]-root[x]; w0 = max(0, x-22); w1 = min(len(G), y+22)
    G, root = yaw_free(G[w0:w1], root[w0:w1], np.degrees(np.arctan2(v[0], v[2]))); x -= w0; y -= w0
    G, root, _ = plant(G, root)
    stride = root[y, 2]-root[x, 2]; n = y-x
    # равномерная дорожка: из корня вычитается средняя скорость
    r = root.copy(); r[:, 2] -= root[x, 2]+stride*(np.arange(len(root))-x)/n; r[:, 0] -= np.interp(np.arange(len(root)), [x, y], [root[x, 0], root[y, 0]])
    g, r = loop(G, r, x, y, 7); r[:, 0] -= r[:, 0].mean(); r[:, 2] -= r[:, 2].mean()
    # после склейки стопы снова ставятся на бегущую дорожку: три цикла подряд, берём средний
    G3 = np.concatenate([g]*3); r3 = np.concatenate([r]*3); r3[:, 2] += stride*np.arange(3*n)/n; G3, r3, info = plant(G3, r3, drop=True, flat=False); r3[:, 2] -= stride*np.arange(3*n)/n
    g, r = G3[n:2*n], r3[n:2*n]
    slip = measure(g, r, stride)
    print(name, 'цикл', n, 'кадров, длина', round(stride, 3), 'м, скорость', round(stride*FPS/n, 2), 'м/с, ошибка склейки', round(e, 3), 'скольжение мм', slip)
    return dict(G=finish(g), root=r, stride=stride, loop=True)


def measure(g, r, stride):
    """Насколько опорная точка уходит от дорожки за время касания, мм."""
    n = len(g); P = REF.fk(g, r); out = []
    for S in 'LR':
        s = 1 if S == 'L' else -1
        for o in REF.sole:
            q = P[:, BI['foot'+S]]+np.einsum('nij,j->ni', g[:, BI['foot'+S]], o*[s, 1, 1]); q = np.concatenate([q, q]); q[:, 2] += stride*np.arange(2*n)/n
            v = np.linalg.norm(np.gradient(q, axis=0), axis=1)*FPS; m = (q[:, 1] < .012) & (v < .35)
            for a, b in segs(m, 4): out.append(np.linalg.norm(np.ptp(q[a+1:b-1], axis=0)[[0, 2]])*1000)
    return round(max(out), 1) if out else None


def still(name, a=None, b=None, lo=6., hi=14., sm=1.3, calm=1., steady=1.):
    G, root = retarget(name, a, b, sm); G, root = yaw_free(G, root); root = root-[root[:, 0].mean(), 0, root[:, 2].mean()]
    G, root, _ = plant(G, root, vthr=.22, hthr=.05)
    e, x, y = best(G, root, int(lo*FPS), int(hi*FPS), 14, 3, calm, steady); G, root = yaw_free(G, root, np.degrees(np.arctan2(*G[x:y, 0, [0, 2], 2].mean(0)))); g, r = loop(G, root, x, y, 12)
    G3 = np.concatenate([g]*3); r3 = np.concatenate([r]*3); n = len(g); G3, r3, _ = plant(G3, r3, vthr=.22, hthr=.05, drop=False, flat=False); g, r = G3[n:2*n], r3[n:2*n]
    P = REF.fk(g, r); m = (P[:, BI['footL']]+P[:, BI['footR']]).mean(0)/2; r = r-[m[0], 0, m[2]-.03]
    print(name, 'отрезок', round(x/FPS, 1), round(y/FPS, 1), 'ошибка', round(e, 3))
    return dict(G=finish(g), root=r, stride=0., loop=True)


# ---------------------------------------------------------------- руки: обратная кинематика и кисти
def frame_of(G, P, b, o): return P[:, BI[b]]+np.einsum('nij,j->ni', G[:, BI[b]], np.array(o))


def arm_ik(G, root, S, want, pole, hand=None, k=1.):
    """Запястье в точку want (n,3) или (3,), локоть к pole. hand: глобальный поворот кисти (n,3,3)."""
    P = REF.fk(G, root); n = len(G); want = np.broadcast_to(want, (n, 3)); pole = np.broadcast_to(np.array(pole, float), (n, 3))
    u, f, h = BI['arm'+S], BI['fore'+S], BI['hand'+S]; a, e, c = P[:, u], P[:, f], P[:, h]
    want = c*(1-k)+want*k; L1 = np.linalg.norm(REF.O[f]); L2 = np.linalg.norm(REF.O[BI['twist'+S]])+np.linalg.norm(REF.O[h]-0)
    L2 = np.linalg.norm(REF.J[h]-REF.J[f])
    d = want-a; r = np.linalg.norm(d, axis=1); rr = np.minimum(r, (L1+L2)*.995); d = d/r[:, None]
    q = pole-d*(pole*d).sum(1, keepdims=True); q /= np.linalg.norm(q, axis=1, keepdims=True)
    x = (rr**2+L1**2-L2**2)/(2*rr); y = np.sqrt(np.maximum(L1**2-x**2, 0)); E = a+d*x[:, None]+q*y[:, None]; C = a+d*rr[:, None]
    H = G[:, h].copy()
    fingers = [i for i, b in enumerate(BONES) if b[0][-1] == S and b[0][0] == 'f' and b[0][1].isdigit()]
    for i in range(n):
        A = between(e[i]-a[i], E[i]-a[i]); G[i, u] = A@G[i, u]
        B = between(A@(c[i]-e[i]), C[i]-E[i])@A; G[i, f] = B@G[i, f]
        G[i, h] = B@H[i] if hand is None else (hand if np.ndim(hand) == 2 else hand[i])
    for i in fingers: G[:, i] = G[:, h]
    return finish(G)


def aim(S, fingers, palm):
    """Глобальный поворот кисти: пальцы вдоль fingers, ладонь смотрит в palm."""
    h, f3, f2, f5 = (REF.J[BI[k+S]] for k in ('hand', 'f31', 'f21', 'f51')); s = 1 if S == 'L' else -1
    a = f3-h; a /= np.linalg.norm(a); p = np.cross(a, f5-f2)*-s; p -= a*(p@a); p /= np.linalg.norm(p)
    A = np.array(fingers, float); A /= np.linalg.norm(A); Q = np.array(palm, float); Q -= A*(Q@A); Q /= np.linalg.norm(Q)
    return np.stack([A, Q, np.cross(A, Q)], 1)@np.stack([a, p, np.cross(a, p)], 1).T


HANDS = dict(rest=[0, 0, 0, 0], fist=[52, 72, 46, 40], phone=[34, 44, 26, 14], wheel=[44, 58, 34, 32], stick=[50, 70, 46, 42], open=[-6, -12, -14, -6], loose=[10, 12, 8, 4], point=[8, 8, 4, 10])


def fingers(G, S, kind, k=1.):
    """Добавочный сгиб пальцев к покою: углы трёх фаланг и большого."""
    a = HANDS[kind]; s = 1 if S == 'L' else -1; ax = REF.J[BI['f51'+S]]-REF.J[BI['f21'+S]]; ax = ax/np.linalg.norm(ax)
    lng = REF.J[BI['f31'+S]]-REF.J[BI['hand'+S]]; lng /= np.linalg.norm(lng)
    H = G[:, BI['hand'+S]]
    for f in range(1, 6):
        t = np.eye(3)
        for j in range(1, 4):
            if f == 1: r = rot(lng, -s*np.radians(a[3]*(.7 if j == 1 else .2))*k)@rot(ax, s*np.radians(a[3]*[.3, .6, .7][j-1])*k)
            elif kind == 'point' and f == 2: r = rot(ax, s*np.radians([2, 4, 2][j-1])*k)
            elif kind == 'point': r = rot(ax, s*np.radians([48, 66, 40][j-1])*k)
            else: r = rot(ax, s*np.radians(a[j-1]*(1+.06*(f-3)))*k)
            t = t@r; G[:, BI[f'f{f}{j}{S}']] = H@t
    return G


def wobble(n, amp, seed, parts=2):
    """Замкнутое мелкое движение (n,3)."""
    r = np.random.default_rng(seed); t = np.arange(n)/n*2*np.pi; o = np.zeros((n, 3))
    for i in range(1, parts+3): o += np.sin(t[:, None]*i+r.uniform(0, 6.28, 3))*r.normal(0, 1, 3)/i
    return o*amp


def blink(n, seed, every=3.6):
    """Кривая век 0..1."""
    r = np.random.default_rng(seed); b = np.zeros(n); t = r.uniform(.5, 2.)*FPS
    while t < n-6:
        i = int(t); b[i:i+5] = np.maximum(b[i:i+5], [.55, 1., .85, .45, .15]); t += r.uniform(.45, 1.6)*every*FPS
    return b


def face(c, seed, talk=0., gaze=.10, every=3.6):
    G = c['G']; n = len(G); H = G[:, BI['head']]; r = np.random.default_rng(seed)
    b = blink(n, seed, every); X = np.array([1., 0, 0])
    lid = Ro.from_rotvec(np.outer(b*np.radians(24), X)).as_matrix(); G[:, BI['lidL']] = H@lid; G[:, BI['lidR']] = H@lid
    # взгляд скачками
    e = np.zeros((n, 2)); t = 0; cur = np.zeros(2)
    while t < n:
        d = int(r.uniform(.6, 2.4)*FPS); e[t:t+d] = cur; cur = r.normal(0, gaze, 2)*[1, .45] if t+d < n-FPS else np.zeros(2); t += d
    e = gaussian_filter1d(e, .8, axis=0, mode='nearest'); R = Ro.from_euler('yx', e).as_matrix()
    for k in ('eyeL', 'eyeR'): G[:, BI[k]] = H@R
    if talk:
        t = np.arange(n)/FPS; q = np.zeros(n)
        for f in (2.1, 3.3, 4.7): f = np.round(f*n/FPS)/(n/FPS); q += np.sin(2*np.pi*f*t+r.uniform(0, 6))*r.uniform(.5, 1)
        en = np.clip(np.sin(2*np.pi*np.round(.32*n/FPS)/(n/FPS)*t+r.uniform(0, 6))*1.4+.5, 0, 1); j = np.clip(q*.5+.35, 0, 1)*en*talk
        G[:, BI['jaw']] = H@Ro.from_rotvec(np.outer(j*np.radians(9), X)).as_matrix()
    return c


def rel(P, b, G, o): return P[:, BI[b]]+np.einsum('nij,j->ni', G[:, BI[b]], np.array(o, float))


def lean(c, a, look=-4.):
    c['G'] = posture(c['G'], look, a); return c


def seat(n, tors=-2., look=-3., knee=78., thigh=10., out=8., drop=0.):
    """Спокойная посадка: таз в нуле, бёдра вперёд, голени вниз."""
    G = np.tile(np.eye(3), (n, NB, 1, 1)); X = np.array([1., 0, 0]); br = wobble(n, 1., 77)
    for b, k in (('hips', -.8), ('spine1', .1), ('spine2', .4), ('spine3', .7), ('spine4', .9), ('spine5', 1.), ('neck1', 1.), ('neck2', .7), ('head', 0.)):
        G[:, BI[b]] = Ro.from_euler('yxz', np.stack([br[:, 0]*.6*max(k, 0), np.full(n, tors*k if b != 'head' else -look)+br[:, 1]*.7*max(k, 0), br[:, 2]*.5*max(k, 0)], 1), degrees=True).as_matrix()
    for S, s in (('L', 1), ('R', -1)):
        G[:, BI['clav'+S]] = G[:, BI['spine5']]; G[:, BI['arm'+S]] = G[:, BI['spine5']]; G[:, BI['fore'+S]] = G[:, BI['spine5']]; G[:, BI['hand'+S]] = G[:, BI['spine5']]
        L = REF.O[BI['shin'+S]]; K = REF.O[BI['foot'+S]]; t = np.radians(thigh); o = np.radians(out)
        A = between(L, np.array([s*np.sin(o), np.sin(t), np.cos(t)])); k = np.radians(knee); B = between(K, np.array([s*.10, -np.sin(k), np.cos(k)]))
        G[:, BI['leg'+S]] = A; G[:, BI['shin'+S]] = B; G[:, BI['foot'+S]] = rot([0, 1, 0], s*np.radians(10))@rot(X, np.radians(-14)); G[:, BI['toe'+S]] = G[:, BI['foot'+S]]
    return finish(G), np.zeros((n, 3))+[0, REF.J[0, 1], 0]


def at_wheel(G, root, c, r, tiltw, turn=0., grip=(100., -100.)):
    """Кисти на ободе. c центр руля от таза, tiltw наклон плоскости руля от вертикали, turn поворот руля (n,) рад."""
    n = len(G); turn = np.broadcast_to(turn, (n,)); N = np.array([0, np.sin(tiltw), -np.cos(tiltw)]); U = np.array([0, np.cos(tiltw), np.sin(tiltw)]); X = np.array([1., 0, 0])  # N смотрит на водителя
    for S, s, g in (('L', 1, 72.), ('R', -1, -72.)):
        a = np.radians(g)+turn; d = np.sin(a)[:, None]*X+np.cos(a)[:, None]*U; t = np.cos(a)[:, None]*X-np.sin(a)[:, None]*U  # d от центра к ободу, t вдоль обода
        rim = root+c+d*r; f = np.zeros((n, 3, 3)); w = np.zeros((n, 3))
        for i in range(n):
            up = -t[i]*s; fg = N*-.62+up*.55-d[i]*.38; pal = -d[i]*.80-N*.45; f[i] = aim(S, fg, pal)
            w[i] = rim[i]-f[i]@(REF.J[BI['f31'+S]]-REF.J[BI['hand'+S]])*.86-pal/np.linalg.norm(pal)*.030
        G = arm_ik(G, root, S, w, [s*.75, -.85, -.10], f)
    return G


def build():
    C = {}
    def add(k, c, seed, **f):
        if c is None: return
        for S in 'LR': fingers(c['G'], S, c.get('hand'+S, 'rest'))
        C[k] = face(c, seed, **f)
    add('walk', walk('07_01'), 1); add('walk2', walk('07_03'), 2); add('walk_f', walk('91_29'), 3); add('walk_t', walk('105_02'), 4)
    c = lean(walk('91_34'), 8., -7.); add('walk_old', c, 5)
    A = ('77_02', None, None, 5, 9); D = ('113_21', None, None, 6, 13); E = ('111_28', None, None, 5, 13)
    add('idle', still(*A), 11); add('idle2', still(*D), 12); add('idle_f', still(*E), 13); add('idle_old', lean(still(*A), 8., -6.), 14); add('idle_t', still('137_19', None, None, 5, 9), 15)
    add('talk', still('19_08', None, None, 6, 13, calm=.35), 21, talk=1.); add('talk2', still('18_08', None, None, 7, 13, calm=.4), 22, talk=.35)
    # телефон: трубка у правого уха
    c = still(*A); G, r = c['G'], c['root']; P = REF.fk(G, r); H = G[:, BI['head']]; n = len(G)
    ear = P[:, BI['head']]+np.einsum('nij,j->ni', H, REF.ear*[-1, 1, 1])
    w = ear+np.einsum('nij,j->ni', H, np.array([-.030, -.105, .075]))+wobble(n, .003, 5); hd = H@aim('R', [.18, .93, -.42], [.96, .0, -.12])
    c['G'] = tilt(arm_ik(G, r, 'R', w, [-.38, -1., .22], hd), -6); c['handR'] = 'phone'; add('phone', c, 31, talk=1.)
    # рация у рта в левой руке
    c = still(*D); G, r = c['G'], c['root']; P = REF.fk(G, r); H = G[:, BI['head']]; n = len(G)
    w = P[:, BI['head']]+np.einsum('nij,j->ni', H, REF.mouth+[.040, -.115, .100])+wobble(n, .004, 7)
    hd = H@aim('L', [-.30, .92, -.10], [-.35, -.1, -.93]); c['G'] = arm_ik(G, r, 'L', w, [.30, -1., .25], hd); c['handL'] = 'phone'; add('radio', c, 32, talk=1.)
    # регулировщик: захват, жезл в правой руке
    for k, f in (('wave', '13_26'), ('wave2', '13_27')):
        c = still(f, 2, None, 4, 12, calm=-.12, steady=2.); c['handR'] = 'stick'; c['handL'] = 'open'; add(k, c, 33)
    # большие пальцы за ремнём
    c = still(*E); c = still(*A); G, r = c['G'], c['root']; P = REF.fk(G, r); n = len(G)
    for S, s in (('L', 1), ('R', -1)):
        w = P[:, 0]+np.einsum('nij,j->ni', G[:, BI['spine1']], np.array([s*.165, .070, .140]))+wobble(n, .002, 9+s)
        G = arm_ik(G, r, S, w, [s*.9, -.35, -.35], G[:, BI['spine1']]@aim(S, [-s*.72, -.62, .12], [-s*.1, -.35, -.93])); c['hand'+S] = 'loose'
    c['G'] = G; add('guard', c, 34)
    # на скамье: ладони на бёдрах
    n = 240; G, r = seat(n, tors=-6., look=-4., knee=84., thigh=2., out=9.); r = r*0+[0, .565, 0]; r += wobble(n, .002, 3)*[1, 0, 1]
    yw = gaussian_filter1d(np.interp(np.arange(n), [0, 50, 80, 150, 175, 240], [0, 0, 28, 28, 0, 0]), 9, mode='wrap')
    for b, k in (('neck1', .3), ('neck2', .6), ('head', 1.), ('spine5', .12)): G[:, BI[b]] = Ro.from_euler('y', (yw*k)[:, None], degrees=True).as_matrix()@G[:, BI[b]]
    P = REF.fk(G, r)
    for S, s, z in (('L', 1, .47), ('R', -1, .39)): G[:, BI['foot'+S]] = G[:, BI['toe'+S]] = rot([0, 1, 0], s*np.radians(12)); leg_ik(G, P, S, np.tile([s*.135, REF.J[BI['footL'], 1], z], (n, 1)))
    P = REF.fk(G, r)
    for S, s in (('L', 1), ('R', -1)):
        w = P[:, BI['leg'+S]]*.40+P[:, BI['shin'+S]]*.60+[s*-.02, .085, -.02]; G = arm_ik(G, r, S, w, [s*.8, -.6, -.4], aim(S, [-s*.30, -.12, .95], [0, -1, -.1]))
    add('sit', dict(G=finish(G), root=r, stride=0.), 41)
    # руль тягача: время клипа 0..2 это поворот руля от -90 до +90 градусов
    n = 61; G, r = seat(n, tors=-3., look=-2., knee=64., thigh=9., out=9.); a = np.linspace(-np.pi/2, np.pi/2, n)
    G = at_wheel(G, r, np.array([0, .36, .47]), .215, np.radians(42), a); c = dict(G=G, root=r, stride=0., handL='wheel', handR='wheel'); add('steer', c, 42, gaze=0.)
    G, r = seat(8, tors=-14., look=-2., knee=38., thigh=16., out=9.); G = at_wheel(G, r, np.array([0, .33, .46]), .185, np.radians(24)); add('car', dict(G=G, root=r, stride=0., handL='wheel', handR='wheel'), 43, gaze=0.)
    return C


def tilt(G, a):
    """Наклон головы вбок, градусы."""
    for b, k in (('neck1', .3), ('neck2', .6), ('head', 1.)):
        G[:, BI[b]] = G[:, BI[b]]@rot([0, 0, 1], np.radians(-a*k))
    return finish(G)


def export(C):
    at = 0; m = dict(fps=FPS, hips=float(REF.J[0, 1]), joints=REF.J.tolist(), bones=BN, clips={}); D = []
    for k, c in C.items():
        G = c['G']; n = len(G); L = G.copy()
        for i in range(1, NB): L[:, i] = np.swapaxes(G[:, PAR[i]], 1, 2)@G[:, i]
        q = qmat(L)
        for i in range(1, n): q[i] *= np.where((q[i]*q[i-1]).sum(-1, keepdims=True) < 0, -1, 1)
        a = np.concatenate([c['root'], q.reshape(n, -1)], 1).astype('<f4'); D.append(a.tobytes())
        m['clips'][k] = dict(frames=n, at=at, stride=float(c['stride']), length=n/FPS); at += a.size
    (OUTW/'clips.bin').write_bytes(b''.join(D)); (OUTW/'clips.json').write_text(json.dumps(m)); print('клипов', len(C), 'секунд', round(sum(c['length'] for c in m['clips'].values()), 1), 'МБ', round(at*4/1e6, 1))


if __name__ == '__main__':
    export(build())
