"""High frequency relief for the ridges of the fictional pass.
Source elevation model © swisstopo, swissALTI3D at 2 m. Store
linear elevation in RG for horizon searches and horizontal components
of the unit normal in BA. Reprojection into each chain is done at runtime.
"""
from pathlib import Path
import cv2 as cv
import numpy as np
cv.setNumThreads(2)
N=2400
for name,out in [('oberland','mountain'),('glarus','glarus'),('alpstein','alpstein'),('mischabel','mischabel')]:
    a=np.load(Path('Resources',name,'alti.npy'),mmap_mode='r')
    assert a.shape==(6000,6000)
    z=cv.resize(a,(N,N),interpolation=cv.INTER_AREA)
    h=np.minimum(65535,np.maximum(0,np.rint(z*14.))).astype('u2')
    q=np.zeros((N,N,4),'u1')
    q[...,0]=h//256;q[...,1]=h%256
    v,u=np.gradient(z,12000./N)
    inv=-127.5/np.sqrt(1+u*u+v*v)
    q[...,2]=np.round(127.5+inv*u)
    q[...,3]=np.round(127.5+inv*v)
    path=Path('Source','Textures',out+'_slope.dat')
    q.tofile(path)
    print(path,z.min(),z.max(),path.stat().st_size,flush=True)
