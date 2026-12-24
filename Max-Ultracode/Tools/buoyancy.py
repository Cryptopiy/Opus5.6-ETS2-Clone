"""An original periodic volume of afternoon orographic cumuli.
Cross sections are in world metres. Successive scales of condensation grow
on the shoulders of the warm air column. Include direct transmittance for
three actual sun elevations, then project the same optical depth onto land.
No image source or library assets.
"""
import numpy as np
from pathlib import Path
from scipy.ndimage import gaussian_filter, distance_transform_edt, zoom
import math
from time import perf_counter
t0=perf_counter()
W,H=384,96
span=10800.
height=2256.
dx,dy=span/W,height/H
shape=(H,W,W)
rng=np.random.default_rng(11639)
out=Path('Source/Textures')
p=out/'cumulus.dat'
sun_angles=[7,27,48]
def ramp(lo,hi,x):
    w=np.clip((x-lo)/(hi-lo),0.,1.)
    return w*w*(3.-2*w)
def stamp(a,x,y,z,r,ry,rz):
    # Bounds given in metres relative to the bottom of the layer.
    ix=np.arange(math.floor((x-r*1.35)/dx),math.ceil((x+r*1.35)/dx))
    iz=np.arange(math.floor((z-rz*1.35)/dx),math.ceil((z+rz*1.35)/dx))
    iy=np.arange(max(0,math.floor((y-1.35*ry)/dy)),min(H,math.ceil((y+1.35*ry)/dy)))
    if len(iy)==0:return
    qy=(((iy.astype('f')+.5)*dy-y)/ry)**2
    qx=(((ix.astype('f')+.5)*dx-x)/r)**2
    qz=(((iz.astype('f')+.5)*dx-z)/rz)**2
    index=np.ix_(iy,iz%W,ix%W)
    v=a[index]
    f=qx[None,None,:]+qz[None,:,None]+qy[:,None,None]
    d=(1.-np.sqrt(f))*math.sqrt(r*ry)
    d=np.where(f<1.76,d,-2000.)
    # Smooth merging of intersecting parcels.
    k=max(4.,r*.216)
    a[index]=np.maximum(d,v)+np.maximum(k-np.abs(d-v),0.)**2*.25/k
def build():
    field=np.full(shape,-1400.,'f')
    u=rng.uniform
    def flower(x,y,z,r,up,across,depth):
        stamp(field,x,y,z,r,up,across)
        if depth<=0 or r<67:return
        m=7 if depth==2 else 4
        for i in range(m):
            a=u(-.42,.42)+2*math.pi*i/m
            b=u(-.32,1.28) if i else u(1.34,1.55)
            r1=r*u(.29,.62)
            sx=x+math.cos(a)*math.cos(b)*r*u(.643,1.095)
            sy=y+math.sin(b)*up*u(.69,1.037)
            sz=z+math.sin(a)*math.cos(b)*across*u(.65,1.043)
            flower(sx,sy,sz,r1,r1*u(.69,1.34),r1*u(.81,1.29),depth-1)
    for k in range(78):
        x,z=u(0,span,2)
        r=u(108,376) if k>11 else u(350,628)
        h=r*(u(.36,1.051) if k>11 else u(.66,1.26))
        y=105+h*.48
        # The denser underside is stretched along the prevailing wind.
        for j in range(5 if k<12 else rng.integers(1,4)):
            f=1 if not j else u(.483,.84)
            x1=x+r*u(-1.67,1.64) if j else x
            z1=z+r*u(-1.,1.) if j else z
            flower(x1,87+h*f*u(.53,.87),z1,r*f*1.178,h*f,r*f*u(.73,1.115),2)
    print('raw water',np.mean(field>0),np.mean(field.max(axis=0)>0),perf_counter()-t0,flush=True)
    # Fully tiling, ragged, undulating edges and a flatter lifted condensation level.
    y=(np.arange(H,dtype='f')+.5)*dy
    floor=np.zeros((W,W),'f')
    for s,w in [(28,39),(9,20),(4,9),(1,4)]:
        f=gaussian_filter(rng.standard_normal(floor.shape,dtype='f'),s,mode='wrap')
        floor+=f*(w/f.std())
    floor=167+np.clip(floor,-103,130)
    for s,w in [(5.,58.),(2.6,31.),(1.28,24.),(.68,14.),(0,8)]:
        f=gaussian_filter(rng.standard_normal(shape,dtype='f'),s,mode='wrap')
        f/=f.std()
        field+=w*(.74*f-.563*(np.abs(f)-.7979))
    field=np.minimum(field,(y[:,None,None]-floor[None,:,:])*.67)
    field=np.minimum(field,2172-y[:,None,None])
    rho=ramp(-36.,110.,field).astype('f')
    print('liquid coverage',np.mean(rho>.3),np.mean(rho.max(axis=0)>.3),perf_counter()-t0,flush=True)
    return rho
def slide(plane,dx):
    n=math.floor(dx)
    f=dx-n
    return (1.-f)*np.roll(plane,-n,axis=1)+f*np.roll(plane,-n-1,axis=1)
def transport(rho,angle):
    s,c=math.sin(math.radians(angle)),math.cos(math.radians(angle))
    shift=dy*c/(s*dx)
    tau=np.zeros_like(rho[0])
    light=np.empty_like(rho)
    for i in reversed(range(H)):
        slab=rho[i]*dy/s
        if angle<10:
            fwd=slide(rho[i],shift*.32)
            rev=slide(rho[i],-shift*.32)
            l1=slab*.216+fwd*(.284*dy/s)
            l2=slab*.216+rev*(.284*dy/s)
        else:
            l1=l2=.5*slab
        hit=tau+l1
        # Fit half-space multiple scattering and the direct term. A soft lobe
        # from above gives definition to turrets and to optically thick cores.
        a=np.exp(-hit*.0092)
        wide=np.exp(-gaussian_filter(hit,2.4,mode='wrap')*.0051)
        light[i]=a*.749+wide*.251
        tau=slide(hit+l2,shift)
    # Registered at the bottom face of the slab. Projection is evaluated in the renderer.
    foot=slide(tau,-shift*.5)
    umbra=1.-np.exp(-foot*.0085)
    return light, .74*gaussian_filter(umbra,2.71,mode='wrap')+.26*gaussian_filter(umbra,6.41,mode='wrap')
rho=build()
rgba=np.zeros(shape+(4,),dtype='u1')
coarse=rho.reshape(H//2,2,W//2,2,W//2,2).max(axis=(1,3,5))
pad=27
coarse=np.pad(coarse,((0,0),(pad,pad),(pad,pad)),mode='wrap')
sdf=distance_transform_edt(coarse<.006,sampling=[dy*2,dx*2,dx*2]).astype('f')
sdf=zoom(sdf[:,pad:-pad,pad:-pad],2,order=1,grid_mode=True,mode='nearest')
# Sixty-four codes below zero store distance so we can traverse empty sky quickly.
clear=np.clip((sdf-39)/1390.,0.,1.)
rgba[...,0]=np.clip(np.round(64.+rho*191.-clear*64),0,255).astype('u1')
for i,angle in enumerate(sun_angles):
    lum,shadow=transport(rho,angle)
    print(angle,shadow.mean(),perf_counter()-t0,flush=True)
    rgba[...,1+i]=np.round(lum*255).astype('u1')
    rgba[0,...,1+i]=np.round(shadow*255).astype('u1')
p.write_bytes(rgba.tobytes())
print(p,p.stat().st_size,perf_counter()-t0)
