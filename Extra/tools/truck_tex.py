"""Собственные текстуры тягачей и прицепов (без внешних исходников).
python work/truck_tex.py  -> game/data/tr_grime.png, tr_decal.png, tr_art.png и рамки атласа work/tr_atlas.txt
grime: R пятна, G крупа и брызги, B вертикальные потёки (бесшовная 1024)
art:   R главный рисунок тента, G акцент тента, B рисунок контейнера (4096x1024)
"""
import math, random
from pathlib import Path
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw, ImageFont, ImageFilter
root=Path(__file__).resolve().parents[1]
out=root/'game/data'
rng=np.random.default_rng(12)
random.seed(5)
def font(n,s):return ImageFont.truetype(f'C:/Windows/Fonts/{n}.ttf',s)
def din(s,w='Bold'):
    f=font('bahnschrift',s)
    try:f.set_variation_by_name(w)
    except Exception:pass
    return f
def fbm(n,base,octaves,sx=1.,sy=1.,gain=.5):
    a=np.zeros((n,n));amp=1.
    for o in range(octaves):
        s=n/(base*2**o)
        w=rng.standard_normal((n,n))
        g=nd.gaussian_filter(w,(s*sy*.42,s*sx*.42),mode='wrap')
        a+=amp*g/g.std();amp*=gain
    return a
def norm(a,lo=.5,hi=99.5):
    p,q=np.percentile(a,[lo,hi]);return np.clip((a-p)/(q-p),0,1)
def grime():
    n=1024
    r=norm(fbm(n,4,7,gain=.58))
    # крупа: капли разных размеров с ореолом
    g=np.zeros((n,n))
    for k,(cnt,rad) in enumerate([(5200,1.1),(1500,1.9),(330,3.2),(60,5.)]):
        p=np.zeros((n,n));ys=rng.integers(0,n,cnt);xs=rng.integers(0,n,cnt)
        p[ys,xs]=rng.uniform(.4,1.,cnt)
        d=nd.gaussian_filter(p,rad,mode='wrap')*(2*math.pi*rad*rad)
        g=np.maximum(g,np.clip(d*1.7-.25,0,1))
    g=np.clip(g*.85+.25*norm(fbm(n,64,3)),0,1)
    b=norm(fbm(n,26,4,sx=.55,sy=9.,gain=.62)+.35*fbm(n,5,3,sx=1.,sy=3.))
    im=np.stack([r,g,b],-1)
    Image.fromarray((im*255).astype(np.uint8)).save(out/'tr_grime.png')
RECT={}
def atlas():
    N=2048
    A=Image.new('RGBA',(N,N),(120,120,120,0));d=ImageDraw.Draw(A)
    def cell(name,x,y,w,h):
        RECT[name]=(x,y,w,h);return (x,y,x+w-1,y+h-1)
    def text(x,y,s,f,c,anchor='mm',sp=0):
        if not sp:d.text((x,y),s,font=f,fill=c,anchor=anchor);return
        w=sum(f.getlength(k)+sp for k in s)-sp;t=x-w/2 if anchor[0]=='m' else x
        for k in s:d.text((t,y),k,font=f,fill=c,anchor='l'+anchor[1]);t+=f.getlength(k)+sp
    def plate(name,x,y,code):
        a=cell(name,x,y,780,165)
        d.rounded_rectangle(a,16,fill=(20,21,23,255))
        d.rounded_rectangle((a[0]+5,a[1]+5,a[2]-5,a[3]-5),13,fill=(226,226,216,255))
        d.rounded_rectangle((a[0]+5,a[1]+5,a[0]+78,a[3]-5),13,fill=(24,66,150,255))
        d.rectangle((x+16,y+30,x+66,y+74),fill=(200,44,40,255));d.rectangle((x+28,y+30,x+38,y+74),fill=(240,240,240,255));d.rectangle((x+16,y+47,x+66,y+57),fill=(240,240,240,255));d.rectangle((x+31,y+30,x+35,y+74),fill=(24,50,110,255));d.rectangle((x+16,y+50,x+66,y+54),fill=(24,50,110,255))
        text(x+41,y+122,'N',din(48),(240,240,240,255))
        p,q=code.split(' ',1);f=din(122,'SemiBold');u=x+112
        for ch in p:d.text((u,y+86),ch,font=f,fill=(22,23,28,255),anchor='lm');u+=f.getlength(ch)+7
        d.ellipse((u+6,y+36,u+36,y+66),fill=(170,60,40,255));d.ellipse((u+6,y+100,u+36,y+130),fill=(60,120,80,255));u+=54
        for ch in q:d.text((u,y+86),ch,font=f,fill=(22,23,28,255),anchor='lm');u+=f.getlength(ch)+7
    plate('plate_f',0,0,'NS 781 KR');plate('plate_t',784,0,'LB 921 QE')
    for i,(n,t) in enumerate([('s80','80'),('s90','90')]):
        a=cell(n,1570+i*170,0,165,165)
        d.ellipse(a,fill=(178,28,24,255));d.ellipse((a[0]+17,a[1]+17,a[2]-17,a[3]-17),fill=(236,234,226,255))
        text(a[0]+82,a[1]+85,t,din(92),(20,20,22,255))
    # длина поезда
    x,y=0,172;a=cell('len',x,y,330,200)
    d.rounded_rectangle(a,12,fill=(18,18,18,255));d.rounded_rectangle((a[0]+6,a[1]+6,a[2]-6,a[3]-6),9,fill=(240,184,24,255))
    d.rectangle((x+40,y+38,x+205,y+92),fill=(20,20,20,255));d.polygon([(x+215,y+46),(x+262,y+46),(x+286,y+70),(x+286,y+100),(x+215,y+100)],fill=(20,20,20,255))
    for q in(70,100,130,238,268):d.ellipse((x+q-13,y+88,x+q+13,y+114),fill=(20,20,20,255),outline=(240,184,24,255),width=3)
    text(x+165,y+152,'16,5 m',din(56),(20,20,20,255))
    d.polygon([(x+18,y+152),(x+46,y+138),(x+46,y+166)],fill=(20,20,20,255));d.polygon([(x+311,y+152),(x+283,y+138),(x+283,y+166)],fill=(20,20,20,255))
    x=336;a=cell('tri',x,y,200,200)
    d.polygon([(x+100,y+6),(x+194,y+188),(x+6,y+188)],fill=(18,18,18,255));d.polygon([(x+100,y+30),(x+174,y+175),(x+26,y+175)],fill=(240,184,24,255))
    d.polygon([(x+70,y+150),(x+92,y+92),(x+126,y+104),(x+106,y+160)],fill=(18,18,18,255));d.rectangle((x+54,y+158,x+146,y+166),fill=(18,18,18,255))
    x=540;a=cell('adr',x,y,330,250)
    d.rectangle(a,fill=(14,14,14,255));d.rectangle((x+9,y+9,x+320,y+240),fill=(238,112,16,255));d.rectangle((x+9,y+120,x+320,y+129),fill=(14,14,14,255))
    text(x+165,y+67,'30',din(112),(14,14,14,255),sp=6);text(x+165,y+187,'1202',din(112),(14,14,14,255),sp=6)
    def diamond(name,x,col,col2=None):
        a=cell(name,x,y,250,250);c=(x+125,y+125)
        P=lambda r:[(c[0],c[1]-r),(c[0]+r,c[1]),(c[0],c[1]+r),(c[0]-r,c[1])]
        d.polygon(P(124),fill=(238,236,230,255));d.polygon(P(117),fill=col);d.polygon(P(106),outline=(240,240,236,255),width=3)
        return c
    c=diamond('flame',876,(190,30,24,255))
    d.polygon([(c[0]-30,c[1]+12),(c[0]-36,c[1]-20),(c[0]-20,c[1]-10),(c[0]-10,c[1]-60),(c[0]+8,c[1]-26),(c[0]+18,c[1]-44),(c[0]+34,c[1]-6),(c[0]+26,c[1]+14)],fill=(240,240,236,255))
    d.rectangle((c[0]-36,c[1]+18,c[0]+36,c[1]+24),fill=(240,240,236,255));text(c[0],c[1]+68,'3',din(52),(240,240,236,255))
    c=diamond('env',1130,(232,232,226,255))
    d.polygon([(c[0],c[1]-106),(c[0]+106,c[1]),(c[0],c[1]+106),(c[0]-106,c[1])],outline=(20,20,20,255),width=5)
    d.line([(c[0]-20,c[1]+34),(c[0]-20,c[1]-46)],fill=(20,20,20,255),width=8);d.line([(c[0]-20,c[1]-8),(c[0]-50,c[1]-34)],fill=(20,20,20,255),width=6);d.line([(c[0]-20,c[1]-20),(c[0]+4,c[1]-44)],fill=(20,20,20,255),width=6)
    d.ellipse((c[0]-6,c[1]+12,c[0]+54,c[1]+38),fill=(20,20,20,255));d.polygon([(c[0]+46,c[1]+25),(c[0]+68,c[1]+10),(c[0]+68,c[1]+40)],fill=(20,20,20,255));d.line([(c[0]-60,c[1]+44),(c[0]+62,c[1]+44)],fill=(20,20,20,255),width=6)
    # задний опознавательный щит, вертикальный
    x=1386;a=cell('marker',x,y,130,520);d.rectangle(a,fill=(178,30,22,255));d.rectangle((x+20,y+20,x+109,y+499),fill=(240,176,20,255))
    # шахматка красно-жёлтая
    x=1524;a=cell('chev',x,y,520,130);t=Image.new('RGBA',(520,130),(240,176,20,255));q=ImageDraw.Draw(t)
    for i in range(-2,8):q.polygon([(i*104,130),(i*104+52,130),(i*104+182,0),(i*104+130,0)],fill=(178,30,22,255))
    A.paste(t,(x,y))
    a=cell('chevw',1524,306,520,130);t=Image.new('RGBA',(520,130),(232,230,222,255));q=ImageDraw.Draw(t)
    for i in range(-2,8):q.polygon([(i*104,130),(i*104+52,130),(i*104+182,0),(i*104+130,0)],fill=(178,30,22,255))
    A.paste(t,(1524,306))
    x,y2=1524,440;a=cell('csc',x,y2,260,190);d.rounded_rectangle(a,8,fill=(176,178,178,255))
    text(x+130,y2+24,'CSC SAFETY APPROVAL',din(20),(20,20,20,255))
    for i in range(6):d.line((x+14,y2+48+i*22,x+240,y2+48+i*22),fill=(60,60,60,255),width=2);text(x+18,y2+58+i*22,['N/BV 7741-3/26','DATE 04/2024','IDENT NKLU072419','GROSS 32500 KG','STACK 216000 KG','RACK 15240 KG'][i],din(13,'Regular'),(30,30,30,255),'lm')
    a=cell('code12642',1790,440,254,190);d.rounded_rectangle(a,8,fill=(226,224,216,255));text(1917,475,'LADUNGSSICHERUNG',din(22),(20,60,120,255));text(1917,530,'XL',din(76),(20,60,120,255));text(1917,595,'EN 12642',din(34),(20,20,20,255))
    # маркировка контейнера
    x,y=0,432;a=cell('box_rear',x,y,760,560);W=(226,228,226,255);f=din(76,'SemiBold')
    def iso(code):
        v={};n=10
        for ch in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ':
            if n%11==0:n+=1
            v[ch]=n;n+=1
        return sum((v[c] if c.isalpha() else int(c))*2**i for i,c in enumerate(code))%11%10
    cd=str(iso('NKLU072419'))
    text(x+20,y+52,'NKLU 072419',f,W,'lm',4);d.rectangle((x+620,y+14,x+690,y+90),outline=W,width=6);text(x+655,y+53,cd,f,W)
    text(x+20,y+136,'45G1',f,W,'lm',4)
    small=din(33,'SemiBold')
    for i,(p,q,r) in enumerate([('MAX.GROSS','32.500 KGS','71.650 LBS'),('TARE','3.880 KGS','8.550 LBS'),('MAX.PAYLOAD','28.620 KGS','63.100 LBS'),('CU.CAP','76.4 CU.M','2.700 CU.FT')]):
        yy=y+218+i*84;text(x+20,yy,p,small,W,'lm',2);text(x+300,yy,q,small,W,'lm',2);text(x+300,yy+36,r,small,W,'lm',2)
    a=cell('box_side',768,432,600,150);text(778,470,'NKLU 072419',din(74,'SemiBold'),W,'lm',3);d.rectangle((768+500,434,768+566,506),outline=W,width=5);text(768+533,470,cd,din(70,'SemiBold'),W);text(778,548,'45G1',din(66,'SemiBold'),W,'lm',3)
    a=cell('high',768,590,300,190);d.rectangle(a,fill=(240,184,24,255));t=Image.new('RGBA',(300,34),(240,184,24,255));q=ImageDraw.Draw(t)
    for i in range(-1,9):q.polygon([(i*44,34),(i*44+22,34),(i*44+56,0),(i*44+34,0)],fill=(18,18,18,255))
    A.paste(t,(768,590));A.paste(t,(768,746));text(918,654,"9'6\" HIGH",din(50),(18,18,18,255));text(918,712,'2.9 m',din(50),(18,18,18,255))
    # наклейки
    a=cell('diesel',1076,590,150,90);d.rounded_rectangle(a,8,fill=(30,32,34,255));text(1151,620,'DIESEL',din(36),(236,196,40,255));text(1151,657,'B7   EN 590',din(20),(230,230,226,255))
    a=cell('def',1232,590,150,90);d.rounded_rectangle(a,8,fill=(30,96,176,255));text(1307,620,'AUS 32',din(36),(240,240,240,255));text(1307,657,'NO DIESEL',din(20),(240,240,240,255))
    a=cell('bar',1076,688,150,60);d.rounded_rectangle(a,6,fill=(232,230,222,255));text(1151,718,'9.0 bar',din(38),(20,20,20,255))
    a=cell('nostep',1232,688,150,60);d.rounded_rectangle(a,6,fill=(232,230,222,255));text(1307,718,'NO STEP',din(32),(178,30,22,255))
    a=cell('crate',768,790,600,200);K=(26,22,18,235)
    for i in range(2):
        xx=800+i*76;d.polygon([(xx+24,802),(xx+48,838),(xx,838)],fill=K);d.rectangle((xx+16,838,xx+32,900),fill=K)
    d.rectangle((794,906,930,914),fill=K);d.polygon([(970,804),(1040,804),(1030,858),(1010,872),(1010,898),(1030,908),(980,908),(1000,898),(1000,872),(980,858)],fill=K)
    text(1070,834,'KIRUNA  >  NORDKAI',din(36),K,'lm');text(1070,880,'2 480 KG   3 / 7',din(36),K,'lm');text(780,956,'THIS SIDE UP   *   KEEP DRY',din(40),K,'lm')
    # надписи боковины по окружности
    for i,(n,a1) in enumerate([('tyre_a','K R O N      TRANSIT HS3        315/70 R 22.5       156/150 L     TUBELESS      REGROOVABLE     M+S        '),('tyre_b','K R O N      TRAILER KT4        385/65 R 22.5       160 K         TUBELESS      REGROOVABLE     M+S        ')]):
        y=1000+i*96;cell(n,0,y,2048,90);f=din(58);w=f.getlength(a1);t=Image.new('L',(int(w),90),0);ImageDraw.Draw(t).text((0,45),a1,font=f,fill=255,anchor='lm')
        t=t.resize((2048,90),Image.LANCZOS);A.paste(Image.composite(Image.new('RGBA',(2048,90),(255,255,255,255)),Image.new('RGBA',(2048,90),(120,120,120,0)),t),(0,y))
    # логотипы
    y=1196;a=cell('tank',0,y,1500,260);B=(22,58,104,255)
    d.ellipse((14,y+22,226,y+234),fill=B);
    for i in range(3):
        pts=[(34+k*8,y+96+i*38+16*math.sin(k*.42+i*.5)) for k in range(23)];d.line(pts,fill=(214,222,228,255),width=15,joint='curve')
    text(262,y+108,'FLUMEN',din(196),B,'lm',22);text(268,y+222,'T A N K   L O G I S T I K',din(46,'SemiBold'),(60,96,140,255),'lm')
    a=cell('heavy',0,1464,1500,150);text(14,1540,'NORDSPUR  HEAVY',din(120),(226,226,220,255),'lm',12)
    for i,(n,t) in enumerate([('b540','540'),('b610','610'),('b480','480')]):
        a=cell(n,1510,1196+i*92,300,86);text(1660,1239+i*92,t,din(92),(214,217,219,255),sp=14)
    a=cell('unit',1820,1196,220,86);text(1930,1239,'NS 24',din(62),(232,232,226,255))
    a=cell('fleet',0,1622,900,120);text(12,1682,'NORDSPUR',din(112),(236,236,230,255),'lm',14)
    a=cell('url',0,1750,900,60);text(12,1780,'nordspur  -  Alpen  -  Fjord  -  Hafen',din(48,'SemiBold'),(236,236,230,255),'lm')
    # световозврат: соты
    a=cell('tape',920,1622,1100,64);t=Image.new('RGBA',(1100,64),(255,255,255,255));q=ImageDraw.Draw(t);s=11
    for j in range(-1,8):
        for i in range(-1,70):
            cx=i*s*1.732+(j%2)*s*.866;cy=j*s*1.5;q.polygon([(cx+s*math.cos(math.pi/3*k+math.pi/6),cy+s*math.sin(math.pi/3*k+math.pi/6)) for k in range(6)],outline=(196,196,196,255))
    A.paste(t,(920,1622))
    a=cell('hazard',920,1694,1100,60);t=Image.new('RGBA',(1100,60),(236,178,22,255));q=ImageDraw.Draw(t)
    for i in range(-1,22):q.polygon([(i*56,60),(i*56+28,60),(i*56+88,0),(i*56+60,0)],fill=(22,22,22,255))
    A.paste(t,(920,1694))
    a=cell('interior',920,1762,220,60);d.rounded_rectangle(a,6,fill=(20,22,24,255));text(1030,1792,'EBS   24V',din(34),(232,232,226,255))
    A.save(out/'tr_decal.png')
    (root/'work/tr_atlas.txt').write_text('const AT={'+','.join(f'"{k}":Rect2({x/N:.5f},{y/N:.5f},{w/N:.5f},{h/N:.5f})' for k,(x,y,w,h) in RECT.items())+'}\n','utf-8')
def art():
    W,H=4096,1024;S=2
    def layer():return Image.new('L',(W*S//2*1,H*S//2*1),0)
    # масштаб: 4096 = 13.1 м, 1024 = 2.62 м -> разные пиксели по осям, рисуем в равных и сжимаем
    ppm=360;w=int(13.1*ppm);h=int(2.62*ppm)
    R=Image.new('L',(w,h),0);G=Image.new('L',(w,h),0);B=Image.new('L',(w,h),0)
    r,g,b=ImageDraw.Draw(R),ImageDraw.Draw(G),ImageDraw.Draw(B)
    # тент: горный излом + волна + имя
    pk=[(.0,1.0),(.9,.62),(1.5,.80),(2.35,.27),(2.85,.55),(3.2,.42),(4.3,1.0)]
    m=lambda p,dy=0,ox=0:[(int((x+ox)*ppm),int((y+dy)*h*.92)) for x,y in p]
    g.polygon(m(pk,.02,.25)+[(int(4.55*ppm),h),(int(.25*ppm),h)],fill=255)
    snow=[(1.86,.575),(2.35,.27),(2.72,.475),(2.55,.50),(2.42,.45),(2.27,.56),(2.12,.49)]
    g.polygon(m(snow,.02,.25),fill=0);r.polygon(m(snow,.02,.25),fill=255)
    for i in range(3):
        pts=[(int((.1+k*.05)*ppm),int(h*(.80+i*.07)+18*math.sin(k*.30+i*1.1))) for k in range(100)]
        g.line(pts,fill=0,width=13)
    f=din(350);t=4.95*ppm
    for ch in 'NORDSPUR':
        r.text((t,h*.40),ch,font=f,fill=255,anchor='lm');t+=f.getlength(ch)+34
    f=din(96,'SemiBold');t=5.0*ppm
    for ch in 'ALPEN  /  FJORD  /  HAFEN':
        g.text((t,h*.665),ch,font=f,fill=255,anchor='lm');t+=f.getlength(ch)+21
    g.rectangle((int(5.0*ppm),int(h*.755),int(12.2*ppm),int(h*.767)),fill=255)
    r.text((int(5.0*ppm),h*.83),'24 / 7    FTL    ADR    INTERMODAL',font=din(62,'SemiBold'),fill=255,anchor='lm')
    # контейнер: круг с трезубцем волн и имя
    cx,cy,rr=int(2.1*ppm),int(h*.47),int(.72*ppm)
    b.ellipse((cx-rr,cy-rr,cx+rr,cy+rr),fill=255);q=int(rr*.86);b.ellipse((cx-q,cy-q,cx+q,cy+q),fill=0)
    b.polygon([(cx,cy-int(rr*.74)),(cx+int(rr*.2),cy-int(rr*.1)),(cx,cy+int(rr*.12)),(cx-int(rr*.2),cy-int(rr*.1))],fill=255)
    for i in range(3):
        pts=[(cx+int(rr*(-.62+k*.0315)),cy+int(rr*(.27+i*.2)+rr*.05*math.sin(k*.62+i))) for k in range(40)];b.line(pts,fill=255,width=int(rr*.085))
    f=din(330);t=3.25*ppm
    for ch in 'NORDKAI':
        b.text((t,h*.44),ch,font=f,fill=255,anchor='lm');t+=f.getlength(ch)+40
    f=din(110,'SemiBold');t=3.3*ppm
    for ch in 'CONTAINER LINE':
        b.text((t,h*.70),ch,font=f,fill=255,anchor='lm');t+=f.getlength(ch)+37
    Image.merge('RGB',[k.resize((W,H),Image.LANCZOS) for k in(R,G,B)]).save(out/'tr_art.png')
grime();atlas();art();print((root/'work/tr_atlas.txt').read_text('utf-8')[:300])
for n in('tr_grime','tr_decal','tr_art'):print(n,(out/(n+'.png')).stat().st_size//1024,'KB')
