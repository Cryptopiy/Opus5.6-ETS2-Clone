"""Роспись одежды в метрической развёртке: ткань, швы, строчка, молнии, карманы, кнопки, износ."""
from core import *
import zlib
def uvn(c,f,seed=0,oct=1):
    """Шум по развёртке, f - (вдоль u, вдоль v) 1/м"""
    f=(f,f) if np.isscalar(f) else f;P=(c['uv'][:,0],c['uv'][:,1],np.full(len(c['uv']),seed*1.37+zlib.crc32(str(c["panel"]).encode())%97*.31));return noise(P,(f[0],f[1],1.),seed) if oct==1 else fbm(P,(f[0],f[1],.3),seed,oct)
def edge(d,w,soft=.0006):return 1-ss(w,w+soft,np.abs(d))
def rbox(u,v,cx,cy,hw,hh,r=.006):
    x=np.abs(u-cx)-hw+r;y=np.abs(v-cy)-hh+r;return np.hypot(np.maximum(x,0),np.maximum(y,0))+np.minimum(np.maximum(x,y),0)-r
def stitch(d,along,at,pitch=.0034,w=.00045):
    """Строчка: пунктир на расстоянии at от линии d. -> маска нити, вдавленность"""
    l=edge(d-at,w,.0005);t=(along/pitch)%1;on=ss(.06,.16,t)*ss(.94,.84,t);return l*on,edge(d-at,.0011,.0012)
class Cloth:
    """Накопитель цвета, рельефа и шероховатости одного листа ткани"""
    def __init__(s,c,color,rough=.85,tint=1.):
        s.c=c;n=len(c['uv']);s.col=np.tile(np.asarray(color,'f'),(n,1));s.h=np.zeros(n,'f');s.r=np.full(n,rough,'f');s.t=np.full(n,tint,'f');s.ao=c['ao'].copy();s.u=c['uv'][:,0];s.v=c['uv'][:,1]
    def mix(s,m,color=None,h=None,rough=None,tint=None):
        m=np.clip(m,0,1)
        if color is not None:s.col+=(np.asarray(color,'f')-s.col)*m[:,None]
        if h is not None:s.h+=h*m
        if rough is not None:s.r+=(rough-s.r)*m
        if tint is not None:s.t+=(tint-s.t)*m
        return s
    def mul(s,k):s.col*=np.clip(k,0,3)[:,None];return s
    def seam(s,d,along,double=.0065,thread=None,puck=.0008,dark=.5,groove=.0009,side=1,flat=False):
        """Шов по гладкой линии d=0: канавка, сборка вдоль, одна или две строчки с одной стороны"""
        s.h-=groove*np.exp(-(d/.0010)**2);s.mul(1-dark*np.exp(-(d/.0011)**2))
        if not flat:p=np.exp(-(np.abs(d)/.012)**1.5);w=uvnoise(s,along);s.h+=puck*p*w;s.mul(1+.07*p*w)
        if double is not None:
            for a in ([.0020] if not double else [.0020,.0020+double]):
                l,g=stitch(d*side,along,a);s.h+=-.0005*g+.0005*l
                if thread is not None:s.mix(l*.85,thread,tint=.15)
                else:s.mul(1-.26*l)
        return s
    def hem(s,d,along,at=.021,thread=None,roll=.0010):
        """Подгиб: строчка на расстоянии at, волна вдоль неё, скруглённый край"""
        l,g=stitch(d,along,at);w=uvnoise(s,along);s.h+=-.0005*g+.0004*l+roll*.8*np.exp(-((d-at)/.006)**2)*w-.0014*np.exp(-(d/.0022)**2);s.mul(1-.30*np.exp(-(d/.0020)**2)+.05*np.exp(-((d-.004)/.002)**2))
        if thread is not None:s.mix(l*.85,thread,tint=.15)
        else:s.mul(1-.26*l)
        return s
    def patch(s,d,thick=.0022,along=None,stitched=.0045,thread=None,shade=.42):
        """Накладная деталь: d<0 внутри, край выступает на thick"""
        s.h+=thick*ss(.0009,-.0012,d);s.mul(1-shade*np.exp(-(np.maximum(d,0)/.0022)**1.2)*(d>-.0004));s.mul(1+.10*np.exp(-((d+.0016)/.0012)**2))
        if along is not None:
            l,g=stitch(-d,along,stitched);s.h+=-.0005*g+.0004*l
            if thread is not None:s.mix(l*.8,thread,tint=.15)
            else:s.mul(1-.25*l)
        return s
    def button(s,cu,cv,r=.0075,color=(.42,.33,.20),kind='snap',h=.0022):
        q=np.hypot(s.u-cu,s.v-cv);m=ss(r+.0004,r-.0004,q)
        dome=h*np.sqrt(np.clip(1-(q/r)**2,0,1))**.7 if kind=='snap' else h*(1-.35*ss(r*.55,r*.42,q))
        s.h=np.where(m>.02,s.h+dome*m,s.h);s.mul(1-.5*np.exp(-(np.maximum(q-r,0)/.0016)**1.3)*(q>r));s.mix(m,np.asarray(color)*(1.),rough=.38 if kind=='snap' else .45,tint=0)
        if kind=='snap':s.mul(1+.35*edge(q-r*.72,.0005)*m)
        else:
            for a in range(4):
                x=np.hypot(s.u-cu-.0014*np.cos(a*np.pi/2+.78),s.v-cv-.0014*np.sin(a*np.pi/2+.78));k=ss(.0008,.0004,x);s.mul(1-.7*k);s.h-=.0008*k
        return s
    def zip(s,du,along,width=.0032,metal=(.45,.40,.30),tape=(.05,.05,.05),pitch=.0026):
        m=edge(du,width*2.4,.0008);s.mix(m,tape,h=-.0012,rough=.8,tint=0.);z=edge(du,width,.0003);t=(along/pitch)%1;tooth=ss(.10,.22,t)*ss(.72,.60,t);side=(np.where(du>0,(along/pitch+.5)%1,t));tooth=ss(.08,.2,side)*ss(.74,.62,side)
        s.mix(z*tooth,metal,h=.0011,rough=.35,tint=0.);s.mul(1-.45*z*(1-tooth));return s
    def out(s,ao=1.):return dict(albedo=np.clip(s.col,0,1),tint=np.clip(s.t,0,1),rough=np.clip(s.r,.08,1),height=s.h,ao=np.clip(s.ao*ao,0,1))
def uvnoise(s,along):return noise((along,s.u*.2,s.v*.2),(95,6,6),9)
def crumple(c,cell=.045,seed=1,sharp=.28,aspect=1.):
    """Мятая плёнка: плоские грани со случайным наклоном и резкими рёбрами. -> высота в долях, светлота ребра"""
    uv=c['uv']*np.array([1.,aspect]);lo=uv.min(0)-cell*2;hi=uv.max(0)+cell*2;r=np.random.default_rng(seed*97+zlib.crc32(str(c['panel']).encode())%997);n=int(np.prod((hi-lo)/cell))+8;S=lo+r.random((n,2))*(hi-lo);G=r.normal(0,1,(n,2));d,i=cKDTree(S).query(uv,k=4);w=np.exp(-((d**2-d[:,:1]**2)/(sharp*cell)**2));w/=w.sum(1,keepdims=True);h=(((uv[:,None]-S[i])*G[i]).sum(-1)*w).sum(1)/cell;e=np.exp(-((d[:,1]-d[:,0])/(cell*.055))**2);k=r.random(n);return h.astype('f'),(e*ss(.35,.8,(k[i[:,0]]+k[i[:,1]])*.5)).astype('f')
# --- ткани: рельеф и цвет на уровне 1 мм, более мелкое переплетение добавляет шейдер
def canvas(s,wear=.5,soil=.4,crease=1.,seed=3):
    """Вощёный хлопок, плащёвка, брезент: заломы, светлые потёртости на гребнях, тёмные впадины."""
    c=s.c;cav=c['cav'];big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),7,seed,3);n=uvn(c,(210,230),seed,1);a=uvn(c,(55,60),seed+4);b=uvn(c,(41,47),seed+5);cr=np.exp(-(a/.13)**2)*ss(.1,.9,uvn(c,(13,14),seed+6)+.35);cr2=np.exp(-(b/.10)**2)*ss(.2,1.,uvn(c,(11,16),seed+7)+.3)
    h1,e1=crumple(c,.060,seed+20);h2,e2=crumple(c,.026,seed+21);kk=.5+.5*np.clip(uvn(c,(8,9),seed+22),-1,1);cr=e1*kk;cr2=e2*kk*.7;s.h+=crease*(.0007*h1+.0003*h2)*kk+.00010*n;ridge=np.clip(cav/60,-1.5,1.5);s.mul(1+.060*big+.020*n+wear*(.14*np.clip(ridge,0,1.2)+.10*(cr+cr2)*crease)-soil*(.20*np.clip(-ridge,0,1.2)));s.r+=.06*n-.05*(cr+cr2);return s
def denim(s,fade=.6,seed=5,knee=None):
    c=s.c;cav=c['cav'];n=uvn(c,(900,160),seed,2);w=uvn(c,(160,1100),seed+1,2);slub=uvn(c,(330,22),seed+3);big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),9,seed,3);ridge=np.clip(cav/55,-1.5,1.5)
    s.mul(1+.065*n+.055*w+.055*slub+.06*big+fade*(.26*np.clip(ridge,0,1.3)-.16*np.clip(-ridge,0,1.3)));s.h+=.00008*n+.00006*w
    if knee is not None:
        k=np.clip(knee+.10*big,0,1)*fade;s.col+=(np.array([.62,.66,.72])-s.col)*(k*.42)[:,None]
    return s

def knit(s,gauge=.0052,cable=True,seed=7,rib=None,depth=.0011,yarn=.12):
    """Крупная вязка: петли косичкой, резинка у краёв, ворс. rib - маска резинки."""
    c=s.c;u,v=s.u,s.v;x=u/gauge;i=np.floor(x);fx=x-i-.5;vv=v/(gauge*.78);leg=np.abs(fx);y=(vv+leg*1.15)%1;loop=np.sqrt(np.clip(1-((y-.5)/.5)**2,0,1))*np.sqrt(np.clip(1-((leg-.25)/.25)**2,0,1));n=uvn(c,(330,330),seed,1);big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),11,seed,3)
    h=loop
    if cable:
        P=.066;cx=((u+P/2)%P)-P/2;row=v/.030;tw=np.sin(row*np.pi*2)*.0055;m=ss(.0150,.0120,np.abs(cx));strand=np.maximum(np.sqrt(np.clip(1-((cx-tw)/.0062)**2,0,1))*(1+.35*np.cos(row*2*np.pi)),np.sqrt(np.clip(1-((cx+tw)/.0062)**2,0,1))*(1-.35*np.cos(row*2*np.pi)));h=h*(1-.0*m)+m*(strand*2.6-1.0);groove=np.exp(-((np.abs(cx)-.0150)/.0022)**2);h=h-1.3*groove;s.mul(1-.18*groove)
    if rib is not None:
        rr=(u/.0085)%1;rh=np.sqrt(np.clip(1-((rr-.5)/.34)**2,0,1))*2.4+loop*.6;h=lerp(h,rh,rib);s.mul(1-.22*rib*(np.abs(rr-.5)>.36))
    s.h+=depth*h+.00014*n;s.mul(.82+.20*np.clip(loop,0,1)+yarn*.36*n+.035*big+.10*np.clip(c['cav']/60,-1,1));s.r[:]=.93;s.ao*=.86+.14*np.clip(loop,0,1);return s
def twill(s,seed=9,wear=.25,soil=.25,crease=.6,pitch=None):
    """Рабочая ткань, чинос: тонкая диагональ, мягкие заломы"""
    c=s.c;big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),8,seed,3);n=uvn(c,(360,360),seed,1);a=uvn(c,(48,52),seed+4);cr=np.exp(-(a/.12)**2)*ss(.15,.9,uvn(c,(12,13),seed+6)+.3);r=np.clip(c['cav']/55,-1.4,1.4);h1,e1=crumple(c,.050,seed+20);kk=.5+.5*np.clip(uvn(c,(8,9),seed+22),-1,1);cr=e1*kk*.55;s.h+=.0007*crease*h1*kk+.00006*n;s.mul(1+.045*big+.016*n+wear*(.20*np.clip(r,0,1.2)+.12*cr*crease)-soil*.24*np.clip(-r,0,1.2));return s
def cord(s,pitch=.0032,seed=11):
    """Вельвет"""
    c=s.c;x=(s.u/pitch)%1;h=np.sqrt(np.clip(1-((x-.5)/.42)**2,0,1));n=uvn(c,(160,60),seed,2);big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),9,seed,3);r=np.clip(c['cav']/55,-1.4,1.4);s.h+=.0006*h;s.mul(.74+.30*h+.07*n+.08*big+.16*np.clip(r,0,1)-.14*np.clip(-r,0,1));s.r[:]=.92;return s
def wool(s,seed=13,nap=.08):
    """Пальтовая шерсть: ворс, мягкая неровность"""
    c=s.c;n=uvn(c,(380,230),seed,1);b=uvn(c,(120,90),seed+2,1);big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),7,seed,3);r=np.clip(c['cav']/50,-1.4,1.4);s.h+=.00012*n+.0001*b;s.mul(1+nap*.32*n+.007*b+.022*big+.05*np.clip(r,0,1)-.09*np.clip(-r,0,1));s.r[:]=.94;return s
def nylon(s,seed=15,crinkle=1.,gloss=.42):
    """Плащёвка, дождевик: мятые грани, мягкая волна, полуглянец"""
    c=s.c;h1,e1=crumple(c,.052,seed);h2,e2=crumple(c,.021,seed+1);a=uvn(c,(22,26),seed+2);k=.5+.5*np.clip(uvn(c,(9,8),seed+3),-1,1);big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),7,seed,3);r=np.clip(c['cav']/55,-1.4,1.4);s.h+=crinkle*(.0011*h1*k+.00042*h2*k+.0007*a);s.mul(1+.04*big+.05*(e1+.6*e2)*crinkle*k+.10*np.clip(r,0,1)-.16*np.clip(-r,0,1));s.r[:]=gloss;s.r+=.05*(k-.5);return s
def leather(s,seed=17,wear=.6,grain=1.):
    c=s.c;n=uvn(c,(260,260),seed,3);big=fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),22,seed,3);r=np.clip(c['cav']/70,-1.4,1.4);s.h+=.00012*n*grain;s.mul(1+.10*n+.14*big+wear*(.34*np.clip(r,0,1.2)-.24*np.clip(-r,0,1.2)));s.r+=.07*n-.05*np.clip(r,0,1);return s
def plaid(s,colors,scale=.05,seed=3):
    """Клетка: colors = (фон, полоса, тонкая нить)"""
    u,v=(s.u/scale)%1,(s.v/scale)%1;w=lambda x:ss(.5,.53,x);bg,a,b=(np.asarray(q,'f') for q in colors);m=(w(u)+w(v))*.5;s.col[:]=bg+(a-bg)*m[:,None]
    for x in(u,v):l=edge(((x-.25+.5)%1)-.5,.02,.015);s.mix(l*.6,b)
    return s
