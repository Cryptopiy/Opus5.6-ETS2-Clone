"""Лица: метки на портретах, подгонка базовой головы, перенос кожи с villagers.png и operator.png в общую развёртку."""
from core import *
from scipy.ndimage import label
import skull,atlas
from scipy.interpolate import RBFInterpolator
from PIL import Image
# метки в пикселях; первая точка пары - слева на снимке (правая сторона человека, +X)
LM=dict(
 mann=dict(img='villagers.png',eyeO=((256.3,222.7),(406.3,221.7)),eyeI=((302.5,219.8),(354.4,222.7)),eyeU=((284,210),(375.6,209.6)),eyeL=((280.4,221.7),(377.5,221.2)),iris=((279.4,216),(376,214.6)),browI=((307.3,199.6),(346.7,198.6)),browP=((282,194.8),(374.6,192.9)),browO=((238,209),(417,207.3)),
   nasion=(330,213),tip=(331.3,263),alar=((301,272.7),(364,271.7)),sub=(332,283.3),nostril=((312,276),(353.5,275.6)),corner=((289.6,312.7),(375.6,310.8)),stomion=(333.3,316.5),lipU=(332.7,305.4),lipL=(333.8,330.4),chin=(333.3,390),side=[(240,221.7,434.6),(300,224.7,436),(340,235.3,427.4),(370,255.5,409)],temple=(200,222.3,427),earO=((200.6,255),(457,255)),earL=((218.8,297.7),(440,293.8)),neck=(390,243,420.8),hair=111),
 frau=dict(img='villagers.png',eyeO=((868.7,244.8),(1020.6,236.5)),eyeI=((922.5,242),(967.7,238.5)),eyeU=((897.5,226.5),(992.7,221.7)),eyeL=((896.5,243),(992.7,237.7)),iris=((897,236),(991.7,230.8)),browI=((919.6,216),(966.7,214)),browP=((892.7,212),(1002.3,206.3)),browO=((861.5,220.8),(1027.3,213)),
   nasion=(945.6,234),tip=(950,287),alar=((921.5,291),(975.8,288)),sub=(950,305),nostril=((930,297.7),(965.8,296)),corner=((904,328),(997.5,322.7)),stomion=(950.4,332),lipU=(951.3,321.7),lipL=(951.3,346.7),chin=(952.3,400),side=[(240,847.5,1041),(300,855,1045),(340,861.5,1040.8),(370,881,1023.5),(390,910,995.6)],temple=(200,849.4,1040),earO=((820.6,232),(1073.5,232)),earL=((851,309),(1054,300.6)),neck=(400,879,1027),hair=120),
 alter=dict(img='villagers.png',eyeO=((254.6,827.5),(405.6,824.6)),eyeI=((302.7,822.7),(357.5,821)),eyeU=((283.5,815),(377.7,811.5)),eyeL=((281.5,822.7),(376.7,821)),iris=((281.5,818.8),(377.7,816)),browI=((302.7,796.7),(354.6,795.8)),browP=((270,793),(385.4,790)),browO=((246,811),(413.3,810)),
   nasion=(329.6,815),tip=(330.6,868.8),alar=((298.5,872.7),(367,871.7)),sub=(330.6,893.8),nostril=((307.5,880.4),(355.6,879.4)),corner=((281.5,914),(383.5,910.8)),stomion=(330.6,919),lipU=(330.6,914),lipL=(331.5,931),chin=(333.5,993),side=[(840,221,440.2),(900,225.8,433.5),(940,235.4,424.8),(970,254.6,408.5),(985,277.7,387.3)],temple=(780,233.5,422),earO=((182.5,832),(473.8,824.6)),earL=((215,909),(441,901.5)),neck=(1000,248,413),hair=680),
 brille=dict(img='villagers.png',eyeO=((870.2,825.6),(1019.2,822.7)),eyeI=((917.7,822.7),(970.8,821.7)),eyeU=((894.2,814),(994.2,810.8)),eyeL=((894.2,825.6),(994.2,822.3)),iris=((894.2,820.4),(994.2,816)),browI=((923,794.8),(959.6,792.9)),browP=((892.3,790),(1000,786)),browO=((859.6,798.7),(1027,795.8)),
   nasion=(943.3,816),tip=(948,867),alar=((912,871.7),(982.7,868.8)),sub=(947,886),nostril=((927,879.4),(970.2,877.5)),corner=((901,917),(1000,912)),stomion=(949,919),lipU=(949,908.3),lipL=(950,932),chin=(952,991),side=[(840,843,1049),(900,850.4,1050.4),(940,858.7,1044),(970,878.8,1027),(985,902,1007.7)],temple=(780,842.7,1037),earO=((816.3,836),(1076,832)),earL=((844.2,911.5),(1055.8,902)),neck=(1000,866,1040),hair=706),
 fahrer=dict(img='operator.png',eyeO=((183.4,460.6),(466.3,459.7)),eyeI=((275.6,456.6),(375.6,455.6)),eyeU=((235,440),(416.3,440)),eyeL=((235,461.9),(416.3,461.9)),iris=((236,450.3),(416.3,450.3)),browI=((299,425.3),(356.9,423.8)),browP=((222.5,414.4),(425.6,414.4)),browO=((163,439.4),(488,436.3)),
   nasion=(330.3,439.4),tip=(331.9,544),alar=((277.2,567.5),(388,567.5)),sub=(333.4,583),nostril=((302,567.5),(363,567.5)),corner=((260,655),(410,655)),stomion=(333.4,649.4),lipU=(331.9,631.6),lipL=(333.4,676.9),chin=(335,794),side=[(500,133.4,516),(620,137.5,513),(700,150.6,500),(740,183.4,463),(770,225.6,422.5)],temple=(420,136.6,502),earO=((73,495.6),(564.7,495.6)),earL=((122.5,612.8),(521,611.9)),neck=(810,142.8,502),hair=245))
IPD=dict(mann=63.6,frau=61.5,alter=63.0,brille=64.,fahrer=64.)
# сдвиги по глубине относительно базы, мм (минус - вперёд): переносица, кончик носа, надбровье, скулы, губы, подбородок, лоб
DEPTH=dict(mann=dict(tip=0,brow=.5,chin=1.),frau=dict(tip=4.0,nasion=1.2,brow=4.0,chin=2.0,sub=1.5,lips=-.3,cheek=-.5,brow0=3.5,lobe=1.),alter=dict(tip=-2.5,brow=-.5,chin=-1.5,sub=1.5,lips=3.0,cheek=1.),brille=dict(tip=2.5,brow=1.,lips=-3.2,chin=.5,sub=-1.),fahrer=dict(tip=-.5,brow=0.))
class Head:
    """Общая сетка головы и развёртка"""
    def __init__(s,dx=1.1):
        s.V,s.Q=skull.build(dx);s.T=quads2tris(s.V,s.Q);s.N=vnormals(s.V,s.T);s.S=scene(s.V,s.T)
    def front(s,p):
        """Точки на поверхности спереди по (x,y)"""
        p=np.atleast_2d(np.asarray(p,float));o=np.c_[p,np.full(len(p),-300.)].astype('f');q=s.S.run(o,np.tile(np.array([0,0,1.],'f'),(len(p),1)),output=True);return np.c_[p,-300+q['tfar']]
    def silhouette(s,y,sd,zmax=None):
        """Контур лица без шеи и ушей на уровне y"""
        z=np.interp(y,[-122,-112,-100,-85,-65,-40],[-6,4,20,42,66,70]) if zmax is None else zmax;m=(np.abs(s.V[:,1]-y)<1.3)&(s.V[:,2]<z)&(s.V[:,0]*sd>0);v=s.V[m];return v[np.argmax(v[:,0]*sd)]
def fit(H,name,relax_=.6):
    """Смещение базовой головы к человеку. -> функция точек (мм базы) -> (мм человека), перевод в пиксели"""
    L=LM[name];D=DEPTH[name];A,B=(np.array(q,float) for q in L['iris']);c=(A+B)/2;s=IPD[name]/np.linalg.norm(B-A);a=np.arctan2(*(B-A)[::-1]);ca,sa=np.cos(-a),np.sin(-a);R=np.array([[ca,-sa],[sa,ca]])
    mm=lambda p:((np.asarray(p,float)-c)@R.T)*np.array([-s,-s]);px=lambda m:((np.asarray(m)[:,:2]*np.array([-1/s,-1/s]))@R)+c;src=[];dst=[]
    def add(b,t,dz=0.,w=1):b=np.asarray(b,float);b3=H.front(b)[0] if len(b)==2 else b;src.append(b3);dst.append(np.r_[mm(t),b3[2]+dz])
    pr=lambda k,xy,dz=0.:[add((xy[0]*sg,xy[1]),L[k][i],dz) for i,sg in enumerate((1,-1))]
    pr('eyeO',(46.8,.4));pr('eyeI',(17.,-1.9));pr('eyeU',(31,5.4));pr('eyeL',(31.5,-5.8));pr('browI',(11,14.5),D.get('brow0',D.get('brow',0)));pr('browP',(35,19.5),D.get('brow',0));pr('browO',(53,12),D.get('brow',0)*.6)
    add((0,3.),L['nasion'],D.get('nasion',0));add((0,-38.5),L['tip'],D.get('tip',0));pr('alar',(17.2,-42),D.get('tip',0)*.25);add((0,-52.),L['sub'],D.get('sub',0));pr('nostril',(6.6,-48.6),D.get('tip',0)*.6);pr('corner',(25,-76.3),D.get('lips',0)*.3);add((0,-74.9),L['stomion'],D.get('lips',0));add((0,-66.8),L['lipU'],D.get('lips',0));add((0,-85.5),L['lipL'],D.get('lips',0)*.8)
    add(np.array([0,-121.,-22.]),L['chin'],D.get('chin',0));add((0,-104),np.array(L['lipL'])*.42+np.array(L['chin'])*.58,D.get('chin',0))
    # вертикальное соответствие уровней по чертам лица
    ys=np.array([19.5,0,-38.5,-52,-74.9,-85.5,-121]);yt=np.array([mm(p)[1] for p in(np.mean(L['browP'],0),c,L['tip'],L['sub'],L['stomion'],L['lipL'],L['chin'])]);inv=lambda y:float(np.interp(y,yt[::-1],ys[::-1])) if yt[-1]<=y<=yt[0] else (ys[0]+(y-yt[0])*.95 if y>yt[0] else ys[-1]+(y-yt[-1]))
    for py,x0,x1 in L['side']+[L['temple'],L['neck']]:
        for x,sg in((x0,1),(x1,-1)):
            t=mm((x,py));b=H.silhouette(inv(t[1]),sg,None if (py,x0,x1)!=L['neck'] else 95);src.append(b);dst.append(np.r_[t,b[2]+(t[1]-b[1])*0.])
    for i,sg in enumerate((1,-1)):                                                                                     # уши целиком сдвигаются вместе
        for k,b in(('earO',(83.5,-12.,103.)),('earL',(75.,-53.,88.))):t=mm(L[k][i]);src.append(np.array([b[0]*sg,b[1],b[2]]));dst.append(np.r_[t,b[2]])
    src,dst=np.array(src),np.array(dst);k=np.median((np.linalg.norm(dst[:,:2],axis=1)/np.maximum(np.linalg.norm(src[:,:2],axis=1),1))[np.linalg.norm(src[:,:2],axis=1)>40]);an=np.array([[0,109,62],[0,36,150],[45,85,60],[-45,85,60],[0,80,130],[60,20,125],[-60,20,125],[0,72,-6],[30,70,0],[-30,70,0],[0,-205,45],[60,-205,95],[-60,-205,95],[0,-205,140],[0,-60,118.]],float);wy=1.;ad=an*np.array([k,1.,1.])*(.35)+an*.65
    f=RBFInterpolator(np.concatenate([src,an]),np.concatenate([dst,ad])-np.concatenate([src,an]),kernel='thin_plate_spline',smoothing=relax_);return (lambda P:np.asarray(P,float)+f(np.asarray(P,float))),px,mm
POLY=dict(
 mann=[(283,120),(300,112),(345,108),(390,114),(404,132),(415,158),(421,200),(428,240),(431,262),(432,300),(427,340),(407,372),(375,392),(333,400),(290,392),(258,370),(238,338),(229,300),(228,250),(228,205),(242,190),(262,172),(277,152),(281,132)],
 frau=[(905,130),(935,130),(958,134),(980,150),(994,174),(1006,192),(1018,209),(1028,232),(1036,252),(1040,280),(1041,310),(1036,340),(1020,367),(995,386),(952,397),(911,387),(884,368),(866,340),(859,300),(854,250),(854,208),(860,188),(872,163),(888,145)],
 alter=[(262,728),(290,706),(330,698),(376,702),(400,718),(419,748),(424,780),(430,815),(434,860),(430,900),(421,940),(405,967),(385,983),(333,990),(279,983),(257,967),(239,940),(230,900),(226,860),(228,820),(237,780),(244,750)],
 brille=[(868,722),(890,710),(945,706),(1000,712),(1018,728),(1027,752),(1032,782),(1040,812),(1045,840),(1046,900),(1040,938),(1024,967),(1005,984),(952,993),(904,984),(882,967),(863,938),(854,900),(848,850),(848,800),(848,762),(855,738)],
 fahrer=[(172,290),(200,275),(260,268),(325,262),(390,266),(440,276),(468,296),(484,335),(494,380),(502,430),(509,500),(509,600),(507,650),(496,700),(461,740),(421,770),(335,800),(227,770),(185,740),(154,700),(142,650),(140,600),(140,500),(148,430),(154,380),(160,335)])
FRAMES=[[(857,800),(895,797),(925,802),(932,812),(930,830),(920,848),(905,856),(880,857),(864,850),(856,836),(853,815),(857,800)],[(960,805),(972,795),(1000,793),(1025,796),(1035,806),(1035,830),(1027,846),(1008,853),(985,853),(972,845),(963,828),(958,812),(960,805)],[(930,807),(945,804),(960,806)],[(856,806),(828,819)],[(1034,800),(1060,812)]]
def polymask(name,size=1254):
    from PIL import ImageDraw
    im=Image.new('L',(size*2,size*2),0);ImageDraw.Draw(im).polygon([(x*2,y*2) for x,y in POLY[name]],fill=255);m=np.asarray(im.resize((size,size),Image.BILINEAR))>127;return distance_transform_edt(m)-distance_transform_edt(~m)
def segdist(p,lines):
    d=np.full(len(p),1e9)
    for l in lines:
        l=np.array(l,float)
        for a,b in zip(l,l[1:]):t=np.clip(((p-a)@(b-a))/((b-a)@(b-a)),0,1);d=np.minimum(d,np.linalg.norm(p-a-t[:,None]*(b-a),axis=1))
    return d
def features(p):
    """Мягкие маски черт в координатах базы (мм): глаза, брови, губы, нос, борода, лоб"""
    x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];f=ss(40,20,z);E=lambda cx,cy,a,b,s=.35:np.exp(-(np.maximum(np.hypot((x-cx)/a,(y-cy)/b)-1,0)/s)**2)*f
    br=np.exp(-((y-np.interp(x,[8,20,36,55],[13.5,18.,20.5,11.5]))/4.6)**2)*ss(5,10,x)*ss(58,52,x)*f;lips=np.exp(-(np.maximum(np.abs(y+76)/np.interp(x,[0,15,25,28],[10.5,8.5,2.5,1.]) -1,0)/.25)**2)*ss(28,25,x)*f
    beard=ss(-44,-60,y+.10*(z-20)*0)*ss(-136,-122,y)*(1-lips);beard=np.maximum(beard*ss(98,74,z),ss(-20,-40,y)*ss(46,58,z)*ss(86,78,z)*ss(-122,-110,y));mou=np.exp(-(np.maximum(np.hypot(x/28,(y+59.5)/6.5)-1,0)/.3)**2)*f*(1-lips)
    return dict(eye=E(32,0,17,8.5),brow=br,lips=lips,nose=E(0,-34,18,20),beard=np.clip(beard,0,1),mous=mou,fore=ss(24,32,y)*ss(75,60,y)*ss(35,0,z))
def sh(n):x,y,z=n.T;return np.stack([np.ones_like(x),x,y,z,x*y,y*z,3*z*z-1,x*z,x*x-y*y],1)
class Atlas:
    """Единая развёртка головы: панели лица, затылка и ушей, тексели с координатами базы"""
    def __init__(s,H,size=1024):
        V,T=H.V,H.T;Q=[np.abs(V[:,0]),V[:,1],V[:,2]];e=skull.ear(Q)<skull.base([V[:,0],V[:,1],V[:,2]],False)-.35;V,T,keep=compact(V,T);lab=components(len(V),T);V,T,k2=compact(V,T[lab[T[:,0]]==np.bincount(lab).argmax()]);s.keep=keep[k2];e=e[s.keep];s.V,s.T=V,T;N=vnormals(V,T);c=V[T].mean(1);nf=nrm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]));isear=e[T].sum(1)>1;sd=np.sign(c[:,0]);out=nrm(np.array([.90,.02,.42]));fr=(nf*np.array([1,1,1.])*np.c_[sd,np.ones(len(sd)),np.ones(len(sd))])@out>-.05
        face=c[:,2]-100+np.maximum(0,c[:,1]-20)*1.1<0;lab=np.where(isear,np.where(sd>0,2,3)+np.where(fr,0,2),np.where(face,0,1))
        for it in range(3):
            for q in range(6):                                                                                   # отдельные островки присоединяются к соседям
                m=lab==q
                if not m.any():continue
                cc=components(len(V),T[m]);w=cc[T[m][:,0]];big=np.bincount(w).argmax();bad=np.nonzero(m)[0][w!=big]
                if len(bad):lab[bad]=0 if q in(2,3,4,5) else 1-q
        R=72.;flat={0:lambda v:np.c_[-np.arctan2(v[:,0],-(v[:,2]-60))*R,v[:,1]],1:lambda v:np.c_[v[:,0],-np.arctan2(v[:,2]-55,np.maximum(v[:,1]+60,1e-3)*.75)*95]}
        ax=lambda sg,b:(lambda v:np.c_[(v[:,2]-95)*(1 if sg>0 else -1)*(1 if not b else -1),v[:,1]])
        flat.update({2:ax(1,0),3:ax(-1,0),4:ax(1,1),5:ax(-1,1)});s.part=atlas.Part('head',V,T,lab,flat,None,None,V,budget=1,dens=1,soft=0.,ring=3.2);s.part.dens=1000.;s.part.prepare()
        for q in s.part.panels:q['w']=dict([(0,1.),(1,.42),(2,.95),(3,.95),(4,.5),(5,.5)])[q['id']]
        s.size=size;s._pack();s._raster()
    def _pack(s):
        P=s.part.panels;lo,hi=1.,5.;best=None
        for _ in range(18):
            k=(lo+hi)/2;S=[tuple(np.ceil((q['hi']-q['lo'])*k*q['w'])+8) for q in P]+[(108,108)];pos,rt,H=pack(S,s.size)
            if H<=s.size:lo=k;best=(k,pos,rt)
            else:hi=k
        k,pos,rt=best;s.eye=(pos[-1][0]+4,pos[-1][1]+4,100);
        for q,(x,y),r in zip(P,pos,rt):
            a=k*q['w'];u=(q['uv']-q['lo'])*a+4;h=(q['hi']-q['lo'])*a+8;q['px']=np.c_[x+u[:,1],y+u[:,0]] if r else np.c_[x+u[:,0],y+h[1]-u[:,1]];q['rot']=r;q['k']=a
        s.mm=1/k;print(f'  голова: {1/k:.2f} мм на тексель лица')
    def _raster(s):
        S=s.size;s.face=np.full((S,S),-1,'i4');s.bary=np.zeros((S,S,3),'f');s.pan=np.full((S,S),-1,'i1')
        for q in s.part.panels:
            lo=np.maximum(np.floor(q['px'].min(0)).astype(int)-1,0);hi=np.minimum(np.ceil(q['px'].max(0)).astype(int)+1,S);W,H=hi-lo;f,b=raster(q['px']-lo,q['T'],W,H);sl=(slice(lo[1],hi[1]),slice(lo[0],hi[0]));m=(f>=0)&(s.face[sl]<0);gf=np.where(f>=0,f,0);q['tid']=q['vert'][q['T']];s.face[sl][m]=0;tri=q['tid'][gf];s.bary[sl][m]=b[m]
            if not hasattr(s,'tri'):s.tri=np.zeros((S,S,3),'i4')
            s.tri[sl][m]=tri[m];s.pan[sl][m]=q['id']
        s.mask=s.pan>=0;s.t=s.tri[s.mask];s.w=s.bary[s.mask];s.p=s.at(s.V)
    def at(s,A):
        """Вершинное поле в текселях"""
        return sum(A[s.t[:,k]]*(s.w[:,k:k+1] if A.ndim>1 else s.w[:,k]) for k in range(3))
    def image(s,a):o=np.zeros((s.size,s.size)+a.shape[1:],'f');o[s.mask]=a;return bleed(o,s.mask)
    def blur(s,a,mm):
        """Размывание в пределах панелей, радиус в мм лица"""
        o=np.zeros(a.shape,'f');A=np.zeros((s.size,s.size)+a.shape[1:],'f');A[s.mask]=a
        for q in s.part.panels:
            m=s.pan==q['id'];sg=mm*q['k'];w=gaussian_filter(m.astype('f'),sg);x=np.where(m[...,None] if a.ndim>1 else m,A,0);b=np.stack([gaussian_filter(x[...,i],sg) for i in range(a.shape[1])],-1)/np.maximum(w,1e-4)[...,None] if a.ndim>1 else gaussian_filter(x,sg)/np.maximum(w,1e-4);o[m[s.mask]]=b[m]
        return o
def harmonic(V,T,known,val,w=200.):
    """Гладкое продолжение значений по поверхности"""
    L,M=laplace(V,T);W=known*w*M;A=(L+sp.diags(W+1e-9*M)).tocsc();return spl.splu(A).solve(W[:,None]*val)
class Source:
    """Портрет, разложенный на ровный тон и рельефную деталь в общей развёртке"""
    def __init__(s,H,A,name):
        s.name=name;s.warp,s.px,s.mm=fit(H,name);s.V=s.warp(A.V);s.N=vnormals(s.V,A.T);im=srgb2lin(np.asarray(Image.open(OUT/LM[name]['img']).convert('RGB')).astype('f')/255);sd=polymask(name).astype('f');p=A.p;F=features(p);s.F=F;q=s.px(A.at(s.V));N=nrm(A.at(s.N));face=A.pan[A.mask]==0
        c=tex(im,q/1254.);m=np.clip(tex(sd,q/1254.)/7,0,1);m=ss(0,1,m)*ss(.05,.28,-N[:,2])*face*ss(58,40,p[:,2]+.25*np.maximum(-60-p[:,1],0))
        if name=='brille':d=segdist(q,FRAMES);fr=ss(9,5,d);m=m*(1-fr)
        # выравнивание съёмочного света по нормалям
        skinm=m*(1-F['brow'])*(1-F['eye'])*(1-F['lips'])*(1-(F['beard'] if name in('mann','brille','fahrer') else 0)*.9)*(1-(F['mous'] if name in('mann','brille','fahrer') else 0));B=sh(N);lum=np.log(np.maximum(c@np.array([.3,.55,.15],'f'),.004));w=np.sqrt(skinm+1e-6);k=skinm>.3;med=np.median(lum[k]);G=np.vstack([B[k]*w[k][:,None],np.eye(9)*np.sqrt(k.sum())*np.r_[.001,np.full(8,.10)]]);r=np.linalg.lstsq(G,np.r_[(lum[k]-med)*w[k],np.zeros(9)],rcond=None)[0];shade=B@r-B[k].mean(0)@r;c=c*np.exp(-.62*np.clip(shade,-1.1,.8))[:,None]
        s.skin=np.median(c[k],0);s.c=c;s.m=m
        # ровный тон кожи: продолжение по поверхности головы
        vm=np.zeros(len(A.V));vc=np.zeros((len(A.V),3));cn=np.zeros(len(A.V));cb=A.blur(c*skinm[:,None],2.2)/np.maximum(A.blur(skinm,2.2),1e-3)[:,None]
        for i in range(3):
            np.add.at(cn,A.t[:,i],A.w[:,i]);np.add.at(vm,A.t[:,i],A.w[:,i]*skinm)
            for j in range(3):np.add.at(vc[:,j],A.t[:,i],A.w[:,i]*skinm*cb[:,j])
        vc/=np.maximum(vm,1e-6)[:,None];known=np.clip(vm/np.maximum(cn,1e-6),0,1);prior=np.tile(s.skin,(len(A.V),1));vv=A.V;ear=np.exp(-(np.maximum(np.hypot((vv[:,2]-95)/24,(vv[:,1]+22)/36)-1,0)/.25)**2)*(np.abs(vv[:,0])>62);prior=prior*(1+ear[:,None]*np.array([.06,-.13,-.14]));neck=ss(-112,-135,vv[:,1]);prior=prior*(1-neck[:,None]*np.array([.10,.13,.13]))
        k=known*(1-ear)*(1-neck);s.tone=harmonic(A.V,A.T,k*1.+.0004,(vc*k[:,None]+prior*.0004)/(k+.0004)[:,None]) if False else harmonic(A.V,A.T,k+.004*(1+60*ear+20*neck),(vc*k[:,None]+prior*(.004*(1+60*ear+20*neck))[:,None])/(k+.004*(1+60*ear+20*neck))[:,None]);s.base=A.at(s.tone.astype('f'))
        s.ratio=c/np.maximum(s.base,1e-3)
PMM=.3555;PZ=1072.3;PY=450.3
class Side:
    """Профиль водителя: ухо, щетина и кожа щеки сбоку как отношение к его ровному тону"""
    def __init__(s,A,F):
        im=srgb2lin(np.asarray(Image.open(OUT/'operator.png').convert('RGB')).astype('f')/255);p=A.at(F.V);N=nrm(A.at(F.N));q=np.c_[PZ-p[:,2]/PMM,PY-p[:,1]/PMM];g=im.mean(-1);bg=np.abs(im-im[30,1000]).max(-1)<.045;lb,_=label(bg);ids=np.unique(np.r_[lb[0,640:],lb[:,-1]]);bg=np.isin(lb,ids[ids>0]);fg=distance_transform_edt(~bg|(np.arange(1254)[None]<640)).astype('f');c=tex(im,q/1254.);w=ss(.12,.45,np.abs(N[:,0]))*ss(2,9,tex(fg,q/1254.))*(q[:,0]>632)*ss(-150,-138,A.p[:,1]);s.c=c;s.w=w
        lum=c@np.array([.3,.55,.15],'f');s.ratio=c/np.maximum(F.base,1e-3);s.dark=ss(.10,.05,lum)
def pores(p,seed=0,amp=1.):
    """Мелкая неровность тона кожи"""
    P=(p[:,0],p[:,1],p[:,2]);a=fbm(P,(.75,.75,.75),seed,2);b=fbm(P,(.16,.16,.16),seed+5,3);c=noise(P,1.6,seed+9);return amp*(.030*a+.035*b-.030*np.clip(c-.9,0,2))
def bands(A,R):
    """log-деталь: тонкая, морщины, крупные пятна"""
    l=np.log(np.clip(R,.02,6));a=A.blur(l,.55);b=A.blur(l,3.6);return l-a,a-b,b
if __name__=='__main__':
    H=Head(1.1);t=time.time();A=Atlas(H);print('развёртка',round(time.time()-t,1));rows=[];im=[]
    for n in LM:
        S=Source(H,A,n);print(n,round(time.time()-t,1),'кожа',(lin2srgb(S.skin)*255).round());c=S.base*(1-S.m[:,None])+S.c*S.m[:,None];I=A.image(c);im.append((lin2srgb(I)*255).clip(0,255).astype('u1')[::2,::2]);X=S.V*.001;v=View()
        for q in A.part.panels:pass
        P=np.concatenate([X[q['vert']] for q in A.part.panels]);b=np.cumsum([0]+[len(q['vert']) for q in A.part.panels]);T=np.concatenate([q['T'][np.isin(np.arange(len(q['T'])),np.arange(len(q['T'])))]+b[i] for i,q in enumerate(A.part.panels)]);uv=np.concatenate([q['px'] for q in A.part.panels])/A.size;NN=np.concatenate([S.N[q['vert']] for q in A.part.panels]);v.add(P,T,NN,(1,1,1),uv,maps=dict(albedo=I),rough=.52,spec=.03,sss=.6)
        rows+=[v.shoot((0,-.02,-1.3),(0,-.03,0),15.5,(420,480),ground=False),v.shoot((.75,.0,-1.05),(0,-.03,.02),15.5,(420,480),ground=False),v.shoot((1.3,.0,0),(0,-.03,.05),15.5,(420,480),ground=False)]
    sheet(im,TMP/'t_atlas.jpg',3);sheet(rows,TMP/'t_faces.jpg',6)
