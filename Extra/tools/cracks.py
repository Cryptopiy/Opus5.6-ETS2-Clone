"""Атлас дефектов асфальта game/data/cracks.png: 8 отпечатков 3.9x7.8 м (4x2 по 512x1024).
R трещина, G заплата, B битумная мастика, A выкрашивание (светлая крошка). Всё рисуется здесь."""
import numpy as np,math
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
from scipy import ndimage as nd
from scipy.spatial import cKDTree
root=Path(__file__).resolve().parents[1];W,H=1024,2048;PX=W/3.9
rng=np.random.default_rng(8)
def noise(s,seed=None):
    n=nd.gaussian_filter(rng.standard_normal((H//8,W//8)),s/8);n=nd.zoom(n,8,order=1);return n/np.abs(n).max()
class S:
    def __init__(s):s.c=Image.new('L',(W,H));s.t=Image.new('L',(W,H));s.p=np.zeros((H,W),'f4');s.a=np.zeros((H,W),'f4');s.d=ImageDraw.Draw(s.c);s.e=ImageDraw.Draw(s.t)
    def crack(s,x,y,ang,length,w=3.,branch=.03,wob=.35,depth=0,on=None,seal=False):
        step=7;a=ang;pts=[(x,y)];d=s.e if seal else s.d
        for i in range(int(length*PX/step)):
            a+=rng.normal(0,wob);a+=(ang-a)*.22
            if rng.random()<.05:a+=rng.choice([-1,1])*rng.uniform(.5,1.1)
            nx,ny=x+math.cos(a)*step,y+math.sin(a)*step
            f=min(1,i/6,(length*PX/step-i)/9);ww=max(1,w*(.45+.75*rng.random())*max(.25,f))
            d.line([(x,y),(nx,ny)],fill=255,width=max(1,int(round(ww))));
            if ww>2.5 and not seal:d.ellipse([nx-ww*.45,ny-ww*.45,nx+ww*.45,ny+ww*.45],fill=255)
            x,y=nx,ny
            if not seal and depth<3 and rng.random()<branch:s.crack(x,y,a+rng.choice([-1,1])*rng.uniform(.5,1.3),length*rng.uniform(.12,.38),w*.62,branch*.8,wob*1.2,depth+1)
            if not(-20<x<W+20 and -20<y<H+20):break
    def alligator(s,cx,cy,rx,ry,cell):
        # сетка вокруг колеи: рёбра Вороного внутри рваного пятна
        n=int(rx*ry*4*PX*PX/(cell*PX)**2*1.5);p=np.stack([rng.uniform(cx-rx*1.2,cx+rx*1.2,n)*PX,rng.uniform(cy-ry*1.2,cy+ry*1.2,n)*PX],1)
        Y,X=np.mgrid[0:H,0:W];wx=X+noise(24)*22+noise(9)*8;wy=Y+noise(24)*22+noise(9)*8
        d,_=cKDTree(p).query(np.stack([wx.ravel(),wy.ravel()],1),k=2);e=(d[:,1]-d[:,0]).reshape(H,W)
        blob=1-np.hypot((X/PX-cx)/rx,(Y/PX-cy)/ry)+noise(70)*.38
        k=np.clip(blob*3.2,0,1);m=np.clip((2.6*k+.6*k*(noise(18)>.2)-e)*1.2,0,1)*(blob>0)
        s.c=Image.fromarray(np.maximum(np.asarray(s.c),(m*255).astype('u1')));s.d=ImageDraw.Draw(s.c)
        s.a=np.maximum(s.a,np.clip(blob*2.4-.9+noise(12)*.8,0,1)*.65)
    def patch(s,x0,y0,x1,y1,wear=0.,seal=True):
        # вырезка с кривыми краями и скруглёнными углами, шов залит мастикой неровно
        pts=[];c=[(x0,y0),(x1,y0),(x1,y1),(x0,y1)]
        off=[(rng.normal(0,.07),rng.normal(0,.10)) for _ in c];c=[(a+u,b+v) for (a,b),(u,v) in zip(c,off)]
        for i in range(4):
            a,b=np.array(c[i]),np.array(c[(i+1)%4]);n=int(np.hypot(*(b-a))/.09)+2;nr=np.array([-(b-a)[1],(b-a)[0]])/np.hypot(*(b-a));j=np.cumsum(rng.normal(0,.010,n));j-=np.linspace(j[0],j[-1],n)
            for t in range(n):pts.append(tuple((a+(b-a)*t/n+nr*(j[t]+rng.normal(0,.006)))*PX))
        im=Image.new('L',(W,H));ImageDraw.Draw(im).polygon(pts,fill=255);im=im.filter(ImageFilter.GaussianBlur(10));m=np.asarray(im)/255.;m=np.clip((m-.5)*9+.5+noise(5)*.25,0,1)
        s.p=np.maximum(s.p,m*(1-wear*np.clip(noise(40)+.3,0,1)))
        if seal:
            edge=np.abs(nd.gaussian_gradient_magnitude(np.asarray(im,'f4'),2.));edge/=edge.max();w=np.clip(noise(60)*1.4+.55,0,1.3)
            s.t=Image.fromarray(np.maximum(np.asarray(s.t),(np.clip(edge*2.2*w-.35+noise(6)*.25,0,1)*255).astype('u1')));s.e=ImageDraw.Draw(s.t)
        return pts
    def out(s):
        c=np.asarray(s.c,'f4')/255;t=np.asarray(s.t,'f4')/255
        rough=noise(3)*.5+.5;c=np.clip(nd.gaussian_filter(c,.8)*1.5-.18*rough,0,1)
        halo=np.clip(nd.gaussian_filter(c,7)*2.6*(noise(14)*.6+.55),0,1)*(1-c);t=np.clip(nd.gaussian_filter(t,1.6)*1.9-.3-.3*rough,0,1)
        r=np.dstack([c,s.p,t,np.clip(np.maximum(s.a*(1-c),halo*.8),0,1)])
        # края отпечатка сходят на нет
        Y,X=np.mgrid[0:H,0:W];f=np.clip(np.minimum(np.minimum(X,W-1-X)/40,np.minimum(Y,H-1-Y)/60),0,1);r*=f[...,None]
        return r.reshape(H//2,2,W//2,2,4).mean((1,3))
L=[]
a=S();a.crack(20,900,.05,3.9,4.2,.07);a.crack(60,1240,-.12,2.6,3.,.05);a.crack(500,900,1.45,1.6,2.8,.05);L.append(a)               # поперечная
a=S();a.alligator(2.75,4.1,.62,2.5,.17);a.crack(700,1500,1.5,2.,2.6,.04);a.crack(560,300,1.62,1.6,2.4,.05);L.append(a)                  # сетка в правой колее
a=S();a.crack(330,40,1.55,7.4,3.6,.055,.30);a.crack(640,900,1.6,2.4,2.4,.05);L.append(a)                                              # продольная
a=S();a.patch(.35,1.3,3.45,6.1);a.crack(300,1700,.1,2.2,2.6,.05);L.append(a)                                                         # широкая заплата
a=S();a.alligator(1.05,3.0,.55,1.5,.15);a.patch(1.9,3.6,3.2,5.6,.35);a.patch(2.5,1.1,3.35,2.1,.2);a.crack(860,700,2.6,1.6,3.,.06);L.append(a) # мелкие заплаты
a=S()
for i in range(15):a.crack(rng.uniform(120,850),rng.uniform(120,1900),rng.normal(0,.35),rng.uniform(.25,1.0),rng.uniform(2.,3.6),.06,.5)
L.append(a)                                                                                                                           # россыпь коротких
a=S();a.crack(180,60,1.5,7.2,9.,0,.16,seal=True);a.crack(20,1300,.06,3.8,9.,0,.18,seal=True);a.crack(600,300,1.2,2.6,8.,0,.2,seal=True);L.append(a) # залитые мастикой
a=S();a.patch(2.55,.2,3.35,7.6,.15);a.crack(500,1000,.2,1.4,2.6,.06);a.crack(690,300,1.56,3.,2.6,.04);L.append(a)                      # полоса от прокладки кабеля
at=np.zeros((2048,2048,4))
for i,s in enumerate(L):at[(i//4)*1024:(i//4+1)*1024,(i%4)*512:(i%4+1)*512]=s.out()
Image.fromarray((at.clip(0,1)*255).astype('u1'),'RGBA').save(root/'game/data/cracks.png')
v=.42*np.ones((2048,2048,3));v=v*(1-.35*at[...,1:2]);v=v*(1-.8*at[...,:1])*(1-.75*at[...,2:3])+.10*at[...,3:]
Image.fromarray((v.clip(0,1)*255).astype('u1')).resize((1000,1000),Image.LANCZOS).save('./cr.jpg',quality=88)
