"""Крупнолистные травы обочины: лопух, щавель, крапива.  Листья из сканов LeafSet023, 020, 014.

python kraut.py   ->  karten/fl2_kraut.png и _d.png, плитки 4x2 по 512, дальше mips.py fl2_kraut:4x2 fl2_kraut_d:4x2
Плитки 0-2 — отдельный лист лопуха, 3 — два листа щавеля рядом, 4-6 — побег крапивы сбоку, 7 — метёлка щавеля.
"""
from fl2lib import *
PX, SS = 512, 2
Z = np.array([0, 0, 1.])
def single(leaf, seed, tone=1.):
    """Один лист лежит в плоскости плитки почти плоско: изгиб добавляет сетка модели."""
    r = np.random.default_rng(seed); c = Canvas(1, 1, PX*SS, foot=0)
    size = min(.955, .955/leaf.aspect); c.leaf(leaf, (0, .022, 0), (0, 1, 0), Z, size, .06, .10, .012, tone, ident=.5, rng=r, over=1.5)
    return c.maps((PX, PX))
def pair(leaves, seed):
    r = np.random.default_rng(seed); c = Canvas(1, 1, PX*SS, foot=0)
    for i, l in enumerate(leaves[:2]):
        c.leaf(l, ((i-.5)*.5, .02, 0), (0, 1, 0), Z, .955, .05, .12, .02, 1., ident=.3+.4*i, rng=r, over=1.6, width=min(2.0, .40/(.955*l.aspect)))
    return c.maps((PX, PX))
def nettle(leaves, seed, S=.95):
    r = np.random.default_rng(seed); c = Canvas(S, S, PX*SS/S, foot=0); n = 0
    for k in range(5):
        x = (k-2)*.135+r.normal(0, .025); top = S*(.95 if k == 2 else r.uniform(.58, .90)); lean = r.normal(0, .07)+.03*(k-2); deep = r.uniform(-.10, .06)
        at = lambda t: np.array([x+lean*t*t, t*top, deep+.02*np.sin(3*t+k)])
        ts = np.linspace(0, 1, 15); c.rod([at(t) for t in ts], .0042, .0016, np.array([.075, .115, .035]))
        pairs = int(top/.050)
        for i in range(pairs):
            t = .16+.82*i/pairs; turn = (i % 2)*np.pi/2+r.normal(0, .25)+k; size = .150*(1-.60*smooth(.62, 1, t))*(.62+.38*smooth(.1, .4, t))*r.uniform(.85, 1.15)
            for side in (0, np.pi):
                d = unit(np.array([np.cos(turn+side), -.30+.75*smooth(.72, 1, t)+r.normal(0, .14), np.sin(turn+side)])); f = unit(np.array([0, .74, .74])+r.normal(0, .16, 3)); p = at(t)
                c.stem(p, p+d*.018, .0011, .0009, np.array([.08, .12, .04])); warm = r.normal(0, .05)+.12*smooth(.8, 1, t)
                c.leaf(leaves[r.integers(len(leaves))], p+d*.016, d, f, size, r.uniform(.25, .80), .22, .03, np.exp(r.normal(0, .12))*(1+.16*smooth(.75, 1, t)), np.array([1+warm, 1+warm*.4, 1-warm]), r.random(), r, 1.6, .95); n += 1
    print('крапива', n, flush=True); return c.maps((PX, PX))
def panicle(seed, S=.8):
    """Сухая метёлка щавеля: ржавые семена мутовками вдоль стебля."""
    r = np.random.default_rng(seed); c = Canvas(S, S, PX*SS/S, foot=0)
    for k in range(3):
        x = (k-1)*.19+r.normal(0, .02); top = S*(.96 if k == 1 else r.uniform(.66, .86)); lean = r.normal(0, .07); at = lambda t: np.array([x+lean*t*t, t*top, 0.])
        c.rod([at(t) for t in np.linspace(0, 1, 12)], .0040, .0014, np.array([.16, .105, .045]))
        for i in range(520):
            t = .34+.66*r.random()**.9; p = at(t); w = .030*(1-.65*t)+.006; q = p+np.array([r.normal(0, w), r.normal(0, .010), r.normal(0, w)])
            tone = np.exp(r.normal(0, .25)); c.stem(q, q+unit(r.normal(0, 1, 3))*.0050, .0024, .0016, np.array([.205, .092, .036])*tone, r.random(), 2.)
    return c.maps((PX, PX))
if __name__ == '__main__':
    heart = dye(scans('023', 1), (.062, .108, .034)); dock = dye(scans('020', 0), (.060, .100, .028)); net = dye(scans('014', 0), (.046, .084, .026))
    print([round(l.aspect, 2) for l in heart], [round(l.aspect, 2) for l in dock], [round(l.aspect, 2) for l in net])
    ts = [single(heart[0], 1), single(heart[2], 2), single(heart[4], 3), pair(dock, 4), nettle(net, 5), nettle(net, 6), nettle(net, 7), panicle(8)]
    pack(ts, 4, 'fl2_kraut', rows=2); from zweig import look
    Image.fromarray((np.concatenate([np.concatenate([look(t, sun=(-.4, .55, .72)) for t in ts[i:i+4]], 1) for i in (0, 4)], 0)*255).astype('uint8')).save(root/'Temp/claude/flora2_kraut.jpg', quality=92)
