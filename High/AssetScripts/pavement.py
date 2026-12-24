# Generate material channels from independent random fields in metres.
import cv2,numpy as np, random,math
random.seed(39)
np.random.seed(39)
w,h=768,4096
def noise(n):
 a=np.random.randn(h//n+1,w//n+1).astype('f')
 a[-1]=a[0]
 a[:,-1]=a[:,0]
 return cv2.resize(a,(w,h),interpolation=cv2.INTER_CUBIC)
r=random.randint
x=np.arange(w)/w
y=np.arange(h)[:,None]/h
rut=np.exp(-(((x+.007*np.sin(6.283*y*3))%0.5-.25)*10)**2)
fine=noise(1)
base=130+fine*19+noise(3)*6+noise(17)*3+noise(65)*4+noise(128)*6-19*rut+7*np.cos(2*np.pi*x)
for i in range(13):
 a,b=r(0,w),r(40,h-490)
 cv2.rectangle(base,(a,b),(a+r(50,350),b+r(50,400)),r(80,125),-1)
def crack(a,b,l,ang,d):
 for i in range(l):
  ang+=random.uniform(-.45,.45)
  t=(a+r(4,17)*math.cos(ang),b+r(5,20)*math.sin(ang))
  cv2.line(base,(int(a),int(b)),tuple(map(int,t)),r(34,83),d)
  if d>1 and random.random()<.14:crack(a,b,r(3,14),ang+1,1)
  a,b=t
for i in range(37):crack(r(0,w),r(0,h),r(5,53),random.uniform(0,6.28),r(1,4))
for a in [187,575]:cv2.line(base,(a,1630),(a-24,2120),86,9)
base+=fine*5+noise(2)*4
cv2.imwrite('game/maps/ruts.jpg',np.clip(base,0,255).astype('uint8'),[1,95])
wet=noise(50)*24+noise(100)*31+noise(14)*11+fine*6+54*rut+90
cv2.imwrite('game/maps/wet.jpg',np.clip(wet,0,255).astype('uint8'))
cv2.imwrite('game/maps/grain.jpg',np.clip(163+fine[:768]*28,0,255).astype('uint8'))
# vertical folds of a stretched curtain
v=x+.005*noise(94)+.004*np.sin(42*y+noise(190))*(y**5+(1-y)**6)
curtain=198+18*np.sin(v*111)*(.1+y**6+(1-y)**6)+noise(122)*4+fine*4-37*y**8
cv2.imwrite('game/maps/canvas.jpg',cv2.resize(np.clip(curtain,0,255).astype('uint8'),(2048,512)))

