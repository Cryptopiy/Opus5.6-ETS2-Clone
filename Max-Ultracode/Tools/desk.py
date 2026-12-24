"""Print a field map, an internal delivery ticket, receipt paper and product legends
for the dashboard props. All place names and company marks belong to Kammweg."""
from pathlib import Path
import math
from PIL import Image,ImageDraw,ImageFont
import numpy as np
import cv2 as cv
from prepare import mipmap
root=Path(__file__).resolve().parents[1]
src=root/'Source'
tex=src/'Textures'
tmp=root/'Temp'
rng=np.random.default_rng(12873)
sheet=Image.new('RGB',(2048,2048),'#f8f2e7')
draw=ImageDraw.Draw(sheet)
def typeface(px,bold=False):return ImageFont.truetype(str(src/'Fonts'/('BarlowCondensed-Bold.ttf' if bold else 'GolosText.ttf')),px)
blue='#304258';muted='#5e676a';ink='#252729';stamp='#98321f'
def text(pos,word,px,color=ink,bold=False,anchor='lt'):
    draw.text(pos,word,color,font=typeface(px,bold),anchor=anchor)
def bar(x,y,w,h):
    left=0
    while left<w:
        adv=int(rng.choice([2,4,6,9]))
        draw.rectangle((x+left,y,x+left+adv,y+h),fill=ink)
        left+=adv+int(rng.choice([2,4,5]))
text((50,39),'KAMMWEG',84,blue,True)
text((52,130),'S P E D I T I O N      /      E U R O P A',16,blue)
text((984,44),'LIEFERSCHEIN  •  AUFTRAG',44,ink,True,'rt')
text((983,111),'KW-08   /   321 457 006',23,ink,False,'rt')
x=46
for i,(caption,rhs) in enumerate([('01    ABHOLSTELLE','02    EMPFANG'),('03    SPEDITEUR','04    ENTLADESTELLE')]):
    y=188+179*i
    for j,title in enumerate((caption,rhs)):
        a=x+j*468
        draw.rectangle((a,y,a+468,y+179),outline=blue,width=2)
        draw.rectangle((a+2,y+2,a+466,y+41),fill='#d2d6d3')
        text((a+16,y+11),title,25,blue,True)
        values=[('Terminal West','NORDHAFEN  •  T7','Werftstraße 12'),
                ('Verteilzentrum','WESTKREUZ  •  W2','Im Bruch 24'),
                ('Kammweg Spedition','Technischer Dienst','Disposition 08'),
                ('Rampenhof   /   Tor 2','Westkreuz – Gewerbepark','Anmeldung im Büro')][i*2+j]
        for k,t in enumerate(values):text((a+16,y+55+k*37),t,23 if k!=1 else 28,ink,k==1)
draw.rectangle((46,572,982,620),fill=blue)
text((60,585),'NR.         ARTIKEL                          POS.                ANZAHL             MASSE     kg',25,'#ede6d9',True)
table=[('21 030','Verpackung','33-A','20','1 140'),('21 084','Ersatzteile','36-B','17','2 710'),('24 011','Rollen','18-A','8','1 450'),('21 119','Getriebe','21-D','3','3 890'),('23 003','Beschläge','43-A','6','1 680')]
for row in range(10):
    y=621+37*row
    draw.line((46,y+37,982,y+37),fill=muted)
    if row%2==1:draw.rectangle((48,y,981,y+35),fill='#deded7')
    if row<len(table):
        for v,a in zip(table[row],[61,214,508,686,834]):
            text((a,y+8),v,21)
for a in [46,191,493,666,810,982]:
    draw.line((a,621,a,991),fill=blue,width=2)
text((50,1011),'05    ANMERKUNGEN / BEMERKUNGEN',23,blue,True)
for i in range(4):draw.line((50,1075+i*31,565,1075+i*31),fill=muted)
text((673,1011),'GESAMT      10 870  kg',32,blue,True)
draw.ellipse((706,1080,898,1272),outline=stamp,width=6)
draw.ellipse((714,1088,890,1264),outline=stamp,width=2)
text((803,1133),'ABGANG',29,stamp,True,'mm')
text((803,1176),'•   KW   •',52,stamp,True,'mm')
text((803,1215),'NORDHAFEN',25,stamp,True,'mm')
bar(48,1235,349,68)
text((50,1321),'01   321457   006   88253',18,ink)
text((510,1366),'Kammweg     /     Wareneingang     /     Exemplar  2',16,muted)
# Folded route sheet. The ink lines use the same metre grid as the playable path.
data=np.genfromtxt(tmp/'path.csv',delimiter=',',names=True)
h=np.load(tmp/'map_height.npy')
g=np.load(tmp/'map_forest.npy')
y=cv.resize(h,(747,747))
trees=cv.resize(g,(747,747))
z=np.full((747,747,3),(232.,223.,199.),'f')
def mix(a,c):
    for k,i in enumerate(c):z[:,:,k]+=a*(i-z[:,:,k])
mix(np.minimum(1,trees*1.18),(151,185,131))
mix(np.clip(y/629,0,1),(182,154,139))
mix(np.clip((y-450)/203,0,1),(245,242,225))
mix(np.clip((1.-y)*.8,0,1),(114,180,205))
for threshold in range(18,716,29):
    contours,_=cv.findContours(np.uint8(y>threshold),cv.RETR_LIST,cv.CHAIN_APPROX_NONE)
    tone=(186,148,121) if threshold%3 else (165,126,97)
    cv.drawContours(z,contours,-1,tone,1)
a=Image.new('RGB',(1008,766),'#f1e7d3')
a.paste(Image.fromarray(np.uint8(z)),(11,10))
cart=ImageDraw.Draw(a,'RGBA')
for i in range(14):
    cart.line((11+i*57,10,11+i*57,755),(50,75,97,48),1)
    cart.line((11,10+i*57,756,10+i*57),(50,75,97,48),1)
path=[(384+v['x']*747/12288,384+v['z']*747/12288) for v in data]
cart.line(path,blue,7)
cart.line(path,'#fff5ce',5)
cart.line(path,stamp,3)
for i,stop,dx,dy in [(106,'Steinjoch',-95,-36),(771,'Solvik',24,-9),(1368,'Nordhafen',23,7),(1665,'Westkreuz',5,23),(2518,'Lindenau',11,-27)]:
    xx,yy=path[i]
    cart.ellipse((xx-9,yy-9,xx+9,yy+9),fill='#ffffde',outline=stamp,width=4)
    cart.text((xx+dx,yy+dy),stop,font=typeface(25,True),fill=ink,stroke_width=2,stroke_fill='#f4edd4',anchor='lt')
cart.rectangle((9,9,759,758),outline=blue,width=2)
cart.text((781,30),'KAMMWEG',font=typeface(49,True),fill=blue)
cart.text((783,98),'REISEKARTE',font=typeface(31,True),fill=stamp)
for i,t in enumerate(['Steinjoch','Solvik','Nordhafen','Westkreuz','Lindenau']):
    cart.text((787,175+60*i),str(i+1)+'   '+t,font=typeface(20),fill=ink)
    cart.line((784,212+60*i,985,212+60*i),fill=blue)
cart.line((787,647,973,647),fill=blue,width=3)
for j in range(4):cart.line((787+62*j,640,787+62*j,654),fill=blue,width=4)
cart.text((785,665),'0          1          2          3 km',font=typeface(15),fill=blue)
sheet.paste(a,(1032,9))
# Three receipt stubs for the old truck.
for j,title in enumerate(['NORDHAFEN','Café Talblick','KAMMWEG']):
    x=1043+j*331;y=807
    draw.rectangle((x,y,x+313,y+718),fill=['#eee6d0','#f4e3bf','#e3dcc7'][j])
    text((x+156,y+46),title,40,ink,True,'mt')
    text((x+156,y+111),'Beleg   903 . 12'+str(3+j),18,muted,False,'mt')
    draw.line((x+17,y+152,x+293,y+152),fill=ink,width=2)
    for k in range(12):
        text((x+22,y+173+k*27),['Nr. 68401','Zone 4 / A','EUR','Artikel','Anzahl','Kasse 2','Konto 13','Zugang','Netto','Gesamt','USt.','Stempel'][k],16)
        text((x+289,y+173+k*27),'%.2f'%rng.uniform(.24,39),16,ink,False,'rt')
    bar(x+35,y+529,235,65)
    text((x+156,y+637),'Gute Fahrt!',24,ink,True,'mt')
draw.rectangle((10,1448,1015,2039),fill='#aa7952')
for j in range(2):
    draw.ellipse((68+j*506,1507,479+j*506,1920),outline='#56361e',width=9)
    text((273+j*506,1666),'TALBLICK',79,'#50331f',True,'mm')
    text((273+j*506,1758),'K A F F E E',45,'#50331f',False,'mm')
# Slightly mottled paper stock, in addition to the oblique geometry in the cabin.
v=np.array(sheet).astype('f')
grain=rng.normal(0,3.8,(2048,2048)).astype('f')+cv.resize(rng.uniform(-7,6,(83,83)).astype('f'),(2048,2048),interpolation=cv.INTER_CUBIC)
out=tex/'dispatch.jpg'
Image.fromarray(np.uint8(np.clip(v+grain[:,:,None],0,255))).save(out,quality=95,subsampling=0)
mipmap(out)
print(out.name,out.stat().st_size)
