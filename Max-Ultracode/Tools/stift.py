"""An original pale, enamel-and-ochre church clock face, without hands."""
from PIL import Image,ImageDraw
from townprint import save,font
from math import sin,cos,tau
import numpy as np
rng=np.random.default_rng(20261220)
y,x=np.indices((1024,1024),np.float32)
stain=np.hypot(x-512,y-512)
stain=1-.19*np.clip((stain-444)/73,0,1)+rng.normal(0,.026,size=x.shape)+.018*np.sin(.052*x+.11*np.sin(.23*y))+.016*np.sin(.138*y)
im=Image.fromarray(np.uint8(np.clip(stain[:,:,None]*np.array([236,225,199]),0,255)))
d=ImageDraw.Draw(im)
bronze='#917345'
ink='#352a21'
def at(i,r):return (512+sin(i*tau/60)*r,512-cos(i*tau/60)*r)
for i in range(60):
 d.line([at(i,450 if i%5==0 else 470),at(i,490)],ink,11 if i%5==0 else 5)
for r,w,c in [(493,7,bronze),(435,4,ink),(303,4,ink),(297,9,bronze),(103,7,bronze),(86,4,ink)]:
 d.ellipse((512-r,512-r,512+r,512+r),outline=c,width=w)
for i,label in enumerate(['XII','I','II','III','IV','V','VI','VII','VIII','IX','X','XI']):
 d.text(at(i*5,369),label,font=font(126),fill=ink,anchor='mm')
 d.line([at(i*5,96),at(i*5,121)],ink,8)
 d.polygon([at(i*5,268),at(i*5-.47,224),at(i*5,176),at(i*5+.47,224)],bronze)
save(im,'kaiser')
