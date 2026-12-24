"""Атлас травы: четыре полосы 0,70 x 0,35 м, травинки 3-6 мм шириной рисуются по одной.
Пишет src/assets/claude/blades.jpg (цвет) и blades_a.jpg (R, B: нормаль, G: покрытие).
Запуск: python tools/botany/grass.py [лист.jpg]"""
import os,sys,math,numpy as np,cv2
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))));OUT=R+'/src/assets/claude/';F=np.float32
W,H,SS=1024,512,2;w,h=W*SS,H*SS;PX=w/.70;sin,cos,pi=math.sin,math.cos,math.pi
srgb=lambda a:np.where(np.clip(a,0,1)<=.0031308,np.clip(a,0,1)*12.92,1.055*np.clip(a,1e-6,1)**(1/2.4)-.055)
FRESH,DEEP,OLIVE,STRAW=(np.array(c,F) for c in ((.082,.122,.034),(.044,.078,.022),(.108,.120,.044),(.300,.250,.140)))
class Strip:
    def __init__(s):s.c=np.zeros((h,w,3),F);s.a=np.zeros((h,w),F);s.n=np.zeros((h,w,2),F)
    def poly(s,pts,c0,c1,n0,n1=None,axis=None):
        """Полоска: список пар (левый край, правый край) снизу вверх, цвет от основания к кончику."""
        P=np.array(pts,F);x0,y0=np.floor(P.reshape(-1,2).min(0)).astype(int)-2;x1,y1=np.ceil(P.reshape(-1,2).max(0)).astype(int)+3;x0,y0,x1,y1=max(0,x0),max(0,y0),min(w,x1),min(h,y1)
        if x1-x0<2 or y1-y0<2:return
        poly=np.concatenate([P[:,0],P[::-1,1]]);m=np.zeros((y1-y0,x1-x0),np.uint8);cv2.fillPoly(m,[np.round((poly-(x0,y0))*16).astype(np.int32)],255,cv2.LINE_AA,4);m=m.astype(F)/255;yb,yt=P[0,0,1],P[-1,0,1];f=np.clip((yb-np.arange(y0,y1)-.5)/max(1,yb-yt),0,1)[:,None].astype(F);S=np.s_[y0:y1,x0:x1]
        # A light midrib and a dark edge make single blades readable.
        col=(np.array(c0,F)*(1-f[...,None])+np.array(c1,F)*f[...,None])*np.ones((1,x1-x0,1),F)
        if axis is not None:
            gx=np.arange(x0,x1)[None]+.5;cx=np.interp(-(np.arange(y0,y1)+.5),-P[:,0,1],(P[:,0,0]+P[:,1,0])/2)[:,None];hw=np.maximum(1,np.interp(-(np.arange(y0,y1)+.5),-P[:,0,1],np.abs(P[:,1,0]-P[:,0,0])/2))[:,None];q=np.clip((gx-cx)/hw,-1,1).astype(F);col=col*(1.10-.26*np.abs(q)**1.5+.10*np.exp(-(q*3.2)**2))[...,None];nx=n0+q*.45
        else:nx=np.full(m.shape,n0,F)
        i=(1-m)[...,None];s.c[S]=s.c[S]*i+col*m[...,None];s.n[S]=s.n[S]*i+np.stack([nx,np.full(m.shape,.25,F)],-1)*m[...,None];s.a[S]=s.a[S]*(1-m)+m
def blade(st,rng,x,L,wd,c,bend,shade,tip=1.35):
    n=9;y0=h+4;sg=rng.choice((-1,1));lx=bend*sg;tw=rng.uniform(.45,1);pts=[]
    for i in range(n+1):
        f=i/n;cx=x+(lx*f*f*L*.9+rng.normal(0,.0008))*PX;cy=y0-(f*L*math.sqrt(max(.2,1-(bend*f)**2*.8)))*PX;ww=wd*PX*(1-f**2.4)*(.75+.25*min(1,f*5))*tw/2+.35;pts.append(((cx-ww,cy),(cx+ww,cy)))
    c=np.array(c,F);st.poly(pts,c*.36*shade,c*tip*shade,sg*rng.uniform(.0,.6),axis=1)
def stalk(st,rng,x,L,c,kind,shade):
    """Стебель с метёлкой, колосом или зонтиком."""
    y0=h+4;bend=rng.normal(0,.16);n=10;p=[(x+bend*(i/n)**2*L*PX,y0-i/n*L*PX) for i in range(n+1)];ww=.0011*PX/1.6;st.poly([((a-ww,b),(a+ww,b)) for a,b in p],np.array(c)*.45*shade,np.array(c)*1.05*shade,.1,axis=1)
    if kind=='panicle':
        for i in range(70):
            f=rng.uniform(.68,1.0);k=min(n-1,int(f*n));q=f*n-k;ax=p[k][0]*(1-q)+p[k+1][0]*q;ay=p[k][1]*(1-q)+p[k+1][1]*q;r=.030*(1.08-f)/.4*PX*rng.uniform(.2,1);a=rng.uniform(-1.2,1.2);bx,by=ax+sin(a)*r,ay-abs(cos(a))*r*.8;st.poly([((ax-.5,ay),(ax+.5,ay)),((bx-.4,by),(bx+.4,by))],np.array(c)*.8*shade,np.array(c)*shade,0);e=.0016*PX;st.poly([((bx-e*.5,by+e),(bx+e*.5,by+e)),((bx-e*.55,by),(bx+e*.55,by)),((bx-.3,by-e*1.4),(bx+.3,by-e*1.4))],np.array(c)*rng.uniform(.8,1.25)*shade,np.array(c)*rng.uniform(.9,1.35)*shade,rng.uniform(-.6,.6))
    if kind=='ear':
        for i in range(34):f=.80+.2*i/34;k=min(n-1,int(f*n));q=f*n-k;ax=p[k][0]*(1-q)+p[k+1][0]*q;ay=p[k][1]*(1-q)+p[k+1][1]*q;sg=1 if i%2 else -1;e=.0030*PX*(1.15-abs(f-.88)*4);st.poly([((ax-e*.3,ay),(ax+e*.3,ay)),((ax+sg*e*.7-e*.35,ay-e),(ax+sg*e*.7+e*.35,ay-e)),((ax+sg*e*.9-.3,ay-e*2.2),(ax+sg*e*.9+.3,ay-e*2.2))],np.array(c)*rng.uniform(.75,1.2)*shade,np.array(c)*rng.uniform(.9,1.3)*shade,sg*.4)
    return p[-1]
def disc(st,rng,x,y,r,c,shade=1.,petals=0,mid=None):
    n=petals or 10
    for i in range(petals or 1):
        if petals:a=i/petals*2*pi+rng.random()*.2;ux,uy=cos(a),sin(a)*.62;q=[];
        if petals:
            for t in (0,.35,.7,1.):px,py=x+ux*r*t,y+uy*r*t;e=r*(.30*math.sin(min(1,t*.9+.12)*pi)+.02);q.append((px-uy*e,py+ux*e,px+uy*e,py-ux*e))
            m=np.array([[q_[0],q_[1]] for q_ in q]+[[q_[2],q_[3]] for q_ in q[::-1]]);x0,y0=np.floor(m.min(0)).astype(int)-1;x1,y1=np.ceil(m.max(0)).astype(int)+2
            if x0<0 or y0<0 or x1>w or y1>h:return
            a8=np.zeros((y1-y0,x1-x0),np.uint8);cv2.fillPoly(a8,[np.round((m-(x0,y0))*16).astype(np.int32)],255,cv2.LINE_AA,4);v=a8.astype(F)/255;S=np.s_[y0:y1,x0:x1];j=(1-v)[...,None];st.c[S]=st.c[S]*j+np.array(c,F)*shade*rng.uniform(.8,1.1)*v[...,None];st.a[S]=st.a[S]*(1-v)+v;st.n[S]*=j
    if mid is not None or not petals:
        k=r*.3 if petals else r;x0,y0,x1,y1=int(x-k-2),int(y-k-2),int(x+k+3),int(y+k+3)
        if x0<0 or y0<0 or x1>w or y1>h:return
        a8=np.zeros((y1-y0,x1-x0),np.uint8);cv2.ellipse(a8,(int((x-x0)*16),int((y-y0)*16)),(int(k*16),int(k*11)),0,0,360,255,-1,cv2.LINE_AA,4);v=a8.astype(F)/255;S=np.s_[y0:y1,x0:x1];j=(1-v)[...,None];st.c[S]=st.c[S]*j+np.array(mid if mid is not None else c,F)*shade*v[...,None];st.a[S]=st.a[S]*(1-v)+v;st.n[S]*=j
def leaflet(st,rng,x,y,r,c,shade):
    """Тройчатый лист клевера."""
    for a in (-2.0,0,2.0):
        a+=rng.normal(0,.2);cx,cy=x+sin(a)*r*.62,y-cos(a)*r*.45;k=r*.60;x0,y0,x1,y1=int(cx-k-2),int(cy-k-2),int(cx+k+3),int(cy+k+3)
        if x0<0 or y0<0 or x1>w or y1>h:continue
        a8=np.zeros((y1-y0,x1-x0),np.uint8);cv2.ellipse(a8,(int((cx-x0)*16),int((cy-y0)*16)),(int(k*.72*16),int(k*.62*16)),math.degrees(a),0,360,255,-1,cv2.LINE_AA,4);v=a8.astype(F)/255;S=np.s_[y0:y1,x0:x1];j=(1-v)[...,None];st.c[S]=st.c[S]*j*(1)+np.array(c,F)*shade*rng.uniform(.8,1.2)*v[...,None];st.a[S]=st.a[S]*(1-v)+v;st.n[S]=st.n[S]*j+np.array((sin(a)*.5,.5),F)*v[...,None]
def mixc(a,b,t):return a*(1-t)+b*t
def strip(kind,seed):
    rng=np.random.default_rng(seed);st=Strip();X=lambda:w*(.035+.93*rng.random());edge=lambda x:min(1,min(x,w-x)/(w*.16))**.6
    n,lo,hi,wd={'lawn':(520,.10,.21,.0036),'meadow':(430,.15,.32,.0044),'dry':(330,.14,.30,.0040),'herbs':(330,.10,.24,.0040)}[kind]
    for i in range(n):
        f=i/n;x=X();L=rng.uniform(lo,hi)*(.55+.45*edge(x))*(1.06-.30*f);t=rng.random();c=mixc(DEEP,FRESH,rng.uniform(.25,1));c=mixc(c,OLIVE,rng.random()**2*(.9 if kind!='lawn' else .6))
        if rng.random()<{'lawn':.035,'meadow':.045,'dry':.24,'herbs':.03}[kind]:c=mixc(c,STRAW*.80,rng.uniform(.5,.95));
        blade(st,rng,x,L,wd*rng.uniform(.6,1.35),c,abs(rng.normal(0,.42)),(.50+.62*f)*rng.uniform(.85,1.15))
        if kind=='meadow' and i%62==17:stalk(st,rng,X(),rng.uniform(.26,.335),mixc(OLIVE,STRAW,.45),rng.choice(('panicle','ear')),.8+.3*f)
        if kind=='dry' and i%11==5:stalk(st,rng,X(),rng.uniform(.25,.34),mixc(STRAW,OLIVE,rng.uniform(0,.45)),('panicle','panicle','ear')[rng.integers(3)],.75+.35*f)
        if kind=='herbs':
            if i%9==4:
                x=X();y=h-rng.uniform(.03,.13)*PX;st.poly([((x-1.2,h+3),(x+1.2,h+3)),((x-1,y),(x+1,y))],DEEP,FRESH,0);leaflet(st,rng,x,y,rng.uniform(.009,.016)*PX,mixc(DEEP,FRESH,.65),.7+.4*f)
            if i%130==40:x=X();L=rng.uniform(.17,.26);q=stalk(st,rng,x,L,OLIVE,'none',1.);disc(st,rng,q[0],q[1],.0085*PX,(.72,.72,.66),1,9,(.62,.42,.03))
            if i%200==70:x=X();L=rng.uniform(.15,.24);q=stalk(st,rng,x,L,OLIVE,'none',1.);disc(st,rng,q[0],q[1],.0070*PX,(.66,.50,.035),1,5,(.50,.36,.03))
            if i%330==100:
                q=stalk(st,rng,X(),rng.uniform(.28,.325),OLIVE,'none',1.)
                for k in range(26):a=rng.uniform(-1.3,1.3);r=.030*PX*math.sqrt(rng.random());bx,by=q[0]+sin(a)*r,q[1]-abs(cos(a))*r*.35;disc(st,rng,bx,by,.0026*PX,(.62,.63,.55))
    # Self shading towards the root of the strip.
    y=np.linspace(1,0,h,dtype=F)[:,None];st.c*=(.42+.58*np.clip(y/.45,0,1)**.8)[...,None];return st
def main():
    cells=[strip('lawn',3),strip('meadow',7),strip('dry',11),strip('herbs',19)];col=np.zeros((H*2,W*2,3),F);aux=np.zeros((H*2,W*2,3),F)
    for i,s in enumerate(cells):
        a=cv2.resize(s.a,(W,H),interpolation=cv2.INTER_AREA);c=cv2.resize(s.c,(W,H),interpolation=cv2.INTER_AREA);m=cv2.resize(s.n,(W,H),interpolation=cv2.INTER_AREA);ok=a>.08;rgb=np.where(ok[...,None],c/np.maximum(a,1e-3)[...,None],0);f,v=c.copy(),a.copy()
        tone=np.array((.058,.080,.026),F) if i!=2 else np.array((.098,.098,.044),F)
        for r in (3,7):b=cv2.blur(f,(r,r));bw=cv2.blur(v,(r,r));z=(~ok)&(bw>.004);rgb[z]=b[z]/bw[z][:,None];ok=ok|z
        rgb[~ok]=tone;y,x=i//2*H,i%2*W;col[y:y+H,x:x+W]=rgb;aux[y:y+H,x:x+W]=np.dstack([m[...,0]*.5+.5,a,m[...,1]*.5+.5]);print(('lawn','meadow','dry','herbs')[i],'cover %.2f'%a.mean(),'tone',np.round(c.reshape(-1,3).sum(0)/a.sum(),3))
    Q=[cv2.IMWRITE_JPEG_QUALITY,91,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444];cv2.imwrite(OUT+'blades.jpg',(srgb(col)[...,::-1]*255+.5).astype(np.uint8),Q);cv2.imwrite(OUT+'blades_a.jpg',(np.clip(aux[...,::-1],0,1)*255+.5).astype(np.uint8),Q)
    if len(sys.argv)>1:a=np.clip((aux[...,1:2]-.2)*2.5,0,1);v=srgb(col*1.7)*a+np.array((.60,.66,.72))*(1-a);cv2.imwrite(sys.argv[1],(v[...,::-1]*255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,90])
main()
