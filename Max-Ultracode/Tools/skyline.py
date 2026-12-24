"""Camera skyline estimates from the heightfield. Positive angle = looking left."""
from pathlib import Path
import math
import numpy as np
import struct
import re
def parse():
 s=Path("Source/World/Relief.cs").read_text().split("Chains=[")[1].split("];")[0]
 return [tuple(float(n.strip().strip("f")) for n in block.split(",")) for block in re.findall(r"\(([^\)]*)\)",s)]
def fade(a,b,x):
 f=np.clip((x-a)/(b-a),0,1)
 return (3-2*f)*f*f
def axes(x,z):
 phi=np.arctan2(-z,x)
 rad=np.hypot(x,z)
 return phi,rad
def translate(n,at,limits):
 x,z,yaw,scale,level,stretch,stride=at
 stride=int(stride)
 name='glarus' if n in [4,5] else 'alpstein' if n==7 else 'oberland'
 field=np.fromfile("Source/Textures/"+name+".dat","<u2").reshape(751,751)[::stride,::stride]/8.
 coords=np.linspace(0,1,751)[::stride]
 u,v=np.meshgrid(coords,coords)
 ax=math.radians(yaw)
 i=(u-.5)*scale*12000
 j=(v-.5)*scale*12000
 p=x+np.cos(ax)*i+np.sin(ax)*j
 q=z-np.sin(ax)*i+np.cos(ax)*j
 angle,r=axes(p,q)
 pad=1260*fade(1.14,1.56,angle)*fade(2.86,2.44,angle)
 edge=fade(0,.142,np.minimum.reduce([u,1-u,v,1-v]))
 g=edge*limits(n,pad,r,p,q)
 y=-240+g*(240+np.maximum(-160,(field-level)*stretch))
 show=y>22
 return np.stack([p,y,q,field,g],axis=-1)[show]
def original(n,pad,r,p,q):
 if n==4:return fade(3330,2210,r)*fade(2210,570,q)
 if n==7:return fade(3605,2935,r)*fade(2130,975,q)
 notch=fade(-4400,-5590,q)*fade(89,1650,p) if n==0 else 0
 return fade(5060+pad-600*notch,6300+pad-800*notch,r)
def screen(s,eye,target,fov,aspect=16./9.,width=1280,limits=original):
 view=np.array(target,dtype=float)-eye;view/=np.linalg.norm(view)
 right=np.cross(view,[0,1,0]);right/=np.linalg.norm(right)
 up=np.cross(right,view)
 out=[]
 for i,chain in enumerate(parse()):
  pts=translate(i,chain,limits)
  v=pts[:,:3]-eye
  z=np.sum(v*view,axis=1);k=width/(2*aspect*np.tan(np.radians(.5*fov)))/z
  x=width*.5+k*np.sum(v*right,axis=1);y=.5*width/aspect-k*np.sum(v*up,axis=1)
  visible=(z>10)&(y<.71*width/aspect)&(x>0)&(x<width)
  if visible.any():
   out.append(np.column_stack([x[visible],y[visible],z[visible],np.ones(visible.sum())*i,pts[visible]]))
 return np.concatenate(out)
def heights(chains,limits=original):
 pts=np.concatenate([translate(i,v,limits) for i,v in enumerate(chains)])
 return pts
def skyline(pts,origin,step=1):
 a,b,c=origin
 x,y,z,h,mask=pts.T
 d=np.hypot(x-a,z-c)
 look=np.degrees(np.arctan2(a-x,c-z))
 angle=np.degrees(np.arctan2(y-b,d))
 n=int(360/step)
 ids=(np.rint(look/step).astype(int))%n
 level=np.full(n,-15.)
 np.maximum.at(level,ids,angle)
 winners=np.zeros(n,dtype=int)
 visible=level[ids]==angle
 winners[ids[visible]]=np.flatnonzero(visible)
 return level,h[winners],mask[winners],d[winners]
course=np.loadtxt('Temp/path.csv',delimiter=',',skiprows=1)
def study(chains,limits=original):
 pts=heights(chains,limits)
 for s in (1060,1620,2660,3140,3900,4280,4690,5930,6620,7360,9270):
  a=course[s//10]
  yaw=round(math.degrees(math.atan2(-a[4],-a[5])))
  m,h,g,d=skyline(pts,a[1:4].copy())
  out=[]
  for phi in range(yaw+35,yaw-36,-5):
   idx=phi%360
   out.append(f"{round(m[idx]):2d}" + ("*" if g[idx]>.95 and h[idx]>3125 else ":" if h[idx]>3125 else " "))
  print(f"{s:4d} y{yaw:3d}     "+" ".join(out))
if __name__=="__main__":
 print(struct.unpack("<iifff",Path("Source/Textures/kyst.dat").read_bytes()[:20]))
 study(parse())
