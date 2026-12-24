"""Деревья и кусты: скелет растёт колонизацией пространства внутри кроны, толщина по трубной модели, на тонких побегах карты веточек.
Нормали кроны и затенение считаются по объёмной плотности листвы, поэтому соседние карты освещены одинаково.
python tools/trees.py [вид ...] -> work/flora/<вид>.npz и общий game/data/flora.bin"""
import sys,math,gzip,json,struct
from pathlib import Path
import numpy as np,cv2
from scipy.spatial import cKDTree
from scipy import ndimage as nd
from concurrent.futures import ProcessPoolExecutor
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'tools'))
from flora_spec import CELLS,SPRIG,KINDS,CLUST,CLUSTER
U=np.array([0,1.,0]);T8=math.tau
def nrm(v):
    v=np.asarray(v,float);return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
# --- рамки веточек в атласе --------------------------------------------------
def boxes():
    a=cv2.imread(str(root/'game/data/leaf_cards.png'),-1)[...,3];r={}
    w=cv2.imread(str(root/'game/data/leaf_winter.png'),-1)[...,3]
    for i,(n,k) in enumerate(CELLS):
        if n is None:continue
        x,y=i%8*512,i//8*512;c=a[y:y+512,x:x+512]>40
        if i<40:c=c|(w[y:y+512,x:x+512]>60)
        ys,xs=np.where(c);b=[max(0,xs.min()-3)/512,max(0,ys.min()-3)/512,min(512,xs.max()+4)/512,min(512,ys.max()+4)/512]
        r[n,k]=(x/4096,y/4096,b,(a[y:y+512,x:x+512]/255.).mean(),1/8)
    for (n,k),(x,y) in CLUST.items():
        c=a[y:y+256,x:x+256]>40
        if y<2560:c=c|(w[y:y+256,x:x+256]>60)
        ys,xs=np.where(c);r[n,'m%d'%k]=(x/4096,y/4096,[max(0,xs.min()-2)/256,max(0,ys.min()-2)/256,min(256,xs.max()+3)/256,min(256,ys.max()+3)/256],(a[y:y+256,x:x+256]/255.).mean(),1/16)
    return r
# --- скелет ------------------------------------------------------------------
class Skeleton:
    def __init__(s):s.p=[];s.par=[]
    def add(s,p,par):s.p.append(np.asarray(p,float));s.par.append(par);return len(s.p)-1
    def line(s,pts,par):
        for p in pts:par=s.add(p,par)
        return par
def colonize(sk,pts,D,di,dk,rng,trop=(0,0,0),steps=160,jit=.12,taper=None):
    P=np.array(sk.p);par=list(sk.par);pts=np.array(pts);trop=np.array(trop,float)
    for it in range(steps):
        if len(pts)==0:break
        t=cKDTree(P);d,i=t.query(pts,distance_upper_bound=di);ok=np.isfinite(d)
        keep=~(ok&(d<dk));pts,d,i,ok=pts[keep],d[keep],i[keep],ok[keep]
        if not ok.any():
            # подтянуть дальние точки
            if len(pts)==0:break
            di*=1.35
            if di>30:break
            continue
        v=nrm(pts[ok]-P[i[ok]]);acc=np.zeros_like(P);np.add.at(acc,i[ok],v);src=np.unique(i[ok])
        g=nrm(acc[src]);g=nrm(g+trop+rng.normal(0,jit,g.shape));new=P[src]+g*D
        dd,_=t.query(new);m=dd>D*.45
        if not m.any():
            pts=pts[rng.random(len(pts))>.3];continue
        new,src=new[m],src[m];P=np.concatenate([P,new]);par+=[int(q) for q in src]
    sk.p=[q for q in P];sk.par=par;return sk
def radii(sk,R0,tip=.004,ex=2.25):
    n=len(sk.p);par=np.array(sk.par);kid=np.zeros(n,int);a=np.zeros(n);size=np.ones(n)
    for i in range(n-1,-1,-1):
        if a[i]==0:a[i]=tip**ex
        if par[i]>=0:a[par[i]]+=a[i];size[par[i]]+=size[i]
    r=a**(1/ex);r=tip*(r/tip)**(math.log(R0/tip)/math.log(r[0]/tip));return r,size
def chains(sk,size):
    n=len(sk.p);kids=[[] for _ in range(n)]
    for i,q in enumerate(sk.par):
        if q>=0:kids[q].append(i)
    out=[];st=[(0,-1)]
    while st:
        i,q=st.pop();c=[q] if q>=0 else [];
        while True:
            c.append(i);k=kids[i]
            if not k:break
            k=sorted(k,key=lambda j:-size[j])
            for j in k[1:]:st.append((j,i))
            i=k[0]
        out.append(c)
    return out
def smooth(P,ch,it=2,w=.5):
    P=P.copy()
    for _ in range(it):
        for c in ch:
            if len(c)>2:q=P[c];P[c[1:-1]]=q[1:-1]*(1-w)+(q[:-2]+q[2:])*.5*w
    return P
def keepers(q,tol):
    """упрощение ломаной с допуском, зависящим от толщины"""
    n=len(q);k=[0,n-1];st=[(0,n-1)]
    while st:
        a,b=st.pop()
        if b-a<2:continue
        d=q[b]-q[a];L=np.linalg.norm(d);d=d/max(L,1e-6);v=q[a+1:b]-q[a];e=np.linalg.norm(v-(v@d)[:,None]*d,axis=1);j=int((e/tol[a+1:b]).argmax())
        if e[j]>tol[a+1+j]:k.append(a+1+j);st+=[(a,a+1+j),(a+1+j,b)]
    return sorted(set(k))
class Bark:
    def __init__(s):s.v=[];s.n=[];s.t=[];s.c=[];s.i=[];s.k=0;s.raw=[]
    def tube(s,q,r,sides,kind,flare=0.,seed=0,vs=.5,rings=None):
        q=np.asarray(q,float);r=np.asarray(r,float);s.raw.append((q,r,kind,flare,seed));n=len(q);t=nrm(np.gradient(q,axis=0));x=nrm(np.cross(t[0],[0,0,1.] if abs(t[0][2])<.9 else [1.,0,0]))
        L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]);rep=max(1.,round(r[0]*T8/.62*(2 if kind==0 else 1)));f=np.linspace(0,T8,sides+1)
        for i in range(n):
            x=nrm(x-t[i]*(x@t[i]));z=np.cross(t[i],x);d=np.cos(f)[:,None]*x+np.sin(f)[:,None]*z;rr=np.full(sides+1,r[i])
            if flare>0:
                y=max(0.,q[i][1]);rr=rr*(1+flare*math.exp(-y/.38)*(1+.34*np.cos(f*5+seed)+.18*np.cos(f*3+seed*2.)))*(1+.035*np.cos(f*2+seed+i))
            s.v.append(q[i]+d*rr[:,None]);s.n.append(d);s.t.append(np.stack([f/T8*rep,np.full(sides+1,L[i]*vs)],1));s.c.append(np.stack([np.ones(sides+1),np.full(sides+1,kind,float),np.full(sides+1,r[i]),np.zeros(sides+1)],1))
            if i:
                a=s.k+(i-1)*(sides+1);b=a+sides+1;j=np.arange(sides);s.i.append(np.stack([a+j,b+j,b+j+1,a+j,b+j+1,a+j+1],1).reshape(-1))
        s.k+=n*(sides+1)
    def arr(s):return np.concatenate(s.v),np.concatenate(s.n),np.concatenate(s.t),np.concatenate(s.c),np.concatenate(s.i)
def wood(b,sk,r,ch,P,budget,kind,birch=False,flare=.38,rmin=.006,seed=0,conif=False):
    """трубки от толстых к тонким, пока хватает бюджета треугольников"""
    order=sorted(ch,key=lambda c:-r[c[min(1,len(c)-1)]]*(1+len(c)*.02));used=0
    for c in order:
        rr=r[c].copy();q=P[c].copy()
        if c[0]!=0 or len(c)<2:rr[0]=min(rr[0],rr[min(1,len(c)-1)]*1.25)
        big=rr[0]
        if big<rmin and used>budget*.8:continue
        m=rr>rmin*.6;m[:2]=True;q,rr=q[m],rr[m]
        if len(q)<2:continue
        sd=12 if big>.16 else 9 if big>.09 else 7 if big>.05 else 5 if big>.022 else 4 if big>.012 else 3
        tr=c[0]==0 and flare>0
        if tr:
            # подошва ствола: частые кольца у земли
            y=np.array([-.35,.0,.12,.32,.7,1.3]);d=nrm(q[1]-q[0]);add=np.array([q[0]+d*(v/max(d[1],.5)) for v in y]);k=q[:,1]>1.7;q=np.concatenate([add,q[k]]);rr=np.concatenate([np.full(6,rr[0]),rr[k]])
        kk=keepers(q,.012+rr*(.22 if not tr else .10))
        if tr:kk=sorted(set(kk)|set(range(6)))
        t=(len(kk)-1)*sd*2
        if used+t>budget:continue
        used+=t;g=kind
        b.tube(q[kk],rr[kk],sd,g,flare if tr else 0.,seed)
    return used
# --- листва ------------------------------------------------------------------
class Leaves:
    def __init__(s,bx,rng):s.bx=bx;s.rng=rng;s.q=[];s.uv=[];s.cen=[];s.tan=[];s.gn=[];s.w=[];s.hue=[];s.area=[];s.dir=[]
    def card(s,name,k,p,a,n,size,fold=.05,wind=.7,hue=.5,flip=False):
        """p основание побега, a его направление, n лицевая нормаль карты, size сторона клетки в метрах"""
        x0,y0,b,cov,cs=s.bx[name,k];a=nrm(a);n=nrm(n-a*(n@a));t=np.cross(a,n)*(-1 if flip else 1)
        u0,v0,u1,v1=b;f=fold*size
        co=[(u0,v1,f),(u1,v1,-f),(u1,v0,f),(u0,v0,-f)];q=np.array([p+t*(u-.5)*size+a*(.985-v)*size+n*h for u,v,h in co])
        s.q.append(q);s.uv.append(np.array([[x0+u*cs,y0+v*cs] for u,v,h in co]));s.cen.append(q.mean(0));s.tan.append(t);s.gn.append(n if not flip else -n);s.w.append(wind);s.hue.append(hue);s.area.append(cov*size*size);s.dir.append(a)
def light(P,area,cell=.25,dirs=44,reach=7.,k=.62,extra=None):
    """плотность листвы -> функция (точки) -> (нормаль кроны, открытость небу)"""
    lo=P.min(0)-1.5;hi=P.max(0)+1.5;sh=np.ceil((hi-lo)/cell).astype(int)+1;g=np.zeros(sh)
    f=(P-lo)/cell;i0=np.floor(f).astype(int);fr=f-i0
    for d in np.ndindex(2,2,2):
        w=np.prod(np.where(np.array(d),fr,1-fr),axis=1);np.add.at(g,tuple((i0+d).T),w*area)
    g/=cell**3;ds=nd.gaussian_filter(g,.6);wide=nd.gaussian_filter(g,.62/cell);mid=nd.gaussian_filter(g,.34/cell)
    G=[-(a*.7+b*.3) for a,b in zip(np.gradient(wide,cell),np.gradient(mid,cell))]
    i=np.arange(dirs)+.5;ph=np.arccos(1-2*i/dirs);th=math.pi*(1+5**.5)*i;V=np.stack([np.sin(ph)*np.cos(th),np.cos(ph),np.sin(ph)*np.sin(th)],1)
    W=np.where(V[:,1]>0,.42+.58*V[:,1],.16+.10*V[:,1])
    def f(Q):
        c=((Q-lo)/cell).T;N=np.stack([nd.map_coordinates(a,c,order=1,mode='nearest') for a in G],1);T=np.zeros(len(Q))
        st=np.arange(.22,reach,.30)
        for v,w in zip(V,W):
            tau=np.zeros(len(Q))
            for t in st:tau+=nd.map_coordinates(ds,((Q+v*t-lo)/cell).T,order=1,mode='constant')
            T+=w*np.exp(-tau*.30*k)
        return N,T/W.sum()
    return f,mid,lo,cell
def middle(L,b,rng,leaf,count,scale,spread=.22):
    """средний план: соседние веточки одного кудря заменяет одна крупная, ствол и главные сучья пятигранные"""
    cen=np.array(L.cen);dr=np.array(L.dir);gn=np.array(L.gn);area=np.array(L.area);F=np.concatenate([cen,dr*spread],1);M=Leaves(L.bx,rng);big=(leaf,'m0') in L.bx;Z=(CLUSTER if big else {k:v[0] for k,v in SPRIG.items()})[leaf];K=[k for n,k in L.bx if n==leaf and isinstance(k,str)==big and (big or k<4)]
    c0=F[rng.permutation(len(F))[:count]].copy();lab=None
    for _ in range(9):
        lab=cKDTree(c0).query(F)[1];w=np.bincount(lab,area,len(c0));ok=w>0
        for j in range(6):c0[ok,j]=np.bincount(lab,area*F[:,j],len(c0))[ok]/w[ok]
    for j in np.nonzero(ok)[0]:
        i=np.nonzero(lab==j)[0];wt=area[i,None];a=nrm((dr[i]*wt).sum(0)+rng.normal(0,.10,3)*wt.sum());g=gn[i]*np.where(gn[i]@U<0,-1,1)[:,None];n=nrm((g*wt).sum(0)/wt.sum()+rng.normal(0,.22,3));k=K[int(rng.integers(len(K)))];x=L.bx[leaf,k][2];mid=.985-(x[1]+x[3])*.5
        s=Z*scale*rng.uniform(.90,1.10)*min(1.25,max(.72,(wt.sum()/area.sum()*len(c0))**.35));c=np.average(cen[i],axis=0,weights=area[i]);M.card(leaf,k,c-a*s*mid,a,n,s,.05,float(np.mean(np.array(L.w)[i])),float(np.mean(np.array(L.hue)[i])),rng.random()<.5)
    B=Bark();used=0;lim=360 if len(cen)>800 else 60
    for q,r,kd,fl,sd in sorted(b.raw,key=lambda t:-t[1][0]*(.3+np.linalg.norm(t[0][-1]-t[0][0]))):
        kk=keepers(q,.05+r*.35);sides=6 if r[0]>.12 else 5 if r[0]>.035 else 3
        if fl>0:kk=sorted(set(kk)|{0,min(2,len(q)-1),min(4,len(q)-1)})
        t=(len(kk)-1)*sides*2
        if used+t>lim:continue
        used+=t;B.tube(q[kk],r[kk]*(1.05 if sides<6 else 1.02),sides,kd,fl,sd)
    return M,B
def finish(name,b,L,rng,H,crown=None,npow=.62,upn=.28,ao=(.34,1.05),kd=.62,cone=False,leaf=None,mids=760):
    cen=np.array(L.cen);area=np.array(L.area);f,_,_,_=light(cen,area,k=kd);V=np.array(L.q).reshape(-1,3);N,T=f(V)
    c0=np.average(cen,axis=0,weights=area);ax=np.array([0,c0[1],0]);ext=np.percentile(np.abs(cen-ax),[88],axis=0)[0]+.3;Rh=max(ext[0],ext[2]);Rv=ext[1];g0=np.percentile(np.linalg.norm(N,axis=1),35)
    # открытость: выравниваем по самому дереву, чтобы внутри было темно, но не черно; средний план берёт те же пороги
    lo_,hi_=np.percentile(T,[4,96]);op=lambda T:np.clip((T-lo_)/(hi_-lo_),0,1.05)**npow
    def mesh(L,b,lvl,NT=None):
        q=np.array(L.q);n4=len(q);V=q.reshape(-1,3);N,T=NT or f(V);bark=b.arr();Nb,Tb=f(bark[0]);out=nrm((V-ax)/np.array([Rh,Rv,Rh]));gl=np.linalg.norm(N,axis=1,keepdims=True);N=N/np.maximum(gl,g0)
        gn=np.repeat(np.array(L.gn),4,0);no=nrm(N*.62+out*.42+U*upn);sg=np.where((gn*no).sum(1,keepdims=True)<0,-1,1);no=nrm(no+gn*sg*.14);A=ao[0]+(ao[1]-ao[0])*op(T);Ab=np.clip(op(Tb)*.75+.30,.30,1.)
        h=np.repeat(rng.permutation(n4)/max(1,n4),4);col=np.stack([A,np.repeat(np.array(L.w),4),np.clip(np.repeat(np.array(L.hue),4),0,1),h],1);tan=np.concatenate([np.repeat(np.array(L.tan),4,0),np.ones((n4*4,1))],1)
        bc=bark[3].copy();bc[:,0]=Ab;bc[:,3]=lvl
        return dict(v=V,n=no,t=tan,uv=np.array(L.uv).reshape(-1,2),c=col,cen=np.concatenate([np.repeat(np.array(L.cen),4,0),np.full((n4*4,1),float(lvl))],1),i=(np.arange(n4)[:,None]*4+np.array([0,2,1,0,3,2])).reshape(-1),bv=bark[0],bn=bark[1],bt=bark[2],bc=bc,bi=bark[4])
    d=mesh(L,b,0,(N,T));tot=np.concatenate([d['v'],d['bv']]);sx=np.abs(tot[:,[0,2]]).max()*2.04;sy=tot[:,1].max()*1.01
    # толща: средняя оптическая плотность кроны для аналитической самотени
    dens=area.sum()/(4/3*math.pi*Rh*Rh*Rv)*.5;d['span']=np.array([sx,sy]);d['crown']=np.array([c0[1],Rh,Rv,dens])
    # средний план: размер карт подбираем так, чтобы закрытая площадь силуэта совпала с ближним мешем
    from flora_raster import render
    w,h=(150,int(150*sy/sx)) if sx<sy else (int(170*sx/sy),170);cov=lambda m:np.mean([render(name,az,w,h,d=m)['a'].mean() for az in(.4,1.7,3.1)]);ref=cov(d);sc=.92;st=rng.bit_generator.state
    for _ in range(5):
        rng.bit_generator.state=st;M,B=middle(L,b,rng,leaf,mids,sc);m=mesh(M,B,1);m['span'],m['crown']=d['span'],d['crown'];c=cov(m)
        if abs(c/ref-1)<.012:break
        sc*=(ref/c)**(.75)
    print(f'{name:12s} ближний {len(d["i"])//3+len(d["bi"])//3} средний {len(m["i"])//3+len(m["bi"])//3} площадь карт {quads(d):.0f} и {quads(m):.0f} м2, силуэт {ref:.3f} и {c:.3f}, карта среднего x{sc:.2f}, плотность {dens:.2f}, размер {sx:.1f}x{sy:.1f}',flush=True)
    for k in('v','n','t','uv','c','cen','i','bv','bn','bt','bc','bi'):d['m_'+k]=m[k]
    (root/'work/flora').mkdir(parents=True,exist_ok=True);np.savez_compressed(root/f'work/flora/{name}.npz',**d);return name
def quads(d):
    q=d['v'].reshape(-1,4,3);return np.linalg.norm(np.cross(q[:,1]-q[:,0],q[:,3]-q[:,0]),axis=1).sum()
def lobes(rng,n,env,H0,H1,rad,sq=.75,inner=.35,over=.66):
    """центры кудрей кроны внутри огибающей env(доля)->радиус, с промежутками между ними"""
    out=[];tr=0
    while len(out)<n and tr<9000:
        tr+=1;f=rng.uniform(0,1);R=env(f);an=rng.uniform(0,T8);r=R*(inner+(1-inner)*math.sqrt(rng.random())) if rng.random()<.86 else R*rng.uniform(0,.4)
        c=np.array([math.cos(an)*r,H0+(H1-H0)*f,math.sin(an)*r]);s=rad*rng.uniform(.72,1.25)
        if all(np.linalg.norm((c-o)*[1,1.2,1])>(s+q)*over for o,q in out):out.append((c,s))
    return out
def cloud(rng,lb,per,sq=.72,ymin=.6):
    p=[]
    for c,s in lb:
        k=int(per*s**2.2);v=nrm(rng.normal(0,1,(k,3)))*(rng.random((k,1))**.42)*s;v[:,1]*=sq;p.append(c+v)
    p=np.concatenate(p);return p[p[:,1]>ymin]
def sprout(L,sk,P,r,ch,rng,name,count,thin,size=1.,up=.25,side=(.6,1.15),face=(.5,.7,.45),cx=(0,0),tips=.5,hue0=.5):
    """карты веточек на тонких побегах: на концах вдоль побега, по бокам через один"""
    S0,K=SPRIG[name];tip=[];mid=[]
    for c in ch:
        q=[i for i in c if r[i]<thin]
        if len(q)>=1 and len(c)>1:
            d=nrm(P[c[-1]]-P[c[-2]]);tip.append((P[c[-1]],d,len(tip)))
            for j,i in enumerate(q):
                k=c.index(i)
                if 0<k<len(c)-1:mid.append((P[i],nrm(P[c[k+1]]-P[c[k-1]]),len(tip)+j))
    nt=min(int(count*tips),len(tip)*3);a=[tip[i%len(tip)] for i in rng.permutation(len(tip)*3)[:nt]] if tip else [];nm=count-len(a)
    if mid:
        ix=np.concatenate([rng.permutation(len(mid)) for _ in range(nm//len(mid)+1)])[:nm];b=[mid[i] for i in ix]
    else:b=[]
    hx=rng.normal(0,1,(9,3))
    def put(p,d,tipped,j):
        out=nrm(p-np.array([cx[0],p[1]-.5,cx[1]])+1e-6)
        if not tipped:
            x=nrm(np.cross(d,U)+rng.normal(0,.35,3));d=nrm(d*math.cos(1.)+x*(1 if j%2 else -1)*math.sin(rng.uniform(*side))+rng.normal(0,.12,3))
        else:d=nrm(d+rng.normal(0,.38,3))
        d=nrm(d+U*up+out*.18);n=nrm(U*face[0]+out*face[1]+rng.normal(0,face[2],3));s=S0*size*rng.uniform(.84,1.12)
        h=hue0+.16*math.sin(p@hx[0]*.8+1.)*math.sin(p@hx[1]*.7)+rng.normal(0,.10);k=int(rng.integers(2))+(2 if rng.random()<(.80 if tipped else .38) else 0);L.card(name,k,p-d*s*.10,d,n,s,wind=.75,hue=h,flip=rng.random()<.5)
    for p,d,j in a:put(p,d,True,j)
    for p,d,j in b:put(p,d,False,j)
def broad(name,rng,bx,leaf,H,W,first,env,nl,lr,trunk_r,cards=2620,budget=1750,kind=.5,lead=.75,split=None,D=.27,per=5.,up=.25,lean=.03,face=(.5,.7,.45),thin=.017,sq=.80,npow=.62,trop=(0,.10,0),inner=.42,size=1.16,over=.45,D2=1.42):
    sk=Skeleton();le=rng.normal(0,lean,2)*H;ph=rng.uniform(0,6,2);axis=lambda f:np.array([le[0]*f*f+math.sin(f*5+ph[0])*.012*H*f,H*f,le[1]*f*f+math.cos(f*4+ph[1])*.012*H*f])
    n=int(H*lead/D);top=sk.line([axis(i/n*lead) for i in range(n+1)],-1)
    if split:
        # крупные скелетные ветви от развилки
        for k in range(split[1]):
            an=k*T8/split[1]+rng.normal(0,.35);f=split[0]*rng.uniform(.82,1.25);i=int(f*H/D);L=W*rng.uniform(.26,.40);a=sk.p[min(i,n)];q=[];d=nrm(np.array([math.cos(an),rng.uniform(.75,1.35),math.sin(an)]));p=a
            for t in range(int(L/D)):p=p+d*D;d=nrm(d+np.array([math.cos(an)*.03,.035,math.sin(an)*.03])+rng.normal(0,.09,3));q.append(p)
            sk.line(q,min(i,n))
    lb=lobes(rng,nl,lambda f:env(f)*W*.5*(.86),H*first+lr*.5,H-lr*.72,lr,inner=inner,over=over);pts=cloud(rng,lb,per,sq);f=np.clip(pts[:,1]/H,0,1);pts[:,0]+=le[0]*f*f;pts[:,2]+=le[1]*f*f
    colonize(sk,pts,D,D*9,D*D2,rng,trop);r,sz=radii(sk,trunk_r);P=np.array(sk.p);ch=chains(sk,sz);P=smooth(P,ch,3)
    b=Bark();wood(b,sk,r,ch,P,budget,kind,seed=rng.uniform(0,6));L=Leaves(bx,rng);sprout(L,sk,P,r,ch,rng,leaf,cards,thin,size=size,up=up,face=face);return finish(name,b,L,rng,H,npow=npow,leaf=leaf,mids=170 if cards<800 else 780)
def birch(name,rng,bx,H,W,stems,cards=2620,budget=1500,q=1.):
    sk=Skeleton();D=.30*q;tips=[]
    base=sk.add([0,0,0],-1);allp=[]
    for s in range(stems):
        an=rng.uniform(0,T8);ln=(.03 if stems==1 else .095)*H;le=np.array([math.cos(an+s*math.pi),math.sin(an+s*math.pi)])*ln;h=H*(1. if s==0 else .86);n=int(h*.93/D);ph=rng.uniform(0,6)
        sk.line([np.array([le[0]*(i/n)**.9+math.sin(i/n*5+ph)*.12*i/n,h*.93*i/n,le[1]*(i/n)**.9+math.cos(i/n*4+ph)*.12*i/n]) for i in range(1,n+1)],base)
        env=lambda f:(math.sin(math.pi*min(1,(.10+.86*f))**.72))**.8
        lb=lobes(rng,26//stems+6,lambda f:env(f)*W*.5*.80,h*.25,h*.97,W*.14,inner=.40,over=.55);p=cloud(rng,lb,26/q**2.2,1.05);f=np.clip((p[:,1])/h,0,1);p[:,0]+=le[0]*f;p[:,2]+=le[1]*f;allp.append(p)
    colonize(sk,np.concatenate(allp),D,D*8,D*1.7,rng,(0,.34,0),jit=.08);r,size=radii(sk,.135*q if stems==1 else .15);P=np.array(sk.p);ch=chains(sk,size);P=smooth(P,ch,3)
    # свисающие плети от концов тонких ветвей
    L=Leaves(bx,rng);cand=[i for c in ch for i in c if r[i]<.013*max(.7,q)];rng.shuffle(cand);n=0;S0=SPRIG['birch'][0];strands=[]
    for i in cand*3:
        if n>=cards:break
        p=P[i];out=nrm(np.array([p[0],0,p[2]])+rng.normal(0,.3,3)*[1,0,1]);d=nrm(out*rng.uniform(.3,.9)+U*rng.uniform(-.2,.35)+rng.normal(0,.2,3));m=int(rng.integers(1,4));hue=.5+.14*math.sin(p@[.9,.5,.7])+rng.normal(0,.09);q=[p]
        for k in range(m):
            nn=nrm(out*.85+U*.28+rng.normal(0,.5,3));s=S0*rng.uniform(.82,1.08);L.card('birch',int(rng.integers(2))+(2 if k==m-1 or rng.random()<.3 else 0),p-d*s*.06,d,nn,s,wind=.8+.1*k,hue=hue,flip=rng.random()<.5);n+=1;p=p+d*s*.62;d=nrm(d*.55-U*.62+out*.05+rng.normal(0,.10,3));q.append(p)
        if m>1 and len(strands)<budget//28:strands.append(q)
    b=Bark();wood(b,sk,r,ch,P,budget-len(strands)*12,1.,flare=.28,seed=2.);
    for q in strands:b.tube(q[:3],np.linspace(.006,.003,len(q[:3])),3,1.)
    return finish(name,b,L,rng,H,npow=.60,leaf='birch',mids=230 if cards<1000 else 800)
def spruce(name,rng,bx,H,R,bare,droop,up,gap=1.,leaf='spruce',cards=2380,shape=.80,density=1.,upturn=.35,budget=1500,trunk=.0108,kind=0.,hang=.6,npow=.7,big=1.38):
    b=Bark();L=Leaves(bx,rng);le=rng.normal(0,.010,2)*H;ax=lambda f:np.array([le[0]*f*f,H*f,le[1]*f*f]);S0=SPRIG[leaf][0];n=11;w1,w2,w3=rng.uniform(0,6,3)
    y=[-.3/H,0,.012,.035]+list(np.linspace(.08,.995,n));b.tube([ax(f) for f in y],[H*trunk*(1-max(0,f))**.9+.012 for f in y],10,kind,.35,1.)
    W=[];f=bare;an=rng.uniform(0,T8);ga=.0265*18/H*gap
    # ярусы: мутовка из 4..6 ветвей и редкие между ними
    while f<.955:
        g=(f-bare)/(1-bare);k=int(round((5.4-1.4*g)*density+rng.normal(0,.4)));L0=R*((1-g)**shape*(.80+.20*min(1,g/.12))+.03);gust=rng.uniform(.86,1.10)
        for i in range(max(3,k)):
            an+=T8/max(3,k)+rng.normal(0,.13);W.append((f+rng.normal(0,.0045),an,L0*gust*(1+.13*math.sin(an+w1+f*7)+.07*math.sin(an*2+w2))*(.45 if rng.random()<.05 else 1.)*rng.uniform(.76,1.10),g))
        for i in range(int(rng.integers(1,3))):W.append((f+ga*.5*rng.uniform(.7,1.3),rng.uniform(0,T8),L0*rng.uniform(.45,.8),g))
        an+=.6;f+=ga*(1.10-.42*g)*rng.uniform(.88,1.14)
    # сухие сучья ниже кроны
    for i in range(int(bare*H*2.6)):
        f=rng.uniform(.08,bare+.05);a=rng.uniform(0,T8);d=nrm([math.cos(a),rng.uniform(-.4,.02),math.sin(a)]);p=ax(f);l=rng.uniform(.3,1.4);b.tube([p,p+d*l],[.014,.004],3,kind)
    need=[]
    for f,a,l,g in W:need.append(max(1.,l/.27))
    kq=cards/sum(3+2.1*q for q in need);hs=rng.normal(0,1,3)
    for f,a,l,g in W:
        p=ax(f);d0=np.array([math.cos(a),0,math.sin(a)]);rise=up*g**1.1-droop*(1-g)+rng.normal(0,.05);m=max(4,int(l/.32));pts=[p];sl=rise
        # ветвь провисает и загибается вверх на конце
        for j in range(m):
            t=(j+1)/m;s=rise-(.30*droop+.10)*math.sin(math.pi*t*.9)*(1-g*.7)+upturn*max(0,t-.55)*1.6*(1-g*.6);pts.append(pts[-1]+nrm(d0+U*s)*l/m)
        pts=np.array(pts);kk=keepers(pts,np.full(len(pts),.07));b.tube(pts[kk],(np.linspace(min(.010,.006+l*.003)+.0075*l,.004,len(pts))*(.55+.45*min(1,H/9)))[kk],3,kind)
        x=nrm(np.cross(d0,U));hu=.34+.26*g+.16*math.sin(p@hs+a)+rng.normal(0,.10);A=lambda t:np.array([np.interp(t*m,np.arange(m+1),pts[:,c]) for c in range(3)])
        tn=lambda t:nrm(A(min(1,t+.06))-A(max(0,t-.06)));wd=lambda t:.35+.5*t
        s=S0*rng.uniform(.86,1.04)*min(1.,.45+l*.45)*big**.5;dd=tn(1.);L.card(leaf,int(rng.integers(4)),A(max(0.,1-.62*s/l)),dd,nrm(U+rng.normal(0,.22,3)),s,.04,.85,hu+.12,rng.random()<.5)
        q=max(1,int(round(l/.27*kq+rng.uniform(-.3,.3))))
        for j in range(q):
            t=1-(j+rng.uniform(.3,.9))/q*(.90 if l>1. else .75);w=min(1.,.55+.9*(1-t)*l/1.6)*rng.uniform(.82,1.08)*big;tt=tn(t);p0=A(t)
            for sd in(-1,1):
                dr=rng.uniform(.12,.50)*(1-.5*g)*(1.2 if leaf=='spruce' else .35);d=nrm(tt*rng.uniform(.62,.95)+x*sd*.95-U*dr);s=S0*w*rng.uniform(.88,1.08);L.card(leaf,int(rng.integers(4)),p0-d*s*.03,d,nrm(U+tt*.15+x*sd*.25+rng.normal(0,.26,3)),s,.05,wd(t),hu+rng.normal(0,.06),rng.random()<.5)
            if rng.random()<hang*(1-.6*g):
                # бахрома под ветвью
                d=nrm(tt*.75-U*.62+x*rng.normal(0,.3));s=S0*w*.92;k=4+int(rng.integers(2)) if leaf=='spruce' else int(rng.integers(4));L.card(leaf,k,p0,d,nrm(x*rng.choice([-1,1])+U*.25+rng.normal(0,.25,3)),s,.04,wd(t),hu-.12,rng.random()<.5)
    # лапы у самого ствола закрывают его, как у настоящей ели
    for f,a,l,g in W[::1 if leaf!='larch' else 3]:
        if rng.random()<.62:
            a+=rng.normal(0,.7);d0=np.array([math.cos(a),0,math.sin(a)]);d=nrm(d0*rng.uniform(.7,1.3)-U*rng.uniform(.0,.5)*(1-g)+U*.35*g);s=S0*rng.uniform(.62,.95)*min(1.1,.4+l*.45);L.card(leaf,int(rng.integers(4)),ax(f)+d0*.06,d,nrm(U*.5+d0*.7+rng.normal(0,.35,3)),s,.05,.3,.30+.2*g+rng.normal(0,.08),rng.random()<.5)
    for i in range(11):
        a=i*2.4;d=nrm([math.cos(a)*(1.1-.09*i),1,math.sin(a)*(1.1-.09*i)]);L.card(leaf,int(rng.integers(4)),ax(.905+.0085*i),d,nrm([math.cos(a),.3,math.sin(a)]),S0*(.60-.028*i),.03,.8,.45)
    return finish(name,b,L,rng,H,npow=npow,upn=.34,ao=(.30,1.05),cone=True,leaf=leaf,mids=210 if cards<1000 else 840)
def pine(name,rng,bx,H,W):
    """сосна: рыжий ствол, зонтичная крона из пучков"""
    sk=Skeleton();D=.34;le=rng.normal(0,.03,2)*H;n=int(H*.90/D);ax=lambda f:np.array([le[0]*f*f+math.sin(f*6)*.10,H*f,le[1]*f*f+math.cos(f*5)*.10]);sk.line([ax(i/n*.90) for i in range(n+1)],-1)
    env=lambda f:(math.sin(math.pi*min(1,.24+.70*f)))**.7;lb=lobes(rng,34,lambda f:env(f)*W*.5*.85,H*.50,H*.985,1.0,inner=.5,over=.52);pts=cloud(rng,lb,7,.62)
    colonize(sk,pts,D,D*9,D*1.6,rng,(0,.03,0),jit=.14);r,size=radii(sk,.19);P=np.array(sk.p);ch=chains(sk,size);P=smooth(P,ch,2);b=Bark();wood(b,sk,r,ch,P,2000,.25,flare=.25)
    for i in range(16):
        f=rng.uniform(.22,.55);a=rng.uniform(0,T8);p=ax(f);d=nrm([math.cos(a),rng.uniform(-.3,.2),math.sin(a)]);b.tube([p,p+d*rng.uniform(.25,1.)],[.022,.008],3,0.)
    L=Leaves(bx,rng);sprout(L,sk,P,r,ch,rng,'pine',2350,.022,size=1.05,up=.55,face=(.4,.55,.6),tips=.62);return finish(name,b,L,rng,H,npow=.62,upn=.36,leaf='pine',mids=720)
def bush(name,rng,bx,leaf,H,W,stems,cards,budget,lr=.42,size=1.,round_=.8,up=.35,box=None,thin=.016,D=.13,fold=.05,npow=.6):
    sk=Skeleton();sk.add([0,-.12,0],-1);rad=[]
    for i in range(stems):
        a=i*T8/stems+rng.normal(0,.4);r0=W*.10*rng.random()+.03;q0=sk.add([math.cos(a)*r0*.6,.0,math.sin(a)*r0*.6],0);d=nrm([math.cos(a)*.42,1.,math.sin(a)*.42]);p=sk.p[q0].copy();q=[]
        if box:d=nrm([math.cos(a)*.9*box[0],1.,math.sin(a)*.5])
        for t in range(int(H*.42/D)):p=p+d*D;d=nrm(d+rng.normal(0,.10,3)+[0,.02,0]);q.append(p.copy())
        sk.line(q,q0)
    if box:
        m=900;v=rng.uniform(-1,1,(m,3));k=np.abs(v).argmax(1);v[np.arange(m),k]=np.sign(v[np.arange(m),k])*rng.uniform(.80,1.,m);pts=v*[box[0]*.5-.10,H*.5-.12,box[1]*.5-.10]+[0,H*.5+.04,0]
    else:
        lb=lobes(rng,int(22*W/1.9),lambda f:math.sqrt(max(0,1-(max(0,f-.22)/.80)**2.2))*(.86+.14*min(1,f/.2))*W*.5*round_,H*.09,H-lr*.62,lr,inner=.4,over=.52);pts=cloud(rng,lb,120,.85,.06)
    colonize(sk,pts,D,D*7,D*1.7,rng,(0,.16,0),jit=.14);r,size_=radii(sk,.030,.0025);r[0]=.03;P=np.array(sk.p);ch=chains(sk,size_);P=smooth(P,ch,1);b=Bark();wood(b,sk,r,ch,P,budget,.5,flare=0.,rmin=.004)
    L=Leaves(bx,rng)
    if not box:
        sprout(L,sk,P,r,ch,rng,leaf,cards-34,thin,size=size,up=up,face=(.45,.8,.45),tips=.6)
        for i in range(34):
            a=i*T8/34+rng.normal(0,.1);o=np.array([math.cos(a),0,math.sin(a)]);q=o*W*.5*round_*rng.uniform(.62,.92)+U*rng.uniform(.0,.16);d=nrm(o*rng.uniform(.3,1.)+U*rng.uniform(.2,.9)+rng.normal(0,.3,3));s=SPRIG[leaf][0]*size*rng.uniform(.8,1.05);L.card(leaf,int(rng.integers(4)),q-d*s*.15,d,nrm(o*.9+U*.4+rng.normal(0,.35,3)),s,wind=.4,hue=.4+rng.normal(0,.1),flip=rng.random()<.5)
    else:
        w,dp=box;S0=SPRIG[leaf][0]*size;ar=np.array([w*H,w*H,dp*H,dp*H,w*dp*1.5]);ar/=ar.sum()
        for i in range(48):
            q=np.array([rng.uniform(-.5,.5)*(w-.3),rng.uniform(-.05,H-.55),rng.uniform(-.25,.25)*dp]);d=nrm(U+rng.normal(0,.35,3)*[1,0,.3]);n=nrm(np.array([rng.normal(0,.3),.1,rng.choice([-1.,1.])]));L.card(leaf,int(rng.integers(4)),q,d,n,S0*1.45,wind=.2,hue=.35,flip=rng.random()<.5)
        for i in range(cards-48):
            k=int(rng.choice(5,p=ar));o=np.array([[0,0,1.],[0,0,-1],[1,0,0],[-1,0,0],[0,1,0]][k]);v=rng.uniform(-1,1,3);q=np.array([v[0]*w*.5,H*(.5+.5*v[1]),v[2]*dp*.5]);s=S0*rng.uniform(.78,1.05)
            if k<2:q[2]=o[2]*dp*.5
            elif k<4:q[0]=o[0]*w*.5
            else:q[1]=H
            d=nrm(o*rng.uniform(.25,.8)+U*rng.uniform(-.2,1.)+rng.normal(0,.38,3)*(1-np.abs(o)*.5));n=nrm(o+rng.normal(0,.34,3)+U*.15);q=q-o*rng.uniform(.03,.15)-d*s*.52;q[1]=max(q[1],-.03);L.card(leaf,int(rng.integers(4)),q,d,n,s,wind=.25,hue=.5+.14*math.sin(q[0]*2.3+1)+rng.normal(0,.1),flip=rng.random()<.5)
    if box:
        # стрижка: веточки не выходят за плоскости
        for q in L.q:
            for c,h in((0,box[0]*.5+.02),(2,box[1]*.5+.03)):q[:,c]=np.clip(q[:,c],-h-.05*rng.random(),h+.05*rng.random())
            q[:,1]=np.minimum(q[:,1],H+.035*rng.random())
        L.cen=[q.mean(0) for q in L.q]
    return finish(name,b,L,rng,H,npow=npow,kd=.5,leaf=leaf,mids=125)
sinp=lambda a,b,p:(lambda f:max(0.,math.sin(math.pi*min(1.,a+b*f)))**p)
def make(name):
    bx=boxes();s=[k for k,_ in KINDS].index(name);H=dict(KINDS)[name];rng=np.random.default_rng(4100+s*37)
    if name=='linden_a':return broad(name,rng,bx,'linden',H,10.0,.16,sinp(.20,.74,.62),96,1.18,.25,split=(.28,5),lead=.56)
    if name=='linden_b':return broad(name,rng,bx,'linden',H,7.8,.12,sinp(.16,.78,.70),80,1.06,.21,split=(.22,3),lead=.70,trop=(0,.22,0))
    if name=='maple_a':return broad(name,rng,bx,'maple',H,9.4,.19,sinp(.22,.70,.55),80,1.24,.22,split=(.27,5),lead=.54,cards=2350,face=(.6,.7,.40),size=1.06)
    if name=='maple_b':return broad(name,rng,bx,'maple',H,6.4,.17,sinp(.18,.76,.60),60,1.05,.14,lead=.62,cards=2000,trop=(0,.24,0),face=(.6,.7,.40),size=1.02)
    if name=='oak_a':return broad(name,rng,bx,'oak',H,12.2,.20,sinp(.26,.62,.50),88,1.32,.36,split=(.23,6),lead=.44,cards=2700,budget=1650,trop=(0,.03,0),size=1.24)
    if name=='oak_b':return broad(name,rng,bx,'oak',H,10.0,.21,sinp(.20,.72,.55),80,1.18,.28,split=(.28,4),lead=.58,cards=2620,trop=(0,.08,0),size=1.20)
    if name=='birch_young':return birch(name,rng,bx,H,2.9,1,760,480,.52)
    if name=='maple_young':return broad(name,rng,bx,'maple',H,2.7,.16,sinp(.20,.74,.60),26,.46,.045,lead=.84,cards=420,budget=460,D=.15,trop=(0,.30,0),face=(.6,.7,.40),size=.92,thin=.011,per=26.)
    if name=='spruce_young':return spruce(name,rng,bx,H,1.15,.02,.05,.75,gap=.70,big=.72,cards=760,shape=.86,hang=.2,trunk=.009,upturn=.5)
    if name=='spruce_e':return spruce(name,rng,bx,H,3.5,.10,.30,.52,gap=1.18,hang=.8,shape=.70,density=.95,big=1.2)
    if name=='birch_a':return birch(name,rng,bx,H,6.4,1)
    if name=='birch_b':return birch(name,rng,bx,H,7.6,2)
    if name=='spruce_a':return spruce(name,rng,bx,H,3.35,.07,.22,.62)
    if name=='spruce_b':return spruce(name,rng,bx,H,2.55,.15,.34,.50,gap=.95,hang=.75,shape=.72)
    if name=='spruce_c':return spruce(name,rng,bx,H,3.9,.03,.10,.70,gap=1.04,shape=.90,hang=.35)
    if name=='spruce_d':return spruce(name,rng,bx,H,3.0,.24,.46,.40,gap=1.10,hang=.9,shape=.62,density=.86)
    if name=='fir':return spruce(name,rng,bx,H,3.1,.10,.02,.42,leaf='fir',gap=1.0,hang=.12,shape=.66,upturn=.10,kind=.1)
    if name=='larch':return spruce(name,rng,bx,H,3.3,.14,.16,.55,leaf='larch',gap=.90,big=1.5,cards=2500,hang=.9,shape=.78,upturn=.45,density=.9,npow=.6)
    if name=='pine_a':return pine(name,rng,bx,H,6.6)
    if name=='hazel':return bush(name,rng,bx,'hazel',H,2.2,8,248,100,.40,1.0)
    if name=='elder':return bush(name,rng,bx,'elder',H,2.2,6,250,96,.42,1.08,.85)
    if name=='rose':return bush(name,rng,bx,'rose',H,2.5,9,262,74,.36,1.38,.95,up=.05)
    if name=='hedge_wild':return bush(name,rng,bx,'hornbeam',H,3.0,9,262,74,.46,1.34,1.)
    if name=='hedge_cut':return bush(name,rng,bx,'hornbeam',H,2.4,7,265,66,.3,.98,box=(2.4,.72),up=.2)
def mips(f,cells=None,S=512):
    """множитель альфы по мип-уровням, при котором доля закрытых пикселей такая же, как на нулевом"""
    a=cv2.imread(str(root/'game/data'/f),-1)[...,3].astype('f4')/255;ref=(a>.5).mean();out=[1.]
    for l in range(5):
        a=cv2.resize(a,(a.shape[1]//2,a.shape[0]//2),interpolation=cv2.INTER_AREA);lo,hi=.5,3.
        for _ in range(18):
            m=(lo+hi)/2
            if (a*m>.5).mean()<ref:lo=m
            else:hi=m
        out.append(round((lo+hi)/2,3))
    return out
def pack():
    """gzip: int32 число видов, на вид 8 счётчиков, ближний и средний уровень; float32 12 множителей мипов; на вид span2 crown4 лиственность и массивы"""
    head=[len(KINDS)];body=[];far=mips('leaf_far.png') if (root/'game/data/leaf_far.png').exists() else [1.]*6;m=mips('leaf_cards.png');print('мипы',m,far)
    for n,_ in KINDS:
        d=np.load(root/f'work/flora/{n}.npz');f=lambda k:d[k].astype('<f4').tobytes();x=lambda k:d[k].astype('<i4').tobytes();lf=np.float32([0. if n.startswith(('spruce','pine','fir')) else 1.]).tobytes();body+=[f('span'),f('crown'),lf]
        for q in('','m_'):
            head+=[len(d[q+'v']),len(d[q+'i']),len(d[q+'bv']),len(d[q+'bi'])];body+=[f(q+'v'),f(q+'n'),f(q+'uv'),f(q+'c'),f(q+'cen'),x(q+'i'),f(q+'bv'),f(q+'bn'),f(q+'bt'),f(q+'bc'),x(q+'bi')]
    raw=np.array(head,'<i4').tobytes()+np.float32(m+far).tobytes()+b''.join(body);z=gzip.compress(raw,6);(root/'game/data/flora.bin').write_bytes(struct.pack('<i',len(raw))+z);print('flora.bin',len(raw)//1024,'->',len(z)//1024,'КБ')
if __name__=='__main__':
    from flora_raster import tex
    tex();want=[] if sys.argv[1:]==['pack'] else sys.argv[1:] or [n for n,_ in KINDS]
    with ProcessPoolExecutor(4) as ex:
        for r in ex.map(make,want):pass
    if all((root/f'work/flora/{n}.npz').exists() for n,_ in KINDS):pack()
