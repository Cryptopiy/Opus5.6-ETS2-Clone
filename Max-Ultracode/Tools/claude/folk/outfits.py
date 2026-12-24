"""Комплекты одежды: крой, посадка, рисунок. python outfits.py [имена] [--export] [--sim]"""
from wardrobe import *
import garb
from garb import *
def letters(text,size=96,track=.06):
    """Надпись как карта покрытия"""
    from PIL import Image,ImageDraw,ImageFont
    f=next((p for p in (ROOT/'Source/Fonts').glob('*') if p.name.lower().startswith('barlow') and p.suffix in('.ttf','.otf')),None);ft=ImageFont.truetype(str(f),size*2);w=sum(ft.getlength(c)+size*2*track for c in text);im=Image.new('L',(int(w)+20,int(size*2.4)),0);d=ImageDraw.Draw(im);x=10
    for c in text:d.text((x,0),c,font=ft,fill=255);x+=ft.getlength(c)+size*2*track
    a=np.asarray(im,'f')/255;r=np.nonzero(a.max(1)>.1)[0];q=np.nonzero(a.max(0)>.1)[0];return a[r[0]:r[-1]+1,q[0]:q[-1]+1]
def stamp(S,img,cu,cv,h,color,tint=0.,rough=None):
    """Печать надписи высотой h метров с центром cu,cv"""
    w=h*img.shape[1]/img.shape[0];u=(S.u-cu)/w+.5;v=.5-(S.v-cv)/h;m=(u>0)&(u<1)&(v>0)&(v<1);a=np.zeros(len(u),'f');a[m]=tex(img,np.c_[u[m],v[m]]);S.mix(a,color,tint=tint,rough=rough);return a
def tape(S,d,half,edge_=.0016,retro=(.62,.63,.62)):
    """Возвратная лента шириной 2*half вдоль линии d=0, шероховатость 0 - признак для шейдера"""
    m=ss(half+.0004,half-.0004,np.abs(d));S.mix(m,retro,rough=.0,tint=0.);S.h+=.0005*m;l,g=stitch(np.abs(d),S.u+S.v,half-edge_);S.mul(1-.25*l*(m>.5));return m
LTOP=dict(rows=[(.60,.210,-.155,.182),(.72,.204,-.150,.178),(.86,.198,-.142,.172),(.95,.193,-.136,.162),(1.05,.174,-.131,.131),(1.12,.164,-.131,.119),(1.20,.162,-.139,.115),(1.28,.163,-.146,.115),(1.35,.157,-.128,.119)],hem=.72,sleeve=[(0,.066),(.2,.062),(.5,.057),(.85,.051),(1,.050),(1.3,.047),(1.6,.043),(1.96,.037)],cuff=1.965,neck=(1.497,.30),dx=.0066)
def mod(d,**k):return {**d,**k}
def aim_arm(b,sd,target,twist=0.):
    """Углы руки, при которых запястье приходит в точку target"""
    from scipy.optimize import minimize
    T=np.asarray(target,float);n='ha'+sd
    def f(q):p=b.pose(**{'raise'+sd:q[0],'spread'+sd:q[1],'twist'+sd:q[2],'elbow'+sd:q[3]});return ((p[n][1]-T)**2).sum()*4e3+((q[2]-twist)/60)**2*.02+(q[1]/90)**2*.02+np.maximum(-q[3]-10,0)**2
    best=min((minimize(f,x0,method='Nelder-Mead',options=dict(maxiter=1500,xatol=1e-2,fatol=1e-8)) for x0 in((10,-8,0,40),(40,5,20,40),(-10,-10,-20,60))),key=lambda r:r.fun);return {'raise'+sd:best.x[0],'spread'+sd:best.x[1],'twist'+sd:best.x[2],'elbow'+sd:best.x[3]}
def eye(b):
    k=b.k;return [0.,(1.609 if b.kind=='C' else 1.665)*k,(-.046 if b.kind=='C' else -.042)*k]
OUT_={}
def outfit(f):OUT_[f.__name__]=f;return f
def shirt(o,fits,draw,top=1.515,**k):
    p=undershirt(o.b,draw,top=top,**k);tuck(p,[(f.V,f.T) for f in fits],.004);p.skin=rig.collar(o.b,p.V);p.tint=0;o.parts.append(p);return p
def boots_in(o):
    """Голенища прячутся в штанины"""
    L=[(p.V,p.T) for p in o.parts if p.name in('jeans','legsuit')]
    for p in o.parts:
        if p.name.startswith('shoe') and L:tuck(p,L,.003,.05,skip=lambda V:V[:,1]<.055*o.b.k)
def solid_cloth(kind,color,tint,extra=None,**kw):
    """Простая деталь одной ткани с кромкой"""
    def f(c):
        s=Cloth(c,color,.9,tint);dict(twill=twill,canvas=canvas,wool=wool,nylon=nylon,knit=lambda s:knit(s,cable=False,rib=np.ones(len(s.u))),leather=leather,cord=cord)[kind](s)
        if 'edge' in c:s.hem(c['edge'],c['along'] if 'along' in c else s.u,kw.get('at',.006))
        if extra:extra(s,c)
        return s.out()
    return f
# -------------------------------------------------------------------- городские комплекты
@outfit
def wax():
    b=bd.Body('M',shoulder=1.03);k=b.k;p=cached('wax_p',lambda:wear.pants(b,long4=1.5e-5,plastic=.012,tag='wx1'));a=cached('wax_a',lambda:wear.top(b,mod(wear.JACKET,neck=(1.505,.30)),over=[p],long4=6e-6,long8=2e-5,plastic=.006,long=1.06,cuffs=.84,vee=(1.375,.30),tag='wx2'));o=Outfit('wax',b);o.pose=a.pose
    o.top(a,'jacket',draw_wax(k));o.legs(p,'jeans',draw_jeans(k));o.collar(fold_collar(a,[p],draw=draw_cord(),fall=.054,point=.022,open_=.5,tag='wxc'));shirt(o,[a],draw_shirt('crew',(.20,.21,.23)));o.shoes('boot',color=(.22,.135,.085));boots_in(o);o.hands('relax');return o,[(.30,.185,.115),(.20,.265,.37)]
def draw_cardi(k):
    def f(c):
        s=Cloth(c,(.92,.92,.92),.93);y=c['p0'][:,1];rib=np.maximum.reduce([ss(.062,.056,c['hem']),ss(.064,.058,c['cuff']),ss(.030,.027,c['neck'])])
        if c['panel']==0:rib=np.maximum(rib,ss(.020,.0185,np.abs(s.u)))
        knit(s,.0058,True,7,rib);s.seam(c['side'],y,None,puck=0);s.seam(c['hole'],c['round'],None,puck=.0004);s.mul(1-.55*c['inside'])
        if c['panel']==0:
            s.h+=.0016*ss(.020,.0185,np.abs(s.u));s.mul(1-.35*np.exp(-((np.abs(s.u)-.0205)/.0016)**2))
            for j in range(6):s.button(0,(.80+.085*j)*k,.0105,(.33,.20,.13),'flat',.0024)
            for sd in(-1,1):s.patch(rbox(s.u,s.v,sd*.105*k,.88*k,.062*k,.068*k,.006),.0022,s.u,.004);m=ss(.0,-.001,rbox(s.u,s.v,sd*.105*k,.935*k,.062*k,.013*k,.003));s.mul(1-.12*m)
        return s.out()
    return f
def draw_skirt(k,kind='print'):
    def f(c):
        s=Cloth(c,(.95,.95,.95),.88);u,v=s.u,s.v
        if kind=='print':                                                               # мелкий цветочный рисунок
            for cell,off,siz,col in((.034,0,.21,(.80,.66,.58)),(.034,.5,.12,(.72,.58,.36))):             # цветы и мелкие бутоны между ними
                q=np.stack([u,v],1)/cell+off;i=np.floor(q);h=np.abs(np.modf(np.sin(i@np.array([12.98,78.23])+off*7)*43758.5)[0]);h2=np.abs(np.modf(h*917.7)[0]);o=q-i-.5-.20*np.c_[np.cos(h*6.3),np.sin(h*6.3)];r=np.hypot(o[:,0],o[:,1]);a=np.arctan2(o[:,1],o[:,0])+h2*6
                s.mix(ss(.025,-.025,r-siz*(.80+.20*np.cos(5*a))*(.8+.35*h2)),col,tint=.25)
                if off==0:s.mix(ss(.02,-.02,r-.055),(.70,.48,.20),tint=0);lf=o@np.array([.5,-.85])-.30;s.mix(ss(.02,-.02,np.hypot(lf*1.,(o@np.array([.85,.5]))*2.6)-.12),(.40,.45,.33),tint=.15)
        else:plaid(s,((.95,.95,.95),(.62,.62,.66),(1.3,1.15,.8)),.055);s.t[:]=1
        twill(s,9,.12,.25,.3);s.seam(c['side'],v,None);s.hem(c['hem'],u,.022);s.mul(1-.5*c['inside']);return s.out()
    return f
def draw_tights(color=(.055,.045,.05)):
    def f(c):s=Cloth(c,color,.72,0.);n=uvn(c,(900,900),3);s.mul(1+.12*n+.22*np.exp(-((c['p0'][:,1]-.36)/.2)**2));return s.out()
    return f
@outfit
def cardi():
    b=bd.Body('F',1.66);k=b.k;sk=cached('cardi_s',lambda:garb.skirt(b,hem=.46,flare=.232,tag='cs'));a=cached('cardi_a',lambda:wear.top(b,mod(LTOP,hem=.70),over=[sk],bend=2.2e-6,long4=1.2e-5,long=1.05,body_long=1.01,cuffs=.80,front=2.5,hemstiff=3.,vee=(1.27,.30),tag='ca'));o=Outfit('cardi',b);o.pose=a.pose
    o.top(a,'cardigan',draw_cardi(k),skirt=.75);q=skirt_part(sk,draw_skirt(k));o.add(q,2,skirt_weights(b,q.V0));q.free=ss(1.0,.90,q.V[:,1]/k);o.main.layer=1
    for q in stockings(b,draw_tights(),top=.66):q.tint=0;o.parts.append(q)
    shirt(o,[a],draw_shirt('blouse',(.78,.75,.70)),top=1.512);o.shoes('lady',color=(.20,.115,.075));o.hands('relax');return o,[(.43,.14,.19),(.30,.23,.27)]
def draw_rain(k):
    def f(c):
        s=Cloth(c,(.92,.92,.92),.45);nylon(s,15,.9,.46);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;s.seam(c['side'],y);s.seam(c['shoulder'],x);s.seam(c['hole'],c['round'],.0065,side=-1);s.seam(c['inseam'],c['t']);s.hem(c['hem'],u,.028);s.hem(c['cuff'],u,.03);s.mul(1-.5*c['inside'])
        if c['panel']==0:
            s.patch(rbox(u,v,-.006*k,1.1*k,.036*k,.6*k,.003),.0022,v,.006)
            for sd in(-1,1):
                q=u-sd*.130*k;w=v-.94*k;a=.32*sd;U=q*np.cos(a)+w*np.sin(a);Vv=-q*np.sin(a)+w*np.cos(a);s.patch(rbox(U,Vv,0,0,.018*k,.082*k,.004),.0026,Vv,.004)
        if c['panel']==1:s.patch(rbox(u,v,0,1.40*k,.30*k,.13*k,.01),.0022,u,.005);s.seam(np.where(v<.92*k,u,9),v,.0065)
        return s.out()
    return f
def draw_trousers(k,kind='wool',pleat=True):
    def f(c):
        s=Cloth(c,(.92,.92,.92),.9);(wool if kind=='wool' else twill)(s);y=c['p0'][:,1];u,v=s.u,s.v;s.seam(c['side'],y,None);s.seam(c['inseam'],y,None);s.seam(c['centre'],v,.0065);s.hem(c['hem'],u,.03);s.mul(1-.5*c['inside'])
        if pleat:d=c['p0'][:,0]-np.sign(c['p0'][:,0])*.093*k;s.h+=.0012*np.exp(-(np.abs(d)/.0035))*(c['panel']<2);s.mul(1+.10*np.exp(-(d/.0016)**2)*(c['panel']<2))
        return s.out()
    return f
@outfit
def rain():
    b=bd.Body('M',1.75,girth=1.03,belly=.030);k=b.k;p=cached('rain_p',lambda:wear.pants(b,mod(wear.JEANS,leg=[(.86,.100),(.80,.097),(.66,.089),(.52,.078),(.36,.074),(.18,.071),(.0,.069)]),long4=8e-6,plastic=.004,long=1.03,tag='rp'))
    a=cached('rain_a2',lambda:wear.top(b,mod(wear.JACKET,rows=[(.55,.236,-.170,.182),(.66,.232,-.168,.178),(.80,.226,-.164,.170),(.95,.218,-.160,.160),(1.10,.212,-.158,.150),(1.20,.209,-.156,.146),(1.28,.206,-.152,.146),(1.35,.197,-.138,.144)],hem=.64,sleeve=[(0,.082),(.2,.078),(.5,.072),(.85,.067),(1,.066),(1.3,.063),(1.6,.058),(1.96,.050)]),over=[p],bend=8e-7,long4=9e-6,long=1.04,cuffs=.9,front=5.,tag='ra'));o=Outfit('rain',b);o.pose=a.pose
    o.top(a,'coat',draw_rain(k),skirt=.8);o.legs(p,'legsuit',draw_trousers(k));o.collar(fold_collar(a,[p],draw=solid_cloth('nylon',(.90,.90,.90),1.),stand=.032,fall=.052,point=.020,open_=.35,tag='rc'));shirt(o,[a],draw_shirt('plaid'),top=1.53);o.shoes('shoe',color=(.10,.07,.05));boots_in(o);o.hands('relax');return o,[(.44,.45,.43),(.24,.25,.27)]
def draw_parka(k):
    def f(c):
        s=Cloth(c,(.92,.92,.92),.66);nylon(s,21,1.0,.62);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;s.seam(c['side'],y);s.seam(c['shoulder'],x);s.seam(c['hole'],c['round'],.0065,side=-1);s.seam(c['inseam'],c['t']);s.hem(c['hem'],u,.022);s.hem(c['cuff'],u,.030);s.mul(1-.55*c['inside'])
        if c['panel']==0:
            along=u+v;s.patch(rbox(u,v,-.004*k,1.02*k,.032*k,.45*k,.003),.0030,v,.0045);s.zip(u-.030*k,v,.0026,(.10,.10,.105))
            for j in range(6):s.button(-.012*k,(.80+.112*j)*k,.0068,(.12,.12,.125))
            for sd in(-1,1):
                s.patch(rbox(u,v,sd*.122*k,.870*k,.078*k,.088*k,.010),.0052,along,.005);s.patch(rbox(u,v,sd*.122*k,.952*k,.083*k,.034*k,.006),.0034,along,.005);s.button(sd*.168*k,.932*k,.0062,(.12,.12,.125));s.button(sd*.076*k,.932*k,.0062,(.12,.12,.125));d=np.abs((u-sd*.108*k)*.94+(v-1.21*k)*.34*sd);q=np.abs(-(u-sd*.108*k)*.34*sd+(v-1.21*k)*.94)-.060*k;s.zip(np.where(q<0,d,9),v,.0022,(.12,.12,.125))
        if c['panel']==1:s.seam(v-1.30*k,u)
        d=np.abs(c['p0'][:,1]-1.02*k)*(c['arm']<0)+9*(c['arm']>=0);l,g=stitch(d,u,.004);s.h+=.0012*np.exp(-(d/.006)**2)*uvnoise(s,u*2);s.mul(1-.2*l);return s.out()
    return f
def draw_hood(kind='nylon',col=(.90,.90,.90),lining=(.35,.36,.38)):
    def f(c):
        s=Cloth(c,col,.66 if kind=='nylon' else .92,1.);nylon(s,23,.9,.62) if kind=='nylon' else knit(s,.0024,False,9,None,.0003,.10);s.hem(c['edge'],c['along'],.018);s.seam(c['along']-.225,c['down'],.005)
        if c['panel']==1:s.mul(.74*(1+.08*uvn(c,(300,300),4)))                                   # изнанка в тон, темнее
        return s.out()
    return f
def draw_scarf(cols=((.30,.33,.42),(.16,.18,.26),(.62,.56,.44)),scale=.062,tint=0.,kind='plaid'):
    def f(c):
        s=Cloth(c,cols[0],.95,tint)
        if kind=='plaid':plaid(s,cols,scale);s.t[:]=tint
        elif kind=='stripe':w=ss(.42,.47,np.abs((s.u/.055)%1-.5));s.mix(w,cols[1],tint=tint)
        wool(s,17,.10);d=uvn(c,(400,60),5,1);s.mul(1+.045*d);s.h+=.0002*d;s.mul(.90+.22*np.clip(c['cav']/40,-1.2,1.));return s.out()
    return f
@outfit
def parka():
    b=bd.Body('M',1.79);k=b.k;p=cached('parka_p',lambda:wear.pants(b,mod(wear.JEANS,leg=[(.86,.0940),(.80,.0905),(.66,.0810),(.52,.0690),(.36,.0630),(.18,.0590),(.0,.0580)]),long4=2e-5,plastic=.012,long=1.05,tag='pp'));a=cached('parka_a',lambda:wear.top(b,mod(wear.JACKET,rows=[(.62,.216,-.156,.162),(.74,.215,-.156,.162),(.86,.213,-.157,.160),(1.0,.210,-.158,.155),(1.10,.208,-.158,.150),(1.20,.207,-.158,.148),(1.28,.205,-.154,.148),(1.35,.196,-.138,.146)],hem=.72,sleeve=[(0,.082),(.2,.079),(.5,.073),(.85,.067),(1,.066),(1.3,.062),(1.6,.056),(1.96,.046)]),over=[p],bend=6e-7,long4=9e-6,long8=6e-5,plastic=.004,long=1.075,cuffs=.80,front=6.,tag='pa'));o=Outfit('parka',b);o.pose=a.pose
    o.top(a,'parka',draw_parka(k),skirt=.65);o.legs(p,'jeans',draw_jeans(k,(.45,.42,.38),.45));h=hood(a,[p],draw_hood(),tag='ph');h.skin=rig.collar(b,h.V);h.tint=1;o.parts.append(h);q=scarf(b,draw_scarf());q.tint=0;o.parts.append(q);o.shoes('boot',color=(.16,.125,.09),sole=(.05,.045,.04));boots_in(o);o.hands('relax');return o,[(.16,.27,.45),(.19,.21,.25)]
def draw_coat(k):
    def f(c):
        s=Cloth(c,(.93,.93,.93),.94);wool(s);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;s.seam(c['side'],y,None);s.seam(c['shoulder'],x,None);hd_=np.abs(c['hole']);s.h-=.0007*np.exp(-(hd_/.0022)**2);s.mul(1-.16*np.exp(-(hd_/.0020)**2));s.seam(c['inseam'],c['t'],None);s.hem(c['hem'],u,.032);s.hem(c['cuff'],u,.034);s.mul(1-.5*c['inside'])
        if c['panel']==0:
            d=u-.045*k;s.h+=.0026*ss(.0012,-.0012,d);s.mul(1-.42*np.exp(-(np.maximum(d,0)/.0026)**1.2)*(d>-.0004));l,g=stitch(-d,v,.007);s.mul(1-.2*l)
            for j in range(3):
                for sx in(-.050,.020):s.button(sx*k,(1.13+.095*j)*k,.0118,(.20,.13,.085),'flat',.0030)
            for sd in(-1,1):
                q=u-sd*.128*k;w=v-.88*k;a=.22*sd;U=q*np.cos(a)+w*np.sin(a);Vv=-q*np.sin(a)+w*np.cos(a);s.patch(rbox(U,Vv,0,0,.022*k,.075*k,.004),.0030,Vv,.005)
        if c['panel']==1:s.seam(u,v,None)
        return s.out()
    return f
@outfit
def trench():
    b=bd.Body('F',1.67);k=b.k;p=cached('trench_p',lambda:wear.pants(b,mod(wear.JEANS,leg=[(.86,.0935),(.80,.0890),(.66,.0755),(.52,.0600),(.36,.0580),(.18,.0480),(.0,.0440)],hem=.085,ease=.003),long4=2e-5,plastic=.008,long=1.03,tag='tp'))
    a=cached('trench_a',lambda:wear.top(b,mod(LTOP,rows=[(.42,.248,-.200,.222),(.52,.240,-.190,.212),(.70,.222,-.166,.192),(.86,.206,-.148,.178),(.95,.197,-.140,.166),(1.04,.176,-.133,.136),(1.12,.168,-.134,.124),(1.20,.167,-.142,.120),(1.28,.168,-.149,.120),(1.35,.161,-.130,.122)],hem=.50,sleeve=[(0,.070),(.2,.066),(.5,.061),(.85,.056),(1,.055),(1.3,.052),(1.6,.049),(1.96,.043)]),over=[p],bend=1.2e-6,long4=1.4e-5,long8=5e-5,long=1.04,cuffs=.92,front=3.,vee=(1.31,.30),tag='ta'));o=Outfit('trench',b);o.pose=a.pose
    o.top(a,'coat',draw_coat(k),skirt=.92);o.legs(p,'jeans',draw_jeans(k,(.30,.27,.22),.40));o.collar(fold_collar(a,[p],draw=solid_cloth('wool',(.92,.92,.92),1.),stand=.034,fall=.070,point=.030,open_=.6,tag='tc'));q=belt(b,[a],1.045,.046,solid_cloth('wool',(.80,.80,.80),1.),off=.0075,th=.0045);q.tint=1;tuck(o.main,[face_out(q)],.0100,.034);o.parts.append(q);q=scarf(b,draw_scarf(((.95,.95,.95),(.55,.55,.55),(1.,1.,1.)),.05,1.,'stripe'),seed=8,r=(.034,.015),lift=.006);q.tint=3;o.parts.append(q);bag(o,a,(.225*k,.86*k,.030*k));o.shoes('lady',color=(.085,.065,.055));boots_in(o);o.hands('relax');return o,[(.70,.55,.37),(.17,.20,.26),(.66,.26,.24)]
def tapeline(path,n,width,name,draw,th=.003,budget=.5):
    """Лента вдоль пути с нормалями n"""
    n=nrm(n);tg=nrm(np.gradient(path,axis=0));sd=nrm(np.cross(tg,n));w=np.broadcast_to(np.asarray(width,float).reshape(-1,1),(len(path),1));f=np.array([-1,-.33,.33,1]);G=np.stack([path+sd*w*q for q in f],1);l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))];U=np.stack([np.repeat(l[:,None],4,1),w*f[None]],-1);F=gridfaces(len(path),4);N=vnormals(G.reshape(-1,3),quads2tris(G.reshape(-1,3),F))
    if (N.reshape(-1,4,3)[:,1]*n).sum()<0:G=G[:,::-1];U=U*np.array([1,1])
    return ribbon_part(G,U,name,draw,th=th,budget=budget)
def hug(S,centres,dirs,off,fallback=.15):
    """Точки на ткани в направлениях dirs от центров"""
    d=nrm(dirs);q=S.run((centres+d*.6).astype('f'),(-d).astype('f'),output=True);r=np.where(q['primID']>=0,.6-q['tfar'],fallback);return centres+d*(r+off)[:,None]
def round_(p,it):
    p=p.copy()
    for _ in range(it):p[1:-1]=.25*p[:-2]+.5*p[1:-1]+.25*p[2:]
    return p
def bag(o,a,at,size=(.036,.090,.120),color=(.30,.17,.10)):
    """Сумка через плечо с ремнём по ткани"""
    b=o.b;k=b.k;c=np.array(at);sg=np.sign(at[0]);lo=c-np.array([.075,.15,.17]);hi=c+np.array([.075,.16,.17]);g=Grid(lo,hi,.0042);P=g.P;x=sg*(P[0]-c[0])+.10*(P[1]-c[1]);Q=(x,P[1]-c[1],P[2]-c[2]);d=box(Q,(0,0,0),size,.022)-.0022*fbm(P,(9,12,9),62,2);d=smin(d,box(Q,(size[0]*.62,.030,0),(.014,size[1]*.76,size[2]*1.015),.010),.004);S,sd=wear.solid([(a.V,a.T,.002)],lo,hi,g.dx,.08);sh=tuple(min(p_,q_) for p_,q_ in zip(d.shape,sd.shape));d=d[:sh[0],:sh[1],:sh[2]];d=smax(d,-sd[:sh[0],:sh[1],:sh[2]],.006)
    def dr(q):
        s=Cloth(q,color,.52,0.);leather(s,17,.7);p=(q['p0']-c)*np.array([sg,1,1]);e=p[:,1]-(.030-size[1]*.76);l,g_=stitch(np.where(p[:,0]>0,e,9),p[:,2],.006);s.mul(1-.3*l);bk=rbox(p[:,2],p[:,1],0,.030-size[1]*.70,.013,.018,.003)*(p[:,0]>0)+9*(p[:,0]<=0);s.mix(ss(.0006,-.0006,bk),(.55,.42,.22),rough=.32);s.mix(ss(.0006,-.0006,bk+.004),color);return s.out()
    p=blob(d,g,'bag',dr,None,.5);w=rig.W(len(p.V));w[:,rig.IX['hips']]=.8;w[:,rig.IX['spine']]=.2;p.skin=w;p.tint=0;o.parts.append(p);S=scene(a.V,a.T)
    # ремень лежит в плоскости от сумки к другому плечу: лучи к ткани спереди, веером через плечо и сзади
    lo_=c+np.array([0,size[1]*.95,0]);hi_=np.array([-sg*.112*k,1.425*k,.02*k]);t=np.linspace(0,1,24)[:,None];ln=lerp(lo_,hi_,t);ln[:,2]=lerp(c[2],.02*k,np.clip(t[:,0]*3,0,1));fr=hug(S,ln,np.tile([0,0,-1.],(24,1)),.0045,.15);bk=hug(S,ln,np.tile([0,0,1.],(24,1)),.0045,.15)
    for q_,z_ in((fr,-1),(bk,1)):g_=ss(.22,0.,t[:,0]);q_[:,2]=lerp(q_[:,2],c[2]+z_*size[2]*.5,g_)
    an=np.linspace(-1.45,1.45,22);fn=hug(S,np.tile(hi_,(22,1)),np.c_[0*an,np.cos(an),np.sin(an)],.0045,.10);path=round_(np.concatenate([fr[:-1],fn,bk[::-1][1:]]),4);n=path-np.array([0,0,.02*k]);m_=path[:,1]>1.40*k;n[:,1]=np.where(m_,(path[:,1]-1.36*k)*2.2,0.);n[:,0]*=.55
    q=tapeline(path,n,.013,'strap',solid_cloth('leather',color,0.,at=.003));w=rig.W(len(q.V));rig.torso(w,b,q.V,np.ones(len(q.V)),0.);q.skin=rig.norm(w);q.tint=0;o.parts.append(q)
def draw_hoodie(k):
    def f(c):
        s=Cloth(c,(.93,.93,.93),.95);rib=np.maximum(ss(.066,.062,c['hem']),ss(.066,.062,c['cuff']));knit(s,.0022,False,9,rib,.00035,.10);u,v=s.u,s.v;s.h+=.0003*rib*np.sin(u/.0042*np.pi*2);s.seam(c['hole'],c['round'],.004,puck=.0005);s.seam(c['side'],v,None,puck=0);s.mul(1-.5*c['inside'])
        for d in(c['hem']-.066,c['cuff']-.066):s.h-=.0008*np.exp(-(d/.0014)**2);s.mul(1-.28*np.exp(-(d/.0014)**2))
        if c['panel']==0:
            x=np.abs(u);y=v-1.02*k;pk=np.maximum(np.maximum(-y-.075*k,y-.085*k),x-(.150*k-np.maximum(y,0)*.75));s.patch(pk,.0030,u,.004)
            for sd in(-1,1):l=ss(.0030,.0024,np.abs(u-sd*(.028*k+.006*np.sin(v*40))))*(v>1.315*k)*(v<1.46*k);s.mix(l,(.80,.79,.76),h=.0022,tint=.0)
            stamp(s,letters('LINDENAU'),0,1.265*k,.030*k,(.82,.80,.74));stamp(s,letters('SV 1921'),0,1.225*k,.019*k,(.82,.80,.74))
        return s.out()
    return f
@outfit
def hoodie():
    b=bd.Body('M',1.73,girth=.94,limb=.95);k=b.k;p=cached('hoodie_p',lambda:wear.pants(b,mod(wear.JEANS,leg=[(.86,.0950),(.80,.0910),(.66,.0800),(.52,.0670),(.36,.0610),(.18,.0560),(.0,.0530)],hem=.075),long4=2.5e-5,plastic=.012,long=1.05,tag='hp'));a=cached('hoodie_a',lambda:wear.top(b,mod(wear.JACKET,rows=[(.78,.196,-.138,.146),(.90,.200,-.144,.148),(1.0,.205,-.150,.150),(1.10,.206,-.153,.147),(1.20,.206,-.154,.144),(1.28,.204,-.150,.144),(1.35,.194,-.136,.142)],hem=.86),over=[p],bend=1.6e-6,long4=2.2e-5,long=1.09,body_long=1.05,cuffs=.72,hemstiff=3.,front=.3,sewn=.200,tag='ha'));o=Outfit('hoodie',b);o.pose=a.pose
    o.top(a,'hoodie',draw_hoodie(k),skirt=.25);o.legs(p,'jeans',draw_jeans(k,(.55,.50,.42),.9));h=hood(a,[p],draw_hood('knit',(.92,.92,.92),None),depth=.17,tag='hh');h.skin=rig.collar(b,h.V);h.tint=1;o.parts.append(h);shirt(o,[a],draw_shirt('crew',(.72,.71,.68)),top=1.512);pack(o,a);o.shoes('sneaker',color=(.135,.155,.21),laces=(.80,.80,.77),sole=(.78,.77,.73),soil=.16);boots_in(o);o.hands('relax');return o,[(.42,.50,.55),(.23,.25,.29),(.55,.23,.17)]
def ridge(n):return 1-np.minimum(np.abs(n)*1.35,1.6)
def pack(o,a,scale=1.):
    """Рюкзак с лямками"""
    b=o.b;k=b.k*scale;y0=1.225*b.k;zb=float(np.median(a.V[(np.abs(a.V[:,1]-1.25*b.k)<.05)&(a.V[:,2]>.09)&(np.abs(a.V[:,0])<.06),2]));lo=np.array([-.19*k,y0-.27*k,zb-.03]);hi=np.array([.19*k,y0+.27*k,zb+.24*k]);g=Grid(lo,hi,.0052);P=g.P;Q=(np.abs(P[0]),P[1]-y0,P[2]-zb-.082*k);d=box(Q,(0,.01*k,0),(.142*k,.222*k,.070*k),.055*k,rot((1,0,0),.05));d=smin(d,box(Q,(0,-.080*k,.070*k),(.110*k,.105*k,.040*k),.032*k),.012);d=smin(d,box(Q,(.145*k,-.10*k,.0),(.022*k,.080*k,.046*k),.018*k),.012);d=d-.0045*fbm(P,(8,10,8),61,3)*ss(-.02,.05,P[2]-zb)-.0025*ridge(noise(P,(15,19,15),63));S,sd=wear.solid([(a.V,a.T,.002)],lo,hi,g.dx,.08);sh=tuple(min(p_,q_) for p_,q_ in zip(d.shape,sd.shape));d=smax(d[:sh[0],:sh[1],:sh[2]],-sd[:sh[0],:sh[1],:sh[2]],.008)
    def dr(c):
        s=Cloth(c,(.92,.92,.92),.80);twill(s,31,.35,.4,.8);p=c['p0'];x,y,z=p[:,0]/k,(p[:,1]-y0)/k,(p[:,2]-zb)/k;back=z>.10
        for d_ in(np.where(back,y-.135+.35*np.abs(x),9),np.where(z>.17,y-.012,9),np.where(back&(np.abs(x)>.02),np.abs(x)-.118,9)):s.zip(d_,x+y,.0016,(.34,.33,.33))
        m=ss(.001,-.001,rbox(x,y,0,-.055,.026,.013,.003))*(z>.17);s.mix(m,(.78,.78,.76),tint=0);return s.out()
    p=blob(d,g,'pack',dr,None,.8,.8);w=rig.W(len(p.V));w[:,rig.IX['chest']]=.8;w[:,rig.IX['spine']]=.2;p.skin=w;p.tint=3;o.parts.append(p);S=scene(a.V,a.T);ks=b.k;t=np.linspace(0,1,36)[:,None]
    for sd in(1,-1):
        an=lerp(-1.75,1.95,t);cx=np.c_[sd*lerp(.100,.128,np.abs(t-.5)*2)*ks,0*t+1.28*ks,0*t+.02*ks];d_=np.c_[sd*.10*ss(.75,1.,t),np.cos(an),np.sin(an)];path=round_(hug(S,cx,d_,.006),6);n=path-np.array([0,1.28*ks,.02*ks]);n[:,0]*=.15;wd=np.interp(t[:,0],[0,.16,.30,.8,1],[.011,.012,.030,.030,.026]);q=tapeline(path,n,wd,'lace%d'%sd,solid_cloth('twill',(.78,.78,.78),1.,at=.004),.008,.4);w=rig.W(len(q.V));rig.torso(w,b,q.V,np.ones(len(q.V)),0.);q.skin=rig.norm(w);q.tint=3;o.parts.append(q)
def draw_puffer(k,step=.052):
    def f(c):
        s=Cloth(c,(.95,.95,.95),.42);nylon(s,33,.5,.40);y=c['p0'][:,1];w=np.where(c['arm']>0,c['t'],y);d=((w/step+.02*np.sin(s.u*30))%1-.5)*step;p=np.sqrt(np.clip(1-(d/(step*.5))**2,0,1));s.h+=.010*p;cr=uvn(c,(60,28),5);s.h+=.0018*np.exp(-((np.abs(d)-step*.5)/.010)**2)*cr;s.mul(.90+.12*p+.04*cr*(1-p));l,g=stitch(step*.5-np.abs(d),s.u,.0012);s.mul(1-.10*l-.15*np.exp(-((step*.5-np.abs(d))/.0016)**2));rb=np.maximum(ss(.030,.027,c['hem']),ss(.030,.027,c['cuff']));s.h=lerp(s.h,.001*np.sin(s.u*900),rb);s.mix(rb,(.62,.62,.62));s.mul(1-.5*c['inside'])
        if c['panel']==0:s.patch(rbox(s.u,s.v,0,1.*k,.012,.6*k,.002),.002,s.v,.003);s.zip(s.u,s.v,.0026,(.90,.88,.80),(.12,.12,.13))
        return s.out()
    return f
@outfit
def kid():
    b=bd.Body('C',1.20);k=b.k;p=cached('kid_p2',lambda:wear.pants(b,mod(wear.JEANS,leg=[(.86,.106),(.80,.102),(.66,.094),(.52,.086),(.42,.079),(.34,.0600),(.24,.0490)],hem=.235,dx=.0056),long4=1e-5,plastic=.01,long=1.02,tag='kp'));a=cached('kid_a',lambda:wear.top(b,mod(wear.JACKET,rows=[(.72,.205,-.160,.168),(.82,.207,-.165,.170),(.95,.208,-.170,.166),(1.10,.206,-.170,.158),(1.20,.204,-.165,.154),(1.28,.202,-.158,.152),(1.35,.192,-.142,.148)],hem=.80,sleeve=[(0,.092),(.2,.090),(.5,.086),(.85,.080),(1,.079),(1.3,.074),(1.6,.068),(1.96,.056)],dx=.0054),over=[p],bend=2e-6,long4=2e-5,long=1.06,cuffs=.80,front=2.,tag='ka'));o=Outfit('kid',b);o.pose=a.pose
    o.top(a,'puffer',draw_puffer(k),skirt=.4);o.legs(p,'jeans',draw_jeans(k,(.55,.45,.30),.8));o.collar(stand_collar(a,[p],height=.075,flare=.05,open_=.15,draw=solid_cloth('nylon',(.90,.90,.90),1.),tag='kc',thick=.012));o.shoes('welly',size=.98,color=(.50,.115,.085),sole=(.50,.45,.36));into_boots(named(o,'jeans'),b,.98,pose=a.pose);o.hands('relax',size=.98);return o,[(.85,.62,.12),(.18,.31,.49)]
def draw_quilt(k):
    def f(c):
        s=Cloth(c,(.93,.93,.93),.55);u,v=s.u,s.v;a,b_=(u+v)/.062,(u-v)/.062;da,db=np.abs((a%1)-.5),np.abs((b_%1)-.5);p=np.sqrt(np.clip(np.minimum(.5-da,.5-db)*2,0,1));nylon(s,35,.4,.52);s.h+=.0050*p;s.mul(.82+.22*p);ln=np.minimum(.5-da,.5-db)*.062*.7;l,g=stitch(ln,u,.0006);s.mul(1-.3*l);y=c['p0'][:,1];s.seam(c['side'],y,None);s.seam(c['hole'],c['round'],None);bd_=np.maximum.reduce([ss(.014,.012,c['hem']),ss(.014,.012,c['cuff']),ss(.014,.012,c['neck'])]);s.h=lerp(s.h,.002,bd_);s.mix(bd_,(.42,.34,.24),rough=.9,tint=.4);s.mul(1-.5*c['inside'])
        if c['panel']==0:
            m=ss(.016,.0148,np.abs(u));s.h=lerp(s.h,.003,m);s.mix(m,(.42,.34,.24),tint=.4,rough=.9)
            for j in range(6):s.button(0,(.88+.085*j)*k,.0072,BRASS)
            for sd in(-1,1):d=rbox(u,v,sd*.108*k,.945*k,.062*k,.068*k,.008);s.patch(d,.0036,u,.004);e=ss(.0065,.005,np.abs(d+.006));s.mix(e*(d<0),(.42,.34,.24),tint=.4)
        return s.out()
    return f
@outfit
def quilt():
    b=bd.Body('F',1.69);k=b.k;p=cached('quilt_p',lambda:wear.pants(b,mod(wear.JEANS,leg=[(.86,.0940),(.80,.0900),(.66,.0770),(.52,.0620),(.36,.0600),(.18,.0520),(.0,.0500)],hem=.07,ease=.004),long4=2e-5,plastic=.01,long=1.04,tag='qp'));a=cached('quilt_a',lambda:wear.top(b,mod(LTOP,rows=[(.72,.205,-.150,.176),(.84,.203,-.146,.174),(.95,.196,-.142,.164),(1.05,.182,-.138,.142),(1.12,.174,-.140,.130),(1.20,.172,-.147,.126),(1.28,.172,-.153,.126),(1.35,.163,-.132,.126)],hem=.81,sleeve=[(0,.072),(.2,.069),(.5,.064),(.85,.058),(1,.057),(1.3,.054),(1.6,.050),(1.96,.044)]),over=[p],bend=1.2e-6,long4=1.4e-5,long8=8e-5,long=1.05,cuffs=.9,vee=(1.39,.26),tag='qa'));o=Outfit('quilt',b);o.pose=a.pose
    o.top(a,'jacket',draw_quilt(k),skirt=.45);o.legs(p,'jeans',draw_jeans(k,THREAD,.65));o.collar(fold_collar(a,[p],draw=draw_cord((.40,.32,.22),.35),stand=.026,fall=.044,point=.014,open_=.4,tag='qc'));q=scarf(b,draw_scarf(((.95,.95,.95),(.70,.70,.70),(1.,1.,1.)),.05,1.,'plain'),ends=False,seed=5,r=(.030,.017));q.tint=3;o.parts.append(q);o.shoes('boot',size=.93,color=(.17,.105,.065));boots_in(o);o.hands('relax',left='grip');return o,[(.27,.32,.21),(.21,.28,.42),(.61,.51,.38)]
# -------------------------------------------------------------------- рабочая одежда
def draw_work(k,strips=True,tint=1.):
    """Куртка-спецовка"""
    def f(c):
        s=Cloth(c,(.92,.92,.92),.9,tint);twill(s,41,.35,.45,1.);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;s.seam(c['side'],y);s.seam(c['shoulder'],x);s.seam(c['hole'],c['round'],side=-1);s.seam(c['inseam'],c['t']);s.hem(c['hem'],u,.03);s.hem(c['cuff'],u,.045);s.mul(1-.5*c['inside'])
        if c['panel']==0:
            s.patch(rbox(u,v,0,1.1*k,.026*k,.6*k,.003),.0022,v,.004)
            for j in range(6):s.button(0,(.90+.1*j)*k,.0068,(.20,.20,.21))
        if strips:
            for q in(.136,.240):tape(s,np.where(c['arm']>0,c['t']-q*k,9),.021)
        return s.out()
    return f
def draw_cargo(k,strips=True,dust=.6):
    def f(c):
        s=Cloth(c,(.92,.92,.92),.9);twill(s,43,.40,.5,1.1);y=c['p0'][:,1];u,v=s.u,s.v;s.seam(c['side'],y);s.seam(c['inseam'],y);s.seam(c['centre'],v);s.hem(c['hem'],u,.02);s.mul(1-.5*c['inside']);kn=np.exp(-((y-.53*k)/.10)**2)*ss(.02,-.07,c['p0'][:,2]);s.mul(1+.07*kn);dirt=dust*np.clip(kn*.6+ss(.30,.05,y)*.7,0,1)*np.clip(.4+.6*fbm((c['p0'][:,0],y,c['p0'][:,2]),22,5,3),0,1);s.mix(dirt*.45,(.30,.27,.23),tint=.4)
        sg=(-1 if c['panel'] in(0,3) else 1);cx=sg*.155*k;s.patch(rbox(u,v,cx,.62*k,.075*k,.080*k,.006),.0046,u+v,.004);s.patch(rbox(u,v,cx,.692*k,.079*k,.026*k,.005),.0030,u+v,.004)
        if c['panel']<2:s.patch(rbox(u,v,(.092 if c['panel']==1 else -.092)*k,.49*k,.075*k,.13*k,.01),.0016,u+v,.004)
        if strips:
            for h in(.300,.375):tape(s,v-h*k,.024)
        return s.out()
    return f
def draw_vest(k,text=None):
    def f(c):
        s=Cloth(c,(.96,.96,.96),.72);u,v=s.u,s.v;y=c['y'];a=uvn(c,(16,20),51);h1,e1=crumple(c,.060,51);h2,e2=crumple(c,.027,52);kk=.5+.5*np.clip(uvn(c,(8,9),53),-1,1);s.h+=(.0011*h1+.00045*h2)*kk+.0009*a;s.mul(1+.05*(e1+.6*e2)*kk+.05*fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),9,5,2));mesh=((u/.0024)%1>.35)&((v/.0024)%1>.35);s.mul(1-.06*mesh);s.seam(c['side'],v,None);soil=np.clip(fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),10,9,3)*.5+.1,0,1)*(.05 if text else .16);s.mix(soil,(.40,.37,.27),tint=.6);e=ss(.0095,.0085,c['edge']);s.h+=.0012*e;s.mix(e,(.34,.35,.37),rough=.8,tint=.0);l,g=stitch(c['edge'],u+v,.008)
        for h in(.985,1.105):tape(s,(y-h)*k,.0255)
        for sd in(-1,1):tape(s,np.where(y>1.105,c['x']-sd*.112,9)*k,.0255)
        if c['panel']==0:s.mix(ss(.0105,.0095,np.abs(u)),(.34,.35,.37),tint=0,rough=.8);s.zip(u,v,.0024,(.30,.30,.31))
        if text:
            if c['panel']==1:m=ss(.001,-.001,rbox(u,v,0,1.27*k,.155*k,.040*k,.004));s.mix(m,(.10,.20,.52),tint=0,rough=.5);stamp(s,letters(text),0,1.27*k,.052*k,(.82,.83,.82),rough=.0)
            else:m=ss(.001,-.001,rbox(u,v,.066*k,1.235*k,.052*k,.017*k,.003));s.mix(m,(.10,.20,.52),tint=0,rough=.5);stamp(s,letters(text),.066*k,1.235*k,.020*k,(.82,.83,.82),rough=.0)
        s.mul(1-.45*c['inside']);return s.out()
    return f
WORK=mod(wear.JACKET,rows=[(.74,.208,-.146,.153),(.86,.208,-.148,.153),(1.0,.206,-.151,.148),(1.10,.204,-.152,.144),(1.20,.204,-.153,.142),(1.28,.202,-.150,.142),(1.35,.193,-.137,.141)],hem=.84)
CARGO=mod(wear.JEANS,leg=[(.86,.1010),(.80,.0990),(.66,.0920),(.52,.0830),(.36,.0790),(.18,.0750),(.0,.0720)],hem=.055)
@outfit
def dock():
    b=bd.Body('M',1.79,girth=1.02);k=b.k;p=cached('dock_p',lambda:wear.pants(b,CARGO,long4=1.2e-5,plastic=.012,long=1.055,tag='dp'));a=cached('dock_a',lambda:wear.top(b,WORK,over=[p],bend=8e-7,long4=8e-6,long8=5e-5,plastic=.006,long=1.06,cuffs=.86,tag='da'));o=Outfit('dock',b);o.pose=a.pose
    o.top(a,'jacket',draw_work(k),tint=2,skirt=.4);q=borrow(vest(b,a,[p],draw_vest(k),tag='dv'),o.main);q.tint=1;o.parts.append(q);o.legs(p,'legsuit',draw_cargo(k));o.collar(stand_collar(a,[p],height=.052,flare=.05,open_=.3,draw=solid_cloth('twill',(.90,.90,.90),1.),tag='dc',thick=.005),2);shirt(o,[a],draw_shirt('crew',(.30,.31,.33)),top=1.525);o.shoes('work',color=(.13,.10,.075));boots_in(o);o.hands('relax',glove=(.22,.20,.17));return o,[(.85,.88,.16),(.145,.19,.25)]
def draw_hivis(k):
    """Двухцветная сигнальная куртка"""
    def f(c):
        s=Cloth(c,(.96,.96,.96),.80);twill(s,45,.25,.5,1.);y,x=c['p0'][:,1]/k,c['p0'][:,0];u,v=s.u,s.v;low=np.where(c['arm']>0,ss(.300,.302,c['t']/k),ss(1.018,1.016,y));s.mix(low,(.10,.13,.19),tint=0.);s.seam(c['side'],v);s.seam(c['shoulder'],x);s.seam(c['hole'],c['round'],side=-1);s.seam(c['inseam'],c['t']);s.hem(c['hem'],u,.03);s.hem(c['cuff'],u,.04);s.mul(1-.5*c['inside']);body=c['arm']<=0
        for h in(1.060,1.175):tape(s,np.where(body,(y-h)*k,9),.0255)
        for q in(.165,.265):tape(s,np.where(~body,c['t']-q*k,9),.0255)
        for sd in(-1,1):tape(s,np.where(body&(y>1.175),np.abs(x)-.108*k,9),.0255)
        soil=np.clip(fbm((c['p0'][:,0],c['p0'][:,1],c['p0'][:,2]),9,9,3)*.6+.02,0,1)*.17+.22*ss(.05,.0,c['cuff'])+.16*ss(.06,.0,c['hem']);s.mix(soil*(s.r>.2),(.30,.27,.21),tint=.5)
        if c['panel']==0:
            s.patch(rbox(u,v,0,1.1*k,.028*k,.6*k,.003),.0026,v,.004)
            for sd in(-1,1):s.patch(rbox(u,v,sd*.108*k,.935*k,.060*k,.062*k,.006),.003,u+v,.004)
        if c['panel']==1:stamp(s,letters('NORDHAFEN'),0,1.270*k,.027*k,(.10,.13,.19));stamp(s,letters('TERMINAL'),0,1.238*k,.016*k,(.10,.13,.19))
        return s.out()
    return f
@outfit
def dock2():
    b=bd.Body('M',1.76,girth=1.10,belly=.030,limb=1.05);k=b.k;p=cached('dock2_p',lambda:wear.pants(b,CARGO,long4=1.2e-5,plastic=.012,long=1.06,tag='ep'));a=cached('dock2_a',lambda:wear.top(b,mod(WORK,hem=.80,ease=.004),over=[p],bend=9e-7,long4=8e-6,long8=4e-5,plastic=.006,long=1.05,cuffs=.86,tag='ea'));o=Outfit('dock2',b);o.pose=a.pose
    o.top(a,'jacket',draw_hivis(k),skirt=.45);o.legs(p,'legsuit',draw_cargo(k));o.collar(stand_collar(a,[p],height=.055,flare=.05,open_=.3,draw=solid_cloth('twill',(.11,.14,.20),0.),tag='ec',thick=.006));shirt(o,[a],draw_shirt('plaid'),top=1.532);o.shoes('work',color=(.10,.085,.07));boots_in(o);o.hands('relax');return o,[(.98,.42,.10),(.17,.20,.26)]
def draw_police(k):
    def f(c):
        s=Cloth(c,(.075,.095,.15),.82,0.);twill(s,47,.35,.3,1.);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;s.seam(c['side'],y);s.seam(c['shoulder'],x);s.seam(c['hole'],c['round'],side=-1);s.seam(c['inseam'],c['t']);s.hem(c['hem'],u,.03);s.hem(c['cuff'],u,.035);s.mul(1-.5*c['inside'])
        if c['panel']==0:s.patch(rbox(u,v,0,1.1*k,.024*k,.6*k,.003),.0022,v,.004);s.zip(u-.022,v,.002,(.12,.12,.125))
        tape(s,np.where(c['arm']>0,c['t']-.215*k,9),.0125)
        if c['panel'] in(2,4):
            x_,y_=c['p0'][:,2]-.02*k,.118*k-c['t'];sh=np.maximum(np.maximum(np.abs(x_)-.030*k*np.sqrt(np.clip((y_+.040*k)/(.050*k),0,1)),y_-.034*k),-y_-.040*k);s.mix(ss(.0006,-.0006,sh),(.74,.75,.74),h=.0012,tint=0.);s.mix(ss(.0006,-.0006,sh+.0026*k),(.055,.085,.19),tint=0.)
            ag=np.arctan2(x_,y_);r_=np.hypot(x_,y_);st=.0135*k*(.62+.38*np.cos(((ag/(2*np.pi/8)+.5)%1-.5)*2*np.pi));s.mix(ss(.0006,-.0006,r_-st),(.78,.79,.78),tint=0.);s.mix(ss(.0006,-.0006,r_-.0052*k),(.10,.20,.42),tint=0.)
        return s.out()
    return f
@outfit
def police():
    b=bd.Body('M',1.83,girth=1.02,shoulder=1.03);k=b.k;p=cached('police_p',lambda:wear.pants(b,mod(CARGO,leg=[(.86,.0990),(.80,.0965),(.66,.0890),(.52,.0780),(.36,.0730),(.18,.0690),(.0,.0660)]),long4=1.2e-5,plastic=.010,long=1.05,tag='op'));a=cached('police_a',lambda:wear.top(b,mod(WORK,hem=.88),over=[p],bend=8e-7,long4=8e-6,long8=5e-5,plastic=.006,long=1.055,cuffs=.84,tag='oa'));o=Outfit('police',b);o.pose=a.pose
    o.top(a,'jacket',draw_police(k),tint=0,skirt=.3);q=borrow(vest(b,a,[p],draw_vest(k,'POLIZEI'),hem=.955,tag='ov'),o.main);q.tint=1;o.parts.append(q);o.legs(p,'legsuit',draw_cargo(k,False,.07));o.collar(stand_collar(a,[p],height=.048,flare=.06,open_=.3,draw=solid_cloth('twill',(.075,.095,.15),0.),tag='oc',thick=.004),0);shirt(o,[a],draw_shirt('shirt',(.52,.62,.76)),top=1.528);gearbelt(o,a);o.shoes('work',color=(.035,.033,.032),soil=.25);boots_in(o);o.hands('relax');return o,[(.88,.90,.17),(.075,.095,.15)]
def gearbelt(o,a):
    """Ремень с кобурой, рацией и подсумками"""
    b=o.b;k=b.k;q=belt(b,[a],.915,.048,solid_cloth('leather',(.035,.034,.034),0.,at=.004),off=.006,th=.005);q.tint=0;o.parts.append(q);R=q.V
    def pouch(ang,size,name,dy=0.,col=(.04,.039,.038)):
        d=np.array([np.sin(ang),0,-np.cos(ang)]);m=np.abs(np.arctan2(R[:,0],-(R[:,2]-.01*k))-ang)<.15;r=np.hypot(R[m,0],R[m,2]-.01*k).max();c=np.array([0,(.915+dy)*k,.01*k])+d*(r+size[2]*.9);A=np.stack([np.array([np.cos(ang),0,np.sin(ang)]),np.array([0,1.,0]),d],1);g=Grid(c-.12,c+.12,.0046);e=box(g.P,c,size,.010,A);e=smin(e,box(g.P,c+np.array([0,size[1]*.45,0])+d*.004,(size[0]*1.05,size[1]*.42,size[2]),.010,A),.003)
        def dr(q_):s=Cloth(q_,col,.45,0.);leather(s,3,.3);return s.out()
        x=blob(e,g,name,dr,None,.3,.8);w=rig.W(len(x.V));w[:,rig.IX['hips']]=.75;w[:,rig.IX['spine']]=.25;x.skin=w;x.tint=0;o.parts.append(x)
    pouch(1.55,(.034,.078,.022),'holster',-.05);pouch(-1.45,(.026,.055,.018),'pouchA',-.012);pouch(-1.05,(.024,.045,.016),'pouchB',-.008);pouch(2.35,(.026,.062,.020),'radio',.004,(.05,.05,.052))
SIT=dict(thighR=82,thighL=82,kneeR=80,kneeL=80,openR=7,openL=7)
def seated(b,tag,pants,topspec,arms,over_kw={},pants_kw={}):
    """Посадка сидя: брюки и куртка садятся вместе с телом"""
    p=cached(tag+'_p',lambda:wear.pants(b,pants,long4=1.2e-5,plastic=.01,long=1.04,final=SIT,moves=.6,steps=3300,tag=tag+'p',**pants_kw));fin={**SIT,**arms};a=cached(tag+'_a',lambda:wear.top(b,topspec,bend=9e-7,long4=8e-6,long8=5e-5,plastic=.006,long=1.05,cuffs=.86,final=fin,tag=tag+'a',**over_kw));return p,a
def named(o,*n):return next(p for p in o.parts if p.name in n)
@outfit
def docksit():
    b=bd.Body('M',1.78,girth=1.04);k=b.k;arms={**aim_arm(b,'R',(.215*k,1.055*k,-.340*k),10),**aim_arm(b,'L',(-.135*k,1.100*k,-.360*k),10)};p,a=seated(b,'docksit',CARGO,mod(WORK,hem=.91),arms);o=Outfit('docksit',b);o.pose=a.pose
    o.top(a,'jacket',draw_work(k),tint=2,skirt=.2);q=borrow(vest(b,a,[],draw_vest(k),hem=.965,tag='sv',sit=True),o.main);q.tint=1;o.parts.append(q);tuck(o.main,[sheet_out(q)],.0050,.13,skip=o.main.sleeve>.30,face=-.2);tuck(o.main,[sheet_out(q)],.0045,.045,face=.10);tuck(o.main,[sheet_out(q)],.0050,.024,skip=o.main.sleeve>.80,face=-.7);o.legs(p,'legsuit',draw_cargo(k));o.collar(stand_collar(a,[],height=.052,flare=.05,open_=.3,draw=solid_cloth('twill',(.90,.90,.90),1.),tag='sc',thick=.005),2);shirt(o,[a],draw_shirt('crew',(.30,.31,.33)),top=1.525);tuck(named(o,'legsuit'),[(a.V,a.T)],.004);o.shoes('work',color=(.13,.10,.075));o.hands('wheel',glove=(.22,.20,.17));return o,[(.85,.88,.16),(.145,.19,.25)]
CHECK=((.62,.17,.13),(.13,.14,.19),(.80,.74,.60))
def draw_plaidshirt(k):
    def f(c):
        s=Cloth(c,(.9,.9,.9),.92,0.);plaid(s,CHECK,.060);twill(s,49,.15,.3,.8);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;s.seam(c['side'],y);s.seam(c['shoulder'],x);s.seam(c['hole'],c['round'],side=-1);s.seam(c['inseam'],c['t']);s.hem(c['cuff'],u,.050);s.hem(c['hem'],u,.008);s.mul(1-.5*c['inside'])
        if c['panel']==0:
            s.patch(rbox(u,v,0,1.1*k,.017*k,.6*k,.003),.0014,v,.003)
            for j in range(6):s.button(0,(.95+.085*j)*k,.0055,(.80,.78,.70),'flat',.0014)
            for sd in(-1,1):s.patch(rbox(u,v,sd*.088*k,1.235*k,.052*k,.058*k,.006),.0014,u+v,.003)
        return s.out()
    return f
@outfit
def farmsit():
    b=bd.Body('M',1.77,girth=1.07,belly=.028);k=b.k;arms={**aim_arm(b,'R',(.170*k,1.125*k,-.375*k),10),**aim_arm(b,'L',(-.170*k,1.125*k,-.375*k),10)};p,a=seated(b,'farmsit2',mod(CARGO,waist=1.075,ease=.018,leg=[(.86,.101),(.80,.099),(.66,.092),(.52,.084),(.42,.076),(.34,.0600),(.24,.0490)],hem=.235),mod(WORK,hem=.93,sleeve=[(0,.072),(.2,.068),(.5,.062),(.85,.056),(1,.055),(1.3,.052),(1.6,.047),(1.96,.040)],rows=[(.80,.186,-.140,.138),(.93,.186,-.142,.138),(1.05,.184,-.146,.132),(1.15,.186,-.148,.130),(1.25,.188,-.147,.134),(1.30,.186,-.143,.137),(1.35,.181,-.132,.137)]),arms);o=Outfit('farmsit',b);o.pose=a.pose
    o.top(a,'shirt',draw_plaidshirt(k),tint=0,skirt=.1);tuck(o.parts[-1],[(p.V,p.T)],.004);o.legs(p,'jeans',draw_jeans(k,THREAD,.7));bib(o,a,p)
    def cl(c):s=Cloth(c,(.9,.9,.9),.92,0.);plaid(s,CHECK,.060);twill(s,49,.1,.2,.4);s.hem(c['edge'],c['along'],.005);return s.out()
    o.collar(fold_collar(a,[],draw=cl,stand=.026,fall=.040,point=.022,open_=.45,tag='fc'),0);shirt(o,[a],draw_shirt('crew',(.72,.72,.70)),top=1.51);o.shoes('welly',color=(.115,.135,.10),sole=(.10,.09,.075));into_boots(named(o,'jeans'),b,1.,pose=a.pose);o.hands('wheel');return o,[(1,1,1),(.20,.265,.37)]
def bib(o,a,p):
    """Нагрудник и лямки комбинезона"""
    b=o.b;k=b.k;V=np.concatenate([a.V,p.V]);T=np.concatenate([a.T,p.T+len(a.V)]);S=scene(V,T);n,m=30,34;xs=np.linspace(-1,1,n);ys=np.linspace(1.035,1.325,m);X,Y=np.meshgrid(xs,ys,indexing='ij');w=lerp(.150,.108,(Y-1.035)/.29)*k;o_=np.stack([X*w,Y*k,np.full(X.shape,-.6)],-1).reshape(-1,3);h=S.run(o_.astype('f'),np.tile(np.array([0,0,1.],'f'),(len(o_),1)),output=True)['tfar'];G=np.stack([X*w,Y*k,-.6+np.minimum(h,.6).reshape(X.shape)-.0055],-1);U=np.stack([-X*w,Y*k],-1)
    for _ in range(6):G[:,1:-1,2]=np.minimum(G[:,1:-1,2],.25*G[:,:-2,2]+.5*G[:,1:-1,2]+.25*G[:,2:,2]);G[1:-1,:,2]=np.minimum(G[1:-1,:,2],.25*G[:-2,:,2]+.5*G[1:-1,:,2]+.25*G[2:,:,2])
    N=vnormals(G.reshape(-1,3),quads2tris(G.reshape(-1,3),gridfaces(n,m)))
    if N[:,2].mean()>0:G=G[::-1];U=U[::-1]
    def dr(c):
        s=Cloth(c,(.80,.82,.86),.88);denim(s,.7,5);s.hem(c['edge'],s.u+s.v,.007,THREAD);s.patch(rbox(s.u,s.v,0,1.20*k,.070*k,.058*k,.006),.002,s.u+s.v,.004,THREAD)
        for sd in(-1,1):s.button(sd*.088*k,1.302*k,.0095,BRASS)
        return s.out()
    def tb(c):s=Cloth(c,(.80,.82,.86),.88);denim(s,.7,5);s.hem(c['edge'],s.u,.004,THREAD);return s.out()
    q=ribbon_part(G,U,'bib',dr,budget=.5);w=rig.W(len(q.V));rig.torso(w,b,q.V,np.ones(len(q.V)),0.);q.skin=rig.norm(w);q.tint=2;o.parts.append(q);t=np.linspace(0,1,44)[:,None]
    for sd in(1,-1):
        an=lerp(-1.95,2.52,t);cx=np.c_[sd*lerp(.088,.040,t)*k,0*t+1.28*k,0*t+.02*k];path=round_(hug(S,cx,np.c_[0*t,np.cos(an),np.sin(an)],.006),5);nn=path-np.array([0,1.28*k,.02*k]);nn[:,0]=0;q=tapeline(path,nn,.017,'brace%d'%sd,tb);w=rig.W(len(q.V));rig.torso(w,b,q.V,np.ones(len(q.V)),0.);q.skin=rig.norm(w);q.tint=2;o.parts.append(q)
def draw_denimjacket(k):
    def f(c):
        s=Cloth(c,(.80,.82,.86),.88);denim(s,.6,15);y,x=c['p0'][:,1],c['p0'][:,0];u,v=s.u,s.v;T_=(.50,.46,.40);s.seam(c['side'],y,.0065,T_);s.seam(c['shoulder'],x,.0065,T_);s.seam(c['hole'],c['round'],.0065,T_,side=-1);s.seam(c['inseam'],c['t'],.0065,T_);s.hem(c['hem'],u,.035,T_);s.hem(c['cuff'],u,.045,T_);s.hem(c['neck'],v,.006,T_);s.mul(1-.5*c['inside'])
        if c['panel']==0:
            s.patch(rbox(u,v,0,1.1*k,.024*k,.6*k,.003),.0022,v,.004,T_);s.zip(u,v,.0024,(.50,.44,.32));s.seam(np.where(np.abs(u)>.024*k,v-1.275*k,9),u,.0065,T_)
            for sd in(-1,1):s.patch(np.maximum(rbox(u,v,sd*.100*k,1.250*k,.058*k,.024*k,.004),(1.226*k+np.abs(u-sd*.1*k)*.3)-v),.0028,u+v,.004,T_);s.button(sd*.100*k,1.243*k,.0072,BRASS)
        if c['panel']==1:s.seam(v-1.31*k,u,.0065,T_)
        return s.out()
    return f
@outfit
def drivesit():
    b=bd.Body('M',1.80,girth=1.02,shoulder=1.02);k=b.k;arms={**aim_arm(b,'R',(.190*k,1.225*k,-.430*k),15),**aim_arm(b,'L',(-.190*k,1.225*k,-.430*k),15)};p,a=seated(b,'drivesit',wear.JEANS,mod(WORK,hem=.90),arms,dict(vee=(1.33,.30)));o=Outfit('drivesit',b);o.pose=a.pose
    def cl(c):s=Cloth(c,(.80,.82,.86),.88);denim(s,.5,15);s.hem(c['edge'],c['along'],.005,(.5,.46,.4));return s.out()
    o.top(a,'jacket',draw_denimjacket(k),skirt=.2);o.legs(p,'jeans',draw_jeans(k));o.collar(fold_collar(a,[],draw=cl,stand=.03,fall=.052,point=.020,open_=.55,tag='vc'));shirt(o,[a],draw_shirt('crew',(.42,.43,.45)),top=1.505);tuck(named(o,'jeans'),[(a.V,a.T)],.004);o.shoes('boot',color=(.16,.11,.075));o.hands('wheel');return o,[(.22,.27,.36),(.20,.265,.37)]
def make(n,export=True):
    o,t=OUT_[n]();o.build();o.view(t,'o_'+n)
    if n.endswith('sit'):                                                        # для водителей в потоке: цвет прямо в вершинах
        for li in(1,2,3):
            q=[(p_.tint,L) for p_,L in o.levels[li]];b=np.cumsum([0]+[len(L['V']) for _,L in q]);uv=np.concatenate([L['uv'] for _,L in q])/o.size;c=tex(o.A,uv);np.savez(TMP/f'sit_{n}_{li}.npz',V=np.concatenate([L['V'] for _,L in q]),N=np.concatenate([L['N'] for _,L in q]),T=np.concatenate([L['T']+b[i] for i,(_,L) in enumerate(q)]),c=c,ao=tex(o.B[...,2:3],uv),tint=np.concatenate([np.full(len(L['V']),t_) for t_,L in q]),eye=eye(o.b))
    if export:o.export(seated=n.endswith('sit'),eye=eye(o.b))
    return n
if __name__=='__main__':
    names=[a for a in sys.argv[1:] if a in OUT_] or list(OUT_);ex='--export' in sys.argv
    if len(names)>1:
        from concurrent.futures import ProcessPoolExecutor,as_completed
        with ProcessPoolExecutor(3) as pool:
            for f in as_completed([pool.submit(make,n,ex) for n in names]):
                try:print('готов',f.result())
                except Exception as e:import traceback;traceback.print_exception(e)
    else:make(names[0],ex)
