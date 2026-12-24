"""Сетка трещин многослойного лобового стекла: линии, наклон каждого осколка, порядок появления.

python Tools/claude/webglass.py [--view]  ->  Source/Textures/wreck_web.bin  (PNG RGBA 2048x1024 внутри)
R линия, G и B наклон осколка, A когда трещина доходит до места (0 сразу, 1 в конце).
Стекло делится на осколки: у точек удара лучи и кольца, дальше неровные многоугольники, поперёк идут
длинные дуги. Рисунок собственный, посчитан этим скриптом, сторонних исходников нет.
"""
import numpy as np,io,sys
from pathlib import Path
from PIL import Image,ImageDraw
from scipy import ndimage as nd
from scipy.spatial import Voronoi
root=Path(__file__).resolve().parents[2]
rng=np.random.default_rng(4107)
W,H=2048,1024;K=2;w,h=W*K,H*K
LX,LY=2.2,1.05;px=w/LX     # метры и пиксели на метр
line=Image.new('L',(w,h),0);d=ImageDraw.Draw(line)
def poly(p,width,ink):d.line([tuple(q) for q in p],fill=int(ink),width=max(1,int(round(width))),joint='curve')
# метры от левого верхнего угла, сила, число лучей
centres=np.array([(.62,.50,1.0,25),(1.52,.60,.85,22),(1.14,.10,.42,15),(.08,.93,.45,14),(2.13,.90,.42,14)])
def nearest(p):
    s=np.hypot(p[:,None,0]-centres[None,:,0],p[:,None,1]-centres[None,:,1])/centres[None,:,2];return s.argmin(1),s.min(1)
pts=[];tag=[]
for k,(cx,cy,power,n) in enumerate(centres):
    n=int(n);rays=np.sort(np.arange(n)/n*2*np.pi+rng.normal(0,.55/n,n));r=.010
    wander=np.zeros(n)
    while r<1.5*power:
        step=r*rng.uniform(.20,.34)+.004;take=np.ones(n,bool)
        # Дальше от удара часть секторов сливается.
        wander+=rng.normal(0,.020,n);mid=(rays+np.roll(rays,-1)+np.where(np.arange(n)==n-1,2*np.pi,0))/2+wander
        rr=r+step*rng.uniform(-.42,.42,n)
        p=np.stack([cx+np.cos(mid)*rr,cy+np.sin(mid)*rr],1)
        own,_=nearest(p);take&=own==k
        if r>.42*power:take&=rng.random(n)<.80
        pts.append(p[take]);tag+= [k]*int(take.sum());r+=step
pts=np.concatenate(pts);o=(pts[:,0]>-.2)&(pts[:,0]<LX+.2)&(pts[:,1]>-.2)&(pts[:,1]<LY+.2);pts=pts[o]
v=Voronoi(pts)
def shaky(a,b):
    """Излом между двумя узлами: трещина идёт не по линейке."""
    l=np.linalg.norm(b-a);m=max(2,int(l/.018)+1);t=np.linspace(0,1,m)[:,None];q=a+(b-a)*t
    if m>2:
        s=np.array([-(b-a)[1],(b-a)[0]])/max(l,1e-6);q[1:-1]+=s*rng.normal(0,min(.0022,l*.035),(m-2,1))
    return q
drawn=0
for (i,j),(a,b) in zip(v.ridge_points,v.ridge_vertices):
    if a<0 or b<0:continue
    A,B=v.vertices[a],v.vertices[b]
    if min(A[0],B[0])>LX+.1 or max(A[0],B[0])<-.1 or min(A[1],B[1])>LY+.1 or max(A[1],B[1])<-.1 or np.linalg.norm(A-B)>.8:continue
    m=(A+B)/2;k,s=nearest(m[None]);k,s=k[0],s[0];c=centres[k];ray=m-c[:2];ray/=np.linalg.norm(ray)+1e-9
    radial=abs(((B-A)/max(1e-9,np.linalg.norm(B-A)))@ray)
    # Кольца вдали от удара доходят не везде, лучи почти всегда.
    if rng.random()<np.clip((s-.16)*(1.15 if radial<.6 else 1.0),0,.80 if radial<.6 else .74):continue
    f=np.clip(1-s,0,1);poly(shaky(A,B)*px,rng.uniform(1.0,1.9)+(1.5*rng.random()**3 if radial>.75 else 0)+.5*f,rng.uniform(95,205)+45*f*(radial>.6));drawn+=1
# Длинные лучи от каждого удара, у концов раздваиваются.
for cx,cy,power,n in centres:
    n=int(n*.72);base=np.arange(n)/n*2*np.pi+rng.normal(0,.9/n,n)
    for a in base:
        reach=power*rng.uniform(.35,1.25);p=np.array([cx,cy]);path=[p.copy()];bend=rng.normal(0,.012);r=0;b=a
        while r<reach:
            s=rng.uniform(.012,.03);b+=bend+rng.normal(0,.035);p=p+s*np.array([np.cos(b),np.sin(b)]);r+=s;path.append(p.copy())
            if r>.3*reach and rng.random()<.035:
                g=b+rng.choice([-1,1])*rng.uniform(.18,.5);q=p.copy();side=[q.copy()]
                for _ in range(rng.integers(5,18)):
                    g+=rng.normal(0,.035);q=q+rng.uniform(.012,.028)*np.array([np.cos(g),np.sin(g)]);side.append(q.copy())
                poly(np.array(side)*px,rng.uniform(1.0,2.0),rng.uniform(110,190))
        path=np.array(path);m=len(path)
        for i0 in range(0,m-1,6):   # к концу луч тоньше
            f=1-i0/m;poly(path[i0:i0+7]*px,1.0+2.6*f*rng.uniform(.6,1.1),120+130*f)
# Раздавленные середины: белая крошка между лучами.
for cx,cy,power,_ in centres:
    for _ in range(int(900*power)):
        a=rng.uniform(0,2*np.pi);r=abs(rng.normal(0,.042*power));p=np.array([cx+np.cos(a)*r,cy+np.sin(a)*r]);b=rng.uniform(0,2*np.pi);l=rng.uniform(.003,.012)
        poly(np.array([p,p+l*np.array([np.cos(b),np.sin(b)])])*px,rng.uniform(1,2),rng.uniform(110,235))
# Длинные дуги через всё полотно, от рамы к раме.
for _ in range(11):
    s=rng.integers(0,4);p=np.array([rng.uniform(0,LX),rng.choice([0,LY])]) if s<2 else np.array([rng.choice([0,LX]),rng.uniform(0,LY)])
    t=np.array([rng.uniform(.3,1.9),rng.uniform(.2,.85)]);a=np.arctan2(*(t-p)[::-1]);bend=rng.normal(0,.035);path=[p.copy()]
    for _ in range(rng.integers(20,60)):
        a+=bend+rng.normal(0,.03);p=p+rng.uniform(.02,.04)*np.array([np.cos(a),np.sin(a)]);path.append(p.copy())
    poly(np.array(path)*px,rng.uniform(1.4,2.8),rng.uniform(150,235))
yy,xx=np.mgrid[0:H,0:W];X=xx/W*LX;Y=yy/H*LY;order=np.full((H,W),1.,np.float32)
for k,(cx,cy,power,_) in enumerate(centres):
    wob=nd.gaussian_filter(rng.normal(0,1,(H//8,W//8)),6);wob=np.kron(wob/wob.std(),np.ones((8,8)))[:H,:W]
    order=np.minimum(order,np.clip([.0,.12,.3,.38,.45][k]+np.hypot(X-cx,Y-cy)/power*.62+.05*wob,0,1))
big=np.asarray(line,np.float32)/255
labels,count=nd.label(big<.16)
tilt=np.zeros((count+1,2),np.float32);tilt[1:]=rng.normal(0,.36,(count,2))
near=nd.distance_transform_edt(labels==0,return_distances=False,return_indices=True)
full=labels[near[0],near[1]]
def shrink(a):return a.reshape(H,K,W,K).mean((1,3))
R=np.clip(shrink(big)*1.25,0,1);G=shrink(tilt[full,0]);B=shrink(tilt[full,1])
A=nd.gaussian_filter(order,3)
out=np.stack([R,np.clip(G*.5+.5,0,1),np.clip(B*.5+.5,0,1),np.clip(A,0,1)],-1)
im=Image.fromarray((out*255+.5).astype(np.uint8),'RGBA')
buf=io.BytesIO();im.save(buf,'PNG',optimize=True)
path=root/('Temp/claude/wreck_web.bin' if '--try' in sys.argv else 'Source/Textures/wreck_web.bin');path.write_bytes(buf.getvalue())
print(path,len(buf.getvalue())//1024,'КБ, осколков',count,'трещин',drawn)
if '--view' in sys.argv:
    v=(R[...,None]*.85+.22+np.stack([G+B]*3,-1)*.11).clip(0,1);Image.fromarray((v*255).astype(np.uint8)).save(root/'Temp/claude/wreck_web.jpg',quality=90)
