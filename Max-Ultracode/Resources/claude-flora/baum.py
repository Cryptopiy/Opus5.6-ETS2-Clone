"""Лиственные деревья: каркас, листва тремя уровнями карточек, затенение кроны, отпечатки для дальнего плана.

Крона собрана из куполов листвы на концах сучьев. К каждому куполу тянется ветвь по дереву кратчайших путей,
толщина идёт от суммы дочерних сечений. Карточки трёх уровней стоят на одной поверхности куполов и показывают
листья одного метрического размера: побег 0,9 м, ветвь 1,7 м, сук 3,2 м.
Затенение: плотность листвы в сетке 0,4 м, пропускание по 42 направлениям, для солнца разложено до первого порядка.

python baum.py [формы через запятую] [--save] [--look]      Прототип 16 м, оси Godot: Y вверх.
"""
# Тяжёлый расчёт идёт через общую очередь компьютера, правило координатора от 22 декабря.
import os as _os,sys as _sys,subprocess as _sub
if __name__=='__main__' and not _os.environ.get('ETS2_GPU_HELD'):
    _q=next(str(p/'Coordinator'/'gpu.py') for p in __import__('pathlib').Path(__file__).resolve().parents if (p/'Coordinator'/'gpu.py').exists())
    _sys.exit(_sub.call([_sys.executable,_q,'Kammweg','cpu','--ram','12','--',_sys.executable,*_sys.argv]))
import sys, time, struct
from fl2lib import *
from scipy.ndimage import map_coordinates
Y = np.array([0, 1., 0]); cv.setNumThreads(1)
S0, S1, S2 = .90, 1.70, 3.20
FOOT = .012
# Порядок как в Botany.GroveKeys: три семейства по три формы.
FORMS = {
    # тип, листва, кора, радиус ствола, низ кроны, радиус кроны, профиль, купола, смещение
    'oak':         dict(leaf='eiche', bark=0, r0=.285, base=3.0, R=6.1, prof='broad', lob=(1.15, 1.95), fork=4.2, leaders=4, lean=.5, seed=11, bf=.30, gap=1.62),
    'oakManor':    dict(leaf='eiche', bark=0, r0=.245, base=3.9, R=4.7, prof='tall', lob=(1.00, 1.65), fork=6.4, leaders=3, lean=.4, seed=29, bf=.38, gap=1.62),
    'oakPasture':  dict(leaf='buche', bark=2, r0=.215, base=1.5, R=5.0, prof='dome', lob=(1.05, 1.70), fork=5.0, leaders=2, lean=.2, seed=43, bf=.42, gap=1.52),
    'birch':       dict(leaf='birke', bark=1, r0=.135, base=3.2, R=3.5, prof='birch', lob=(.80, 1.25), fork=99, leaders=1, lean=.7, seed=57, bf=.60, gap=1.62),
    'birchSisters': dict(leaf='birke', bark=1, r0=.120, base=2.4, R=3.8, prof='birch', lob=(.80, 1.30), fork=99, leaders=1, lean=.4, seed=71, bf=.60, gap=1.62, twins=2),
    'birchAutumn': dict(leaf='birke', bark=1, r0=.115, base=2.0, R=3.0, prof='spire', lob=(.72, 1.10), fork=99, leaders=1, lean=.3, seed=83, bf=.64, gap=1.62),
    'maple':       dict(leaf='ahorn', bark=2, r0=.225, base=2.5, R=5.3, prof='dome', lob=(1.10, 1.80), fork=3.7, leaders=3, lean=.3, seed=97, bf=.34, gap=1.56),
    'mapleHill':   dict(leaf='linde', bark=2, r0=.235, base=2.0, R=4.9, prof='egg', lob=(1.05, 1.70), fork=5.6, leaders=2, lean=.2, seed=113, bf=.42, gap=1.52),
    'maplePark':   dict(leaf='buche', bark=2, r0=.185, base=.7, R=5.4, prof='round', lob=(1.00, 1.75), fork=2.2, leaders=4, lean=.3, seed=131, bf=.32, gap=1.52),
}
# Пирамидальный тополь: столб из крутых ветвей, при записи растягивается до 20 м, как прежние модели.
COLUMNS = {
    'italica1': dict(leaf='birke', bark=2, r0=.21, base=1.1, R=1.75, prof='column', lob=(.58, .92), fork=99, leaders=1, lean=.15, seed=149, bf=.70, gap=1.36, stiff=True, steep=1.6, tight=.46),
    'italica2': dict(leaf='birke', bark=2, r0=.23, base=1.9, R=2.05, prof='column', lob=(.62, 1.0), fork=99, leaders=1, lean=.25, seed=167, bf=.70, gap=1.40, stiff=True, steep=1.6, tight=.46),
}
H = 15.9
def profile(kind, t):
    """Доля радиуса кроны на относительной высоте t."""
    t = np.clip(t, 0, 1)
    if kind == 'broad': return np.interp(t, [0, .10, .28, .50, .72, .88, 1], [.52, .82, 1., .98, .80, .54, .16])
    if kind == 'tall': return np.interp(t, [0, .12, .35, .60, .80, .92, 1], [.42, .72, .96, 1., .88, .64, .24])
    if kind == 'dome': return np.interp(t, [0, .08, .25, .45, .68, .86, 1], [.55, .86, 1., .98, .85, .62, .24])
    if kind == 'egg': return np.interp(t, [0, .10, .30, .50, .72, .88, 1], [.60, .90, 1., .95, .80, .56, .20])
    if kind == 'round': return np.interp(t, [0, .10, .30, .52, .74, .90, 1], [.62, .90, 1., .98, .80, .52, .16])
    if kind == 'birch': return np.interp(t, [0, .12, .30, .52, .74, .90, 1], [.42, .80, 1., .97, .78, .52, .18])
    if kind == 'column': return np.interp(t, [0, .08, .26, .55, .80, .93, 1], [.42, .72, 1., .96, .70, .40, .12])
    if kind == 'spire': return np.interp(t, [0, .10, .26, .50, .75, .92, 1], [.58, .92, 1., .88, .64, .38, .10])
    raise ValueError(kind)

class Baum:
    def __init__(s, name):
        s.name, s.f = name, FORMS.get(name) or COLUMNS[name]; s.hang = s.f['leaf'] == 'birke' and not s.f.get('stiff'); s.r = np.random.default_rng(s.f['seed']*101+7)
        s.nodes = []; s.parent = []; s.plen = []; s.weight = []
        s.shape(); s.skeleton(); s.foliage(); s.wood(); s.shadow()
    # --- купола листвы
    def shape(s):
        r, f = s.r, s.f; hang = s.hang
        a0, a1, a2 = r.uniform(0, Tau, 3); s.bias = np.array([np.cos(a0), 0, np.sin(a0)])*f['lean']
        def envelope(th, t): return f['R']*profile(f['prof'], t)*(1+.13*np.sin(th+a1)+.10*np.sin(2*th+a2)+.07*np.sin(3*th+a0*2))
        s.envelope = envelope
        n = 5200; t = r.uniform(0, 1, n); th = r.uniform(0, Tau, n)
        # Площадь пояса пропорциональна радиусу.
        keep = r.random(n) < profile(f['prof'], t)*1.02; t, th = t[keep], th[keep]
        lob = r.uniform(*f['lob'], len(t))*(1.08-.26*t)
        rad = np.maximum(.0, envelope(th, t)-lob*r.uniform(.55, .85, len(t))); hgt = f['base']+t*(H-f['base'])
        hgt = np.minimum(hgt, H-lob*.80)
        P = np.stack([np.cos(th)*rad, hgt, np.sin(th)*rad], 1)+s.bias*((hgt/H)**1.5)[:, None]
        C, L = [], []
        for p, l in zip(P, lob):
            if all(np.linalg.norm((p-c)*[1, 1.12, 1]) > f['gap']*.5*(l+m)*1.02 for c, m in zip(C, L)): C.append(p); L.append(l)
        # Несколько куполов в глубине, чтобы крона не просвечивала пустотой.
        for _ in range(900):
            t, th = r.uniform(.12, .86), r.uniform(0, Tau); l = r.uniform(*f['lob'])*.92; rad = envelope(th, t)*r.uniform(.12, .56)
            p = np.array([np.cos(th)*rad, f['base']+t*(H-f['base']), np.sin(th)*rad])+s.bias*(t**1.5)
            if all(np.linalg.norm(p-c) > .84*(l+m) for c, m in zip(C, L)): C.append(p); L.append(l)
        s.C, s.L = np.array(C), np.array(L)
        axis = np.stack([s.bias[0]*(s.C[:, 1]/H)**1.5, s.C[:, 1]*0+f['base']+.42*(H-f['base']), s.bias[2]*(s.C[:, 1]/H)**1.5], 1)
        o = (s.C-axis)*[1, .62, 1]; s.O = unit(unit(o)+Y*(.34 if not hang else .10))
    # --- каркас
    def add(s, p, parent):
        s.nodes.append(np.asarray(p, float)); s.parent.append(parent); s.weight.append(0.)
        s.plen.append(0 if parent < 0 else s.plen[parent]+np.linalg.norm(s.nodes[-1]-s.nodes[parent])); return len(s.nodes)-1
    def limb(s, k, target, end, step=.42, wild=.10):
        """Изогнутая ветвь от узла k к цели, конец направлен по end."""
        r = s.r; a = s.nodes[k]; d = target-a; L = np.linalg.norm(d)
        if L < .05: return k
        q = s.parent[k]; into = unit(a-s.nodes[q]) if q >= 0 else Y
        t0 = unit(unit(d)*1.0+into*.55+Y*.12)*L*.92; t1 = unit(unit(d)*.75+end*.70)*L*.85; n = max(2, int(np.ceil(L/step)))
        side = unit(np.cross(d, Y)+1e-4); w1, w2 = r.normal(0, wild, 2)*L; ph = r.uniform(0, 6.28)
        for i in range(1, n+1):
            t = i/n; h = np.array([2*t**3-3*t*t+1, t**3-2*t*t+t, -2*t**3+3*t*t, t**3-t*t])
            p = h[0]*a+h[1]*t0+h[2]*target+h[3]*t1; e = np.sin(np.pi*t)
            p = p+side*(w1*e*np.sin(t*7+ph)*.5)+Y*(w2*e*np.sin(t*9+ph*2)*.35)
            k = s.add(p, k)
        return k
    def skeleton(s):
        r, f = s.r, s.f; hang = s.hang; twins = f.get('twins', 1); stems = []
        for w in range(twins):
            a = r.uniform(0, Tau) if w == 0 else a+np.pi+r.uniform(-.5, .5); off = np.array([np.cos(a), 0, np.sin(a)])
            top = (H-1.0 if w == 0 else H*.80) if f['fork'] > 50 else f['fork']+r.uniform(-.2, .3); ph = r.uniform(0, 6.28); wob = .16 if hang else .10
            spread = 0 if twins == 1 else 1.15; k = -1; n = int(top/.45)+2
            for i in range(n+1):
                y = -.9 if i == 0 else -.25 if i == 1 else top*(i-1)/(n-1)-(.0 if i > 1 else 0); u = max(0, y)/H
                p = np.array([0, y, 0])+s.bias*u**1.5+off*(spread*(1-np.exp(-u*3.2))+(.13 if twins > 1 else 0))+np.array([np.sin(y*.62+ph), 0, np.cos(y*.55+ph*1.7)])*wob*min(1, max(0, y)*.5)
                k = s.add(p, k)
            stems.append((k, off))
        s.trunk = len(s.nodes)
        if f['fork'] < 50:
            # Развилка на несколько главных сучьев.
            tip = stems[0][0]; a = r.uniform(0, Tau); m = f['leaders']
            for i in range(m):
                a += Tau/m+r.uniform(-.35, .35); lead = i == 0; t = .80 if lead else r.uniform(.52, .72)
                rad = 0 if lead else s.envelope(a, t)*r.uniform(.34, .50); y = f['base']+t*(H-f['base'])
                s.limb(tip-(0 if lead else min(1, i % 2)), np.array([np.cos(a)*rad, y, np.sin(a)*rad])+s.bias*t, unit(Y+np.array([np.cos(a), 0, np.sin(a)])*.3), .45, .11)
        todo = list(range(len(s.C))); s.anchor = {}
        while todo:
            N = np.array(s.nodes); pl = np.array(s.plen); par = np.array(s.parent); ok = np.ones(len(N), bool); ok[:3] = False
            ok &= N[:, 1] > min(1.2, f['base']*.55)
            T = s.C[todo]-s.O[todo]*s.L[todo][:, None]*.42; D = T[:, None]-N[None]; dist = np.linalg.norm(D, axis=-1)
            dy = D[..., 1]/np.maximum(dist, 1e-3); back = np.zeros(len(N)); q = par >= 0
            into = np.zeros_like(N); into[q] = unit(N[q]-N[par[q]]); cs = (D*into[None]).sum(-1)/np.maximum(dist, 1e-3)
            cost = dist*(1+.55*np.clip(-dy+.05, 0, 1)*(1 if not hang else .6)+.40*np.clip(.15-cs, 0, 1.2))+f['bf']*pl[None]*.55; cost = cost*(1+f.get('steep', 0)*np.clip(.82-dy, 0, 1.2)); cost[:, ~ok] = 1e9
            i, k = np.unravel_index(cost.argmin(), cost.shape); c = todo.pop(i)
            s.anchor[c] = s.limb(k, T[i], s.O[c], .42, .085 if not hang else .05)
    # --- листва
    def foliage(s):
        r, f = s.r, s.f; hang = s.hang; s.cards = [[], [], []]; s.sets = [[], []]; tips = []
        for c in range(len(s.C)):
            C, L, O = s.C[c], s.L[c], s.O[c]
            m = int(260*L*L)+40; d = unit(r.normal(size=(m, 3))); d = d[(d@O) > (-.38 if not hang else -.55)]; sel = []
            sp = s.f.get('tight', .56 if not hang else .52)
            for q in d:
                if all(np.linalg.norm(q-e)*L > sp for e in sel): sel.append(q)
            q = np.array(sel); flat = np.array([1, .84, 1.])
            P = C+q*L*flat*r.uniform(.80, 1.10, (len(q), 1)); n = unit(q/flat)
            # Ни одна веточка не должна торчать внутрь соседнего купола: там она только съедает кадр.
            inside = np.zeros(len(P))
            for j in range(len(s.C)):
                if j != c: inside = np.maximum(inside, 1-np.linalg.norm((P-s.C[j])/flat, axis=1)/s.L[j])
            keep = inside < r.uniform(.10, .50, len(P)); P, n = P[keep], n[keep]
            if len(P) == 0: continue
            boughs = s.group(P, 9 if not hang else 8); knot = s.anchor[c]
            for g in boughs:
                m1 = P[g].mean(0); nn = unit(n[g].mean(0)); base = C-O*L*.10+(m1-C)*.36; e1 = s.limb(knot, base+(m1-base)*.40, unit(m1-C), .40, .07)
                tips.append(e1)
                for h in s.group(P[g], 4.3 if not hang else 3.8):
                    idx = np.array(g)[h]; m0 = P[idx].mean(0); e0 = s.limb(e1, s.nodes[e1]+(m0-s.nodes[e1])*.62, unit(m0-C), .32, .05); tips.append(e0)
                    s.card(1, m0, unit(n[idx].mean(0)), O, C, c)
                    for i in idx: s.card(0, P[i], n[i], O, C, c)
                    s.sets[0].append((m0, unit(n[idx].mean(0)), O, C, c))
            for g in s.group(P, 15 if not hang else 12): s.card(2, P[g].mean(0), unit(n[g].mean(0)), O, C, c); s.sets[1].append((P[g].mean(0), unit(n[g].mean(0)), O, C, c))
        s.tips = tips; s.cards = [np.array(q, dtype=object) for q in s.cards]
        for k in tips:
            j = k
            while j >= 0: s.weight[j] += 1; j = s.parent[j]
    def group(s, P, size):
        """Разбить точки на близкие кучки примерно по size штук."""
        k = max(1, int(round(len(P)/size)))
        if k == 1: return [list(range(len(P)))]
        c = P[s.r.choice(len(P), k, replace=False)]
        for _ in range(7):
            l = np.linalg.norm(P[:, None]-c[None], axis=-1).argmin(1); c = np.array([P[l == i].mean(0) if (l == i).any() else c[i] for i in range(k)])
        return [list(np.nonzero(l == i)[0]) for i in range(k) if (l == i).any()]
    def frame(s, p, n, O, C):
        """Ось от полюса купола к краю, лицо наружу. У берёзы ветви висят."""
        rad = p-C
        if s.f.get('steep'): q = unit(rad*[1, 0, 1]+1e-4); return unit(Y*1.1+q*.42), unit(q+n*.4+Y*.12)
        if s.hang: return unit(-Y+unit(rad*[1, 0, 1]+1e-4)*.16), unit(n*[1, .22, 1]+unit(rad*[1, 0, 1]+1e-4)*.2)
        tan = rad-O*(rad@O); tan = tan-n*(tan@n); k = np.linalg.norm(tan)
        q = tan/k if k > .12 else unit(np.cross(n, [.3, .9, .2]))
        return unit(q+n*.12+Y*.06), unit(n+Y*.10)
    def card(s, level, p, n, O, C, lobe):
        """Карточка лежит на куполе черепицей: лицом наружу, осью от полюса к краю."""
        r, f = s.r, s.f; hang = s.hang; size = (S0, S1, S2)[level]; ax, nn = s.frame(p, n, O, C); mid = .5
        if level:
            q = (.20, .14)[level-1]; ax = unit(ax+r.normal(0, q, 3)); nn = unit(nn+r.normal(0, q*1.1, 3)); cell = r.integers(8, 13) if level == 1 else r.integers(13, 16); scale = r.uniform(.94, 1.10)
        elif hang:
            if r.random() < .60*np.clip(1.35-1.25*max(0, n[1]), .15, 1):
                ax = unit(ax+r.normal(0, .15, 3)); nn = unit(nn+r.normal(0, .42, 3)); cell = r.integers(4, 8); scale = r.uniform(.92, 1.25); mid = .36
            else:
                rad = unit(p-C); ax = unit(rad*.8+n*.6+Y*.35+r.normal(0, .3, 3)); nn = unit(n+Y*.3+r.normal(0, .30, 3)); cell = r.integers(0, 4); scale = r.uniform(.86, 1.14)
        else:
            ax = unit(ax+n*r.uniform(-.06, .52)+r.normal(0, .26, 3)); nn = unit(nn+Y*.18+r.normal(0, .34, 3)); cell = r.integers(0, 4 if f['leaf'] == 'birke' else 8); scale = r.uniform(.84, 1.14); mid = .52
        root = p-ax*size*scale*mid
        nn = unit(nn-ax*(nn@ax)); tone = np.exp(r.normal(0, .10)); warm = r.normal(0, .045)+.05*np.clip(n[1], 0, 1)
        if level: tone, warm = tone**.5, warm*.6
        s.cards[level].append((root, ax, nn, scale*size, int(cell), int(lobe), tone, warm, r.uniform(-1, 1)*(1, .5, .3)[level], r.uniform(.5, 1), r.random() < .5))
    # --- древесина
    def wood(s):
        N = np.array(s.nodes); w = np.array(s.weight); par = np.array(s.parent); f = s.f
        rad = .0075*np.maximum(w, 1)**(1/2.32); ref = 1 if isinstance(s, Busch) else 2; big = f['r0']/max(rad[ref], 1e-6)
        # Толстые сучья подтягиваются к заданному стволу, тонкие веточки остаются тонкими.
        g = np.clip((rad-.0075)/(rad[ref]-.0075+1e-9), 0, 1); rad = rad*(1+(big-1)*g**.62)
        y = N[:, 1]; low = np.arange(len(N)) < s.trunk
        rad = np.where(low, rad*(1+.42*np.exp(-np.maximum(0, y)/.34)), rad); s.rad = rad
        kids = [[] for _ in N]
        for i, p in enumerate(par):
            if p >= 0: kids[p].append(i)
        s.chains = []; stack = [(i, -1) for i in range(len(N)) if par[i] < 0]
        while stack:
            i, p = stack.pop(); chain = [] if p < 0 else [p]; k = i
            while True:
                chain.append(k); ks = [q for q in kids[k] if w[q] > 0]
                if not ks: break
                best = max(ks, key=lambda q: rad[q]); stack += [(q, k) for q in ks if q != best]; k = best
            if len(chain) > 1: s.chains.append((chain, p >= 0))
    def tubes(s, level):
        """Трубки: вершины, нормали, uv как у прежней коры, цвет, данные (гибкость, радиус)."""
        N = np.array(s.nodes); V, F = [], []; cut = (.0135, .028, .055)[level]; count = 0
        r = np.random.default_rng(s.f['seed']+5)
        for chain, branch in s.chains:
            R = s.rad[chain].copy(); P = N[chain].copy()
            if branch: R[0] = R[1]*1.18
            keep = R >= cut
            if keep.sum() < 2 or R[1] < cut*1.15: continue
            last = np.nonzero(keep)[0][-1]+1; P, R = P[:last+1], R[:last+1].copy()
            if last+1 > len(chain)-1 or level == 0: R[-1] = min(R[-1], .006)
            thin = R.max() < .034
            if level or thin: # реже кольца
                i = np.unique(np.r_[0, 1, np.arange(1, len(P), 2 if level < 2 else 3), len(P)-1]); P, R = P[i], R[i]
            top = R.max(); sides = (14, 8, 6)[level] if top > .15 else (7, 5, 4)[level] if top > .065 else (4, 3, 3)[level] if top > .034 else 3
            L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; T = np.gradient(P, axis=0) if len(P) > 2 else np.repeat((P[1:]-P[:1]), 2, 0); T = unit(T)
            u = unit(np.cross(T[0], [0, 0, 1.] if abs(T[0][2]) < .9 else [1., 0, 0])); scale = 1.293 if top > .49 else 1.487 if top > .224 else 1.967
            num = max(1, round(Tau*R[min(1, len(R)-1)]*scale*.826)); seed = r.random(); ph = r.uniform(0, 6.28); base = count
            trunk = not branch
            for i in range(len(P)):
                u = unit(u-T[i]*(u@T[i])); v = np.cross(T[i], u); a = np.arange(sides+1)/sides*Tau
                n = u*np.cos(a)[:, None]+v*np.sin(a)[:, None]
                lobes = .055*np.sin(a*3+ph+L[i]*.5)+.035*np.sin(a*5+ph*2-L[i]*.4); foot = np.exp(-max(0, P[i][1])/.38) if trunk else 0
                k = 1+(lobes+foot*.26*np.maximum(0, np.sin(a*4+ph))) if top > .08 else np.ones_like(a)
                p = P[i]+n*(R[i]*k)[:, None]; f = i/(len(P)-1)
                flex = 0 if trunk else np.clip(1-R[i]/.09, 0, 1)*.5*f
                for j in range(sides+1):
                    V.append((*p[j], *n[j], a[j]/Tau*num+seed, -L[i]*scale, .96+.05*np.sin(a[j]+ph), flex, R[i]))
                    if i and j: F.append((count-sides-2, count-sides-1, count)); F.append((count, count-1, count-sides-2))
                    count += 1
        return np.array(V, 'float32').reshape(-1, 11), np.array(F, 'int32').reshape(-1, 3)
    # --- затенение
    def shadow(s, cell=.40):
        lo = np.array([-9.2, -1, -9.2]); n = np.array([47, 47, 47]); g = np.zeros(n, 'float32')
        for root, ax, nn, size, c, *_ in s.cards[0]:
            for t in (.3, .5, .7, .88):
                i = np.floor((root+ax*size*t-lo)/cell).astype(int)
                if (i >= 0).all() and (i < n).all(): g[tuple(i)] += size*size*.42*.25
        g = gaussian_filter(g, .85)/cell**3; s.grid, s.lo, s.cell = g, lo, cell
        k = np.arange(42)+.5; ph = np.arccos(1-2*k/42); th = np.pi*(1+5**.5)*k; s.dirs = np.stack([np.cos(th)*np.sin(ph), np.cos(ph), np.sin(th)*np.sin(ph)], 1)
    def light(s, P):
        """Пропускание к точкам: небо одним числом, солнце — четыре коэффициента."""
        P = np.asarray(P, 'float32')
        if len(P) == 0: return np.zeros(0), np.zeros((0, 4))
        steps = np.arange(1, 21)*.42-.12; T = np.zeros((len(P), len(s.dirs)), 'float32')
        for j, d in enumerate(s.dirs):
            q = (P[:, None]+d*steps[None, :, None]-s.lo)/s.cell-.5
            v = map_coordinates(s.grid, q.reshape(-1, 3).T, order=1, mode='constant').reshape(len(P), -1); T[:, j] = np.exp(-.50*v.sum(1)*.42)
        up = s.dirs[:, 1]; w = np.where(up > 0, .30+.70*up, .16); sky = (T*w).sum(1)/w.sum()
        W = np.where(up > -.05, 1., .12); A = np.concatenate([s.dirs, np.ones((len(s.dirs), 1))], 1); M = np.linalg.solve((A*W[:, None]).T@A, (A*W[:, None]).T)
        return sky, T@M.T
    # --- сетка листвы
    def leaves(s, level, trim):
        """Карточка из 2 полос вдоль и level-зависимых полос поперёк, выгнута и обрезана по рисунку."""
        V, F, A = [], [], []; count = 0; cols = (1, 2, 2)[level]; rows = 2; f = s.f; hang = s.hang
        for root, ax, nn, size, cell, lobe, tone, warm, curl, bow, flip in s.cards[level]:
            side = np.cross(ax, nn); C = s.C[lobe]; tr = trim[cell]; sg = -1 if flip else 1
            for i in range(rows+1):
                t = i/rows; w = tr[i]; way = unit(side*np.cos(curl*.35*t)+nn*np.sin(curl*.35*t))
                c = root+ax*size*(t*(1+FOOT)-FOOT)-nn*size*(.16*bow*t*t if not hang else .05*t*t)+(-Y*size*.05*t*t if not hang else 0)
                for j in range(cols+1):
                    x = (j/cols*2-1); xx = (w[0]+(w[1]-w[0])*(j/cols)); p = c+way*size*xx*sg-nn*size*(.20*xx*xx)
                    # Направление освещения: купол, вся крона и собственный наклон карточки.
                    q = unit(p-(C-s.O[lobe]*s.L[lobe]*.35)); crown = unit((p-np.array([s.bias[0]*.4, 8.2, s.bias[2]*.4]))*[1, .7, 1]); nrm = unit(q*.62+crown*.22+nn*.34+way*sg*xx*.35+Y*.16)
                    u, v = cell % 4*.25+.25*(xx+.5), cell//4*.25+.25*(1-t)
                    u = np.clip(u, cell % 4*.25+.0012, cell % 4*.25+.2488); v = np.clip(v, cell//4*.25+.0012, cell//4*.25+.2494)
                    young = .90+.16*t; g = tone*young
                    V.append((*p, *nrm, u, v, g*(1+warm*1.1), g*(1+warm*.25), g*(1-warm), .22+.78*t*(1.15 if hang else 1)))
                    if i and j: F.append((count-cols-2, count-cols-1, count)); F.append((count, count-1, count-cols-2))
                    count += 1
        V = np.array(V, 'float32'); sky, sun = s.light(V[:, :3]+V[:, 3:6]*.12)
        return V, np.array(F, 'int32'), sky, sun

# Кусты растут из земли пучком стеблей. Считаются в увеличенном масштабе и при записи уменьшаются:
# карточки те же, лист вдвое мельче, чем на дереве. Размер прототипа около 1,9 м, как у прежних кустов.
SHRUBS = {
    'sambucus':        dict(leaf='linde', bark=2, r0=.060, H=3.2, R=1.95, lob=(.70, 1.05), seed=211),
    'sambucusLight':   dict(leaf='linde', bark=2, r0=.052, H=3.5, R=1.70, lob=(.62, .95), seed=223),
    'blackthorn':      dict(leaf='buche', bark=2, r0=.056, H=2.9, R=2.05, lob=(.62, .98), seed=239),
    'blackthornBroad': dict(leaf='eiche', bark=2, r0=.056, H=2.7, R=2.35, lob=(.66, 1.02), seed=251),
    'silverleaf':      dict(leaf='ahorn', bark=2, r0=.054, H=3.5, R=1.75, lob=(.66, .98), seed=263, fruit=12),
    'silverleafTall':  dict(leaf='buche', bark=2, r0=.052, H=3.9, R=1.60, lob=(.60, .92), seed=277),
    'dogrose':         dict(leaf='birke', bark=2, r0=.040, H=2.7, R=2.15, lob=(.60, .92), seed=283, fruit=14, stiff=True),
    'dogroseOpen':     dict(leaf='eiche', bark=2, r0=.044, H=2.6, R=2.05, lob=(.56, .88), seed=307, fruit=10),
}
SMALL = .60
class Busch(Baum):
    def __init__(s, name):
        s.name = name; s.f = dict(bf=.25, fork=0, base=0, lean=.12, prof='dome', tight=.41, **SHRUBS[name]); s.hang = s.f['leaf'] == 'birke' and not s.f.get('stiff'); s.r = np.random.default_rng(s.f['seed']*101+7)
        s.nodes = []; s.parent = []; s.plen = []; s.weight = []
        s.shape(); s.skeleton(); s.foliage(); s.wood(); s.shadow(.30)
    def shape(s):
        r, f = s.r, s.f; a1, a2 = r.uniform(0, Tau, 2); s.bias = np.array([np.cos(a1), 0, np.sin(a1)])*f['lean']; C, L = [], []
        for k in range(2600):
            l = r.uniform(*f['lob']); th = r.uniform(0, Tau); t = r.uniform(0, 1)**1.25; inner = k > 2000
            R = f['R']*np.sqrt(max(.02, 1-(t*.95)**2.2))*(1+.16*np.sin(th*2+a1)+.11*np.sin(3*th+a2)); q = max(0, R-l*.72)*(r.uniform(0, .5) if inner else 1)
            p = np.array([np.cos(th)*q, l*.26+t*(f['H']-l*1.10), np.sin(th)*q])+s.bias*t
            if all(np.linalg.norm((p-c)*[1, 1.1, 1]) > (.66 if not inner else .80)*(l+m) for c, m in zip(C, L)): C.append(p); L.append(l)
        s.C, s.L = np.array(C), np.array(L); s.O = unit(unit((s.C-np.array([0, f['H']*.22, 0]))*[1, .8, 1])+Y*.30)
    def skeleton(s):
        r, f = s.r, s.f; k = s.add([0, -.55, 0], -1); k = s.add([0, -.22, 0], k); s.trunk = 3; roots = []
        for i in range(r.integers(6, 9)):
            a = i*2.4+r.uniform(-.4, .4); d = np.array([np.cos(a), 0, np.sin(a)]); roots.append(s.add(d*r.uniform(.05, .20)+Y*r.uniform(-.05, .05), k)); roots[-1] = s.add(s.nodes[-1]+d*r.uniform(.02, .10)+Y*r.uniform(.16, .30), roots[-1])
        todo = list(range(len(s.C))); s.anchor = {}
        while todo:
            N = np.array(s.nodes); pl = np.array(s.plen); T = s.C[todo]-s.O[todo]*s.L[todo][:, None]*.45; D = T[:, None]-N[None]; dist = np.linalg.norm(D, axis=-1)
            cost = dist*(1+.8*np.clip(-D[..., 1]/np.maximum(dist, 1e-3)+.05, 0, 1))+.30*pl[None]; cost[:, :3] = 1e9
            i, k = np.unravel_index(cost.argmin(), cost.shape); c = todo.pop(i); s.anchor[c] = s.limb(k, T[i], s.O[c], .34, .07)
    def frame(s, p, n, O, C):
        if s.f['leaf'] != 'birke': return Baum.frame(s, p, n, O, C)
        rad = unit(p-C); return unit(rad+n*.3-Y*.25), unit(n+Y*.35)
def trims(leaf):
    """Полуширины плиток на трёх высотах по их покрытию."""
    a = np.asarray(Image.open(karten/f'fl2_{leaf}.png'))[..., 3].astype(float)/255; n = a.shape[0]//4; out = []
    for c in range(16):
        q = a[c//4*n:(c//4+1)*n, c % 4*n:(c % 4+1)*n] > .30; x = (np.arange(n)+.5)/n-.5; lo, hi = [], []
        for y0, y1 in ((.80, 1.), (.62, .86), (.30, .66), (.12, .34), (0, .16)):
            m = q[int(y0*n):int(y1*n)].any(0); i = np.nonzero(m)[0]
            lo.append(x[i[0]] if len(i) else -.05); hi.append(x[i[-1]] if len(i) else .05)
        # узлы v=1 (основание), .5, 0 — прямая между ними должна накрыть рисунок
        mid = (min(lo[1], lo[2], lo[3])-.004, max(hi[1], hi[2], hi[3])+.004)
        foot = (min(-.03, 2*min(lo[0], lo[1]*.80)-mid[0]*.95), max(.03, 2*max(hi[0], hi[1]*.80)-mid[1]*.95)); top = (min(lo[4], 2*lo[3]-mid[0]), max(hi[4], 2*hi[3]-mid[1]))
        lim = lambda p: (float(np.clip(p[0], -.5, -.02)), float(np.clip(p[1], .02, .5))); out.append((lim(foot), lim(mid), lim(top)))
    return out

# --- просмотр: тот же снимок глубины, что и у веток
class Look:
    def __init__(s, leaf):
        C = np.asarray(Image.open(karten/f'fl2_{leaf}.png')).astype('float32')/255; D = np.asarray(Image.open(karten/f'fl2_{leaf}_d.png')).astype('float32')/255
        D = cv.resize(D, (C.shape[1], C.shape[0]), interpolation=cv.INTER_LINEAR)
        M = np.concatenate([lin(C[..., :3])*C[..., 3:], C[..., 3:], D*C[..., 3:]], -1); s.levels = [M]
        while s.levels[-1].shape[0] > 128:
            q = s.levels[-1]; s.levels.append(cv.resize(q, (q.shape[1]//2, q.shape[0]//2), interpolation=cv.INTER_AREA))
    def at(s, uv, texels, shape):
        """texels — сколько пикселей экрана приходится на плитку."""
        k = 0
        while k < len(s.levels)-1 and s.levels[k].shape[0]//4 > texels*1.3: k += 1
        M = s.levels[k]; n = M.shape[0]; m = map_x = uv[:, 0]*n-.5; y = uv[:, 1]*n-.5
        mx, my = m.astype('float32').reshape(shape), y.astype('float32').reshape(shape)
        q = cv.remap(M[..., :4], mx, my, cv.INTER_LINEAR).reshape(-1, 4); d = cv.remap(M[..., 4:], mx, my, cv.INTER_LINEAR).reshape(-1, 4)
        a = np.maximum(q[:, 3:4], 1e-4); return q[:, :3]/a, q[:, 3], d/a
def compose(name, px=512, ss=2):
    """Плитки ветвей и суков — снимки настоящих кучек побегов с купола, в рамке их карточки."""
    b = Baum(name); leaf = b.f['leaf']; L = Look(leaf); r = np.random.default_rng(b.f['seed']+77); tiles = []
    for level, count in ((0, 5), (1, 3)):
        S = (S1, S2)[level]; ppm = px*ss/S; lobes = np.array([q[5] for q in b.cards[0]]); mids = np.array([q[0]+q[1]*q[3]*.5 for q in b.cards[0]]); face = np.array([q[2] for q in b.cards[0]]); pool = []
        for m0, n, O, C, c in b.sets[level]:
            ax, nn = b.frame(m0, n, O, C); nn = unit(nn-ax*(nn@ax)); side = np.cross(ax, nn); d = mids-m0; reach = np.maximum(np.abs(d@side), np.abs(d@ax))
            # Все побеги того же купола, которые видны в рамке карточки; повёрнутые ребром пропускаются.
            idx = np.nonzero((lobes == c) & (reach < S*.5-.36) & (np.abs(face@nn) > .34) & (d@nn > -.55*(level+1)))[0]; pool.append((-len(idx), len(pool), m0, ax, nn, side, idx))
        pool.sort(key=lambda q: q[:2]); pool = pool[len(pool)//12:]
        for _, _, m0, ax, nn, side, idx in pool[:count*3:3]:
            R = np.stack([side, ax, nn]); film = Film(px*ss, px*ss, 12); root = m0-ax*S*.5
            for q in idx:
                r0, a0, n0, size, cell, lobe, tone, warm, curl, bow, flip = b.cards[0][q]; sd = np.cross(a0, n0)*(-1 if flip else 1); own = r.random()
                k = int(size*ppm*1.35); gu, gv = np.meshgrid((np.arange(k)+.5)/k, (np.arange(k)+.5)/k); u, v = gu.ravel(), gv.ravel()
                uv = np.stack([cell % 4*.25+.25*u, cell//4*.25+.25*(1-v)], 1); t, a, d = L.at(uv, size*ppm, (k, k)); m = a > .42; u, v, t, d = u[m], v[m], t[m], d[m]
                P = r0+a0*(size*(v*(1+FOOT)-FOOT))[:, None]+sd*(size*(u-.5))[:, None]-n0*(size*(.16*bow*v*v+.20*(u-.5)**2))[:, None]
                p = (P-root)@R.T; e = d[:, :2]*2-1; z = np.sqrt(np.clip(1-(e**2).sum(1), .02, 1)); nw = (e[:, :1]*sd+e[:, 1:2]*a0+z[:, None]*n0)@R.T; back = nw[:, 2] < 0; nw[back] *= -1
                g = tone*(.92+.12*v[:, None]); c = t*np.concatenate([g*(1+warm*1.1), g*(1+warm*.25), g*(1-warm)], 1)
                film.put(np.floor(p[:, 0]*ppm+px*ss/2).astype('int32'), np.floor(px*ss-(p[:, 1]+FOOT*S)*ppm).astype('int32'), p[:, 2], np.concatenate([c, nw, d[:, 2:3], (own*.78+d[:, 3:4]*.22), np.zeros((len(c), 4))], 1))
            film.flush(); q = Canvas(S, S, ppm, foot=FOOT*S); q.a = film.z > -1e8; q.z = film.z; o = q.shade((.03, .07, .15, .30, .5), 12, .22).reshape(-1)
            w = q.a.astype('float32'); down = lambda x: cv.resize(x.reshape(px*ss, px*ss, -1).astype('float32'), (px, px), interpolation=cv.INTER_AREA).reshape(px, px, -1); a = down(w); aa = np.maximum(a, 1e-5)
            tiles.append(dict(rgb=down(film.v[:, :3]*w[:, None])/aa, a=a[..., 0], n=down(film.v[:, 3:6]*w[:, None])/aa, ao=(down((film.v[:, 6]*(.35+.65*o)*w)[:, None])/aa)[..., 0], id=(down((film.v[:, 7]*w)[:, None])/aa)[..., 0]))
    C = np.asarray(Image.open(karten/f'fl2_{leaf}.png')).copy(); D = np.asarray(Image.open(karten/f'fl2_{leaf}_d.png')).copy(); h = px//2; f8 = lambda x: (np.clip(x, 0, 1)*255+.5).astype('uint8')
    for k, q in enumerate(tiles):
        c = k+8; y, x = c//4*px, c % 4*px; a = q['a'].copy(); a[:2] = 0; a[-1:] = 0; a[:, :2] = 0; a[:, -2:] = 0
        C[y:y+px, x:x+px] = f8(np.concatenate([srgb(spill(q['rgb'], a)), a[..., None]], -1)); e = spill(np.concatenate([np.clip(q['n'][..., :2], -1, 1)*.5+.5, q['ao'][..., None], q['id'][..., None]], -1), a)
        D[y//2:y//2+h, x//2:x//2+h] = f8(cv.resize(e, (h, h), interpolation=cv.INTER_AREA))
    Image.fromarray(C, 'RGBA').save(karten/f'fl2_{leaf}.png'); Image.fromarray(D, 'RGBA').save(karten/f'fl2_{leaf}_d.png'); print(leaf, 'составные плитки, покрытие', [round(float((q['a'] > .42).mean()), 2) for q in tiles], flush=True)
class Film:
    """Буфер глубины с произвольным числом каналов. Точки сбрасываются порциями."""
    def __init__(s, w, h, k): s.w, s.h = w, h; s.z = np.full(w*h, -1e9, 'float32'); s.v = np.zeros((w*h, k), 'float32'); s.wait = []; s.load = 0
    def put(s, x, y, z, v):
        ok = (x >= 0) & (x < s.w) & (y >= 0) & (y < s.h); s.wait.append(((y[ok]*s.w+x[ok]).astype('int32'), z[ok].astype('float32'), v[ok].astype('float32'))); s.load += len(x)
        if s.load > 1_500_000: s.flush()
    def flush(s):
        if not s.wait: return
        i, z, v = (np.concatenate(q) for q in zip(*s.wait)); s.wait = []; s.load = 0
        o = np.argsort(z, kind='stable'); last = np.full(s.w*s.h, -1, 'int32'); last[i[o]] = o.astype('int32')
        c = np.nonzero(last >= 0)[0]; k = last[c]; win = z[k] > s.z[c]; c, k = c[win], k[win]; s.z[c] = z[k]; s.v[c] = v[k]
def picture(b, yaw, ppm, level=0, sun=(-.52, .60, .60), size=(17.5, 17.5), centre=8.0, atlas=None):
    """Ортогональный снимок дерева. Каналы: цвет 3, нормаль 3, открытость, номер, небо, солнце 4, вид 1."""
    trim = trims(b.f['leaf']); L = Look(b.f['leaf']); V, F, sky, sunk = b.leaves(level, trim); c, sn = np.cos(yaw), np.sin(yaw)
    rot = np.array([[c, 0, sn], [0, 1, 0], [-sn, 0, c]], 'float32'); w_, h_ = int(round(size[0]*ppm)), int(round(size[1]*ppm)); foot = size[1]/2-centre
    film = Film(w_, h_, 14); px = lambda q: (np.floor(q[:, 0]*ppm+w_*.5).astype('int32'), np.floor(h_-(q[:, 1]+foot)*ppm).astype('int32'))
    cols = (1, 2, 2)[level]; per = 3*(cols+1); P = V[:, :3]@rot.T; N = V[:, 3:6]@rot.T
    # Все карточки одного уровня считаются пачками на общей сетке точек.
    base = np.arange(0, len(V), per); Q = np.concatenate([np.stack([base+i*(cols+1)+j, base+i*(cols+1)+j+1, base+(i+1)*(cols+1)+j+1, base+(i+1)*(cols+1)+j], 1) for i in range(2) for j in range(cols)]); S_ = (S0, S1, S2)[level]*(getattr(b, 'scale', 1.))
    n1, n2 = max(3, int(S_/cols*ppm*1.25)), max(3, int(S_*.5*ppm*1.4)); gu, gv = np.meshgrid((np.arange(n1)+.5)/n1, (np.arange(n2)+.5)/n2); u_, v_ = gu.ravel(), gv.ravel(); w = np.stack([(1-u_)*(1-v_), u_*(1-v_), u_*v_, (1-u_)*v_], 1).astype('float32')
    data = np.concatenate([P, N, V[:, 6:8], V[:, 8:11], sky[:, None], sunk], 1).astype('float32'); step = max(1, 400_000//len(w))
    for k in range(0, len(Q), step):
        q = Q[k:k+step]; e1 = unit(P[q[:, 1]]-P[q[:, 0]]); e2 = unit(P[q[:, 3]]-P[q[:, 0]]); tx = e1*np.where(V[q[:, 1], 6] >= V[q[:, 0], 6], 1, -1)[:, None]; gn = unit(np.cross(tx, e2)); gn = np.where(gn[:, 2:] > 0, gn, -gn)
        x = np.einsum('pc,qcd->qpd', w, data[q], optimize=True).reshape(-1, data.shape[1]); t, a, d = L.at(x[:, 6:8], S_*ppm, (len(q)*n2, n1)); m = np.nonzero(a > .42)[0]; card = m//len(w); x, t, d = x[m], t[m], d[m]
        nn = d[:, :2]*2-1; nz = np.sqrt(np.clip(1-(nn**2).sum(1), .02, 1)); ln = unit(nn[:, :1]*tx[card]+nn[:, 1:2]*e2[card]+nz[:, None]*gn[card]); nor = unit(ln*.60+unit(x[:, 3:6])*.66)
        film.put(*px(x[:, :3]), x[:, 2], np.concatenate([t*x[:, 8:11], nor, d[:, 2:4], x[:, 11:16], np.full((len(x), 1), 2., 'float32')], 1))
    BV, BF = b.tubes(level); BP = BV[:, :3]@rot.T; BN = BV[:, 3:6]@rot.T; tone = [hexl(0x5c5142), hexl(0xb9b4a8), hexl(0x5b5348)][b.f['bark']]; sk, su = b.light(BV[:, :3]+BV[:, 3:6]*.2)
    for t in BF:
        e = max(np.linalg.norm(BP[t[1]]-BP[t[0]]), np.linalg.norm(BP[t[2]]-BP[t[0]])); m = max(2, int(e*ppm*1.5)); u = (np.arange(m)+.5)/m; uu, vv = np.meshgrid(u, u); q = uu+vv <= 1.02; w = np.stack([1-uu[q]-vv[q], uu[q], vv[q]], 1).astype('float32')
        p = w@BP[t]; n = unit(w@BN[t]); film.put(*px(p), p[:, 2], np.concatenate([np.broadcast_to(tone, (len(w), 3)), n, np.ones((len(w), 1)), np.zeros((len(w), 1)), (w@sk[t])[:, None], w@su[t], np.ones((len(w), 1))], 1))
    film.flush()
    if atlas: return film
    v = film.v; sd = unit(np.array(sun)); own = sd@rot
    vis = smooth(.02, .74, v[:, 9:12]@own+v[:, 12]); nl = v[:, 3:6]@sd; o = v[:, 6]; up = v[:, 4]*.5+.5; leaf = v[:, 13] > 1.5
    ray = mix(.10, 1, vis)*mix(.42, 1, smooth(.16, .86, o)); direct = np.clip(nl, 0, 1)*ray*3.; thru = np.where(leaf, (1-np.clip(nl, 0, 1))*ray*.62*(.55+.45*o), 0)
    amb = o*mix(.24, 1, np.clip(v[:, 8]*1.18, 0, 1))*(.35+.75*up)
    c = v[:, :3]*(direct[:, None]*np.array([1, .94, .82])+amb[:, None]*np.array([.80, .95, 1.18])*.95)+np.array([1.10, 1.16, .34])*np.maximum(v[:, :3], 1e-5)**.86*thru[:, None]
    return np.where((film.z > -1e8)[:, None], c, np.array([.42, .55, .74])*.95).reshape(h_, w_, 3)
def store(trees, path):
    """fl2_baum.dat: читает World/Laub.cs."""
    with open(path, 'wb') as f:
        f.write(struct.pack('<ii', 0x42324c47, len(trees)))
        text = lambda q: f.write(bytes([len(q)])+q.encode())
        for b in trees:
            small = SMALL if isinstance(b, Busch) else 1.25 if b.name in COLUMNS else 1.; text(b.name); text(b.f['leaf']); f.write(struct.pack('<ii', b.f['bark'], int(small < 1))); trim = trims(b.f['leaf'])
            # Гроздья висят на внешних побегах.
            r = np.random.default_rng(b.f['seed']+9); outer = [q for q in b.cards[0] if q[2][1] > -.1 and q[0][1] > .8]; r.shuffle(outer); spots = [q[0]+q[1]*q[3]*.45+q[2]*.03 for q in outer[:b.f.get('fruit', 0)]]
            f.write(struct.pack('<i', len(spots))); f.write((np.array(spots, '<f4').reshape(-1, 3)*small).astype('<f4').tobytes())
            for level in range(3):
                V, F = b.tubes(level); sky, _ = b.light(V[:, :3]+V[:, 3:6]*.2); V = V.copy(); V[:, 8] *= .42+.58*np.clip(sky*1.2, 0, 1); V[:, :3] *= small; V[:, 10] *= small
                f.write(struct.pack('<ii', len(V), len(F))); f.write(V.astype('<f4').tobytes()); f.write(F.astype('<u2').tobytes())
                V, F, sky, sun = b.leaves(level, trim); c = np.clip(V[:, 8:11]*.6, 0, 1)**(1/1.63); assert len(V) < 65536
                q = np.concatenate([V[:, :3]*small, V[:, 3:8], c, V[:, 11:12], sky[:, None], np.clip(sun[:, :3], -1, 1), np.clip(sun[:, 3:], 0, 1)], 1)
                f.write(struct.pack('<ii', len(V), len(F))); f.write(q.astype('<f2').tobytes()); f.write(F.astype('<u2').tobytes())
    print(path.name, round(path.stat().st_size/1e6, 2), 'МБ', flush=True)
def hedge():
    """fl2_busch: восемь кустов 4x2 для дальних зарослей, плитка 3,0x2,0 м, свет неба уже внутри цвета."""
    n = (384, 256); C = np.zeros((512, 1536, 4), 'float32')
    for k, name in enumerate(SHRUBS):
        b = Busch(name); ppm = n[0]*2/(3./SMALL); film = picture(b, .7+k, ppm, 0, size=(3./SMALL, 2./SMALL), centre=1./SMALL-.10, atlas=True); v = film.v; w = (film.z > -1e8).astype('float32')
        down = lambda x: cv.resize(x.reshape(n[1]*2, n[0]*2, -1).astype('float32'), n, interpolation=cv.INTER_AREA).reshape(n[1], n[0], -1); a = down(w); aa = np.maximum(a, 1e-5)
        o = np.where(v[:, 13] > 1.5, .38+.62*v[:, 6]*np.clip(v[:, 8]*1.3, 0, 1), .5); q = down(v[:, :3]*(o*w)[:, None])/aa; a = a[..., 0].copy(); a[:2] = 0; a[:, :3] = 0; a[:, -3:] = 0
        y, x = k//4*n[1], k % 4*n[0]; C[y:y+n[1], x:x+n[0]] = np.concatenate([srgb(spill(q, a, (3, 7, 15, 31))), a[..., None]], -1)
    Image.fromarray((np.clip(C, 0, 1)*255+.5).astype('uint8'), 'RGBA').save(karten/'fl2_busch.png'); print('fl2_busch', flush=True)
CELL, WIDE, MIDDLE = 448, 20.48, 8.39
def stamp(b, side, ss=2):
    """Отпечаток дерева для дальнего плана, вид по нормали плоскости RY(side*60)."""
    film = picture(b, -side*np.pi/3, CELL*ss/WIDE, 0, size=(WIDE, WIDE), centre=MIDDLE, atlas=True); n = CELL*ss; v = film.v; w = (film.z > -1e8).astype('float32')
    down = lambda x: cv.resize((x.reshape(n, n, -1)).astype('float32'), (CELL, CELL), interpolation=cv.INTER_AREA).reshape(CELL, CELL, -1); a = down(w); aa = np.maximum(a, 1e-5)
    leaf = v[:, 13] > 1.5; o = np.where(leaf, v[:, 6]*mix(.24, 1, np.clip(v[:, 8]*1.18, 0, 1)), mix(.13, 1, np.clip(v[:, 8]*1.15, 0, 1)**1.3))
    return dict(rgb=down(v[:, :3]*w[:, None])/aa, a=a[..., 0], n=down(v[:, 3:6]*w[:, None])/aa, ao=(down((o*w)[:, None])/aa)[..., 0], id=(down((v[:, 7]*w)[:, None])/aa)[..., 0])
def kept(b, side):
    """Отпечаток из запаса, если дерево и плитки с тех пор не менялись."""
    f = karten/f'stamp_{b.name}_{side}.npz'; src = [karten/f"fl2_{b.f['leaf']}.png", Path(__file__)]
    if f.exists() and all(f.stat().st_mtime > q.stat().st_mtime for q in src[:1]):
        with np.load(f) as z: return {k: z[k].astype('float32') for k in z.files}
    q = stamp(b, side); np.savez_compressed(f, **{k: v.astype('float16') for k, v in q.items()}); return q
def forest(trees):
    """Атлас дальних деревьев 9x6: хвойные берутся из прежнего, лиственные снимаются с новых крон."""
    old = np.asarray(Image.open(tex/'arboretum.png').convert('RGBA')).astype('float32')/255; nor = np.asarray(Image.open(tex/'canopy_normals.png').convert('RGB')).astype('float32')/255; r = np.random.default_rng(5)
    H_, W_ = old.shape[:2]; C = old.copy()
    if (karten/'nadel0.png').exists():
        # Хвойные, снятые игрой с её же моделей (ключ crowns=), вдвое крупнее плитки.
        q = [np.asarray(Image.open(karten/f'nadel{i}.png').convert('RGBA')).astype('float32')/255 for i in range(3)]; a = q[0][..., 3]*(q[0][..., 3] > .5); h, w = 3*CELL, 9*CELL
        down = lambda x: cv.resize((x*a[..., None]).astype('float32'), (w, h), interpolation=cv.INTER_AREA).reshape(h, w, -1)/np.maximum(cv.resize(a, (w, h), interpolation=cv.INTER_AREA), 1e-5)[..., None]
        al = cv.resize((a > .5).astype('float32'), (w, h), interpolation=cv.INTER_AREA); rgb = down(lin(q[0][..., :3])); dat = np.concatenate([down(q[1][..., :3]), down(q[2][..., :1])], -1)
        C[:h] = np.concatenate([srgb(spill(rgb, al, (3, 7, 15, 31))), al[..., None]], -1); live = spill(dat, al, (3, 7, 15, 31))
    else: live = None
    g = gaussian_filter(r.normal(size=(H_, W_)), 2.2); g = .5+.5*np.clip(g/g.std()*.55, -1, 1); D = np.concatenate([nor[..., :2], np.full((H_, W_, 1), .80, 'float32'), g[..., None].astype('float32')], -1)
    if live is not None: D[:live.shape[0]] = live
    f8 = lambda x: (np.clip(x, 0, 1)*255+.5).astype('uint8'); half = []; k = 27
    for b in trees:
        own = np.zeros(7)
        for side in range(3):
            q = kept(b, side); a = q['a'].copy(); a[:3] = 0; a[-3:] = 0; a[:, :3] = 0; a[:, -3:] = 0; y, x = k//9*CELL, k % 9*CELL; k += 1
            C[y:y+CELL, x:x+CELL] = np.concatenate([srgb(spill(q['rgb'], a, (3, 7, 15, 31))), a[..., None]], -1); D[y:y+CELL, x:x+CELL] = spill(np.concatenate([np.clip(q['n'][..., :2], -1, 1)*.5+.5, q['ao'][..., None], q['id'][..., None]], -1), a, (3, 7, 15, 31))
            bands = [-1.6, 1.8, 4.7, 8.5, 12, 15.39, 18.3]; row = lambda h: int(np.clip((MIDDLE+WIDE/2-h)/WIDE*CELL, 0, CELL)); xs = np.abs((np.arange(CELL)+.5)/CELL-.5)*WIDE
            for i, h in enumerate(bands):
                lo, hi = bands[max(0, i-1)], bands[min(6, i+1)]; m = (a[row(hi):row(lo)+1] > .3).any(0); own[i] = max(own[i], xs[m].max() if m.any() else .4)
        half.append(own); print(b.name, 'полуширина', np.round(own, 2), flush=True)
    Image.fromarray(f8(C), 'RGBA').save(karten/'fl2_arboretum.png'); Image.fromarray(f8(D), 'RGBA').save(karten/'fl2_arboretum_d.png')
    for i in range(3): print('Envelopes', ['oak', 'birch', 'maple'][i], ','.join(f'{x:.2f}f' for x in np.max(half[i*3:i*3+3], 0)+.12))
if __name__ == '__main__':
    if '--tiles' in sys.argv:
        for n in ('oak', 'oakPasture', 'birch', 'maple', 'mapleHill'): compose(n)
    names = [a for a in sys.argv[1:] if a[0] != '-']; names = [] if names == ['none'] else names[0].split(',') if names else list(FORMS); board = []
    for n in names:
        t = time.time(); b = Busch(n) if n in SHRUBS else Baum(n); tr = trims(b.f['leaf']); info = []
        for l in range(3):
            q = b.tubes(l); info.append((len(b.cards[l]), len(b.cards[l])*(4, 8, 8)[l], len(q[1])))
        print(n, 'куполов', len(b.C), 'карточек/тр. листвы/тр. коры', info, f'{time.time()-t:.1f} с', flush=True)
        sh = n in SHRUBS; row = [cv.resize(picture(b, a, 60 if not sh else 170, l, size=(5.4, 5.4) if sh else (17.5, 17.5), centre=2. if sh else 8.), (560, 560), interpolation=cv.INTER_AREA) for a, l in ((.4, 0), (2.2, 0), (.4, 1), (.4, 2))]; board.append(np.concatenate(row, 1))
        print('  снимки', f'{time.time()-t:.1f} с', flush=True)
    if board: Image.fromarray((srgb(np.concatenate(board, 0))*255).astype('uint8')).save(root/'Temp/claude/flora2_baum.jpg', quality=93)
    if '--gallery' in sys.argv:
        ims = []
        for n in list(FORMS)+list(SHRUBS):
            sh = n in SHRUBS; b = Busch(n) if sh else Baum(n); im = picture(b, .9, 40 if not sh else 120, 0, size=(5.6, 4.4) if sh else (17.5, 17.5), centre=1.75 if sh else 8.)
            im = srgb(cv.resize(im, (420, 420 if not sh else 330), interpolation=cv.INTER_AREA)).copy(); cv.putText(im, n, (6, 18), cv.FONT_HERSHEY_SIMPLEX, .5, (1, 1, .3), 1); ims.append(im); print(n, [len(c) for c in b.cards], len(b.C), flush=True)
        Image.fromarray((np.concatenate([np.concatenate(ims[:5], 1), np.concatenate(ims[5:9]+[ims[0]*0], 1), np.concatenate(ims[9:13]+[ims[9]*0], 1), np.concatenate(ims[13:17]+[ims[9]*0], 1)], 0)*255).astype('uint8')).save(root/'Temp/claude/flora2_gallery.jpg', quality=93)
    if '--hedge' in sys.argv: hedge()
    if '--save' in sys.argv or '--forest' in sys.argv:
        trees = [Baum(n) for n in FORMS]; poplars = [Baum(n) for n in COLUMNS]
        if '--save' in sys.argv: store(trees+poplars+[Busch(n) for n in SHRUBS], tex/'fl2_baum.dat')
        if '--forest' in sys.argv: forest(trees)
