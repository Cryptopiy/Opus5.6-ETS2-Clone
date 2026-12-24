"""Лист рисунков задних фонарей: python tools/cars_lamps.py -> game/data/car_lamp.png (4x4 клетки по 512x256)
r габаритный световод, g стоп-сигнал, b поворотник, a задний ход. Рисунок задан в метрах развёртки кормы, клетка растянута по прямоугольнику фонаря."""
import sys
from pathlib import Path
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'tools'))
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from cars_kit import ring,sd,segd,ss,curve
W,H=512,256
def tile(tl,poly,rad):
    u0,u1,y0,y1=tl['box'];k=2;X,Y=np.meshgrid(u0+(np.arange(W*k)+.5)/(W*k)*(u1-u0),y1-(np.arange(H*k)+.5)/(H*k)*(y1-y0));q=np.stack([X.ravel(),Y.ravel()],1);D=sd(q,ring(poly,rad)).reshape(X.shape);out=np.zeros((H*k,W*k,4),np.float32)
    px=(y1-y0)/(H*k)
    for a in tl['art']:
        ch='rgba'.index(a[0]);kd=a[1]
        if kd=='in':d=np.abs(D+a[2])-a[3]*.5                      # контур с отступом
        elif kd=='line':P=curve(a[2],8) if len(a)>4 and a[4] else np.array(a[2],float);d=segd(q,P,False).reshape(X.shape)-a[3]*.5
        elif kd=='poly':d=sd(q,ring(a[2],a[3] if len(a)>3 else .006)).reshape(X.shape)
        elif kd=='dots':                                          # ряд светодиодов
            (p0,p1,n,r)=a[2:6];t=np.clip(((q-p0)@(np.array(p1)-p0))/((np.array(p1)-p0)**2).sum(),0,1);i=np.round(t*(n-1))/(n-1);c=np.array(p0)+(np.array(p1)-p0)*i[:,None];d=(np.maximum(np.abs(q-c)[:,0]*.8,np.abs(q-c)[:,1])).reshape(X.shape)-r
        elif kd=='hatch':                                         # наклонные штрихи внутри контура
            g=(X*np.cos(a[2])+Y*np.sin(a[2]))/a[3];d=(np.abs(g-np.round(g))-a[4])*a[3];d=np.maximum(d,sd(q,ring(a[5],.006)).reshape(X.shape))
        d=np.maximum(d,D+a[-1]['pad'] if isinstance(a[-1],dict) else D+.006);m=ss(px,-px,d);out[...,ch]=np.maximum(out[...,ch],m)
    for c in range(4):
        m=out[...,c];b=gaussian_filter(m,(.010/px,.010/((u1-u0)/(W*k))));out[...,c]=np.maximum(m,np.clip(b*.55,0,.44))
    return out.reshape(H,k,W,k,4).mean((1,3))
if __name__=='__main__':
    from cars_specs import S,TAIL
    im=np.zeros((H*4,W*4,4),np.float32)
    for n,o in S.items():
        p=[q for q in o['rear_regions'] if q[0]==TAIL][0];i=o['tail']['tile'];im[i//4*H:i//4*H+H,i%4*W:i%4*W+W]=tile(o['tail'],p[1],p[2] if len(p)>2 else .015)
    im=np.clip(im*255,0,255).astype(np.uint8);im[...,3]=np.maximum(im[...,3],1) # альфа не нулевая, чтобы цвет не терялся при сжатии
    Image.fromarray(im,'RGBA').save(root/'game/data/car_lamp.png');v=np.clip(im[...,:3].astype(int)+im[...,3:]//2,0,255).astype(np.uint8);Image.fromarray(v).save('./lamps.png')
