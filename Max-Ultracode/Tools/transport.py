"""Original prints and manufactured patterns, sampled on the moving vehicle geometry."""
from pathlib import Path
import math
from PIL import Image,ImageDraw,ImageFont
import numpy as np
from prepare import mipmap
root=Path("Source/Textures")
def font(h,bold=False): return ImageFont.truetype(str(Path('Source/Fonts')/('BarlowCondensed-Bold.ttf' if bold else 'BarlowCondensed-SemiBold.ttf')),h)
def save(im,name):
 p=root/(name+'.png')
 im.save(p);mipmap(p,True)
def carcass():
 size=1536; c=size//2
 im=Image.new("L",(size,size),52)
 d=ImageDraw.Draw(im)
 def arc(s,deg,h,r,ink=198,cond=.95):
  f=font(h,True)
  begin=math.radians(deg)-f.getlength(s)*cond*.5/r
  for l in s:
   width=f.getlength(l)*cond
   a=begin+.5*width/r
   letter=Image.new("L",(160,160))
   ImageDraw.Draw(letter).text((80,80),l,fill=ink,font=f,anchor="mm")
   part=letter.rotate(-math.degrees(a),Image.Resampling.BICUBIC)
   im.paste(ink,(int(c+r*math.sin(a)-80),int(c-r*math.cos(a)-80)),part)
   begin+=width/r
 for rad in (422,435,453,486,490,517,525,650,663,668,685,694,697,708,713):
  d.ellipse((c-rad,c-rad,c+rad,c+rad),outline=128 if rad%2 else 92,width=3)
 for r0,r1,freq in ((454,485,250),(492,512,500),(668,681,435),(703,733,188)):
  for k in range(freq):
   a=math.tau*k/freq
   d.line([(c+r0*math.cos(a),c+r0*math.sin(a)),(c+r1*math.cos(a+.01),c+r1*math.sin(a+.01))],110,2)
 arc('315/70 R22.5',0,94,596,248)
 arc('156/150L    M+S    RADIAL',52,36,593)
 arc('H N  6 6 2   •   2 0 2 6',92,38,558)
 arc('TUBELESS    18PR',100,41,607)
 arc('N O R D F E L L',180,107,591,245)
 arc('LONG DISTANCE     STEEL',235,42,607)
 arc('REGROOVABLE     E4',278,41,578)
 arc('3 1 5   •   E C O',315,47,594)
 for j in (0,90,180,270):arc('ALL STEEL RADIAL   •   USE ONLY APPROVED 9.00 RIMS',j,20,508)
 save(im,'carcass')
def printed():
 # Regions are stored in the same grid at all mip levels.
 atlas=Image.new("RGBA",(2048,2048),(0,0,0,0))
 white='#efefe5';dark='#111416';silver='#aeb5b6'
 for j in range(32):
  label=Image.new('RGBA',(512,256));d=ImageDraw.Draw(label)
  def text(x,y,s,h,col=white,b=False,w=492):
   f=font(h,b)
   if f.getlength(s)>w:f=font(int(h*w/f.getlength(s)),b)
   d.text((x,y),s,font=f,fill=col,anchor='mm')
  if j<8:
   d.rounded_rectangle((2,61,509,194),11,'#e4e6de',dark,width=6)
   d.rectangle((10,68,64,187),'#143b79')
   text(38,151,'K',39)
   for i in range(12):
    a=math.tau*i/12
    x=39+15*math.cos(a);y=98+17*math.sin(a)
    d.ellipse((x-2,y-2,x+2,y+2),'#f4d447')
   text(281,121,['KW   7041','NN   6825','RS   90 43','KW   7068','FS   1902','VA   5627','SO   214 D','NR   0583'][j],126,dark,True,411)
   for x in (186,194):
    d.ellipse((x-8,161,x+8,177),'#958b72','#5a5d52',2)
  elif j<11:
   names=('V E L D R A','R O V A N T','B R A N N A R')
   s=names[j-8]
   for y,col in ((128,'#121518'),(123,'#8e9295'),(120,'#e6e9e9')):
    text(255,y,s,129,col,True,494)
  elif j<14:
   text(255,123,['S    5 4 0','I   4 6 0','T   6 0 0'][j-11],136,'#c9cbcd',True,416)
   d.rectangle((49,190,144,200),'#da5937')
   d.rectangle((149,190,460,200),'#d0d2cf')
  elif j==14:
   text(256,108,'KWTU  435921  7',67,white,True)
   text(256,183,'4 5 G 1',54)
  elif j==15:
   for i,s in enumerate(['MAX GROSS       30 480 KG','TARE                     3 910 KG','NET                     26 570 KG','CU. CAP.               76.4 M³']):text(255,37+i*59,s,45)
  elif j==16:
   text(250,72,'D E L T A   //   4 0',72,white,True)
   for y in range(3):text(255,136+y*41,'ISO  6346   ·   TIR     INTL. CARGO   /   22,500 kg',28)
  elif j==17:
   d.rectangle((40,8,470,246),'#fe8c18',dark,12)
   text(255,62,'3 0',102,dark,True)
   text(255,174,'1 2 0 2',97,dark,True)
   d.rectangle((45,116,466,123),dark)
  elif j==18:
   d.polygon([(255,6),(376,128),(255,249),(134,128)],'#c1161b','#161618',5)
   d.polygon([(255,17),(364,128),(255,237),(146,128)],'#c1161b',white,3)
   d.polygon([(246,37),(262,93),(281,68),(303,117),(288,150),(221,150),(200,114),(216,78),(228,95)],white)
   text(256,185,'3',46,white,True)
  elif j==19:
   for i,k in enumerate(('60','80')):
    x=131+i*247
    d.ellipse((x-113,13,x+113,239),white,'#c81624',21)
    text(x,116,k,123,dark,True)
  elif j==20:
   d.rectangle((5,5,507,251),'#194686')
   text(256,118,'POLIZEI',156,white,True)
  elif j==21:
   for i in range(12):
    x=i*42
    d.rectangle((x,0,x+41,255),'#094180' if i%2 else '#e4ed27')
  elif j==22:
   for i in range(-2,6):
    x=i*116
    d.polygon([(x,0),(x+58,0),(x-93,255),(x-151,255)],'#ba2721')
    d.polygon([(x+58,0),(x+116,0),(x-35,255),(x-93,255)],white)
  elif j==23:
   text(254,93,'FRAGILE',121,'#2d251e',True)
   text(255,180,'KEEP DRY    /    KW-05464',41,'#28201d',True)
  elif j==24:
   d.rounded_rectangle((7,13,504,242),15,'#15222d','#656f78',6)
   text(260,61,'TRAILER   /   K W - 1 3 6',43)
   for i in range(4):text(250,108+i*31,'S.N.   E-133456   /   9000   MAX.  LOAD   30000',25)
  elif j==25:
   text(255,116,'H  A  V  •  N  O  R  D',86,white,True)
   text(255,190,'F R E I G H T    L I N E S',32)
  elif j==26:
   d.rectangle((18,20,491,233),white);d.rectangle((22,20,490,70),'#dfbf3a')
   text(255,47,'ATTENTION    /    WARNING',39,dark,True)
   for i in range(4):text(255,96+37*i,'DISCONNECT BEFORE SERVICE  /  AIR PRESSURE   8 BAR',24,dark)
  elif j==27:
   text(255,120,'ABS   |   EBS',138,white,True)
  elif j==28:
   text(255,83,'M A X .   4 , 0   m',60,white,True)
   text(255,164,'HIGH   CUBE',74,'#ffb734',True)
  elif j==29:
   text(255,118,'NORDKAI',126,white,True)
  elif j==30:
   for y in (0,1):
    for x in range(4):
     if (x+y)%2:d.rectangle((128*x,y*128,x*128+128,(y+1)*128),'#18396e')
     else:d.rectangle((128*x,y*128,x*128+128,(y+1)*128),'#dee94a')
  elif j==31:
   d.rectangle((0,0,511,255),white);text(255,73,'F R A C H T B R I E F',41,dark,True)
   for i in range(4):text(255,116+i*31,'CARGO No.  3875-R     /  KW   1 2 0 0     NAMUR    DE  /  NO',21,dark)
  atlas.paste(label,(j%4*512,j//4*256))
 save(atlas,'lettering')
if __name__=='__main__':carcass();printed()
