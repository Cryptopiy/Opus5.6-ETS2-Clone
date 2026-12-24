"""Print a hill-shaded navigation plate using the road generator's world survey.
Rebuild with the in-engine -- atlas=.../Temp/topography.bin switch first.
X and Z are in metres, north towards -Z. World origin at centre of the plate.
"""
from pathlib import Path
import numpy as np
from scipy import ndimage
import cv2
from PIL import Image
from vignettes import accent,holdings

cv2.setNumThreads(3)
root=Path(__file__).resolve().parents[1]
src=root/'Temp'
out=root/'Source'/'Textures'
n=3072
width=15360.
scale=n/width
rng=np.random.default_rng(692133)

def smooth(a,r):
    return cv2.GaussianBlur(a,(0,0),r)

def noise(cells):
    u=rng.normal(size=(cells,cells)).astype('f')
    return cv2.resize(u,(n,n),interpolation=cv2.INTER_CUBIC)

def clamp(val,lo=0.,hi=1.):
    return np.clip((val-lo)/(hi-lo),0.,1.)

def survey():
    data=np.fromfile(src/'topography.bin',dtype='<f4').reshape(-1,5)
    x,z,y,forest,d=data.T
    i=np.rint(x*scale+n*.5).astype('i')
    j=np.rint(z*scale+n*.5).astype('i')
    valid=(i>=0)&(i<n)&(j>=0)&(j<n)
    u=j[valid]*n+i[valid]
    weight=1/(1+(d[valid]/1420)**2)
    def layer(values):
        return np.bincount(u,weights=values,minlength=n*n).astype('f').reshape(n,n)
    strength=layer(weight)
    far=strength<1e-6
    indexes=ndimage.distance_transform_edt(far,return_distances=False,return_indices=True)
    def raster(v,blur=2.35):
        sparse=layer(v[valid]*weight)/np.maximum(.00001,strength)
        fill=sparse[tuple(indexes)]
        return smooth(fill,blur)
    return raster(y),raster(forest,2),raster(abs(d),5)

def mix(data,color,val):
    for i,c in enumerate(color):
        data[:,:,i]+=(c-data[:,:,i])*val

def paint():
    y,f,d=survey()
    zi,xi=np.ogrid[-n*.5:n*.5,-n*.5:n*.5]
    x=xi.astype('f')/scale;z=zi.astype('f')/scale
    dist=np.hypot(x,z)
    near=clamp(d,70,540)
    polar=np.arctan2(-z,x)
    alpine=clamp(np.cos(polar-.52),-.035,.86)
    bay=clamp(np.cos(polar-2.37),.45,.65)
    fine=noise(1343)
    mid=noise(124)
    texture=fine*.36+mid*.28+.18*noise(512)+.15*noise(28)+.08*noise(47)
    # A cartographic ridge beyond the playable valley represents the distant massif.
    rock=clamp(d,500,1300)*alpine
    folds=noise(23)+noise(42)*.46+noise(90)*.27+noise(190)*.17+noise(380)*.078
    high=np.maximum(0,(.72-np.abs(folds)*.53))
    # The terrain strips converge towards the centre of the loop. Fade the
    # non-drivable distant rim there into a common rolling foothill model.
    far=clamp(d,820,1890)*clamp(dist,4700,2950)
    far=np.maximum(far,clamp(dist,3140,1740))
    alt2=(82+noise(17)*33+mid*10)*(1-.18*alpine)+239*alpine
    y=(1-far)*y+np.maximum(12,alt2)*far
    f=(1-far)*f+far*clamp(noise(39)+mid*.46,-1.37,1.2)
    rock=clamp(d+texture*81,300,1260)*alpine*clamp(y+texture*32,97,225)
    y+=rock*(high*602+texture*43)*clamp(y,7,82)
    y+=near*(mid*2+fine*.6+texture*6.2)*clamp(y,1.,9.)
    forest=clamp(f+.22*texture+.048*mid,.32,.78)*clamp(y,695,260)
    coast=((y<.22)&(bay>.04)).astype('f')
    sea=smooth(coast,1.05)
    waves=clamp(smooth(coast,18),.4,1)
    # Shaded relief, three contour weights, deciduous and evergreen canopy.
    alt=smooth(y,1.56)
    gy,gx=np.gradient(alt)
    light=(1+(.54*gy+.62*gx)*.15)/np.sqrt(1+.016*(gx*gx+gy*gy))
    local=y-smooth(y,12)
    stain=clamp(.65*noise(54)+.35*mid,.2,1.3)*clamp(alt,135,32)
    col=np.empty((n,n,3),'f')
    col[:]=[123,137,78]
    mix(col,(147,130,79),stain)
    mix(col,(66,98,57),.18+.68*clamp(y,46,233))
    holdings(col,clamp(y,153,23)*(1-forest),y)
    mix(col,(24,56,39),forest*.94)
    mix(col,(105,114,105),clamp(y+texture*53,250,493))
    mix(col,(193,202,199),clamp(y+texture*56,492,702))
    mix(col,(249,250,247),clamp(y+texture*68,632,836)*clamp(light,.2,.9))
    shade=.48+.55*light+.16*clamp(local,-12,14)+.087*texture
    shade+=forest*(fine*.095+mid*.014)+.02*fine
    shade+=np.clip(local*.012,-.18,.16)
    shade-=.085*clamp((abs(y+4)%19),17,19)
    col*=np.maximum(.17,shade)[:,:,None]
    mix(col,(68,93,105),clamp(.31-light,.0,.58)*.48)
    mix(col,(82,146,153),sea)
    mix(col,(20,66,100),sea*waves)
    mix(col,(202,220,204),sea*(1-sea)*2)
    mix(col,(34,52,61),.077*clamp(d,100,1730))
    col+=(sea*(fine+mid)*2.1)[:,:,None]
    # Talus and cliff lines are displaced north in the oblique projection only.
    # Palette stays legible when the live map tints the sheet for night use.
    info=np.dstack((y,col)).astype('f')
    result=np.zeros_like(col)
    pixel=np.arange(n,dtype='i')
    rows=np.zeros(n,dtype='i')
    for j in range(n):
        projected=(j-np.maximum(0,info[j,:,0])*(.62*scale)).astype('i')
        result[np.maximum(0,projected),pixel]=info[j,:,1:]
        gap=np.maximum(0,projected-rows-1)
        for k in range(min(gap.max(),36)):
            use=gap>k
            result[np.maximum(0,projected[use]-1-k),pixel[use]]=info[j,use,1:]*(.88-.012*k)
        rows=projected
    gaps=(result.max(axis=-1)<1)
    if gaps.any():
        ind=ndimage.distance_transform_edt(gaps,return_distances=False,return_indices=True)
        result[gaps]=result[tuple(ind)][gaps]
    # Border takes a slightly ragged engraved edge.
    edge=dist+texture*55+noise(23)*169
    a=1-clamp(edge,5510,6180)
    ink=noise(9)*1.1+noise(20)*.4+noise(40)*.13+noise(58)*.035+dist*.00044
    contour=clamp(ink%(.22),.198,.219)*.84
    dusk=clamp(edge,5520,7700)
    blue=np.dstack((10+contour*10,26+contour*18,41+contour*24))
    blue*=1-.15*dusk[:,:,None]
    result=blue+(result-blue)*a[:,:,None]
    img=Image.fromarray(accent(np.uint8(result.clip(0,255)),src,scale))
    img.save(out/'atlas.jpg',quality=95,subsampling=0)
    img.thumbnail((950,950))
    img.save(src/'atlas.jpg',quality=93)
    print('Map width',width,'metres',img.size)
if __name__=='__main__':paint()
