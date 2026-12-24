import cv2,numpy as np,sys
n=int(sys.argv[1]); w=int(sys.argv[2]); r=[]
for k in sys.argv[3:]:
    a=cv2.imread(f'work/claude/shots/{k}.jpg' if '/' not in k else k); a=cv2.resize(a,(w,w*a.shape[0]//a.shape[1]),interpolation=cv2.INTER_AREA); cv2.putText(a,k.split('/')[-1],(6,18),0,.6,(0,255,255),2); r.append(a)
while len(r)%n:r.append(r[0]*0)
cv2.imwrite('work/claude/tmp/grid.jpg',np.vstack([np.hstack(r[i:i+n]) for i in range(0,len(r),n)]))
