"""An inner headland for Dalsbotn, reconstructed from DTM1 and DOM1 33-112-132.
Contains data under the Norwegian licence for Open Government data (NLOD) 2.0
distributed by Kartverket. © Kartverket. See kyst.py for source, terms and caching.
"""
import cv2 as cv
import numpy as np
from kyst import obtain
from soundings import smooth
from channels import prepare,ground_data,blur

du=1.25
u0=-3030
v0=-2240
def bake():
    # The source escarpment is bent along an isobath. Preserve the final
    # few tens of metres of the rocky toe and the little bays at its foot.
    raw=obtain('33-112-132','DTM1',1)
    scale=raw.shape[1]/975
    vs=v0+np.arange(2048,dtype='f')*du
    us=u0+np.arange(1536,dtype='f')*du
    shoreline=np.argmax(raw[:int(724*scale),:][::-1,:]>1.28,axis=0)
    shore=int(724*scale)-1-shoreline.astype('f')
    xs=np.clip(334-(vs+959)*.1097,202,462)*scale
    edge=cv.GaussianBlur(shore.reshape(1,-1),(753,1),87.,borderType=cv.BORDER_REFLECT)[0]
    median=np.interp(xs,np.arange(len(edge)),edge).astype('f')
    bend=-1588+131*smooth(vs,-955,-1465)+71*smooth(vs,-720,-588)
    bend+=42*np.sin(.0094*vs+.342)+52*np.sin(.0051*vs+2.17)
    bend-=24*smooth(abs(vs+940),144,14)
    bend+=51*smooth(abs(vs+1535),121,4)
    h=np.empty((2048,1536),'f')
    height=h.copy()
    top=obtain('33-112-132','DOM1',1)
    rng=np.random.default_rng(77)
    strata=sum(cv.resize(rng.standard_normal((q,p),dtype='f'),(1536,2048),interpolation=cv.INTER_CUBIC)*intensity
               for q,p,intensity in [(28,24,7),(84,91,3.8),(226,147,1.66),(584,476,.63)])
    for row in range(0,len(vs),128):
        r=slice(row,row+128)
        d=bend[r,None]-us[None,:]
        v=vs[r,None]
        # At a scale close to 1:2 the last 2m elevation sample is still
        # visible on rock. A gentle taper softens the transition into the existing ridge.
        x=xs[r,None]+.19*d*smooth(d,4,311)
        y=median[r,None]-d*(.497+.36*smooth(d,-8,256))+strata[r]*.861
        def z(a): return cv.remap(a,x,y,cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
        bed=z(raw)
        vegetation=np.clip(z(top)-bed,0,29)
        cut=smooth(v,-2201,-1541)*smooth(v,119,-784)*smooth(us[None,:],-2982,-2415)*smooth(d,-176,-85)
        ground=bed*(.317+.114*smooth(v,-1526,-901))+strata[r]*.632*smooth(d,-20,136)
        rocky=ground-1.11-4.1*smooth(ground,1.43,.2)
        wax=smooth(rocky,2,7)
        h[r]=np.clip(-48+cut*(rocky+48),-49,939)
        height[r]=vegetation*cut*wax
    # At well-forested mid altitudes, fill the occasional survey shadow.
    b=h.copy()
    a=cv.resize(np.random.default_rng(5760).random((44,26),dtype='f'),(1536,2048),interpolation=cv.INTER_CUBIC)
    slope=np.hypot(*np.gradient(blur(h,4.7),du))
    glade=smooth(a,.46,.88)*smooth(h,4,37)*smooth(h,482,187)*smooth(slope,1.16,.47)
    height=np.maximum(height,7.36*glade)*smooth(slope,1.743,.889)
    print("ranges",np.percentile(h,[20,50,80,95,100]))
    for k in range(640,1830,135):
        print('v',vs[k],'coast',us[b[k]>1].max(initial=-3200),'heights at 1750,1900,2100',b[k,1024],b[k,904],b[k,744])
    ground_data(h,height,'headland',u0,v0)
    prepare(h,height,'dal')

if __name__=="__main__":bake()
