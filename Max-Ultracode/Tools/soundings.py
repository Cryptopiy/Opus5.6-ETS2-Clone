"""Remap DTM1 and DOM1 as a common synthetic inlet. Terrain and crown geometry only.
Provenance and links in kyst.py. U and V are local horizontal distances in metres.
"""
from pathlib import Path
import cv2 as cv
import numpy as np
from kyst import obtain,base
import sys
from prepare import mipmap
dest=Path("Source/Textures")
W,H=7168,3072
dx=1.25
u0=-2380
v0=-900
us=u0+dx*np.arange(W,dtype='f')
vs=v0+dx*np.arange(H,dtype='f')
def smooth(x,l,r):
 v=np.clip((x-l)/(r-l),0,1)
 return v*v*(3-2*v)

def remap():
 h=np.zeros((H,W),np.float32)
 height=h.copy()
 join=smooth(us,1620,2070)
 for n,key in enumerate(['110-120','112-132']):
  f='33-'+key
  fm=obtain(f,'DTM1',1)
  canopy=obtain(f,'DOM1',1)
  canopy-=fm
  canopy[(canopy<0)|(canopy>39)]=0
  canopy*=smooth(fm,1,7)
  canopy=cv.medianBlur(canopy,3)
  fm[fm<-10]=0
  columns=np.where((join if n else 1-join)>0)[0]
  r=slice(columns[0],columns[-1]+1)
  x=us[r]
  if n==0:
   a=4700+x/.53
   b=10052+85*smooth(x,-1550,-545)+325*smooth(x,930,2230)-545*smooth(x,1570,2240)
   scale=.54
  else:
   a=8500-(x-1620)/.68
   b=9620-1355*smooth(x,2440,1490)
   scale=-.621
  sk=np.minimum.reduce([smooth(a,12,370),smooth(a,14980,14500),smooth(x,6560,5800),smooth(x,-2380,-1980)])
  for row in range(0,H,128):
   y=vs[row:row+128].reshape(-1,1)
   ma=np.ascontiguousarray(np.broadcast_to((a-1)/2,(128,len(a))))
   mb=(b+y/scale-1)/2
   wax=sk*smooth(mb,7487,7320)*smooth(mb,1,213)*smooth(y,2938,2280)*smooth(y,-893,-825)*smooth(x-.29*y,6010,5735)
   v=cv.remap(fm,ma,mb,cv.INTER_LINEAR,borderMode=cv.BORDER_REFLECT)
   top=cv.remap(canopy,ma,mb,cv.INTER_LINEAR,borderMode=cv.BORDER_REFLECT)
   slope=.55 if n==0 else .533
   lift=1+.1*np.sin(x*.0014+1)*smooth(v,70,540)
   z=v*slope*lift - 1.36 - 5*smooth(v,2,0)
   factor=join[r] if n else 1-join[r]
   h[row:row+128,r]+=factor*(z*wax-29*(1-wax))
   height[row:row+128,r]+=factor*top*wax
  del fm,canopy
 for k,field in [('ground',h),('stand',height)]:np.save(base/(k+'.npy'),field)
 for u in range(-1750,6001,250):
  x=round((u-u0)/dx)
  land=h[:,x]>1.4
  y0=np.argmax(land)
  print(f'{u:>6d} shore {vs[y0]:5.0f}  peak {h[:,x].max():4.0f}   wood {np.percentile(height[:,x],97):4.1f} m')
 for i in [900,1060,1160,1260,1360,1460,1560,1598]:
  x,z=np.dot(np.array([401.25-.276*i,1168.77-.9611*i]),np.array([[-.851,-.525],[.525,-.851]]))
  print(f'Rail {i} -> {x:.0f},{z:.0f} at {h[round((z-v0)/dx),round((x-u0)/dx)]:.1f} m')
 return h,height

def preview(h,trees):
 g=cv.resize(h,(W//4,H//4),interpolation=cv.INTER_AREA)
 f=cv.resize(trees,g.shape[::-1],interpolation=cv.INTER_AREA)
 dz,dx1=np.gradient(g,dx*4)
 lit=(.64-.4*dx1+.61*dz)/np.sqrt(1+dz**2+dx1**2)
 grey=smooth(g,255,620)
 rgb=np.dstack([.31+grey*.37,.59+grey*.16,.41+grey*.32])*(lit.clip(.08,1.3)[:,:,None]**.66)
 rgb*=1-.56*smooth(f,1,9)[:,:,None]
 rgb[g<.1]=(.39,.2,.102)
 rgb=np.uint8(np.clip(rgb,0,1)*255)
 for u in range(-2000,6500,500):
  x=round((u-u0)/(dx*4))
  cv.putText(rgb,str(u),(x-10,23),cv.FONT_HERSHEY_SIMPLEX,.43,(212,242,212))
  for v in range(-500,3000,500):
   y=round((v-v0)/(dx*4));cv.drawMarker(rgb,(x,y),(70,210,239),0,9,1)
 cv.imwrite('Temp/shore.jpg',rgb,[cv.IMWRITE_JPEG_QUALITY,96])

def terrain():
 return [np.load(base/(key+'.npy')) for key in ('ground','stand')]

if __name__=='__main__':
 h,t=terrain() if '--cache' in sys.argv else remap()
 preview(h,t)
