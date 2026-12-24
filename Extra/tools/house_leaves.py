"""Атлас листвы для домов: плющ (2 вида), герань в ящике, садовый куст. Рисуется с нуля.
game/data/house_leaf.png (цвет+альфа) и house_leaf_n.png (нормаль). Ячейки 2x2 по 1024: плющ-куртина, плющ-плеть, герань, куст."""
import math,random
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(__file__).resolve().parents[1]/'game/data'
S=1024;random.seed(7);np.random.seed(7)
def smooth(p,n=8):
    r=[];k=len(p)
    for i in range(k):
        a,b,c,d=[np.array(p[(i+j)%k],float) for j in(-1,0,1,2)]
        for t in np.arange(n)/n:r.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return np.array(r)
def shape(kind):
    if kind=='ivy':
        h=[(0,1.),(.10,.72),(.20,.55),(.40,.60),(.56,.56),(.42,.32),(.36,.18),(.46,-.02),(.40,-.16),(.18,-.12),(.05,.02)]
    elif kind=='geran':
        h=[(0,.96),(.22,.90),(.30,.80),(.52,.72),(.56,.55),(.66,.38),(.58,.20),(.54,.02),(.30,-.10),(.10,.0)]
    else:h=[(0,1.),(.14,.80),(.25,.52),(.24,.25),(.12,.04)]
    p=h+[(-x,y) for x,y in reversed(h[1:] if h[0][0]==0 else h)]
    return smooth(p)
N=192
def sprite(kind,hue):
    """лист: RGBA и нормаль, основание внизу"""
    P=shape(kind);k=N*4
    m=Image.new('L',(k,k));to=lambda q:((q[0]*.70+.5)*k,(1-(q[1]*.80+.14))*k)
    ImageDraw.Draw(m).polygon([to(q) for q in P],fill=255)
    v=Image.new('L',(k,k));dv=ImageDraw.Draw(v)
    tips={'ivy':[(0,1.),(.54,.56),(-.54,.56),(.42,-.14),(-.42,-.14)],'geran':[(0,.9),(.45,.72),(-.45,.72),(.6,.3),(-.6,.3)],'box':[(0,1.)]}[kind]
    for t in tips:dv.line([to((0,.02)),to((t[0]*.92,t[1]*.92))],fill=255,width=k//60)
    if kind=='box':
        for y in(.2,.38,.56):
            for s in(-1,1):dv.line([to((0,y)),to((s*.2,y+.16))],fill=150,width=k//110)
    v=v.filter(ImageFilter.GaussianBlur(3))
    m2=m.resize((N,N),Image.LANCZOS);v2=np.asarray(v.resize((N,N),Image.LANCZOS),float)/255
    a=np.asarray(m2,float)/255
    d=np.asarray(m.filter(ImageFilter.GaussianBlur(k/16)).resize((N,N),Image.LANCZOS),float)/255
    y,x=np.mgrid[0:N,0:N]/N
    base=np.array(hue,float)
    f=.80+.34*(1-y)+.14*(d-.6);f=f*(1-.10*np.random.rand())
    c=base[None,None]*f[...,None]
    half=(x>.5)[...,None];c=c*np.where(half,1.08,.92)
    c=c*(1-v2[...,None]*.62)+np.array([128,142,84])[None,None]*v2[...,None]*.62
    if kind=='geran':
        r=np.hypot(x-.5,(y-.55));z=np.exp(-((r-.23)/.05)**2)[...,None];c=c*(1-.38*z)
    hgt=d*.9-v2*.12
    gy,gx=np.gradient(hgt);n=np.dstack([-gx*9+np.where(x>.5,.20,-.20),gy*9,np.ones_like(x)])
    return np.dstack([np.clip(c,0,255),a*255]).astype('uint8'),n
def rot(im,ang,size):
    return im.resize((size,size),Image.LANCZOS).rotate(ang,Image.BICUBIC,expand=True)
class Cell:
    def __init__(s):s.c=Image.new('RGBA',(S,S));s.n=np.zeros((S,S,3),'float32');s.n[...,2]=1
    def leaf(s,sp,x,y,ang,size,gain,tilt,shadow=.55):
        rgba,nn=sp
        im=Image.fromarray(rgba,'RGBA');im=rot(im,ang,size);w,h=im.size
        X=int(x-w/2);Y=int(y-h/2)
        if X<2 or Y<2 or X+w>S-2 or Y+h>S-2:return
        a=im.split()[3]
        sh=Image.new('RGBA',(w+24,h+24));sh.paste((0,0,0,int(255*shadow)),(14,18),a);sh=sh.filter(ImageFilter.GaussianBlur(max(3,size/16)))
        bg=s.c.crop((X-2 if X>=2 else 0,Y-2 if Y>=2 else 0,X-2+w+24,Y-2+h+24))
        al=bg.split()[3];dk=Image.alpha_composite(bg,sh);dk.putalpha(al);s.c.paste(dk,(X-2,Y-2))
        q=np.asarray(im,float).copy();q[...,:3]=np.clip(q[...,:3]*gain,0,255)
        s.c.alpha_composite(Image.fromarray(q.astype('uint8'),'RGBA'),(X,Y))
        t=math.radians(ang);nx=np.asarray(rot(Image.fromarray(nn[...,0].astype('float32')),ang,size));ny=np.asarray(rot(Image.fromarray(nn[...,1].astype('float32')),ang,size))
        NX=nx*math.cos(t)-ny*math.sin(t)+tilt[0];NY=nx*math.sin(t)+ny*math.cos(t)+tilt[1]
        v=np.dstack([NX,NY,np.ones_like(NX)]);v/=np.linalg.norm(v,axis=2,keepdims=True)
        A=(np.asarray(a,float)/255)[...,None];r=s.n[Y:Y+h,X:X+w];s.n[Y:Y+h,X:X+w]=r*(1-A)+v*A
    def stem(s,pts,w,col):ImageDraw.Draw(s.c).line(pts,fill=col+(255,),width=w,joint='curve')
g=random.gauss;U=random.uniform
greens=[(52,74,30),(62,86,34),(72,98,38),(46,66,30),(84,108,44),(96,112,48)]
ivy=[sprite('ivy',h) for h in greens+[(104,96,44)]]
ger=[sprite('geran',h) for h in [(70,104,42),(82,118,46),(60,92,38),(96,128,52)]]
box=[sprite('box',h) for h in [(66,88,34),(80,104,38),(52,72,30),(98,118,48),(112,124,54)]]
def tilt(k=.35):return(g(0,k),g(0,k))
# 0 плющ-куртина
A=Cell();cx=cy=S/2
rows=[]
for i in range(690):
    t=random.random()*math.tau;r=(random.random()**.55)*S*.41*(1+.05*math.sin(t*3+1)+.05*math.sin(t*7)+(random.random()*.13 if i%5==0 else 0))
    rows.append((r,cx+math.cos(t)*r,cy+math.sin(t)*r))
for i in range(11):
    t=random.random()*math.tau;p=[(cx+math.cos(t)*k*S*.42+g(0,8),cy+math.sin(t)*k*S*.42+g(0,8)) for k in(.3,.6,.85,1.)];A.stem(p,5,(66,50,34))
for i,(r,x,y) in enumerate(rows):
    f=i/len(rows);A.leaf(random.choice(ivy[:6] if random.random()<.985 else ivy[6:]),x,y,180+g(0,34),int(U(64,112)*(1-.22*(r>S*.34))),(.42+.66*f)*U(.86,1.14),tilt())
# 1 плеть
B=Cell()
for s in range(5):
    x=S*(.5+(s-2)*.105);p=[(x,S*.99)];y=S*.99
    while y>S*U(.03,.16):y-=38;x+=g(0,11);p.append((x,y))
    B.stem(p,6,(70,54,38));B.pts=getattr(B,'pts',[])+p
for i in range(430):
    q=random.choice(B.pts);f=i/430;w=30+72*(q[1]/S)
    B.leaf(random.choice(ivy[:6]),q[0]+g(0,w*.55),q[1]+g(0,22),180+g(0,46),int(U(58,100)),(.48+.6*f)*U(.86,1.14),tilt())
# 2 герань: зелень внизу, соцветия сверху
C=Cell()
for i in range(230):
    x=S*U(.06,.94);y=S*(.93-abs(g(0,.15)));y=max(y,S*.45);C.leaf(random.choice(ger),x,y,g(0,40),int(U(74,120)),(.46+.6*i/230)*U(.88,1.12),tilt())
heads=[]
for i in range(34):
    x=S*U(.09,.91);y=S*U(.28,.74);C.stem([(x+g(0,20),y+S*.18),(x,y)],6,(96,128,60));heads.append((x,y))
heads.sort(key=lambda q:q[1])
flower=[(196,28,26),(214,38,40),(178,20,30),(224,58,62)]
for x,y in heads:
    k=random.choice(flower);R=U(38,60)
    for j in range(46):
        t=random.random()*math.tau;r=math.sqrt(random.random())*R;f=j/46
        px=x+math.cos(t)*r;py=y+math.sin(t)*r*.8;s=U(10,17);d=ImageDraw.Draw(C.c);b=(.5+.55*f)*(1.06-.35*(py-y)/R)
        col=tuple(int(max(0,min(255,q*b))) for q in k);d.ellipse((px-s,py-s*.8,px+s,py+s*.8),fill=col+(255,))
        if j%4==0:d.ellipse((px-3,py-3,px+3,py+3),fill=(250,214,190,255))
    Y,X=np.mgrid[0:S,0:S];q=np.hypot(X-x,(Y-y)/.8)/R;m=q<1;C.n[m]=np.dstack([(X-x)/R*.8,-(Y-y)/R*.8,np.ones_like(q)])[m]
# 3 куст
D=Cell()
for i in range(16):
    a=math.radians(U(-52,52));D.stem([(S/2,S*.99),(S/2+math.sin(a)*S*.22,S*(.99-math.cos(a)*S*.0-.28)),(S/2+math.sin(a)*S*.44,S*(.96-math.cos(a)*.66))],6,(78,62,44))
L=[]
for i in range(1350):
    t=random.random()*math.tau;r=random.random()**.5
    x=S/2+math.cos(t)*r*S*.45*(1+.09*math.sin(t*5));y=S*.56+math.sin(t)*r*S*.40*(1+.08*math.sin(t*6+1))
    L.append((x,y))
for i,(x,y) in enumerate(L):
    f=i/len(L);D.leaf(random.choice(box),x,y,math.degrees(math.atan2(S/2-x,(S*.8-y)*1.1+60))*.7+g(0,42),int(U(38,66)),(.36+.72*f)*(1.12-.34*y/S)*U(.86,1.14),tilt())
im=Image.new('RGBA',(2*S,2*S));nm=np.zeros((2*S,2*S,3),'float32')
for i,c in enumerate((A,B,C,D)):
    a=np.asarray(c.c).copy()
    # разнести цвет под прозрачные места, чтобы не было тёмной каймы
    col=Image.fromarray(a[...,:3]);al=Image.fromarray(a[...,3]);bl=np.asarray(Image.merge('RGBA',(*[Image.fromarray((a[...,k]*(a[...,3]/255.)).astype('uint8')) for k in range(3)],al)).filter(ImageFilter.GaussianBlur(18)),float)
    fill=bl[...,:3]/np.maximum(bl[...,3:4]/255,.02);fill=np.where(bl[...,3:4]>4,fill,np.array([60,78,32]))
    A_=a[...,3:4]/255.;rgb=a[...,:3]*A_+np.clip(fill,0,255)*(1-A_)
    im.paste(Image.fromarray(np.dstack([rgb,a[...,3]]).astype('uint8'),'RGBA'),(i%2*S,i//2*S));nm[i//2*S:i//2*S+S,i%2*S:i%2*S+S]=c.n
im.save(out/'house_leaf.png')
nm/=np.maximum(np.linalg.norm(nm,axis=2,keepdims=True),1e-4)
Image.fromarray(((nm*.5+.5)*255).astype('uint8')).save(out/'house_leaf_n.png')
