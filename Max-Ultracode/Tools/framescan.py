"""Compare repeat runs numerically without saving any altered frames."""
from pathlib import Path
import cv2 as cv
import sys
import argparse
import numpy as np
cv.setNumThreads(2)
p=argparse.ArgumentParser()
p.add_argument('left')
p.add_argument('right')
p.add_argument('end',type=int)
p.add_argument('-s','--start',type=int,default=0)
p.add_argument('-c','--crop',default='0,0,1,1',help='normalized x0,y0,x1,y1')
p.add_argument('-v','--verbose',action='store_true')
p.add_argument('-n','--limit',default=4,type=int)
args=p.parse_args()
base=Path('Temp')
def read(name,i):
    file=base/(name+('-%d'%i if i else '')+'.png')
    image=cv.imdecode(np.fromfile(file,np.uint8),1)
    h,w=image.shape[:2]
    x,y,a,b=map(float,args.crop.split(','))
    return image[round(h*y):round(h*b),round(w*x):round(w*a)]
stats=[]
for i in range(args.start,args.end):
    src=read(args.left,i);dst=read(args.right,i)
    d=cv.absdiff(src,dst)
    luma=cv.cvtColor(d,cv.COLOR_BGR2GRAY)
    avg=cv.boxFilter(luma,cv.CV_32F,(42,42))
    _,err,_,worst=cv.minMaxLoc(avg)
    mae=float(luma.mean())
    section='  %2d   mae %.3f  rms %5.2f  >20 %6.3f%%   peak patch %5.1f at %.3f %.3f' % (i,mae,cv.norm(luma,cv.NORM_L2)/np.sqrt(luma.size),100*(luma>20).mean(),err,worst[0]/luma.shape[1],worst[1]/luma.shape[0])
    stats.append((err,mae,section))
    if args.verbose: print(section)
print(args.left,'vs',args.right,'  %d frames   global MAE %.3f / 255' % (len(stats),np.mean([s[1] for s in stats])))
if not args.verbose:
    for s in sorted(stats,reverse=True)[:args.limit]:print(s[-1])
