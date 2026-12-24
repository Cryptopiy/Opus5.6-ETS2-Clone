"""HDR-небо Poly Haven -> полоса верхней полусферы JPG (кривая c/(1+c), гамма 2.2) + малая HDR для освещения."""
import os,json,numpy as np
os.environ['OPENCV_IO_ENABLE_OPENEXR']='1'
import cv2
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));S=R+'/tmp/claude/raw/sky/';O=R+'/src/assets/claude/sky/';os.makedirs(O,exist_ok=True)
meta={}
for f in sorted(os.listdir(S)):
    if not f.endswith('.hdr'):continue
    n=f[:-4].replace('_puresky','');a=cv2.imread(S+f,cv2.IMREAD_ANYDEPTH|cv2.IMREAD_COLOR).astype(np.float32)
    h,w=a.shape[:2];lum=a@np.array([.0722,.7152,.2126],np.float32)
    small=cv2.resize(lum,(1024,512),interpolation=cv2.INTER_AREA);y,x=np.unravel_index(np.argmax(cv2.GaussianBlur(small[:262],(0,0),2)),(262,1024))
    Y,X=np.mgrid[0:512,0:1024];m=((X-x+512)%1024-512)**2+(Y-y)**2<64;wt=small*m*(small>np.quantile(small[m],.7))
    sx=(((((X-x+512)%1024)-512)*wt).sum()/wt.sum()+x)/1024;sy=(Y*wt).sum()/wt.sum()/512
    top=lum[:h//2];el=(np.arange(h//2)+.5)/h*np.pi;area=np.sin(el)[:,None]
    clip=np.minimum(top,np.quantile(top,.985));mean=float((clip*area).sum()/(area.sum()*w))
    hor=a[int(h*.47):int(h*.5)].reshape(-1,3);hor=np.median(hor,0)[::-1]
    zen=np.median(a[int(h*.12):int(h*.3)].reshape(-1,3),0)[::-1]
    k=.5/mean;cut=int(h*.515);strip=a[:cut]*k
    # The solar disc is drawn analytically; here only its aureole stays.
    strip=np.minimum(strip,14);e=(strip/(1+strip))**(1/2.2)
    if w>8192:e=cv2.resize(e,(8192,int(8192*cut/w)),interpolation=cv2.INTER_AREA)
    e=np.clip(e*255+np.random.default_rng(1).random(e.shape)-.5,0,255).astype(np.uint8)
    cv2.imwrite(O+n+'.jpg',e,[cv2.IMWRITE_JPEG_QUALITY,93,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,0x111111])
    env=cv2.resize(np.minimum(a*k,14),(512,256),interpolation=cv2.INTER_AREA);cv2.imwrite(O+n+'.hdr',env)
    meta[n]=dict(sunU=round(float(sx),5),sunElev=round(90-180*float(sy),2),gain=round(k,4),cut=round(cut/h,5),horizon=[round(float(v*k),3) for v in hor],zenith=[round(float(v*k),3) for v in zen],peak=round(float(lum.max()*k),1))
    print(n,a.shape,meta[n],os.path.getsize(O+n+'.jpg')>>10,'KB',flush=True)
json.dump(meta,open(O+'sky.json','w'),indent=1)
