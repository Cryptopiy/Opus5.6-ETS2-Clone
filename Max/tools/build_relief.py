"""Рельеф трёх округов по открытым высотам (AWS Terrain Tiles, terrarium), повёрнутый вдоль дороги.
Для каждого округа: сетка 41 x 41 км, коридор под дорогу, нормали, открытость неба, тени трёх положений солнца,
полоса высот для ближнего рельефа. Треугольники строит tools/relief_mesh.mjs.
python tools/build_relief.py [alps fjord hills] [--view=папка] [--only-view]"""
import os,sys,math,json,subprocess,numpy as np,cv2
from scipy.ndimage import map_coordinates,gaussian_filter,gaussian_filter1d
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from relief_scout import patch
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));O=R+'/src/assets/claude/';M=R+'/tmp/claude/relief/';os.makedirs(M,exist_ok=True);F=np.float32
# широта, долгота точки на отметке s0, курс, метров местности на метр игры, вертикальный множитель, размер текстуры, середина по s, где округ активен
SETS={'alps':dict(at=(47.5655,11.1485),s0=0,head=212,hs=1.25,vs=1.22,n=4096,mid=3000,span=(0,6000)),
 'fjord':dict(at=(60.330,6.6535),s0=6000,head=186,hs=1.0,vs=1.04,n=4096,mid=9000,span=(6000,12000)),
 'hills':dict(at=(50.46,9.94),s0=12000,head=30,hs=1.2,vs=1.15,n=2048,mid=20650,span=(12000,30000))}
SUNS=[(50,45),(17,8.6),(-15,10.5)];HALF=20480.
sm=lambda a,b,x:(lambda u:u*u*(3-2*u))(np.clip((x-a)/(b-a),0,1))
band=lambda s,a,b,w:sm(a-w,a,s)*sm(b+w,b,s)
def height(s):
    s=np.mod(s,30000);sin,cos=np.sin,np.cos
    return np.select([s<6000,s<12000,s<18000,s<24000],[band(s,670,5300,660)*(13+7*cos(s/323)+3*sin(s/198)),band(s,8300,11500,480)*4*sin(s/240),band(s,12500,17500,500)*(1-band(s,15350,15750,350))*4*cos(s/430),band(s,18400,23600,400)*4.8*sin(s/306)],0.)
def noise(n,cell,scale,seed):
    """Плавный шум на сетке n x n с шагом cell метров и размером пятна scale."""
    k=max(4,int(n*cell/scale));g=np.random.default_rng(seed).random((k+4,k+4)).astype(F);return cv2.resize(g,(int(n*(k+4)/k),)*2,interpolation=cv2.INTER_CUBIC)[:n,:n]*2-1
def build(name):
    c=SETS[name];n=c['n'];cell=2*HALF/n;z=13 if n>2048 else 12;ax=(np.arange(n)+.5)*cell-HALF;S=c['mid']+ax;X=ax
    H,cx,cy,mpp=patch(*c['at'],(HALF*1.42+4000)*c['hs'],z);hd=math.radians(c['head']);SS,XX=np.meshgrid((S-c['s0'])*c['hs'],X*c['hs'],indexing='ij');e=XX*math.cos(hd)+SS*math.sin(hd);no=-XX*math.sin(hd)+SS*math.cos(hd)
    D=np.zeros((n,n),F)
    for i in range(0,n,512):D[i:i+512]=map_coordinates(H,[cy-no[i:i+512]/mpp,cx+e[i:i+512]/mpp],order=1,mode='nearest')
    del H,e,no,SS,XX;sea=D<=.6;print(name,'точки',D.shape,'высоты',float(D.min()),float(D.max()),flush=True)
    a=np.abs(X)[None];s=S[:,None];lo,hi=c['span'];core=np.abs(X)<700
    if name=='fjord':base=np.zeros(n,F)
    else:
        q=np.percentile(D[:,core],18,axis=1);i0,i1=np.searchsorted(S,lo-1500),np.searchsorted(S,hi+1500);q[:i0]=q[i0];q[i1:]=q[i1-1];base=gaussian_filter1d(q,1100/cell).astype(F)
    h=(D-base[:,None])*c['vs']
    # Rock faces get fractal relief finer than the survey, meadows stay smooth.
    gy,gx=np.gradient(gaussian_filter(h,1.2),cell);steep=gaussian_filter(sm(.8,1.5,np.hypot(gx,gy)),2.5);rough=sum(abs(noise(n,cell,sc,i+3))*sc*k for i,(sc,k) in enumerate(((260,.030),(120,.036),(58,.042),(28,.040))));h=h+(rough-rough.mean())*steep;h+=noise(n,cell,340,11)*3.2+noise(n,cell,90,12)*.9
    if name=='fjord':
        # Water stays on the right, the side arm crosses under the bridge.
        h=np.where(gaussian_filter(sea.astype(F),1.2)>.45,-46,np.maximum(h,3));right=sm(1150,640,X)[None]*(X>0)[None]*band(s,4600,12900,1200);h=h*(1-right)-46*right;ends=np.maximum(sm(6900,5700,s),sm(10900,12100,s));w=1-(1-sm(150+ends*400,900+ends*1500,a))*band(s,4600,12900,1500);arm=band(s,7060,7740,150+a*.16)*(X<0)[None]*sm(2600,1500,a);h=np.where(X[None]<0,h*w,h);h=h*(1-arm)-46*arm;h=np.where((X>8)[None]&(a<640)&(s>4600)&(s<13200),-46,h)
    else:
        open_=band(s,lo-2600,hi+1500,1500) if name=='alps' else band(s,lo-3000,hi+3000,2500);ends=np.maximum(sm(lo+900,lo-300,s),sm(hi-1100,hi+100,s))*(1 if name=='alps' else .6);w0=170+ends*430;w1=(1150 if name=='alps' else 1500)+ends*1500;w=1-(1-sm(w0,w1,a))*open_;h=np.where(a<1500,np.maximum(h*w,-3-60*w),h)
    if name=='alps':h=h-24*band(s,2990,3580,150)*sm(1700,420,a)
    if name=='hills':
        port=sm(23500,24400,s)*sm(31500,30300,s);h=h*(1-.62*port);sea2=port*(X>41)[None]*sm(5200,3400,X)[None];h=h*(1-sea2)-46*sea2
    h=h+height(S)[:,None]*sm(1300,500,a);h=h.astype(F)
    gy,gx=np.gradient(h,cell);nx,nz=-gx,gy;l=1/np.sqrt(nx*nx+nz*nz+1);nx*=l;nz*=l
    # Open sky from sixteen horizons at a coarser step.
    k=max(1,n//1024);hl=cv2.resize(h,(n//k,)*2,interpolation=cv2.INTER_AREA);cl=cell*k;vis=np.zeros_like(hl);m=hl.shape[0];gy2,gx2=np.mgrid[0:m,0:m].astype(F)
    for j in range(16):
        t=j/16*2*np.pi;dx,dy=math.sin(t),math.cos(t);best=np.zeros_like(hl);r=1.
        while r*cl<7000:best=np.maximum(best,(cv2.remap(hl,gx2+dx*r,gy2+dy*r,cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)-hl)/(r*cl));r*=1.38
        vis+=1-best/np.sqrt(1+best*best)
    vis/=16;fine=gaussian_filter(h,2.5)-h;ao=cv2.resize(vis,(n,n),interpolation=cv2.INTER_LINEAR)*np.clip(1-fine/ (cell*1.6),.55,1.12)
    # Cast shadows: the sun runs across a rotated copy of the relief.
    sh=[]
    for az,el in SUNS:
        t=math.radians(az);m=int(hl.shape[0]*1.42);c0=hl.shape[0]/2;yy,xx=np.mgrid[0:m,0:m].astype(F)-m/2;sx,sy=math.sin(t),math.cos(t);u=c0+yy*sx+xx*sy;v=c0+yy*sy-xx*sx;rot=cv2.remap(hl,u,v,cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE);top=rot[-1].copy();out=np.zeros_like(rot);drop=cl*math.tan(math.radians(el))
        for i in range(m-1,-1,-1):top=np.maximum(top-drop,rot[i]-1e-3);out[i]=top-rot[i]
        yb,xb=np.mgrid[0:n,0:n].astype(F)/k-c0;back=cv2.remap(out,(m/2+xb*sy-yb*sx),(m/2+xb*sx+yb*sy),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE);sh.append(1-sm(1.5,9+cl*.25,back))
    q=lambda a:np.clip(a*255+.5,0,255).astype(np.uint8);J=[cv2.IMWRITE_JPEG_QUALITY,90,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444];hb=np.clip((h+100)/4000,0,1)
    cv2.imwrite(O+f'relief_{name}_n.jpg',np.dstack([q(np.clip(ao,0,1)),q(nz*.5+.5),q(nx*.5+.5)]),J);cv2.imwrite(O+f'relief_{name}_s.jpg',np.dstack([q(x) for x in sh[::-1]]),J[:1]+[86]+J[2:])
    h.tofile(M+name+'.raw');json.dump({'n':n,'cell':cell,'mid':c['mid'],'span':c['span'],'half':HALF},open(M+name+'.json','w'))
    # Strip for the near terrain: 41 columns by 40 m across, 40 m along the road.
    xs=np.arange(-26,27)*40.;ss=np.arange(lo-400,hi+401,40.);g=map_coordinates(h,[((ss[:,None]-c['mid']+HALF)/cell-.5)+0*xs[None],((xs[None]+HALF)/cell-.5)+0*ss[:,None]],order=1);np.round(g*8).astype(np.int16).tofile(M+name+'_strip.bin')
    print(name,'готово, верх',float(h.max()),[os.path.getsize(O+f'relief_{name}_{q}.jpg')>>20 for q in 'ns'],'МБ',flush=True)
def view(name,out,spots):
    """Кадр с дороги по готовой сетке: проверка композиции до запуска игры."""
    m=json.load(open(M+name+'.json'));n,cell=m['n'],m['cell'];h=np.fromfile(M+name+'.raw',F).reshape(n,n);T=cv2.imread(O+f'relief_{name}_n.jpg')[...,::-1].astype(F)/255;Sh=cv2.imread(O+f'relief_{name}_s.jpg')[...,::-1].astype(F)/255;W,Hp=1200,420;f=W/2/math.tan(math.radians(47));rows=[]
    line={'alps':(1000,1330),'fjord':(640,1080),'hills':(9e3,9e4)}[name];rng=np.random.default_rng(2);N1=cv2.resize(rng.random((512,512)).astype(F),(2048,2048),interpolation=cv2.INTER_CUBIC);N2=rng.random((2048,2048)).astype(F)
    for s,look in spots:
        az=np.arctan((np.arange(W)-W/2)/f)+math.radians(look);cosv=np.cos(az-math.radians(look));img=np.zeros((Hp,W,3),F);img[:]=np.linspace((.30,.48,.78),(.74,.84,.94),Hp)[:,None];top=np.full(W,Hp);hor=Hp*.86;eye=float(height(np.array([s]))[0])+4;sun=np.array((math.sin(math.radians(50))*.7,.71,-math.cos(math.radians(50))*.7));r=720.
        while r<20000:
            px=(np.sin(az)*r+HALF)/cell-.5;py=((s+np.cos(az)*r)-m['mid']+HALF)/cell-.5;y=map_coordinates(h,[py,px],order=1,mode='nearest');u=np.clip(hor-f*(y-eye)/(r*cosv),0,Hp).astype(int);vis=u<top
            if vis.any():
                i=np.clip(py.astype(int),0,n-1),np.clip(px.astype(int),0,n-1);t=T[i];nx,nz=t[:,0]*2-1,t[:,1]*2-1;ny=np.sqrt(np.clip(1-nx*nx-nz*nz,.01,1));nl=np.clip(nx*sun[0]+ny*sun[1]+nz*sun[2],0,1)*Sh[i][:,0];wx,wz=(np.sin(az)*r),(s+np.cos(az)*r);a=N1[(wz*.06).astype(int)%2048,(wx*.06).astype(int)%2048];b=N2[(wz*.11).astype(int)%2048,(wx*.11).astype(int)%2048];slope=1-ny
                col=np.array((.085,.115,.040))*(.8+.4*a)[:,None];alp=np.array((.12,.115,.06));k=sm(line[0]-300,line[0]+200,y+a*200);col=col*(1-k[:,None])+alp*k[:,None];wood=sm(line[0]+120,line[0]-80,y+(a-.5)*260)*(1-sm(.40,.52,slope+(b-.5)*.08))*sm(.30,.36,a*.62+slope*1.7);col=col*(1-wood[:,None])+np.array((.020,.035,.016))*(.7+.6*b)[:,None]*wood[:,None];rk=sm(.38,.50,slope+(b-.5)*.10+sm(line[0]-100,line[0]+600,y)*.14);col=col*(1-rk[:,None])+np.array((.19,.185,.18))*(.7+.6*a)[:,None]*rk[:,None];sn=sm(line[1]-90,line[1]+160,y+(a-.5)*300+(b-.5)*70)*(1-sm(.46,.62,slope+(b-.5)*.12));col=col*(1-sn[:,None])+np.array((.80,.85,.92))*sn[:,None]
                water=y<-20;c=col*(np.array((3.4,3.1,2.7))*nl[:,None]*.9+np.array((.50,.62,.80))*t[:,2:3]);c=np.where(water[:,None],np.array((.16,.23,.28)),c);tr=np.exp(-r/26000.)**1.2;c=c*tr+np.array((.60,.72,.88))*(1-tr);c=c/(1+c*.35)
                for j in np.where(vis)[0]:img[u[j]:top[j],j]=c[j]
                top=np.minimum(top,u)
            r+=max(6,r*.0022)
        v=(np.clip(img,0,1)**(1/2.2)*255).astype(np.uint8)[...,::-1].copy();cv2.putText(v,f'{name} s={s} look={look}',(8,20),cv2.FONT_HERSHEY_SIMPLEX,.6,(0,0,160),2);rows.append(v)
    cv2.imwrite(f'{out}/relief-{name}.jpg',np.concatenate([np.concatenate(rows[i:i+2],1) for i in range(0,len(rows),2)]),[cv2.IMWRITE_JPEG_QUALITY,88])
if __name__=='__main__':
    names=[a for a in sys.argv[1:] if not a.startswith('--')] or list(SETS);out=next((a[7:] for a in sys.argv if a.startswith('--view=')),None)
    for q in names:
        if '--only-view' not in sys.argv:build(q)
        if out:view(q,out,{'alps':[(500,0),(1160,0),(3000,0),(4700,0),(500,-55),(3000,-50)],'fjord':[(6200,0),(6900,0),(8300,0),(10800,0),(6900,40),(9900,35)],'hills':[(13000,0),(16200,0),(20000,0),(25000,0)]}[q])
