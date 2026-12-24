"""Individually numbered enamel street plates. See Addresses.cs for station assignment."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import random
from prepare import mipmap
src = Path("Source")
dst = src/"Textures"/"nummer.png"
w,h=216,168
paper=Image.new("RGB",(w*10,h*10),"#3e4343")
fonts=[ImageFont.truetype(str(src/"Fonts"/"BarlowCondensed-SemiBold.ttf"),135),
       ImageFont.truetype("Resources/Fonts/EBGaramond[wght].ttf",140)]
r=random.Random(938686)
for i in range(100):
    img=Image.new("RGB",(w,h))
    dr=ImageDraw.Draw(img)
    row=i%10
    dark,light=r.choice([("#21384a","#f2f1e7"),("#142d48","#f7f6f1"),("#3a4536","#fffce9"),("#eee9d9","#162839"),("#3b3b40","#f2e7db")])
    dr.rectangle((0,0,w,h),dark)
    dr.rounded_rectangle((11,11,w-11,h-11),9,dark,light,4)
    num=str(i+1)
    f=fonts[int(i%4==2)]
    t,l,b,k=f.getbbox(num)
    dr.text(((w-b+t)*.5,(h-l-k)*.5-2),num,font=f,fill=light)
    for k in range(157):
        x,y=r.randint(0,w),r.choice([r.randint(1,19),r.randint(h-19,h)])
        dr.ellipse((x,y,x+r.randint(0,5),y+r.randint(0,4)),r.choice([dark,"#443e36","#714126"]))
    paper.paste(img,((i%10)*w,(i//10)*h))
paper.save(dst)
mipmap(dst,True)
print(dst)
