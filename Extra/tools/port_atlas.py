"""Атласы порта: game/data/port_marks.png (SDF маркировка и шрифт) и game/data/port_signs.png (щиты и знаки). Всё нарисовано здесь."""
import json,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import distance_transform_edt as edt
root=Path(__file__).resolve().parents[1];F='C:/Windows/Fonts/'
def bahn(sz,w='SemiBold'):
    f=ImageFont.truetype(F+'bahnschrift.ttf',sz);f.set_variation_by_name(w);return f
def font(n,sz):return ImageFont.truetype(F+n,sz)
SP=10.
def sdf(im):
    a=np.asarray(im)>127
    d=edt(a)-edt(~a)
    return np.clip(.5+d/(2*SP),0,1)
K=2 # рисуем вдвое крупнее, SDF потом уменьшаем
W=2048
R=Image.new('L',(W*K,W*K),0);E=Image.new('L',(W*K,W*K),0)
dr,de=ImageDraw.Draw(R),ImageDraw.Draw(E)
def fit(d,box,text,fn,file,var=None,gap=0):
    x0,y0,x1,y1=[v*K for v in box]
    sz=int((y1-y0)*1.3)
    while True:
        f=bahn(sz,var) if var else font(file,sz)
        w=sum(f.getlength(c)+gap*sz for c in text) if gap else f.getlength(text)
        b=f.getbbox(text)
        if w<=x1-x0 and b[3]-b[1]<=y1-y0:break
        sz-=4
    x=x0+(x1-x0-w)/2;y=y0+(y1-y0-(b[3]-b[1]))/2-b[1]
    if gap:
        for c in text:d.text((x,y),c,255,font=f);x+=f.getlength(c)+gap*sz
    else:d.text((x,y),text,255,font=f)
def star(d,cx,cy,r,n,q=.45,rot=0,fill=255):
    d.polygon([(cx+(r if i%2==0 else r*q)*math.sin(rot+math.pi*i/n),cy-(r if i%2==0 else r*q)*math.cos(rot+math.pi*i/n)) for i in range(2*n)],fill=fill)
def emblem(i,cx,cy,r):
    cx*=K;cy*=K;r*=K;d=de
    if i==0:d.ellipse((cx-r,cy-r,cx+r,cy+r),255);star(d,cx,cy,r*.86,4,.24,0,0)
    if i==1:
        for k in range(3):d.polygon([(cx-r,cy+r*(.1+.45*k)),(cx,cy-r*(.75-.45*k)),(cx+r,cy+r*(.1+.45*k)),(cx+r,cy+r*(.38+.45*k)),(cx,cy-r*(.47-.45*k)),(cx-r,cy+r*(.38+.45*k))],fill=255)
    if i==2:d.polygon([(cx-r,cy+r*.8),(cx-r*.3,cy-r*.9),(cx+r*.15,cy),(cx+r*.4,cy-r*.45),(cx+r,cy+r*.8)],fill=255)
    if i==3:d.rounded_rectangle((cx-r,cy-r,cx+r,cy+r),r*.2,255);d.ellipse((cx-r*.62,cy-r*.62,cx+r*.62,cy+r*.62),0);d.rectangle((cx-r,cy-r*.12,cx+r,cy+r*.12),0)
    if i==4:d.polygon([(cx-r,cy-r*.8),(cx-r*.45,cy-r*.8),(cx,cy+r*.3),(cx+r*.45,cy-r*.8),(cx+r,cy-r*.8),(cx+r*.25,cy+r*.9),(cx-r*.25,cy+r*.9)],fill=255)
    if i==5:d.polygon([(cx-r,cy-r*.5),(cx+r*.2,cy-r*.1),(cx+r,cy-r*.8),(cx+r*.5,cy+r*.3),(cx-r*.1,cy+r*.8),(cx-r*.1,cy+r*.2)],fill=255)
    if i==6:
        for k in range(3):d.rectangle((cx-r+k*r*.72,cy-r+k*r*.5,cx-r+k*r*.72+r*.5,cy+r),255)
    if i==7:d.pieslice((cx-r,cy-r,cx+r,cy+r),180,360,255);d.rectangle((cx-r,cy+r*.18,cx+r,cy+r*.42),255);d.rectangle((cx-r*.7,cy+r*.6,cx+r*.7,cy+r*.84),255)
    if i==8:d.rectangle((cx-r*.18,cy-r,cx+r*.18,cy+r),255);d.rectangle((cx-r*.7,cy-r*.5,cx+r*.7,cy-r*.14),255);d.polygon([(cx-r*.9,cy+r),(cx-r*.18,cy+r*.3),(cx+r*.18,cy+r*.3),(cx+r*.9,cy+r)],fill=255)
    if i==9:star(d,cx,cy,r,8,.62)
L=[('NORDKAI',None,'Bold',0),('SKARVIK',"arialbi.ttf",None,0),('HOCHWALD','ariblk.ttf',None,0),('OSTERMAR',None,'SemiBold Condensed',.05),('WESTMARK','impact.ttf',None,.03),('FALKEN','ariblk.ttf',None,0),('TRIVOLD',None,'Light',.08),('LUMARE',"arialbd.ttf",None,.04),('KIRCHEN','impact.ttf',None,.06),('ALPENSEE',None,'Bold',.02)]
for i,(t,f,v,gap) in enumerate(L):
    x,y=i%2*1024,i//2*200
    emblem(i,x+100,y+100,74)
    fit(dr,(x+205,y+24,x+1006,y+176),t,None,f,v,gap)
# шрифт 16 столбцов, ячейка 128, с y=1000
CH=[chr(c) for c in range(32,127)]+list('ÄÖÜäöüß°→←↑')
f=bahn(100*K);cap=f.getbbox('H');adv=[]
for i,c in enumerate(CH):
    x,y=i%16*128,1000+i//16*128
    w=f.getlength(c);adv.append(round(w/(128*K),4))
    if c in '→←↑':
        cx,cy=(x+64)*K,(y+64)*K;a={'→':0,'←':math.pi,'↑':-math.pi/2}[c];r=46*K
        P=[(1,0),(.25,-.62),(-.12,-.62),(.38,-.16),(-1,-.16),(-1,.16),(.38,.16),(-.12,.62),(.25,.62)]
        dr.polygon([(cx+r*(p*math.cos(a)-q*math.sin(a)),cy+r*(p*math.sin(a)+q*math.cos(a))) for p,q in P],fill=255);adv[-1]=.86;continue
    base=(y+100)*K # линия шрифта
    dr.text((x*K+64*K-w/2,base-cap[3]),c,255,font=f)
capf=(cap[3]-cap[1])/(128*K)
# двери: таблица масс, табличка, предупреждения; y=1896..2048
def lines(x,y,rows,sz,step):
    f=bahn(sz*K)
    for k,(a,b) in enumerate(rows):
        dr.text((x*K,(y+k*step)*K),a,255,font=f);dr.text(((x+215)*K,(y+k*step)*K),b,255,font=f)
lines(8,1900,[('MAX.GR.','30.480 KG'),('TARE','3.870 KG'),('NET','26.610 KG'),('CU.CAP.','76.4 CU.M')],34,36)
de.rectangle((520*K,1900*K,640*K,2040*K),255);
f=bahn(18*K)
for k,t in enumerate(['CSC SAFETY','APPROVAL','NK-4471','2019-06']):de.text((528*K,(1908+k*32)*K),t,0,font=f)
de.polygon([(730*K,1902*K),(800*K,2036*K),(660*K,2036*K)],fill=255);de.polygon([(736*K,1936*K),(712*K,1990*K),(730*K,1990*K),(722*K,2026*K),(752*K,1976*K),(733*K,1976*K)],fill=0)
de.rectangle((820*K,1900*K,960*K,2040*K),255);fit(de,(828,1920,952,2020),'9\'6"',None,None,'Bold')
for q in range(6):de.polygon([((980+q*80)*K,2040*K),((1020+q*80)*K,1900*K),((1060+q*80)*K,1900*K),((1020+q*80)*K,2040*K)],fill=255)
def dn(im):
    a=sdf(im);return a.reshape(W,K,W,K).mean((1,3))
a=np.stack([dn(R),dn(E),np.zeros((W,W))],-1)
# сетка масок: у буквы на белом (вырезы) SDF считается так же
Image.fromarray((a*255).astype('uint8')).save(root/'game/data/port_marks.png',optimize=True)
print('cap',capf);print('CHARS',''.join(CH));print('ADV',adv)

# ---- щиты
S=2;SW,SH=4096,2048
im=Image.new('RGBA',(SW,SH),(0,0,0,0))
BL,GR,WH,BK=(18,72,150),(12,104,70),(240,242,240),(24,25,27)
YE=(246,190,24);RD=(190,22,30)
def arrow(d,cx,cy,r,ang,fill=WH,w=.17):
    P=[(0,-1),(.62,-.32),(.62,.02),(w,-.42),(w,1),(-w,1),(-w,-.42),(-.62,.02),(-.62,-.32)]
    c,s=math.cos(ang),math.sin(ang);d.polygon([(cx+r*(x*c-y*s),cy+r*(x*s+y*c)) for x,y in P],fill=fill)
def shield(d,x,y,t,kind,h=64):
    f=bahn(int(h*.72),'Bold');w=f.getlength(t)+h*.62
    col,ink={'A':(BL,WH),'E':((0,122,72),WH),'B':(YE,BK)}[kind]
    d.rounded_rectangle((x,y,x+w,y+h),h*.22,WH if kind!='B' else BK);d.rounded_rectangle((x+4,y+4,x+w-4,y+h-4),h*.17,col)
    if kind=='A':d.rounded_rectangle((x+8,y+8,x+w-8,y+h-8),h*.15,outline=WH,width=3)
    d.text((x+w/2,y+h/2+1),t,ink,font=f,anchor='mm');return w
def anchor(d,cx,cy,r,c=WH):
    d.ellipse((cx-r*.22,cy-r,cx+r*.22,cy-r*.56),outline=c,width=int(r*.13));d.rectangle((cx-r*.08,cy-r*.56,cx+r*.08,cy+r*.9),c);d.rectangle((cx-r*.45,cy-r*.4,cx+r*.45,cy-r*.24),c)
    d.arc((cx-r*.8,cy-r*.7,cx+r*.8,cy+r*.95),20,160,c,width=int(r*.17))
def factory(d,cx,cy,r,c=WH):
    d.polygon([(cx-r,cy+r*.7),(cx-r,cy-r*.2),(cx-r*.4,cy+r*.1),(cx-r*.4,cy-r*.2),(cx+r*.2,cy+r*.1),(cx+r*.2,cy-r*.2),(cx+r*.5,cy),(cx+r*.55,cy-r*.9),(cx+r*.8,cy-r*.9),(cx+r*.9,cy+r*.7)],fill=c)
def panel(i,bg,draw,w=1024,h=512):
    t=Image.new('RGBA',(w*S,h*S),bg+(255,));d=ImageDraw.Draw(t)
    d.rounded_rectangle((10*S,10*S,(w-10)*S,(h-10)*S),34*S,outline=WH+(255,),width=9*S)
    u=Image.new('RGBA',(w,h),(0,0,0,0));q=ImageDraw.Draw(u);t=t.resize((w,h),Image.LANCZOS)
    big=Image.new('RGBA',(w*S,h*S),(0,0,0,0));D=Scale(ImageDraw.Draw(big));draw(D);big=big.resize((w,h),Image.LANCZOS)
    a=np.asarray(big).astype(float);b=np.asarray(t).astype(float);k=a[...,3:]/255
    o=b.copy();o[...,:3]=b[...,:3]*(1-k)+a[...,:3]*k;o[...,3]=255
    im.paste(Image.fromarray(o.astype('uint8'),'RGBA'),(i%4*1024,i//4*512))
class Scale: # координаты в пикселях ячейки
    def __init__(s,d):s.d=d
    def t(s,x,y,t,sz,c=WH,an='lm',v='SemiBold'):s.d.text((x*S,y*S),t,c,font=bahn(int(sz*S),v),anchor=an)
    def a(s,x,y,r,deg,c=WH):arrow(s.d,x*S,y*S,r*S,math.radians(deg),c)
    def sh(s,x,y,t,k,h=70):return shield(s.d,x*S,y*S,t,k,h*S)/S
    def r(s,b,c,rad=0):s.d.rounded_rectangle([v*S for v in b],rad*S,c)
def P(names,shs,arr,icon=None,sz=118):
    def f(D):
        y=250 if len(names)>1 else 300
        x0=250 if any(a[0]<250 for a in arr) else 70
        for k,n in enumerate(names):D.t(x0,y+k*140-(20 if len(names)==1 else 0),n,sz)
        x=x0+4
        for t,k in shs:x+=D.sh(x,60,t,k,86)+24
        for a in arr:D.a(*a)
        if icon:icon[0](D.d,icon[1]*S,icon[2]*S,icon[3]*S)
    return f
panel(0,BL,P(['Westmark','Lindenau'],[('A 38','A'),('E 16','E')],[(130,280,120,0)]))
panel(1,BL,P(['Nordkai','Hafen'],[('A 70','A')],[(130,280,120,0)],(anchor,880,370,78)))
panel(2,BL,P(['Alpensee','Falkenpass'],[('A 38','A'),('E 45','E')],[(130,280,120,0)]))
panel(3,BL,P(['Hochwald'],[('B 46','B')],[(860,330,115,45)]))
panel(4,GR,P(['Skarvik','Fjordbru'],[('E 16','E')],[(130,280,120,0)]))
panel(5,BL,P(['Ausfahrt'],[('A 38','A')],[(860,320,125,45)],None,128))
panel(6,BL,P(['Kirchen','Messe'],[('B 46','B')],[(860,330,115,45)]))
def lanes(D):
    D.t(512,120,'Nordkai   Westmark',98,WH,'mm');D.r((60,196,964,202),WH)
    for k in range(3):D.a(200+k*312,356,112,180)
panel(7,BL,lanes)
def dist(D):
    D.sh(60,44,'A 70','A',74)
    for k,(n,v) in enumerate([('Lindenau','12'),('Westmark','41'),('Nordkai','87')]):D.t(70,186+k*112,n,100);D.t(950,186+k*112,v,100,WH,'rm')
panel(8,BL,dist)
def term(D):
    D.t(70,150,'Terminal',120);D.t(70,330,'Nordkai',120);D.r((700,96,950,416),WH,24);D.t(825,262,'04',210,BL,'mm','Bold')
panel(9,BL,term)
def gate(D):
    D.t(70,130,'Lkw / Trucks',104);D.t(70,265,'Container',104);D.t(70,400,'Stückgut',104);D.a(850,270,150,0)
panel(10,BL,gate)
panel(11,GR,P(['Skarvik','Lindenau'],[('E 16','E'),('E 45','E')],[(860,300,120,45)]))
# мелкие знаки 256 px, 16x2, y=1536
def cell(i,draw,em=0):
    t=Image.new('RGBA',(1024,1024),(0,0,0,0));draw(ImageDraw.Draw(t));t=t.resize((256,256),Image.LANCZOS)
    a=np.asarray(t).copy();rgb=a[...,:3].copy();
    a[...,3]=255;im.paste(Image.fromarray(a),(i%16*256,1536+i//16*256))
def limit(n):
    def f(d):
        d.rectangle((0,0,1024,1024),RD);d.ellipse((130,130,894,894),WH);d.text((512,520),str(n),BK,font=bahn(430 if n<100 else 330,'Bold'),anchor='mm')
    return f
def led(n):
    def f(d):
        d.rectangle((0,0,1024,1024),(5,5,6));d.ellipse((90,90,934,934),(255,46,20));d.ellipse((172,172,852,852),(5,5,6));d.text((512,522),str(n),(255,246,226),font=bahn(400 if n<100 else 300,'Bold'),anchor='mm')
        for k in range(0,1024,32):d.line((k,0,k,1024),(5,5,6),7);d.line((0,k,1024,k),(5,5,6),7)
    return f
for i,n in enumerate([30,40,50,60,70,80,90,100,120]):cell(i,limit(n))
for i,n in enumerate([60,80,100,120]):cell(9+i,led(n),1)
def tri(g):
    def f(d):
        d.rectangle((0,0,1024,1024),RD);d.polygon([(512,215),(858,815),(166,815)],fill=WH);g(d)
    return f
def curve(m):
    def g(d):
        P=[];
        for k in range(40):
            t=k/39;P.append((512+m*(70-230*t*t+0),790-430*t+60*t*t))
        P=[(512+m*(60-190*(k/39)**2.2),785-330*(k/39)) for k in range(40)]
        d.line(P,BK,66,'curve');x,y=P[-1];arrow(d,x-m*14,y-26,96,-m*.72,BK,.2)
    return g
def dbl(d):
    P=[(512+72*math.sin(k/39*6.2),790-360*k/39) for k in range(40)];d.line(P,BK,62,'curve');arrow(d,P[-1][0]+16,P[-1][1]-30,92,.35,BK,.2)
def excl(d):d.polygon([(462,400),(562,400),(540,650),(484,650)],fill=BK);d.ellipse((464,690,560,786),BK)
def rocks(d):
    d.polygon([(250,800),(250,640),(330,560),(350,470),(430,560),(420,680),(500,800)],fill=BK)
    for x,y,r in [(500,520,34),(560,610,40),(610,720,46),(680,770,30)]:d.regular_polygon((x,y,r),5,20,fill=BK)
def wind(d):
    d.rectangle((330,420,356,800),BK);d.polygon([(356,430),(640,490),(640,560),(356,610)],fill=BK);d.rectangle((440,440,480,600),WH);d.rectangle((560,470,600,580),WH)
def skid(d):
    d.rounded_rectangle((400,430,624,600),36,BK);d.rectangle((430,470,594,530),WH);d.ellipse((410,560,470,620),BK);d.ellipse((554,560,614,620),BK)
    for o in (0,150):d.line([(430+o+40*math.sin(k/3),640+k*7) for k in range(22)],BK,24)
cell(13,tri(curve(1)));cell(14,tri(curve(-1)));cell(15,tri(dbl));cell(16,tri(excl));cell(17,tri(rocks));cell(18,tri(wind));cell(19,tri(skid))
def notruck(d):
    d.rectangle((0,0,1024,1024),RD);d.ellipse((130,130,894,894),WH);d.rectangle((250,400,470,600),RD);d.rectangle((480,450,540,600),RD)
    d.ellipse((280,580,350,650),RD);d.ellipse((440,580,510,650),RD);d.rounded_rectangle((590,480,780,600),30,BK);d.ellipse((610,570,670,630),BK);d.ellipse((710,570,770,630),BK)
cell(20,notruck)
def prio(d):d.rectangle((0,0,1024,1024),WH);d.polygon([(512,120),(904,512),(512,904),(120,512)],fill=(250,196,20));d.line([(512,120),(904,512),(512,904),(120,512),(512,120)],BK,18)
cell(21,prio)
def e16(d):d.rounded_rectangle((0,0,1024,1024),0,(8,110,66));d.rectangle((34,34,990,990),outline=WH,width=26);d.text((512,530),'E 16',WH,font=bahn(400,'Bold'),anchor='mm')
cell(22,e16)
def chev(m):
    def f(d):
        d.rectangle((0,0,1024,1024),WH)
        x=512-m*190;w=250*m;d.polygon([(x,40),(x+w,40),(x+w+m*330,512),(x+w,984),(x,984),(x+m*330,512)],fill=RD)
    return f
cell(23,chev(1));cell(24,chev(-1))
def park(d):d.rectangle((0,0,1024,1024),BL);d.rectangle((40,40,984,984),outline=WH,width=26);d.text((512,540),'P',WH,font=bahn(760,'Bold'),anchor='mm')
cell(25,park)
def bake(n):
    def f(d):
        d.rectangle((0,0,1024,1024),BL)
        for k in range(n):d.polygon([(0,880-k*300),(1024,640-k*300),(1024,800-k*300),(0,1040-k*300)],fill=WH)
    return f
for k in range(3):cell(26+k,bake(3-k))
cell(29,lambda d:d.rectangle((0,0,1024,1024),WH))            # белая плёнка
def hatch(d):
    d.rectangle((0,0,1024,1024),WH)
    for k in range(-4,5):d.polygon([(k*256,1024),(k*256+128,1024),(k*256+1152,0),(k*256+1024,0)],fill=RD)
cell(30,hatch)
def yb(d):
    d.rectangle((0,0,1024,1024),(244,184,20))
    for k in range(-4,5):d.polygon([(k*256,1024),(k*256+128,1024),(k*256+1152,0),(k*256+1024,0)],fill=(20,20,20))
cell(31,yb)
im=im.convert('RGB');im.save(root/'game/data/port_signs.png')
z=Image.new('RGB',im.size,(60,60,60));z.paste(im.convert('RGB'))
o='./port_'
z.resize((1400,700),Image.LANCZOS).save(o+'signs.jpg',quality=88);Image.open(root/'game/data/port_marks.png').resize((1000,1000),Image.LANCZOS).save(o+'marks.jpg',quality=85)
