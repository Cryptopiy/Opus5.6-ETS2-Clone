"""Print a cartographic height plate and its style channels. Metre coordinates,
x to the east and z south. Never touches other sources. The runtime projects a
separate live topographic mesh for the satnav, with the route drawn on top."""
from pathlib import Path
import numpy as np
from scipy import ndimage as ndi
import cv2 as cv
import struct
import os

cv.setNumThreads(3)
root=Path(__file__).resolve().parents[1]
src=root/'Temp'
tex=root/'Source'/'Textures'
n=4096
step=3.
half=n*.5*step
def blur(a,r):
    return cv.GaussianBlur(a,(0,0),r)
def sat(v,a=0.,b=1.):
    return np.clip((v-a)/(b-a),0,1)
def shore(name):
    """Reuse the two in-game terrains adapted from Kartverket survey heights."""
    file=tex/(name+'.dat')
    with open(file,'rb') as f:
        w,h,unit,x0,y0=struct.unpack('<iifff',f.read(20))
        ht=np.fromfile(f,'<u2',w*h).reshape(h,w).astype('f')/64-64
        trees=np.fromfile(f,'u1',w*h).reshape(h,w).astype('f')/255.
    z,x=np.mgrid[0:960,0:n].astype('f')
    z=z*step-half+5980+step*.5
    x=x*step-half+1170+step*.5
    a,b=.851,.525
    norm=(a*a+b*b)**.5
    u=((-a*x+b*z)/norm-x0)/unit
    v=((-b*x-a*z)/norm-y0)/unit
    return (cv.remap(ht,u,v,cv.INTER_LINEAR,borderMode=cv.BORDER_CONSTANT,borderValue=-50.),
        cv.remap(trees,u,v,cv.INTER_LINEAR))

def build():
    raw=np.fromfile(src/'soundings.bin',dtype='<f4').reshape(-1,10)
    i=np.floor(raw[:,0]/step+.5*n).astype('i')
    j=np.floor(raw[:,1]/step+.5*n).astype('i')
    valid=(i>=0)&(j>=0)&(i<n)&(j<n)
    key=j[valid]*n+i[valid]
    raw=raw[valid]
    print('Terrain samples',raw.shape,flush=True)
    def bins(v):
        return np.bincount(key,weights=v,minlength=n*n).astype('f').reshape(n,n)
    # The closest section has priority when successive cross-sections overlap.
    w=1/(1+(raw[:,7]/180.)**2)
    hit=bins(w)
    distance,indices=ndi.distance_transform_edt(hit==0,return_indices=True)
    indices=indices.astype('i')
    distance=distance.astype('f')
    floor=np.where(hit>0,hit,1.)
    def field(id,spread=1.):
        observed=bins(raw[:,id]*w)/floor
        estimate=observed[tuple(indices)]
        values=blur(estimate,spread)
        if spread>0.8:
            values+=sat(np.abs(estimate),24,353)*.64*(blur(values,2)-values)
        return values
    height=field(2,.76)
    forest=field(3,1.12)
    crop=field(4,1.12)
    dry=field(5,.9)
    valley=field(6,1.44)
    across=field(7,1.22)
    width=field(9,.8)
    # Bypass linear interpolation of distances across the cut of the loop.
    station=raw[:,8]
    small=np.full((n*n,),30000,'f')
    np.minimum.at(small,key,station)
    s=small.reshape(n,n)[tuple(indices)]
    # Blend back into the much wider common overview rather than extending a
    # radial marker indefinitely. No jumps at the sampling strips.
    import cartograph
    broad,wood,reach=cartograph.survey()
    def regional(q):
        return cv.resize(q[307:2765,307:2765],(n,n),interpolation=cv.INTER_CUBIC)
    turn=blur(sat(distance,3.,53.),5.)
    height+=turn*(regional(broad)-height)
    forest+=turn*(regional(wood)-forest)
    across+=turn*(np.where(across<0,-1.,1.)*regional(reach)-across)
    rows=np.arange(n,dtype='f')[:,None]*step-half
    for name in ['kyst','headland']:
        ht,stand=shore(name)
        valid=ht>height[:960]
        height[:960][valid]=ht[valid]
        forest[:960][valid]=stand[valid]
    sea=(height<.22)&((rows<-3031)|((s>6370)&(s<16543)))
    channel=np.zeros_like(height,'u1')
    import re
    springs=(root/'Source'/'World'/'Kesselbach.cs').read_text(encoding='utf-8').split('public const float Tarn')[0]
    points=[]
    for east,elev,south,widthf in re.findall(r'new\((\d+),(\d+),(-?\d+),([.\d]+)f\)',springs):
        point=(round(float(east)/step+n/2),round(float(south)/step+n/2))
        if points:cv.line(channel,points[-1],point,255,round(float(widthf)*.71),cv.LINE_AA)
        points.append(point)
    coast=np.s_[1400:1600,3200:3350]
    channel[coast][height[coast]<33.24]=255
    spans=np.fromfile(tex/'linden.dat','<f4',offset=5632*(4096+8)).reshape(-1,4)
    good=(s>24600)&(s<26000)
    off,cs,e,r=spans[np.int32(np.clip((s[good]-24600)*2,0,2800))].T
    stream=np.abs((across[good]-off)*cs)
    channel[good]=np.uint8(255*sat(stream-r,1,-1))
    wet=blur(np.maximum(sea.astype('f'),channel.astype('f')/255),.64)
    # Preserve the measured shape of the smaller rivers, and clear the approaches.
    width=np.clip(width,3.8,19.)
    peak=np.maximum(0,height)
    fields=dict(height=height,forest=forest,dry=dry,valley=valley,crop=crop,across=across,width=width,
        station=s,wet=wet)
    print('Write contours',peak.min(),peak.max(),flush=True)
    for key,v in fields.items():
        np.save(src/('map_'+key+'.npy'),v.astype('f'))
    cv.imwrite(str(src/'mapvalley.jpg'),np.uint8(np.clip(peak*.5+wet*200,0,255))[::3,::3])
    # Store half-floats as little-endian bytes. The game loads this as R16F.
    blur(peak,.64).astype('<f2').tofile(tex/'plate.dat')
    print('Plates ready',flush=True)
if __name__=='__main__':build()
