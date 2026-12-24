"""Кора лиственных: leaf_bark.jpg (Poly Haven tree_bark_03, CC0) и берёза leaf_birch.jpg, нарисованная процедурно. python tools/leaf_bark.py"""
import json,urllib.request as u,math
from pathlib import Path
import numpy as np,cv2
root=Path(__file__).resolve().parents[1];D=root/'work/dl_flora/bark';D.mkdir(parents=True,exist_ok=True);out=root/'game/data';H={'User-Agent':'asset-fetch/1.0'}
def raw(x):return u.urlopen(u.Request(x,headers=H),timeout=120).read()
f=None
for m,k in(('Diffuse','c'),('nor_gl','n')):
    p=D/f'tree_bark_03_{k}.jpg'
    if not p.exists():
        f=f or json.loads(raw('https://api.polyhaven.com/files/tree_bark_03'));p.write_bytes(raw(f[m]['1k']['jpg']['url']))
c=cv2.imread(str(D/'tree_bark_03_c.jpg')).astype('f4')/255;g=c.mean(2,keepdims=True)
# серо-бурая кора липы и дуба, зелени мало
low=cv2.GaussianBlur(np.tile(g,(3,3)).reshape(g.shape[0]*3,-1),(0,0),60)[g.shape[0]:2*g.shape[0],g.shape[1]:2*g.shape[1],None]
q=np.clip(g/np.maximum(low,.05),.2,2.2)**1.15;tone=np.array([.205,.255,.290],'f4');res=q*tone*(.55+.45*c/np.maximum(g,.02))
cv2.imwrite(str(out/'leaf_bark.jpg'),(res.clip(0,1)*255).astype('u1'),[1,93])
n=cv2.imread(str(D/'tree_bark_03_n.jpg'));cv2.imwrite(str(out/'leaf_bark_n.jpg'),n,[1,93])
# берёза: белая береста с горизонтальными чечевичками, тёмными шрамами и отслоениями; повторяется по обеим осям
S=1024;r=np.random.default_rng(5)
def noise(sx,sy,seed):
    a=np.random.default_rng(seed).random((sy,sx)).astype('f4');a=np.pad(a,2,mode='wrap');b=cv2.resize(a,((sx+4)*S//sx,(sy+4)*S//sy),interpolation=cv2.INTER_CUBIC);x,y=2*S//sx,2*S//sy;return b[y:y+S,x:x+S]
h=.55*noise(4,40,1)+.30*noise(9,120,2)+.15*noise(40,300,3);base=np.array([.735,.785,.800],'f4')*(.80+.30*h[...,None])*(1-.10*noise(6,5,4)[...,None])
warm=np.clip(noise(5,14,6)-.55,0,1)[...,None]*1.6;img=base*(1-warm*np.array([.42,.24,.12],'f4'));hgt=.6*h
def bar(x,y,w,t,dk,sp=0.):
    global img,hgt
    Y,X=np.mgrid[-int(t*3+4):int(t*3+5),-int(w*.6+6):int(w*.6+7)].astype('f4');e=1-(np.abs(X)/(w*.5))**2.2;th=t*np.sqrt(np.clip(e,0,1))*(1+.35*np.sin(X*.13+x)+.2*np.sin(X*.41+y));a=np.clip(th-np.abs(Y+sp*np.sin(X*.05+x))+.5,0,1)*(e>0)
    yy=(Y.astype(int)+int(y))%S;xx=(X.astype(int)+int(x))%S;img[yy,xx]=img[yy,xx]*(1-a[...,None]*dk)+np.array([.055,.060,.070],'f4')*a[...,None]*dk;hgt[yy,xx]=hgt[yy,xx]*(1-a)+.15*a
for i in range(560):bar(r.integers(S),r.integers(S),r.uniform(14,90),r.uniform(.7,2.0),r.uniform(.35,.85),1.)
for i in range(26):bar(r.integers(S),r.integers(S),r.uniform(90,240),r.uniform(2.5,6),r.uniform(.6,.9),3.)
for i in range(9):
    # чёрные ромбы у старых сучьев
    x,y=r.integers(S),r.integers(S)
    for k in range(-16,17):bar(x+r.integers(-6,7),y+k*2.2,(1-abs(k)/17.)*r.uniform(90,130)+6,2.6,.92)
    for s in(-1,1):
        for k in range(20):bar(x+s*(40+k*4),y-10+k*2.4,16,1.6,.75)
cv2.imwrite(str(out/'leaf_birch.jpg'),(img.clip(0,1)*255).astype('u1'),[1,93])
hh=cv2.GaussianBlur(np.pad(hgt,8,mode='wrap').astype('f4'),(0,0),1.2)[8:-8,8:-8];gy,gx=np.gradient(hh);N=np.dstack([-gx*7,gy*7,np.ones_like(gx)]);N/=np.linalg.norm(N,axis=2,keepdims=True);cv2.imwrite(str(out/'leaf_birch_n.jpg'),((N[...,::-1]*.5+.5)*255).astype('u1'),[1,93])
