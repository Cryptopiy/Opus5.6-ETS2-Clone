"""Parametric enamel microrelief for rain. The periodic surface is a 0.624 m square.
RG = slope, B = film distribution. A separate texture contains the dry features.
"""
from pathlib import Path
from prepare import mipmap,dest
import numpy as np
import cv2 as cv
cv.setNumThreads(2)
N=2048
rng=np.random.default_rng(193518)
field=np.zeros((N,N),np.float32)
dirt=np.zeros((N,N),np.float32)
scuffs=np.zeros((N,N),np.float32)
def grain(fx,fy=None):
    if fy is None: fy=fx
    a=rng.standard_normal((fy,fx),dtype=np.float32)
    b=cv.copyMakeBorder(a,3,3,3,3,cv.BORDER_WRAP)
    x,y=np.meshgrid(np.arange(N,dtype=np.float32)*fx/N+3,np.arange(N,dtype=np.float32)*fy/N+3)
    return cv.remap(b,x,y,cv.INTER_CUBIC)
def put(img,sheet,ix,iy):
    h,w=sheet.shape
    x=(np.arange(w,dtype=np.int32)+ix)%N
    y=(np.arange(h,dtype=np.int32)+iy)%N
    join=np.ix_(y,x)
    img[join]=np.maximum(img[join],sheet)
# Broad, thin rivulets. A few have a heavy bead at the leading end.
for i in range(460):
    x,y=rng.integers(0,N,size=2)
    height=int(rng.uniform(17,223))
    bend=rng.uniform(-.041,.066)
    radius=rng.uniform(.8,2.38)
    dy,dx=np.mgrid[0:height,-16:17].astype('f')
    k=dy/height
    offset=(dy-height)*bend+np.sin((dy-height)*.09)*1.3
    r=radius*(.54+.46*k)*(1+.31*np.sin(dy*.41+.43*np.sin(.07*dy)))
    film=np.sqrt(np.clip(1.-((dx-offset)/r)**2,0.,1.))*(.13+.14*k)*np.clip(k*3.,0.,1.)
    put(field,film,x-16,y-height)
    put(dirt,np.exp(-.6*((dx-offset)/(r*1.63))**2)*k*.5,x-16,y-height)
# Scatter spherical caps. A contact angle and downward sag give variable pitch.
stamps={}
for i in range(26869):
    x,y=rng.integers(0,N,size=2)
    rad=float(np.clip(.71+rng.lognormal(-.172,.947),.76,10))
    r=max(3,round(rad*4))
    ratio=int(rng.integers(5,9))
    if (r,ratio) not in stamps:
        rx=r*.25
        ry=rx*ratio/5.5
        a=int(rx*1.51)+2;b=int(ry*1.62)+2
        l,u=np.mgrid[-b:b+1,-a:a+1].astype('f')
        h=l/ry
        w=u/rx
        t=np.sqrt(np.clip(1-h*h-w*w*(1.-.396*h),0,1))*rx
        t=cv.GaussianBlur(t,(3,3),.54)
        stamps[r,ratio]=(t,a,b)
    cap,a,b=stamps[r,ratio]
    put(field,cap*rng.uniform(.347,.815),x-a,y-b)
for i in range(1162):
    x,y=rng.integers(0,N,size=2)
    size=rng.lognormal(2.64,.962)
    angle=rng.normal(.004,.218) if i%7 else rng.uniform(-np.pi,np.pi)
    pts=[]
    for j in np.linspace(-1,1,7):
        pts.append([x+size*j*np.cos(angle),y+size*j*np.sin(angle)+size*j*j*.031])
    cv.polylines(scuffs,[np.around(pts).astype('i')],False,float(rng.uniform(.19,.872)),1)
scuffs=cv.GaussianBlur(scuffs,(3,3),.53)
salt=grain(97)*.077+grain(49)*.114+grain(6)*.122+grain(411)*.115+grain(1344)*.176+grain(16,6)*.13+.37
drag=grain(658,19)*.181+grain(149,10)*.176+grain(42,6)*.184+grain(286,27)*.11+.262
dust=np.stack([salt,dirt*.89+drag,scuffs+.196*np.maximum(0,salt-.28)],axis=2)
fold=cv.GaussianBlur(field,(3,3),.41)
gx,gy=np.gradient(fold,axis=1),np.gradient(fold,axis=0)
slope=np.sqrt(1.+gx*gx+gy*gy)
wet=np.stack([.5-.5*gx/slope,.5+.5*gy/slope,1.123*field],axis=2)
for name,a in [('beading',wet),('runmark',dust)]:
    path=dest/(name+'.png')
    assert cv.imwrite(str(path),np.clip(a*255+.5,0,255).astype('uint8')[:,:,::-1])
    mipmap(path,True)
    print(path,a.mean(axis=(0,1)))
