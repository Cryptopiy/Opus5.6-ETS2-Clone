"""Freight traffic and drain/runoff masks in the metric coordinate system of the quay."""
import numpy as np
from pathlib import Path
import cv2 as cv
from prepare import mipmap
rng=np.random.default_rng(57104)
U=rng.uniform
W=1536
H=6144
k=W/32
tread,dust,strip=[np.zeros((H,W),np.uint8) for i in range(3)]
def line(img,p,val,width):
    cv.polylines(img,[np.int32(p*k)],False,int(val),max(1,int(width*k)),lineType=cv.LINE_AA)
def paint(img,x,y,i,r):
    cv.ellipse(img,(int(k*x),int(k*y)),(max(1,int(k*r)),max(1,int(k*r*U(.47,1.52)))),U(-26,38),0,360,i,-1)
def tracks(points,tone,n):
    x,y=points.T
    ux,uy=np.gradient(x),np.gradient(y)
    d=np.sqrt(ux**2+uy**2)
    normal=np.column_stack([uy/d,-ux/d])
    for sign in (-1,1):
        for i in range(n):
            pos=points+normal*(sign*(.86+i*.28))
            line(dust,pos,tone*.63,.42)
            line(tread,pos,tone*.71,.23)
            for s in np.linspace(-.081,.081,4):
                line(tread,pos+normal*s,tone*U(.8,1.24),.03)
            for j in np.arange(0,len(pos)-4,5):
                if rng.random()<.54: continue
                line(tread,pos[j:j+2],tone*.71,.188)
for i in range(12):
    sy=(U(.07,.22)+i)*10.7+1
    y=np.linspace(sy,sy+U(14,32),171)
    side=rng.choice((-1,1))
    v=U(-1.51,.91)
    x=16+1.74*side+v*np.sin(.18*y+U(.1,6.27))+.18*np.sin(y*.62+.4*i)
    tracks(np.column_stack([x,y]),U(21,101),1)
for side,heights in [(-1,[18,56,95]),(1,[34,78,112])]:
    for y0 in heights:
        r=U(4.05,10)
        for rep in range(2):
            c=[16+(1.97+r)*side,y0+U(-1.16,.33)]
            t=np.linspace(-.006*np.pi,np.pi*U(.48,.57),172)
            x=c[0]-side*np.cos(t)*r
            y=c[1]+np.sin(t)*r*(-1)**rep
            tracks(np.column_stack([x,y]),U(87,227),1+(rep%2))
            r*=U(.86,1.08)
for i in range(220):
    x=U(1,31)
    y=U(1,127)
    r=U(.12,.59)
    for j in range(19):
        q,p=rng.normal(size=2)
        paint(dust,x+q*r,y+p*r,U(67,240),r*U(.044,.54))
for j in range(160):
    y=U(0,128)
    x=16+(U(3.21,6.51))*rng.choice((-1,1))
    for f in range(64):
        paint(strip,x+U(-.9,.9),y+U(-1,1),U(43,254),U(.006,.085))
for i in range(260):
    x=U(.37,31.54)
    y=U(.56,127.6)
    r=U(.01,.22)
    for j in range(17):
        q,p=rng.normal(size=2)
        paint(strip,x+q*r,y+p*r,U(46,234),r*U(.01,.39))
for c in [tread,dust,strip]:
    edge=102
    t=np.arange(edge)/edge
    for v in [c,c[::-1],c.T,c.T[::-1]]:v[:edge]=(v[:edge]*t[:,None]).astype('uint8')
out=Path('Source/Textures/loading.png')
cv.imwrite(str(out),np.stack([strip,cv.GaussianBlur(dust,(0,0),3.7),tread],axis=-1))
mipmap(out)
