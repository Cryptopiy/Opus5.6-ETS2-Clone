"""Гардероб: сборка комплектов одежды, запекание листов, уровни детализации, запись для игры."""
from core import *
import body as bd,wear,atlas,paint,tailor,limbs,rig,pickle,hashlib
from paint import *
from tailor import *
BRASS=(.44,.34,.20);STEEL=(.42,.43,.44);THREAD=(.62,.42,.20)
def cached(key,fn):
    f=TMP/f'fit_{key}.pkl'
    if f.exists() and '--sim' not in sys.argv:
        with f.open('rb') as h:return pickle.load(h)
    r=fn()
    with f.open('wb') as h:pickle.dump(r,h)
    return r
def calm(fit,it=3):
    """Рябь симуляции размером с ячейку сетки убирается, складки остаются. Края не трогаются"""
    import copy
    f=copy.copy(fit);T=fit.T;b=np.zeros(len(fit.V),bool);b[border(T).ravel()]=True;V=np.asarray(fit.V,float).copy();M=averager(len(V),T)
    for _ in range(it):
        for l in(.62,-.34):V=np.where(b[:,None],V,V+l*(M@V-V))                                       # Таубин: без усадки
    f.V=V;return f
class Outfit:
    def __init__(s,name,b,tints=()):s.name,s.b,s.parts=name,b,[];s.tint={};s.glove=None
    def add(s,p,tint=0,skin=None,**k):p.tint=tint;p.skin=skin;s.parts.append(p);return p
    def top(s,fit,name,draw,tint=1,skirt=.55,**k):
        p=tops(calm(fit),name,draw,**k);p.extra['cav']=.014;s.add(p,tint,rig.top(s.b,p.fit.f,p.fit.V0,0.));p.sleeve=np.clip(p.fit.f['w'],0,1);s.main=p
        # полы ниже бёдер свободны: в игре их отодвигают ноги
        if skirt>0:p.free=ss(.985,.905,p.V[:,1]/s.b.k)*(1-p.sleeve)
        return p
    def legs(s,fit,name,draw,tint=2,**k):p=legs(calm(fit),name,draw,**k);p.extra['cav']=.013;return s.add(p,tint,rig.legs(s.b,p.fit.V0))
    def layers(s):
        """Что под чем лежит: нижние грани, закрытые верхом с запасом на движение, из уровней детализации убираются"""
        k=s.b.k;by=lambda *n:[p for p in s.parts if p.name in n];top=getattr(s,'main',None);out=[]
        if top is not None:
            out+=[(p,top,.105*k) for p in by('jeans','legsuit','skirt') if not s.name.endswith('sit')]+[(p,top,.035*k) for p in by('shirt')]
            for v in by('vest'):out.append((top,v,.035*k))
            for v in by('belt'):out.append((top,v,.0055*k))
        for sk in by('skirt'):out+=[(p,sk,.13*k) for p in s.parts if p.name.startswith('legs') and p is not sk and p.name!='legsuit']
        for q in by('jeans','legsuit'):out+=[(p,q,.034*k) for p in s.parts if p.name.startswith('shoe') and not getattr(s,'over_boots',False)]
        return out
    def hide(s):
        for p in s.parts:p.gone=(p.V0[:,1]>.100) if p.name.startswith('shoe') and s.name.endswith('sit') and s.name!='farmsit' else np.zeros(len(p.V),bool)
        for p in s.parts:p.deep=np.zeros(len(p.V),'f');p.over=False
        for p,o,m in s.layers():
            o.over=True
            t=o.T
            if hasattr(o,'sleeve'):t=t[(o.sleeve[t]<.35).all(1)]
            n=vnormals(o.V,t);u=np.unique(t);b=np.unique(border(t));q=o.V[u];d,i=cKDTree(q).query(p.V);inn=((p.V-q[i])*n[u][i]).sum(1)<-.0025
            ed=cKDTree(o.V[b]).query(p.V)[0] if len(b) else np.full(len(p.V),9.);up=p.V[:,1]>o.V[u][:,1].min();p.gone|=inn&(ed>m)&up;p.deep=np.maximum(p.deep,(inn&up)*ss(.004,.040,ed).astype('f'))
    def collar(s,p,tint=1):return s.add(p,tint,rig.collar(s.b,p.V))
    def shoes(s,kind,**k):
        b=s.b;a=b.J['ankle'];pose=s.pose
        for sd,m in(('R',1),('L',-1)):
            p=limbs.shoe(kind,m,b.k*k.get('size',1.)*(1.0 if b.kind!='F' else 1.02),at=(a[0],a[2]),name='shoe'+sd,**{x:y for x,y in k.items() if x!='size'});R,j=pose['ft'+sd];j0=b.joint('ft'+sd);p.V=(p.V-j0)@R.T+j;p.N=vnormals(p.V,p.T);s.add(p,0,rig.shoe(p.V,sd,b,p.V0))
    def hands(s,pose='relax',left=None,glove=None,size=1.,tint=4):
        b=s.b;k=b.k*(1. if b.kind=='M' else .93 if b.kind=='F' else 1.04)*size
        for sd,m,ps in(('R',1,pose),('L',-1,left or pose)):
            if ps is None:continue
            R,w=s.pose['ha'+sd];M=np.diag([m,1.,1.]);d=-b.fore;n=nrm(np.array([1.,0,0])*1.-d*(d@np.array([1.,0,0])));n=nrm(n+.18*np.array([0,0,1.]));n=nrm(n-d*(n@d));z=np.cross(n,d);A=np.stack([n,d,z],1);fr=M@R@M@A;p=limbs.hand(ps,m,k,fr,w*np.array([m,1,1]),b.kind=='F',glove,name='hand'+sd);s.add(p,0 if glove else tint,rig.hand(p.V,sd,p.V0))
    def build(s,size=2048,mm=1.3,counts=(13000,4600,1300,380)):
        t=time.time()
        for p in s.parts:p.prepare()
        s.hide();atlas.occlude(s.parts);s.mm=atlas.place(s.parts,size,mm);s.A,s.B,m=atlas.bake(s.parts,size);s.size=size;print(s.name,'лист',round(time.time()-t,1),'с')
        full=np.array([areas(p.V,p.T).sum() for p in s.parts]);seen=np.array([areas(p.V,p.T)[~p.gone[p.T].all(1)].sum() for p in s.parts]);keep=np.maximum(seen/full,.02)
        ar=np.array([a*p.budget*(3. if p.name[:4] in('shoe','hand') else 1.) for a,p in zip(seen,s.parts)]);sh=ar/ar.sum();s.levels=[]
        # крупные грани дальних уровней: закрытое уходит вглубь, верхний слой чуть наружу
        for li,c in enumerate(counts):
            row=[]
            for p,f,q in zip(s.parts,sh,keep):
                L=s.trim(p,atlas.lod(p,max(int(c*f/q),24)))
                if li:d=rig.lodfield(p,L,p.deep[:,None])[:,0];L['V']=L['V']+L['N']*((.0025,.007,.014)[li-1]*p.over-d*(.008,.018,.034)[li-1])[:,None]
                row.append((p,L))
            s.levels.append(row)
        print('  видно граней:',', '.join(f'{p.name} {q:.0%}' for p,q in zip(s.parts,keep) if q<.98))
        return s
    @staticmethod
    def trim(p,L):
        if not p.gone.any():return L
        g=rig.lodfield(p,L,p.gone[:,None].astype('f'))[:,0]>.5;T=L['T'][~g[L['T']].all(1)]
        if not len(T):T=L['T'][:1]
        u,i=np.unique(T,return_inverse=True);return {a:(i.reshape(-1,3).astype(L['T'].dtype) if a=='T' else v[u]) for a,v in L.items()}
    def metrics(s):
        """Размеры для походки: радиусы штанин, вход в карман, насколько руки опускаются до касания корпуса"""
        b=s.b;k=b.k;J=rig.joints(b,s.pose);j=lambda n:J[rig.IX[n]];V=np.concatenate([p.V for p in s.parts if p.name in('jeans','legsuit') or p.name.startswith('legs')]);V=V[V[:,0]>0];H,K,A=j('thighR'),j('shinR'),j('footR')
        def r(y,h=.022):
            a,c=(H,K) if y>K[1] else (K,A);m=np.abs(V[:,1]-y)<h*k;t=(a[1]-V[m,1:2])/(a[1]-c[1]);q=V[m]-(a+(c-a)*t);return float(np.percentile(np.hypot(q[:,0],q[:,2]),90)) if m.sum()>20 else .07*k
        yt=.795*k;t=(H[1]-yt)/(H[1]-K[1]);rk=r(K[1]);rh=float(np.clip((r(yt)-t*rk)/(1-t),.075*k,.125*k));o=dict(leg=[round(rh,4),round(rk,4),round(r(.30*k),4)])
        p=getattr(s,'main',None)
        if p is None:return o
        S=scene(p.V,p.T);x,y=getattr(s,'pocket',(.156,.955));q=S.run(np.array([[x*k,y*k,-.7]],'f'),np.array([[0,0,1.]],'f'),output=True);o['pocket']=[round(x*k,4),round(y*k,4),round(float(-.7+min(q['tfar'][0],.62))+.027,4)]
        w=p.sleeve;bo=np.nonzero(w<.1)[0];n=p.N;tr=cKDTree(p.V[bo]);c=j('armR');sl=p.V[(w>.6)&(p.V[:,0]>0)&(p.V[:,1]<c[1]-.12*k)];ang=0
        for a in range(1,14):
            th=np.radians(-a);R=np.array([[np.cos(th),-np.sin(th),0],[np.sin(th),np.cos(th),0],[0,0,1]]);X=(sl-c)@R.T+c;d,i=tr.query(X);e=((X-p.V[bo][i])*n[bo][i]).sum(1)
            if (e<.001).mean()>.012:break
            ang=a
        o['hang']=round(float(np.radians(ang)),4);return o
    def view(s,tints,name,skin=(.78,.58,.48),extra=()):
        S=s.size;ts=[(1,1,1),*tints,*[(1,1,1)]*(3-len(tints)),skin];ims=[]
        for li in(0,1):
            v=View()
            for p,L in s.levels[li]:
                tn=srgb2lin(np.array(ts[p.tint],'f'));alb=srgb2lin(s.A[...,:3])*(1+(tn-1)*s.A[...,3:4]);v.add(L['V'],L['T'],L['N'],(1,1,1),L['uv']/S,L['tan'],dict(albedo=alb,normal=s.B[...,:2],ao=s.B[...,2],rough=s.B[...,3]),sss=.5 if p.tint==4 else 0,cull=getattr(p,'closed',False))
            for f in extra:f(v)
            k=s.b.k
            for e,su in(((-.7,1.45*k,-3.0),(.5,.75,-.45)),((1.9,1.45*k,-2.3),(.5,.75,-.45)),((1.5,1.45*k,2.5),(.6,.75,.4)))[:3 if li==0 else 1]:ims.append(v.shoot(e,(0,.86*k,0),36*k**.5,(660,1060),aa=2,sun=su,power=3.6))
        sheet(ims,TMP/f't_{name}.jpg')
    def export(s,pose='stand',**meta):
        if not meta.get('seated'):meta={**s.metrics(),**meta};print('  размеры',{a:meta[a] for a in('leg','pocket','hang') if a in meta})
        o=rig.Out(rig.joints(s.b,s.pose),kind=s.b.kind,height=s.b.height,arm=[s.b.lu,s.b.lf],**meta)
        for li,lv in enumerate(s.levels):
            o.level()
            for p,L in lv:
                X=L['V']
                if li and p.name in('vest','belt'):                                    # вдали жилет отстоит от куртки, крупные грани не пересекаются
                    k=s.b.k;d=nrm(np.c_[X[:,0],0*X[:,0],X[:,2]-.01*k]+1e-6);u=ss(1.35*k,1.45*k,X[:,1])[:,None];X=(X+nrm(d*(1-.7*u)+np.array([0,1.,0])*u)*(0,.011,.016,.027)[li]).astype('f')
                w=rig.lodfield(p,L,p.skin);n=len(L['V']);col=np.zeros((n,4));col[:,0]=p.tint*40;col[:,1]=255*getattr(p,'closed',0);col[:,2]=0 if meta.get('seated') or not hasattr(p,'free') else np.clip(rig.lodfield(p,L,p.free[:,None])[:,0],0,1)*255;col[:,3]=255-10*getattr(p,'layer',0);o.put('body',X,L['N'],L['tan'],L['uv']/s.size,L['T'],w,col)
        o.save(s.name);rig.save_maps(s.name,s.A,s.B)
        for q in 'ab':rig.importer(f'folk_{s.name}_{q}.png')
        return s
# ------------------------------------------------------------------------------- рисунок изделий
def draw_jeans(k,thr=THREAD,fade=.75,pocket=True,color=(.80,.82,.86)):
    def f(c):
        s=Cloth(c,color,.88);y=c['p0'][:,1];kn=np.exp(-((y-.60*k)/.17)**2)*ss(.02,-.075,c['p0'][:,2]);denim(s,fade,5,kn);u,v=s.u,s.v;along=u+v;s.seam(c['side'],y,.0065,thr);s.seam(c['inseam'],y,.0065,thr);s.seam(c['centre'],v,.0065,thr);s.hem(c['hem'],u,.013,thr)
        for at in(.004,.040):l,g=stitch(c['waist'],u,at);s.mix(l*.8,thr,tint=.15);s.h-=.0005*g
        s.mul(1-.5*c['inside'])
        if c['panel']>=2:
            sg=1 if c['panel']==2 else -1;cx=sg*.080*k;s.patch(np.maximum(rbox(u,v,cx,.905*k,.068*k,.075*k,.004),(-(v-.842*k)+np.abs(u-cx)*.40)),.0018,along,.0035,thr);s.seam(v-(.992*k-.10*np.abs(u)),u,.006,thr)
        else:
            sg=-1 if c['panel']==0 else 1;cx=sg*.150*k;q=np.hypot((u-cx)/.075,(v-1.02*k)/.085)-1;d=q*.075;s.h-=.0016*ss(.0008,-.0008,d);s.mul(1-.38*np.exp(-(d/.0016)**2))
            for at in(.003,.009):l,g=stitch(d,along,at);s.mix(l*.8,thr,tint=.15)
        return s.out()
    return f
def draw_wax(k,metal=BRASS,zipx=-.028,yoke=True):
    """Полевая куртка: планка на кнопках, молния, четыре кармана с клапанами"""
    def f(c):
        s=Cloth(c,(.86,.86,.86),.60);canvas(s,.55,.5);u,v=s.u,s.v;y=c['p0'][:,1];x=c['p0'][:,0];s.seam(c['side'],y);s.seam(c['shoulder'],x,.0065);s.seam(c['hole'],c['round'],.0065,side=-1);s.seam(c['inseam'],c['t'],.0065);s.hem(c['hem'],u);s.hem(c['cuff'],u,.026);s.hem(c['neck'],v,.006);s.mul(1-.55*c['inside'])
        if c['panel']==0:
            along=u+v;s.patch(rbox(u,v,-.004*k,1.02*k,.030*k,.40*k,.003),.0026,v,.0045);s.zip(u+zipx*k,v,.0021)
            for j in range(5):s.button(-.014*k,(.875+.118*j)*k,.0078,metal)
            for sd in(-1,1):
                s.patch(rbox(u,v,sd*.118*k,.925*k,.076*k,.080*k,.012),.0044,along,.005);s.patch(rbox(u,v,sd*.118*k,.998*k,.081*k,.031*k,.007),.0032,along,.005);s.button(sd*.118*k,.980*k,.0078,metal);s.patch(rbox(u,v,sd*.108*k,1.205*k,.062*k,.062*k,.010),.0030,along,.005);s.patch(rbox(u,v,sd*.108*k,1.254*k,.066*k,.026*k,.006),.0030,along,.005);s.button(sd*.108*k,1.239*k,.0072,metal)
        if c['panel']==1 and yoke:s.seam(v-(1.335*k-.018*np.cos(u*9)),u)
        return s.out()
    return f
def draw_cord(color=(.42,.33,.26),tint=.55):
    def f(c):s=Cloth(c,color,.9,tint);cord(s,.0042);s.hem(c['edge'],c['along'],.006);return s.out()
    return f
def draw_shirt(kind='plain',color=(.30,.31,.33)):
    def f(c):
        s=Cloth(c,color,.92,0.)
        if kind=='plaid':plaid(s,((.62,.60,.55),(.30,.36,.46),(.55,.22,.16)),.042)
        twill(s,9,.15,.2,.4);s.hem(c['neck'],s.u,.010);s.h+=.0010*ss(.017,.015,c['neck'])
        if c['panel']==0 and kind!='crew':s.patch(rbox(s.u,s.v,0,1.3,.015,.4,.002),.0014,s.v,.0025);[s.button(0,1.32+.075*j,.0052,(.80,.78,.72),'flat',.0012) for j in range(3)]
        return s.out()
    return f
