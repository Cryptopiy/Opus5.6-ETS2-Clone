"""Сборка легковой машины из описания: области кузова, фары с начинкой, стёкла, салон, колёса, карта нормалей и щелей."""
from cars_body import *
from cars_parts import *
from scipy.ndimage import distance_transform_edt
PAINT,GLS,GSD,GSQ,GRR,GLO,PLA,CHR,HEAD,TAIL,GRL,LOW,SID,REC,TOP,HOLE=1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,99
NOMAP=(-1,1)
PAD=6 # запас вокруг вида на листе, чтобы мип-уровни не смешивали соседей
def smin(*a):
    r=a[0]
    for q in a[1:]:r=np.minimum(r,q)
    return r
def smax(*a):
    r=a[0]
    for q in a[1:]:r=np.maximum(r,q)
    return r
Z0=lambda P:P[:,:2]*0
class Light:
    def __init__(s,o,layer=0,h=.022):
        room();s.o=o;s.layer=layer;c=s.c=Car(o);s.k=Kit();s.w=Kit() # k половина, w целиком
        l=c.l;s.top=max(o['roof'][1::2])+.05
        s.sh=Shell(c.f,(0,c.base-.03,-l-.06),(max(o['W'][1::2])+.06,s.top,l+.06),h)
        s.shell();s.lods();s.chart_of();s.body();s.wells();s.lamps();s.grilles();s.cabin();s.extras()
        for z,st in((c.zf,True),(c.zr,False)):
            tw=o.get('tw',.235);wheel(s.k,(c.fw(z)-.022-tw*.5,c.hub,z),c.R,tw,o.get('ri',c.R-.115),o.get('rim','twin'),o.get('rimc','a9adb0'),o.get('rimd','1b1d20'),st)
        s.k.mirror();s.k.join(s.w)
    # ---- области
    def phis(s):
        c=s.c;o=s.o;R=[]
        U=lambda k,P:(lambda p:np.maximum(sd(np.stack([c.u(p,k),p[:,1]],1),P),(p[:,2] if k==0 else -p[:,2])+1.))
        up=lambda p:c.topy(np.abs(p[:,0]),p[:,2])
        ds=lambda p:np.abs(p[:,0])-c.xg(p[:,2],p[:,1]);dw=lambda p:c.zws(p[:,0],p[:,1])-p[:,2];dr=lambda p:p[:,1]-c.ry(p[:,0],p[:,2]);db=lambda p:p[:,2]-c.zrw(p[:,0],p[:,1])
        g=o['glass'];zw1=c.ws.pts[-1,1];zr1=c.rw.pts[-1,1]
        ws=lambda p:rnd(rnd(ds(p)+g.get('wa',.040),dr(p)*.9+g.get('wr',.045),.05),smax(up(p)-p[:,1]+.012,p[:,2]-.8-zw1,-dw(p)-.12),.02)
        rw=lambda p:rnd(rnd(ds(p)+g.get('ra',.075),dr(p)+g.get('rr',.05),.05),smax(up(p)-p[:,1]+g.get('rb',.03),zr1-.35-p[:,2],-db(p)-.10),.04)
        zc=lut(*g['c'],s=.02) # задняя граница боковых окон z(y)
        bt=g.get('b',.022);tp=g.get('t',.052);af=g.get('a',.058)
        bel=lut(*g['belt'],s=.04) if 'belt' in g else (lambda z:c.be(z)+bt)
        roo=lut(*g['roof'],s=.04) if 'roof' in g else (lambda z:c.ry(c.xg(z,c.ro(z)-.08),z)-tp)
        def dlo(p):
            x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]
            return smax(rnd(rnd(bel(z)-y,(y-roo(z))*.95,.03),rnd((c.zws(x,y)+af-z)*.62,(z-zc(y))*.8,.02),.035),.35-x)
        pil=[lut(*q[0],s=.02) if not np.isscalar(q[0]) else (lambda v:(lambda y:v+0*y))(q[0]) for q in g['pil']];pw=[q[1] for q in g['pil']]
        pill=lambda p:smin(*[np.abs(p[:,2]-f(p[:,1]))-w for f,w in zip(pil,pw)])
        rim=g.get('rim',.013);win=lambda p:smax(dlo(p)+rim,-pill(p))
        front=lambda q,n:q[:,2]<0
        back=lambda q,n:q[:,2]>0
        s.ws,s.win,s.rwf,s.dlo=ws,win,rw,dlo
        for q in o.get('front_regions',[]):R.append((q[0],U(0,ring(q[1],q[2] if len(q)>2 else .015)),front))
        for q in o.get('rear_regions',[]):R.append((q[0],U(1,ring(q[1],q[2] if len(q)>2 else .015)),back))
        if 'clad' in o:
            a,ys=o['clad']
            cl=lambda p:smin(np.hypot(p[:,2]-c.zf,p[:,1]-c.hub)-c.Ra-a,np.hypot(p[:,2]-c.zr,p[:,1]-c.hub)-c.Ra-a,p[:,1]-(ys(p[:,2]) if callable(ys) else ys))
            R.insert(0,(PLA,cl,lambda q,n:q[:,1]<c.hub+c.Ra+a+.02))
        R.append((GLO if not g.get('chrome') else CHR,dlo,lambda q,n:n[:,0]>.4))
        R.append((GSD,win,lambda q,n:n[:,0]>.4))
        R.append((GLS,ws,lambda q,n:n[:,2]<-.1));R.append((GRR,rw,lambda q,n:n[:,2]>.05))
        for q in o.get('regions',[]):R.append(q(s))
        if o.get('two'):R.insert(0,(TOP,o['two'],lambda q,n:n[:,1]>-.2)) # крыша другого цвета
        return R
    def shell(s):
        c,sh=s.c,s.sh
        for a in(c.zf,c.zr):sh.mark(lambda p:smax(np.hypot(p[:,2]-a,p[:,1]-c.hub)-c.Ra,.5-p[:,0]),HOLE)
        sh.mark(lambda p:p[:,1]-c.base-.004,HOLE);sh.keep(sh.L!=HOLE);sh.L[:]=PAINT
        s.reg=s.phis()
        for lab,phi,wh in s.reg:sh.mark(phi,lab,wh)
        q=s.o['glass'].get('priv') # задние стёкла темнее передних
        if q is not None:
            m=(sh.L==GSD)&(sh.cen()[:,2]>q);sh.L[m]=GSQ
        sh.finish()
    def lods(s):
        sh=s.sh;n=s.o.get('tris',(2650,1050));a=simplify(sh.V,sh.N,sh.F,sh.L,n,maxlens=[.16,.35],nw=.0005)
        F,L=a[1][0],a[1][1].copy() # дальние уровни: мелкие области сливаются
        L=np.select([(L==GLO)|(L==CHR),(L==SID)|(L==REC)],[GSD,PAINT],L)
        s.L=a+simplify(sh.V,sh.N,F,L,(430,150),maxlens=[.9,3.],nw=.0002)
        s.info=[len(q[0]) for q in s.L]
    # ---- карта: четыре вида на листе 1024x1024
    def chart_of(s):
        c=s.c;l=c.l;W=max(s.o['W'][1::2])+.03;y0=c.base-.03;H=s.top-y0+.02;t=(2*l+.1)/1024;t=(2*l+.1)/(1024-2*PAD);rs=int(np.ceil(H/t));rt=int(np.ceil(W/t));k=min((1024-rs-rt-6*PAD)/(H/t),2.2,(512-2*PAD)/(W/t));wf=int(W/t*k);hf=int(H/t*k);d=PAD
        s.t=t;s.y0=y0;s.H=H
        # вид: пиксель начала x,y; метры начала; пикселей на метр
        s.ch=dict(S=(d,d,-l-.05,s.top+.02,1/t),T=(d,rs+3*d,-l-.05,0.,1/t),F=(d,rs+rt+5*d,0.,s.top+.02,k/t),R=(512+d,rs+rt+5*d,0.,s.top+.02,k/t),size=dict(S=(1024-2*d,rs),T=(1024-2*d,rt),F=(wf,hf),R=(wf,hf)));s.ry0=dict(S=.02,T=.42,F=-.25,R=.4,far=l+.3)
    def uvc(s,P,ch):
        """координаты карты для точек по номеру вида 0 бок 1 верх 2 нос 3 корма"""
        x,y,z=np.abs(P[:,0]),P[:,1],P[:,2];o=np.empty((len(P),2))
        for i,(n,a,b) in enumerate((('S',z,-y),('T',z,x),('F',x,-y),('R',x,-y))):
            m=ch==i;q=s.ch[n];o[m]=np.stack([q[0]+(a[m]-q[2])*q[4],q[1]+(b[m]+(q[3] if n!='T' else 0))*q[4]],1)
        return o/1024
    def bake(s):
        room(4.)
        c=s.c;NM=np.zeros((1024,1024,2),np.float32);SD=np.ones((1024,1024),np.float32);r0=s.ry0
        for n,(w,h) in s.ch['size'].items():
            w+=2*PAD;h+=2*PAD;q=s.ch[n];X_,Y_=np.meshgrid(np.arange(w)+.5-PAD,np.arange(h)+.5-PAD);a=q[2]+X_.ravel()/q[4];b=(q[3]-Y_.ravel()/q[4]) if n!='T' else Y_.ravel()/q[4]
            if n=='S':o=np.stack([0*a+r0['S'],b,a],1);d=A([1.,0,0]);far=1.25;ax=(2,1)
            elif n=='T':o=np.stack([b,0*a+r0['T'],a],1);d=A([0,1.,0]);far=2.4;ax=(0,2)
            else:sg=-1. if n=='F' else 1.;o=np.stack([a,b,0*a+r0[n]],1);d=A([0,0,sg]);far=r0['far'];ax=(0,1)
            ok,P=rays(c.f,o,d,far,w,h);N=norm(grad(c.f,P,.0025))
            v=np.zeros((w*h,3),np.float32);v[ok,0]=N[:,ax[0]];v[ok,1]=N[:,ax[1]];v[ok,2]=np.clip(s.seam(P,N)/.040,0,1)
            v=v.reshape(h,w,3);m=~ok.reshape(h,w)
            if m.any():ii=distance_transform_edt(m,return_distances=False,return_indices=True);v=v[ii[0],ii[1]]
            x0,y0=q[0]-PAD,q[1]-PAD;h,w=min(h,1024-y0),min(w,1024-x0);NM[y0:y0+h,x0:x0+w]=v[:h,:w,:2];SD[y0:y0+h,x0:x0+w]=v[:h,:w,2]
        return NM,SD
    def seam(s,P,N):
        """расстояние до ближайшей щели, внутри стекла расстояние до его края"""
        c=s.c;d=np.full(len(P),1.)
        cd=dict(S=(P[:,[2,1]],(np.abs(N[:,0])>.3)&(P[:,1]<c.topy(np.abs(P[:,0]),P[:,2])+.03)),T=(np.stack([np.abs(P[:,0]),P[:,2]],1),N[:,1]>.35),F=(np.stack([c.u(P,0),P[:,1]],1),P[:,2]<-c.l+1.1),R=(np.stack([c.u(P,1),P[:,1]],1),P[:,2]>c.l-1.1))
        for q in s.o.get('seams',[]):
            co,m=cd[q[0]];L=curve(q[1],6) if len(q)>2 and q[2] else A(q[1],float)
            if m.any():d[m]=np.minimum(d[m],segd(co[m],L,False))
        g=np.full(len(P),1.);inside=np.zeros(len(P),bool)
        for lab,phi,wh in s.reg:
            if lab in(HEAD,TAIL,PLA):
                m=wh(P,N);d[m]=np.minimum(d[m],np.maximum(np.abs(phi(P[m]))-(.0022 if lab!=PLA else -.0012),0))
            if lab in(GLS,GSD,GRR):
                m=wh(P,N);v=np.full(len(P),1.);v[m]=phi(P[m]);k=v<0;g[k]=-v[k];inside|=k
        if s.o['glass'].get('door',True): # стык двери идёт вокруг окна
            m=(N[:,0]>.35)&(P[:,1]>c.be(P[:,2])+.03);d[m]=np.minimum(d[m],np.abs(s.dlo(P[m])-.026))
        return np.where(inside,g,d)
    # ---- разложение областей по поверхностям
    def emit(s,labs,sf,C,off=0.,dirn=None,uvf=None,inv=False,only='0123',sel=None):
        """uvf None: координаты карты, иначе функция точек"""
        sh=s.sh;V,N=sh.V,sh.N;Fs={}
        for i in range(4):
            if str(i) not in only:continue
            F,L=s.L[i];m=np.isin(L,labs)
            if sel is not None:m=m&sel(V[F].mean(1),N[F].mean(1))
            F=F[m]
            if not len(F):continue
            n=N[F].sum(1);a=np.abs(n);a[:,1]=np.maximum(n[:,1],0);ch=a.argmax(1);ch=np.where(ch<2,ch,np.where(n[:,2]<0,2,3))
            if uvf is not None:ch[:]=0
            Fs[str(i)]=F*4+ch[:,None]
        if not Fs:return None
        u=np.unique(np.concatenate([q.ravel() for q in Fs.values()]));vi=u//4;ch=u%4;P=V[vi];M=N[vi];D=M if dirn is None else dirn(M)
        q=s.k.add(sf,P-D*off,-M if inv else M,[[0,1,2]],C if not callable(C) else C(P,M),s.uvc(P,ch) if uvf is None else uvf(P))
        q['uv2']=np.stack([(s.layer*4+ch).astype(float) if uvf is None else np.zeros(len(u)),np.ones(len(u))],1)
        q['F']={k:np.searchsorted(u,f)[:,::-1] if inv else np.searchsorted(u,f) for k,f in Fs.items()};q['lod']=''.join(Fs);return q
    def walls(s,labs,dirn,off,C,sf='car_trim'):
        """стенки утопленной области"""
        sh=s.sh
        for i in(0,1):
            F,L=s.L[i];m=np.isin(L,labs);E=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]);mm=np.tile(m,3);key=lambda e:e[:,0]*len(sh.V)+e[:,1]
            a=E[mm];b=E[~mm];e=a[np.isin(key(a[:,::-1]),key(b))]
            if not len(e):continue
            A_,B_=sh.V[e[:,0]],sh.V[e[:,1]];na,nb=dirn(sh.N[e[:,0]]),dirn(sh.N[e[:,1]]);n=norm(np.cross(B_-A_,na)) # область слева от ребра
            V=np.stack([A_,B_,B_-nb*off,A_-na*off],1).reshape(-1,3);k=np.arange(len(e))[:,None]*4
            s.k.add(sf,V,np.repeat(-n if off>0 else n,4,0)*WALL,np.concatenate([k+[0,1,2],k+[0,2,3]]),C,None,None,str(i))
    def body(s):
        o=s.o;E=s.emit;g=o['glass'];z=(0,0,0,0);E([PAINT,REC],'car_paint',z);E([TOP],'car_paint',(.03,.03,.035,1.))
        E([GLO],'car_trim',hexc('0c0d0f',GLOSS),uvf=Z0);E([CHR],'car_trim',hexc('b9bdc0',CHROME),uvf=Z0);E([PLA],'car_trim',hexc(o.get('cladc','1c1e20'),PLAS),uvf=Z0)
        # стёкла: r вид (0 окно, .5 колпак фары), g обогрев, b козырёк, a тонировка
        c=s.c;E([GLS],'car_glass',lambda P,M:np.stack([0*P[:,0],0*P[:,0],ss(.16,.04,c.ry(P[:,0],P[:,2])-P[:,1]),0*P[:,0]+g.get('ta',.60)],1),only='012')
        E([GSD],'car_glass',(0,0,0,g.get('tb',.76)),only='012');E([GSQ],'car_glass',(0,0,0,g.get('tc',.93)),only='012');E([GRR],'car_glass',(0,1. if g.get('heat',True) else 0,0,g.get('td',.91)),only='012');E([GLS,GSD,GSQ,GRR],'car_trim',hexc('0d1013',GLOSS),uvf=Z0,only='3') # дальше 100 м стёкла непрозрачные
        # изнанка стоек и крыши
        hi=lambda q,n:q[:,1]>c.topy(np.abs(q[:,0]),q[:,2])+.035
        E([PAINT,GLO,CHR,TOP],'car_trim',lambda P,M:np.where((M[:,1]>.8)[:,None],hexc(o.get('liner','8b8a85'),CLOTH),hexc('4a4b4c',CLOTH)),off=.030,uvf=Z0,inv=True,only='01',sel=hi)
    # ---- арки, днище
    def wells(s):
        c,k=s.c,s.k;dk=hexc('0b0c0d',PLAS);cl='clad' in s.o
        for a in(c.zf,c.zr):
            lo=np.arcsin(np.clip((c.base+.004-c.hub)/c.Ra,-1,0));xi=c.fw(a)-.36
            for lv,n in(('0',25),('1',13),('23',7)):
                th=np.linspace(lo,np.pi-lo,n);z=a+np.cos(th)*c.Ra;y=c.hub+np.sin(th)*c.Ra;P,_=c.on_side(z,np.maximum(y,c.base+.006));m=np.stack([0*z,-np.sin(th),-np.cos(th)],1)
                r1=P-X*.018;r2=P*1.;r2[:,0]=xi
                if lv!='23':k.add('car_trim' if cl else 'car_paint',np.stack([P,r1]),np.tile(m,(2,1)),grid(2,n),hexc('1c1e20',PLAS) if cl else (0,0,0,0),None,None if cl else (-1,.75),lv)
                k.add('car_trim',np.stack([r1,r2]),np.tile(m,(2,1)),grid(2,n),dk,None,None,lv)
            k.quad('car_trim',[(xi,c.base,a-c.Ra),(xi,c.base,a+c.Ra),(xi,c.hub+c.Ra,a+c.Ra),(xi,c.hub+c.Ra,a-c.Ra)],X,hexc('050506',PLAS),lod='012')
        l=c.l;y=c.base+.01;f=lambda z:float(c.fw(z))
        for z0,z1,x0 in((-l+.12,c.zf-c.Ra,f(-l+.4)-.14),(c.zf-c.Ra,c.zf+c.Ra,f(c.zf)-.36),(c.zf+c.Ra,c.zr-c.Ra,f(0)-.05),(c.zr-c.Ra,c.zr+c.Ra,f(c.zr)-.36),(c.zr+c.Ra,l-.12,f(l-.4)-.14)):
            k.quad('car_trim',[(0,y,z0),(x0,y,z0),(x0,y,z1),(0,y,z1)],-Y,hexc('0a0a0b',PLAS))
    # ---- фары
    def inn(s,sg,m=.55):return lambda n:norm(n*(1-m)+A([0,0,sg])*m)
    def lamps(s):
        o,c,k=s.o,s.c,s.k;hd=o['head'];d=hd.get('depth',.075);df=s.inn(-1.)
        s.emit([HEAD],'car_head',hexc('ffffff',.1),off=d,dirn=df,uvf=lambda P:np.stack([c.u(P,0),P[:,1]],1),only='01');s.emit([HEAD],'car_head',hexc('ffffff',.9),off=.012,uvf=lambda P:np.stack([c.u(P,0),P[:,1]],1),only='23');s.walls([HEAD],df,d,hexc('0d0e10',GLOSS))
        s.emit([HEAD],'car_glass',(.5,0,0,hd.get('tint',.05)),off=-.001,only='01')
        def put(u,y,dep):
            P,n=c.at(0,u,y);return P-df(n)*dep,n
        for u,y,r,kind in hd.get('mods',[]):
            (p,),(n,)=put(u,y,d*.62);ax=norm(A([n[0]*.25,0,-1.]))
            if kind=='lens': # шаровой проектор
                k.lathe('car_head',p,ax,[[r*.60,0,0],[r*.56,r*.34,.3],[r*.40,r*.66,.6],[r*.12,r*.90,.9],[0,r*.93,1.]],18,hexc('ffffff',.2),None,'0')
                k.lathe('car_trim',p,ax,[[r*.02,r*.90],[r*.26,r*1.02],[r*.28,r*1.10],[-r*.1,r*1.16]],20,hexc('9b9fa3',CHROME),None,'0')
                k.lathe('car_trim',p,ax,[[r*.10,r*1.14],[r*.34,r*1.5]],16,hexc('15171a',GLOSS),None,'0');k.lathe('car_head',p+ax*r*.4,ax,[[0,0,0],[0,r,1.]],10,hexc('ffffff',.2),None,'1',flat=True)
            elif kind=='bowl': # отражатель с лампой
                k.lathe('car_head',p,ax,[[-r*.75,0,0],[-r*.70,r*.30,.3],[-r*.35,r*.72,.7],[r*.25,r*1.02,1.]],20,hexc('ffffff',.5),None,'0');k.lathe('car_trim',p,ax,[[r*.25,r*1.02],[r*.29,r*1.08],[r*.1,r*1.14]],20,hexc('b5b9bd',CHROME),None,'0')
                k.lathe('car_head',p,ax,[[-r*.05,0,0],[-r*.10,r*.18,.5],[-r*.55,r*.20,1.]],8,hexc('ffffff',.2),None,'0');k.lathe('car_head',p,ax,[[0,0,0],[0,r,1.]],10,hexc('ffffff',.5),None,'1',flat=True)
            else: # прямоугольный модуль: линза в рамке
                R=np.stack([norm(np.cross(Y,ax)),Y,ax],1);k.chip('car_trim',p,(r*2.5,r*1.9,r*1.2),hexc('0b0c0e',GLOSS),.006,R,None,'0');k.chip('car_trim',p+ax*r*.58,(r*2.16,r*1.56,r*.12),hexc('7d8286',CHROME),.004,R,None,'0')
                k.pod('car_head',p+ax*r*.56,(r*.94,r*.66,r*.34),hexc('ffffff',.2),.5,10,6,R,'0');k.quad('car_head',[p+ax*r*.6+R@A([a*r,b*r*.7,0]) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))],ax,hexc('ffffff',.2),lod='1')
        for L in hd.get('drl',[]): # световоды: точки, ширина, сглаживать, код
            P=curve(L[0],5) if len(L)>2 and L[2] else A(L[0],float);P=np.concatenate([np.stack([np.linspace(a[i],b[i],3)[:2] for i in(0,1)],1) for a,b in zip(P[:-1],P[1:])]+[P[-1:]]) if len(P)<6 else P
            Q,n=put(P[:,0],P[:,1],.016);k.sweep('car_head',Q,n,L[1],.008,hexc('ffffff',L[3] if len(L)>3 else .3),lod='012',sink=.012)
        for q in hd.get('bars',[]): # полки внутри фары
            P=A(q[0],float);Q,n=put(P[:,0],P[:,1],d*(q[3] if len(q)>3 else .45));k.sweep('car_trim',Q,n,q[1],.012,hexc(*q[2]),lod='0',sink=.03)
        # задние фонари: рисунок в общем листе, uv по прямоугольнику фонаря
        tl=o['tail'];u0,u1,y0,y1=tl['box'];q=s.emit([TAIL],'car_tail',hexc('ffffff',.1),off=-.004,uvf=lambda P:np.stack([(c.u(P,1)-u0)/(u1-u0),(y1-P[:,1])/(y1-y0)],1))
        if q is not None:q['uv2'][:,0]=tl['tile'];s.walls([TAIL],lambda n:n,-.004,hexc('08090a',GLOSS))
    def strip(s,k,P,w,h,C,close=False,out=0.,lod='01'):
        """планка по развёртке носа или кормы"""
        P=A(P,float);Q,n=s.c.at(k,P[:,0],P[:,1],out,s.c.lower);return s.k.sweep('car_trim',Q,n,w,h,C,close,lod)
    def grilles(s):
        o,c,k=s.o,s.c,s.k
        for q in o.get('grilles',[]):
            lab,d=q['lab'],q.get('d',.05);kk=0 if q.get('front',True) else 1;df=s.inn(-1. if kk==0 else 1.,.8)
            e=lab and s.emit([lab],'car_trim',hexc(q.get('c','1d1f22'),MESH),off=d,dirn=df,uvf=lambda P:np.stack([c.u(P,kk),P[:,1]],1))
            if e is None:continue
            if lab:e['uv2'][:,0]=q.get('var',0)/10;s.walls([lab],df,d,hexc(q.get('wall','0c0d0f'),GLOSS))
            for b in q.get('bars',[]): # точки, ширина, высота, глубина, цвет, число звеньев
                P=A(b[0],float);T=np.linspace(0,1,b[5] if len(b)>5 else 7);P=np.stack([np.interp(T,np.linspace(0,1,len(P)),P[:,j]) for j in(0,1)],1)
                Q,n=c.at(kk,P[:,0],P[:,1],0.,c.lower);dep=b[3] if len(b)>3 else .012;k.sweep('car_trim',Q-df(n)*(dep+b[2]),n,b[1],b[2],hexc(*b[4]) if len(b)>4 else hexc('15171a',GLOSS),lod='01',sink=.02)
            if 'frame' in q: # окантовка по контуру; у контура через ось берётся половина
                w,h,cc=q['frame'];P=ring(*q['poly']);P=P[np.r_[True,np.linalg.norm(np.diff(P,axis=0),axis=1)>.006]];hf=q.get('half',True)
                if hf:
                    j=np.flatnonzero((P[:,0]>=-1e-6)&(np.roll(P,1,0)[:,0]<-1e-6))
                    if len(j):P=np.roll(P,-j[0],0)
                    a=P[P[:,0]>=-1e-6];P=np.r_[[[0,a[0,1]]],a,[[0,a[-1,1]]]]
                Q,n=c.at(kk,P[:,0],P[:,1],0.,c.lower);k.sweep('car_trim',Q,n,w,h,hexc(*cc),not hf,'01')
    # ---- салон
    def cabin(s):
        o,c,k,w=s.o,s.c,s.k,s.w;be=lambda z:float(c.be(z));it=o.get('cab',{});zf=it.get('zf',.10);zb=it.get('zb',1.02);y=it.get('y',be(0)-.60);sc=hexc(it.get('seat','2a2b2e'),CLOTH);xs_=.37
        zw=float(c.ws(be(c.ws.pts[0,1])));seat(k,xs_,zf,y,.50,sc)
        for z in np.atleast_1d(zb):
            if z>8:continue
            k.pod('car_trim',(.34,y+.06,z-.26),(.34,.09,.28),sc,.4,8,4,lod='01');k.pod('car_trim',(.34,y+.38,z+.05),(.33,.33,.085),sc,.4,8,5,rot(X,.30),'01');k.pod('car_trim',(.36,y+.78,z+.17),(.125,.075,.045),sc,.55,8,4,rot(X,.3),'01')
        # двери изнутри, пол
        z0,z1=zw+.10,it.get('z1',float(c.rw(be(1.)+.05))-.03);zz=np.linspace(z0,z1,7);xx=A([c.xg(z,be(z))-.030 for z in zz])
        k.sheet('car_trim',[[(xx[i]-.02,.34,zz[i]) for i in range(7)],[(xx[i]-.05,be(zz[i])-.10,zz[i]) for i in range(7)],[(xx[i],be(zz[i])+.012,zz[i]) for i in range(7)]],hexc('242528',CLOTH),-X,lod='012')
        k.quad('car_trim',[(0,.34,z0-.1),(xx[0],.34,z0-.1),(xx[-1],.34,z1),(0,.34,z1)],Y,hexc('0e0f10',CLOTH),lod='012')
        # панель приборов
        xd=float(c.xg(zw+.12,be(zw)+.02))-.05;R=[]
        for yy,zo in((be(zw)+.018,-.02),(be(zw)+.045,.16),(be(zw)+.030,.34),(be(zw)-.04,.40),(be(zw)-.17,.38),(be(zw)-.42,.30)):R.append([(x,yy,max(float(c.zws(x,yy))+.035,zw+c.cw*(x**2.2)*.8+zo)) for x in(0,xd*.35,xd*.7,xd)])
        k.sheet('car_trim',R,hexc('141518',CLOTH),(0,.6,.8),lod='012')
        w.chip('car_trim',(0,y+.06,zf-.30),(.20,.22,.80),hexc('1d1e21',PLAS),.03,lod='0');w.quad('car_trim',[(-.13,be(zw)+.055,zw+.33),(.13,be(zw)+.055,zw+.33),(.13,be(zw)+.16,zw+.30),(-.13,be(zw)+.16,zw+.30)],(0,.1,1),hexc('0a1015',GLOSS),lod='0')
        helm(w,-xs_,zf-.50,y+.42);person(w,-xs_,zf+.04,y+.04,it.get('shirt','31465c'),drive=True)
        for x,z,cc,hh in it.get('pas',[]):person(w,x,z,y+.04)
        s.seats=[[-xs_,y+.10,zf-.10]]+[[q[0],y+.10,q[1]-.10] for q in it.get('pas',[])]
        if not o.get('van') and not o.get('noshelf'):
            ze=float(c.rw(be(1.)+.03));zq=float(np.max(np.atleast_1d(zb)))+.16;k.quad('car_trim',[(0,be(zq)-.012,zq),(float(c.xg(zq,be(zq)))-.03,be(zq)-.012,zq),(float(c.xg(ze,be(ze)))-.10,be(ze)-.004,ze-.08),(0,be(ze)-.004,ze-.02)],Y,hexc('17181a',CLOTH),lod='012')
        ym=float(c.ro(c.ws.pts[-1,1]+.2))-.13;w.box('car_trim',(0,ym,float(c.ws(ym+.05))+.07),(.22,.055,.02),hexc('0c0d0e',PLAS),lod='0')
    # ---- навеска
    def front_at(s,x,y,out=0.,back=False):
        x=np.atleast_1d(A(x,float));y=np.broadcast_to(A(y,float),x.shape)*1.;c=s.c;o=np.stack([x,y,x*0+(.35 if back else -.1)],1);d=np.tile([0,0,1. if back else -1.],(len(x),1));P=o+d*c.cast(o,d,3.2,c.f)[:,None];n=norm(grad(c.f,P,.003));return P+n*out,n
    def extras(s):
        o,c,k,w=s.o,s.c,s.k,s.w;z=(0,0,0,0);gl=hexc('0b0c0e',GLOSS);pl=hexc('111214',PLAS);ex=o['ex']
        for zh,yh in ex['handles']:
            (p,),(n,)=c.on_side(zh,yh);R=np.stack([n,norm(np.cross(Z3,n)),Z3],1)
            k.chip('car_paint',p+n*.022,(.016,.026,.195),z,.008,R,NOMAP,'01',n=2);k.box('car_paint',p+n*.010+Z3*.075,(.024,.022,.03),z,R,'',NOMAP,'0')
        # зеркала
        zm,ym,sz=ex['mirror'];xb=float(c.xg(zm,ym));xm=float(c.fw(zm))+sz[0]*.62+.045;R=rot(Y,-.10);C=A([xm,ym,zm]);m=lambda p:C+R@A(p,float)
        k.pod('car_paint',C-Z3*.012,sz,z if not ex.get('mblack') else (.03,.03,.035,1.),.55,12,7,R,'012',NOMAP);k.pod('car_trim',C-A([0,sz[1]*.35,.004]),(sz[0]*1.005,sz[1]*.70,sz[2]*1.01),pl,.55,10,5,R,'0')
        k.chip('car_trim',m((0,0,sz[2]*.86)),(sz[0]*1.84,sz[1]*1.76,.020),gl,.008,R,lod='01')
        k.quad('car_trim',[m((a*sz[0]*.84,b*sz[1]*.78,sz[2]*.86+.0115)) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))],R@Z3,hexc('9fa8ae',CHROME),lod='01')
        k.rod('car_trim',[(xb-.02,ym-sz[1]*.85,zm+.02),(xm-sz[0]*.55,ym-sz[1]*.72,zm+.005)],[.034,.026],pl,8,'01');k.chip('car_head',m((sz[0]*.45,-sz[1]*.10,-sz[2]*.97)),(sz[0]*1.0,.009,.012),hexc('ffffff',.6),.004,R@rot(Y,-.35),None,'0')
        # номера, эмблемы
        yf,yr=ex['plates'];i=o.get('num',0);(p,),(n,)=c.at(0,0,yf);plate(w,p+n*.012,False,i,rot(X,np.arctan2(-n[1],-n[2])));(p,),(n,)=c.at(1,0,yr);plate(w,p+n*.010,True,i,rot(X,-np.arctan2(n[1],n[2])))
        for q in ex.get('emb',[]):
            kk,y_,r=q[:3];(p,),(n,)=c.at(kk,0,y_);emblem(w,p+n*(q[3] if len(q)>3 else .001),n,o.get('mark',0),r)
        # антенна, рейлинги, дворники
        if ex.get('fin') is not None:(p,),_=c.on_top(0.,ex['fin']);fin(w,p-Y*.004)
        if 'rails' in ex:
            a,b,xr,cc=ex['rails'];t=np.linspace(0,1,9);P,_=c.on_top(xr+.02*np.sin(np.pi*t),a+(b-a)*t);P[:,1]+=.036*np.minimum(1,np.minimum(t,1-t)*7)**.6-.002;k.rod('car_trim',P,.0125,hexc(*cc),6,'01')
            for t_ in(.02,.5,.98):(p,),_=c.on_top(xr,a+(b-a)*t_);k.box('car_trim',p+Y*.012,(.020,.036,.055),hexc(*cc),lod='0')
        for a in ex.get('wip',[]):
            P,n=s.front_at(np.linspace(a[0][0],a[1][0],6),np.linspace(a[0][1],a[1][1],6));w.sweep('car_trim',P,n,.010,.014,pl,lod='01',sink=-.004);w.rod('car_trim',[P[0]-Y*.05-Z3*.03+n[0]*.01,P[0]*.6+P[-1]*.4+n[2]*.024,P[0]*.45+P[-1]*.55+n[2]*.016],[.010,.007,.005],pl,5,'0')
        if 'rwip' in ex:
            a=ex['rwip'];P,n=s.front_at(np.linspace(a[0][0],a[1][0],5),np.linspace(a[0][1],a[1][1],5),back=True);w.sweep('car_trim',P,n,.012,.016,pl,lod='01',sink=-.004);w.pod('car_trim',P[0]+n[0]*.012,(.022,.022,.016),pl,.8,8,4,lod='0')
        # планки: нос/корма, точки, ширина, высота, цвет, уровни
        for q in ex.get('strips',[]):s.strip(q[0],q[1],q[2],q[3],hexc(*q[4]),lod=q[5] if len(q)>5 else '01')
        for q in ex.get('sides',[]):
            P=A(q[0],float);T=np.linspace(0,1,q[4] if len(q)>4 else 9);P=np.stack([np.interp(T,np.linspace(0,1,len(P)),P[:,j]) for j in(0,1)],1);Q,n=c.on_side(P[:,0],P[:,1]);k.sweep('car_trim',Q,n,q[1],q[2],hexc(*q[3]),lod='01')
        # катафоты, противотуманные, выхлоп
        for q in ex.get('refl',[]):
            u,y_,a,b=q[:4];kk=q[4] if len(q)>4 else 1;P,n=c.at(kk,np.linspace(u-a*.5,u+a*.5,4),y_);k.sweep('car_tail' if kk else 'car_head',P,n,b,.004,hexc('ffffff',0. if kk else .6),lod='01',uv2=(0,1))
        for u,y_,r in ex.get('fog',[]):
            (p,),(n,)=c.at(0,u,y_);ax=norm(A([n[0]*.3,0,-1.]));p=p+Z3*.030;k.lathe('car_head',p,ax,[[.010,0,0],[.004,r*.7,.7],[-.004,r,1.]],16,hexc('ffffff',.4),None,'01');k.lathe('car_trim',p,ax,[[-.012,r],[.010,r*1.06],[.010,r*1.18],[-.02,r*1.24]],16,hexc('8f9397',CHROME),None,'0')
        for x,y_,rx,ry,bk in ex.get('exh',[]):
            z0=c.l+bk;R=[];a=np.linspace(0,2*np.pi,17);sp=lambda q:np.sign(q)*np.abs(q)**.72
            for rr,zz in((1.,-.10),(1.,.0),(.86,.002),(.84,-.09)):R.append(np.stack([x+sp(np.cos(a))*rx*rr,y_+sp(np.sin(a))*ry*rr,0*a+z0+zz],1))
            k.sheet('car_trim',R[:2],hexc('b4b8bb',CHROME),lod='01');k.sheet('car_trim',R[1:3],hexc('c4c8cb',CHROME),Z3,lod='01');e=k.sheet('car_trim',R[2:],hexc('1c1c1d',STEEL),lod='0');e['N']*=-1;e['F']=e['F'][:,::-1];k.poly('car_trim',R[3][:-1],Z3,hexc('040404',PLAS),'01')
        for x in ex.get('fins',[[]])[0]:k.box('car_trim',(x,ex['fins'][1],c.l-ex['fins'][2]),(.012,.075,.10),pl,lod='0')
        for f in o.get('more',[]):f(s)
    # ---- детали для разлёта при столкновении
    def piece(s,phi,both=True,thick=.012,sel=None,goal=260):
        """кусок оболочки внутри phi<0 с изнанкой: режется из частой сетки и упрощается; возвращает Kit и середину"""
        import copy
        sh=copy.copy(s.sh);sh.V,sh.F,sh.L=s.sh.V.copy(),s.sh.F.copy(),s.sh.L.copy()
        if sel is not None:
            m=np.isin(sh.L,sel)
        else:m=sh.cut(phi)&(sh.L!=HOLE)
        if not m.any():return None
        u,inv=np.unique(sh.F[m],return_inverse=True);V=sh.V[u];F=inv.reshape(-1,3);L=sh.L[m];N=norm(grad(s.c.f,V,.002));L=np.where(np.isin(L,[PAINT,REC]),PAINT,PLA);(F,L),=simplify(V,N,F,L,[goal],maxlens=[.5],nw=.0004)
        k=Kit();n=N[F].sum(1);a=np.abs(n);a[:,1]=np.maximum(n[:,1],0);ch=a.argmax(1);ch=np.where(ch<2,ch,np.where(n[:,2]<0,2,3));pt=L==PAINT
        for q,sf in((pt,'car_paint'),(~pt,'car_trim')):
            if not q.any():continue
            u=np.unique(F[q]*4+ch[q][:,None]);vi=u//4;e=k.add(sf,V[vi],N[vi],[[0,1,2]],(0,0,0,0) if sf=='car_paint' else hexc('121316',PLAS),s.uvc(V[vi],u%4) if sf=='car_paint' else None,None);e['F']=np.searchsorted(u,F[q]*4+ch[q][:,None])
            e['uv2']=np.stack([(s.layer*4+u%4).astype(float) if sf=='car_paint' else 0.*u,np.ones(len(u))],1)
        u,inv=np.unique(F,return_inverse=True);e=k.add('car_trim',V[u]-N[u]*thick,-N[u],[[0,1,2]],hexc('1d1f21',PLAS));e['F']=inv.reshape(-1,3)[:,::-1]
        if both:k.mirror()
        V=np.concatenate([q['V'] for q in k.c]);c=(V.min(0)+V.max(0))*.5
        if both:c[0]=0
        k.move(t=-c);return k,c
    def parts(s):
        c=s.c;l=c.l;o=s.o;yl=min(p[1] for q in o['front_regions'] if q[0]==HEAD for p in q[1]);yt=min(p[1] for q in o['rear_regions'] if q[0]==TAIL for p in q[1]);zw=float(c.ws.pts[0,1]);R={}
        R['bumper']=s.piece(lambda p:smax(p[:,2]-c.zf+c.Ra-.02,p[:,1]-yl+.015));R['bumper_r']=s.piece(lambda p:smax(c.zr+c.Ra-.02-p[:,2],p[:,1]-min(yt-.06,.70)))
        yh=max(p[1] for q in o['front_regions'] if q[0]!=HEAD for p in q[1]);R['hood']=s.piece(lambda p:smax(p[:,2]-zw+.03,p[:,0]-float(c.fw(c.zf))+.135,-l+.10-p[:,2],yh+.03-p[:,1],c.topy(np.abs(p[:,0]),p[:,2])-.10-p[:,1]));R['lamp']=s.piece(None,False,.06,[HEAD],120);R['tail']=s.piece(None,False,.05,[TAIL],120)
        if R['tail']:
            for q in R['tail'][0].c[:1]:q['C'][:]=hexc('7a0c08',GLOSS)
        k=Kit();wheel(k,(0,0,0),c.R,o.get('tw',.235),o.get('ri',c.R-.115),o.get('rim','twin'),o.get('rimc','a9adb0'),o.get('rimd','1b1d20'));loose(k);R['wheel']=(k,A([c.fw(c.zf)-.14,c.hub,c.zf]))
        k=Kit();zm,ym,sz=o['ex']['mirror'];k.pod('car_paint',(0,0,0),sz,(0,0,0,0),.55,12,7,uv2=NOMAP,lod='0');k.chip('car_trim',(0,0,sz[2]*.86),(sz[0]*1.84,sz[1]*1.76,.02),hexc('9fa8ae',CHROME),.008,lod='0');k.rod('car_trim',[(-sz[0]*.7,-sz[1]*.7,0),(-sz[0]*1.6,-sz[1]*.9,.02)],[.028,.02],hexc('111214',PLAS),7,'0');R['mirror']=(k,A([float(c.fw(zm))+.1,ym,zm]))
        return {n:v for n,v in R.items() if v is not None}
    def meta(s):
        c=s.c;o=s.o;hd,tl=o['head'],o['tail'];m=hd['mods'][0] if hd.get('mods') else (.6,.65,.03,'');tu=hd.get('turn',(.78,m[1]))
        h,_=c.at(0,m[0],m[1]);u0,u1,y0,y1=tl['box'];t,_=c.at(1,(u0+u1)*.5,(y0+y1)*.5,.02);f,_=c.at(0,tu[0],tu[1])
        sx,_=c.on_side(-.2,float(c.be(0.))-.28);r,_=c.on_top(.40,.12);pl_,_=c.at(1,0,o.get('label',.90),.006);L=lambda p:[round(float(v),4) for v in p]
        return dict(front=-c.l,rear=c.l,w=2*float(c.fw(0)),h=s.top-.05,r=c.R,hub=c.hub,zf=c.zf,zr=c.zr,belt=float(c.be(0)),head=L(h[0]),tail=L(t[0]),turn=L(f[0]),side=L(sx[0]+A([.008,0,0])),beacon=L(r[0]+Y*.07),label=L(pl_[0]),base=c.base,seats=[L(q) for q in s.seats])
WALL=1.
def loose(k):
    """оторванное колесо: только ближний уровень, слой 6 не вращается"""
    k.c=[q for q in k.c if '0' in q['lod'] and not 2<=q['uv2'][0,0]<3]
    for q in k.c:q['uv2']=np.tile([6.,0.],(len(q['V']),1));q['lod']='0123'
def rays(f,o,d,far,w,h,st=4):
    """первое пересечение из внутренних точек сетки w*h: грубо через st пикселей, затем уточнение"""
    import cv2
    O=o.reshape(h,w,3);yy=np.minimum(np.arange(0,h+st,st),h-1);xx=np.minimum(np.arange(0,w+st,st),w-1);q=O[np.ix_(yy,xx)].reshape(-1,3);a=np.zeros(len(q));b=np.full(len(q),far)
    for _ in range(13):m=(a+b)*.5;i=f(q+d*m[:,None])<0;a=np.where(i,m,a);b=np.where(i,b,m)
    g=((a+b)*.5).reshape(len(yy),len(xx)).astype(np.float32);X_,Y_=np.meshgrid(np.arange(w)/st,np.arange(h)/st);t=cv2.remap(g,X_.astype(np.float32),Y_.astype(np.float32),cv2.INTER_LINEAR).ravel().astype(float)
    ok=f(o)<0;k=np.flatnonzero(ok);q=o[k];t=t[k];a=np.maximum(t-.012,0);b=t+.012;fa=f(q+d*a[:,None]);fb=f(q+d*b[:,None]);bad=(fa>=0)|(fb<=0)
    if bad.any():
        j=np.flatnonzero(bad);a1=np.zeros(len(j));b1=np.full(len(j),far)
        for _ in range(20):m=(a1+b1)*.5;i=f(q[j]+d*m[:,None])<0;a1=np.where(i,m,a1);b1=np.where(i,b1,m)
        a[j],b[j]=a1,b1;fa[j]=f(q[j]+d*a1[:,None]);fb[j]=f(q[j]+d*b1[:,None])
    for _ in range(4):m=a+(b-a)*np.clip(fa/(fa-fb-1e-12),.05,.95);v=f(q+d*m[:,None]);i=v<0;a=np.where(i,m,a);fa=np.where(i,v,fa);b=np.where(i,b,m);fb=np.where(i,fb,v)
    return ok,q+d*(a+(b-a)*np.clip(fa/(fa-fb-1e-12),0,1))[:,None]
def preview(b,views,name,W=960,H=600,paint=(.10,.13,.17),lod='0'):
    """лист с видами: точная нормаль и щели берутся из формы, как из карты в игре"""
    from PIL import Image
    V=[];N=[];F=[];C=[];K=[];T=[];n=0
    for q in b.k.c:
        if lod not in q['lod']:continue
        f=q['F'][lod] if isinstance(q['F'],dict) else q['F'];c=q['C'][:,:3]**2.2;a=q['C'][:,3];sf=q['sf'];code=np.round(a*10).astype(int);kd=np.zeros(len(a),int);u=q['uv2'][0,0]
        if sf=='car_paint':c=np.where(a[:,None]>.5,c,A(paint));kd[:]=1
        elif sf=='car_trim':
            kd=np.select([code==1,code==5,code==4],[1,3,1],0);c=np.where((code==10)[:,None],.3,c)
            if 2<=u<3 or 4<=u<5:continue
        elif sf=='car_glass':
            if q['C'][0,0]>.4:continue
            kd[:]=2;c=c*0+.02
        elif sf=='car_tail':c=c*0+A([.35,.01,.01]);kd[:]=1
        elif sf=='car_head':
            e=[(code==j)[:,None] for j in(3,2,5,1,6)];c=np.select(e,[A([.95,.95,.95]),A([.25,.27,.30]),A([.6,.6,.62]),A([.01,.01,.012]),A([.8,.35,.05])],.5);kd=np.select([code==3,code==5],[4,3],1)
        V.append(q['V']);N.append(q['N']);F.append(f+n);C.append(c);K.append(kd[f[:,0]]);T.append(np.full(len(f),sf in('car_paint','car_glass') and isinstance(q['F'],dict) and b.c is not None));n+=len(q['V'])
    tri=dict(V=np.concatenate(V),N=np.concatenate(N),F=np.concatenate(F),C=np.concatenate(C),K=np.concatenate(K),T=np.concatenate(T))
    def tint(p,nn,col,kd,m):
        q=p[m].copy();sx=np.where(q[:,0]<0,-1.,1.);q[:,0]=np.abs(q[:,0]);g=norm(grad(b.c.f,q,.0025));e=g.copy();e[:,0]*=sx;nn[m]=e
        lac=kd[m]==1;d=b.seam(q[lac],g[lac]);i=np.flatnonzero(m)[lac];col[i]*=ss(.0010,.0032,d)[:,None];return col
    tri['tint']=tint;ims=[shot(tri,A(e,float),a,f,W,H) for e,a,f in views];r=[np.hstack(ims[i:i+2]) for i in range(0,len(ims)-1,2)]
    if len(ims)%2:r.append(np.hstack([ims[-1],ims[-1]*0]) if len(ims)>1 else ims[-1])
    Image.fromarray(np.vstack(r)).save(name)
