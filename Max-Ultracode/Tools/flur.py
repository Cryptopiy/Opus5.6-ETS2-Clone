"""Sown and harvested parcels on both sides of the Vogelsberg highway.
Works entirely in metres in the unrolled (station, signed distance) domain.
The terrain pixel shader and the instance placer use the same cadastral map.
"""
import numpy as np
from pathlib import Path
import cv2 as cv
from PIL import Image
from prepare import mipmap

cv.setNumThreads(2)
root=Path("Source")
w=8192
h=2048
start=15872
rng=np.random.default_rng(864220)
farms=[(16361,-178,40.9,1),(16826,128,20.36,0),(16980,-163,29.3,2),
       (17537,205,40.2,3),(17934,-196,31.7,2),(18640,-279,46.1,1),
       (19159,248,53.8,0),(19828,-171,26.8,3),(20141,147,31.75,2),
       (20776,214,51.25,1),(21186,182,49.8,0),(21782,-231,53.2,2),
       (22142,253,35.8,3),(22471,-169,33.6,1),(22981,134,13.4,0),
       (23255,-205,24.6,2)]
turbines=[(16849,-277),(17193,-378),(17240,-738),(17612,-474),(17765,-911),(18044,-722),
          (17119,282),(17374,451),(17620,289),(17740,819),(18046,635),
          (18502,461),(18736,297),(18921,618),(19276,533),(19644,693),
          (20875,-690),(21076,-412),(21344,-713),(21413,-209),(21640,-477),(21961,-289),
          (22512,358),(22815,457),(23089,193),(23132,651),(23507,342)]
# A subdued, warm late-summer albedo scale. The surface adds straw, soil,
# normal maps and variable atmospheric, contact and directional shadows.
colours=np.array([[47,62,28],[129,108,77],[152,121,67],[154,127,68],[114,103,54],
                  [146,132,57],[61,82,27],[84,65,48],[80,99,44],[105,100,66],
                  [93,98,57],[63,73,28]],np.float32)
def fade(a,b,x):
 q=np.clip((x-a)/(b-a),0,1)
 return q*q*(3-2*q)
def extent(x,a,b,k):
 return fade(a-k,a,x)*fade(b+k,b,x)
def blend(a,b,t):
 return a+(b-a)*t
def ds(t,p):
 return np.abs(t-p*np.floor(.5+t/p))
def noise(W,H):
 a=rng.standard_normal((H,W),dtype='f')
 return cv.resize(a,(w,h),interpolation=cv.INTER_CUBIC)
coarse=noise(64,23)
wet=noise(420,122)
fine=noise(2106,592)
X=np.arange(w,dtype='f')+.5+start
D=np.arange(h,dtype='f')+.5-h/2
Z=np.zeros((h,w,4),'u1')
codes=np.zeros((h//2,w//2,2),'u1')
growth=np.zeros((h//2,w//2),'u1')
roads=[]
# Every list describes an independent cropland strip. The end of one
# field becomes an undulating headland shared with plots on its far side.
for side in [-1,1]:
 belt=44.6+7.82*np.sin(.00747*X+side*2.35)+4.76*np.sin(.0136*X+side*.67)+3.28*np.sin(.02628*X+.04)
 belt+=21*extent(X,17328,17409,104)*np.float32(side<0)
 if side==1:
  belt+=104*extent(X,18327,19299,267)+102*extent(X,21406,22401,271)
 else:
  belt+=41*extent(X,18354,19250,161)+35*extent(X,21435,22330,209)
 roads.append(belt)
 lay=[belt[None,:]+6.7]
 for i,base in enumerate([236,428,637,871,1237]):
  u=X+4713*side+i*759
  edge=base+np.sin(.00781*u)*19+np.sin(.00262*u)*46+np.sin(.0377*u)*2.1
  edge=np.maximum(edge,lay[-1]+(144 if i==0 else 109))
  lay.append(edge)
 region=[]
 for b in range(5):
  edges=np.cumsum(rng.integers(148,439,55))+14688
  if b==0 and side==1:
   edges=np.array([14670,15910,16194,16416,16696,16926,17184,17423,17769,18021,18252,18622,18870,19103,19366,19624,19870,20256,20539,20751,21031,21374,21657,21955,22260,22535,22890,23144,23356,23660,23911,24235,25102])
  n=len(edges)
  crop=rng.choice([0,2,3,4,5,6,7,8],size=n,p=[.185,.161,.147,.072,.054,.148,.061,.172]).astype('u1')
  for i in range(1,n):
   if crop[i]==crop[i-1]:crop[i]=8 if crop[i]==0 else 0
  if b==0 and side==1:
   crop[:30]=[0,0,8,2,6,3,8,4,6,2,0,6,3,0,5,3,0,2,7,6,8,0,2,6,4,2,0,8,3,6]
  angle=rng.choice([.037,.033,.146,.119,1.465,1.18,.44,1.68,1.74,2.1,2.5,2.86,-.11,-.28],size=n).astype('f')
  pitch=rng.uniform(16.1,29.3,n).astype('f')
  turn=rng.uniform(.887,1.08,n).astype('f')
  region.append((edges,crop,angle,pitch,turn))
 for y in range(0 if side<0 else h//2,h//2 if side<0 else h,64):
  end=y+64
  s=X[None,:]
  v=abs(D[y:end,None])
  signed=D[y:end,None]
  mid=coarse[y:end]
  broad=wet[y:end]
  grain=fine[y:end]
  shape=(end-y,w)
  kind=np.zeros(shape,'u1')
  tone=np.ones(shape,'f')
  margin=np.full(shape,133,'f')
  line=grain*.22+broad*.47
  tram=np.zeros(shape,'f')
  for b,(cuts,crops,angles,pitches,shifts) in enumerate(region):
   p0,p1=lay[b],lay[b+1]
   field=(v>=p0)&(v<p1)
   if not np.any(field):continue
   vane=s+.213*v*np.sin(.00273*s+side*.93+b)+4.31*np.sin(.015*v+.019*s)+line*.36
   ix=np.clip(np.searchsorted(cuts,vane),1,len(cuts)-1)
   crop=crops[ix]
   angle=angles[ix]
   pitch=pitches[ix]
   across=np.minimum(vane-cuts[ix-1],cuts[ix]-vane).astype('f')
   along=np.minimum(p1-v,v-p0)
   border=np.minimum(across,along)
   # Wheel ruts bend into the headland, and vary their spacing with the
   # working width of a combine. Mown straw goes into smaller parallel rows.
   u=np.cos(angle)*(s-start)+np.sin(angle)*v+2.35*np.sin(v*.033+s*.004)+broad*.136
   u+=fade(18,3,border)*np.sin(.022*along)*2.1
   swath=ds(u,6.11+pitch*.038)
   mow=.962+.048*np.cos(u*.372)+.126*fade(1.37,.11,swath)
   tire=fade(.817,.142,abs(ds(u,pitch)-1.12))*fade(3.1,10.6,border)
   circuit=fade(.85,.21,abs(abs(border-5.67)-1.13))
   rollers=np.maximum(tire,circuit)
   stand=.99+.036*np.sin(u*.75)+.096*np.sin(u*.27)*np.sin(u*.162)
   bands=.969+.085*np.sin(u*2.96)+.04*np.cos(u*.521)
   stems=np.where(crop==2,mow,np.where((crop==7)|(crop==6),bands,stand))
   stems*=1-rollers*np.where(crop==6,.236,.192)
   stems*=shifts[ix]*(.98+.058*mid+.04*broad+.044*grain)
   tone[field]=stems[field]
   tram[field]=rollers[field]
   kind[field]=crop[field]
   margin[field]=border[field]
  ext=fade(16061,16277,s)*fade(23582,23391,s)*fade(1020,928,v)
  opacity=fade(1.49,4.27,margin+line)*(kind>0)
  shade=colours[kind]*np.maximum(.36,tone)[...,None]
  # Retain soft grassy dividers. Some become stone, bramble and hedgerows.
  edge=(kind>0)&(margin+line<2.32)
  alt=mid+.59*broad
  kind[edge]=np.where(alt[edge]>.16,11,10)
  # A narrow, partially grassed lane runs along the fence.
  gap=v-belt[None,:]+grain*.127
  track=fade(2.46,1.56,abs(gap))
  rut=fade(.731,.258,abs(abs(gap)-1.128))
  linecolour=blend(np.array([98,92,55],'f'),np.array([167,144,106],'f'),(.168+.832*rut)[...,None])
  linecolour*=(.957+.07*broad+.094*grain)[...,None]
  shade=blend(shade,linecolour,track[...,None])
  opacity=np.maximum(opacity,track)
  kind[abs(gap)<5.1]=1
  kind[(gap>-9.3)&(gap<=-5.1)]=11
  # Cross-lanes terminate at an actual house or a shared aggregate yard.
  for at,d,height,plan in farms:
   if side*d<0 or abs(d)>np.max(v)+91:continue
   area=np.s_[:,max(0,at-start-164):at-start+164]
   xx=s[area]-at
   dv=v-abs(d)
   rough=grain[area]
   edge=np.maximum(abs(xx)-49,abs(dv)-30)+rough*.674+1.26*broad[area]
   lane=abs(xx+.129*dv+3.1*np.sin(dv*.043)+rough*.195)
   apron=fade(8,-6,edge)
   court=fade(11.42,7.56,abs(dv)+rough)*fade(48,39,abs(xx)+rough)
   link=fade(3.86,1.68,lane)*fade(-1.77,.67,gap[area])*fade(7,3,dv)
   hard=np.maximum(link,court)
   fill=np.maximum(hard,apron)
   patch=blend(np.array([93,97,46],'f'),np.array([156,137,108],'f'),hard[...,None])
   patch*=((.956+.065*broad[area]+.055*rough)*(.962+.117*fade(.87,.341,abs(lane-1.11))))[...,None]
   shade[area]=blend(shade[area],patch,fill[...,None])
   opacity[area]=np.maximum(opacity[area],fill)
   kind[area][(link>.01)|(edge<11)]=9
  for at,d in turbines:
   if side*d<0 or abs(d)>np.max(v)+68 or abs(d)<np.min(v)-68:continue
   area=np.s_[:,max(0,at-start-72):at-start+72]
   xx=s[area]-at
   dist=np.hypot(xx,v-abs(d))
   pad=fade(13.5,10.2,dist+.37*grain[area])
   shade[area]=blend(shade[area],np.array([127,124,111],'f'),pad[...,None])
   opacity[area]=np.maximum(opacity[area],pad)
   kind[area][pad>.076]=1
  Z[y:end,:,:3]=np.clip(shade+.5,1,255)
  Z[y:end,:,3]=np.uint8(255*opacity*ext+.5)
  kind[ext<.58]=0
  codes[y//2:end//2,:,0]=kind[::2,::2]
  cov=opacity*(1-.82*tram)*fade(.54,.91,tone)
  growth[y//2:end//2]=np.uint8(np.clip(cv.resize(cov,(w//2,32),interpolation=cv.INTER_AREA),0,1)*255+.5)
  codes[y//2:end//2,:,1]=np.uint8(np.clip(margin[::2,::2]*4,0,255))
out=root/'Textures'/'acre.png'
Image.fromarray(Z).save(out,compress_level=2)
mipmap(out,True)
with open(root/'Textures'/'acre.dat','wb') as f:
 codes.tofile(f)
 np.array(roads,dtype='<f4').tofile(f)
 growth.tofile(f)
generated=root/'World'/'Grenze.cs'
generated.write_text("""// Generated by Tools/flur.py. Agricultural yards on the signed road survey.
namespace Kammweg;
public static partial class Arable
{
    internal record struct Yard(int S,int Side, float Height,int Plan);
    internal static readonly Yard[] Farms=[
"""+',\n'.join('        new(%d,%d,%.2ff,%d)'%g for g in farms)+"""];
}
""",encoding="utf-8")
print("Field sheet",Z.shape, "parcels",np.bincount(codes[:,:,0].ravel()),len(farms),"yards")
