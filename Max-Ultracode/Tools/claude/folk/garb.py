"""Дополнительный крой: юбка, колготки, капюшон, шарф, жилет, пояс, сумки."""
from core import *
import body as bd,wear,atlas,tailor,rig
from paint import *
from tailor import *
def tuck(p,overs,gap=.004,reach=.03,skip=None,face=None):
    """Нижняя деталь прячется под верхнюю: вершины, вышедшие сквозь верхний лист, уходят внутрь"""
    V=p.V.copy()
    for V2,T2 in overs:
        N2=vnormals(V2,T2);t=cKDTree(V2);b=border(T2);on=np.zeros(len(V2),bool);on[b.ravel()]=True
        for _ in range(3):
            d,i=t.query(V,distance_upper_bound=reach);m=np.isfinite(d);i=np.where(m,i,0);s=((V-V2[i])*N2[i]).sum(1);bad=m&(s>-gap)&~on[i]
            if skip is not None:bad&=~(skip if isinstance(skip,np.ndarray) else skip(V))
            if face is not None:bad&=(vnormals(V,p.T)*N2[i]).sum(1)>face                 # рукав, обращённый к боку, не трогается
            V[bad]-=N2[i[bad]]*(s[bad]+gap)[:,None]
        V[:]=V
    # сгладить место подгонки
    moved=np.linalg.norm(V-p.V,axis=1)>1e-5
    if moved.any():
        M=averager(len(V),p.T);w=(M@(M@moved.astype(float)))[:,None]
        for _ in range(4):V=V+w*.5*(M@V-V)
    p.V=V;p.N=vnormals(p.V,p.T);return p
def skirt(b,hem=.50,flare=.235,top=1.03,tag='skirt',long=1.0,**kw):
    k=b.k;g=Grid((-.36*k,(hem-.03)*k,-.34*k),(.36*k,(top+.04)*k,.36*k),.0068);P=g.P;rw=[r for r in b.rows if .93*k<r[0]<1.12*k];rows=[(y,w+.010,f-.010,q+.010) for y,w,f,q in rw]+[(.86*k,.200*k,-.128*k,.158*k),(.70*k,(flare*.45+.20*.55)*k,-.150*k,.170*k),(hem*k-.03,flare*k,-(flare-.055)*k,(flare-.045)*k)];d=loft(P,rows,2.1);d=np.where(P[1]>rw[-1][0],d,d)
    V,e,F=wear.shell(g,d,[((0,top*k,0),(0,1.,-.05),lambda c:c[:,1]>.9*k),((0,hem*k,0),(0,-1.,0),lambda c:c[:,1]<(hem+.1)*k)]);n0=np.nonzero(e==0)[0];pins=(n0,np.zeros(len(n0),int),np.full(len(n0),1e-6));p0=b.pose();p1=b.pose(thighR=26,kneeR=30,thighL=-14,kneeL=16);p2=b.pose(thighL=26,kneeL=30,thighR=-14,kneeR=16);st=1+3*np.exp(-((V[:,1]-hem*k)/.02)**4);X=bd.simulate(V,F,b,[p0,p1,p2,p0,p0],[0,.6,1.3,2.,9],2700,np.tile([0,-1.,0],(len(V),1)),long,1.,bend=kw.pop('bend',1.5e-6),shear=4e-7,pins=pins,stiff=st,tag=tag,**kw);return wear.Fit(b,V,X,F,e,p0)
def skirt_part(fit,draw,budget=.6,name='skirt'):
    r=wear.rim(fit,skip=(0,));V,T,V0=r.V,r.T,r.V0;c=V0[T].mean(1);label=np.where(c[:,2]<.02,0,1);ex=dict(hem=wear.edgedist(V,r.F,r.edge,[1]),waist=wear.edgedist(V,r.F,r.edge,[0]),side=wear.line(r,V0[:,2]-.02),inside=r.f['inside']);p=atlas.Part(name,V,T,label,{0:lambda v:np.c_[-v[:,0],v[:,1]],1:lambda v:np.c_[v[:,0],v[:,1]]},draw,None,V0,extra=ex,budget=budget);p.fit=r;return p
def skirt_weights(b,V0):
    w=rig.W(len(V0));w[:,rig.IX['hips']]=1.;return w
def face_out(q):
    """Наружная сторона ленты: первая половина вершин"""
    n=len(q.V)//2;t=q.T[(q.T<n).all(1)];V,F,_=compact(q.V,t);return V,F
def sheet_out(q):
    """Наружный лист двойной детали"""
    t=q.T[(np.asarray(q.extra['inside'])[q.T]<.5).all(1)];V,F,_=compact(q.V,t);return V,F
def borrow(p,q,keep=0.):
    """Верхняя вещь двигается как ткань под ней: веса ближайших точек, поэтому рукав не протыкает жилет"""
    # рукав, висящий вдоль бока, ближе корпуса, поэтому берётся только корпус куртки
    s=np.nonzero(q.sleeve<.28)[0];d,i=cKDTree(q.V[s]).query(p.V,k=6);i=s[i];w=1/np.maximum(d,.002);w/=w.sum(1,keepdims=True);p.skin=rig.norm((q.skin[i]*w[...,None]).sum(1)*(1-keep)+p.skin*keep);return p
def into_boots(p,b,size=1.,shoes=('welly',),pose=None):
    """Штанины уходят в голенища: всё, что ниже верха сапога, сжимается до его внутренней стенки"""
    import limbs
    s=limbs.SHOES[shoes[0]];sc=b.k*size*(1.02 if b.kind=='F' else 1.);a=b.J['ankle'];V=p.V.copy()
    for sd,m in(('R',1),('L',-1)):
        R,j=(pose or b.pose())['ft'+sd];j0=b.joint('ft'+sd);W=((V-j)@R+j0-np.array([a[0]*m,0,a[2]]))/sc*np.array([m,1,1]);x,y,z=W.T;ra,rb=s['shaft_r'];t=np.clip((y-.05)/(s['shaft']-.05),0,1);cz=lerp(.022,.014,t);A=lerp(ra*.86,ra,t)-.0085;B=lerp(rb*.92,rb,t)-.0085;q=np.hypot(x/A,(z-cz)/B);k=ss(s['shaft']+.030,s['shaft']-.004,y)*(q>1)*(q<2.6);f=lerp(1.,1/np.maximum(q,1),k);W2=np.c_[x*f,y,cz+(z-cz)*f]*np.array([m,1,1])*sc+np.array([a[0]*m,0,a[2]]);X=(W2-j0)@R.T+j;V=np.where((k>0)[:,None],X,V)
    p.V=V;p.N=vnormals(V,p.T);return p
def stockings(b,draw,top=.72,name='legs',off=.0012,budget=.6):
    """Ноги в колготках или голые"""
    k=b.k;parts=[]
    for sd,m in(('R',1),('L',-1)):
        j=b.J['hip'];g=Grid((.02*k,.03*k,-.13*k),(.19*k,(top+.03)*k,.14*k),.0056);d=smin(b.limbs(g.P,['thR','shR']),ell(g.P,(b.J['knee'][0],.36*k,.030*k),(.043*k,.105*k,.036*k)),.03*k)-off;d=smin(d,ell(g.P,(b.J['knee'][0],.515*k,-.030*k),(.036*k,.040*k,.026*k)),.02*k);V,e,F=wear.shell(g,d,[((0,top*k,0),(0,1.,0),lambda c:c[:,1]>.6*k),((0,.055*k,0),(0,-1.,0),lambda c:c[:,1]<.2*k)]);T=quads2tris(V,F);c=V[T].mean(1);label=np.where(c[:,2]<.008*k,0,1);W=V*np.array([m,1,1]);TT=T if m>0 else T[:,[0,2,1]];p=atlas.Part(name+sd,W,TT,label,{0:lambda v:np.c_[-v[:,0],v[:,1]],1:lambda v:np.c_[v[:,0],v[:,1]]},draw,None,W,budget=budget,dens=.7,soft=.012);p.skin=rig.legs(b,W);parts.append(p)
    return parts
def hood(fit,over,draw,depth=.165,rise=.045,tag='hood',name='hood',n=104,wide=1.05,budget=.7,bend=1.5e-6):
    """Капюшон на спине: мешок от горловины вниз и обратно к кромке"""
    b=fit.b;k=b.k;Q,out,tg,s,L=neckloop(fit,n,.004);x=np.linspace(-1,1,n);w=((1+np.cos(np.pi*x))*.5)**.75;up=np.array([0,1.,0]);step=.0062;m=int((2*depth+rise*2+.05)*k/step);t=np.linspace(0,1,m);P=np.zeros((n,m,3));U=np.zeros((n,m,2));back=np.array([0,0,1.])
    for i in range(n):
        dn=lerp(.016,depth,w[i])*k;o=nrm(out[i]+back*.35*w[i]);h=rise*k*(1-.35*w[i]);a=np.array([h*.55,.030*k,dn,.045*k*(.35+.65*w[i]),dn+h*.75]);l=t*a.sum();e=np.cumsum(a);sl=lerp(.95,.22,w[i]);d2=nrm(o*sl-up);p0=Q[i];pts=[]
        for q in l:
            if q<e[0]:pt=p0+up*q+o*q*.12
            elif q<e[1]:c=p0+up*e[0]+o*e[0]*.12;z=(q-e[0])/a[1]*np.pi;r=a[1]/np.pi;pt=c+o*r*(1-np.cos(z))+up*r*np.sin(z)
            elif q<e[2]:c=p0+up*e[0]+o*(e[0]*.12+2*a[1]/np.pi);pt=c+d2*(q-e[1])
            elif q<e[3]:c=p0+up*e[0]+o*(e[0]*.12+2*a[1]/np.pi)+d2*dn;z=(q-e[2])/a[3]*np.pi;r=a[3]/np.pi;pt=c+o*r*(1-np.cos(z))-up*r*np.sin(z)
            else:c=p0+up*e[0]+o*(e[0]*.12+2*a[1]/np.pi+2*a[3]/np.pi)+d2*dn;pt=c-d2*(q-e[3])*.98-o*(q-e[3])*.10
            pts.append(pt)
        P[i]=pts;U[i]=np.c_[np.full(m,L/2-s[i]),-l]
    V=P.reshape(-1,3);F=gridfaces(n,m);V=V+.0035*np.c_[noise(V.T*1.,18,3),noise(V.T*1.,18,5),noise(V.T*1.,18,7)];p0=b.pose();pin=np.arange(n)*m;g,d=wear.under(b,[fit,*over],.003);X=bd.simulate(V,F,b,[p0,p0],[0,9],1500,np.tile([0,-1.,0],(len(V),1)),1.02,wide,bend=bend,shear=5e-7,pins=(pin,np.zeros(n,int),np.full(n,1e-8)),tag=tag,torso=False,field=(g,d),thick=.0045,cones=False,self_=.0060,gravity=6.,friction=.4,selfevery=5).reshape(n,m,3);X=calmgrid(X,5)
    return ribbon_part(X[::-1],U[::-1],name,draw,th=.0055,budget=budget,extra=dict(along=np.repeat(s[::-1,None],m,1),down=np.repeat((t*(2*depth+.12)*k)[None],n,0)),soft=.02)
def sweep(path,shape,name,draw,closed_ends=True,budget=.6,up=(0,1.,0),dens=1.,skin=None,soft=.015):
    """Труба вдоль пути: shape(i,theta)->(вбок, вверх) в метрах. Развёртка вдоль и поперёк"""
    path=np.asarray(path,float);n=len(path);tg=nrm(np.gradient(path,axis=0));u=np.zeros((n,3));v=np.asarray(up,float);
    for i in range(n):v=nrm(v-tg[i]*(v@tg[i]));u[i]=v
    s=np.cross(tg,u);m=44;th=np.linspace(0,2*np.pi,m,endpoint=False);P=np.zeros((n,m,3));
    for i in range(n):a,b_=shape(i/(n-1),th);P[i]=path[i]+s[i]*a[:,None]+u[i]*b_[:,None]
    V=P.reshape(-1,3);i,j=np.meshgrid(np.arange(n-1),np.arange(m),indexing='ij');a=(i*m+j).ravel();b_=(i*m+(j+1)%m).ravel();q=np.stack([a,b_,b_+m,a+m],1);T=quads2tris(V,q)
    if (np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])*(V[T].mean(1)-np.repeat(path,m,0)[T[:,0]])).sum()<0:T=T[:,[0,2,1]]
    L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))];per=np.linalg.norm(np.diff(np.concatenate([P[n//2],P[n//2][:1]]),axis=0),axis=1);arc=np.r_[0,np.cumsum(per)][:m];U=np.stack([np.repeat(L[:,None],m,1),np.repeat(arc[None],n,0)],-1).reshape(-1,2);tj=(a%m);lab=np.where(((np.minimum.reduce([T[:,0]%m,T[:,1]%m,T[:,2]%m]))<m//2)&((np.maximum.reduce([T[:,0]%m,T[:,1]%m,T[:,2]%m]))<=m//2),0,1);wrap=arc[-1]+per[-1]
    def fl(l):
        def f(v):q=v[:,1].copy();q=np.where((l==1)&(q<wrap*.25),q+wrap,q);return np.c_[-v[:,0],q]
        return f
    V0=np.c_[U,np.zeros(len(U))];p=atlas.Part(name,V,T,lab,{0:fl(0),1:fl(1)},draw,None,V0,budget=budget,dens=dens,soft=soft,ring=.016)
    p.skin=skin;return p
def scarf(b,draw,name='scarf',ends=True,r=(.040,.017),lift=0.,seed=3,budget=.9):
    """Шарф: полтора оборота вокруг шеи и два конца на груди"""
    k=b.k;N=b.J['neck'];c=np.array([0,1.500*k+lift,.016*k]);R=.082*k if b.kind=='M' else .076*k;pts=[]
    f0=-(b.rows[8][2])+.036*k
    if ends:pts+=[(.050*k,1.215*k,-f0-.004),(.048*k,1.30*k,-f0-.012*k),(.044*k,1.385*k,-.150*k)]
    for a in np.linspace(-150,190,22):
        t=np.radians(a);h=.020*np.sin(np.radians(a*.5))*k+(-.030*np.cos(t)+.010)*k;pts.append((R*(1.06 if a<20 else 1.22)*np.sin(t),c[1]+h+(.0 if a<20 else -.014*k),c[2]-R*(1.12 if a<20 else 1.26)*np.cos(t)))
    if ends:pts+=[(-.030*k,1.405*k,-.158*k),(-.044*k,1.33*k,-f0-.024*k),(-.052*k,1.24*k,-f0-.016*k),(-.055*k,1.16*k,-f0-.010*k)]
    pts=np.array(pts);l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))];n=190;path=np.stack([curve(l,pts[:,i])(np.linspace(0,l[-1],n)) for i in range(3)],1)
    for _ in range(8):path[1:-1]=.25*path[:-2]+.5*path[1:-1]+.25*path[2:]
    rr=np.random.default_rng(seed);ph=rr.uniform(0,6,6)
    def shape(t,th):
        e=ss(0,.10,t)*ss(1,.90,t) if ends else 1.;w=lerp(.030,r[0],e)*k*(1+.12*np.sin(t*23+ph[0]));h=lerp(.006,r[1],e)*k*(1+.15*np.sin(t*17+ph[1]));f=1+.16*np.cos(3*th+t*9+ph[2])+.11*np.cos(7*th-t*14+ph[3])+.07*np.cos(12*th+t*25+ph[4]);ca,sa=np.cos(th),np.sin(th);
        if ends and (t<.012 or t>.988):f=f*.25
        return h*np.sign(ca)*np.abs(ca)**.8*f,w*np.sign(sa)*np.abs(sa)**.8*f
    p=sweep(path,shape,name,draw,budget=budget);p.skin=rig.collar(b,p.V);y=p.V[:,1]/k;w=rig.W(len(p.V));a=ss(1.43,1.53,y)*.40;w[:,rig.IX['neck']]=a;w[:,rig.IX['chest']]=(1-a)*ss(1.12,1.25,y);w[:,rig.IX['spine']]=(1-a)*(1-ss(1.12,1.25,y));p.skin=rig.norm(w);return p
def lining(b,fits,off=.008):pass
def wrap(V,F,e,field,gap=.0065,reach=.011,it=70,k=1.,pull=.6):
    """Сглаженная оболочка поверх одежды: лист прижимается к ней, перекрывает впадины и нигде не заходит внутрь"""
    g,d=field;X=np.asarray(V,float).copy();n=len(X);T=quads2tris(X,F);E=np.unique(np.sort(np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,3]],F[:,[3,0]]]),1),axis=0);b=np.unique(np.sort(border(T),1),axis=0);on=np.zeros(n,bool);on[b.ravel()]=True
    def mean(E_,m):
        s=np.zeros((n,3));c=np.zeros(n)
        for i,j in((0,1),(1,0)):np.add.at(s,E_[:,i],X[E_[:,j]]);np.add.at(c,E_[:,i],1)
        return np.where((c>0)[:,None]&m[:,None],s/np.maximum(c,1)[:,None],X)
    h=.004
    def out(target,pull):
        s=g.sample(d,X);G=nrm(np.stack([g.sample(d,X+np.eye(3)[a]*h)-g.sample(d,X-np.eye(3)[a]*h) for a in range(3)],1)+1e-9);m=np.maximum(target-s,0);p=np.clip(s-reach,0,.004)*pull;return G*(m-p)[:,None]
    low=ss(1.10*k,.96*k,X[:,1])
    for i in range(it):
        X=lerp(X,mean(E,~on),.55);X=lerp(X,mean(b,on),.35);X=X+out(gap,(pull if i<it*.7 else .0)*(1-.75*low))
    N=vnormals(X,T);r=np.clip(noise((X[:,0]*1.,X[:,1]*.35,X[:,2]),(17,17,17),61)+.25,0,1.5);X=X+N*(.0055*r*low)[:,None]
    for _ in range(3):X=X+out(gap*.8,0.)
    return X
def vest(b,fit,over,draw,hem=.86,name='vest',tag='vest',vee=(1.29,.42),ease=.012,budget=.8,zip_=True,sit=False,**kw):
    """Жилет без рукавов поверх куртки"""
    k=b.k;gi=b.girth;g=Grid((-.34*k*gi,(hem-.04)*k,-.28*k*gi),(.34*k*gi,1.56*k,.29*k*gi),.0068);P=g.P;Q=(np.abs(P[0]),P[1],P[2]);S,d0=wear.solid([(fit.V,fit.T,0.)],(-.36*k*gi,(hem-.05)*k,-.30*k*gi),(.36*k*gi,1.60*k,.31*k*gi),.009,.12);rows=[(y*k,(w+.012)*k*gi,(f-.012)*k*gi,(r+.012)*k*gi) for y,w,f,r in wear.JACKET['rows']];T=loft(P,[(.76*k,.218*k*gi,-.156*k*gi,.164*k*gi),*rows[2:]],2.45);T=np.where(P[1]>rows[-1][0],T+3*(P[1]-rows[-1][0]),T);d=smin(T,b.torso(P,.024*k),.05*k)
    J=b.J;sx=J['shoulder'][0]-.012*k;hole=np.hypot((P[1]-(J['shoulder'][1]-.040*k))/(.150*k),(P[2]-J['shoulder'][2])/(.125*k));cut=np.minimum(1-hole,1.)*.12*k                           # пройма
    # пройма: четырнадцать касательных плоскостей по эллипсу, поэтому край гладкий
    cy,cz,ry,rz=1.336*k,.014*k,.120*k,.108*k*(.5+.5*gi);N=14;arm=[]
    for sg_ in(1,-1):
        for i in range(N):
            f_=2*np.pi*i/N;at=np.array([0,cy+ry*np.cos(f_),cz+rz*np.sin(f_)]);nm=-nrm(np.array([0,np.cos(f_)/ry,np.sin(f_)/rz]))
            def area(c,f_=f_,sg_=sg_):q=np.arctan2((c[:,2]-cz)/rz,(c[:,1]-cy)/ry)-f_;return (np.abs((q+np.pi)%(2*np.pi)-np.pi)<=np.pi/N+1e-6)&(c[:,0]*sg_>.112*k)&(np.hypot((c[:,1]-cy)/ry,(c[:,2]-cz)/rz)<1.25)
            arm.append((at,nm,area))
    planes=[((0,hem*k,0),(0,-1.,0),lambda c:c[:,1]<(hem+.1)*k),((0,1.486*k,.015*k),(0,1.,0.),lambda c:(np.abs(c[:,0])<.14*k)&(c[:,1]>1.3*k))]+([((0,vee[0]*k,-.12*k),(-1.,vee[1],0),lambda c:(c[:,0]>=0)&(c[:,2]<.01*k)&(c[:,1]>vee[0]*k-.02)),((0,vee[0]*k,-.12*k),(1.,vee[1],0),lambda c:(c[:,0]<=0)&(c[:,2]<.01*k)&(c[:,1]>vee[0]*k-.02))] if vee else [])+arm
    V,e,F=wear.shell(g,d,planes)
    # рукава у подола жилету не мешают: препятствие - корпус куртки и плечи
    import copy
    base=copy.copy(fit);w_=np.clip(fit.f['w'],0,1);tt=fit.T;base._t=tt[(w_[tt]<.5).all(1)|(fit.V[tt][:,:,1].min(1)>1.27*k)]
    X=wrap(V,F,e,wear.under(b,[],.004),gap=.021,k=k,pull=0.) if sit else wrap(V,F,e,wear.under(b,[base,*over],.004),k=k);f=wear.Fit(b,V,X,F,e,fit.pose);f2=wear.rim(f,.0016,.006);V2,T2,V0=f2.V,f2.T,f2.V0;c=V0[T2].mean(1);label=np.where(c[:,2]<.012*k,0,1);ex=dict(edge=wear.edgedist(V2,f2.F,f2.edge,list(range(len(planes)))),side=wear.line(f2,V0[:,2]-.012*k),inside=f2.f['inside'],y=(V0[:,1]/k).astype('f'),x=(V0[:,0]/k).astype('f'));p=atlas.Part(name,V2,T2,label,{0:lambda v:np.c_[-v[:,0],v[:,1]],1:lambda v:np.c_[v[:,0],v[:,1]]},draw,None,V0,extra=ex,budget=budget);w=rig.W(len(V2));rig.torso(w,b,V0,np.ones(len(V2)),0.);p.skin=rig.norm(w);p.fit=f;p.free=ss(.985,.905,V2[:,1]/k);p.layer=1;return p
def belt(b,fits,y,width,draw,name='belt',off=.0035,budget=.25,th=.003,tilt=0.,skin=None):
    """Пояс поверх ткани"""
    k=b.k;body=lambda f:f.T if 'w' not in getattr(f,'f',{}) else f.T[(np.asarray(f.f['w'])[f.T]<.5).all(1)];V=np.concatenate([f.V for f in fits]);T=np.concatenate([body(f)+sum(len(q.V) for q in fits[:i]) for i,f in enumerate(fits)]);S=scene(V,T);n=110;m=6;a=np.linspace(0,2*np.pi,n+1);P=np.zeros((n+1,m,3));
    for j in range(m):
        yy=(y+(j/(m-1)-.5)*width)*k;d=np.stack([-np.sin(a),0*a,-np.cos(a)],1);o=np.c_[d*.6+np.array([0,yy,.01*k])]+np.c_[0*a,tilt*np.cos(a)*k,0*a];q=S.run(o.astype('f'),(-d).astype('f'),output=True);r=.6-q['tfar'];P[:,j]=np.array([0,yy,.01*k])+d*(r+off)[:,None]+np.c_[0*a,tilt*np.cos(a)*k,0*a]
    R=np.linalg.norm(P-np.array([0,0,.01*k])*1.,axis=2)
    for _ in range(5):P[1:-1]=.25*P[:-2]+.5*P[1:-1]+.25*P[2:]
    out=P.max(1,keepdims=True)*0;r=np.hypot(P[...,0],P[...,2]-.01*k);r2=r.max(1,keepdims=True);P[...,0]*=r2/r;P[...,2]=(P[...,2]-.01*k)*r2/r+.01*k;l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P[:,0],axis=0),axis=1))];U=np.stack([np.repeat(-(l[:,None]-l[-1]*0)*-1.,m,1),np.repeat((np.arange(m)/(m-1)*width*k)[None],n+1,0)],-1);p=ribbon_part(P,U,name,draw,th=th,budget=budget);V0=p.V;w=rig.W(len(V0));rig.torso(w,b,V0,np.ones(len(V0)),0.);p.skin=rig.norm(w) if skin is None else skin;p.length=l[-1];return p
SIX={0:lambda v:np.c_[-v[:,2],v[:,1]]*np.array([-1,1]),1:lambda v:np.c_[-v[:,2],v[:,1]],2:lambda v:np.c_[-v[:,0],-v[:,2]]*np.array([1,-1]),3:lambda v:np.c_[-v[:,0],v[:,2]]*np.array([-1,-1]),4:lambda v:np.c_[-v[:,0],v[:,1]],5:lambda v:np.c_[v[:,0],v[:,1]]}
def six(n):
    """Номер стороны по нормали: 0-5"""
    a=(np.abs(n)*np.array([1.,1.,1.04])).argmax(1);return a*2+(np.take_along_axis(n,a[:,None],1)[:,0]>0)
def zoned(f):
    """Шесть сторон в каждой зоне f(c,n)"""
    return dict(label=lambda c,n:six(n)+6*f(c,n).astype(int),flat={i:SIX[i%6] for i in range(24)})
def blob(d,g,name,draw,skin,budget=.4,dens=1.,flat=None,soft=.008,it=2,label=None,cav=.004,ring=.006,drop=None):
    """Жёсткая вещь из неявного тела: шесть панелей по нормали"""
    V,Q=nets(d,g.lo,g.dx);V=smooth(V,Q,it,.5);T=quads2tris(V,Q);k=components(len(V),T);cnt=np.bincount(k[T[:,0]]);keep=cnt[k[T[:,0]]]>60;V,T,_=compact(V,T[keep])
    if drop is not None:n0=nrm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]));V,T,_=compact(V,T[~drop(V[T].mean(1),n0)])
    N=smooth(vnormals(V,T),T,14,.8);nf=nrm(N[T].mean(1));ax=np.abs(nf)*np.array([1.,1.,1.04]);a=ax.argmax(1);sg=np.take_along_axis(nf,a[:,None],1)[:,0]>0;lab=a*2+sg if label is None else label(V[T].mean(1),nf)
    fl=SIX if flat is None else flat
    # мелкие островки присоединяются к соседней панели
    for _ in range(3):
        for l in np.unique(lab):
            m=lab==l;cc=components(len(V),T[m]);w=cc[T[m][:,0]];c=np.bincount(w);big=c.argmax();bad=np.nonzero(m)[0][w!=big]
            if len(bad):
                P=cKDTree(V[T[~m]].mean(1));_,i=P.query(V[T[bad]].mean(1));lab[bad]=lab[~m][i]
    p=atlas.Part(name,V,T,lab,fl,draw,None,V,budget=budget,dens=dens,soft=soft,ring=ring,extra=dict(cav=cav));p.skin=skin(V) if callable(skin) else skin;p.closed=1;return p
