"""Fitted leather, in millimetres. Author the volume around a 43 mm wheel grip.
The skin is extracted here, then worn identically by the left and right hand.
Only compact indexed geometry and the tailor's guide curves ship in the game."""
from pathlib import Path
import numpy as np
from scipy import ndimage
from scipy.interpolate import CubicSpline, PchipInterpolator
from skimage.measure import marching_cubes
from fast_simplification import simplify
import time,struct
t=time.perf_counter()
out=Path('Source/Textures/mitten.dat')
def unit(x):
    return x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1.e-10)
def vec(x):return np.array(x,dtype='f')
def line(a,b,t):return a+(b-a)*t
def curve(coords,steps):
    v=vec(coords)
    d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(v,axis=0),axis=-1))]
    return CubicSpline(d,v,bc_type='natural')(np.linspace(0,d[-1],steps))
def smin(a,b,r):
    h=np.maximum(r-np.abs(a-b),0)/r
    return np.minimum(a,b)-.25*r*h*h
def smax(a,b,r):return -smin(-a,-b,r)
pitch=.884
origin=vec([-65,-131,-54])
count=np.ceil((vec([91,60,117])-origin)/pitch).astype('i')
table=np.full(count,600,'f')
x,y,z=np.ogrid[tuple(slice(0,int(h)) for h in count)]
x,y,z=[c.astype('f')*pitch+o for c,o in zip([x,y,z],origin)]

def dot(x,y,z,axis):
    return x*axis[0]+y*axis[1]+z*axis[2]
def group(a,b,border):
    lo=np.maximum(0,np.floor((np.minimum(a,b)-border-origin)/pitch).astype('i'))
    hi=np.minimum(count,np.ceil((np.maximum(a,b)+border-origin)/pitch).astype('i'))
    s=tuple(slice(int(a),int(b)) for a,b in zip(lo,hi))
    return s,x[s[0]]-a[0],y[:,s[1]]-a[1],z[:,:,s[2]]-a[2]
def rod(a,b,s1,s2,blend=4):
    a=vec(a);b=vec(b)
    area,u,v,w=group(a,b,max(s1,s2)+blend+3)
    d=b-a
    h=np.clip(dot(u,v,w,d)/max(d@d,.001),0,1)
    dist=np.sqrt((u-h*d[0])**2+(v-h*d[1])**2+(w-h*d[2])**2)-line(s1,s2,h)
    table[area]=smin(table[area],dist,blend)
def finger(nodes,r,blend=4):
    for k in range(len(r)-1):
        rod(nodes[k],nodes[k+1],r[k],r[k+1],blend if k<2 else 1.81)
def oval(c,e0,e1,r,blend):
    a=vec(c)
    area,u,v,w=group(a,a,max(r)+blend+3)
    ex=unit(vec(e0));ez=unit(np.cross(ex,vec(e1)));ey=np.cross(ez,ex)
    val=sum((dot(u,v,w,e)/radius)**2 for e,radius in zip((ex,ey,ez),r))
    table[area]=smin(table[area],(np.sqrt(val)-1)*min(r),blend)
# Local hand axes. y follows the rim upward, z is towards the driver.
# Wrist section gradually rounds out behind the thumb pad.
wrist=vec([16,-90,68])
D=unit(vec([-.108,-.889,.447]))
U=unit(vec([.87,-.307,-.387]));N=unit(np.cross(D,U));U=np.cross(N,D)
print('axis',D,U,N)
oval([17,-65,56],U,D,[34,43,23],7)
oval(wrist,U,D,[33,19,24.8],7)
oval([18,-23,38],[.65,-.69,-.32],[-.46,-.68,.64],[40,53,18.3],8)
oval([19,-5,29],[.57,-.8,-.25],[-.2,-.26,.9],[42,28,16.3],9)
oval([5,-36,43],[.38,-.79,.52],[.91,.36,-.23],[38,20,19.5],8)
# Hinge centres for each metacarpal, first, second, distal phalanges and tip.
fingers=[
    ([[6,-22,43],[13,26.5,31],[29,34,11],[29,35,-11],[13.2,34,-26.5],[-5,32.4,-30],[-19.8,30,-21.5]],
        [13.1,13.1,11.3,11.8,10.6,10.5,9.3]),
    ([[19,-32,45],[26,10,26.9],[33,12.5,10],[33,12.6,-10],[16,12.4,-28.4],[-7,11.3,-31.6],[-24,9,-21.5]],
        [14.2,13,11.3,11.7,10.9,10.2,9.7]),
    ([[28,-48,42],[34,-10,22],[34,-9.6,5],[31,-9.9,-11.2],[15,-9.7,-28.2],[-7,-9.4,-31.8],[-22,-11.5,-21.3]],
        [12.4,11.3,10.3,10.75,10,9.7,9.05]),
    ([[33,-61,34],[38.1,-33.5,15],[34.3,-30,-3],[26,-29.3,-18],[9,-29.5,-28.8],[-10,-29.7,-28.6],[-18,-30.5,-23.7]],
        [12.1,10.3,9.95,9.31,9.21,8.85,8.1])]
for nodes,r in fingers:finger(nodes,r,5)
# Web of the thumb, eminence, knuckle and the tip lying along the inner lip.
oval([-4,-20,38],[.75,-.53,.39],[.33,.79,.51],[23.6,27.2,15.2],10)
thumb=[[-4,-49,55],[-10,-26,40],[-24,-7,31],[-30.6,8.8,25],[-31,27,17.4],[-27,37,8.7]]
finger(thumb,[17.7,17,15.6,14.4,13.1,11.72],8)
oval([-28.6,22,18.6],[.14,.837,-.52],[.9,0,.33],[21.5,12.4,13.6],3)
# Fit to the leather, with a couple millimetres allowance for pressure.
u,v,w=x-wrist[0],y-wrist[1],z-wrist[2]
l=dot(u,v,w,D)
lat=dot(u,v,w,U)
normal=dot(u,v,w,N)
wheel_distance=np.sqrt((np.sqrt((221+x)**2+y*y)-221)**2+z*z)
table=smax(table,20.86-wheel_distance,3.)
table=smax(table,l-.36,2.4)
# Gather the hide before the strap and break up creases along the thumb web.
def G(arg,width):return np.exp(-np.square(arg/width))
cross=l+2.06*np.sin(lat*.121+normal*.072)-lat*.07
folds=2.2*G(cross+25,3.16)-1.77*G(cross+31,3.23)
folds+=1.46*G(cross+14,2.1)-1.04*G(cross+17,1.77)
folds+=.84*np.sin(cross*.838+lat*.16)*G(cross+25,14)
folds+=.83*G(cross+.49*lat+40,1.8)*G(lat+21,23)
folds*=.84+.16*np.sin(lat*.13+normal*.2)
wave=y+.41*x+.22*z+.71*np.sin(.451*z)
folds+=G(x+28,14)*(G(wave+2,1.17)-.71*G(wave-.16,2.06)+.73*G(wave-3,1.21))*np.clip((z-3)/16,0,1)
folds+=.39*np.sin(1.13*z-.26*x+.886*np.sin(.49*y))*G(x-32,14)*G(z-5,11)
folds+=.26*np.sin(.41*y-.57*z+.76*np.sin(.23*x)+np.sin(.12*z))*G(normal-22,7)
table+=folds*np.clip((wheel_distance-20)*.4,0,1)
table=ndimage.gaussian_filter(table,.69)
if min(np.take(table,(0,-1),axis=k).min() for k in range(3))<0:raise ValueError('volume clipped')
g,faces,_,_=marching_cubes(table,0,allow_degenerate=False,gradient_direction='ascent')
g=origin+g*pitch
print('raw',len(g),len(faces))
p,faces=simplify(g,faces,target_count=23400,agg=5,verbose=False)
gradient=np.stack(np.gradient(table),axis=0)
def project(field,p):return ndimage.map_coordinates(field,((p-origin)/pitch).T,order=1,mode='nearest')
def normals(p):return unit(np.column_stack([project(q,p) for q in gradient]))
n=normals(p)
a,b,c=p[faces].transpose(1,0,2)
if (np.cross(b-a,c-a)*n[faces[:,0]]).sum()<0:faces=faces[:,[0,2,1]]
print('cooked',len(p),len(faces),round(time.perf_counter()-t,2),'s')
def cast(q,dir=N):
    q=np.asarray(q)
    ray=unit(np.broadcast_to(dir,q.shape))
    t=np.ones(len(q))*54
    for i in range(64):
        error=project(table,q+ray*t[:,None])
        t-=np.clip(error,-1,6)
    points=q+ray*t[:,None]
    return np.column_stack([points,normals(points)])
def mending(a):return cast(curve(a,len(a)*10))
guides=[]
# Trace the twin rows of stitching on the dorsal seams.
for a in ([[-5,-79,76],[-3,-48,57],[2,-22,47],[10,4,36],[14,23,29],[18,33,23]],
          [[39,-93,57],[37,-64,49],[35,-47,34],[35,-31,28],[35,-17,24],[32,-8,22]],
          [[-13,-67,66],[-17,-36,45],[-19,-18,35],[-20,1,29],[-16,11,26],[-8,14,30],[4,10,32]]):
    guides.append((0,mending(a)))
for k,(nodes,r) in enumerate(fingers):
    q=curve(nodes[1:],33)
    outer=np.c_[q[:,0]+4,np.zeros(len(q)),q[:,2]]
    for side in (-1,1):
        d=unit(outer)+vec([0,.66*side,0])
        guides.append((1,cast(q[3:],d[3:])))
q=curve(thumb[1:],37)
guides.append((1,cast(q,np.broadcast_to(vec([-.83,.155,.56]),q.shape))))
# Dorsal and thumb perforations, stored on the actual curved surface.
dots=[]
for k in range(5):
    q=curve([[3.5+k*6.11,-56-k*5,54-k*2],[8+k*5.3,-25-k*5,42-k*1.6],[17.5+k*3.47,20-k*7.26,30-k]],13)
    dots.append(cast(q))
for j in range(3):
    q=curve([[-28+3.45*j,-12,34],[-32+3.6*j,7,26],[-34+3.5*j,29,18]],8)
    dots.append(cast(q,[-.5,0,.86]))
guides.append((2,np.vstack(dots)))
with open(out,'wb') as f:
    f.write(struct.pack('iii',len(p),len(faces),len(guides)))
    f.write(np.column_stack([p,n]).astype('<f').tobytes())
    f.write(faces.astype('<i').tobytes())
    for slot,items in guides:
        print('guide',slot,len(items),'max Δmm',round(np.linalg.norm(np.diff(items[:,:3],axis=0),axis=1).max(),2))
        f.write(struct.pack('ii',slot,len(items)))
        f.write(items.astype('<f').tobytes())
