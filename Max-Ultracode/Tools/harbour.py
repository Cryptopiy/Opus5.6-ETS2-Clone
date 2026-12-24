"""Inspection of the two ship lanes over the actual game triangles."""
import struct
import numpy as np
from PIL import Image,ImageDraw
with open('Temp/marine.dat','rb') as f:
    w,h,x,y,s=struct.unpack('<iifff',f.read(20))
    land=np.fromfile(f,'<f4',w*h).reshape(h,w)
    pic=np.zeros((h,w,3),np.uint8)
    pic[:]=[17,37,48]
    pic[land>=-7]=[39,74,89]
    pic[land>=-3]=[67,114,124]
    pic[land>=0]=[83,113,66]
    pic[land>=20]=[125,150,79]
    pic[land>=50]=[156,179,128]
    pic[land>=120]=[196,184,179]
    pic[land==35]=[243,240,236]
    im=Image.fromarray(np.ascontiguousarray(pic[::-1,::1]))
    d=ImageDraw.Draw(im)
    for u in range(3500,7701,250):
        for v in range(-4250,-800,250):
            a=(u-x)/s
            b=h-1-(v-y)/s
            d.line((a-5,b,a+5,b),'#9baabb')
            d.line((a,b-5,a,b+5),'#9baabb')
            if v==-1000 or v==-4250:d.text((a-10,b+8),str(u),'#fff')
            if u==3500 or u==7500:d.text((a+8,b-6),str(v),'#fff')
    for col in ['#ffe799','#fe7f51']:
        n=struct.unpack('<i',f.read(4))[0]
        p=np.fromfile(f,'<f4',n*2).reshape(-1,2)
        d.line([((u-x)/s,h-1-(v-y)/s) for u,v in p],col,5)
    im.save('Temp/channels.png')
