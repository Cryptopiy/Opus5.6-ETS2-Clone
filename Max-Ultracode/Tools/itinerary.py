"""Metered colour swaths for the three-dimensional GPS. Heights are exported
separately. The 8192 x 8192 image is made in 384-row strips to limit memory."""
import numpy as np
from reliefprint import cv,src,tex,n,step,sat,blur
from prepare import mipmap
from PIL import Image

N=2*n
unit=step*.5
rng=np.random.default_rng(1160)
grid=rng.standard_normal(size=(1031,1069),dtype='f')
def mix(c,color,t):
    for k,i in enumerate(color):
        c[:,:,k]+=t*(i-c[:,:,k])
def gray(c,value):
    c*=value[:,:,None]
def field(name):
    return np.load(src/('map_'+name+'.npy'),mmap_mode='r')
layers={s:field(s) for s in ['height','forest','across','station','width','wet','crop','dry','valley']}
plots=np.fromfile(tex/'linden.dat','u1',count=5632*2048*2).reshape(2048,5632,2)

def swatch(row,lines):
    top=max(0,row-22)
    bottom=min(N,row+lines+22)
    z,x=np.mgrid[top:bottom,0:N].astype('f')
    u=x*.5-.25
    v=z*.5-.25
    def layer(name):
        return cv.remap(layers[name],u,v,cv.INTER_LINEAR,borderMode=cv.BORDER_REFLECT)
    def noise(h,t=0):
        return cv.remap(grid,(x*(unit/h)+31.62*t)%grid.shape[1],(z*(unit/h)+12.85*t)%grid.shape[0],cv.INTER_CUBIC,borderMode=cv.BORDER_WRAP)
    y=layer('height')
    forest=layer('forest')
    away=layer('across')
    along=layer('station')
    edge=np.abs(away)-layer('width')
    water=layer('wet')
    port=sat(along,12540,12720)*sat(along,15900,15660)
    town=sat(along,24680,24850)*sat(along,25800,25670)+sat(along,26580,26630)*sat(along,27000,26970)
    grassland=layer('crop')
    arid=layer('dry')
    fell=layer('valley')
    level=np.maximum(y,0)
    gz,gx=np.gradient(level,unit)
    steep=np.hypot(gx,gz)
    normal=1/np.sqrt(1+gx*gx+gz*gz)
    sun=np.clip((.65+.62*gx+.429*gz)*normal,-.35,1)
    large=noise(156.,3)
    medium=noise(37.,5)
    relief=noise(7.5,8)
    fine=noise(1.97,9)
    # Meadows, arable parcels, vineyards.
    cover=np.full((*y.shape,3),(145,157,83),dtype='f')
    mix(cover,(108,132,67),sat(fell*.8+forest*.46+relief*.095))
    mix(cover,(183,164,103),.59*sat(arid+.268*large+medium*.13))
    xx=x+.929*medium
    zz=z+1.53*medium
    a=(xx*.912+zz*.411)*unit
    b=(zz*.912-xx*.411)*unit
    f=np.abs(a/126-np.rint(a/126))*126
    g=np.abs(b/87-np.rint(b/87))*87
    k=(np.floor(a/126)+np.floor(b/87)*7)
    values=np.sin(k*776.7)
    plots_here=sat(grassland*.53+.728*(1-fell)*(1-forest))*sat(steep,.32,.03)*sat(edge,2,23)
    border=sat(np.minimum(f,g),6.,.2)
    loc=(along>23589)&(along<27900)&(np.abs(away)<1020)
    marks=plots[np.int32(away[loc]+1024),np.int32(along[loc]-23000)]
    border[loc]=sat(marks[:,1]*.25,4.,1.)
    values[loc]=np.sin(marks[:,0].astype('f')*41.26)
    straw=values*35+4*np.sin(a*1.14)-12*medium
    mix(cover,(161+straw,153+straw*.4,86+straw*.34),plots_here)
    mix(cover,(75,90,54),plots_here*.68*border)
    # Crowns have offset shadows even when the miniature map is in night mode.
    rocky=sat(steep+.14*relief+.09*medium,.41,1.14)
    timber=sat(forest-.16*rocky+.062*large+.105*relief+.072*fine,.22,.71)*sat(edge,1.7,7.2)*sat(y,636,372)
    timber*=1-port*sat(np.abs(away),146,117)
    crowns=timber*sat(fine+relief*.6,-.935,1.43)
    bank=blur(crowns,1.05)
    gray(cover,1-.42*np.roll(bank,2,0))
    branch=90*bank+5*relief+7*fine
    mix(cover,(33+branch*.37,57+branch*.59,43+branch*.21),timber)
    mix(cover,(137+relief*16,137+relief*16,127+relief*14),sat(rocky+.73*sat(y,368,565))*(1-.66*timber))
    mix(cover,(237,243,243),sat(y+medium*42+relief*39+fine*29-steep*74,396,576))
    # Shadowed narrow contour lines. Emphasise cuttings without painting a second road.
    contours=sat(np.abs((y+.21)%18.-9.),8.7,8.925)
    light=.73+.417*sun+.037*large+.024*medium+.022*relief+.04*fine
    light+=np.clip((y-blur(y,6.6))*.022,-.167,.151)
    gray(cover,light*(1.-.195*contours))
    mix(cover,(147,144,131),sat(town*.845+port*.99)*sat(np.abs(away),165,87))
    mix(cover,(124,117,98),sat(edge,2,-1)*.84)
    mix(cover,(61,81,104),sat(.22-sun,.05,.6)*.49)
    wash=5*medium+3*fine+6*large
    sea=sat(-y,0,20)
    mix(cover,(49+wash-33*sea,140+wash-54*sea,165+wash-33*sea),water)
    mix(cover,(213,230,212),np.maximum(0,water*(1-water)*1.99))
    offset=row-top
    return np.uint8(cover[offset:offset+lines].clip(0,255))

def render():
    out=np.empty((N,N,3),'u1')
    for row in range(0,N,320):
        out[row:row+320]=swatch(row,320)
        if row%1600==0:print('Drawing',row,flush=True)
    np.save(src/'baseplate.npy',out)
    return out
if __name__=='__main__':render()
