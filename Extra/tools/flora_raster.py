"""Растеризатор деревьев без видеокарты: ортопроекция мешей work/flora/*.npz с z-буфером. Нужен для атласа дальних видов и быстрых проб."""
import math,sys
from pathlib import Path
import numpy as np,cv2
root=Path(__file__).resolve().parents[1]
cv2.setNumThreads(1)
def lin(c):return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def srgb(c):
    c=np.clip(c,0,1);return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
def rd(f):return cv2.cvtColor(cv2.imread(str(root/'game/data'/f),-1),cv2.COLOR_BGR2RGB if cv2.imread(str(root/'game/data'/f),-1).shape[2]==3 else cv2.COLOR_BGRA2RGBA).astype('f4')/255
def pyramid(a,n=6):
    """линейный цвет, умноженный на альфу"""
    c=a.copy();c[...,:3]=lin(c[...,:3])*c[...,3:] if a.shape[2]==4 else lin(c[...,:3]);r=[c]
    for i in range(n):c=cv2.resize(c,(c.shape[1]//2,c.shape[0]//2),interpolation=cv2.INTER_AREA);r.append(c)
    return r
def npyr(a,n=6):
    r=[a]
    for i in range(n):a=cv2.resize(a,(a.shape[1]//2,a.shape[0]//2),interpolation=cv2.INTER_AREA);r.append(a)
    return r
TX={}
def tex():
    """мип-пирамиды лежат в work/flora/tx и читаются отображением файла, поэтому процессы делят одну память"""
    if TX:return TX
    d=root/'work/flora/tx';d.mkdir(parents=True,exist_ok=True)
    for k,f in(('c','leaf_cards.png'),('w','leaf_winter.png'),('n','leaf_cards_n.png'),('b0','bark.jpg'),('b1','leaf_bark.jpg'),('b2','leaf_birch.jpg')):
        src=root/'game/data'/f;last=d/f'{k}6.npy'
        if not last.exists() or last.stat().st_mtime<src.stat().st_mtime:
            a=rd(f);a=a[...,:3] if k[0]=='b' else a
            for i,q in enumerate(npyr(a) if k=='n' else pyramid(a)):np.save(d/f'{k}{i}.npy',q.astype('f2'))
        TX[k]=[np.load(d/f'{k}{i}.npy',mmap_mode='r') for i in range(7)]
    return TX
def tint(h):
    """тот же множитель оттенка, что в foliage.gdshader"""
    a=np.array([.90,1.,1.05]);b=np.array([1.12,1.03,.84]);return a+(b-a)*h
def render(name,az,w,h,winter=False,seed=0,box=None,d=None):
    """-> dict: rgb (лин. альбедо), ao, n (вид: вправо, вверх, к камере), a, z"""
    T=tex();d=np.load(root/f'work/flora/{name}.npz') if d is None else d;D=np.array([math.sin(az),0,math.cos(az)]);R=np.array([math.cos(az),0,-math.sin(az)]);U=np.array([0,1.,0]);B=np.stack([R,U,D],1)
    sx,sy=d['span'] if box is None else box;kx,ky=w/sx,h/sy;Z=np.full((h,w),-1e9,'f4');C=np.zeros((h,w,3),'f4');A=np.zeros((h,w),'f4');N=np.zeros((h,w,3),'f4');O=np.zeros((h,w),'f4');rnd=np.random.default_rng(seed).random((h,w)).astype('f4')*.9+.05;Lf=np.zeros((h,w),'f4')
    def tris(V,ix,fn):
        P=V@B;X=P[:,0]*kx+w*.5;Y=h-P[:,1]*ky;zz=P[:,2]
        for t in ix.reshape(-1,3):
            x,y=X[t],Y[t];x0,x1=int(max(0,math.floor(x.min()))),int(min(w,math.ceil(x.max())+1));y0,y1=int(max(0,math.floor(y.min()))),int(min(h,math.ceil(y.max())+1))
            if x1<=x0 or y1<=y0:continue
            de=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0])
            if abs(de)<1e-6:continue
            px=np.arange(x0,x1,dtype='f4')+.5;py=(np.arange(y0,y1,dtype='f4')+.5)[:,None]
            b=((px-x[0])*(y[2]-y[0])-(x[2]-x[0])*(py-y[0]))/de;c=((x[1]-x[0])*(py-y[0])-(px-x[0])*(y[1]-y[0]))/de;a=1-b-c;m=(a>=-1e-4)&(b>=-1e-4)&(c>=-1e-4)
            if not m.any():continue
            z=a*zz[t[0]]+b*zz[t[1]]+c*zz[t[2]];sl=slice(y0,y1),slice(x0,x1);m&=z>Z[sl]
            if m.any():
                yy,xx=np.nonzero(m);fn(t,a[m],b[m],c[m],z[m],yy+y0,xx+x0,abs(de))
    # кора
    bc=d['bc'];bt=d['bt'];bn=d['bn'];bv=d['bv']
    def fb(t,a,b,c,z,yy,xx,ar):
        w3=np.stack([a,b,c],1);uv=w3@bt[t];g=bc[t[0],1];rad=bc[t[0],2];k=0 if g<.4 else 1 if g<.75 else 2
        if k==2 and rad<.028:k=1
        p=T['b%d'%k];L=min(6,max(0,int(math.log2(max(1,1024*abs(np.linalg.det(np.stack([bt[t[1]]-bt[t[0]],bt[t[2]]-bt[t[0]]])))**.5/max(ar,1e-3)**.5)))));q=p[L];s=q.shape[0]
        col=q[(uv[:,1]*s).astype(int)%s,(uv[:,0]*s).astype(int)%s,:3].astype('f4')
        n=w3@bn[t];yv=w3@bv[t][:,1]
        if g<.4 and .2<g:col=col+(np.array([.20,.085,.035])*(.5+2.*col[:,:1])-col)*np.clip((yv-3.)/5.,0,.8)[:,None]
        Z[yy,xx]=z;C[yy,xx]=col;A[yy,xx]=1;N[yy,xx]=n@B;O[yy,xx]=w3@bc[t][:,0];Lf[yy,xx]=0
    tris(bv,d['bi'],fb)
    v,uv,n,c4,tan=d['v'],d['uv'],d['n'],d['c'],d['t'][:,:3];ti=tint(c4[:,2:3]);nb=n@B;W=winter and uv[:,1].max()<.63
    pc=T['w'] if W else T['c'];vs=4096/2560 if W else 1.
    def fl(t,a,b,c,z,yy,xx,ar):
        g0=np.cross(v[t[1]]-v[t[0]],v[t[2]]-v[t[0]]);ed=min(1.,max(0.,(abs(g0@D)/max(np.linalg.norm(g0),1e-9)-.10)/.24))
        if ed<=.02:return
        w3=np.stack([a,b,c],1);u=w3@uv[t];ta=abs(np.linalg.det(np.stack([uv[t[1]]-uv[t[0]],uv[t[2]]-uv[t[0]]])));L=min(5,max(0,int(round(math.log2(max(1,4096*(ta/max(ar,1e-3))**.5))))))
        q=pc[L];s=4096>>L;s2=q.shape[0];iy=np.clip((u[:,1]*s).astype(int),0,s2-1);ix=np.clip((u[:,0]*s).astype(int),0,s-1);x=q[iy,ix].astype('f4');ok=x[:,3]*ed>rnd[yy,xx]
        if not ok.any():return
        x,yy,xx,z,w3,u=x[ok],yy[ok],xx[ok],z[ok],w3[ok],u[ok];nq=T['n'][max(0,L-1)];r=nq.shape[0];nm=nq[np.clip((u[:,1]*r).astype(int),0,r-1),np.clip((u[:,0]*r).astype(int),0,r-1)].astype('f4')
        e1=tan[t[0]];gn=np.cross(v[t[1]]-v[t[0]],v[t[2]]-v[t[0]]);gn=gn/max(np.linalg.norm(gn),1e-9);gn=gn if gn@D>0 else -gn;up=v[t[2]]-v[t[1]] if t[0]%4==0 and t[1]%4==2 else v[t[1]]-v[t[0]]
        e2=np.cross(gn,e1);e2=e2*(1 if e2@(v[t].mean(0)-v[t].mean(0)+(v[(t[0]//4)*4+3]-v[(t[0]//4)*4]))>0 else -1)
        m=(nm[:,:1]*2-1)*e1+(nm[:,1:2]*2-1)*e2;nn=w3@n[t]+(m*.75 if not W else 0.)
        Z[yy,xx]=z;C[yy,xx]=x[:,:3]/np.maximum(x[:,3:],1e-3)*(w3@ti[t] if not W else 1.);A[yy,xx]=1;N[yy,xx]=nn@B;O[yy,xx]=w3@c4[t][:,0];Lf[yy,xx]=nm[:,2] if not W else .0
    tris(v,d['i'],fl)
    N/=np.maximum(np.linalg.norm(N,axis=2,keepdims=True),1e-6);return dict(rgb=C,ao=O,n=N,a=A,z=Z,leaf=Lf,crown=d['crown'],span=(sx,sy))
def shade(r,sun,sky=(.55,.68,.95),ground=(.20,.19,.13),sunc=(3.0,2.75,2.3),tone=(1,1,1)):
    """приближение света игры: солнце с самотенью по толще кроны, просвет, небо. sun в осях вида"""
    h,w=r['a'].shape;sx,sy=r['span'];cy,Rh,Rv,den=r['crown'];s=np.array(sun)/np.linalg.norm(sun);X=((np.arange(w)+.5)/w-.5)*sx;Y=(1-(np.arange(h)+.5)/h)*sy;P=np.dstack([np.broadcast_to(X,(h,w)),np.broadcast_to(Y[:,None]-cy,(h,w)),np.where(r['a']>0,r['z'],0)])
    q=P/np.array([Rh,Rv,Rh]);d=s/np.array([Rh,Rv,Rh]);a=d@d;b=(q@d);c=(q*q).sum(2)-1.;ds=np.maximum(b*b-a*c,0);t=np.maximum(0,(-b+np.sqrt(ds))/a);T=.10+.90*np.exp(-t*den*.55)
    nl=(r['n']@s);wrap=np.clip((nl+.35)/1.35,0,1);back=np.clip(-nl*.7+.3,0,1)*r['leaf'];al=r['rgb']*np.array(tone);tr=al*np.array([1.05,1.15,.55])
    S=np.array(sunc)[None,None]*T[...,None];col=al*S*wrap[...,None]/1.6+tr*S*back[...,None]*.42;am=np.array(ground)+(np.array(sky)-np.array(ground))*(r['n'][...,1:2]*.5+.5);col=col+al*am*r['ao'][...,None]*1.0
    return col
def tonemap(c,gain=1.):c=c*gain;return srgb(c/(1+c*.55))
