"""Town and field materials, dark leaded glass, clock dial and hay. No external images."""
import math, random, numpy as np
from PIL import Image, ImageDraw, ImageFont
from pathlib import Path
from prepare import mipmap
root=Path("Source/Textures")
def save(im,name):
 p=root/(name+'.png');im.save(p);mipmap(p,True)
def font(h):return ImageFont.truetype(str(Path('Source/Fonts')/'BarlowCondensed-SemiBold.ttf'),h)
def clock():
 im=Image.new("RGB",(1024,1024),'#262923')
 d=ImageDraw.Draw(im)
 gold='#d8b27e';silver='#f5ecd0';dark='#282a25'
 def p(h,r):return (512+math.sin(h*math.tau/60)*r,512-math.cos(h*math.tau/60)*r)
 def circle(r,w,c): d.ellipse((512-r,512-r,512+r,512+r),outline=c,width=w)
 for r,w,c in [(508,29,gold),(474,3,silver),(458,5,gold),(395,5,gold),(281,4,silver),(272,10,gold),(82,5,gold)]:
  circle(r,w,c)
 for j in range(60):
  width=12 if j%5==0 else 6
  d.line([p(j,446),p(j,409 if j%5 else 402)],silver,width)
 for j,label in enumerate(['XII','I','II','III','IV','V','VI','VII','VIII','IX','X','XI']):
  d.text(p(5*j,338),label,font=font(101),anchor='mm',fill=silver)
 d.text((512,364),'LINDENAU',font=font(51),anchor='mm',fill=gold)
 d.text((512,669),'1886',font=font(58),anchor='mm',fill=gold)
 for k in range(12):
  d.line([p(k*5,49),p(k*5,76)],silver,4)
 save(im,'dial')
def rose():
 size=512;im=Image.new("RGB",(size,size),'#1a1e23')
 d=ImageDraw.Draw(im)
 r=random.Random(310)
 tone=['#b3442d','#4c737d','#293e68','#c99241','#928847','#c4aa7a','#98413c','#88a7a5']
 for y in range(-1,11):
  for x in range(-1,10):
   u=x*64+(y%2)*32;v=y*51
   d.polygon([(u,v-48),(u+30,v),(u,v+48),(u-30,v)],fill=r.choice(tone),outline='#101625',width=3)
 for t in (177,125,70):
  d.ellipse((256-t,256-t,256+t,256+t),outline='#1b1b20',width=17)
  d.ellipse((260-t,260-t,252+t,252+t),outline='#cfaf77',width=4)
 for k in range(8):
  a=k*math.tau/8
  x,y=256+99*math.cos(a),256+99*math.sin(a)
  d.ellipse((x-32,y-32,x+32,y+32),r.choice(tone),'#261f25',7)
 save(im,'lancet')
def straw():
 # Pattern at the exposed end of a rolled bale. Spiral fibres with broken stems.
 im=Image.new('RGB',(1024,1024),'#76512a');d=ImageDraw.Draw(im)
 r=random.Random(154);w=512
 def p(a,rad):
  return (w+rad*math.sin(a),w+rad*math.cos(a))
 for i in range(53053):
  rad=math.sqrt(r.random())*525
  a=r.uniform(0,math.tau)
  grain=.6+.4*math.cos(.23*rad+a)
  yaw=r.uniform(-.35,.35)
  h=r.uniform(.65,1.43)*(1-.18*grain)
  rgb=tuple(min(255,int(c*h)) for c in (209,164+r.uniform(-17,11),95+r.uniform(-21,22)))
  d.line([p(a,rad),p(a+.059,rad+8*yaw),p(a+r.uniform(.1,.2),rad+28*yaw)],rgb,r.randint(1,5))
 save(im,'hayroll')
def town():
 out=Image.new("RGBA",(2048,1024))
 names=['LANDHAUS','Lindenau','ZUM HIRSCH','KAFFEEHAUS','Gilberts Hof','Bäckerei','Steinjoch','Alpenruhe']
 for j in range(32):
  label=Image.new("RGBA",(512,128));d=ImageDraw.Draw(label)
  if j<8:
   fg='#eadaba';bg=['#664832','#242b2a','#475641','#1f4339'][j%4]
   d.rounded_rectangle((5,5,507,123),5,bg,fg,5)
   f=font(95);size=int(95*min(1,478/f.getlength(names[j])))
   d.text((256,59),names[j],font=font(size),anchor='mm',fill=fg)
  elif j<16:
   d.rounded_rectangle((8,5,504,123),9,'#285978','#eeeeee',5)
   d.text((256,57),['Kirchplatz','Am Kleeweg','Dorfstraße','Finkenweg','Am Weiher','Hohlweg','Alte Post','Am Bach'][j-8],font=font(88),anchor='mm',fill='#fdf7df')
  else:
   d.rectangle((158,3,354,125),'#192e39','#f8f6df',5)
   d.text((256,58),str(2*j-29),font=font(112),anchor='mm',fill='#efefe6')
  out.paste(label,(512*(j%4),128*(j//4)))
 save(out,'town')
clock();rose();straw();town()
