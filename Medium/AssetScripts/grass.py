from PIL import Image,ImageDraw
import random as r
r.seed(16)
im=Image.new('RGBA',(384,320))
d=ImageDraw.Draw(im)
for _ in range(500):
 x=r.gauss(194,64)
 if x<54 or x>335:continue
 y=r.uniform(12,304)+abs(x-194)*.42
 b=r.randint(65,178)
 d.polygon([(x-2,320),(x+3,320),(x+r.uniform(-45,45),y)],(int(b*.93),b,int(.51*b)))
im.save('Src/leaf6.png')