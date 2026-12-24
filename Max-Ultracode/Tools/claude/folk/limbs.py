"""Обувь и кисти рук."""
from core import *
import atlas
from paint import *
# ---------------------------------------------------------------- обувь: ось X наружу (правая стопа), нос к -Z, земля Y=0, начало под лодыжкой
SHOES=dict(
 boot=dict(len=(.088,-.203),half=[(.088,.020),(.078,.034),(.045,.0365),(.0,.0345),(-.05,.041),(-.105,.0495),(-.15,.0475),(-.185,.034),(-.203,.014)],swing=[(.09,.0),(.0,-.004),(-.06,.0),(-.12,.002),(-.17,-.006),(-.21,-.014)],
   top=[(.085,.100),(.06,.115),(.0,.125),(-.045,.112),(-.085,.082),(-.125,.064),(-.165,.056),(-.19,.044),(-.203,.034)],shaft=.158,shaft_r=(.0475,.058),sole=(.034,.019),heel=.030,kind='boot'),
 work=dict(len=(.092,-.210),half=[(.092,.022),(.080,.037),(.045,.040),(.0,.039),(-.05,.045),(-.105,.0535),(-.155,.0525),(-.19,.040),(-.21,.018)],swing=[(.09,.0),(.0,-.004),(-.06,.0),(-.12,.002),(-.17,-.005),(-.21,-.011)],
   top=[(.085,.105),(.06,.12),(.0,.13),(-.045,.116),(-.085,.090),(-.125,.076),(-.165,.070),(-.195,.056),(-.21,.040)],shaft=.150,shaft_r=(.052,.062),sole=(.036,.022),heel=.028,kind='work'),
 shoe=dict(len=(.084,-.205),half=[(.084,.018),(.074,.032),(.045,.0345),(.0,.0325),(-.05,.039),(-.105,.0475),(-.15,.0445),(-.185,.030),(-.205,.012)],swing=[(.09,.0),(.0,-.004),(-.06,.0),(-.12,.002),(-.17,-.006),(-.21,-.014)],
   top=[(.080,.078),(.06,.084),(.0,.090),(-.04,.094),(-.08,.076),(-.12,.058),(-.16,.047),(-.19,.036),(-.205,.028)],shaft=.088,shaft_r=(.037,.055),sole=(.027,.012),heel=.026,kind='shoe'),
 sneaker=dict(len=(.092,-.205),half=[(.092,.022),(.078,.036),(.045,.0385),(.0,.0365),(-.05,.042),(-.105,.050),(-.15,.0475),(-.185,.035),(-.205,.016)],swing=[(.09,.0),(.0,-.004),(-.06,.0),(-.12,.002),(-.17,-.005),(-.21,-.012)],
   top=[(.088,.086),(.06,.088),(.0,.098),(-.04,.104),(-.08,.084),(-.12,.064),(-.16,.054),(-.19,.044),(-.205,.036)],shaft=.100,shaft_r=(.040,.058),sole=(.032,.024),heel=.0,kind='sneaker'),
 lady=dict(len=(.076,-.176),half=[(.076,.016),(.066,.0285),(.04,.0305),(.0,.0275),(-.045,.033),(-.09,.0405),(-.13,.037),(-.16,.023),(-.176,.009)],swing=[(.08,.0),(.0,-.004),(-.06,.0),(-.11,.002),(-.15,-.006),(-.18,-.014)],
   top=[(.072,.115),(.05,.125),(.0,.130),(-.04,.106),(-.075,.076),(-.11,.056),(-.14,.045),(-.165,.034),(-.176,.026)],shaft=.168,shaft_r=(.040,.049),sole=(.040,.010),heel=.034,kind='lady'),
 pump=dict(len=(.074,-.172),half=[(.074,.015),(.064,.027),(.04,.029),(.0,.026),(-.045,.032),(-.09,.039),(-.13,.035),(-.158,.021),(-.172,.008)],swing=[(.08,.0),(.0,-.004),(-.06,.0),(-.11,.002),(-.15,-.006),(-.18,-.014)],
   top=[(.070,.066),(.05,.058),(.0,.044),(-.04,.040),(-.075,.040),(-.11,.045),(-.14,.040),(-.16,.031),(-.172,.024)],shaft=.0,shaft_r=(.03,.04),sole=(.024,.008),heel=.026,kind='pump'),
 welly=dict(len=(.092,-.206),half=[(.092,.022),(.080,.037),(.045,.0395),(.0,.0385),(-.05,.0445),(-.105,.052),(-.155,.0495),(-.19,.036),(-.206,.016)],swing=[(.09,.0),(.0,-.004),(-.06,.0),(-.12,.002),(-.17,-.005),(-.21,-.011)],
   top=[(.085,.11),(.06,.125),(.0,.135),(-.045,.120),(-.085,.090),(-.125,.070),(-.165,.060),(-.195,.048),(-.206,.036)],shaft=.330,shaft_r=(.062,.070),sole=(.030,.020),heel=.026,kind='welly'))
def shoe_sdf(P,s):
    """Верх и подошва отдельно"""
    x,y,z=P;sw=curve(*zip(*sorted(s['swing'])))(z).astype('f');X=x-sw;hw=np.maximum(curve(*zip(*sorted(s['half'])))(np.clip(z,s['len'][1],s['len'][0])),.004).astype('f');tp=curve(*zip(*sorted(s['top'])))(np.clip(z,s['len'][1],s['len'][0])).astype('f')
    end=np.maximum(z-s['len'][0],s['len'][1]-z);plan=np.maximum(np.abs(X)-hw,end)                              # контур подошвы сверху
    hs,fs=s['sole'];lift=.014*ss(-.12,s['len'][1]-.01,z);base=lerp(fs,hs,ss(-.055,.015,z))+lift
    # верх: суперэллипс от подошвы до линии top
    h=np.maximum(tp-base*.55,.01);v=(np.abs(X/(hw*.985))**2.5+np.abs(np.maximum(y-base*.55,0)/h)**2.15)**(1/2.3);r=np.hypot(X,np.maximum(y-base*.55,0));up=np.where(v>1e-3,r*(1-1/np.maximum(v,1e-3)),-np.minimum(hw,h));up=np.maximum(up,end*.9);up=smax(up,base*.5-y,.004)
    if s['shaft']>0:
        a,b=s['shaft_r'];t=np.clip((y-.05)/(s['shaft']-.05),0,1);cz=lerp(.022,.014,t);ra=lerp(a*.86,a,t);rb=lerp(b*.92,b,t);q=np.sqrt((X/ra)**2+((z-cz)/rb)**2);sh=(q-1)*np.minimum(ra,rb);sh=np.maximum(sh,.045-y);up=smin(up,sh,.030);up=np.maximum(up,y-s['shaft']-.10*np.maximum(z-.01,0)+.12*np.maximum(-z+.0,0)*(1 if s['kind']!='welly' else 0))
        up=np.maximum(up,-np.maximum(sh+.0045,(s['shaft']-.05)-y))                                                  # полое голенище
    else:up=np.maximum(up,-np.maximum(np.maximum(np.abs(X)-hw+.0045,np.maximum(z-s['len'][0]+.006,-.075-z)),base+.004-y))
    ext=.0045 if s['kind'] in('boot','work') else .0025 if s['kind']!='sneaker' else .003
    bottom=lift+(.0 if s['heel']<=0 else np.where(z>s['heel']*.0-.012,0,(hs-fs)*ss(-.075,-.02,z)*.85));so=np.maximum(plan-ext,np.maximum(y-base,bottom-y))
    if s['heel']>0:so=np.maximum(so,-np.maximum(np.abs(z+.022)-.010,y-(hs-fs)*.80))
    if s['kind'] in('boot','work','welly'):so=np.maximum(so,-np.maximum(np.maximum(y-.006-bottom,np.abs(((z+.3)/.017)%1-.5)*.017-.0028),.018-np.abs(X)))
    return up,so
def shoe(kind,side=1,size=1.,color=(.20,.12,.075),at=(.098,.022),laces=(.42,.36,.27),sole=(.035,.033,.031),soil=.5,name='shoe'):
    s=SHOES[kind];hi=s['shaft']+.02 if s['shaft'] else .09;g=Grid((-.075,-.008,s['len'][1]-.012),(.075,hi,s['len'][0]+.014),.0026);up,so=shoe_sdf(g.P,s);x,y,z=g.P;sw=curve(*zip(*sorted(s['swing'])))(z);X=x-sw;kd=s['kind'];tp=curve(*zip(*sorted(s['top'])))(np.clip(z,s['len'][1],s['len'][0]))
    laced=kd in('boot','work','shoe','sneaker')
    if laced:
        z0,z1=(-.098,-.028) if kd!='shoe' else (-.082,-.036);tz=np.clip((z-z0)/(z1-z0),0,1);
        # язык и берцы
        up=up+.0028*ss(.013,.010,np.abs(X))*(y>.05)*ss(z0-.006,z0+.002,z)*(z<.03)
        rows=5 if kd!='shoe' else 4
        for i in range(rows+(3 if kd in('boot','work') else 0)):
            if i<rows:zi=lerp(z0+.006,z1,i/(rows-1));yi=float(curve(*zip(*sorted(s['top'])))(zi))+.0015
            else:yi=.112+.0145*(i-rows+1);zi=-.030+.0035*(i-rows)
            up=np.minimum(up,cone((X,y,z),(-.019,yi-.004,zi-.004),(.019,yi-.004,zi+.004),.0021,.0021));up=np.minimum(up,cone((X,y,z),(-.019,yi-.004,zi+.004),(.019,yi-.004,zi-.004),.0021,.0021))
        yb=yi+.004;zb=zi-.006
        for a in(-1,1):up=np.minimum(up,chain((X,y,z),[((0,yb,zb),.003),((a*.018,yb+.004,zb-.010),.0022),((a*.030,yb-.012,zb-.012),.0020),((a*.012,yb-.004,zb-.006),.0022)],.002))
    d=smin(up,so,.0015);V,Q=nets(d,g.lo,g.dx);V=smooth(V,Q,2,.5);T=quads2tris(V,Q);k=components(len(V),T);V,T,_=compact(V,T[k[T[:,0]]==np.bincount(k).argmax()]);issole=(g.sample(so,V)<g.sample(up,V)-.0004).astype('f');N=vnormals(V,T);c=V[T].mean(1);nf=nrm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]));low=(nf[:,1]<-.45)&(c[:,1]<.05);label=np.where(low,2,np.where(c[:,0]-curve(*zip(*sorted(s['swing'])))(c[:,2])>0,0,1))
    if s['shaft']:inn=g.sample(g.P[1],V)*0;
    flat={0:lambda v:np.c_[-v[:,2]*1.,v[:,1]+.6*(.05-np.abs(v[:,0]))],1:lambda v:np.c_[v[:,2],v[:,1]+.6*(.05-np.abs(v[:,0]))],2:lambda v:np.c_[v[:,0],-v[:,2]]};flat[0]=lambda v:np.c_[v[:,2]*-1.,v[:,1]+.6*(.05-np.abs(v[:,0]))]
    V0=V.copy();wt=V*np.array([side,1,1])*size+np.array([at[0]*side,0,at[1]]);F=T if side>0 else T[:,[0,2,1]]
    if side<0:flat={0:lambda v:np.c_[v[:,2],v[:,1]+.6*(.05-np.abs(v[:,0]))],1:lambda v:np.c_[-v[:,2],v[:,1]+.6*(.05-np.abs(v[:,0]))],2:lambda v:np.c_[-v[:,0],-v[:,2]]}
    else:flat={0:lambda v:np.c_[-v[:,2],v[:,1]+.6*(.05-np.abs(v[:,0]))],1:lambda v:np.c_[v[:,2],v[:,1]+.6*(.05-np.abs(v[:,0]))],2:lambda v:np.c_[v[:,0],-v[:,2]]}
    col=np.asarray(color,'f')
    def draw(c):
        p=c['p0'];x,y,z=p.T;S=Cloth(c,col,.46 if kd!='sneaker' else .7,0.);sw=curve(*zip(*sorted(s['swing'])))(z);X=x-sw;so=ss(.35,.65,c['sole']);n=fbm((x,y,z),38,2,3);f=fbm((x,y,z),190,5,2);cav=np.clip(c['cav']/90,-1.5,1.5);cr=np.exp(-(noise((x*.4,y*1.4,z),(60,60,95),8)/.16)**2)*np.exp(-((z+.095)/.03)**2)*ss(.03,.05,y)
        S.mul(1+.18*n+.10*f+.30*np.clip(cav,0,1)-.22*np.clip(-cav,0,1)-.35*cr);S.h+=.00012*f-.0008*cr;S.r+=.08*n+.05*f
        if kd in('boot','work','shoe','sneaker'):
            for d in((z+.140)-.10*X*0-.25*np.abs(X)**1.0*.3,(z-.030)+.30*(y-.05)):
                l,g_=stitch(d,y+x,.002);S.h-=.0006*np.exp(-(d/.0009)**2);S.mul(1-.45*np.exp(-(d/.0009)**2)-.2*l)
        if laced:
            lc=np.clip(ss(.0,.0012,c['lace']),0,1);S.mix(lc*(1-so),laces,rough=.8);S.mul(1-.0*lc)
        # пыль и грязь понизу
        dirt=np.clip(ss(.075,.02,y)*(.5+.7*n)+.5*ss(.0,-.6,cav),0,1)*soil;S.mix(dirt*(1-so),(.27,.235,.19),rough=.82)
        scol=np.asarray(sole,'f');S.mix(so,scol,rough=.78);S.mul(1+so*(.25*n+.12*f));S.mix(so*np.clip(ss(.03,.0,y)*(.55+.8*n),0,1)*soil,(.25,.22,.18))
        if kd in('boot','work'):l=edge(y-lerp(s['sole'][1],s['sole'][0],ss(-.055,.015,z))-.0*z+.004,.0012);S.mix(so*l*.6,(.45,.36,.24))
        return S.out()
    # шнурок: выступ над гладким верхом
    lace=np.zeros(len(V),'f')
    if laced:up0,_=shoe_sdf([V[:,i] for i in range(3)],s);lace=np.clip(up0,0,.004)*(np.abs(V[:,0]-sw_at(s,V[:,2]))<.034)*(V[:,1]>.05)
    return atlas.Part(name,wt,F,label,flat,draw,None,V0,budget=.55,dens=1.2,extra=dict(sole=issole,lace=lace.astype('f'),cav=.0025),soft=.010,ring=.008)
def sw_at(s,z):return curve(*zip(*sorted(s['swing'])))(z)
# ---------------------------------------------------------------- кисть. Правая: пальцы к -Y, ладонь к -X, большой палец к -Z, начало в запястье
FINGERS=[(-.0300,.090,(.043,.026,.0215),(.0104,.0097,.0087,.0076)),(-.0095,.091,(.048,.030,.0225),(.0107,.0100,.0089,.0078)),(.0110,.086,(.044,.028,.0225),(.0101,.0094,.0085,.0074)),(.0295,.077,(.034,.020,.0195),(.0090,.0082,.0074,.0065))]
POSES=dict(relax=((14,24,14),(20,29,16),(26,33,18),(32,36,18)),grip=((58,72,40),(60,74,42),(62,74,42),(64,72,40)),wheel=((38,58,34),(40,60,35),(42,60,35),(46,58,34)),flat=((4,9,5),(5,10,5),(7,12,6),(9,14,8)),talk=((6,18,10),(14,26,14),(20,30,16),(24,32,16)),hold=((44,60,30),(47,62,32),(50,62,32),(54,60,30)))
def hand_bones(pose='relax',fem=False,thumb=None):
    """Цепочки суставов пальцев и большого пальца в системе кисти"""
    out=[];g=POSES[pose]
    for (z,l0,L,r),a in zip(FINGERS,g):
        p=np.array([.0065-.0025*abs(z/.03),-l0,z]);fan=z*1.9;t=0.;pts=[(p.copy(),r[0])]
        for k in range(3):t+=np.radians(a[k]);p=p+np.array([-np.sin(t),-np.cos(t)*np.cos(fan*(1-t*.5)),np.sin(fan*(1-t*.5))*np.cos(t)])*L[k];pts.append((p.copy(),r[k+1]))
        out.append(pts)
    a={'relax':(.55,.42,.25),'grip':(.95,.25,.45),'wheel':(.75,.30,.35),'flat':(.42,.55,.10),'talk':(.45,.62,.12),'hold':(.80,.45,.30)}[pose] if thumb is None else thumb
    p=np.array([-.006,-.024,-.022]);d=nrm(np.array([-a[0],-1.,-a[1]*1.15]));pts=[(p.copy(),.0150)];p=p+d*.044;pts.append((p.copy(),.0118));d=nrm(d+np.array([-.05-a[2]*.5,-.35,.30*a[2]+.10]));p=p+d*.032;pts.append((p.copy(),.0108));d=nrm(d+np.array([-.10-a[2]*.5,-.20,.35*a[2]+.10]));p=p+d*.0265;pts.append((p.copy(),.0082));out.append(pts)
    return out
def hand_sdf(P,pose='relax',thumb=None,plump=0.):
    x,y,z=P;B=hand_bones(pose,thumb=thumb);v=-y                                                      # расстояние от запястья
    w=curve([-.07,-.02,.0,.02,.045,.07,.09,.105],[.0275,.0265,.0275,.0315,.0385,.0415,.0405,.037])(np.clip(v,-.07,.105)).astype('f');h=curve([-.07,-.02,.0,.02,.045,.07,.09,.105],[.0215,.0195,.0195,.0195,.0175,.0150,.0125,.0105])(np.clip(v,-.07,.105)).astype('f')
    cx=-.003-.006*(z/.04)**2*ss(.02,.07,v)*np.sign(1.);cz=.0005*np.ones_like(z);q=(np.abs((x-cx)/h)**2.5+np.abs((z-cz)/w)**2.5)**(1/2.5);r=np.hypot(x-cx,z-cz);d=np.where(q>1e-3,r*(1-1/np.maximum(q,1e-3)),-np.minimum(w,h));d=np.maximum(d,np.maximum(v-.096-.004*np.cos(z*40),-.07-v))
    d=smin(d,ell(P,(-.0125,-.040,-.021),(.0125,.030,.0145),rot((1,0,0),-.32)),.014)                      # тенар
    d=smin(d,ell(P,(-.0115,-.045,.024),(.0105,.034,.0125)),.012)                                             # гипотенар
    for i,pts in enumerate(B[:4]):
        f=chain(P,pts,.0025);
        for k in(1,2):p,rr=pts[k];f=smin(f,ell(P,p+np.array([.0010,0,0]),(rr*1.03,rr*1.02,rr*1.05)),.003)      # суставы
        web=cone(P,(.000,-.060,pts[0][0][2]*.86),pts[0][0]-np.array([.004,0,0]),.0095,.0098);d=smin(d,web,.008);d=smin(d,ell(P,pts[0][0]+np.array([.0010,.001,0]),(.0112,.0120,.0098)),.006)
        d=smin(d,f,.0045) if i==0 else smin(d,f,.0035)
    t=chain(P,B[4],.004);d=smin(d,cone(P,(-.004,-.012,-.012),B[4][0][0],.016,.0148),.012);d=smin(d,t,.009);d=smin(d,cone(P,B[4][1][0]+np.array([.002,-.004,.004]),(-.004,-.066,-.024),.0075,.0095),.012)
    return d-plump
def hand(pose='relax',side=1,size=1.,frame=np.eye(3),wrist=(0,0,0),fem=False,glove=None,name='hand',thumb=None):
    """frame - столбцы: направления осей кисти в мире для правой руки"""
    g=Grid((-.115,-.215,-.095),(.045,.055,.060),.0019);pl=-.0012 if fem else 0.;pl=.0021 if glove else pl;d=hand_sdf(g.P,pose,thumb,pl);B=hand_bones(pose,thumb=thumb);x,y,z=g.P
    if glove:d=smin(d,box(g.P,(-.002,.030,0),(.026,.026,.034),.018),.012);d=d-.0010*fbm(g.P,42,4,3)
    d=np.maximum(d,y-.045);V,Q=nets(d,g.lo,g.dx);V=smooth(V,Q,2,.5);T=quads2tris(V,Q);k=components(len(V),T);V,T,_=compact(V,T[k[T[:,0]]==np.bincount(k).argmax()]);nf=nrm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]))
    # панели: тыл и ладонь. Нормаль у согнутых пальцев сравнивается с тылом своего звена
    segs=[(b[i][0],b[i+1][0],j) for j,b in enumerate(B) for i in range(3)];c=V[T].mean(1);best=np.full(len(c),9.);dors=np.tile([1.,0,0],(len(c),1));fid=np.full(len(c),-1)
    for a,b_,j in segs:
        t=np.clip(((c-a)@(b_-a))/((b_-a)@(b_-a)),0,1);q=np.linalg.norm(c-a-t[:,None]*(b_-a),axis=1);ax=nrm(b_-a);dr=nrm(np.cross(np.array([0,0,1.]),ax)*-1) if j<4 else nrm(np.array([.55,-.1,-.85])-ax*(np.array([.55,-.1,-.85])@ax));m=(q<best)&(q<.016)&((c[:,1]<-.088)|(j==4));best[m]=q[m];dors[m]=dr if (dr@np.array([1.,0,0]) if j<4 else 1)>-.99 else -dr;fid[m]=j
    dors[(fid>=0)&(fid<4)]*=np.sign(1.)
    label=np.where((nf*dors).sum(1)>-.10,0,1)
    from scipy.sparse.csgraph import connected_components
    for _ in range(4):                                                                                      # сгладить границу панелей
        vv=np.zeros(len(V));cnt=np.zeros(len(V))
        for i in range(3):np.add.at(vv,T[:,i],label);np.add.at(cnt,T[:,i],1)
        label=((vv/np.maximum(cnt,1))[T].mean(1)>.5).astype(int)
    e_=edges_of(T);f_=np.tile(np.arange(len(T)),3);o_=np.lexsort((np.sort(e_,1)[:,1],np.sort(e_,1)[:,0]));se=np.sort(e_,1)[o_];ff=f_[o_];sm=np.nonzero((se[1:]==se[:-1]).all(1))[0];a_,b2=ff[sm],ff[sm+1];ok=label[a_]==label[b2];G=sp.coo_matrix((np.ones(ok.sum()),(a_[ok],b2[ok])),shape=(len(T),len(T)));cc=connected_components(G,directed=False)[1];sz=np.bincount(cc)
    for l in(0,1):
        ids=np.unique(cc[label==l]);main=ids[np.argmax(sz[ids])];bad=(label==l)&(cc!=main);label[bad]=1-l
    flat={0:lambda v:np.c_[-v[:,2],v[:,1]+.35*v[:,0]],1:lambda v:np.c_[v[:,2],v[:,1]+.35*v[:,0]]}
    if side<0:flat={0:lambda v:np.c_[v[:,2],v[:,1]+.35*v[:,0]],1:lambda v:np.c_[-v[:,2],v[:,1]+.35*v[:,0]]}
    R=np.asarray(frame,float);M=np.array([side,1,1]);W=((V*size)@R.T+np.asarray(wrist))*M;F=T if side>0 else T[:,[0,2,1]]
    tips=[(b[2][0],b[3][0],b[3][1],j) for j,b in enumerate(B)]
    def draw(c):
        p=c['p0'];x,y,z=p.T
        if glove:
            S=Cloth(c,glove,.82,0.);n=fbm((x,y,z),60,3,3);palm=ss(-.006,-.012,x+.006*0)*ss(-.02,-.04,y);S.mul(1+.22*n);S.h+=.0002*uvn(c,(700,700),2)
            S.mix(ss(.35,.65,c['palm']),np.asarray(glove)*.55+np.array([.05,.04,.02]),rough=.7);S.mul(1+.3*np.clip(c['cav']/120,-1,1));l,g_=stitch(y-.004,z,.0);S.mul(1-.4*l);return S.out()
        S=Cloth(c,(.93,.90,.89),.52,1.);n=fbm((x,y,z),45,3,3);f=fbm((x,y,z),420,6,2);cav=np.clip(c['cav']/160,-1.4,1.4);pm=ss(.3,.7,c['palm']);S.mul(1+.05*n+.05*f+.05*cav);S.h+=.00006*f
        S.col*=np.where(pm[:,None]>.5,np.array([1.03,.99,.97]),1.)
        for j,b in enumerate(B):                                                                                 # покраснение суставов и складки
            for q in(1,2):
                a=b[q][0];r2=np.linalg.norm(p-a-np.array([.006,0,0]),axis=1);g=np.exp(-(r2/.011)**2)*(1-pm);S.col*=1-g[:,None]*np.array([.03,.15,.16]);S.h+=-.00035*g*np.maximum(np.sin((y+.4*x)*2600+3*noise((x,y,z),90,2)),0)
            a=b[0][0];r2=np.linalg.norm(p-a-np.array([.010,0,0]),axis=1);g=np.exp(-(r2/.013)**2)*(1-pm);S.col*=1-g[:,None]*np.array([.02,.12,.12])
        ve=np.exp(-(noise((x*0,y*.45,z),(1,38,48),12)/.10)**2)*(1-pm)*ss(-.095,-.06,y)*ss(.05,.0,y);S.col*=1-ve[:,None]*np.array([.10,.05,.03]);S.h+=.0003*ve
        for a,b_,r,j in tips:                                                                                     # ногти
            ax=nrm(b_-a);dr=nrm(np.cross(np.array([0,0,1.]),ax)*-1) if j<4 else nrm(np.array([.55,-.1,-.85])-ax*(np.array([.55,-.1,-.85])@ax));dr=dr if j==4 or dr[0]>-.5 or True else -dr;s_=np.cross(ax,dr);q=p-b_;t=q@ax;w_=q@s_;up=q@dr
            hw=r*.80;dn=rbox(w_,t,0,-.0025,hw,.0072 if j<4 else .0085,hw*.72);m=ss(.0004,-.0004,dn)*(up>r*.18)*(up<r*1.6);S.mix(m,np.array([.99,.90,.87]),rough=.30);S.h+=.00035*m-.0004*np.exp(-(dn/.0008)**2)*(up>0);S.mul(1-.25*np.exp(-(dn/.0007)**2)*(up>r*.1));S.mix(m*ss(.0040,.0050,t+.0)*.45,(1.02,.97,.92),tint=.6)
        return S.out()
    pv=np.zeros(len(V),'f');cn=np.zeros(len(V),'f')
    for i in range(3):np.add.at(pv,T[:,i],label);np.add.at(cn,T[:,i],1)
    p=atlas.Part(name,W,F,label,flat,draw,None,V,budget=.7,dens=1.7,extra=dict(palm=(pv/np.maximum(cn,1)).astype('f'),cav=.0022),soft=.006,ring=.006);p.bones=B;return p
if __name__=='__main__':
    P=[shoe('boot',1),shoe('boot',-1),shoe('sneaker',1,at=(.30,0),color=(.55,.56,.58),laces=(.8,.8,.78),sole=(.75,.74,.7)),shoe('lady',1,at=(.46,0),color=(.09,.07,.065)),shoe('work',1,at=(.63,0),color=(.10,.085,.07)),shoe('pump',1,at=(.80,0),color=(.05,.045,.05)),shoe('shoe',1,at=(.96,0),color=(.12,.075,.045))]
    Hn=[hand('relax',1,wrist=(-.35,.5,0)),hand('grip',1,wrist=(-.15,.5,0)),hand('wheel',1,wrist=(.05,.5,0)),hand('flat',1,wrist=(.25,.5,0)),hand('talk',1,wrist=(.45,.5,0)),hand('relax',1,wrist=(.65,.5,0),glove=(.18,.17,.15)),hand('relax',-1,wrist=(-.85,.5,0))];P+=Hn
    t0=time.time()
    for q in P:q.prepare()
    atlas.occlude(P,reach=(.012,.12));S=2048;atlas.place(P,S,.6);A,B,m=atlas.bake(P,S);print('готово',round(time.time()-t0,1));skin=srgb2lin(np.array([.80,.60,.50]));v=View()
    for q in P:
        L=atlas.lod(q,1500 if q not in Hn else 1800);alb=srgb2lin(A[...,:3])*(1+(skin-1)*A[...,3:4]);v.add(L['V'],L['T'],L['N'],(1,1,1),L['uv']/S,L['tan'],dict(albedo=alb,normal=B[...,:2],ao=B[...,2],rough=B[...,3]),spec=.04,sss=.6 if q in Hn else 0)
    im=[v.shoot((x+.45,.33,-.62),(x,.07,-.05),24,(700,560),aa=2) for x in(.098,.30,.46,.63,.80,.96)]+[v.shoot((x+.52,.52,-.35),(x,.42,0),25,(700,560),aa=2) for x in(-.35,-.15,.05,.45,.65)]+[v.shoot((-.35-.6,.50,-.12),(-.35,.42,0),25,(700,560),aa=2)]
    sheet(im,TMP/'t_limbs.jpg',4)
