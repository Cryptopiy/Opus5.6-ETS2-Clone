"""Directional occlusion and material fields calculated from Kartverket laser returns.
All distances are metres. Produces packed engine data, independent of sun and weather.
"""
from soundings import *
import math,struct

def save(key,*values):
 path=dest/f'{key}.png'
 a=cv.merge([np.clip(t*255+.5,0,255).astype('uint8') for t in values[::-1]])
 assert cv.imwrite(str(path),a,[cv.IMWRITE_PNG_COMPRESSION,2])
 mipmap(path,True)

def blur(x,s):
 return cv.GaussianBlur(x,(0,0),s,borderType=cv.BORDER_REFLECT)

def reduce(x,n):
 return cv.resize(x,(x.shape[1]//n,x.shape[0]//n),interpolation=cv.INTER_AREA)

def coarse(x,f):
 return cv.resize(reduce(x,f),x.shape[::-1],interpolation=cv.INTER_LINEAR)

def slope(h):
 dz,dx1=np.gradient(h,dx)
 inv=1/np.sqrt(1+dx1**2+dz**2)
 # Outward normal recorded in world coordinates
 return (.851*dx1+.525*dz)*inv, inv, (.851*dz-.525*dx1)*inv

def cast(field,az,el):
 sunx=-np.sin(az);sunz=-np.cos(az)
 du=-.851*sunx+.525*sunz
 dv=-.525*sunx-.851*sunz
 print('lighting',round(du,2),round(dv,2),el,flush=True)
 total=np.ones_like(field)
 angle=np.tan(np.deg2rad(el))
 # Near samples see metre-scale ledges and tree shadows. Coarser mip levels carry the
 # broad horizons from the next headland, with a small penumbra increasing with distance.
 for scale,steps in [(1,[1,2,3,5,7,10,14]),(2,[9,12,16,21]),(4,[14,18,24,32]),(8,[21,28,40]),(16,[28,39,52])]:
  deck=field if scale==1 else reduce(field,scale)
  result=np.ones_like(deck)
  for step in steps:
   shifted=cv.warpAffine(deck,np.array([[1.,0.,du*step],[0.,1.,dv*step]]),deck.shape[::-1],flags=cv.WARP_INVERSE_MAP|cv.INTER_LINEAR,borderMode=cv.BORDER_CONSTANT,borderValue=-50.)
   d=step*dx*2*scale
   visible=smooth(shifted-deck-angle*d,2.4+.064*d,-.3-.022*d)
   np.minimum(result,visible,out=result)
  np.minimum(total,cv.resize(result,total.shape[::-1],interpolation=cv.INTER_LINEAR) if scale!=1 else result,out=total)
 return total

def shadow(z,prefix='ky'):
 field=reduce(z,2)
 save(prefix+"sun",*(cast(field,a,e) for a,e in [(-1.08,23),(-2.36,48),(1.24,31)]))

def prepare(h,t,prefix='ky'):
 issea=smooth(h,-4,4)
 # Occupancy estimated from height over ground. Small gaps between trees remain visible.
 ht=blur(t,.86)
 mantle=smooth(ht*.53+coarse(ht,7)*.47,1.3,6.9)*issea
 ground=blur(h,.52)
 normals=slope(ground)
 grade=1-normals[1]
 # The slope of the earth, not that of the tree crowns, separates the scree from pastures.
 rough=abs(ground-blur(ground,1.9))
 pocks=coarse(rough,5)
 rock=smooth(.68*grade+.45*coarse(grade,7)+.143*rough+.4*pocks,.086,.36)
 rock=np.maximum(rock,.67*smooth(h,510,720))
 pine=mantle*smooth(grade,.76,.35)
 # A local sediment proxy. Drier strips and softer benches accumulate in the concavities.
 micro=smooth(ground-blur(ground,2),-1.42,1.8)
 stone=smooth(rough,.06,.59)
 forest=np.maximum(smooth(t,2,10),smooth(ht*.51+coarse(ht,5)*.49,2.3,10.4))*issea
 save(prefix+"cover",pine,rock,np.clip(.42*micro+.4*stone+.18*forest,0,1))
 print('surface',flush=True)
 # Small-scale concavity of canopy and cliff surfaces, plus broader valley shade.
 z=ground+ht*.56
 def openSky(k,f):
  return smooth(z-coarse(z,k),-k*dx*f,k*dx*.52)
 occlusion=.42*openSky(6,.37)+.33*openSky(23,.37)+.25*openSky(83,.45)
 nx,ny,nz=slope(z)
 nx=nx*.59+normals[0]*.41
 nz=nz*.59+normals[2]*.41
 save(prefix+"field",nx*.5+.5,nz*.5+.5,occlusion)
 print('surface occlusion',flush=True)
 shadow(z,prefix)

def ground_data(h,t,stem='kyst',u0=u0,v0=v0):
 # Centre each vertex at an actual laser sample. The coarsest grid stays registered to
 # texel centres. Preserve the shoreline between steep banks and survey waters.
 def rim(a):return cv.copyMakeBorder(a,0,1,0,1,cv.BORDER_REPLICATE)
 path=dest/(stem+'.dat')
 step=4
 g=rim(blur(h,1.02)[::step,::step])
 heights=rim(blur(t,1.29)[::step,::step])
 with path.open('wb') as file:
  file.write(struct.pack('<iifff',*g.shape[::-1],dx*step,u0,v0))
  file.write(np.round(np.clip((g+64)*64,0,65535)).astype('<u2').tobytes())
  file.write(np.round(np.clip(heights*10,0,255)).astype('u1').tobytes())
 print('mesh',g.shape,flush=True)

if __name__=="__main__":
 h,t=terrain()
 ground_data(h,t)
 if '--geom' not in sys.argv:prepare(h,t)
