"""Общие инструменты генератора людей Kammweg: неявные поверхности, сетки, развёртка, трассировка, просмотр.

Система координат игры: метры, Y вверх, лицо в сторону -Z, правая рука человека при +X.
"""
import sys,os,struct,time,subprocess as sp_,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
for p in (ROOT/'Tools/pylib',ROOT/'Tools/claude'):
    if str(p) not in sys.path:sys.path.insert(0,str(p))
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import map_coordinates,gaussian_filter,distance_transform_edt,zoom
from scipy.spatial import cKDTree
import scipy.sparse as sp
import scipy.sparse.linalg as spl
from fast_simplification import simplify
from embreex import rtcore_scene,mesh_construction
TMP=ROOT/'Temp/claude/people2';TMP.mkdir(parents=True,exist_ok=True)
OUT=ROOT/'Source/Textures'                                        # живая папка игры
STAGE=ROOT/'Temp/claude/people2/out';STAGE.mkdir(parents=True,exist_ok=True)   # сюда пишет генератор, переносит publish.py
for s_ in (sys.stdout,sys.stderr):
    try:s_.reconfigure(encoding='utf-8',errors='replace',line_buffering=True)
    except Exception:pass

# ---------------------------------------------------------------- числа
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def lerp(a,b,t):return a+(b-a)*t
def smin(a,b,k):
    h=np.maximum(k-np.abs(a-b),0)/k;return np.minimum(a,b)-h*h*k*.25
def smax(a,b,k):return -smin(-a,-b,k)
def nrm(v,axis=-1):return v/(np.linalg.norm(v,axis=axis,keepdims=True)+1e-12)
def gauss(x,m,s):return np.exp(-((x-m)/s)**2)
def srgb2lin(c):c=np.asarray(c,'f');return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def lin2srgb(c):c=np.clip(np.asarray(c,'f'),0,None);return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
def hexc(v):return np.array([(v>>16)&255,(v>>8)&255,v&255],'f')/255
_r=np.random.default_rng(11);_lat=gaussian_filter(_r.standard_normal((64,64,64)),.8,mode='wrap').astype('f');_lat/=_lat.std()
def noise(P,f,seed=0):
    """Гладкий шум, P - три массива координат, f - частоты по осям (1/м)."""
    f=(f,)*3 if np.isscalar(f) else f
    q=np.stack([np.asarray(P[i]*f[i]+seed*7.31+i*3.7,dtype='f') for i in range(3)])
    s=q.shape[1:];return map_coordinates(_lat,q.reshape(3,-1),order=1,mode='grid-wrap').reshape(s)
def fbm(P,f,seed=0,oct=4,gain=.5):
    f=np.array((f,)*3 if np.isscalar(f) else f,float);o=0;a=1;s=0
    for i in range(oct):o=o+a*noise(P,f*2.03**i,seed+i*13);s+=a*a;a*=gain
    return o/np.sqrt(s)
def curve(xs,ys):return PchipInterpolator(np.asarray(xs,float),np.asarray(ys,float),extrapolate=True)
def rot(axis,a):
    axis=nrm(np.asarray(axis,float));c,s=np.cos(a),np.sin(a);x,y,z=axis
    return np.array([[c+x*x*(1-c),x*y*(1-c)-z*s,x*z*(1-c)+y*s],[y*x*(1-c)+z*s,c+y*y*(1-c),y*z*(1-c)-x*s],[z*x*(1-c)-y*s,z*y*(1-c)+x*s,c+z*z*(1-c)]])
def between(a,b):
    """Поворот, переводящий направление a в b."""
    a,b=nrm(np.asarray(a,float)),nrm(np.asarray(b,float));v=np.cross(a,b);s=np.linalg.norm(v)
    if s<1e-9:return np.eye(3) if a@b>0 else rot(nrm(np.cross(a,[1,0,.3])),np.pi)
    return rot(v/s,np.arctan2(s,a@b))
def quat(R):
    m=np.asarray(R,float);t=np.trace(m)
    if t>0:s=np.sqrt(t+1)*2;q=((m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4)
    else:
        i=int(np.argmax(np.diag(m)));j,k=(i+1)%3,(i+2)%3;s=np.sqrt(max(1e-12,1+m[i,i]-m[j,j]-m[k,k]))*2;q=[0,0,0,0]
        q[i]=s/4;q[j]=(m[j,i]+m[i,j])/s;q[k]=(m[k,i]+m[i,k])/s;q[3]=(m[k,j]-m[j,k])/s
    return np.array(q)

# ---------------------------------------------------------------- неявные тела
class Grid:
    def __init__(s,lo,hi,dx):
        s.dx=dx;s.lo=np.array(lo,float);s.ax=[np.arange(a,b,dx,dtype='f') for a,b in zip(lo,hi)];s.P=np.meshgrid(*s.ax,indexing='ij')
    def sample(s,d,p):return map_coordinates(d,((p-s.lo)/s.dx).T,order=1,mode='nearest')
def loc(P,c,R=None):
    x=[P[i]-c[i] for i in range(3)]
    return x if R is None else [sum(R[j,i]*x[j] for j in range(3)) for i in range(3)]   # в оси R (столбцы)
def ell(P,c,r,R=None):
    x,y,z=loc(P,c,R);k0=np.sqrt((x/r[0])**2+(y/r[1])**2+(z/r[2])**2);k1=np.sqrt((x/r[0]**2)**2+(y/r[1]**2)**2+(z/r[2]**2)**2)
    return k0*(k0-1)/np.maximum(k1,1e-5)
def cone(P,a,b,ra,rb):
    a=np.asarray(a,float);b=np.asarray(b,float);d=b-a
    t=np.clip(sum((P[i]-a[i])*d[i] for i in range(3))/max(d@d,1e-12),0,1)
    return np.sqrt(sum((P[i]-a[i]-t*d[i])**2 for i in range(3)))-(ra+(rb-ra)*t)
def chain(P,pts,k=.02):
    d=None
    for (a,ra),(b,rb) in zip(pts,pts[1:]):
        c=cone(P,a,b,ra,rb);d=c if d is None else smin(d,c,k)
    return d
def box(P,c,h,r=0.,R=None):
    q=[np.abs(v)-hh+r for v,hh in zip(loc(P,c,R),h)]
    return np.sqrt(sum(np.maximum(v,0)**2 for v in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-r
def torus(P,c,R,r,R0=None):
    x,y,z=loc(P,c,R0);return np.hypot(np.hypot(x,z)-R,y)-r
def loft(P,rows,power=2.25):
    """Горизонтальные сечения: y, полуширина, перёд (-), спина (+)."""
    t=np.array(rows,float);t=t[np.argsort(t[:,0])];y=np.clip(P[1],t[0,0],t[-1,0])
    w,f,b=(PchipInterpolator(t[:,0],t[:,i])(y).astype('f') for i in (1,2,3))
    c=(f+b)*.5;d=(b-f)*.5
    v=(np.abs(P[0]/w)**power+np.abs((P[2]-c)/d)**power)**(1/power)
    r=np.hypot(P[0],P[2]-c);e=np.where(v>1e-3,r*(1-1/np.maximum(v,1e-3)),-np.minimum(w,d))
    return np.maximum(e,np.maximum(t[0,0]-P[1],P[1]-t[-1,0]))

# ---------------------------------------------------------------- сетки
def nets(d,lo,dx):
    """Surface nets: почти равномерная четырёхугольная сетка нулевого уровня."""
    d=np.asarray(d,'f');s=d<0;nx,ny,nz=d.shape;cnt=np.zeros((nx-1,ny-1,nz-1),'u1')
    for i in (0,1):
        for j in (0,1):
            for k in (0,1):cnt+=s[i:nx-1+i,j:ny-1+j,k:nz-1+k]
    mix=(cnt>0)&(cnt<8);cells=np.argwhere(mix);idx=np.full(mix.shape,-1,'i4');idx[mix]=np.arange(len(cells))
    P=np.zeros((len(cells),3));W=np.zeros(len(cells))
    for ax in range(3):
        e=np.eye(3,dtype=int)[ax];o=[a for a in range(3) if a!=ax]
        for a in (0,1):
            for b in (0,1):
                off=np.zeros(3,int);off[o[0]]=a;off[o[1]]=b;c=cells+off;d0=d[tuple(c.T)];d1=d[tuple((c+e).T)];x=(d0<0)!=(d1<0)
                t=np.where(x,d0/np.where(x,d0-d1,1),0);P[x]+=(off+e*t[:,None])[x];W[x]+=1
    V=np.asarray(lo)+(cells+P/W[:,None])*dx;Q=[]
    for ax in range(3):
        sl0=[slice(None)]*3;sl1=[slice(None)]*3;sl0[ax]=slice(0,-1);sl1[ax]=slice(1,None);a=s[tuple(sl0)];b=s[tuple(sl1)]
        n=np.argwhere(a!=b);u,w=(ax+1)%3,(ax+2)%3;n=n[(n[:,u]>0)&(n[:,w]>0)&(n[:,u]<d.shape[u]-1)&(n[:,w]<d.shape[w]-1)]
        q=[]
        for du,dw in((-1,-1),(0,-1),(0,0),(-1,0)):
            c=n.copy();c[:,u]+=du;c[:,w]+=dw;q.append(idx[tuple(c.T)])
        q=np.stack(q,1);fl=~a[tuple(n.T)];q[fl]=q[fl][:,::-1];Q.append(q)
    return V,np.concatenate(Q).astype('i4')
def edges_of(F):
    k=F.shape[1];e=np.concatenate([F[:,[i,(i+1)%k]] for i in range(k)]);return e
def uniq_edges(F):
    e=np.sort(edges_of(F),1);return np.unique(e,axis=0)
def border(F):
    """Рёбра, принадлежащие одной грани, в направлении обхода."""
    e=edges_of(F);k=np.sort(e,1);_,i,c=np.unique(k,axis=0,return_inverse=True,return_counts=True);return e[c[i]==1]
def quads2tris(V,Q):
    a=np.linalg.norm(V[Q[:,0]]-V[Q[:,2]],axis=1)<=np.linalg.norm(V[Q[:,1]]-V[Q[:,3]],axis=1)
    A=Q[a];B=Q[~a];return np.concatenate([A[:,[0,1,2]],A[:,[0,2,3]],B[:,[0,1,3]],B[:,[1,2,3]]]).astype('i4')
def compact(V,F,*extra):
    u,i=np.unique(F,return_inverse=True);return (V[u],i.reshape(F.shape).astype('i4'),u,*[e[u] for e in extra])
def components(n,F):
    e=edges_of(F);g=sp.coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(n,n));return sp.csgraph.connected_components(g,directed=False)[1]
def adjacency(n,F):
    e=uniq_edges(F);e=np.concatenate([e,e[:,::-1]]);A=sp.csr_matrix((np.ones(len(e),'f'),(e[:,0],e[:,1])),shape=(n,n));A.data[:]=1;return A
def averager(n,F):
    A=adjacency(n,F);return sp.diags(1/np.maximum(np.asarray(A.sum(1)).ravel(),1)).astype('f')@A
def smooth(V,F,it=10,lam=.5,mu=None,M=None,keep=None):
    M=averager(len(V),F) if M is None else M;x=np.array(V,'f')
    for _ in range(it):
        y=x+lam*(M@x-x);y=y if mu is None else y+mu*(M@y-y)
        if keep is not None:y[keep]=x[keep]
        x=y
    return x
def vnormals(V,T):
    a=V[T[:,0]];b=V[T[:,1]];c=V[T[:,2]];n=np.cross(b-a,c-a);o=np.zeros_like(V,dtype='f8')
    for i in range(3):
        for k in range(3):o[:,k]+=np.bincount(T[:,i],n[:,k],len(V))
    return nrm(o).astype('f')
def areas(V,T):return np.linalg.norm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]),axis=1)*.5
def diffuse(V,T,f,radius):
    """Размывание поля по поверхности: неявная теплопроводность с котангенсным оператором."""
    L,M=laplace(V,T);t=radius*radius*.5;return spl.splu((sp.diags(M)+t*L).tocsc()).solve(M[:,None]*np.asarray(f,float) if f.ndim>1 else M*f).astype('f')
def laplace(V,T):
    n=len(V);I=[];J=[];W=[];M=np.zeros(n);A=areas(V,T)
    for k in range(3):
        i,j,o=T[:,(k+1)%3],T[:,(k+2)%3],T[:,k];a=V[i]-V[o];b=V[j]-V[o];c=np.clip((a*b).sum(1)/np.maximum(np.linalg.norm(np.cross(a,b),axis=1),1e-12),-2,12)*.5
        I+=[i,j];J+=[j,i];W+=[c,c];M+=np.bincount(T[:,k],A/3,n)
    I=np.concatenate(I);J=np.concatenate(J);W=np.concatenate(W);G=sp.csr_matrix((W,(I,J)),shape=(n,n));return sp.diags(np.asarray(G.sum(1)).ravel())-G,np.maximum(M,1e-12)
def curvature(V,T,N=None,radius=.004):
    """Средняя кривизна со знаком (1/м), гребень положительный."""
    N=vnormals(V,T) if N is None else N;L,M=laplace(V,T);h=(np.asarray(L@V)*N).sum(1)/M*.5;return diffuse(V,T,h,radius) if radius else h
def scene(V,T):
    s=rtcore_scene.EmbreeScene();mesh_construction.TriangleMesh(s,np.ascontiguousarray(V[T].astype('f')));return s
def cast(s,o,d,out=True,dist=None):
    kw={} if dist is None else dict(dists=np.full(len(o),dist,'f'))
    return s.run(np.ascontiguousarray(o,'f'),np.ascontiguousarray(d,'f'),output=True,**kw) if out else s.run(np.ascontiguousarray(o,'f'),np.ascontiguousarray(d,'f'),query='DISTANCE',**kw)
def hemi(n):
    i=np.arange(n)+.5;a=i*2.39996323;r=np.sqrt(i/n);return np.stack([r*np.cos(a),r*np.sin(a),np.sqrt(1-i/n)],1)
def frames(N):
    t=nrm(np.cross(np.eye(3)[np.argmin(np.abs(N),1)],N));return np.stack([t,np.cross(N,t),N],1)
def occlusion(s,P,N,reach=.3,count=64,off=.0025,power=2.,floor=True):
    """Доля открытого неба в пределах reach, с учётом земли."""
    D=hemi(count);o=np.empty(len(P),'f');R=frames(N)
    for b in range(0,len(P),40000):
        k=slice(b,b+40000);d=(D@R[k]).reshape(-1,3);q=np.repeat(P[k]+N[k]*off,count,0);h=np.minimum(cast(s,q,d,False,reach),reach).reshape(-1,count)
        o[k]=(1-(1-h/reach)**power).mean(1)
    return o
class Surface:
    """Быстрый поиск ближайшей точки поверхности с учётом нормали."""
    def __init__(s,V,T,N=None,w=.02):
        s.V=np.asarray(V,float);s.T=T;s.N=vnormals(V,T) if N is None else N;s.w=w;s.tree=cKDTree(np.c_[s.V,s.N*w])
        order=np.argsort(T.ravel(),kind='stable');tri=order//3;v=T.ravel()[order];st=np.searchsorted(v,np.arange(len(V)));en=np.searchsorted(v,np.arange(len(V)),'right')
        k=min(10,int((en-st).max()));s.inc=np.full((len(V),k),-1);
        for j in range(k):m=st+j<en;s.inc[m,j]=tri[st[m]+j]
    def query(s,P,N=None):
        """-> грань, барицентрические координаты, расстояние"""
        P=np.asarray(P,float)
        if N is None:q=np.c_[P,np.zeros_like(P)];_,i=cKDTree(s.V).query(P)
        else:_,i=s.tree.query(np.c_[P,N*s.w])
        best=np.full(len(P),1e9);face=np.zeros(len(P),int);bary=np.zeros((len(P),3))
        for j in range(s.inc.shape[1]):
            t=s.inc[i,j];ok=t>=0;b=tribary(P,s.V[s.T[t]]);q=(s.V[s.T[t]]*b[...,None]).sum(1);d=np.where(ok,((q-P)**2).sum(1),1e9);m=d<best;best[m]=d[m];face[m]=t[m];bary[m]=b[m]
        return face,bary,np.sqrt(best)
def tribary(P,A):
    """Ближайшая точка треугольника (барицентрические координаты, зажатые внутрь)."""
    a,b,c=A[:,0],A[:,1],A[:,2];v0=b-a;v1=c-a;v2=P-a;d00=(v0*v0).sum(1);d01=(v0*v1).sum(1);d11=(v1*v1).sum(1);d20=(v2*v0).sum(1);d21=(v2*v1).sum(1);den=np.maximum(d00*d11-d01*d01,1e-18)
    v=(d11*d20-d01*d21)/den;w=(d00*d21-d01*d20)/den;u=1-v-w;o=np.stack([u,v,w],1);bad=(o<0).any(1)
    if bad.any():
        p=P[bad];best=np.full(bad.sum(),1e9);res=np.zeros((bad.sum(),3));X=A[bad]
        for i,j in((0,1),(1,2),(2,0)):
            e=X[:,j]-X[:,i];t=np.clip(((p-X[:,i])*e).sum(1)/np.maximum((e*e).sum(1),1e-18),0,1);d=((X[:,i]+e*t[:,None]-p)**2).sum(1);m=d<best;best[m]=d[m];r=np.zeros((len(p),3));r[:,i]=1-t;r[:,j]=t;res[m]=r[m]
        o[bad]=res
    return o
def decimate(V,T,count,agg=5):
    V=np.asarray(V,'f');T=np.asarray(T,'i4')
    if len(T)<=count:return V.copy(),T.copy()
    c=V.mean(0);s=float(np.ptp(V,axis=0).max());X=((V-c)/s).astype('f')
    if len(T)>10*count:X,T=simplify(X,T,target_count=int(count*4),agg=4)
    for g in(agg,agg+2,agg+4,agg+7):
        Y,F=simplify(X,T,target_count=int(count),agg=g)
        if len(F)<=count*1.12:break
    return (Y*s+c).astype('f'),F
# ---------------------------------------------------------------- развёртка
def unwrap(V,T,uv,iters=14):
    """ARAP: лист без растяжений, uv - начальное приближение в метрах, V снаружи направо, вверх."""
    a=V[T[:,1]]-V[T[:,0]];b=V[T[:,2]]-V[T[:,0]];la=np.linalg.norm(a,axis=1);ex=a/np.maximum(la,1e-12)[:,None];n=nrm(np.cross(a,b));ey=np.cross(n,ex)
    x=np.zeros((len(T),3,2));x[:,1,0]=la;x[:,2,0]=(b*ex).sum(1);x[:,2,1]=(b*ey).sum(1);nv=len(V);C=np.zeros((len(T),3))
    for k in range(3):
        p=x[:,(k+1)%3]-x[:,k];q=x[:,(k+2)%3]-x[:,k];C[:,k]=np.clip((p*q).sum(1)/np.maximum(np.abs(p[:,0]*q[:,1]-p[:,1]*q[:,0]),1e-10),-1,12)*.5+1e-4
    I=[];J=[];W=[]
    for k in range(3):i,j=T[:,(k+1)%3],T[:,(k+2)%3];I+=[i,j];J+=[j,i];W+=[C[:,k],C[:,k]]
    G=sp.csr_matrix((np.concatenate(W),(np.concatenate(I),np.concatenate(J))),shape=(nv,nv));L=sp.diags(np.asarray(G.sum(1)).ravel()+1e-9)-G;S=spl.splu(L.tocsc());uv=np.array(uv,float)
    for _ in range(iters):
        S00=0;S11=0;S01=0;S10=0
        for k in range(3):
            i,j=(k+1)%3,(k+2)%3;du=uv[T[:,i]]-uv[T[:,j]];dx=x[:,i]-x[:,j];w=C[:,k];S00=S00+w*du[:,0]*dx[:,0];S11=S11+w*du[:,1]*dx[:,1];S01=S01+w*du[:,0]*dx[:,1];S10=S10+w*du[:,1]*dx[:,0]
        c=S00+S11;s=S10-S01;r=np.maximum(np.hypot(c,s),1e-12);c/=r;s/=r;B=np.zeros((nv,2))
        for k in range(3):
            i,j=(k+1)%3,(k+2)%3;dx=x[:,i]-x[:,j];w=C[:,k];rx=w*(c*dx[:,0]-s*dx[:,1]);ry=w*(s*dx[:,0]+c*dx[:,1])
            for q,sg in((i,1),(j,-1)):B[:,0]+=np.bincount(T[:,q],sg*rx,nv);B[:,1]+=np.bincount(T[:,q],sg*ry,nv)
        uv=S.solve(B+1e-9*uv)
    return uv
def pack(sizes,width,pad=0):
    """Укладка прямоугольников (skyline). -> позиции, повороты, высота"""
    order=np.argsort([-max(h,w) for w,h in sizes]);sky=[(0,0,width)];pos=[None]*len(sizes);rotd=[False]*len(sizes);H=0
    def fit(w):
        best=None
        for i,(x,y,l) in enumerate(sky):
            if x+w>width+1e-9:continue
            top=y;j=i;r=w
            while r>1e-9 and j<len(sky):top=max(top,sky[j][1]);r-=sky[j][2]-(max(0,x-sky[j][0]) if j==i else 0);j+=1
            if best is None or (top,x)<best:best=(top,x)
        return best
    for k in order:
        w,h=sizes[k][0]+pad,sizes[k][1]+pad;a=fit(w);b=fit(h)
        c=[(a[0]+h,a,False)] if a else []
        if b:c.append((b[0]+w,b,True))
        if not c:return pos,rotd,1e9
        _,(y,x),r=min(c,key=lambda q:q[0]);W_,H_=(h,w) if r else (w,h);pos[k]=(x+pad/2,y+pad/2);rotd[k]=r;H=max(H,y+H_);new=[]
        for sx,sy,sl in sky:
            if sx+sl<=x or sx>=x+W_:new.append((sx,sy,sl));continue
            if sx<x:new.append((sx,sy,x-sx))
            if sx+sl>x+W_:new.append((x+W_,sy,sx+sl-x-W_))
        new.append((x,y+H_,W_));new.sort();sky=new
    return pos,rotd,H
def raster(uv,T,W,H,off=0.):
    """Растеризация треугольников листа (uv в пикселях, ось y вниз). -> номер грани (-1 пусто), барицентрические"""
    P=np.c_[uv,np.zeros(len(uv))].astype('f');s=scene(P,T);j,i=np.mgrid[0:H,0:W];o=np.c_[i.ravel()+.5,j.ravel()+.5,np.ones(W*H)].astype('f');d=np.tile(np.array([0,0,-1],'f'),(W*H,1));q=s.run(o,d,output=True)
    f=q['primID'].reshape(H,W);u=q['u'].reshape(H,W);v=q['v'].reshape(H,W);return f,np.stack([1-u-v,u,v],-1)
def interp(f,b,T,A):
    """Значение вершинного поля A в текселях"""
    m=f>=0;o=np.zeros(f.shape+A.shape[1:],'f');t=T[f[m]];w=b[m];o[m]=sum(A[t[:,k]]*(w[:,k] if A.ndim==1 else w[:,k:k+1]) for k in range(3));return o
def bleed(img,mask):
    """Заполнение пустых текселей ближайшим цветом"""
    i=distance_transform_edt(~mask,return_distances=False,return_indices=True);return img[tuple(i)]
def tex(img,uv):
    """Билинейная выборка, uv 0..1, ось v вниз"""
    H,W=img.shape[:2];x=uv[:,0]*W-.5;y=uv[:,1]*H-.5;x0=np.floor(x).astype(int);y0=np.floor(y).astype(int);fx=(x-x0)[:,None];fy=(y-y0)[:,None];g=img if img.ndim>2 else img[...,None]
    X0=np.clip(x0,0,W-1);X1=np.clip(x0+1,0,W-1);Y0=np.clip(y0,0,H-1);Y1=np.clip(y0+1,0,H-1);o=(g[Y0,X0]*(1-fx)+g[Y0,X1]*fx)*(1-fy)+(g[Y1,X0]*(1-fx)+g[Y1,X1]*fx)*fy;return o if img.ndim>2 else o[:,0]

# ---------------------------------------------------------------- просмотр
class View:
    """Трассировка нескольких сеток: солнце с тенью, небо, отражённый свет земли, блик. Для проверки формы без игры."""
    def __init__(s):s.parts=[]
    def add(s,V,T,N=None,color=(.6,.55,.5),uv=None,Tg=None,maps=None,rough=.8,spec=.04,alpha=None,ao=None,sss=0.,cull=False):
        N=vnormals(V,T) if N is None else N;s.parts.append(dict(V=np.asarray(V,'f'),T=np.asarray(T,'i4'),N=np.asarray(N,'f'),color=color,uv=uv,Tg=Tg,maps=maps or {},rough=rough,spec=spec,alpha=alpha,ao=ao,sss=sss,cull=cull));return s
    def shoot(s,eye,aim,fov=30,size=(600,900),sun=(.5,.75,-.45),power=3.2,sky=1.,back=(.52,.55,.56),exposure=1.,aa=1,ground=True,flat=False):
        W,H=size;W0,H0=W,H;W*=aa;H*=aa;V=[];T=[];pid=[];b=0
        for i,p in enumerate(s.parts):V.append(p['V']);T.append(p['T']+b);b+=len(p['V']);pid.append(np.full(len(p['T']),i))
        if ground:V.append(np.array([[-6,0,-6],[6,0,-6],[6,0,6],[-6,0,6]],'f'));T.append(np.array([[0,2,1],[0,3,2]])+b);pid.append(np.full(2,-1))
        V=np.concatenate(V);T=np.concatenate(T);pid=np.concatenate(pid);first=np.cumsum([0]+[len(p['T']) for p in s.parts]);S=scene(V,T);eye=np.asarray(eye,float);aim=np.asarray(aim,float)
        f=nrm(aim-eye);r=nrm(np.cross(f,[0,1,0]));u=np.cross(r,f);h=np.tan(np.radians(fov)/2);j,i=np.mgrid[0:H,0:W];d=nrm(f+r*(((i+.5)/W*2-1)*h*W/H)[...,None]+u*((1-(j+.5)/H*2)*h)[...,None]).reshape(-1,3)
        col=np.tile(np.array(back,'f'),(H*W,1));o=np.tile(eye,(H*W,1));act=np.arange(H*W);sun=nrm(np.asarray(sun,float));o=o.astype('f');d=d.astype('f')
        for layer in range(14):
            if not len(act):break
            q=S.run(np.ascontiguousarray(o[act]),np.ascontiguousarray(d[act]),output=True);hit=q['primID']>=0;act=act[hit];pr=q['primID'][hit];uu=q['u'][hit][:,None];vv=q['v'][hit][:,None];tf=q['tfar'][hit][:,None]
            if not len(act):break
            X=o[act]+d[act]*tf;part=pid[pr];done=np.ones(len(act),bool);C=np.zeros((len(act),3),'f')
            for k in np.unique(part):
                m=part==k
                if k<0:N=np.tile([0,1,0],(m.sum(),1)).astype('f');alb=np.full((m.sum(),3),.17,'f');ro=np.full(m.sum(),.95,'f');ao=np.ones(m.sum(),'f');sp0=.03;sss=0
                else:
                    p=s.parts[k];t=p['T'][pr[m]-first[k]];w=np.c_[1-uu[m]-vv[m],uu[m],vv[m]];g=lambda A:sum(A[t[:,c]]*(w[:,c:c+1] if A.ndim>1 else w[:,c]) for c in range(3));N=nrm(g(p['N']));face=(N*d[act[m]]).sum(1)>0;N[face]*=-1
                    M=p['maps'];c=p['color'];sp0=p['spec'];sss=p['sss'];uvh=g(p['uv']) if p['uv'] is not None else None;alb=g(c) if isinstance(c,np.ndarray) and c.ndim==2 else np.tile(np.array(c,'f'),(m.sum(),1))
                    if 'albedo' in M:alb=alb*tex(M['albedo'],uvh)
                    if 'normal' in M:
                        nm=tex(M['normal'],uvh);Tg=nrm(g(p['Tg']));B=np.cross(N,Tg);z=np.sqrt(np.maximum(1-(nm[:,:2]**2).sum(1),.02));N=nrm(Tg*nm[:,:1]+B*nm[:,1:2]+N*z[:,None])
                    ro=tex(M['rough'],uvh) if 'rough' in M else np.full(m.sum(),p['rough'],'f');ao=tex(M['ao'],uvh) if 'ao' in M else np.ones(m.sum(),'f')
                    if p['ao'] is not None:ao=ao*g(p['ao'])
                    if 'alpha' in M:done[m]=tex(M['alpha'],uvh)>.45
                    if p['cull']:ng=np.cross(p['V'][t[:,1]]-p['V'][t[:,0]],p['V'][t[:,2]]-p['V'][t[:,0]]);done[m]&=(ng*d[act[m]]).sum(1)<=0
                    alb=np.where(face[:,None],alb*.45,alb)
                if flat:C[m]=alb;continue
                L=np.tile(sun,(m.sum(),1)).astype('f');sh=cast(S,X[m]+N*.0015+L*.001,L,False,20.)>=19.9;nl=(N@sun).astype('f');E=-d[act[m]];hv=nrm(E+sun);nh=np.clip((N*hv).sum(1),0,1);a2=np.maximum(ro,.12)**4;ds=a2/(np.pi*((nh*nh*(a2-1)+1)**2)+1e-6);fr=sp0+(1-sp0)*(1-np.clip((E*hv).sum(1),0,1))**5
                dif=np.clip(nl,0,1)[:,None]*np.ones(3,'f')
                if sss:wr=np.array([.42,.16,.09],'f')*sss;dif=np.clip((nl[:,None]+wr)/(1+wr),0,1)
                sk=(.62+.38*N[:,1:2])*np.array([.82,.93,1.1],'f')*sky*.62+np.clip(-N[:,1:2]*.5+.5,0,1)*np.array([.17,.155,.13],'f')*power*.42
                rim=(1-np.clip((N*E).sum(1),0,1))[:,None]**4;C[m]=alb*(dif*power*(sh*np.where(nl>-.4,1,0))[:,None]*np.array([1.,.94,.84],'f')+sk*ao[:,None]*1.15)+((ds*fr*np.clip(nl,0,1)*sh)[:,None]*power*.25+rim*.10*ao[:,None]*sky*(1-ro[:,None]*.8))
            col[act[done]]=C[done];o[act[~done]]=X[~done]+d[act[~done]]*.0004;act=act[~done]
        c=col.reshape(H,W,3)*exposure*(1 if flat else .62)
        if not flat:c=c*(1+c/9)/(1+c*.62)
        c=lin2srgb(np.clip(c,0,1))
        if aa>1:c=c.reshape(H0,aa,W0,aa,3).mean((1,3))
        return np.clip(c*255,0,255).astype('u1')
def sheet(tiles,path,cols=None,quality=90):
    from PIL import Image
    cols=cols or len(tiles);h=max(t.shape[0] for t in tiles);w=max(t.shape[1] for t in tiles);rows=(len(tiles)+cols-1)//cols;b=np.zeros((rows*h,cols*w,3),'u1')
    for i,t in enumerate(tiles):b[i//cols*h:i//cols*h+t.shape[0],i%cols*w:i%cols*w+t.shape[1]]=t
    Image.fromarray(b).save(path,quality=quality);print('лист',path,b.shape)
