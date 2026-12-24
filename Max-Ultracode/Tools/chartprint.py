"""Buildings, lay-bys and piers. Render the schematic symbols used on the
satnav in plan view. Hillside placement follows the measured road stations."""
from itinerary import *
from math import sin,cos
drawing=np.load(src/'baseplate.npy')
data=np.genfromtxt(src/'path.csv',delimiter=',',names=True)
def section(s):
    v=data[int(round(s/10))%3000]
    f=np.array([v['fx'],v['fz']])/unit
    r=np.array([-f[1],f[0]])
    q=N/2+np.array((v['x'],v['z']))/unit+f*(s-10*round(s/10))
    return q,r,f
def at(v):return tuple(np.int32(v+.5))
def line(u,v,c,w=1):
    cv.line(drawing,at(u),at(v),c,w,cv.LINE_AA)
def pad(p,a,b,c):
    cv.fillConvexPoly(drawing,np.int32(np.array([p-a-b,p-a+b,p+a+b,p+a-b])+.5),c,cv.LINE_AA)
def glow(p,r=1):
    cv.circle(drawing,at(p),r,(247,201,133),-1,cv.LINE_AA)
def hut(p,x,z):
    phi=rng.uniform(-.17,.17)
    x,z=x*cos(phi)-z*sin(phi),z*cos(phi)+x*sin(phi)
    a=x*rng.uniform(3.9,6.1)
    b=z*rng.uniform(4.5,9.2)
    pad(p+3,a*1.1,b*1.04,(42,55,42))
    pad(p+.61,a,b,(244,226,183))
    warm=rng.random()>.43
    if sum(a)<0:a*=-1
    pad(p+a*.5,.5*a,b,(147,69,39) if warm else (65,67,71))
    pad(p-a*.5,.5*a,b,(231,139,92) if warm else (132,137,138))
    line(p-b,p+b,(228,204,182))
    glow(p+a,1)
def village(start,end,side,clusters):
    cross=None
    for s in np.arange(start,end,23.):
        q,x,z=section(s)
        edge=q+x*side*(16 if start>3900 else 22)
        if cross is not None:
            line(cross,edge,(116,103,84),3)
            line(cross,edge,(205,188,154))
        cross=edge
        for j in range(clusters):
            if rng.random()>.71:continue
            building=edge+x*side*(13+24*j+rng.uniform(-3,6)+6*sin(s*.019+j*.4))+z*rng.uniform(-5,5)
            if j==0:line(edge,building,(169,166,135),2)
            if start==7600:line(edge,building,(129,128,117),5)
            hut(building,x,z)
for row in [(3680,4170,-1,3),(3940,4160,1,1),(7600,8040,1,1),(24800,25750,-1,2),(25490,25740,1,2),
            (26600,26970,-1,3),(26600,26970,1,2),(21460,21830,-1,1),(16940,17170,-1,1),
            (840,1240,1,1),(23880,23970,-1,1),(27740,27970,1,2),(1870,2000,-1,1)]:
    village(*row)
for s in np.arange(12620,15800,83):
    q,x,z=section(s)
    quay=43+36*sat(s,13985.,14480.)+12*sat(s,12920.,12600.)-9*sat(s,15150.,15560.)
    a=q+x*(quay+2)
    pad(a,4*x,41*z,(168,176,167))
    for k in range(5):line(a+x*5+z*(k-2)*16,a+x*8+z*(k-2)*16,(230,195,84),2)
    for k in range(2):
        wh=q-x*(39+53*k)+z*rng.uniform(-9,9)
        pad(wh+6,x*18,z*28,(56,68,67))
        pad(wh,x*18,z*28,(218,213,201))
        for j in range(8):
            c=wh+x*(j-3.5)*4.3
            pad(c,x*1.9,z*28,(185,184,179))
            line(c+x*1.83-z*28,c+x*1.83+z*28,(118,131,137),1)
    for j in range(6):
        for k in range(int((quay-12)/9)):
            if rng.random()<.29:continue
            c=q+x*(13+9*k)+z*(j-2.5)*13
            color=[(119,85,62),(126,160,169),(171,74,46),(63,105,129),(197,164,92)][rng.integers(5)]
            pad(c+1.6,x*2.7,z*5.2,(44,55,60))
            pad(c,x*2.7,z*5.2,color)
    if s%3==1:
        for i in [-1,1]:
            line(a+x*43+z*6*i,a-x*14+z*6*i,(34,75,84),3)
            line(a+x*39+z*6*i,a-x*14+z*6*i,(215,171,66),1)
        pad(a,x*16,z*7,(135,160,167))
        pad(a,x*8,z*3,(51,86,94))
        glow(a+x*6)
for s in [12917,13235,13640,14010,14425,15110,15490]:
    q,x,z=section(s)
    p=q+x*(73 if s<14000 else 104)
    pad(p,x*11,z*71,(28,55,67))
    pad(p+x,x*10,z*70,(197,200,192))
    for i in range(-3,4):
        for j in range(9):
            c=p+x*i*2.66+z*(j-4)*12.8
            col=[(169,67,54),(99,113,102),(185,170,136),(55,100,120)][rng.integers(4)]
            pad(c,x*1.22,z*6.02,col)
    pad(p-z*58,x*9,z*5,(233,231,211))
    for i in [-1,1]:glow(p-z*56+x*9*i,2)
for start,end in [(1600,1970),(4430,4720),(8770,9500),(11740,11940),(27100,27250)]:
    for s in range(start,end,47):
        q,x,z=section(s)
        pad(q+3,x*8,z*1.9,(24,46,57))
        pad(q,x*8,z*1.8,(163,167,154))
        for i in [-1,1]:glow(q+x*8*i)
# No navigation path is baked into this texture: the live course is an overlay.
out=tex/'itinerary.jpg'
Image.fromarray(drawing).save(out,quality=94,subsampling=0)
mipmap(out)
for s in [1060,3800,7600,9250,13680,17100,25200]:
    q,x,z=section(s)
    p=q+180*z
    l,r=at(p)
    sample=Image.fromarray(drawing[r-380:r+380,l-380:l+380])
    sample.save(src/('tile-'+str(s)+'.jpg'),quality=92)
print('Scale:',unit,'m','size:',out.stat().st_size)
