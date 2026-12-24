"""Просмотр движения на готовом человеке без игры: python tools/people_pose.py <человек> <клип> <сколько кадров> [вид]  -> work/people_view/pose-*.jpg"""
import sys, json, struct, zlib
import numpy as np
from people_lib import *
from people_prev import render
from PIL import Image
FL = np.array([-1., 1, -1])


def person(i):
    b = (ROOT/f'work/people_out/p{i:02d}.bin').read_bytes(); a, z = struct.unpack('<II', b[:8]); m = json.loads(b[8:8+a]); d = zlib.decompress(b[8+a:8+a+z])
    g = lambda k, t, c: np.frombuffer(d[m['blocks'][k][0]:sum(m['blocks'][k])], t).reshape(-1, c)
    r = dict(v=g('v', '<f4', 3)*FL, n=g('n', '<f4', 3)*FL, t=g('t', '<f4', 4)[:, :3]*FL, uv=g('uv', '<f4', 2)*1., c=g('c', '<f4', 4), b=g('b', '<i4', 4), w=g('w', '<f4', 4), J=g('j', '<f4', 3)*FL,
             f=[g(f'f{j}', '<i4', 3) for j in range(4)], h=[g(f'h{j}', '<i4', 3) for j in range(4)])
    im = lambda n: np.asarray(Image.open(ROOT/f'work/people_out/p{i:02d}{n}.png'), np.float32)/255
    r['al'] = im(''); nr = im('_n'); z = np.sqrt(np.maximum(0, 1-(nr[..., 0]*2-1)**2-(nr[..., 1]*2-1)**2)); r['nm'] = np.dstack([nr[..., 0], nr[..., 1], z*.5+.5])
    return r


def pose(r, G, root, scale, lod=0):
    """G (NB,3,3) глобальные повороты, root место таза в масштабе эталона."""
    O = np.array([r['J'][i]-(r['J'][PAR[i]] if PAR[i] >= 0 else 0) for i in range(NB)]); P = np.zeros((NB, 3)); P[0] = root*scale
    for i in range(1, NB): P[i] = P[PAR[i]]+G[PAR[i]]@O[i]
    M = G[r['b']]; q = r['v'][:, None]-r['J'][r['b']]
    v = ((np.einsum('nkij,nkj->nki', M, q)+P[r['b']])*r['w'][:, :, None]).sum(1)
    R = (M*r['w'][:, :, None, None]).sum(1); f = lambda a: (lambda x: x/np.maximum(np.linalg.norm(x, axis=1, keepdims=True), 1e-9))(np.einsum('nij,nj->ni', R, a))
    uv = np.stack([r['uv'][:, 0], 1-r['uv'][:, 1]], 1)
    return dict(v=v, n=f(r['n']), T=f(r['t']), uv=uv, f=np.concatenate([r['f'][lod], r['h'][lod]]), tex=r['al'], nrm=r['nm'], ao=r['c'][:, 0])


def clips():
    from people_anim import OUTW
    m = json.loads((OUTW/'clips.json').read_text()); d = np.frombuffer((OUTW/'clips.bin').read_bytes(), '<f4')
    return m, d


def sheet(i, name, k, view=(2.6, .35, .4), out=None, fr=None, size=(300, 620), at=None, fov=36):
    from scipy.spatial.transform import Rotation as Ro
    r = person(i); m, d = clips(); c = m['clips'][name]; n = c['frames']; D = d[c['at']:c['at']+n*(NB*4+3)].reshape(n, -1)
    s = r['J'][0, 1]/m['hips']; ims = []
    for x in (fr or [int(j*n/k) for j in range(k)]):
        L = Ro.from_quat(D[x, 3:].reshape(NB, 4)).as_matrix(); G = L.copy()
        for b in range(1, NB): G[b] = G[PAR[b]]@L[b]
        q = pose(r, G, D[x, :3], s); a = np.array(at if at else (0, .9, 0)); ims.append(render([q], a+np.array(view), a, fov, size, ground=0.))
    im = Image.new('RGB', (sum(x.width for x in ims), size[1])); x = 0
    for q in ims: im.paste(q, (x, 0)); x += q.width
    p = ROOT/f'work/people_view/pose-{out or name}.jpg'; im.save(p, quality=90); return p


if __name__ == '__main__':
    v = {'side': (3.4, .35, .3), 'front': (.7, .35, 3.4), 'back': (-1.4, .4, -3.1), 'q': (2.3, .4, 2.5)}
    sheet(int(sys.argv[1]), sys.argv[2], int(sys.argv[3]), v[sys.argv[4] if len(sys.argv) > 4 else 'q'])
