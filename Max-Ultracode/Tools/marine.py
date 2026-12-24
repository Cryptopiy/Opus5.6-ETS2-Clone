"""Generate a tileable 3D field of condensate and incident-light occlusion.
Both channels are stored in the same R8G8 128 cubed volume for trilinear lookup."""
import numpy as np
from pathlib import Path
from scipy.ndimage import gaussian_filter
n=128
rng=np.random.default_rng(55218)
def band(scale):
    v=rng.standard_normal((n,n,n),dtype=np.float32)
    b=gaussian_filter(v,scale,mode='wrap')
    return (b-b.mean())/b.std()
water=np.zeros((n,n,n),np.float32)
for k,(s,weight) in enumerate([(14,1.05),(8,.81),(4,.61),(2,.39),(1,.266),(.58,.126),(0,.074)]):
    c=band(s)
    if 1<k<6:
        folds=np.exp(-np.abs(c)*1.31)
        c=.62*c+.45*(folds-folds.mean())/folds.std()
    water+=c*weight
density=np.clip(.511+.173*water/water.std(),0,1)
vertical=np.zeros_like(density)
grain=np.maximum(0,density-.45)
for dy,w in [(1,.404),(3,.298),(7,.254),(13,.186),(19,.147),(28,.101)]:
    vertical+=np.roll(grain,-dy,axis=1)*w
field=np.stack((density, np.exp(-3.14*vertical)),axis=-1)
p=Path('Source/Textures/stratus.dat')
p.write_bytes((np.clip(field,0,1)*255+.5).astype('u1').tobytes())
print(p,p.stat().st_size)
