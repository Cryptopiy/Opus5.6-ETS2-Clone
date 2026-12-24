"""Процедурные карты фактуры салона: grain_n (галька пластика), weave_n (ткань), hide_n (кожа с мелкой складкой). RG нормаль, B высота."""
import numpy as np
from pathlib import Path
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
root=Path(__file__).resolve().parents[1]/'game/data';S=1024;rng=np.random.default_rng(3)
Y,X=np.mgrid[0:S,0:S]
def cells(n,jit=.8):
    g=np.arange(n)+.5;cx,cy=np.meshgrid(g,g);p=np.stack([cx+rng.uniform(-jit,jit,cx.shape)*.5,cy+rng.uniform(-jit,jit,cx.shape)*.5],-1).reshape(-1,2)/n*S
    q=np.concatenate([p+[i*S,j*S] for i in(-1,0,1) for j in(-1,0,1)]);d,_=cKDTree(q).query(np.stack([X.ravel(),Y.ravel()],1),k=2)
    return (d[:,1]-d[:,0]).reshape(S,S)*n/S
def out(h,k,name):
    h=(h-h.min())/(h.max()-h.min());gx=(np.roll(h,-1,1)-np.roll(h,1,1))*k;gy=(np.roll(h,-1,0)-np.roll(h,1,0))*k
    n=np.dstack([-gx,gy,np.ones_like(h)]);n/=np.linalg.norm(n,axis=2,keepdims=True)
    Image.fromarray((np.dstack([n[...,0]*.5+.5,n[...,1]*.5+.5,h])*255).clip(0,255).astype('u1')).save(root/(name+'.png'))
def blur(a,s):return nd.gaussian_filter(a,s,mode='wrap')
peb=np.clip(cells(72)*2.2,0,1)**.6;out(blur(peb,1.4)+.25*blur(rng.random((S,S)),1.2),7,'grain_n')
hide=np.clip(cells(58,1.)*1.9,0,1)**.5;w=blur(rng.standard_normal((S,S)),26);w/=np.abs(w).max();cre=np.exp(-np.abs(blur(rng.standard_normal((S,S)),(9,22)))*60)
out(blur(hide,2.0)+.5*w-.35*blur(cre,1.5),8,'hide_n')
f=96;u=X/S*f;v=Y/S*f;chk=((u.astype(int)+v.astype(int))%2)
we=np.where(chk,np.sin((u%1)*np.pi)*(.7+.3*np.cos((v%1-.5)*np.pi)),np.sin((v%1)*np.pi)*(.7+.3*np.cos((u%1-.5)*np.pi)))
out(blur(we,.8)+.35*blur(rng.random((S,S)),1.),9,'weave_n')
