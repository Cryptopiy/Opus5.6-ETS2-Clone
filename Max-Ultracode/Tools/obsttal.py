"""Plot the orchards, hedges, fields and village drives along the Steinbach.
The following spline defines the wet centre and surface level in metres.
The map runs from km 23 on a 1 m grid, common to the terrain and scatter.
"""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.interpolate import PchipInterpolator
import cv2 as cv
from prepare import mipmap
cv.setNumThreads(2)
out=Path('Source/Textures')
seed=np.random.default_rng(375172)
origin=23000
W=5632
H=2048
# Ladder from the high pastures. Last points follow the low meadow past the village.
brook=[
 (24598,673,74.3),(24681,509,61.25),(24727,348,49.84),(24786,294,43.97),
 (24804,268,42.33),(24864,224,38.04),(24932,160,34.41),(24996,133,33.16),
 (25047,127,32.36),(25092,95,31.12),(25113,84,30.23),(25137,52,29.24),
 (25173,38,28.76),(25209,21.6,28.1),(25231,16.3,27.92),(25266,21.1,27.68),
 (25304,14.4,27.23),(25340,17.4,26.98),(25372,15.2,26.5),(25406,30.2,26.1),
 (25439,42.7,25.9),(25480,39.8,25.5),(25530,62,24.8),(25572,95,24.22),
 (25636,156,22.94),(25674,173,22.17),(25697,223,21.65),(25712,247,20.36),
 (25764,329,15.61),(25858,470,11.21),(25959,724,7.23),(25998,952,4.22)]
xx,yy,zz=np.array(brook).T
def channel():
 s=np.arange(24600,26000.01,.5)
 off=PchipInterpolator(xx,yy)(s)+.512*np.sin(.1811*s+.62)+.222*np.cos(.296*s+1.94)
 grade=np.gradient(off,.5)
 surface=PchipInterpolator(xx,zz)(s)-.016*np.sin(.19*s-.55)
 reach=2.95+.544*np.cos(.12431*s)+.362*np.sin(.05481*s+.632)+.171*np.sin(.3681*s+.198)
 reach+=1.3*(np.abs(grade)>.663)
 return np.column_stack((off,1/np.hypot(1,grade),surface,reach)).astype('<f4')
ch=channel()
# Lanes on each side behind the main buildings, and their satellite hamlets.
ways={-1:[(23500,67),(23710,75),(23965,86),(24180,102),(24460,90),(24747,87),
          (24953,62),(25146,57),(25268,58),(25324,70),(25385,76),(25445,61),
          (25564,59),(25676,49),(25825,73),(26016,96),(26211,167),(26322,173),
          (26541,106),(26851,96),(26995,105),(27106,168),(27216,179),(27471,153),(27755,129),(28100,105)],
       1:[(23500,106),(23884,130),(24102,127),(24221,151),(24436,149),(24567,117),(24636,103),
          (24892,78),(25040,55),(25174,91),(25346,113),(25449,121),(25622,82),
          (25711,51),(26063,114),(26185,112),(26304,92),(26450,60),(26560,65),(26790,49),
          (26985,68),(27153,154),(27283,127),(27504,107),(27800,180),(28200,150)]}
# Point where each lane turns into a track. The lane joins the main road on farm aprons.
roads={-1:[23755,24081,24369,24784,25198,25479,25792,26322,26550,26932,27451,27676],
        1:[23710,23976,24168,24422,24692,24803,25059,25336,25513,25818,26153,26465,26667,26936,27426]}
# A parcel value describes harvested grain (2), standing crops (3/4), orchards (5),
# hay meadows (8), fallow strips (7), rough hedges (11) and woodlots (0).
near={1:[(23570,0),(23723,2),(23914,8),(23976,5),(24168,2),(24305,2),(24422,8),(24509,5),
         (24692,2),(24803,2),(24912,5),(24968,2),(25059,2),(25128,8),(25336,8),(25513,2),(25634,0),
         (25818,8),(25902,5),(26076,2),(26153,7),(26280,8),(26380,5),(26465,8),(26560,0),
         (27066,8),(27349,5),(27426,2),(27580,8),(27690,0),(27900,0)],
     -1:[(23560,0),(23755,8),(23800,5),(23907,2),(24081,8),(24217,2),(24369,8),(24451,0),
         (24661,5),(24784,8),(24821,0),(25768,8),(25792,2),(25955,5),(26034,2),(26178,8),
         (26322,7),(26403,2),(26550,2),(26679,5),(26740,2),(26932,8),(27061,0),
         (27275,8),(27368,2),(27451,2),(27566,5),(27676,2),(27874,0),(27900,0)]}
def S(a,b,x):
 t=np.clip((x-a)/(b-a),0,1)
 return t*t*(3-2*t)
def mix(a,b,x):return a+(b-a)*x
def select(z,table):return np.array(table,dtype='f')[z]
def grain(scale):
 source=seed.uniform(-1,1,(round(H/scale),round(W/scale))).astype('f')
 return cv.resize(source,(W,H),interpolation=cv.INTER_CUBIC)
terrain=np.zeros((H,W,4),dtype='u1')
code=np.zeros((H,W,2),dtype='u1')
wave,leaf,nib=grain(54),grain(14),grain(2.71)
palette=[[58,73,36],[152,137,112],[193,154,88],[138,136,51],[109,118,46],[102,115,53],
         [109,104,41],[121,82,56],[96,110,48],[99,110,62],[147,133,110],[75,82,42],[79,87,53]]
packed=[]
s=np.arange(origin,origin+W,dtype='f')+.5
for side in [-1,1]:
 nodes,abscissa=np.array(ways[side]).T
 lane=PchipInterpolator(nodes,abscissa)(s)+1.08*np.sin(s*.081+side)+2.22*np.sin(s*.051)
 lane=lane.astype('f')
 packed.append(lane)
 # Variable bands within which parcels are divided obliquely to the local lanes.
 bounds=[lane]
 for row in range(1,7):
  b=lane+row*(134+18*np.sin(.0046*s+.15*row))+27*np.cos(.00961*s+row+side)+47*np.sin(.0062*s+.531*row)
  bounds.append(np.maximum(bounds[-1]+63,b))
 ends=[np.array(near[side])]
 for j in range(len(bounds)):
  ends.append(np.array([(23007+i*194+seed.integers(-49,68),seed.choice([0,2,2,3,4,5,7,8,8,8]))
                        for i in range(31)]))
 for k in range(0,H//2,64):
  i=(H//2+k if side>0 else H//2-k-64)
  ds=((np.arange(i,i+64,dtype='f')+.5-H/2)*side)[:,None]
  noise=wave[i:i+64]
  rough=leaf[i:i+64]
  fleck=nib[i:i+64]
  across=ds-lane
  margin=np.full_like(noise,999)
  turn=noise*0
  category=np.zeros(noise.shape,dtype='u1')
  edge=np.zeros_like(noise)
  hue=np.zeros_like(noise)
  head=np.zeros_like(noise)
  for n,b in enumerate(bounds+[1062]):
   left=(bounds[n-1] if n else 9.18)
   mask=(ds<b)&(ds>=left)
   if not np.any(mask):continue
   at=ds-left
   pivot=ds-6 if n==0 else at
   flex=np.clip(pivot*(.194*np.sin(.0051*s+side*.51+1.23*n)+.059*np.cos(pivot*.021)), -34,34)
   d=flex+np.minimum(1,pivot*.024)*(noise*2.39+rough+.153*fleck)
   cuts,ids=ends[n].T
   test=s+d
   j=np.clip(np.searchsorted(cuts,test)-1,0,len(cuts)-2)
   a=test-cuts[j]
   b2=cuts[j+1]-test
   depth=np.minimum(a,b2)
   closest=np.minimum(at,b-ds)
   gap=np.minimum(depth,closest)
   category[mask]=ids[j[mask]]
   turn[mask]=np.where((j+side*n)%3==0, a*.71+at*.27, at+.047*a)[mask]
   margin[mask]=gap[mask]
   edge[mask]=depth[mask]
   head[mask]=closest[mask]
   hue[mask]=np.sin(j[mask]*17.32143+3.179*n+side)
  fringe=np.minimum(head,edge)-.267*rough
  marked=(np.abs(across)<4.4)
  outward=(1-S(878,1014,ds))*S(23586,23818,s)*(1-S(27672,27970,s))
  outward=outward*S(7.43,11.02,ds+.443*rough)
  # Gently bend tractor rows as they reach either end of a field.
  turns=mix(margin,turn,S(3,8.52,margin))
  lines=.041*np.cos(turns*1.485)+.063*np.cos(turns*.682)
  paired=np.abs(np.abs((turns+12.7)%25.4-12.7)-1.17)
  tram=S(1.02,.261,paired)
  value=(.964+.068*hue+.049*noise+.039*rough+.044*fleck)
  sward=(category==8)|(category==5)
  tilt=np.where(sward,.169,np.where(category==2,.863,.566))
  mul=mix(1,1+(lines-tram*.141)*tilt,S(.157,.882,margin))
  mul*=np.where(sward,.92+.04*np.sin(s*.024+ds*.016)+.092*rough,1.)
  colour=select(category,palette)
  colour*=np.where((category==2),.974+.112*hue,1.)[...,None]
  colour[:,:,1]+=np.where((category==2),-1+7*rough+4*hue,4*hue)
  colour[:,:,2]+=np.where((category==2),6*noise,3*rough)
  colour*=np.clip(value*mul,.613,1.376)[...,None]
  alpha=S(.0,4.6,fringe)*(category>0)
  # Grass balk, ditch and intermittent hedge around the old strip fields.
  balk=(1-S(.79,3.98,fringe))*S(8.76,13,ds)
  colour=mix(colour,np.array([78,87,39],'f')*(.934+.23*noise+.165*rough+.119*fleck)[...,None],balk[...,None])
  alpha=np.maximum(alpha,balk*S(5,-3,margin*-1))
  category[(balk>.71)&(ds>12)&(rough+.46*noise>-.59)]=11
  # The rear paths and side tracks are laid first, then the stream cuts them.
  rear=(S(24826,24912,s)*(1-S(25688,25804,s)) if side<0 else S(26506,26624,s)*(1-S(26952,27084,s)))
  gardens=S(24804,24842,s)*(1-S(25740,25781,s)) if side<0 else np.maximum(
      S(26544,26601,s)*(1-S(26964,27002,s)),S(25622,25665,s)*(1-S(25744,25788,s)))
  settlement=np.maximum(rear*S(35,24,np.abs(across)),gardens*S(29,23,ds))
  alpha*=1-settlement
  category[settlement>.31]=9
  # Farm lanes with worn, double wheel tracks and a soft crown in the centre.
  lateral=np.full_like(alpha,999)
  for cross in roads[side]:
   station=s-cross
   if cross in (25198,25479,26667,26936):
    strip=station+(1.112*np.sin(.129*ds+cross)+.056*ds*np.cos(.046*ds+cross))*S(15,48,ds)
   elif cross==25336:
    strip=station-.112*(ds-18)*S(21,51,ds)
   else:strip=station+.085*ds*np.cos(.024*ds+cross)+S(0,51,ds)*1.32*np.sin(ds*.111)
   lateral=np.minimum(lateral,np.abs(strip)+np.maximum(0,(across-1)*.92))
  patch=np.minimum(abs(across),lateral)
  centre=patch+.119*fleck+.067*rough
  apron=1-S(1.02,3.21,centre)
  tread=S(.963,.13,abs(centre-1.11))
  packed_earth=(.958+.112*fleck+.072*rough)[...,None]*np.array([151,130,103],'f')
  cooler=np.array([129,117,101],'f')*(.926+.124*fleck+.094*rough)[...,None]
  packed_earth=mix(packed_earth,cooler,rear[...,None])
  shade=mix(np.array([105,108,62],'f'),packed_earth,(.44+.51*tread+.182*rear)[...,None])
  colour=mix(colour,shade,apron[...,None])
  alpha=np.maximum(alpha,apron)
  category[patch<4.2]=1
  if side==1 and k<994:
   cols=np.s_[:,24600-origin:26000-origin]
   span=ch[1:-1:2]
   distance=abs(ds-span[:,0])*span[:,1]
   brink=distance-span[:,3]
   percent=S(8,3,brink-.76*rough[cols]-.77*noise[cols])
   alpha[cols]=mix(alpha[cols],.94,percent)
   damp=S(1.31,-.364,brink+.32*fleck[cols]+.177*rough[cols])
   bed=mix(np.array([74,90,41],'f'),np.array([67,59,46],'f'),damp[...,None])*(.967+.216*rough[cols]+.129*fleck[cols])[...,None]
   colour[cols]=mix(colour[cols],bed,percent[...,None])
   category[cols][brink<7.36]=12
  bridge=S(27040,27137,s)*(1-S(27228,27342,s))*S(277,85,ds)
  alpha*=1-bridge
  category[bridge>.21]=0
  category[outward<.23]=0
  distant=S(333,665,ds)*(.612+.248*noise+.14*rough)
  rough_slope=(.21+.46*S(240,595,ds))*S(26880,27750,s)
  fade=np.minimum(1,.125+.83*rough_slope+.74*distant)
  wooded=S(.38,.75,fade+.48*noise+.143*rough)
  groves=np.maximum(wooded,.71*S(260,620,ds)*S(.414,.91,noise))
  alpha*=1-groves
  category[groves>.35]=0
  alpha*=outward
  terrain[i:i+64,:,:3]=np.clip(colour+.5,1,255)
  terrain[i:i+64,:,3]=np.clip(alpha*255+.5,0,255)
  code[i:i+64,:,0]=category
  code[i:i+64,:,1]=np.clip(np.minimum(margin,patch)*4+.5,0,255)
with open(out/'linden.dat','wb') as f:
 code.tofile(f)
 np.array(packed,dtype='<f4').tofile(f)
 ch.tofile(f)
path=out/'linden.png'
Image.fromarray(terrain).save(path,compress_level=2)
mipmap(path,True)
print('Mapped valley',np.bincount(code[:,:,0].ravel()),'bytes',(out/'linden.dat').stat().st_size)
