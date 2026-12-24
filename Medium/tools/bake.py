# Запекает растения Poly Haven (CC0) в «облака карточек» и дальние импосторы.
# BAKE_OUT меняет папку результата. Точки считаются порциями, пик памяти ниже 12 ГБ.
# python Tools/bake.py  ->  SrcClaude/assets/flora_*.webp + flora.json
import json,sys,os,numpy as np,cv2
D='Work/dl/'; OUT=os.environ.get('BAKE_OUT','SrcClaude/assets/'); rng=np.random.default_rng(7)
CT={5126:np.float32,5125:np.uint32,5123:np.uint16,5121:np.uint8}; NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def img(p):
    a=cv2.imdecode(np.fromfile(p,np.uint8),cv2.IMREAD_COLOR)[:,:,::-1].astype(np.float32)/255; return a
def load(i,nodes=None,leaf=(),alpha=None):
    g=json.load(open(f'{D}{i}/{i}.gltf')); buf=[np.memmap(f"{D}{i}/{b['uri']}",np.uint8,'r') for b in g['buffers']]
    def acc(k):
        a=g['accessors'][k]; b=g['bufferViews'][a['bufferView']]; n=NC[a['type']]; t=np.dtype(CT[a['componentType']])
        o=b.get('byteOffset',0)+a.get('byteOffset',0); return np.frombuffer(buf[b['buffer']][o:o+a['count']*n*t.itemsize].tobytes(),t).reshape(-1,n)
    tex={}; res=[]
    for ni,n in enumerate(g['nodes']):
        if 'mesh' not in n or (nodes is not None and ni not in nodes): continue
        q=n.get('rotation',[0,0,0,1]); x,y,z,w=q
        R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])*np.array(n.get('scale',[1,1,1]))
        for p in g['meshes'][n['mesh']]['primitives']:
            if 'TEXCOORD_0' not in p['attributes']: continue
            m=g['materials'][p['material']]; u=g['images'][g['textures'][m['pbrMetallicRoughness']['baseColorTexture']['index']]['source']]['uri']
            if u not in tex: tex[u]=img(f'{D}{i}/{u}')
            P=acc(p['attributes']['POSITION'])@R.T; U=acc(p['attributes']['TEXCOORD_0']); I=acc(p['indices']).reshape(-1,3)
            isleaf=any(l in m['name'] for l in leaf) if leaf else True
            A=img(f'{D}{i}/textures/{alpha}')[:,:,0] if alpha and isleaf else None
            res.append((m['name'],P,U,I,tex[u],A))
    return res
def points(prims,px,cap=2e7,part=250000):
    O=[]
    for name,P,U,I,t,A in prims:
        tot=0.
        for i in range(0,len(I),part):
            J=I[i:i+part]; tot+=float((np.linalg.norm(np.cross(P[J[:,1]]-P[J[:,0]],P[J[:,2]]-P[J[:,0]]),axis=1)/2).sum())/(px*px)*1.6
        q=min(1,cap/max(1,tot+len(I))); add=.55 if len(I)<3e6 else .25
        for i in range(0,len(I),part):
            J=I[i:i+part]; a,b,c=P[J[:,0]],P[J[:,1]],P[J[:,2]]; want=np.linalg.norm(np.cross(b-a,c-a),axis=1)/2/(px*px)*1.6*q
            f=np.repeat(np.arange(len(J)),np.floor(want+rng.random(len(J))+add).astype(np.int64))
            r=np.sqrt(rng.random(len(f),np.float32))[:,None]; s=rng.random(len(f),np.float32)[:,None]; w=(1-r,r*(1-s),r*s)
            p=(a[f]*w[0]+b[f]*w[1]+c[f]*w[2]).astype(np.float32); u=U[J[f,0]]*w[0]+U[J[f,1]]*w[1]+U[J[f,2]]*w[2]
            h,wd=t.shape[:2]; col=t[((u[:,1]%1)*h).astype(np.int32)%h,((u[:,0]%1)*wd).astype(np.int32)%wd]
            if A is not None:
                hh,ww=A.shape; ok=A[((u[:,1]%1)*hh).astype(np.int32)%hh,((u[:,0]%1)*ww).astype(np.int32)%ww]>.4; p,col=p[ok],col[ok]
            O.append((p,col.astype(np.float32)))
    P=np.concatenate([o[0] for o in O]); C=np.concatenate([o[1] for o in O]); return P,C
def splat(x,y,z,c,w,h,ss=3):
    W,H=w*ss,h*ss; ix=(x*ss).astype(np.int64); iy=(y*ss).astype(np.int64); ok=(ix>=0)&(iy>=0)&(ix<W)&(iy<H); ix,iy,z,c=ix[ok],iy[ok],z[ok],c[ok]
    k=iy*W+ix; o=np.argsort(z,kind='stable'); im=np.zeros((W*H,4),np.float32); im[k[o],:3]=c[o]; im[k,3]=1
    im=im.reshape(h,ss,w,ss,4); a=im[...,3:].sum((1,3)); rgb=(im[...,:3]*im[...,3:]).sum((1,3))/np.maximum(a,1); return np.concatenate([rgb,a/(ss*ss)],2)
def bleed(im):
    # цвет под прозрачностью, чтобы мип-уровни не темнели
    rgb,a=im[...,:3].copy(),im[...,3:]; acc_c,acc_a=rgb*a,a.copy(); out=rgb.copy(); done=(a[...,0]>.02)
    for s in (3,7,15,31,63):
        cc=cv2.blur(acc_c,(s,s)); aa=cv2.blur(acc_a[...,0],(s,s)); m=(~done)&(aa>1e-4); out[m]=(cc/np.maximum(aa,1e-6)[...,None])[m]; done|=m
    out[~done]=rgb[a[...,0]>.3].mean(0) if (a>.3).any() else 0
    return np.concatenate([out,a],2)
def save(n,im,q=88):
    b=(np.clip(im,0,1)*255+.5).astype(np.uint8); b=cv2.cvtColor(b,cv2.COLOR_RGBA2BGRA)
    cv2.imencode('.webp',b,[cv2.IMWRITE_WEBP_QUALITY,q])[1].tofile(OUT+n)
def kmeans(P,K,scale=(1,1,1),it=14):
    S=P[rng.choice(len(P),min(len(P),60000),False)]*np.array(scale,np.float32); C=S[rng.choice(len(S),K,False)]
    from numpy import newaxis as N
    def lab(X):
        r=np.empty(len(X),np.int32)
        for i in range(0,len(X),200000):
            x=X[i:i+200000]; r[i:i+200000]=np.argmin((x*x).sum(1)[:,N]-2*x@C.T+(C*C).sum(1),1)
        return r
    for _ in range(it):
        l=lab(S); 
        for k in range(K):
            m=l==k
            C[k]=S[m].mean(0) if m.any() else S[rng.integers(len(S))]
    return lab(P*np.array(scale,np.float32))
META={}
def crown(P,c,h):
    rad=np.hypot(P[:,0],P[:,2]); b=np.clip((P[:,1]/h*24).astype(int),0,23); R=np.array([np.percentile(rad[b==k],95) if (b==k).sum()>20 else .3 for k in range(24)])
    d=np.clip(rad/np.maximum(R[b],.2),0,1); return c*(.42+.58*d[:,None]**1.1)
def cloud(name,wood,leafy,K,size,scale=(1,1,1),sat=1,gain=1,up=0,views=8,VW=256,VH=512,trunk=True,ao=True):
    """leafy — точки карточек, wood — примитивы ствола"""
    P,C=leafy; h=P[:,1].max(); C=C*gain; g=C.mean(1,keepdims=True); C=np.clip(g+(C-g)*sat,0,1)
    if ao: C=crown(P,C,h)
    L=kmeans(P,K,scale); cards=[]; tot=0; order_=np.argsort(L,kind='stable').astype(np.int32); cut=np.concatenate([[0],np.cumsum(np.bincount(L,minlength=K))])
    for k in range(K):
        m=order_[cut[k]:cut[k+1]]   # индексы точек карточки вместо маски на всё дерево
        if len(m)<60: continue
        p=P[m]; o=p.mean(0); u,s,vt=np.linalg.svd((p[::max(1,len(p)//4000)]-o),full_matrices=False); n=vt[2]; n=n*np.sign(n[1] or 1)
        ax=vt[0]; ay=np.cross(n,ax); q=np.stack([(p-o)@ax,(p-o)@ay,(p-o)@n],1).astype(np.float32); lo,hi=np.percentile(q[:,:2],.4,0),np.percentile(q[:,:2],99.6,0); cards.append([m,o,ax,ay,n,q,lo,hi]); tot+=np.prod(hi-lo)
    dens=np.sqrt(size*size*.80/tot)
    while True:                                           # полочная упаковка
        it=[(np.ceil((c[7]-c[6])*dens).astype(int)+4) for c in cards]; order=sorted(range(len(it)),key=lambda i:-it[i][1]); x=y=sh=0; pos={}
        for i in order:
            w,hh=it[i]
            if x+w>size: x=0;y+=sh;sh=0
            pos[i]=(x,y); x+=w; sh=max(sh,hh)
        if y+sh<=size and max(i[0] for i in it)<=size: break
        dens*=.97
    A=np.zeros((size,size,4),np.float32); pos3,uv,nor,ix=[],[],[],[]; cy=h*.45
    for i,(m,o,ax,ay,n,q,lo,hi) in enumerate(cards):
        w,hh=it[i]; X,Y=pos[i]; im=splat((q[:,0]-lo[0])*dens+2,(q[:,1]-lo[1])*dens+2,q[:,2],C[m],w,hh,SS[0]); A[Y:Y+hh,X:X+w]=bleed(im)
        b=len(pos3)
        for a_,b_ in ((0,0),(1,0),(1,1),(0,1)):
            e=o+ax*(lo[0]+(hi[0]-lo[0])*a_)+ay*(lo[1]+(hi[1]-lo[1])*b_); pos3.append(e); uv.append(((X+2+(w-4)*a_)/size,(Y+2+(hh-4)*b_)/size))
            v=np.array([e[0],(e[1]-cy)*.45+ .35*h*.2+up,e[2]]); nor.append(v/np.linalg.norm(v))
        ix+=[b,b+1,b+2,b,b+2,b+3]
    save(f'flora_{name}.webp',A)
    meta=dict(h=float(h),pos=np.round(np.array(pos3),3).ravel().tolist(),uv=np.round(np.array(uv),5).ravel().tolist(),nor=np.round(np.array(nor),3).ravel().tolist(),ix=ix)
    if trunk and wood is not None:
        W=wood; t=[]
        for j in range(13):
            yy=j/12*W[:,1].max()*.97; m=abs(W[:,1]-yy)<W[:,1].max()*.03; s=W[m]
            if len(s)<4: continue
            c=np.median(s,0); t.append([float(c[0]),float(yy),float(c[2]),float(np.percentile(np.hypot(s[:,0]-c[0],s[:,2]-c[2]),RP[0]))])
        meta['trunk']=np.round(t,3).tolist()
    PP=P if wood is None else np.concatenate([P,wood]); CC=C if wood is None else np.concatenate([C,np.full((len(wood),3),.13,np.float32)*np.array([1.1,1,.85],np.float32)])
    if views:
        r=np.percentile(np.hypot(PP[:,0],PP[:,2]),99.8); V=np.zeros((VH*2,VW*4,4),np.float32)
        for k in range(views):
            a=k*2*np.pi/views; X=PP[:,0]*np.cos(a)-PP[:,2]*np.sin(a); Z=PP[:,0]*np.sin(a)+PP[:,2]*np.cos(a)
            im=splat((X/r*.5+.5)*VW,(1-PP[:,1]/h)*(VH-2)+1,Z,CC,VW,VH); V[(k//4)*VH:(k//4+1)*VH,(k%4)*VW:(k%4+1)*VW]=bleed(im)
        save(f'flora_{name}_far.webp',V); meta['r']=float(r)
    META[name]=meta; json.dump(META,open(OUT+'flora.json','w'),separators=(',',':')); print(name,len(cards),'cards',len(P),'pts','dens',round(float(dens),1),'px/m',flush=True)
def tree(name,i,nodes,leaf,alpha,K,size,px,**k):
    pr=load(i,nodes,leaf,alpha); wood=[p for p in pr if 'trunk' in p[0] or p[0]=='island_tree_02']; rest=[p for p in pr if p not in wood] if False else [p for p in pr if not('trunk' in p[0] or p[0]=='island_tree_02')]
    P,C=points(rest,px); w=points([(a,b,c,d,e,None) for a,b,c,d,e,f in wood],.018)[0]; y0=min(P[:,1].min(),w[:,1].min()); c=np.median(w[w[:,1]<w[:,1].max()*.1],0); s=np.array([c[0],max(y0,0),c[2]],np.float32); cloud(name,w-s,(P-s,C),K,size,**k)
def tree2(name,i,nodes,leaf,alpha,K,size,px,wood,woodcards=False,rp=70,**k):
    pr=load(i,nodes,leaf,alpha); W=[p for p in pr if p[0] in wood]; rest=[p for p in pr if p[0] not in wood]
    P,C=points(rest,px); w,wc=points([(a,b,c,d,e,None) for a,b,c,d,e,f in W],.012,2e6); y0=np.percentile(w[:,1],.1); c=np.median(w[w[:,1]<y0+(w[:,1].max()-y0)*.05],0); s=np.array([c[0],y0,c[2]],np.float32)
    if woodcards: P=np.concatenate([P,w]); C=np.concatenate([C,wc])
    RP[0]=rp; cloud(name,w-s,(P-s,C),K,size,trunk=not woodcards,**k); RP[0]=70
RP=[70]; SS=[3]
def meadow():
    """Пять полос луга 1,2×0,6 м из отдельных кустиков, вид сбоку"""
    src={i:[points([p],.0012) for p in load(i,None,(),a)] for i,a in (('grass_medium_01','Alpha.jpg'),('grass_medium_02','Alpha.jpg'),('weed_plant_02','Alpha.jpg'),('fern_02','Alpha.jpg'),('shrub_03','Alpha.jpg'))}
    W,H=1024,384; A=np.zeros((H*5,W,4),np.float32)
    mixs=[{'grass_medium_01':60,'grass_medium_02':16},{'grass_medium_01':34,'grass_medium_02':34},{'grass_medium_01':40,'weed_plant_02':8,'shrub_03':4},{'fern_02':7,'grass_medium_01':22},{'grass_medium_02':44,'shrub_03':7}]
    for r,mx in enumerate(mixs):
        PP,CC=[],[]
        for k,n in mx.items():
            for _ in range(n):
                p,c=src[k][rng.integers(len(src[k]))]; p=p-np.array([np.median(p[:,0]),0,np.median(p[:,2])]); a=rng.random()*6.28; s=.75+rng.random()*.6; f=rng.random()*.9+.05
                q=np.stack([p[:,0]*np.cos(a)-p[:,2]*np.sin(a),p[:,1]-max(0,p[:,1].min()),p[:,0]*np.sin(a)+p[:,2]*np.cos(a)],1)*s; q[:,0]+=(f-.5)*1.06; q[:,2]+=(rng.random()-.5)*.5
                PP.append(q); g=np.clip(q[:,1:2]/.22,0,1); CC.append(c*(.38+.62*g)*(.85+.3*rng.random()))
        P,C=np.concatenate(PP),np.concatenate(CC); im=splat((P[:,0]/1.2+.5)*W,(1-P[:,1]/.45)*H,P[:,2],C,W,H,2); im[...,3]=np.clip(im[...,3]*1.5,0,1); A[r*H:(r+1)*H]=bleed(im)
    save('flora_meadow.webp',A); print('meadow')
def shrub():
    pr=load('shrub_02',None,(),'Alpha.jpg')
    for k in range(3):
        P,C=points([pr[k]],.0035); P=P-np.array([np.median(P[:,0]),P[:,1].min(),np.median(P[:,2])],np.float32); cloud(f'shrub{k}',None,(P,C),20,512,views=0,trunk=False,sat=.95)
if __name__=='__main__':
    want=sys.argv[1:] or ['fir','leaf','meadow']
    if os.path.exists(OUT+'flora.json'): META.update(json.load(open(OUT+'flora.json')))
    if 'fir' in want:
        for k,n in enumerate('ab'): tree('fir_'+n,'fir_tree_01',[k],('twig',),'twig_alpha.jpg',210 if n=='a' else 170,2048,.0065,scale=(1,1.7,1))
    if 'leaf' in want:
        tree('leaf_a','island_tree_02',None,('leaves',),'leaves_alpha.jpg',150,2048,.0021,up=.2); tree('leaf_b','tree_small_02',None,('leaves',),'leaves_alpha.jpg',170,2048,.0021,up=.2)
    if 'oak' in want:
        SS[0]=2; tree2('oak','jacaranda_tree',None,('leaves',),'leaves_alpha.jpg',520,4096,.0045,('jacaranda_tree_trunk',),True,up=.2,VW=512,VH=512); SS[0]=3
    if 'new' in want:
        T='twig_alpha.jpg'
        for k in (0,2): tree2('pine_'+'abc'[k],'pine_tree_01',[k],('twig',),T,230,2048,.0065,('pine_tree_01_trunk_'+'abc'[k],),scale=(1,1.4,1))
        for k in (0,1,2): tree2('sap_'+'abc'[k],'fir_sapling_medium',[k],('twigs',),'twigs_alpha.jpg',[230,190,170][k],2048,.004,('fir_sapling_medium_branches',),rp=12,scale=(1,1.6,1))
        SS[0]=2
        tree2('oak','jacaranda_tree',None,('leaves',),'leaves_alpha.jpg',520,4096,.0045,('jacaranda_tree_trunk',),True,up=.2,VW=512,VH=512)
        SS[0]=3
        tree2('ash','island_tree_01',None,('leaves',),'leaves_alpha.jpg',240,2048,.0028,('island_tree_01',),True,up=.2,VW=512,VH=512)
        for n,i,k,a in (('bush_a','searsia_lucida',0,'Alpha.jpg'),('bush_b','searsia_burchellii',0,'Alpha.jpg'),('bush_c','searsia_burchellii',2,'Alpha.jpg')): tree2(n,i,[k],('leaves','twigs',i),a,150 if n!='bush_b' else 210,2048 if n=='bush_b' else 1024,.0022,(i,),True,VW=256,VH=256,up=.3)
    if 'meadow' in want: meadow()
    if 'shrub' in want: shrub()

