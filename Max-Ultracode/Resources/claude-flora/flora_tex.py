import math,random,numpy as np
from PIL import Image,ImageDraw,ImageFilter
T='Work/claude/ws/flora/Textures/'
random.seed(7);np.random.seed(7)
def leaf(l,w,a,x,y):
    pts=[]
    for i in range(9):
        t=i/8;pts.append((t*l,w*math.sin(math.pi*t**.82)))
    for i in range(7,0,-1):
        t=i/8;pts.append((t*l,-w*math.sin(math.pi*t**.82)))
    c,s=math.cos(a),math.sin(a)
    f=lambda p:(x+p[0]*c-p[1]*s,y+p[0]*s+p[1]*c)
    return [f(p) for p in pts],[f(p) for p in pts[:9]]+[f((l,0)),f((0,0))],f((0,0)),f((l*.93,0))
def tone(depth,yellow):
    b=.30+.70*depth
    r=(74+58*yellow)*b;g=(104+34*yellow)*b;bl=(38+8*yellow)*b
    return r,g,bl
def draw(d,l,w,a,x,y,depth,offs=((0,0),),k=1):
    ye=max(0,random.gauss(.32,.3))*depth;j=random.uniform(.80,1.2)
    r,g,b=[v*j for v in tone(depth,ye)]
    for ox,oy in offs:
        p,h,c0,c1=leaf(l,w,a,x+ox,y+oy)
        d.polygon(p,fill=tuple(int(min(255,v*.88)) for v in (r,g,b)))
        d.polygon(h,fill=tuple(int(min(255,v*1.13)) for v in (r,g,b)))
        d.line([c0,c1],fill=tuple(int(min(255,v*1.30)) for v in (r,g,b)),width=max(1,int(l*.045)))
N=2048
im=Image.new('RGB',(N,N),(12,17,7));d=ImageDraw.Draw(im)
per=9000
for i in range(per):
    q=i/per;x,y=random.random()*N,random.random()*N
    l=random.uniform(58,88)*(.9+.15*q);offs=[(ox,oy) for ox in(-N,0,N) for oy in(-N,0,N) if -100<x+ox<N+100 and -100<y+oy<N+100]
    draw(d,l,l*.27,random.gauss(-math.pi/2,1.25),x,y,q**1.25*.95+.05,offs)
im.resize((1024,1024),Image.LANCZOS).save(T+'fl_hecke.png')
S=1024;A=Image.new('RGBA',(2*S,2*S))
for c in range(4):
    im=Image.new('RGBA',(S,S),(70,96,36,0));d=ImageDraw.Draw(im)
    base=(S/2,S*.985)
    twigs=[]
    n=9
    for k in range(n):
        a=-math.pi/2+(k-(n-1)/2)*.235+random.uniform(-.1,.1);L=S*random.uniform(.62,.90)*(1-.36*abs(k-(n-1)/2)/n*2)
        twigs.append((a,L,random.uniform(-.30,.30)))
    random.shuffle(twigs)
    for z,(a,L,bend) in enumerate(twigs):
        x,y=base;q=.45+.55*z/(n-1);m=int(L/50);aa=a;path=[(x,y)];lv=[]
        for i in range(m):
            t=i/m;aa=a+bend*t*2;x+=math.cos(aa)*50;y+=math.sin(aa)*50;path.append((x,y))
            if t>.16:
                for sd in(-1,1):
                    lv.append((random.uniform(96,138)*(1.1-.42*t),aa+sd*random.uniform(.5,1.35),x,y,q*(.72+.28*t)))
        lv.append((84,aa,x,y,1))
        d.line(path,fill=(74,62,38,255),width=6)
        for l,an,x,y,dp in lv:draw(d,l,l*.25,an,x,y,dp)
    A.paste(im,((c%2)*S,(c//2)*S))
def bleed(im,times=5):
    a=np.asarray(im).astype(float);rgb=a[...,:3]*(a[...,3:]/255);w=a[...,3]/255
    R=Image.fromarray(np.uint8(rgb));W=Image.fromarray(np.uint8(w*255))
    acc=rgb.copy();aw=w.copy()
    for r in(4,16,60):
        rr=np.asarray(R.filter(ImageFilter.GaussianBlur(r))).astype(float);ww=np.asarray(W.filter(ImageFilter.GaussianBlur(r))).astype(float)/255
        k=np.clip(1-aw,0,1);acc+=rr*k[...,None];aw+=ww*k
    out=acc/np.maximum(aw,.004)[...,None]
    o=np.dstack([np.clip(out,0,255),a[...,3]]);return Image.fromarray(np.uint8(o),'RGBA')
bleed(A.resize((1024,1024),Image.LANCZOS)).save(T+'fl_zweig.png')
# Ivy: two dense mats and two loose sprays from the project's own sheets.
E=Image.new('RGBA',(2048,2048))
def put(f,cx,cy,i,gain):
    s=Image.open(T+f).convert('RGBA');h=s.size[0]//2
    t=s.crop((cx*h,cy*h,cx*h+h,cy*h+h));t=t.crop(t.getchannel('A').point(lambda v:255 if v>90 else 0).getbbox())
    t=t.resize((1000,1000),Image.LANCZOS);a=np.asarray(t).astype(float)
    lum=a[...,:3].mean(2,keepdims=True);a[...,:3]=np.clip((a[...,:3]*.86+lum*.14)*np.array(gain),0,255)
    E.paste(Image.fromarray(np.uint8(a),'RGBA'),((i%2)*1024+12,(i//2)*1024+12))
put('rambler.png',0,0,0,(1.55,1.42,1.12));put('rambler.png',1,0,1,(1.55,1.42,1.12))
put('laubwerk.png',0,0,2,(.98,1.03,.95));put('laubwerk.png',1,0,3,(.88,.98,.95))
bleed(E).save(T+'fl_efeu.png')
S=Image.new('RGB',(1500,500),(90,90,140))
for i,f in enumerate(['fl_hecke','fl_zweig','fl_efeu']):
    q=Image.open(T+f+'.png').convert('RGBA').resize((500,500));S.paste(q,(i*500,0),q)
S.save('Temp/claude/flora_tex2.jpg',quality=85)
