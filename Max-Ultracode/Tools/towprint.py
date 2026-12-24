"""256:128 placards and cut letters for the shore service tender, specialist
loader and cable yard. The typefaces are redistributed with their OFL."""
from prepare import dest,mipmap
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
stone='#fff8e4';ink='#221d19';deep='#142b33';caution='#ebb128';red='#b92919'
atlas=Image.new("RGBA",(2048,2048))
for i in range(32):
 s=Image.new("RGBA",(512,256));d=ImageDraw.Draw(s)
 def legend(msg,x,y,width,h,color=stone,narrow=False):
  face=str(Path('Source/Fonts')/('BarlowCondensed-SemiBold.ttf' if narrow else 'BarlowCondensed-Bold.ttf'))
  f=ImageFont.truetype(face,h)
  if f.getlength(msg)>width:f=ImageFont.truetype(face,int(h*width/f.getlength(msg)))
  d.text((x,y),msg,font=f,anchor="mm",fill=color)
 def sign(bg=stone,fg=ink):
  d.rounded_rectangle((4,4,508,252),radius=8,fill=bg,outline=fg,width=6)
  for x in (24,488):
   for y in (22,234):d.ellipse((x-5,y-5,x+5,y+5),fg)
 if i==0:legend('BRIS',256,116,481,246)
 elif i==1:
  legend('B R I S',256,76,424,151)
  legend('N O R D H A F E N',256,188,464,63,stone,True)
 elif i==2:
  for j in range(4):
   k=2*j;legend(str(8-k),91,205-58*j,106,58)
   d.rectangle((158,208-58*j,319,213-58*j),stone)
   if j>0:d.rectangle((158,234-58*j,224,237-58*j),stone)
 elif i==3:
  d.ellipse((178,51,329,202),outline=stone,width=9);d.rectangle((97,121,417,131),stone)
  legend('K',109,54,67,84);legend('W',401,54,67,84)
 elif 4<=i<8:
  legend('80 m   6 x 32',256,62,384,71,ink)
  legend('STL '+str(407+i),256,159,425,114,ink)
 elif 8<=i<12:
  legend(('14','15','16','17')[i-8],256,112,411,264)
  d.rectangle((56,28,66,213),stone)
  d.rectangle((443,28,453,213),stone)
 elif i==12:
  sign(deep,stone);legend('KAI   14',256,69,391,123);legend('KABELWERK',256,183,406,76,caution,True)
 elif i==13:
  sign();legend('Tor  B  ·  15',256,71,428,119,ink);legend('ANMELDUNG',256,183,392,82,red,True)
 elif i==14:
  sign(caution,ink);legend('8 0 0   m m',256,68,448,91,ink);legend('R I E G E L',256,167,383,98,ink,True)
 elif i==15:
  sign(red,stone);legend('SCHLEPPDIENST',256,74,431,99);legend('ZUTRITT VERBOTEN',256,177,414,71,stone,True)
 elif 16<=i<20:
  sign(ink,stone);legend('K - '+str(112+i),256,114,416,178,stone)
 elif i==20:
  sign();legend('SWL   45 t',256,116,396,144,ink)
 elif i==21:legend('R S   4 5   •   8',256,122,463,131,stone)
 elif i==22:
  sign(deep,stone);legend('NORDHAFEN',256,86,418,107);legend('T E R M I N A L',256,181,344,61,caution,True)
 elif i==23:
  d.rectangle((4,4,508,252),ink)
  for j in range(-2,6):d.polygon([(j*109,4),(j*109+52,4),(j*109+151,252),(j*109+99,252)],caution)
 elif i<28:
  sign(stone,ink)
  for j,t in enumerate(('BRIS   /   SERVICE','KABEL   63 mm','N · '+str(17173+i),'T  +49  40  09  01')):
   legend(t,256,33+57*j,444,49,ink,True)
 elif i==28:
  sign(stone,red);legend('KEIN FEUER',256,118,418,113,red)
 elif i==29:
  legend('B R – 21',256,116,439,171,ink)
 elif i==30:
  sign(ink,caution);legend('M A X',256,57,412,97,caution);legend('32  T',256,159,421,111,caution)
 elif i==31:
  sign(deep,stone);legend('BREMSE',256,116,394,127,stone)
 atlas.alpha_composite(s,((i%4)*512,i//4*256))
t=dest/'towprint.png'
atlas.save(t)
mipmap(t,True)
print(t)
