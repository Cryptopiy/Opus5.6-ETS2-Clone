"""Drainage, contractor seams, shallow wheel channels and radial coordinates
of individual impacts on the surface film. All fields are periodic."""
import cv2 as cv
import numpy as np
from pathlib import Path
from scipy.spatial import cKDTree
cv.setNumThreads(2)
out=Path('Source','Textures')
rng=np.random.default_rng(74411)
W,H=1536,4800
def level(sx,sy):
    w=max(4,round(16/sx))
    h=max(4,round(50/sy))
    a=rng.standard_normal((h,w),dtype='f')
    u,v=np.meshgrid(np.arange(W,dtype='f')*(w/W),np.arange(H,dtype='f')*(h/H))
    b=cv.remap(a,u,v,cv.INTER_CUBIC,borderMode=cv.BORDER_WRAP)
    return (b-b.mean())/b.std()
def fbm(*pairs):
    result=np.zeros((H,W),'f')
    for wx,wy,amount in pairs:result+=amount*level(wx,wy)
    return result/result.std()
soft=fbm((2.25,4.2,.71),(1.2,2.1,1.),(.647,.748,.78),(.279,.387,.52),(.119,.228,.361),(.052,.109,.21),(.029,.05,.19),(.011,.013,.112))
grain=fbm((.017,.041,1.),(.062,.102,.63),(.15,.202,.64),(.11,.561,.64),(.447,1.14,.79))
strips=fbm((.265,8.48,.55),(.19,4.09,.92),(.137,7.77,.57),(.082,3.98,.49),(.036,2.11,.26),(.018,.39,.2))
sags=fbm((.123,.192,.76),(.215,.173,.57),(.473,.285,.88),(1.058,.823,.72),(.097,.061,.41),(.041,.032,.24),(.023,.026,.26))
material=np.stack([.511+.178*soft,.508+.182*strips,.5+.18*grain,.49+.174*sags],axis=2)
path=out/'soak.dat'
np.round(np.clip(material,0.,1.)*255.).astype('u1').tofile(path)
print(path,path.stat().st_size)
# RG encode a vector from the nearest impact. Phase and size are floor-stable
# and individual speckle is integrated with a second world-space layer.
N=768
uv=np.indices((N,N),dtype='f').transpose(1,2,0)[...,::-1]/N
centres=rng.uniform(0.,1.,(941,2))
d,idx=cKDTree(centres,boxsize=1.).query(uv,k=1,workers=2)
delta=(uv-centres[idx]+.5)%1.-.5
spot=np.clip(.5+delta*10.,0.,1.)
values=np.concatenate([spot,rng.random(centres.shape)[idx]],axis=2)
path=out/'dimple.dat'
np.round(values*255.).astype('u1').tofile(path)
print(path,path.stat().st_size)
