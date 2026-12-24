"""Print the small key pictograms for the centre stack and the CB controls.
Everything is drawn afresh here, in a 256-square grid per legend."""
from PIL import Image,ImageDraw,ImageFont
from math import sin,cos,pi
from pathlib import Path
from prepare import mipmap
root=Path('Source/Textures')
sheet=Image.new("RGBA",(2048,2048),(255,255,255,0))
for i in range(64):
    img=Image.new('RGBA',(256,256),(245,245,245,0))
    ink=ImageDraw.Draw(img)
    w=(245,245,245,255)
    empty=(245,245,245,0)
    def line(*points,n=12):ink.line(points,fill=w,width=n,joint="curve")
    def box(a,b,x,y,r=8,d=10):ink.rounded_rectangle((a,b,x,y),radius=r,outline=w,width=d,fill=None if d else w)
    def dot(x,y,r,width=0):ink.ellipse((x-r,y-r,x+r,y+r),outline=w,width=width,fill=w if not width else None)
    def ring(x,y,r,a,b,width=10):ink.arc((x-r,y-r,x+r,y+r),a,b,w,width)
    def text(t,size=94):
        f=ImageFont.truetype('Source/Fonts/GolosText.ttf',size)
        ink.text((128,120),t,font=f,anchor="mm",fill=w,stroke_width=1)
    def spoke(a,b,v,x=128,y=128):
        line(*[(x+t*cos(v),y+t*sin(v)) for t in (a,b)],n=9)
    def rays(x,y):
        for j in range(3):
            pts=[(x+j*42+6*sin(6.283*t/74),y-t) for t in range(0,91,5)]
            line(*pts,n=9)
            line((x+j*42-14,y-78),(x+j*42-1,y-93),(x+j*42+13,y-78),n=7)
    if i==0: # home
        line((25,118),(127,46),(230,118))
        line((59,98),(59,208),(107,208),(107,146),(147,146),(147,208),(196,208),(196,98))
    elif i==1:
        line((93,173),(93,70),(207,45),(207,158))
        line((93,95),(207,69),n=17)
        dot(71,181,28);dot(184,161,28)
    elif i==2:
        for j in range(8):
            v=pi/4*j
            line((128+55*cos(v),128+55*sin(v)),(128+97*cos(v),128+97*sin(v)),n=26)
        dot(128,128,73,28);dot(128,128,29,12)
    elif i==3:
        line((66,44),(87,82),(74,101),(97,134),(148,175),(183,157),(216,182),(201,210),(171,214),(134,197),(97,172),(59,129),(40,84),(40,59),(66,44),n=13)
    elif i==4:
        for j in range(3):
            for k in range(3):box(48+j*62,48+k*62,83+j*62,83+k*62,4,0)
    elif i==5:
        line((101,33),(40,95),(101,154))
        line((44,95),(149,95),(189,107),(209,129),(214,164),(192,193),(144,201),(124,201))
    elif i==6:
        line((202,51),(137,206),(111,137),(40,112),(202,51),(111,137))
    elif i==7:
        dot(106,111,63,13)
        line((152,158),(213,215),n=21)
    elif i==8: # atlas
        line((36,63),(99,41),(157,64),(221,40),(221,191),(157,214),(99,190),(36,216),(36,63))
        line((99,41),(99,190),n=9)
        line((157,64),(157,214),n=9)
    elif i==9:
        line(*[(128+(98 if j%2==0 else 41)*cos(j*pi/5-pi/2),132+(98 if j%2==0 else 41)*sin(j*pi/5-pi/2)) for j in range(11)],n=11)
    elif i==10:
        for j in [-1,1]:
            line((128+j*42,41),(128+j*94,217))
        for j in range(3):line((128,44+60*j),(128,80+60*j))
    elif i==11:
        dot(128,128,21,10)
        for j in range(4):
            a=pi*.5*j
            pts=[(0,22),(-4,49),(-17,68),(-10,90),(14,98),(35,90),(41,66),(33,33),(18,13)]
            line(*[(128+x*cos(a)-y*sin(a),128+x*sin(a)+y*cos(a)) for x,y in pts],n=10)
    elif i==12:
        for j in range(6):
            a=pi*j/3;spoke(0,100,a)
            for s in (-1,1):
                line((128+79*cos(a),128+79*sin(a)),(128+55*cos(a+s*.44),128+55*sin(a+s*.44)),n=9)
    elif i in (13,14):
        line((35,78),(82,64),(128,61),(176,65),(221,78),(196,188),(165,181),(129,178),(86,182),(61,188),(35,78))
        if i==13:rays(86,166)
        else:
            line((68,167),(149,121),(165,118));line((111,131),(129,154),(159,169),n=8)
    elif i==15: # heated seat
        line((50,39),(62,115),(65,140),(82,174),(112,175),(214,175))
        line((92,207),(210,207))
        rays(114,146)
    elif i in (16,17):
        dot(165,56,25)
        line((176,94),(153,139),(110,149),(90,205),n=18)
        line((215,84),(188,158),(170,179),(124,179))
        h=172 if i==17 else 84
        line((34,h),(102,h))
        line((77,h-20),(103,h),(77,h+20))
    elif i==18:
        line((27,160),(27,140),(53,123),(83,80),(175,80),(204,126),(229,137),(229,169),(30,169),(27,160))
        dot(66,173,20);dot(195,173,20)
        ring(132,135,33,16,294,8);line((131,83),(153,105),(128,116),n=8)
    elif i==19:
        box(31,60,225,199,8,12);rays(86,175)
    elif i in (20,21,22):
        for y in (70,189):
            for x in (43,207):box(x-13,y-30,x+13,y+30,8,9)
            line((56,y),(191,y),n=8)
            dot(128,y,15)
        line((128,69),(128,190),n=8)
        if i==21:box(116,117,140,141,3,7)
        if i==22:line((62,190),(194,62))
    elif i==23:
        line((57,183),(71,88),(91,75),(165,75),(185,88),(199,183),(57,183))
        line((25,204),(231,204),n=17)
        for j in range(7):spoke(72,101,pi+pi*j/6,128,114)
    elif i in (24,25):
        ring(143,128,70,-90,90,10)
        line((143,57),(130,90),(128,162),(143,199),n=10)
        for t in range(4):line((30,79+t*33+(25 if i==24 else 0)),(100,79+t*33),n=10)
    elif i==26:
        line((125,31),(232,210),(24,210),(125,31),n=16)
        line((125,83),(180,181),(73,181),(125,83),n=8)
    elif i in (27,28):
        box(26,64,200,163,6,12);dot(169,185,18,11);dot(118,185,18,11)
        line((47,150),(45,201),(67,201),n=8)
        if i==28:line((56,42),(206,206),n=14)
    elif i==29:
        line((33,56),(190,56),(198,182),(64,141),(33,56),n=12)
        line((37,194),(212,194));dot(185,196,22)
        box(69,145,86,191,4,8)
    elif i==30:
        ring(128,128,87,144,394,13)
        for j in range(7):spoke(63,80,(154+39*j)*pi/180)
        line((113,157),(171,79))
        dot(128,136,18)
    elif i==31:
        line((128,30),(128,128));ring(128,128,81,-65,246,14)
    elif i==32:
        line((36,161),(38,100),(66,70),(190,70),(218,100),(220,161),(36,161))
        dot(74,126,20,7);dot(182,126,20,7)
        for s in (65,181):
            line(*[(s+12*sin(k*.15),165+k) for k in range(0,64,2)],n=8)
    elif i==33:
        line((30,179),(191,179),(165,157),(181,119),(181,79),(150,71),(125,87),(125,116),(151,153),(170,178),(112,180),(91,150),(114,128),(113,96),(92,77),(64,77),(42,92),(43,122),(75,158),(55,178))
    elif i==34:
        box(71,36,185,223,13,10);line((99,127),(157,127));line((128,99),(128,155));line((99,178),(158,178))
    elif i==35:
        for k in range(3):
            line((40,98+k*40),(102,98+k*40))
        dot(166,135,56,11);line((166,102),(166,164));line((137,134),(195,134))
    elif i==36:
        ring(116,115,55,0,360,9)
        for j in range(12):spoke(63,87,j*pi/6,116,115)
        line((52,221),(139,221),(190,176),(224,176))
    elif i==37:
        box(52,43,203,213,22,10);line((57,73),(194,73))
        line((111,194),(145,194),n=9)
    elif i==38:
        line((52,57),(199,57),(199,166),(52,166),(52,57))
        line((93,218),(127,177),(160,218),(93,218))
    elif i==39:
        box(57,42,199,211,12,10)
        for x in (88,121,154):line((x,160),(x,162),n=14)
    else:
        items=['VOL','SQ','RF','MIC','GAIN','DIM','TX','RX','CH','BAND','AM','FM','CB','DX','LOC','NB','MAX','AC','AUTO','DEF','OFF','ON','ECO','12V']
        text(items[i-40],min(98,344//len(items[i-40])))
    sheet.paste(img,((i%8)*256,(i//8)*256))
out=root/'telltale.png'
sheet.save(out)
mipmap(out,True)
