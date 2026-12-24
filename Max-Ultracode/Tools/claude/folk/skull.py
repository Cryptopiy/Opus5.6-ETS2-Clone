"""Базовая голова: анатомия неявными телами, миллиметры, начало между центрами глаз, +X вправо от человека, +Z назад."""
from core import *
EYE=np.array([31.8,0.,0.]);RE=12.1
def lids(x):
    """Края век над центром глаза: верх, низ (мм) для боковой координаты x от носа"""
    x=np.asarray(x,float);up=np.interp(x,[17.0,18.5,21,25,30,35,40,44,46.8],[-1.7,.2,2.6,4.5,5.3,4.9,3.6,1.9,.5]);lo=np.interp(x,[17.0,18.5,21,25,30,35,40,44,46.8],[-2.1,-2.7,-3.6,-4.8,-5.6,-5.5,-4.3,-1.9,.3]);return up,lo
def ear(P):
    """Ухо в местной плоскости: u вперёд, v вверх, h наружу"""
    c=np.array([75.0,-22.,95.]);out=nrm(np.array([.90,.02,.42]));fw=nrm(np.array([.0,.17,-1.]));fw=nrm(fw-out*(fw@out));up=np.cross(out,fw)*1.;up=up*np.sign(up[1]);u,v,h=(sum((P[i]-c[i])*a[i] for i in range(3)) for a in(fw,up,out))
    th=np.arctan2(u,v);r=np.hypot(u,v)
    R=np.interp(th,np.radians([-180,-150,-120,-90,-60,-30,0,30,60,90,120,150,180]),[31,27,23,21.5,22.5,27,31,28,17,13,14,22,31]);R=gaussian_filter(np.zeros(1),0) if False else R
    rim=(R-r);helix=np.exp(-((rim-2.4)/2.2)**2)*ss(np.radians(95),np.radians(60),th)*ss(np.radians(-150),np.radians(-120),th)             # завиток
    a=lambda *p:cone((u,v,0*u),(p[0],p[1],0),(p[2],p[3],0),0,0)
    anti=np.exp(-(np.minimum(a(-11,-9,-11,6),np.minimum(a(-11,6,-5,17),a(-11,6,3,13)))/2.4)**2);tr=np.exp(-(a(10.5,-3,9.5,-9)/3.2)**2);at=np.exp(-(a(-1,-16,-7,-14)/3.)**2);con=np.exp(-((u-1.5)/6.5)**2-((v+4)/8.5)**2);lob=np.exp(-((u-1)/8)**2-((v+25)/7)**2);sc=np.exp(-((u-2)/7)**2-((v-10)/4)**2)
    H=2.2+3.9*helix+3.4*anti+4.2*tr+2.6*at-6.0*con+.8*lob-1.4*sc+.10*(-u);H=H-.0
    top=h-H;bot=-(h-H+4.2+3.*con);d=np.maximum(top,bot)*.8;d=smax(d,-rim*.95,2.6);return d
def base(P,ears=True):
    x,y,z=P;ax=np.abs(x);Q=(ax,y,z);E=lambda c,r,R=None:ell(Q,c,r,R);C=lambda a,b,ra,rb:cone(Q,a,b,ra,rb)
    # череп
    v=((np.abs(x)/76.)**2.25+(np.abs(y-36.)/73.)**2.25+(np.abs(z-62.)/88.)**2.25)**(1/2.25);r=np.sqrt(x*x+(y-36.)**2+(z-62.)**2);d=np.where(v>1e-3,r*(1-1/np.maximum(v,1e-3)),-70)
    d=smin(d,E((0,44,20),(60,50,47)),26);d=smin(d,E((24,48,2),(27,24,28)),16)                                                 # лоб и лобные бугры
    d=smin(d,E((0,-8,95),(58,48,48)),30)                                                                                               # затылок
    d=smax(d,-E((102,4,8),(34,32,36)),24)                                                                                             # височная впадина
    # средняя часть лица: верхняя челюсть, щёки, жевательная мышца
    f=E((0,-34,14),(55,60,47));f=smin(f,E((0,-72,8),(47,44,45)),18);d=smin(d,f,22);d=smin(d,E((39,-46,12),(28,36,38)),20);d=smin(d,E((54,-48,46),(14,44,36)),24)
    d=smin(d,E((43,-21,-7),(19.5,14.,17.),rot((0,1,0),.35)),17);d=smin(d,chain(Q,[((50,-20,-4),8),((58.5,-17,22),7),((64,-14,60),7.)],4),26)       # скула и дуга
    # нижняя челюсть
    j=chain(Q,[((13,-110,-22),12.5),((31,-105,-3),11.),((51,-93,34),10.),((60,-78,58),9.5),((67,-24,82),8.)],8);j=smin(j,E((0,-107.5,-25.),(19.5,14.,15.8)),12);d=smin(d,j,19)
    d=smin(d,E((0,-95,20),(38,20,38)),20)
    # шея
    n=chain(Q,[((9,-78,62),52),((10,-120,69),53),((11,-175,80),57),((12,-215,86),63)],10);d=smin(d,n,20);d=smin(d,C((57,-52,88),(18,-196,28),8.5,8.),16);d=smin(d,E((0,-133,14.5),(9,13,9)),16);d=smin(d,C((10,-108,12),(28,-104,40),13,12),16)
    d=smin(d,chain(Q,[((22,-90,112),18),((42,-155,116),24),((70,-205,110),30)],8),24)                                      # трапеция
    # надбровье, переносица
    d=smin(d,chain(Q,[((7,14.5,-24.5),6.5),((20,17,-25.5),6.5),((36,17.5,-21.5),6.),((49,10,-10),5.5)],5),13);d=smin(d,E((0,12,-24.),(12,10,8)),11)
    # глазница
    d=smax(d,-E((32.0,-1.0,-27),(17.5,12.,15.5)),12);d=smax(d,-E((18.5,-3,-25),(7.5,8.5,9.5)),8);d=smin(d,E((33,-15.5,-13),(18,8.5,9)),13)
    # нос
    nz=chain(Q,[((0,6,-25),6.0),((0,-6,-29.),5.6),((0,-22,-37.0),6.),((0,-33,-44.),6.6)],4);nz=smin(nz,E((0,-38.5,-46.5),(8.8,8.2,9.2)),5);nz=smin(nz,E((4.0,-39.5,-46.),(5.6,6.0,7.5)),4)
    nz=smin(nz,chain(Q,[((8.0,-4,-19),7.),((10.5,-20,-24.0),7.6),((12.,-33,-27.5),7.6)],4),11);nz=smin(nz,E((11.6,-41.8,-33.5),(5.8,7.0,10.6),rot((0,1,0),-.28)),6);nz=smin(nz,C((0,-47.3,-45.),(0,-50.,-32),3.6,4.8),3.5);d=smin(d,nz,9)
    d=smax(d,-chain(Q,[((18.0,-34.5,-28.5),.9),((18.6,-42,-29.5),1.1),((16.6,-48.5,-31),.9)],1),4.0)                          # крыльная борозда
    d=smax(d,-E((6.4,-49.4,-39.2),(3.3,3.5,7.2),rot((0,1,0),-.32)),2.2)                                                         # ноздри
    # рот
    d=smin(d,E((0,-70,-17),(31,24,20)),16)
    ul=chain(Q,[((0,-71.0,-39.8),3.8),((5.5,-69.5,-39.9),4.2),((14,-72.0,-36.4),3.9),((23.5,-75.8,-28.8),2.6)],2);ll=chain(Q,[((0,-79.8,-37.8),5.5),((8,-79.4,-37.),5.4),((16,-77.8,-33.4),4.3),((23.5,-76.2,-28.3),2.6)],2);d=smin(d,ul,3.8);d=smin(d,ll,4.2)
    d=smax(d,-chain(Q,[((0,-74.9,-46.6),1.3),((6,-74.5,-46.),1.3),((15,-75.4,-41.9),1.3),((24.5,-76.6,-32.6),1.8)],1),2.4)    # линия рта
    d=smax(d,-C((0,-53,-42.8),(0,-67,-47.4),2.4,3.0),5.);d=smax(d,-chain(Q,[((0,-89.,-45.5),4.8),((14,-88.5,-40.5),4.4)],3),10)          # губной желобок, подбородочная складка
    # веки и глаз
    dx=ax-EYE[0];g=np.sqrt(dx**2+y**2+z**2);lid=g-13.55;lid=np.maximum(lid,z+2.);d=smin(d,lid,3.2)
    cr=np.abs(y-(np.interp(ax,[16,20,30,40,49],[3.5,8.2,11.6,10.0,4.5])))  # складка верхнего века
    d=d+1.15*np.exp(-(cr/1.5)**2)*ss(15.5,20,ax)*ss(50,44,ax)*ss(-6,-9,z)*ss(-20,-16,-np.abs(y-6)-10)
    if ears:e=ear(Q);d=smin(d,e,5.)
    return d
def grid(dx=1.2,lo=(-3.6,-205,-66),hi=(104,118,160)):return Grid(lo,hi,dx)
def mirror(V,Q,tol):
    """Отражение половины по x=0"""
    k=V[Q].mean(1)[:,0]>0;V,Q,_=compact(V,Q[k]);b=np.unique(border(Q));on=b[np.abs(V[b,0])<tol];V[on,0]=0;n=len(V);ix=np.arange(n)+n;ix[on]=on;W=np.concatenate([V,V*(-1,1,1)]);R=ix[Q][:,::-1];return compact(W,np.concatenate([Q,R]))[:2]
def detail(V):
    """Где сохраняется лепка: глаза, нос, рот, уши"""
    x,y,z=np.abs(V[:,0]),V[:,1],V[:,2];f=z<25;m=np.exp(-(np.maximum(np.hypot((x-32)/22,(y-1)/14)-1,0)/.35)**2)*f;m=np.maximum(m,np.exp(-(np.maximum(np.hypot(x/21,(y+30)/30)-1,0)/.35)**2)*f);m=np.maximum(m,np.exp(-(np.maximum(np.hypot(x/30,(y+76)/13)-1,0)/.4)**2)*f)
    e=np.exp(-(np.maximum(np.hypot((z-95)/24,(y+22)/36)-1,0)/.25)**2)*(x>60);return np.maximum(m,e)
def tidy(V,Q,dx):
    """Кожа между чертами сглаживается, стыки объёмов исчезают"""
    k=(1-detail(V))[:,None];M=averager(len(V),Q);on=np.zeros(len(V),bool);on[border(Q).ravel()]=True;k[on]=0;X=V.copy()
    for i in range(int(150*(1.2/dx)**2)):Y=M@X;X=X+k*.6*(Y-X) if i%2==0 else X-k*.60*(Y-X)*.93
    return X
def slit(V,Q):
    """Глазная щель: разрез по дугам век, край ложится на дугу, внутрь уходит кромка века"""
    ax=np.abs(V[:,0]);g=np.sqrt((ax-EYE[0])**2+V[:,1]**2+V[:,2]**2);c=V[Q].mean(1);cx=np.abs(c[:,0]);u,l=lids(cx);hole=(c[:,2]<-3)&(cx>17.2)&(cx<46.6)&(c[:,1]<u)&(c[:,1]>l);keep=~hole
    deg=np.bincount(edges_of(Q[keep])[:,0],minlength=len(V));Q=Q[keep];
    for _ in range(3):
        deg=np.bincount(edges_of(Q)[:,0],minlength=len(V));bad=(deg==1)[Q].any(1)
        if not bad.any():break
        Q=Q[~bad]
    V,Q,_=compact(V,Q);ax=np.abs(V[:,0]);b=border(Q);vb=np.unique(b);eye=vb[(np.hypot(ax[vb]-32,V[vb,1])<20)&(V[vb,2]<2)];on=np.zeros(len(V),bool);on[eye]=True;W=V.copy();M=averager(len(V),Q)
    def snap(P):
        a=np.clip(np.abs(P[:,0]),17.0,46.8);u,l=lids(a);y=np.where(np.abs(P[:,1]-u)<np.abs(P[:,1]-l),u,l);r=13.55;z=-np.sqrt(np.maximum(r*r-(a-EYE[0])**2-y**2,9.));return np.c_[a*np.sign(P[:,0]),y,z]
    up=V[eye,1]>np.mean(lids(np.abs(V[eye,0])),0)
    bb=b[on[b].all(1)];nb=sp.csr_matrix((np.ones(2*len(bb)),(np.r_[bb[:,0],bb[:,1]],np.r_[bb[:,1],bb[:,0]])),shape=(len(V),)*2)
    for it in range(14):
        a=(nb@W)[eye]/np.maximum(np.asarray(nb.sum(1)).ravel()[eye],1)[:,None];W[eye]=snap(.5*W[eye]+.5*a)
        ring=np.asarray((nb.astype(bool)@np.ones(len(V)))).ravel();near=(np.asarray(adjacency(len(V),Q)@on.astype(float)).ravel()>0)&~on;Y=M@W;W[near]=.6*W[near]+.4*Y[near]
    # кромка
    n=len(W);ix=np.full(n,-1);ix[eye]=np.arange(len(eye))+n;C=np.c_[EYE[0]*np.sign(W[eye,0]),np.zeros((len(eye),2))];d=nrm(W[eye]-C);inner=C+d*11.7;inner[:,1]*=.97;Q2=np.stack([bb[:,1],bb[:,0],ix[bb[:,0]],ix[bb[:,1]]],1);return np.concatenate([W,inner]),np.concatenate([Q,Q2]).astype('i4')
def eyeball(name='R',rings=9,seg=20):
    """Передняя часть глаза с выпуклой роговицей, развёртка - вид спереди 0..1"""
    a=np.linspace(0,np.radians(100),rings+1)[1:]**1.0;V=[[0,0,-1.]];
    for q in a:
        for j in range(seg):t=2*np.pi*j/seg;V.append([np.sin(q)*np.cos(t),np.sin(q)*np.sin(t),-np.cos(q)])
    V=np.array(V);ang=np.arccos(np.clip(-V[:,2],-1,1));r=12.05+.80*np.exp(-(ang/np.radians(24))**4);F=[(0,1+(j+1)%seg,1+j) for j in range(seg)]
    for i in range(rings-1):
        for j in range(seg):p=1+i*seg+j;q=1+i*seg+(j+1)%seg;F+=[(p,q,q+seg),(p,q+seg,p+seg)]
    F=np.array(F,'i4');P=V*r[:,None];n=np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]);
    if (n*P[F].mean(1)).sum()<0:F=F[:,::-1]
    k=ang/np.radians(100);h=np.maximum(np.hypot(V[:,0],V[:,1]),1e-9);uv=np.c_[.5-V[:,0]/h*k*.5,.5-V[:,1]/h*k*.5];return P,F,uv
def build(dx=1.2,cache=True):
    f=TMP/f'skull_{dx}.npz'
    if cache and f.exists():z=np.load(f);return z['V'],z['Q']
    g=grid(dx);d=base(g.P).astype('f');V,Q=nets(d,g.lo,dx);V,Q=mirror(V,Q,dx*1.2);lab=components(len(V),Q);V,Q,_=compact(V,Q[lab[Q[:,0]]==np.bincount(lab).argmax()]);V=tidy(V,Q,dx);V,Q=slit(V,Q);np.savez(f,V=V,Q=Q);return V,Q
def photo():
    from PIL import Image
    return np.asarray(Image.open(OUT/'operator.png').convert('RGB'))
MM=.366;CX,CY,CZ=323.5,452.,1075.
def compare(V,T,name,extra=None,maps=None):
    """Та же рамка, что на снимке: анфас и профиль рядом с оригиналом, контур поверх"""
    im=photo();S=scene(V.astype('f'),T);N=vnormals(V,T);H,W=1254,627;rows=[]
    for k in range(2):
        j,i=np.mgrid[0:H:2,0:W:2]
        if k==0:o=np.stack([-(i-CX)*MM,(CY-j)*MM,np.full(i.shape,-300.)],-1);dr=np.array([0,0,1.])
        else:o=np.stack([np.full(i.shape,300.),(CY-j)*MM,(CZ-(i+627))*MM],-1);dr=np.array([-1.,0,0])
        o=o.reshape(-1,3).astype('f');q=S.run(o,np.tile(dr,(len(o),1)).astype('f'),output=True);h=q['primID']>=0;b=np.c_[1-q['u']-q['v'],q['u'],q['v']];n=np.zeros((len(o),3));t=T[q['primID'][h]];n[h]=nrm(sum(N[t[:,c]]*b[h][:,c:c+1] for c in range(3)))
        l=nrm(np.array([-.25,.75,-.75]) if k==0 else np.array([.75,.7,-.35]));c=np.full((len(o),3),.35);sh=(.25+.75*np.clip(n@l,0,1)+.18*np.clip(n[:,1],0,1))[:,None]*np.array([.86,.72,.62]);c[h]=sh[h];c=(np.clip(c,0,1)**.7*255).reshape(i.shape+(3,)).astype('u1')
        ph=im[0:H:2,(0 if k==0 else 627):(627 if k==0 else 1254):2][:,:c.shape[1]].copy();m=h.reshape(i.shape);e=m^np.roll(m,1,0)|m^np.roll(m,1,1);ov=ph.copy();ov[e]=(0,255,80);ov=(ov*.5+c*.5).astype('u1') if False else ov;rows+= [ph,ov,c]
    from PIL import Image
    A=np.concatenate(rows[:3],1);B=np.concatenate(rows[3:],1);w=min(A.shape[1],B.shape[1]);Image.fromarray(np.concatenate([A[:,:w],B[:,:w]],0)).save(TMP/(name+'.jpg'),quality=90);print('сверка',name)
if __name__=='__main__':
    t=time.time();V,Q=build(1.4 if '--fast' in sys.argv else 1.2,False);print(len(V),len(Q),round(time.time()-t,1));compare(V,quads2tris(V,Q),'t_skull')
