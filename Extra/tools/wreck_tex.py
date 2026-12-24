"""Карта трещин лобового стекла для аварии: game/data/wreck_glass.png (R линия, G время прихода трещины, B номер осколка, A побелевшая крошка).
Поле 2.4 x 1.2 м: x -1.2..1.2, y 2.15..3.35 (узел head, y вверх). Рисует numpy/PIL/scipy, внешних данных нет.
  python tools/wreck_tex.py [папка data]"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
from scipy import ndimage as nd
from scipy.spatial import Voronoi
W,H=2048,1024;K=2
out=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1]/'game/data'
rng=np.random.default_rng(48)
px=lambda p:((p[0]+1.2)/2.4*W*K,(3.35-p[1])/1.2*H*K)
C=[(-.30,2.52,1.),(.62,2.44,.62)]          # центры удара и их сила
lines=[]                                    # (p,q,толщина м,время)
def reach(p):return min(np.hypot(p[0]-c[0],(p[1]-c[1]))/(1.55*c[2]**.5) for c in C)
def add(p,q,w):lines.append((p,q,w,reach(((p[0]+q[0])/2,(p[1]+q[1])/2))))
rays=[]
for cx,cy,st in C:
    n=int(40*st)+4;fan=[]
    for i in range(n):
        a=2*np.pi*(i+rng.uniform(-.34,.34))/n;p=np.array([cx,cy]);ln=[p];L=(.22+1.9*rng.random()**1.5)*st;run=0
        while run<L:
            step=rng.uniform(.02,.075);a+=rng.normal(0,.09);q=p+step*np.array([np.cos(a),np.sin(a)])
            add(p,q,.0021*(1-.55*run/L)+.0004);run+=step
            if rng.random()<.055 and run>.12:
                b=a+rng.choice([-1,1])*rng.uniform(.35,.9);r=q.copy();m=rng.uniform(.06,.42)
                while m>0:
                    s=rng.uniform(.02,.06);b+=rng.normal(0,.12);t=r+s*np.array([np.cos(b),np.sin(b)]);add(r,t,.0011);r=t;m-=s
            p=q;ln.append(p)
        fan.append(np.array(ln))
    # кольцевые трещины короткими хордами между соседними лучами
    for R in np.geomspace(.018,.62*st,13):
        for i in range(n):
            if rng.random()<.16+.45*(R/.62):continue
            f,g=fan[i],fan[(i+1)%n];jr=R*rng.uniform(.86,1.14)
            def at(l):
                d=np.hypot(l[:,0]-cx,l[:,1]-cy);j=np.argmin(abs(d-jr));return l[j] if abs(d[j]-jr)<.03 else None
            p,q=at(f),at(g)
            if p is not None and q is not None and np.hypot(*(p-q))<.30:
                m=(p+q)/2+rng.normal(0,.006,2);add(p,m,.0013);add(m,q,.0013)
# трещины от перекоса рамы: из углов и нижней кромки
for x0,y0,a0 in [(-1.16,2.24,.75),(1.15,2.26,2.45),(-.9,2.22,1.25),(.25,2.21,1.75),(1.12,3.2,-2.5),(-1.1,3.22,-.7),(-.1,3.23,-1.35)]:
    p=np.array([x0,y0]);a=a0;m=rng.uniform(.5,1.15)
    while m>0:
        s=rng.uniform(.03,.09);a+=rng.normal(0,.13);q=p+s*np.array([np.cos(a),np.sin(a)]);add(p,q,.0016);p=q;m-=s
# мелкие осколки у центров: диаграмма Вороного со сгущением
P=[]
for cx,cy,st in C:
    r=.30*st*rng.random(900 if st==1 else 420)**.85+.002;a=rng.uniform(0,2*np.pi,r.size)
    P.append(np.c_[cx+r*np.cos(a),cy+r*np.sin(a)*.9])
P=np.vstack(P);V=Voronoi(P)
for (i,j) in V.ridge_vertices:
    if i<0 or j<0:continue
    p,q=V.vertices[i],V.vertices[j]
    if np.hypot(*(p-q))>.09:continue
    m=(p+q)/2;d=min(np.hypot(m[0]-c[0],m[1]-c[1])/(.30*c[2]) for c in C)
    if rng.random()>d**1.4*.95:add(p,q,.0010)
print('линий',len(lines))
ink=Image.new('L',(W*K,H*K),0);dr=ImageDraw.Draw(ink)
wall=Image.new('L',(W*K,H*K),0);dw=ImageDraw.Draw(wall)
for p,q,w,t in lines:
    k=w/2.4*W*K
    dr.line([px(p),px(q)],fill=int(150+105*min(1,w/.0018)),width=max(1,round(k)))
    if w>.0009:dw.line([px(p),px(q)],fill=255,width=3)
R=np.asarray(ink.resize((W,H),Image.BOX),float)/255
wl=np.asarray(wall.resize((W,H),Image.BOX))>60
yy,xx=np.mgrid[0:H,0:W];X=(xx+.5)/W*2.4-1.2;Y=3.35-(yy+.5)/H*1.2
G=np.min([np.hypot(X-c[0],Y-c[1])/(1.55*c[2]**.5) for c in C],0).clip(0,1)
lab,n=nd.label(~wl)
idx=np.arange(1,n+1);size=nd.sum(np.ones_like(lab),lab,idx);cen=np.array(nd.center_of_mass(np.ones_like(lab),lab,idx))
cx=cen[:,1]/W*2.4-1.2;cy=3.35-cen[:,0]/H*1.2
d=np.min([np.hypot(cx-c[0],cy-c[1])/c[2] for c in C],0)
# порог выпадения: сначала нижние куски у центров, дальше по одному
val=.10+.62*np.clip(d/.75,0,1)+.16*np.clip((cy-2.3)/.8,0,1)+.22*rng.random(n)
val[size>90000]=1.;val=np.clip(val,.02,1)
big=np.r_[1.,val][lab]
# линии отдаём ближайшему осколку
_,near=nd.distance_transform_edt(lab==0,return_indices=True)
B=big[near[0],near[1]]
f=nd.gaussian_filter(rng.random((H,W)),1.1);f=(f-f.min())/(f.max()-f.min())
A=np.max([np.exp(-(np.hypot(X-c[0],Y-c[1])/(.105*c[2]))**1.6) for c in C],0)*(.45+.9*f)+nd.gaussian_filter(R,3)*.55
im=np.stack([R,G,B,A.clip(0,1)],-1)
Image.fromarray((im.clip(0,1)*255).astype('uint8'),'RGBA').save(out/'wreck_glass.png')
print('осколков',n,'готово',out/'wreck_glass.png')
