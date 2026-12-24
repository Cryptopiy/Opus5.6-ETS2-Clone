# Generate wrapped ridged height and slope fields for the outer massif.
import numpy as np, cv2
np.random.seed(47)
w,h=4096,768
def noise(n):
 a=np.random.randn(h//n+3,w//n).astype('f')
 a=np.concatenate((a[:,-2:],a,a[:,:2]),1)
 return cv2.resize(a,(a.shape[1]*n,a.shape[0]*n),interpolation=cv2.INTER_CUBIC)[n:h+n,2*n:-2*n]
y,x=np.indices((h,w),dtype='f')
def sample(n,warp):
 return cv2.remap(n,x+warp,y,None,cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)
warp=34*noise(64)+12*noise(16)+5*noise(8)
r=0.
for n in [256,128,64,32,16,8,4,2]:
 a=noise(n)
 b=sample(a,warp*n**.34*.125)
 r=r+(1.-abs(b))*(n/256)**.84
height=(.56+np.clip(r,-1.,2.)*.222)
height*=np.sin(np.pi*y/h)**1.17
height=height*(.73+.24*np.cos(x*2*np.pi/w*9)+.11*noise(256))
height=np.clip(height,0.,1.)
dy,dx=np.gradient(height)
out=np.dstack([.5+dx*38,.5+dy*32,height])
cv2.imwrite('game/maps/relief.png',(np.clip(out,0,1)*255).astype('uint8'))

