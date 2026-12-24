"""Height of the lettering on the cured sidewall. Units in mm."""
import math
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from transport import font,save
from functools import lru_cache

N=2048
C=N//2
R=C/539.
font=lru_cache(None)(font)
def plate(label,size,load,designation,position,code):
    image=Image.new('L',(N,N),39)
    draw=ImageDraw.Draw(image)
    def ring(r,val=102,width=1.6):
        a=R*r
        draw.ellipse((C-a,C-a,C+a,C+a),outline=val,width=round(width*R))
    def point(r,a):
        return C+R*r*math.sin(a),C-R*r*math.cos(a)
    def stripe(a,b,count,tilt,ink,w=1):
        for i in range(count):
            angle=math.tau*i/count
            draw.line([point(a,angle),point(b,angle+tilt)],ink,w)
    def arc(word,d,h,r,val=205,cond=1.,bold=True):
        f=font(round(h*R),bold)
        advances=[f.getlength(ch)*cond for ch in word]
        theta=math.radians(d)-sum(advances)*.5/(r*R)
        for ch,dx in zip(word,advances):
            a=theta+.5*dx/(r*R)
            theta+=dx/(r*R)
            if ch==' ':continue
            u,v=point(r,a)
            tile=Image.new("L",(216,216))
            ImageDraw.Draw(tile).text((108,108),ch,255,font=f,anchor="mm")
            part=tile.rotate(-math.degrees(a),Image.Resampling.BICUBIC)
            image.paste(val,(int(u-108),int(v-108)),part)
    for r in (306,313,316,323,329,339,348,357,367,370,392,394,395,448,452,458,464,469,471,475,482,486):
        ring(r,82 if r%2 else 120,.94 if r%2 else 1.69)
    for r in range(332,368,3):ring(r,77,.61)
    for r in range(372,392,2):ring(r,69,.55)
    stripe(398,447,1086,.021,87,2)
    stripe(454,461,616,.004,103,2)
    stripe(476,483,380,.016,89,2)
    stripe(487,496,321,.012,91,2)
    for a in range(0,360,90):
        arc('KAMM WERKE   /   STEEL CORD   /   HIGHWAY   /   '+code,a,8.82,322,135)
    for d in (0,180):
        arc(label,d,57,422,238,1.076)
        arc(size,d,29,381,215,1.05)
        for i in (-1,1):
            a=math.radians(d+33.6*i)
            draw.polygon([point(441,a), point(409,a),point(409,a+.031*i)],186)
            draw.line([point(428,a+.023*i),point(409,a+.041*i)],155,4)
        arc(load+'   '+designation,d+49,17,416,164)
        arc('R E G R O O V A B L E',d+50,12.4,435,165)
        arc('ALL STEEL',d+83,23,428,197)
        arc('TUBELESS',d+83,18.3,404,166)
        arc('960 kPa   139 PSI      MAX LOAD',d+111,11.3,422,167)
        arc('K W  4 2    '+position,d+136,18.7,422,187)
        arc('RADIAL • '+designation+'   M+S    26',d+116,13,381,161)
        arc('LONG DISTANCE   '+code,d+68,14,381,167)
        arc('SINGLE     DUAL    '+load,d+45,10,353,140)
        for j in range(6):
            a=math.radians(d+146-j*1.5)
            draw.line([point(363,a),point(374,a-.019)],139,4)
    for j in range(28):
        x,y=point(469.5,j*math.tau/28)
        draw.ellipse((x-4,y-4,x+4,y+4),142)
    return image.filter(ImageFilter.GaussianBlur(radius=.557))

if __name__=="__main__":
    save(Image.merge("RGB",(
        plate("KAMM 315","315 / 80 R22.5","156/150 L","M+S","STEER","BA 24"),
        plate("KAMM 315","315 / 80 R22.5","156/150 L","M+S","DRIVE","BD 46"),
        plate("KAMM 385","385 / 65 R22.5","160 K","M+S","TRAIL","BT 17")
    )),"sidewall")
