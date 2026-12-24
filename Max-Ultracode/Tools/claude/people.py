"""Фигуры людей: неявная поверхность -> три уровня детализации с весами суставов.

python Tools/claude/people.py [номера фигур] [--view] [--faces]
Поза покоя: руки отведены на 30 градусов, лицо в сторону -Z, метры, ступни на Y=0.
Результат: Textures/ppl_<n>_<lod>.dat (общая папка), ppl_faces.png с --faces.
Формат: int вершин, int треугольников, по 18 float: точка3 нормаль3 uv2 материал свет рука4 нога4, индексы.
рука4 = (вес руки со знаком стороны, предплечье, кисть, голова); нога4 = (левая, правая, голень, стопа 0-1 и носок 1-2).
Материалы: 0 кожа лица, 1 кожа рук, 2 волосы, 3 верх, 4 низ, 5 обувь, 6 сумка, 7 платок, 8 жилет, 9 каска, 10 трость, 11 колготки, 12 кепка.
"""
# Тяжёлый расчёт идёт через общую очередь компьютера, правило координатора от 22 декабря.
import os as _os,sys as _sys,subprocess as _sub
if __name__=='__main__' and not _os.environ.get('ETS2_GPU_HELD'):
    _q=next(str(p/'Coordinator'/'gpu.py') for p in __import__('pathlib').Path(__file__).resolve().parents if (p/'Coordinator'/'gpu.py').exists())
    _sys.exit(_sub.call([_sys.executable,_q,'Kammweg','cpu','--ram','12','--',_sys.executable,*_sys.argv]))
import sys,struct,os
from pathlib import Path
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'Tools/pylib'))
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import map_coordinates,gaussian_filter
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes
from fast_simplification import simplify
from embreex import rtcore_scene,mesh_construction
OUT=root/'Source/Textures'
SH=np.array([.164,1.412,.012]);AB=np.radians(30);AD=np.array([np.sin(AB),-np.cos(AB),0.])
UP,FO=.30,.262
EYE=np.array([0,1.652,-.022]);NK=np.array([0,-.16,.02])
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def smin(a,b,k):
    h=np.maximum(k-np.abs(a-b),0)/k;return np.minimum(a,b)-h*h*k*.25
def smax(a,b,k):return -smin(-a,-b,k)
_r=np.random.default_rng(11);_lat=gaussian_filter(_r.standard_normal((48,48,48)),.75,mode='wrap').astype('f');_lat/=_lat.std()
def noise(P,f,seed=0):
    q=np.stack([np.asarray(P[i]*f[i]+seed*7.31+i*3.7,dtype='f') for i in range(3)])
    s=q.shape[1:];return map_coordinates(_lat,q.reshape(3,-1),order=1,mode='grid-wrap').reshape(s)
def ridge(n):return 1-np.minimum(np.abs(n)*1.35,1.6)          # острые гребни складок
class Grid:
    def __init__(s,lo,hi,dx):
        s.dx=dx;s.lo=np.array(lo,float);ax=[np.arange(a,b,dx,dtype='f') for a,b in zip(lo,hi)]
        s.P=np.meshgrid(*ax,indexing='ij')
def ell(P,c,r,rot=0.):
    x,y,z=(P[i]-c[i] for i in range(3))
    if rot:
        co,si=np.cos(rot),np.sin(rot);y,z=y*co+z*si,z*co-y*si
    k0=np.sqrt((x/r[0])**2+(y/r[1])**2+(z/r[2])**2);k1=np.sqrt((x/r[0]**2)**2+(y/r[1]**2)**2+(z/r[2]**2)**2)
    return k0*(k0-1)/np.maximum(k1,1e-5)
def cone(P,a,b,ra,rb):
    a=np.asarray(a,float);b=np.asarray(b,float);d=b-a
    t=np.clip(sum((P[i]-a[i])*d[i] for i in range(3))/(d@d),0,1)
    return np.sqrt(sum((P[i]-a[i]-t*d[i])**2 for i in range(3)))-(ra+(rb-ra)*t)
def chain(P,pts,k=.02):
    d=None
    for (a,ra),(b,rb) in zip(pts,pts[1:]):
        c=cone(P,a,b,ra,rb);d=c if d is None else smin(d,c,k)
    return d
def box(P,c,h,r,rx=0.,ry=0.):
    x,y,z=(P[i]-c[i] for i in range(3))
    if rx:co,si=np.cos(rx),np.sin(rx);y,z=y*co+z*si,z*co-y*si
    if ry:co,si=np.cos(ry),np.sin(ry);x,z=x*co+z*si,z*co-x*si
    q=[np.abs(v)-hh+r for v,hh in zip((x,y,z),h)]
    return np.sqrt(sum(np.maximum(v,0)**2 for v in q))+np.minimum(np.maximum(np.maximum(q[0],q[1]),q[2]),0)-r
def loft(P,rows,power=2.25):
    t=np.array(rows,float);t=t[np.argsort(t[:,0])];y=np.clip(P[1],t[0,0],t[-1,0])
    w,f,b=(PchipInterpolator(t[:,0],t[:,i])(y).astype('f') for i in (1,2,3))
    c=(f+b)*.5;d=(b-f)*.5
    v=(np.abs(P[0]/w)**power+np.abs((P[2]-c)/d)**power)**(1/power)
    r=np.hypot(P[0],P[2]-c);return np.where(v>1e-3,r*(1-1/np.maximum(v,1e-3)),-np.minimum(w,d))
def armt(p,side):
    return (p[...,0]*side-SH[0])*AD[0]+(p[...,1]-SH[1])*AD[1]
def hollow(d,cut,depth,wall=.012):
    """cut<0 внутри; полый край одежды."""
    return np.maximum(smax(d,cut,.007),-np.maximum(d+wall,-cut-depth))

# --- фигуры -------------------------------------------------------------------------------
M=[(.86,.187,-.122,.128),(.95,.186,-.124,.132),(1.05,.176,-.124,.114),(1.15,.179,-.128,.112),(1.28,.193,-.134,.124),(1.37,.186,-.124,.126),(1.43,.15,-.098,.112),(1.475,.092,-.062,.086),(1.5,.074,-.05,.078)]
W=[(.55,.215,-.15,.165),(.70,.203,-.142,.158),(.86,.187,-.122,.139),(.95,.176,-.114,.13),(1.05,.151,-.106,.103),(1.10,.147,-.108,.098),(1.18,.157,-.126,.102),(1.265,.168,-.147,.108),(1.35,.163,-.122,.112),(1.42,.135,-.088,.1),(1.465,.083,-.056,.079),(1.5,.066,-.045,.07)]
def girth(rows,k,belly=0):
    return [(y,w*k,f*k-belly*np.exp(-((y-1.05)/.13)**2),b*k) for y,w,f,b in rows]
FIG=[
 dict(name='Mann',torso=M,hem=.845,sleeve=(.075,.06,.057,.046),collar='stand',legs='jeans',face=0,hair='wavy',wr=1.,boot='boot'),
 dict(name='Mantel',torso=W,hem=.60,sleeve=(.064,.05,.047,.041),collar='scarf',legs='slim',face=1,hair='bun',wr=.8,bag='cross',boot='boot',fem=1),
 dict(name='Alter',torso=girth(M,1.03,.03),hem=.83,sleeve=(.074,.06,.058,.049),collar='fold',legs='cord',face=2,hair='cap',wr=1.1,cane=1,stoop=1,boot='shoe'),
 dict(name='Rock',torso=girth(W,.985),hem=.875,sleeve=(.058,.047,.043,.036),collar='none',legs='skirt',face=4,hair='bob',wr=.7,boot='pump',fem=1),
 dict(name='Schueler',torso=girth(M,.93),hem=.875,sleeve=(.07,.057,.055,.043),collar='hood',legs='slim',face=3,hair='curls',wr=1.2,bag='ruck',boot='sneaker'),
 dict(name='Arbeiter',torso=girth(M,1.05,.012),hem=.86,sleeve=(.077,.063,.06,.047),collar='stand',legs='cargo',face=5,hair='helmet',wr=1.,vest=1,boot='boot'),
 dict(name='Arbeiter2',torso=girth(M,.97),hem=.87,sleeve=(.073,.06,.057,.045),collar='stand',legs='cargo',face=6,hair='helmet',wr=1.1,vest=1,boot='boot'),
 dict(name='Arbeiter3',torso=girth(M,1.1,.03),hem=.85,sleeve=(.08,.065,.061,.048),collar='fold',legs='cargo',face=2,hair='helmet',wr=.9,vest=1,boot='boot'),
]
def folds(P,f):
    """Смещение одежды: сборки у локтя, подмышки, пояса, вытянутые заломы от плеча."""
    w=f['wr'];x=np.abs(P[0]);t=(x-SH[0])*AD[0]+(P[1]-SH[1])*AD[1];u=(x-SH[0])*AD[1]*-1+(P[1]-SH[1])*AD[0]
    s=np.sign(P[0]);A=(u+s*.31,t+.045*np.sin(18*u+s)+P[2]*.32,P[2]+s*.2)
    arm=ss(-.02,.05,t)*ss(.0,.03,x-.17)
    n=ridge(noise((A[0],A[1]+.012*noise(A,(16,9,16),7),A[2]),(17,25,19),1))+.5*noise(A,(27,44,29),2)
    ea=.32+1.*np.exp(-((t-UP)/.075)**2)+.75*np.exp(-((t-.53)/.05)**2)+.5*np.exp(-((t-.05)/.06)**2)
    y=P[1];B=(P[0]+.4*(y-1.2)*s,y+.55*x-.15*P[2],P[2])
    m=ridge(noise(B,(6.5,15,7),3))+.35*noise(B,(16,34,16),4)
    eb=.42+.8*np.exp(-((y-1.03)/.07)**2)+.75*np.exp(-((y-1.27)/.07)**2-((x-.17)/.05)**2)+.35*np.exp(-((y-.9)/.05)**2)
    C=(P[0]*1.,y*1.,P[2]);v=noise(C,(13,3.2,13),6)*ss(1.0,.7,y)*.8     # вертикальные фалды ниже пояса
    return w*(.0092*n*ea*arm+(1-arm)*(.0092*m*eb*ss(.72,.95,y)+.0062*v))
def top(f):
    g=Grid((-.60,f['hem']-.03,-.23),(.60,1.60,.25),.0048);P=g.P;R=[r for r in f['torso'] if r[0]>=f['hem']-.12]
    T=loft(P,R);T=np.maximum(T,P[1]-1.497)
    fem=f.get('fem',0);sx=SH[0]-.010*fem
    ax=np.abs(P[0]);Q=(ax,P[1],P[2])
    T=smin(T,cone(Q,(.04,1.472,.024),(sx-.02,1.412,.012),.044,.050),.05)          # трапеция и ключица
    if fem:T=smin(T,ell(Q,(.066,1.262,-.088),(.058,.056,.05)),.05)
    else:T=smin(T,ell(Q,(.075,1.315,-.075),(.075,.06,.05)),.05)
    T=smin(T,ell(Q,(.09,1.33,.07),(.07,.09,.045)),.05)
    g.T=T
    r=f['sleeve'];S=np.array([sx,SH[1],SH[2]]);E=SH+AD*UP+(0,0,.004);H=E+AD*FO
    arm=chain(Q,[(S,r[0]*.87),(S+AD*.12,r[0]*.90),(E,r[1]*1.05)],.006);arm=smin(arm,chain(Q,[(E,r[1]),(E+AD*.09,r[2]*1.06),(H+AD*.02,r[3])],.006),.008)
    g.A=arm
    d=smin(T,arm,.05)-folds(P,f)
    t=(ax-SH[0])*AD[0]+(P[1]-SH[1])*AD[1]
    kn=f['collar']=='none'
    band=.004*np.exp(-((t-.535)/.016)**4)*(ax>.3);d=d+band*(1 if not kn else .6)    # манжета
    if f['hem']>.8:d=d+.004*np.exp(-((P[1]-f['hem']-.02)/.024)**4)
    # карманы: накладка и клапан
    if not kn:
        c=(.112,1.0,0) if f['hem']>.7 else (.118,.93,0)
        pm=ss(.066,.058,np.abs(ax-c[0]))*ss(.075,.067,np.abs(P[1]-c[1]))*(P[2]<0)
        fl=ss(.07,.062,np.abs(ax-c[0]))*ss(.026,.02,np.abs(P[1]-c[1]-.058))*(P[2]<0)
        d=d-.0035*pm-.0035*fl
    # планка застёжки
    d=d-.003*ss(.026,.02,np.abs(P[0]))*(P[2]<0)*ss(1.5,1.47,P[1])
    d=hollow(d,f['hem']+.004*noise(P,(7,1,7),9)-P[1],.05)
    d=hollow(d,np.where(ax>.25,t-.553,-1.),.03,.011)
    # воротник
    th=np.arctan2(P[0],-(P[2]-.014));yc=P[1]-.32*(P[2]-.014)*1.
    rr=np.hypot(P[0]/1.,(P[2]-.014)/1.12);k=f['collar']
    if k in('stand','fold','hood'):
        hi=1.548 if k=='stand' else 1.525
        R0=.074+.12*(P[1]-1.47)+.006*np.sin(3*th+1)*0
        q=np.maximum(np.abs(rr-R0)-.0065,np.maximum(1.445-yc,yc-hi-.0*th))
        gap=(.30+3.6*np.maximum(P[1]-1.47,0))-np.abs(th)
        q=smax(q,gap*rr,.008);d=smin(d,q-.002,.014)
        if k=='fold':
            R1=.087+.62*np.maximum(1.522-yc,0)
            q=np.maximum(np.abs(rr-R1)-.005,np.maximum(1.468-.045*np.exp(-(th/.5)**2)-yc,yc-1.527));q=smax(q,(.12+4.6*np.maximum(P[1]-1.44,0)-np.abs(th))*rr,.008)
            d=smin(d,q-.002,.007)
    if k=='hood':
        nh=.006*ridge(noise(P,(14,22,14),12))
        q=np.minimum(cone(Q,(0,1.452,.118),(.088,1.478,.05),.040,.030),cone(Q,(.088,1.478,.05),(.05,1.44,-.075),.030,.013))
        d=smin(d,q-nh,.02);d=smin(d,ell(P,(0,1.41,.135),(.085,.075,.034)),.04)
    if k=='none':
        q=np.maximum(np.abs(rr-.072)-.006,np.maximum(1.45-yc,yc-1.492-.0));d=smin(d,q-.002,.01)
    g.d=d;return g
def scarf(f):
    g=Grid((-.17,1.37,-.17),(.17,1.60,.17),.0036);P=g.P;Q=(np.abs(P[0]),P[1],P[2])
    yc=P[1]-.25*P[2];th=np.arctan2(P[0],-P[2]);r=np.hypot(P[0],P[2]-.012)
    n=.006*ridge(noise((th*.09,yc+.013*np.sin(2*th),r),(9,48,12),5))
    a=np.hypot(r-.083,(yc-1.488)*.92)-.028;b=np.hypot(r-.074,(yc-1.522)*1.)-.021
    d=smin(a,b,.012);d=smin(d,cone(P,(.012,1.47,-.105),(.03,1.385,-.142),.026,.021),.014)-n
    g.d=np.maximum(d,-(r-.05));return g
def trousers(f):
    k=f['legs'];g=Grid((-.21,.03,-.19),(.21,1.06,.21),.0048);P=g.P;ax=np.abs(P[0]);Q=(ax,P[1],P[2])
    fem=f.get('fem',0);a=dict(jeans=(.086,.077,.061,.062,.057),slim=(.08,.071,.052,.053,.043),cord=(.087,.079,.066,.066,.064),cargo=(.089,.083,.068,.068,.066),skirt=(.072,.062,.047,.05,.031))[k]
    L=chain(Q,[((.085,.92,.006),a[0]),((.089,.80,-.002),a[0]*.97),((.09,.68,-.004),a[1]),((.09,.507,-.002),a[2]),((.091,.36,.014),a[3]),((.092,.085,.012),a[4])],.006)
    if k in('slim','skirt'):L=smin(L,ell(Q,(.09,.36,.032),(.042,.10,.037)),.03)
    if k!='skirt':L=smin(L,ell(Q,(.09,.51,-.03),(.045,.055,.035)),.03)
    pel=smin(ell(P,(0,.935,.012),(.162,.12,.108)),ell(Q,(.066,.905,.055),(.075,.085,.07)),.05)
    d=smin(L,pel,.035);d=np.where(P[1]<.8,L,d)
    y=P[1];s=np.sign(P[0]);w=f['wr']
    if k!='skirt':
        A=(P[0]+s*.2,y+.045*np.sin(20*P[0])+.38*P[2],P[2]);n=ridge(noise((A[0],A[1]+.014*noise(A,(15,8,15),27),A[2]),(17,21,17),21))+.5*noise(A,(27,42,27),22)
        e=.28+1.*np.exp(-((y-.50)/.065)**2)+1.25*np.exp(-((y-.14)/.055)**2)+.6*np.exp(-((y-.83)/.06)**2)
        d=d-.0086*n*e*w
        d=d-.0016*np.exp(-((P[2]-.0)/.006)**2)*(ax>.1)
        if k=='cargo':d=d-.009*ss(.075,.066,np.abs(y-.62))*ss(.065,.055,np.abs(P[2]-.005))*(ax>.12)-.004*ss(.024,.018,np.abs(y-.675))*(ax>.12)
        d=hollow(d,.062-.10*np.maximum(P[2],0)*0-y+.02*ss(0,-.06,P[2]),.05,.013)
    else:d=np.maximum(d,.06-y)
    R=[q for q in f['torso'] if q[0]>=f['hem']-.12];T=loft(P,R)
    d=np.maximum(d,np.where(y>f['hem']+.012,T+.016,-1.));d=np.maximum(d,y-f['hem']-(.055 if f['hem']>.8 else .075))
    if k=='skirt':d=np.maximum(d,y-.645)
    g.d=d;return g
def skirt(f):
    g=Grid((-.27,.53,-.25),(.27,1.03,.26),.0045);P=g.P
    d=loft(P,[(.53,.212,-.158,.172),(.62,.204,-.15,.165),(.78,.188,-.132,.152),(.9,.160,-.100,.120),(1.03,.130,-.085,.09)],2.1);d=np.maximum(d,P[1]-.925)
    th=np.arctan2(P[0],P[2]);d=d-.0105*ss(.93,.60,P[1])*(np.sin(13*th+.8*np.sin(3*th))+.4*np.sin(29*th+2))*.75
    g.d=hollow(d,.565-P[1],.16,.011);return g
def foot(f):
    k=f['boot'];top=dict(boot=.175,shoe=.105,sneaker=.105,pump=.075)[k];s=.9 if f.get('fem') else 1.
    g=Grid((.02,-.012,-.21),(.17,top+.02,.10),.0032);x,y,z=(g.P[0]-.094)/s,g.P[1]/s,g.P[2]/s;x=x+.10*z;P=(x,y,z);d=ell(P,(0,.044,.036),(.034,.045,.04))
    d=smin(d,cone(P,(0,.064,.008),(0,.040,-.088),.037,.034),.03);d=smin(d,ell(P,(-.002,.034,-.108),(.043,.030,.056)),.03)
    if k!='pump':d=smin(d,cone(P,(0,top,.018),(0,.07,.012),.046 if k=='boot' else .041,.038),.03);d=np.maximum(d,y-top)
    else:d=smax(d,-ell(P,(0,.085,.002),(.027,.045,.06)),.006);d=smin(d,cone(P,(0,.12,.014),(0,.05,.018),.029,.03),.01)
    q=(x,0*y,z);fp=chain(q,[((0,0,.036),.037),((.003,0,-.03),.033),((-.002,0,-.09),.043),((-.004,0,-.130),.036)],.03)
    so=.026 if k!='pump' else .014
    sole=np.maximum(fp-.003,np.maximum(y-so-.012*ss(-.02,.05,z),.0015+.016*ss(-.13,-.19,z)-y))
    sole=np.maximum(sole,-np.maximum(.012-(y-0*y)*1.,np.abs(z+.006)-.026)) if k=='boot' else sole
    d=np.maximum(d,fp-.002);d=np.maximum(d,.008-y);d=d-.0012*ridge(noise(P,(20,46,46),31))*ss(-.03,-.09,z)*0-.0015*noise(P,(25,40,40),32)
    lace=(k!='pump')*.0028*np.maximum(np.sin((z-y)*330),0)*ss(.021,.016,np.abs(x))*ss(-.115,-.09,z)*(z<.0)
    g.d=np.minimum(smin(d-lace,sole,.003),9.)*s;return g
def hand(f,grip=False):
    g=Grid((-.055,-.21,-.085),(.055,.05,.06),.0024);P=g.P;s=.92 if f.get('fem') else 1.02;Q=tuple(v/s for v in P)
    d=box(Q,(0,-.05,.0),(.0145,.047,.04),.0135);d=smin(d,cone(Q,(0,.045,.0),(0,-.02,0),.024,.022),.03)
    d=smin(d,ell(Q,(-.006,-.032,-.028),(.014,.03,.018)),.015)
    for i,(z,ln) in enumerate([(-.029,.94),(-.0095,1.05),(.0095,1.),(.028,.8)]):
        p=np.array([.0,-.09+.004*abs(i-1.3),z]);a=(.34+.10*i) if not grip else .95;r=.0092-.0006*i;pts=[(p+(0,.012,0),r)]
        for l in(.042,.027,.021):
            p=p+np.array([-np.sin(a)*l*ln,-np.cos(a)*l*ln,-.0015*(1.5-i)]);r*=.93;pts.append((p.copy(),r));a+=.46 if not grip else 1.05
        d=smin(d,chain(Q,pts,.003),.007)
    d=smin(d,chain(Q,[((-.004,-.018,-.026),.013),((-.012,-.052,-.05),.0115),((-.017,-.082,-.054),.0098),((-.022,-.103,-.05),.0082)],.004),.013)
    g.d=d*s;return g
def headgrid(dx,lo=(-.13,-.24,-.165),hi=(.13,.2,.17)):return Grid(lo,hi,dx)
def skull(P):return smin(ell(P,(0,.037,.012),(.0745,.08,.097)),ell(P,(0,.03,-.03),(.066,.075,.06)),.04)
def head(f):
    fem=f.get('fem',0);g=headgrid(.0026);P=g.P;Q=(np.abs(P[0]),P[1],P[2]);j=.92 if fem else 1.
    d=skull(P);d=smin(d,ell(P,(0,-.034,-.036),(.060*j,.083,.056)),.03)
    d=smin(d,cone(Q,(.047*j,-.06,-.0),(.014,-.099,-.07),.016,.014),.03);d=smin(d,ell(P,(0,-.103,-.076),(.02*j,.014,.0165)),.02)
    d=smin(d,ell(Q,(.044,-.024,-.062),(.02,.014,.018)),.022)
    d=smin(d,cone(Q,(.012,.0195,-.089),(.045,.018,-.071),.0085 if not fem else .006,.008),.016)
    d=smax(d,-ell(Q,(.032,.0,-.0945),(.018,.0105,.0125)),.012)
    d=smin(d,ell(Q,(.0315,-.001,-.0725),(.0125,.0115,.0122)),.003)
    d=smin(d,cone(P,(0,.008,-.088),(0,-.035,-.109 if not fem else -.106),.0055,.0088*j),.013);d=smin(d,ell(Q,(.0115*j,-.0395,-.0985),(.0072,.0068,.0105)),.006)
    d=smin(d,ell(P,(0,-.0635,-.0925),(.024,.0055,.009)),.007);d=smin(d,ell(P,(0,-.0745,-.091),(.02,.0065,.009)),.007)
    d=d+.0032*np.exp(-((P[1]+.0688)/.0022)**2-(P[0]/.022)**4)*(P[2]<-.06)
    d=d+.002*np.exp(-((P[1]+.086)/.005)**2-(P[0]/.02)**2)*(P[2]<-.06)
    # ухо с завитком
    e=ell(Q,(.0775,-.018,.016),(.0085,.031,.0185),.18);e=smax(e,-ell(Q,(.0862,-.014,.013),(.006,.019,.0105),.18),.004);d=smin(d,e,.006)
    n=.052 if not fem else .043
    d=smin(d,cone(P,(0,-.07,.022),(0,-.23,.036),n,n*1.06),.03)
    if not fem:d=smin(d,ell(P,(0,-.135,-.028),(.011,.016,.012)),.02)
    d=smin(d,cone(Q,(.05,-.05,.026),(.012,-.215,-.022),.011,.009),.02)
    g.d=d;g.org=EYE;return g
def hair(f):
    k=f['hair'];g=headgrid(.003,(-.14,-.19,-.16),(.14,.21,.18));P=g.P;Q=(np.abs(P[0]),P[1],P[2]);z,y=P[2],P[1]
    thick=dict(wavy=.023,bun=.012,cap=.010,bob=.019,curls=.019,helmet=.008)[k]
    low=dict(wavy=-.075,bun=-.05,cap=-.062,bob=-.135,curls=-.06,helmet=-.06)[k]
    d=skull(P)-thick
    if k=='bob':
        d=smin(d,smin(cone(Q,(.062,.03,.015),(.066,-.11,.0),.03,.026),cone(Q,(.035,-.02,.075),(.035,-.115,.062),.05,.04),.04),.03)
        d=np.maximum(d,np.where(y<.075,.0655-np.hypot(P[0],(P[2]+.03)*.82)-.6*np.maximum(y-.03,0),-1.)*(z<.02))
    if k=='wavy':d=smin(d,ell(Q,(.066,-.005,.03),(.028,.05,.045)),.03)
    line=np.interp(z,[-.12,-.085,-.06,-.035,-.012,.0,.032,.045,.2],[.062,.058,.042,.018,-.026,-.030,-.012 if k not in('bob',) else low,low,low]).astype('f')
    if k=='bob':line=np.interp(z,[-.12,-.09,-.07,-.05,-.035,.2],[.07,.062,.03,-.01,low,low]).astype('f')
    line=line+(.011*noise((P[0],0*y,z),(38,1,38),44)+.005*noise((P[0],0*y,z),(95,1,95),45))*(1. if k!='bob' else .5)
    line=line-.012*np.exp(-((P[0]-.02)/.03)**2)*(z<-.05)*(k in('wavy','bob'))
    th=np.arctan2(P[0],-z);fl=dict(curls=(42,42,42),wavy=(38,19,38)).get(k,(52,9,52))
    st=ridge(noise((P[0],y+.25*z,z),fl,41))*(.0105 if k in('curls','wavy') else .0042)+.0016*noise(P,(70,20,70),43)
    if k=='bob':d=smax(d,line-y,.012)-st
    else:
        tp=ss(-.004,.042,y-line);d=d+(thick+.006)*(1-tp)-st*tp
    if k=='bun':
        b=ell(P,(0,.122,.052),(.041,.035,.041));tw=.004*np.sin(6*np.arctan2(P[0],z-.052)+60*(y-.12));d=smin(d,b-tw,.012)
        d=smin(d,ell(Q,(.072,-.018,-.026),(.006,.032,.009)),.012)
    g.d=d;g.org=EYE;return g
def hat(f):
    g=headgrid(.003,(-.15,-.03,-.25),(.15,.2,.19));P=g.P;x,y,z=P;Q=(np.abs(x),y,z)
    if f['hair']=='cap':
        yy=y-.22*(z)*-1*.6;P2=(x,yy,z)
        c=ell(P2,(0,.058,.002),(.1,.062,.123));c=smin(c,ell(P2,(0,.075,-.05),(.082,.035,.07)),.04)-.002*noise(P,(16,16,16),51)
        c=np.maximum(c,.046-yy);c=np.maximum(c,-np.maximum(skull(P)-.006,yy-.06))
        br=np.maximum(np.abs(yy-.047+.35*np.maximum(-z-.09,0)+3.0*x*x)-.0045,np.hypot(x/.082,(z+.075)/.088)*.08-.08);br=np.maximum(br,z+.05)
        d=smin(c,br-.001,.006)
    else:
        yy=y+.10*z;P2=(x,yy,z)
        c=ell(P2,(0,.05,.004),(.108,.098,.132));c=np.maximum(c,.045-yy)
        c=np.maximum(c,-ell(P2,(0,.042,.004),(.101,.09,.125)))
        rib=np.maximum(np.abs(x)-.016,0);c=smin(c,np.maximum(ell(P2,(0,.054,.004),(.12,.101,.135)),np.abs(np.abs(x)-.0)-.013),.006)
        c=smin(c,np.maximum(ell(P2,(0,.053,.004),(.12,.098,.134)),np.abs(np.abs(x)-.042)-.005),.004);c=np.maximum(c,.046-yy);c=np.maximum(c,-ell(P2,(0,.042,.004),(.099,.09,.123)))
        br=np.maximum(np.abs(yy-.047+.25*np.maximum(-z-.12,0)+1.1*x*x*(z<0))-.003,np.maximum(np.hypot(x/.114,(z-.0+.0)/np.where(z<0,.178,.14))*.12-.12,-(np.hypot(x/.1,z/.122)-1)*.1))
        d=smin(c,br-.001,.005)
        for a,b in(((.099,.05,-.012),(.074,-.05,-.018)),((.099,.05,.03),(.074,-.05,-.018)),((.074,-.05,-.018),(.02,-.119,-.066)),((.02,-.119,-.066),(0,-.121,-.07))):
            d=np.minimum(d,cone(Q,a,b,.0042,.0042))
    g.d=d;g.org=EYE;return g
def vest(f,t):
    g=Grid((-.60,f['hem']-.03,-.23),(.60,1.60,.25),.0048);P=g.P;ax=np.abs(P[0]);B=smin(t.T,t.A,.05);d=B-.012-.6*folds(P,f)
    d=np.maximum(d,-(B+.001))
    d=smax(d,ax-.163-.09*ss(1.33,1.14,P[1]),.008)                                 # пройма
    d=smax(d,-(P[1]-.885),.006)
    d=smax(d,P[1]-1.49,.006)
    v=np.where(P[2]<0,.003+.42*np.maximum(P[1]-1.29,0),.0)-ax;d=np.maximum(d,np.where(P[2]<0,v,-1.));d=np.maximum(d,.083-np.hypot(P[0],P[2]-.014))
    g.d=d;return g
def ruck(f):
    g=Grid((-.19,.94,.06),(.19,1.48,.36),.0048);P=g.P;Q=(np.abs(P[0]),P[1],P[2])
    d=box(P,(0,1.215,.195),(.142,.215,.075),.05,-.05);d=smin(d,box(P,(0,1.135,.272),(.108,.105,.035),.03,-.05),.012)
    d=smin(d,box(Q,(.143,1.12,.19),(.022,.075,.045),.018),.012)-.003*ridge(noise(P,(9,11,9),61))
    d=smin(d,cone(Q,(0,1.445,.13),(.03,1.425,.135),.007,.007),.004);g.d=d;return g
def satchel(f):
    g=Grid((.13,.78,-.17),(.30,1.08,.19),.0042);P=g.P
    d=box(P,(.222,.915,.012),(.036,.098,.135),.026)-.0025*ridge(noise(P,(9,12,9),62))
    d=smin(d,box(P,(.253,.95,.012),(.012,.066,.137),.01),.006);g.d=d;return g
def cane():
    g=Grid((-.03,-.02,-.10),(.03,.92,.06),.0032);P=g.P;d=cone(P,(0,.86,0),(0,.02,0),.0105,.0085);d=np.minimum(d,cone(P,(0,.03,0),(0,.0,0),.013,.014))
    g.d=smin(d,chain(P,[((0,.86,0),.0115),((0,.888,-.012),.0125),((0,.894,-.05),.0125),((0,.882,-.082),.0115)],.004),.006);return g
def mesh(g,org=None):
    d=gaussian_filter(np.pad(g.d.astype('f'),1,constant_values=.05),.7);v,t,n,_=marching_cubes(d,0,allow_degenerate=False)
    G=[np.gradient(d,axis=i) for i in range(3)];n=np.stack([map_coordinates(a,v.T,order=1) for a in G],1);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9
    p=(v-1)*g.dx+g.lo
    if hasattr(g,'org'):p=(p-NK)*1.045+NK+g.org                                       # голова чуть крупнее сетки
    a=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]])
    if (a*n[t[:,0]]).sum()<0:t=t[:,[0,2,1]]
    return p,t.astype('i4'),n
def ribbon(pts,nor,w,th=.004):
    pts=np.array(pts);nor=np.array(nor);tg=np.gradient(pts,axis=0);tg/=np.linalg.norm(tg,axis=1,keepdims=True);sd=np.cross(tg,nor);sd/=np.linalg.norm(sd,axis=1,keepdims=True)
    v=[];n=[];t=[];m=len(pts)
    for a,b in((-1,0),(-.9,1),(.9,1),(1,0)):v.append(pts+sd*a*w/2+nor*th*b);n.append(nor*max(b,.3)+sd*a*(1-b))
    v=np.concatenate(v);n=np.concatenate(n);n/=np.linalg.norm(n,axis=1,keepdims=True)
    for j in range(3):
        for i in range(m-1):
            a,b,c,d=j*m+i,j*m+i+1,(j+1)*m+i+1,(j+1)*m+i;t+=[(a,b,c),(a,c,d)]
    t=np.array(t,'i4');x=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]])
    if (x*n[t[:,0]]).sum()<0:t=t[:,[0,2,1]]
    return v,t,n
def strap(g,c,a,b,ang,w,off=.005,field=None):
    """Лента по поверхности туловища в плоскости (a,b) через c."""
    d=g.T if field is None else field;c=np.array(c);r=np.linspace(0,.42,190);pts=[];nn=[];a=np.array(a)/np.linalg.norm(a);b=np.array(b)-0.;b=b-a*(a@b);b/=np.linalg.norm(b)
    for q in ang:
        u=a*np.cos(q)+b*np.sin(q);P=c+r[:,None]*u;f=map_coordinates(d,((P-g.lo)/g.dx).T,order=1,mode='nearest');i=np.argmax(f>0) or 189
        pts.append(c+u*(r[i]+off));nn.append(u)
    pts=np.array(pts)
    for _ in range(3):pts[1:-1]=(pts[:-2]+2*pts[1:-1]+pts[2:])/4
    return ribbon(pts,nn,w)
# --- веса ---------------------------------------------------------------------------------
def W_top(p,g):
    s=np.sign(p[:,0]);t=armt(p,s);q=((p-g.lo)/g.dx).T;dt=map_coordinates(g.T,q,order=1,mode='nearest');da=map_coordinates(g.A,q,order=1,mode='nearest')
    w=ss(-.05,.095,t)*ss(-.02,.03,dt-da);w=w*(np.abs(p[:,0])>.08);A=np.zeros((len(p),4));A[:,0]=w*s;A[:,1]=ss(UP-.05,UP+.05,t);A[:,3]=.55*ss(1.485,1.56,p[:,1])
    return A,W_leg(p,.93,False)
def W_leg(p,k=1.,knee=True):
    L=np.zeros((len(p),4));y=p[:,1];w=ss(.985,.80,y)*k if knee else ss(.95,.66,y)*k;r=.02 if knee else .13;l=ss(-r,r,p[:,0]);L[:,1]=w*l;L[:,0]=w*(1-l)
    if knee:L[:,2]=ss(.565,.445,y)
    return L
def W_foot(p):
    L=np.zeros((len(p),4));l=p[:,0]>0;L[:,1]=l;L[:,0]=~l;L[:,2]=1;L[:,3]=ss(.125,.085,p[:,1])*(1+ss(-.075,-.125,p[:,2])*(p[:,1]<.085));return L
def zero(p):return np.zeros((len(p),4))
def build(i,view=False):
    f=FIG[i];parts=[]
    def add(m,mat,share,wf,uv=None):parts.append((*m,mat,share,wf,uv))
    t=top(f);add(mesh(t),3,1.,lambda p:W_top(p,t))
    if f.get('vest'):v=vest(f,t);add(mesh(v),8,.55,lambda p:W_top(p,t))
    if f['collar']=='scarf':add(mesh(scarf(f)),7,1.3,lambda p:(np.c_[zero(p)[:,:3],.35*ss(1.48,1.55,p[:,1])],zero(p)))
    add(mesh(trousers(f)),11 if f['legs']=='skirt' else 4,.8 if f['hem']>.7 else .55,lambda p:(zero(p),W_leg(p)))
    if f['legs']=='skirt':add(mesh(skirt(f)),4,.8,lambda p:(zero(p),W_leg(p,.93,False)))
    p,q,n=mesh(foot(f));
    for s in(1,-1):add((p*(s,1,1),q if s>0 else q[:,[0,2,1]],n*(s,1,1)),5,1.7,lambda p:(zero(p),W_foot(p)))
    ca,sa=np.cos(AB),np.sin(AB);Rz=np.array([[ca,-sa,0],[sa,ca,0],[0,0,1]]);wr=SH+AD*(UP+FO)+(0,0,.004)
    for s in(1,-1):
        p,q,n=mesh(hand(f,bool(f.get('cane')) and s>0));p=p@Rz.T+wr;n=n@Rz.T
        def wh(p,s=s):
            A=zero(p);A[:,0]=s;A[:,1]=1;A[:,2]=ss(UP+FO-.015,UP+FO+.02,armt(p,s));return A,zero(p)
        add((p*(s,1,1),q if s>0 else q[:,[0,2,1]],n*(s,1,1)),1,2.6,wh)
    def wd(p):A=zero(p);A[:,3]=ss(1.455,1.545,p[:,1]);return A,zero(p)
    cell=f['face'];org=np.array([(cell%4)/4,(cell//4)/2])
    def fuv(p):
        r=(p-EYE-NK)/1.045+NK;return org+np.c_[np.clip(r[:,0]/.26+.5,.01,.99)/4,np.clip(.5-r[:,1]/.26,.01,.99)/2]
    add(mesh(head(f)),0,4.2,wd,fuv);add(mesh(hair(f)),2,3.4,wd)
    if f['hair'] in('cap','helmet'):add(mesh(hat(f)),12 if f['hair']=='cap' else 9,1.8,wd)
    def wb(p):return zero(p),zero(p)
    def wt(p):A=zero(p);return A,W_leg(p,.35,False)
    if f.get('bag')=='ruck':
        add(mesh(ruck(f)),6,.7,wb)
        for s in(1,-1):add(strap(t,(.105*s,1.27,.02),(0,0,1),(.0,1,0),np.linspace(.35,4.0,34),.042,.014),6,0,lambda p:(zero(p),zero(p)))
    if f.get('bag')=='cross':
        add(mesh(satchel(f)),6,1.,wt)
        c=np.array([.03,1.2,.0]);add(strap(t,c,np.array([-.115,1.47,.02])-c,(0,0,1),np.linspace(-2.75,2.75,60),.03,.013),6,0,wt)
    if f.get('cane'):add(mesh(cane()),10,1.3,wb)
    # общий бюджет пропорционален площади и важности
    area=[np.linalg.norm(np.cross(p[q[:,1]]-p[q[:,0]],p[q[:,2]]-p[q[:,0]]),axis=1).sum()/2 for p,q,*_ in parts];imp=np.array([a*x[4] for a,x in zip(area,parts)]);imp/=imp.sum()
    res=[]
    for lod,total in enumerate((15000,4200,1150)):
        V=[];F=[];base=0;D=[]
        for (p,q,n,mat,share,wf,uv),im in zip(parts,imp):
            tgt=int(total*im)
            if share and len(q)>tgt:
                if len(q)>8*tgt:                                                         # два прохода стабильнее
                    p2,q2=simplify(p.astype('f'),q,target_count=max(tgt*4,200),agg=4)
                else:p2,q2=p.astype('f'),q
                p2,q2=simplify(p2,q2,target_count=max(tgt,24),agg=4) if len(q2)>tgt else (p2,q2)
                _,k=cKDTree(p).query(p2,k=3 if lod==0 else 6);n2=n[k].mean(1);n2/=np.linalg.norm(n2,axis=1,keepdims=True)+1e-9
            elif not share and lod:
                m=len(p)//4;st=2*lod;ix=np.unique(np.r_[np.arange(0,m,st),m-1]);p2=np.concatenate([p[j*m+ix] for j in range(4)]);n2=np.concatenate([n[j*m+ix] for j in range(4)]);h=len(ix)
                q2=np.array([v for j in range(3) for a in range(h-1) for v in((j*h+a,j*h+a+1,(j+1)*h+a+1),(j*h+a,(j+1)*h+a+1,(j+1)*h+a))],'i4');x=np.cross(p2[q2[:,1]]-p2[q2[:,0]],p2[q2[:,2]]-p2[q2[:,0]])
                if (x*n2[q2[:,0]]).sum()<0:q2=q2[:,[0,2,1]]
            else:p2,q2,n2=p,q,n
            p2=np.asarray(p2,float);A,L=wf(p2);u=uv(p2) if uv else np.zeros((len(p2),2))
            V.append(np.c_[p2,n2,u,np.full(len(p2),mat),np.ones(len(p2)),A,L]);F.append(np.asarray(q2,'i4')+base);base+=len(p2)
        V=np.concatenate(V);F=np.concatenate(F)
        if lod==0:ref=cKDTree(V[:,:3]);V[:,9]=visibility(V,F);_,k=ref.query(V[:,:3],k=9);V[:,9]=.4*V[:,9]+.6*V[k,9].mean(1);ref=cKDTree(V[:,:3]);ao=V[:,9]
        else:_,k=ref.query(V[:,:3],k=4);V[:,9]=ao[k].mean(1)
        with(OUT/f'ppl_{i}_{lod}.dat').open('wb') as o:o.write(struct.pack('<ii',len(V),len(F)));o.write(V.astype('<f4').tobytes());o.write(F.astype('<i4').tobytes())
        res.append((V,F))
    print(f['name'],[(len(v),len(q)) for v,q in res],'raw',sum(len(x[1]) for x in parts),flush=True);return res
def scene(V,F):
    s=rtcore_scene.EmbreeScene();mesh_construction.TriangleMesh(s,V[F][:,:,:3].astype('f').copy());return s
def visibility(V,F,count=72):
    s=scene(V,F);p,n=V[:,:3],V[:,3:6];t=np.cross(np.eye(3)[np.argmin(np.abs(n),1)],n);t/=np.linalg.norm(t,axis=1,keepdims=True);R=np.stack([t,np.cross(n,t),n],1)
    i=np.arange(count)+.5;a=i*2.39996;r=np.sqrt(i/count);D=np.stack([r*np.cos(a),r*np.sin(a),np.sqrt(1-i/count)],1)
    d=(D@R).reshape(-1,3).astype('f');o=np.repeat(p+.004*n,count,0).astype('f');h=s.run(o,d,dists=np.full(len(o),.3,'f'),query='DISTANCE')
    return (1-(1-np.minimum(h,.3).reshape(-1,count)/.3)**2).mean(1)
def faces():
    from PIL import Image,ImageFilter
    v=np.asarray(Image.open(OUT/'villagers.png').convert('RGB')).astype('f');o=np.asarray(Image.open(OUT/'operator.png').convert('RGB')).astype('f')
    k=1254/640;L=[(v,171*k,107*k,200*k,.118),(v,482.5*k,117.5*k,196*k,.112),(v,167*k,412*k,504*k,.119),(v,481*k,417*k,508*k,.119),(v,482.5*k,117.5*k,196*k,.112),(o,130*2.508,181*2.508,321*2.508,.119),(v,481*k,417*k,508*k,.119)]
    N=512;sz=.26;im=np.zeros((2*N,4*N,3),'f');Y,X=np.mgrid[0:N,0:N];x=((X+.5)/N-.5)*sz;y=(.5-(Y+.5)/N)*sz
    for i,(s,cx,ey,ch,h) in enumerate(L):
        K=(ch-ey)/h;u=cx+x*K*(-1 if i==4 else 1);w=ey-y*K;c=np.stack([map_coordinates(s[...,j],[w,u],order=1,mode='nearest') for j in range(3)],-1)
        m=((x/(.0625 if i!=5 else .065))**2+(np.where(y>-.02,(y+.02)/.115,(y+.02)/.1))**2);m=ss(1.02,.84,m)
        if i==3:                                                                        # юноша: гладкая кожа вместо бороды
            b=ss(-.044,-.056,y)*(1-np.exp(-((y+.069)/.011)**4-(x/.027)**4))+np.exp(-((y+.05)/.007)**2-(x/.03)**4)*.9;b=np.clip(b,0,1)
            tone=c[(np.abs(np.abs(x)-.04)<.008)&(np.abs(y+.03)<.008)].mean(0);g=c.mean(-1,keepdims=True);loc=gaussian_filter(g,(9,9,0));sm=tone*(.93+.0*g)*(1+.35*(g-loc)/np.maximum(loc,30))*(1-.12*ss(-.09,-.118,y))[...,None]
            c=c*(1-b[...,None])+sm*b[...,None]
        if i==4:c=c*np.array([1.05,1.03,1.02])
        inn=(m>.9)&((y<.045)|(i==2));wt=inn.astype('f')
        F=np.zeros_like(c);T=np.zeros((N,N),'f')
        for sg,am in((14,1.),(50,.01),(160,1e-4)):
            q=gaussian_filter(wt,sg);T+=am*q;F+=am*np.stack([gaussian_filter(c[...,j]*wt,sg) for j in range(3)],-1)
        F/=np.maximum(T,1e-9)[...,None];skin=c[(np.abs(np.abs(x)-.036)<.01)&(np.abs(y+.026)<.01)].mean(0)
        nk=ss(-.105,-.135,y)[...,None];F=F*(1-nk)+skin*.86*nk
        im[(i//4)*N:(i//4)*N+N,(i%4)*N:(i%4)*N+N]=c*m[...,None]+F*(1-m[...,None]);print('skin',i,skin.round())
    Image.fromarray(np.clip(im,0,255).astype('u1')).save(OUT/'ppl_faces.png')
def preview(res,name):
    from PIL import Image
    pal=np.array([[205,160,135],[205,160,135],[70,50,38],[120,80,60],[60,75,105],[70,50,40],[110,80,50],[190,170,140],[240,120,30],[240,200,50],[110,75,45],[60,55,60],[90,90,75]],'f')
    tiles=[]
    for V,F in res:
        s=scene(V,F);H,Wd,sc=720,480,2.0/720
        for ang in((0,50,90,180) if len(tiles)<4 else (0,)):
            a=np.radians(ang);fw=np.array([-np.sin(a),0,np.cos(a)]);rt=np.array([-np.cos(a),0,-np.sin(a)]);j,k=np.mgrid[0:H,0:Wd]
            o=rt*(((k-Wd/2)*sc)[...,None])+np.array([0,1.93,0])-np.array([0,1,0])*(j*sc)[...,None]-fw*3;d=np.broadcast_to(fw,o.shape);q=s.run(o.reshape(-1,3).astype('f'),d.reshape(-1,3).astype('f').copy(),output=True)
            hit=q['primID'];ok=hit>=0;c=np.full((H*Wd,3),150.,'f');f=F[hit[ok]];u,v=q['u'][ok][:,None],q['v'][ok][:,None];n=V[f[:,0],3:6]*(1-u-v)+V[f[:,1],3:6]*u+V[f[:,2],3:6]*v;n/=np.linalg.norm(n,axis=1,keepdims=True)
            ao=V[f[:,0],9][:,None];l=-fw*.55+rt*.5+np.array([0,.67,0]);sh=(.35+.75*np.maximum(n@l,0))[:,None]*(.35+.65*ao);c[ok]=pal[V[f[:,0],8].astype(int)]*sh;tiles.append(c.reshape(H,Wd,3))
    Image.fromarray(np.clip(np.concatenate(tiles,1),0,255).astype('u1')).save(name,quality=88)
if __name__=='__main__':
    ids=[int(a) for a in sys.argv[1:] if a.isdigit()]
    if '--faces' in sys.argv:faces()
    for i in ids:
        r=build(i)
        if '--view' in sys.argv:preview(r,root/f'Temp/claude/people_v{i}.jpg')
