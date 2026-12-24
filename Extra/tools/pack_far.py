"""Атлас дальних видов: 8 сторон каждого вида из work/flora/*.npz, без видеокарты (tools/flora_raster.py).
python tools/pack_far.py -> game/data/leaf_far.png, leaf_far_n.png (rg нормаль, b открытость, a глубина), leaf_far_w.png (зима)"""
import sys,math
from pathlib import Path
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'tools'))
from flora_raster import *
from flora_spec import KINDS
from scipy import ndimage as nd
from concurrent.futures import ProcessPoolExecutor
W,H,Q=256,512,3
CON=('spruce_a','spruce_b','spruce_c','spruce_d','spruce_e','spruce_young','pine_a','fir')
def fill(p,c,th=.10):
    m=c>th
    if not m.any():return p
    ix=nd.distance_transform_edt(~m,return_indices=True)[1];return np.where(m[...,None],p,p[ix[0],ix[1]])
def one(a):
    k,n,j,win=a;r=render(n,math.tau*j/8,W*Q,H*Q,win,seed=j);A=r['a'];sx,sy=r['span'];z=np.where(A>0,r['z'],0)
    def cav(m):
        g=(m*W*Q/sx,m*H*Q/sy);f=lambda q:cv2.GaussianBlur(q.astype('f4'),(0,0),sigmaX=g[0],sigmaY=g[1]);return (z-f(z)/np.maximum(f(A),.02))/(m*2.2)
    big=sy>8;v=np.clip(1+.34*np.clip(cav(.55 if big else .16),-1.6,1.2)+.22*np.clip(cav(.22 if big else .07),-1.6,1.2),.30,1.45)
    r['ao']=np.clip(r['ao']*v,0,1);r['rgb']=r['rgb']*np.clip(v,.55,1.3)[...,None]**.55
    P=np.dstack([r['rgb'],r['n'][...,:2],r['ao'],np.clip(r['z']/sx+.5,0,1)])*A[...,None];P=P.reshape(H,Q,W,Q,7).mean((1,3));c=A.reshape(H,Q,W,Q).mean((1,3));P=P/np.maximum(c,1e-3)[...,None];P=fill(P,c)
    e=np.ones_like(c);e[:2]=0;e[:,:2]=e[:,-2:]=0;c=c*e
    return a,np.dstack([srgb(P[...,:3]),c]).astype('f4'),np.dstack([P[...,3:5]*.5+.5,P[...,5:7]]).astype('f4')
if __name__=='__main__':
    tex()
    R=(len(KINDS)+1)//2;only=sys.argv[1:];d=root/'game/data';w2,h2=W//2,H//2;b8=lambda q:(q.clip(0,1)*255+.5).astype('u1');half=lambda q:cv2.resize(q,(w2,h2),interpolation=cv2.INTER_AREA)
    # виды из аргументов обновляются в готовом атласе, без аргументов всё заново; нормали и зима вдвое мельче
    ld=lambda f:cv2.cvtColor(cv2.imread(str(d/f),-1),cv2.COLOR_BGRA2RGBA)
    A,N,Z=[ld(f) for f in('leaf_far.png','leaf_far_n.png','leaf_far_w.png')] if only else [np.zeros((R*H,16*W,4),'u1')]+[np.zeros((R*h2,16*w2,4),'u1') for _ in range(2)]
    jobs=[(k,n,j,w) for k,(n,_) in enumerate(KINDS) if not only or n in only for j in range(8) for w in(False,True) if not(w and n in CON)]
    with ProcessPoolExecutor(1 if only else 4) as ex:
        for (k,n,j,w),c,m in ex.map(one,jobs,chunksize=2):
            y,x=k//2,(k%2)*8+j;t=slice(y*h2,y*h2+h2),slice(x*w2,x*w2+w2)
            if w:Z[t]=b8(half(c))
            else:A[y*H:y*H+H,x*W:x*W+W]=b8(c);N[t]=b8(half(m))
    sv=lambda f,a:cv2.imwrite(str(d/f),cv2.cvtColor(a,cv2.COLOR_RGBA2BGRA))
    sv('leaf_far.png',A);sv('leaf_far_n.png',N);sv('leaf_far_w.png',Z);print('готово',A.shape,len(jobs))
