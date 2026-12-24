"""Кузов легковой: пять высотных полей со скруглениями дают поверхность, контуры в проекциях дают фары, окна, решётки."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from cars_kit import *
class Car:
    """o: словарь размеров и кривых. Кривые заданы вдоль z (нос минус) или y"""
    def __init__(s,o):
        s.o=o;l=s.l=o['l'];s.fw=lut(*o['W'],s=.06);s.sec=lut(*o['sec'],s=.012);s.be=lut(*o['belt'],s=.05);s.hc=lut(*o['top'],s=.04);s.he=lut(*o['edge'],s=.05)
        s.iF=lut(*o['iF'],s=o.get('sF',.012));s.iR=lut(*o['iR'],s=o.get('sR',.010));s.cF=o['cF'];s.cR=o['cR'];s.rf=lut(*o['rf']);s.rr=lut(*o['rr']);s.rt=lut(*o['rt'],s=.05)
        s.li=[(lut(*q[0],s=.04),lut(*q[1],s=.05),*q[2:]) for q in o.get('lines',[])]
        s.R=o['R'];s.zf,s.zr=o['axles'];s.hub=s.R-.004;s.Ra=o.get('Ra',s.R+.045);s.base=o['base']
        s.ws=lut(*o['ws'],s=.03);s.rw=lut(*o['rw'],s=.02);s.xs=lut(*o['xs'],s=.015);s.xt=lut(*o['xt'],s=.06);s.ro=lut(*o['roof'],s=.05)
        s.cw,s.cb=o.get('cw',.27),o.get('cb',.22);s.crown=o.get('crown',.04)
        s.unroll()
    # ---- нижний кузов
    def side(s,z,y):
        be=s.be(z);t=(y-s.base)/np.maximum(be-s.base,.1);x=s.fw(z)-s.sec(t)
        for ln,am,*q in s.li:
            # ребро борта: под линией мягкая впадина, над ней излом
            d=ln(z)-y;w=q[0] if q else .16;x=x-am(z)*(ss(-.004,.012,d)*np.exp(-np.maximum(d,0)/w)*(1-np.exp(-np.maximum(d,0)/.02))+.55*ss(.0,-.10,d))
        # окантовка арок
        fl=s.o.get('flare',.012)
        for a in(s.zf,s.zr):
            r=np.hypot(z-a,y-s.hub)-s.Ra;x=x+fl*np.exp(-np.maximum(r-.012,0)**2/.0026)*ss(-.05,.0,r)
        if 'side' in s.o:x=x+s.o['side'](s,z,y)
        return x
    def front(s,x,y):
        a=np.abs(x);z=-s.l+s.iF(y)+s.cF*a**2.2
        return z+(s.o['front'](s,a,y) if 'front' in s.o else 0)
    def rear(s,x,y):
        a=np.abs(x);z=s.l-s.iR(y)-s.cR*a**2.4
        return z+(s.o['rear'](s,a,y) if 'rear' in s.o else 0)
    def topy(s,x,z):
        a=np.abs(x);k=np.clip(a/(s.fw(z)-.02),0,1.1);y=s.hc(z)+(s.he(z)-s.hc(z))*k**2.4
        return y+(s.o['hood'](s,a,z) if 'hood' in s.o else 0)
    def lower(s,p):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]
        a=(x-s.side(z,y))*.98;b=(s.front(x,y)-z)*.93;c=(z-s.rear(x,y))*.93;d=(y-s.topy(x,z))*.96
        f=np.where(z<0,rnd(a,b,s.rf(y)),rnd(a,c,s.rr(y)))
        f=rnd(f,d,np.where(np.abs(z)>0,s.rt(z),.05),2.4)
        return rnd(f,s.base-y,.03)
    # ---- остекление
    def zws(s,x,y):return s.ws(y)+s.cw*np.abs(x)**2.2
    def zrw(s,x,y):return s.rw(y)-s.cb*np.abs(x)**2.4
    def xg(s,z,y):return s.xs(y)-s.xt(z)
    def ry(s,x,z):return s.ro(z)-s.crown*(np.abs(x)/.6)**2.3
    def upper(s,p):
        x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];o=s.o
        a=(x-s.xg(z,y))*.93;b=(s.zws(x,y)-z)*o.get('nw',.55);c=(z-s.zrw(x,y))*o.get('nb',.6);d=y-s.ry(x,z)
        q=rnd(rnd(a,b,o.get('ra',.07)),c,o.get('rc',.10))
        f=rnd(q,d,o.get('rs',.10))
        return rnd(f,s.be(z)-.10-y,.02) # ниже пояса стеклянной части нет
    def f(s,p):
        v=uni(s.lower(p),s.upper(p),s.o.get('fil',.018))
        return v if 'add' not in s.o else s.o['add'](s,p,v)
    # ---- развёртка носа и кормы по дуге
    def unroll(s):
        s.un=[]
        for k,(sg,y0) in enumerate(((-1,s.o.get('yF',.62)),(1,s.o.get('yR',.75)))):
            px,pz=.30,sg*(s.l-.62);th=np.linspace(0,np.pi*.62,400);d=np.stack([np.sin(th),0*th,sg*np.cos(th)],1)
            t=s.cast(np.tile([px,y0,pz],(400,1)),d,1.6);P=A([px,y0,pz])+d*t[:,None]
            u=np.r_[0,np.cumsum(np.hypot(*np.diff(P[:,[0,2]],axis=0).T))]+px
            s.un.append((px,pz,sg,th,u,P))
    def cast(s,o,d,far=1.2,f=None):
        f=f or s.lower;a=np.zeros(len(o));b=np.full(len(o),far)
        for _ in range(26):
            m=(a+b)*.5;i=f(o+d*m[:,None])<0;a=np.where(i,m,a);b=np.where(i,b,m)
        return (a+b)*.5
    def u(s,p,k):
        """расстояние от оси по обводу носа (k=0) или кормы (k=1)"""
        px,pz,sg,th,u,_=s.un[k];x=np.abs(p[:,0]);a=np.arctan2(x-px,np.maximum(sg*(p[:,2]-pz),-.45))
        return np.where(x<px,x,np.interp(a,th,u))
    def at(s,k,u,y,out=0.,f=None):
        """точка на поверхности по развёртке; возвращает точки и нормали"""
        px,pz,sg,th,uu,_=s.un[k];u=np.atleast_1d(A(u,float));y=np.broadcast_to(y,u.shape).astype(float);a=np.interp(u,uu,th)
        c=np.abs(u)<px;o=np.stack([np.where(c,u,px),y,np.full(len(u),pz)],1);d=np.stack([np.where(c,0,np.sin(a)),0*u,sg*np.where(c,1,np.cos(a))],1)
        P=o+d*s.cast(o,d,1.6,f)[:,None];n=norm(grad(f or s.lower,P,.002));return P+n*out,n
    def on_side(s,z,y,out=0.):
        z=np.atleast_1d(A(z,float));y=np.broadcast_to(A(y,float),z.shape)*1.;o=np.stack([z*0+.2,y,z],1);d=np.tile([1.,0,0],(len(z),1));P=o+d*s.cast(o,d,1.2,s.f)[:,None];n=norm(grad(s.f,P,.002));return P+n*out,n
    def on_top(s,x,z,out=0.):
        x=np.atleast_1d(A(x,float));z=np.broadcast_to(A(z,float),x.shape)*1.;o=np.stack([x,x*0+.45,z],1);d=np.tile([0,1.,0],(len(x),1));P=o+d*s.cast(o,d,2.6,s.f)[:,None];n=norm(grad(s.f,P,.002));return P+n*out,n
