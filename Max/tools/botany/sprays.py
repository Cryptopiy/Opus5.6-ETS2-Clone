"""Атлас побегов в настоящем масштабе: сканы листьев ambientCG (CC0) и побеги ели Poly Haven (CC0)
раскладываются по веточкам, затемняют друг друга и пишутся в src/assets/claude/spray.jpg (цвет)
и spray_a.jpg (R, B: нормаль, G: покрытие). Запуск: python tools/botany/sprays.py [лист.jpg]"""
import os,sys,math,json,numpy as np,cv2
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))));RAW=R+'/art/claude/raw/leaves/';OUT=R+'/src/assets/claude/';SRC=R+'/art/claude/raw/'
C=512;SS=2;N=C*SS;BIG=N*7//4;COLS,ROWS=8,4;F=np.float32
sin,cos,pi=math.sin,math.cos,math.pi
def lin(a):a=np.asarray(a,F);return np.where(a<=.04045,a/12.92,((np.maximum(a,0)+.055)/1.055)**2.4).astype(F)
def srgb(a):a=np.clip(a,0,1);return np.where(a<=.0031308,a*12.92,1.055*a**(1/2.4)-.055)
# Leaf albedo of summer foliage, linear.
TONE={'oak':(.058,.098,.030),'maple':(.062,.108,.030),'birch':(.074,.118,.036),'hazel':(.064,.104,.030),'elm':(.050,.086,.028),'box':(.036,.068,.022),'ivy':(.034,.060,.026),'spruce':(.026,.048,.022),'pine':(.040,.066,.032),'larch':(.075,.110,.040)}
def pyramid(c,a,n):
    out=[]
    while True:
        out.append((c,a,n));h,w=a.shape
        if min(h,w)<24:return out
        s=(max(1,w//2),max(1,h//2));q=cv2.resize(a,s,interpolation=cv2.INTER_AREA);p=cv2.resize(c*a[...,None],s,interpolation=cv2.INTER_AREA);m=cv2.resize(n*a[...,None],s,interpolation=cv2.INTER_AREA);d=np.maximum(q,1e-3)[...,None];c,a,n=p/d,q,m/d
def leafset(ids,tone,turn=0,contrast=.8):
    res=[];T=np.array(TONE[tone],F)
    for k in ids:
        d=f'{RAW}LeafSet{k:03d}/LeafSet{k:03d}_1K-JPG_';c=lin(cv2.imread(d+'Color.jpg')[...,::-1]/255.);a=cv2.imread(d+'Opacity.jpg',0).astype(F)/255;m=cv2.imread(d+'NormalGL.jpg')[...,::-1].astype(F)/127.5-1
        num,lab,st,_=cv2.connectedComponentsWithStats((a>.5).astype(np.uint8))
        for i in range(1,num):
            x,y,w,h,ar=st[i]
            if ar<5000:continue
            x0,y0,x1,y1=max(0,x-3),max(0,y-3),x+w+3,y+h+3;q=a[y0:y1,x0:x1]*cv2.dilate((lab[y0:y1,x0:x1]==i).astype(np.uint8),np.ones((3,3)));col=c[y0:y1,x0:x1];nn=m[y0:y1,x0:x1,:2]
            if turn:col,q,nn=np.rot90(col),np.rot90(q),np.stack([-np.rot90(nn[...,1]),np.rot90(nn[...,0])],-1)
            mean=(col*q[...,None]).sum((0,1))/q.sum();col=T*(col/mean)**contrast;res.append(pyramid(np.ascontiguousarray(col).astype(F),np.ascontiguousarray(q).astype(F),np.ascontiguousarray(nn).astype(F)))
    return res
class Sheet:
    def __init__(s,n=N,h=None):h=h or n;s.w,s.h=n,h;s.c=np.zeros((h,n,3),F);s.a=np.zeros((h,n),F);s.n=np.zeros((h,n,2),F)
    def sprite(s):
        # The sprite starts at the root of the twig, so that nested boughs join their axis.
        if not hasattr(s,'root'):d=np.maximum(s.a,1e-3)[...,None];return pyramid(s.c/d,s.a,s.n/d)
        y1=int(s.root[1])+2;xs=np.where((s.a[:y1]>.05).any(0))[0];ys=np.where((s.a[:y1]>.05).any(1))[0];w=int(max(s.root[0]-xs[0],xs[-1]-s.root[0]))+3;x0=int(s.root[0])-w;y0=ys[0];q=np.s_[y0:y1,max(0,x0):x0+2*w];a=s.a[q];d=np.maximum(a,1e-3)[...,None];return pyramid((s.c[q]/d).astype(F),a.copy(),(s.n[q]/d).astype(F))
    def put(s,sp,x,y,ang,L,roll=1.,pitch=1.,shade=1.,shadow=.32,lean=(0,0),detail=.7):
        """Стебель спрайта в (x,y), рост по углу ang от вертикали по часовой, длина L пикселей."""
        l=0
        while l+1<len(sp) and sp[l+1][1].shape[0]>=L*1.25:l+=1
        col,al,no=sp[l];h,w=al.shape;k=L/h;ca,sa=cos(ang),sin(ang);A,B=roll*k*ca,-pitch*k*sa;D,E=roll*k*sa,pitch*k*ca
        M=np.array([[A,B,x-A*w/2-B*h],[D,E,y-D*w/2-E*h]],np.float64);q=M@np.array([[0,w,0,w],[0,0,h,h],[1,1,1,1]],np.float64);x0,y0=np.floor(q.min(1)).astype(int)-8;x1,y1=np.ceil(q.max(1)).astype(int)+8;x0,y0=max(x0,0),max(y0,0);x1,y1=min(x1,s.w),min(y1,s.h)
        if x1-x0<3 or y1-y0<3:return
        M[:,2]-=(x0,y0);sz=(x1-x0,y1-y0);W=lambda v:cv2.warpAffine(v,M,sz,flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT);a=W(al);p=W(col*al[...,None])*shade;m=W(no*al[...,None])*detail
        nu=lean[0]*math.sqrt(max(0,1-roll*roll));nv=lean[1]*math.sqrt(max(0,1-pitch*pitch));m=m+np.array((nu,nv),F)*a[...,None];g=np.stack([m[...,0]*ca+m[...,1]*sa,-m[...,0]*sa+m[...,1]*ca],-1)
        R0=np.s_[y0:y1,x0:x1]
        if shadow:r=max(3,int(L*.10))|1;sh=cv2.blur(np.roll(a,(r//2,r//4),(0,1)),(r,r))*shadow;s.c[R0]*=1-sh[...,None]
        i=(1-a)[...,None];s.c[R0]=s.c[R0]*i+p;s.n[R0]=s.n[R0]*i+g;s.a[R0]=s.a[R0]*(1-a)+a
    def stem(s,pts,w0,w1,col):
        n=len(pts)
        for i in range(n-1):
            f=i/max(1,n-2);w=max(1,round((w0+(w1-w0)*f)*8)/8);m=np.zeros((s.h,s.w),np.uint8) if False else None
            a,b=pts[i],pts[i+1];x0,y0=int(min(a[0],b[0])-w-3),int(min(a[1],b[1])-w-3);x1,y1=int(max(a[0],b[0])+w+4),int(max(a[1],b[1])+w+4);x0,y0=max(0,x0),max(0,y0);x1,y1=min(s.w,x1),min(s.h,y1)
            if x1-x0<2 or y1-y0<2:continue
            m=np.zeros((y1-y0,x1-x0),np.uint8);cv2.line(m,(int((a[0]-x0)*16),int((a[1]-y0)*16)),(int((b[0]-x0)*16),int((b[1]-y0)*16)),255,max(1,int(round(w))),cv2.LINE_AA,4);m=m.astype(F)/255*min(1,w);R0=np.s_[y0:y1,x0:x1];i1=(1-m)[...,None];s.c[R0]=s.c[R0]*i1+np.array(col,F)*m[...,None];s.n[R0]*=i1;s.a[R0]=s.a[R0]*(1-m)+m
BARK=(.050,.036,.024)
def spray(kind,rng,metres,leaf,step,side,angle,depth=2,droop=0.,fill=1.,pairs=False,reach=.92,wide=(.55,1.05),stemcol=BARK,edge=1.,strands=0,both=.75):
    """Побег с боковыми веточками. metres: высота клетки в метрах, leaf: длина листа, step: шаг узлов."""
    s=Sheet(BIG);k=N/metres;s.k=k;s.root=(BIG/2,BIG*.96);items=[]
    def twig(x,y,a,L,lev):
        n=max(2,int(L/step));bend=rng.normal(0,.35)+(droop*np.sign(a) if a else 0);pts=[(x,y)];sg=1 if rng.random()<.5 else -1
        for i in range(n):
            a+=bend/n+rng.normal(0,.05);x+=sin(a)*step*k;y-=cos(a)*step*k;pts.append((x,y));f=(i+1)/n;sg=-sg
            if lev<depth and i%side==side-1-(lev>0) and f<.93:
                for q in ((-1,1) if pairs or lev==0 and rng.random()<both else (sg,)):twig(x,y,a+q*rng.uniform(*angle),L*(1-f*.55)*rng.uniform(*wide)*(.62 if lev==0 else .5),lev+1)
            if lev>0 or f>.12:
                for q in ((-1,1) if pairs else (sg,)):
                    if rng.random()<fill:items.append((rng.random()+.25*lev,x,y,a+q*rng.uniform(.55,1.35),leaf*rng.uniform(.62,1.12)*(1-.25*(f>.8)*rng.random())))
        items.append((1.2,x,y,a+rng.normal(0,.2),leaf*rng.uniform(.7,1.)));w=(.0042,.0026,.0017)[min(lev,2)]*k;s.stem(pts,w,w*.4,stemcol)
    if strands:
        for i in range(strands):twig(BIG/2+rng.normal(0,N*.02),BIG*.96,(i-(strands-1)/2)/strands*1.15+rng.normal(0,.06),metres*reach*rng.uniform(.72,1.),1)
    else:twig(BIG/2,BIG*.96,rng.normal(0,.05),metres*reach,0)
    items.sort(key=lambda q:q[0]);m=len(items)
    for i,(d,x,y,a,L) in enumerate(items):
        roll=cos(rng.uniform(0,1.12));pitch=cos(rng.uniform(0,.8));s.put(kind[rng.integers(len(kind))],x,y,a,L*k,roll,pitch,(.62+.5*i/m)*rng.uniform(.82,1.18),lean=(rng.choice((-1,1)),rng.choice((-1,1))))
    return s
def trim(s,edge=1.):
    e=int(14*SS);w=np.minimum(np.arange(s.w),np.arange(s.w)[::-1]);h=np.minimum(np.arange(s.h)+e*2,np.arange(s.h)[::-1]+e*.6);m=np.clip(np.minimum(w[None],h[:,None])/e*1.6-.6,0,1).astype(F) if edge else np.ones((s.h,s.w),F);s.c*=m[...,None];s.n*=m[...,None];s.a*=m
def bough(src,rng,metres,cell,count,spread=1.05,droop=.25,reach=.80,col=BARK,size=(.75,1.1)):
    """Крупная ветвь для средней дальности: те же побеги, уложенные вдоль ветви."""
    s=Sheet(BIG);k=N/metres;s.k=k;s.root=(BIG/2,BIG*.96);L=metres*reach;items=[];X,Y=s.root
    for i in range(count):
        f=((i+.5)/count)**.8;a=(1 if i%2 else -1)*rng.uniform(.35,spread)*(1-.45*f);x=X+rng.normal(0,.04)*N;y=Y-f*L*k*.80;items.append((rng.random()*.6+.4*f,x,y,a,cell*rng.uniform(*size)*(1-.28*f)))
    items.append((1.1,X,Y-L*k*.62,rng.normal(0,.15),cell*.9));s.stem([(X,Y),(X+rng.normal(0,.02)*N,Y-L*k*.5),(X,Y-L*k*.85)],.010*k,.003*k,col)
    items.sort(key=lambda q:q[0]);m=len(items)
    for i,(d,x,y,a,c) in enumerate(items):s.put(src[rng.integers(len(src))],x,y,a,c*k,rng.uniform(.62,1),rng.uniform(.8,1),(.50+.58*i/m)*rng.uniform(.88,1.12),shadow=.5,lean=(rng.choice((-1,1)),rng.choice((-1,1))),detail=.85)
    return s
def clump(src,rng,metres,cell,count,lobes=6,spread=1.25,reach=.90,col=BARK,size=(.50,1.08),lean_=.22):
    """Ветвь для средней дальности с рваным краем: несколько боковых ветвей разной длины, между ними просветы."""
    s=Sheet(BIG);k=N/metres;s.k=k;s.root=(BIG/2,BIG*.96);X,Y=s.root;L=metres*reach*.60;a=rng.normal(0,.10);bend=rng.normal(0,lean_);pts=[(X,Y,a)]
    for j in range(6):a+=bend/6+rng.normal(0,.10);pts.append((pts[-1][0]+sin(a)*L/6*k,pts[-1][1]-cos(a)*L/6*k,a))
    s.stem([p[:2] for p in pts],.011*k,.004*k,col);items=[];per=max(2,int(round((count-3)/lobes)))
    for i in range(lobes):
        j=1+min(5,int((i+rng.random())/lobes*5.2));x,y,b=pts[j];b+=(1 if i%2 else -1)*rng.uniform(.40,spread);l=metres*rng.uniform(.16,.36)*(1.10-.25*j/6);line=[(x,y)];c=rng.normal(0,.35);q=[(x,y,b)]
        for t in range(4):b+=c/4;x+=sin(b)*l/4*k;y-=cos(b)*l/4*k;line.append((x,y));q.append((x,y,b))
        s.stem(line,.006*k,.002*k,col)
        for t in range(per):
            f=(.02+.98*(t+rng.random())/per)*4;u=min(3,int(f));g=f-u;px=q[u][0]*(1-g)+q[u+1][0]*g;py=min(q[u][1]*(1-g)+q[u+1][1]*g,Y-.10*N);items.append((rng.random()*.7+.3*f/4,px,py,q[u][2]+rng.normal(0,.62),cell*rng.uniform(*size)))
    for i in range(3):items.append((1.,pts[-1][0]+rng.normal(0,.03)*N,pts[-1][1]+rng.uniform(-.02,.10)*N,pts[-1][2]+rng.normal(0,.55),cell*rng.uniform(.6,1.)))
    items.sort(key=lambda v:v[0]);m=len(items)
    for i,(d,x,y,b,c) in enumerate(items):s.put(src[rng.integers(len(src))],x,y,b,c*k,rng.uniform(.55,1),rng.uniform(.75,1),(.56+.50*i/m)*rng.uniform(.86,1.14),shadow=.42,lean=(rng.choice((-1,1)),rng.choice((-1,1))),detail=.92)
    return s
def mat(kind,rng,metres,leaf,count,ragged=.06,base=.55):
    """Сплошная стена листвы: живая изгородь, плющ."""
    s=Sheet();k=N/metres
    for i in range(count):
        f=i/count;x,y=rng.random()*N,rng.random()*N;e=min(x,N-x,y,N-y)/N
        if e<ragged*rng.random():continue
        s.put(kind[rng.integers(len(kind))],x,y,rng.normal(0,1.3),leaf*k*rng.uniform(.7,1.2),cos(rng.uniform(0,.9)),cos(rng.uniform(0,.7)),(base+(1.08-base)*f)*rng.uniform(.8,1.2),shadow=.42,lean=(rng.choice((-1,1)),rng.choice((-1,1))))
    trim(s);return s
def fir():
    c=lin(cv2.imread(SRC+'fir.jpg')[...,::-1]/255.);q=cv2.imread(SRC+'fir_a.jpg')[...,::-1].astype(F)/255;H,W=c.shape[:2];h,w=q.shape[:2]
    if (h,w)!=(H,W):q=cv2.resize(q,(W,H),interpolation=cv2.INTER_LINEAR)
    res=[];T=np.array(TONE['spruce'],F)
    for u0,v0,u1,v1 in [(.17,1-.31,.425,1-.035),(.65,1-.37,.945,1-.03),(.30,1-.785,.65,1-.39),(.625,1-.84,.965,1-.44),(.49,1-.40,.62,1-.25)]:
        y0,y1,x0,x1=int((1-v1)*H),int((1-v0)*H),int(u0*W),int(u1*W);a=q[y0:y1,x0:x1,1].copy();col=c[y0:y1,x0:x1];nn=np.stack([q[y0:y1,x0:x1,0]*2-1,q[y0:y1,x0:x1,2]*2-1],-1);a=np.clip((a-.08)*1.25,0,1);mean=(col*a[...,None]).sum((0,1))/a.sum();res.append(pyramid((T*(col/mean)**.9).astype(F),a.astype(F),nn.astype(F)))
    return res
def flat(tw,rng,metres,axis,count,size,open_=(.75,1.15),droop=0.,shade0=.6):
    """Лапа ели сверху: ось, боковые побеги вперёд и в стороны."""
    s=Sheet(BIG);k=N/metres;s.k=k;x0,y0=s.root=(BIG/2,BIG*.96);items=[]
    for i in range(count):
        f=(i+.4)/count;sg=1 if i%2 else -1;L=size*(1-.62*f)*rng.uniform(.82,1.15);items.append((rng.random()+.3*f,x0+rng.normal(0,.006)*N,y0-f*axis*k,sg*rng.uniform(*open_)*(1-.35*f),L))
    items.append((1.4,x0,y0-axis*k*.86,rng.normal(0,.08),size*.62));s.stem([(x0,y0),(x0,y0-axis*k*.5),(x0,y0-axis*k*.97)],.011*k,.003*k,(.055,.038,.026));items.sort(key=lambda q:q[0]);m=len(items)
    for i,(d,x,y,a,L) in enumerate(items):s.put(tw[rng.integers(4)],x,y,a,L*k,rng.uniform(.7,1),rng.uniform(.88,1),(shade0+(1.12-shade0)*i/m)*rng.uniform(.88,1.14),shadow=.38,lean=(rng.choice((-1,1)),1),detail=.9)
    return s
def curtain(tw,rng,metres,count,size,shade0=.42):
    """Лапа ели сбоку: ветви второго порядка свисают с оси, ось идёт снизу вверх по клетке."""
    s=Sheet(BIG);k=N/metres;s.k=k;X,Y=s.root=(BIG*.25,BIG*.96);items=[]
    for i in range(count):
        f=(i+.5)/count;y=Y-f*N*.90;x=X+N*.05*f+rng.normal(0,.008)*N;L=size*(1-.60*f*f)*rng.uniform(.6,1.15);items.append((rng.random(),x,y,pi/2+rng.normal(.10,.20)-.30*f,L))
    s.stem([(X,Y),(X+N*.025,Y-N*.45),(X+N*.05,Y-N*.90)],.013*k,.004*k,(.055,.038,.026));items.sort(key=lambda q:q[0]);m=len(items)
    for i,(d,x,y,a,L) in enumerate(items):s.put(tw[(0,1,2,3,4)[rng.integers(5)]],x,y,a,L*k,rng.uniform(.55,.95),1,(shade0+(1.05-shade0)*i/m)*rng.uniform(.85,1.15),shadow=.42,lean=(rng.choice((-1,1)),-1),detail=.9)
    return s
def crest(tw,rng,metres):
    s=Sheet(BIG);k=N/metres;s.k=k;X,Y=s.root=(BIG/2,BIG*.96);s.stem([(X,Y),(X,Y-N*.95)],.012*k,.004*k,(.055,.038,.026))
    for i in range(26):f=i/26;L=.34*(1-.66*f);s.put(tw[rng.integers(5)],X,Y-N*f*.80,(1 if i%2 else -1)*rng.uniform(.55,1.05)*(1-.3*f),L*k,rng.uniform(.6,1),1,rng.uniform(.75,1.15),shadow=.3,lean=(rng.choice((-1,1)),1))
    s.put(tw[4],X,Y-N*.77,0,.20*k,1,1,1.1);return s
def tuft(rng):
    """Веточка сосны: иглы парами по спирали, рисуются прямо в крупном спрайте."""
    w,h=560,760;s=Sheet(w,h);k=760/.20;T=np.array(TONE['pine'],F);cx=w/2;n=300;m=np.zeros((h,w),np.uint8)
    for i in range(n):
        f=(i/n);y=h*.97-f*h*.60;a=(1 if i%2 else -1)*rng.uniform(.15,1.05)*(1-.35*f)+rng.normal(0,.08);L=rng.uniform(.045,.065)*k*(1-.25*f);x1=cx+sin(a)*L*rng.uniform(.6,1);y1=y-cos(a)*L;m[:]=0;cv2.line(m,(int(cx*16),int(y*16)),(int(x1*16),int(y1*16)),255,3,cv2.LINE_AA,4);v=m.astype(F)/255;c=T*rng.uniform(.55,1.5)*np.array((rng.uniform(.9,1.15),1,rng.uniform(.8,1.2)),F);j=(1-v)[...,None];s.c=s.c*j+c*v[...,None];s.n=s.n*j+np.array((sin(a)*.7,rng.uniform(-.3,.5)),F)*v[...,None];s.a=s.a*(1-v)+v
        if i%9==0:s.stem([(cx,h*.99),(cx,y)],8,5,(.075,.045,.025))
    return s.sprite()
def candelabra(t,rng,metres,count,size):
    s=Sheet(BIG);k=N/metres;s.k=k;X,Y=s.root=(BIG/2,BIG*.96);items=[]
    for i in range(count):f=((i+.5)/count)**.62;a=(1 if i%2 else -1)*rng.uniform(.20,1.35)*(1-.55*f);items.append((rng.random(),X+sin(a)*f*metres*.34*k,Y-f*metres*.62*k,a,size*rng.uniform(.8,1.15)))
    items.sort(key=lambda q:q[0])
    for d,x,y,a,L in items:s.stem([(X,min(Y,y+.16*k)),(X+(x-X)*.45,y+.06*k),(x,y)],.0045*k,.003*k,(.075,.046,.028))
    s.stem([(X,Y),(X,Y-metres*.6*k)],.007*k,.004*k,(.075,.046,.028))
    for i,(d,x,y,a,L) in enumerate(items):s.put(t[rng.integers(len(t))],x,y,a+rng.normal(0,.15),L*k,rng.uniform(.8,1),1,(.6+.5*i/count)*rng.uniform(.85,1.15),shadow=.4,lean=(rng.choice((-1,1)),1))
    return s
def blossom(s,rng,x,y,r,col):
    """Пятилепестковый цветок, повёрнутый случайно."""
    a0=rng.uniform(0,6.28);sq=rng.uniform(.55,1.);x0,y0,x1,y1=int(x-r*1.3-2),int(y-r*1.3-2),int(x+r*1.3+3),int(y+r*1.3+3)
    if x0<0 or y0<0 or x1>s.w or y1>s.h:return
    m=np.zeros((y1-y0,x1-x0),np.uint8)
    for i in range(5):a=a0+i*1.2566;cv2.ellipse(m,(int((x-x0+cos(a)*r*.62)*16),int((y-y0+sin(a)*r*.62*sq)*16)),(int(r*.50*16),int(r*.40*16*(.6+.4*sq))),math.degrees(a),0,360,255,-1,cv2.LINE_AA,4)
    v=m.astype(F)/255;R0=np.s_[y0:y1,x0:x1];gy,gx=np.mgrid[y0:y1,x0:x1];d=np.hypot(gx-x,(gy-y)/sq)/r;c=np.array(col,F)*rng.uniform(.70,1.2)*(1.12-.45*np.exp(-(d*2.6)**2))[...,None];i=(1-v)[...,None];s.c[R0]*=1-.35*cv2.blur(v,(7,7))[...,None];s.c[R0]=s.c[R0]*i+c*v[...,None];s.n[R0]*=i;s.a[R0]=s.a[R0]*(1-v)+v
def box_flowers(kind,rng,cols):
    """Ящик с геранью: полоса листвы метр на 0,38 и зонтики цветов над ней и на свесах."""
    s=Sheet(BIG);k=N/1.12;s.k=k;X,Y=s.root=(BIG/2,BIG*.80)
    for i in range(420):
        f=i/420;x=X+rng.uniform(-.49,.49)*k;y=Y-(rng.uniform(-.12,.20))*k;s.put(kind[rng.integers(len(kind))],x,y,rng.normal(0,1.2),.062*k*rng.uniform(.6,1.15),cos(rng.uniform(0,.9)),cos(rng.uniform(0,.8)),(.48+.62*f)*rng.uniform(.82,1.18),shadow=.42,lean=(rng.choice((-1,1)),rng.choice((-1,1))))
    for j in range(24):
        x=X+(-.46+.92*(j+rng.uniform(.1,.9))/24)*k;up=rng.random()<.72;y=Y-(rng.uniform(.17,.29) if up else rng.uniform(-.13,.02))*k;c=cols[rng.integers(len(cols))]
        if up:s.stem([(x+rng.normal(0,.01)*k,Y-.08*k),(x,y)],.0035*k,.0025*k,(.050,.080,.025))
        for q in range(26):t=rng.uniform(0,6.28);d=math.sqrt(rng.random())*.034*k;blossom(s,rng,x+cos(t)*d,y+sin(t)*d*.72,.0115*k*rng.uniform(.75,1.15),c)
    return s
CELLS={}
def main():
    rng=np.random.default_rng(20);oak=leafset([16],'oak');maple=leafset([10],'maple');hazel=leafset([24,9],'hazel',contrast=.7);birch=leafset([14],'birch');elm=leafset([1,3],'elm');ivy=leafset([17],'ivy')+leafset([29],'ivy',1)[:7];box=leafset([2],'box');tw=fir();pt=[tuft(rng) for _ in range(3)]
    A={}
    A['oak0']=spray(oak,rng,.95,.096,.042,2,(.6,1.05),fill=.80);A['oak1']=spray(oak,rng,.95,.092,.044,2,(.6,1.1),fill=.78)
    A['maple0']=spray(maple,rng,1.0,.125,.066,2,(.5,.9),pairs=True,fill=.72,reach=.80);A['maple1']=spray(maple,rng,1.0,.115,.064,2,(.55,1.),pairs=True,fill=.68,reach=.82)
    A['birch0']=spray(birch,rng,.90,.056,.027,3,(.5,.95),depth=2,droop=-.30,fill=.90,both=.45,wide=(.6,1.1));A['birch1']=spray(birch,rng,.90,.054,.029,3,(.45,.9),depth=2,droop=-.35,fill=.82,both=.35,wide=(.55,1.05))
    A['hazel0']=spray(hazel,rng,.80,.088,.040,2,(.5,.95),fill=.95);A['hazel1']=spray(hazel+elm,rng,.80,.080,.038,2,(.55,1.),fill=.95)
    A['elm0']=spray(elm,rng,.70,.060,.027,2,(.5,.95),fill=.95);A['elm1']=spray(elm,rng,.70,.058,.027,3,(.55,1.),fill=.95)
    S=lambda *n:[A[q].sprite() for q in n]
    A['oakB']=clump(S('oak0','oak1'),rng,2.1,.80,44,10,1.05);A['mapleB']=clump(S('maple0','maple1'),rng,2.1,.80,40,10,1.05);A['birchB']=clump(S('birch0','birch1'),rng,2.0,.82,46,10,.85);A['hazelB']=clump(S('hazel0','hazel1'),rng,1.7,.64,40,10,1.0);A['elmB']=clump(S('elm0','elm1'),rng,1.5,.58,44,10,1.0)
    A['fir0']=flat(tw,rng,1.25,1.12,20,.56);A['fir1']=flat(tw,rng,1.25,1.12,17,.60,(.65,1.05));A['fir2']=curtain(tw,rng,1.25,30,.50);A['fir3']=curtain(tw,rng,1.25,26,.62);A['fir4']=crest(tw,rng,1.0)
    f=S('fir0','fir1');c=S('fir2','fir3')
    A['firB']=flat([f[0],f[1],f[0],f[1]],rng,2.6,2.35,17,1.20,(.70,1.05),shade0=.5);A['firC']=curtain([f[0],f[1],f[0],f[1],f[0]],rng,2.6,24,1.05,.36)
    A['pine0']=candelabra(pt,rng,.80,13,.21);A['pine1']=candelabra(pt,rng,.80,11,.23);p=S('pine0','pine1');A['pineB']=bough(p,rng,1.9,.80,15,spread=1.2,col=(.10,.055,.03))
    A['ivy']=mat(ivy,rng,1.25,.082,1900,.05);A['hedge']=mat(elm+hazel[:4],rng,1.25,.060,5200,.05);A['boxhedge']=mat(box,rng,1.25,.075,4200,.04);A['beech']=mat(hazel,rng,1.25,.085,2100,.06)
    ger=leafset([25],'hazel',contrast=.7);A['geranium']=box_flowers(ger,rng,[(.50,.020,.018),(.56,.030,.030),(.42,.012,.020)]);A['petunia']=box_flowers(ger,rng,[(.55,.10,.24),(.62,.56,.60),(.34,.06,.30)])
    names=list(A);W,H=C*COLS,C*ROWS;col=np.zeros((H,W,3),F);aux=np.zeros((H,W,3),F);aux[...,0]=aux[...,2]=.5;meta={}
    for i,n in enumerate(names):
        s=A[n];cx,cy=i%COLS,i//COLS
        if hasattr(s,'root'):
            P=10;ys=np.where((s.a>.12).any(1))[0];xs=np.where((s.a>.12).any(0))[0];x0,x1,y0,y1=xs[0]-2,xs[-1]+3,ys[0]-2,max(ys[-1],int(s.root[1]))+3;x0,y0=max(0,x0),max(0,y0);x1,y1=min(BIG,x1),min(BIG,y1);q=min((C-2*P)/(x1-x0),(C-2*P)/(y1-y0));w1,h1=int((x1-x0)*q),int((y1-y0)*q);fit=lambda v,ch:np.pad(cv2.resize(v[y0:y1,x0:x1],(w1,h1),interpolation=cv2.INTER_AREA),((P,C-P-h1),(P,C-P-w1))+(((0,0),) if ch else ()))
            a,c,m=fit(s.a,0),fit(s.c,1),fit(s.n,1);meta[n]={'uv':[(cx*C+P)/W,1-(cy*C+P+h1)/H,(cx*C+P+w1)/W,1-(cy*C+P)/H],'size':[(x1-x0)/s.k,(y1-y0)/s.k],'root':[(s.root[0]-x0)/s.k,(y1-s.root[1])/s.k]}
        else:
            a=cv2.resize(s.a,(C,C),interpolation=cv2.INTER_AREA);c=cv2.resize(s.c,(C,C),interpolation=cv2.INTER_AREA);m=cv2.resize(s.n,(C,C),interpolation=cv2.INTER_AREA);meta[n]={'uv':[(cx*C+6)/W,1-(cy*C+C-6)/H,(cx*C+C-6)/W,1-(cy*C+6)/H],'size':[1.25,1.25],'root':[.625,0]}
        d=np.maximum(a,1e-3)[...,None];ok=a>.06;rgb=np.where(ok[...,None],c/d,0);f,w=rgb*a[...,None],a*ok
        for r in (3,7,15,31,63,127,255):
            b=cv2.blur(f,(r,r));bw=cv2.blur(w,(r,r));z=(~ok)&(bw>.004);rgb[z]=b[z]/bw[z][:,None];ok=ok|z
        rgb[~ok]=c.reshape(-1,3).sum(0)/a.sum();y,x=i//COLS*C,i%COLS*C;col[y:y+C,x:x+C]=rgb;aux[y:y+C,x:x+C,1]=a;aux[y:y+C,x:x+C,0]=m[...,0]*.5+.5;aux[y:y+C,x:x+C,2]=m[...,1]*.5+.5;print(n,'cover %.2f'%a.mean(),'size',np.round(meta[n]['size'],2),'tone',np.round((c.reshape(-1,3).sum(0)/a.sum()),3))
    json.dump(meta,open(OUT+'spray.json','w'))
    Q=[cv2.IMWRITE_JPEG_QUALITY,91,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]
    cv2.imwrite(OUT+'spray.jpg',(srgb(col)[...,::-1]*255+.5).astype(np.uint8),Q);cv2.imwrite(OUT+'spray_a.jpg',(np.clip(aux[...,::-1],0,1)*255+.5).astype(np.uint8),Q);print([os.path.getsize(OUT+f)>>10 for f in ('spray.jpg','spray_a.jpg')],'КБ')
    if len(sys.argv)>1:
        bg=np.array((.55,.62,.70),F);a=np.clip((aux[...,1:2]-.25)*3,0,1);v=srgb(col*1.6)*a+bg*(1-a);cv2.imwrite(sys.argv[1],cv2.resize((v[...,::-1]*255).astype(np.uint8),(W//2,H//2),interpolation=cv2.INTER_AREA),[cv2.IMWRITE_JPEG_QUALITY,90])
main()
