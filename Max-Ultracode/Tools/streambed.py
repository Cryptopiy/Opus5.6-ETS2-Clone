"""Find connected, descending routes for the outfalls over registered terrain."""
import numpy as np
from scipy.ndimage import gaussian_filter1d
from pathlib import Path
w,h,step,u0,v0=1793,769,5,-2380,-900
surface=np.fromfile(open('Source/Textures/kyst.dat','rb'),offset=20,dtype='<u2',count=w*h).reshape(h,w).astype(float)/64-64

def flow(spring,top,mouth,base,span=125):
 n=(top-base)//step+1
 u=np.arange((min(spring,mouth)-span)//step*step,(max(spring,mouth)+span)//step*step+1,step)
 v=top-step*np.arange(n)
 height=surface[((v-v0)//step)[:,None],((u-u0)//step)[None,:]]
 score=np.abs(u-spring)/2
 prv=np.zeros(height.shape,int)
 for i in range(1,len(v)):
  options=[]
  want=(spring*(n-1-i)+mouth*i)/(n-1)
  for off in range(-2,3):
   delta=height[i]-np.roll(height[i-1],off)
   c=.32*off**2+np.roll(score,off)+.29*np.maximum(.0,delta+1)**1.56-.041*np.maximum(0,-delta)
   c[:max(0,off)]=1e4
   if off<0:c[off:]=1e4
   options.append(c)
  score=np.min(options,axis=0)+.17*((u-want)/(span*.75))**2+.0052*height[i]
  prv[i]=np.argmin(options,axis=0)-2
 k=np.argmin(score+.13*np.abs(u-mouth)+np.maximum(.0,height[-1]-1))
 path=[]
 for i in range(len(v)-1,-1,-1):
  path.append((u[k],v[i],round(height[i,k])))
  k-=prv[i,k]
 path=path[::-1]
 print(f'\n{spring}, {top}:')
 print(" ".join(f"{u}:{v}:{z}" for u,v,z in path[::10]))
 return path
if __name__=="__main__":
 for pair in [(1290,835,980,-195),(435,820,162,-90),(3450,-15,3435,-740),(4030,-275,4240,-760),(3145,-180,3150,-685)]:
  flow(*pair)
