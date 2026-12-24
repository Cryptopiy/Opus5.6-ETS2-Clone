"""Deposits on a laminated screen and the fracture field for a collision."""
from PIL import Image,ImageDraw,ImageFilter
import math,random
from pathlib import Path
from prepare import mipmap
random.seed(40263)
uniform=random.uniform
tau=math.tau
def vadd(p,a,r):
 return (p[0]+math.cos(a)*r,p[1]+math.sin(a)*r)
size=(4096,2048)
insects,hairline,damage=[Image.new('L',size) for i in range(3)]
d=ImageDraw.Draw(insects)
for k in range(217):
 p=uniform(12,4084),uniform(6,2041)
 if 480<p[1]<1660 and 320<p[0]<3760 and random.random()<.78:continue
 r=uniform(.55,6.2) if k<30 else uniform(1.0,2.1)
 d.ellipse((p[0]-r,p[1]-.65*r,p[0]+r,p[1]+.65*r),fill=random.randint(64,196))
 a=uniform(-4,-.14)
 for j in range(random.randint(4,17)):
  q=vadd(p,a+random.gauss(0,.64),r*random.expovariate(.41))
  d.line([q,vadd(q,a,r*random.random()*1.34)],fill=random.randint(34,112),width=random.choice([1,1,1,2]))
dh=ImageDraw.Draw(hairline)
for s in [.448,.934]:
 for k in range(450):
  r=uniform(135,1845);x=s*4096; y=2035
  a=uniform(96,153)
  dh.arc((x-r,y-r,x+r,y+r),a,a+uniform(1,72),fill=random.randint(17,223),width=1)
d=ImageDraw.Draw(damage)
def crack(p,a,r,w=2,stem=True):
 for k in range(120):
  if r<0:break
  a+=random.gauss(0,.066)
  l=uniform(13,52)
  q=vadd(p,a,l)
  d.line((p,q),fill=random.randint(108,255),width=w)
  if random.random()>.8 and stem:
   crack(q,a+random.choice([1,-1])*uniform(.18,.79),r*uniform(.11,.47),1,False)
  p=q;r-=l
for x,y,spread in [(1780,1734,970),(2930,1587,1110),(84,982,660),(3877,196,530)]:
 angles=sorted(uniform(0,tau) for _ in range(25))
 for a in angles:crack((x,y),a,spread*uniform(.47,1.52),random.choice([1,2,2,3]))
 for i in range(27):
  r=19+i**1.87
  last=None
  for a in angles:
   q=vadd((x,y),a,r*uniform(.874,1.136))
   if last and random.random()<.89-i*.016:
    mid=((last[0]+q[0])*.5,(last[1]+q[1])*.5)
    d.line([last,vadd(mid,a+math.pi,.075*r),q],fill=random.randint(96,249),width=random.randint(1,3))
   last=q
 for i in range(570):
  q=vadd((x,y),uniform(0,tau),random.expovariate(.013))
  points=[vadd(q,j*tau/3+uniform(-.8,.8),uniform(3,17)) for j in range(3)]
  d.polygon(points,fill=random.randint(27,133),outline=random.randint(118,255))
mask=Image.merge('RGB',(insects,hairline,damage)).resize((2048,1024),Image.Resampling.LANCZOS)
p=Path('Source/Textures/laminate.png')
mask.save(p)
mipmap(p,True)
