"""Дальний план из открытых высот AWS Terrain Tiles (terrarium).
Для каждого набора: высоты 513x513 uint16 -> game/data/far_<имя>.bin, normal+маски 2048 -> far_<имя>_n.png, far_<имя>_m.png"""
import io,math,sys,urllib.request as u,concurrent.futures as cf
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd
root=Path(__file__).resolve().parents[1];cache=root/'work/tiles';cache.mkdir(parents=True,exist_ok=True)
SETS={ # lat, lon точки дороги, азимут взгляда (град. от севера), размер км, масштаб высоты, зум
 'alps':(47.203,11.866,174.,24.,1.12,13),
 'fjord':(60.235,6.600,2.,26.,1.0,13),
 'low':(51.62,9.62,150.,26.,1.0,12)}
def tile(z,x,y):
    p=cache/f'{z}_{x}_{y}.png'
    if not p.exists():
        p.write_bytes(u.urlopen(u.Request(f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png',headers={'User-Agent':'asset-fetch/1.0'}),timeout=60).read())
    a=np.asarray(Image.open(p).convert('RGB')).astype(np.float64)
    return a[...,0]*256+a[...,1]+a[...,2]/256-32768
def grid(name,n):
    lat,lon,az,km,_,z=SETS[name]
    half=km*500.;t=np.linspace(-half,half,n)
    X,Z=np.meshgrid(t,t)               # X вправо, Z назад; вперёд = -Z
    a=math.radians(az);f=-Z
    east=X*math.cos(a)+f*math.sin(a);north=-X*math.sin(a)+f*math.cos(a)
    la=lat+north/111320.;lo=lon+east/(111320.*math.cos(math.radians(lat)))
    s=2**z*256;px=(lo+180)/360*s;r=np.radians(la);py=(1-np.log(np.tan(r)+1/np.cos(r))/math.pi)/2*s
    x0,x1=int(px.min()//256),int(px.max()//256);y0,y1=int(py.min()//256),int(py.max()//256)
    ids=[(x,y) for y in range(y0,y1+1) for x in range(x0,x1+1)]
    with cf.ThreadPoolExecutor(12) as ex:tl=list(ex.map(lambda q:tile(z,*q),ids))
    big=np.zeros(((y1-y0+1)*256,(x1-x0+1)*256))
    for (x,y),t2 in zip(ids,tl):big[(y-y0)*256:(y-y0+1)*256,(x-x0)*256:(x-x0+1)*256]=t2
    return nd.map_coordinates(big,[py-y0*256-.5,px-x0*256-.5],order=3,mode='nearest'),half
for name in (sys.argv[1:] or SETS):
    H,half=grid(name,2048);vs=SETS[name][4]
    base=np.median(H[1000:1048,1000:1048]);H=(H-base)*vs
    step=2*half/2047
    gz,gx=np.gradient(nd.gaussian_filter(H,.6),step)
    n=np.dstack([-gx,np.ones_like(H),-gz]);n/=np.linalg.norm(n,axis=2,keepdims=True)
    slope=n[...,1]
    curv=nd.gaussian_filter(H,2)-nd.gaussian_filter(H,14)       # гребень +, ложбина -
    ao=np.clip(.72+curv/70.,.25,1.)
    rng=np.random.default_rng(4);nse=sum(nd.gaussian_filter(rng.standard_normal(H.shape),q)*q*w for q,w in[(2,.5),(7,.8),(24,1.)])
    nse/=nse.std()
    alt=H+base*0
    tree={'alps':900.,'fjord':620.,'low':9e9}[name];snow={'alps':960.,'fjord':1080.,'low':9e9}[name]
    forest=1/(1+np.exp((alt-tree-nse*70)/60))
    forest*=1/(1+np.exp((.62-slope)*22))                          # на стенах леса нет
    meadow=1/(1+np.exp((.955-slope-nse*.012)*80))*(1/(1+np.exp((nse*.9+.35)*-3)))
    forest*=1-meadow*{'alps':.9,'fjord':.55,'low':.75}[name]
    sn=1/(1+np.exp((snow+260*np.clip(curv/25,-1,1)+nse*60-alt)/70))*np.clip((slope-.42)/.25,0,1)
    Image.fromarray((np.dstack([n[...,0]*.5+.5,n[...,2]*.5+.5,ao])*255).clip(0,255).astype('u1')).save(root/f'game/data/far_{name}_n.png')
    Image.fromarray((np.dstack([forest,meadow,sn])*255).clip(0,255).astype('u1')).save(root/f'game/data/far_{name}_m.png')
    small=nd.map_coordinates(nd.gaussian_filter(H,1.4),np.meshgrid(np.linspace(0,2047,513),np.linspace(0,2047,513),indexing='ij'),order=1)
    np.concatenate([[small.min(),small.max(),half,513.],small.ravel()]).astype('<f4').tofile(root/f'game/data/far_{name}.bin')
    print(name,'base',round(base),'range',H.min().round(),H.max().round())
    sh=np.clip(n@np.array([-.55,.6,.58]),0,1)*ao
    col=np.array([[.20,.25,.15]])*forest[...,None]+np.array([[.42,.5,.24]])*(1-forest[...,None])
    rock=np.clip((.8-slope)/.2,0,1)[...,None]*(1-forest[...,None]);col=col*(1-rock)+.45*rock;col=col*(1-sn[...,None])+.95*sn[...,None]
    Image.fromarray((np.clip(col*sh[...,None]*1.5,0,1)**.6*255).astype('u1')).resize((700,700)).save(root/f'work/far_{name}.jpg')
