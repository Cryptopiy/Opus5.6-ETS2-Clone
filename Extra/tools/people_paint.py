"""Раскраска и свои детали: кожа, глаза, жилеты, форма, каски, фуражка, рация."""
import numpy as np
from functools import lru_cache
from PIL import Image, ImageDraw, ImageFont
from people_lib import njit, prange, BI, NB, normals, drop_doubles
from people_mesh import Rays


class Ctx:
    def __init__(s, **k): s.__dict__.update(k)


def hexc(h): return np.array([int(h[i:i+2], 16)/255 for i in (0, 2, 4)])


def lum(c): return c@np.array([.3, .59, .11])


def ss(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)


@njit(cache=True, parallel=True)
def noise(p, f, seed):
    """Плавный шум 0..1 в точках p (n,3)."""
    out = np.empty(p.shape[0])
    def_ = 0
    for i in prange(p.shape[0]):
        x = p[i, 0]*f+seed*17.31; y = p[i, 1]*f+seed*5.77; z = p[i, 2]*f+seed*9.13
        a = np.floor(x); b = np.floor(y); c = np.floor(z); u = x-a; v = y-b; w = z-c
        u = u*u*(3-2*u); v = v*v*(3-2*v); w = w*w*(3-2*w); s = 0.
        for k in range(8):
            q = np.sin((a+(k & 1))*127.1+(b+(k >> 1 & 1))*311.7+(c+(k >> 2))*74.7)*43758.5453
            s += (q-np.floor(q))*(u if k & 1 else 1-u)*(v if k >> 1 & 1 else 1-v)*(w if k >> 2 else 1-w)
        out[i] = s
    return out


def fbm(p, f, seed=0, o=3):
    s = 0; a = .5; t = 0
    for i in range(o): s = s+noise(p, f*2.03**i, seed+i*3)*a; t += a; a *= .5
    return s/t


def tint(rgb, color, k=1., gamma=1., mid=None):
    """Перекраска ткани с сохранением рисунка."""
    l = lum(rgb); m = np.median(l) if mid is None else mid
    c = hexc(color)*np.power(np.clip(l/max(m, .02), .05, 3.), gamma)[:, None]
    return rgb*(1-k)+c*k


# ---------------------------------------------------------------- кожа и глаза
def paint_skin(c):
    o = c.person.c; e = c.eye; q = c.p-e
    head = c.wt(['head', 'jaw', 'eyeL', 'eyeR', 'lidL', 'lidR'])
    rgb = c.rgb; l = lum(rgb)[:, None]
    rgb = l+(rgb-l)*o.get('sat', .92)
    rgb = rgb*np.array(o.get('tone', (1., 1., 1.)))
    lip = ss(1.45, 1.75, rgb[:, 0]/np.maximum(rgb[:, 1], .02))*np.exp(-(q[:, 0]/.032)**2-((q[:, 1]+.068)/.016)**2)*(q[:, 2] > 0)
    if 'lips' in o: rgb = rgb*(1-lip[:, None]*.6)+hexc(o['lips'])*lip[:, None]*.6*(l/.5)
    # румянец: щёки, нос, уши, костяшки
    n1 = fbm(c.p, 60, 2)
    ch = np.exp(-((np.abs(q[:, 0])-.036)/.020)**2-((q[:, 1]+.038)/.020)**2)*(q[:, 2] > -.02)+.8*np.exp(-(q[:, 0]/.013)**2-((q[:, 1]+.038)/.012)**2)*(q[:, 2] > 0)
    ear = ss(.064, .074, np.abs(q[:, 0]))*(np.abs(q[:, 1]+.02) < .05)*head*.7
    hand = (1-head)*np.clip(c.wt([f'f{i}{j}{S}' for i in range(1, 6) for j in (1, 2, 3) for S in 'LR']), 0, 1)*.5
    k = (np.clip(ch, 0, 1)*o.get('blush', .5)*.62+ear*.45+hand*.4)*(.5+n1)
    rgb = rgb*(1-np.outer(k, [.0, .16, .14]))
    rgb = rgb*(1+(fbm(c.p, 220, 5)-.5)*.10)[:, None]
    # щетина
    st = o.get('stubble', 0)
    if st:
        m = ss(-.036, -.052, q[:, 1])*ss(-.150, -.125, q[:, 1])*ss(-.085, -.055, q[:, 2])*head
        m *= 1-np.clip(lip*1.6, 0, 1); m *= 1-.85*np.exp(-((np.abs(q[:, 0])-.040)/.020)**2-((q[:, 1]+.050)/.018)**2)
        d = .55+.45*ss(.35, .62, noise(c.p, 1500, 3)); m = np.clip(m*st*d*(.7+.6*fbm(c.p, 40, 8)), 0, .92)
        rgb = rgb*(1-m[:, None])+hexc(o.get('beardcol', '3a302a'))*m[:, None]
    mo = o.get('moustache', 0)
    if mo:
        w = np.abs(q[:, 0]); m = ss(.031, .024, w)*ss(-.066-.25*w, -.061-.25*w, q[:, 1])*ss(-.0475, -.052, q[:, 1])*(q[:, 2] > 0)*(1-np.clip(lip*2, 0, 1))
        m = np.clip(m*(.55+.75*noise(c.p*[2.6, .5, 1.], 900, 5)), 0, 1)*mo; rgb = rgb*(1-m[:, None])+hexc(o.get('beardcol', '3a302a'))*(.8+.35*noise(c.p*[2.6, .5, 1.], 700, 9))[:, None]*m[:, None]
    # возрастные пятна
    if o.get('spots'):
        m = ss(.70, .78, noise(c.p, 170, 11))*o['spots']; rgb = rgb*(1-np.outer(m, [.18, .30, .36]))
    b = c.brow; a = np.clip(b[:, 3]*o.get('browk', 1.), 0, 1)[:, None]
    rgb = rgb*(1-a)+hexc(o.get('browcol', o.get('haircol', '3a2a1e')))*(.5+lum(b[:, :3])[:, None]*1.1)*a
    # короткие волоски у линии роста
    h = c.hairk*ss(.30, .62, .45*c.hairk+.55*noise(c.p*[1.7, .8, 1.7], 700, 6)+.12); h = h*o.get('fuzz', .92)
    rgb = rgb*(1-h[:, None])+hexc(o.get('haircol', '3a2a1e'))*(.55+.6*noise(c.p, 900, 7))[:, None]*h[:, None]
    c.rgb = rgb
    c.rough = np.clip(.52-.10*np.exp(-(q[:, 0]/.03)**2)*(q[:, 2] > .0)*head-.16*lip+(fbm(c.p, 300, 4)-.5)*.12, .28, .8)


def paint_glove(col='2b2d30', cuff=None):
    def f(c):
        paint_skin(c)
        head = c.wt(['head', 'jaw', 'neck1', 'neck2']); m = (head < .3)
        n = fbm(c.p, 90, 3); w = noise(c.p*[1, 1, 1], 900, 2)
        c.rgb[m] = (hexc(col)*(.75+.5*n+.25*(w-.5))[:, None])[m]; c.rough[m] = .78
    return f


def paint_eye(c):
    n = np.linalg.norm(c.p-np.where(c.p[:, :1] > c.eye[0], c.J[BI['eyeL']], c.J[BI['eyeR']]), axis=1)
    white = ss(.45, .7, c.rgb.min(1)/np.maximum(c.rgb.max(1), .05))*ss(.35, .6, lum(c.rgb))
    l = lum(c.rgb)[:, None]; iris = (1-white)[:, None]; k = c.person.c.get('eye', 'brown')
    c.rgb = c.rgb*(1-iris)+iris*((l+(c.rgb-l)*(.36 if k == 'brown' else .34))*(.62 if 'brown' in k else .78))
    c.rgb = c.rgb*(1-.22*white)[:, None]*np.where(white[:, None] > .5, [1., .97, .94], [1., 1., 1.])
    c.rough[:] = .09


def eyecol(k): return k


# ---------------------------------------------------------------- ткань
def worn(dirt=.25, dust='8a7f6e', knees=True):
    """Пыль и потёртость поверх готовой текстуры."""
    def f(c):
        n = fbm(c.p, 9, 3); y = c.p[:, 1]
        d = dirt*(ss(.45, .02, y)*ss(.35, .75, n)+.35*ss(.55, .85, fbm(c.p, 22, 6)))
        c.rgb = c.rgb*(1-d[:, None])+hexc(dust)*d[:, None]
        c.rgb *= (.93+.14*fbm(c.p, 14, 9))[:, None]
    return f


def recolor(col, mid=None, gamma=1., k=1., dirt=.12, sel=None):
    g = worn(dirt)
    def f(c):
        r = tint(c.rgb, col, k, gamma, mid)
        c.rgb = r if sel is None else np.where(sel(c)[:, None], r, c.rgb)
        g(c)
    return f


@lru_cache(None)
def text(t, h=160):
    f = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', h); b = f.getbbox(t)
    im = Image.new('L', (b[2]+20, h+40)); ImageDraw.Draw(im).text((10, 10), t, 255, font=f)
    a = np.asarray(im, np.float32)/255; y, x = np.nonzero(a > .5)
    return a[y.min():y.max()+1, x.min():x.max()+1]


def decal(c, t, x, y, width, front, col=(.80, .81, .80), refl=.9, box=None):
    a = text(t); h = width*a.shape[0]/a.shape[1]; s = 1 if front else -1
    u = (s*(c.p[:, 0]-x)/width+.5); v = (.5-(c.p[:, 1]-y)/h)
    side = (c.n[:, 2]*s > .15) & (c.p[:, 2]*s > -.02)
    if box is not None:
        m = side & (np.abs(u-.5) < .5*(1+box[1])) & (np.abs(v-.5) < .5*(1+box[2])); c.rgb[m] = hexc(box[0]); c.refl[m] = 0
    m = side & (u > 0) & (u < 1) & (v > 0) & (v < 1)
    k = np.zeros(len(u)); yy = np.clip(v[m]*a.shape[0], 0, a.shape[0]-1).astype(int); xx = np.clip(u[m]*a.shape[1], 0, a.shape[1]-1).astype(int); k[m] = a[yy, xx]
    c.rgb = c.rgb*(1-k[:, None])+np.array(col)*k[:, None]; c.refl = np.maximum(c.refl*(1-k), k*refl)


def jacket(base, lower=None, collar=None, bands=True, polizei=False, split=None, dirt=.2):
    """Спасательная куртка: красное в свой цвет, эмблемы убраны, ленты отвечают фарам."""
    def f(c):
        r, g, b = c.rgb.T; red = (r > .35) & (g < .45*r) & (b < .45*r); u, v = c.uv[:, 0] % 1, c.uv[:, 1] % 1
        logo = (u > .565) & (v < .42); tag = (v > .93) & (u > .64) & (u < .79)
        white = (lum(c.rgb) > .62) & ~logo & ~tag; grey = ~red & ~white & ~logo & ~tag
        y = c.p[:, 1]; J = c.J; ref = J[BI['spine3']][1]
        arm = c.wt([k+S for k in ('arm', 'fore', 'twist', 'hand') for S in 'LR']) > .5
        col = np.tile(hexc(base), (len(y), 1))
        if lower:
            low = np.where(arm, y < J[BI['foreL']][1]+.02, y < ref-.10+(split or 0)); col[low] = hexc(lower)
        k = .86+.22*fbm(c.p, 24, 4)+.10*(noise(c.p, 1400, 1)-.5)
        c.rgb = col*k[:, None]
        if collar: c.rgb[grey] = (hexc(collar)*k[:, None])[grey]
        else: c.rgb[grey] = (hexc(base)*.55*k[:, None])[grey]
        if bands:
            q = noise(c.p, 420, 2)
            c.rgb[white] = (np.array([.74, .75, .75])*(.86+.2*q)[:, None])[white]; c.refl[white] = 1; c.rough[white] = .42
        worn(dirt)(c)
        if polizei:
            decal(c, 'POLIZEI', 0, ref+.115, .29, False, box=('151c2b', .12, .55))
            decal(c, 'POLIZEI', J[BI['armL']][0]*.50, ref+.135, .085, True, box=('0f1624', .25, .9))
    return f


def pants(base, bands=False, dirt=.3):
    def f(c):
        white = lum(c.rgb) > .62
        k = .84+.24*fbm(c.p, 20, 4)+.10*(noise(c.p, 1300, 1)-.5)
        c.rgb = hexc(base)*k[:, None]
        if bands:
            c.rgb[white] = np.array([.72, .73, .73])*(.86+.2*noise(c.p, 420, 2))[white][:, None]; c.refl[white] = 1; c.rough[white] = .42
        worn(dirt)(c)
    return f


def paint_vest(base, band='yellow', label=None):
    def f(c):
        J = c.J; x, y, z = c.p.T; y1 = J[BI['spine4']][1]-.015; y0 = J[BI['spine1']][1]-.035
        c.rgb = hexc(base)*(.88+.18*fbm(c.p, 26, 4)+.10*(noise(c.p, 1100, 1)-.5))[:, None]
        m = (np.abs(y-y1) < .026) | (np.abs(y-y0) < .026) | ((np.abs(np.abs(x)-.115) < .025) & (y > y1))
        c.rgb[m] = np.array([.74, .75, .75])*(.86+.2*noise(c.p, 420, 2))[m][:, None]; c.refl[m] = 1; c.rough[m] = .42
        zp = np.exp(-(x/.0035)**4)*(z > .02); c.rgb = c.rgb*(1-.72*zp)[:, None]; sl = np.exp(-(x/.016)**4)*(z > .02); c.ao = c.ao*(1-sl)+c.al*sl
        worn(.18)(c)
        if label: decal(c, label, 0, (y0+y1)/2, .22, False, col=(.10, .11, .13), refl=0)
    return f


def vest(base='d9ea2a', label=None, name='elvs_crude_t-shirt_male', inflate=.016, tris=900):
    def g(P):
        J = P.J; ay = J[BI['armL']]
        def cut(P, v, w):
            arm = w[:, [BI[k+S] for k in ('arm', 'fore') for S in 'LR']].sum(1) < .42
            neck = (np.abs(v[:, 0]) < .012+np.clip(v[:, 1]-(ay[1]-.13), 0, .3)*.42) & (v[:, 2] > J[BI['neck1']][2]-.01) & (v[:, 1] > ay[1]-.13) | (np.abs(v[:, 0]) < .07) & (v[:, 1] > ay[1]+.03)
            return arm & ~neck & (v[:, 1] < ay[1]+.075)
        P.garment(name, tag='vest', cut=cut, inflate=inflate, over=.012, gap=.010, paint=paint_vest(base, label=label), fold=(.010, .05), kf=dict(waist=.3), hold=.06, tris=tris, rough=.8, pd=.05, slot=3, nk=0)
    return g


# ---------------------------------------------------------------- головные уборы и мелочи
def skull(P):
    """Размеры черепа над бровями: центр, полуширина, перед, зад, верх."""
    q = P.bv[np.unique(__import__('people_lib').base()['fv'][__import__('people_lib').base()['g'] == 0])]; e = P.eye
    s = q[(q[:, 1] > e[1]+.035)]
    c = np.array([s[:, 0].mean()*0+e[0], e[1]+.045, (s[:, 2].max()+s[:, 2].min())/2])
    b = s[s[:, 1] < e[1]+.075]
    return c, np.abs(b[:, 0]-c[0]).max(), b[:, 2].max()-c[2], c[2]-b[:, 2].min(), s[:, 1].max()


def surf(rows, close=False):
    """Лофт по кольцам точек (m,n,3), кольца замкнуты."""
    m, n = rows.shape[:2]; rows = np.concatenate([rows, rows[:, :1]], 1); v = rows.reshape(-1, 3); f = []
    for i in range(m-1):
        for j in range(n):
            a = i*(n+1)+j; b = a+1; c = a+n+1; d = c+1; f += [[a, b, d], [a, d, c]]
    u, w = np.meshgrid(np.arange(n+1)/n, np.arange(m)/max(m-1, 1)); return v, np.array(f), np.stack([u, w], 2).reshape(-1, 2)


def orient(v, f, c):
    """Грани наружу от центра c."""
    n = np.cross(v[f[:, 1]]-v[f[:, 0]], v[f[:, 2]]-v[f[:, 0]]); s = (n*(v[f].mean(1)-c)).sum(1).sum()
    return f if s > 0 else f[:, ::-1]


def helmet(col='f2c21b', dirt=.3):
    def g(P):
        c, hw, fr, bk, top = skull(P); n = 72; a = np.arange(n)/n*2*np.pi; X, Z = np.sin(a), np.cos(a)
        rx, rf, rb = hw+.017, fr+.020, bk+.020; h = top-c[1]+.022; tilt = .10
        def ring(t, out=0., dy=0.):
            k = np.cos(t)**.62; r = np.where(Z > 0, rf, rb)
            x = X*(rx*k+out); z = Z*(r*k+out); y = np.full(n, h*np.sin(t)+dy)
            for x0, wd in ((0, .010), (.036, .007), (-.036, .007)): y = y+.0045*np.exp(-((x-x0)/wd)**4)*np.clip((t-.45)*3, 0, 1)
            return np.stack([x, y, z], 1)
        rows = [ring(0, -.006, -.012)]
        lip = np.where(Z > .15, .004+.036*np.clip((Z-.15)/.6, 0, 1), .004+.012*np.clip(-Z, 0, 1))
        base = ring(0)
        def brim(o, y): q = base.copy(); q[:, 0] += X*lip*o; q[:, 2] += Z*lip*o; q[:, 1] = y-.010*np.clip(Z, 0, 1)*o; return q
        rows += [brim(.95, -.0105), brim(1., -.008), brim(.96, -.0055), brim(.0, -.0015)]
        rows += [ring(t) for t in np.linspace(.05, np.pi/2-.02, 15)]
        v = np.stack(rows); q = v.reshape(-1, 3); R = np.array([[1, 0, 0], [0, np.cos(tilt), np.sin(tilt)], [0, -np.sin(tilt), np.cos(tilt)]])
        v = (q@R.T+c+[0, .004, -.002]).reshape(v.shape); v, f, uv = surf(v)
        def paint(k):
            z = k.p; w = fbm(z, 30, 3); s = ss(.74, .80, noise(z*[1, 3, 1], 170, 5))*.10
            k.rgb = hexc(col)*(.95+.08*w-s*.5)[:, None]; d = dirt*ss(.5, .8, fbm(z, 45, 7)); k.rgb = k.rgb*(1-d[:, None]*.5)+hexc('6d6455')*d[:, None]*.5; k.rough = .30+.25*w+d*.3
        f = orient(v, f, c)
        P.mesh('helmet', v, f, uv=uv, paint=paint, rough=.35, tris=620, dens=.8); P.hats = Rays(v, f)
    return g


def police_cap(top='121a2b'):
    def g(P):
        c, hw, fr, bk, ty = skull(P); n = 72; a = np.arange(n)/n*2*np.pi; X, Z = np.sin(a), np.cos(a)
        r0 = np.where(Z > 0, fr, bk)+.010; rx = hw+.010
        pr = [(-.012, -.003, 0), (-.012, .002, 0), (.032, .003, 0), (.036, .006, 0), (.056, .026, .1), (.066, .037, .35), (.072, .040, .6), (.0765, .036, .8), (.081, .018, 1), (.084, -.02, 1), (.0855, -.06, 1), (.086, -.10, 1)]
        rows = []
        for y, o, k in pr:
            m = max(0., 1+o/rx) if o > -.05 else (.45 if o > -.08 else .02)
            z = Z*(r0*m if o <= -.05 else r0+o); x = X*(rx*m if o <= -.05 else rx+o)
            rows.append(np.stack([x, y+k*.018*Z+.004*k*np.sin(3*a+1), z], 1))
        rows = np.stack(rows); t = .12; R = np.array([[1, 0, 0], [0, np.cos(t), np.sin(t)], [0, -np.sin(t), np.cos(t)]])
        o = c+[0, .006, 0]; v, f, uv = surf((rows.reshape(-1, 3)@R.T+o).reshape(rows.shape)); f = orient(v, f, c)
        def paint(k):
            y = ((k.p-o)@R)[:, 1]; b = y < .034
            k.rgb = np.where(b[:, None], hexc('0c1018'), hexc(top))*(.86+.25*fbm(k.p, 40, 3)+.12*(noise(k.p, 1500, 1)-.5))[:, None]
            m = np.abs(y-.034) < .0022; k.rgb[m] = [.62, .63, .64]; k.rough[:] = .85
        P.mesh('cap', v, f, uv=uv, paint=paint, kind='cloth', rough=.85, tris=620, dens=.8); P.hats = Rays(v, f)
        # козырёк
        m = 27; b = np.linspace(-1.12, 1.12, m); rows = []
        for q, dy in ((0., 0), (.35, .0), (.7, -.006), (1., -.016), (1.0, -.019), (.7, -.009), (0., -.004)):
            e = q*.052*np.cos(b*.80)**.7; rf = fr+.010+.002
            rows.append(np.stack([np.sin(b)*(rx+e*.8), -.010+dy*1.9-.010*(1-np.cos(b)), np.cos(b)*(rf+e)], 1))
        rows = np.stack(rows); q = rows.shape; v = (rows.reshape(-1, 3)@R.T+o); f = []
        for i in range(q[0]-1):
            for j in range(m-1): s = i*m+j; f += [[s, s+1, s+m+1], [s, s+m+1, s+m]]
        f = np.array(f); nn = normals(v, f); f = f if nn[m//2+m][1] > 0 else f[:, ::-1]
        uvv = np.stack([np.tile(np.arange(m)/m, q[0]), np.repeat(np.arange(q[0])/q[0], m)], 1)
        P.mesh('visor', v, f, uv=uvv, paint=lambda k: setattr(k, 'rgb', np.tile([.022, .023, .026], (len(k.p), 1))), kind='leather', rough=.18, tris=160, dens=.7)
        # звезда на околыше
        ang = np.arange(24)/24*2*np.pi; r = np.where(np.arange(24) % 2 == 0, .0175, .0125)
        s = np.stack([np.sin(ang)*r, np.cos(ang)*r*1.05, np.full(24, .0)], 1); v = np.concatenate([s, s*.45+[0, 0, .0045], [[0, 0, .005]]])
        f = [[i, (i+1) % 24, 24+(i+1) % 24] for i in range(24)]+[[i, 24+(i+1) % 24, 24+i] for i in range(24)]+[[24+i, 24+(i+1) % 24, 48] for i in range(24)]
        f = np.array(f); nn = normals(v, f); f = f if nn[-1][2] > 0 else f[:, ::-1]
        v = (v+[0, .040, fr+.0165])@R.T+o
        P.mesh('badge', v, f, paint=lambda k: setattr(k, 'rgb', np.tile([.66, .67, .69], (len(k.p), 1))), kind='metal', rough=.3, tris=70, dens=1.5)
    return g


def box(s, r=.15, n=3):
    """Коробка со скруглёнными рёбрами."""
    s = np.array(s)/2; v = []; f = []
    for ax in range(3):
        for sg in (-1, 1):
            g = np.linspace(-1, 1, 2*n); k = len(v)
            for a in g:
                for b in g:
                    p = np.zeros(3); p[ax] = sg; p[(ax+1) % 3] = a; p[(ax+2) % 3] = b; m = min(s)*r*2
                    inn = np.clip(p*s, -(s-m), s-m); d = p*s-inn; l = np.linalg.norm(d); v.append(inn+(d/l*m if l > 1e-9 else 0))
            for i in range(2*n-1):
                for j in range(2*n-1):
                    a = k+i*2*n+j; q = [a, a+1, a+2*n+1, a+2*n]; q = q if sg > 0 else q[::-1]; f += [[q[0], q[2], q[1]], [q[0], q[3], q[2]]]
    v = np.array(v); f = np.array(f); f = orient(v, f, np.zeros(3)); return v, f


def tube(pts, r, n=8):
    pts = np.array(pts, float); rows = []; d = np.gradient(pts, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); u = np.array([.31, .2, .93])
    for p, t in zip(pts, d):
        x = np.cross(t, u); x /= np.linalg.norm(x); y = np.cross(t, x); a = np.arange(n)/n*2*np.pi; rows.append(p+r*(np.cos(a)[:, None]*x+np.sin(a)[:, None]*y))
    v, f, uv = surf(np.stack(rows)); return v, orient(v, f, pts.mean(0)), uv


def on_chest(side=1, y=-.02, size=(.055, .10, .028), col='15171a', name='radio', antenna=True):
    """Рация на груди."""
    def g(P):
        top = [p for p in P.parts if p['name'] not in ('skin', 'eyes') and not p['hair']]; V = np.concatenate([p['v'] for p in top])
        J = P.J; x = side*abs(J[BI['armL']][0])*.52; yy = J[BI['spine4']][1]+y
        s = V[(np.abs(V[:, 0]-x) < .03) & (np.abs(V[:, 1]-yy) < .05)]; z = np.percentile(s[:, 2], 96)
        v, f = box(size); v = v+[x, yy, z+size[2]*.45]; W = np.zeros((len(v), NB)); W[:, BI['spine4']] = 1
        P.mesh(name, v, f, paint=lambda k: setattr(k, 'rgb', hexc(col)*(.8+.5*fbm(k.p, 80, 1))[:, None]), rough=.45, tris=60, W=W)
        if antenna:
            a = np.array([x+.016, yy+size[1]/2, z+.012]); v, f, uv = tube([a, a+[0, .03, 0], a+[.001, .06, 0], a+[.002, .085, 0]], .0042, 6); W = np.zeros((len(v), NB)); W[:, BI['spine4']] = 1
            P.mesh('ant', v, f, uv=uv, paint=lambda k: setattr(k, 'rgb', np.tile([.03, .03, .035], (len(k.p), 1))), rough=.6, tris=30, W=W)
    return g


def suit(c, jacket_, trouser, shirt, tie):
    """Твидовый пиджак: ткань по месту, рубашка и галстук по исходной текстуре."""
    r, g, b = c.src.T; l = lum(c.src); s = c.src.max(1)-c.src.min(1); y = c.p[:, 1]
    cl = (l < .34) & (s < .10); sh = (l > .55) & (s < .12); ti = ~cl & ~sh
    leg = c.wt([k+S for k in ('leg', 'shin', 'foot') for S in 'LR']) > .55
    n = noise(c.p, 700, 1); h = np.sin((c.p[:, 0]+c.p[:, 2])*900)*np.sin(y*900)
    k = (.84+.20*fbm(c.p, 16, 4)+.16*(n-.5)+.05*h)*np.clip(.6+l/.2*.4, .5, 1.2)
    out = np.where(leg[:, None], hexc(trouser), hexc(jacket_))*k[:, None]
    out = np.where((n > .86)[:, None] & ~leg[:, None], out*1.25, out)
    c.rgb = np.where(cl[:, None], out, np.where(sh[:, None], hexc(shirt)*(.9+.12*n)[:, None], hexc(tie)*(.5+l)[:, None]))
    worn(.10)(c)


def farmer(c):
    """Полукомбинезон: белая футболка исходника становится тёмной, джинса темнее и пыльнее."""
    l = lum(c.rgb); s = c.rgb.max(1)-c.rgb.min(1); white = (s < .13) & (l > .45) & (c.p[:, 1] > c.J[BI['spine1']][1])
    n = fbm(c.p, 30, 2)
    c.rgb = np.where(white[:, None], hexc('6b3a2e')*(.8+.25*n+.15*(l-.8))[:, None], tint(c.rgb, '44587a', .85, 1.2, .55))
    worn(.45)(c)


def scarf(col):
    def g(P):
        J = P.J; nk = (J[BI['neck1']]+J[BI['neck2']])/2; m, k = 44, 14; rows = []
        body = np.concatenate([a for a, _ in P.cl]); rng = np.random.default_rng(3)
        for lay in range(2):
            for i in range(m):
                a = i/m*2*np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); y = nk[1]-.030+lay*.026-.022*np.cos(a)+.006*np.sin(3*a+lay*2)
                s = body[(np.abs(body[:, 1]-y) < .022)]; q = (s-nk)[:, [0, 2]]@d[[0, 2]]; perp = np.abs((s-nk)[:, 0]*d[2]-(s-nk)[:, 2]*d[0])
                w = q[(perp < .02) & (q > 0) & (q < .16)]; r = (np.percentile(w, 90) if len(w) else .06)+.016-lay*.004
                c = nk*[1, 0, 1]+[0, y, 0]+d*r; b = np.arange(k)/k*2*np.pi
                th = .019+.004*np.sin(5*a+lay)+.003*np.sin(2*b+3*a); hh = .031+.005*np.sin(2*a+1)
                rows.append(c+np.outer(np.cos(b)*th, d)+np.outer(np.sin(b)*hh, [0, 1, 0]))
        for lay in range(2):
            r = np.stack(rows[lay*m:(lay+1)*m]+[rows[lay*m]]); r = r.transpose(1, 0, 2)
            n0, n1 = r.shape[:2]; r2 = np.concatenate([r, r[:1]]); v = r2.reshape(-1, 3); f = []
            for i in range(n0):
                for j in range(n1-1): a = i*n1+j; f += [[a, a+1, a+n1+1], [a, a+n1+1, a+n1]]
            f = np.array(f); i, inv = drop_doubles(v); n = normals(v[i], inv[f])[inv]
            cc = nk*[1, 0, 1]+[0, v[:, 1].mean(), 0]; o = v-cc; o[:, 1] = 0; top = (n*o).sum(1).sum()
            if top < 0: f = f[:, ::-1]
            uv = np.stack([np.tile(np.arange(n1)/n1, n0+1), np.repeat(np.arange(n0+1)/n0*.2, n1)], 1)
            from people_lib import skin
            from scipy.spatial import cKDTree
            W = np.zeros((len(v), NB)); W[:, BI['neck1']] = .5; W[:, BI['spine5']] = .5
            P.mesh('scarf%d' % lay, v, f, uv=uv, W=W, kind='knit', rough=.92, tris=420, dens=.8,
                   paint=lambda k: setattr(k, 'rgb', hexc(col)*(.78+.30*fbm(k.p, 40, 5)+.16*(noise(k.p*[1, .4, 1], 600, 1)-.5))[:, None]))
    return g


def glasses(col='1c1a19'):
    def g(P):
        from people_lib import proxy, find, fit, fit_weights
        P.garment('spamrakuen_tbm_glasses_frames_01', tag='glasses', fold=None, kind='plastic', rough=.25, tris=260, pin=None, solid=False, edge=.05, paint=lambda k: setattr(k, 'rgb', np.tile(hexc(col), (len(k.p), 1))))
    return g


def hood(P, v, w):
    """Капюшон ложится на спину, а не торчит крыльями."""
    a = abs(P.J[BI['armL']][0]); y = P.J[BI['armL']][1]; k = ss(y-.03, y+.03, v[:, 1]); x = v[:, 0]
    lim = a*.62; e = np.maximum(np.abs(x)-lim, 0); v = v.copy(); v[:, 0] = np.sign(x)*(np.minimum(np.abs(x), lim)+e*(1-.62*k)); v[:, 1] -= k*e*.45
    return v


def sleeveless(P, v, w):
    """Рукава под верхней одеждой не нужны."""
    return w[:, [BI[k+S] for k in ('arm', 'fore', 'twist', 'hand') for S in 'LR']].sum(1) < .55


def tuck(P, v, w):
    """Штанина обрезана над голенищем и ложится поверх него."""
    leg = w[:, [BI[k+S] for k in ('shin', 'foot', 'toe') for S in 'LR']].sum(1) > .5
    return ~(leg & (v[:, 1] < P.J[BI['footL']][1]+.09))


def shaft(P, v, w):
    """Голенище под штаниной не нужно, иначе проступает у икры."""
    return v[:, 1] < P.J[BI['footL']][1]+.115


def in_boots(P, v, w):
    """Штанина внутри высокого сапога не нужна."""
    return v[:, 1] > P.J[BI['footL']][1]+.27


def coverall(col):
    """Комбинезон: застёжка закрыта планкой, чёрной щели по центру нет."""
    g = recolor(col, mid=.10, gamma=.35, dirt=.33)
    def f(c):
        g(c); x = c.p[:, 0]; fr = c.p[:, 2] > c.J[BI['spine1']][2]; m = np.exp(-(x/.017)**4)*fr
        k = (.86+.2*fbm(c.p, 24, 4))[:, None]; c.rgb = c.rgb*(1-m[:, None])+hexc(col)*k*m[:, None]*(1-.35*np.exp(-((np.abs(x)-.015)/.002)**2))[:, None]
        c.ao = c.ao*(1-m)+c.al*m; n = c.n*(1-m[:, None])+c.nl*m[:, None]; c.n = n/np.linalg.norm(n, axis=1, keepdims=True)
    return f


def placket(col):
    """Планка на застёжке комбинезона: полоса ткани поверх молнии от пояса до груди."""
    def g(P):
        q = P.parts[-1]; V, N = q['v'], q['n']; J = P.J; y = np.arange(J[BI['hips']][1]-.035, J[BI['neck1']][1]-.055, .022); xs = np.array([-.027, -.021, -.010, 0., .010, .021, .027])
        m = (np.abs(V[:, 0]) < .045) & (V[:, 2] > J[BI['spine1']][2]) & (N[:, 2] > .1); S = V[m]; Z = np.zeros((len(y), len(xs)))
        for i, b in enumerate(y):
            for j, a in enumerate(xs):
                d = (S[:, 0]-a)**2+(S[:, 1]-b)**2; k = np.argsort(d)[:14]; Z[i, j] = np.percentile(S[k, 2], 80)
        from scipy.ndimage import gaussian_filter
        Z = gaussian_filter(Z, (1.6, .8), mode='nearest')+np.array([-.002, .0035, .0048, .0052, .0048, .0035, -.002])
        X, Y = np.meshgrid(xs, y); v = np.stack([X, Y, Z], 2).reshape(-1, 3); w = len(xs); f = []
        for i in range(len(y)-1):
            for j in range(w-1): a = i*w+j; f += [[a, a+1, a+w+1], [a, a+w+1, a+w]]
        f = np.array(f); n = normals(v, f); f = f if n[:, 2].mean() > 0 else f[:, ::-1]
        from scipy.spatial import cKDTree
        W = q['W'][m][cKDTree(S).query(v)[1]]; uv = np.stack([X.ravel()*4, Y.ravel()*4], 1)
        def paint(c):
            x = np.abs(c.p[:, 0]); k = .80+.24*fbm(c.p, 24, 4); st = 1-.32*np.exp(-((x-.0165)/.0012)**2)
            c.rgb = hexc(col)*(k*st)[:, None]; worn(.22)(c)
        P.mesh('placket', v, f, uv=uv, W=W, kind='cloth', rough=.85, tris=130, paint=paint)
        P.cl.append((v, normals(v, f)))
    return g
