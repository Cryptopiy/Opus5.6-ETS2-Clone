"""Разведка мест для рельефа: быстрые панорамы по открытым высотам AWS Terrain Tiles.
python tools/relief_scout.py лист.jpg "имя,широта,долгота,курс[,сдвиг км]" ..."""
import os,sys,math,urllib.request,concurrent.futures as cf,numpy as np,cv2
from PIL import Image
from scipy.ndimage import map_coordinates,gaussian_filter
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));C=R+'/tmp/claude/raw/dem/';os.makedirs(C,exist_ok=True)
def tile(z,x,y):
    p=f'{C}{z}_{x}_{y}.png'
    if not os.path.exists(p):
        for k in range(4):
            try:b=urllib.request.urlopen(urllib.request.Request(f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png',headers={'User-Agent':'asset-fetch/1.0'}),timeout=60).read();open(p,'wb').write(b);break
            except Exception as e:err=e
        else:raise err
    a=np.asarray(Image.open(p).convert('RGB')).astype(np.float32);return a[...,0]*256+a[...,1]+a[...,2]/256-32768
def patch(lat,lon,half,z):
    """Высоты вокруг точки: массив, пиксель центра, метров на пиксель."""
    n=2**z;fx=(lon+180)/360*n;fy=(1-math.asinh(math.tan(math.radians(lat)))/math.pi)/2*n;mpp=156543.03*math.cos(math.radians(lat))/n;k=int(math.ceil(half/mpp/256))+1;X,Y=int(fx),int(fy);ids=[(x,y) for y in range(Y-k,Y+k+1) for x in range(X-k,X+k+1)]
    with cf.ThreadPoolExecutor(12) as ex:t=list(ex.map(lambda a:tile(z,*a),ids))
    w=2*k+1;H=np.block([[t[j*w+i] for i in range(w)] for j in range(w)]);return H,(fx-X+k)*256,(fy-Y+k)*256,mpp
def panorama(H,cx,cy,mpp,head,ahead=0,W=1500,Hp=420,fov=112,ex=1.,eye=4.,rmax=26000):
    """Обзор вперёд по курсу: колонка за колонкой, от ближнего к дальнему."""
    hd=math.radians(head);cx+=math.sin(hd)*ahead/mpp;cy-=math.cos(hd)*ahead/mpp;f=W/2/math.tan(math.radians(fov/2)) if fov<100 else W/math.radians(fov);az=(np.arange(W)-W/2)/f+hd;gy,gx=np.gradient(H,mpp);h0=float(np.percentile(H[int(cy)-6:int(cy)+7,int(cx)-6:int(cx)+7],20));img=np.zeros((Hp,W,3),np.float32);img[:]=np.linspace((.42,.58,.82),(.80,.86,.92),Hp)[:,None];top=np.full(W,Hp);hor=Hp*.80;s=np.array((math.sin(hd+math.radians(50))*.66,math.cos(hd+math.radians(50))*.66,.75));r=150.
    while r<rmax:
        px,py=cx+np.sin(az)*r/mpp,cy-np.cos(az)*r/mpp;h=map_coordinates(H,[py,px],order=1,mode='nearest');u=np.clip(hor-f*((h-h0)*ex-eye)/r,0,Hp).astype(int);vis=u<top
        if vis.any():
            nx,ny=-map_coordinates(gx,[py,px],order=1)*ex,map_coordinates(gy,[py,px],order=1)*ex;n=np.stack([nx,ny,np.ones(W)],-1);n/=np.linalg.norm(n,axis=1,keepdims=True);l=np.clip(n@s,0,1);up=n[:,2];rel=(h-h0)*ex;c=np.where((rel<900)[:,None],np.array((.05,.085,.04)),np.array((.12,.13,.08)));c=np.where((up<.72)[:,None],np.array((.20,.195,.19)),c);sn=(rel>1250)&(up>.62);c=np.where(sn[:,None],np.array((.80,.84,.90)),c);c=np.where((h<=.5)[:,None],np.array((.10,.16,.20)),c);t=np.exp(-r/21000);col=(c*(l[:,None]*2.4+.42))*t+np.array((.62,.72,.84))*(1-t)
            for i in np.where(vis)[0]:img[u[i]:top[i],i]=col[i]
            top=np.minimum(top,u)
        r+=max(12,r*.0045)
    return np.clip(img,0,1)**(1/2.2),h0
if __name__=='__main__':
    rows=[]
    for a in sys.argv[2:]:
        q=a.split(',');name,lat,lon,head=q[0],float(q[1]),float(q[2]),float(q[3]);sh=float(q[4])*1000 if len(q)>4 else 0;ex=float(q[5]) if len(q)>5 else 1.;H,cx,cy,mpp=patch(lat,lon,30000,11);v,h0=panorama(H,cx,cy,mpp,head,sh,ex=ex);v=(v[...,::-1]*255).astype(np.uint8).copy();cv2.putText(v,f'{a} base {h0:.0f}',(8,20),cv2.FONT_HERSHEY_SIMPLEX,.6,(0,0,160),2);rows.append(v);print(a,round(h0),flush=True)
    c=2;n=(len(rows)+c-1)//c;S=np.zeros((n*rows[0].shape[0],c*rows[0].shape[1],3),np.uint8)
    for i,v in enumerate(rows):y,x=i//c*v.shape[0],i%c*v.shape[1];S[y:y+v.shape[0],x:x+v.shape[1]]=v
    cv2.imwrite(sys.argv[1],cv2.resize(S,None,fx=2000/S.shape[1],fy=2000/S.shape[1],interpolation=cv2.INTER_AREA),[cv2.IMWRITE_JPEG_QUALITY,88])
