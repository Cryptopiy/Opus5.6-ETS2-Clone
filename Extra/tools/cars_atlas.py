"""Атлас номеров, надписей на тентах и табличек для потока: python work/cars_atlas.py -> game/data/car_atlas.png"""
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[1]
fonts=root.parent/'Astra originals/Persistent/Source/Fonts'
bold=str(fonts/'BarlowCondensed-Bold.ttf');semi=str(fonts/'BarlowCondensed-SemiBold.ttf')
S=2
im=Image.new('RGB',(2048*S,1024*S),(0,0,0));d=ImageDraw.Draw(im)
def text(x,y,s,h,col,font=bold,sx=1.,space=0,anchor='c',fit=0):
    f=ImageFont.truetype(font,int(h*S*1.42))
    w=sum(f.getlength(c)+space*S for c in s)-space*S
    t=Image.new('L',(int(w)+20*S,int(h*S*2)),0);q=ImageDraw.Draw(t);px=10*S
    for c in s:q.text((px,h*S*.2),c,fill=255,font=f);px+=f.getlength(c)+space*S
    b=t.getbbox();t=t.crop((0,b[1],t.width,b[3]));sx=min(sx,fit*S/t.width) if fit else sx;t=t.resize((max(1,int(t.width*sx)),t.height),Image.LANCZOS)
    ox=int(x*S-(t.width/2 if anchor=='c' else 0));oy=int(y*S-t.height/2)
    im.paste(Image.new('RGB',t.size,col),(ox,oy),t)
P=[('D','NX·QZ 0417'),('D','KÜ·ÖX 0092'),('A','W 04 KQX'),('D','ZL·QA 0638'),('N','QV 07214'),('I','QX 048 ZQ'),('NL','00-XQ-7'),('D','WQ·YX 0805'),
   ('PL','QX 0H29'),('CZ','0Q7 0043'),('A','S 09 QXW'),('D','HQ·XY 0711'),('S','QOX 04Q'),('CH','ZX 004 817'),('DK','QX 07 314'),('D','LQ·ZZ 0350')]
for i,(land,num) in enumerate(P):
    x,y=(i%4)*512,(i//4)*110
    d.rectangle([x*S,y*S,(x+512)*S-1,(y+110)*S-1],fill=(18,18,19))
    face=(222,223,216) if land!='NL' else (214,170,32)
    d.rounded_rectangle([(x+5)*S,(y+5)*S,(x+507)*S,(y+105)*S],10*S,fill=face)
    d.rounded_rectangle([(x+10)*S,(y+10)*S,(x+502)*S,(y+100)*S],7*S,outline=(24,24,26),width=int(3.2*S))
    d.rectangle([(x+12)*S,(y+12)*S,(x+54)*S,(y+98)*S],fill=(22,52,132))
    for k in range(12):
        a=k*np.pi/6;cx,cy=x+33+13*np.cos(a),y+36+13*np.sin(a)
        d.ellipse([(cx-2)*S,(cy-2)*S,(cx+2)*S,(cy+2)*S],fill=(226,186,40))
    text(x+33,y+76,land,17,(235,235,235))
    text(x+(282 if '·' not in num else 131),y+55,num if '·' not in num else num.split('·')[0],58,(20,20,22),bold,1.1,5,'c',420 if '·' not in num else 104)
    if '·' in num:
        d.ellipse([(x+193)*S,(y+22)*S,(x+215)*S,(y+44)*S],fill=(58,84,120));d.ellipse([(x+193)*S,(y+64)*S,(x+215)*S,(y+86)*S],fill=(150,120,58))
        text(x+359,y+55,num.split('·')[1],58,(20,20,22),bold,1.1,5,'c',262)
L=[('NORDVIK','LOGISTIK'),('TRANSVELA','CARGO'),('KORNAU','SPEDITION'),('ALPENZUG','FRISCHE'),('VESTERLINE','FREIGHT'),('MARAMAR','CONTAINER')]
W=(255,255,255)
for i,(a,b) in enumerate(L):
    x,y=(i%2)*1024,448+(i//2)*128;cx,cy=x+66,y+64
    if i==0:
        for k in range(3):d.polygon([((cx-44+k*26)*S,(cy+38)*S),((cx-18+k*26)*S,(cy-38)*S),((cx-2+k*26)*S,(cy-38)*S),((cx-28+k*26)*S,(cy+38)*S)],fill=W)
    elif i==1:
        d.ellipse([(cx-42)*S,(cy-42)*S,(cx+42)*S,(cy+42)*S],fill=W);d.polygon([((cx-44)*S,(cy+18)*S),((cx+44)*S,(cy-26)*S),((cx+44)*S,(cy-6)*S),((cx-44)*S,(cy+38)*S)],fill=0)
    elif i==2:
        d.rectangle([(cx-40)*S,(cy-40)*S,(cx+40)*S,(cy+40)*S],fill=W);d.polygon([((cx-22)*S,(cy-28)*S),((cx-4)*S,(cy-28)*S),((cx-4)*S,(cy-6)*S),((cx+16)*S,(cy-28)*S),((cx+34)*S,(cy-28)*S),((cx+6)*S,cy*S),((cx+34)*S,(cy+28)*S),((cx+14)*S,(cy+28)*S),((cx-4)*S,(cy+8)*S),((cx-4)*S,(cy+28)*S),((cx-22)*S,(cy+28)*S)],fill=0)
    elif i==3:
        d.polygon([((cx-48)*S,(cy+34)*S),((cx-12)*S,(cy-34)*S),((cx+6)*S,(cy)*S),((cx+16)*S,(cy-16)*S),((cx+46)*S,(cy+34)*S)],fill=W)
    elif i==4:
        for k in range(3):d.arc([(cx-44+k*6)*S,(cy-44+k*14)*S,(cx+44-k*6)*S,(cy+44+k*4)*S],190,350,fill=W,width=9*S)
    else:
        for k in range(3):d.rounded_rectangle([(cx-44)*S,(cy-38+k*28)*S,(cx+44)*S,(cy-18+k*28)*S],3*S,fill=W)
    f=ImageFont.truetype(bold,int(118*S));q=f.getlength(a)/S
    text(x+130,y+64,a,82,W,bold,1.08,2,'l')
    text(x+150+q*1.08+len(a)*3,y+82,b,38,(190,190,190),semi,1.05,4,'l')
y=840
d.rectangle([0,y*S,250*S,1022*S],fill=(16,16,16));d.rounded_rectangle([5*S,(y+5)*S,245*S,1017*S],8*S,fill=(214,92,16));d.rectangle([5*S,(y+88)*S,245*S,(y+95)*S],fill=(16,16,16))
text(125,y+48,'30',58,(16,16,16));text(125,y+138,'1202',58,(16,16,16))
d.ellipse([262*S,(y+2)*S,440*S,1020*S],fill=(226,226,220));d.ellipse([266*S,(y+6)*S,436*S,1016*S],outline=(20,20,20),width=5*S);text(351,y+91,'80',88,(20,20,20))
cx,cy=544,y+91
d.polygon([((cx)*S,(cy-90)*S),((cx+90)*S,cy*S),(cx*S,(cy+90)*S),((cx-90)*S,cy*S)],fill=(190,26,20))
d.line([(cx*S,(cy-82)*S),((cx+82)*S,cy*S),(cx*S,(cy+82)*S),((cx-82)*S,cy*S),(cx*S,(cy-82)*S)],fill=(230,230,230),width=3*S)
d.polygon([((cx-24)*S,(cy+22)*S),((cx-30)*S,(cy-8)*S),((cx-10)*S,(cy-20)*S),((cx-2)*S,(cy-52)*S),((cx+16)*S,(cy-22)*S),((cx+28)*S,(cy-6)*S),((cx+22)*S,(cy+22)*S)],fill=(230,230,230));d.rectangle([(cx-32)*S,(cy+28)*S,(cx+32)*S,(cy+34)*S],fill=(230,230,230))
# предупреждения на дверях
x=650;d.rectangle([x*S,y*S,(x+180)*S,1022*S],fill=(224,224,216))
text(x+90,y+30,'ÜBERHOLEN LINKS',20,(170,24,20),bold,.9,0,'c',164);text(x+90,y+62,'KEEP CLEAR',22,(24,24,24),bold,.9,0,'c',150);d.polygon([((x+90)*S,(y+84)*S),((x+138)*S,(y+168)*S),((x+42)*S,(y+168)*S)],fill=(222,170,20));d.rectangle([(x+86)*S,(y+110)*S,(x+94)*S,(y+142)*S],fill=(20,20,20));d.rectangle([(x+86)*S,(y+149)*S,(x+94)*S,(y+157)*S],fill=(20,20,20))
# боковина шины
d.rectangle([850*S,y*S,2047*S,(y+60)*S],fill=(30,30,30));text(1448,y+30,'WINTRAX  TREKKER M+S    315/70 R22.5    RADIAL TUBELESS   ',34,(118,118,118),bold,1.1,6,'c',1180)
# брызговик
d.rectangle([850*S,(y+66)*S,1330*S,1022*S],fill=(20,20,20));text(1090,y+124,'KORNAU',58,(206,206,200),bold,1.1,6)
d.rectangle([1340*S,(y+66)*S,2047*S,1022*S],fill=(232,232,226));text(1693,y+124,'TIEFKÜHL  −20 °C',62,(24,62,110),bold,1.1,4)
im=im.resize((2048,1024),Image.LANCZOS);im.save(root/'game/data/car_atlas.png',optimize=True)
im.resize((1024,512)).save('./cars_atlas.png')
