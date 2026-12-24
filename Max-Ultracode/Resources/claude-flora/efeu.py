"""Плющ на стене из сканов LeafSet017: два плотных ковра 1,25 м и два рваных края с побегами.

python efeu.py   ->  karten/fl2_efeu.png и _d.png, плитки 2x2 по 512, дальше mips.py fl2_efeu:2x2 fl2_efeu_d:2x2
"""
from fl2lib import *
S, PX, SS = 1.25, 512, 2
Z = np.array([0, 0, 1.])
def tile(kind, seed, leaves, young):
    r = np.random.default_rng(seed); c = Canvas(S, S, PX*SS/S, foot=0); bark = hexl(0x4b3d2f); n = 0
    a, b, q = r.uniform(0, 6.28, 3)
    def edge(y):   # полуширина ковра на высоте y (0..1), неровная
        w = .455+.035*np.sin(y*9+a)+.028*np.sin(y*21+b) if kind < 2 else .30*(1-.62*y)+.055*np.sin(y*11+a)+.05*np.sin(y*27+b)
        return max(.03, w)
    # Плети: снизу вверх, расходятся веером.
    vines = []
    for i in range(7 if kind < 2 else 9):
        x = r.uniform(-.34, .34)*(1 if kind < 2 else .6); p = [np.array([x*S, r.uniform(0, .10)*S, -.03])]; d = r.normal(0, .25)
        for k in range(26):
            y = p[-1][1]/S
            if y > (.99 if kind < 2 else r.uniform(.72, .98)): break
            d = .82*d+r.normal(0, .16)+(.0 if abs(p[-1][0]/S) < edge(y)*.8 else -.4*np.sign(p[-1][0])); p.append(p[-1]+np.array([np.sin(d), np.cos(d), 0])*S*.045)
        vines.append(np.array(p)); c.rod(p, .0065, .0016, bark)
    total = 640 if kind < 2 else 300
    for i in range(total):
        y = r.uniform(.015, .985); w = edge(y); x = r.uniform(-1, 1)*w
        if kind > 1 and r.random() < .55:   # край держится плетей
            v = vines[r.integers(len(vines))]; p = v[r.integers(len(v))]; x, y = p[0]/S+r.normal(0, .028), p[1]/S+r.normal(0, .02)
        rim = abs(x)/w; fresh = r.random() < .10+.34*max(0, rim-.6)/.4+(.18*y if kind > 1 else 0); depth = r.uniform(-.045, .05)+(.02 if fresh else 0)
        l = (young if fresh else leaves)[r.integers(len(young if fresh else leaves))]; size = (r.uniform(.036, .058) if fresh else r.uniform(.058, .098))*(1-.25*max(0, rim-.7)/.3)
        turn = np.pi+r.normal(0, .55)+.35*np.sign(x)*rim; d = unit(np.array([np.sin(turn), np.cos(turn), r.uniform(-.10, .30)])); f = unit(Z+np.array([r.normal(0, .30)+.25*x/w, r.normal(.16, .24), 0]))
        base = np.array([x*S, y*S, depth])-d*size*.35; c.stem(base-d*.018-Z*.02, base, .0010, .0008, np.array([.07, .10, .035]))
        warm = r.normal(0, .06)+(.16 if fresh else 0); tone = np.exp(r.normal(0, .17))*(1.18 if fresh else 1)
        c.leaf(l, base, d, f, size, r.uniform(-.1, .55), r.uniform(.0, .28), .02, tone, np.array([1+warm*1.2, 1+warm*.4, 1-warm]), r.random(), r, 1.4); n += 1
    t = c.maps((PX, PX)); print(kind, n, 'покрытие', round(float((t['a'] > .42).mean()), 2), flush=True); return t
if __name__ == '__main__':
    sc = scans('017', 2)   # у скана черешок сверху среза листа внизу: поворот не нужен, разворачиваем обратно
    sc = scans('017', 0); old = dye(sc, (.034, .066, .024)); new = dye(sc, (.080, .118, .030)); ts = [tile(k, 700+k*17, old, new) for k in range(4)]
    pack(ts, 2, 'fl2_efeu'); from zweig import look
    Image.fromarray((np.concatenate([look(t, sun=(-.4, .55, .72)) for t in ts], 1)*255).astype('uint8')).save(root/'Temp/claude/flora2_efeu.jpg', quality=92)
