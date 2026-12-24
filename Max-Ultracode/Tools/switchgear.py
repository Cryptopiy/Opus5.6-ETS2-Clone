"""Print plates for our three dashboards. Draw vector masks at 256 px per symbol."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import math
from prepare import mipmap
root=Path('Source/Textures')
def save(im,n):
 path=root/(n+'.png')
 im.save(path)
 mipmap(path,True)
def typeface(px,ital=False):
 return ImageFont.truetype('Source/Fonts/'+('BarlowCondensed-Bold.ttf' if ital else 'GolosText.ttf'),px)
sheet=Image.new('RGBA',(2048,2048),(220,229,229,0))
for i in range(64):
 box=Image.new('RGBA',(256,256),(222,230,230,0))
 d=ImageDraw.Draw(box)
 white=(237,241,239,255)
 def stripe(pts,w=14,c=white): d.line(pts,fill=c,width=w,joint='curve')
 def arc(r,start=0,end=360,x=128,y=128,w=11,c=white):d.arc((x-r,y-r,x+r,y+r),start,end,c,w)
 def caption(s,sz=91,b=True):
  d.text((128,121),s,white,font=typeface(sz,b),anchor='mm')
 if i in (0,1,2,3):
  stripe([(41,128),(211,128)])
  stripe([(110,57),(41,128),(110,199)])
  box=box.rotate(90*i)
 elif i in (4,5): 
  stripe([(48,128),(208,128)],16)
  if i==4:stripe([(128,48),(128,208)],16)
 elif i in (6,7,8):
  arc(85,145,395,w=12)
  for n in range(9): 
   a=math.radians(155+n*28)
   stripe([(128+k*math.cos(a),128+k*math.sin(a)) for k in (64,82)],8)
  stripe([(106,156),(169,81)],13)
  arc(17,x=128,y=132,w=20)
  if i==7:stripe([(31,35),(221,213)])
  if i==8:stripe([(65,192),(182,192)],12)
 elif i==9:
  stripe([(128,29),(225,196),(31,196),(128,29)],18)
  stripe([(128,82),(179,171),(77,171),(128,82)],8)
 elif i==10:
  stripe([(47,124),(103,174),(206,71)],19)
 elif i==11:
  stripe([(99,101),(125,101),(182,46),(182,210),(125,155),(99,155),(99,101)])
  stripe([(71,84),(207,194)],16)
 elif i in (12,13):
  arc(147,41,134,126,-2,31)
  stripe([(34,92),(57,92),(57,137),(28,137),(28,92)])
  stripe([(196,92),(226,92),(226,137),(196,137),(196,92)])
  box=box.rotate(182 if i==13 else -134)
 elif i==14:
  stripe([(70,181),(29,85),(118,60),(227,85),(180,181),(132,167),(70,181)])
  stripe([(52,150),(161,108)],11)
  stripe([(130,165),(114,128)],9)
 elif i==15:
  d.rounded_rectangle((36,65,219,191),radius=11,outline=white,width=8)
  for x in (86,128,170):
   stripe([(x-7,163),(x+6,137),(x-7,115),(x+7,83)],8)
   stripe([(x-6,99),(x+7,83),(x+13,103)],7)
 elif i in (16,17):
  stripe([(27,68),(113,68),(113,170),(27,170),(27,68)],11)
  stripe([(124,90),(184,90),(223,135),(223,170),(124,170),(124,90)],12)
  for x in (56,98,173):
   arc(19,x=x,y=180,w=17)
  if i==17:stripe([(25,212),(224,44)])
 elif i==18:
  arc(56,240,480,138,128,10)
  stripe([(112,80),(112,175)],10)
  for y in (95,117,139,161):stripe([(29,y+14),(99,y)],10)
 elif i==19:
  for a in range(0,360,60):
   q=math.radians(a)
   stripe([(128,128),(128+93*math.cos(q),128+93*math.sin(q))],12)
   for e in (-.6,.6):stripe([(128+60*math.cos(q),128+60*math.sin(q)),(128+85*math.cos(q+e/2),128+85*math.sin(q+e/2))],9)
 elif i==20:
  arc(81,310,590,w=12)
  stripe([(128,34),(128,130)],16)
 elif i==21:
  for y in (76,128,180):stripe([(40,y),(216,y)],14)
 elif i==22:
  arc(62);arc(94,117,242);arc(94,297,422)
  caption('P',96)
 elif i==23:
  arc(79,180,359);stripe([(49,128),(49,187),(207,187),(207,128)],11)
  for k in range(5): stripe([(87+18*k,113),(87+18*k,158)],7)
 else:
  items=['SET','RES','LIM','OK','SRC','ESC','AUTO','A/C','MODE','MAP','NAV','FM','TEL','MEDIA','INFO','ECO',
         '24 V','12 V','USB','MENU','RST','OFF','ON','LOCK','VOL','RET','CH','SCAN','CH 19','PWR','ON AIR','AIR BAG',
         'VELDRA','ROVANT','BRANNAR','S 540','I 460','T 600','ADAPT','CRUISE']
  s=items[i-24]; caption(s,min(115,round(495/len(s))))
 sheet.paste(box,(i%8*256,i//8*256))
save(sheet,'switches')
# Original consignment note
im=Image.new('RGB',(760,1024),(235,233,223))
d=ImageDraw.Draw(im)
black=(39,51,70);red=(158,46,34);dark=(62,69,87)
d.text((42,27),'NORDHAFEN    //    TRANSIT',red,typeface(38,True))
d.text((43,76),'INTERNATIONALER FRACHTBRIEF',black,typeface(17))
d.text((555,27),'614 908',black,typeface(41,True))
d.text((557,75),'Kopie  /  L-26',black,typeface(16))
for n,fields in enumerate([
 ['Versender','Nordhafen Umschlag KG','Pier 4, Nordkai 32'],['Empfänger','Westkreuz Handel','Am Ring 16 – Lager A'],
 ['Auftragnehmer','Kammweg Fernverkehr','Disposition / K78'],['Ladegut','Schwerlast • Auftrag 908','14 Stellplätze'],
 ['Beladung','Tor 06','Einfahrt Süd'],['Ladungssicherung','Zurrmittel DIN','Ladung geprüft']]):
 x=35+(n%2)*345;y=132+124*(n//2)
 d.rectangle((x,y,x+345,y+124),outline=red,width=2)
 d.text((x+12,y+5),str(n+1)+'   '+fields[0],red,typeface(17))
 for j,t in enumerate(fields[1:]):d.text((x+21,y+39+j*28),t,black,typeface(22))
for y in range(528,789,32):d.line([(35,y),(725,y)],black,1)
for x in [35,87,195,509,620,725]:d.line([(x,528),(x,784)],black,1)
d.text((48,531),'Nr.         Anzahl                   Art des Ladegutes                           Masse            Pos.',dark,typeface(17))
for j in range(4):d.text((48,569+j*32),f'{j+1}            01             KW • NORD   /  08{j+3}A                   4580 kg      {2110+8*j}',black,typeface(18))
d.text((48,811),'Frachtdokumente   /   K W - 4 1 4    •    2 0 2 6',dark,typeface(19))
for i in range(2):
 x=37+345*i;d.rectangle((x,856,x+343,978),outline=red,width=2)
 d.text((x+8,863),['Stempel','Unterschrift'][i],red,typeface(16))
for r in (51,63):d.ellipse((211-r,914-r,211+r,914+r),outline=(52,86,159),width=4)
d.text((174,889),'NH / 6',(52,86,159),typeface(34,True))
d.line([(480+2*j,930-30*math.sin(j*.33)*math.sin(j*.132)-j*.13) for j in range(98)],(28,57,116),width=3)
save(im,'manifest')
