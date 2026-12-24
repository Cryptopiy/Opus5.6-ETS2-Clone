"""Деревья: скелет растёт к точкам света (space colonization), на концы ветвей садятся побеги из spray.jpg,
для каждой вершины считается затенённость кроны. Пишет trees.bin/json и виды для дальнего плана trees_a.jpg, trees_b.png.
Запуск: python tools/botany/trees.py [порода ...] [--view=папка] [--draft]. Без имён собирает всё и пишет файлы."""
import os,sys,math,json,time,numpy as np,cv2
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates,gaussian_filter
from concurrent.futures import ProcessPoolExecutor
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))));OUT=R+'/src/assets/claude/';F=np.float32
CELL=json.load(open(OUT+'spray.json')) if os.path.exists(OUT+'spray.json') else {}
UP=np.array((0,1.,0));unit=lambda v:v/(np.linalg.norm(v,axis=-1,keepdims=True)+1e-9);lerp=lambda a,b,t:a+(b-a)*t;cl=lambda x:min(1.,max(0.,x))
class Leaves:
    """Карточки: корень, рост, вбок, имя клетки, масштаб, изгиб."""
    def __init__(s):s.l=[]
    def add(s,o,d,r,cell,k=1.,curl=.06,flip=False,tone=1.):s.l.append((np.asarray(o,float),unit(np.asarray(d,float)),unit(np.asarray(r,float)),cell,k,curl,flip,tone))
    def mesh(s,rows=2):
        n=len(s.l);V=(rows+1)*2;P=np.zeros((n,V,3));U=np.zeros((n,V,2));N=np.zeros((n,3));Fl=np.zeros((n,V));T=np.zeros(n);X=[]
        for i,(o,d,r,c,k,curl,flip,tone) in enumerate(s.l):
            q=CELL[c];w,h=q['size'];rx,ry=q['root'];r=unit(r-d*np.dot(r,d));m=np.cross(r,d);N[i]=m;T[i]=tone;u0,v0,u1,v1=q['uv']
            if flip:u0,u1=u1,u0;rx=w-rx
            for j in range(rows+1):
                f=j/rows;a=o+d*((f*h-ry)*k)+m*(curl*h*k*(f*(1.35-f)*1.9-f*f*1.1))
                P[i,j*2]=a-r*(rx*k);P[i,j*2+1]=a+r*((w-rx)*k);U[i,j*2]=(u0,lerp(v0,v1,f));U[i,j*2+1]=(u1,lerp(v0,v1,f));Fl[i,j*2:j*2+2]=f
        for j in range(rows):X+=[j*2,j*2+1,j*2+3,j*2,j*2+3,j*2+2]
        I=(np.arange(n)[:,None]*V+np.array(X)[None]).astype(np.uint32);return P,U,N,Fl,T,I
class Wood:
    def __init__(s):s.P=[];s.N=[];s.U=[];s.I=[];s.S=[];s.n=0
    def tube(s,pts,rad,sides,vs=1.,shade=.75):
        pts=np.asarray(pts,float);m=len(pts)
        if m<2:return
        d=unit(np.gradient(pts,axis=0));ref=np.array((0,0,1.)) if abs(d[0][2])<.8 else np.array((1.,0,0));L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))];a=np.linspace(0,2*np.pi,sides+1)
        s0=unit(np.cross(ref,d));t0=np.cross(d,s0);ring=np.cos(a)[None,:,None]*s0[:,None]+np.sin(a)[None,:,None]*t0[:,None];P=pts[:,None]+ring*np.asarray(rad)[:,None,None]
        s.P.append(P.reshape(-1,3));s.N.append(ring.reshape(-1,3));per=max(1,round(2*np.pi*rad[0]/vs*1.0));U=np.stack([np.broadcast_to(a/(2*np.pi)*per,(m,sides+1)),np.broadcast_to((L/vs)[:,None],(m,sides+1))],-1);s.U.append(U.reshape(-1,2));s.S.append(np.full(m*(sides+1),shade))
        i=np.arange(m-1)[:,None]*(sides+1)+np.arange(sides)[None]+s.n;b=i+sides+1;s.I.append(np.stack([i,b,i+1,i+1,b,b+1],-1).reshape(-1));s.n+=m*(sides+1)
    def mesh(s):
        if not s.n:return np.zeros((0,3)),np.zeros((0,3)),np.zeros((0,2)),np.zeros(0),np.zeros(0,np.uint32)
        return np.concatenate(s.P),np.concatenate(s.N),np.concatenate(s.U),np.concatenate(s.S),np.concatenate(s.I).astype(np.uint32)
def colonize(rng,goal,start,step,infl,kill,up=.12,jitter=.12,iters=260,sag=0.):
    P=[np.asarray(p,float) for p,_ in start];A=[a for _,a in start];alive=goal.copy();
    for it in range(iters):
        if not len(alive):break
        tree=cKDTree(np.array(P));d,i=tree.query(alive);ok=d<infl
        if not ok.any():
            infl*=1.35
            if infl>40:break
            continue
        n=len(P);S=np.zeros((n,3));np.add.at(S,i[ok],unit(alive[ok]-np.array(P)[i[ok]]));who=np.unique(i[ok]);fresh=[]
        for w in who:
            v=S[w]
            if np.linalg.norm(v)<1e-3:continue
            q=unit(v);b=unit(P[w]-P[A[w]]) if A[w]>=0 else UP;q=unit(q+b*.35+UP*(up-sag*max(0,np.hypot(*P[w][[0,2]])-1.))+rng.normal(0,jitter,3));p=P[w]+q*step;fresh.append((p,w))
        if not fresh:break
        Q=np.array([f[0] for f in fresh]);dd,_=tree.query(Q);keep=dd>step*.42;Q=Q[keep]
        if not len(Q):break
        for p,(f,w),k in zip([f[0] for f in fresh],fresh,keep):
            if k:P.append(p);A.append(w)
        dk,_=cKDTree(Q).query(alive);alive=alive[dk>kill]
    return np.array(P),np.array(A)
def radii(P,A,tip,power=2.18):
    n=len(P);r=np.zeros(n);tips=np.zeros(n,int)
    for i in range(n-1,-1,-1):
        if tips[i]==0:tips[i]=1;r[i]=tip**power
        if A[i]>=0:r[A[i]]+=r[i];tips[A[i]]+=tips[i]
    return r**(1/power),tips
def chains(P,A,r):
    n=len(P);kids=[[] for _ in range(n)]
    for i in range(n):
        if A[i]>=0:kids[A[i]].append(i)
    res=[];todo=[(-1,i) for i in range(n) if A[i]<0]
    while todo:
        a,i=todo.pop();c=[a] if a>=0 else [];c.append(i)
        while kids[i]:
            k=sorted(kids[i],key=lambda q:-r[q]);todo+=[(i,q) for q in k[1:]];i=k[0];c.append(i)
        res.append(c)
    return res
def smooth(p,n=1):
    p=p.copy()
    for _ in range(n):
        if len(p)>2:p[1:-1]=p[1:-1]*.5+(p[:-2]+p[2:])*.25
    return p
def limbs(P,A,r,lo,thick=1.,base=None,bark=1.):
    w=Wood()
    for c in chains(P,A,r):
        q=smooth(P[c],2);rr=r[c].copy()
        if A[c[0]]>=0 or len(c)>1 and A[c[1]]==c[0] and c[0]!=0:rr[0]=min(rr[0],rr[min(1,len(rr)-1)]*1.25)
        keep=[0];
        for i in range(1,len(c)):
            if rr[i]<lo and i>1:break
            if i-keep[-1]>=(1 if rr[i]>.06 else 2) or i==len(c)-1:keep.append(i)
        if len(keep)<2 or rr[keep[0]]<lo:continue
        R0=rr[keep]*thick
        if base is not None and c[0]==0:R0[0]*=1.55;R0[1]*=1.12
        w.tube(q[keep],R0,10 if R0[0]>.09 else 6 if R0[0]>.035 else 4 if R0[0]>.016 else 3,.8,bark)
    return w
def dirs(n):
    i=np.arange(n)+.5;y=1-2*i/n;a=np.pi*(1+5**.5)*i;q=np.sqrt(1-y*y);return np.stack([np.cos(a)*q,y,np.sin(a)*q],-1)
def shade(Q,centres,area,cell,span,k=.52,nd=54):
    """Доля неба и среднее открытое направление в точках Q при листве area (м2) в точках centres."""
    lo=centres.min(0)-cell*3;dim=np.ceil((centres.max(0)+cell*3-lo)/cell).astype(int)+1;g=np.zeros(dim);ix=np.round((centres-lo)/cell).astype(int);np.add.at(g,tuple(ix.T),area/cell**3);g=gaussian_filter(g,.75)
    D=dirs(nd);W=np.where(D[:,1]>-.05,.42+.58*np.clip(D[:,1],0,1),.13);T=np.zeros((len(Q),nd));ts=np.arange(.7*cell,span,cell*.9)
    for j,d in enumerate(D):
        s=0
        for t in ts:s=s+map_coordinates(g,((Q+d*t-lo)/cell).T,order=1,mode='constant')
        T[:,j]=np.exp(-k*s*cell*.9)
    return (T*W).sum(1)/W.sum(),unit((T*W)@D)
def pack(kind,L0,L1,W0,W1,Hm,cell,span,tone=(.22,1.1),bend=.30):
    """Единичное дерево: высота 1. Возвращает две детализации с цветом затенения и нормалями."""
    res=[];area=lambda l:np.array([CELL[c]['size'][0]*CELL[c]['size'][1]*k*k*.42 for _,_,_,c,k,_,_,_ in l.l]);P,U,N,Fl,T,I=L0.mesh();cen=P.mean(1);ar=area(L0);axis=np.array((cen[:,0].mean(),0,cen[:,2].mean()));mid=np.array((axis[0],np.average(cen[:,1]),axis[2]));ref=None
    for lod,(l,w) in enumerate(((L0,W0),(L1,W1))):
        P,U,N,Fl,T,I=l.mesh(2 if lod==0 else 1);n,V=P.shape[:2];ao,op=shade(P.reshape(-1,3),cen,ar,cell,span);ref=ref or np.percentile(ao,92);ao=np.clip(ao/ref,0,1.05)
        # Дальняя крона не должна распадаться на отдельные «листья»: тень внутри карточки мягче.
        if lod:ao=(ao.reshape(n,V)*.45+ao.reshape(n,V).mean(1,keepdims=True)*.55).reshape(-1)
        sh=lerp(tone[0],tone[1],ao**.85)*np.repeat(T,V)
        c=np.repeat(P.mean(1),V,0);side=np.sign((N*(c[::V]-mid)).sum(1));side[side==0]=1;nn=unit(op*(1-bend)+np.repeat(N*side[:,None],V,0)*bend*.7+unit(P.reshape(-1,3)-mid)*bend*.6+UP*.12)
        wp,wn,wu,ws,wi=w.mesh();
        if len(wp):wa,_=shade(wp,cen,ar,cell,span);ws=ws*lerp(.22,1.05,np.clip(wa/ref,0,1))
        pos=np.r_[P.reshape(-1,3),wp]/Hm;nor=np.r_[nn,wn];uv=np.r_[U.reshape(-1,2),wu];col=np.r_[sh,ws];part=np.r_[np.zeros(n*V),np.ones(len(wp))];flut=np.r_[Fl.reshape(-1),np.zeros(len(wp))];idx=np.r_[I.reshape(-1),wi+n*V];res.append(dict(pos=pos.astype(F),nor=nor.astype(F),uv=uv.astype(F),shade=col.astype(F),part=part.astype(F),flut=flut.astype(F),idx=idx.astype(np.uint32),leaf=n*V))
    r=np.abs(res[0]['pos'][:,[0,2]]);return dict(kind=kind,lods=res,Hm=Hm,w=float(np.ceil((np.hypot(r[:,0],r[:,1])).max()*2*1.02*100)/100))
def cluster(rng,L0,count,cells,grow=1.,curl=.05,out=.6,pad=.75,low=.45):
    """Дальняя детализация: побеги собираются в группы, каждую держат две крупные ветви."""
    from scipy.cluster.vq import kmeans2
    o=np.array([a[0]+a[1]*CELL[a[3]]['size'][1]*a[4]*.5 for a in L0.l]);d=np.array([a[1] for a in L0.l]);np.random.seed(5);c,lab=kmeans2(o,count,minit='++',seed=5);l=Leaves();mid=o.mean(0)
    for i in range(count):
        q=lab==i
        if not q.any():continue
        g=unit(unit(d[q].sum(0))*(1-out)+unit((c[i]-mid)*np.array((1,.6,1)))*out+rng.normal(0,.22,3));rad=max(low,np.sqrt(((o[q]-c[i])**2).sum(1).mean()))
        for j in range(2):
            cell=cells[rng.integers(len(cells))];h=CELL[cell]['size'][1];k=min(1.5,(rad*2.0+pad)/h)*grow*rng.uniform(.9,1.1);r=np.cross(g,rng.normal(0,1,3)) if j==0 else np.cross(g,r);l.add(c[i]-g*h*k*.52+rng.normal(0,.12*low,3),g,r,cell,k,curl,rng.random()<.5,rng.uniform(.9,1.1))
    return l
def lobes(rng,n,blobs,shell=.55):
    """Точки света внутри объединения сфер (x,y,z,rx,ry), гуще у поверхности."""
    B=np.array(blobs,float);w=B[:,3]**2*B[:,4];k=rng.choice(len(B),n,p=w/w.sum());v=unit(rng.normal(0,1,(n,3)));r=rng.random(n)**(1/3);r=np.where(rng.random(n)<shell,.72+.28*r,r);return B[k,:3]+v*r[:,None]*B[k][:,[3,4,3]]
def foliate(rng,P,A,r,tips,cells,most,count,size=(.85,1.15),out=.25,down=0.,curl=.07,twin=.5,mid=None):
    """Побеги на тонких концах: направление ветви, немного наружу и к небу."""
    l=Leaves();pick=np.where((tips<=most)&(A>=0))[0];w=1./tips[pick];pick=rng.choice(pick,min(count,len(pick)),replace=False,p=w/w.sum()) if len(pick)>count else np.r_[pick,rng.choice(pick,count-len(pick),p=w/w.sum())];c=P.mean(0) if mid is None else np.asarray(mid)
    for i in pick:
        b=unit(P[i]-P[A[i]]);o=unit(P[i]-c);d=unit(b*(1-out)+o*out+UP*(.12-down)+rng.normal(0,.36,3));m=unit(o*.7+UP*.75+rng.normal(0,.80,3));rr=np.cross(d,m);l.add(P[i]-d*.12,d,rr,cells[rng.integers(len(cells))],rng.uniform(*size),curl*rng.uniform(-1.2,2.4),rng.random()<.5,rng.uniform(.93,1.07))
    return l
def trunk(h,step,sway,rng,lean=(0,0)):
    n=max(2,int(h/step));a=rng.uniform(0,6.28);return [(np.array((sway*math.sin(i/n*2.3+a)*i/n+lean[0]*i/n*h,i/n*h,sway*math.cos(i/n*2.9+a)*i/n+lean[1]*i/n*h)),i-1) for i in range(n+1)]
# --- породы ----------------------------------------------------------------------------------
def leafy(kind,seed,Hm,blobs,bole,cells,far,n0,n1,goals=1900,step=.32,infl=3.2,kill=.62,tip=.0075,down=0.,sway=.25,cell=.5,size=(.85,1.2),most=2,thick=1.,sag=0.,out=.3,tone=(.20,1.1),stems=None,low=None,bark=1.,jitter=.13):
    rng=np.random.default_rng(seed);G=lobes(rng,goals,blobs);G=G[G[:,1]>(low if low is not None else bole*.75)];start=stems(rng) if stems else trunk(bole,step,sway,rng);P,A=colonize(rng,G,start,step,infl,kill,jitter=jitter,sag=sag);r,t=radii(P,A,tip);B=np.array(blobs,float);mid=np.average(B[:,:3],axis=0,weights=B[:,3]**2)*np.array((1,.92,1))
    L0=foliate(rng,P,A,r,t,cells,most,n0,size,out,down,mid=mid);L1=cluster(rng,L0,n1,far,out=.45 if not down else .15,pad=.42 if Hm>6 else .17*Hm,low=.36 if Hm>6 else .05*Hm);return pack(kind,L0,L1,limbs(P,A,r,.016 if Hm>6 else .007,thick,True,bark),limbs(P,A,r,.045 if Hm>6 else .02,thick,True,bark),Hm,cell,Hm*.55,tone)
def ring(rng,n,rad,y,r,ry,wob=.2):a=rng.uniform(0,6.28);return [(math.cos(a+i*6.283/n)*rad*(1+wob*rng.uniform(-1,1)),y+rng.uniform(-1,1)*wob*ry,math.sin(a+i*6.283/n)*rad*(1+wob*rng.uniform(-1,1)),r*rng.uniform(.85,1.2),ry*rng.uniform(.85,1.2)) for i in range(n)]
def oak(k):g=np.random.default_rng(3);return leafy(k,5,13.,[(0,7.4,0,3.3,3.9)]+ring(g,7,3.3,5.0,1.9,1.7)+ring(g,6,3.1,7.6,1.8,1.6)+ring(g,4,1.9,10.0,1.8,1.6)+[(.4,11.4,-.3,1.5,1.4)],2.2,['oak0','oak1'],['oakB','oakB','oak1'],4300,680,3600,size=(.52,.92),tone=(.26,1.08),low=2.1,tip=.0105,sway=.10)
def maple(k):g=np.random.default_rng(8);return leafy(k,23,15.,[(0,8.6,0,2.5,4.8)]+ring(g,6,2.3,5.2,1.7,2.0)+ring(g,5,2.1,8.4,1.6,1.9)+ring(g,3,1.2,11.6,1.4,1.7)+[(.2,13.4,.2,1.1,1.4)],2.4,['maple0','maple1'],['mapleB','mapleB','maple1'],4300,660,3400,size=(.50,.90),tone=(.26,1.08),low=2.3,tip=.0100,sway=.12)
def birch(k):g=np.random.default_rng(4);return leafy(k,41,15.,[(0,9.0,0,1.7,5.2)]+ring(g,5,1.8,6.2,1.2,2.1)+ring(g,5,1.5,9.6,1.1,1.9)+ring(g,3,.8,12.4,.8,1.4)+[(.1,14.0,0,.55,1.0)],3.0,['birch0','birch1'],['birchB','birchB','birch0'],3300,540,2600,size=(.46,.84),down=.75,sag=.10,sway=.35,cell=.45,tip=.0082,out=.15,tone=(.34,1.08),bark=2.,low=2.9)
def shrub(k,seed,Hm,rad,cells,far,n0,n1,size):
    g=np.random.default_rng(seed+1);b=[(0,Hm*.45,0,rad*.72,Hm*.44)]+ring(g,8,rad*.68,Hm*.17,rad*.36,Hm*.17)+ring(g,6,rad*.60,Hm*.36,rad*.46,Hm*.32)+ring(g,3,rad*.34,Hm*.68,rad*.40,Hm*.26)
    def stems(rng):
        s=[(np.zeros(3),-1)]
        for i in range(7):a=i*.9+rng.random();d=unit(np.array((math.cos(a)*.5,1,math.sin(a)*.5)));s.append((d*Hm*.09,0))
        return s
    return leafy(k,seed,Hm,b,.1,cells,far,n0,n1,900,Hm*.052,Hm*.5,Hm*.085,.0034,stems=stems,low=.02*Hm,cell=Hm*.075,size=size,tone=(.24,1.1),out=.45)
def pine(k):
    g=np.random.default_rng(12);b=ring(g,5,2.3,12.6,1.5,.8)+ring(g,5,2.0,10.4,1.4,.7)+ring(g,4,1.4,14.6,1.3,.8)+[(.2,16.2,0,1.3,.9),(1.9,8.6,.6,1.1,.5),(-1.6,7.6,-1.,.9,.45)];return leafy(k,77,17.,b,7.2,['pine0','pine1'],['pineB'],1700,380,1300,down=-.35,sway=.28,cell=.45,tip=.0085,size=(1.05,1.5),tone=(.26,1.1),most=2,bark=3.,low=6.5,jitter=.16)
def spruce(k,seed,Hm,rad,base,gap,dens=1.,ragged=.12):
    rng=np.random.default_rng(seed);L0,L1,W0,W1=Leaves(),Leaves(),Wood(),Wood();lean=rng.normal(0,.012,2)*Hm;ax=lambda y:np.array((lean[0]*(y/Hm)**2,y,lean[1]*(y/Hm)**2));ys=np.linspace(-.25,Hm*.985,14);rr=lambda y:.0125*Hm*(1-.96*max(0,y)/Hm)+(.05 if y<.1 else 0)+.004;W0.tube([ax(y) for y in ys],[rr(y) for y in ys],10,.8,.8);W1.tube([ax(y) for y in ys[::2]],[rr(y) for y in ys[::2]],6,.8,.8)
    y=base*Hm;spin=0
    while y<Hm*.955:
        f=y/Hm;n=5 if f>.8 else 6 if f>.35 else 7;spin+=2.4+rng.normal(0,.3);reach=rad*(1-f)**.80*(1+.12*math.sin(y*1.9+seed))*(1-.22*max(0,1-(f-base)/.12))+.16
        for j in range(n):
            if f<.45 and rng.random()<gap*(1-f*1.6):continue
            a=spin+(j+rng.uniform(-.25,.25))/n*2*np.pi;L=reach*rng.uniform(1-ragged*2.2,1+ragged);d=np.array((math.cos(a),0,math.sin(a)));s=np.array((-math.sin(a),0,math.cos(a)));p0=lerp(-.40,.62,f**1.25)+rng.normal(0,.08);curve=lerp(.62,.05,f);o=ax(y+rng.uniform(-.14,.14));pts=[o];m=max(3,int(L/.3));
            for i in range(m):t=p0-.10*math.sin(i/m*3.1)+curve*(i/m)**2;pts.append(pts[-1]+(d*math.cos(t)+UP*math.sin(t))*L/m)
            pts=np.array(pts);q3=pts[[0,m//2,m]] if L>1.6 else pts[[0,m]];(f<.72) and W0.tube(q3,np.linspace(.022*(L/3)**.7+.004,.004,len(q3)),3,.8,.55);tang=unit(np.gradient(pts,axis=0))
            at=lambda u:(pts[min(m,int(u*m))],tang[min(m,int(u*m))])
            # Flat sprays along the bough and curtains hanging from it.
            c=max(1,int(round(L/.52*dens)))
            for i in range(c):
                u=(i+.15)/c*.80;q,t=at(u);kk=lerp(1.05,.62,u)*min(1.05,.42+L*.24)*rng.uniform(.86,1.14);roll=rng.normal(0,.34);r=s*math.cos(roll)+UP*math.sin(roll);L0.add(q,t+s*rng.normal(0,.22)-UP*.06,r,('fir0','fir1')[rng.integers(2)],kk,-.05,rng.random()<.5,rng.uniform(.86,1.14))
                if i%2==0 or f<.5:q,t=at(min(1,u+.1));L0.add(q,t,-UP+s*rng.normal(0,.42),('fir2','fir3')[rng.integers(2)],kk*rng.uniform(.75,1.05),.03,False,rng.uniform(.80,1.05))
            q,t=at(.86);L0.add(q-t*.30,t+UP*.10,s,'fir1',min(.75,.32+L*.16),-.04,rng.random()<.5,1.12)
            kk=L/2.62*1.10;L1.add(o,at(.5)[1],s*math.cos(.25)+UP*math.sin(rng.normal(0,.3)),'firB',kk,-.05,rng.random()<.5,rng.uniform(.92,1.1))
            if j%2==0 or f<.6:L1.add(o+d*.1,at(.6)[1],-UP+s*rng.normal(0,.5),'firC',kk*1.02,.03,False,rng.uniform(.8,1.))
        y+=lerp(.50,.30,f)*(Hm/18)**.5/dens**.3
    for j in range(5):a=j*np.pi/5;L0.add(ax(Hm*.945),UP,(math.cos(a),0,math.sin(a)),'fir4',Hm*.055,0,j%2==0,1.1);j<2 and L1.add(ax(Hm*.93),UP,(math.cos(a*2.5),0,math.sin(a*2.5)),'fir4',Hm*.07,0,False,1.1)
    return pack(k,L0,L1,W0,W1,Hm,.5,rad*2.4,(.16,1.12),.42)
KINDS=[('spruce0',lambda k:spruce(k,11,21.,4.0,.03,0,1.)),('spruce1',lambda k:spruce(k,29,22.,3.35,.07,.10,1.,.16)),('spruce2',lambda k:spruce(k,47,22.,3.45,.24,.38,.95,.2)),('oak',oak),('maple',maple),('birch',birch),('hazel',lambda k:shrub(k,61,3.4,2.0,['hazel0','hazel1'],['hazelB'],820,120,(.60,.86))),('elm',lambda k:shrub(k,83,2.3,1.5,['elm0','elm1'],['elmB'],760,110,(.56,.80))),('pine',pine)]
# --- виды для дальнего плана: ортографическая отрисовка с буфером глубины -------------------------------
TEX=None
def textures():
    global TEX
    if TEX is None:
        lin=lambda a:np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4);c=lin(cv2.imread(OUT+'spray.jpg')[...,::-1].astype(F)/255).astype(F);a=cv2.imread(OUT+'spray_a.jpg')[...,::-1].astype(F)/255;b=lin(cv2.imread(OUT+'bark.jpg')[...,::-1].astype(F)/255).astype(F);H,W=c.shape[:2];lv=[(c,a)]
        for _ in range(4):c=cv2.resize(c,None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA);a=cv2.resize(a,None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA);lv.append((c,a))
        TEX=(lv,b,b.reshape(-1,3).mean(0))
    return TEX
def raster(tree,ang,w,h,ss=2,lod=0,wide=None):
    """Возвращает цвет с затенением, нормаль в осях вида, покрытие. Низ кадра соответствует y=0, верх 1.02."""
    lv,bark,bmean=textures();g=tree['lods'][lod];W,H=w*ss,h*ss;wide=wide or tree['w'];sx,sy=W/wide,H/1.02;ri=np.array((math.cos(ang),0,-math.sin(ang)));vi=np.array((math.sin(ang),0,math.cos(ang)));C=np.zeros((H,W,3),F);N=np.zeros((H,W,3),F);Z=np.full((H,W),-9.,F);A=np.zeros((H,W),bool)
    pos=g['pos'];X=pos@ri*sx+W/2;Y=H-pos[:,1]*sy;D=pos@vi;nv=np.stack([g['nor']@ri,g['nor'][:,1],g['nor']@vi],-1);n=g['leaf'];ix=g['idx'];wood=ix[ix.reshape(-1,3).min(1).repeat(3)>=n].reshape(-1,3);tone=np.array({2:(1.,1.,1.)}.get(0,(1,1,1)),F)
    for t in wood:
        x,y=X[t],Y[t];x0,x1,y0,y1=int(max(0,x.min())),int(min(W-1,x.max()+1)),int(max(0,y.min())),int(min(H-1,y.max()+1))
        if x1<x0 or y1<y0:continue
        det=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0])
        if abs(det)<1e-6:continue
        gx,gy=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5);b=((gx-x[0])*(y[2]-y[0])-(x[2]-x[0])*(gy-y[0]))/det;c=((x[1]-x[0])*(gy-y[0])-(gx-x[0])*(y[1]-y[0]))/det;a=1-b-c;z=a*D[t[0]]+b*D[t[1]]+c*D[t[2]];nz=a*nv[t[0],2]+b*nv[t[1],2]+c*nv[t[2],2];S=np.s_[y0:y1+1,x0:x1+1];ok=(a>=-.002)&(b>=-.002)&(c>=-.002)&(z>Z[S])&(nz>-.05)
        if not ok.any():continue
        q=ok[...,None];sh=(a*g['shade'][t[0]]+b*g['shade'][t[1]]+c*g['shade'][t[2]]);kind=np.floor(sh.max()/1.12) if False else 0;Z[S]=np.where(ok,z,Z[S]);u=a*g['uv'][t[0],0]+b*g['uv'][t[1],0]+c*g['uv'][t[2],0];v=a*g['uv'][t[0],1]+b*g['uv'][t[1],1]+c*g['uv'][t[2],1];bh,bw=bark.shape[:2];tx=bark[(v*bh).astype(int)%bh,(u*bw).astype(int)%bw]*.8
        C[S]=np.where(q,woody(tx,tree['kind'],u,v,pos[t].mean(0)[1])*sh[...,None],C[S]);N[S]=np.where(q,np.stack([a*nv[t[0],i]+b*nv[t[1],i]+c*nv[t[2],i] for i in range(3)],-1),N[S]);A[S]|=ok
    TH,TW=lv[0][0].shape[:2];q=ix[ix.reshape(-1,3).max(1).repeat(3)<n].reshape(-1,6)
    for t in q:
        a,b,c,d=t[0],t[1],t[5],t[2];x,y=X[[a,b,c]],Y[[a,b,c]];det=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0]);u0,v0=g['uv'][a];u1,v1=g['uv'][d];pw,ph=abs(u1-u0)*TW,abs(v1-v0)*TH
        if abs(det)<pw*ph*.004*0+1.5:continue
        gn=np.cross(pos[b]-pos[a],pos[c]-pos[a]);face=abs(gn@vi)/(np.linalg.norm(gn)+1e-12)
        if face<.24:continue
        l=int(min(4,max(0,round(.5*math.log2(max(1e-6,pw*ph/abs(det)))))));tc,ta=lv[l];f=.5**l;xx=[X[k] for k in (a,b,c,d)];yy=[Y[k] for k in (a,b,c,d)];x0,x1,y0,y1=int(max(0,min(xx))),int(min(W-1,max(xx)+1)),int(max(0,min(yy))),int(min(H-1,max(yy)+1))
        if x1<x0 or y1<y0:continue
        # screen -> card coordinates -> texture
        i11,i12,i21,i22=(y[2]-y[0])/det,-(x[2]-x[0])/det,-(y[1]-y[0])/det,(x[1]-x[0])/det;px=x0+.5-x[0];py=y0+.5-y[0];S0=i11*px+i12*py;T0=i21*px+i22*py;U0=u0*TW*f;V0=(1-v0)*TH*f;du=(u1-u0)*TW*f;dv=-(v1-v0)*TH*f;M=np.array([[du*i11,du*i12,U0+du*S0-.5],[dv*i21,dv*i22,V0+dv*T0-.5]],np.float64);sz=(x1-x0+1,y1-y0+1);fl=cv2.INTER_LINEAR|cv2.WARP_INVERSE_MAP
        gx=np.arange(sz[0],dtype=F);gy=np.arange(sz[1],dtype=F)[:,None];s=S0+i11*gx+i12*gy;v=T0+i21*gx+i22*gy;ins=(s>=0)&(s<=1)&(v>=0)&(v<=1)
        if not ins.any():continue
        z=D[a]+s*(D[b]-D[a])+v*(D[c]-D[a]);R0=np.s_[y0:y1+1,x0:x1+1];ins&=z>Z[R0]
        if not ins.any():continue
        aux=cv2.warpAffine(ta,M,sz,flags=fl,borderMode=cv2.BORDER_REPLICATE);ok=ins&(aux[...,1]>.40-.05*l)
        if not ok.any():continue
        tex=cv2.warpAffine(tc,M,sz,flags=fl,borderMode=cv2.BORDER_REPLICATE);e=ok[...,None];sh=(1-v)*g['shade'][a]+v*g['shade'][c];r3=unit(pos[b]-pos[a])*np.sign(u1-u0);d3=unit(pos[c]-pos[a]);rv=np.array((r3@ri,r3[1],r3@vi));dv3=np.array((d3@ri,d3[1],d3@vi));nn=((1-v)[...,None]*nv[a]+v[...,None]*nv[c])+((aux[...,0:1]*2-1)*rv+(aux[...,2:3]*2-1)*dv3)*.85
        Z[R0]=np.where(ok,z,Z[R0]);C[R0]=np.where(e,tex*sh[...,None],C[R0]);N[R0]=np.where(e,nn,N[R0]);A[R0]|=ok
    return C,unit(N)*A[...,None],A.astype(F)
def woody(tx,kind,u,v,y):
    """Кора: берёза белая с чёрными чечевичками, сосна выше середины рыжая."""
    if kind=='birch':m=((np.sin(v*61+np.sin(u*9)*3)+np.sin(v*23+u*5))>1.15);return np.where(m[...,None],np.array((.05,.045,.04),F),np.array((.52,.50,.46),F)*(.75+tx.mean(-1,keepdims=True)*1.6))
    if kind=='pine':k=cl((y-.28)/.25);return tx*np.array((1+.9*k,1-.05*k,1-.45*k),F)*(1+.6*k)
    return tx
def lit(C,N,A,sky=(.62,.72,.86),sun=(3.1,2.8,2.4),dir_=(-.55,.62,.56),bg=(.60,.68,.76)):
    d=np.array(dir_)/np.linalg.norm(dir_);nl=np.clip((N*d).sum(-1),0,1)[...,None];amb=np.array(sky)*(.55+.45*N[...,1:2])+np.array((.10,.12,.06));c=C*(np.array(sun)*(nl*.85+.10)+amb)*1.25;c=c*(1+c/6)/(1+c);a=A[...,None];c=np.clip(c,0,1)**(1/2.2);return c*a+np.array(bg)*(1-a)
def shrink(C,N,A,ss):
    s=(C.shape[1]//ss,C.shape[0]//ss);a=cv2.resize(A,s,interpolation=cv2.INTER_AREA);d=np.maximum(a,1e-3)[...,None];return cv2.resize(C*A[...,None],s,interpolation=cv2.INTER_AREA)/d,unit(cv2.resize(N*A[...,None],s,interpolation=cv2.INTER_AREA)/d),a
CW,CH=256,512
def build(i):
    name,fn=KINDS[i];t=time.time();tree=fn(name)
    if '--mesh' in sys.argv:return tree,None,time.time()-t
    v=[shrink(*raster(tree,f/8*2*np.pi,CW,CH,3),3) for f in range(8)];return tree,v,time.time()-t
def dilate(rgb,a,rad=(3,7,15,31,63,127)):
    ok=a>.03;f,w=rgb*a[...,None],a.copy();out=np.where(ok[...,None],rgb,0)
    for r in rad:
        b=cv2.blur(f,(r,r));bw=cv2.blur(w,(r,r));z=(~ok)&(bw>.006);out[z]=b[z]/bw[z][:,None];ok=ok|z
    out[~ok]=f.reshape(-1,f.shape[-1]).sum(0)/max(a.sum(),1);return out
def main():
    names=[a for a in sys.argv[1:] if not a.startswith('--')];view=next((a[7:] for a in sys.argv if a.startswith('--view=')),None)
    if view:
        for n in names or [k[0] for k in KINDS]:
            t=time.time();tree=dict(KINDS)[n](n);wide=max(tree['w'],.5);im=[]
            for lod,(w,h) in ((0,(int(900*wide/1.02),900)),(1,(int(900*wide/1.02),900))):im.append(lit(*shrink(*raster(tree,.6,w,h,2,lod,wide),2)))
            im.append(np.pad(lit(*shrink(*raster(tree,.6,int(150*wide/1.02),150,3,0,wide),3)),((750,0),(0,0),(0,0)),constant_values=.7));v=np.concatenate(im,1);cv2.imwrite(f'{view}/tree-{n}.jpg',(np.clip(v[...,::-1],0,1)*255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,92]);print(n,'w',tree['w'],[(len(l['idx'])//3,len(l['pos'])) for l in tree['lods']],'%.1f c'%(time.time()-t),flush=True)
        return
    jobs=int(os.environ.get('JOBS','4'));cv2.setNumThreads(1)
    if jobs==1:done=[build(i) for i in range(len(KINDS))]
    else:
        with ProcessPoolExecutor(jobs) as ex:done=list(ex.map(build,range(len(KINDS))))
    blob=[];at=0;meta=[]
    def put(a):
        nonlocal at
        b=a.tobytes();b+=bytes(-len(b)%4);o=at;blob.append(b);at+=len(b);return o
    rowsA,rowsB=[],[]
    for tree,v,t in done:
        ls=[]
        for g in tree['lods']:
            nor=np.clip(np.round(g['nor']*127),-127,127).astype(np.int8);nor=np.c_[nor,np.zeros(len(nor),np.int8)];dat=np.clip(np.round(np.c_[g['shade']/1.3,g['part'],g['flut'],np.zeros(len(nor))]*255),0,255).astype(np.uint8);ls.append({'n':len(g['pos']),'pos':put(g['pos']),'nor':put(nor),'uv':put(g['uv']),'dat':put(dat),'idx':put(g['idx'].astype(np.uint16) if len(g['pos'])<65536 else g['idx']),'count':len(g['idx']),'wide':len(g['pos'])>=65536})
        meta.append({'kind':tree['kind'],'Hm':tree['Hm'],'w':tree['w'],'lods':ls});print(tree['kind'],'w',tree['w'],[(l['count']//3,l['n']) for l in ls],'%.0f c'%t,flush=True)
        if v is None:continue
        a=np.concatenate([x[2] for x in v],1);rowsA.append(dilate(np.concatenate([x[0] for x in v],1),a)[::-1]);n=dilate(np.concatenate([x[1] for x in v],1),a);rowsB.append(np.dstack([n[...,0]*.5+.5,n[...,1]*.5+.5,a])[::-1])
    open(OUT+'trees.bin','wb').write(b''.join(blob));json.dump(meta,open(OUT+'trees.json','w'))
    if not rowsA:print('только сетки');return
    A=np.concatenate(rowsA);B=np.concatenate(rowsB);A=np.clip(A,0,1)**(1/2.2)
    cv2.imwrite(OUT+'trees_a.jpg',(A[...,::-1]*255+.5).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,93,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]);cv2.imwrite(OUT+'trees_b.png',(np.clip(B[...,::-1],0,1)*255+.5).astype(np.uint8))
    print([(f,os.path.getsize(OUT+f)>>10) for f in ('trees.bin','trees_a.jpg','trees_b.png')],A.shape)
if __name__=='__main__':main()
