"""Authored material masks. R renewed asphalt. G branched fatigue cracks. B depressions."""
from pathlib import Path
import cv2 as cv
import numpy as np
from prepare import mipmap
rng=np.random.default_rng(312943)
U=rng.uniform
W,H=1536,7680
channels=[np.zeros((H,W),np.uint8) for i in range(3)]
patch,crack,bowl=channels
def line(img,points,intensity,width):
 cv.polylines(img,[np.int32(points)],False,int(intensity),int(width),lineType=cv.LINE_AA)
def joint(p,q,jitter):
 p,q=np.array(p),np.array(q)
 mid=[p,q]
 for j in range(7):
  mi=[mid[0]]
  for a,b in zip(mid[:-1],mid[1:]):
   d=np.linalg.norm(a-b)
   if d>6:mi.append((a+b)*.5+rng.normal(0,jitter*d,2))
   mi.append(b)
  mid=mi
 return mid
def fracture(p,theta,length,scale,depth):
 n=int(length/20)+1
 d=length/n
 pts=[p];a=theta
 for i in range(n):
  a+=U(-.47,.47)+.18*(theta-a)
  p=p+d*np.array([np.cos(a),np.sin(a)])+rng.normal(0,d*.12,2)
  pts.extend(joint(pts[-1],p,.12)[1:])
  if depth>0 and rng.random()<.086:
   fracture(p,a+U(.45,1.5)*rng.choice([-1,1]),U(.05,.25)*length,scale*.65,depth-1)
 width=max(1,int(scale))
 line(crack,pts,U(19,50),width+4)
 line(crack,pts,U(112,250),width)
 if width>3:line(crack,pts,U(155,242),int(width*.45))
for k in range(25):
 x=U(30,W-70); y=U(50,H-250); w=U(36,290);h=U(75,412)
 v=np.array([[x,y],[x+w,y+U(-12,10)],[x+w+U(-10,10),y+h],[x+U(-5,5),y+h],[x,y]])
 pts=[]
 for i in range(4):pts+=joint(v[i],v[i+1],.017)
 cv.fillPoly(patch,[np.int32(pts)],U(90,255),lineType=cv.LINE_AA)
 line(crack,pts,U(110,215),int(U(1,5)))
 line(bowl,pts,U(32,85),int(U(8,18)))
for i in range(34):
 x=U(0,W);y=U(0,H)
 fracture(np.array([x,y]),rng.choice([0,1.54,1.57,1.58,1.5,3.10,4.6])+U(-.28,.28),U(140,1260),U(1.7,5.3),2)
for i in range(83):
 cv.ellipse(bowl,(rng.integers(0,W),rng.integers(0,H)),(rng.integers(10,84),rng.integers(38,142)),U(-22,22),0,360,U(64,230),-1)
for c in channels:
 e=60;f=np.minimum(np.arange(e)/e,1)
 for z in [c,c[::-1],c.T,c.T[::-1]]:z[:e]=(z[:e]*f[:,None]).astype('uint8')
out=Path('Source/Textures/repair.png')
cv.imwrite(str(out),np.stack([cv.GaussianBlur(bowl,(0,0),12),crack,patch],axis=-1))
mipmap(out)
