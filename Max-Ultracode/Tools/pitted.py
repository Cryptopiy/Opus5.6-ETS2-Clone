"""Spatially periodic fields for thermoplastic abrasion, fine aggregate and pits.
The material is authored at 1 mm resolution. No artwork is sampled.
"""
import numpy as np
import cv2 as cv
from pathlib import Path
from prepare import mipmap
cv.setNumThreads(2)
W,H=1024,2048
R=np.random.default_rng(855604)
U=R.uniform
def noise(n):
    rows,cols=H//n,W//n
    a=R.normal(size=(rows,cols)).astype(np.float32)
    b=cv.resize(np.pad(a,2,mode='wrap'),((cols+4)*n,(rows+4)*n),interpolation=cv.INTER_CUBIC)
    c=b[2*n:-2*n,2*n:-2*n]
    return (c-c.mean())/c.std()
def sat(a):
    return np.clip(a,0,1)
a,b,c,d,e,f,g=(noise(n) for n in (1,2,4,8,16,32,64))
# Raised stone chips leave a pitted texture after multiple truck tyres pass
# and make small chips in the paint coalesce into larger irregular islands.
coarse=.14*a+.36*b+.51*c+.31*d+.17*e
contact=.16*a+.65*b+.29*c+.16*d
pits=.19*a+.55*b-.32*c+.25*d+.14*f
flint=sat(1.43*(coarse-.94))
high=sat(1.52*(contact-1.42))
skin=np.zeros((H,W),np.uint8)
for i in range(6500):
    x=R.integers(0,W)
    y=R.integers(0,H)
    length=int(U(1,7))
    angle=U(0,180)
    for dx in ((0,W) if x<=8 else (0,-W) if x>=W-8 else (0,)):
        for dy in ((0,H) if y<=8 else (0,-H) if y>=H-8 else (0,)):
            cv.ellipse(skin,(int(x+dx),int(y+dy)),(1+length,int(U(.3,.7)*length+1)),angle,0,360,round(U(80,255)),-1,cv.LINE_AA)
stones=skin.astype(np.float32)/255
abrasion=.33*coarse+.22*d+.18*e+.16*f+.117*g+.32*stones+.083*a
weather=sat(.49+abrasion*.431)
top=sat(.432+.104*pits+.19*flint+.45*high+.46*stones-.19*sat((-1.07-coarse)*1.3))
grain=sat(.461+.277*contact+.144*coarse-.31*stones)
out=Path('Source/Textures/pitted.png')
cv.imwrite(str(out),np.rint(np.stack([grain,top,weather],axis=2)*255).astype('uint8'),[cv.IMWRITE_PNG_COMPRESSION,6])
mipmap(out,True)
print(out,np.percentile(weather,[10,20,50,80,90,95,98]),top.mean(),top.std())
