"""Пошив: из посаженных листов - детали с панелями, швами, карманами и росписью; воротники."""
from core import *
import body as bd,wear,atlas,paint
from wear import *
from paint import *
def sleeve(r):
    """Поле рукава: >0 рукав, <0 корпус. Между точно рукавом и точно корпусом поле гармоническое, поэтому граница
    ложится на самое узкое место, а свободный бок пальто рядом с рукой остаётся корпусом"""
    a=np.asarray(r.f['arm'],float);S=a>.036;B=a<-.026;L,M=laplace(r.V0,r.T);w=np.where(S|B,1e3,1e-7)*M.mean()*1e4;return spl.splu((L+sp.diags(w)).tocsc()).solve(w*S)-.5
def tops(fit,name,draw,budget=1.,seams=True,**kw):
    """Верх с рукавами: панели перёд, спина, рукав снаружи и внутри"""
    r=wear.rim(fit);b=fit.b;k=b.k;V,T,V0=r.V,r.T,r.V0;f=r.f;tm=lambda a:a[T].mean(1);u=sleeve(r);arm=tm(u)>0;sd=tm(f['sd']);c0=V0[T].mean(1);label=np.where(arm,np.where(sd>0,2,4)+(tm(f['outer'])<0),np.where(c0[:,2]<.012*k,0,1)).astype(int);J=b.J
    def armflat(s,inn):
        def g(v):q=v*np.array([s,1,1]);low=((q-J['shoulder'])@b.upper)>b.lu;t=np.where(low,b.lu+(q-J['elbow'])@b.fore,(q-J['shoulder'])@b.upper);return np.c_[q[:,2]*(s if not inn else -s),-t]
        return g
    flat={0:lambda v:np.c_[-v[:,0],v[:,1]],1:lambda v:np.c_[v[:,0],v[:,1]],2:armflat(1,0),3:armflat(1,1),4:armflat(-1,0),5:armflat(-1,1)}
    y,x,z=V0[:,1],np.abs(V0[:,0]),V0[:,2];body=f['arm']<.02;F=dict(side=wear.line(r,z-.012*k,(u<.02)&(y<1.36*k)),shoulder=wear.line(r,z-.012*k,(u<.02)&(y>1.36*k)),hole=wear.line(r,u),inseam=wear.line(r,f['outer'],(u>0)&((z-J['shoulder'][2])>0)))
    e=r.edge;F.update(hem=wear.edgedist(V,r.F,e,[0]),cuff=wear.edgedist(V,r.F,e,[2,3]),neck=wear.edgedist(V,r.F,e,[1,4,5]),arm=np.where(u>0,np.maximum(f['arm'],1e-4),np.minimum(f['arm'],-1e-4)).astype('f'),t=f['t'],inside=f['inside'],w=f['w']);an=np.arctan2(V0[:,2]-J['shoulder'][2],V0[:,1]-J['shoulder'][1])*.10*k;F['round']=an.astype('f')
    if 'extra' in kw:F.update(kw.pop('extra')(r))
    p=atlas.Part(name,V,T,label,flat,draw,None,V0,extra=F,budget=budget,**kw);p.fit=r;return p
def legs(fit,name,draw,budget=.75,**kw):
    r=wear.rim(fit,skip=(0,));b=fit.b;k=b.k;V,T,V0=r.V,r.T,r.V0;c0=V0[T].mean(1);label=np.where(c0[:,0]>0,0,1)+np.where(c0[:,2]<.010*k,0,2);flat={i:(lambda v:np.c_[-v[:,0],v[:,1]]) if i<2 else (lambda v:np.c_[v[:,0],v[:,1]]) for i in range(4)};x,y,z=V0.T
    outer=np.abs(x)>np.interp(y,[.09*k,.5*k,.93*k],[b.J['ankle'][0],b.J['knee'][0],b.J['hip'][0]]);F=dict(side=wear.line(r,z-.010*k,outer),inseam=wear.line(r,z-.010*k,~outer&(y<.82*k)),centre=wear.line(r,x,(y>.80*k)),hem=wear.edgedist(V,r.F,r.edge,[1,2]),waist=wear.edgedist(V,r.F,r.edge,[0]),inside=r.f['inside']);p=atlas.Part(name,V,T,label,flat,draw,None,V0,extra=F,budget=budget,**kw);p.fit=r;return p
# ---------------------------------------------------------------- воротники
def neckloop(fit,n=96,gap=0.):
    """Горловина после посадки: точки от правого переда через спину к левому переду, направления наружу"""
    l=[q for q in wear.loops(fit.F) if (fit.edge[q]==1).mean()>.25][0];vee=(fit.edge[l]>=4).any();l=l[fit.edge[l]==1];P=fit.V[l];a=np.arctan2(P[:,0],-(P[:,2]-.02));o=np.argsort(np.where(a<0,a+2*np.pi,a));P=P[o]
    if not vee:P=np.concatenate([P,P[:1]])
    s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))];L=s[-1];gap=.002 if vee else gap;t=np.linspace(gap,L-gap,n);Q=np.stack([np.interp(t,s,P[:,i]) for i in range(3)],1)
    for _ in range(6):Q[1:-1]=.25*Q[:-2]+.5*Q[1:-1]+.25*Q[2:]
    tg=nrm(np.gradient(Q,axis=0));out=nrm(np.cross(tg,[0,1.,0])*-1);c=Q.mean(0);out*=np.sign((out*(Q-c)).sum(1).mean());return Q,out,tg,t-gap,L-2*gap
def gridfaces(n,m,flip=False):
    i,j=np.meshgrid(np.arange(n-1),np.arange(m-1),indexing='ij');a=(i*m+j).ravel();q=np.stack([a,a+m,a+m+1,a+1],1);return (q[:,::-1] if flip else q).astype('i4')
def ribbon_part(P,uv,name,draw,th=.0026,budget=.4,lift=0.,close=False,extra=None,**kw):
    """Лист n x m с толщиной: наружная и внутренняя стороны, кромки"""
    n,m=P.shape[:2];V=P.reshape(-1,3);F=gridfaces(n,m);T=quads2tris(V,F);N=vnormals(V,T);A=V+N*th*.5;B=V-N*th*.5;k=n*m;U=uv.reshape(-1,2);rimq=[]
    e=border(F);rimq=np.stack([e[:,1],e[:,0],e[:,0]+k,e[:,1]+k],1);allF=np.concatenate([F,F[:,::-1]+k,rimq]);W=np.concatenate([A,B]);lab=np.r_[np.zeros(len(F)),np.ones(len(F)),np.zeros(len(rimq))].astype(int);TT=quads2tris(W,allF);lab=np.where((TT>=k).all(1),1,0)
    UV=np.concatenate([U,U]);d=wear.edgedist(V,F,np.zeros(len(V),int),[0]);ex=dict(edge=np.r_[d,d].astype('f'));
    for q,a in (extra or {}).items():ex[q]=np.concatenate([a.ravel(),a.ravel()]).astype('f')
    V0=np.c_[UV,np.zeros(2*k)];p=atlas.Part(name,W,TT,lab,{0:lambda v:v[:,:2],1:lambda v:np.c_[-v[:,0],v[:,1]]},draw,None,V0,budget=budget,extra=ex,ring=.004,soft=kw.pop('soft',.008),keepflat=True,**kw);p.closed=1;return p
def calmgrid(X,it=6):
    """Мелкая рябь листа n x m убирается, форма и закреплённый край j=0 остаются"""
    X=np.array(X,float)
    for _ in range(it):
        for l in(.60,-.33):
            A=X.copy();A[1:-1,1:-1]=.25*(X[:-2,1:-1]+X[2:,1:-1]+X[1:-1,:-2]+X[1:-1,2:]);A[1:-1,-1]=.5*(X[:-2,-1]+X[2:,-1]);A[0,1:-1]=.5*(X[0,:-2]+X[0,2:]);A[-1,1:-1]=.5*(X[-1,:-2]+X[-1,2:]);X=X+l*(A-X)
    return X
def settle(fit,P,over,pin,b,steps=700,tag='col',bend=6e-7,long4=2e-6,thick=.0035,gravity=6.,**kw):
    """Доводка воротника симуляцией: ложится на плечи"""
    n,m=P.shape[:2];V=P.reshape(-1,3);F=gridfaces(n,m);p0=b.pose();pins=(pin,np.zeros(len(pin),int),np.full(len(pin),1e-8));g,d=wear.under(b,over,.0025);ax=np.tile([0,-1.,0],(len(V),1));return calmgrid(bd.simulate(V,F,b,[p0,p0],[0,9],steps,ax,1.,1.,bend=bend,shear=2e-7,long4=long4,pins=pins,tag=tag,torso=False,field=(g,d),thick=thick,cones=False,self_=.0032,gravity=gravity,friction=.25,**kw).reshape(n,m,3))
def fold_collar(fit,over=(),stand=.030,fall=.060,point=.018,gap=.010,open_=.35,name='collar',draw=None,n=96,tag='col',**kw):
    """Отложной воротник: стойка, перегиб, отворот; open_ - насколько разведены концы"""
    b=fit.b;k=b.k;Q,out,tg,s,L=neckloop(fit,n,gap);x=np.linspace(-1,1,n);fr=ss(.72,1.,np.abs(x));hs=stand*k*(1-.35*fr);hf=(fall+point*fr**1.5)*k;rf=.0045*k;step=.0036;m=int((stand+fall+point+.012)*k/step);t=np.linspace(0,1,m);P=np.zeros((n,m,3));up=np.array([0,1.,0]);U=np.zeros((n,m,2))
    for i in range(n):
        o=nrm(out[i]+tg[i]*np.sign(x[i])*open_*fr[i]);a=np.array([hs[i],np.pi*rf*.92,hf[i]]);l=t*a.sum();lean=-.12+.25*fr[i];d1=nrm(up+o*lean);c=Q[i]+d1*hs[i];slope=np.radians(lerp(80,46,np.exp(-((np.abs(x[i])-.50)/.24)**2))+4*fr[i]);d2=np.cos(slope)*o-np.sin(slope)*up
        for j in range(m):
            q=l[j]
            if q<a[0]:P[i,j]=Q[i]+d1*q
            elif q<a[0]+a[1]:w=(q-a[0])/a[1]*np.pi*.92;P[i,j]=c+o*(rf*(1-np.cos(w)))+d1*rf*np.sin(w)
            else:w=np.pi*.92;P[i,j]=c+o*(rf*(1-np.cos(w)))+d1*rf*np.sin(w)+d2*(q-a[0]-a[1])
        U[i]=np.c_[np.full(m,s[i]-L/2),-l]
    P=settle(fit,P,[fit,*over],np.arange(n)*m,b,tag=tag);U[...,0]*=-1;U[...,1]*=1
    return ribbon_part(P[::-1],np.stack([U[::-1,:,0],U[::-1,:,1]],-1),name,draw,extra=dict(along=np.repeat(s[::-1,None],m,1),down=np.repeat((t*(stand+fall)*k)[None],n,0)),**kw)
def stand_collar(fit,over=(),height=.050,gap=.006,flare=.10,open_=.25,name='collar',draw=None,n=96,tag='col',thick=.0045,**kw):
    b=fit.b;k=b.k;Q,out,tg,s,L=neckloop(fit,n,gap);x=np.linspace(-1,1,n);fr=ss(.70,1.,np.abs(x));m=int(height*k/.0036)+1;t=np.linspace(0,1,m);P=np.zeros((n,m,3));up=np.array([0,1.,0]);U=np.zeros((n,m,2));w=noise((np.cos(x*2.6),np.sin(x*2.6),x*0),2.3,31)
    for i in range(n):
        o=nrm(out[i]+tg[i]*np.sign(x[i])*open_*fr[i]);h=height*k*(1-.12*fr[i]);ln=-.10+(flare+.16*w[i])*t**1.3+open_*.55*fr[i]*t;P[i]=Q[i]+np.outer(t*h,up)+np.outer(ln*t*h,o);U[i]=np.c_[np.full(m,L/2-s[i]),t*h]
    P=settle(fit,P,[fit,*over],np.arange(n)*m,b,tag=tag,steps=350,gravity=2.5);return ribbon_part(P[::-1],U[::-1],name,draw,th=thick,extra=dict(along=np.repeat(s[::-1,None],m,1),up=np.repeat((t*height*k)[None],n,0)),**kw)
def undershirt(b,draw,top=1.532,bottom=1.27,off=.0055,name='shirt',tilt=.30,budget=.3,dx=.0056,over=.0):
    """Видимая в вороте часть рубашки или футболки"""
    k=b.k;g=Grid((-.19*k,(bottom-.03)*k,-.19*k),(.19*k,(top+.06)*k,.17*k),dx);d=smin(b.torso(g.P),b.neck(g.P),.035*k)-off*k;d=d-.0022*fbm(g.P,(16,11,16),3,3);V,e,F=wear.shell(g,d,[((0,top*k,.015*k),(0,1.,-tilt),lambda c:c[:,1]>1.42*k),((0,bottom*k,0),(0,-1.,0),lambda c:c[:,1]<1.32*k),((.165*k,0,0),(1.,0,0),lambda c:c[:,0]>.1*k),((-.165*k,0,0),(-1.,0,0),lambda c:c[:,0]<-.1*k)]);fit=wear.Fit(b,V,V,F,e,None);r=wear.rim(fit,skip=(1,2,3));T=r.T;V=r.V;c0=r.V0[T].mean(1);label=np.where(c0[:,2]<.022*k,0,1);ex=dict(neck=wear.edgedist(V,r.F,r.edge,[0]),inside=r.f['inside'])
    p=atlas.Part(name,V,T,label,{0:lambda v:np.c_[-v[:,0],v[:,1]],1:lambda v:np.c_[v[:,0],v[:,1]]},draw,None,r.V0,extra=ex,budget=budget,soft=.02);p.fit=r;return p
