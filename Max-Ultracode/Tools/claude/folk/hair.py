"""Волосы и борода: направляющие пряди по коже головы, карты с прозрачностью, лист прядей."""
from core import *
import skull
LINE=[(0,62),(20,61),(33,57),(42,49),(52,35),(60,21),(72,11),(85,4),(95,-6),(100,-24),(104,-27),(107,-8),(112,11),(120,16),(130,4),(138,-24),(150,-56),(165,-68),(180,-72)]
def line(p,recede=0.,low=0.):
    """Высота над линией роста волос (мм), >0 - волосы"""
    a=np.degrees(np.arctan2(np.abs(p[:,0]),-(p[:,2]-55)));L=np.array(LINE,float);y=np.interp(a,L[:,0],L[:,1]);y=y+recede*np.exp(-(a/34)**4)+recede*.45*np.exp(-((a-42)/14)**2)-low*ss(125,150,a);return p[:,1]-y,a
TEX=1024
def strands(seed=5):
    """Лист 8 столбцов: 0-1 плотная прядь, 2-3 волнистая, 4-5 редкая, 6 завиток, 7 короткая щетина. -> альфа, тон, глубина"""
    r=np.random.default_rng(seed);W=TEX//8;SS=3;H=TEX;t=np.linspace(0,1,H)[:,None];X=(np.arange(W*SS)+.5)/SS;A=np.zeros((H,TEX),'f');C=np.zeros((H,TEX),'f')
    for col in range(8):
        n=(150,140,104,92,34,22,62,150)[col];ng=(9,8,7,6,9,8,0,13)[col];cx=np.linspace(-1,1,max(ng,1))+r.normal(0,.07,max(ng,1));cl_=r.uniform(.60,1.,max(ng,1));ct=r.uniform(.70,1.22,max(ng,1));ce=r.normal(0,.055,max(ng,1));a=np.zeros((H,W*SS),'f');c=np.zeros((H,W*SS),'f');z=np.full((H,W*SS),-1.,'f')
        if col==6:
            for c_,(xc,R,nt,ph0,en) in enumerate(((.27,.150,4.6,.3,.96),(.53,.165,5.2,2.4,.88),(.78,.140,4.9,4.4,1.))):
                for k in range(64):
                    dl=r.normal(0,.62);q=np.clip(t/en,0,1);th=2*np.pi*nt*q**1.05+ph0+dl;Rr=W*R*(.55+.45*ss(0,.16,t))*(1-.45*ss(.72,1.,q))*r.uniform(.86,1.10);x=W*(xc+.035*np.sin(t*5+c_*2))+Rr*np.cos(th)+r.normal(0,1.1);z_=np.sin(th);sh=np.clip(r.normal(.66,.15),.25,1.);w=r.uniform(.9,1.5);p_=np.clip(1-(np.abs(X[None]-x)/(w*1.1))**2,0,1)*(t<=en*r.uniform(.90,1.));s0=r.uniform(0,.10);f=np.clip(p_*2.2,0,1)*ss(s0,s0+.05,t);d=.5+.5*z_+.02*r.uniform(-1,1)-.0*c_;hit=(f>.25)&(d>z);z=np.where(hit,d,z);cc=sh*(.60+.40*p_)*(.30+.70*ss(-.9,.7,z_));c=np.where(hit,cc,c);a=np.maximum(a,f*np.where(z_>-.55,1,.55))
                band=0;core=np.clip(1-(np.abs(X[None]-W*(xc+.035*np.sin(t*5+c_*2)))/(W*R*.80))**4,0,1)*ss(.62,.22,t)*ss(.02,.10,t);c=np.where(z<0,.26,c);a=np.maximum(a,core*.75)
            n=0
        for k in range(n):
            u=r.uniform(-1,1);u=np.sign(u)*np.abs(u)**.85;x0=W*.5+u*W*(.36 if col<6 else .40);end=W*.5+u*W*(.30 if col<4 else .42)*r.uniform(.4,1.1)+r.normal(0,4);w=r.uniform(.75,1.35)*(1.1 if col<2 else 1.);sh=np.clip(r.normal(.62,.17),.2,1);d=r.uniform(0,1);L=r.uniform(.72,1.) if col not in(7,) else r.uniform(.35,1.);s0=r.uniform(0,.16) if col!=7 else r.uniform(0,.30)
            x=x0+(end-x0)*t**1.3+r.normal(0,2.2)*np.sin(t*np.pi*r.uniform(.8,2.2)+r.uniform(0,6))
            if ng:
                g=k%ng;L=cl_[g]*(1. if col!=7 else .85)*r.uniform(.86,1.);sh=np.clip(sh*ct[g],.16,1.05);u=r.normal(0,.40/ng);q=np.clip(t/L,0,1);x=W*(.5+cx[g]*.355*(1-.16*t)+ce[g]*t**1.4+u*(1-.93*q**1.25))+r.normal(0,.7)*np.sin(t*np.pi*r.uniform(.8,2.2)+r.uniform(0,6))
            if col in(2,3):ph=r.normal(0,.5);x=x+9.*np.sin(t*np.pi*2*2.1+ph)*ss(0,.25,t)+3*np.sin(t*np.pi*2*4.6+ph*2)
            if col==6:ph=r.uniform(0,6.3);x=W*.5+(x0-W*.5)*(.55+.5*t)+r.uniform(9,17)*np.sin(t*np.pi*2*r.uniform(3.,4.6)+ph)
            tip=ss(L,L-.35,t);ww=w*(.35+.65*tip);p=np.clip(1-(np.abs(X[None]-x)/(ww*1.05))**2,0,1)*(t<=L);f=np.clip(p*2.2,0,1)*ss(s0,s0+.04,t);hit=(f>.25)&(d>z);z=np.where(hit,d,z);cc=sh*(.66+.34*p)*(.66+.34*d);c=np.where(hit,cc,c);a=np.maximum(a,f)
        if col<2:core=np.clip(1-(np.abs(X[None]-W*.5)/(W*.34))**6,0,1)*ss(.50,.24,t)*ss(.03,.14,t);c=np.where(z<0,.34,c);a=np.maximum(a,core*.9)
        if col in(2,3):core=np.clip(1-(np.abs(X[None]-W*.5-9.*np.sin(t*np.pi*2*2.1)*ss(0,.25,t))/(W*.26))**6,0,1)*ss(.46,.22,t)*ss(.03,.14,t);c=np.where(z<0,.33,c);a=np.maximum(a,core*.8)
        a[:,:2*SS]=0;a[:,-2*SS:]=0;s=slice(col*W,(col+1)*W);A[:,s]=a.reshape(H,W,SS).mean(2);C[:,s]=(c*np.maximum(a,.02)).reshape(H,W,SS).mean(2)/np.maximum(np.maximum(a,.02).reshape(H,W,SS).mean(2),1e-4)
    C=np.where(A<.02,.5,C);return np.clip(A,0,1),np.clip(C,0,1)
def poisson(V,T,w,n,seed=0):
    """Точки на поверхности с плотностью w и разрежением. -> грань, барицентрические"""
    r=np.random.default_rng(seed);a=areas(V,T)*w[T].mean(1);m=n*9;f=r.choice(len(T),m,p=a/a.sum());b=r.dirichlet((1,1,1),m);P=(V[T[f]]*b[...,None]).sum(1);R=np.sqrt(a.sum()/n)*.80;keep=[];tree=cKDTree(P);dead=np.zeros(m,bool);ww=np.maximum(w[T[f]].mean(1),.05)
    for i in range(m):
        if dead[i]:continue
        keep.append(i);dead[tree.query_ball_point(P[i],R/np.sqrt(ww[i]/1.))]=True
        if len(keep)>=n:break
    k=np.array(keep);return f[k],b[k]
class Scalp:
    def __init__(s,A,V,NS):s.A,s.V,s.T=A,V,A.T;s.N=NS;s.p=A.V;s.tree=cKDTree(V)
    def dist(s,x):
        d,i=s.tree.query(x);n=s.N[i];return ((x-s.V[i])*n).sum(1),n
def grow(sc,f,b,L,d0,steps,lift=0.,gravity=0.,wave=(0.,40.),clear=2.,seed=0,pull=None,stiff=.0,spread=0.,flat=0.):
    """Интегрирование прядей. L - длины, d0 - начальные направления (по касательной), lift - подъём корня, clear - высота слоя над кожей"""
    r=np.random.default_rng(seed);T=sc.T[f];g=lambda X:(X[T]*b[...,None]).sum(1);P=g(sc.V);n=nrm(g(sc.N));n_=len(P);L=np.broadcast_to(L,(n_,)).astype(float);clear=np.broadcast_to(clear,(n_,)).astype(float);lift=np.broadcast_to(lift,(n_,)).astype(float);d=nrm(d0-n*(d0*n).sum(1,keepdims=True)*1.);d=nrm(d*np.cos(lift)[:,None]+n*np.sin(lift)[:,None]);d=nrm(d+r.normal(0,1,(n_,3))*spread);out=[P-n*1.2];x=P-n*1.2;h=L/steps;amp,wl=wave;ph=r.uniform(0,6.3,n_);side=nrm(np.cross(d,n));off=np.zeros((n_,3));s_=np.zeros(n_)
    for k in range(steps):
        t=(k+1)/steps;d=nrm(d+np.array([0,-1.,0])*(gravity*t)*h[:,None]/18.)
        if pull is not None:q=pull(x);d=nrm(d*(1-.45)+q*.45)
        x=x+d*h[:,None];s_+=h
        for _ in range(2):
            q,m=sc.dist(x);c=clear*min(1.,.35+t*1.4);low=q<c;x=np.where(low[:,None],x+m*(c-q)[:,None],x);d=np.where(low[:,None],nrm(d-m*np.minimum((d*m).sum(1),0)[:,None]),d)
        if flat:q,m=sc.dist(x);hi=q>clear*2.2;x=np.where(hi[:,None],x-m*((q-clear*2.2)*flat)[:,None],x)
        o=(side*np.sin(s_*6.283/wl+ph)[:,None]+nrm(np.cross(side,d))*np.cos(s_*6.283/wl+ph)[:,None]*.6)*(amp*min(1,t*2.2));out.append(x+o)
    return np.stack(out,1),n
def cards(G,n,width,cols,seed=0,tint=0.,taper=(.75,1.,.62),roll=.35,rad=None,low=0.,curve_=.42,puff=0.):
    """Ленты вдоль прядей. -> V,N,T(касательная),uv,tone,F"""
    r=np.random.default_rng(seed);m,k=G.shape[:2];w=np.broadcast_to(width,(m,)).astype(float)*r.uniform(.8,1.2,m);tg=nrm(np.gradient(G,axis=1));up=n[:,None] if rad is None else nrm(G-rad);sd=nrm(np.cross(tg,np.broadcast_to(up,G.shape)));nn=nrm(np.cross(sd,tg));a=r.normal(0,roll,m)[:,None,None];sd2=sd*np.cos(a)+nn*np.sin(a);t=np.linspace(0,1,k);pr=np.interp(t,[0,.45,1],taper);hw=(w[:,None]*pr[None]*.5)[...,None];A=G-sd2*hw;B=G+sd2*hw
    V=np.stack([A,B],2).reshape(-1,3);nm=nrm(np.broadcast_to(up,G.shape)*(.8+puff)+nn*.45*(1-.7*puff));NA=nrm(nm-sd2*curve_);NB=nrm(nm+sd2*curve_);N=np.stack([NA,NB],2).reshape(-1,3);Tg=np.repeat(tg[:,:,None],2,2).reshape(-1,3);c=np.asarray(cols)[r.integers(0,len(cols),m)];fl=r.random(m)<.5;u0=(c+.02)/8;u1=(c+.98)/8;ua=np.where(fl,u1,u0);ub=np.where(fl,u0,u1);uv=np.stack([np.stack([np.repeat(ua[:,None],k,1),np.repeat(t[None],m,0)],-1),np.stack([np.repeat(ub[:,None],k,1),np.repeat(t[None],m,0)],-1)],2).reshape(-1,2)
    tone=np.repeat(np.clip(1+r.normal(0,.13,m)+tint,.4,1.8),2*k);base=(np.arange(m)*2*k)[:,None,None];j=np.arange(k-1)[None,:,None];q=np.concatenate([base+j*2+np.array([0,2,3]).reshape(1,1,3),base+j*2+np.array([0,3,1]).reshape(1,1,3)],1).reshape(-1,3);root=np.tile(np.repeat(low+(1-low)*t,2),m);return dict(V=V,N=N,T=Tg,uv=uv,tone=tone,root=root,F=q.astype('i4'),card=np.repeat(np.arange(m),2*(k-1)))
def join(parts):
    o={};b=0;c=0;F=[];K=[]
    for p in parts:F.append(p['F']+b);b+=len(p['V']);K.append(p['card']+c);c+=p['card'].max()+1
    for k in('V','N','T','uv','tone','root'):o[k]=np.concatenate([p[k] for p in parts])
    o['F']=np.concatenate(F);o['card']=np.concatenate(K);return o
TOP=np.array([4.,104.,104.])
def away(p,c):return nrm(p-c)
def style(name,sc,seed=0,hat=None,dens=1.):
    """-> карты волос, маска окраски кожи под волосами по вершинам базы"""
    p=sc.p;A=sc.A;q=lambda f,b,X:(X[sc.T[f]]*b[...,None]).sum(1) if X.ndim>1 else (X[sc.T[f]]*b).sum(1);out=[];rec=dict(thin=26.,crop=7.,buzz=4.,cropgrey=22.,short=3.).get(name,0.);h,a=line(p,rec,dict(bob=14,mop=12,wavy=16).get(name,0));isear=np.zeros(len(p),bool)
    for pn in A.part.panels:
        if pn['id']>=2:isear[np.unique(A.T[A.part.label==pn['id']])]=True
    ns=noise((p[:,0],p[:,1],p[:,2]),.22,seed+4)+.8*noise((p[:,0],p[:,1],p[:,2]),.55,seed+6);hm=ss(-2.5,5.5,h+3.2*ns)*(~isear);mask=hm.copy()
    lid=None
    if hat is not None:lid=hat(p);mask_c=hm*(lid<4.)
    else:mask_c=hm
    side=np.clip(ss(45,70,a),0,1);back=ss(115,150,a);top=1-side
    def put(n,w,**k):
        n=int(n*dens);ww=np.maximum(mask_c*w,0);f,b=poisson(sc.V,sc.T,ww,n,seed+len(out)*7+1);return f,b,q(f,b,p),q(f,b,a),q(f,b,h)
    def dir_(P,c,extra=None):d=nrm(P-c);return d if extra is None else nrm(d+extra)
    def add(f,b,P,L,d,steps,width,cols,**k):
        cr={x:k.pop(x) for x in('tint','taper','roll','low','curve_','puff') if x in k}
        if name in('crop','cropgrey','short'):cr.update(low=.60 if name!='short' else .45,curve_=.12)
        elif name in('updo','pony','thin'):cr.setdefault('low',.40)
        # направление задано в осях базы; переносим на кожу человека
        G,n=grow(sc,f,b,L,d,steps,seed=seed+len(out)*13+3,**k);out.append(cards(G,n,width,cols,seed+len(out)*17,**cr));return G
    r=np.random.default_rng(seed+99)
    if name in('short','crop','cropgrey'):
        k=dict(short=1.,crop=.42,cropgrey=.30)[name]
        for lay,(n,cl) in enumerate(((330,2.3),(360,4.6),(300,6.9)) if name=='short' else ((620,2.3),(640,3.1),(520,4.0))):
            f,b,P,an,hh=put(n,1+.5*side);L=lerp(40,15,ss(48,82,an))*k*(1 if lay else .8)*(1+.3*ss(115,150,an));L=np.maximum(L*(.55+.45*ss(0,16,hh)),7);d=dir_(P,TOP);fr=ss(60,15,an);d=nrm(d*(1-fr[:,None])+fr[:,None]*(np.array([.30,.42,.30])[None]+r.normal(0,.28,(len(P),3))));d=nrm(d+side_down(an)*.8);L=np.maximum(L,11 if name=='short' else 14);
            for z_,cs in((an<=62,(7,7,5) if name!='short' else (0,1,2,7,4)),(an>62,(7,7,5))):
                if z_.any():add(f[z_],b[z_],P[z_],L[z_],d[z_],3 if name!='short' else 4,(lerp(13,11,ss(45,80,an)) if name=='short' else lerp(8.6,7.2,ss(45,80,an)))[z_],cs,lift=(lerp(.75,.22,ss(40,80,an))*(.6+.4*k))[z_],gravity=.25*k,clear=(cl*lerp(1.9,1.,ss(30,75,an)))[z_],spread=.16)
    elif name=='wavy':
        for lay,(n,cl) in enumerate(((190,2.),(200,7.),(190,12.),(60,14.))):
            f,b,P,an,hh=put(n,1.);d=np.stack([np.sign(P[:,0]-(-14))*(.35+.5*ss(20,70,an)),np.full(len(P),.25)-.95*ss(45,95,an),lerp(1.05,.42,ss(40,95,an))],1);d=nrm(d+r.normal(0,.20,(len(P),3)));L=lerp(104,82,ss(60,130,an))*(.74+.26*ss(0,22,hh))*(1 if lay<3 else 1.15);add(f,b,P,L,d,7,18 if lay<3 else 8,(2,3,2,0) if lay<3 else (4,5),lift=.70*ss(75,12,an)+.10,gravity=.85,wave=(4.2+1.2*lay,46.),clear=cl*(.55+.45*ss(0,18,hh)),spread=.10,flat=.25)
    elif name=='mop':
        for lay,(n,cl) in enumerate(((190,2.),(200,6.),(180,10.),(50,12.))):
            f,b,P,an,hh=put(n,1.);d=nrm(P-np.array([14,112,86]));d=nrm(d+np.array([-.25,.0,-.35])[None]*ss(80,10,an)[:,None]);L=lerp(66,56,ss(60,130,an))*(.75+.25*ss(0,20,hh));d=nrm(d+np.array([-.55,.10,.0])[None]*ss(55,10,an)[:,None]);add(f,b,P,L,d,6,17 if lay<3 else 9,(0,2,3,1) if lay<3 else (4,5),lift=.5*ss(110,20,an)+.12,gravity=.95,wave=(2.6,58.),clear=cl*(.6+.4*ss(0,18,hh)),spread=.20)
    elif name=='bob':
        for lay,(n,cl) in enumerate(((190,2.),(200,5.),(180,8.),(50,10.))):
            f,b,P,an,hh=put(n,1.);par=np.array([6.,116.,40.]);d=nrm((P-par)*np.array([1.3,.6,.7]));fr=ss(58,30,an)[:,None];d=nrm(d*(1-fr)+fr*np.stack([np.sign(P[:,0]-6)*1.0,np.full(len(P),.05),np.full(len(P),.25)],1));L=np.maximum(P[:,1]+92+18*back_(an),40)*1.12;add(f,b,P,L,d,8,18 if lay<3 else 8,(0,1,0,2) if lay<3 else (4,5),lift=.42*ss(110,20,an)+.08,gravity=2.4,wave=(1.6,90.),clear=cl*(.6+.4*ss(0,18,hh)),spread=.07)
    elif name in('perm','afro'):
        big=name=='perm'
        for lay,(n,cl) in enumerate(((330,2.5),(400,7. if big else 5.5),(420,13. if big else 9.5))):
            f,b,P,an,hh=put(n,1.);nn=q(f,b,sc.N);d=nrm(nn*(.75 if lay else .45)+r.normal(0,.62,(len(P),3))+np.array([0,-.35,0])*ss(40,95,an)[:,None]);L=(27. if big else 16.)*(.60+.40*ss(0,16,hh))*r.uniform(.8,1.2,len(P));add(f,b,P,L,d,4 if big else 3,(17. if big else 12.),(6,),lift=.95 if big else 1.1,gravity=.55 if big else .1,wave=(1.2,60.),clear=cl*(.40+.60*ss(0,16,hh)),spread=.25,roll=.9,taper=(.95,1.15,.95),puff=.9,curve_=.22,low=.30+.16*lay)
    elif name=='thin':
        for lay,(n,cl) in enumerate(((260,2.3),(260,3.8),(150,5.6))):
            f,b,P,an,hh=put(n,.35+1.3*ss(42,75,an_(a)));d=dir_(P,np.array([4.,108.,80.]));d=nrm(d+side_down(an)*.7+np.array([.0,.1,.55])[None]);L=lerp(46,34,ss(50,95,an))*(.7+.3*ss(0,16,hh));add(f,b,P,L,d,5,12,(2,4,5,3) if lay else (4,2,5),lift=.30,gravity=.7,wave=(1.8,40.),clear=cl,spread=.20)
    elif name in('updo','pony'):
        C=np.array([0,112.,116.]) if name=='updo' else np.array([0,58.,168.])
        for lay,(n,cl) in enumerate(((210,1.4),(230,3.4),(190,5.4))):
            f,b,P,an,hh=put(n,1.);X=q(f,b,sc.V);d=nrm(C-X);L=np.linalg.norm(C-X,axis=1)*1.12;add(f,b,P,np.clip(L,20,190),d,7,18,(0,1,0,2),lift=.10+.22*ss(60,10,an),gravity=0.,wave=(1.1,80.),clear=cl*(.5+.5*ss(0,14,hh)),spread=.05,pull=lambda x:nrm(C-x))
        f,b,P,an,hh=put(5,np.exp(-((a-72)/12)**2)*(h<10));add(f,b,P,r.uniform(34,62,len(P)),nrm(np.array([[0,-1,.12]])+np.sign(P[:,:1])*np.array([[.42,0,0]])),9,4.5,(5,5,4),lift=.55,gravity=1.2,wave=(5.,60.),clear=6.,spread=.22)
        f,b,P,an,hh=put(90,ss(9,1,h)*(h>-3));add(f,b,P,r.uniform(14,34,len(P)),nrm(C-q(f,b,sc.V)),3,7,(7,5,4),lift=.30,gravity=.0,clear=1.5,spread=.35)
        if name=='updo':                                                                             # узел: пряди, намотанные на шар
            n=110;u=r.uniform(-.85,1,n);t0=r.uniform(0,6.28,n);B=C+np.array([0,13.,10.]);G=[]
            for i in range(n):th=t0[i]+np.linspace(0,2.3,9);lat=np.arcsin(u[i])+.35*np.sin(np.linspace(0,3.1,9)+t0[i]);R=34*(1+.06*r.normal());v=np.stack([np.cos(lat)*np.cos(th),np.sin(lat)*.86,np.cos(lat)*np.sin(th)],1);G.append(B+(v@rot((1,0,0),.55).T)*R)
            G=np.array(G);out.append(cards(G,np.tile([0,1.,0],(n,1)),15,(0,1,2),seed+5,rad=B,roll=.15,taper=(.8,1,.8)))
        else:                                                                                        # хвост
            n=54;t=np.linspace(0,1,9);G=[]
            for i in range(n):o=r.normal(0,1,3)*np.array([9,7,6]);pt=np.stack([o[0]*(1+.5*np.sin(t*3))+3*np.sin(t*7+i),62-250*t**1.15*r.uniform(.78,1.02)+o[1],168+34*np.sin(np.clip(t*2.4,0,1.57))-46*t+o[2]],1);G.append(pt)
            G=np.array(G);out.append(cards(G,np.tile([0,0,1.],(n,1)),17,(0,1,2,3),seed+5,roll=.9,taper=(.6,1.,.7)))
    elif name=='braids':
        for lay,(n,cl) in enumerate(((260,1.6),(300,4.),(200,6.))):
            f,b,P,an,hh=put(n,1.);X=q(f,b,sc.V);C=np.c_[np.where(X[:,0]>0,72.,-72.),np.full(len(X),-46.),np.full(len(X),104.)];d=nrm(C-X);L=np.linalg.norm(C-X,axis=1)*1.10;tgt=C.copy();add(f,b,P,np.clip(L,20,200),d,10,16,(0,1,0,2),lift=.12+.2*ss(60,10,an),gravity=0.,wave=(.9,80.),clear=cl*(.5+.5*ss(0,14,hh)),spread=.05,pull=lambda x:nrm(np.c_[np.where(x[:,0]>0,72.,-72.),np.full(len(x),-46.),np.full(len(x),104.)]-x))
    H=join(out) if out else None
    if name=='buzz':H=None
    return H,mask
def side_down(an):return np.array([0,-1.,.25])[None]*ss(48,80,an)[:,None]
def back_(an):return ss(120,150,an)
def an_(a):return a
def beard(sc,dens=1.,length=11.,seed=0,cols=(7,4,1),reach=(-50,-128),grey=0.):
    """Короткая борода картами по нижней челюсти"""
    p=sc.p;x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];w=ss(reach[0],reach[0]-12,y+.35*np.maximum(26-z*0,0)*0)*ss(-134,-122,y)*ss(74,60,z);w=w*(1-np.exp(-(np.maximum(np.hypot(x/27,(y+76)/9)-1,0)/.25)**2)*(z<20))*(1-np.exp(-(np.maximum(np.hypot((x-30)/16,(y+50)/14)-1,0)/.3)**2)*(z<30));w=np.where(z<-4,w,w*ss(-34,-58,y+.0*z)+0);f,b=poisson(sc.V,sc.T,np.maximum(w,0),int(330*dens),seed);r=np.random.default_rng(seed);P=(p[sc.T[f]]*b[...,None]).sum(1);d=nrm(np.c_[np.sign(P[:,0])*.10*(P[:,2]<0),np.full(len(P),-1.),np.where(P[:,2]>5,.05,-.10)]+r.normal(0,.22,(len(P),3)));L=length*(.6+.6*np.exp(-((P[:,0])/26)**2)*(P[:,1]<-86))*r.uniform(.75,1.2,len(P));G,n=grow(sc,f,b,L,d,3,lift=.42,gravity=.3,clear=1.2,seed=seed,spread=.15);return cards(G,n,9.,cols,seed,roll=.6)
def reduce(H,keep,widen,seed=0,seg=2):
    """Меньше карт, шире, вдвое меньше звеньев"""
    c=H['card'];m=c.max()+1;r=np.random.default_rng(seed);k=r.random(m)<keep;V=H['V'].copy();o=[]
    # вершины идут парами вдоль карты
    return k
if __name__=='__main__':
    import persons as ps
    a,c=strands();from PIL import Image
    Image.fromarray((np.dstack([c*a,c*a,a])*255).astype('u1')).save(TMP/'t_strands.png');st=ps.Studio();rows=[];todo=[('mann','wavy',(74,50,34)),('frau','updo',(58,38,28)),('alter','thin',(190,186,178)),('brille','afro',(24,20,18)),('fahrer','short',(62,48,38)),('jung','pony',(178,138,88)),('oma','perm',(196,192,186)),('teen','mop',(96,66,42)),('kind','bob',(158,116,72)),('wache','crop',(70,50,36)),('polier','cropgrey',(150,146,140)),('dunkel','buzz',(20,17,15))];t=time.time();pick=sys.argv[1:]
    for n,s_,col in todo:
        if pick and n not in pick:continue
        C,B,V,N,NS=ps.tile(st,n);sc=Scalp(st.A,V,NS);H,mask=style(s_,sc,len(n));hc=srgb2lin(np.array(col,'f')/255);X,T,nn,uv,tg=ps.flatmesh(st.A,V,NS,n);cm=st.A.image(st.A.at(mask.astype('f')));alb=srgb2lin(C);alb=alb*(1-cm[...,None]*.92)+hc*.62*cm[...,None]*.92;v=View();v.add(X*.001,T,nn,(1,1,1),uv,tg,dict(albedo=alb,normal=B[...,:2],ao=B[...,2],rough=B[...,3]),spec=.03,sss=.6)
        for e,f,u,cc,k in ps.eyes(st,n):v.add(e*.001,f,None,(1,1,1),u,maps=dict(albedo=srgb2lin(C)),rough=.10,spec=.04)
        hs=[h for h in(H,beard(sc,.9,10,3) if n=='mann' else None) if h is not None]
        for i,h in enumerate(hs):v.add(h['V']*.001,h['F'],h['N'],(hc if i==0 else srgb2lin(np.array([120,104,88],'f')/255))*h['tone'][:,None]*(.68+.42*h['root'][:,None]),h['uv'],maps=dict(albedo=(.42+1.05*c)[...,None]*np.ones(3,'f'),alpha=a),rough=.55,spec=.045)
        rows+=[v.shoot((0,.03,-1.45),(0,-.01,.03),14.5,(480,560),ground=False,aa=2),v.shoot((.95,.06,-1.05),(0,-.01,.04),14.5,(480,560),ground=False,aa=2),v.shoot((1.1,.10,.95),(0,-.01,.05),14.5,(480,560),ground=False,aa=2,sun=(.7,.7,.2))];print(n,round(time.time()-t,1),'треугольников волос',sum(len(h['F']) for h in hs))
    sheet(rows,TMP/'t_hair.jpg',6)
