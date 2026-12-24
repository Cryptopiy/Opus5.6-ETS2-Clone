"""Модели потока -> game/data/car_models.bin (сетки) и game/data/car_maps.bin (нормали и щели).
  python tools/cars_build.py            всё
  python tools/cars_build.py sedan suv  пересобрать названные, остальные взять из work/cars_cache"""
import os,sys,json,time,pickle,zlib
for v in('OMP_NUM_THREADS','OPENBLAS_NUM_THREADS','MKL_NUM_THREADS'):os.environ.setdefault(v,'2')
from pathlib import Path
from multiprocessing import Pool
root=Path(__file__).resolve().parents[1];sys.path.insert(0,str(root/'tools'))
import numpy as np
out=Path(os.environ.get('CARS_OUT',root/'game/data'));cache=root/'work/cars_cache';cache.mkdir(exist_ok=True)
SURF=['car_paint','car_trim','car_tent','car_glass','car_tail','car_head']
EDGE=[0.,.0095,.030,.080] # ошибка уровня в метрах: чем больше, тем дальше включается
def gather(k):
    """куски Kit -> поверхности с общим буфером вершин и списком уровней"""
    from cars_kit import occlusion
    # затенение: по ближнему уровню
    V=[];N=[];F=[];n=0
    for q in k.c:
        if '0' not in q['lod'] or q['sf']=='car_glass' or 2<=q['uv2'][0,0]<3:continue
        f=q['F']['0'] if isinstance(q['F'],dict) else q['F'];V.append(q['V']);N.append(q['N']);F.append(f+n);n+=len(q['V'])
    V=np.concatenate(V);N=np.concatenate(N);F=np.concatenate(F);out={}
    for sf in SURF:
        cs=[q for q in k.c if q['sf']==sf]
        if not cs:continue
        lv=[[],[],[],[]];n=0;A_={x:[] for x in('V','N','uv','uv2','C')}
        for q in cs:
            for i in range(4):
                if str(i) in q['lod']:lv[i].append((q['F'][str(i)] if isinstance(q['F'],dict) else q['F'])+n)
            for x in A_:A_[x].append(q[x])
            n+=len(q['V'])
        a={x:np.concatenate(v).astype(np.float32) for x,v in A_.items()};lv=[np.concatenate(l).astype(np.int32) if l else np.zeros((0,3),np.int32) for l in lv]
        # одинаковые вершины одним номером
        key=np.concatenate([np.round(a['V']*20000),np.round(a['N']*500),np.round(a['uv']*20000),np.round(a['uv2']*2000),np.round(a['C']*255)],1).astype(np.int64)
        _,fi,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);inv=inv.ravel();a={x:v[fi] for x,v in a.items()};lv=[inv[l] for l in lv]
        us=np.unique(np.concatenate([l.ravel() for l in lv]));mp=np.full(len(fi),-1);
        # порядок по первому появлению: лучше для кэша вершин
        al=np.concatenate([l.ravel() for l in lv]);_,f1=np.unique(al,return_index=True);od=al[np.sort(f1)];mp[od]=np.arange(len(od));a={x:v[od] for x,v in a.items()};lv=[mp[l] for l in lv]
        if sf in('car_paint','car_trim','car_tent'):
            wh=(a['uv2'][:,0]>=1)&(sf=='car_trim');ao=np.ones(len(a['V']),np.float32);m=~wh;ao[m]=occlusion_at(a['V'][m],a['N'][m],V,F)
            if sf=='car_tent':a['ao']=ao
            elif sf=='car_trim':a['uv2'][m,1]=ao[m]
            else:a['uv2'][m,1]=np.minimum(a['uv2'][m,1],ao[m])
        lv=[l[:,::-1].astype(np.int32) for l in lv] # в Godot лицевая сторона по часовой
        out[sf]=(a,lv)
    return out
def occlusion_at(P,Nn,V,F,n=80,cell=.022):
    from cars_kit import norm,raster,ss
    i=np.arange(n)+.5;ph=np.pi*(1+5**.5)*i;y=1-2*i/n;r=np.sqrt(1-y*y);D=np.stack([r*np.cos(ph),y,r*np.sin(ph)],1);s=np.zeros(len(P));w=np.zeros(len(P));Vb=P+Nn*.010
    if V[:,2].max()-V[:,2].min()>8:cell=.04
    for d in D:
        k=np.maximum(Nn@d,0);wt=1. if d[1]>0 else .30*(1+d[1])
        if d[1]<-.05:
            w+=k*wt;s+=k*wt*ss(.1,1.6,Vb[:,1]/-d[1]);continue
        a=norm(np.cross(d,[0,1,0] if abs(d[1])<.9 else [1,0,0]));b=np.cross(a,d);Q=np.stack([V@a,V@b,-(V@d)],1);lo=Q[:,:2].min(0)-cell;W,H=((Q[:,:2].max(0)-lo)/cell+2).astype(int)
        _,_,z=raster(np.stack([(Q[:,0]-lo[0])/cell,(Q[:,1]-lo[1])/cell,Q[:,2]],1),F,W,H);ix=np.clip(((Vb@a-lo[0])/cell).astype(int),0,W-1);iy=np.clip(((Vb@b-lo[1])/cell).astype(int),0,H-1)
        vis=-(Vb@d)<z.reshape(H,W)[iy,ix]+cell*1.4;s+=k*wt*vis;w+=k*wt
    return s/np.maximum(w,1e-6)
def bc4(a):
    """0..1 -> блоки BC4"""
    q=np.clip(np.round(a*255),0,255).astype(np.int32);h,w=q.shape;b=q.reshape(h//4,4,w//4,4).transpose(0,2,1,3).reshape(-1,16);hi,lo=b.max(1),b.min(1);hi=np.where(hi==lo,np.minimum(hi+1,255),hi);lo=np.where(hi==lo,lo-1,lo)
    t=np.clip(np.round((hi[:,None]-b)*7/(hi-lo)[:,None]),0,7).astype(np.int64);code=np.array([0,2,3,4,5,6,7,1])[t];bits=(code<<(np.arange(16)*3)).sum(1)
    o=np.empty((len(b),8),np.uint8);o[:,0]=hi;o[:,1]=lo
    for i in range(6):o[:,2+i]=(bits>>(8*i))&255
    return o.tobytes()
def mips(a):
    while True:
        yield a
        if a.shape[0]<=1:return
        a=(a[0::2,0::2]+a[1::2,0::2]+a[0::2,1::2]+a[1::2,1::2])*.25
def maps(nm,sd):
    A_=b''.join(np.round(m.astype(np.float32)*1024)/1024 and b'' if 0 else (np.round(m*1024)/1024).astype(np.float16).tobytes() for m in mips(nm));B=b''
    for m in mips(sd):
        if m.shape[0]<4:m=np.full((4,4),m.mean())
        B+=bc4(m)
    return zlib.compress(A_,6),len(A_),zlib.compress(B,6),len(B)
def one(name):
    t=time.time()
    try:
        import cars_specs as cs
        if name in cs.S:
            from cars_light import Light
            b=Light(cs.S[name],layer=LAYER.index(name));nm,sd=b.bake();mp=maps(nm,sd);meta=b.meta()
        else:
            import cars_trucks as ct
            b=ct.build(name,LAYER);mp=b.maps() if hasattr(b,'maps') else None;meta=b.meta()
            if mp is not None and not isinstance(mp[0],bytes):mp=maps(*mp)
        pt={n:(gather(k),[round(float(x),4) for x in c]) for n,(k,c) in b.parts().items()} if hasattr(b,'parts') else {}
        r=dict(surf=gather(b.k),meta=meta,map=mp,parts=pt);pickle.dump(r,open(cache/f'{name}.pkl','wb'));tr=[sum(len(l[i]) for _,l in r['surf'].values()) for i in range(4)]
        return f'{name} {time.time()-t:.0f} с, треугольники {tr}, вершин {sum(len(a["V"]) for a,_ in r["surf"].values())}'
    except Exception:
        import traceback;return name+' ОШИБКА\n'+traceback.format_exc()[-700:]
def names():
    import cars_specs as cs
    lay=list(cs.S);tr=[]
    try:
        import cars_trucks as ct;lay+=ct.CABS;tr=ct.CABS_ONLY+ct.TRUCKS
    except ImportError:pass
    return lay,tr
LAYER,TR=names()
def pack():
    head={'models':{},'layers':LAYER,'dim':[]};blob=[];off=0
    def put(a):
        nonlocal off
        b=a.tobytes();blob.append(b);r=[off,len(b)];off+=len(b);return r
    ms=[];cabs={}
    try:
        import cars_trucks as ct;cabs={c:[t for t,v in ct.T.items() if v[0]==c] for c in ct.CABS}
    except ImportError:pass
    for name in list(dict.fromkeys(LAYER+TR)):
        f=cache/f'{name}.pkl'
        if not f.exists():
            if name in LAYER:ms.append(None)
            print('нет',name);continue
        r=pickle.load(open(f,'rb'))
        if name in LAYER:ms.append(r['map']);m=r['meta'];head['dim'].append([m.get('zf',0),m.get('zr',0),m.get('r',.33),m.get('belt',1.)])
        if not r['surf']:continue
        def store(sf_):return [dict(m=sf,n=len(a['V']),v=put(a['V']),nm=put(a['N']),uv=put(a['uv']),uv2=put(a['uv2']),c=put(a['C']),lods=[[EDGE[i],*put(l)] for i,l in enumerate(lv)]) for sf,(a,lv) in sf_.items()]
        if name not in cabs:head['models'][name]=dict(meta=r['meta'],surf=store(r['surf']))
        for n,(sf_,at) in r.get('parts',{}).items():
            e=dict(meta=dict(at=at),surf=store(sf_))
            for own in(cabs[name] if name in cabs else [name]):head['models'][f'{own}.{n}']=e
    raw=b''.join(blob);z=zlib.compress(raw,6);head['raw']=len(raw);j=json.dumps(head,separators=(',',':')).encode();j+=b' '*(-len(j)%4)
    (out/'car_models.bin').write_bytes(np.uint32(len(j)).tobytes()+j+z)
    h2=[];b2=[];o=0
    for m in ms:
        if m is None:m=maps(np.zeros((1024,1024,2),np.float32),np.ones((1024,1024),np.float32))
        h2.append([o,len(m[0]),m[1],o+len(m[0]),len(m[2]),m[3]]);b2+=[m[0],m[2]];o+=len(m[0])+len(m[2])
    j=json.dumps(h2).encode();j+=b' '*(-len(j)%4);(out/'car_maps.bin').write_bytes(np.uint32(len(j)).tobytes()+j+b''.join(b2))
    print('модели',round((len(z))/1e6,1),'МБ из',round(len(raw)/1e6,1),'карты',round(o/1e6,1),'МБ, слоёв',len(ms))
if __name__=='__main__':
    want=sys.argv[1:] or list(dict.fromkeys(LAYER+TR))
    if want!=['pack']:
        cabs=[w for w in want if w.startswith('cab_')];rest=[w for w in want if w not in cabs] # фурам нужны готовые кабины
        for part in(cabs+[w for w in rest if w in LAYER],[w for w in rest if w not in LAYER]):
            if part:
                with Pool(min(int(os.environ.get('CARS_JOBS','3')),len(part)),maxtasksperchild=1) as p:
                    for r in p.imap_unordered(one,part):print(r,flush=True)
    pack()
