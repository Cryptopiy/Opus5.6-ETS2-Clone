"""Двенадцать человек: форма и кожа смешиваются из пяти разобранных портретов, волосы - karty прядей."""
from core import *
import skull,atlas,faces
from faces import *
def bump(p,c,r,d,mirror=True):
    """Местная правка формы: точка c (мм базы), радиус r, сдвиг d"""
    c=np.asarray(c,float);d=np.asarray(d,float);r=np.broadcast_to(r,3);o=0
    for s in((1,-1) if mirror and abs(c[0])>.5 else (1,)):M=np.array([s,1,1]);o=o+np.exp(-(((p-c*M)/r)**2).sum(1))[:,None]*(d*M)
    return o
def child(p,V):
    """Детские пропорции: крупный свод, короткая нижняя часть лица, маленький нос, круглые щёки"""
    y,z=p[:,1],p[:,2];W=V.copy();low=ss(6,-60,y)*ss(75,30,z);W[:,1]+=-V[:,1]*.17*low;W[:,1]+=ss(-100,-150,y)*8;W[:,0]*=1-.05*ss(-55,-100,y);W=W+bump(p,(0,-36,-44),(15,17,16),(0,2.5,8.5))+bump(p,(0,-10,-32),(10,16,12),(0,0,4.5))+bump(p,(36,17,-22),(22,10,14),(0,1.5,4.))+bump(p,(40,-46,-12),(20,18,20),(1.8,.6,-1.6))+bump(p,(0,-106,-36),(22,14,16),(0,3,5))+bump(p,(0,55,-20),(48,30,26),(0,0,-3.))
    return W*.915
def relief(p,V,T,eye=7.5,k=1.):
    """Глубина лица. Портрет снят спереди и глубины не знает, поэтому скулы и виски выходили плоскими, а глаза запавшими.
    Глазница целиком выдвигается, контур к вискам заворачивает по средней кривой живого лица: масштаб вдоль луча от оси головы"""
    V=V.copy();ax=np.abs(p[:,0]);u_=(ax-32)/15.6
    # яма глазницы заполняется до сферы выдвинутого глаза: что глубже неё - ложится на сферу, остальное стоит
    for sd in(1,-1):
        E0=skull.EYE*np.array([sd,1,1]);g0=np.linalg.norm(p-E0,axis=1);side=p[:,0]*sd>0;m0=side&(np.abs(g0-13.55)<.45)&(p[:,2]<-8)&(p[:,1]<7.8)&(p[:,1]>-4.2);c0=V[m0].mean(0)-(p[m0]-E0).mean(0);dx=(V[:,0]-c0[0])*sd;dy=V[:,1]-c0[1];zs=c0[2]-eye-np.sqrt(np.maximum(13.6**2-dx*dx-dy*dy,9.));w=side*(1-ss(.93,1.09,np.hypot(dx/15.4,dy/12.2)))*(p[:,2]<8);inner=side&(g0<12.95)&(p[:,2]<4);V[:,2]=np.where(inner,V[:,2]-eye,V[:,2]+w*np.minimum(zs-V[:,2],0))
    hold=(1-ss(1.,1.22,np.hypot(u_,p[:,1]/6.4)))*(p[:,2]<8);V[:,2]+=(3.6*np.exp(-((ax-34)/17)**2-((p[:,1]+14)/7.5)**2)+1.8*np.exp(-((ax-34)/17)**2-((p[:,1]-15)/6.)**2))*(np.hypot(u_,p[:,1]/6.6)>1.05)*(p[:,2]<8);C=60.
    th=np.radians(np.arange(0,101,2.5));ys=np.arange(-118,88,3.);g,gy=np.meshgrid(th,ys,indexing='ij');sc=scene(V.astype('f'),T);r=[]
    for s in(1,-1):
        d=np.stack([np.sin(g)*s,0*g,-np.cos(g)],-1).reshape(-1,3);o=np.c_[0*gy.ravel(),gy.ravel(),np.full(gy.size,C)]+d*180;q=sc.run(o.astype('f'),(-d).astype('f'),output=True);r.append(np.where(q['primID']>=0,180-q['tfar'],np.nan))
    r=np.where(np.isnan(r[0]),r[1],np.where(np.isnan(r[1]),r[0],.5*(r[0]+r[1]))).reshape(g.shape)
    front=curve([-118,-100,-85,-70,-55,-40,-20,0,25,55,88],[-30,-35,-33,-36,-39.5,-36,-31.5,-31,-32,-30,-18])(ys);xs=np.array([0,14,22,30,35,40,45,50,55,60,65,69,72,73.]);bend=np.array([0,.2,1.3,3.2,5.3,8.6,13.2,19.2,27,37,50,66,86,112.]);s=(1+.22*np.exp(-(ys/10)**2))*(1-.28*ss(14,40,ys))*(1-.10*ss(-50,-75,ys))*k;f=np.ones(g.shape)
    for j in range(len(ys)):
        z=front[j]+(bend-1.3)*s[j];a_=np.arctan2(xs,C-z);R=np.interp(th,a_,np.hypot(xs,C-z),right=np.nan);q=np.where(np.isnan(R)|np.isnan(r[:,j]),1.,np.minimum(R/np.maximum(r[:,j],1),1.));f[:,j]=q
    f=np.clip(f,.72,1.);f=1-(1-f)*ss(np.radians(15),np.radians(24),th)[:,None]*(1-ss(np.radians(78),np.radians(96),th))[:,None];f=gaussian_filter(f,(1.1,1.5),mode='nearest')
    a_=np.arctan2(np.abs(V[:,0]),C-V[:,2]);m=map_coordinates(f,np.stack([np.degrees(a_)/2.5,(V[:,1]+118)/3.]),order=1,mode='nearest');m=1-(1-m)*(1-hold);W=V.copy();W[:,0]=V[:,0]*(1-(1-m)*.55);W[:,2]=C+(V[:,2]-C)*m;return W
def slimneck(V):
    """Плечи портретной головы не видны под одеждой: ниже гортани шея идёт ровным столбом внутрь ворота"""
    V=V.copy();x,y,z=V.T;m=(np.abs(y+101)<5)&(z>25)&(z<120);w=np.abs(x[m]).max();zc=72.;d=64*np.sqrt(w/60);t=ss(-93,-132,y);k=1.015-.09*t;q=np.hypot(x/(w*k),(z-zc)/(d*k));f=1-(1-1/np.maximum(q,1))*t;V[:,0]=x*f;V[:,2]=zc+(z-zc)*f;return V
P={}
def person(name,**k):P[name]=k
# форма: веса портретов; кожа: тон, детали по зонам; волосы: см. hair.py
person('mann',shape=dict(mann=1),tone='mann',skin=(182,131,112),detail=[('mann',None)],side=.9,eye=(86,66,40),beard=(.30,.24,.18))
person('frau',shape=dict(frau=1),tone='frau',skin=(192,142,121),detail=[('frau',None)],side=0,eye=(84,54,28),lash=1)
person('alter',shape=dict(alter=1),tone='alter',skin=(186,136,117),detail=[('alter',None)],side=0,eye=(98,112,116))
person('brille',shape=dict(brille=1),tone='brille',skin=(164,112,86),detail=[('brille',None)],side=.8,eye=(62,42,26),beard=(.06,.05,.045))
person('fahrer',shape=dict(fahrer=1),tone='fahrer',skin=(168,122,100),detail=[('fahrer',None)],side=1,eye=(78,52,32),beard=(.20,.17,.14))
person('jung',shape=dict(frau=.68,brille=.32),tone='frau',skin=(204,157,137),detail=[('frau',None)],young=.80,side=0,eye=(82,112,128),lash=1,brow=(.52,1.05,.95,.82),lips=(1.04,.86,.86),freckle=.55,
    edit=[((0,-37,-44),(13,14,14),(0,1.6,2.4)),((13,-42,-32),(7,8,10),(-1.8,.5,0)),((38,-44,-16),(18,18,18),(1.4,1.,-1.5)),((0,-108,-34),(24,15,18),(0,2.6,1.)),((56,-84,34),(18,22,24),(-3.2,2.,0)),((0,-77,-42),(16,10,12),(0,0,-1.3)),((23,-77,-32),(9,9,12),(-2.4,.6,0)),((34,30,-26),(22,9,14),(0,1.6,1.2)),((54,-60,20),(18,24,24),(-2.0,0,0))])
person('oma',shape=dict(frau=.62,alter=.38),tone='frau',skin=(196,152,134),detail=[('frau',None),('alter',.62)],old=1.15,side=0,eye=(96,110,112),brow=(.42,1.,1.,1.),lips=(.92,.98,1.0),
    edit=[((40,-62,-8),(18,20,20),(1.2,-3.,.5)),((30,-96,-14),(16,14,16),(1.6,-3.2,0)),((0,-37,-44),(13,14,14),(0,-1.5,0)),((0,-77,-42),(20,9,12),(0,0,1.8))])
person('teen',shape=dict(brille=.36,frau=.24,fahrer=.40),tone='frau',skin=(198,150,128),detail=[('frau',None),('fahrer','brow')],young=.85,side=0,eye=(72,58,38),lips=(.88,1.04,1.03),brow=(1.25,1,1,1),shadow=.07,pale=.62,
    edit=[((0,-37,-44),(13,15,14),(0,1.0,1.)),((0,-108,-34),(24,15,18),(0,1.,1.)),((38,-50,-14),(18,20,18),(-1.6,0,1.))])
person('kind',shape=dict(frau=1.),tone='frau',skin=(212,164,144),detail=[('frau',None)],young=.96,side=0,eye=(86,108,120),kid=1,eyes=4.6,brow=(.40,1.03,.97,.88),lips=(.96,1.05,1.04),pale=.40,freckle=.35)
person('wache',shape=dict(fahrer=.55,brille=.25,mann=.20),tone='frau',pale=.45,skin=(190,144,122),detail=[('fahrer',None),('frau','low')],young=.45,side=0,eye=(74,92,104),shadow=.22,lips=(.94,1.02,1.02),
    edit=[((0,-108,-36),(20,14,16),(0,0,-2.0)),((57,-86,36),(16,22,24),(2.0,0,0))])
person('polier',shape=dict(fahrer=.45,alter=.55),tone='alter',skin=(180,131,112),detail=[('alter',None),('fahrer','eyes')],side=.45,eye=(72,86,92),shadow=.55,old=.8,
    edit=[((56,-74,30),(20,30,30),(5.0,0,0)),((36,-100,-6),(22,16,20),(4.,-3.,0)),((0,-37,-44),(14,14,14),(0,0,-1.)),((0,-128,10),(26,14,18),(0,-3.,-5.))])
person('dunkel',shape=dict(brille=.9,mann=.1),tone='brille',skin=(104,68,50),detail=[('fahrer',None),('brille','low')],young=.35,side=.5,eye=(46,30,20),beard=(.03,.026,.024),lips=(.98,.86,.88),brow=(1.05,1,1,1),
    edit=[((13,-42,-34),(9,9,11),(1.6,0,0)),((0,-77,-42),(20,10,12),(0,0,-2.4))])
ORDER=list(P)
class Studio:
    def __init__(s,size=1024,dx=1.1):
        f=TMP/f'studio_{size}_{dx}.pkl';import pickle
        if f.exists():
            with f.open('rb') as h:s.A,s.S,s.side,s.ao=pickle.load(h)
            s.side=Side(s.A,s.S['fahrer']);return
        H=Head(dx);s.A=Atlas(H,size);s.S={n:Source(H,s.A,n) for n in LM};s.side=Side(s.A,s.S['fahrer']);A=s.A;sc=scene(A.V.astype('f'),A.T);N=vnormals(A.V,A.T);s.ao=lerp(1,occlusion(sc,A.V,N,14.,90,.35),.85)*lerp(1,occlusion(sc,A.V,N,70.,64,.6),.45)
        A.part.flat=A.part.paint=A.part.weights=None
        for q in s.S.values():q.warp=q.px=q.mm=None
        with f.open('wb') as h:pickle.dump((s.A,s.S,s.side,s.ao),h)
    def shape(s,name):
        k=P[name];A=s.A;V=sum(w*s.S[n].V for n,w in k['shape'].items());p=A.V
        for c,r,d in k.get('edit',()):V=V+bump(p,c,r,d)
        V=relief(p,V,A.T,k.get('eyes',7.5))
        if k.get('kid'):V=child(p,V)
        V=slimneck(V);K=.95 if k.get('kid') else k.get('ball',1.);s.ball=getattr(s,'ball',{})
        C=ballfit(p,V,K);V=sockets(p,V,A.T,C,K,k.get('soft',.55 if k.get('old') or name=='alter' else 1.));V=seat(p,V,C,K)
        s.ball[name]=(C,K);return V
    def paint(s,name):
        """-> альбедо sRGB, высота рельефа (мм), шероховатость, маска кожи"""
        k=P[name];A=s.A;p=A.p;F=faces.features(p);S0=s.S[k['tone']];tgt=srgb2lin(np.array(k['skin'],'f')/255);base=S0.base*(tgt/S0.skin);up_=ss(42,62,p[:,1])[:,None];base=base*(1-up_)+tgt*up_;g=np.array([.3,.55,.15],'f');skinz=np.clip(1-F['brow']-F['eye']*.85-F['lips'],0,1);seed=sum(map(ord,name))
        L=None;hi=mid=lo=0;W=0;edge=np.zeros(len(p))
        zones=dict(low=np.clip(ss(-40,-56,p[:,1]),0,1),brow=np.clip(F['brow']*1.2,0,1),eyes=np.exp(-(np.maximum(np.hypot(p[:,0]/62,(p[:,1]-4)/22)-1,0)/.3)**2))
        for src,zone in k['detail']:
            S=s.S[src];h,m,l=bands(A,1+(S.ratio-1)*S.m[:,None]);mw=np.clip(A.blur(S.m.astype('f'),8.)*2-1.,0,1);rim_=np.maximum(ss(33,47,np.abs(p[:,0])),ss(-90,-102,p[:,1]))*(1-mw);edge=np.maximum(edge,rim_)
            if zone is None:hi,mid,lo=h,m,l;M=S.m*(1-rim_)                                      # к краю портрет уступает профилю или ровной коже
            elif isinstance(zone,float):mid=mid+zone*m*skinz[:,None]*S.m[:,None]*.9
            else:z=A.blur(zones[zone].astype('f'),2.)[:,None];hi,mid,lo=hi*(1-z)+h*z,mid*(1-z)+m*z,lo*(1-z)+l*z;M=M*(1-z[:,0])+S.m*(1-rim_)*z[:,0]
        ft=ss(61,47,p[:,1])[:,None];hi,mid,lo,M=hi*ft,mid*ft,lo*ft,M*ft[:,0]
        # желтизна съёмочного света на щеках и челюсти
        yw=np.clip(1-F['brow']-F['lips']-(F['beard']+F['mous'])*(1 if k.get('beard') else .0),0,1)*ss(-8,-34,p[:,1]);lo=np.array(lo);lo[:,2]-=np.minimum(lo[:,2]-lo[:,1],0)*.70*yw;lo[:,1]-=np.maximum(lo[:,1]-lo[:,0],0)*.5*yw
        beard0=F['beard']*(1-F['lips'])+F['mous'];yg=k.get('young',0.);old=k.get('old',0.);sz=skinz[:,None];wr=np.clip(yg*sz*(1-.35*F['nose'][:,None]),0,1);hi=hi*(1-.45*wr);mid=mid*(1-.90*wr)*(1+.35*max(old-1,0)*sz) if old<=0 or old>=1 else mid*lerp(1,old,sz);lo=lo*(1-.45*wr)
        # боковина: ухо и щетина водителя, остальное - ровная кожа с порами
        R=np.exp(hi+mid+lo);n=pores(p,seed)[:,None];prof=s.side;ear=np.exp(-(np.maximum(np.hypot((p[:,2]-97)/22,(p[:,1]+25)/32)-1,0)/.10)**2)*(np.abs(p[:,0])>60);eb=A.blur(np.log(np.clip(prof.ratio,.03,5)),9.);er=np.exp(np.clip((np.log(np.clip(prof.ratio,.03,5))-eb*.75)*.60,-.75,.28));R=R*(1-(1-M)[:,None])+(1+n)*(1-M)[:,None]
        e=(ear*prof.w)[:,None];R=R*(1-e)+er*e
        bs=k.get('side',0)*prof.w*(1-M)*(1-ear)*ss(-6,-34,p[:,1])*ss(100,86,p[:,2]);R=R*(1-bs[:,None])+np.clip(prof.ratio,.05,1.22)*bs[:,None] if k.get('side',0) else R
        c=base*R
        if k.get('shadow'):sh=np.clip(beard0,0,1)*k['shadow'];dots=np.clip(noise((p[:,0],p[:,1],p[:,2]),1.9,seed)+.2,0,1.2);c=c*(1-sh[:,None]*(np.array([.27,.255,.235])+.20*dots[:,None]))
        if 'brow' in k:
            f_,*q=k['brow'];b=F['brow'][:,None];r=c/np.maximum(base,1e-3);c=c*(1-b)+base*(1-(1-np.clip(r,0,1))*f_)*np.array(q)*b if f_<=1 else c*(1-b)+c*(1-.25*(f_-1))*b
        if 'lips' in k:l=F['lips'][:,None];c=c*(1-l)+c*np.array(k['lips'])*l
        if k.get('pale'):l=F['lips'][:,None]*k['pale'];c=c*(1-l)+base*np.array([.90,.80,.80])*l*np.clip((c@g)/(base@g),.55,1.1)[:,None]
        if k.get('freckle'):
            q=noise((p[:,0],p[:,1],p[:,2]),.62,seed+3);fz=np.exp(-(np.maximum(np.hypot(p[:,0]/50,(p[:,1]+20)/24)-1,0)/.4)**2)*skinz;d=ss(1.05,1.9,q)*fz*k['freckle'];c=c*(1-d[:,None]*np.array([.22,.36,.42]))
        mz=np.exp(-(np.maximum(np.hypot(p[:,0]/34,(p[:,1]+72)/15)-1,0)/.3)**2)*(p[:,2]<20);f=np.minimum(1,(base@g)*1.10/np.maximum(c@g,1e-4));c=c*(1-(mz*(1-f)*.85)[:,None])      # просветы у губ
        # кромка век и слезник
        x=np.abs(p[:,0]);u,l=skull.lids(x);gg=np.sqrt((x-31.8)**2+p[:,1]**2+p[:,2]**2);nr=(gg<14.2)&(p[:,2]<2)&(x>15.5)&(x<48);du,dl=np.abs(p[:,1]-u),np.abs(p[:,1]-l);inner=nr*ss(13.35,12.9,gg);c=c*(1-inner[:,None])+base*np.array([.78,.50,.48])*inner[:,None];lash=nr*np.exp(-((du-.15)/.75)**2)*(1-inner)*(.62+.25*k.get('lash',0));c=c*(1-lash[:,None]*np.array([.80,.83,.85]));low=nr*np.exp(-(dl/.8)**2)*(1-inner)*.30;c=c*(1-low[:,None]*np.array([.45,.6,.62]))
        lum=np.log(np.maximum(R@g,.05));hb=A.blur(lum,.35)-A.blur(lum,2.8);height=np.clip(hb,-.5,.35)*1.05*(skinz*.8+.2)*(1-.75*np.clip(beard0,0,1)*(1 if k.get('side',0)>.4 else 0))*(1-.8*inner)*(1-.75*edge)+.02*noise((p[:,0],p[:,1],p[:,2]),1.4,seed)
        bh=np.clip(beard0*(1 if k.get('beard') else 0),0,1);rough=.60-.10*F['nose']-.07*F['fore']-.20*F['lips']+.22*bh+.05*noise((p[:,0],p[:,1],p[:,2]),.3,3);return np.clip(lin2srgb(c),0,1),height,np.clip(rough,.3,.95),F
def iris(size,colour,seed=0):
    """Плитка глаза: склера с сосудами, радужка, зрачок. Центр - ось взгляда, край - 100 градусов"""
    j,i=np.mgrid[0:size,0:size];x=(i+.5)/size*2-1;y=1-(j+.5)/size*2;r=np.hypot(x,y)*100;a=np.arctan2(y,x);f=(np.cos(a),np.sin(a),r*0);c=np.ones((size,size,3),'f')*np.array([.71,.675,.655]);n=fbm((x,y,x*0),5,seed,3);c*=(1+.03*n)[...,None];v=np.exp(-(noise((np.cos(a)*2,np.sin(a)*2,r*.02),(3,3,1),seed+4)/.07)**2)*ss(40,75,r);c*=1-v[...,None]*np.array([.05,.30,.30]);c*=1-ss(48,95,r)[...,None]*np.array([.06,.20,.22])
    col=np.array(colour,'f')/255;R=29.5;st=.5+.5*noise((np.cos(a)*6,np.sin(a)*6,r*.05),(2.2,2.2,1.),seed+7);col=lerp(col,col.mean(),.12)*1.02;ir=col*(.80+.34*st)[...,None]*(1+.45*ss(24,12,r))[...,None];ir*=(1-.72*ss(R-6,R,r))[...,None];m=ss(R+1.8,R-1.2,r)[...,None];c=c*(1-m)+ir*m;p=ss(11.2,9.4,r)[...,None];c=c*(1-p)+.012*p;return np.clip(c,0,1)
def tile(st,name):
    """Готовая клетка атласа: альбедо, нормаль+AO+шероховатость, сетка"""
    A=st.A;V=st.shape(name);T=A.T;N=vnormals(V,T);NS=nrm(diffuse(V,T,N,3.2));a,h,ro,F=st.paint(name);col=A.image(a);H=A.image(h);tn=np.zeros((len(V),3));cn=np.zeros(len(V))
    for q in A.part.panels:                                                                    # касательные заново по форме человека
        X=V[q['vert']];t=q['T'];uv=q['uv'];e1=uv[t[:,1]]-uv[t[:,0]];e2=uv[t[:,2]]-uv[t[:,0]];ar=e1[:,0]*e2[:,1]-e1[:,1]*e2[:,0];ar=np.where(np.abs(ar)<1e-9,1e-9,ar);d=((X[t[:,1]]-X[t[:,0]])*e2[:,1:2]-(X[t[:,2]]-X[t[:,0]])*e1[:,1:2])/ar[:,None];o=np.zeros((len(X),3));w=np.maximum(ar,0)
        for i in range(3):
            for j in range(3):o[:,j]+=np.bincount(t[:,i],d[:,j]*w,len(X))
        M=averager(len(X),t);o=smooth(nrm(o),t,6,.7,M=M);n=NS[q['vert']];q['tan_'+name]=nrm(o-n*(o*n).sum(1,keepdims=True))
    B=np.zeros((A.size,A.size,4),'f');gy,gx=np.gradient(H);
    for q in A.part.panels:
        m=A.pan==q['id'];s_=m[A.mask];t=A.t[s_];w=A.w[s_];g=lambda X:sum(X[t[:,k]]*w[:,k:k+1] for k in range(3));full=np.zeros((len(V),3));full[q['vert']]=q['tan_'+name];n=nrm(g(N));ns=nrm(g(NS));tg=g(full);tg=nrm(tg-ns*(tg*ns).sum(1,keepdims=True));bt=np.cross(ns,tg);k=q['k'];du,dv=(gy,gx) if q['rot'] else (gx,-gy);nz=np.maximum((n*ns).sum(1),.2);v=np.stack([(n*tg).sum(1)/nz-du[m]*k,(n*bt).sum(1)/nz-dv[m]*k,np.ones(m.sum())],1);v/=np.linalg.norm(v,axis=1,keepdims=True);B[m,:2]=v[:,:2]
    B[A.mask,2]=np.clip(A.at(st.ao.astype('f')),0,1);B[A.mask,3]=ro;B=bleed(B,A.mask);x,y,z=(int(q) for q in A.eye);col[y-4:y+z+4,x-4:x+z+4]=lin2srgb(srgb2lin(iris(z+8,P[name]['eye'],len(name))));B[y-4:y+z+4,x-4:x+z+4]=(0,0,1,.10);return col,B,V,N,NS
def flatmesh(A,V,NS,name):
    """Сетка с раздвоенными вершинами панелей"""
    b=np.cumsum([0]+[len(q['vert']) for q in A.part.panels]);X=np.concatenate([V[q['vert']] for q in A.part.panels]);n=np.concatenate([NS[q['vert']] for q in A.part.panels]);t=[]
    for i,q in enumerate(A.part.panels):lab=A.part.label;g=q['T'];ids=q['vert'][g];key={tuple(r) for r in A.T[lab==q['id']].tolist()};t.append(np.array([r for r,o in zip(g.tolist(),ids.tolist()) if tuple(o) in key])+b[i])
    return X,np.concatenate(t),n,np.concatenate([q['px'] for q in A.part.panels])/A.size,np.concatenate([q['tan_'+name] for q in A.part.panels])
def ballfit(p,V,K=1.):
    """Центры глазных яблок: веки лежат на сфере известного радиуса, центр находится наименьшими квадратами"""
    C=[]
    for sd in(1,-1):
        E0=skull.EYE*np.array([sd,1,1]);g0=np.linalg.norm(p-E0,axis=1);m=(p[:,0]*sd>0)&(np.abs(g0-13.55)<.45)&(p[:,2]<-4)&(np.abs(p[:,1])<6.6);X=V[m];c0=X.mean(0)-(p[m]-E0).mean(0)*K;c=c0.copy();n=len(X);R=13.4*K
        for _ in range(25):
            d=X-c;r=np.linalg.norm(d,axis=1);u=d/r[:,None];w=1/(1+((r-R)/1.2)**2);c=c+np.linalg.solve((u*w[:,None]).T@u+.05*n*np.eye(3),(u*(w*(r-R))[:,None]).sum(0)-.05*n*(c-c0))
        C.append(c)
    return C
def seat(p,X,C,K=1.,rmin=13.05,T=None,seam=13.5):
    """Глаз в глазнице: кожа век не ближе rmin к центру яблока, кромка уходит за белок, перемычки поперёк разреза убираются"""
    X=np.array(X,float);bad=np.zeros(0 if T is None else len(T),bool)
    for sd,c in zip((1,-1),C):
        E0=skull.EYE*np.array([sd,1,1]);q=p-E0;g0=np.linalg.norm(q,axis=1);side=p[:,0]*sd>0;d=X-c;r=np.maximum(np.linalg.norm(d,axis=1),1e-6);u=d/r[:,None];inner=side&(g0<12.6)&(p[:,2]<4)
        lid=side&~inner&(r<17*K)&(d[:,2]<3.)&(p[:,2]<14);R=rmin*K;s=r-R;out=R+np.logaddexp(0,s/.22)*.22;edge=lid&(np.abs(g0-13.55)<.5)&(p[:,2]<-3);out=np.where(edge,np.minimum(out,max(seam,rmin+.1)*K),out);X=np.where(lid[:,None],c+u*out[:,None],X);X=np.where(inner[:,None],c+u*10.8*K,X)
        if T is not None:
            f=p[T].mean(1)-E0;g=np.linalg.norm(f,axis=1);h=f/np.maximum(g,1e-6)[:,None]*13.55;ax=(h[:,0]+E0[0])*sd;a,b=skull.lids(ax);bad|=(p[T].mean(1)[:,0]*sd>0)&(h[:,2]<0)&(g<14.2)&(ax>18.5)&(ax<45.6)&(h[:,1]<a-.55)&(h[:,1]>b+.55)
    return X if T is None else (X,~bad)
def sockets(p,V,T,C,K=1.,soft=1.):
    """Переходы вокруг глаза: внутренний уголок выходит вперёд, канавка у переносицы и полка над веком заполняются.
    Сглаживание двигает кожу только наружу, поэтому гребни носа и брови остаются"""
    V=V.copy();M=averager(len(V),T);m=np.zeros(len(V))
    for sd,c in zip((1,-1),C):
        dx=p[:,0]*sd-31.8;dy=p[:,1];side=(p[:,0]*sd>0)&(p[:,2]<10);t=side*ss(-10.4,-14.2,dx)*ss(7.5,4.,np.abs(dy))*ss(-24,-17,dx);goal=c[2]-6.2*K;V[:,2]=np.where(t>0,np.minimum(V[:,2],lerp(V[:,2],goal,t)),V[:,2])
        e=np.hypot(dx/15.4,dy/12.2);u,l=skull.lids(np.abs(p[:,0]));gap=np.minimum(np.abs(dy-u),np.abs(dy-l));gap=np.where(np.abs(dx)<14.5,gap,9.);m=np.maximum(m,side*ss(.50,.80,e)*ss(1.95,1.25,e)*ss(.8,3.4,gap)*(1-.55*ss(4,10,dx)*ss(-2,-9,dy)))
    for _ in range(int(90*soft)):V[:,2]+=.9*m*np.minimum((M@V[:,2:3])[:,0]-V[:,2],0)
    return V
def eyes(st,name,look=(0,0)):
    """Глазные яблоки на местах, найденных при сборке головы"""
    out=[];E,F,uv=skull.eyeball();x,y,z=st.A.eye;C,K=st.ball[name]
    for c in C:R=rot((0,1,0),look[0])@rot((1,0,0),look[1]);out.append((E@R.T*K+c,F,np.c_[x+uv[:,0]*z,y+uv[:,1]*z]/st.A.size,c,K))
    return out
if __name__=='__main__':
    t=time.time();st=Studio();print('студия',round(time.time()-t,1));names=[a for a in sys.argv[1:] if a in P] or ORDER;rows=[]
    for n in names:
        col,B,V,N,NS=tile(st,n);X,T,nn,uv,tg=flatmesh(st.A,V,NS,n);v=View();mp=dict(albedo=srgb2lin(col),normal=B[...,:2],ao=B[...,2],rough=B[...,3]);v.add(X*.001,T,nn,(1,1,1),uv,tg,mp,spec=.03,sss=.6)
        for e,f,u,c,k in eyes(st,n):v.add(e*.001,f,None,(1,1,1),u,maps=dict(albedo=srgb2lin(col)),rough=.10,spec=.04)
        rows+=[v.shoot((0,-.02,-1.3),(0,-.03,0),13.5,(420,460),ground=False,aa=2),v.shoot((.80,.0,-1.0),(0,-.03,.02),13.5,(420,460),ground=False,aa=2)];print(n,round(time.time()-t,1))
    sheet(rows,TMP/'t_persons.jpg',6)
