"""Карта поля fl_feld: общее состояние луга для земли, травинок и расстановки.  1024 пикселя = 204,8 м, стыкуется.

R сухость, G рост (кочки, проплешины), B пятна цветов и видов, A мелкая рябь.
"""
import numpy as np
from sprites import *
from scipy.ndimage import gaussian_filter
N=1024;r=np.random.default_rng(7102)
def f(px,ax=None):
    v=gaussian_filter(r.normal(size=(N,N)),ax or px,mode='wrap');return v/v.std()
def lay(*a):
    v=sum(k*f(p) for p,k in a);return v/v.std()
macro=lay((46,1.),(19,.75));meso=lay((9,1.),(4.4,.75))
tuss=lay((2.7,1.),(1.5,.6));fine=f(.9)
dry=.62*macro+.44*meso+.30*tuss+.12*fine;dry/=dry.std()
grow=.50*lay((30,1.),(12,.8))+.46*meso*.4+.80*tuss+.30*fine;grow/=grow.std()
kinds=.75*lay((24,1.),(10,.9))+.45*lay((4,1.),(2,.5));kinds/=kinds.std()
rip=.75*fine+.55*f(1.8);rip/=rip.std()
a=np.stack([.5+.185*dry,.5+.185*grow,.5+.185*kinds,.5+.17*rip],-1)
im=Image.fromarray((np.clip(a,0,1)*255+.5).astype('uint8'),'RGBA');im.save(tex/'fl_feld.png');print(im.size,a.mean((0,1)),a.std((0,1)))
