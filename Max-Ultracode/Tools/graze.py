"""Anatomical envelope for the near Simmental herd. Dimensions in metres.
The silhouette curves are modelled by hand. Blend overlapping muscle groups
before meshing, then estimate the diffuse visibility of their folds.
"""
from pathlib import Path
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import map_coordinates, gaussian_filter
from skimage.measure import marching_cubes
from fast_simplification import simplify
from embreex import rtcore_scene, mesh_construction
import struct
root=Path(__file__).resolve().parents[1]
dx=.0063
axes=[np.arange(a,b,dx,dtype=np.float32) for a,b in [(-1.031,1.781),(-.084,1.831),(-.49,.491)]]
size=tuple(map(len,axes))
dist=np.full(size,2.,np.float32)
X,Y,Z=np.ix_(*axes)
def merge(data,dom,k=.079):
    dst=dist[dom]
    h=np.maximum(k-np.abs(data-dst),0)
    dst[:]=np.minimum(dst,data)-(.25/k)*h*h
def inside(axis,a,b):return slice(axis.searchsorted(a),axis.searchsorted(b))
def loft(rows,power=2.,k=.06):
    t,top,bot,wide=np.asarray(rows).T
    dom=(inside(axes[0],t[0],t[-1]),slice(None),slice(None))
    x=X[dom]
    def f(a):return PchipInterpolator(t,a)(x).astype('f')
    high=f(top)
    low=f(bot)
    mid=(high+low)*.5
    dep=(high-low)*.5
    w=f(wide)
    y=(Y-mid)/dep
    z=Z/w
    v=(np.abs(y)**power+np.abs(z*(1.-.048*np.clip(y,-1,1)))**power)**(1/power)
    merge((v-1)*np.minimum(dep,w),dom,k)
def muscle(rows,side,k):
    t,a,b,w,h=np.asarray(rows).T
    dom=(slice(None),inside(axes[1],t[0],t[-1]),slice(None))
    y=Y[dom]
    def f(d):return PchipInterpolator(t,d)(y).astype('f')
    rx,rz=f(w),f(h)
    vals=np.hypot((X-f(a))/rx,(Z-side*f(b))/rz)
    merge((vals-1)*np.minimum(rx,rz),dom,k)
def mass(cx,cy,cz,rx,ry,rz,a=0,k=.031,refine=1.):
    pad=1.5*max(rx,ry,rz)+k
    dom=tuple(inside(t,m-pad,m+pad) for t,m in zip(axes,(cx,cy,cz)))
    x,y,z=np.ix_(*(t[d]-m for t,m,d in zip(axes,(cx,cy,cz),dom)))
    c,s=np.cos(a),np.sin(a)
    d=np.sqrt(((x*c+y*s)/rx)**2+((y*c-x*s)/ry)**2+(z/rz)**2)
    if refine>=0:merge((d-1)*min(rx,ry,rz)*refine,dom,k)
    else:
        dst=dist[dom]
        dst+=float(-refine)*np.exp(-d*d)
loft([(-.943,1.246,1.225,.014),(-.926,1.303,1.071,.104),(-.896,1.336,.916,.164),
      (-.831,1.374,.794,.218),(-.727,1.409,.69,.27),(-.632,1.433,.662,.298),
      (-.555,1.439,.626,.311),(-.468,1.42,.605,.299),(-.366,1.407,.581,.318),
      (-.232,1.399,.552,.37),(-.096,1.391,.55,.387),(.047,1.386,.568,.378),
      (.141,1.394,.593,.357),(.26,1.423,.645,.308),(.377,1.454,.691,.276),
      (.482,1.454,.714,.234),(.568,1.432,.775,.202),(.666,1.369,.875,.125),
      (.714,1.264,1.121,.045),(.719,1.193,1.163,.009)],2.071)
# Lumbar ridge, point of hip, the barrel behind the elbow, fore and hind quarters.
mass(-.29,1.391,0,.481,.028,.052,-.026,.028)
for s in (-1,1):
    mass(-.583,1.259,s*.261,.128,.139,.054,.168,.053)
    mass(-.403,1.117,s*.292,.088,.14,.088,-.41,.039,-.029)
    mass(-.463,1.037,s*.303,.039,.127,.065,-.313,.023,-.009)
    for i in range(5):mass(-.283+.092*i,1.138,s*(.317+.007*i),.03,.187,.041,.354,.02,-.009)
    slide=-.088*s
    fore=.453+slide
    muscle([(.032,fore+.022,.183,.017,.024),
        (.084,fore+.013,.183,.058,.046),(.136,fore-.007,.183,.053,.05),
        (.164,fore-.025,.182,.058,.049),(.201,fore-.024,.18,.049,.043),
        (.285,fore-.017,.18,.042,.034),(.386,fore-.141*slide,.186,.047,.046),
        (.433,fore-.24*slide,.188,.064,.053),(.476,fore-.30*slide,.191,.068,.061),
        (.49,fore-.347*slide,.191,.068,.056),(.574,fore-.53*slide-.011,.206,.067,.067),
        (.675,fore-.77*slide-.046,.201,.105,.094),(.762,.36,.19,.148,.118),
        (.879,.382,.206,.161,.119),(.973,.441,.204,.189,.128),
        (1.094,.443,.202,.176,.125),(1.205,.394,.199,.157,.102),
        (1.335,.365,.171,.118,.089),(1.418,.374,.123,.062,.032),
        (1.424,.38,.115,.008,.01)],s,.066)
    # Shoulder blade and outside tendon.
    mass(.347,1.126,s*.288,.055,.188,.037,.393,.038)
    mass(fore-.038-.34*slide,.465,s*.19,.039,.037,.046,-.2,.03)
    slide=.077*s
    rear=-.748+slide
    muscle([(.032,rear+.016,.192,.021,.022),(.08,rear+.001,.194,.058,.053),
        (.126,rear-.008,.193,.054,.052),(.165,rear-.025,.194,.059,.054),
        (.207,rear-.023,.192,.05,.046),(.299,rear-.036,.191,.043,.039),
        (.383,rear-.048,.188,.051,.041),(.454,rear-.048,.193,.078,.054),
        (.493,rear-.033,.197,.079,.063),(.577,rear-.29*slide+.014,.202,.087,.078),
        (.66,-.656+slide*.39,.192,.136,.096),(.752,-.623,.193,.166,.111),
        (.834,-.651,.208,.204,.119),(.947,-.695,.204,.21,.128),
        (1.088,-.713,.219,.197,.136),(1.206,-.732,.212,.165,.129),
        (1.318,-.698,.182,.151,.117),(1.379,-.667,.148,.072,.067),
        (1.396,-.65,.147,.011,.014)],s,.069)
    mass(rear-.107,.479,s*.19,.037,.062,.042,-.13,.027)
    mass(-.765+slide*.21,.696,s*.185,.073,.198,.087,-.38,.048)
    mass(-.817,1.12,s*.24,.071,.203,.072,-.213,.061)
    mass(-.73,.936,s*.321,.052,.176,.059,-.11,.02,-.017)
    mass(-.484,.813,s*.298,.109,.13,.062,-.321,.052)
# Sloping neck, dewlap and throat folds. The collar lies at x=.85.
loft([(.295,1.21,.951,.025),(.391,1.393,.818,.164),(.533,1.441,.792,.205),
      (.61,1.445,.786,.216),(.703,1.456,.818,.193),(.783,1.476,.902,.17),
      (.843,1.498,.972,.156),(.911,1.533,1.038,.144),(.989,1.565,1.096,.137),
      (1.071,1.594,1.168,.116),(1.152,1.503,1.204,.108),(1.231,1.402,1.298,.063),
      (1.244,1.374,1.363,.012)],2.11,.068)
mass(.706,.871,0,.221,.103,.08,.523,.047)
for i in range(4):
    mass(.659+i*.051,.864+i*.035,0,.048,.109,.061,.17,.032)
for s in (-1,1):
    for i in range(5):
        mass(.603+i*.046,1.093+i*.028,s*(.212-i*.013),.018,.217,.041,.124+i*.04,.025,-.013)
    mass(.961,1.206,s*.101,.123,.125,.043,.24,.055)
# Cheeks, brow ridges, mandibular angle and nasal bones.
loft([(1.026,1.573,1.499,.016),(1.076,1.666,1.308,.086),
      (1.134,1.709,1.222,.135),(1.223,1.713,1.178,.154),
      (1.283,1.696,1.158,.158),(1.33,1.631,1.146,.149),
      (1.39,1.537,1.133,.128),(1.448,1.452,1.119,.119),
      (1.501,1.39,1.117,.114),(1.561,1.341,1.122,.113),
      (1.589,1.281,1.139,.11),(1.623,1.229,1.18,.071),
      (1.626,1.211,1.197,.01)],2.41,.043)
mass(1.19,1.673,0,.115,.053,.098,-.11,.022)
mass(1.47,1.388,0,.157,.034,.071,-.83,.027)
for s in (-1,1):
    mass(1.202,1.321,s*.103,.104,.108,.073,-.492,.058)
    mass(1.294,1.543,s*.132,.099,.062,.051,-.403,.026)
    mass(1.335,1.489,s*.165,.048,.029,.035,-.134,.028,-.022)
    mass(1.361,1.446,s*.118,.082,.041,.037,-.349,.027)
    mass(1.439,1.232,s*.09,.124,.044,.031,-.362,.037)
    mass(1.565,1.188,s*.082,.076,.056,.049,-.041,.018)
# Complete the nose and jaw with the same skin, then carve the two nostrils
# along their upward and outward axis. The corners of the mouth curl back.
mass(1.619,1.203,0,.079,.084,.104,-.121,.034)
mass(1.597,1.129,0,.056,.046,.102,-.11,.019)
mass(1.585,1.093,0,.073,.032,.099,-.18,.012)
for side in (-1,1):
    mass(1.631,1.187,.063*side,.06,.062,.07,.07,.028)
    mass(1.63,1.226,.074*side,.061,.049,.054,-.41,.016)
    mass(1.529,1.145,.077*side,.087,.031,.039,-.251,.032)
    mass(1.328,1.486,.144*side,.046,.031,.028,-.173,.019)
    mass(1.352,1.504,.163*side,.04,.019,.019,-.23,.024)
    mass(1.345,1.452,.123*side,.074,.019,.024,-.191,.032)
    mass(1.29,1.654,.041*side,.075,.031,.029,-.782,.021)
    for i in range(5):mass(1.155+i*.043,1.304-.021*i,.172*side,.019,.082,.022,.343,.023,-.006)
    for i in range(6):mass(1.355+i*.016,1.333-.022*i,.129*side,.042,.016,.018,-.179,.012,-.005)
dom=(slice(axes[0].searchsorted(1.433),None),inside(axes[1],1.006,1.35),slice(None))
x,y,z=np.ix_(*(t[d] for t,d in zip(axes,dom)))
sx=x-1.675
sy=y-1.231
sz=np.abs(z)-.082
nostril=np.sqrt(((sx*.77+sz*.637)/.054)**2+((sy+.112*sx+.15*sz)/.019)**2+((sz*.77-sx*.637-.332*sy)/.029)**2)
def carve(blade,width):
    src=dist[dom]
    h=np.maximum(width-np.abs(src+blade),0)
    src[:]=np.maximum(src,-blade)+h*h*(.25/width)
carve((nostril-1)*.025,.0066)
lip=np.sqrt(((x-1.661)/.152)**2+((np.abs(z)-.041)/.099)**2+
    ((y-1.117-.036*(1.671-x)-.021*(np.abs(z)/.13)**2)/.0087)**2)
carve((lip-1)*.021,.009)
dist[dom]+=.00466*np.exp(-((y-1.194)/.057)**2-(z/.013)**2-((x-1.686)/.031)**2)
print('volume',size,flush=True)
dist=gaussian_filter(dist,.81)
vert,faces,n,values=marching_cubes(dist,level=0,allow_degenerate=False,gradient_direction='ascent')
vert=vert*dx+np.array(list(a[0] for a in axes))
print('raw faces',len(faces))
p,f=simplify(vert,faces,target_count=24960,agg=5.94)
p=p.astype('f')
f=f.astype('<i4')
def samples(data):
    q=(p-np.array(list(a[0] for a in axes)))/dx
    return map_coordinates(data,q.T,order=1,mode='nearest')
def unit(a):
    d=np.linalg.norm(a,axis=-1,keepdims=True)
    return a/np.maximum(d,1e-8)
def tri(a):
    x,y,z=p[a[:,0]],p[a[:,1]],p[a[:,2]]
    return np.cross(y-x,z-x)
norm=unit(np.array([samples(np.gradient(dist,axis=i)) for i in range(3)]).T.copy())
if np.sum(tri(f)*norm[f[:,0]])<0:f[:,[1,2]]=f[:,[2,1]]
s=rtcore_scene.EmbreeScene()
mesh=mesh_construction.TriangleMesh(s,p[f].copy())
tangent=unit(np.cross(np.eye(3,dtype='f')[np.argmin(np.abs(norm),axis=1)],norm))
rot=np.stack([tangent,np.cross(norm,tangent),norm],axis=1)
count=168
i=(np.arange(count,dtype='f')+.5)
a=i*np.float32(2.39996323)
rad=np.sqrt(i/count)
rays=np.stack([rad*np.cos(a),rad*np.sin(a),np.sqrt(1-i/count)],axis=1)
dirs=np.matmul(rays,rot).reshape(-1,3)
start=np.repeat(p+.00215*norm,count,axis=0)
d=s.run(start,dirs,dists=np.full(len(start),.444,np.float32),query='DISTANCE')
energy=np.mean(1.-(1.-np.minimum(d,.444).reshape(-1,count)/.444)**2.71,axis=1)
with (root/'Source/Textures/simmental.dat').open('wb') as out:
    out.write(struct.pack('<ii',len(p),len(f)))
    out.write(np.column_stack((p,norm,energy)).astype('<f4').tobytes())
    out.write(f.tobytes())
print('reduced',len(p),len(f),'normal',np.round(np.linalg.norm(norm,axis=1).min(),3),
      'visibility',np.quantile(energy,[0,.02,.1,.5,.95]))
from scipy.spatial import cKDTree
tree=cKDTree(p)
for level,budget in [(1,8080),(2,2224)]:
    q,g=simplify(p.copy(),f.copy(),target_count=budget,agg=5.61)
    q=q.astype('f')
    side,idx=tree.query(q,k=4)
    weights=1./(1.e-7+side**2)
    weights/=weights.sum(1,keepdims=True)
    normal=unit(np.sum(norm[idx]*weights[:,:,None],axis=1))
    value=np.sum(energy[idx]*weights,axis=1)
    with (root/f'Source/Textures/simmental{level}.dat').open('wb') as out:
        out.write(struct.pack('<ii',len(q),len(g)))
        out.write(np.column_stack((q,normal,value)).astype('<f4').tobytes())
        out.write(g.astype('<i4').tobytes())
    print('level',level,len(g),'p95 closest mm',round(np.quantile(side[:,0],.95)*1000,3))
