"""Голая кисть водителя на ободе руля. Миллиметры, та же посадка, что у Tools/glove.py: обод 43 мм, центр руля в x=-221.
Неявная поверхность, рельеф сухожилий, вен, складок и ногтя, цвет кожи по вершинам. Пишет Source/Textures/hand.dat:
int точек, int граней; точки: позиция, нормаль (6 float), rgb (3 float), ноготь, рельеф-складка, палец, вес сгиба, затенение (5 float)."""
from pathlib import Path
import sys,time,struct
root=Path(__file__).resolve().parents[2];sys.path.insert(0,str(root/'Tools/pylib'))
import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree
from scipy.interpolate import CubicSpline
from skimage.measure import marching_cubes
from fast_simplification import simplify
t0=time.perf_counter();rng=np.random.default_rng(71)
vec=lambda x:np.array(x,'f')
unit=lambda x:x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1e-9)
def smin(a,b,r):
    h=np.maximum(r-np.abs(a-b),0)/r;return np.minimum(a,b)-.25*r*h*h
def smax(a,b,r):return -smin(-a,-b,r)
pitch=.8;origin=vec([-62,-188,-52]);count=np.ceil((vec([86,58,158])-origin)/pitch).astype(int)
axes=[np.arange(c,dtype='f')*pitch+o for c,o in zip(count,origin)]
x,y,z=axes[0][:,None,None],axes[1][None,:,None],axes[2][None,None,:]
far=99.
def box(lo,hi):
    a=np.maximum(0,np.floor((np.asarray(lo)-origin)/pitch).astype(int));b=np.minimum(count,np.ceil((np.asarray(hi)-origin)/pitch).astype(int)+1)
    return tuple(slice(int(i),int(j)) for i,j in zip(a,b))
def rod(f,a,b,ra,rb,blend,wide=1.,side=None):
    """Капсула с эллиптическим сечением: wide вдоль side, 1/wide поперёк."""
    a,b=vec(a),vec(b);m=max(ra,rb)*max(wide,1/wide)+blend+3;s=box(np.minimum(a,b)-m,np.maximum(a,b)+m)
    u,v,w=x[s[0]]-a[0],y[:,s[1]]-a[1],z[:,:,s[2]]-a[2];d=b-a
    h=np.clip((u*d[0]+v*d[1]+w*d[2])/max(d@d,1e-4),0,1);p=[u-h*d[0],v-h*d[1],w-h*d[2]]
    q=p[0]**2+p[1]**2+p[2]**2
    if side is not None:
        e=unit(vec(side)-unit(d)*(vec(side)@unit(d)));l=p[0]*e[0]+p[1]*e[1]+p[2]*e[2];q=np.maximum(q-l*l,0)*wide**2+(l/wide)**2
    f[s]=smin(f[s],np.sqrt(q)-(ra+(rb-ra)*h),blend)
def oval(f,c,e0,e1,r,blend):
    c=vec(c);m=max(r)+blend+3;s=box(c-m,c+m);u,v,w=x[s[0]]-c[0],y[:,s[1]]-c[1],z[:,:,s[2]]-c[2]
    ex=unit(vec(e0));ez=unit(np.cross(ex,vec(e1)));ey=np.cross(ez,ex)
    q=sum(((u*e[0]+v*e[1]+w*e[2])/k)**2 for e,k in zip((ex,ey,ez),r));f[s]=smin(f[s],(np.sqrt(q)-1)*min(r),blend)
wrist=vec([16,-90,68]);D=unit(vec([-.108,-.889,.447]));U=unit(vec([.87,-.307,-.387]));N=unit(np.cross(D,U));U=np.cross(N,D)
palm=np.full(count,far,'f')
# Пясть, подушка большого пальца, запястье и предплечье под манжетой.
oval(palm,[17,-64,54],U,D,[32,41,19],7);oval(palm,[18,-24,36.5],[.65,-.69,-.32],[-.46,-.68,.64],[38,50,15.4],8)
oval(palm,[19,-6,28],[.57,-.8,-.25],[-.2,-.26,.9],[39,24,13.6],9);oval(palm,[3,-39,42],[.38,-.79,.52],[.91,.36,-.23],[34,16.5,16.6],9)
rod(palm,wrist-D*6-N*1.5,wrist+D*16-N*1,23.9,25.6,9,1.18,U);rod(palm,wrist+D*16-N*1,wrist+D*112-N*2,25.6,32,12,1.14,U)
oval(palm,wrist+D*9+U*21+N*9,U,D,[9,12,7],11)   # локтевой мыщелок
F=[([[6,-22,43],[13,26.3,30.6],[28.2,33.6,11],[28.4,34.4,-11],[13.2,34,-25.6],[-4.4,32.4,-28.8],[-18.6,30.4,-21.6]],[11.4,10.6,9.7,10.2,9,8.9,7.9]),
   ([[19,-32,45],[26,9.8,26.4],[32.2,12.4,10],[32.2,12.4,-10],[16,12.4,-27.4],[-6.4,11.4,-30.3],[-22.4,9.6,-21.5]],[12.2,10.8,9.8,10.3,9.4,8.9,8.2]),
   ([[28,-48,42],[33.6,-10.2,21.7],[33.2,-9.8,5],[30.4,-9.9,-11],[15,-9.8,-27.2],[-6.4,-9.6,-30.4],[-20.6,-11.3,-21.2]],[10.9,9.9,9.1,9.5,8.7,8.3,7.6]),
   ([[33,-61,34],[37.4,-33.3,14.9],[33.7,-30.1,-3],[25.6,-29.5,-17.6],[9,-29.6,-28],[-9.2,-29.8,-27.6],[-17,-30.5,-23.4]],[10.4,8.8,8.3,7.9,7.7,7.3,6.7])]
T=([[-3,-50,53],[-9.6,-27,39.4],[-22.8,-7.6,30.6],[-29.6,8.4,24.6],[-30.2,25.6,17.4],[-26.8,35.8,9.6]],[16,15,12.6,11.9,11.4,9.6])
def curve(p,n):
    v=vec(p);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(v,axis=0),axis=1))];return CubicSpline(d,v,bc_type='natural')(np.linspace(0,d[-1],n)).astype('f')
bones=[]
def share(nodes):
    d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(vec(nodes),axis=0),axis=1))];return d/d[-1]
def digit(nodes,r,wide,first):
    f=np.full(count,far,'f');q=curve(nodes,34);s=np.linspace(0,1,34);k=share(nodes);rr=np.interp(s,k,r)
    j=k[[2,3]] if first else k[[1,3]]
    for c,h in zip(j,(.62,.42)):rr+=h*np.exp(-((s-c)/.045)**2)-.38*np.exp(-((s-c-.12)/.07)**2)
    for i in range(33):rod(f,q[i],q[i+1],rr[i],rr[i+1],2.2,1.05,[0,1,0] if not first else D)
    bones.append((q,rr));return f
table=palm
for k,(p,r) in enumerate(F):
    f=digit(p,r,1.05,False);web=vec(p[0])*.45+vec(p[1])*.55
    away=np.sqrt((x-web[0])**2+(y-web[1])**2+(z-web[2])**2);near=np.clip(1-(away-9)/26,0,1)
    table=smin(table,f,.7+8.6*near*near)
table_f=digit(*T,1.05,True);web=vec([-10,-24,40]);away=np.sqrt((x-web[0])**2+(y-web[1])**2+(z-web[2])**2)
table=smin(table,table_f,.8+10*np.clip(1-(away-10)/27,0,1)**2);del table_f,palm
for k,(p,r) in enumerate(F):oval(table,vec(p[0])+N*(5.2-.6*k)+D*-3,U,D,[6.6,8.4,5.6],6.6)   # головки пястных костей
w0=np.sqrt((np.sqrt((221+x)**2+y*y)-221)**2+z*z);table=smax(table,21.45-w0,1.6)
table=ndimage.gaussian_filter(table,.8)
grad=None
def fld(a,p):return ndimage.map_coordinates(a,((p-origin)/pitch).T,order=1,mode='nearest')
def cast(q,ray):
    q=np.asarray(q,'f');ray=unit(np.broadcast_to(vec(ray),q.shape));t=np.full(len(q),46.,'f')
    for _ in range(70):t-=np.clip(fld(table,q+ray*t[:,None]),-1,5)
    return q+ray*t[:,None]
ridge=[]   # (точки на коже, высота, ширина, вид)
def line(p,h,w,kind,ray=N,n=60):ridge.append((cast(curve(p,n),ray),h,w,kind))
base=wrist-D*4
for k,(p,r) in enumerate(F):   # сухожилия разгибателей
    a=base+U*(-9+6.2*k);b=vec(p[0])+N*3;line([a,a*.55+b*.45+U*(1.1*(k-1.5)),b],.95-.09*k,2.5,'t')
line([wrist+U*-16,vec([-6,-60,60]),vec([-14,-26,44])],.8,2.4,'t',unit(N+U*-.6))
veins=[[[24,-96,70],[27,-78,64],[22,-60,60],[27,-47,55]],[[22,-60,60],[14,-50,58],[12,-38,54]],[[4,-94,76],[7,-76,70],[13,-60,63],[9,-44,58],[13,-34,53]],
       [[27,-78,64],[36,-66,54],[38,-54,48]],[[6,-150,104],[9,-126,92],[4,-104,80],[4,-94,76]],[[26,-146,96],[21,-122,86],[25,-106,76],[24,-96,70]]]
for v in veins:
    q=curve(v,70);w=np.cumsum(rng.normal(0,.33,70))[:,None];w-=np.linspace(0,1,70)[:,None]*w[-1];ridge.append((cast(q+U*w,N),.62,1.55,'v'))
def rings(q,rr,at,n,step,h,w,arc,out):
    """Поперечные складки над суставом."""
    s=np.linspace(0,1,len(q));c=np.array([np.interp(at,s,q[:,i]) for i in range(3)]);tan=unit(np.array([np.interp(at+.02,s,q[:,i])-np.interp(at-.02,s,q[:,i]) for i in range(3)]))
    o=unit(out-tan*(out@tan));b=np.cross(tan,o)
    for i in range(n):
        d=(i-(n-1)/2)*step;a=np.linspace(-arc,arc,46);wob=.34*np.sin(a*5+i*2.1)+.22*np.sin(a*11+i)
        ray=np.cos(a)[:,None]*o+np.sin(a)[:,None]*b;p=c+tan*(d*(1+.25*np.cos(a))+wob)[:,None]
        g=np.concatenate([cast(p[j:j+1],ray[j]) for j in range(len(a))]);e=1-abs(i-(n-1)/2)/n
        ridge.append((g.astype('f'),-h*(.55+.6*e),w,'c'))
joint=[share(p) for p,r in F]+[share(T[0])]
for k,(q,rr) in enumerate(bones[:4]):
    a7=int(joint[k][1]*33);a17=int(joint[k][3]*33);o=unit(vec([q[a7,0]+3,0,q[a7,2]]));rings(q,rr,joint[k][1],5,1.6,.27,.62,.95,o)
    o=unit(vec([q[a17,0],0,q[a17,2]]));rings(q,rr,joint[k][3],3,1.5,.24,.55,.85,o)
qt,rt=bones[4];ot=unit(vec([-.80,.10,.60]));rings(qt,rt,joint[4][3],5,1.55,.33,.62,1.,ot);rings(qt,rt,joint[4][2],3,2.4,.17,.8,.7,ot)
for i,s in enumerate((-2.5,2.2,7.5)):
    a=np.linspace(-1.2,1.2,50);q=wrist+D*s+U*(np.sin(a)*24)[:,None]+N*(np.cos(a)*18)[:,None]+D*(1.4*np.sin(a*3+i))[:,None];ridge.append((np.concatenate([cast(q[j:j+1],unit(U*np.sin(a[j])+N*np.cos(a[j]))) for j in range(50)]),-.2,.85,'c'))
# Ноготь большого пальца: ложе, валик по краю, лунка и светлый край.
c=vec([-29.2,28.6,15.3]);out=unit(vec([-.86,.16,.49]));tan=unit(vec(T[0][5])-vec(T[0][4]));out=unit(out-tan*(out@tan));lat=np.cross(out,tan)
mark=cast(c[None],out)[0]
def nail(p):
    d=p-mark;a=d@tan+1.2;b=d@lat;h=d@out;u=b/6.7;v=(a-.6)/8.2
    edge=np.where(v<0,(np.abs(u)**2.6+np.abs(v)**2.6)**(1/2.6),np.maximum(np.abs(u),np.abs(v)**3*.98));return edge,a,b,np.abs(h)<7
idx=np.argwhere(np.abs(table)<3.4);P=(idx*pitch+origin).astype('f');add=np.zeros(len(P),'f')
trees=[(cKDTree(g),h,w,k) for g,h,w,k in ridge]
for tr,h,w,k in trees:
    d,_=tr.query(P,distance_upper_bound=w*3.2);m=np.isfinite(d);v=h*np.exp(-(d[m]/w)**2)
    if h<0:v+=-h*.33*np.exp(-((d[m]-w*1.9)/w)**2)
    add[m]+=v
e,a,b,ok=nail(P);on=ok&(np.abs(e)<1.35);add[on]+=np.where(e[on]<1,.16,0)*(1-np.clip((e[on]-.8)/.2,0,1))-.62*np.exp(-((e[on]-1.03)/.075)**2)+.38*np.exp(-((e[on]-1.2)/.1)**2)*(a[on]<5)
soft=ndimage.gaussian_filter(rng.normal(0,1,count).astype('f'),2.6);soft/=soft.std();add+=.11*soft[tuple(idx.T)]
add*=np.clip((fld(w0+0*table,P) if False else (np.sqrt((np.sqrt((221+P[:,0])**2+P[:,1]**2)-221)**2+P[:,2]**2))-21.6)*.8,0,1)
table[tuple(idx.T)]-=add;table=ndimage.gaussian_filter(table,.42)
cut=(x-wrist[0])*D[0]+(y-wrist[1])*D[1]+(z-wrist[2])*D[2];table=np.maximum(table,cut-92)
g,f,_,_=marching_cubes(table,0,allow_degenerate=False,gradient_direction='ascent');g=origin+g*pitch;print('сырых',len(g),len(f))
p,f=simplify(g.astype('f'),f,target_count=46000,agg=4);G=np.stack(np.gradient(table));n=unit(np.column_stack([fld(q,p) for q in G]))
A,B,C=p[f].transpose(1,0,2)
if (np.cross(B-A,C-A)*n[f[:,0]]).sum()<0:f=f[:,[0,2,1]]
# Цвет: тон, пятна, покраснение костяшек и кончиков, вены, складки, ноготь.
def near(q,w):
    d,_=cKDTree(np.atleast_2d(q)).query(p);return np.exp(-(d/w)**2)
tone=np.tile(vec([.505,.300,.198]),(len(p),1));mott=fld(ndimage.gaussian_filter(rng.normal(0,1,count).astype('f'),5),p);mott/=mott.std();fine=fld(soft,p)
red=np.zeros(len(p))
for kk,(q,rr) in enumerate(bones[:4]):
    i=int(joint[kk][1]*33);red+=.62*near(q[0]+N*13,9)+.55*near(q[i]+unit(vec([q[i,0],0,q[i,2]]))*9,8)+.5*near(q[-3:],13)
red+=.5*near(qt[int(joint[4][3]*33)]+ot*11,8)+.55*near(qt[-6:],12)+.25*np.clip(-(n@N),0,1);red=np.clip(red,0,1)
crease=np.zeros(len(p));vein=np.zeros(len(p))
for tr,h,w,k in trees:
    d,_=tr.query(p);q=np.exp(-(d/(w*1.15))**2)
    if k=='c':crease=np.maximum(crease,q)
    if k=='v':vein=np.maximum(vein,np.exp(-(d/(w*1.5))**2))
col=tone*(1+.055*mott[:,None]*vec([.8,1.1,1.2])+.03*fine[:,None]);col*=1+red[:,None]*vec([.10,-.17,-.20]);col*=1-vein[:,None]*vec([.17,.06,-.02]);col*=1-crease[:,None]*vec([.13,.21,.24])
e,a,b,ok=nail(p);mask=ok&(e<1.02)&((n@out)>.1);plate=np.clip((1.02-e)/.07,0,1)*mask
pink=vec([.60,.36,.29]);lun=vec([.76,.60,.54]);tip=vec([.73,.60,.50]);L=np.clip(1-((a+7.2)/2.6)**2-(b/4.8)**2,0,1)[:,None];E=np.clip((a-5.9)/2.3,0,1)[:,None]**1.4
nc=pink*(1-L)+lun*L;nc=nc*(1-E)+tip*E;col=col*(1-plate[:,None])+nc*plate[:,None];rim=np.exp(-((e-1.05)/.06)**2)*ok;col*=1-.3*rim[:,None]
# Вес сгиба: 0 ладонь, 1 от пястной головки, 2 от второго сустава.
who=np.full(len(p),-1.);bend=np.zeros(len(p));best=np.full(len(p),1e9)
for k,(q,rr) in enumerate(bones):
    d,i=cKDTree(q).query(p);d=d-rr[i];s=i/33.;m=d<best;best[m]=d[m];who[m]=k;j=joint[k][1 if k<4 else 3]
    bend[m]=np.clip((s[m]-.02)/.12,0,1)+np.clip((s[m]-j+.03)/.08,0,1)
who[bend<=0]=-1
# Затенение от соседних пальцев, ладони и обода, выборкой самого поля вдоль нормали.
rim=np.sqrt((np.sqrt((221+x)**2+y*y)-221)**2+z*z)-21.2;solid=np.minimum(table,rim);ao=np.zeros(len(p));tw=0
for h,wt in ((3,.9),(7,.8),(14,.62),(26,.4),(44,.25)):
    for tilt in (0,1,2,3):
        d=n if tilt==0 else unit(n+.85*np.cross(n,[(1,0,0),(0,1,0),(0,0,1)][tilt-1]));ao+=wt*np.clip(fld(solid,p+d*h)/h,0,1);tw+=wt
ao=np.clip(ao/tw,0,1)**1.15;ao*=.74+.26*np.clip(n@vec([0,.5,.86])+.5,0,1)
out_=root/'Source/Textures/hand.dat'
with out_.open('wb') as h:
    h.write(struct.pack('ii',len(p),len(f)));h.write(np.column_stack([p,n,np.clip(col,0,1),plate,crease,who,bend,ao]).astype('<f').tobytes());h.write(f.astype('<i').tobytes())
print('точек',len(p),'граней',len(f),'МБ',round(out_.stat().st_size/1e6,2),'за',round(time.perf_counter()-t0),'с')
