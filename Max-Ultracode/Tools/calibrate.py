"""Print for a 4.8 by 3.2 metre rigid test block. Dimension marks every 5 cm."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from prepare import mipmap
root=Path("Source")
w,h=3072,2048
paper=Image.new("RGBA",(w,h),(249,248,244,0))
d=ImageDraw.Draw(paper)
black='#151719'; white='#f3f1e6'; yellow='#efb81b'
def label(p,s,size=68,c=black,a='mm'):
 f=ImageFont.truetype(str(root/'Fonts/BarlowCondensed-SemiBold.ttf'),size)
 d.text(p,s,font=f,fill=c,anchor=a)
for sign in [-1,1]:
 x=0 if sign<0 else w
 width=180
 d.rectangle((min(x,x-width*sign),0,max(x,x-width*sign),h),fill=yellow)
 for i in range(-1,11):
  y=i*320
  d.polygon([(x,y),(x-width*sign,y+180),(x-width*sign,y+340),(x,y+160)],fill=black)
 line=x-sign*738
 d.line((line,7,line,h),fill=black,width=12)
 for j in range(65):
  y=h-5-j*31.84
  ext=89 if j%10==0 or j==64 else (69 if j%2==0 else 34)
  d.line((line,y,line-sign*ext,y),fill=black,width=7 if ext>45 else 5)
  if ext==89:label((line-sign*156,min(h-44,max(y,39))),f'{j*.05:.1f}',75)
 for yc in [537,1449]:
  xc=x-sign*449
  b=(xc-172,yc-172,xc+172,yc+172)
  d.ellipse(b,fill=white,outline=black,width=8)
  for angle in [90,270]:d.pieslice(b,angle,angle+90,fill=black)
 d.rectangle((w//2-399,753,w//2+399,890),fill=black)
 label((w//2,810),'Q  /  04    KAMMWERK',90,white)
label((w//2,977),'MESSSTAND     •     WEST',64)
d.line((w//2,20,w//2,701),fill=black,width=7)
d.line((w//2,1082,w//2,h),fill=black,width=7)
for j in range(9):d.line((w//2-33,1191+j*98,w//2+33,1191+j*98),fill=black,width=6)
out=root/'Textures/block.png'
paper.save(out);mipmap(out,True)
