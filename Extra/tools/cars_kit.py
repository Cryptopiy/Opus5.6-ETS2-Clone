"""Инструменты моделей потока: гладкие кривые, неявная форма, сетка, врезка линий, упрощение с сохранением границ, растеризатор."""
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import gaussian_filter1d
from scipy import sparse
np.seterr(all='ignore')
A=np.array
def lut(*p,s=.03,ext=.4):
    """кривая по точкам x,y,x,y: монотонная кубика, сглаженная гауссом s метров"""
    p=np.array(p,float).reshape(-1,2);d=.002
    x=np.arange(p[0,0]-ext,p[-1,0]+ext,d);y=PchipInterpolator(p[:,0],p[:,1])(np.clip(x,p[0,0],p[-1,0]))
    # продолжение по касательной
    n=max(2,int(.02/d));a=int(ext/d)+1;k0=(y[a+n]-y[a])/(n*d);b=len(x)-a-1;k1=(y[b]-y[b-n])/(n*d)
    y=np.where(x<p[0,0],p[0,1]+(x-p[0,0])*k0*.6,np.where(x>p[-1,0],p[-1,1]+(x-p[-1,0])*k1*.6,y))
    if s>0:y=gaussian_filter1d(y,s/d,mode='nearest')
    f=lambda q:np.interp(q,x,y)
    f.pts=p
    return f
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def bump(x,w):return np.exp(-(x/w)**2)
def rnd(a,b,r,p=2.25):
    """скруглённое пересечение радиусом r"""
    u=np.maximum(r+a,0);v=np.maximum(r+b,0)
    return np.minimum(np.maximum(a,b),-r)+np.power(np.power(u,p)+np.power(v,p)+1e-20,1/p)
def uni(a,b,r):
    """объединение с галтелью"""
    return -rnd(-a,-b,r,2.)
def crease(t,a,b=.006):
    """складка: по одну сторону линии поверхность уходит внутрь; t расстояние поперёк, a глубина"""
    return a*(np.sqrt(t*t+b*b)-b)
def room(gb=5.):
    """ждёт, пока в системе свободно gb виртуальной памяти: рядом работают другие сборки"""
    import ctypes,time
    class M(ctypes.Structure):_fields_=[('l',ctypes.c_ulong),('load',ctypes.c_ulong)]+[(x,ctypes.c_ulonglong) for x in('tp','ap','tpf','apf','tv','av','ae')]
    for i in range(400):
        m=M();m.l=ctypes.sizeof(m)
        try:ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
        except AttributeError:return
        if m.apf>gb*2**30:return
        if i%20==0:print('жду память, свободно',round(m.apf/2**30,1),'ГБ',flush=True)
        time.sleep(3)
def norm(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-12)
# ---------- контуры ----------
def ring(pts,r=.02,n=5):
    """замкнутый контур: точки (x,y[,радиус]) со скруглением -> ломаная"""
    P=[(p[0],p[1],p[2] if len(p)>2 else r) for p in pts];out=[]
    m=len(P)
    for i in range(m):
        a=A(P[i-1][:2],float);b=A(P[i][:2],float);c=A(P[(i+1)%m][:2],float);k=P[i][2]
        la=np.linalg.norm(a-b);lc=np.linalg.norm(c-b);k0=min(k,la*.48);k1=min(k,lc*.48)
        if k<=1e-4:out.append(b);continue
        p0=b+(a-b)/la*k0;p1=b+(c-b)/lc*k1
        for j in range(n+1):
            t=j/n;out.append(p0*(1-t)**2+2*b*t*(1-t)+p1*t*t)
    return A(out)
def curve(pts,n=8,close=False):
    """Катмулл-Ром через точки"""
    P=A(pts,float);m=len(P);out=[]
    for i in range(m if close else m-1):
        g=lambda k:P[k%m] if close else P[min(max(k,0),m-1)]
        a,b,c,d=g(i-1),g(i),g(i+1),g(i+2)
        for j in range(n):
            t=j/n;out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    if not close:out.append(P[-1])
    return A(out)
def segd(q,P,close=True):
    """расстояние от точек q до ломаной"""
    if len(q)>4000: # точное только рядом с линией
        lo,hi=P.min(0),P.max(0);e=np.maximum(np.maximum(lo-q,q-hi),0);o=np.sqrt((e*e).sum(1));k=np.flatnonzero(o<.06)
        if len(k)<len(q)*.7:
            o+=.02;
            if len(k):o[k]=segd(q[k],P,close)
            return o
    best=np.full(len(q),1e9);S=len(P) if close else len(P)-1
    for i in range(S):
        a=P[i];b=P[(i+1)%len(P)];d=b-a;l=max((d*d).sum(),1e-12)
        w=q-a;t=np.clip((w@d)/l,0,1);e=w-t[:,None]*d
        best=np.minimum(best,(e*e).sum(1))
    return np.sqrt(best)
def sd(q,P):
    """знаковое расстояние до многоугольника, внутри минус"""
    if len(q)>4000:
        lo,hi=P.min(0),P.max(0);k=np.flatnonzero(((q>lo-.06)&(q<hi+.06)).all(1))
        if len(k)<len(q)*.7:
            e=np.maximum(np.maximum(lo-q,q-hi),0);o=np.sqrt((e*e).sum(1))
            if len(k):o[k]=sd(q[k],P)
            return o
    d=segd(q,P);inside=np.zeros(len(q),bool);j=len(P)-1
    for i in range(len(P)):
        a,b=P[i],P[j]
        c=((a[1]>q[:,1])!=(b[1]>q[:,1]))&(q[:,0]<(b[0]-a[0])*(q[:,1]-a[1])/(b[1]-a[1]+1e-20)+a[0])
        inside^=c;j=i
    return np.where(inside,-d,d)
# ---------- неявная форма ----------
def grad(f,P,h=.0015):
    g=np.empty_like(P)
    for i in range(3):
        e=np.zeros(3);e[i]=h
        g[:,i]=(f(P+e)-f(P-e))/(2*h)
    return g
def project(f,P,n=3,h=.0015,lim=.02):
    for _ in range(n):
        g=grad(f,P,h);v=f(P);l=np.maximum((g*g).sum(1),1e-6)
        s=g*(v/l)[:,None];k=np.linalg.norm(s,axis=1,keepdims=True)
        P=P-s*np.minimum(1,lim/np.maximum(k,1e-9))
    return P
def nets(f,lo,hi,h):
    """поверхностная сетка по знаку f"""
    ax=[np.arange(lo[i],hi[i]+h*.5,h[i] if np.ndim(h) else h) for i in range(3)]
    n=[len(a) for a in ax];Fv=np.empty(n,np.float32)
    X,Y=np.meshgrid(ax[0],ax[1],indexing='ij');base=np.stack([X.ravel(),Y.ravel()],1)
    for k0 in range(0,n[2],24):
        z=ax[2][k0:k0+24];P=np.empty((len(base)*len(z),3));P[:,0]=np.repeat(base[:,0],len(z));P[:,1]=np.repeat(base[:,1],len(z));P[:,2]=np.tile(z,len(base))
        Fv[:,:,k0:k0+24]=f(P).reshape(n[0],n[1],len(z))
    s=Fv<0
    C=[(i,j,k) for i in (0,1) for j in (0,1) for k in (0,1)]
    sl=lambda c:tuple(slice(c[d],n[d]-1+c[d]) for d in range(3))
    cnt=sum(s[sl(c)].astype(np.int8) for c in C);mk=(cnt>0)&(cnt<8)
    ids=np.full(mk.shape,-1,np.int64);ii=np.argwhere(mk);ids[mk]=np.arange(len(ii))
    acc=np.zeros((len(ii),3));w=np.zeros(len(ii))
    val={c:Fv[sl(c)][mk] for c in C}
    for a in C:
        for d in range(3):
            if a[d]:continue
            b=list(a);b[d]=1;b=tuple(b);va,vb=val[a],val[b];cr=(va<0)!=(vb<0)
            t=np.where(cr,va/(va-vb+1e-30),0);p=np.tile(A(a,float),(len(ii),1));p[:,d]+=t
            acc[cr]+=p[cr];w[cr]+=1
    P=ii+acc/w[:,None];st=A([a[1]-a[0] for a in ax]);P=P*st+A([a[0] for a in ax])
    tris=[]
    for d in range(3):
        u,v=(d+1)%3,(d+2)%3
        a=[slice(None)]*3;b=[slice(None)]*3;a[d]=slice(0,n[d]-1);b[d]=slice(1,n[d])
        for q in(u,v):a[q]=slice(1,n[q]-1);b[q]=slice(1,n[q]-1)
        sa,sb=s[tuple(a)],s[tuple(b)];cr=np.argwhere(sa!=sb);flip=sa[tuple(cr.T)]
        cr=cr.copy();cr[:,u]+=1;cr[:,v]+=1
        q=[]
        for du,dv in((-1,-1),(0,-1),(0,0),(-1,0)):
            c=cr.copy();c[:,u]+=du;c[:,v]+=dv;q.append(ids[tuple(c.T)])
        q=np.stack(q,1);q=np.where(flip[:,None],q,q[:,::-1]);ok=(q>=0).all(1);q=q[ok]
        tris+=[q[:,[0,1,2]],q[:,[0,2,3]]]
    return P,np.concatenate(tris)
class Shell:
    """половина кузова x>=0: сетка, врезка контуров, метки областей"""
    def __init__(s,f,lo,hi,h):
        s.f=f;s.h=h
        V,F=nets(f,(-h*1.5,lo[1],lo[2]),hi,h)
        s.V=project(f,V,4);s.F=F;s.L=np.zeros(len(F),int)
        s.cut(lambda p:-p[:,0],pr=False);s.keep(s.V[s.F].mean(1)[:,0]>0)
        s.V[np.abs(s.V[:,0])<1e-4,0]=0.
    def keep(s,m):
        s.F=s.F[m];s.L=s.L[m]
    def cen(s):return s.V[s.F].mean(1)
    def fn(s):
        a=s.V[s.F];return norm(np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]))
    def cut(s,phi,pr=True,eps=.16):
        """врезает линию phi=0 в сетку; возвращает маску треугольников внутри (phi<0)"""
        v=phi(s.V);near=np.abs(v)<eps*s.h
        near&=np.isin(np.arange(len(v)),s.F[(v[s.F].min(1)<0)&(v[s.F].max(1)>0)])
        if near.any():
            P=s.V[near];e=.0008
            for _ in range(2):
                g=np.stack([(phi(P+d)-phi(P-d))/(2*e) for d in np.eye(3)*e],1)
                n=norm(grad(s.f,P)) if pr else np.zeros_like(P);t=g-(g*n).sum(1,keepdims=True)*n
                l=np.maximum((t*t).sum(1),1e-4);st=t*(phi(P)/l)[:,None];k=np.linalg.norm(st,axis=1,keepdims=True)
                P=P-st*np.minimum(1,s.h*.4/np.maximum(k,1e-9))
                if pr:P=project(s.f,P,1)
            s.V[near]=P;v=phi(s.V);v[near]=0.
        sg=np.sign(v).astype(int);T=s.F;S=sg[T]
        cross=(S.min(1)<0)&(S.max(1)>0)
        rest=T[~cross];lr=s.L[~cross];T=T[cross];lt=s.L[cross]
        E=np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]);E=np.sort(E,1);sel=sg[E[:,0]]*sg[E[:,1]]<0
        U,inv=np.unique(E[sel],axis=0,return_inverse=True);inv=inv.ravel()
        a,b=s.V[U[:,0]],s.V[U[:,1]];va,vb=v[U[:,0]].copy(),v[U[:,1]].copy();t=va/(va-vb);t0=np.zeros(len(U));t1=np.ones(len(U))
        for _ in range(4 if pr else 1):
            P=a+(b-a)*t[:,None]
            if pr:P=project(s.f,P,1)
            vm=phi(P);left=np.sign(vm)==np.sign(va)
            t0=np.where(left,t,t0);va=np.where(left,vm,va);t1=np.where(left,t1,t);vb=np.where(left,vb,vm)
            t=np.clip(t0+(t1-t0)*va/(va-vb+1e-30),t0,t1)
        base=len(s.V);s.V=np.concatenate([s.V,P]);nid=np.full(len(E),-1);nid[sel]=base+inv
        m=len(T);nid=nid.reshape(3,m).T # новая точка на ребрах 01,12,20
        out=[rest];lab=[lr];c=(nid>=0).sum(1)
        for k in range(3):
            # одно ребро режется, противоположная вершина на линии
            q=(c==1)&(nid[:,k]>=0);i,j,o=T[q,k],T[q,(k+1)%3],T[q,(k+2)%3];e=nid[q,k]
            out+=[np.stack([i,e,o],1),np.stack([e,j,o],1)];lab+=[lt[q]]*2
            # режутся рёбра k и k+2: вершина k отделяется
            q=(c==2)&(nid[:,(k+1)%3]<0);i,j,o=T[q,k],T[q,(k+1)%3],T[q,(k+2)%3];e,g=nid[q,k],nid[q,(k+2)%3]
            sh=np.linalg.norm(s.V[e]-s.V[o],axis=1)<np.linalg.norm(s.V[g]-s.V[j],axis=1)
            out+=[np.stack([i,e,g],1),np.where(sh[:,None],np.stack([e,j,o],1),np.stack([e,j,g],1)),np.where(sh[:,None],np.stack([e,o,g],1),np.stack([j,o,g],1))];lab+=[lt[q]]*3
        s.F=np.concatenate(out);s.L=np.concatenate(lab)
        v=np.concatenate([v,np.zeros(len(P))])
        a=s.V[s.F];ar=np.linalg.norm(np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]),axis=1)
        ok=ar>1e-10;s.F=s.F[ok];s.L=s.L[ok]
        vv=v[s.F];return vv[np.arange(len(vv)),np.abs(vv).argmax(1)]<0
    def mark(s,phi,label,where=None,only=None):
        m=s.cut(phi)
        if where is not None:m&=where(s.cen(),s.fn())
        if only is not None:m&=np.isin(s.L,only)
        s.L[m]=label;return m
    def finish(s):
        u,inv=np.unique(s.F,return_inverse=True);s.V=s.V[u];s.F=inv.reshape(-1,3)
        s.N=norm(grad(s.f,s.V,.002))
        z=s.V[:,0]<1e-4;s.N[z,0]=0;s.N=norm(s.N)
# ---------- упрощение ----------
def simplify(V,N,F,L,goals,maxlen=.09,nw=.0016,log=False,maxlens=None):
    """схлопывание рёбер в существующие вершины. goals: число треугольников на уровнях. Возвращает [(F,L),...]"""
    V=np.asarray(V,float);nv=len(V);F=F.copy();L=L.copy();out=[]
    def quad(n,d,w):
        p=np.concatenate([n,d[:,None]],1);return np.einsum('ij,ik,i->ijk',p,p,w)
    a=V[F];cr=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]);ar=np.linalg.norm(cr,axis=1)*.5;n=cr/np.maximum(ar[:,None]*2,1e-15)
    Q=np.zeros((nv,4,4));q=quad(n,-(n*a[:,0]).sum(1),ar/3)
    for k in range(3):np.add.at(Q,F[:,k],q)
    area=np.zeros(nv)
    for k in range(3):np.add.at(area,F[:,k],ar/3)
    def edges(F,L):
        E=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]);t=np.tile(np.arange(len(F)),3);key=np.minimum(E[:,0],E[:,1])*nv+np.maximum(E[:,0],E[:,1])
        o=np.argsort(key,kind='stable');k=key[o];t=t[o];st=np.flatnonzero(np.r_[True,k[1:]!=k[:-1]]);c=np.diff(np.r_[st,len(k)])
        kk=k[st];l0=L[t[st]];l1=np.where(c>1,L[t[np.minimum(st+1,len(t)-1)]],-9)
        return np.stack([kk//nv,kk%nv],1),c,(l0!=l1)|(c!=2),t[st]
    E,c,feat,t0=edges(F,L)
    fe=E[feat];d=norm(V[fe[:,1]]-V[fe[:,0]]);ln=np.linalg.norm(V[fe[:,1]]-V[fe[:,0]],axis=1);m=norm(np.cross(d,N[fe[:,0]]+N[fe[:,1]]));q=quad(m,-(m*V[fe[:,0]]).sum(1),ln*.6)
    np.add.at(Q,fe[:,0],q);np.add.at(Q,fe[:,1],q)
    # узлы: три и больше особых рёбер или острый излом
    cnt=np.zeros(nv,int);np.add.at(cnt,fe[:,0],1);np.add.at(cnt,fe[:,1],1)
    s=np.zeros((nv,3));np.add.at(s,fe[:,0],d);np.add.at(s,fe[:,1],-d)
    lock=(cnt>2)|((cnt==2)&(np.linalg.norm(s,axis=1)>.75))|(cnt==1)
    goals=list(goals);rng=np.random.default_rng(1);gi=0;thr=None;it=0
    while gi<len(goals):
        if len(F)<=goals[gi]:
            out.append((F.copy(),L.copy()));gi+=1;continue
        it+=1
        ml=(maxlens or [maxlen]*len(goals))[gi]
        E,c,feat,_=edges(F,L);isf=np.zeros(nv,bool);isf[E[feat].ravel()]=True
        D=np.concatenate([E,E[:,::-1]]);fd=np.r_[feat,feat];cc=np.r_[c,c] # v->u
        v,u=D[:,0],D[:,1];ok=~lock[v]&(~isf[v]|fd)
        v,u,cc=v[ok],u[ok],cc[ok]
        p=np.concatenate([V[u],np.ones((len(u),1))],1);cost=np.einsum('ij,ijk,ik->i',p,Q[v]+Q[u],p)
        dl=np.linalg.norm(V[u]-V[v],axis=1);dn=((N[u]-N[v])**2).sum(1);cost=np.maximum(cost,0)+nw*dn*area[v]*.5+1e-9*dl
        # звезда вершины v: переворот и длина
        order=np.argsort(F.ravel(),kind='stable');fv=F.ravel()[order];ft=order//3;st=np.searchsorted(fv,np.arange(nv+1));deg=np.diff(st)
        dv=deg[v];cs=np.r_[0,np.cumsum(dv)];inv=np.zeros(len(v),bool);k0=0
        while k0<len(v): # порциями, чтобы не занимать память
            k1=min(len(v),max(k0+1,int(np.searchsorted(cs,cs[k0]+150000))));vv,uu,dd=v[k0:k1],u[k0:k1],dv[k0:k1];tot=dd.sum();ci=np.repeat(np.arange(len(vv)),dd);off=np.arange(tot)-np.repeat(np.cumsum(dd)-dd,dd);ti=ft[st[vv[ci]]+off]
            T=F[ti];has=(T==uu[ci][:,None]).any(1);T2=np.where(T==vv[ci][:,None],uu[ci][:,None],T);b=V[T2];n2=np.cross(b[:,1]-b[:,0],b[:,2]-b[:,0]);l2=np.linalg.norm(n2,axis=1)
            a=V[T];n1=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]);l1=np.linalg.norm(n1,axis=1);nn=N[T2].sum(1);e2=np.maximum.reduce([((b[:,i]-b[:,i-1])**2).sum(1) for i in range(3)])
            bad=~has&(((n1*n2).sum(1)<.35*l1*l2)|((n2*nn).sum(1)<.55*l2*np.linalg.norm(nn,axis=1))|(l2<e2*.035)|(e2>ml*ml))
            inv[k0:k1]=np.bincount(ci,bad,len(vv))>0;k0=k1
        # условие связки: общих соседей столько же, сколько общих граней
        I=np.r_[E[:,0],E[:,1]];J=np.r_[E[:,1],E[:,0]];Ad=sparse.csr_matrix((np.ones(len(I),np.int32),(I,J)),shape=(nv,nv))
        good=np.flatnonzero(~inv)
        if len(good):
            com=np.asarray(Ad[v[good]].multiply(Ad[u[good]]).sum(1)).ravel();good=good[com==cc[good]]
        if len(good)==0:
            if gi<len(goals)-1 and maxlens and maxlens[gi+1]>ml:out.append((F.copy(),L.copy()));gi+=1;continue
            break
        v,u,cost=v[good],u[good],cost[good]*(1+1e-6*rng.random(len(good)))
        # лучшая цель у каждой вершины, затем независимый набор
        o=np.lexsort((cost,v));v,u,cost=v[o],u[o],cost[o];fst=np.r_[True,v[1:]!=v[:-1]];v,u,cost=v[fst],u[fst],cost[fst]
        lim=np.quantile(cost,.35 if len(F)>goals[gi]*1.3 else .12);k=cost<=lim;v,u,cost=v[k],u[k],cost[k]
        cv=np.full(nv,np.inf);cv[v]=cost;tm=cv[F].min(1);vm=np.full(nv,np.inf)
        for k in range(3):np.minimum.at(vm,F[:,k],tm)
        win=cost<=vm[v];v,u,cost=v[win],u[win],cost[win]
        need=(len(F)-goals[gi])//2+1
        if len(v)>need:o=np.argsort(cost)[:need];v,u=v[o],u[o]
        mp=np.arange(nv);mp[v]=u;np.add.at(Q,u,Q[v]);np.add.at(area,u,area[v]);F=mp[F]
        k=(F[:,0]!=F[:,1])&(F[:,1]!=F[:,2])&(F[:,2]!=F[:,0]);F=F[k];L=L[k]
        if log and it%10==0:print(it,len(F),lim)
    while len(out)<len(goals):out.append((F.copy(),L.copy()))
    return out
# ---------- растр ----------
def raster(P,F,W,H):
    """P: экранные x,y и глубина; возвращает номера граней и барицентрики"""
    a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]]
    x0=np.clip(np.floor(np.minimum(np.minimum(a[:,0],b[:,0]),c[:,0])),0,W).astype(int);x1=np.clip(np.ceil(np.maximum(np.maximum(a[:,0],b[:,0]),c[:,0])),0,W).astype(int)
    y0=np.clip(np.floor(np.minimum(np.minimum(a[:,1],b[:,1]),c[:,1])),0,H).astype(int);y1=np.clip(np.ceil(np.maximum(np.maximum(a[:,1],b[:,1]),c[:,1])),0,H).astype(int)
    w=np.maximum(x1-x0,0);n=w*np.maximum(y1-y0,0);det=(b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(c[:,0]-a[:,0])*(b[:,1]-a[:,1])
    n[np.abs(det)<1e-12]=0
    zb=np.full(W*H,np.inf);tb=np.full(W*H,-1);bb=np.zeros((W*H,2))
    ids=np.flatnonzero(n);cs=np.cumsum(n[ids]);s=0
    while s<len(ids):
        e=np.searchsorted(cs,(cs[s-1] if s else 0)+4_000_000)+1;t=ids[s:e];s=e
        r=np.repeat(np.arange(len(t)),n[t]);k=np.arange(len(r))-np.repeat(np.cumsum(n[t])-n[t],n[t]);t=t[r]
        px=x0[t]+k%w[t];py=y0[t]+k//w[t];qx=px+.5-a[t,0];qy=py+.5-a[t,1]
        u=(qx*(c[t,1]-a[t,1])-(c[t,0]-a[t,0])*qy)/det[t];v=((b[t,0]-a[t,0])*qy-qx*(b[t,1]-a[t,1]))/det[t]
        m=(u>=0)&(v>=0)&(u+v<=1);t,px,py,u,v=t[m],px[m],py[m],u[m],v[m]
        z=a[t,2]*(1-u-v)+b[t,2]*u+c[t,2]*v;i=py*W+px;o=np.argsort(-z);i,z,t,u,v=i[o],z[o],t[o],u[o],v[o]
        best=np.full(W*H,-1);best[i]=np.arange(len(i));q=np.flatnonzero(best>=0);j=best[q];cl=z[j]<zb[q];q,j=q[cl],j[cl]
        zb[q]=z[j];tb[q]=t[j];bb[q,0]=u[j];bb[q,1]=v[j]
    return tb,bb,zb
def view(eye,at,fov,W,H):
    f=norm(A(at,float)-eye);r=norm(np.cross(f,[0,1,0]));u=np.cross(r,f);k=H*.5/np.tan(np.radians(fov)*.5)
    return A(eye,float),r,u,f,k
def shot(tri,eye,at,fov=32,W=960,H=600,ss_=1):
    """tri: словарь V,N,F,C(цвет грани/вершины RGB линейный),K(тип: 0 матовый,1 лак,2 стекло,3 хром,4 свечение)"""
    W2,H2=W*ss_,H*ss_;e,r,u,f,k=view(eye,at,fov,W2,H2);V,N,F,C,K=tri['V'],tri['N'],tri['F'],tri['C'],tri['K']
    q=V-e;z=q@f;zc=np.maximum(z,.05);P=np.stack([W2*.5+(q@r)/zc*k,H2*.5-(q@u)/zc*k,z],1)
    F=F[(z[F]>.06).all(1)] if 0 else F
    fmask=(z[F]>.06).all(1);fi=np.flatnonzero(fmask)
    a,b,c=P[F[fi,0]],P[F[fi,1]],P[F[fi,2]];det=(b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(c[:,0]-a[:,0])*(b[:,1]-a[:,1]);fi=fi[det<0] # только лицевые
    X,Y=np.meshgrid(np.arange(W2)+.5,np.arange(H2)+.5);D=norm(f+r*((X-W2*.5)/k)[...,None]-u*((Y-H2*.5)/k)[...,None]).reshape(-1,3)
    sun=norm(A([-.45,.62,-.55]))
    def env(d,rough=0):
        y=d[:,1];sky=np.stack([.30+.62*np.exp(-np.maximum(y,0)*3.2),.47+.45*np.exp(-np.maximum(y,0)*3.2),.80+.12*np.exp(-np.maximum(y,0)*3.2)],1)
        tree=ss(.075,.055,y)*ss(-.02,.0,y);sky=sky*(1-tree[:,None])+A([.07,.10,.06])*tree[:,None]
        gr=np.stack([.20+0*y,.195+0*y,.185+0*y],1)*(.8+.5*np.exp(y*6))[:,None];m=ss(-.012,.0,y)[:,None]
        return gr*(1-m)+sky*m
    img=env(D);
    g=(D[:,1]<-.001);tg=np.where(g,-e[1]/np.where(g,D[:,1],-1),1e9);gp=e+D*np.minimum(tg,400)[:,None]
    img[g]=A([.22,.215,.205])*1.6
    # тень-пятно на земле: проекция машины вдоль солнца
    if len(fi):
        S=V-sun*(V[:,1]/sun[1])[:,None];lo=S.min(0)-.1;hi=S.max(0)+.1;sw=300;sh=int(sw*(hi[2]-lo[2])/(hi[0]-lo[0]))+1
        t,_,_=raster(np.stack([(S[:,0]-lo[0])/(hi[0]-lo[0])*sw,(S[:,2]-lo[2])/(hi[2]-lo[2])*sh,S[:,1]],1),F,sw,sh);sm=(t>=0).reshape(sh,sw)
        ix=((gp[:,0]-lo[0])/(hi[0]-lo[0])*sw).astype(int);iz=((gp[:,2]-lo[2])/(hi[2]-lo[2])*sh).astype(int);ok=g&(ix>=0)&(ix<sw)&(iz>=0)&(iz<sh)
        o=np.zeros(len(gp),bool);o[ok]=sm[iz[ok],ix[ok]];img[o]*=.33
    t,bb,zb=raster(P,F[fi],W2,H2);m=np.flatnonzero((t>=0)&(zb<np.where(g,(gp-e)@f,1e9)));T=F[fi[t[m]]];w=np.stack([1-bb[m,0]-bb[m,1],bb[m,0],bb[m,1]],1)
    iz=1/z[T];w=w*iz;w/=w.sum(1,keepdims=True)
    n=norm(np.einsum('ijk,ij->ik',N[T],w));col=np.einsum('ijk,ij->ik',C[T],w) if C.shape[0]==len(V) else C[fi[t[m]]]
    p=np.einsum('ijk,ij->ik',V[T],w)
    kd=K[fi[t[m]]];d=D[m];nv=np.clip(-(n*d).sum(1),0,1);rf=d-2*(d*n).sum(1,keepdims=True)*n
    fr=.04+.96*(1-nv)**5;amb=(.55+.45*n[:,1])[:,None]*A([.75,.85,1.])*.75+np.clip((n@sun),0,1)[:,None]*A([1.9,1.8,1.6])
    if 'tint' in tri:col=tri['tint'](p,n,col.copy(),kd,tri['T'][fi[t[m]]]);nv=np.clip(-(n*d).sum(1),0,1);rf=d-2*(d*n).sum(1,keepdims=True)*n;fr=.04+.96*(1-nv)**5;amb=(.55+.45*n[:,1])[:,None]*A([.75,.85,1.])*.75+np.clip((n@sun),0,1)[:,None]*A([1.9,1.8,1.6])
    re=env(rf);sp=np.clip(rf@sun,0,1)
    out=col*amb*.85
    lac=kd==1;out[lac]=(col*amb*.8+re*fr[:,None]+(sp**900)[:,None]*6+(sp**40)[:,None]*col*.8)[lac]
    gl=kd==2;out[gl]=(col*.15+re*(fr*1.0+.05)[:,None]+(sp**900)[:,None]*6)[gl]
    ch=kd==3;out[ch]=(re*.8*col+(sp**300)[:,None]*3)[ch]
    em=kd==4;out[em]=col[em]*1.4
    img[m]=out;img=img.reshape(H2,W2,3);img=img/(1+img*.25)
    img=img.reshape(H,ss_,W,ss_,3).mean((1,3));return (np.clip(img,0,1)**(1/2.2)*255).astype(np.uint8)
def occlusion(V,N,F,n=72,cell=.02,ground=True):
    """доля открытого неба у вершин по картам глубины с n направлений"""
    i=np.arange(n)+.5;ph=np.pi*(1+5**.5)*i;y=1-2*i/n;r=np.sqrt(1-y*y);D=np.stack([r*np.cos(ph),y,r*np.sin(ph)],1)
    s=np.zeros(len(V));w=np.zeros(len(V));Vb=V+N*.006
    for d in D:
        k=np.maximum(N@d,0);wt=1. if d[1]>0 else .35*(1+d[1]) # снизу слабый отсвет дороги
        if ground and d[1]<-.05:
            w+=k*wt;h=Vb[:,1]/-d[1];s+=k*wt*ss(.1,1.6,h);continue
        a=norm(np.cross(d,[0,1,0] if abs(d[1])<.9 else [1,0,0]));b=np.cross(a,d);P=np.stack([V@a,V@b,-(V@d)],1);lo=P[:,:2].min(0)-cell
        W,H=((P[:,:2].max(0)-lo)/cell+2).astype(int);S=np.stack([(P[:,0]-lo[0])/cell,(P[:,1]-lo[1])/cell,P[:,2]],1)
        _,_,z=raster(S,F,W,H);q=np.stack([Vb@a,Vb@b,-(Vb@d)],1);ix=np.clip(((q[:,0]-lo[0])/cell).astype(int),0,W-1);iy=np.clip(((q[:,1]-lo[1])/cell).astype(int),0,H-1)
        vis=q[:,2]<z.reshape(H,W)[iy,ix]+cell*1.2;s+=k*wt*vis;w+=k*wt
    return s/np.maximum(w,1e-6)
