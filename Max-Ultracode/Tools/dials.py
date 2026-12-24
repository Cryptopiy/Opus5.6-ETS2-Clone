"""Dial printer for the twelve movements. Angles start on the right, clockwise.
A physical needle, hub, crystal and trim rings are assembled in Cabin/Movements.cs.
"""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from functools import lru_cache
import numpy as np
from math import sin,cos,pi,radians
from prepare import mipmap
root=Path("Source/Textures")
unit=768
canvas=Image.new("RGB",(4*unit,3*unit),(12,13,16))
N=unit*2
@lru_cache(maxsize=20)
def face(size,weight=540):
    f=ImageFont.truetype("Source/Fonts/GolosText.ttf",size)
    f.set_variation_by_axes([weight])
    return f
def xy(angle,dist,x=0,y=0):
    a=radians(angle)
    return (N/2*(1+x+dist*cos(a)),N/2*(1+y+dist*sin(a)))
def scale(s):
    return int(round(N*.5*s))
xx=np.arange(N,dtype=np.float32)*2/N-1
radius=np.sqrt(xx[:,None]**2+xx[None,:]**2)
noise=np.random.default_rng(411).normal(0,1.55,(N,N)).astype(np.float32)
for slot in range(12):
    vintage=slot in [2,3] or slot>=6
    mini=slot>3
    rpm=slot in (1,2)
    hint=(89,79,67) if vintage else (108,113,119)
    ink=(251,178,65) if vintage else (234,241,245)
    faded=(210,138,62) if vintage else (172,196,209)
    red=(243,56,32)
    c=np.array([20,19,18] if vintage else [15,18,21],float)
    turn=radius*(391 if mini else 1071)
    grain=(noise+3.3*np.sin(turn)+np.where(radius<.68,0,2.4))
    body=np.clip(c[None,None,:]+grain[:,:,None],2,255)
    disc=Image.fromarray(np.uint8(body))
    d=ImageDraw.Draw(disc)
    def arc(r,start,end,width,col):
        d.arc([(scale(1-r),scale(1-r)),(scale(1+r),scale(1+r))],start,end,col,max(1,scale(width)))
    def label(t,p,h,col=ink,weight=540):
        d.text((p[0],p[1]-h*N*.018),t,col,anchor="mm",font=face(scale(h),weight))
    def path(seq,col=ink,w=.02):
        d.line([(scale(1+x),scale(1+y)) for x,y in seq],col,max(1,scale(w)),joint="curve")
    arc(.987,0,360,.013,(61,62,62))
    arc(.978,0,360,.006,(38,40,44))
    if not mini:
        start,sweep=(151,238) if vintage else (142,256)
        arcs=25 if rpm else 14
        cells=2 if rpm else 5
        freq=5 if rpm else 2
        arc(.941,start-1,start+sweep+1,.005,hint)
        arc(.495,0,360,.005,(27,28,30))
        arc(.338,0,360,.003,(32,31,34))
        if rpm:
            arc(.978,start+sweep*.40,start+sweep*.68,.023,(74,188,119) if not vintage else (209,173,54))
            arc(.956,start+sweep*.84,start+sweep,.045,red)
        else:
            arc(.966,start+sweep*89/140,start+sweep*91/140,.039,red)
        for k in range(arcs*cells+1):
            t=k/(arcs*cells)
            a=start+sweep*t
            numbered=k%(freq*cells)==0
            major=k%cells==0
            danger=rpm and t>.845
            size=.119 if numbered else .086 if major else .045
            width=.022 if numbered else .017 if major else .009
            if vintage:width*=1.23
            col=red if danger else ink if major else faded
            d.line([xy(a,.922),xy(a,.922-size)],col,width=scale(width))
            if numbered:
                val=k//cells*(1 if rpm else 10)
                label(str(val),xy(a,.675),.14 if vintage else .142,ink,567)
        text='×100 r/min' if rpm else 'km/h'
        label(text,xy(90 if vintage else -90,.297 if vintage else .314),.091,faded,527)
        if vintage:
            label('T 6 0 0' if rpm else 'K M   •   H',xy(90,.481),.055,hint,575)
    else:
        start,sweep=(155,230)
        names={4:('',['0','1/2','1'],10),5:('°C',['60','90','120'],12),
          6:('bar',['0','4','8'],8),7:('°C',['60','90','120'],12),8:('V',['18','25','32'],14),
          9:('bar  I',['0','6','12'],12),10:('bar  II',['0','6','12'],12),11:('',['0','1/2','1'],10)}
        metric,labels,count=names[slot]
        arc(.916,start-3,start+sweep+3,.017,hint)
        if slot in [4,6,9,10,11]:
            arc(.944,start,start+.11*sweep,.057,red)
        else:arc(.944,start+.89*sweep,start+sweep,.057,red)
        for i in range(count+1):
            phi=start+i*sweep/count
            major=i%(count//2)==0
            d.line([xy(phi,.903),xy(phi,.732 if major else .806)],ink if major else faded,width=scale(.034 if major else .021))
            if major:label(labels[i*2//count],xy(phi,.546),.237,ink,585)
        if slot in [4,11]:
            path([(-.186,.668),(-.186,.30),(.075,.30),(.075,.668)],ink,.041)
            path([(-.173,.48),(.066,.48)],ink,.055)
            path([(-.226,.665),(.123,.665)],ink,.042)
            path([(.061,.48),(.123,.48),(.166,.539),(.166,.626),(.225,.651),(.279,.626),(.279,.39),(.171,.28)],ink,.036)
        else:label(metric,xy(90,.504),.212,ink,535)
    canvas.paste(disc.resize((unit,unit),Image.Resampling.LANCZOS),(slot%4*unit,slot//4*unit))
out=root/"movements.png"
canvas.save(out,compress_level=4)
mipmap(out,True)
