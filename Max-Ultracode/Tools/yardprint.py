"""An original set of plates, skid marks for numbers and dock stencils. Two-to-one bays."""
from PIL import Image,ImageFont,ImageDraw
from prepare import dest,mipmap
from pathlib import Path
import math
face=Image.new("RGBA",(2048,2048))
dark='#191e22'; pale='#e6e1d6'; red='#b82319'; gold='#f5b925'; jade='#315956'
for i in range(32):
 s=Image.new('RGBA',(512,256));d=ImageDraw.Draw(s)
 def title(x,y,t,h,c=dark,narrow=False,w=496):
  f=Path('Source/Fonts')/('BarlowCondensed-SemiBold.ttf' if narrow else 'BarlowCondensed-Bold.ttf')
  fmt=ImageFont.truetype(str(f),h)
  if fmt.getlength(t)>w:fmt=ImageFont.truetype(str(f),int(h*w/fmt.getlength(t)))
  d.text((x,y),t,c,font=fmt,anchor="mm")
 def board(bg=pale,fg=dark):
  d.rounded_rectangle((7,7,505,249),radius=15,fill=bg,outline=fg,width=7)
  for x in (24,488):
   for y in (24,232):d.ellipse((x-5,y-5,x+5,y+5),fg)
 def arrow(x,y,direction):
  d.polygon([(x+direction*u,y+v) for u,v in [(-35,-8),(4,-8),(4,-28),(38,0),(4,28),(4,8),(-35,8)]],dark)
 if i==0:
  d.polygon([(256,4),(382,241),(130,241)],dark)
  d.polygon([(256,28),(362,228),(150,228)],gold)
  d.polygon([(260,65),(211,154),(255,141),(235,207),(217,189),(232,223),(268,206),(244,208),(294,111),(247,128),(284,65)],dark)
 elif i in (1,2,3):
  board()
  if i==1:title(256,111,'A-17',216)
  else:
   arrow(86,66,-1);arrow(86,182,-1 if i==2 else 1)
   title(290,59,'Ladezone' if i==2 else 'Betriebshof',96,w=316)
   title(290,174,'Dock 01–06' if i==2 else 'Kai 07',93,w=316)
 elif 4<=i<8:
  title(256,121,('0187','0214','0359','0482')[i-4],194,pale,True)
 elif 8<=i<12:
  board();title(256,114,'W-0'+str(39+i),177,dark,True,421)
 elif i==12:
  board(red,pale);title(256,120,'F E U E R',119,pale)
 elif i==13:
  board(jade,pale);title(256,68,'OSTKAI',113,pale)
  title(256,179,'W E R K S T A T T',63,pale)
 elif i==14:
  board();title(256,51,'N-1600 / 4',81)
  for j,t in enumerate(('NETZSTATION  NORD','SN   K72946','BAUJAHR  2011')):
   title(256,111+47*j,t,42,dark,True)
 elif i==15:
  board();d.ellipse((54,35,222,204),'#14487a');d.ellipse((78,65,194,182),pale)
  d.line((72,144,201,144),pale,15);d.rectangle((78,150,194,178),'#14487a')
  title(345,71,'HELM',69,w=200);title(345,162,'TRAGEN',67,w=210)
 elif 16<=i<24:
  title(256,111,str(i-15).zfill(2),231,pale)
  d.rectangle((79,70,91,188),gold);d.rectangle((421,70,433,188),gold)
 elif 24<=i<28:
  d.rectangle((15,18,492,226),pale)
  d.rectangle((19,22,63,222),'#1c355a')
  title(263,105,'NS  '+str(i*991%10000).zfill(4),152,dark,True,399)
 elif i==28:
  title(256,77,'NORDHAFEN',112,pale);title(256,186,'T E R M I N A L      1',54,gold)
 elif i==29:
  d.rectangle((131,2,381,254),pale)
  for j in range(13):
   h=j*.24166
   a=math.cos(h);b=math.sin(h)
   d.line([(256+a*113,135+b*113),(256+a*93,135+b*93)],dark,5)
  d.polygon([(208,194),(258,130),(238,198)],red)
  d.ellipse((248,127,263,142),dark)
 elif i==30:
  board(dark,pale)
  for j,t in enumerate(('STROM','FELD   04','139711-A')):title(256,38+78*j,t,71,pale,True)
 else:
  board();title(256,103,'R - 32',167,dark,True)
 face.paste(s,(i%4*512,i//4*256))
path=dest/'yardprint.png';face.save(path);mipmap(path,True)
