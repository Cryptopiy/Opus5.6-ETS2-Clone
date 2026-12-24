"""Побеги лиственных длиной 0,9 м из сканов листьев, по восемь на породу, верхняя половина атласа.
Нижнюю половину — ветви 1,7 м и суки 3,2 м — собирает из них baum.py --tiles.

python zweig.py [породы через запятую] [--draft]   ->  Textures/fl2_<порода>.png и _d.png, лист просмотра в Temp/claude
"""
# Тяжёлый расчёт идёт через общую очередь компьютера, правило координатора от 22 декабря.
import os as _os,sys as _sys,subprocess as _sub
if __name__=='__main__' and not _os.environ.get('ETS2_GPU_HELD'):
    _q=next(str(p/'Coordinator'/'gpu.py') for p in __import__('pathlib').Path(__file__).resolve().parents if (p/'Coordinator'/'gpu.py').exists())
    _sys.exit(_sub.call([_sys.executable,_q,'Kammweg','cpu','--ram','12','--',_sys.executable,*_sys.argv]))
import sys, time
from fl2lib import *
from scipy.interpolate import PchipInterpolator
Z = np.array([0, 0, 1.]); Yv = np.array([0, 1., 0])

def birch_leaves():
    half = PchipInterpolator([0, .05, .13, .25, .40, .55, .70, .85, .95, 1], [.015, .20, .325, .385, .345, .245, .145, .066, .026, .0])
    return [outline(l, lambda b, k=k: half(b)*k, (17, .16), .21) for l, k in zip(scans('024')[:3]+scans('014')[:3], (.94, 1.04, .90, 1., .88, 1.08))]
def species(name):
    """Листья, размер, характер ветвления.  tone — линейное альбедо верхней стороны."""
    if name == 'eiche': return dict(leaves=dye(scans('016'), (.066, .098, .026)), size=(.075, .118), stalk=.012, bark=hexl(0x564b3d))
    if name == 'buche': return dict(leaves=dye(scans('024'), (.050, .092, .026)), size=(.060, .092), stalk=.010, bark=hexl(0x5a5048))
    if name == 'birke': return dict(leaves=dye(birch_leaves(), (.088, .128, .030)), size=(.050, .072), stalk=.0, bark=hexl(0x4a3630))
    if name == 'ahorn': return dict(leaves=dye(scans('010'), (.060, .098, .026)), size=(.105, .165), stalk=.0, bark=hexl(0x5a4c3f))
    if name == 'linde': return dict(leaves=dye(scans('023', 1), (.064, .104, .030)), size=(.085, .125), stalk=.0, bark=hexl(0x4c4036), width=1.28)
    raise ValueError(name)

class Zweig:
    def __init__(s, name, size, px, seed, ss):
        s.name, s.sp, s.size = name, species_cache(name), size
        s.r = np.random.default_rng(seed); s.c = Canvas(size, size, px*ss/size, foot=size*.012); s.px = px
        s.count = 0
    def one(s, base, along, face, scale=1., young=0., twig=None):
        r, sp = s.r, s.sp
        l = sp['leaves'][r.integers(len(sp['leaves']))]
        L = r.uniform(*sp['size'])*scale
        tone = np.exp(r.normal(0, .20))*mix(1., 1.16, young)
        warm = r.normal(0, .07)+young*.16
        tint = np.array([1+warm*1.2, 1+warm*.35, 1-warm*.9])
        if r.random() < .018: tint = np.array([1.75, 1.22, .75])
        d = unit(np.asarray(along)+r.normal(0, .16, 3)); f = unit(np.asarray(face)+r.normal(0, .40, 3))
        st = sp['stalk']*scale
        b = np.asarray(base)+d*st
        if st: s.c.stem(base, b, .0011, .0009, sp['bark']*.9+np.array([.02, .04, .0]))
        own = r.random(); ident = own if twig is None else twig*.72+own*.28
        s.c.leaf(l, b, d, f, L, r.uniform(.10, .75), r.uniform(.12, .48), r.uniform(.0, .03), tone, tint, ident, r, 1.45, sp.get('width', 1.))
        s.count += 1
    def path(s, a, d, L, n, curl, sag):
        """Осевая линия побега: небольшой зигзаг и изгиб."""
        r = s.r; p = [np.asarray(a, float)]; d = unit(np.asarray(d, float)); side = unit(np.cross(d, Z)+1e-6)
        w = r.uniform(-1, 1)*curl; h = r.uniform(-.5, 1)*curl*.5
        for i in range(n):
            t = i/n; q = unit(d+side*(w*t+r.normal(0, .05))+Z*(h*t-sag*t*t+r.normal(0, .03))); p.append(p[-1]+q*L/n)
        return np.array(p)
    def at(s, p, t):
        k = np.clip(t, 0, .9999)*(len(p)-1); i = int(k); q = p[i]+(p[i+1]-p[i])*(k-i); return q, unit(p[i+1]-p[i])
    # Концевой побег с листьями. Порода задаёт расположение: розетка дуба, двурядье бука и липы, пары клёна, нить берёзы.
    def shoot(s, a, d, L, twig, young=0., up=Z, w=.0022):
        r, n = s.r, s.name; p = s.path(a, d, L, max(4, int(L/.035)), .35, .16 if n != 'birke' else .02)
        s.c.rod(p, w, .0008, s.sp['bark'])
        if n == 'eiche':
            for i in range(max(2, int(L/.040))):
                t = .22+.70*(i+r.random())/max(2, int(L/.040)); q, x = s.at(p, t); y = np.cross(up, x); k = (i*2.4+r.uniform(-.4, .4))
                s.one(q, x*.75+y*np.cos(k)*.95+up*np.sin(k)*.25, up*1.1+x*.12+y*np.cos(k)*.15, mix(.70, 1, t), young*t, twig)
            q, x = s.at(p, 1); y = np.cross(up, x); m = r.integers(5, 8); o = r.uniform(0, 6.3)
            for i in range(m):
                k = o+Tau*i/m+r.uniform(-.3, .3)
                s.one(q, x*r.uniform(.35, .95)+y*np.cos(k)+up*(np.sin(k)*.42), up+x*.25-y*np.cos(k)*.12, r.uniform(.80, 1.08), young, twig)
        elif n in ('buche', 'linde'):
            step = .030 if n == 'buche' else .046; m = max(3, int(L/step))
            for i in range(m):
                t = .12+.86*(i+.5)/m; q, x = s.at(p, t); y = np.cross(up, x)*(1 if i % 2 else -1)
                droop = .10 if n == 'buche' else .34
                s.one(q, x*r.uniform(.55, .95)+y*r.uniform(.70, 1.05)-up*droop*r.random(), up+y*.16+x*.1, mix(.86, 1.02, np.sin(t*2.8))*r.uniform(.88, 1.08), young*t, twig)
            q, x = s.at(p, 1); s.one(q, x, up, .92, young, twig)
        elif n == 'ahorn':
            m = max(2, int(L/.058))
            for i in range(m):
                t = .22+.76*(i+.5)/m; q, x = s.at(p, t); k = i*1.571+r.uniform(-.3, .3); y = np.cross(up, x)
                for sg in (-1, 1):
                    v = y*np.cos(k)*sg+up*np.sin(k)*sg*.45
                    s.one(q, x*.62+v, up*1.05+v*.10+x*.22, mix(1.05, .74, t)*r.uniform(.85, 1.1), young*t, twig)
            q, x = s.at(p, 1); s.one(q, x, up+x*.2, .72, young, twig); s.one(q, x+np.cross(up, x)*.8, up, .6, young, twig)
        elif n == 'birke':
            m = max(3, int(L/.024))
            for i in range(m):
                t = .06+.93*(i+.5)/m; q, x = s.at(p, t); y = np.cross(up, x)*(1 if i % 2 else -1)
                s.one(q, x*r.uniform(.45, 1.1)+y*r.uniform(.25, 1.05)+up*r.uniform(-.25, .55), up*r.uniform(.55, 1.1)+y*r.uniform(-.55, .55)+x*.1, mix(1.06, .78, t)*r.uniform(.82, 1.12), young*t, twig)
    def bough(s, a, d, L, level, up=Z, girth=.004, young=0., top=False):
        """Ветвь уровня level: 0 — только побеги, 1 — побеги на побегах, 2 — сук."""
        r, n = s.r, s.name; hang = n == 'birke'
        p = s.path(a, d, L, max(5, int(L/.06)), .30 if not hang else .22, .10)
        s.c.rod(p, girth, girth*.28, s.sp['bark'])
        gap = {'eiche': .070, 'buche': .058, 'linde': .074, 'ahorn': .086, 'birke': .050}[n]*(.80, 1.70, 2.75)[level]
        m = max(4, int(L*.90/gap)); sg = r.choice([-1, 1])
        for i in range(m):
            t = .10+.88*(i+r.uniform(.1, .9))/m; q, x = s.at(p, t); y = np.cross(up, x)*sg; sg = -sg
            ang = r.uniform(.60, 1.22)*(1-.45*t) if not hang else r.uniform(.35, 1.05)*(1-.4*t)
            # Огибающая ветви: шире в середине, у основания голая древесина.
            env = np.sin(np.pi*min(1, .20+t*.76))**.70
            l = (.47 if level else .30)*L*env*r.uniform(.62, 1.14) if level else r.uniform(.20, .40)*env*(1.1 if hang else 1)*(L/.66)
            v = unit(x*np.cos(ang)+y*np.sin(ang)+up*r.uniform(-.42, .38)*(1 if level else .8)); lift = up+y*.10
            if level == 0: s.shoot(q, v, max(.10, l), r.random(), young*t, unit(lift), .0021)
            else: s.bough(q, v, max(.22, l), level-1, unit(lift+r.normal(0, .12, 3)), girth*.55, young*t)
        q, x = s.at(p, 1)
        s.shoot(q, x, r.uniform(.14, .22)*(1.25 if hang else 1), r.random(), young, up, .0018)
    def curtain(s, S, level):
        """Плакучая берёза: нити свисают с короткой дуги, в мире основание плитки — верх."""
        r = s.r; m = (8, 16, 34)[level]; arms = []
        for sg in (-1, 1):
            p = np.array([[0, 0, 0], [sg*.10, .035, .01], [sg*.22, .055, -.01], [sg*.34, .10, .0]])*S*np.array([r.uniform(.8, 1.1), r.uniform(.6, 1.3), 1]); arms.append(p); s.c.rod(p, .0045*(1+level*.6), .0018, s.sp['bark'])
        for i in range(m):
            f = (i+r.uniform(.2, .8))/m*2-1; q, _ = s.at(arms[f > 0], abs(f)); a = q+np.array([0, 0, r.uniform(-.05, .05)*S])
            d = unit(np.array([f*r.uniform(.05, .42)+r.normal(0, .08), 1, r.uniform(-.14, .14)])); L = S*r.uniform(.40, .84)*(1-.22*abs(f))
            p = s.path(a, d, L, max(8, int(L/.05)), .13, .05); s.c.rod(p, .0021, .0007, s.sp['bark'])
            k = max(5, int(L/.026)); tw = r.random()
            for j in range(k):
                t = .02+.97*(j+r.random())/k; q, x = s.at(p, t); th = j*2.4+r.uniform(-.5, .5); y = np.cross(Z, x)*np.cos(th)+Z*np.sin(th)
                if j % 3 == 1 and t < .92:
                    e = q+unit(x+y*.9)*r.uniform(.03, .11); s.c.stem(q, e, .0012, .0007, s.sp['bark'])
                    for h in range(4): s.one(mix(q, e, .3+.23*h), x+y*r.uniform(.2, 1.1), Z*.8+y*.5, r.uniform(.8, 1.08), .2*t, tw)
                else: s.one(q, x*r.uniform(.6, 1.2)+y*r.uniform(.35, 1.), Z*r.uniform(.4, 1.)+y*.6, mix(1.06, .80, t)*r.uniform(.85, 1.1), .3*t, tw)
    def done(s): return s.c.maps((s.px, s.px))

cache = {}
def species_cache(n):
    if n not in cache: cache[n] = species(n)
    return cache[n]
SIZES = (.90, 1.70, 3.20)
def tile(name, k, px, seed, ss):
    """k 0-7 побеги, 8-12 ветви, 13-15 суки.  У берёзы часть плиток — висячие нити."""
    level = 0 if k < 8 else 1 if k < 13 else 2
    S = SIZES[level]; z = Zweig(name, S, px, seed, ss); r = z.r
    if name == 'birke' and k in (4, 5, 6, 7, 10, 11, 12, 14, 15): z.curtain(S, level); return z.done(), z.count
    d = unit(np.array([r.uniform(-.10, .10), 1., 0.])); L = S*(.655, .79, .81)[level]
    z.bough(np.array([0, 0, 0.]), d, L, level, Z, (.0040, .0085, .018)[level], .8)
    # Нижний ярус листвы: в просветах видна глубина, а не дыра.
    for j in range((1, 2, 3)[level]):
        a = (-1 if j % 2 else 1)*r.uniform(.22, .62); q = np.array([np.sign(a)*r.uniform(.0, .05)*S, r.uniform(.06, .22)*S, -r.uniform(.05, .11)*S])
        z.bough(q, np.array([np.sin(a), np.cos(a), -.04]), L*r.uniform(.56, .76), max(0, level-1), Z, (.0025, .005, .005)[level], .2)
    return z.done(), z.count
def look(t, sun=(-.45, .62, .64), k=1.):
    """Проверочное освещение плитки."""
    n = unit(t['n']); s = unit(np.array(sun)); a = t['a'][..., None]; o = t['ao'][..., None]
    dif = np.clip((n*s).sum(-1, keepdims=True), 0, 1); back = np.clip(-(n*s).sum(-1, keepdims=True), 0, 1)
    c = t['rgb']*(dif*2.6*np.clip(o*1.9-.35, 0, 1)*np.array([1, .95, .85])+back*.9*np.array([.9, 1.1, .3])+o*.95*np.array([.75, .9, 1.15]))
    bg = np.array([.35, .47, .66]); return srgb(np.clip((c*a+bg*(1-a))*k, 0, 1))
if __name__ == '__main__':
    draft = '--draft' in sys.argv; names = [a for a in sys.argv[1:] if a[0] != '-']
    names = names[0].split(',') if names else ['eiche', 'buche', 'birke', 'ahorn', 'linde']
    px, ss = (256, 2) if draft else (512, 2); board = []
    for n in names:
        t0 = time.time(); tiles = []; info = []
        for k in range(8):
            if draft and k not in (0, 1, 4, 5): continue
            t, c = tile(n, k, px, 7000+k*131+len(n)*17+ord(n[0]), ss); tiles.append(t); info.append(c)
        if not draft: pack(tiles, 4, 'fl2_'+n, rows=4)
        print(n, 'листьев', info, 'покрытие', [round(float((t['a'] > .42).mean()), 2) for t in tiles], f'{time.time()-t0:.0f} с')
        board.append(np.concatenate([look(t) for t in tiles[:8]], 1))
    Image.fromarray((np.concatenate(board, 0)*255).astype('uint8')).save(root/'Temp/claude/flora2_zweig.jpg', quality=92)
