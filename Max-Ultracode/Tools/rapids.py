"""Bake periodic swells, two slopes and a map of bubble density for the mountain stream."""
from pathlib import Path
import cv2 as cv
import numpy as np
from PIL import Image
from prepare import mipmap
cv.setNumThreads(2)
N=1024
y,x=np.indices((N,N),np.float32)
rng=np.random.default_rng(22986)
def patch(nx,ny=None):
    if ny is None:ny=nx
    field=rng.normal(size=(ny,nx)).astype(np.float32)
    return cv.remap(field,x*nx/N,y*ny/N,cv.INTER_CUBIC,borderMode=cv.BORDER_WRAP)
def drag(a,dx=0.,dy=0.):
    return cv.remap(a,x+dx,y+dy,cv.INTER_CUBIC,borderMode=cv.BORDER_WRAP)
def swirl(s=6):
    return sum(k*patch(s*2**i) for i,k in enumerate([.51,.27,.15,.08,.04,.021,.011]))
u,v=swirl()*128,swirl(5)*131
p,q=swirl(10)*43,swirl(14)*36
def warp(a):return drag(drag(a,u,v),p,q)
foam=warp(patch(18,16)*.82+patch(67,82)*.34+.16*patch(161))
veins=warp(1-np.clip(abs(patch(12,21))*7,0,1))
spritz=np.clip(.39+.22*foam+.41*veins+.13*patch(226)+.16*patch(480),0,1)
h=warp(patch(14,32)*.085)+drag(patch(8,18),u*.66,v*.66)*.12+patch(33,46)*.045
h=cv.GaussianBlur(h,(0,0),1.2)
height=.5+1.53*h
dx,dy=[.5+11*(np.roll(h,-1,axis=i)-np.roll(h,1,axis=i))for i in [1,0]]
fields=np.stack([dx,dy,height,spritz],-1)
out=Path('Source/Textures/rapids.png')
Image.fromarray(np.uint8(np.clip(fields*255,0,255))).save(out)
mipmap(out,True)
