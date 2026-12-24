import cv2,numpy as np,random as r
r.seed(7)
a=np.full((2048,1024),222,np.float32)
for j in range(120):
 x=r.randrange(1024);y=r.randrange(2048)
 p=[(x,y)]
 for k in range(r.randrange(4,38)):
  x+=r.randrange(-10,11);y+=r.randrange(3,14)
  p.append((x,y))
 cv2.polylines(a,[np.array(p)],False,r.uniform(95,197),r.choice([1,1,1,2]))
for j in range(10):
 x=r.randrange(1024);y=r.randrange(2048);w=r.randrange(40,190);h=r.randrange(100,300)
 cv2.rectangle(a,(x,y),(x+w,y+h),r.uniform(168,217),-1)
for x in [237,787]:
 for k in range(-130,131):
  a[:,x+k]*=1-.12*np.exp(-k*k/5500)
a+=np.random.default_rng(42).standard_normal(a.shape)*13
cv2.imwrite('Src/wear.jpg',np.clip(a,0,255).astype('uint8'))
b=np.zeros((512,512),dtype='float32')
for i in range(90):
 j=r.randrange(512);b[:,j]=r.uniform(-30,35)
b=cv2.GaussianBlur(b,(17,17),3)
b+=np.random.default_rng(71).standard_normal(b.shape)*5
cv2.imwrite('Src/canvas.jpg',np.clip(233+b,0,255).astype('uint8'))