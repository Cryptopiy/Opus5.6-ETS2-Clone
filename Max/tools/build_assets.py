"""Готовит материалы игры из tmp/claude/raw: упаковка PBR, атласы хвои, листвы и травы, исходные сетки камней."""
import os,sys,json,glob,numpy as np,cv2
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));RAW=R+'/tmp/claude/raw/';O=R+'/src/assets/claude/';os.makedirs(O,exist_ok=True)
rd=lambda p:cv2.imread(glob.glob(p)[0],cv2.IMREAD_COLOR);rs=lambda a,w,h=None:cv2.resize(a,(w,h or w),interpolation=cv2.INTER_AREA)
def jpg(n,a,q=90,full=True):cv2.imwrite(O+n+'.jpg',np.clip(a,0,255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,q]+([cv2.IMWRITE_JPEG_SAMPLING_FACTOR,0x111111] if full else []))
def pbr(name,out,size=2048,nsize=2048):
    d=rd(f'{RAW}tex/{name}_diff.*');n=rd(f'{RAW}tex/{name}_nor.*');a=rd(f'{RAW}tex/{name}_arm.*')
    d=d.astype(np.float32)*(.55+.45*a[...,2:3]/255.)  # AO пропечатана в цвет
    p=np.dstack([a[...,1],n[...,1],n[...,2]])  # B rough, G ny, R nx
    jpg(out,rs(d,size),89,False);jpg(out+'_n',rs(p,nsize),91)
part=sys.argv[1:] or ['pbr','fir','leaf','grass','plants','rocks']
if 'pbr' in part:
    for n,o,s,m in (('asphalt_02','asphalt',2048,2048),('road_damaged_2','worn',2048,1024),('cliff_side','cliff',2048,2048),('rock_face_03','crag',2048,1024),('mossy_rock','moss',1024,1024),('leafy_grass','grass',2048,1024),('sparse_grass','sparse',2048,1024),('forrest_ground_01','forest',1024,1024),('rocks_ground_02','gravel',1024,1024),('brown_mud_leaves_01','mud',1024,1024),('red_brick_03','brick',2048,1024),('stone_wall_04','masonry',2048,1024),('white_plaster_02','plaster',1024,1024),('grey_roof_tiles_02','roofgrey',1024,1024),('clay_roof_tiles_02','roofclay',1024,1024),('brown_planks_03','planks',1024,1024),('fabric_leather_02','leather',1024,1024),('bark_brown_02','bark',1024,1024),('concrete_wall_008','concrete',2048,1024),('denim_fabric_06','denim',1024,1024),('container_side','container',1024,1024),('rusty_metal_02','rust',1024,1024)):
        if glob.glob(f'{RAW}tex/{name_}_diff.*' if (name_:=n) else ''):pbr(n,o,s,m);print(o,flush=True)
        else:print('нет',n)
def sprites(model,diff,minarea,open_=5,boxes=None):
    c=rd(f'{RAW}models/{model}/textures/*{diff}*diff*');a=cv2.imread(glob.glob(f'{RAW}alpha/{model}.*')[0],cv2.IMREAD_GRAYSCALE)
    a=cv2.resize(a,(c.shape[1],c.shape[0]))
    m=cv2.morphologyEx((a>110).astype(np.uint8),cv2.MORPH_OPEN,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(open_,open_)))
    k,l,s,_=cv2.connectedComponentsWithStats(m);out=[]
    for i in range(1,k):
        x,y,w,h,ar=s[i]
        if ar<minarea or (boxes and not boxes(x/c.shape[1],y/c.shape[0],w/c.shape[1],h/c.shape[0])):continue
        q=3;sl=np.s_[max(y-q,0):y+h+q,max(x-q,0):x+w+q];mk=cv2.dilate((l[sl]==i).astype(np.uint8),np.ones((open_,open_)))
        col=c[sl]
        if (col[l[sl]==i].max(1)<14).mean()>.1 or max(w,h)>1300 or ar<.12*w*h:continue
        out.append(np.dstack([col,a[sl]*mk]).astype(np.float32)/255)
    return out
class Card:
    def __init__(s,w,h):s.c=np.zeros((h,w,3),np.float32);s.a=np.zeros((h,w),np.float32);s.n=np.zeros((h,w,3),np.float32);s.n[...]=(0,0,1);s.w,s.h=w,h
    def put(s,sp,x,y,ang,size,gain,anchor=(.5,1.),tilt=(0,0,1),flip=False,tint=(1,1,1)):
        """Спрайт с опорной точкой anchor в точке (x,y) карточки, ang градусов, size высота в пикселях."""
        h,w=sp.shape[:2];k=size/h;t=np.deg2rad(ang);A=np.array([[np.cos(t),np.sin(t)],[-np.sin(t),np.cos(t)]])*k
        if flip:A=A@np.diag([-1,1])
        p=np.array([anchor[0]*w,anchor[1]*h]);b=np.array([x,y])-A@p
        cor=(A@np.array([[0,w,0,w],[0,0,h,h]])+b[:,None]);x0,y0=np.floor(cor.min(1)).astype(int);x1,y1=np.ceil(cor.max(1)).astype(int)+1
        x0,y0=max(x0,0),max(y0,0);x1,y1=min(x1,s.w),min(y1,s.h)
        if x1<=x0 or y1<=y0:return
        M=np.c_[A,b-np.array([x0,y0])].astype(np.float32);src=sp
        if k<.5:
            f=max(1,int(.5/k)+1);src=cv2.resize(sp,(max(2,w//f),max(2,h//f)),interpolation=cv2.INTER_AREA);M[:,:2]*=np.array([w/src.shape[1],h/src.shape[0]])
        z=cv2.warpAffine(src,M,(x1-x0,y1-y0),flags=cv2.INTER_LINEAR);al=np.clip((z[...,3]-.35)/.3,0,1);sl=np.s_[y0:y1,x0:x1]
        g=(gain if np.ndim(gain) else np.full(y1-y0,gain))[:,None,None] if not np.ndim(gain) else gain[y0:y1][:,None,None]
        s.c[sl]=s.c[sl]*(1-al[...,None])+z[...,:3]*g*np.array(tint)[::-1]*al[...,None];s.a[sl]=np.maximum(s.a[sl],al);s.n[sl]=np.where(al[...,None]>.5,np.array(tilt,np.float32),s.n[sl])
    def done(s,base):
        c=s.c.copy();m=(s.a>.5).astype(np.uint8)
        # цвет растекается за край листа, чтобы мип-уровни не темнели
        f=c*m[...,None];w=m.astype(np.float32);acc=f.copy();aw=w.copy()
        for r in (3,9,27,81):
            b=cv2.blur(f,(r,r));bw=cv2.blur(w,(r,r));z=(aw<1e-3)&(bw>1e-3);acc[z]=b[z]/bw[z][:,None];aw[z]=1
        acc[aw<1e-3]=base;return acc,s.a,s.n
def pack(name,cards,cols,bases):
    done=[c.done(b) for c,b in zip(cards,bases)];w,h=cards[0].w,cards[0].h;r=(len(cards)+cols-1)//cols
    C=np.zeros((r*h,cols*w,3),np.float32);A=np.zeros((r*h,cols*w),np.float32);N=np.zeros((r*h,cols*w,3),np.float32)
    for i,(c,a,n) in enumerate(done):sl=np.s_[i//cols*h:(i//cols+1)*h,i%cols*w:(i%cols+1)*w];C[sl]=c;A[sl]=a;N[sl]=n
    N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-6
    jpg(name,C*255,91);jpg(name+'_a',np.dstack([(N[...,1]*.5+.5)*255,A*255,(N[...,0]*.5+.5)*255]),92)  # G alpha, R nx, B ny
rng=np.random.default_rng(7)
if 'fir' in part:
    c=rd(RAW+'models/fir_tree_01/textures/fir_tree_01_twig_diff*');a=cv2.imread(glob.glob(RAW+'alpha/fir_tree_01.*')[0],0);n=rd(RAW+'models/fir_tree_01/textures/fir_tree_01_twig_nor_gl*')
    a=cv2.resize(a,(c.shape[1],c.shape[0]));jpg('fir',c,91);jpg('fir_a',np.dstack([n[...,1],a,n[...,2]]),92);print('fir',(a>128).mean(),flush=True)
if 'leaf' in part:
    L=sprites('tree_small_02','leaves',9000,23);S=sprites('shrub_02','',7000,13,boxes=lambda x,y,w,h:x>.2);N=sprites('nettle_plant','',3000,13,lambda x,y,w,h:max(w,h)<.24 and min(w,h)>.05);G=sprites('shrub_03','',5000,boxes=lambda x,y,w,h:h<.4)
    print('leaf sprites',[len(q) for q in (L,S,N,G)],[tuple(x.shape[:2]) for x in L][:20],flush=True)
    single=[x for x in L if max(x.shape[:2])<900];cards=[]
    def cluster(src,n,size,tint,spread=.36,W=1024,dark=.42):
        k=Card(W,W)
        for i in range(n):
            f=i/n;t=rng.random()*6.283;r=np.sqrt(rng.random())*spread*(.80+.30*f)*(1+.20*np.sin(3*t+n)+.13*np.sin(5*t+2*n));x,y=W*(.5+r*np.cos(t)*1.12),W*(.5+r*np.sin(t));sp=src[rng.integers(len(src))]
            out=np.degrees(np.arctan2(x-W/2,W/2-y+1e-3));tl=np.array([np.cos(t)*r*1.6+rng.normal()*.35,-np.sin(t)*r*1.6+rng.normal()*.35,1.])
            q=1+rng.normal()*.13;k.put(sp,x,y,out*.8+rng.normal()*42,W*size*(.72+.55*rng.random()),(dark+(1-dark)*f**.8)*(.8+.38*rng.random()),(.5,.7),tl,rng.random()<.5,(tint[0]*q,tint[1],tint[2]*(2-q)))
        # редкие побеги по краю рвут контур
        for i in range(n//7):
            t=rng.random()*6.283;r=spread*(.95+.36*rng.random());x,y=W*(.5+r*np.cos(t)*1.05),W*(.5+r*np.sin(t));sp=src[rng.integers(len(src))]
            k.put(sp,x,y,np.degrees(np.arctan2(x-W/2,W/2-y+1e-3))+rng.normal()*38,W*size*(.7+.5*rng.random()),.78+.45*rng.random(),(.5,.8),(np.cos(t)*.6,-np.sin(t)*.6,1.),rng.random()<.5,tint)
        return k
    cards+=[cluster(single or L,900,.066,(1.12,1.1,.66)),cluster(single or L,760,.07,(1.3,1.12,.56)),cluster(N or single,520,.1,(1.,1.08,.78)),cluster(S+single,760,.082,(.94,1.,.72))]
    pack('leaf',cards,2,[(.08,.16,.1)]*4);print('leaf ok',flush=True)
if 'grass' in part:
    B=sprites('grass_medium_02','',1500,3);T=sprites('grass_medium_01','',2500,3,lambda x,y,w,h:y>.72);H=sprites('grass_medium_01','',900,1,lambda x,y,w,h:y<.55 and h>.1 and w<.12 and x>.4);F=sprites('celandine_01','',900,3,lambda x,y,w,h:y>.6 and x>.2 and x<.6 and w<.14 and h<.14)
    fern=sprites('fern_02','',4000);wd=sprites('weed_plant_02','',9000)
    print('grass sprites',[len(q) for q in (B,T,H,F,fern,wd)],flush=True)
    up=[b for b in B if b.shape[0]>b.shape[1]*1.5];W,Hh=1024,512
    def meadow(n,height,tints,heads=0,flowers=0,weeds=0,dry=.12,lean=16):
        k=Card(W,Hh);sh=np.clip(.30+.85*np.linspace(1,0,Hh)**.8,0,1.12)
        for i in range(n):
            f=i/n;b=up[rng.integers(len(up))];x=W*(.05+.9*rng.random());hh=Hh*height*(.45+.6*rng.random())*(1.05-.3*f);t=np.array(tints[rng.integers(len(tints))])
            if rng.random()<dry:t=np.array((1.35,1.12,.62))
            k.put(b,x,Hh+4,rng.normal()*lean,hh,sh*(.62+.5*rng.random())*(.75+.3*f),(.5,1.),(rng.normal()*.5,.45,1),rng.random()<.5,t)
            if weeds and rng.random()<weeds:k.put(wd[rng.integers(len(wd))],x,Hh+3,rng.normal()*34,Hh*.2*(.6+.5*rng.random()),sh*1.25,(.5,1.),(rng.normal()*.6,.6,1),False,(.95,1.05,.7))
        for i in range(heads):k.put(H[rng.integers(len(H))],W*(.08+.84*rng.random()),Hh*(1-.78*height*rng.random()-.1),rng.normal()*18,Hh*(.34+.16*rng.random()),1.25,(.5,1.),(0,.4,1),rng.random()<.5,(1.5,1.32,.95))
        for i in range(flowers):k.put(F[rng.integers(len(F))],W*(.08+.84*rng.random()),Hh*(.25+.5*rng.random()),rng.random()*360,Hh*.075,1.15,(.5,.5),(0,.5,1),False,(1.05,1.05,1.05) if i%3 else (1.1,1.15,3.4))
        return k
    g=((1.02,1.12,.62),(.9,1.06,.6),(1.16,1.14,.62));cards=[meadow(300,.62,g),meadow(260,.98,g,heads=16 if H else 0,dry=.3,lean=12),meadow(230,.95,((1.5,1.25,.7),(1.32,1.18,.7)),heads=20 if H else 0,dry=.75),meadow(270,.7,g,flowers=24 if F else 0,weeds=.07)]
    # калибровка под альбедо луга: свежая трава, высокая, сухая, с цветами (линейные R,G,B верхней части)
    for k,want in zip(cards,((.088,.128,.040),(.092,.126,.042),(.180,.158,.074),(.110,.136,.044))):
        m=k.a>.5;m[Hh//2:]=False;L=np.clip(k.c,0,1)**2.2;av=L[m].mean(0)[::-1];g=np.clip(np.array(want)/av,.2,3.2)[::-1];lum=(L@np.array([.1,.6,.3],np.float32))[...,None];al=(av*np.array([.3,.6,.1])).sum();tone=lum/al*np.array(want)[::-1]
        yellow=(L[...,2]>.45)&(L[...,1]>.35)&(L[...,0]<.12);out=np.where(yellow[...,None],L,L*g*.55+tone*.45);k.c=np.clip(out,0,1)**(1/2.2)
    pack('blades',cards,2,[(.07,.15,.12)]*4);print('grass ok',flush=True)
if 'plants' in part:
    from gltf_read import load
    P={}
    for m in ('fern_02','shrub_02','shrub_03','nettle_plant','weed_plant_02'):
        c=rd(f'{RAW}models/{m}/textures/*diff*');a=cv2.resize(cv2.imread(glob.glob(f'{RAW}alpha/{m}.*')[0],0),(c.shape[1],c.shape[0]));n=rd(f'{RAW}models/{m}/textures/*nor*')
        n=cv2.resize(n,(c.shape[1],c.shape[0]));jpg('p_'+m,rs(c,1024),90);jpg('p_'+m+'_a',rs(np.dstack([n[...,1],a,n[...,2]]),1024),91)
if 'rocks' in part or 'plants' in part:
    from gltf_read import load
    E=R+'/tmp/claude/mesh/';os.makedirs(E,exist_ok=True);idx=[]
    for m in ('rock_moss_set_01','rock_moss_set_02','boulder_01','rock_face_01','rock_face_02','mountainside','coastal_cliff_01','fern_02','shrub_02','shrub_03','nettle_plant','weed_plant_02'):
        pr,mats=load(m)
        for i,p in enumerate(pr):
            f=f'{m}_{i}';p['pos'].astype(np.float32).tofile(E+f+'.pos');p['nor'].astype(np.float32).tofile(E+f+'.nor');p['uv'].astype(np.float32).tofile(E+f+'.uv');p['idx'].astype(np.uint32).tofile(E+f+'.idx')
            a,b,c=(p['pos'][p['idx'][:,j]] for j in range(3));fn=np.cross(b-a,c-a).sum(0);idx.append(dict(file=f,model=m,tris=len(p['idx']),verts=len(p['pos']),lo=p['pos'].min(0).tolist(),hi=p['pos'].max(0).tolist(),face=(fn/np.linalg.norm(fn)).round(2).tolist()))
        if m in ('rock_moss_set_01','rock_moss_set_02','boulder_01','rock_face_01','rock_face_02','mountainside','coastal_cliff_01'):
            t=mats[0];D=RAW+f'models/{m}/';c=cv2.imread(D+t['diff']).astype(np.float32);n=cv2.imread(D+t['nor']);a=cv2.imread(D+t['arm']);c*=(.5+.5*cv2.resize(a,(c.shape[1],c.shape[0]))[...,2:3]/255.)
            q=min(2048,c.shape[1]);jpg('r_'+m,rs(c,q),88,False);n=rs(n,q);a=rs(a,q);jpg('r_'+m+'_n',np.dstack([a[...,1],n[...,1],n[...,2]]),90)
    json.dump(idx,open(E+'index.json','w'));print(*[f"{d['file']} t{d['tris']} {np.round(d['lo'],1).tolist()} {np.round(d['hi'],1).tolist()} face{d['face']}" for d in idx if d['tris']>12000 or 'cliff' in d['file']],sep='\n')
