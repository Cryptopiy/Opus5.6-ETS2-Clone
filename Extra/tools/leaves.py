"""Карты веточек: сканы листьев ambientCG (CC0, tools/leaves_fetch.py) раскладываются по побегам, хвоя рисуется иглами.
python -I tools/leaves.py [вид ...] -> game/data/leaf_cards.png (цвет+альфа, летний), leaf_cards_n.png (rg нормаль, b маска листа),
leaf_winter.png (голые побеги с инеем и редкими сухими листьями, строки 0..4). Клетка 512, раскладка CELLS в tools/flora_spec.py"""
import sys,site,math
sys.path.append(site.getusersitepackages())
from pathlib import Path
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'tools'))
import numpy as np,cv2
from concurrent.futures import ProcessPoolExecutor
from flora_spec import CELLS,SPRIG,CLUST,CLUSTER
S=1024;C=512;D=root/'work/dl_flora'
cv2.setNumThreads(1)
def hexc(*c):return np.array(c,'f4')/255
# --- образцы листьев ---------------------------------------------------------
def leafset(i,rot=0,erode=3,want=None):
    """вырезает отдельные листья: список (rgba 0..1, нормаль xy), черешок внизу"""
    d=D/f'LeafSet{i:03d}_2K-PNG';r=lambda k,f:cv2.imread(str(d/f'LeafSet{i:03d}_2K-PNG_{k}.png'),f)
    c=r('Color',1)[...,::-1].astype('f4')/255;a=r('Opacity',0).astype('f4')/255;n=r('NormalGL',1)[...,::-1].astype('f4')/255*2-1
    if rot:c,a,n=[np.rot90(q,rot).copy() for q in(c,a,n)]
    if rot==1:n=np.dstack([-n[...,1],n[...,0],n[...,2]])
    if rot==3:n=np.dstack([n[...,1],-n[...,0],n[...,2]])
    m=(a>.5).astype('u1');k,l,st,_=cv2.connectedComponentsWithStats(m);out=[]
    for j in range(1,k):
        x,y,w,h,q=st[j]
        if q<30000 and not (q>12000 and i==1):continue
        s=slice(max(0,y-8),y+h+8),slice(max(0,x-8),x+w+8)
        mm=(l[s]==j).astype('u1');core=cv2.erode(mm,np.ones((3,3),'u1'),iterations=erode)
        aa=cv2.GaussianBlur(cv2.erode(mm,np.ones((3,3),'u1'),iterations=1).astype('f4'),(0,0),1.2)
        from scipy import ndimage as nd
        ix=nd.distance_transform_edt(core==0,return_indices=True)[1]
        cc=c[s][ix[0],ix[1]];nn=n[s][ix[0],ix[1]]
        out.append([cc,aa,nn[...,:2]])
    return out
def dye(sprites,target,keep=.75,flat=.35):
    """приводит средний цвет к target (sRGB), сохраняя прожилки"""
    out=[]
    for c,a,n in sprites:
        w=a>.6;m=c[w].mean(0);lum=(c@np.array([.3,.6,.1],'f4'))[...,None];ml=lum[w].mean()
        det=(c/m)*(1-flat)+(lum/ml)*flat
        det=1+(np.clip(det,.35,2.)-1)*keep
        out.append((np.clip(np.array(target,'f4')/255*det,0,1),a,n))
    return out
def stem_down(s):return [(c[:, ::-1] if False else c,a,n) for c,a,n in s]
# --- холст -------------------------------------------------------------------
class Card:
    def __init__(s):
        s.c=np.zeros((S,S,3),'f4');s.a=np.zeros((S,S),'f4');s.n=np.zeros((S,S,2),'f4');s.m=np.zeros((S,S),'f4')
    def blend(s,sl,rgb,al,n,mask):
        A=al[...,None];s.c[sl]=s.c[sl]*(1-A)+rgb*A;s.n[sl]=s.n[sl]*(1-A)+n*A;s.m[sl]=s.m[sl]*(1-al)+mask*al;s.a[sl]=s.a[sl]*(1-al)+al
    def shade(s,sl,al,k):s.c[sl]*=(1-k*al)[...,None]
    def leaf(s,sp,p,ang,L,pitch,roll,tone,shadow=.58,flip=False,ref=None):
        """p основание черешка в px, ang от вверх по часовой, L полная длина в px, pitch/roll наклоны листа"""
        c,a,n=sp;H,W=a.shape;k=L/(ref or H);kx=k*max(.18,math.cos(roll))*(-1 if flip else 1);ky=k*max(.25,math.cos(pitch))
        ca,sa=math.cos(ang),math.sin(ang)
        # исходный (u от центра, v от низа вверх) -> экран
        M=np.array([[kx*ca,ky*-sa,0],[kx*sa,ky*ca,0]],'f4')
        cx,cy=W*.5,H-6.
        M[0,2]=p[0]-M[0,0]*cx-M[0,1]*cy;M[1,2]=p[1]-M[1,0]*cx-M[1,1]*cy
        R=np.array([[0,W,W,0],[0,0,H,H]],'f4');q=M[:,:2]@R+M[:,2:]
        x0,y0=np.floor(q.min(1)).astype(int)-2;x1,y1=np.ceil(q.max(1)).astype(int)+3
        if x0<4 or y0<4 or x1>S-4 or y1>S-3:return False
        M[0,2]-=x0;M[1,2]-=y0;w,h=int(x1-x0),int(y1-y0)
        # предварительное уменьшение, чтобы не было ряби
        f=1.
        while k/f<.5:f*=.5
        if f<1:
            sz=(max(2,int(W*f)),max(2,int(H*f)));c,a,n=[cv2.resize(t,sz,interpolation=cv2.INTER_AREA) for t in(c,a,n)]
            M[:,:2]*=[[W/sz[0],H/sz[1]]]
        T=lambda t:cv2.warpAffine(t,M,(w,h),flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
        al=cv2.warpAffine(a,M,(w,h),flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT,borderValue=0)
        col=T(c)*tone;nn=T(n)
        if flip:nn=nn*[-1,1]
        # сгиб по средней жилке: половинки смотрят в разные стороны
        Y,X=np.mgrid[0:h,0:w].astype('f4');side=((X+x0-p[0])*ca+(Y+y0-p[1])*sa)/(W*abs(kx)*.5+1)
        nx=nn[...,0]*.55+np.sin(roll)*(1 if not flip else 1)+np.clip(side*2.2,-1,1)*.24;ny=nn[...,1]*.55+np.sin(pitch)
        NX=nx*ca-ny*sa*-1*0-0;NX=nx*ca+ny*sa;NY=-nx*sa+ny*ca
        N=np.dstack([NX,NY]).astype('f4');N/=np.maximum(1.,np.linalg.norm(N,axis=2,keepdims=True)/.92)
        sl=slice(y0,y1),slice(x0,x1)
        # тень листа на том, что под ним
        g=max(2.,L*.05);o=int(g*.8);sh=cv2.GaussianBlur(al,(0,0),g)
        yy0,yy1=y0+o,min(S,y1+o);s.shade((slice(yy0,yy1),sl[1]),sh[:yy1-yy0],shadow)
        s.blend(sl,col.astype('f4'),al,N,1.);return True
    def twig(s,pts,w0,w1,col,rng,knots=0.):
        pts=np.array(pts,'f4');n=len(pts)
        for i in range(n-1):
            f=i/max(1,n-2);w=w0+(w1-w0)*f;p,q=pts[i],pts[i+1];d=(q-p)/max(1e-3,np.hypot(*(q-p)))
            r=int(w)+4;x0,y0=np.floor(np.minimum(p,q)).astype(int)-r;x1,y1=np.ceil(np.maximum(p,q)).astype(int)+r
            x0,y0,x1,y1=max(0,x0),max(0,y0),min(S,x1),min(S,y1)
            if x1<=x0 or y1<=y0:continue
            Y,X=np.mgrid[y0:y1,x0:x1].astype('f4')+.5;L=max(1e-3,np.hypot(*(q-p)));t=np.clip(((X-p[0])*d[0]+(Y-p[1])*d[1])/L,0,1)
            px,py=X-(p[0]+t*L*d[0]),Y-(p[1]+t*L*d[1]);dist=np.hypot(px,py);sgn=(px*-d[1]+py*d[0])/max(w*.5,.6)
            al=np.clip(w*.5-dist+.5,0,1)*(1. if w>1. else max(.35,w));u=np.clip(sgn,-1,1)
            sh=(.62+.45*np.sqrt(np.clip(1-u*u,0,1))+.10*np.sin((X*3.1+Y*1.7)))[...,None]
            N=np.dstack([-d[1]*u*.8,-(d[0])*u*.8]);N[...,1]*=1
            s.blend((slice(y0,y1),slice(x0,x1)),(np.array(col)*sh).astype('f4'),al.astype('f4'),N.astype('f4'),0.)
    def out(s):
        a=s.a;w=a>.25;from scipy import ndimage as nd
        if not w.any():w[0,0]=True
        # холст уже умножен на альфу
        q=cv2.resize(np.dstack([s.c,s.n,s.m]),(C,C),interpolation=cv2.INTER_AREA);al=cv2.resize(a,(C,C),interpolation=cv2.INTER_AREA)
        q=q/np.maximum(al,1e-3)[...,None];w=al>.12;ix=nd.distance_transform_edt(~w,return_indices=True)[1]
        q=q[ix[0],ix[1]]
        # на краю клетки пусто, иначе мип-уровни тянут соседей
        e=np.ones((C,C),'f4');e[:3]=e[-3:]=0;e[:,:3]=e[:,-3:]=0;al=al*e
        return np.dstack([q[...,:3],al]),np.dstack([q[...,3:5]*.5+.5,q[...,5]])
# --- побеги ------------------------------------------------------------------
def path(rng,p,ang,L,n,bend=0.,wig=.10,grav=0.):
    """ломаная из n шагов; ang от вверх по часовой; grav тянет вниз по карте"""
    r=[np.array(p,'f4')]
    for i in range(n):
        r.append(r[-1]+np.array([math.sin(ang),-math.cos(ang)],'f4')*(L/n));ang+=bend/n+rng.normal(0,wig)+grav*math.sin(ang)/n
    return r
def ang_at(P,i):
    d=P[min(i+1,len(P)-1)]-P[max(i-1,0)];return math.atan2(d[0],-d[1])
BARK=dict(linden=(92,84,70),maple=(98,92,80),birch=(74,56,46),oak=(104,98,86),hazel=(112,96,76),elder=(118,108,90),rose=(92,88,58),hornbeam=(96,90,80),larch=(140,116,86),aspen=(96,92,80))
def skeleton(name,rng,k):
    """возвращает (ветви [(точки,w0,w1)], узлы [(точка,угол,доля,порядок)]); размеры в px карты, 1 м = S/размер"""
    m=S/SPRIG[name][0];b=[];no=[];st=(S*.5,S*.985)
    if name=='birch':
        # свисающие плети: карта растёт вниз по ветру, все побеги почти параллельны
        for i in([0,1,2,3,4,5] if k<2 else [1,3] if k==2 else [0,2,4]):
            a=(i-2.4)*.17+rng.normal(0,.05);L=S*rng.uniform(.55,.93);P=path(rng,(S*.5+(i-2.4)*S*.022,S*.985),a*1.9,L,16,-a*1.5,.05);b.append((P,3.2,1.1))
            for j in range(3,17):no.append((P[j],ang_at(P,j),j/16,0))
            for j in(4,7,10):
                if rng.random()<.8:
                    s=rng.choice([-1,1]);Q=path(rng,P[j],ang_at(P,j)+s*rng.uniform(.35,.6),S*rng.uniform(.12,.24),7,-s*.5,.05);b.append((Q,2.,1.))
                    for l in range(1,8):no.append((Q[l],ang_at(Q,l),.5+l/14,1))
        return b,no
    main={'linden':(.88,.16),'maple':(.70,.05),'oak':(.74,.12),'hazel':(.84,.14),'elder':(.62,.04),'rose':(.86,.10),'hornbeam':(.90,.13),'larch':(.94,.05),'aspen':(.8,.1)}[name]
    airy=k>=2 and name!='larch'
    # клетки 2 и 3: одиночный вытянутый побег для края кроны, 0 и 1 густые для середины
    P=path(rng,st,rng.normal(0,.07),S*main[0]*(1.06 if airy else 1.),18,rng.normal(0,.25)+(rng.choice([-1,1])*.35 if airy else 0),main[1]*.5);w=max(3.,.0062*m);b.append((P,w,1.6))
    for j in range(2,19):no.append((P[j],ang_at(P,j),j/18,0))
    side={'linden':[3,6,9,12],'maple':[4,8,12],'oak':[3,6,9,12,14],'hazel':[3,6,10,13],'elder':[],'rose':[3,6,9,12,14],'hornbeam':[2,4,6,8,10,12,14],'larch':[3,5,7,9,11,13],'aspen':[4,7,10]}[name]
    s=1 if rng.random()<.5 else -1
    if airy:side=[[4,9],[3,7,11]][k-2] if name not in('elder',) else []
    for j in side:
        s=-s
        for ss in((s,-s) if name=='maple' else (s,)):
            L=S*rng.uniform(.34,.50)*(1-.62*j/18)*(.62 if airy else 1.);Q=path(rng,P[j],ang_at(P,j)+ss*rng.uniform(.65,1.0),L,10,-ss*rng.uniform(.2,.6),main[1]*.5);b.append((Q,w*.62,1.3))
            for l in range(2,11):no.append((Q[l],ang_at(Q,l),l/10,1))
            if name in('hornbeam','linden','larch','oak') and j<10 and not airy:
                t=rng.integers(3,6);R=path(rng,Q[t],ang_at(Q,t)-ss*rng.uniform(.6,.9),L*.5,6,ss*.4,.05);b.append((R,w*.42,1.1))
                for l in range(2,7):no.append((R[l],ang_at(R,l),l/6,2))
    return b,no
SETS={}
def sets(name):
    if name in SETS:return SETS[name]
    T={'linden':lambda:dye(leafset(4),(70,86,46),.8)+dye(leafset(24),(76,92,50),.8)[:3],
     'maple':lambda:dye(leafset(10),(76,92,48),.7,.6),
     'birch':lambda:dye(leafset(14),(84,97,50),.75),
     'oak':lambda:dye(leafset(16),(70,84,45),.85),
     'hazel':lambda:dye(leafset(24),(73,88,48),.95),
     'elder':lambda:dye(leafset(1),(67,82,45),.85),
     'rose':lambda:dye(leafset(1),(72,86,46),.85),
     'hornbeam':lambda:dye(leafset(14),(71,87,44),.85)+dye(leafset(1),(63,79,43),.85),
     'dryoak':lambda:dye(leafset(12,3),(118,84,54),.9),'dry':lambda:dye(leafset(11),(112,78,54),.9)}
    SETS[name]=T[name]();return SETS[name]
# вид: длина листа с черешком в метрах, доля отстоящих, число листьев на узел
LEAF=dict(linden=(.106,.15),maple=(.142,.2),birch=(.062,.1),oak=(.098,.1),hazel=(.094,.1),hornbeam=(.068,.1))
def paint(name,k,winter):
    rng=np.random.default_rng(100*sorted(SPRIG).index(name)+k);b,no=skeleton(name,rng,k);c=Card();m=S/SPRIG[name][0];bark=np.array(BARK[name],'f4')/255
    if winter:
        # голые побеги: ветки чуть толще и добавлены мелкие отростки с почками
        r2=np.random.default_rng(k+7);bark=bark*.80
        for P,w0,w1 in b:c.twig(P,w0*1.15,max(1.7,w1*1.2),bark,r2)
        for p,a,t,o in no:
            for s in(-1,1):
                if r2.random()<(.75 if name!='birch' else .5):
                    L=S*r2.uniform(.025,.085);Q=path(r2,p,a+s*r2.uniform(.5,1.),L,4,-s*.5,.12);c.twig(Q,1.9,1.35,bark*.9,r2)
        # иней и снег лежат пятнами на древесине
        f=cv2.resize(r2.random((40,40)).astype('f4'),(S,S),interpolation=cv2.INTER_CUBIC);g=np.clip((f-.42)*2.6,0,1)*.62
        c.c=c.c*(1-g[...,None])+np.array([.74,.79,.86],'f4')*(g*c.a)[...,None]
        dry={'oak':[16,5,0,9][k],'hornbeam':[20,8,0,13][k]}.get(name,int(k==0 and name not in('larch','elder')));sp=sets('dryoak' if name=='oak' else 'dry')
        for i in range(dry):
            p,a,t,o=no[r2.integers(len(no))];L=m*(.10 if name=='oak' else .062);c.leaf(sp[r2.integers(len(sp))],p,a+r2.choice([-1,1])*r2.uniform(.3,1.4)+(math.pi if r2.random()<.4 else 0),L*r2.uniform(.7,1.),r2.normal(0,.6),r2.normal(0,.8),r2.uniform(.7,1.1))
        return c.out()
    for P,w0,w1 in b:c.twig(P,w0,w1,bark,rng)
    if name=='larch':
        tufts=[(p,a) for p,a,t,o in no]+[((p+rng.normal(0,S*.012,2)).astype('f4'),a) for p,a,t,o in no]
        for j,(p,a) in enumerate(tufts):needles_tuft(c,rng,p,rng.uniform(26,38),m*rng.uniform(.022,.031),(92,108,58),.55+.55*j/len(tufts))
        return c.out()
    if name in('elder','rose'):return compound(name,k,rng,c,no,m)
    sp=sets(name);LL=LEAF[name][0]*m;L=[]
    if name=='oak':
        # пучки по 5..7 на концах побегов и отдельные листья ниже
        ends=[q for q in no if q[2]>.93 or(q[3]==0 and q[2]>.9)]+[q for q in no if rng.random()<.15]
        for p,a,t,o in ends:
            n=rng.integers(4,7) if t>.9 else 2
            for i in range(n):L.append((p,a+(i-(n-1)/2)*rng.uniform(.5,.78)+rng.normal(0,.2)))
    elif name=='maple':
        for p,a,t,o in no:
            if (o==0 and round(t*18)%4 in(0,)) or(o>0 and round(t*10)%4==2) or t>.97:
                for s in(-1,1):L.append((p,a+s*rng.uniform(.55,1.25)))
            if t>.97:L.append((p,a+rng.normal(0,.3)))
    else:
        s=1
        for p,a,t,o in no:
            s=-s;L.append((p,a+s*rng.uniform(.62,1.25)))
            if name in('birch','hornbeam') and rng.random()<(.55 if name=='birch' else .8):L.append((p,a-s*rng.uniform(.4,1.3)))
            if t>.97:L.append((p,a+rng.normal(0,.35)))
    order=rng.permutation(len(L));N=len(L)
    for j,i in enumerate(order):
        p,a=L[i];f=j/N;under=rng.random()<.14
        if name=='birch':a+=rng.normal(0,.35)
        pt,ro=rng.normal(.10,.60),rng.normal(0,.66)
        tone=(.60+.54*f**.8)*rng.uniform(.76,1.18)*np.array([rng.uniform(.90,1.12),1.,rng.uniform(.86,1.10)])
        if under:tone=tone*np.array([1.18,1.16,1.42])
        if rng.random()<.004:tone=tone*np.array([1.5,1.2,.8])
        for t in range(4):
            if c.leaf(sp[rng.integers(len(sp))],p,a,LL*rng.uniform(.68,1.12)*(1-.12*t),pt,ro,tone,flip=rng.random()<.5):break
            a*=.55
    return c.out()
def compound(name,k,rng,c,no,m):
    sp=sets(name);rose=name=='rose'
    # непарноперистый лист: ось и листочки; для бузины ось 16 см, для шиповника 7 см
    J=[]
    if rose:
        s=1
        for p,a,t,o in no:
            s=-s
            if rng.random()<.80:J.append((p,a+s*rng.uniform(.5,1.15),m*rng.uniform(.060,.085)))
    else:
        P0=[q for q in no]
        for i in(2,5,8,11,14,16):
            p,a,t,o=P0[min(i,len(P0)-1)]
            for s in(-1,1):J.append((p,a+s*rng.uniform(.6,1.15),m*rng.uniform(.15,.20)))
        J+=[(P0[-1][0],P0[-1][1]+rng.normal(0,.2),m*.18)]
    if len(J)==0:return c.out()
    order=rng.permutation(len(J));L0=.030 if rose else .082
    for j,i in enumerate(order):
        p,a,L=J[i];f=j/len(J);Q=path(rng,p,a,L,6,rng.normal(0,.4),.04);c.twig(Q,2.2 if rose else 3.2,1.3,hexc(96,108,56),rng)
        tone=(.60+.52*f)*rng.uniform(.80,1.16)*np.array([rng.uniform(.92,1.10),1.,rng.uniform(.88,1.08)]);roll=rng.normal(0,.6);pitch=rng.normal(.1,.5)
        for q in((2,4) if not rose else (2,3,5)):
            for s in(-1,1):c.leaf(sp[rng.integers(len(sp))],Q[q],ang_at(Q,q)+s*rng.uniform(.85,1.15),m*L0*rng.uniform(.85,1.1),pitch,roll,tone*rng.uniform(.93,1.07),flip=s>0)
        c.leaf(sp[rng.integers(len(sp))],Q[-1],ang_at(Q,6),m*L0*1.15,pitch,roll,tone)
    r=c
    if rose and k%2==1:
        for i in range(9):
            p,a,t,o=no[rng.integers(len(no))];flower(r,rng,p+rng.normal(0,S*.02,2),m*.021)
    if rose and k%2==0:
        for i in range(12):
            p,a,t,o=no[rng.integers(len(no))];berry(r,rng,p+rng.normal(0,S*.02,2),m*.0075)
    if not rose and k<1:
        for i in range(2):
            q=[no[-1],no[len(no)//2],no[len(no)//3]][i];p=q[0]+np.array([rng.normal(0,S*.10),rng.normal(-S*.03,S*.05)]);umbel(r,rng,np.clip(p,S*.18,S*.82),m*rng.uniform(.075,.10))
    return r.out()
def disc(c,x,y,r,col,n=(0,0),mask=.6):
    x0,y0,x1,y1=[int(v) for v in(max(0,x-r-2),max(0,y-r-2),min(S,x+r+3),min(S,y+r+3))]
    if x1<=x0 or y1<=y0:return
    Y,X=np.mgrid[y0:y1,x0:x1].astype('f4')+.5;d=np.hypot(X-x,Y-y);al=np.clip(r-d+.5,0,1).astype('f4');N=np.dstack([n[0]+(X-x)/max(r,1)*.5,n[1]-(Y-y)/max(r,1)*.5]).astype('f4')
    sh=(1.05-.25*np.clip(d/r,0,1))[...,None];c.blend((slice(y0,y1),slice(x0,x1)),(np.array(col,'f4')*sh).astype('f4'),al,N,mask)
def umbel(c,rng,p,R):
    # щиток бузины: сотни кремовых цветков на плоской шапке
    for i in range(26):
        t=rng.uniform(0,math.tau);q=p+np.array([math.cos(t),math.sin(t)*.72])*R*.8;c.twig([p+np.array([0,R*.5]),q],2.,1.2,hexc(120,130,74),rng)
    n=900
    for i in range(n):
        t=rng.uniform(0,math.tau);r=math.sqrt(rng.random())*R*(1+.10*math.sin(5*t+p[0]));q=p+np.array([math.cos(t)*r,math.sin(t)*r*.74]);f=i/n
        disc(c,q[0],q[1],R*rng.uniform(.020,.036),hexc(*(np.array([204,199,172])*(.66+.40*f)*rng.uniform(.88,1.06))),(math.cos(t)*r/R*.4,-math.sin(t)*r/R*.4))
def flower(c,rng,p,R):
    col=np.array([[214,168,176],[222,196,196],[206,150,164]][rng.integers(3)],'f4')/255;t0=rng.uniform(0,6.28);sq=rng.uniform(.6,1.)
    for i in range(5):
        t=t0+i*math.tau/5;disc(c,p[0]+math.cos(t)*R*.55,p[1]+math.sin(t)*R*.55*sq,R*.48,col*rng.uniform(.9,1.05),(math.cos(t)*.3,-math.sin(t)*.3))
    for i in range(16):
        t=rng.uniform(0,6.28);disc(c,p[0]+math.cos(t)*R*.2,p[1]+math.sin(t)*R*.2*sq,R*.055,hexc(206,172,72))
def berry(c,rng,p,R):
    disc(c,p[0],p[1],R,hexc(150,42,26)*rng.uniform(.8,1.2),mask=.2);disc(c,p[0]-R*.3,p[1]-R*.35,R*.28,hexc(206,120,96),mask=.2)
# --- хвоя --------------------------------------------------------------------
def draw_needles(c,P,Q,W,col,al,N):
    """иглы отрезками: точки P->Q, ширина W, цвет col"""
    sh=4;f=1<<sh
    for i in range(len(P)):
        x0,y0=np.floor(np.minimum(P[i],Q[i])).astype(int)-3;x1,y1=np.ceil(np.maximum(P[i],Q[i])).astype(int)+4
        x0,y0,x1,y1=max(0,x0),max(0,y0),min(S,x1),min(S,y1)
        if x1-x0<2 or y1-y0<2:continue
        d=Q[i]-P[i];L=max(1e-3,float(np.hypot(*d)));d=d/L;Y,X=np.mgrid[y0:y1,x0:x1].astype('f4')+.5
        t=np.clip((X-P[i][0])*d[0]+(Y-P[i][1])*d[1],0,L);e=np.hypot(X-P[i][0]-t*d[0],Y-P[i][1]-t*d[1]);w=W[i]*(1-.55*(t/L)**3)
        a=np.clip(w*.5-e+.5,0,1).astype('f4')*al
        sl=slice(y0,y1),slice(x0,x1);c.blend(sl,np.broadcast_to(col[i]*(.86+.24*(t/L))[...,None],(y1-y0,x1-x0,3)).astype('f4'),a,np.broadcast_to(N[i],(y1-y0,x1-x0,2)).astype('f4'),.8)
def needles_tuft(c,rng,p,n,L,col,tone):
    n=int(n);t=rng.uniform(0,math.tau,n);l=L*rng.uniform(.45,1.05,n);d=np.stack([np.cos(t),np.sin(t)],1);P=np.repeat(np.array([p],'f4'),n,0);Q=P+d*l[:,None]
    col=np.array(col,'f4')/255*tone*rng.uniform(.8,1.2,(n,1));draw_needles(c,P,Q.astype('f4'),np.full(n,2.0),col.astype('f4'),1.,(d*[.55,-.55]).astype('f4'))
def shoot(c,rng,P,L0,step,col,tone,wid,lay,m,fwd=(.55,1.05),flatten=1.):
    """побег с иглами: P точки, L0 длина иглы px, step шаг px, lay доля слоёв: 0 низ (тёмный) .. 1 верх"""
    P=np.array(P,'f4');seg=np.hypot(*np.diff(P,axis=0).T);s=np.concatenate([[0],np.cumsum(seg)]);n=max(3,int(s[-1]/step));t=np.sort(rng.uniform(0,s[-1],n))
    x=np.interp(t,s,P[:,0]);y=np.interp(t,s,P[:,1]);dx=np.interp(t+3,s,P[:,0])-np.interp(t-3,s,P[:,0]);dy=np.interp(t+3,s,P[:,1])-np.interp(t-3,s,P[:,1]);a=np.arctan2(dx,-dy)
    roll=rng.uniform(-1,1,n)*flatten if flatten<=1 else np.sign(rng.uniform(-1,1,n))*rng.uniform(.75,1.,n)
    th=a+roll*rng.uniform(*fwd,n);l=L0*rng.uniform(.78,1.08,n)*(.55+.45*np.abs(roll))*np.clip((s[-1]-t)/(L0*.8)+.55,.55,1.)
    d=np.stack([np.sin(th),-np.cos(th)],1);A=np.stack([x,y],1);B=A+d*l[:,None]
    up=1-np.abs(roll);v=(.62+.50*lay+.16*up)*rng.uniform(.78,1.20,n)*tone;tip=np.clip((t/s[-1]-.72)*2.2,0,1)
    base=np.array(col,'f4')/255*v[:,None];base=base*(1+tip[:,None]*np.array([.34,.26,.02]))
    draw_needles(c,A.astype('f4'),B.astype('f4'),np.full(n,wid),base.astype('f4'),1.,np.stack([np.sin(a)*0+np.cos(a)*roll*.75,np.sin(a)*roll*.75+.12],1).astype('f4'))
def conifer(name,k):
    rng=np.random.default_rng(900+k*13+len(name)*71);c=Card();m=S/SPRIG[name][0]
    if name=='pine':
        P=path(rng,(S*.5,S*.985),rng.normal(0,.08),S*.80,14,rng.normal(0,.3),.05);b=[P]
        for j in(2,4,6,8,10,12):
            for s in(-1,1):
                if rng.random()<.8:b.append(path(rng,P[j],ang_at(P,j)+s*rng.uniform(.5,.85),S*rng.uniform(.20,.34),7,-s*.6,.05))
        for i,q in enumerate(b):c.twig(q,m*.008*(1 if i==0 else .7),3.,hexc(128,96,66),rng)
        for lay in(0.,.5,1.):
            for q in b:shoot(c,rng,q[max(1,len(q)-8):],m*.058,1.5,(62,75,48),1.,2.1,lay,m,(.25,1.05),1.)
        return c.out()
    sp=name=='spruce';side=k>=4
    # лапа: ось и редкие боковые побеги в плоскости, между ними просветы; формы клеток разные
    lean=[.0,.10,-.12,.05,.0,.0][k];thin=[1.,.92,.78,.86,.9,.8][k];P=path(rng,(S*.5,S*.99),rng.normal(0,.05)+lean*.3,S*.93,22,rng.normal(0,.20)-lean*1.4,.025);b=[(P,0)]
    pos=np.arange(1.4,20.6,2.05 if sp else 1.9);pos=pos+rng.uniform(-.6,.6,len(pos))
    for n_,jj in enumerate(pos):
        for s in(-1,1):
            if rng.random()<[.06,.12,.26,.20,.10,.18][k]:continue
            f=(jj+(.7 if s>0 else 0))/22;j=min(21,int(f*22));env=max(0.,1-f)**.55*min(1.,.62+f*3.);L=S*(.54 if sp else .46)*env*rng.uniform(.38,1.12)*thin+S*.05
            if side:L*=.85 if s>0 else .22
            a=ang_at(P,j)+s*(rng.uniform(.62,.98) if sp else rng.uniform(.82,1.08));q0=P[j]+(P[j+1]-P[j])*(f*22-j)
            Q=path(rng,q0,a,L,12,-s*rng.uniform(.05,.55),.045);b.append((Q,1))
            if L>S*.13:
                for l in(3,6,8) if L<S*.3 else(2,4,6,8,10):
                    for z in(-1,1):
                        if rng.random()<(.62 if sp else .45):
                            LL=L*rng.uniform(.16,.46)*(1-l/15);b.append((path(rng,Q[l],ang_at(Q,l)+z*rng.uniform(.55,.9),LL,5,-z*.3,.04),2))
    for q,o in b:c.twig(q,[m*.0085,m*.0040,m*.0028][o],[2.6,1.7,1.4][o],hexc(112,86,60) if sp else hexc(104,92,76),rng)
    col=(54,65,39) if sp else (49,64,42)
    tn=rng.uniform(.74,1.22,len(b))
    for lay in(0.,1.):
        for i in rng.permutation(len(b)):
            q,o=b[i];shoot(c,rng,q,m*(.0195 if sp else .022),.95 if sp else 1.5,col,tn[i]*(1. if o else .92),2.0 if sp else 2.6,lay,m,(.55,1.0) if sp else (.95,1.35),1. if sp else 1.6)
    return c.out()
def cluster(a):
    """поправки k_a, k_c найдены сравнением уровней (work/flora: силуэт и средняя яркость ближнего и среднего меша). Крупная ветка среднего плана: веточки вида разложены вдоль оси, рисунок листвы сохраняет масштаб"""
    name,k,cells,winter=a;rng=np.random.default_rng(5000+k*7+sum(map(ord,name)));c=Card();Z=CLUSTER[name];m=S/Z;S0=SPRIG[name][0]*(1.14 if name not in('spruce','fir') else 1.05);con=name in('spruce','fir')
    P=path(rng,(S*.5,S*.985),rng.normal(0,.05),S*.86,16,rng.normal(0,.25),.05);bark=np.array(BARK.get(name,(100,84,64)),'f4')/255*(.8 if winter else 1.);c.twig(P,m*.016,m*.004,bark,rng);J=[]
    n=11 if con else 13
    for i in range(n):
        f=(i+.6)/n;j=min(15,int(f*16));s=1 if i%2 else -1;J.append((P[j],ang_at(P,j)+s*(rng.uniform(.55,.95) if con else rng.uniform(.35,1.15)),(1.-.45*f if con else rng.uniform(.80,1.05))))
        if not con and rng.random()<.45:J.append((P[j],ang_at(P,j)+rng.normal(0,.5),rng.uniform(.75,1.)))
    J+=[(P[13],ang_at(P,14)+rng.normal(0,.15),.62 if con else .7),(P[11],ang_at(P,12)-.35,.62 if con else .75),(P[11],ang_at(P,12)+.35,.62 if con else .75)]
    order=list(rng.permutation(len(J)));N=len(J)
    for q,i in enumerate(order):
        p,an,sc=J[i];kk=int(rng.integers(len(cells)));tone=(.70+.38*q/N)*rng.uniform(.88,1.10);pt,ro=rng.normal(0,.40),rng.normal(0,.45);fl=rng.random()<.5
        for t in range(7):
            if c.leaf(cells[kk],p,an,m*S0*sc*(1-.10*t),pt,ro,tone,shadow=.42,flip=fl):break
            an=an*.8+ang_at(P,15)*.2
    col,nn=c.out();h=C//2;pm=np.dstack([col[...,:3]*col[...,3:],col[...,3]]);pm=cv2.resize(pm,(h,h),interpolation=cv2.INTER_AREA);al=pm[...,3];from scipy import ndimage as nd
    rgb=pm[...,:3]/np.maximum(al,.004)[...,None];ix=nd.distance_transform_edt(al<.10,return_indices=True)[1];rgb=rgb[ix[0],ix[1]];e=np.ones((h,h),'f4');e[:2]=e[-2:]=0;e[:,:2]=e[:,-2:]=0
    # средний цвет крупной ветки равен среднему цвету веточек, иначе смена уровня видна по яркости
    L=lambda q:np.where(q<=.04045,q/12.92,((q+.055)/1.055)**2.4);want=np.mean([(L(q[0])*q[1][...,None]).sum((0,1))/q[1].sum() for q in cells],0);have=(L(rgb)*al[...,None]).sum((0,1))/al.sum();k_a,k_c=dict(linden=(.68,.77),maple=(.64,.69),birch=(.57,1.24),oak=(.74,.75),larch=(1.05,.62)).get(name,(1.,1.)) if winter else (1.,dict(spruce=.875,fir=.91,larch=.90).get(name,1.));al=np.clip(al*k_a,0,1);lr=L(rgb)*(want/have)*k_c;rgb=np.where(lr<=.0031308,lr*12.92,1.055*np.clip(lr,1e-6,1)**(1/2.4)-.055).astype('f4').clip(0,1)
    nn[...,2]=np.where(nn[...,2]>.5,.9,nn[...,2]);return (name,k,winter),(np.dstack([rgb,al*e]),cv2.resize(nn,(h//2,h//2),interpolation=cv2.INTER_AREA))
def cells_of(A,N,name,vs):
    r=[]
    for i,(n,k) in enumerate(CELLS):
        if n==name and k<4:
            x,y=i%8*C,i//8*C;c=A[y:y+C,x:x+C];nn=cv2.resize(N[y//2:y//2+C//2,x//2:x//2+C//2],(C,C),interpolation=cv2.INTER_LINEAR);r.append((c[...,:3].copy(),c[...,3].copy(),(nn[...,:2]*2-1).astype('f4')))
    return r
def job(a):
    name,k,w=a
    return a,(conifer(name,k) if name in('spruce','fir','pine') else paint(name,k,w))
if __name__=='__main__':
    only=sys.argv[1:];d=root/'game/data';jobs=[];pos={}
    for i,(n,k) in enumerate(CELLS):
        if n is None:continue
        pos[n,k]=i
        if only and n not in only:continue
        jobs.append((n,k,False))
        if i<40:jobs.append((n,k,True))
    ld=lambda f,h:cv2.cvtColor(cv2.imread(str(d/f),-1),cv2.COLOR_BGRA2RGBA if h else cv2.COLOR_BGR2RGB).astype('f4')/255
    A=ld('leaf_cards.png',1) if only else np.zeros((4096,4096,4),'f4');W=ld('leaf_winter.png',1) if only else np.zeros((2560,4096,4),'f4')
    N=ld('leaf_cards_n.png',0) if only else np.full((2048,2048,3),.5,'f4')
    with ProcessPoolExecutor(4) as ex:
        for (n,k,w),(c,nn) in ex.map(job,jobs):
            i=pos[n,k];x,y=i%8*C,i//8*C
            if w:W[y:y+C,x:x+C]=c
            else:
                A[y:y+C,x:x+C]=c;h=C//2;N[y//2:y//2+h,x//2:x//2+h]=cv2.resize(nn,(h,h),interpolation=cv2.INTER_AREA)
            print(n,k,'зима' if w else '','покрытие %.2f'%c[...,3].mean(),flush=True)
        # средний план собирается из готовых клеток
        CJ=[(n,k,cells_of(A,N,n,1),False) for n,k in CLUST]+[(n,k,cells_of(W,N,n,1),True) for n,k in CLUST if n not in('spruce','fir','pine')]
        for (n,k,w),(c,nn) in ex.map(cluster,CJ):
            x,y=CLUST[n,k]
            if w:W[y:y+256,x:x+256]=c
            else:A[y:y+256,x:x+256]=c;N[y//2:y//2+128,x//2:x//2+128]=nn
            print('ветка',n,k,w,'покрытие %.2f'%c[...,3].mean(),flush=True)
    sv=lambda f,a:cv2.imwrite(str(d/f),cv2.cvtColor((a.clip(0,1)*255+.5).astype('u1'),cv2.COLOR_RGBA2BGRA if a.shape[2]==4 else cv2.COLOR_RGB2BGR))
    sv('leaf_cards.png',A);sv('leaf_winter.png',W);sv('leaf_cards_n.png',N)
