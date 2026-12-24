import cv2,numpy as np,glob,random as r,math
from PIL import Image,ImageDraw
for f in glob.glob('Src/*sky.jpg'):
 a=cv2.imdecode(np.fromfile(f,np.uint8),-1)
 if a.dtype==np.uint8:continue
 a=a/np.percentile(a[:480],55)*.62
 cv2.imwrite(f,255*np.power(a/(1+a),.5))
r.seed(45)
for i in range(7):
 im=Image.new('RGBA',(768,1200))
 d=ImageDraw.Draw(im)
 def twig(x,y,l,a,w,n,c):
  X,Y=x+l*math.cos(a),y+l*math.sin(a)
  d.line((x,y,X,Y),(60,48,35),max(1,int(w)))
  if n:
   for j in range(3):
    u=r.uniform(.5,1)
    twig(x+(X-x)*u,y+(Y-y)*u,l*r.uniform(.54,.79),a+r.gauss(0,.52),w*.61,n-1,c+r.randint(-10,14))
  else:
   for _ in range(24):
    b=c+r.randint(-30,25)
    xx=X+r.gauss(0,8);yy=Y+r.gauss(0,7)
    d.ellipse((xx,yy,xx+5,yy+7),(int(b*(.69 if i<3 else .85)),b,int(b*.53)))
 if i<3:
  d.polygon([(371,1200),(384,40),(396,1200)],(73,57,45))
  for j in range(390):
   y=r.uniform(60,960+i*56)
   twig(384,y,(25+y*.12)*r.uniform(.35,1.3),r.choice([0,math.pi])+r.gauss(0,.25),4,4,110-int(y*.043))
 elif i<6:
  for j in range(19):twig(384,1210,r.uniform(270,410),-1.57+r.gauss(0,.27),30,6,r.randint(66,128))
 else:
  for j in range(1600):
   x=r.randint(0,768); y=r.randint(160,1150)
   b=r.randint(60,175)
   d.polygon([(x-6,1200),(x+6,1200),(x+r.gauss(0,84),y)],(b,b,int(b*.45)))
 im.resize((512,800),Image.Resampling.LANCZOS).save('Src/leaf%d.png'%i)
