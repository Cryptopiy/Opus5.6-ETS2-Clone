"""Готовые головы: кожа, глаза, волосы, головные уборы - уровни детализации и общий атлас лиц."""
from core import *
import skull,atlas,faces,persons as ps,hair,rig
from persons import *
CELLS={n:i for i,n in enumerate(ORDER)}
COLS,ROWS=4,3
HAIR=dict(mann=('wavy',(74,51,36)),frau=('updo',(60,41,31)),alter=('thin',(188,184,176)),brille=('afro',(26,22,20)),fahrer=('short',(66,52,42)),jung=('pony',(176,140,96)),oma=('perm',(198,194,188)),teen=('mop',(98,70,46)),kind=('bob',(160,120,78)),wache=('crop',(74,55,41)),polier=('cropgrey',(150,146,140)),dunkel=('buzz',(24,20,18)))
HB=['chest','neck','head','lids','eyeR','eyeL','jaw']
def weights(p):
    x,y,z=np.abs(p[:,0]),p[:,1],p[:,2];u,l=skull.lids(x);gg=np.sqrt((x-31.8)**2+y*y+z*z);w=np.zeros((len(p),7),'f');s=y+.25*(z-50);h=ss(-152,-88,s);c=ss(-160,-196,y)*.7;w[:,2]=h;w[:,1]=(1-h)*(1-c);w[:,0]=(1-h)*c
    lid=(y>(u+l)*.5)*ss(12.8,7.2,y)*ss(17.2,14.4,gg)*(z<4)*(x>14)*(x<50);jw=ss(-74.7,-76.4,y+.02*x)*ss(62,20,z)*ss(-150,-128,y);w=w*(1-lid)[:,None];w[:,3]+=lid;q=jw*w[:,2];w[:,6]+=q;w[:,2]-=q;return w
def pad(w):
    i=np.argsort(-w,1)[:,:4];v=np.take_along_axis(w,i,1);v=v/np.maximum(v.sum(1,keepdims=True),1e-6);q=np.round(v*255).astype(int);q[:,0]+=255-q.sum(1);return i.astype('u1'),q.astype('u1')
def one(n,k):i=np.zeros((k,4),'u1');i[:,0]=HB.index(n);w=np.zeros((k,4),'u1');w[:,0]=255;return i,w
def thin(H,keep,widen,half,seed=1):
    """Прореживание карт: доля keep, расширение widen, через одно звено при half"""
    c=H['card'];m=c.max()+1;r=np.random.default_rng(seed);sel=r.random(m)<keep;sel=sel if sel.any() else np.arange(m)<1;first=np.searchsorted(c,np.arange(m));cnt=np.bincount(c,minlength=m);out={k:[] for k in('V','N','T','uv','tone','root')};F=[];b=0
    vb=H['F'][first].min(1)
    for i in np.nonzero(sel)[0]:
        k=cnt[i]//2+1;ids=np.arange(k)
        if half and k>3:ids=np.unique(np.r_[np.arange(0,k,2),k-1])
        a=vb[i]+ids*2;A,B=H['V'][a],H['V'][a+1];c_=(A+B)*.5;d=(B-A)*.5*widen;v=np.stack([c_-d,c_+d],1).reshape(-1,3);out['V'].append(v)
        for q in('N','T','uv'):out[q].append(np.stack([H[q][a],H[q][a+1]],1).reshape(len(v),-1))
        for q in('tone','root'):out[q].append(np.stack([H[q][a],H[q][a+1]],1).ravel())
        j=np.arange(len(ids)-1)*2;F.append(np.concatenate([np.stack([j,j+2,j+3],1),np.stack([j,j+3,j+1],1)])+b);b+=len(v)
    return {**{k:np.concatenate(v) for k,v in out.items()},'F':np.concatenate(F)}
def puff(st,V,NS,H,mask):
    """Высота причёски над кожей - дальние уровни показывают её самой головой"""
    h=np.zeros(len(V))
    if H is not None:
        d,i=cKDTree(V).query(H['V'][::2]);s=((H['V'][::2]-V[i])*NS[i]).sum(1);np.maximum.at(h,i,np.clip(s,0,26)*.80);M=averager(len(V),st.A.T)
        for _ in range(40):h=np.maximum(h,.985*(M@h))
        for _ in range(6):h=M@h
    return h*np.clip(mask*1.3,0,1)
def weld(X,Y):
    """Точки шва раздвоены по панелям: сдвинутые копии Y одной точки X сходятся в среднем, трещин нет"""
    _,i=np.unique(np.round(X*25).astype(np.int64),axis=0,return_inverse=True);i=i.ravel();n=np.bincount(i);return np.stack([np.bincount(i,Y[:,k])/n for k in range(3)],1)[i]
def strokes(p,C,seed,width=2.1):
    """Пряди краской: линии расходятся от макушки (или сходятся к узлу) с ровным шагом, -> тонкие, широкие (-1..1)"""
    O=np.array([0,18.,58.]);a=nrm(np.asarray(C,float)-O);e1=nrm(np.cross(a,[0,0,1.]));e2=np.cross(a,e1);v=p-O;q=nrm(v);cs=np.clip(q@a,-1,1);phi=np.arccos(cs);R=np.linalg.norm(v,axis=1);th=np.arctan2(q@e1,q@e2);rho=R*phi;th=th+.045*noise((p[:,0],p[:,1],p[:,2]),.045,seed)/np.maximum(np.sin(phi),.25)
    def ring(w,sd,run):
        k=np.log2(np.maximum(6.283*R*np.maximum(np.sin(phi),.05)/w,4.));k0=np.floor(k);b=ss(.25,.75,k-k0);o=0
        for i,g in((0,1-b),(1,b)):r=2.**(k0+i)/6.283;o=o+g*noise((np.cos(th)*r,np.sin(th)*r,rho*run+k0*3.1+i*5.7),1.,sd)
        return o
    return np.clip(ring(width,seed,.045)*1.5,-1,1),np.clip(ring(width*3.6,seed+3,.02)*1.5,-1,1)
FLOW=dict(updo=(0,112.,116.),pony=(0,58.,168.))
class Heads:
    def __init__(s,counts=(5200,1900,560,170)):
        s.st=ps.Studio();s.A=s.st.A;p=s.A.part;p.budget=1;s.lods=[atlas.lod(p,c) for c in counts];s.W=weights(s.A.V);s.cells={};s.atlasA=np.zeros((ROWS*s.A.size,COLS*s.A.size,4),'f');s.atlasB=np.zeros_like(s.atlasA);s.atlasB[...,2]=1
    def cell(s,n):
        if n in s.cells:return s.cells[n]
        st=s.st;C,B,V,N,NS=ps.tile(st,n);A=s.A;tan={q['id']:q['tan_'+n] for q in A.part.panels};s.cells[n]=dict(C=C,B=B,V=V,N=N,NS=NS,tan=tan);return s.cells[n]
    def write(s,n,mask,col):
        """Кладёт лицо в общий атлас, под волосами кожа окрашена"""
        c=s.cells[n];A=s.A;m=A.at(mask.astype('f'));p=A.p;kind=HAIR[n][0]
        if kind in('buzz','perm','afro'):f_=noise((p[:,0],p[:,1],p[:,2]),1.1 if kind=='buzz' else .42,5);w_=noise((p[:,0],p[:,1]*.4,p[:,2]),.5 if kind=='buzz' else .16,6)
        else:f_,w_=strokes(p,FLOW.get(kind,(4.,104.,104.)),len(n)+7)
        edge=(m>.015)*(m<.985);m=ss(.22,.74,m+(.30*f_+.14*w_)*edge)*.97;I=A.image(m.astype('f'));tone={'cropgrey':.66,'thin':.72,'crop':.68,'short':.62,'perm':.74}.get(kind,.64);g=A.image((tone*(1+.34*f_+.24*w_)).astype('f'));hc=srgb2lin(np.array(col,'f')/255);x,y,z=(int(q) for q in A.eye);I[y-4:y+z+4,x-4:x+z+4]=0;C=lin2srgb(srgb2lin(c['C'])*(1-I[...,None])+hc*g[...,None]*I[...,None]);R=c['B'].copy();R[...,3]=R[...,3]*(1-I)+.82*I
        Hs=A.image(((.075*f_+.13*w_)*m).astype('f'));gy,gx=np.gradient(Hs)                      # рельеф прядей в карту нормалей
        for q in A.part.panels:
            k_=A.pan==q['id'];du,dv=(gy,gx) if q['rot'] else (gx,-gy);R[...,0][k_]-=du[k_]*q['k'];R[...,1][k_]-=dv[k_]*q['k']
        l_=np.maximum(np.hypot(R[...,0],R[...,1])/.92,1);R[...,0]/=l_;R[...,1]/=l_
        i=CELLS[n];S=A.size;sl=(slice(i//COLS*S,(i//COLS+1)*S),slice(i%COLS*S,(i%COLS+1)*S));s.atlasA[sl][...,:3]=C;s.atlasA[sl][...,3]=1;s.atlasB[sl]=R
    def uv(s,n,u):i=CELLS[n];return (u+np.array([i%COLS,i//COLS]))/np.array([COLS,ROWS])
    def build(s,name,n,gear=None,style=None,col=None,dens=1.,first=True,brd=None):
        """name - имя файла, n - человек, gear - головной убор из gear.py"""
        c=s.cell(n);A=s.A;V,NS=c['V'],c['NS'];sc=hair.Scalp(A,V,NS);sty,cl=HAIR[n];sty=style or sty;cl=col or cl;H,mask=hair.style(sty,sc,len(n),dens=dens);
        if first:s.write(n,mask,cl)
        G=gear(s,n,V,NS) if gear else None
        if G is not None and H is not None and G.get('cover') is not None:                                   # волосы не проходят сквозь убор
            cov=G['cover'](H['V']);cd=H['card'];first_=H['F'].min(1);bad=np.zeros(cd.max()+1,bool);vc=np.zeros(len(H['V']),int);vc[H['F'].ravel()]=np.repeat(cd,3);np.logical_or.at(bad,vc,(cov>0)&(H['root']<.35))
            d,i=sc.tree.query(H['V']);H['V']=np.where((cov>0)[:,None],V[i]+NS[i]*np.minimum(d,1.6)[:,None],H['V']);k=~bad[cd];H['F']=H['F'][k];H['card']=np.unique(cd[k],return_inverse=True)[1]
            u,inv=np.unique(H['F'],return_inverse=True);H['F']=inv.reshape(-1,3);
            for q in('V','N','T','uv','tone','root'):H[q]=H[q][u]
        h=puff(s.st,V,NS,H,mask);E=ps.eyes(s.st,n);o=rig.Out(np.zeros((rig.NB,3)),head=n,eyes=[(np.array(e[3])*.001).tolist() for e in E],eyek=[float(e[4]) for e in E],hair=[int(q) for q in cl]);hc=np.array(cl)
        for li,L in enumerate(s.lods):
            o.level();t,b=L['tri'],L['bar'];g=lambda X:(X[t]*b[...,None]).sum(1);X=g(V);nn=nrm(g(NS));tan=np.zeros((len(V),3));lab=np.zeros(len(X),int);tg=np.zeros((len(X),3))
            base=0
            for q in A.part.panels:                                                                           # касательные берутся со своей панели
                full=np.zeros((len(V),3));full[q['vert']]=c['tan'][q['id']];m=np.zeros(len(V),bool);m[q['vert']]=True;ok=m[t].all(1);cand=(full[t]*b[...,None]).sum(1);inpx=(np.abs(L['uv'][:,None]-np.array([q['px'].min(0)-1,q['px'].max(0)+1]))).min();k=ok&(L['uv'][:,0]>=q['px'][:,0].min()-1)&(L['uv'][:,0]<=q['px'][:,0].max()+1)&(L['uv'][:,1]>=q['px'][:,1].min()-1)&(L['uv'][:,1]<=q['px'][:,1].max()+1);tg[k]=cand[k]
            tg=nrm(tg-nn*(tg*nn).sum(1,keepdims=True));
            X=weld(L['V'],X+nn*(h[t]*b).sum(1)[:,None]*(li>=2))
            if li<3:X,ok=ps.seat(g(A.V),X,*s.st.ball[n],(13.10,13.45,13.9)[li],L['T']);FT=L['T'][ok]
            else:FT=L['T']
            w=(s.W[t]*b[...,None]).sum(1);k=len(X);o.put('skin',X*.001,nn,tg,s.uv(n,L['uv']/A.size),FT,pad(w),(0,0,0,255))
            if li<3:
                for (e,f,u,cc,_),bn in zip(E,('eyeR','eyeL')):
                    f_=f if li==0 else f[:20*(5 if li==1 else 2)];en=vnormals(e,f);tt=np.tile([-1.,0,0],(len(e),1));tt=nrm(tt-en*(tt*en).sum(1,keepdims=True));o.put('skin',e*.001,en,tt,s.uv(n,u),f_,one(bn,len(e)),(0,255,0,255))
            if H is not None and li<3:
                q=H if li==0 else thin(H,(.45,.10)[li-1],(1.55,2.9)[li-1],True,li)
                z=np.zeros((len(q['V']),4));z[:,0]=np.clip(q['tone']*128,0,255);z[:,1]=q['root']*255;z[:,3]=255;o.put('hair',q['V']*.001,q['N'],q['T'],q['uv'],q['F'],one('head',len(q['V'])),z)
            if G is not None:
                for P,L2,W2 in G['lods'][li]:o.put('gear',L2['V']*.001,L2['N'],L2['tan'],L2['uv'],L2['T'],W2 if W2 is not None else one('head',len(L2['V'])),P)
        o.save('head_'+name);return H
    def finish(s):
        rig.save_maps('faces',s.atlasA,s.atlasB)
        for q in 'ab':rig.importer(f'folk_faces_{q}.png')
def strandmap():
    from PIL import Image
    a,c=hair.strands();im=(np.dstack([c,c,c,a])*255).astype('u1');Image.fromarray(im).save(STAGE/'folk_strands.png');rig.importer('folk_strands.png');f=OUT/'folk_strands.png.import';t=f.read_text(encoding='utf-8');t=t.replace('mipmaps/limit=-1\n','mipmaps/limit=-1\nmipmaps/preserve_alpha_test_coverage=true\nmipmaps/alpha_test_threshold=0.45\n') if 'preserve_alpha' not in t else t.replace('coverage=false','coverage=true');f.write_text(t,encoding='utf-8')
VARIANTS=[('mann','mann',()),('frau','frau',()),('alter','alter',('flatcap',)),('brille','brille',('glasses',)),('fahrer','fahrer',()),('jung','jung',()),('oma','oma',()),('teen','teen',()),('kind','kind',('beanie',)),('dunkel','dunkel',()),('wache','wache',()),('polier','polier',()),
    ('wache_p','wache',('police',)),('fahrer_p','fahrer',('police',)),('wache_h','wache',('helmet',)),('fahrer_h','fahrer',('helmet',)),('polier_h','polier',('helmet',)),('dunkel_h','dunkel',('helmet',)),('mann_h','mann',('helmet',)),('brille_h','brille',('glasses','helmet')),
    ('fahrer_c','fahrer',('cap',)),('alter_c','alter',('cap',)),('polier_c','polier',('cap',))]
def outfit(G,H,n,kinds):
    """Подгоняет очки и убор к голове"""
    if not kinds:return None
    kinds=[k for q in kinds for k in ((q,)+(('helmet_strap',) if False else ()))];V=H.cell(n)['V'];b=H.A.V;m=np.argmin(((b-np.array([0,3.,-27.]))**2).sum(1));G.want=kinds;G.nose=V[m,2]-b[m,2]-6.;G.eye=np.array([0,V[m,1]-b[m,1],0]);return G
if __name__=='__main__':
    t=time.time();H=Heads();print('уровни',[len(l['T']) for l in H.lods],round(time.time()-t,1));strandmap();want=[a for a in sys.argv[1:] if not a.startswith('--')];seen=set()
    if '--faces' in sys.argv:                                                      # только общий атлас лиц, сетки не трогаются
        for n in ORDER:c=H.cell(n);H.write(n,hair.style(HAIR[n][0],hair.Scalp(H.A,c['V'],c['NS']),len(n))[1],HAIR[n][1]);print(n,round(time.time()-t,1),flush=True)
        H.finish();sys.exit()
    import gear
    G=gear.Gear();print('уборы',round(time.time()-t,1))
    for name,n,kinds in VARIANTS:
        if want and name not in want and n not in want:continue
        try:H.build(name,n,outfit(G,H,n,kinds),first=n not in seen);seen.add(n);print(name,round(time.time()-t,1),flush=True)
        except Exception:
            import traceback;print('СБОЙ',name);traceback.print_exc()
    if not want:H.finish()
    if all((TMP/f'sit_{q}_3.npz').exists() for q in('drivesit','docksit')):
        import motorist;motorist.run(H)
