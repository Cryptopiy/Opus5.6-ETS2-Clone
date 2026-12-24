"""Атлас трав fl_gras: 4x4 плитки по 512, каждая травинка нарисована кривой с переломом по жилке.

Ряд 0: сочная, широколистная, смешанная, смешанная с метёлками
Ряд 1: высокая сухая, поникшая сухая, тимофеевка, осоковая кочка
Ряд 2: газон, газон с одуванчиком, газон с маргаритками, редкая сухая у обочины
Ряд 3: зонтичные, лютик и клевер, нивяник, васильки и короставник
"""
# Тяжёлый расчёт идёт через общую очередь компьютера, правило координатора от 22 декабря.
import os as _os,sys as _sys,subprocess as _sub
if __name__=='__main__' and not _os.environ.get('ETS2_GPU_HELD'):
    _q=next(str(p/'Coordinator'/'gpu.py') for p in __import__('pathlib').Path(__file__).resolve().parents if (p/'Coordinator'/'gpu.py').exists())
    _sys.exit(_sub.call([_sys.executable,_q,'Kammweg','cpu','--ram','12','--',_sys.executable,*_sys.argv]))
import numpy as np,cv2 as cv
from sprites import *
T=512;SS=4;S=T*SS;W=int(S*1.30);OX=(W-S)/2   # карточка плитки имеет пропорцию 1.30:1
def col(v):return hexa(v)
GREEN=[(0x26330f,0x53691f,0x7d8f38),(0x223010,0x4a6421,0x6f8a3a),(0x2b3612,0x5f6f25,0x949a47),(0x28340f,0x566a28,0x88963f)]
DRY=[(0x4a3d20,0x9c8747,0xcdb573),(0x51421f,0xa88f4e,0xd8c287),(0x463a1c,0x8d7a3c,0xbfa863)]
class Tile:
    def __init__(s,seed):s.r=np.random.default_rng(seed);s.c=np.zeros((S,W,4),'float32')
    def at(s,p):return int(p[0]+OX),int(p[1])
    def poly(s,p,c):
        q=np.round((np.asarray(p)+[OX,0])*16).astype('int32');cv.fillPoly(s.c,[q],(float(c[0]),float(c[1]),float(c[2]),1.),cv.LINE_8,4)
    def curve(s,x,y,ang,L,bow,n=16):
        """ang — наклон от вертикали, bow — насколько кончик клонится сильнее."""
        t=np.linspace(0,1,n+1);a=ang+bow*t**1.7;st=L/n
        px=x+np.concatenate([[0],np.cumsum(np.sin(a[1:])*st)]);py=y-np.concatenate([[0],np.cumsum(np.cos(a[1:])*st)])
        return np.stack([px,py],1),a
    def blade(s,x,y,ang,L,w,bow,ramp,shade=1.,fold=.5,mature=0.):
        p,a=s.curve(x,y,ang,L,bow);n=len(p)-1;t=np.linspace(0,1,n+1)
        wid=w*np.minimum(1,.55+t*1.7)*(1-t**2.3)**.8+.35
        nx=np.stack([np.cos(a),np.sin(a)],1);k=s.r.uniform(-.25,.25)
        l=p-nx*wid[:,None]*(1+k);r=p+nx*wid[:,None]*(1-k);b,m,e=(col(v) for v in ramp)
        for i in range(n):
            f=t[i];c=mix(b,m,smooth(0,.42,f)) if f<.42 else mix(m,e,smooth(.42,1.,f))
            c=c*shade*mix(.60,1.04,smooth(0,.34,f))
            c=mix(c,col(0xc7ad6c)*shade,mature*smooth(.55,1,f))
            s.poly([l[i],l[i+1],p[i+1],p[i]],c*(1-.17*fold));s.poly([p[i],p[i+1],r[i+1],r[i]],c*(1+.15*fold))
            if w>9 and i%1==0:s.poly([p[i]-nx[i]*1.6,p[i+1]-nx[i]*1.6,p[i+1]+nx[i]*1.6,p[i]+nx[i]*1.6],np.minimum(1,c*1.28))
        return p,a
    def stalk(s,x,y,ang,L,w,bow,c0,c1,shade=1.):
        p,a=s.curve(x,y,ang,L,bow,22);n=len(p)-1
        for i in range(n):
            f=i/n;q=w*(1-.62*f);nx=np.array([np.cos(a[i]),np.sin(a[i])]);c=mix(c0,c1,f)*shade*mix(.6,1,min(1,f*3))
            s.poly([p[i]-nx*q,p[i+1]-nx*q*.97,p[i+1]+nx*q*.97,p[i]+nx*q],c)
        return p,a
    def ear(s,c,d,l,w,tone):
        d=d/max(1e-6,np.hypot(*d));q=np.array([-d[1],d[0]])
        s.poly([c-d*l*.15,c+q*w+d*l*.35,c+d*l,c-q*w+d*l*.35],tone);s.poly([c,c+q*w*.35+d*l*.4,c+d*l*.92],np.minimum(1,tone*1.18))
    def sward(s,n,h,w,spread=.40,lean=.75,dry=0.,bow=(.1,1.),shade=(.58,1.04),ripe=.12,y0=.995,ramps=GREEN,root=.0):
        o=np.linspace(0,1,n);xs=.5+spread*np.clip(s.r.normal(0,.46,n),-1,1)
        for i in range(n):
            x=xs[i];ang=(x-.5)/spread*lean*.62+s.r.normal(0,.20)
            L=S*s.r.uniform(*h)*(1-.30*abs(x-.5)/spread);g=mix(shade[0],shade[1],o[i])*s.r.uniform(.88,1.10)
            is_dry=s.r.random()<dry;ramp=DRY[s.r.integers(3)] if is_dry else ramps[s.r.integers(len(ramps))]
            b=np.sign(ang+s.r.normal(0,.25))*s.r.uniform(*bow)
            s.blade(x*S,S*(y0-root*s.r.random()),ang,L,w*s.r.uniform(.6,1.3),b,ramp,g,s.r.uniform(.2,1),ripe*s.r.random()*3 if s.r.random()<.5 else 0)
    def panicle(s,n,h,tone,kind='oat',spread=.33,g=(.80,1.05),lean=.42):
        for i in range(n):
            x=.5+s.r.uniform(-1,1)*spread;ang=(x-.5)*1.1+s.r.normal(0,.10);L=S*s.r.uniform(*h);sh=s.r.uniform(*g)
            c=mix(col(tone[0]),col(tone[1]),s.r.random());b=np.sign(ang+.001)*s.r.uniform(.05,lean)
            p,a=s.stalk(x*S,S*.995,ang,L,3.3,b,col(0x5d6a2c) if s.r.random()<.55 else col(0x8f7d45),c*.95,sh)
            top=len(p)-1
            if kind=='oat':
                for j in range(26):
                    f=j/26;k=top-int(f*8.4);q=p[k]*(1-(f*8.4)%1)+p[max(0,k-1)]*((f*8.4)%1);sd=1 if j%2 else -1
                    da=a[k]+sd*s.r.uniform(.35,1.05);l=S*.055*(.35+.9*f)*s.r.uniform(.5,1.2)
                    e=q+np.array([np.sin(da),-np.cos(da)])*l+np.array([0,l*.22])
                    cv.line(s.c,s.at(q),s.at(e),(*(c*sh*.9).tolist(),1.),2,cv.LINE_8)
                    for m in range(3):s.ear(mix(q,e,.55+.22*m),e-q+np.array([0,l*.5]),S*.0135,S*.0030,np.minimum(1,c*sh*s.r.uniform(.86,1.15)))
            elif kind=='plume':
                for j in range(46):
                    f=j/46;k=top-int(f*6.4);q=p[max(0,k)];sd=1 if j%2 else -1;da=a[k]+sd*s.r.uniform(.12,.42)
                    s.ear(q+s.r.normal(0,3,2),np.array([np.sin(da),-np.cos(da)]),S*.026*s.r.uniform(.6,1.2),S*.0030,np.minimum(1,c*sh*s.r.uniform(.84,1.16)))
            elif kind=='timothy':
                for j in range(90):
                    f=s.r.random();k=top-f*3.6;i0=int(k);q=mix(p[i0],p[min(top,i0+1)],k-i0);u=s.r.uniform(-1,1);nx=np.array([np.cos(a[i0]),np.sin(a[i0])])
                    s.ear(q+nx*u*S*.0068,np.array([np.sin(a[i0]+u*.6),-np.cos(a[i0]+u*.6)]),S*.0085,S*.0020,np.minimum(1,c*sh*(.86-.12*u)*s.r.uniform(.85,1.15)))
            elif kind=='droop':
                for j in range(18):
                    f=j/18;k=top-int(f*7);q=p[k];sd=1 if s.r.random()<.7 else -1;l=S*.05*s.r.uniform(.4,1.1)
                    e=q+np.array([np.sign(ang+.001)*sd*l*.8,l*s.r.uniform(.1,.8)])
                    cv.line(s.c,s.at(q),s.at(e),(*(c*sh*.86).tolist(),1.),2,cv.LINE_8)
                    s.ear(e,np.array([.15*sd,1.]),S*.027*s.r.uniform(.7,1.2),S*.0050,np.minimum(1,c*sh*s.r.uniform(.86,1.14)))
    def dot(s,p,r,c,sq=1.):
        cv.ellipse(s.c,s.at(p),(max(1,int(r)),max(1,int(r*sq))),0,0,360,(float(c[0]),float(c[1]),float(c[2]),1.),-1,cv.LINE_AA)
    def daisy(s,p,r,petal=0xf4f1e6,eye=0xe0ab22,sq=.55,n=17):
        for i in range(n):
            a=6.283*i/n+s.r.uniform(-.1,.1);d=np.array([np.cos(a),np.sin(a)*sq]);q=np.array([-np.sin(a),np.cos(a)*sq])*r*.15
            c=col(petal)*s.r.uniform(.84,1.02);s.poly([p+d*r*.16,p+d*r*.6+q,p+d*r*s.r.uniform(.9,1.05),p+d*r*.6-q],np.minimum(1,c))
        s.dot(p,r*.27,col(eye)*.84,sq);s.dot(p-[r*.05,r*.05],r*.17,col(eye)*1.05,sq)
    def umbel(s,x,L,r,tone=0xeeeadb,ang=None):
        ang=s.r.normal(0,.13) if ang is None else ang
        p,a=s.stalk(x*S,S*.995,ang,L,4.2,s.r.normal(0,.12),col(0x465a26),col(0x7f8a4a));e=p[-1];q=p[-4]
        for i in range(15):
            u=(i/14-.5)*2;t=e+np.array([u*r,-r*.24*(1-u*u)+s.r.uniform(-.04,.05)*r])
            cv.line(s.c,s.at(q),s.at(t),(*col(0x76834a).tolist(),1.),3,cv.LINE_AA)
            for j in range(17):
                k=t+s.r.normal(0,1,2)*[r*.085,r*.042];s.dot(k,r*.026*s.r.uniform(.7,1.3),np.minimum(1,col(tone)*s.r.uniform(.78,1.05)),.8)
        for k in (7,12):
            for sd in (-1,1):
                for m in range(7):
                    b=p[k]+np.array([sd*S*.011*m,-S*.006*m]);s.blade(b[0],b[1],sd*(.5+.12*m),S*.028,3.2,.4*sd,GREEN[3],1.6)
    def bloom(s,x,L,fn,ang=None,w=3.4):
        ang=s.r.normal(0,.16) if ang is None else ang
        p,_=s.stalk(x*S,S*.995,ang,L,w,s.r.normal(0,.22),col(0x46591f),col(0x74843b));fn(p[-1]);return p
    def clover(s,p,r):
        for i in range(70):
            a=s.r.uniform(0,6.28);q=np.sqrt(s.r.random());d=np.array([np.cos(a),np.sin(a)*.86])*q
            s.ear(p+d*r*.8,d+np.array([0,-.7]),r*.42,r*.075,np.minimum(1,mix(col(0x9c4a74),col(0xdc93b5),s.r.random())*(1-.25*d[1])))
    def buttercup(s,p,r):
        for i in range(5):
            a=6.283*i/5+.3;d=np.array([np.cos(a),np.sin(a)*.6]);s.dot(p+d*r*.52,r*.50,col(0xe9bd1a)*s.r.uniform(.86,1.06),.66)
        s.dot(p,r*.24,col(0xb88e12),.7)
    def knap(s,p,r,a=0x7a5aa8,b=0xb79ad6):
        s.dot(p+[0,r*.42],r*.36,col(0x4e5a2c),1.1)
        for i in range(34):
            t=s.r.uniform(-1.35,1.35);d=np.array([np.sin(t),-np.cos(t)*.75]);s.ear(p,d,r*s.r.uniform(.7,1.05),r*.085,np.minimum(1,mix(col(a),col(b),s.r.random())))
    def trefoil(s,x,y,r,g=1.):
        q=np.array([x,y]);
        for i in range(3):
            a=2.094*i+s.r.uniform(0,6);d=np.array([np.cos(a),np.sin(a)*.55])*r*.56;c=col(0x5c7a32)*g*s.r.uniform(.8,1.14)
            s.dot(q+d,r*.5,c,.6);s.dot(q+d*.86,r*.24,np.minimum(1,c*1.2),.5)
    def dandelion_leaf(s,x,y,ang,L,w,g):
        p,a=s.curve(x,y,ang,L,np.sign(ang)*.9,18);n=len(p)-1
        for i in range(n):
            f=i/n;q=w*np.sin(np.pi*min(1,f*.86+.1))*(.55+.85*(i%3==1));nx=np.array([np.cos(a[i]),np.sin(a[i])]);c=mix(col(0x3b5220),col(0x73893b),f)*g
            s.poly([p[i]-nx*q,p[i+1]-nx*q*.7,p[i+1]+nx*q*.7,p[i]+nx*q],c);s.poly([p[i]-nx*2,p[i+1]-nx*2,p[i+1]+nx*2,p[i]+nx*2],c*1.34)
    def done(s):return cv.resize(s.c,(T,T),interpolation=cv.INTER_AREA)
def build():
    out=[]
    t=Tile(1);t.sward(330,(.30,.92),10.5,.42,.86,.05,(.1,1.1));out.append(t)
    t=Tile(2);t.sward(170,(.30,.72),10,.42,.8,.05,(.2,1.2));t.sward(84,(.42,.92),17.5,.36,.9,.04,(.45,1.6),(.74,1.06));out.append(t)
    t=Tile(3);t.sward(300,(.28,.84),8.4,.42,.82,.26,(.1,1.0));t.panicle(9,(.68,.93),(0xa58d4c,0xd2b878),'plume',.30);t.sward(70,(.25,.55),9,.40,.8,.12,(.1,1.),(.86,1.06));out.append(t)
    t=Tile(4);t.sward(270,(.26,.76),8.2,.42,.8,.16,(.1,1.0));t.panicle(11,(.66,.92),(0x8f8a4a,0xc5b06c),'oat',.30);t.sward(80,(.22,.52),9.5,.41,.8,.08,(.1,1.1),(.86,1.06));out.append(t)
    t=Tile(5);t.sward(230,(.22,.62),6.8,.36,.55,.62,(.05,.7));t.panicle(26,(.62,.95),(0xb0935a,0xe2ca90),'oat',.30,(.78,1.05),.32);t.sward(90,(.16,.42),8.4,.36,.6,.42,(.05,.8),(.8,1.04));out.append(t)
    t=Tile(6);t.sward(230,(.22,.60),6.8,.36,.6,.70,(.05,.8));t.panicle(24,(.58,.90),(0xa98a50,0xdcbf80),'droop',.30,(.78,1.05),.62);t.sward(80,(.16,.42),8.,.36,.6,.5,(.05,.8),(.8,1.04));out.append(t)
    t=Tile(7);t.sward(260,(.24,.66),8.6,.38,.62,.10,(.1,.9));t.panicle(17,(.62,.95),(0x8d9050,0xc0ad70),'timothy',.32,(.82,1.05),.22);t.sward(70,(.18,.46),9.5,.38,.7,.06,(.1,.9),(.86,1.06));out.append(t)
    t=Tile(8);t.sward(420,(.42,.90),7.6,.20,1.9,.15,(.35,1.5),(.50,1.05),.2,.995,[GREEN[1],GREEN[3],GREEN[0]]);out.append(t)
    # Газон: низкая, но сплошная щётка, рисунок занимает нижнюю половину плитки.
    t=Tile(9)
    for i in range(46):t.trefoil(S*t.r.uniform(.06,.94),S*t.r.uniform(.80,.97),S*.030,t.r.uniform(.6,1.))
    t.sward(560,(.12,.46),8.2,.47,.35,.07,(.1,1.3),(.62,1.06));out.append(t)
    t=Tile(10);t.sward(330,(.12,.40),8.2,.47,.35,.06,(.1,1.3),(.62,.98))
    for i in range(20):t.dandelion_leaf(S*(.5+t.r.uniform(-.30,.30)),S*.985,t.r.uniform(-1.25,1.25),S*t.r.uniform(.20,.36),S*.019,t.r.uniform(.78,1.08))
    for x in (.33,.55,.70):t.bloom(x,S*t.r.uniform(.30,.47),lambda p:[t.daisy(p,S*.040,0xf0bb16,0xd99a10,.56,30),t.daisy(p-[0,4],S*.027,0xf7cb28,0xe4a915,.56,20)],None,5)
    t.sward(150,(.10,.30),8.2,.47,.3,.05,(.1,1.3),(.9,1.08));out.append(t)
    t=Tile(11);t.sward(430,(.12,.42),8.2,.47,.35,.10,(.1,1.3),(.62,1.0))
    for i in range(7):t.bloom(t.r.uniform(.12,.88),S*t.r.uniform(.24,.46),lambda p:t.daisy(p,S*.025),None,3.4)
    t.sward(150,(.10,.28),8.2,.47,.3,.05,(.1,1.3),(.9,1.08));out.append(t)
    t=Tile(12);t.sward(120,(.16,.52),7.2,.40,1.0,.46,(.1,1.4),(.62,1.04));t.panicle(4,(.5,.72),(0xb0935a,0xe2ca90),'oat',.26);out.append(t)
    t=Tile(13);t.sward(210,(.22,.58),8.6,.40,.7,.10,(.1,1.));
    for x,l,r in ((.30,.80,.15),(.52,.92,.17),(.72,.74,.13),(.44,.62,.10),(.62,.60,.09)):t.umbel(x,S*l,S*r)
    t.sward(120,(.18,.44),9.,.41,.7,.06,(.1,1.),(.84,1.05));out.append(t)
    t=Tile(14);t.sward(250,(.24,.66),8.6,.41,.75,.10,(.1,1.))
    for i in range(12):t.bloom(t.r.uniform(.16,.84),S*t.r.uniform(.50,.86),lambda p:t.buttercup(p,S*.024))
    for i in range(8):t.bloom(t.r.uniform(.16,.84),S*t.r.uniform(.36,.66),lambda p:t.clover(p,S*.029),None,4)
    t.sward(90,(.18,.42),9.,.41,.7,.06,(.1,1.),(.84,1.05));out.append(t)
    t=Tile(15);t.sward(250,(.24,.62),8.6,.41,.75,.12,(.1,1.))
    for i in range(12):t.bloom(t.r.uniform(.14,.86),S*t.r.uniform(.46,.88),lambda p:t.daisy(p,S*t.r.uniform(.034,.046)))
    t.sward(90,(.18,.42),9.,.41,.7,.06,(.1,1.),(.84,1.05));out.append(t)
    t=Tile(16);t.sward(240,(.24,.62),8.4,.41,.75,.18,(.1,1.))
    for i in range(9):t.bloom(t.r.uniform(.16,.84),S*t.r.uniform(.50,.88),lambda p:t.knap(p,S*.033))
    for i in range(5):t.bloom(t.r.uniform(.16,.84),S*t.r.uniform(.46,.76),lambda p:t.knap(p,S*.028,0x3f5fc0,0x8aa4ea))
    t.sward(90,(.18,.42),9.,.41,.7,.08,(.1,1.),(.84,1.05));out.append(t)
    q=[x.done() for x in out]
    for i,a in enumerate(q):
        m=a[...,3]>.4;g=(a[...,:3].sum((0,1))/a[...,3].sum());print(i,'покрытие %.2f'%m.mean(),'цвет',np.round(g,3))
    return np.concatenate([np.concatenate(q[r*4:r*4+4],1) for r in range(4)],0)
if __name__=='__main__':save(tex/'fl_gras.png',build())
