"""Lossless originals stay untouched. Make scaled contact proofs for quick inspection."""
from pathlib import Path
from PIL import Image,ImageDraw
import argparse
p=argparse.ArgumentParser()
p.add_argument('images',nargs='+')
p.add_argument('-w',type=int,default=760);p.add_argument('-c',type=int,default=2)
p.add_argument('-n',type=int,default=0);p.add_argument('-o',default='proof')
a=p.parse_args()
def path(n):
 p=Path(n)
 return p if p.exists() else Path('Temp')/(n+'.png')
paths=[path(n) for n in a.images]
if a.n:paths+=[path(a.images[-1]+'-'+str(i)) for i in range(1,a.n)]
shots=[]
for src in paths:
 s=Image.open(src);h=round(s.height*a.w/s.width)
 shots.append(s.convert('RGB').resize((a.w,h),Image.Resampling.LANCZOS))
h=max(i.height for i in shots);x=min(len(shots),a.c)
sheet=Image.new('RGB',(x*a.w,h*((len(shots)+x-1)//x)),(26,28,30))
for j,t in enumerate(shots):sheet.paste(t,(j%x*a.w,j//x*h))
sheet.save(Path('Temp')/(a.o+'.jpg'),quality=94)
