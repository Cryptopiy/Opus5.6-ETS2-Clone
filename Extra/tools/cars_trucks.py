"""Фуры потока: четыре кабины на неявной форме с картами, шасси и полуприцепы восьми видов. Нос в -Z, начало на дороге."""
import pickle
from pathlib import Path
from cars_light import *
from cars_specs import B1,CR,AL,DK,SAT,slats,lines
CABS=['cab_a','cab_b','cab_c','cab_d'];CABS_ONLY=[]
ZB=-2.05;ZF=-2.95;ZR=.45;Z0_,Z1_=-1.55,7.50;HUB=.501
class CabForm:
    """кабина: борт x(z,y), лоб z(x,y), крыша y(x,z), скругления"""
    def __init__(s,o):
        s.o=o;s.W=o.get('W',1.245);s.iF=lut(*o['iF'],s=o.get('sF',.02));s.iS=lut(*o['iS'],s=.03);s.rT=lut(*o['roof'],s=.05);s.rf=lut(*o['rf'],s=.06);s.cF=o.get('cF',.07);s.nz=-4.33;s.hub=HUB;s.Ra=.60;s.l=4.33;s.base=.28;s.zf,s.zr=ZF,ZR
        px,pz=.62,-3.62;y0=1.5;th=np.linspace(0,np.pi*.62,400);d=np.stack([np.sin(th),0*th,-np.cos(th)],1);P=A([px,y0,pz])+d*s.cast(np.tile([px,y0,pz],(400,1)),d,1.6)[:,None];s.un=[(px,pz,-1,th,np.r_[0,np.cumsum(np.hypot(*np.diff(P[:,[0,2]],axis=0).T))]+px,P)]
    def fw(s,z):return s.W+0*np.asarray(z,float)
    def side(s,z,y):return s.W-s.iS(y)-.022*ss(-3.7,-4.35,z)+(s.o['side'](s,z,y) if 'side' in s.o else 0)
    def front(s,x,y):a=np.abs(x);return s.nz+s.iF(y)+s.cF*a**2.4+(s.o['front'](s,a,y) if 'front' in s.o else 0)
    def topy(s,x,z):return s.rT(z)-s.o.get('crown',.05)*np.clip(np.abs(x)/s.W,0,1.1)**2.4
    def f(s,p):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];r=s.rf(y);v=rnd(rnd((x-s.side(z,y)),(s.front(x,y)-z)*s.o.get('nw',.9),r),z-ZB,.07);v=rnd(v,y-s.topy(x,z),s.o.get('rt',.14));v=rnd(v,s.base-y,.04)
        return v if 'add' not in s.o else s.o['add'](s,p,v)
    lower=property(lambda s:s.f)
    cast=Car.cast
    u=Car.u
    at=Car.at
    def on_side(s,z,y,out=0.):
        z=np.atleast_1d(A(z,float));y=np.broadcast_to(A(y,float),z.shape)*1.;o=np.stack([z*0+.2,y,z],1);d=np.tile([1.,0,0],(len(z),1));P=o+d*s.cast(o,d,1.3,s.f)[:,None];n=norm(grad(s.f,P,.002));return P+n*out,n
    def on_top(s,x,z,out=0.):
        x=np.atleast_1d(A(x,float));z=np.broadcast_to(A(z,float),x.shape)*1.;o=np.stack([x,x*0+1.6,z],1);d=np.tile([0,1.,0],(len(x),1));P=o+d*s.cast(o,d,2.6,s.f)[:,None];n=norm(grad(s.f,P,.002));return P+n*out,n
class Cab(Light):
    def __init__(s,o,layer=0,h=.03):
        room();s.o=o;s.layer=layer;c=s.c=CabForm(o);s.k=Kit();s.w=Kit();s.top=max(o['roof'][1::2])+.03
        s.sh=Shell(c.f,(0,.25,-4.45),(1.32,s.top+.05,-1.98),h);s.shell();s.lods();s.chart_of()
        s.emit([PAINT,REC],'car_paint',(0,0,0,0))
        s.emit([GLO],'car_trim',hexc('0c0d0f',GLOSS),uvf=Z0);s.emit([PLA],'car_trim',hexc(o.get('plac','1a1c1e'),PLAS),uvf=Z0)
        s.emit([GLS],'car_glass',(0,0,0,.60),only='012');s.emit([GSD],'car_glass',(0,0,0,.72),only='012');s.emit([GLS,GSD],'car_trim',hexc('0d1013',GLOSS),uvf=Z0,only='3')
        s.emit([PAINT,GLO],'car_trim',lambda P,M:np.tile(hexc('4a4843',CLOTH),(len(P),1)),off=.035,uvf=Z0,inv=True,only='01',sel=lambda q,n:(q[:,1]>1.75)&(q[:,1]<min(3.,s.top-.24)+.12)&(n[:,2]<.5))
        # ступени
        df=lambda n:np.tile([1.,0,0],(len(n),1));s.emit([SID],'car_trim',hexc('0e0f10',PLAS),off=.20,dirn=df,uvf=Z0);s.walls([SID],df,.20,hexc('101113',PLAS))
        for y,x in o.get('steps',[(.47,1.165),(.76,1.165)]):s.k.box('car_trim',(x,y,-3.74),(.17,.024,.32),hexc('7f8386',ALLOY),skip='x-')
        s.lamps();s.grilles();s.cabin();s.extras();s.arch();truck_wheel(s.k,(1.075,HUB,ZF),.315,0);s.k.mirror();s.k.join(s.w)
    def phis(s):
        c,o=s.c,s.o;R=[];U=lambda P:(lambda p:np.maximum(sd(np.stack([c.u(p,0),p[:,1]],1),P),p[:,2]+3.35));S=lambda P:(lambda p:smax(sd(p[:,[2,1]],P),.7-np.abs(p[:,0])))
        for lab,P,*r in o.get('front_regions',[]):R.append((lab,U(ring(P,r[0] if r else .02)),lambda q,n:q[:,2]<-3.3))
        for lab,P,*r in o.get('side_regions',[]):R.append((lab,S(ring(P,r[0] if r else .03)),lambda q,n:n[:,0]>.4))
        return R
    def shell(s):
        c,sh=s.c,s.sh;sh.mark(lambda p:smax(np.hypot(p[:,2]-ZF,p[:,1]-HUB)-c.Ra,.5-p[:,0]),HOLE);sh.mark(lambda p:smax(ZF-p[:,2],p[:,1]-1.02),HOLE);sh.mark(lambda p:p[:,1]-c.base-.006,HOLE);sh.mark(lambda p:ZB-.03-p[:,2],HOLE,lambda q,n:n[:,2]>.6);sh.keep(sh.L!=HOLE);sh.L[:]=PAINT
        s.reg=s.phis()
        for lab,phi,wh in s.reg:sh.mark(phi,lab,wh)
        sh.finish()
    def lods(s):
        sh=s.sh;a=simplify(sh.V,sh.N,sh.F,sh.L,s.o.get('tris',(2100,800)),maxlens=[.15,.4],nw=.0006);F,L=a[1][0],a[1][1].copy();L=np.select([(L==SID),(L==LOW)],[PLA,GRL],L);s.L=a+simplify(sh.V,sh.N,F,L,(300,110),maxlens=[1.2,4.],nw=.0002);s.info=[len(q[0]) for q in s.L]
    def chart_of(s):
        k=(1024-6*PAD)/4.94;w,h,d=int(2.42*k),int((s.top-.22)*k),int(1.27*k);t=s.top+.01;q=PAD
        s.ch=dict(S=(q,q,-4.42,t,k),F=(w+3*q,q,0.,t,k),R=(w+d+5*q,q,0.,t,k),T=(q,h+3*q,-4.42,0.,k),size=dict(S=(w,h),F=(d,h),R=(d,h),T=(w,min(d,1020-h-4*q))));s.ry0=dict(S=.03,T=1.2,F=-3.0,R=-3.0,far=2.8)
    def seam(s,P,N):
        c=s.c;d=np.full(len(P),1.);cd=dict(S=(P[:,[2,1]],N[:,0]>.35),T=(np.stack([np.abs(P[:,0]),P[:,2]],1),N[:,1]>.35),F=(np.stack([c.u(P,0),P[:,1]],1),P[:,2]<-3.3))
        for q in s.o.get('seams',[]):
            co,m=cd[q[0]];L=ring(q[1],q[3] if len(q)>3 else .05) if len(q)>2 and q[2] else A(q[1],float)
            if m.any():d[m]=np.minimum(d[m],segd(co[m],L,len(q)>2 and bool(q[2])))
        g=np.full(len(P),1.);inside=np.zeros(len(P),bool)
        for lab,phi,wh in s.reg:
            m=wh(P,N)
            if lab in(HEAD,PLA):d[m]=np.minimum(d[m],np.maximum(np.abs(phi(P[m]))-(.0022 if lab==HEAD else 0),0))
            if lab in(GLS,GSD):v=np.full(len(P),1.);v[m]=phi(P[m]);k=v<0;g[k]=-v[k];inside|=k
        return np.where(inside,g,d)
    def lamps(s):
        o=s.o;o.setdefault('tail',dict(box=(0,1,0,1),tile=0));Light.lamps(s)
    def arch(s):
        c,k=s.c,s.k;dk=hexc('0d0e0f',PLAS);th=np.linspace(-.36,np.pi*.93,21);z=ZF+np.cos(np.pi-th)*c.Ra;y=HUB+np.sin(th)*c.Ra;X_=np.full(21,c.W+.004);m=np.stack([0*z,-np.sin(th),-np.cos(np.pi-th)],1)
        def ring_(r0,r1,x0,x1,col,sf='car_trim',nn=None,lod='012'):
            P=[np.stack([np.full(21,x),HUB+np.sin(th)*r,ZF+np.cos(np.pi-th)*r],1) for r,x in((r0,x0),(r1,x1))];k.add(sf,np.concatenate(P),np.tile(m if nn is None else np.tile(nn,(21,1)),(2,1)),grid(2,21),col,None,None,lod)
        ring_(c.Ra,c.Ra,c.W+.012,c.W-.46,dk);ring_(c.Ra,c.Ra+.055,c.W+.014,c.W+.010,hexc(s.o.get('archc','1a1c1e'),PLAS),nn=X);ring_(c.Ra+.055,c.Ra+.060,c.W+.010,c.W-.02,hexc('1a1c1e',PLAS),nn=X)
        k.quad('car_trim',[(c.W-.46,.28,ZF-c.Ra),(c.W-.46,.28,ZF+c.Ra),(c.W-.46,1.1,ZF+c.Ra),(c.W-.46,1.1,ZF-c.Ra)],X,hexc('060607',PLAS),lod='012')
        # задняя стенка кабины, гофр
        k.quad('car_trim',[(0,1.02,ZB+.0),(c.W-.06,1.02,ZB),(c.W-.08,min(s.top-.35,2.9),ZB),(0,min(s.top-.35,2.9),ZB)],Z3,hexc('2a2c2e',PLAS),lod='012')
    def cabin(s):
        o,c,k,w=s.o,s.c,s.k,s.w;yw=o.get('yw',2.0);dk=hexc('17181a',CLOTH);be=hexc('3d3b37',CLOTH);W=c.W;zi=-3.95+max(0.,float(c.rf(1.6))-.28)*1.35;yc=min(3.,s.top-.24);xc=float(c.side(-3.,yc))-.06
        k.quad('car_trim',[(0,1.25,-2.30),(W-.07,1.25,-2.30),(xc,yc,-2.30),(0,yc,-2.30)],-Z3,be,lod='012');k.quad('car_trim',[(W-.07,1.25,zi),(W-.07,1.25,-2.30),(W-.06,yw-.03,-2.30),(W-.06,yw-.03,zi)],-X,dk,lod='01')
        k.poly('car_trim',[(0,1.27,-4.1),(W-.45,1.27,-4.1),(W-.07,1.27,zi),(W-.07,1.27,-2.30),(0,1.27,-2.30)],Y,dk,lod='012');k.quad('car_trim',[(0,yc,float(c.front(0,yc))+.12),(xc-.10,yc,float(c.front(xc-.1,yc))+.16),(xc,yc,-2.30),(0,yc,-2.30)],-Y,be,lod='01')
        zf=float(c.front(0,yw-.12));k.pod('car_trim',(.46,yw-.24,zf+.38),(o.get('dash',.54),.20,.27),dk,.45,12,5,lod='01');k.chip('car_trim',(.52,yw-.03,zf+.18),(1.0,.05,.22),dk,.02,lod='0')
        seat(k,.60,-2.95,1.54,.54,hexc(o.get('seat','2b2d31'),CLOTH));person(w,-.60,-2.92,1.58,o.get('shirt','3a5068'),drive=True);helm(w,-.60,-3.46,1.98,.225,.72)
        k.pod('car_trim',(.80,min(2.66,yc-.3),-2.42),(.36,.05,.10),be,.5,8,3,lod='0') # спальник
    def extras(s):
        o,c,k,w=s.o,s.c,s.k,s.w;gl=hexc('0b0c0e',GLOSS);pl=hexc('111214',PLAS);ex=o['ex'];z=(0,0,0,0);W=c.W
        # козырёк
        if 'visor' in ex:
            y,dep,drop,col,um=ex['visor'];u=np.linspace(0,um,8);P,n=c.at(0,u,y);n2=norm(n*A([1,0,1]));r0=P+Y*.03+n2*.010;r1=P+n2*dep-Y*drop*.26;r2=P+n2*(dep+.022)-Y*drop
            k.sheet('car_trim' if col else 'car_paint',[r0,r1,r2],hexc(col,GLOSS) if col else z,(0,.7,-.7),uv2=None if col else NOMAP,lod='012');k.sheet('car_trim',[r2,r1-Y*.012+Z3*.012,r0-Y*.03],gl,(0,-1,.4),lod='01')
        if 'sign' in ex: # название белым по чёрному: на грани козырька или на панели над стеклом
            nm,h,ys_=ex['sign'];x0,x1,yy=NAME[nm];hw=h*(x1-x0)/92*.5;x=np.linspace(-hw,hw,13);sg=np.where(x<0,-1.,1.);y=ex['visor'][0] if ys_ is None else ys_;P,n=c.at(0,np.abs(x),y);P=P*np.stack([sg,sg*sg,sg*sg],1);n=n*np.stack([sg,sg*sg,sg*sg],1);P[:,0]=x;n2=norm(n*A([1,0,1]))
            if ys_ is None:dep,drop=ex['visor'][1:3];a=P+n2*dep-Y*drop*.26;b=P+n2*(dep+.022)-Y*drop;m=(a+b)*.5+n2*.005;e=norm(a-b)*h*.5
            else:m=P+n*.004;e=np.tile(norm(np.cross(np.cross(n[6],Y),n[6]))*h*.5,(13,1));e=e*np.sign(e[:,1:2])
            T=[[(( x0+(x1-x0)*(1-(q+hw)/(2*hw)))/2048,(yy+46*k)/1024) for q in x] for k in(-1,1)];w.sheet('car_trim',[m+e,m-e],hexc('ececea',ATLAS),-Z3,T,lod='012')
        # зеркала: корпус на двух кронштейнах или камера
        if ex.get('cam'):
            y=ex.get('ycam',2.92);(p,),_=c.on_side(-3.62,y);k.pod('car_paint',p+A([.17,0,-.03]),(.25,.045,.075),z,.6,12,5,rot(Y,-.25),'01',NOMAP);k.pod('car_trim',p+A([.36,-.01,.05]),(.055,.040,.05),gl,.7,8,5,lod='01')
        else:
            ym,h=ex.get('mirror',(2.42,.40));mz=-4.08;xm=W+.185;hood=ex.get('mcol')
            for yy,s1 in((ym+h+.02,.06),(ym-h-.04,-.03)):k.rod('car_trim',[(W-.05,yy+s1,-3.96),(xm-.06,yy+s1*1.2,mz),(xm-.005,yy-np.sign(s1)*.08,mz)],.021,pl,7,'01')
            R=rot(Y,-.12);k.pod('car_trim' if not hood else 'car_paint',(xm,ym,mz),(.118,h,.085),pl if not hood else z,.36,14,8,R,'012',None if not hood else NOMAP);mc=A([xm,ym,mz])+R@A([0,0,.080]);k.chip('car_trim',mc,(.205,h*1.84,.016),gl,.006,R,lod='01')
            for a,b in((.22*h,.60*h),(-.66*h,.24*h)):k.quad('car_trim',[mc+R@A(q) for q in((-.092,a-b,.0095),(.092,a-b,.0095),(.092,a+b,.0095),(-.092,a+b,.0095))],R@Z3,hexc('9fa8ae',CHROME),lod='01')
            k.pod('car_trim',(W+.05,ym+h+.12,-3.72),(.12,.085,.10),pl,.5,8,5,lod='0')
        # дворники, ручка двери, поручень
        yw=o.get('yw',2.0)
        for a,b in((.82,.10),(-.06,-.78)):
            P,n=c.at(0,np.linspace(abs(a),abs(b),5) if a*b>0 else np.linspace(a,b,5),np.linspace(yw+.07,yw+.13,5));P[:,0]=np.linspace(a,b,5);w.sweep('car_trim',P,n*A([np.sign(a)*np.sign(max(abs(a),1e-3)),1,1]),.014,.020,pl,lod='01',sink=-.004);w.rod('car_trim',[P[0]-Y*.12-Z3*.02,P[0]*.55+P[-1]*.45-Z3*.03],[.013,.008],pl,5,'0')
        zh,yh=ex.get('handle',(-2.62,1.62));(p,),(n,)=c.on_side(zh,yh);k.chip('car_trim',p+X*.012,(.030,.050,.22),gl,.010,lod='01');k.box('car_paint',p+X*.002,(.012,.085,.27),z,skip='x-',uv2=NOMAP,lod='0')
        k.rod('car_trim',[(W-.01,1.30,-2.44),(W+.045,1.36,-2.44),(W+.045,2.30,-2.44),(W-.01,2.37,-2.44)],.014,pl,6,'01')
        if 'rack' in ex: # хромовые дуги, рожки, маячки на крыше
            y,zr=ex['rack'];w.rod('car_trim',[(-W+.12,y,zr),(-W+.20,y+.10,zr-.02),(W-.20,y+.10,zr-.02),(W-.12,y,zr)],.024,hexc(*CR),8,'01')
            for x in(-.72,-.30,.30,.72):w.pod('car_trim',(x,y+.18,zr-.04),(.085,.085,.05),hexc('191b1d',PLAS),.8,10,6,lod='01');w.lathe('car_head',(x,y+.18,zr-.09),-Z3,[[.004,0,0],[0,.07,1.]],12,hexc('ffffff',.5),None,'01')
        for x,yy,zz in ex.get('beacon',[]):w.lathe('car_trim',(x,yy,zz),Y,[[.13,0,0],[.12,.05,0],[.03,.062,0],[0,.07,0]],12,hexc('c8691a',GLOSS),None,'01')
        for x,yy in ex.get('mark',[]): # габариты над лобовым
            (p,),(n,)=c.at(0,x,yy);R=np.stack([norm(np.cross(Y,n)),Y,n],1);k.chip('car_head',p+n*.006,(.14,.036,.022),hexc('ffffff',.7),.008,R,None,'01')
        for f in ex.get('fog',[]):
            (p,),(n,)=c.at(0,f[0],f[1]);ax=norm(n*A([.8,0,1]));k.lathe('car_head',p-ax*.004,ax,[[.010,0,0],[.004,f[2]*.7,.7],[-.004,f[2],1.]],16,hexc('ffffff',.4),None,'01');k.lathe('car_trim',p,ax,[[-.012,f[2]],[.012,f[2]*1.08],[.010,f[2]*1.2],[-.02,f[2]*1.26]],16,hexc('303336',GLOSS),None,'0')
        for q in ex.get('strips',[]):
            P,n=c.at(0,A([a[0] for a in q[0]]),A([a[1] for a in q[0]]));k.sweep('car_trim',P,n,q[1],q[2],hexc(*q[3]),lod='01')
        (p,),(n,)=c.at(0,0,ex['plate']);w.chip('car_trim',p+n*.001,(.60,.165,.016),gl,.010,rot(X,np.arctan2(-n[1],-n[2])),lod='012')
        for x in ex.get('tow',[]):
            (q,),(m_,)=c.at(0,x[0],x[1]);k.chip('car_trim',q+m_*.002,(.105,.085,.012),hexc('0a0b0c',GLOSS),.008,lod='01');k.lathe('car_trim',q+m_*.010,-Z3,[[.0,.022],[.012,.030],[.0,.038]],10,hexc('6a6d70',STEEL),None,'0')
        plate(w,p+n*.012,False,o.get('num',2),rot(X,np.arctan2(-n[1],-n[2])))
        y,r=ex['emb'];(p,),(n,)=c.at(0,0,y);emblem(w,p+n*.004,n,o.get('mark',0),r)
        # юбки за кабиной и боковые обтекатели
        t=s.top;ys=np.linspace(1.10,ex.get('ext',t-.30),7);G_=[]
        for y in ys:x=float(c.side(-2.1,y));G_.append([(x+e,y,zz) for zz,e in((-2.07,-.006),(-1.98,.004),(-1.86,.0),(-1.80,-.02))])
        k.sheet('car_paint',G_,z,X,uv2=NOMAP,lod='012');k.sheet('car_trim',A(G_)-A([.03,0,0]),pl,-X,lod='01')
        for f in ex.get('more',[]):f(s)
    def parts(s):
        R={};R['bumper']=s.piece(lambda p:smax(p[:,2]+3.98,p[:,1]-.70));R['grille']=s.piece(None,True,.03,[GRL]);R['lamp']=s.piece(None,False,.08,[HEAD],120)
        k=Kit();truck_wheel(k,(0,0,0),.315,0);loose(k);R['wheel']=(k,A([1.075,HUB,ZF]))
        k=Kit();k.pod('car_trim',(0,0,0),(.118,.40,.085),hexc('111214',PLAS),.36,12,6,lod='0');k.quad('car_trim',[(-.09,-.36,.088),(.09,-.36,.088),(.09,.36,.088),(-.09,.36,.088)],Z3,hexc('9fa8ae',CHROME),lod='0');k.rod('car_trim',[(0,.38,0),(-.08,.46,.02),(-.20,.46,.04)],.02,hexc('111214',PLAS),6,'0');R['mirror']=(k,A([1.43,2.42,-4.08]))
        k=Kit();z=[[(x,y,.02+.02*np.sin(y*3+x*4)) for x in np.linspace(-.58,.58,6)] for y in np.linspace(-1.27,1.27,10)];k.sheet('car_paint',z,hexc('a9adab',1.),Z3,uv2=NOMAP,lod='0');k.sheet('car_trim',A(z)-A([0,0,.03]),hexc('8b8f92',ALLOY),-Z3,lod='0')
        for x in(-.38,.30):k.rod('car_trim',[(x,-1.3,.06),(x,1.3,.06)],.0145,hexc('9da1a3',ALLOY),6,'0')
        R['door']=(k,A([.58,2.52,Z1_]));return {n:v for n,v in R.items() if v is not None}
    def meta(s):
        L=lambda p:[round(float(v),4) for v in p];m=s.o['head']['mods'][0];h,_=s.c.at(0,m[0],m[1]);tu=s.o['head'].get('turn',(1.1,m[1]));f,_=s.c.at(0,tu[0],tu[1]);return dict(zf=ZF,zr=ZR,r=.505,belt=2.0,head=L(h[0]),turn=L(f[0]))
NAME=dict(NORDVIK=(18,552,512),TRANSVELA=(1042,1714,512),KORNAU=(18,520,640),ALPENZUG=(1038,1646,640),VESTERLINE=(18,708,768),MARAMAR=(1042,1618,768)) # места в car_atlas.png
def deflector(y0,y1,z0,w=1.02,name=None):
    """отдельный козырёк-обтекатель на крыше"""
    def f(s):
        G_=[]
        for t in np.linspace(0,1,7):
            y=y0+(y1-y0)*(1-(1-t)**1.7);zz=z0+(-2.12-z0)*t**.9;G_.append([(x,y-.10*(x/w)**4*(1-.4*t),zz+.10*(x/w)**2*(1-t)) for x in np.linspace(0,w,7)])
        G_=A(G_);s.k.sheet('car_paint',G_,(0,0,0,0),(0,1,-1),uv2=NOMAP,lod='012');s.k.sheet('car_trim',G_[::-1]*A([1,1,1])-A([0,.02,-.02]),hexc('1a1b1d',PLAS),(0,-1,1),lod='01')
        dn=norm(np.cross(G_[1:,1]-G_[1:,0],G_[1:,0]-G_[:-1,0]));dn=np.r_[dn[:1],dn];dn=dn*np.sign(dn[:,1:2]);cr=lambda t:A([[np.interp(t,np.linspace(0,1,7),G_[:,j,q]) for q in range(3)] for j in range(7)]);nt=lambda t:norm(A([np.interp(t,np.linspace(0,1,7),dn[:,q]) for q in range(3)]))
        bl=hexc('0d0e10',GLOSS)
        s.k.sheet('car_trim',[cr(0)-A([0,.012,.018]),cr(0)+nt(0)*.022-A([0,0,.012]),cr(.045)+nt(.03)*.012],hexc('141517',PLAS),(0,.5,-1),lod='012') # нижний уплотнитель
        s.k.sheet('car_trim',[cr(.955)+nt(.95)*.006,cr(1.)+nt(1.)*.030,cr(1.)+nt(1.)*.004+A([0,-.03,.03])],hexc('141517',PLAS),(0,.6,-1),lod='012') # задняя кромка-спойлер
        s.k.sheet('car_trim',[cr(.215)+nt(.21)*.003,cr(.222)+nt(.22)*.003],hexc('050506',PLAS),nt(.22),lod='01')
        if name:
            s.k.sheet('car_trim',[cr(t)+nt(t)*.005 for t in(.33,.42,.51,.60,.69,.78)],bl,nt(.55),lod='012')
            x0,x1,yy=NAME[name];h_=float(np.linalg.norm(cr(.70)[0]-cr(.41)[0]));hw=min(h_*(x1-x0)/92*.5,.86);sc=hw/(h_*(x1-x0)/92*.5);R_=[];T=[];xs=np.linspace(-hw,hw,13)
            for t in np.linspace(.555+.145*sc,.555-.145*sc,5):
                r_=cr(t)+nt(t)*.011;R_.append(np.stack([xs]+[np.interp(np.abs(xs),r_[:,0],r_[:,q]) for q in(1,2)],1));T.append([((x0+(x1-x0)*(1-(q+hw)/(2*hw)))/2048,(yy+46*(-(t-.555)/(.145*sc)))/1024) for q in xs])
            s.w.sheet('car_trim',R_,hexc('ececea',ATLAS),nt(.55),T,lod='012')
        e=G_[:,-1];s.k.sheet('car_paint',[[p,(p[0]+.01,y0-.05,p[2]+.02)] for p in e],(0,0,0,0),X,uv2=NOMAP,lod='012')
    return f
C={}
STEP=lambda z0=-3.94,z1=-3.60,y0=.42,y1=1.16:(SID,[(z0+.02,y0),(z1,y0),(z1,y1),(z0,y1)],.03)
DOOR=[(-3.97,1.21),(-2.40,1.21),(-2.40,2.98),(-3.86,2.98)]
# ---- А: высокая магистральная, крыша со спойлером, чёрная трапеция решётки
C['cab_a']=dict(mark=0,num=2,iF=(.28,.10,.34,.035,.42,.005,.60,.0,.86,.0,.94,.012,1.3,.032,1.7,.050,1.93,.080,2.4,.165,2.9,.275,3.1,.350,3.4,.55,3.65,.83,3.85,1.18),iS=(.28,.03,.40,.0,1.9,.0,2.0,.006,2.5,.022,2.95,.050,3.3,.100,3.6,.165,3.9,.27),rf=(.3,.26,1.2,.30,2.0,.26,3.0,.30,3.8,.34),roof=(-4.3,3.89,-3.2,3.90,-2.5,3.89,-2.0,3.86),
 front=lambda s,a,y:-.028*ss(.28,.34,y)*ss(.88,.82,y),side=lambda s,z,y:-.012*ss(1.28,1.34,y)*ss(1.62,1.45,y)*ss(-4.0,-3.8,z),
 front_regions=[(GLO,[(.74,3.14),(1.13,3.10),(1.165,1.93),(-1.165,1.93),(-1.13,3.10),(-.74,3.14)],.05),(GLO,[(1.02,2.03),(.82,1.785),(-.82,1.785),(-1.02,2.03)],.04),(GLS,[(1.10,1.99),(1.07,2.93),(-1.07,2.93),(-1.10,1.99)],.08),
  (GRL,[(.80,1.66),(.86,1.58),(.70,.93),(-.70,.93),(-.86,1.58),(-.80,1.66)],.05),(PLA,[(1.5,.70),(1.5,.27),(-1.5,.27),(-1.5,.70)],.01),(LOW,[(.66,.62),(.70,.42),(-.70,.42),(-.66,.62)],.03),(HEAD,[(.79,.840),(.86,.985),(1.22,1.060),(1.35,1.000),(1.29,.790),(1.04,.715),(.83,.745)],.03)],
 side_regions=[(GSD,[(-3.90,1.94),(-3.40,1.94),(-3.16,2.06),(-2.70,2.06),(-2.70,2.88),(-3.72,2.88)],.07),STEP()],
 grilles=[dict(lab=GRL,d=.07,var=1,poly=([(.80,1.66),(.86,1.58),(.70,.93),(-.70,.93),(-.86,1.58),(-.80,1.66)],.05),frame=(.020,.014,B1),bars=[([(0,y),(w,y+.02)],.060,.030,-.010,B1,8) for y,w in((1.00,.70),(1.11,.73),(1.22,.76),(1.33,.79),(1.44,.82),(1.55,.84))]+[([(0,y+.034),(w,y+.054)],.010,.020,-.022,CR,8) for y,w in((1.00,.70),(1.11,.73),(1.22,.76),(1.33,.79),(1.44,.82),(1.55,.84))]),dict(lab=LOW,d=.06,var=0)],
 head=dict(depth=.10,mods=[(.95,.875,.058,'lens'),(1.10,.895,.058,'lens')],drl=[([(1.29,.990),(.90,.955),(.835,.815)],.026),([(.835,.815),(1.03,.755)],.020)],turn=(1.22,.90)),
 seams=[('S',DOOR,1),('F',[(0,1.725),(.98,1.725),(1.12,1.68)]),('F',[(.98,1.735),(.92,.98)]),('S',[(-4.4,3.02),(-2.0,3.02)]),('F',[(0,3.40),(1.4,3.36)]),('S',[(-4.4,3.36),(-2.0,3.44)])],
 ex=dict(visor=(3.07,.16,.21,'0f1012',1.05),sign=('KORNAU',.115,None),tow=[(.60,.665)][:0],mirror=(2.44,.40),plate=.50,emb=(1.875,.072),mark=[(.86,3.30),(.42,3.31)],fog=[(1.10,.52,.048)],strips=[([(.02,1.665),(.30,1.665)],.006,.004,CR)]))
# ---- Б: низкая региональная, круглые фары, хромовые овалы
GB=[(.96,1.74),(1.00,1.62),(.87,.79),(-.87,.79),(-1.00,1.62),(-.96,1.74)];GM=[(.87,1.655),(.905,1.57),(.80,.865),(-.80,.865),(-.905,1.57),(-.87,1.655)]
SL=[(1.00,.80),(1.115,.82),(1.23,.835),(1.345,.85)]
C['cab_b']=dict(mark=4,num=8,yw=1.96,iF=(.28,.09,.34,.03,.44,.004,.70,.0,1.0,.0,1.5,.012,1.9,.045,2.3,.110,2.8,.205,2.95,.27,3.08,.42),iS=(.28,.03,.40,.0,1.9,.0,2.4,.020,2.85,.055,3.05,.12),rf=(.3,.32,1.2,.38,2.0,.34,3.0,.34),roof=(-4.3,3.02,-3.3,3.08,-2.5,3.10,-2.0,3.09),crown=.07,rt=.17,
 front=lambda s,a,y:.012*ss(1.76,1.70,y)*ss(.88,.94,y),side=lambda s,z,y:0*z,
 front_regions=[(GLO,[(1.18,1.88),(1.145,2.88),(-1.145,2.88),(-1.18,1.88)],.12),(GLS,[(1.12,1.95),(1.09,2.80),(-1.09,2.80),(-1.12,1.95)],.10),(GLO,GB,.07),(GRL,GM,.05),(PLA,[(1.6,.735),(1.6,.27),(-1.6,.27),(-1.6,.735)],.01),(LOW,[(.60,.50),(.64,.36),(-.64,.36),(-.60,.50)],.03),(HEAD,[(.915,.80),(.945,1.13),(1.05,1.215),(1.33,1.19),(1.37,.86),(1.24,.715),(1.00,.715)],.06)],
 side_regions=[(GSD,[(-3.88,1.95),(-2.74,1.95),(-2.74,2.76),(-3.70,2.76)],.08),STEP(-3.95,-3.62,.40,1.10)],
 grilles=[dict(lab=GRL,d=.06,var=1,c='1b1d20',poly=(GM,.05),frame=(.018,.014,CR),bars=[([(0,y),(w,y+.015)],.046,.026,-.008,B1,8) for y,w in SL]+[([(0,y+.026),(w,y+.041)],.012,.018,-.022,CR,8) for y,w in SL])]+[dict(lab=LOW,d=.05,var=0)],
 head=dict(depth=.09,mods=[(1.10,1.055,.092,'bowl'),(1.13,.845,.074,'lens')],drl=[([(.945,.80),(.970,1.11),(1.06,1.180),(1.31,1.160)],.024,1)],turn=(1.27,.95)),
 seams=[('S',[(-3.97,1.16),(-2.42,1.16),(-2.42,2.86),(-3.82,2.86)],1),('F',[(0,1.785),(1.02,1.785),(1.10,1.66),(1.05,1.25)]),('F',[(1.02,.76),(1.5,.76)]),('F',[(0,2.97),(1.4,2.97)])],plac='1b1d1f',shirt='c9c4b6',
 ex=dict(visor=(2.915,.15,.19,'0f1012',1.05),sign=('TRANSVELA',.105,None),tow=[(.74,.62)],mirror=(2.36,.38),plate=.60,emb=(1.505,.095),mark=[(.90,2.995),(.45,3.005)],ext=2.7,beacon=[(.62,3.10,-3.42),(-.62,3.10,-3.42)],fog=[(1.03,.50,.058)],more=[deflector(3.09,3.86,-3.30,1.02,'TRANSVELA')]),handle=(-2.60,1.5))
# ---- В: старая угловатая, чёрная решётка во всю ширину, прямоугольные фары в бампере
C['cab_c']=dict(mark=2,num=12,yw=1.98,iF=(.28,.03,.34,.0,.86,.0,.90,.035,1.1,.040,1.8,.050,1.95,.060,2.4,.115,2.92,.175,3.0,.19,3.35,.32,3.55,.42),sF=.010,iS=(.28,.01,.40,.0,1.9,.0,2.4,.012,2.9,.030,3.3,.055,3.6,.09),rf=(.3,.10,.86,.10,1.0,.13,2.0,.13,3.2,.15),roof=(-4.3,3.50,-3.2,3.54,-2.0,3.55),crown=.03,rt=.09,cF=.035,
 side=lambda s,z,y:-.008*(ss(.0,.012,np.abs(((y-1.28)/.17)%1-.5)*.17-.045))*ss(1.24,1.28,y)*ss(1.90,1.84,y)*ss(-2.40,-2.46,z)*ss(-3.95,-3.88,z),
 front_regions=[(GLO,[(1.115,1.94),(1.095,2.96),(-1.095,2.96),(-1.115,1.94)],.06),(GLS,[(1.06,2.00),(1.04,2.90),(-1.04,2.90),(-1.06,2.00)],.05),(GRL,[(1.02,1.84),(1.02,1.02),(-1.02,1.02),(-1.02,1.84)],.03),(PLA,[(1.6,.870),(1.6,.27),(-1.6,.27),(-1.6,.870)],.004),(HEAD,[(.60,.815),(1.13,.815),(1.13,.565),(.60,.565)],.020)],plac='2a2c2f',shirt='b9bec2',
 side_regions=[(GSD,[(-4.02,1.98),(-2.74,1.98),(-2.74,2.88),(-3.90,2.88)],.05),STEP(-4.02,-3.62,.40,1.12)],
 grilles=[dict(lab=GRL,d=.045,var=0,c='1a1b1d',poly=([(1.02,1.84),(1.02,1.02),(-1.02,1.02),(-1.02,1.84)],.03),frame=(.024,.014,AL),bars=[([(0,y),(1.0,y)],.034,.020,-.004,DK,8) for y in(1.10,1.215,1.33,1.445,1.56,1.675,1.78)]+[([(0,1.735),(1.0,1.735)],.012,.016,-.018,CR,8)])],
 head=dict(depth=.075,mods=[(.74,.705,.076,'bowl'),(.955,.705,.076,'bowl')],drl=[([(.625,.592),(1.105,.592)],.022)],turn=(1.20,.67)),
 seams=[('S',[(-4.05,1.18),(-2.42,1.18),(-2.42,2.98),(-3.94,2.98)],1,.03),('F',[(0,.885),(1.4,.885)]),('F',[(0,1.915),(1.1,1.915)]),('F',[(0,3.0),(1.2,3.0)])],
 ex=dict(visor=(3.03,.18,.22,'101113',1.07),sign=('NORDVIK',.115,None),fog=[(.80,.465,.050)],tow=[(.50,.60)],mirror=(2.42,.42),plate=.45,emb=(1.60,.085),mark=[(.90,3.20)],ext=3.0,beacon=[(.70,3.55,-3.2),(-.70,3.55,-3.2)],more=[deflector(3.54,3.92,-3.05,1.0)],
  strips=[([(1.20,.60),(1.20,.78)],.055,.012,('c8691a',GLOSS)),([(x,.350) for x in(0,.2,.4,.6,.8,.95)],.050,.010,('0d0e10',PLAS)),([(x,.872) for x in(0,.2,.4,.6,.8,1.,1.1,1.16,1.22,1.28)],.016,.012,('9a9ea1',ALLOY))]))
# ---- Г: новая обтекаемая, камеры вместо зеркал, низкая шестигранная решётка
GD=[(.80,1.455),(.93,1.300),(.80,1.045),(-.80,1.045),(-.93,1.300),(-.80,1.455)]
C['cab_d']=dict(mark=3,num=3,yw=1.90,iF=(.28,.14,.36,.05,.46,.010,.65,.0,1.2,.0,1.5,.018,1.85,.075,2.3,.185,2.8,.345,3.05,.45,3.3,.60,3.6,.88,3.85,1.35),iS=(.28,.05,.42,.008,.7,.0,1.8,.0,2.3,.012,2.9,.050,3.3,.110,3.6,.185,3.88,.32),rf=(.3,.40,1.0,.46,2.0,.46,3.0,.44,3.8,.42),roof=(-4.3,3.84,-3.2,3.90,-2.5,3.90,-2.0,3.87),cF=.10,crown=.07,rt=.20,dash=.42,
 front=lambda s,a,y:-.016*ss(1.02,1.08,y)*ss(1.42,1.36,y)*ss(.80,.72,a),
 front_regions=[(GLO,[(1.04,3.20),(1.16,2.96),(1.16,1.90),(1.02,1.66),(-1.02,1.66),(-1.16,1.90),(-1.16,2.96),(-1.04,3.20)],.12),(GLS,[(1.10,1.86),(1.06,3.02),(-1.06,3.02),(-1.10,1.86)],.10),(GRL,GD,.045),(PLA,[(1.6,.62),(1.6,.27),(-1.6,.27),(-1.6,.62)],.01),(LOW,[(.72,.82),(.80,.44),(-.80,.44),(-.72,.82)],.05),(HEAD,[(.84,.965),(.85,1.02),(1.14,1.090),(1.40,1.165),(1.42,1.125),(1.24,1.000),(1.04,.955)],.012),(HEAD,[(.98,.80),(1.20,.845),(1.22,.70),(1.02,.66)],.035)],
 side_regions=[(GSD,[(-3.80,1.80),(-3.40,1.82),(-3.16,1.94),(-2.66,1.94),(-2.66,2.90),(-3.56,2.90)],.09),STEP(-3.86,-3.60,.42,1.02)],
 grilles=[dict(lab=GRL,d=.06,var=3,c='1b1d20',poly=(GD,.045),frame=(.022,.014,B1),bars=[([(0,y),(w,y)],.038,.024,-.006,SAT,8) for y,w in((1.125,.83),(1.21,.87),(1.295,.915),(1.38,.85))]),dict(lab=LOW,d=.07,var=1,poly=([(.72,.82),(.80,.44),(-.80,.44),(-.72,.82)],.05),frame=(.018,.012,B1),bars=[([(0,y),(w,y)],.030,.022,-.004,B1,8) for y,w in((.545,.77),(.63,.75),(.715,.73))])],
 head=dict(depth=.075,mods=[(1.05,.755,.036,'box'),(1.155,.772,.036,'box')],drl=[([(.87,.992),(1.10,1.02),(1.38,1.135)],.026)],turn=(1.30,1.09)),
 seams=[('S',[(-3.80,1.10),(-2.40,1.10),(-2.40,3.0),(-3.62,3.0)],1),('F',[(0,1.52),(.90,1.52),(1.05,1.30),(.98,1.08)]),('F',[(0,.90),(1.0,.90)]),('F',[(0,3.34),(1.3,3.30)]),('S',[(-4.3,3.10),(-2.0,3.10)])],
 ex=dict(cam=1,ycam=2.98,sign=('ALPENZUG',.100,3.105),fog=[(1.10,.50,.050)],plate=.60,emb=(1.755,.070),mark=[(.80,3.42)],handle=(-2.60,1.52)))
# ---------- шасси тягача ----------
def chassis(k,w,skirt=True,tank='9a9ea1',top=1.05):
    pl=hexc('111214',PLAS);st=hexc('33363a',STEEL);z=(0,0,0,0)
    if skirt:
        G_=[]
        for y,x in((.34,1.175),(.40,1.215),(.58,1.232),(.66,1.232),(.68,1.222),(.70,1.232),(.98,1.236),(top,1.205)):G_.append([(x-(.03 if zz>-.30 else 0),y,zz) for zz in np.linspace(-2.28,-.28,9)])
        k.sheet('car_paint',G_,z,X,uv2=NOMAP,lod='012');k.quad('car_trim',[(.42,top,-2.28),(1.205,top,-2.28),(1.205,top,-.28),(.42,top,-.28)],Y,hexc('7d8184',ALLOY),lod='012')
    else:
        k.pod('car_trim',(.90,.72,-1.30),(.31,.31,.56),hexc(tank,ALLOY),.42,14,10,lod='01');k.chip('car_trim',(.90,.72,-1.30),(.6,.6,1.1),hexc(tank,ALLOY),.12,lod='23')
        for zz in(-1.62,-.98):k.lathe('car_trim',(.90,.72,zz),Z3,[[.02,.315],[-.02,.315]],20,hexc('2a2c2e',PLAS),lod='0')
        k.lathe('car_trim',(1.0,1.03,-1.05),Y,[[.03,0],[.03,.05],[0,.055]],12,hexc('1c1d1f',PLAS),lod='0')
        k.chip('car_trim',(.95,.70,-2.02),(.42,.50,.34),hexc('2b2e31',PLAS),.04,lod='012');k.chip('car_trim',(.95,.72,-.52),(.40,.46,.30),hexc('75797c',ALLOY),.03,lod='01')
    if skirt:k.sheet('car_trim',[[(x-.03,y,zz) for zz in np.linspace(-2.28,-.28,4)] for y,x in((.34,1.175),(.62,1.23),(top,1.205))],hexc('1a1b1d',PLAS),-X,lod='01')
    # низ тягача: пол кабины, двигатель, коробка, карданный вал, мосты, поперечины
    ir=hexc('2b2c2d',STEEL);k.quad('car_trim',[(0,1.0,-4.22),(1.02,1.0,-4.10),(1.17,1.0,-3.6),(1.17,1.0,-2.06)],-Y,pl,lod='01');k.quad('car_trim',[(0,1.0,-4.22),(1.17,1.0,-2.06),(0,1.0,-2.06),(0,1.0,-2.5)],-Y,pl,lod='01')
    w.chip('car_trim',(0,.78,-3.25),(.72,.50,1.35),ir,.05,lod='01');w.chip('car_trim',(0,.44,-3.35),(.46,.20,.90),hexc('3a3b3c',STEEL),.05,lod='0');w.pod('car_trim',(0,.72,-2.15),(.24,.24,.46),ir,.6,10,5,lod='01');w.rod('car_trim',[(0,.68,-1.72),(0,.58,.10)],.055,ir,8,'01');w.pod('car_trim',(0,HUB+.03,.42),(.25,.25,.30),ir,.8,10,6,lod='01')
    w.chip('car_trim',(0,.42,-2.95),(1.75,.12,.14),ir,.03,lod='01');w.rod('car_trim',[(-.9,HUB,ZR),(.9,HUB,ZR)],.085,ir,8,'01');w.rod('car_trim',[(.30,.62,-2.62),(.62,.55,-2.35),(.66,.52,-1.15)],.06,hexc('4a4742',STEEL),8,'01')
    for zz in(-1.7,-.75,.0,.95):w.box('car_trim',(0,.82,zz),(.80,.16,.08),st,skip='x+x-',lod='01')
    for sx in(-1,1):w.lathe('car_trim',(sx*.18,.52,-.55),Z3,[[.32,0],[.32,.12],[-.32,.12],[-.32,0]],12,hexc('55585a',STEEL),None,'0')
    k.box('car_trim',(.42,.80,-1.35),(.10,.26,5.2),st,lod='012');k.quad('car_trim',[(0,.95,-2.3),(1.1,.95,-2.3),(1.1,.95,-1.9),(0,.95,-1.9)],Y,pl,lod='012')
    k.lathe('car_trim',(.93,HUB,ZR),X,[[.31,.560],[.318,.588],[-.31,.588]],16,pl,None,'012',a0=.12,a1=np.pi-.12);k.lathe('car_trim',(1.245,HUB,ZR),X,[[.0,.588],[.0,.545]],16,pl,None,'01',a0=.12,a1=np.pi-.12)
    k.box('car_trim',(.24,1.10,.42),(.48,.07,.80),hexc('232426',STEEL),lod='012');truck_wheel(k,(1.077,HUB,ZR),.315,1)
    for x,cc in((.12,'7d1812'),(.24,'8f7a14'),(.36,'151617')):
        t=np.linspace(0,1,22);w.rod('car_trim',np.stack([x+.035*np.sin(t*75),1.50-.36*np.sin(t*np.pi)+.035*np.cos(t*75),-2.02+(Z0_+2.02)*t],1),.009,hexc(cc,PLAS),4,'0');w.rod('car_trim',np.stack([x+0*t[::7],1.50-.36*np.sin(t[::7]*np.pi),-2.02+(Z0_+2.02)*t[::7]],1),.014,hexc(cc,PLAS),4,'1')
# ---------- полуприцепы ----------
def running(k,w,kind,axles=(3.35,4.66,5.97),fend=True,guard=True,num=0,rear=7.50,x0=1.24,floor=1.13):
    """ходовая: рама, оси, опоры, боковая защита, брызговики, фонари"""
    st=hexc('3a3d40',STEEL);al=hexc('a3a7aa',ALLOY);pl=hexc('111214',PLAS)
    k.box('car_trim',(.50,1.00,3.0),(.13,.26,8.6),st,lod='012');k.quad('car_trim',[(0,floor,Z0_),(x0,floor,Z0_),(x0,floor,rear),(0,floor,rear)],-Y,hexc('1b1d1f',STEEL),lod='012')
    for z in axles:
        truck_wheel(k,(1.045,HUB,z),.375,2);k.box('car_trim',(.45,HUB,z),(.9,.13,.13),hexc('28292b',STEEL),skip='x+x-',lod='01');k.box('car_trim',(.62,.74,z-.12),(.12,.30,.40),hexc('242628',STEEL),lod='0');k.lathe('car_trim',(.62,.62,z+.22),Y,[[.17,.0],[.15,.10],[-.10,.11],[-.13,0]],12,hexc('15161a',RUB),None,'0')
        if fend:k.lathe('car_trim',(1.03,HUB,z),X,[[.20,.560],[.205,.578],[-.20,.578]],12,pl,None,'012',a0=.55,a1=np.pi-.55)
    for z in np.arange(-1.1,7.4,1.05):w.box('car_trim',(0,floor-.06,z),(2.3 if x0>1 else 1.1,.10,.07),st,skip='x+x-y+',lod='01')
    for z in(2.35,2.62):w.lathe('car_trim',(0,.74,z),X,[[.38,0],[.38,.12],[-.38,.12],[-.38,0]],12,hexc('6a6d70',STEEL),None,'01')
    k.box('car_trim',(.80,.70,1.36),(.12,.86,.12),st,lod='01');k.box('car_trim',(.80,.27,1.36),(.24,.03,.20),st,lod='01');k.rod('car_trim',[(.80,.62,1.42),(1.14,.62,1.42),(1.14,.55,1.42)],.012,al,5,'0')
    if guard:
        for y in(.60,.88):k.chip('car_trim',(1.205,y,2.16),(.030,.115,1.20),al,.008,lod='012')
        for z in(1.68,2.64):k.box('car_trim',(1.17,.86,z),(.04,.60,.06),st,lod='0')
    # брызговики с надписью
    z=axles[-1]+.65;k.quad('car_trim',[(.86,.16,z),(1.235,.16,z),(1.235,.92,z-.04),(.86,.92,z-.04)],Z3,hexc('8a8a86',ATLAS),[(.4452,.99),(.6152,.99),(.6152,.895),(.4452,.895)],lod='012');k.quad('car_trim',[(.86,.16,z-.02),(1.235,.16,z-.02),(1.235,.92,z-.05),(.86,.92,z-.05)],-Z3,pl,lod='01')
    # задний бампер
    zb=rear;k.box('car_trim',(.55,.80,zb-.10),(.09,.62,.10),st,lod='01');k.chip('car_trim',(.985,.668,zb+.048),(.45,.155,.04),pl,.010,lod='012')
    k.quad('car_tail',[(.775,.600,zb+.071),(1.195,.600,zb+.071),(1.195,.736,zb+.071),(.775,.736,zb+.071)],Z3,hexc('ffffff',.6),[(0,1),(1,1),(1,0),(0,0)],(.42,.136))
    k.quad('car_tail',[(1.247,.655,zb+.02),(1.247,.655,zb-.05),(1.247,.685,zb-.05),(1.247,.685,zb+.02)],X,hexc('ffffff',.8),uv2=(.07,.03),lod='01')
    for z in(-.9,1.2,3.9,6.6):k.box('car_tail',(1.258,1.075,z),(.018,.032,.10),hexc('ffffff',.7),skip='x-',uv2=(.10,.03),lod='01')
    w.chip('car_trim',(0,.665,zb),(2.44,.175,.10),hexc('c3c6c6',ALLOY),.018,lod='012');w.chip('car_trim',(0,.475,zb-.03),(2.42,.105,.10),hexc('9a9ea1',ALLOY),.014,lod='012');plate(w,(0,.668,zb+.056),True,num)
    # катафоты и красно-белая лента на бампере
    for x in(.35,.62):k.box('car_tail',(x,.475,zb+.022),(.16,.050,.006),hexc('ffffff',0.),skip='z-',lod='01')
def doors(k,c,al,wide,y0,y1,dirt=1.):
    """задний портал с частой сеткой под смятие: створки, штанги, петли, светоотражающий контур (половина)"""
    z=Z1_;h=y1-y0;ym=(y0+y1)*.5;xs_=np.linspace(.004,wide-.002,8);ys=np.linspace(y0,y1,14)
    G_=[[(x,y,z+.017) for x in xs_] for y in ys];k.sheet('car_paint',G_,c,Z3,uv2=NOMAP,lod='01');k.quad('car_paint',[(.004,y0,z+.017),(wide,y0,z+.017),(wide,y1,z+.017),(.004,y1,z+.017)],Z3,c,uv2=NOMAP,lod='23')
    rd=hexc('9da1a3',ALLOY);e=z+.045
    for x in(.17,wide-.30):
        k.rod('car_trim',[(x,y,e) for y in np.linspace(y0-.03,y1+.03,9)],.0145,rd,6,'01')
        for y in(y0+.03,y0+.62,ym+.25,y1-.03):k.box('car_trim',(x,y,z+.030),(.085,.05,.034),rd,skip='z-',lod='01')
        g=1 if x<.3 else -1;k.box('car_trim',(x+.15*g,y0+.52,e+.012),(.32,.030,.014),rd,skip='x+x-z-',lod='01');k.box('car_trim',(x+.27*g,y0+.52,z+.032),(.06,.12,.036),hexc('77797b',STEEL),skip='z-',lod='0')
    for i in range(4):k.box('car_trim',(wide-.005,y0+.18+(h-.36)*i/3,z+.022),(.10,.085,.030),al,skip='z-',lod='01')
    k.box('car_trim',(.012,ym,z+.018),(.024,h,.014),hexc('0d0e0f',PLAS),skip='x-z-',lod='012')
    t=hexc('a81a12',RETRO);f=z+.0215;x1=wide-.075
    for a,b,u,v in((.06,y1-.075,x1,y1-.025),(.06,y0+.025,x1,y0+.075),(x1-.05,y0+.075,x1,y1-.075)):k.quad('car_trim',[(a,b,f),(u,b,f),(u,v,f),(a,v,f)],Z3,t,[(a,b),(u,b),(u,v),(a,v)],lod='012')
    for a,b,cc,q in((.078,.300,'b01c10',.004),(.052,.274,'d9a514',.008)):
        o=A([wide-.205,y0+.70,f+q]);k.quad('car_trim',[o+A(r) for r in((-a,-b,0),(a,-b,0),(a,b,0),(-a,b,0))],Z3,hexc(cc,RETRO),[(0,0),(2*a,0),(2*a,2*b),(0,2*b)],lod='012')
def stickers(w,y):
    f=Z1_+.026;c=hexc('e9e9e4',ATLAS);q=lambda x,h,u,v:w.quad('car_trim',[(x[0],y+h[0],f),(x[1],y+h[0],f),(x[1],y+h[1],f),(x[0],y+h[1],f)],Z3,c,[(u[0]/2048,v[1]/1024),(u[1]/2048,v[1]/1024),(u[1]/2048,v[0]/1024),(u[0]/2048,v[0]/1024)],lod='01');q((-.98,-.74),(0,.25),(258,444),(840,1024));q((.40,.62),(.02,.25),(650,830),(840,1024))
def portal(k,al,y0,y1):
    k.chip('car_trim',(1.207,(y0+y1)*.5,Z1_-.035),(.086,y1-y0,.105),al,.014,lod='012');k.box('car_tail',(1.14,y1-.055,Z1_+.024),(.11,.034,.022),hexc('ffffff',.8),skip='z-',uv2=(.11,.034),lod='01')
TENT=(0,1,0,1);MK=(0,1,0,.05)
def tent(k,w,roof='c6c8c4',frame='a9adb0',door='a9adab',num=4):
    al=hexc(frame,ALLOY);ln=Z1_-Z0_;zm=(Z0_+Z1_)*.5;H=2.72;y0=1.14;V=A([0,.08,.40,1.0,1.6,2.2,2.55,H]);n=60;z=np.linspace(Z0_+.05,Z1_-.07,n+1);G_=[];uv=[]
    # полотнище с волной у ремней и прогибом
    for v in V:
        sg=np.cos(z/.60*2*np.pi);G_.append(np.stack([1.266+.011*sg*np.exp(-v*2.0)+.013*np.sin(z*2.1+1.3*np.sin(v))*np.sin(v/H*np.pi),y0+v+0*z,z],1));uv.append(np.stack([z+2.,v+0*z],1))
    G_=A(G_);uv=A(uv);k.sheet('car_tent',G_,TENT,X,uv,(9.,H),'0');k.sheet('car_tent',G_[[0,2,4,7]][:,::4],TENT,X,uv[[0,2,4,7]][:,::4],(9.,H),'1');k.sheet('car_tent',G_[[0,7]][:,::20],TENT,X,uv[[0,7]][:,::20],(9.,H),'23')
    T=[G_[1]+(G_[2]-G_[1])*((q-.08)/.32)+A([.005,0,0]) for q in(.215,.265)];k.sheet('car_trim',A(T)[:,::2],hexc('d8c070',RETRO),X,lod='01')
    for i in range(16):
        zz=.60*(i-2)
        if zz<Z0_+.1 or zz>Z1_-.15:continue
        k.box('car_trim',(1.284,1.20,zz),(.006,.36,.046),hexc('b9bbb6',PLAS),skip='x-y+y-',lod='01');k.chip('car_trim',(1.290,1.215,zz),(.020,.080,.058),hexc('8f9396',ALLOY),.006,lod='0');k.box('car_trim',(1.262,1.075,zz),(.030,.05,.03),hexc('77797b',STEEL),lod='0')
    k.chip('car_trim',(1.225,1.155,zm),(.05,.13,ln),hexc('8b8f92',ALLOY),.010,lod='012');k.quad('car_paint',[(0,1.14,Z0_),(1.245,1.14,Z0_),(1.245,3.89,Z0_),(0,3.90,Z0_)],-Z3,hexc('b9bcbb',1.),uv2=NOMAP);k.chip('car_trim',(1.225,2.52,Z0_+.02),(.075,2.72,.08),al,.018,lod='012')
    zz=np.linspace(Z0_,Z1_,25);R=[];U_=[]
    for x in(1.246,.9,.45,0.):R.append(np.stack([x+0*zz,3.905+.035*(1-x*x/1.55)-(.018*np.abs(np.sin(zz*2.7)) if x<1.2 else 0*zz),zz],1));U_.append(np.stack([zz+2.,1.25-x+0*zz],1))
    k.sheet('car_tent',A(R),hexc(roof,0.),Y,A(U_),(-1.,1.25),'01');k.sheet('car_tent',A(R)[[0,3]][:,[0,24]],hexc(roof,0.),Y,A(U_)[[0,3]][:,[0,24]],(-1.,1.25),'23')
    k.chip('car_trim',(1.232,3.875,zm),(.055,.085,ln),al,.012,lod='012');portal(k,al,1.10,3.92);doors(k,hexc(door,1.),al,1.165,1.24,3.80)
    for y,a,b in((3.865,.115,.105),(1.165,.125,.115)):w.chip('car_trim',(0,y,Z1_-.035),(2.40,a,b),al,.014,lod='012')
    stickers(w,2.62)
def box(k,w,unit=True,col='e6e8e5',stripe=None,num=9):
    """гладкий фургон; с агрегатом рефрижератор"""
    al=hexc('b6babc',ALLOY);wh=hexc(col,1.);y0=1.18;H=2.66;ln=Z1_-Z0_;zm=(Z0_+Z1_)*.5;z=np.linspace(Z0_+.10,Z1_-.06,31);V=A([0,.55,1.1,1.65,2.2,H])
    G_=A([[(1.248,y0+v,q) for q in z] for v in V]);uv=A([[(q+2.,v) for q in z] for v in V]);C_=hexc(col,.5);k.sheet('car_tent',G_,C_,X,uv,(9.,H),'0');k.sheet('car_tent',G_[[0,2,5]][:,::3],C_,X,uv[[0,2,5]][:,::3],(9.,H),'1');k.sheet('car_tent',G_[[0,5]][:,::15],C_,X,uv[[0,5]][:,::15],(9.,H),'23')
    k.quad('car_paint',[(0,3.905,Z0_),(1.20,3.895,Z0_),(1.20,3.895,Z1_),(0,3.905,Z1_)],Y,wh,uv2=NOMAP);k.quad('car_paint',[(0,1.2,Z0_),(1.2,1.2,Z0_),(1.2,3.89,Z0_),(0,3.89,Z0_)],-Z3,wh,uv2=NOMAP)
    k.chip('car_trim',(1.222,3.870,zm),(.060,.085,ln),al,.024,lod='012');k.chip('car_trim',(1.222,2.53,Z0_+.03),(.075,2.70,.09),al,.024,lod='012')
    for y in(1.255,1.34):k.chip('car_trim',(1.255,y,zm),(.016,.045,ln-.1),al,.005,lod='01')
    k.chip('car_trim',(1.225,1.155,zm),(.05,.13,ln),al,.010,lod='012')
    if stripe:
        for y,a,cc in stripe:k.box('car_paint',(1.2495,y,zm),(.003,a,ln-.18),hexc(cc,1.),skip='x-y+y-z+z-',uv2=NOMAP,lod='012')
    portal(k,al,1.10,3.92);doors(k,wh,al,1.165,1.24,3.80)
    for y,a,b in((3.865,.115,.105),(1.165,.125,.115)):w.chip('car_trim',(0,y,Z1_-.035),(2.40,a,b),al,.014,lod='012')
    stickers(w,2.75)
    if unit: # холодильная установка: корпус, решётка, выпуск, пульт, топливный бак под полом
        w.chip('car_paint',(0,2.96,-1.745),(1.90,1.72,.38),hexc('e4e5e2',1.),.07,uv2=NOMAP,lod='012',n=2);w.box('car_trim',(0,3.36,-1.942),(1.50,.62,.012),hexc('1c1e20',MESH),skip='z+',uv2=(.1,1),lod='012');w.box('car_trim',(0,2.55,-1.942),(1.62,.70,.010),hexc('d6d8d6',PLAS),skip='z+',lod='01')
        for x in(-.40,.40):w.lathe('car_trim',(x,3.36,-1.950),-Z3,[[.006,.10],[.012,.26],[.0,.27]],22,hexc('2b2d30',PLAS),None,'0')
        k.box('car_trim',(.952,2.96,-1.745),(.012,1.25,.24),hexc('202224',MESH),skip='x-',lod='01');w.box('car_trim',(.55,2.5,-1.95),(.22,.26,.02),hexc('17191b',GLOSS),lod='0');k.pod('car_trim',(.98,.78,1.02),(.22,.24,.44),hexc('c9ccce',ALLOY),.4,12,8,lod='01')
def cont(k,w,num=14):
    y0,y1=1.24,3.80;H=y1-y0;ln=Z1_-Z0_;zm=(Z0_+Z1_)*.5;Vv=[];Nn=[];Ff=[];U_=[];z=Z0_+.14;V=np.linspace(y0,y1,6)
    while z<Z1_-.16:
        pts=[(0,0),(.072,0),(.108,.036),(.180,.036),(.216,0)]
        for (a,d0),(b,d1) in zip(pts[:-1],pts[1:]):
            za,zb=z+a,min(z+b,Z1_-.10)
            if zb<=za:continue
            n=norm(A([zb-za,0,d1-d0]));b0=len(Vv)
            for y in V:
                for zz,dd in((za,d0),(zb,d1)):Vv.append((1.236-dd,y,zz));Nn.append(n);U_.append((zz+2,y-y0))
            Ff+=[[b0+i*2,b0+i*2+1,b0+i*2+3] for i in range(5)]+[[b0+i*2,b0+i*2+3,b0+i*2+2] for i in range(5)]
        z+=.216
    k.add('car_tent',Vv,Nn,Ff,(0,1,0,.5),U_,(9.,H),'0')
    m=[i for i in range(0,len(Vv),12)];V2=[];N2=[];F2=[];T2=[]
    for i in m:
        b0=len(V2)
        for j in(0,1,11,10):V2.append(Vv[i+j]);N2.append(Nn[i]);T2.append(U_[i+j])
        F2+=[[b0,b0+1,b0+2],[b0,b0+2,b0+3]]
    k.add('car_tent',V2,N2,F2,(0,1,0,.5),T2,(9.,H),'1');k.quad('car_tent',[(1.222,y0,Z0_+.1),(1.222,y0,Z1_-.1),(1.222,y1,Z1_-.1),(1.222,y1,Z0_+.1)],X,(0,1,0,.5),[(Z0_+2,0),(Z1_+2,0),(Z1_+2,H),(Z0_+2,H)],(9.,H),'23')
    for y in(1.20,3.845):k.chip('car_tent',(1.205,y,zm),(.075,.11,ln-.04),MK,.010,uv2=(-1,1),lod='012');k.box('car_tent',(.60,y,Z1_-.04),(1.2,.11,.10),MK,skip='x+x-',uv2=(-1,1),lod='012')
    for q in(Z0_+.09,Z1_-.09):
        k.chip('car_tent',(1.185,2.52,q),(.12,2.72,.15),MK,.012,uv2=(-1,1),lod='012')
        for y in(1.21,3.86):k.chip('car_trim',(1.178,y,q),(.16,.13,.18),hexc('55585a',STEEL),.012,lod='01')
    k.quad('car_tent',[(0,3.83,Z0_+.05),(1.2,3.83,Z0_+.05),(1.2,3.83,Z1_),(0,3.83,Z1_)],Y,MK,uv2=(-1,1));k.quad('car_tent',[(0,1.2,Z0_+.06),(1.2,1.2,Z0_+.06),(1.2,3.85,Z0_+.06),(0,3.85,Z0_+.06)],-Z3,MK,uv2=(-1,1))
    kk=Kit();doors(kk,MK,hexc('55585a',STEEL),1.14,1.27,3.78)
    for q in kk.c:
        if q['sf']=='car_paint':q['sf']='car_tent';q['uv2'][:]=(-1,1)
    k.join(kk);stickers(w,2.75)
def sp(x,e):return np.sign(x)*np.abs(x)**e
def tank(k,w):
    al=hexc('c8cbcd',CHROME);st=hexc('6a6d70',STEEL);cy=2.28;a2=hexc('a7abad',ALLOY)
    def sec(z,f,n):a=-np.pi/2+np.pi*np.arange(n+1)/n;return np.stack([sp(np.maximum(np.cos(a),0),.86)*1.225*f,cy+sp(np.sin(a),.92)*.985*f,0*a+z],1)
    P=[(-1.60,.02),(-1.592,.25),(-1.575,.48),(-1.53,.74),(-1.46,.88),(-1.36,.965),(-1.24,1.)]+[(z,1.) for z in np.linspace(-.6,6.4,10)]+[(6.95,1.),(7.06,.965),(7.15,.88),(7.21,.74),(7.255,.48),(7.272,.25),(7.28,.02)]
    k.sheet('car_trim',[sec(z,f,22) for z,f in P],al,lod='0');k.sheet('car_trim',[sec(z,f,12) for z,f in P[1:7:2]+[P[11]]+P[17:-1:2]],al,lod='1');k.sheet('car_trim',[sec(z,f,7) for z,f in((-1.6,.4),(-1.3,1.),(7.0,1.),(7.28,.4))],al,lod='23')
    for z in(-1.20,.45,2.1,3.75,5.4,6.90):k.sheet('car_trim',[sec(z-.035,1.,18),sec(z-.028,1.012,18),sec(z+.028,1.012,18),sec(z+.035,1.,18)],hexc('8d9194',ALLOY),lod='01')
    for z in(-1.0,1.5,3.9,6.6):k.chip('car_trim',(.50,1.26,z),(.95,.26,.14),st,.012,lod='01')
    k.box('car_trim',(1.0,1.16,2.9),(.10,.07,8.4),st,lod='012')
    for z0,z1,y0,y1 in((2.69,2.95,.72,1.09),(2.95,6.38,1.09,1.09),(6.38,6.66,1.09,.62)):
        n=norm(A([0,z1-z0,-(y1-y0)]));k.quad('car_trim',[(1.245,y0,z0),(1.245,y1,z1),(.80,y1,z1),(.80,y0,z0)],n,a2,lod='012');k.quad('car_trim',[(1.246,y0-.07,z0),(1.246,y1-.07,z1),(1.246,y1,z1),(1.246,y0,z0)],X,a2,lod='012')
    k.chip('car_trim',(1.10,.93,2.10),(.30,.40,.90),hexc('b5b9bb',ALLOY),.02,lod='012');k.rod('car_trim',[(1.16,1.17,-1.1),(1.16,1.17,1.4)],.075,hexc('9b9fa1',ALLOY),10,'01')
    k.chip('car_trim',(.21,3.315,2.9),(.44,.028,7.6),hexc('8f9395',ALLOY),.008,lod='012');k.rod('car_trim',[(.40,3.32,-.6),(.40,3.72,-.5),(.40,3.72,6.5),(.40,3.32,6.6)],.017,a2,6,'012')
    for z in(1.0,3.0,5.0):k.rod('car_trim',[(.40,3.32,z),(.40,3.72,z)],.013,a2,5,'01')
    for z in(.2,2.0,3.8,5.6):w.lathe('car_trim',(0,3.33,z),Y,[[.25,0],[.245,.085],[.20,.110],[0,.115]],14,hexc('9da1a3',ALLOY),None,'01');w.rod('car_trim',[(-.13,3.40,z+.1),(0,3.62,z),(.13,3.40,z-.1)],.010,a2,5,'0')
    k.rod('car_trim',[(.17,.92,7.42),(.17,2.9,7.40),(.17,3.35,7.15),(.17,3.36,6.8)],.017,a2,6,'01')
    for i in range(8):w.box('car_trim',(0,1.0+i*.27,7.415),(.34,.028,.028),a2,skip='x+x-',lod='01')
    k.chip('car_trim',(.62,1.12,7.40),(1.22,.44,.05),hexc('bcc0c1',ALLOY),.012,lod='012');k.quad('car_trim',[(.18,1.35,7.427),(1.20,1.35,7.427),(1.20,1.39,7.427),(.18,1.39,7.427)],Z3,hexc('c01a12',RETRO),lod='012');zz=np.linspace(-1.1,6.8,8);k.sheet('car_trim',[[(1.2285,cy+e,z) for z in zz] for e in(-.03,.03)],hexc('e2e2da',RETRO),X,lod='01')
    c=hexc('f0f0ea',ATLAS)
    for x0,x1,u0,u1 in((-.98,-.58,0,250),(.62,.94,452,636)):w.quad('car_trim',[(x0,1.0,7.434),(x1,1.0,7.434),(x1,1.30,7.434),(x0,1.30,7.434)],Z3,c,[(u0/2048,1.),(u1/2048,1.),(u1/2048,840/1024),(u0/2048,840/1024)],lod='01')
def tipper(k,w):
    """самосвальный кузов: полукруглое алюминиевое корыто с рёбрами, сетчатый тент, подъёмный цилиндр"""
    al=hexc('b9bdc0',ALLOY);rb=hexc('a9adb0',ALLOY);st=hexc('3a3d40',STEEL);y1=3.35;zz=np.linspace(-.95,7.35,24)
    pr=[(0,1.12),(.45,1.13),(.80,1.20),(1.02,1.36),(1.15,1.62),(1.20,1.95),(1.215,2.6),(1.22,y1)]
    G_=A([[(x,y,z) for z in zz] for x,y in pr]);k.sheet('car_trim',G_,al,(1,-.3,0),lod='01');k.sheet('car_trim',G_[[0,2,4,7]][:,[0,23]],al,(1,-.3,0),lod='23')
    for z in np.arange(-.6,7.3,.78):
        q=A(pr[2:])+A([.0,0]);k.sheet('car_trim',[[(x+e,y,z+d) for x,y in q] for d,e in((-.045,0),(-.035,.045),(.035,.045),(.045,0))],rb,(1,0,0),lod='01')
    k.rod('car_trim',[(1.235,y1,-1.0),(1.235,y1,7.38)],.055,rb,8,'012');k.chip('car_trim',(1.235,2.02,3.2),(.05,.10,8.2),rb,.012,lod='01')
    # передняя стенка наклонная, цилиндр, козырёк
    k.quad('car_trim',[(0,1.15,-.95),(1.12,1.55,-.95),(1.215,y1,-1.18),(0,y1,-1.18)],-Z3,al);k.quad('car_trim',[(1.12,1.55,-.95),(1.20,1.95,-.93),(1.22,y1,-.93),(1.215,y1,-1.18)],X,al);k.box('car_trim',(.60,2.3,-1.10),(.06,2.1,.07),rb,lod='01');w.lathe('car_trim',(0,2.1,-1.32),Y,[[1.05,0],[1.05,.055],[.2,.055],[.2,.080],[-.4,.080],[-.4,.105],[-1.0,.105]],14,hexc('8d9194',CHROME),None,'012');w.chip('car_trim',(0,3.36,-1.24),(2.3,.10,.35),rb,.02,lod='01')
    # тент-сетка с дугами
    xs_=np.linspace(0,1.22,6);G_=A([[(x,y1+.05+.17*(1-(x/1.25)**2)+.02*np.sin(z*4.),z) for z in np.linspace(-1.1,7.36,16)] for x in xs_]);k.sheet('car_tent',G_,hexc('24272a',0.),Y,A([[(z,1.25-x) for z in np.linspace(-1.1,7.36,16)] for x in xs_]),(-1.,1.25),'01');k.sheet('car_tent',G_[[0,5]][:,[0,15]],hexc('24272a',0.),Y,None,(-1.,1.25),'23')
    # задний борт
    k.sheet('car_trim',[[(x*f,1.16+(y1-1.16)*t+(.18*max(0,x*f-.75)*(1-t)*2.),7.38) for f in np.linspace(0,1,6)] for t,x in((0,1.0),(.15,1.13),(.4,1.2),(.7,1.21),(1.,1.215))],al,Z3,lod='012')
    for y in(1.45,2.05,2.70,3.25):k.chip('car_trim',(.60,y,7.415),(1.18,.09,.05),rb,.012,lod='01')
    for x in(.42,1.16):k.chip('car_trim',(x,2.3,7.42),(.09,2.0,.055),rb,.012,lod='01')
    k.quad('car_trim',[(.12,1.94,7.443),(1.16,1.94,7.443),(1.16,1.99,7.443),(.12,1.99,7.443)],Z3,hexc('a81a12',RETRO),lod='012');k.box('car_trim',(1.0,1.02,3.2),(.09,.10,8.2),st,lod='012')
    for z0,z1,y0,y1_ in((2.69,2.95,.72,1.09),(2.95,6.38,1.09,1.09),(6.38,6.66,1.09,.62)):n=norm(A([0,z1-z0,-(y1_-y0)]));k.quad('car_trim',[(1.245,y0,z0),(1.245,y1_,z1),(.80,y1_,z1),(.80,y0,z0)],n,hexc('1a1b1d',PLAS),lod='012')
def timber(k,w):
    """лесовоз: коники и брёвна с годовыми кольцами по торцам"""
    st=hexc('7c2318',GLOSS);stz=hexc('3a3d40',STEEL);rng=np.random.default_rng(7);k.box('car_trim',(.50,1.16,3.0),(.16,.10,8.9),st,lod='012')
    for z in(-1.1,.35,1.9,3.5,5.1,6.7):
        k.box('car_trim',(.62,1.24,z),(1.26,.13,.12),st,skip='x-',lod='012');k.rod('car_trim',[(1.215,1.25,z),(1.215,2.6,z),(1.225,3.62,z)],[.055,.048,.036],hexc('9a9ea1',ALLOY),8,'012');k.chip('car_trim',(1.215,1.34,z),(.13,.20,.15),st,.02,lod='01')
    # щит за кабиной
    for x in(.0,.4,.8,1.2):k.box('car_trim',(x,2.3,-1.50),(.06,2.4,.05),stz,lod='01')
    for y in(1.3,2.0,2.8,3.48):k.box('car_trim',(.6,y,-1.50),(1.26,.07,.055),stz,lod='012')
    for za,zb in((-1.40,2.95),(3.10,7.62)):
        # плотная укладка: ряды со сдвигом на полбревна, брёвна разной толщины
        rows=[];y=1.31;j=0
        while y<3.40:
            x=-1.16+(.0 if j%2 else .13);top=y
            while x<1.08:
                r=rng.uniform(.120,.172)
                if x+2*r>1.17:r=(1.17-x)*.5
                if r<.08:break
                rows.append((x+r,y+r*rng.uniform(.92,1.1),r));x+=2*r+.002
            y+=.238;j+=1
        for x,y,r in rows:
            a,b=za+rng.uniform(-.08,.12),zb+rng.uniform(-.20,.10);tp=rng.uniform(.86,1.);edge=abs(x)>.84 or y>3.25 or y<1.6;c=hexc(['5b4636','6b4a35','4b3a2e','70513b'][rng.integers(4)],CLOTH)
            if edge:w.rod('car_trim',[(x,y,a),(x,y,b)],[r,r*tp],c,9,'0');w.rod('car_trim',[(x,y,a),(x,y,b)],[r,r*tp],c,5,'12')
            elif zb>4:w.rod('car_trim',[(x,y,b-.30),(x,y,b)],[r,r*tp],c,6,'0')
            for zz,sg,rr in((a,-1,r),(b,1,r*tp)):
                if (sg<0 and za>0 or sg>0 and zb<4) and not edge:continue
                w.lathe('car_trim',(x,y,zz),(0,0,sg),[[0,rr*.78],[0,rr]],8,hexc('6f5236',CLOTH),None,'0',flat=True);w.lathe('car_trim',(x,y,zz),(0,0,sg),[[.002,0],[.002,rr*.80]],8,hexc(['c79a68','b98a56','d0a878'][rng.integers(3)],CLOTH),None,'0',flat=True)
                w.lathe('car_trim',(x,y,zz+sg*.001),(0,0,sg),[[0,0],[0,rr]],6,hexc('b48a5c',CLOTH),None,'12',flat=True)
        w.box('car_trim',(0,2.32,(za+zb)/2),(1.86,1.95,zb-za-.75),hexc('2e241c',CLOTH),lod='012')
    w.box('car_trim',(0,2.35,3.0),(2.22,2.1,8.4),hexc('4b3a2e',CLOTH),lod='3')
    for z in(.9,4.6,6.1):
        t=np.linspace(-1,1,11);w.sweep('car_trim',np.stack([t*1.20,3.52+.10*np.cos(t*np.pi*.5)-.0*t,z+0*t],1),np.tile(Y,(11,1)),.05,.008,hexc('c87018',PLAS),lod='01')
def flat(k,w):
    """низкорамная площадка: трактор, ящики под ремнями"""
    st=hexc('26292c',STEEL);wd=hexc('7a5b3c',CLOTH);or_=hexc('c8641a',PLAS)
    zz=np.linspace(Z0_,Z1_,2)
    for i in range(16): # доски настила
        x=-1.17+i*.156;v=.85+.3*((i*7)%5)/5;w.box('car_trim',(x,1.222,3.0),(.148,.045,8.98),hexc((A([.46,.34,.23])*v),CLOTH),skip='y-x+x-' if 0<i<15 else 'y-',lod='01')
    w.quad('car_trim',[(-1.25,1.24,Z0_),(1.25,1.24,Z0_),(1.25,1.24,Z1_),(-1.25,1.24,Z1_)],Y,wd,lod='23');k.chip('car_trim',(1.225,1.165,2.97),(.06,.16,9.04),st,.012,lod='012');w.chip('car_trim',(0,1.165,Z1_-.02),(2.46,.16,.06),or_,.012,lod='012')
    for z in np.arange(Z0_+.5,Z1_,1.0):k.box('car_trim',(1.262,1.15,z),(.02,.05,.10),hexc('8f9396',ALLOY),lod='0')
    for i in range(9):k.box('car_trim',(1.2565,1.165,Z0_+.6+i*1.0),(.004,.055,.40),hexc('d8c070',RETRO),skip='x-',lod='01')
    k.box('car_trim',(.62,1.75,Z0_+.03),(1.24,1.0,.05),hexc('2a2d30',STEEL),lod='012')
    # ящики
    def crate(x,z,sz,c):
        cx=A([x,1.245+sz[1]*.5,z]);w.box('car_trim',cx,sz,hexc(c,CLOTH),lod='0123');e=A(sz)*.5
        for g in(-1,1):
            for yy in(-1,1):w.box('car_trim',cx+A([g*(e[0]+.008),yy*(e[1]-.05),0]),(.018,.10,sz[2]),hexc('8f6d45',CLOTH),lod='01');w.box('car_trim',cx+A([0,yy*(e[1]-.05),g*(e[2]+.008)]),(sz[0],.10,.018),hexc('8f6d45',CLOTH),lod='01')
            for zq in(-1,0,1):w.box('car_trim',cx+A([g*(e[0]+.009),0,zq*(e[2]-.06)]),(.018,sz[1]-.05,.09),hexc('97744b',CLOTH),lod='01')
            for xq in(-1,0,1):w.box('car_trim',cx+A([xq*(e[0]-.06),0,g*(e[2]+.009)]),(.09,sz[1]-.05,.018),hexc('97744b',CLOTH),lod='01')
    crate(-.52,-.72,(1.05,1.25,1.25),'a8814f');crate(.60,-.78,(1.0,.95,1.10),'9c7648');crate(.02,.62,(1.9,.80,1.05),'a27c4c')
    for z,h in((-.72,1.26),(.62,.81)):
        t=np.linspace(-1,1,9);x=np.clip(t*1.6,-1,1)*1.06;y=1.245+np.where(np.abs(t)>.66,h*(1-(np.abs(t)-.66)/.34),h)+.01;w.sweep('car_trim',np.stack([np.sign(x)*np.minimum(np.abs(x)+np.maximum(np.abs(t)-.8,0)*.9,1.24),y,z+0*t],1),norm(np.stack([t*.8,1-np.abs(t)*.6,0*t],1)),.05,.006,or_,lod='01')
    # трактор
    zt=4.55;g=(.16,.42,.44,1.);yel=hexc('b9bec1',ALLOY);dk=hexc('17191b',PLAS);R=.80;rr=.52
    for sx in(1,-1):
        for z,r,tw in((zt+.75,R,.46),(zt-1.45,rr,.34)):
            h=A([sx*(.86 if r>.6 else .84),1.245+r,z]);ax=A([sx,0,0]);w.lathe('car_trim',h,ax,[[tw*.42,r*.56,0.],[tw*.52,r*.72,.2],[tw*.46,r*.95,.45],[tw*.30,r,.6],[-tw*.30,r,.9],[-tw*.5,r*.8,.3],[-tw*.4,r*.5,.0]],22,hexc('16171a',RUB),None,'01');w.lathe('car_trim',h,ax,[[tw*.10,0],[tw*.10,r*.20],[-tw*.08,r*.30],[tw*.05,r*.48],[tw*.42,r*.57]],18,yel,None,'01');w.lathe('car_trim',h,ax,[[tw*.4,0],[tw*.45,r*.95],[-tw*.45,r*.95]],8,hexc('16171a',RUB),None,'2')
            for i in range(18 if r>.6 else 14):
                a=2*np.pi*i/(18 if r>.6 else 14);
                for q in(-1,1):w.box('car_trim',h+A([q*tw*.22,np.sin(a+q*.09)*r*1.0,np.cos(a+q*.09)*r*1.0]),(tw*.46,.055,.045),hexc('16171a',RUB),rot(X,-a+np.pi/2)@rot(Y,.45*q),'y-',lod='0')
    w.chip('car_paint',(0,2.18,zt-1.05),(.62,.62,1.55),g,.10,uv2=NOMAP,lod='012',n=2);w.box('car_trim',(0,2.10,zt-1.832),(.46,.44,.02),hexc('1c1e20',MESH),skip='z+',lod='01');w.box('car_trim',(0,1.80,zt-.6),(.44,.50,2.2),dk,lod='012')
    for x in(-.16,.16):w.lathe('car_head',(x,2.32,zt-1.838),-Z3,[[.004,0,0],[0,.06,1.]],12,hexc('ffffff',.5),None,'01')
    for sx in(1,-1): # крылья, стойки кабины
        G_=[[(sx*x,1.245+R+np.sin(a)*(R+.08),zt+.75-np.cos(a)*(R+.08)) for x in(.60,1.12)] for a in np.linspace(.25,2.5,8)];w.sheet('car_paint',G_,g,(0,1,0),uv2=NOMAP,lod='012')
        for z0_,z1_ in((zt-.22,zt-.12),(zt+.95,zt+.80)):w.rod('car_trim',[(sx*.62,2.40,z0_),(sx*.58,3.62,z1_)],.034,dk,6,'012')
        w.quad('car_glass',[(sx*.625,2.42,zt-.2),(sx*.625,2.42,zt+.93),(sx*.585,3.55,zt+.80),(sx*.585,3.55,zt-.1)],(sx,0,0),(0,0,0,.45),[(.03,0),(.03,0),(.03,0),(.03,0)],(-1,1),lod='01')
    w.quad('car_glass',[(-.60,2.42,zt-.23),(.60,2.42,zt-.23),(.57,3.56,zt-.13),(-.57,3.56,zt-.13)],-Z3,(0,0,0,.45),[(.03,0)]*4,(-1,1),lod='01');w.quad('car_glass',[(-.60,2.42,zt+.96),(.60,2.42,zt+.96),(.57,3.56,zt+.82),(-.57,3.56,zt+.82)],Z3,(0,0,0,.45),[(.03,0)]*4,(-1,1),lod='01')
    w.chip('car_paint',(0,3.68,zt+.33),(1.36,.16,1.36),g,.06,uv2=NOMAP,lod='012',n=2);seat(w,0,zt+.5,2.25,.48,hexc('1c1d1f',CLOTH));w.rod('car_trim',[(.36,2.45,zt-.72),(.36,3.30,zt-.72)],.035,dk,8,'01');w.box('car_trim',(0,2.10,zt+.35),(1.2,.10,1.15),dk,lod='012')
    for sx in(1,-1):
        for z,r in((zt+.75,R),(zt-1.45,rr)):w.sweep('car_trim',[(sx*1.24,1.26,z-.75),(sx*.70,1.245+r*.9,z-.05),(sx*.55,1.245+r*.9,z+.05)],np.tile(norm(A([sx*.6,.8,0])),(3,1)),.05,.006,or_,lod='01')
T={ # имя: кабина, юбка, прицеп
 'tent_a':('cab_a',True,lambda k,w:tent(k,w)),'reefer':('cab_d',True,lambda k,w:box(k,w,True)),'tanker':('cab_b',False,tank),'container':('cab_a',False,cont),
 'tent_b':('cab_b',True,lambda k,w:tent(k,w,'d2d3cf','8d9194','8f9391')),'tent_c':('cab_c',False,lambda k,w:tent(k,w,'b5b7b2','9a9ea1','c9ccca')),'tent_d':('cab_d',True,lambda k,w:tent(k,w,'d8d9d6','b4b8bb','b8bbba')),
 'tipper':('cab_c',False,tipper),'timber':('cab_a',False,timber),'flat':('cab_b',False,flat),'box':('cab_c',True,lambda k,w:box(k,w,False,'dcdedb',[(1.62,.10,'1f4f78'),(1.50,.05,'c8691a')]))}
TRUCKS=list(T)+['beacon']
class Beacon:
    def __init__(s):
        k=s.k=Kit();c=A([0,0,0]);w=1.16;k.pod('car_trim',c,(w*.5,.052,.135),hexc('0f3f9c',GLOSS),.45,16,5,lod='01');k.chip('car_trim',c-Y*.040,(w*.94,.030,.25),hexc('15171a',PLAS),.01,lod='01');k.chip('car_trim',c+Y*.004,(w*.22,.098,.262),hexc('c9ccce',PLAS),.016,lod='01')
        for e in(-1,1):k.box('car_trim',c+A([e*w*.40,-.062,0]),(.05,.04,.16),hexc('15171a',PLAS),lod='0')
    def meta(s):return {}
class Truck:
    def __init__(s,name,layers):
        cab,skirt,tr=T[name];f=Path(__file__).resolve().parents[1]/'work/cars_cache'/f'{cab}.kit';d=pickle.load(open(f,'rb'));s.k=Kit();s.k.c=d['chunks'];s.m=d['meta'];h=Kit();w=Kit();chassis(h,w,skirt)
        i=list(T).index(name);num=[4,9,6,14,1,0,2,12,8,3,11][i]
        running(h,w,name,fend=name not in('tanker','tipper'),guard=True,num=num,floor=1.13 if name not in('timber','tipper') else 1.0,x0=1.24 if name not in('timber','tipper') else .5);tr(h,w);h.mirror();s.k.join(h).join(w);s.name=name
    def meta(s):
        m=s.m;return dict(front=-4.36,rear=7.6,w=2.52,h=3.95,r=.505,hub=HUB,zf=ZF,zr=ZR,belt=2.0,head=m['head'],tail=[.985,.668,7.60],turn=m['turn'],label=[0,1.02,7.52],dirt=1.,seats=[[-.60,1.66,-3.02]])
class CabPack:
    """кабина отдельно: карта в лист, куски в кэш для фур"""
    def __init__(s,name,layers):
        s.b=Cab(C[name],layers.index(name));s.k=s.b.k;s.name=name;pickle.dump(dict(chunks=s.k.c,meta=s.b.meta()),open(Path(__file__).resolve().parents[1]/'work/cars_cache'/f'{name}.kit','wb'))
    def maps(s):return s.b.bake()
    def parts(s):return s.b.parts()
    def meta(s):return s.b.meta()
def build(name,layers):
    if name=='beacon':return Beacon()
    return CabPack(name,layers) if name in C else Truck(name,layers)
