"""Одежда: лекало по неявной поверхности, посадка симуляцией ткани, кант, расстояния до швов."""
from core import *
import body as bd
class Fit:
    """Посаженный лист: V0 - лекало, V - итог, F - четырёхугольники, f - вершинные поля, edge - номер края (-1 внутри)"""
    def __init__(s,b,V0,V,F,edge,pose,**f):s.b,s.V0,s.V,s.F,s.edge,s.pose,s.f=b,V0,V,F,edge,pose,f
    @property
    def T(s):
        if not hasattr(s,'_t'):s._t=quads2tris(s.V,s.F) if s.F.shape[1]==4 else s.F
        return s._t
def relax(g,d,V,Q,planes,it=24,step=.55):
    """Выравнивание сетки на нулевом уровне d; край листа лежит на плоскостях planes=[(точка,нормаль)]."""
    n=len(V);A=averager(n,Q);b=border(Q);on=np.zeros(n,bool);on[b.ravel()]=True;B=sp.csr_matrix((np.ones(2*len(b)),(np.r_[b[:,0],b[:,1]],np.r_[b[:,1],b[:,0]])),shape=(n,n));B=sp.diags(1/np.maximum(np.asarray(B.sum(1)).ravel(),1))@B
    grad=[np.gradient(d,g.dx,axis=i) for i in range(3)];which=np.full(n,-1)
    if planes:f=np.stack([np.abs((V-p)@m)+(0 if len(a)<1 else np.where(a[0](V),0,9.)) for p,m,*a in planes],1);which=np.where(on,f.argmin(1),-1)
    for i in range(it):
        t=np.where(on[:,None],B@V,A@V);V=V+step*(t-V)
        for _ in range(2):
            v=g.sample(d,V);G=np.stack([g.sample(c,V) for c in grad],1);V=V-G*(v/np.maximum((G*G).sum(1),.05))[:,None]
            for k,(p,m,*_a) in enumerate(planes):s=which==k;V[s]-=((V[s]-p)@m)[:,None]*m
    return V,which
def shell(g,d,planes):
    """Лист d=0, обрезанный плоскостями (точка, нормаль наружу, область действия)"""
    planes=[(np.asarray(p,float),nrm(np.asarray(m,float)),a) for p,m,a in planes];V0,Q0=nets(d,g.lo,g.dx);c=V0[Q0].mean(1);cut=np.zeros(len(Q0),bool)
    for p,m,area in planes:cut|=((c-p)@m>0)&area(c)
    V,F,_=compact(V0,Q0[~cut]);lab=components(len(V),F);big=np.bincount(lab).argmax();V,F,_=compact(V,F[lab[F[:,0]]==big])
    for _ in range(4):
        deg=np.bincount(edges_of(F)[:,0],minlength=len(V));bad=(deg==1)[F].any(1)
        if not bad.any():break
        V,F,_=compact(V,F[~bad])
    V,e=relax(g,d,V,F,planes);return V,e,F
def loops(F):
    """Замкнутые краевые петли по направлению обхода"""
    b=border(F);nx=dict(zip(b[:,0],b[:,1]));out=[]
    while nx:
        a=next(iter(nx));l=[a];c=nx.pop(a)
        while c!=a and c in nx:l.append(c);c=nx.pop(c)
        out.append(np.array(l))
    return out
def solid(items,lo,hi,dx=.008,reach=.06):
    """Поле расстояния до готовых сеток (V,T,зазор) со знаком по нормали"""
    g=Grid(lo,hi,dx);q=np.stack([p.ravel() for p in g.P],1);d=np.full(len(q),reach)
    for V,T,gap in items:N=vnormals(V,T);r,i=cKDTree(V).query(q,distance_upper_bound=reach);m=np.isfinite(r);s=((q[m]-V[i[m]])*N[i[m]]).sum(1);e=np.where(s<0,-r[m],r[m])-gap;d[m]=np.minimum(d[m],e)
    return g,d.reshape(g.P[0].shape).astype('f')
def under(b,fits=(),gap=.0035):
    """Тело вместе с нижней одеждой - препятствие для верхней"""
    k=b.k;lo,hi=(-.32*k,.40*k,-.26*k),(.32*k,1.64*k,.28*k);g=Grid(lo,hi,.008*k);d=smin(b.torso(g.P),b.neck(g.P),.03)
    if fits:_,e=solid([(f.V,f.T,gap) for f in fits],lo,hi,.008*k);d=np.minimum(d,e)
    return g,d
def dense(V,loop,n=8):P=V[loop];Q=np.roll(P,-1,0);return np.concatenate([P+(Q-P)*t for t in np.linspace(0,1,n,endpoint=False)])
def edgedist(V,F,edge,ids):
    """Расстояние до края по плотным точкам вдоль рёбер"""
    b=border(F);m=np.isin(edge[b[:,0]],ids)&np.isin(edge[b[:,1]],ids);b=b[m]
    if not len(b):return np.full(len(V),9.,'f')
    P=np.concatenate([V[b[:,0]]*(1-t)+V[b[:,1]]*t for t in np.linspace(0,1,8,endpoint=False)]);return cKDTree(P).query(V)[0].astype('f')
def slope(V,T,phi):
    """|градиент| поля по поверхности"""
    a,b,c=V[T[:,0]],V[T[:,1]],V[T[:,2]];n=np.cross(b-a,c-a);A2=np.maximum((n*n).sum(1),1e-18);g=(phi[T[:,0]][:,None]*np.cross(n,c-b)+phi[T[:,1]][:,None]*np.cross(n,a-c)+phi[T[:,2]][:,None]*np.cross(n,b-a))/A2[:,None];w=np.sqrt(A2);o=np.zeros((len(V),3));s=np.zeros(len(V))
    for i in range(3):
        s+=np.bincount(T[:,i],w,len(V))
        for k in range(3):o[:,k]+=np.bincount(T[:,i],g[:,k]*w,len(V))
    return np.linalg.norm(o/np.maximum(s,1e-12)[:,None],axis=1)
def line(fit,phi,where=None):
    """Расстояние до линии phi=0 вдоль поверхности (метры, со знаком), вне области where - далеко"""
    d=phi/np.maximum(slope(fit.V,fit.T,phi),.15);return (d if where is None else np.where(where,d,9.)).astype('f')
def rim(fit,thick=.0026,depth=.009,skip=()):
    """Кант: край листа подвёрнут внутрь, видна толщина ткани"""
    V,F,V0,e=fit.V,fit.F,fit.V0,fit.edge;N=vnormals(V,fit.T);b=border(F);b=b[~np.isin(e[b[:,0]],skip)];vb=np.unique(b);n=len(V);M=averager(n,F)
    def ring(X,Nx):
        t=np.zeros((n,3));np.add.at(t,b[:,0],nrm(X[b[:,1]]-X[b[:,0]]));np.add.at(t,b[:,1],nrm(X[b[:,1]]-X[b[:,0]]));t=nrm(t[vb]);m=nrm(np.cross(Nx[vb],t));return m                    # внутрь листа
    m=ring(V,N);r1=V[vb]-N[vb]*thick+m*thick*.25;r2=V[vb]-N[vb]*thick*1.15+m*depth;m0=ring(V0,vnormals(V0,fit.T));a1=V0[vb]-m0*thick;a2=V0[vb]-m0*(thick+depth);ix=np.full(n,-1);ix[vb]=np.arange(len(vb))
    i1=n+ix;i2=n+len(vb)+ix;A,B=b[:,0],b[:,1];Q=np.concatenate([np.stack([B,A,i1[A],i1[B]],1),np.stack([i1[B],i1[A],i2[A],i2[B]],1)])
    g=Fit(fit.b,np.concatenate([V0,a1,a2]),np.concatenate([V,r1,r2]),np.concatenate([F,Q]).astype('i4'),np.r_[e,np.full(2*len(vb),-2)],fit.pose,**{k:(np.concatenate([v,v[vb],v[vb]]) if isinstance(v,np.ndarray) and len(v)==n else v) for k,v in fit.f.items()});g.f['inside']=np.r_[np.zeros(n),np.full(len(vb),.6),np.ones(len(vb))].astype('f');return g
# ---------------------------------------------------------------- рука в координатах лекала
def armspace(b,V):
    """t - путь вдоль руки от плеча, ось нити, правая/левая"""
    s=np.where(V[:,0]>=0,1.,-1.);P=V*np.c_[s,np.ones(len(V)),np.ones(len(V))];S,E=b.J['shoulder'],b.J['elbow'];t1=(P-S)@b.upper;t2=(P-E)@b.fore;low=t1>b.lu;t=np.where(low,b.lu+np.maximum(t2,0),t1);d=np.where(low[:,None],b.fore,b.upper);return s,P,t,d,low
JACKET=dict(rows=[(.70,.206,-.142,.150),(.80,.206,-.143,.150),(.90,.205,-.145,.148),(1.0,.203,-.147,.144),(1.10,.201,-.148,.140),(1.20,.201,-.150,.138),(1.28,.200,-.148,.140),(1.35,.192,-.136,.140)],hem=.80,
    sleeve=[(0,.077),(.2,.073),(.5,.067),(.85,.061),(1,.060),(1.3,.056),(1.6,.051),(1.96,.044)],cuff=1.965,neck=(1.497,.30),dx=.0068)
def top(b,s=JACKET,tag='top',long=1.05,bend=1e-6,shear=2e-7,moves=1.,body_long=1.015,cuffs=.92,steps=3000,off=.012,final=None,over=(),front=4.,hemstiff=2.5,sewn=.182,hand=False,flare=None,vee=None,**kw):
    k=b.k;hem=s['hem']*k;g=Grid((-.66*k,hem-.045,-.30*k),(.66*k,1.57*k,.31*k),s['dx']);P=g.P;Q=(np.abs(P[0]),P[1],P[2]);J=b.J;e=s.get('ease',0.);gi=b.girth
    rows=[(y*k,(w+e)*k*gi,(f-e)*k*gi,(r+e)*k*gi) for y,w,f,r in s['rows']];T=loft(P,rows,s.get('power',2.45));T=np.where(P[1]>rows[-1][0],T+3*(P[1]-rows[-1][0]),T);T=smin(T,b.torso(P,off*k)+np.maximum(1.18*k-P[1],0)*.6,.05*k)
    S,E=J['shoulder'],J['elbow'];at=lambda t:S+b.upper*b.lu*t if t<=1 else E+b.fore*b.lf*(t-1);wd=(.55+.45*gi)*s.get('wide',1.);A=chain(Q,[(at(t)+np.array([0,-.010*k,0])*(1-min(t,1)),r*k*wd) for t,r in s['sleeve']]+[(at(s['cuff']+.14),s['sleeve'][-1][1]*k*wd)],.02*k);d=smin(T,A,.036*k)
    yn,sl=s['neck'];cp=at(s['cuff']);M=np.array([-1,1,1]);planes=[((0,hem,0),(0,-1.,0),lambda c:(np.abs(c[:,0])<.28*k*max(1,gi))&(c[:,1]<hem+.1)),((0,yn*k,.015*k),(0,1.,-sl),lambda c:(np.abs(c[:,0])<.14*k)&(c[:,1]>1.3*k)),(cp,b.fore,lambda c:c[:,0]>.28*k),(cp*M,b.fore*M,lambda c:c[:,0]<-.28*k)]
    if vee is not None:
        y0,sp=vee;vz=lambda c,s:(c[:,0]*s>=0)&(c[:,2]<.01*k)&(c[:,1]>y0*k-.02)
        planes+=[((0,y0*k,-.12*k),(-1.,sp,0),lambda c:vz(c,1)),((0,y0*k,-.12*k),(1.,sp,0),lambda c:vz(c,-1))]
    V,edge,F=shell(g,d,planes);sd,p,t,ax,low=armspace(b,V);dT,dA=g.sample(T,V),g.sample(A,V);mem=ss(-.012*k,.020*k,dT-dA);w=ss(-.02*k,.09*k,t)*mem;ax=nrm(ax*w[:,None]+np.array([0,-1.,0])*(1-w[:,None]));ax[:,0]*=sd;tt=np.where(t<b.lu,t/b.lu,1+(t-b.lu)/b.lf)
    arm=smin(p[:,0]-(sewn*k*gi+(1.455*k-p[:,1])*.085),(dT-dA)+.004,.010)                       # >0 рукав
    sa=lerp(body_long,long,w);cf=w*ss(s['cuff']-.24,s['cuff']-.16,tt);sc=lerp(1.,cuffs,cf);sa=lerp(sa,1.,cf);st=1+3*cf+hemstiff*np.exp(-((V[:,1]-hem)/(.022*k))**4)+front*np.exp(-(V[:,0]/.022)**4)*(V[:,2]<0)+2*ss(1.40*k,1.47*k,V[:,1])
    if flare is not None:sc=sc*(1+flare*ss(1.0*k,hem,V[:,1])*(1-w))
    n0=np.nonzero(edge==1)[0];cu=np.nonzero((edge==2)|(edge==3))[0];bone=np.r_[np.zeros(len(n0),int),np.where(V[cu,0]>0,bd.BONES.index('faR'),bd.BONES.index('faL'))];pins=(np.r_[n0,cu],bone,np.r_[np.full(len(n0),3e-6),np.full(len(cu),6e-5)]);m=moves
    p0=b.pose();p1=b.pose(elbowR=62*m,elbowL=54*m,raiseR=26*m,raiseL=20*m,spreadR=-9*m,spreadL=-7*m);p2=b.pose(elbowR=10,elbowL=14,raiseR=-14*m,raiseL=-12*m,spreadR=-10*m,spreadL=-10*m);p3=b.pose(**(final or dict(spread=-12,elbow=5,raiseR=1,raiseL=-2)))
    fld=under(b,over);X=bd.simulate(V,F,b,[p0,p1,p2,p3,p3],[0,.65,1.4,2.15,9],steps,ax,sa,sc,bend=bend,shear=shear,pins=pins,stiff=st,tag=tag,torso=False,field=fld,skipbones=() if hand else ('haR','haL'),**kw)
    out=nrm(np.array([1,.45,0.])-b.upper*(np.array([1,.45,0.])@b.upper));org=np.where(low[:,None],J['elbow'],J['shoulder']);r=p-org;axv=np.where(low[:,None],b.fore,b.upper);r=r-axv*(r*axv).sum(1,keepdims=True)
    return Fit(b,V,X,F,edge,p3,arm=arm.astype('f'),w=w.astype('f'),t=t.astype('f'),outer=(r@out).astype('f'),sd=sd.astype('f'))
JEANS=dict(waist=1.035,hem=.045,leg=[(.86,.0960),(.80,.0935),(.66,.0850),(.52,.0735),(.36,.0690),(.18,.0665),(.0,.0665)],dx=.0068,ease=.008)
def pants(b,s=JEANS,tag='pants',long=1.05,bend=5e-7,shear=2e-7,steps=3000,final=None,moves=1.2,friction=.5,over=(),extra_leg=None,**kw):
    k=b.k;J=b.J;hem=s['hem']*k;g=Grid((-.25*k*max(1,b.girth),hem-.04,-.24*k),(.25*k*max(1,b.girth),(s['waist']+.05)*k,.25*k),s['dx']);P=g.P;Q=(np.abs(P[0]),P[1],P[2]);hp,kn,an=J['hip'],J['knee'],J['ankle'];gi=b.girth
    def ctr(y):
        y=np.asarray(y,float)*k;return np.stack([np.interp(y,[an[1],kn[1],hp[1]],[an[0]+.002*k,kn[0]+.001*k,hp[0]+.004*k]),y,np.interp(y,[an[1],.33*k,kn[1],.70*k,hp[1]],[.018*k,.016*k,-.004*k,-.006*k,.010*k])],-1)
    lw=k*s.get('wide',1.)*(.45+.55*gi);L=chain(Q,[(ctr(y),r*lw) for y,r in s['leg']]+[(ctr(-.06),s['leg'][-1][1]*lw)],.01*k);e=s['ease']*k
    rows=[(y,w+e,f-e,r+e*.8+(.012*k*np.exp(-((y/k-.90)/.07)**2))) for y,w,f,r in b.rows];T=loft(P,rows,2.35);T=smin(T,ell(Q,(.078*k,.905*k,.078*k),(.085*k*gi+e,.095*k+e,.062*k+e)),.09*k);T=np.maximum(T,(.800*k+.85*np.maximum(np.abs(P[2]-.012*k)-.035*k,0)-P[1])*.75);d=smin(L,T,.034*k);d=np.maximum(d,np.where(P[1]<.795*k,.0022-Q[0],-1.))
    M=np.array([-1,1,1]);h=np.array([an[0],hem,.018*k]);tilt=(0,-1.,s.get('tilt',.10));low=hem+.22*k;planes=[((0,s['waist']*k,0),(0,1.,-.06),lambda c:c[:,1]>.9*k),(h,tilt,lambda c:(c[:,1]<low)&(c[:,0]>0)),(h*M,tilt,lambda c:(c[:,1]<low)&(c[:,0]<0))]
    V,edge,F=shell(g,d,planes);y=V[:,1];ax=np.tile([0,-1.,0],(len(V),1));w=ss(.86*k,.76*k,y);sa=lerp(1.01,long,w);sc=np.full(len(V),1.)
    lowf=w*ss(hem+.028*k,hem+.018*k,y);cf=s.get('cuffs',1.)
    if cf<1:sc=lerp(1.,cf,w*ss(hem+.07*k,hem+.045*k,y))
    st=1+3*lowf+4*ss((s['waist']-.05)*k,(s['waist']-.04)*k,y)+1.2*np.exp(-((V[:,2]-.01*k)/.012)**2)*(np.abs(V[:,0])>.10*k);n0=np.nonzero(edge==0)[0];pins=(n0,np.zeros(len(n0),int),np.full(len(n0),1e-6));m=moves
    if cf<1:
        cu=np.nonzero(edge>0)[0];pins=(np.r_[n0,cu],np.r_[np.zeros(len(n0),int),np.where(V[cu,0]>0,bd.BONES.index('shR'),bd.BONES.index('shL'))],np.r_[np.full(len(n0),1e-6),np.full(len(cu),4e-5)])
    p0=b.pose();p1=b.pose(thighR=58*m,kneeR=74*m,thighL=42*m,kneeL=60*m,footR=6,footL=6);p2=b.pose(thighR=-10*m,kneeR=18*m,footR=-12*m,thighL=16*m,kneeL=6*m);p3=b.pose(**(final or {}))
    X=bd.simulate(V,F,b,[p0,p1,p2,p3,p3],[0,.65,1.4,2.1,9],steps,ax,sa,sc,bend=bend,shear=shear,pins=pins,stiff=st,tag=tag,friction=friction,**kw);return Fit(b,V,X,F,edge,p3)
def posed(b,P,pose):
    d=smin(b.torso(P),b.neck(P),.03)
    for n in bd.BONES[1:]:R,p=pose[n];j=b.joint(n);d=np.minimum(d,chain(P,[(p+R@(q-j),r) for q,r in b.prims[n]],.008))
    return d
def look(b,items,name,pose=None,aim=(0,1.12,0),fov=26,size=(560,760),views=((0,1.25,-2.6),(1.9,1.25,-1.8),(2.6,1.25,0),(0,1.25,2.6))):
    g=Grid((-.66,-.02,-.30),(.66,1.75,.30),.011);d=b.naked(g.P)+.004 if pose is None else posed(b,g.P,pose)+.004;bv,bq=nets(d,g.lo,g.dx);v=View().add(bv,quads2tris(bv,bq),color=(.55,.42,.36));im=[]
    for r,c in items:v.add(r.V,r.T,color=c,rough=.7)
    for e in views:im.append(v.shoot(e,aim,fov,size,sun=(.5,.75,-.45) if e[2]<1 else (.5,.75,.45)))
    sheet(im,TMP/(name+'.jpg'))
