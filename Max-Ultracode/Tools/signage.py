"""Original road sign artwork for the fictional route. Atlas 4x5 panels and 8x3 plates."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import math
from prepare import mipmap
root=Path('Source/Fonts')
out=Path('Source/Textures/signs.png')
atlas=Image.new("RGBA",(4096,4096))
blue='#0750a2';green='#106357';yellow='#ffd24e';white='#f6f5e8';red='#bd1820';ink='#111922';silver='#939ca6'
def label(center,s,h,max_width=965,color=white,cond=False):
 font=ImageFont.truetype(str(root/('BarlowCondensed-SemiBold.ttf' if cond else 'GolosText.ttf')),int(h))
 if not cond: font.set_variation_by_axes([590])
 if font.getlength(s)>max_width:
  h*=max_width/font.getlength(s)
  font=font.font_variant(size=max(3,int(h)))
  if not cond:font.set_variation_by_axes([590])
 d.text(center,s,font=font,fill=color,anchor="mm",stroke_width=int(h*.002))
def tile(i):
 global im,d,w
 w=1024 if i<20 else 512
 im=Image.new('RGBA',(w,512),(0,0,0,0))
 d=ImageDraw.Draw(im)
def finish(i):
 atlas.paste(im,((i%4)*1024,(i//4)*512) if i<20 else (((i-20)%8)*512,(5+(i-20)//8)*512))
def sign(bg=blue,fg=white,m=7,r=32):
 d.rounded_rectangle((m,m,w-m,512-m),r,fill=bg,outline=fg,width=10)
def arrow(x,y,a=0,scale=1,c=white):
 ca,sa=math.cos(a),math.sin(a)
 poly=[(-16,77),(-16,-21),(-54,15),(-75,-7),(0,-84),(75,-7),(54,15),(16,-21),(16,77)]
 d.polygon([(x+(i*ca-j*sa)*scale,y+(i*sa+j*ca)*scale) for i,j in poly],fill=c)
pairs=[('Steinjoch','Solvik',blue,'A 41'),('Nordhafen','Solvik',green,'E 36'),('Steinjoch','Westkreuz',blue,'A 41'),
       ('Steinjoch','Tunnel  450 m',blue,''),('Solvik','Fjordbru',green,'E 36'),('Havn','Nordhafen',green,'R 7'),
       ('Westkreuz','Lindenau',blue,'A 82'),('Lindenau','Steinjoch',blue,'A 82'),('Westkreuz','Hafen',blue,'A 82'),
       ('Industriepark','Nordkai',blue,'↗'),('Dienstweg','Lindenau',blue,'↗'),('Rasthof','Wiesen',blue,'↗')]
for i,(l,u,bg,shield) in enumerate(pairs):
 tile(i);sign(bg)
 side=shield=='↗'
 label((512,108),l,128,900)
 label((512,254),u,126 if i!=3 else 92,900)
 if shield and not side:
  d.rounded_rectangle((64,351,325,458),16,bg,white,width=7)
  label((195,401),shield,73,230)
  if i in (0,2,6,7,8):
   arrow(488,401,0,.72);arrow(822,401,0,.72)
  else: arrow(740,401,0,.72)
 elif side:
  label((365,404),'Ausfahrt',83,550)
  arrow(792,400,.785,.83)
 else: arrow(504,400,0,.74)
 finish(i)
for i,(s,t,bg,fg) in enumerate([('Lindenau','Gemeinde Wiesen',yellow,ink),('Oberwald','Alpenland',white,ink),
    ('NORDHAFEN','CONTAINER  TERMINAL',ink,white),('SOLVIK','HAMN',green,white),
    ('KAI 07','EXPORT  •  TOR  D',blue,white),('BAHNÜBERGANG','EISENBRÜCKE WEST',white,ink),
    ('UNFALL','RECHTS GESPERRT','#0b0b0c','#ffab21'),('SOLVIK LINJE','KAI  04  —  NORD',ink,white)],12):
 tile(i);sign(bg,fg,10,21)
 label((512,166),s,184,918,fg,i>=14)
 label((512,352),t,98,890,fg,i>=14)
 finish(i)
for i,s in enumerate(['30','50','60','70','80','100','4,5','20'],20):
 tile(i);d.ellipse((6,6,505,505),white,red,width=49)
 label((256,235),s,232,349,ink)
 if i==26:label((256,378),'m',76,112,ink)
 finish(i)
for i in range(28,44):
 tile(i)
 if i in (28,29,30,31):
  d.polygon([(256,8),(507,464),(5,464)],red)
  d.polygon([(256,95),(432,421),(80,421)],white)
  if i==28:
   for j in range(3):
    y=371-j*52
    d.rounded_rectangle((162+j*40,y-34,251+j*40,y+6),6,ink)
    d.rectangle((173+j*40,y-51,240+j*40,y-32),ink)
  elif i==29:
   d.polygon([(101,404),(216,216),(255,312),(290,279),(405,404)],ink)
  elif i==30:
   d.line([(249,371),(249,346),(312,286),(252,222),(252,190)],ink,29,joint='curve')
  else:
   label((256,289),'!',236,110,ink)
 elif i in (32,33,34):
  sign([green,blue,blue][i-32])
  label((256,231),['E 36','A 82','A 41'][i-32],229,434)
 elif i==35:
  sign(blue)
  d.polygon([(92,445),(242,72),(270,72),(422,445)],white)
  d.line([(257,80),(257,444)],blue,20)
  d.rectangle((89,213,423,243),white)
 elif i==36:
  sign(blue)
  d.polygon([(48,423),(256,60),(464,423)],white)
  for j in range(5):d.line([(109+j*56,389),(131+j*56,373)],ink,15)
  d.ellipse((222,179,265,222),ink)
  d.line([(240,225),(287,308),(234,372)],ink,22,joint='curve')
  d.line([(220,262),(205,301),(176,322)],ink,15)
  d.line([(263,265),(328,294)],ink,16)
  d.line([(266,300),(326,371)],ink,22)
 elif i==37:
  sign(blue)
  label((256,228),'P',396,440)
 elif i==38:
  sign(green)
  arrow(255,244,math.pi*.5,2)
 elif i==39:
  sign(white,ink)
  d.ellipse((105,108,236,231),ink)
  d.line([(167,172),(343,348)],ink,66)
  d.ellipse((276,286,404,411),ink)
 elif i==40:
  sign(blue)
  d.rectangle((43,43,469,469),white)
  d.rectangle((53,262,459,469),ink)
  d.ellipse((53,61,459,464),ink)
  d.rectangle((93,266,419,469),white)
  d.ellipse((93,94,419,441),white)
  d.rectangle((129,305,383,469),ink);d.ellipse((129,150,383,460),ink)
 elif i==41:
  d.polygon([(256,9),(502,253),(256,496),(9,253)],white,ink,width=8)
  d.polygon([(256,67),(439,253),(256,443),(70,253)],yellow,ink,width=6)
 elif i==42:
  d.ellipse((5,5,507,507),blue,white,width=12)
  arrow(245,248,3.92,1.95)
 elif i==43:
  sign(white,red)
  d.polygon([(55,54),(199,54),(443,253),(201,457),(55,457),(297,253)],red)
 finish(i)
atlas.save(out);mipmap(out,True)
