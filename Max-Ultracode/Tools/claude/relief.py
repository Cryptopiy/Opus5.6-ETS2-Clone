"""Рельеф из снимка скалы: нормаль (RG) и высота (B) из светотени самой текстуры.

python Tools/claude/relief.py strata.png rk_strata_nr.png [сила]
Верхние грани на снимке светлее, трещины тёмные. Высота получается интегралом светлоты сверху вниз
(линейная форма из светотени) плюс глубина трещин. Плитка бесшовная, расчёт в частотной области.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[2]/'Source/Textures'
src,dst=sys.argv[1],sys.argv[2];force=float(sys.argv[3]) if len(sys.argv)>3 else 1.
im=np.asarray(Image.open(root/src).convert('RGB')).astype(np.float32)/255
g=(im**2.2)@np.array([.25,.65,.10],np.float32)
h,w=g.shape
fy=np.fft.fftfreq(h)[:,None];fx=np.fft.fftfreq(w)[None,:];r=np.hypot(fx,fy)
def low(a,s):return np.fft.ifft2(np.fft.fft2(a)*np.exp(-2*(np.pi*r*s)**2)).real
l=np.log(np.maximum(g,.002));l-=low(l,150)
l=np.clip(l/l.std(),-2.6,2.6)
# Интеграл по вертикали с подавлением самых длинных волн
# и длинных вертикальных полос: вклад волны слабеет, когда светлота меняется поперёк света
F=np.fft.fft2(low(l,1.6));k=2j*np.pi*fy
H=np.fft.ifft2(F*np.conj(k)/((2*np.pi*r)**2+(2*np.pi/300)**2)*(1-np.exp(-(r*w/3.)**2))).real
H=-H/np.std(H)                       # светлая грань поднимается навстречу небу
C=-np.clip(-low(l,1.6)-.75,0,2);C=low(C,2.2);C/=np.std(C)          # трещины
D=low(l,.8)-low(l,5);D/=np.std(D)                                   # мелкая фактура
z=H*9+C*3.4+D*.42
dy,dx=[np.fft.ifft2(np.fft.fft2(z)*2j*np.pi*f).real for f in (fy,fx)]
n=np.stack([-dx*force,-dy*force,np.ones_like(z)],-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
b=np.clip((z-np.percentile(z,1))/(np.percentile(z,99)-np.percentile(z,1)),0,1)
print('наклон: среднее %.2f, 95 %% %.2f'%(np.degrees(np.arccos(n[...,2])).mean(),np.percentile(np.degrees(np.arccos(n[...,2])),95)))
out=np.stack([n[...,0]*.5+.5,n[...,1]*.5+.5,b],-1)
Image.fromarray((out*255+.5).astype(np.uint8)).save(root/dst)
s=(root/'quartz_nr.png.import').read_text(encoding='utf-8')
keep=[x for x in s.splitlines() if not x.startswith(('uid=','path.','dest_files'))]
if not (root/(dst+'.import')).exists():(root/(dst+'.import')).write_text('\n'.join(keep).replace('quartz_nr.png',dst)+'\n',encoding='utf-8',newline='\n')
# освещённый предпросмотр
d=np.array([-.45,-.55,.70]);d/=np.linalg.norm(d)
s=np.clip((n*d).sum(-1),0,1)
Image.fromarray((np.concatenate([im,np.repeat(s[...,None],3,-1),np.clip(im*(.35+1.3*s[...,None]),0,1)],1)*255).astype(np.uint8)).save(Path(__file__).resolve().parents[2]/'Temp/claude/_relief.jpg',quality=90)
