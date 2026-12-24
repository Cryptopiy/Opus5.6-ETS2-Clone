"""Vector lettering for the shopfronts. The Garamond files remain build assets."""
from pathlib import Path
import math
from PIL import Image,ImageFont,ImageDraw
import requests
from prepare import mipmap
root=Path('Resources/Fonts')
url='https://raw.githubusercontent.com/google/fonts/main/ofl/ebgaramond/'
for name in ['EBGaramond[wght].ttf','EBGaramond-Italic[wght].ttf','OFL.txt']:
 dst=root/(name if name!='OFL.txt' else 'EBGaramond-OFL.txt')
 if not dst.exists():
  file=requests.get(url+name,timeout=46)
  file.raise_for_status()
  if name.endswith('.ttf'):assert file.content[:4] in (b'\0\1\0\0',b'OTTO')
  else:assert 'SIL OPEN FONT LICENSE' in file.text
  dst.write_bytes(file.content)
  print(name,dst.stat().st_size)
def book(h,i=False,b=620):
 f=ImageFont.truetype(str(root/('EBGaramond'+('-Italic' if i else '')+'[wght].ttf')),h)
 f.set_variation_by_axes([b])
 return f
def neat(h):
 return ImageFont.truetype('Source/Fonts/BarlowCondensed-SemiBold.ttf',h)
im=Image.new("RGBA",(2048,2048),(0,0,0,0))
d=ImageDraw.Draw(im)
wine='#5b2a1c';gold='#dea965';copper='#99673b';chalk='#f2e7ca'
def text(line,x,y,f,c):d.text((x,y),line,fill=c,font=f,anchor="mm")
def wheat(x,y,k=1,s=1,col=copper):
 def p(a,h):return x+k*s*(a+h*h*.0009),y-h*k
 d.line([p(0,h) for h in range(0,148,5)],col,max(1,int(3*k)))
 for j in range(7):
  for side in (-1,1):
   h=j*12+49
   d.polygon([p(0,h),p(13*side,h+6),p(22*side,h+24),p(6*side,h+15)],col)
   d.line([p(14*side,h+11),p(33*side,h+36)],col,max(1,int(1.7*k)))
 d.polygon([p(0,131),p(7,150),p(0,176),p(-6,150)],col)
text('Bäckerei',1024,141,book(289,True,630),wine)
for s in (-1,1):
 d.line([1024+s*632,146,1024+s*764,146],copper,4)
 d.line([1024+s*622,153,1024+s*738,153],gold,2)
 wheat(1024+s*841,225,.93,s)
 wheat(1024+s*890,225,.74,s)
text('G A S T H O F',1024,477,book(233),wine)
for x in [163,1884]:wheat(x,545,1.14,1 if x>1000 else -1)
for j,(line,tag) in enumerate([('Gasthof','Zur Linde'),('Ofenbrot','seit 1892'),('Lindenau','Apfelhof'),('Oberwald','Gasthaus')]):
 x=j%2*1024;y=608+j//2*512
 d.rounded_rectangle((x+4,y+4,x+1020,y+508),radius=55,fill='#222725',outline=gold,width=19)
 d.rounded_rectangle((x+34,y+33,x+989,y+474),radius=36,outline=copper,width=6)
 text(line,x+512,y+199,book(160,j==1,640),gold)
 d.line((x+208,y+287,x+816,y+287),copper,5)
 text(tag,x+512,y+363,book(97,True),chalk)
 for i in [-1,1]:
  wheat(x+512+399*i,y+266,.621,i)
for j,title in enumerate(['Kaffee','Tagesmenü','Landbrot','Apfelsaft']):
 x=512*j;y=1632
 d.rectangle((x+7,y+6,x+504,y+409),fill='#282d28',outline='#c59f61',width=6)
 text(title,x+256,y+90,book(87,True,560),chalk)
 d.line((x+104,y+169,x+411,y+169),gold,3)
 for i,row in enumerate([['Gebäck','Kuchen'],['Braten','Spätzle'],['aus dem','Steinofen'],['Naturtrüb','aus dem Tal']][j]):
  text(row,x+256,y+231+74*i,neat(56),chalk)
out=Path('Source/Textures/schrift.png')
im.save(out);mipmap(out,True)
print(out)
