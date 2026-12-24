"""Лист сравнения прогонов.  python Tools/claude/cmp.py ВЫХОД ширина имя1 имя2 … [--only 0,3,5]"""
import sys
from pathlib import Path
from PIL import Image,ImageDraw
d=Path(__file__).resolve().parents[2]/'Temp/claude'
a=sys.argv[1:];only=None
if '--only' in a:
    i=a.index('--only');only=[int(x) for x in a[i+1].split(',')];del a[i:i+2]
out,w,names=a[0],int(a[1]),a[2:]
def f(n,i):return d/(n+(f'-{i}' if i else '')+'.png')
idx=only or [i for i in range(200) if all(f(n,i).exists() for n in names)]
ims=[[Image.open(f(n,i)).convert('RGB') for n in names] for i in idx]
h=round(ims[0][0].height*w/ims[0][0].width)
b=Image.new('RGB',(w*len(names),h*len(idx)))
for r,(i,row) in enumerate(zip(idx,ims)):
    for c,im in enumerate(row):
        im=im.resize((w,h),Image.LANCZOS);ImageDraw.Draw(im).text((6,4),f'{names[c]} {i}',fill=(255,230,80),stroke_width=2,stroke_fill=(0,0,0));b.paste(im,(c*w,r*h))
b.save(d/(out+'.jpg'),quality=88);print(d/(out+'.jpg'),b.size)
