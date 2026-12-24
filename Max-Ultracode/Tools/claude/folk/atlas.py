"""Детали одежды и тела: панели выкройки, развёртка, запекание рельефа и цвета, уровни детализации."""
from core import *

class Part:
    """Высокая сетка детали.

    V,T     итоговое положение (поза покоя) и треугольники
    V0      положение в пространстве выкройки, по нему ищутся швы, карманы и веса
    label   номер панели для каждой грани, flat[label](V0) -> начальная развёртка в метрах (направо, вверх)
    paint   функция(ctx) -> dict(albedo sRGB, tint, rough, height в метрах)
    weights функция(V0, V) -> (n, кости)
    """
    def __init__(s,name,V,T,label,flat,paint,weights,V0=None,budget=1.,dens=1.,tint=0,two=False,extra=None,soft=.035,keepflat=False,mat=0,ring=.026):
        s.name,s.V,s.T,s.label,s.flat,s.paint,s.weights=name,np.asarray(V,float),np.asarray(T,'i4'),np.asarray(label),flat,paint,weights;s.V0=s.V if V0 is None else np.asarray(V0,float)
        s.budget,s.dens,s.tint,s.two,s.extra,s.soft,s.keepflat,s.mat,s.ring=budget,dens,tint,two,extra or {},soft,keepflat,mat,ring;s.N=vnormals(s.V,s.T);s.panels=[]
    def prepare(s):
        """Панели с припуском ring метров и развёрткой без растяжений"""
        edge=np.median(np.linalg.norm(s.V[s.T[:,0]]-s.V[s.T[:,1]],axis=1));rings=int(np.ceil(s.ring/edge));n=len(s.V)
        s.NS=nrm(diffuse(s.V,s.T,s.N,s.soft)) if s.soft>0 else s.N
        flipped=(s.NS*s.N).sum(1)<0;s.NS[flipped]=s.N[flipped]
        for l in np.unique(s.label):
            core=s.label==l;m=np.zeros(n,bool);m[s.T[core]]=True
            for _ in range(rings):f=m[s.T].any(1);m[s.T[f]]=True
            f=m[s.T].all(1);cc=components(n,s.T[f]);main=np.bincount(cc[s.T[f][:,0]]).argmax();idx=np.nonzero(f)[0];idx=idx[cc[s.T[idx][:,0]]==main];V,T,u=compact(s.V,s.T[idx]);uv0=s.flat[l](s.V0[u])
            uv=uv0 if s.keepflat else unwrap(V,T,uv0)
            c=np.isin(u,np.unique(s.T[core]));A=uv[c]-uv[c].mean(0);B=uv0[c]-uv0[c].mean(0);a=np.arctan2((A[:,0]*B[:,1]-A[:,1]*B[:,0]).sum(),(A*B).sum());R=np.array([[np.cos(a),np.sin(a)],[-np.sin(a),np.cos(a)]]);uv=(uv-uv[c].mean(0))@R+uv0[c].mean(0)
            e1=uv[T[:,1]]-uv[T[:,0]];e2=uv[T[:,2]]-uv[T[:,0]];ar=e1[:,0]*e2[:,1]-e1[:,1]*e2[:,0];bad=(ar<=0).mean()
            if bad>.02:print(f'  {s.name}/{l}: перевёрнутых граней {bad:.1%}')
            p1=V[T[:,1]]-V[T[:,0]];p2=V[T[:,2]]-V[T[:,0]];q=np.where(np.abs(ar)<1e-12,1e-12,ar);du=(p1*e2[:,1:2]-p2*e1[:,1:2])/q[:,None]
            t=np.zeros((len(V),3));w=np.maximum(ar,0)
            for i in range(3):
                for k in range(3):t[:,k]+=np.bincount(T[:,i],du[:,k]*w,len(V))
            t=diffuse(V,T,t/np.maximum(np.bincount(T.ravel(),np.repeat(w,3),len(V)),1e-12)[:,None],max(s.soft,.004)) if s.soft>0 else t
            N=s.NS[u];t=nrm(t-N*(t*N).sum(1,keepdims=True));s.panels.append(dict(id=l,core=np.nonzero(core)[0],vert=u,V=V,T=T,uv=uv,tan=t,lo=uv.min(0),hi=uv.max(0)))
        return s

def place(parts,size,mm,margin=6):
    """Общий лист size px. mm - миллиметров на тексель при dens=1; подбирается, чтобы всё поместилось."""
    P=[(p,q) for p in parts for q in p.panels];lo,hi=mm*.55,mm*6
    def test(m):
        S=[np.ceil((q['hi']-q['lo'])*1000/(m/p.dens))+margin for p,q in P];pos,rt,H=pack([tuple(s) for s in S],size);return H<=size,pos,rt
    for _ in range(16):
        c=(lo+hi)/2;ok,pos,rt=test(c)
        if ok:hi=c;best=(c,pos,rt)
        else:lo=c
    m,pos,rt=best
    for (p,q),(x,y),r in zip(P,pos,rt):
        k=1000/(m/p.dens);u=(q['uv']-q['lo'])*k+margin/2;h=(q['hi']-q['lo'])*k+margin
        q['px']=np.c_[x+u[:,1],y+u[:,0]] if r else np.c_[x+u[:,0],y+h[1]-u[:,1]];q['rot']=r;q['k']=k
    print(f'  лист {size}: {m:.2f} мм на тексель, панелей {len(P)}');return m
def bake(parts,size,occ=None):
    """-> albedo+окраска (H,W,4), нормаль xy + AO + шероховатость (H,W,4). Нормаль в осях: направо, вверх, наружу."""
    A=np.zeros((size,size,4),'f');B=np.zeros((size,size,4),'f');mask=np.zeros((size,size),bool)
    for p in parts:
        H=curvature(p.V,p.T,p.N,p.extra.get('cav',.005));H=np.sign(H)*np.maximum(np.abs(H)-15,0)*1.2 if .0089<p.extra.get('cav',0)<.1 else H;ao=p.occ if hasattr(p,'occ') else np.ones(len(p.V),'f')
        for q in p.panels:
            lo=np.maximum(np.floor(q['px'].min(0)).astype(int)-2,0);hi=np.minimum(np.ceil(q['px'].max(0)).astype(int)+2,size);W_,H_=hi-lo;f,b=raster(q['px']-lo,q['T'],W_,H_);m=f>=0;u=q['vert'];T=q['T'];G=lambda a:interp(f,b,T,a)[m]
            N=nrm(G(p.N[u]));NS=nrm(G(p.NS[u]));t=G(q['tan']);t=nrm(t-NS*(t*NS).sum(1,keepdims=True));bt=np.cross(NS,t);ctx=dict(p0=G(p.V0[u]),p=G(p.V[u]),uv=G(q['uv'].astype('f')),N=N,ao=G(ao[u]),cav=G(H[u].astype('f')),panel=q['id'],part=p,mask=m,k=q['k'],rot=q['rot'])
            for n,a in p.extra.items():
                if isinstance(a,np.ndarray) and len(a)==len(p.V):ctx[n]=G(a[u].astype('f'))
            r=p.paint(ctx);nx=(N*t).sum(1);ny=(N*bt).sum(1);nz=np.maximum((N*NS).sum(1),.15)
            h=np.zeros((H_,W_),'f');h[m]=np.broadcast_to(r.get('height',0.),m.sum());h=bleed(h,m) if m.any() else h;gy,gx=np.gradient(h);gx*=q['k'];gy*=q['k'];du,dv=(gy,gx) if q['rot'] else (gx,-gy)
            n=np.stack([nx/nz-du[m],ny/nz-dv[m],np.ones_like(nx)],1);n/=np.linalg.norm(n,axis=1,keepdims=True)
            a=np.zeros((H_,W_,4),'f');a[m,:3]=r['albedo'];a[m,3]=r.get('tint',0.);c=np.zeros((H_,W_,4),'f');c[m,:2]=n[:,:2];c[m,2]=np.broadcast_to(r.get('ao',ctx['ao']),m.sum());c[m,3]=np.broadcast_to(r.get('rough',.8),m.sum())
            sl=(slice(lo[1],hi[1]),slice(lo[0],hi[0]));w=m&~mask[sl];A[sl][w]=a[w];B[sl][w]=c[w];mask[sl]|=m
    return bleed(A,mask),bleed(B,mask),mask
def occlude(parts,extra=(),reach=(.05,.35),mix=(.75,.55),count=56,floor=0.):
    """Затенение вершин: мелкие складки и крупные формы отдельно"""
    Vs=[p.V for p in parts]+[v for v,_ in extra];b=np.cumsum([0]+[len(v) for v in Vs]);V=np.concatenate(Vs);T=np.concatenate([p.T+b[i] for i,p in enumerate(parts)]+[t+b[len(parts)+i] for i,(_,t) in enumerate(extra)]);S=scene(V,T)
    def shade(S_,V_,N_):near=occlusion(S_,V_,N_,reach[0],count,.0012);far=occlusion(S_,V_,N_,reach[1],count,.003);return lerp(1,near,mix[0])*lerp(1,far,mix[1])
    for i,p in enumerate(parts):
        # точка считается по чуть сглаженной поверхности, чтобы сетка не проступала
        a=shade(S,p.V,p.N);u=p.extra.get('arm')
        if u is not None and p.name not in('vest',):
            # рукав в исходной позе касается бока: корпус и рукав затеняются раздельно, общая тень остаётся слабой и размытой
            u=np.asarray(u);up=(u>0)[p.T].all(1);rest=[q.T+b[k] for k,q in enumerate(parts) if k!=i]+[t_+b[len(parts)+k] for k,(_,t_) in enumerate(extra)];hands=[q.T+b[k] for k,q in enumerate(parts) if q.name.startswith('hand')]
            body=scene(V,np.concatenate([p.T[~up]+b[i]]+[q for q in rest]));arm=scene(V,np.concatenate([p.T[up]+b[i]]+hands)) if up.any() else None
            m=u<=0;s=np.array(a);s[m]=shade(body,p.V[m],p.N[m])
            if arm is not None:s[~m]=shade(arm,p.V[~m],p.N[~m])
            a=np.minimum(s,1)*lerp(1,np.clip(diffuse(p.V,p.T,a/np.maximum(s,.05),.018),.3,1),.40)
        p.occ=diffuse(p.V,p.T,a,.004)

def lod(p,count):
    """Уровень детали: точки, грани, развёртка, оси; вершины раздвоены на границах панелей."""
    V,T=decimate(p.V,p.T,count);N=vnormals(V,T);src=getattr(p,'finder',None)
    if src is None:src=p.finder=Surface(p.V,p.T,p.N,.03)
    c=V[T].mean(1);f,_,_=src.query(c,nrm(np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])));lab=p.label[f];out=dict(V=[],T=[],N=[],uv=[],tan=[],V0=[],tri=[],bar=[]);base=0
    for q in p.panels:
        t=T[lab==q['id']]
        if not len(t):continue
        if 'find' not in q:q['find']=Surface(q['V'],q['T'],p.N[q['vert']],.03)
        X,t,u=compact(V,t);f,b,_=q['find'].query(X,N[u]);tt=q['T'][f];g=lambda a:(a[tt]*b[...,None]).sum(1);n=nrm(g(p.NS[q['vert']]));tg=g(q['tan']);tg=nrm(tg-n*(tg*n).sum(1,keepdims=True))
        out['V'].append(X);out['T'].append(t+base);out['N'].append(n);out['uv'].append(g(q['px']));out['tan'].append(tg);out['V0'].append(g(p.V0[q['vert']]));out['tri'].append(q['vert'][tt]);out['bar'].append(b);base+=len(X)
    return {k:np.concatenate(v) for k,v in out.items() if v}
