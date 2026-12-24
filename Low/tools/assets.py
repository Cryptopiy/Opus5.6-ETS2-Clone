# Готовит материалы игры из исходников Poly Haven (CC0), лежащих в tmp/ph. Запуск: python tools/assets.py
import os; os.environ["OPENCV_IO_ENABLE_OPENEXR"]="1"
import cv2,json,math,random,shutil,subprocess
import numpy as np
P='tmp/ph/'; O='src-claude/a/'
random.seed(4); np.random.seed(4)
def fetch(asset,key,res,ext,dst):
    if os.path.exists(dst): return
    d=json.load(open(P+f'files_{asset}.json',encoding='utf8')); subprocess.run(['curl','-s','-m','120','-A','asset-fetch/1.0',d[key][res][ext]['url'],'-o',dst])
# ---- небо
sky={}
for n,a in dict(day='kloofendal_48d_partly_cloudy',cloudy='kloofendal_38d_partly_cloudy',overcast='kloofendal_overcast',storm='overcast_soil',sunset='belfast_sunset',dawn='kloppenheim_06').items():
    im=cv2.imread(P+f'h/{a}_puresky.hdr',cv2.IMREAD_UNCHANGED).astype(np.float32); H,W=im.shape[:2]
    lum=im@np.array([.07,.72,.21],np.float32); small=cv2.GaussianBlur(np.minimum(lum,1e5),(0,0),6)
    y,x=np.unravel_index(np.argmax(small[:H//2]),(H//2,W)); 
    top=im[:H//2]; w=np.sin(np.linspace(0.001,np.pi/2,H//2))[:,None]
    m=float((np.minimum(lum[:H//2],20)*w).sum()/(w.sum()*W)); im/=m
    hz=np.minimum(im[int(H*.47):int(H*.497)],4); cols=[hz[:,int(W*k/8):int(W*(k+1)/8)].reshape(-1,3).mean(0)[::-1].tolist() for k in range(8)]
    zen=np.minimum(im[:H//6],4).reshape(-1,3).mean(0)[::-1].tolist()
    sky[n]=dict(u=x/W,el=90-180*(y+.5)/H,horizon=cols,zenith=zen,mean=m)
    crop=im[:int(H*.54)]; enc=np.power(crop/(crop+1),1/2.2)*255
    cv2.imwrite(O+f'sky_{n}.jpg',np.clip(enc,0,255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,92])
    print(n,round(sky[n]['u'],3),round(sky[n]['el'],1),[round(v,2) for v in zen],m)
json.dump(sky,open(O+'sky.json','w'))
# ---- поверхности: цвет и (nx,ny,шероховатость)
def pack(name,dst,size=1024,tone=None):
    d=cv2.resize(cv2.imread(P+f't/{name}_d.jpg'),(size,size),interpolation=cv2.INTER_AREA)
    if tone is not None:
        f=d.astype(np.float32); g=f.mean(2,keepdims=True); f=(g+(f-g)*tone[0])*np.array(tone[1][::-1],np.float32); d=np.clip(f,0,255).astype(np.uint8)
    n=cv2.resize(cv2.imread(P+f't/{name}_n.jpg'),(size,size),interpolation=cv2.INTER_AREA); r=cv2.resize(cv2.imread(P+f't/{name}_r.jpg',0),(size,size),interpolation=cv2.INTER_AREA)
    cv2.imwrite(O+dst+'_d.jpg',d,[1,90]); cv2.imwrite(O+dst+'_n.jpg',np.dstack([r,n[:,:,1],n[:,:,2]]),[1,92])
pack('asphalt_04','asphalt',2048,(.5,(.8,.8,.82)))
pack('leafy_grass','grass',1024,(.8,(.42,.56,.34))); pack('withered_grass','dry',1024,(.85,(.62,.64,.42)))
pack('forest_leaves_03','forest',1024,(.8,(.9,.88,.75))); pack('forrest_ground_01','moss',1024,(.9,(.8,.92,.68)))
pack('rock_face_04','rock',1024,(.35,(1.15,1.15,1.15))); pack('rock_face_03','cliff',1024,(.28,(1.02,1.05,1.08)))
pack('gravel_stones','gravel',1024,(.5,(1.35,1.32,1.25))); pack('snow_02','snow',1024,(.4,(1,1,1)))
pack('concrete_floor_worn_001','concrete',1024,(.6,(1.25,1.23,1.18))); pack('church_bricks_03','brick'); pack('rock_wall_10','stone',1024,(.75,(1.35,1.3,1.18)))
pack('grey_roof_tiles_02','slate',1024,(.6,(.72,.72,.76))); pack('clay_roof_tiles_02','clay',1024,(.72,(.8,.8,.8))); pack('corrugated_iron_02','iron')
pack('grey_plaster_02','plaster',1024,(.5,(1.5,1.46,1.36))); pack('fabric_leather_01','leather',512,(0,(1,1,1))); pack('weathered_brown_planks','planks')
# ---- листва
def rgba(asset,dk,ak,res='2k'):
    fd,fa=P+f'm/{asset}_{res}_d.jpg',P+f'm/{asset}_{res}_a.png'
    fetch(asset,dk,res,'jpg',fd); fetch(asset,ak,res,'png',fa)
    a=cv2.imread(fa,0); d=cv2.imread(fd); a=cv2.resize(a,(d.shape[1],d.shape[0])); return np.dstack([d,a])
def crop(im,x0,y0,x1,y1):
    h,w=im.shape[:2]; c=im[int(y0*h):int(y1*h),int(x0*w):int(x1*w)].copy()
    n,l,s,_=cv2.connectedComponentsWithStats((c[:,:,3]>90).astype(np.uint8)); k=1+np.argmax(s[1:,4]); x,y,ww,hh=s[k][:4]; m=cv2.dilate((l==k).astype(np.uint8),np.ones((3,3)))
    c[:,:,3]=c[:,:,3]*m; return c[y:y+hh,x:x+ww]
def paste(dst,src,px,py,ang,size,ax=.5,ay=1,shade=1.,flip=False,tint=(1,1,1)):
    s=src[:,::-1] if flip else src; h,w=s.shape[:2]; k=size/h; c,q=math.cos(ang)*k,math.sin(ang)*k
    M=np.float32([[c,-q,px-c*w*ax+q*h*ay],[q,c,py-q*w*ax-c*h*ay]])
    pre=s.astype(np.float32); pre[:,:,:3]*=pre[:,:,3:]/255
    o=cv2.warpAffine(pre,M,(dst.shape[1],dst.shape[0]),flags=cv2.INTER_AREA if k<.7 else cv2.INTER_LINEAR); a=o[:,:,3:]/255
    o[:,:,:3]*=shade*np.array(tint[::-1],np.float32); dst*=1-a; dst+=o
def finish(c,name,q=90):
    a=c[:,:,3:]; rgb=np.where(a>1,c[:,:,:3]*255/np.maximum(a,1),0); m=(a[:,:,0]>20).astype(np.float32); blur=rgb*m[:,:,None]; ww=m.copy(); out=rgb.copy(); done=m>0
    for s in (2,6,20,80):
        b=cv2.GaussianBlur(blur,(0,0),s); z=cv2.GaussianBlur(ww,(0,0),s); f=(~done)&(z>1e-3); out[f]=(b/np.maximum(z,1e-6)[:,:,None])[f]; done|=f
    cv2.imwrite(O+name+'.webp',np.dstack([np.clip(out,0,255),a[:,:,0]]).astype(np.uint8),[cv2.IMWRITE_WEBP_QUALITY,q])
fir=rgba('fir_tree_01','twig_diff','twig_alpha')
tw=[crop(fir,.15,.1,.45,.33),crop(fir,.63,.1,.97,.34),crop(fir,.28,.43,.62,.8),crop(fir,.62,.43,.98,.84)]
def bough(W,H,droop,sparse,tint):
    c=np.zeros((H,W,4),np.float32); y0=H*.42
    pt=lambda t:(W*(.01+.93*t),y0+H*droop*t*t)
    for t in np.arange(.04,.97,.02*sparse):
        for sd in (-1,1):
            x,y=pt(t+random.random()*.01); L=(1-t)**.8*H*.4+H*.11; L*=.75+.4*random.random()
            paste(c,random.choice(tw),x,y,math.pi/2+sd*(1.0-.45*t+random.random()*.25),L,shade=.62+.5*t+.25*random.random(),flip=random.random()<.5,tint=tint)
        if random.random()<.12: 
            pass
    pts=np.array([pt(t) for t in np.linspace(0,.92,30)],np.int32); bark=np.zeros((H,W,4),np.float32)
    for i in range(29): cv2.line(bark,tuple(map(int,pts[i])),tuple(map(int,pts[i+1])),(38,48,62,255),max(1,int(7*(1-i/30))),cv2.LINE_AA)
    c[:]=np.where(bark[:,:,3:]*0+(bark[:,:,3:]>0)*(np.random.rand(H,W,1)<.55),bark,c); paste(c,tw[2],pt(.9)[0],pt(.9)[1],math.pi/2,H*.3,tint=tint); return c
at=np.zeros((2048,2048,4),np.float32); at[:1024]=bough(2048,1024,.14,1.5,(.62,.69,.58)); at[1024:]=bough(2048,1024,.05,1.9,(.66,.71,.54)); finish(at,'fir')
isl=rgba('island_tree_01','leaves_diff','leaves_alpha','1k'); s4=rgba('shrub_04','Diffuse','Alpha','1k'); s3=rgba('shrub_03','Diffuse','Alpha','1k')
LA=[crop(isl,.0,.0,.17,.45),crop(isl,.16,.0,.34,.42),crop(isl,.0,.56,.19,1),crop(isl,.2,.56,.38,1)]
LB=[crop(s3,.0,.02,.28,.3),crop(s3,.3,.1,.52,.35),crop(s3,.42,.36,.6,.6)]
def leaves(leaf,n,size,tint,W=512):
    c=np.zeros((W,W,4),np.float32); st=[]
    for _ in range(9):
        a=random.uniform(-1.15,1.15); st.append((W*.5+math.sin(a)*W*.02,W*.97,a*.75,random.uniform(.6,.95)*W))
    for (x,y,a,L) in st: cv2.line(c,(int(x),int(y)),(int(x+math.sin(a)*L*.85),int(y-math.cos(a)*L*.85)),(40,52,66,255),3,cv2.LINE_AA)
    for i in range(n):
        x,y,a,L=random.choice(st); t=random.uniform(.12,1)**.7; px,py=x+math.sin(a)*L*t+random.gauss(0,W*.03),y-math.cos(a)*L*t*.98+random.gauss(0,W*.03)
        px=min(max(px,W*.09),W*.91); py=max(py,W*.09)
        paste(c,random.choice(leaf),px,py,a+random.choice((-1,1))*random.uniform(.2,1.7),W*size*random.uniform(.7,1.25),shade=.5+.65*i/n+.15*random.random(),flip=random.random()<.5,tint=tint)
    return c
at=np.zeros((1024,1024,4),np.float32); at[:512,:512]=leaves(LA,330,.115,(.85,.98,.75)); at[:512,512:]=leaves(LB,430,.075,(.5,.72,.5)); at[512:,:512]=leaves(LA,240,.13,(.95,1,.7)); at[512:,512:]=leaves(LB,330,.085,(.62,.74,.42)); finish(at,'leaf')
gr=rgba('grass_medium_01','Diffuse','Alpha'); fdry=P+'m/gdry.jpg'; fetch('grass_medium_01','dry_diff','2k','jpg',fdry); gd=np.dstack([cv2.imread(fdry),gr[:,:,3]])
bx=[(.22,.72,.52,.9),(.59,.72,.84,.86),(.25,.87,.5,1),(.57,.88,.84,1)]
G=[crop(gr,*b) for b in bx]; D=[crop(gd,*b) for b in bx]; fern=rgba('fern_02','Diffuse','Alpha','1k'); F=[crop(fern,.1,.05,.24,1),crop(fern,.3,.0,.45,.85),crop(fern,.7,.05,.85,1)]
dn=rgba('dandelion_01','Diffuse','Alpha','1k'); fl=crop(dn,.6,0,.77,.3)
def tuft(src,n,h,fern=False,flowers=0):
    c=np.zeros((256,512,4),np.float32)
    for i in range(n):
        if fern: a=random.uniform(-1.2,1.2); paste(c,random.choice(src),256+a*20,252,a,235*random.uniform(.7,1),shade=.7+.4*random.random())
        else: paste(c,random.choice(src),random.uniform(110,400),256,random.uniform(-.12,.12),h*random.uniform(.75,1.15),shade=.6+.5*i/n,flip=random.random()<.5)
    for i in range(flowers): paste(c,fl,random.uniform(80,430),random.uniform(60,200),0,17,ay=.5,tint=random.choice([(1,1,1),(1.6,1.9,8),(1,1,1)]))
    return c
at=np.zeros((1024,1024,4),np.float32)
for r,(a,b) in enumerate([((G,9,185),(G,12,130)),((G[:2]+D[:2],10,190),(D,10,200)),((F,7,0,True),(G,10,150,False,14)),((G,8,235),(D+G[:1],9,150))]): at[r*256:r*256+256,:512]=tuft(*a); at[r*256:r*256+256,512:]=tuft(*b)
finish(at,'tuft')
for n,f in dict(bark='m/fir_tree_01__bark_diff.jpg',bark2='m/island_tree_01__branches_diff.jpg').items(): cv2.imwrite(O+n+'.jpg',cv2.resize(cv2.imread(P+f),(512,512)),[1,88])
# ---- скалы и камни: gltf -> компактный json+bin не нужен, берём как есть
print(sum(os.path.getsize(os.path.join(d,f)) for d,_,fs in os.walk(O) for f in fs)/1e6,'MB')
# ---- карта трещин: R сетка, G продольные, B заплатки (бесшовная, 1024 = 16 м)
from scipy.spatial import cKDTree
N=1024; yy,xx=np.mgrid[0:N,0:N].astype(np.float32)
def tn(f,s):
    r=np.random.RandomState(s).rand(f,f).astype(np.float32); return cv2.GaussianBlur(cv2.resize(np.tile(r,(3,3)),(3*N,3*N),interpolation=cv2.INTER_CUBIC),(0,0),1)[N:2*N,N:2*N]-.5
wx=xx+60*tn(16,1)+22*tn(64,2)+7*tn(200,3); wy=yy+60*tn(16,4)+22*tn(64,5)+7*tn(200,6)
pt=np.random.RandomState(9).rand(230,2)*N; al=np.concatenate([pt+np.array([i,j])*N for i in(-1,0,1) for j in(-1,0,1)])
d,_=cKDTree(al).query(np.dstack([wx,wy]).reshape(-1,2),k=2); e=(d[:,1]-d[:,0]).reshape(N,N); R=np.clip(1-e/2.6,0,1)*np.clip((tn(9,7)+.12)*6,0,1)
G=np.zeros((N,N))
for x0,s in((230,11),(560,12),(870,13)):
    G=np.maximum(G,np.clip(1-abs(xx-x0-90*tn(5,s)-20*tn(50,s+9))/(1.2+3*np.clip(tn(20,s+3),0,1)),0,1)*np.clip((tn(8,s+5)+.1)*7,0,1))
B=np.zeros((N,N),np.float32); rr=np.random.RandomState(3)
for _ in range(5): x,y,w,h=rr.randint(60,700),rr.randint(60,700),rr.randint(60,190),rr.randint(90,300); B[y:y+h,x:x+w]=1
B=cv2.GaussianBlur(B,(0,0),1.2)
cv2.imwrite(O+'crack.jpg',np.dstack([B,G,R])*255,[1,90])
