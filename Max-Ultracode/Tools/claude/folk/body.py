"""Тело под одеждой: суставы, поверхность для столкновений, позы для симуляции ткани."""
from core import *
SOLVER=ROOT/'Temp/claude/people2_cloth/cloth.exe'
BONES=['torso','uaR','faR','haR','uaL','faL','haL','thR','shR','ftR','thL','shL','ftL']
# y, полуширина, перёд, спина. Рост 1,78 м в обуви
MALE=[(.86,.168,-.098,.122),(.90,.174,-.108,.130),(.95,.175,-.113,.130),(1.0,.168,-.113,.113),(1.05,.156,-.112,.096),(1.11,.147,-.112,.088),(1.17,.149,-.115,.090),(1.24,.157,-.121,.099),(1.30,.165,-.127,.109),(1.36,.168,-.119,.115),(1.40,.156,-.100,.112),(1.435,.130,-.076,.104),(1.47,.092,-.054,.094),(1.505,.062,-.040,.088)]
FEMALE=[(.86,.176,-.092,.128),(.90,.182,-.100,.140),(.95,.183,-.106,.142),(1.0,.170,-.105,.120),(1.05,.148,-.100,.094),(1.11,.130,-.096,.078),(1.17,.130,-.098,.078),(1.24,.139,-.112,.088),(1.30,.147,-.130,.098),(1.36,.150,-.112,.104),(1.405,.147,-.088,.102),(1.44,.130,-.066,.094),(1.475,.092,-.047,.084),(1.505,.056,-.034,.078)]
CHILD=[(.86,.150,-.096,.112),(.90,.155,-.104,.118),(.95,.156,-.112,.117),(1.0,.152,-.117,.108),(1.05,.147,-.120,.098),(1.11,.144,-.121,.093),(1.17,.144,-.119,.092),(1.24,.147,-.116,.096),(1.30,.150,-.113,.100),(1.36,.150,-.105,.102),(1.405,.143,-.090,.100),(1.44,.122,-.070,.093),(1.475,.086,-.050,.084),(1.505,.056,-.038,.078)]
def d3(*a):return nrm(np.array(a,float))
class Body:
    """Поза покоя: руки отведены на abduct градусов, локти согнуты на flex."""
    def __init__(s,kind='M',height=1.78,girth=1.,belly=0.,shoulder=1.,limb=1.,abduct=24.,flex=18.,arm=1.,legs=1.,shoe=1.18):
        k=s.k=height/1.78;s.kind=kind;fem=kind=='F';kid=kind=='C';s.girth=girth;s.abduct=np.radians(abduct);s.flex=np.radians(flex);s.height=height
        g=k*girth;rows=dict(M=MALE,F=FEMALE,C=CHILD)[kind];s.rows=[(y*k,w*g,(f-belly*np.exp(-((y-1.09)/.13)**2))*g,b*g) for y,w,f,b in rows]
        sx=(.182 if not fem else .160 if not kid else .150)*shoulder*k;hx=(.088 if not kid else .078)*k;leg=legs
        J=s.J={};J['pelvis']=np.array([0,.965,.012])*k;J['hip']=np.array([hx,.935*k,.008*k]);J['knee']=np.array([(.094 if not fem else .086)*k,.505*k,-.004*k]);J['ankle']=np.array([(.098 if not fem else .086)*k,.088*k,.022*k])
        J['ball']=np.array([(.104 if not fem else .090)*k,.028*k,-.112*k]);J['toe']=np.array([(.106 if not fem else .091)*k,.022*k,-.185*k])
        J['spine']=np.array([0,1.06,.022])*k;J['chest']=np.array([0,1.22,.032])*k;J['neck']=np.array([0,1.478,.040])*k;J['head']=np.array([0,1.585,.020])*k
        J['clav']=np.array([.022,1.432,.006])*k;J['shoulder']=np.array([sx,1.408*k,.020*k])
        a=s.abduct;u=s.upper=d3(np.sin(a),-np.cos(a),-.035);s.lu=.290*k*arm*(.965 if fem else 1);s.lf=.255*k*arm*(.955 if fem else 1);s.lh=.186*k*(.95 if fem else 1.04 if kid else 1)
        J['elbow']=J['shoulder']+u*s.lu;f0=d3(-.22,0,-1);f0=nrm(f0-u*(f0@u));w=s.fore=nrm(u*np.cos(s.flex)+f0*np.sin(s.flex));s.hinge=nrm(np.cross(u,f0));J['wrist']=J['elbow']+w*s.lf;J['knuckle']=J['wrist']+w*.088*k;J['tip']=J['wrist']+w*s.lh
        s.arm_r=[(0,.056),(.16,.056),(.40,.0515),(.66,.0495),(.88,.0435),(1,.0425)] if not fem else [(0,.048),(.16,.048),(.40,.0445),(.66,.042),(.88,.038),(1,.037)]
        s.fore_r=[(0,.0425),(.22,.0455),(.45,.0415),(.75,.0315),(1,.0265)] if not fem else [(0,.037),(.22,.039),(.45,.0355),(.75,.027),(1,.0225)]
        s.thigh_r=[(0,.088),(.18,.090),(.45,.0815),(.75,.0665),(.93,.0605),(1,.0595)] if not fem else [(0,.090),(.18,.093),(.45,.083),(.75,.065),(.93,.057),(1,.056)]
        s.shin_r=[(0,.0585),(.10,.056),(.27,.0585),(.48,.0515),(.75,.0385),(1,.0365)] if not fem else [(0,.0535),(.10,.051),(.27,.054),(.48,.047),(.75,.034),(1,.0315)]
        if kid:s.arm_r,s.fore_r,s.thigh_r,s.shin_r=[[(t,r*1.02) for t,r in q] for q in(s.arm_r,s.fore_r,s.thigh_r,s.shin_r)]
        s.lr=limb*k*(.5+.5*girth);s.shoe=shoe
        s.prims=s._prims()
    def limb(s,a,b,rr,bow=None):
        """Точки цепочки конусов между суставами с прогибом bow (вектор в середине)."""
        a,b=np.asarray(a),np.asarray(b);bow=np.zeros(3) if bow is None else np.asarray(bow);return [(a+(b-a)*t+bow*np.sin(np.pi*t),r*s.lr) for t,r in rr]
    def _prims(s):
        J=s.J;k=s.k;P={'torso':[]}
        P['uaR']=s.limb(J['shoulder'],J['elbow'],s.arm_r);P['faR']=s.limb(J['elbow'],J['wrist'],s.fore_r);P['haR']=[(J['wrist'],.027*s.lr),(J['knuckle'],.034*s.lr),(J['tip'],.018*s.lr)]
        P['thR']=s.limb(J['hip']+(0,-.02*k,0),J['knee'],s.thigh_r,(0,0,-.012*k));P['shR']=s.limb(J['knee'],J['ankle'],[(t,r if s.shoe<=1 else max(r,.047*ss(.62,.80,t))) for t,r in s.shin_r],(0,0,.018*k));f=k*s.shoe;P['ftR']=[(J['ankle'],.040*f),(J['ankle']+np.array([0,-.030,.030])*k,.040*f),(J['ball']+np.array([0,.022,0])*k,.036*f),(J['toe']+np.array([0,.012,0])*k,.028*f)]
        for b in('ua','fa','ha','th','sh','ft'):P[b+'L']=[(p*(-1,1,1),r) for p,r in P[b+'R']]
        return P
    def joint(s,bone):
        j=dict(torso='pelvis',ua='shoulder',fa='elbow',ha='wrist',th='hip',sh='knee',ft='ankle')[bone[:2] if bone!='torso' else 'torso'];p=s.J[j];return p*(-1,1,1) if bone.endswith('L') else p
    def torso(s,P,extra=0.):
        k=s.k;J=s.J;Q=(np.abs(P[0]),P[1],P[2]);d=loft(P,[(y,w+extra,f-extra,b+extra) for y,w,f,b in s.rows],2.35);sh=J['shoulder'];g=s.girth
        d=smin(d,cone(Q,(.024*k,1.506*k,.040*k),(sh[0]-.006*k,1.412*k,.024*k),.036*k+extra,.038*k+extra),.055*k)                # трапеция
        d=smin(d,ell(Q,(sh[0]+.010*k,1.384*k,.020*k),(.050*k*g+extra,.066*k+extra,.058*k+extra)),.05*k)                          # дельта
        d=smin(d,ell(Q,(.088*k,1.345*k,.085*k),(.075*k*g+extra,.10*k+extra,.040*k+extra)),.05*k)                                  # лопатка
        d=smin(d,ell(Q,(.075*k,.905*k,.075*k),(.080*k*g+extra,.085*k+extra,.065*k+extra)),.05*k)                                  # ягодица
        if s.kind=='F':d=smin(d,ell(Q,(.072*k,1.268*k,-.088*k),(.060*k*g+extra,.060*k+extra,.050*k+extra)),.045*k)
        elif s.kind=='M':d=smin(d,ell(Q,(.078*k,1.325*k,-.078*k),(.075*k*g+extra,.055*k+extra,.045*k+extra)),.05*k)
        return d
    def neck(s,P):
        k=s.k;r=.058 if s.kind=='M' else .049 if s.kind=='F' else .047;return cone(P,s.J['neck']+(0,-.02*k,-.004*k),s.J['head']+(0,.0,.004*k),r*k*1.05,r*k*.95)
    def limbs(s,P,names,extra=0.,kk=.02):
        d=None
        for b in names:
            c=chain(P,[(p,r+extra) for p,r in s.prims[b]],.008);d=c if d is None else smin(d,c,kk)
        return d
    def naked(s,P):
        d=smin(s.torso(P),s.neck(P),.03);d=np.minimum(d,s.limbs(P,['uaR','faR','haR','uaL','faL','haL']));return np.minimum(d,s.limbs(P,['thR','shR','ftR','thL','shL','ftL']))
    # --- позы: поворот каждой кости относительно покоя и новое положение сустава
    def pose(s,**a):
        """Углы в градусах: raiseR/L (вперёд), spreadR/L (вбок, + от тела), elbowR/L (добавочный сгиб), thighR/L (вперёд), openR/L (вбок), kneeR/L, footR/L, twistR/L"""
        G=lambda n,sd:np.radians(a.get(n+sd,a.get(n,0.)));o={};J=s.J;o['torso']=(np.eye(3),J['pelvis'])
        for sd,m in(('R',1),('L',-1)):
            M=np.diag([m,1.,1.]);R=rot((0,0,1),G('spread',sd))@rot((1,0,0),G('raise',sd))@rot(s.upper,G('twist',sd));sh=J['shoulder'];e=sh+R@(J['elbow']-sh);F=R@rot(s.hinge,G('elbow',sd));w=e+F@(J['wrist']-J['elbow'])
            for b,X,p in(('ua',R,sh),('fa',F,e),('ha',F,w)):o[b+sd]=(M@X@M,M@p)
            T=rot((0,0,1),G('open',sd))@rot((1,0,0),G('thigh',sd));h=J['hip'];kn=h+T@(J['knee']-h);S=T@rot((1,0,0),-G('knee',sd));an=kn+S@(J['ankle']-J['knee']);F=rot((1,0,0),G('foot',sd))
            for b,X,p in(('th',T,h),('sh',S,kn),('ft',F,an)):o[b+sd]=(M@X@M,M@p)
        return o
def key(o):return [(o[b][1],quat(o[b][0])) for b in BONES]

def opposite(V,F):
    """Пары соседей через вершину почти по прямой - связи изгиба."""
    n=len(V);e=uniq_edges(F);e=np.concatenate([e,e[:,::-1]]);e=e[np.argsort(e[:,0],kind='stable')];st=np.searchsorted(e[:,0],np.arange(n));c=np.bincount(e[:,0],minlength=n);k=c.max();nb=np.full((n,k),-1)
    j=np.arange(len(e))-st[e[:,0]];nb[e[:,0],j]=e[:,1];o=[]
    d=np.where(nb[...,None]>=0,nrm(V[nb]-V[:,None]),0)
    for a in range(k):
        for b in range(a+1,k):
            m=(nb[:,a]>=0)&(nb[:,b]>=0)&((d[:,a]*d[:,b]).sum(-1)<-.80);o.append(np.stack([nb[m,a],nb[m,b],np.nonzero(m)[0]],1))
    return np.concatenate(o)
def spans(n,O,steps):
    """Пары вершин, продолжающие связь изгиба O (a,c,через v) на steps рёбер дальше с каждой стороны."""
    k=np.r_[O[:,0].astype('i8')*n+O[:,2],O[:,1].astype('i8')*n+O[:,2]];to=np.r_[O[:,1],O[:,0]];o=np.argsort(k);k=k[o];to=to[o]
    def go(prev,cur):
        q=prev.astype('i8')*n+cur;i=np.minimum(np.searchsorted(k,q),len(k)-1);return np.where((prev>=0)&(cur>=0)&(k[i]==q),to[i],-1)
    a0,a1=O[:,2],O[:,0];c0,c1=O[:,2],O[:,1]
    for _ in range(steps):a0,a1=a1,go(a0,a1);c0,c1=c1,go(c0,c1)
    m=(a1>=0)&(c1>=0);return a1[m],c1[m],O[m,2]
def simulate(V,Q,body,poses,times,steps,axis,sa,sc,stretch=0.,shear=4e-7,bend=3e-6,pins=(),thick=.006,friction=.35,damp=.995,self_=.0055,plastic=0.,gravity=5.,wind=0.,h=1/1000,sweeps=1,floor=-.5,extra=None,inv=None,torso=True,stiff=None,tag='a',field=None,long4=0.,long8=0.,skipbones=(),selfevery=10,cones=True):
    """axis - направление основы в вершинах, sa/sc - запас длины вдоль и поперёк; extra - готовые связи (i,j,длина,податливость,вид)."""
    order=np.argsort(-V[:,1],kind='stable');back=np.argsort(order);V=V[order];Q=back[Q];axis=axis[order];full=len(order)
    pick=lambda x:x if x is None or np.isscalar(x) else np.asarray(x)[order]
    sa,sc,bend,thick,stiff,inv=(pick(x) for x in(sa,sc,bend,thick,stiff,inv))
    if len(pins):pins=(back[np.asarray(pins[0])],*pins[1:])
    if extra is not None:extra=(back[np.asarray(extra[0])],back[np.asarray(extra[1])],*extra[2:])
    n=len(V);E=uniq_edges(Q);D=np.concatenate([Q[:,[0,2]],Q[:,[1,3]]]) if Q.shape[1]==4 else np.zeros((0,2),int);O=opposite(V,Q);B=lambda x:np.broadcast_to(x,(n,)).astype(float);sa,sc,bend,thick=B(sa),B(sc),B(bend),B(thick)
    st=B(1. if stiff is None else stiff)
    def length(i,j):
        d=V[j]-V[i];l=np.linalg.norm(d,axis=1);ax=nrm(axis[i]+axis[j]);u=(d*ax).sum(1);r=np.sqrt(np.maximum(l*l-u*u,0));return np.sqrt((u*.5*(sa[i]+sa[j]))**2+(r*.5*(sc[i]+sc[j]))**2)
    I=[E[:,0],D[:,0],O[:,0]];K=[E[:,1],D[:,1],O[:,1]];L=[length(a,b) for a,b in zip(I,K)];C=[np.full(len(E),stretch),np.full(len(D),shear),bend[O[:,2]]/st[O[:,2]]];T=[np.zeros(len(E),'u1'),np.zeros(len(D),'u1'),np.ones(len(O),'u1')]
    for c,st4 in((long4,1),(long8,3)):
        if c:
            a,b_,v=spans(n,O,st4)
            for q,w in zip((I,K,L,C,T),(a,b_,length(a,b_),c/st[v],np.ones(len(a),'u1'))):q.append(w)
    if extra is not None:
        for q,w in zip((I,K,L,C,T),extra):q.append(np.asarray(w))
    I,K,L,C,T=(np.concatenate(q) for q in(I,K,L,C,T));o=np.argsort(np.minimum(I,K)+np.random.default_rng(3).random(len(I))*500);I,K,L,C,T=I[o],K[o],L[o],C[o],T[o]
    f=TMP/f'cloth_{tag}.in';g=TMP/f'cloth_{tag}.out'
    with f.open('wb') as w:
        a4=lambda x:w.write(np.ascontiguousarray(x,'<f4').tobytes());i4=lambda x:w.write(np.ascontiguousarray(x,'<i4').tobytes())
        i4([n]);a4(V);a4(np.ones(n) if inv is None else inv);a4(thick);i4([1,0,len(I)]);i4(I);i4(K);a4(L);a4(C);w.write(T.astype('u1').tobytes())
        i4([len(BONES),len(poses)]);a4(times)
        for p in poses:
            for c,q in key(p):a4(np.r_[c,q])
        if len(pins):
            vi,bi,co=(np.asarray(q) for q in pins);rel=V[vi]-np.array([body.joint(BONES[b]) for b in bi]);i4([len(vi)]);i4(vi);i4(bi);a4(rel);a4(co)
        else:i4([0])
        c=[]
        if cones:
            for b in BONES[1:]:
                if b in skipbones:continue
                j=body.joint(b)
                for (p,r),(q,s) in zip(body.prims[b],body.prims[b][1:]):c.append((BONES.index(b),*(p-j),*(q-j),r,s))
        i4([len(c)])
        for q in c:i4([q[0]]);a4(q[1:])
        fl=[]
        if torso:
            k=body.k;G=Grid((-.30*k,.76*k,-.24*k),(.30*k,1.62*k,.26*k),.008*k);fl.append((0,G,smin(body.torso(G.P),body.neck(G.P),.03)))
        if field is not None:fl.append((0,*field))
        i4([len(fl)])
        for b,G,d in fl:i4([b,*d.shape]);a4(G.lo-body.joint(BONES[b]));a4([G.dx]);a4(d)
        a4([gravity,h,friction,damp,self_,plastic,wind,floor]);i4([steps,selfevery,sweeps])
    r=sp_.run([str(SOLVER),str(f),str(g)],capture_output=True,text=True,encoding='cp866',errors='replace')
    if r.returncode:raise RuntimeError(r.stdout+r.stderr)
    print(' ',r.stdout.strip());X=np.fromfile(g,'<f4').reshape(-1,3).astype(float);f.unlink();g.unlink();return X[back]
