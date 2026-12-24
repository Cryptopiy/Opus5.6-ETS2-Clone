"""Детали машин потока: тела вращения, протяжки, бруски, колёса, салон. Всё складывается в Kit по поверхностям и уровням детализации."""
from cars_kit import *
PLAS,GLOSS,RUB,CLOTH,ALLOY,CHROME,MESH,ATLAS,RETRO,STEEL,RIM=[i/10 for i in range(11)]
X,Y,Z3=np.eye(3)
def hexc(c,a=0.):
    if not isinstance(c,str):return A([*c[:3],a],float)
    return A([int(c[i:i+2],16)/255 for i in(0,2,4)]+[a])
def rot(ax,a):
    ax=norm(A(ax,float));K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]);return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
class Kit:
    def __init__(s):s.c=[] # куски: поверхность, массивы, уровни
    def add(s,sf,V,N,F,C,uv=None,uv2=None,lod='0123',tag=None):
        V=np.asarray(V,float).reshape(-1,3);n=len(V)
        N=np.broadcast_to(np.asarray(N,float),(n,3)).copy();F=np.asarray(F,int).reshape(-1,3)
        C=np.broadcast_to(np.asarray(C,float),(n,4)).copy()
        uv=np.broadcast_to(np.asarray((0,0) if uv is None else uv,float),(n,2)).copy();uv2=np.broadcast_to(np.asarray((0,0) if uv2 is None else uv2,float),(n,2)).copy()
        # лицевая сторона по нормалям вершин, вырожденные треугольники выбрасываются
        a=V[F];g=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]);ok=(g*g).sum(1)>1e-15;F=F[ok];g=g[ok];fl=(g*N[F].sum(1)).sum(1)<0;F[fl]=F[fl][:,::-1]
        s.c.append(dict(sf=sf,V=V,N=N,F=F,C=C,uv=uv,uv2=uv2,lod=lod,tag=tag));return s.c[-1]
    def mirror(s,tags=None):
        for q in list(s.c):
            m={k:(v.copy() if isinstance(v,np.ndarray) else v) for k,v in q.items()};m['V'][:,0]*=-1;m['N'][:,0]*=-1;m['F']={i:f[:,::-1].copy() for i,f in m['F'].items()} if isinstance(m['F'],dict) else m['F'][:,::-1].copy();s.c.append(m)
    def move(s,R=np.eye(3),t=(0,0,0)):
        for q in s.c:q['V']=q['V']@A(R).T+A(t,float);q['N']=q['N']@A(R).T
        return s
    def join(s,k):s.c+=k.c;return s
    # ---- простые формы
    def quad(s,sf,p,n,C,uv=((0,1),(1,1),(1,0),(0,0)),uv2=None,lod='0123'):
        return s.add(sf,p,norm(A(n,float)),[[0,1,2],[0,2,3]],C,uv,uv2,lod)
    def box(s,sf,c,sz,C,R=np.eye(3),skip='',uv2=None,lod='0123',uv=None):
        R=A(R,float);c=A(c,float);e=A(sz,float)*.5
        V=[];N=[];F=[];T=[]
        for i in range(3):
            for g,nm in((1,'+'),(-1,'-')):
                if 'xyz'[i]+nm in skip:continue
                u,v=(i+1)%3,(i+2)%3;b=len(V)
                for a,d in((-1,-1),(1,-1),(1,1),(-1,1)):
                    q=np.zeros(3);q[i]=g*e[i];q[u]=a*e[u];q[v]=d*e[v];V.append(c+R@q);n=np.zeros(3);n[i]=g;N.append(R@n);T.append(((a+1)/2,(1-d)/2) if uv is None else uv)
                F+=[[b,b+1,b+2],[b,b+2,b+3]]
        return s.add(sf,V,N,F,C,T,uv2,lod)
    def chip(s,sf,c,sz,C,r=.01,R=np.eye(3),uv2=None,lod='0123',uv=None,n=1):
        """брусок со скруглёнными рёбрами"""
        e=A(sz,float)*.5;r=min(r,e.min()*.95);f=e-r;R=A(R,float);V=[];N=[];F=[]
        g=np.r_[0,np.cumsum(np.full(n,np.pi/2/n))];ang=np.concatenate([g+k*np.pi/2 for k in range(4)]);el=np.r_[-np.pi/2,np.linspace(-np.pi/2,np.pi/2,2*n+2)[1:-1],np.pi/2]
        if n==1:el=np.radians([-90,-40,40,90]);ang=np.radians([20,70,110,160,200,250,290,340])
        m=len(ang)
        for a in el:
            for b in ang:
                d=A([np.cos(a)*np.cos(b),np.sin(a),np.cos(a)*np.sin(b)]);q=np.where(np.abs(d)>1e-6,np.sign(d),A([np.sign(np.cos(b)),1,np.sign(np.sin(b))]))
                V.append(A(c)+R@(q*f+d*r));N.append(R@d)
        for i in range(len(el)-1):
            for j in range(m):
                a,b=i*m+j,i*m+(j+1)%m;F+=[[a,b,b+m],[a,b+m,a+m]]
        for i,w in((0,-1),(len(el)-1,1)): # крышки
            k=i*m;F+=[[k,k+j,k+j+1] for j in range(1,m-1)]
        return s.add(sf,V,N,F,C,uv,uv2,lod)
    def lathe(s,sf,c,ax,prof,n,C,uv2=None,lod='0123',a0=0.,a1=2*np.pi,flat=False,tag=None):
        """prof: [смещение вдоль оси, радиус, v]; лицо наружу при убывании смещения"""
        if n>=10 and '0' in lod and len(lod)>1:s.lathe(sf,c,ax,prof,max(6,n//2),C,uv2,lod.replace('0',''),a0,a1,flat,tag);lod='0' # дальше вдвое грубее
        ax=norm(A(ax,float));x=norm(np.cross(ax,[0,1,0] if abs(ax[1])<.9 else [1,0,0]));y=np.cross(x,ax);p=A([q[:2] for q in prof],float);v=A([q[2] if len(q)>2 else 0 for q in prof],float)
        d=np.zeros_like(p);sg=np.diff(p,axis=0);sg=sg/np.maximum(np.linalg.norm(sg,axis=1,keepdims=True),1e-9);d[:-1]+=sg;d[1:]+=sg;d=norm(d);m=np.stack([d[:,1],-d[:,0]],1)
        if flat:m=np.tile([1.,0.],(len(p),1))
        th=np.linspace(a0,a1,n+1);D=np.cos(th)[:,None]*x+np.sin(th)[:,None]*y
        V=A(c,float)+p[:,None,0:1]*ax+p[:,None,1:2]*D[None];N=m[:,None,0:1]*ax+m[:,None,1:2]*D[None];uv=np.stack(np.broadcast_arrays(np.linspace(0,1,n+1)[None],v[:,None]),-1)
        return s.add(sf,V,N.reshape(-1,3),grid(len(p),n+1),C,uv.reshape(-1,2),uv2,lod,tag)
    def rod(s,sf,path,r,C,n=6,lod='0123',uv2=None):
        if '0' in lod and len(lod)>1:
            j=np.unique(np.r_[np.arange(0,len(path),2 if len(path)>4 else 1),len(path)-1]);s.rod(sf,A(path,float)[j],np.broadcast_to(r,len(path))[j],C,max(3,n//2+1),lod.replace('0',''),uv2);lod='0'
        P=A(path,float);t=np.zeros_like(P);t[1:-1]=P[2:]-P[:-2];t[0]=P[1]-P[0];t[-1]=P[-1]-P[-2];t=norm(t);r=np.broadcast_to(r,len(P))
        a=norm(np.cross(t[0],[0,1,0] if abs(t[0][1])<.95 else [1,0,0]));V=[];N=[];T=[]
        for i in range(len(P)):
            a=norm(a-t[i]*(a@t[i]));b=np.cross(a,t[i])
            for j in range(n+1):f=2*np.pi*j/n;m=a*np.cos(f)+b*np.sin(f);V.append(P[i]+m*r[i]);N.append(m);T.append((j/n,i))
        return s.add(sf,V,N,grid(len(P),n+1),C,T,uv2,lod)
    def pod(s,sf,c,sz,C,e=.6,nu=12,nv=6,R=np.eye(3),lod='0123',uv2=None,uv=None):
        """суперэллипсоид, sz полуоси"""
        if '0' in lod and len(lod)>1:s.pod(sf,c,sz,C,e,max(6,nu//2+1),max(3,nv//2),R,lod.replace('0',''),uv2,uv);lod='0'
        sp=lambda x,q:np.sign(x)*np.abs(x)**q
        f=np.pi*(np.arange(nv+1)/nv-.5);g=2*np.pi*np.arange(nu+1)/nu;f,g=np.meshgrid(f,g,indexing='ij');sz=A(sz,float)
        cf=np.where(np.abs(np.cos(f))<1e-6,0,np.cos(f));D=np.stack([sp(cf,e)*sp(np.cos(g),e),sp(np.sin(f),e),sp(cf,e)*sp(np.sin(g),e)],-1).reshape(-1,3);q=2-e
        N=np.stack([sp(cf,q)*sp(np.cos(g),q)/sz[0],sp(np.sin(f),q)/sz[1],sp(cf,q)*sp(np.sin(g),q)/sz[2]],-1).reshape(-1,3)
        R=A(R,float);return s.add(sf,A(c)+(D*sz)@R.T,norm(N)@R.T,grid(nv+1,nu+1),C,uv,uv2,lod)
    def sheet(s,sf,G,C,out=None,uv=None,uv2=None,lod='0123',flip=False):
        """сетка точек (m,n,3), нормали по соседям; out подсказывает наружу"""
        G=A(G,float);du=np.gradient(G,axis=1);dv=np.gradient(G,axis=0);N=norm(np.cross(du,dv));m,n=G.shape[:2]
        o=(N*(A(out,float) if out is not None else G-G.mean((0,1)))).sum()
        if o<0:N=-N
        if uv is None:uv=np.stack(np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,m)),-1)
        return s.add(sf,G.reshape(-1,3),N.reshape(-1,3),grid(m,n),C,A(uv).reshape(-1,2),uv2,lod)
    def sweep(s,sf,P,N,w,h,C,close=False,lod='01',uv2=None,sink=.003,prof=None):
        """планка вдоль линии на поверхности: ширина w, высота h над нормалью; UV.x метры вдоль"""
        P=A(P,float);N=A(N,float)
        if '0' in lod and len(lod)>1 and len(P)>5 and prof is None:
            j=np.unique(np.r_[np.arange(0,len(P),2),len(P)-1]) if len(P)<16 else np.arange(0,len(P),3 if len(P)>40 else 2);j=j if close else np.unique(np.r_[j,len(P)-1]);s.sweep(sf,P[j],N[j],w,h,C,close,lod.replace('0',''),uv2,sink,[(-.5,-1,-1.,.1),(-.5,.8,-.6,.8),(.5,.8,.6,.8),(.5,-1,1.,.1)]);lod='0'
        if close:P=np.r_[P,P[:1]];N=np.r_[N,N[:1]]
        t=np.zeros_like(P);t[1:-1]=P[2:]-P[:-2];t[0]=P[1]-P[0];t[-1]=P[-1]-P[-2]
        if close:t[0]=t[-1]=P[1]-P[-2]
        t=norm(t);b=norm(np.cross(N,t));L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]
        pr=prof or [(-.5,-1,-1.,.1),(-.5,.55,-.8,.6),(-.28,1,-.25,1.),(.28,1,.25,1.),(.5,.55,.8,.6),(.5,-1,1.,.1)]
        V=[];M=[];T=[]
        for x,y,nx,ny in pr:
            V.append(P+b*(x*w)+N*(y*h if y>0 else -sink));M.append(norm(b*nx+N*ny));T.append(np.stack([L,np.full(len(L),x+.5)],1))
        return s.add(sf,np.concatenate(V),np.concatenate(M),grid(len(pr),len(P)),C,np.concatenate(T),uv2,lod)
    def poly(s,sf,P,n,C,lod='0123',uv=None,uv2=None):
        """плоский выпуклый многоугольник"""
        P=A(P,float);return s.add(sf,P,norm(A(n,float)),[[0,i,i+1] for i in range(1,len(P)-1)],C,uv,uv2,lod)
    def count(s):
        r={}
        for q in s.c:
            for l in q['lod']:r.setdefault(q['sf'],[0]*4)[int(l)]+=len(q['F'][l] if isinstance(q['F'],dict) else q['F'])
        return r
def grid(m,n):
    i,j=np.meshgrid(np.arange(m-1),np.arange(n-1),indexing='ij');a=(i*n+j).ravel();return np.concatenate([np.stack([a,a+1,a+n+1],1),np.stack([a,a+n+1,a+n],1)])
def hubuv(layer,hub):
    """упаковка оси колеса: x слой+высота, y = z оси + 32*номер шага по x"""
    return (layer+hub[1],hub[2]+32*round(abs(hub[0])*100))
# ---------- колёса ----------
def wheel(k,hub,R,tw,ri,style,col='a9adb0',dark='1b1d20',steer=False):
    """легковое колесо; hub центр, tw ширина шины, ri радиус обода"""
    hub=A(hub,float);h=tw*.5;w=hubuv(1,hub);wf=hubuv(3,hub);wb=hubuv(2,hub);t=hexc('17181a',RUB);al=hexc(col,ALLOY);dk=hexc(dark,GLOSS);H=R-ri
    pr=[[h*.72,ri-.004,0.],[h*.97,ri+H*.16,.10],[h*1.03,ri+H*.46,.25],[h*.97,ri+H*.78,.40],[h*.84,R-.004,.52],[h*.60,R,.60],[-h*.62,R,.92],[-h*.92,ri+H*.75,.3]]
    k.lathe('car_trim',hub,X,pr,34,t,w,'0');k.lathe('car_trim',hub,X,[pr[i] for i in(0,2,4,6,7)],20,t,w,'1')
    k.lathe('car_trim',hub,X,[pr[i] for i in(0,2,4,6)],12,t,w,'2');k.lathe('car_trim',hub,X,[[h,0,.0],[h*1.0,ri,0.],[h,R*.98,.4],[-h,R*.98,.97]],10,t,w,'3')
    # обод: кромка, полка, бочка внутрь
    e=ri-.004;fc=h*.80
    k.lathe('car_trim',hub,X,[[h*.74,ri+.001,0],[h*.90,ri-.002,0],[h*.90,ri-.012,0],[h*.70,ri-.024,0]],32,al,w,'0');k.lathe('car_trim',hub,X,[[h*.80,ri+.001,0],[h*.88,ri-.010,0],[h*.66,ri-.024,0]],18,al,w,'1')
    b=k.lathe('car_trim',hub,X,[[h*.70,ri-.024,0],[-h*.86,ri-.016,0]],20,hexc('1b1c1e',STEEL),w,'0');b['N']*=-1;b['F']=b['F'][:,::-1]
    k.lathe('car_trim',hub,X,[[-h*.30,.0,0],[-h*.30,ri-.02,0]],14,hexc('0a0b0c',PLAS),w,'012',flat=True)
    # тормоз: диск с колпаком и суппорт (не вращается: слой 5, только подруливает)
    k.lathe('car_trim',hub,X,[[h*.05,ri*.42,0],[h*.05,ri*.74,0]],20,hexc('56534f',ALLOY),w,'01',flat=True)
    k.lathe('car_trim',hub,X,[[h*.30,0,0],[h*.30,ri*.38,0],[h*.05,ri*.42,0]],14,hexc('3b3a39',STEEL),w,'0')
    cal=k.chip('car_trim',hub+A([h*.10,ri*.10,ri*.62*(-1 if steer else 1)]),(.075,ri*.60,ri*.26),hexc('4a4d50',PLAS),.016,rot(X,.15),hubuv(5,hub),'0')
    if style=='steel':
        # штампованный диск с колпаком
        k.lathe('car_trim',hub,X,[[h*.60,0,0],[h*.62,ri*.30,0],[h*.72,ri*.62,0],[h*.66,ri*.86,0],[h*.80,ri-.014,0]],36,al,w,'01')
        for i in range(12):
            a=2*np.pi*i/12;d=A([0,np.cos(a),np.sin(a)]);k.box('car_trim',hub+d*ri*.76+X*h*.692,(.012,.030,.058),hexc('0a0b0c',PLAS),rot(X,a),'x-',wf,'0')
        k.lathe('car_trim',hub,X,[[h*.72,0,0],[h*.72,.034,0],[h*.62,.040,0]],14,hexc('2a2c2e',GLOSS),w,'0')
    else:
        # спицы: (число, ширина у ступицы, ширина у обода, раздвоение, наклон, глубина ступицы, отделка боков)
        S=dict(twin=(5,.040,.034,.17,0,.62,1),ten=(10,.036,.038,0,0,.60,0),star=(5,.092,.120,0,0,.58,0),y=(7,.040,.030,.13,0,.56,1),blade=(9,.050,.062,0,.55,.66,0),rug=(6,.070,.088,0,0,.50,1),aero=(5,.150,.215,0,.0,.70,1),mesh=(12,.026,.026,.085,0,.60,0),fan=(16,.028,.036,0,.42,.64,0))[style]
        n,w0,w1,sp,tw_,dp,two=S;arms=[]
        for i in range(n):
            a=2*np.pi*i/n
            arms+=[(a-sp*.55,a-sp)] if sp else [(a,a+tw_)]
            if sp:arms+=[(a+sp*.55,a+sp)]
        for lv,rs in(('0',(.16,.42,.72,1.)),('1',(.16,.55,1.))):
            V=[];N=[];F=[];VC=[];qs=[-1.,-.80,.80,1.]
            for a0,a1 in arms:
                b0=len(V)
                for r in rs:
                    q=(r-.16)/.84;a=a0+(a1-a0)*q;d=A([0,np.cos(a),np.sin(a)]);t_=A([0,-np.sin(a),np.cos(a)]);x=h*(dp+(.80-dp)*q**1.6-.10*np.sin(np.pi*q));wd=(w0+(w1-w0)*q)*.5
                    for g in qs:
                        ed=abs(g)==1;V.append(hub+d*(r*(e-.004))+t_*g*wd+X*(x-(.040 if ed else 0)));N.append(norm(X*(.12 if ed else .95)+t_*np.sign(g)*(1 if ed else .20)));VC.append(dk if ed and two else al)
                g_=grid(len(rs),4)+b0;F.append(g_)
            k.add('car_trim',V,N,np.concatenate(F),A(VC),None,wf,lv)
        k.lathe('car_trim',hub,X,[[h*(dp+.03),0,0],[h*(dp+.03),.030,0],[h*(dp-.02),.036,0]],14,dk if two else hexc('2a2c2f',GLOSS),w,'0')
        k.lathe('car_trim',hub,X,[[h*(dp-.01),.034,0],[h*(dp-.04),.062,0],[h*(dp-.25),.080,0]],18,al,w,'01')
        nt=[hub+A([h*(dp-.02),np.cos(a)*.054,np.sin(a)*.054]) for a in 2*np.pi*(np.arange(5)+.5)/5];k.add('car_trim',[q+A([0,np.cos(b)*.009,np.sin(b)*.009]) for q in nt for b in 2*np.pi*np.arange(5)/5],X,[[5*m,5*m+t,5*m+t+1] for m in range(5) for t in(1,2,3)],hexc('26282a',STEEL),None,w,'0')
        if style=='aero':k.lathe('car_trim',hub,X,[[h*.40,.06,0],[h*.52,ri*.97,0]],24,dk,w,'012')
    # смазанный на ходу диск и простой диск издали
    k.lathe('car_trim',hub,X,[[h*.66,0,0],[h*.62,ri*.5,.5],[h*.78,ri-.018,1.]],20,al,wb,'01');k.lathe('car_trim',hub,X,[[h*.66,0,0],[h*.62,ri*.5,.5],[h*.80,ri,1.]],12,al,hubuv(4,hub),'2')
def truck_wheel(k,hub,tw,kind,R=.505,ri=.293,col='a4a7a9'):
    """грузовое: 0 рулевое (выпуклый диск), 1 ведущее сдвоенное, 2 прицепное широкое"""
    hub=A(hub,float);h=tw*.5;w=hubuv(1,hub);t=hexc('18191a',RUB);H=R-ri;c=hexc(col,RIM)
    pr=[[h*.80,ri,0.],[h*1.0,ri+H*.24,.15],[h*1.02,ri+H*.62,.33],[h*.90,R-.004,.53],[h*.6,R,.60],[-h*.88,R,.97],[-h,ri+H*.5,.3]]
    n0=26 if kind==2 else 32;k.lathe('car_trim',hub,X,pr if kind!=2 else [pr[i] for i in(0,1,2,3,5,6)],n0,t,w,'0');k.lathe('car_trim',hub,X,[pr[i] for i in(0,2,3,5,6)],18,t,w,'1');k.lathe('car_trim',hub,X,[pr[i] for i in(0,2,3,5)],12,t,w,'2');k.lathe('car_trim',hub,X,[[h*.5,0,.0],[h,ri,0],[h,R*.98,.4],[-h,R*.98,.97]],9,t,w,'3')
    if kind==1:
        k.lathe('car_trim',hub-X*(tw+.035),X,[[h*.98,.38,.3],[h*.88,R-.004,.53],[-h*.88,R,.97]],24,t,w,'0');k.lathe('car_trim',hub-X*(tw+.035),X,[[h*.98,.38,.3],[h*.85,R,.56],[-h*.85,R,.95]],14,t,w,'12')
    p=[[h*.60,.0],[h*.60,.052],[h*.56,.098],[h*.30,.122],[h*.46,.150],[h*.50,.205],[h*.42,.240],[h*.34,.262],[h*.66,.278],[h*.86,.285],[h*.92,ri+.008],[h*.84,ri+.012]]
    if kind==1:p=[[h*.30,.0],[h*.30,.070],[h*.24,.105],[-h*.42,.128],[-h*.50,.165],[-h*.56,.225],[-h*.46,.250],[-h*.30,.262],[h*.60,.274],[h*.86,.284],[h*.92,ri+.008],[h*.84,ri+.012]]
    if kind==2:p=[[h*.78,.0],[h*.78,.075],[h*.70,.098],[-h*.10,.118],[-h*.16,.150],[-h*.22,.215],[-h*.12,.245],[h*.05,.262],[h*.70,.276],[h*.88,.285],[h*.92,ri+.008],[h*.84,ri+.012]]
    q=[[a,b,b/.305] for a,b in p];k.lathe('car_trim',hub,X,q if kind!=2 else [q[i] for i in(1,2,3,5,6,8,9,11)],24 if kind!=2 else 20,c,w,'0');k.lathe('car_trim',hub,X,[q[i] for i in(0,2,3,5,7,9)],16,c,w,'1');k.lathe('car_trim',hub,X,[q[i] for i in(0,3,7,10)],10,c,w,'2')
    k.lathe('car_trim',hub,X,[[p[0][0]+.004,0,0],[p[1][0]+.004,p[1][1]*.86,0]],16,hexc('55585a',STEEL),w,'0',flat=True)
    if kind==0:
        for i in range(10):a=2*np.pi*(i+.5)/10;k.lathe('car_trim',hub+A([h*.46,np.cos(a)*.168,np.sin(a)*.168]),X,[[.034,0,0],[.030,.012,0],[.0,.017,0]],6,hexc('9da0a2',CHROME),w,'0')
# ---------- салон ----------
def seat(k,x,z,y,wd,c,lod='01'):
    """передвигается по z: подушка, спинка, подголовник"""
    a=rot(X,.22);k.pod('car_trim',(x,y+.05,z-.24),(wd*.5,.085,.26),c,.45,10,4,lod=lod)
    k.pod('car_trim',(x,y+.36,z+.05),(wd*.5,.34,.085),c,.42,10,6,a,lod);k.pod('car_trim',(x,y+.79,z+.135),(.135,.085,.050),c,.55,10,4,a,lod)
def person(k,x,z,y,shirt=None,skin=None,hair=None,drive=False,lod='12'):
    """тёмный силуэт для дальних уровней. Вблизи в кресло садится фигура из people.gd, см. Cars.crew"""
    c=hexc('1c1a19',CLOTH)
    k.pod('car_trim',(x,y+.31,z-.09),(.15,.25,.085),c,.8,6,4,rot(X,.14),lod);k.pod('car_trim',(x,y+.70,z-.085),(.065,.105,.075),hexc('3a2c25',CLOTH),.95,6,4,lod=lod)
def helm(k,x,z,y,r=.185,tilt=.42):
    ax=norm(A([0,tilt,.9]));k.lathe('car_trim',(x,y,z),ax,[[0,r-.014],[.012,r-.004],[.010,r+.010],[-.006,r+.012],[-.014,r]],22,hexc('0f1012',PLAS),None,'0')
    k.pod('car_trim',(x,y,z),(.062,.055,.03),hexc('16171a',PLAS),.7,8,4,rot(X,-.42),'0')
    for a in(0,np.pi,-np.pi/2):k.box('car_trim',A([x,y,z])+rot(X,-.42)@A([np.cos(a)*r*.6,np.sin(a)*r*.6,0]),(r*.75 if abs(np.cos(a))>.5 else .035,.035 if abs(np.cos(a))>.5 else r*.75,.014),hexc('1a1b1d',PLAS),rot(X,-.42),lod='0')
def plate(k,c,back,i,R=np.eye(3)):
    """номер одной сеткой: чёрная рамка уже есть на рисунке, при смятии ничего не пересекается"""
    R=A(R,float);c=A(c,float);g=1. if back else -1.;n=R@A([0,0,g]);u,v=(i%4)*.25,(i//4)*110/1024;q=np.linspace(-1,1,6);w=np.linspace(-1,1,3)
    P=[[c+R@A([.264*g*a,.060*b,.0])+n*.004 for a in q] for b in w];T=[[(u+.25*(a+1)/2,v+110/1024*(1-b)/2) for a in q] for b in w]
    k.sheet('car_trim',P,hexc('f2f2ee',ATLAS),n,T,lod='012')
    for b in(-1,1):k.box('car_trim',c+R@A([0,.061*b,0]),(.53,.004,.016),hexc('0d0e0f',PLAS),R,'x+x-',lod='0')
def emblem(k,c,ax,kind,r=.036):
    """вымышленные знаки: кольцо со стрелой, ромб, щит, три дуги, крыло"""
    c=A(c,float);ax=norm(A(ax,float));ch=hexc('d6d9db',CHROME);dk=hexc('121416',GLOSS);x=norm(np.cross([0,1,0],ax));y=np.cross(ax,x);B=np.stack([x,y,ax],1)
    if kind%5==0:
        k.lathe('car_trim',c,ax,[[.004,r*.66],[.012,r*.76],[.012,r*.92],[.0,r]],16,ch,None,'01');k.lathe('car_trim',c,ax,[[.004,0],[.004,r*.70]],16,dk,None,'01',flat=True);[k.poly('car_trim',[c+B@A([a*r,b*r,.009]) for a,b in((-w,y-.075),(w,y-.075),(w,y+.075),(-w,y+.075))],ax,ch,'0') for w,y in((.30,.34),(.52,.0),(.30,-.34))]
    elif kind%5==1:
        k.lathe('car_trim',c,ax,[[.004,r*.74],[.011,r*.80],[.011,r*.96],[.0,r*1.02]],16,ch,None,'01');k.lathe('car_trim',c,ax,[[.003,0],[.003,r*.78]],16,dk,None,'01',flat=True)
        for g in(-1,0,1):k.poly('car_trim',[c+B@A([a*r,b*r,.009]) for a,b in((g*.36-.24,-.42+.1*abs(g)),(g*.36-.08,-.42+.1*abs(g)),(g*.36+.22,.42-.1*abs(g)),(g*.36+.06,.42-.1*abs(g)))],ax,ch,'0')
    elif kind%5==2:
        for q,m,h in((1.,ch,.009),(.80,dk,.011)):k.poly('car_trim',[c+B@A([a*r*q,b*r*q,h]) for a,b in((-.8,1.),(-.85,-.1),(-.5,-.75),(0,-1.15),(.5,-.75),(.85,-.1),(.8,1.))],ax,m,'01')
        k.poly('car_trim',[c+B@A([a*r,b*r,.013]) for a,b in((-.6,.05),(.6,.42),(.6,.62),(-.6,.25))],ax,ch,'0')
    elif kind%5==3:
        hx=[(np.cos(np.pi/6+i*np.pi/3),np.sin(np.pi/6+i*np.pi/3)) for i in range(6)]
        for q,m,h in((1.02,ch,.009),(.80,dk,.011)):k.poly('car_trim',[c+B@A([a*r*q,b*r*q,h]) for a,b in hx],ax,m,'01')
        for g in(-1,1):k.poly('car_trim',[c+B@A([a*r,b*r,.013]) for a,b in((g*.08,-.50),(g*.50,-.20),(g*.50,.42),(g*.08,.12))],ax,ch,'0')
    else:
        for g in(-1,1):
            for i in range(3):k.poly('car_trim',[c+B@A([a*g*r,b*r,.010]) for a,b in((.12,.30-i*.32),(1.5-i*.32,.42-i*.30),(1.35-i*.32,.22-i*.30),(.12,.10-i*.32))],ax,ch,'01')
def fin(k,c,C=None):
    c=A(c,float);V=[];N=[]
    pr=[(-.13,0,.004),(-.05,.030,.014),(.02,.056,.012),(.055,.060,.004),(.062,0,.016)]
    P=A([[(w,y,z) for z,y,w in pr],[(0.0005,y+.002,z) for z,y,w in pr]]);
    for g in(-1,1):
        a=c+A([(g*.004,0,-.13),(g*.026,0,.0),(g*.024,0,.062),(g*.004,.055,.055),(g*.004,.052,.030),(g*.004,.020,-.06)]);k.add('car_paint',a,norm(A([g,.35,-.1])),[[0,1,5],[1,4,5],[1,2,4],[2,3,4]],(0,0,0,0) if C is None else C,None,(-1,1),'01')
    k.quad('car_paint',c+A([(-.024,0,.062),(.024,0,.062),(.004,.055,.055),(-.004,.055,.055)]),(0,.1,1),(0,0,0,0) if C is None else C,uv2=(-1,1),lod='01')
