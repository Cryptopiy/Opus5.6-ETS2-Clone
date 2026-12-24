"""Общие функции листвы Kammweg: спрайты, композитинг, процедурные листья и травинки.

Все картинки хранятся в памяти как float32 RGBA с предумноженной прозрачностью, цвет в sRGB 0..1.
"""
import numpy as np, cv2 as cv
from pathlib import Path
from PIL import Image
cv.setNumThreads(3)
root=Path(__file__).resolve().parents[2]
tex=root/'Source'/'Textures'

def load(name,folder=tex):
    a=np.asarray(Image.open(Path(folder)/name).convert('RGBA')).astype('float32')/255
    a=a.copy();a[...,:3]*=a[...,3:];return a
def quads(a,n=2,m=2):
    h,w=a.shape[0]//m,a.shape[1]//n
    return [a[j*h:(j+1)*h,i*w:(i+1)*w].copy() for j in range(m) for i in range(n)]
def save(path,a,mode='RGBA',bleed=True):
    a=a.copy();al=a[...,3:4]
    if bleed:
        # Протянуть цвет под прозрачные края, чтобы мип-уровни не темнели.
        c=a[...,:3].copy();w=al.copy()
        base=c.reshape(-1,3).sum(0)/max(1e-6,w.sum())
        acc=c.copy();aw=w.copy()
        for k in (3,9,27,81):
            bc=cv.blur(acc,(k,k));bw=cv.blur(aw,(k,k))
            if bw.ndim==2:bw=bw[...,None]
            miss=np.clip(1-aw*4,0,1)
            acc=acc+bc*miss*1.0;aw=aw+bw*miss*1.0
        rgb=np.where(aw>1e-4,acc/np.maximum(aw,1e-4),base)
        rgb=np.where(al>.02,a[...,:3]/np.maximum(al,1e-4),rgb)
    else:rgb=np.where(al>1e-4,a[...,:3]/np.maximum(al,1e-4),0)
    out=np.concatenate([rgb,al],-1)
    im=Image.fromarray((np.clip(out,0,1)*255+.5).astype('uint8'),'RGBA')
    if mode!='RGBA':im=im.convert(mode)
    im.save(path);print(Path(path).name,im.size,'покрытие %.3f'%float((al>.42).mean()))
def shrink(s,k):
    if k>=1:return s
    h,w=max(2,round(s.shape[0]*k)),max(2,round(s.shape[1]*k))
    return cv.resize(s,(w,h),interpolation=cv.INTER_AREA)
class Sprite:
    """Набор уменьшенных копий: берём ближайшую сверху, чтобы не было ряби."""
    def __init__(s,a):
        s.levels=[(1.,a)];k=1.
        while min(s.levels[-1][1].shape[:2])>10:
            k*=.7071;s.levels.append((k,shrink(a,k)))
        s.size=a.shape[1],a.shape[0]
    def pick(s,scale):
        best=s.levels[0]
        for l in s.levels:
            if l[0]>=scale*.92:best=l
        return best
def paste(dst,sprite,pos,scale,angle,pivot=(.5,1.),gain=1.,tint=(1,1,1),squash=1.,flip=False,wrap=False,opacity=1.):
    """pos — точка крепления на холсте в пикселях, pivot — доля спрайта, squash — сжатие поперёк (наклон листа)."""
    k,a=sprite.pick(scale);h,w=a.shape[:2];s=scale/k
    c,q=np.cos(angle),np.sin(angle)
    sx=s*squash*(-1 if flip else 1);sy=s
    M=np.array([[c*sx,-q*sy,0],[q*sx,c*sy,0]],'float32')
    px,py=pivot[0]*w,pivot[1]*h
    M[0,2]=pos[0]-(M[0,0]*px+M[0,1]*py);M[1,2]=pos[1]-(M[1,0]*px+M[1,1]*py)
    cor=np.array([[0,0,1],[w,0,1],[0,h,1],[w,h,1]],'float32')@M.T
    x0,y0=np.floor(cor.min(0)).astype(int)-1;x1,y1=np.ceil(cor.max(0)).astype(int)+2
    H,W=dst.shape[:2]
    if not wrap:
        if x1<=0 or y1<=0 or x0>=W or y0>=H:return
    bw,bh=x1-x0,y1-y0
    if bw<2 or bh<2 or bw>4096 or bh>4096:return
    M[0,2]-=x0;M[1,2]-=y0
    t=cv.warpAffine(a,M,(bw,bh),flags=cv.INTER_LINEAR,borderMode=cv.BORDER_CONSTANT,borderValue=(0,0,0,0))
    t=t*np.array([gain*tint[0],gain*tint[1],gain*tint[2],1],'float32')
    t[...,:3]=np.minimum(t[...,:3],t[...,3:]);t*=opacity
    if wrap:
        ys=np.arange(y0,y1)%H;xs=np.arange(x0,x1)%W
        back=dst[np.ix_(ys,xs)];dst[np.ix_(ys,xs)]=t+back*(1-t[...,3:])
        return
    sx0,sy0=max(0,-x0),max(0,-y0);ex,ey=min(bw,W-x0),min(bh,H-y0)
    if ex<=sx0 or ey<=sy0:return
    t=t[sy0:ey,sx0:ex];r=dst[y0+sy0:y0+ey,x0+sx0:x0+ex]
    r[:]=t+r*(1-t[...,3:])
def hexa(v):return np.array([(v>>16)&255,(v>>8)&255,v&255],'float32')/255
def mix(a,b,t):return a+(b-a)*t
def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)

# --- процедурные листья: контур в полярной форме, жилки, лёгкий перелом по центру ---
def leaf(kind,rng,size=192):
    """Лист в спрайте size×size, черешок внизу по центру, верх вверх."""
    S=size*2;im=np.zeros((S,S,4),'float32')
    t=np.linspace(0,1,90)
    if kind=='privet':w=.205*np.sin(np.pi*t**.82)**.92*(1-.12*t);L=.86
    elif kind=='box':w=.255*np.sin(np.pi*t**.9)**.72;L=.66
    elif kind=='hornbeam':
        w=.265*np.sin(np.pi*t**.74)**.86*(1-.10*t);w=w*(1+.045*np.abs(((t*17)%1)-.5)*2);L=.90
    elif kind=='beech':
        w=.285*np.sin(np.pi*t**.80)**.88;w=w*(1+.03*np.sin(t*44));L=.86
    elif kind=='linden':
        w=.40*np.sin(np.pi*t**.55)**.78*(1-.18*t);w=w*(1+.04*np.abs(((t*19)%1)-.5)*2);L=.84
    elif kind=='birch':
        w=.33*np.sin(np.pi*np.minimum(1,t**.52))**.95*(1-.22*t);w=w*(1+.075*np.abs(((t*13)%1)-.5)*2);L=.84
    elif kind=='oak':
        base=.29*np.sin(np.pi*t**1.16)**.8;w=base*(.70+.42*np.abs(np.sin(t*np.pi*4.6+.35)));L=.90
    else:raise ValueError(kind)
    y=S*(.97-.03-L*t*.97);cx=S*.5
    bend=S*.035*rng.uniform(-1,1)*np.sin(np.pi*t)
    left=np.stack([cx+bend-w*S*.98,y],1);right=np.stack([cx+bend+w*S*.98,y],1)
    mid=np.stack([cx+bend,y],1)
    green=np.array([.36,.47,.20]);dark=green*.80;light=green*1.16
    if kind=='box':green=np.array([.33,.44,.21]);dark=green*.78;light=green*1.2
    if kind=='birch':green=np.array([.42,.52,.18]);dark=green*.82;light=green*1.14
    for half,edge,col in ((0,left,dark),(1,right,light)):
        poly=np.concatenate([mid,edge[::-1]]).round().astype('int32')
        cv.fillPoly(im,[poly],(*col.tolist(),1.),cv.LINE_AA)
    n={'privet':5,'box':3,'hornbeam':11,'beech':7,'linden':6,'birch':6,'oak':5}[kind]
    for i in range(n):
        f=.12+.72*i/n;j=int(f*89);k=min(89,int((f+.16)*89))
        for e in (left,right):
            a=mid[j];b=mix(mid[k],e[k],.86)
            cv.line(im,tuple(int(v) for v in a),tuple(int(v) for v in b),(*(green*1.30).tolist(),1.),max(1,S//190),cv.LINE_AA)
            a2=mix(a,b,.5)+[0,S*.012];cv.line(im,tuple(int(v) for v in mix(a,b,.12)+[0,S*.014]),tuple(int(v) for v in b+[0,S*.012]),(*(green*.74).tolist(),1.),max(1,S//260),cv.LINE_AA)
    cv.polylines(im,[mid.round().astype('int32')],False,(*(green*1.5+.03).tolist(),1.),max(1,S//90),cv.LINE_AA)
    cv.line(im,(int(cx),int(S*.965)),(int(cx),int(S*.93)),(.38,.36,.18,1.),max(1,S//70),cv.LINE_AA)
    mask=np.zeros((S,S,4),'float32');out=np.concatenate([left,right[::-1]]).round().astype('int32')
    cv.fillPoly(mask,[out],(1,1,1,1),cv.LINE_AA)
    cv.line(mask,(int(cx),int(S*.985)),(int(cx),int(S*.90)),(1,1,1,1),max(1,S//70),cv.LINE_AA)
    a=np.clip(mask[...,3:],0,1);v=cv.GaussianBlur(rng.normal(size=(S,S)).astype('float32'),(0,0),S/26)
    v=v/v.std()*.055+1
    rgb=np.clip(im[...,:3]*v[...,None],0,1)
    im=np.concatenate([rgb*a,a],-1)
    return shrink(im,.5)
