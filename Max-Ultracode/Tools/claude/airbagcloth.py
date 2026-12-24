"""Подушка безопасности на руле: ткань считается заранее, игра проигрывает готовые позы.

python Tools/claude/airbagcloth.py [--view] [--dst Source/Textures]   ->  wreck_bag.dat
Два круга ткани сшиты по краю, задний держится на ступице. Газ надувает их, выходит через
отверстия, пустая ткань падает на обод и спицы и свисает вниз. Оси руля: X вправо, Y вверх по
плоскости руля, Z к водителю. Сторонних моделей нет, форма посчитана этим скриптом.
Файл: int32 точек, int32 поз, int32 индексов, времена float32, индексы uint16, исходные места на ткани
float32 x,y,слой, затем по позам float16 x,y,z,тень и int8 нормаль с нулём.
"""
import numpy as np,sys,struct,time
from pathlib import Path
from scipy.spatial import cKDTree,Delaunay
root=Path(__file__).resolve().parents[2]
R0,D=.335,.0195
RIM,TUBE=.222,.0185
rng=np.random.default_rng(7)
# ---- выкройка
rows=[]
j=0
while j*D*.866<R0:
    for s in ((1,-1) if j else (1,)):
        y=s*j*D*.866;x=np.arange(-40,41)*D+(j%2)*D*.5
        k=x*x+y*y<(R0-D*.62)**2;rows.append(np.stack([x[k],np.full(k.sum(),y)],1))
    j+=1
inner=np.concatenate(rows);inner+=rng.normal(0,D*.05,inner.shape)
n_rim=int(2*np.pi*R0/D);a=np.arange(n_rim)/n_rim*2*np.pi;edge=np.stack([np.cos(a),np.sin(a)],1)*R0
flat=np.concatenate([inner,edge]);tri=Delaunay(flat).simplices
c=flat[tri];area=.5*((c[:,1,0]-c[:,0,0])*(c[:,2,1]-c[:,0,1])-(c[:,1,1]-c[:,0,1])*(c[:,2,0]-c[:,0,0]))
tri=np.where(area[:,None]>0,tri,tri[:,[0,2,1]]);tri=tri[np.abs(area)>1e-7]
ni,nf=len(inner),len(flat)
# Задний слой: свои внутренние точки, общий край.
back=np.concatenate([np.arange(nf,nf+ni),np.arange(ni,nf)])
T=np.concatenate([tri,back[tri][:,[0,2,1]]])
P0=np.concatenate([flat,inner]);layer=np.concatenate([np.zeros(nf),np.ones(ni)]);layer[ni:nf]=.5
N=len(P0);print('точек',N,'треугольников',len(T))
# ---- связи
E=np.sort(np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]),1);E=np.unique(E,axis=0)
opp={}
for t in T:
    for i in range(3):
        k=tuple(sorted((t[i],t[(i+1)%3])));opp.setdefault(k,[]).append(t[(i+2)%3])
B=np.array([sorted(v) for v in opp.values() if len(v)==2])
def rest(e):return np.linalg.norm(P0[e[:,0]]-P0[e[:,1]],axis=1)
rE=rest(E);rB=rest(B)
# У шва соседи по изгибу лежат на разных слоях.
lb=np.linalg.norm(P0[B[:,0]]-P0[B[:,1]],axis=1);keep=lb>D*.6;B,rB=B[keep],rB[keep]
def colours(e):
    used=[set() for _ in range(N)];c=np.zeros(len(e),int)
    for i in rng.permutation(len(e)):
        a,b=e[i];k=0
        while k in used[a] or k in used[b]:k+=1
        c[i]=k;used[a].add(k);used[b].add(k)
    return [np.where(c==k)[0] for k in range(c.max()+1)]
gE=[(E[i],rE[i][:,None]) for i in colours(E)];gB=[(B[i],rB[i][:,None]) for i in colours(B)]
# ---- начало: ткань сложена на ступице
hub=np.array([0,-.03]);r=np.linalg.norm(P0,axis=1)
X=np.zeros((N,3));fold=.30
X[:,:2]=P0*fold+hub;X[:,2]=.052+.018*(1-layer)+.006*np.sin(P0[:,0]*60)*np.cos(P0[:,1]*53)+rng.normal(0,.0015,N)
fixed=(layer>.9)&(r<.062);home=X.copy();home[fixed,:2]=P0[fixed]*.98+hub;home[fixed,2]=.036;X[fixed]=home[fixed]
V=np.zeros_like(X);w=np.where(fixed,0.,1.)[:,None]
tilt=np.radians(31);G=np.array([0,-np.cos(tilt),-np.sin(tilt)])*9.81
H=1/900
def pressure(t):
    up=np.clip((t-.004)/.02,0,1);return 5200*up*np.exp(-max(0,t-.05)*38)
def normals(X):
    n=np.zeros_like(X);f=np.cross(X[T[:,1]]-X[T[:,0]],X[T[:,2]]-X[T[:,0]])
    for i in range(3):np.add.at(n,T[:,i],f)
    return n
def solid(X,Xo):
    """Руль: обод, ступица, спицы."""
    hit=np.zeros(len(X),bool)
    q=np.hypot(X[:,0],X[:,1]);d=np.stack([q-RIM,X[:,2]],1);l=np.linalg.norm(d,axis=1);need=TUBE+.004
    k=(l<need)&(l>1e-6);m=need/l[k]
    ring=X[k,:2]/np.maximum(q[k],1e-6)[:,None];X[k,:2]=ring*(RIM+d[k,0]*m)[:,None];X[k,2]=d[k,1]*m;hit|=k
    k=(np.abs(X[:,0])<.104)&(X[:,1]>-.12)&(X[:,1]<.046)&(X[:,2]<.047)&(X[:,2]>-.03);X[k,2]=.047;hit|=k
    k=(np.abs(X[:,0])<RIM)&(np.abs(X[:,1]+.012)<.05)&(X[:,2]<.024)&(X[:,2]>-.03);X[k,2]=.024;hit|=k
    # Панель приборов под рулём.
    k=(X[:,2]<-.075)&(X[:,1]>-.12);X[k,2]=-.075;hit|=k
    return hit
def apart(X):
    t=cKDTree(X);p=t.query_pairs(.0115,output_type='ndarray')
    if not len(p):return
    # Соседи по ткани не в счёт.
    far=np.linalg.norm(P0[p[:,0]]-P0[p[:,1]],axis=1);other=np.abs(layer[p[:,0]]-layer[p[:,1]])>.6
    p=p[(far>D*2.2)|(other&(r[p[:,0]]<R0-D*2))]
    if not len(p):return
    d=X[p[:,1]]-X[p[:,0]];l=np.linalg.norm(d,axis=1,keepdims=True)+1e-9;s=d*((.0115-l)/l)*.42
    np.add.at(X,p[:,0],-s*w[p[:,0]]);np.add.at(X,p[:,1],s*w[p[:,1]])
times=np.array([0,.010,.016,.022,.028,.036,.046,.060,.080,.105,.135,.17,.21,.26,.32,.40,.50,.62,.78,1.0,1.3,1.75,2.4])
poses=[X.copy()];t=0;k=1;t0=time.time()
store=root/'Temp/claude/wreck_bag.npz'
if '--again' in sys.argv:poses=list(np.load(store)['p']);k=len(times)
while k<len(times):
    p=pressure(t);n=normals(X);ar=np.linalg.norm(n,axis=1,keepdims=True)+1e-9
    acc=G+np.minimum(p,5200)*n/ar*(ar/(3*D*D*.866*2))*.85
    V+=acc*H*w
    # Ткань не проходит сквозь воздух, поперёк себя она тормозится сильнее.
    u=n/ar;across=(V*u).sum(1,keepdims=True)*u;air=2.2 if t<.12 else 7.
    V-=across*(1-np.exp(-air*H));V*=np.exp(-(.9 if t<.1 else 1.7)*H)
    if t>.5:V*=np.exp(-1.5*H)
    Xo=X.copy();X=X+V*H*w
    hit=np.zeros(N,bool)
    for it in range(7):
        for e,l0 in gE:
            a_,b_=e[:,0],e[:,1];d=X[b_]-X[a_];l=np.linalg.norm(d,axis=1,keepdims=True)+1e-9
            s=d*((l-l0)/l);s*=np.where(l>l0,1.,.72 if t<.05 else .16);wa,wb=w[a_],w[b_];q=wa+wb;q[q==0]=1
            X[a_]+=s*(wa/q);X[b_]-=s*(wb/q)
        if it%3==0:
            for e,l0 in gB:
                a_,b_=e[:,0],e[:,1];d=X[b_]-X[a_];l=np.linalg.norm(d,axis=1,keepdims=True)+1e-9
                s=d*((l-l0)/l)*np.where(l>l0,.0,.03);X[a_]+=s*.5*w[a_];X[b_]-=s*.5*w[b_]
        # Ремни внутри не дают подушке вытянуться к лицу.
        X[:,2]=np.minimum(X[:,2],.262-.35*np.maximum(0,np.hypot(X[:,0],X[:,1]+.03)-.12)**1.5)
        if it in (2,4):apart(X)
        hit|=solid(X,Xo)
    X[fixed]=home[fixed]
    V=(X-Xo)/H
    V[hit]*=.80 if t>.15 else .97
    sp=np.linalg.norm(V,axis=1,keepdims=True);V*=np.minimum(1,30/np.maximum(sp,1e-6))
    t+=H
    if t>=times[k]:
        poses.append(X.copy());print(f't {t:.3f} z {X[:,2].min():.3f}..{X[:,2].max():.3f} y {X[:,1].min():.3f}..{X[:,1].max():.3f} x {abs(X[:,0]).max():.3f}  {time.time()-t0:.0f} с',flush=True);k+=1
# ---- тень в складках: вклад соседних площадок над касательной плоскостью
def open_sky(X,n):
    ar=np.zeros(N);f=np.linalg.norm(np.cross(X[T[:,1]]-X[T[:,0]],X[T[:,2]]-X[T[:,0]]),axis=1)/6
    for i in range(3):np.add.at(ar,T[:,i],f)
    p=cKDTree(X).query_pairs(.10,output_type='ndarray');s=np.zeros(N)
    d=X[p[:,1]]-X[p[:,0]];l2=(d*d).sum(1)+1e-9;l=np.sqrt(l2);u=d/l[:,None]
    ci=(n[p[:,0]]*u).sum(1);cj=-(n[p[:,1]]*u).sum(1);fade=np.clip(1-l/.10,0,1)
    np.add.at(s,p[:,0],ar[p[:,1]]*np.maximum(0,ci-.12)*np.abs(cj)/(np.pi*l2+ar[p[:,1]])*fade);np.add.at(s,p[:,1],ar[p[:,0]]*np.maximum(0,cj-.12)*np.abs(ci)/(np.pi*l2+ar[p[:,0]])*fade)
    s=np.exp(-3.2*s)
    for _ in range(2):
        q=s.copy();c=np.ones(N)
        for a,b in ((0,1),(1,2),(2,0)):np.add.at(q,T[:,a],s[T[:,b]]);np.add.at(c,T[:,a],1)
        s=q/c
    return s
np.savez_compressed(store,p=np.array(poses))
out=bytearray(struct.pack('<3i',N,len(poses),T.size));out+=times.astype('<f4').tobytes();out+=T.astype('<u2').tobytes()
out+=np.stack([P0[:,0]/R0,P0[:,1]/R0,layer],1).astype('<f4').tobytes();shade=[]
for X in poses:
    n=normals(X);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9;o=open_sky(X,n);shade.append(o)
    out+=np.concatenate([X,o[:,None]],1).astype('<f2').tobytes();out+=np.concatenate([np.clip(n*127,-127,127),np.zeros((N,1))],1).astype('i1').tobytes()
dst=root/(sys.argv[sys.argv.index('--dst')+1] if '--dst' in sys.argv else 'Source/Textures')/'wreck_bag.dat'
dst.write_bytes(out);print(dst,len(out)//1024,'КБ')
if '--view' in sys.argv:
    import matplotlib;matplotlib.use('Agg');import matplotlib.pyplot as plt
    from matplotlib.collections import PolyCollection
    fig,ax=plt.subplots(2,6,figsize=(27,9.4),facecolor='#30343a')
    eye=np.array([0,0,.65])
    for a_,i in zip(ax.ravel(),[1,3,6,8,10,12,14,15,17,19,21,22]):
        X=poses[i];n=normals(X);z=eye[2]-X[:,2];p=X[:,:2]/z[:,None]*.65
        f=X[T].mean(1);o=np.argsort(f[:,2]);fn=np.cross(X[T[:,1]]-X[T[:,0]],X[T[:,2]]-X[T[:,0]]);fn/=np.linalg.norm(fn,axis=1,keepdims=True)+1e-9
        vis=fn[:,2]>0;o=o[vis[o]];L=np.array([-.45,.75,.5]);L/=np.linalg.norm(L)
        vn=n/np.linalg.norm(n,axis=1,keepdims=True);vl=(np.clip(vn@L,0,1)*.62+.38)*(.35+.65*shade[i]);c=vl[T].mean(1)[o]
        th=np.linspace(0,2*np.pi,90)
        for rr in (RIM-TUBE,RIM+TUBE):a_.plot(np.cos(th)*rr,np.sin(th)*rr,color='#101010',lw=6)
        a_.add_collection(PolyCollection(p[T[o]],facecolors=np.stack([c,c,c*.97],1).clip(0,1),edgecolors='face',linewidths=.3))
        a_.set_xlim(-.45,.45);a_.set_ylim(-.52,.38);a_.set_aspect('equal');a_.set_title(f'{times[i]:.3f} с',color='w');a_.axis('off')
    plt.tight_layout();plt.savefig(root/'Temp/claude/wreck_bag.jpg',dpi=62)
