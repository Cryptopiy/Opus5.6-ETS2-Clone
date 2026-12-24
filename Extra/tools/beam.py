"""Маска ближнего света game/data/beam.png: светотеневая граница с подъёмом вправо."""
from pathlib import Path
from PIL import Image
import numpy as np
S=512;Y,X=np.mgrid[0:S,0:S];x=(X-S/2)/(S/2);y=(Y-S/2)/(S/2)
cut=-.02-np.clip(x,0,1)*.16;below=1/(1+np.exp(-(y-cut)*55))
hot=np.exp(-((x*1.2)**2/.10+((y-.10)**2)/.030))+np.exp(-((x*.9)**2/.45+((y-.26)**2)/.09))*.42
im=np.clip(hot*below+.012,0,1)*np.clip((1-np.hypot(x,y))/.25,0,1)*(1+.05*np.sin(x*70)*np.exp(-(y-.2)**2*20))
a=(np.clip(im,0,1)**(1/2.2)*255).astype('u1')
Image.fromarray(np.dstack([a,a,(a*.97).astype('u1')])).save(Path(__file__).resolve().parents[1]/'game/data/beam.png')
