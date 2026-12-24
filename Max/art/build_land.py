"""Create original tileable facade materials. Run from the project root."""
import numpy as np
from PIL import Image
from pathlib import Path
path = Path('src/assets')
r = np.random.default_rng(1520)
n = 1024
y, x = np.indices((n,n),dtype=np.float32) / n

def noise(count,rows=None):
    rows = rows or count
    u = x*count
    v = y*rows
    a = u.astype('int32')
    b = v.astype('int32')
    u -= a
    v -= b
    u = u*u*(3-2*u)
    v = v*v*(3-2*v)
    z = r.normal(size=(rows,count)).astype('float32')
    return (z[b,a]*(1-u)+z[b,(a+1)%count]*u)*(1-v)+(z[(b+1)%rows,a]*(1-u)+z[(b+1)%rows,(a+1)%count]*u)*v

def output(name,value,tint=0):
    rgb = np.stack((value+tint,value,value-tint),-1)
    Image.fromarray(rgb.clip(0,255).astype('uint8')).save(path / ('land-'+name+'.jpg'),quality=92,subsampling=0)
fine = r.normal(size=x.shape)*11
grain = noise(3)*10+noise(8)*8+noise(19)*7+noise(42)*6+noise(178)*8+noise(374)*6+fine
wear = noise(3,10)*8+noise(64,8)*5+noise(284,8)*4+noise(392,24)*3
def smooth(value):
    return value.clip(0,1)
for name,c,d in [('brick',12,32),('shingle',16,18),('stone',8,12),('paver',12,16)]:
    dx = x*c + .5*(np.floor(y*d)%2)
    dy = y*d
    tx = dx%1
    ty = dy%1
    k = d/c
    i,j = dx.astype('int32')%c, dy.astype('int32')%d
    tint = r.normal(size=(d,c))[j,i]*5
    hue = r.normal(size=(d,c))[j,i]*(18 if name=='brick' else 14)
    jitter = (noise(100)*.01+noise(280)*.016) * (1.7 if name=='stone' else .45 if name=='shingle' else 1)
    if name=='shingle':
        value=189+hue+grain*.55+ty*46+np.sin(tx*6.28)*17-smooth((.14-ty)*14)*48-smooth((.045-tx)*32)*44
    else:
        edge = np.minimum(np.minimum(tx,1-tx)*k,np.minimum(ty,1-ty))+jitter
        mortar = smooth((.063-edge)*60)
        value = (212+hue+grain*.83+smooth((.152-edge)*15)*(ty-.5)*53)*(1-mortar)+mortar*(169+grain*.7)
    output(name,value+wear*.32,tint)
output('plaster',218+grain*.92+wear*.29)
output('concrete',206+grain+wear+smooth((x%0.5-.495)*550)*-32+smooth((.007-y%0.5)*300)*-24)
output('timber',208+grain*.53+noise(5,245)*15+noise(5,40)*10-67*smooth((.072-y*18%1)*14))
tx=x*18%1
p=smooth((tx-.09)*11)-smooth((tx-.52)*11)
rust=smooth((noise(32,12)*.6+noise(8,5)-1.5+fine*.02)*2)
output('siding',222-21*p+smooth((.075-np.abs(tx-.142))*19)*31-smooth((.09-np.abs(tx-.56))*17)*51+grain*.22+wear*.5-rust*39,rust*25)
output('steel',226+grain*.43+wear*.8-rust*60,rust*20)
output('glass',147-94*y+grain*.09+noise(21,3)*5+noise(5,6)*17+np.where((x<.14)|(x>.89),noise(72,3)*23+49,0))
output('straw',203+grain*.46+noise(450,9)*26+noise(720,5)*16+wear)

