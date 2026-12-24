"""Height and surface gradients of moulded lettering, common to cars in traffic."""
from PIL import Image, ImageDraw, ImageFilter
import math
import numpy as np
from transport import font, save

n=2048
r=n*.479
c=n/2
mask=Image.new("L",(n,n),67)
draw=ImageDraw.Draw(mask)
def ring(d,value,width):
    t=d*r
    draw.ellipse((c-t,c-t,c+t,c+t),outline=value,width=width)
def point(t,a):
    return c+r*t*math.sin(a), c-r*t*math.cos(a)
def word(text,deg,t,size,shade):
    f=font(size,True)
    spans=[f.getlength(ch) for ch in text]
    a=math.radians(deg)-sum(spans)/(r*t*2)
    for ch,dx in zip(text,spans):
        k=a+dx/(2*r*t)
        a+=dx/(r*t)
        if ch==' ': continue
        x,y=point(t,k)
        pic=Image.new("L",(132,132))
        ImageDraw.Draw(pic).text((66,66),ch,255,font=f,anchor="mm")
        pic=pic.rotate(-math.degrees(k),Image.Resampling.BICUBIC)
        mask.paste(shade,(round(x-66),round(y-66)),pic)
for j in range(84):
    a=math.tau*j/84
    draw.line([point(.929,a),point(.981,a+.0115),point(.999,a+.025)],29,6)
    draw.line([point(.927,a+.0043),point(.98,a+.0186),point(.999,a+.034)],132,3)
for j in range(980):
    a=math.tau*j/980
    draw.line([point(.813,a),point(.88,a+.017)],98,2)
    draw.line([point(.902,a),point(.916,a-.004)],114,2)
for j in range(715,795,4):ring(j/1000,93,1)
for d in [.724,.74,.772,.794,.803,.808,.879,.891,.899,.918,.924,.941]:
    ring(d,118,2)
for opposite in [0,180]:
    word(" KAMM  /  RUTHEN ",opposite,.847,58,214)
    word("R A D I A L     •     T U B E L E S S    •    R Z    7 9",opposite,.784,16,172)
    word("ROAD WEATHER",opposite+41,.843,39,190)
    word("SILICA  PLUS      2028",opposite+41,.789,18,151)
    word("EXTRA LOAD   •   STREIF",opposite+81,.831,21,166)
    word("MADE IN EUROPE",opposite+81,.859,22,171)
    word("M + S",opposite+105,.844,49,212)
    word("K W   •   T E S T E D",opposite+137,.849,28,187)
    word("OUTSIDE",opposite+114,.782,21,186)
    word("S T E E L  B E L T E D   R A D I A L     2 6 3 2 0",opposite+93,.751,15,164)
    for k in range(15):
        a=math.radians(opposite+49.36+k*.54)
        draw.line([point(.89,a),point(.927,a-.0053)],154,2)
    for sign in (-1,1):
        a=math.radians(opposite+sign*24)
        draw.polygon([point(.869,a),point(.82,a),point(.82,a+.031*sign)],158)
z=np.array(mask.filter(ImageFilter.GaussianBlur(radius=.76)),dtype=float)
gy,gx=np.gradient(z)
normal=np.stack((127.-1.39*gx,127.+1.39*gy,z),axis=-1).clip(0,255).astype('uint8')
save(Image.fromarray(normal),"prowl")
