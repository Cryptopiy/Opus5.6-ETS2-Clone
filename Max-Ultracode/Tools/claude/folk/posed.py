"""Просмотр поз из движка: сетки folk_*.dat, кости из файла, трассировка. python posed.py [метки] [--lod n] [--az угол]"""
from core import *
import subprocess as sbp,rig
from PIL import Image
def readkit(name,base=OUT):
    r=(base/f'folk_{name}.dat').read_bytes();at=4
    def I():
        nonlocal at;v=struct.unpack_from('<i',r,at)[0];at+=4;return v
    def A(t,n,c):
        nonlocal at;a=np.frombuffer(r,t,n*c,at).reshape(-1,c);at+=a.nbytes;return a
    I();nb=I();lods=I();J=A('<f4',nb,3);m=I();meta=json.loads(r[at:at+m]);at+=m;L=[]
    for _ in range(lods):
        d={}
        for _ in range(I()):
            m=I();n=r[at:at+m].decode();at+=m;nv,nf=I(),I();d[n]=dict(V=A('<f4',nv,3),N=A('<f4',nv,3),T=A('<f4',nv,4),uv=A('<f4',nv,2),col=A('u1',nv,4),b=A('u1',nv,4),w=A('u1',nv,4)/255.,F=A('<i4',nf,3))
        L.append(d)
    return J,meta,L
_t={}
def sheetmap(n):
    if n not in _t:
        a=np.asarray(Image.open(OUT/f'folk_{n}_a.png')).astype('f')/255;b=np.asarray(Image.open(OUT/f'folk_{n}_b.png')).astype('f')/255;_t[n]=(srgb2lin(a[...,:3]),a[...,3:4],b[...,:2]*2-1,b[...,2],b[...,3])
    return _t[n]
def skin(s,M):
    """Линейное смешивание костей"""
    P=0;N=0;T=0
    for k in range(4):m=M[s['b'][:,k]];w=s['w'][:,k:k+1];P=P+w*(np.einsum('nij,nj->ni',m[:,:3,:3],s['V'])+m[:,:3,3]);N=N+w*np.einsum('nij,nj->ni',m[:,:3,:3],s['N']);T=T+w*np.einsum('nij,nj->ni',m[:,:3,:3],s['T'][:,:3])
    return P,nrm(N),nrm(T)
def drape(p,loose,J,M,mt,layer=0.):
    """Копия drape() из folk.gdshader"""
    at=lambda n:M[rig.IX[n]][:,:3]@J[rig.IX[n]]+M[rig.IX[n]][:,3];R=[at(n) for n in('thighR','shinR','footR')];L=[at(n) for n in('thighL','shinL','footL')];ls=mt.get('leg',[.094,.076,.066]);y=p[:,1]
    def cut(H,K,A):
        t=np.clip((H[1]-y)/max(H[1]-K[1],.02),0,1)[:,None];a=H+(K-H)*t;r=lerp(ls[0],ls[1],t[:,0])/np.clip((H[1]-K[1])/np.linalg.norm(H-K),.6,1);q=np.clip((K[1]-y)/max(K[1]-A[1],.02),0,1)[:,None];b=K+(A-K)*q;s=lerp(ls[1],ls[2],q[:,0])/np.clip((K[1]-A[1])/np.linalg.norm(K-A),.6,1);m=y>K[1];return np.where(m[:,None],a,b)[:,[0,2]],np.where(m,r,s)
    def tent(o,q,r0,r1):
        d=np.maximum(np.linalg.norm(q,axis=1),.001);u=q/d[:,None];s=np.clip((r0-r1)/d,-.95,.95);c=(o*u).sum(1);w=np.abs(o[:,0]*u[:,1]-o[:,1]*u[:,0]);z=np.sqrt(1-s*s);k=c*d;end=k+np.sqrt(np.maximum(0,r1*r1-d*d+k*k));flat=r0/np.maximum(c*s+w*z,.05);return np.where(c<=s,r0,np.maximum(r0,np.where((c>0)&(w*(d+r1*s)<c*r1*z),end,flat)))
    r,rr=cut(*R);l,rl=cut(*L);c=np.array([.5*(R[0][0]+L[0][0]),.5*(R[0][2]+L[0][2])+.020]);o=p[:,[0,2]]-c;now=np.maximum(np.linalg.norm(o,axis=1),.001);o=o/now[:,None];gap=.016+.017*layer;need=np.maximum(tent(o,r-c,now*.93,rr+gap),tent(o,l-c,now*.93,rl+gap));h=r-l;span=np.linalg.norm(h,axis=1);u=h/np.maximum(span,.001)[:,None];b=o[:,0]*u[:,1]-o[:,1]*u[:,0];slim=now*(1-.24*b*b*np.clip((span*.5+.07)/now-1,0,.6)*loose);d=slim-need;go=lerp(now,.5*(slim+need+np.sqrt(d*d+.00012)),loose);push=np.maximum(0,go-now);drop=np.maximum(.18,R[0][1]+.08-y);X=p.copy();X[:,[0,2]]=c+o*go[:,None];X[:,1]+=loose*.5*push*push/drop;return X
def poses(f):
    d=open(f,'rb').read();at=0;out=[]
    def S():
        nonlocal at;n=0;sh=0
        while True:
            b=d[at];at+=1;n|=(b&127)<<sh;sh+=7
            if b<128:break
        s=d[at:at+n].decode();at+=n;return s
    while at<len(d):
        l,o,h=S(),S(),S();c=struct.unpack_from('<4I',d,at);at+=16;M=[]
        for _ in range(2):
            n=struct.unpack_from('<i',d,at)[0];at+=4;a=np.frombuffer(d,'<f4',n*12,at).reshape(n,4,3);at+=n*48;m=np.zeros((n,3,4));m[:,:,0:3]=a[:,:3].transpose(0,2,1);m[:,:,3]=a[:,3];M.append(m)
        out.append((l,o,h,c,M))
    return out
def build(v,o,h,c,M,lod=0,shift=(0,0,0)):
    J,mt,L=readkit(o) if (OUT/f'folk_{o}.dat').exists() else readkit('wax');o=o if (OUT/f'folk_{o}.dat').exists() else 'wax';col,ti,nm,ao,ro=sheetmap(o);s=L[lod]['body'];P,N,T=skin(s,M[0]);fr=s['col'][:,2]/255.
    if fr.max()>.02 and not mt.get('seated'):P=drape(P,fr,J,M[0],mt,(1-s['col'][:,3]/255.)*25.5);n2=vnormals(P,s['F']);n2*=np.sign((n2*N).sum(1)+1e-9)[:,None];N=nrm(lerp(N,n2,np.minimum(1,fr*3)[:,None]))
    tints=np.array([(1,1,1)]+[srgb2lin(hexc(x)) for x in c]);k=np.round(s['col'][:,0]/40.).astype(int);sf=np.array(shift);F=s['F']
    for q in np.unique(k):
        for cl in(0,1):
            f=F[(k[F[:,0]]==q)&((s['col'][F[:,0],1]>128)==cl)]
            if len(f):v.add(P+sf,f,N,(1,1,1),s['uv'],T,dict(albedo=col*(1+(tints[q]-1)*ti),normal=nm,ao=ao,rough=ro),sss=.5 if q==4 else 0,cull=bool(cl))
    hn=h if (OUT/f'folk_head_{h}.dat').exists() else 'mann';J,mt,L=readkit('head_'+hn);col,ti,nm,ao,ro=sheetmap('faces');s=L[lod]['skin'];P,N,T=skin(s,M[1]);e=s['col'][:,1]>128;F=s['F'];v.add(P+sf,F[~e[F[:,0]]],N,(1,1,1),s['uv'],T,dict(albedo=col,normal=nm,ao=ao,rough=ro),spec=.03,sss=.6)
    if e.any():v.add(P+sf,F[e[F[:,0]]],N,(1,1,1),s['uv'],None,dict(albedo=col),rough=.1)
    if 'hair' in L[lod]:
        a=np.asarray(Image.open(OUT/'folk_strands.png')).astype('f')/255;s=L[lod]['hair'];P,N,T=skin(s,M[1]);hc=srgb2lin(np.array(mt['hair'],'f')/255);t=s['col']/255.;v.add(P+sf,s['F'],N,(hc*(t[:,:1]*2)*(.74+.34*t[:,1:2])).astype('f'),s['uv'],maps=dict(albedo=(.5+.95*a[...,:1])*np.ones(3,'f'),alpha=a[...,3]),rough=.55,spec=.045)
    if 'gear' in L[lod]:
        s=L[lod]['gear'];col,ti,nm,ao,ro=sheetmap('gear');P,N,T=skin(s,M[1]);k=np.round(s['col'][:,0]/40.).astype(int);F=s['F']
        for q in np.unique(k):f=F[k[F[:,0]]==q];v.add(P+sf,f,N,(1,1,1),s['uv'],T,dict(albedo=col*(1+(tints[q]-1)*ti),normal=nm,ao=ao,rough=ro))
if __name__=='__main__':
    lod=int(sys.argv[sys.argv.index('--lod')+1]) if '--lod' in sys.argv else 0;az=float(sys.argv[sys.argv.index('--az')+1]) if '--az' in sys.argv else 40.;want=[a for a in sys.argv[1:] if not a.startswith('--') and not a.replace('.','').replace('-','').isdigit()];f=TMP/'pose.bin'
    if '--keep' not in sys.argv:print(sbp.run([sys.executable,str(Path(__file__).with_name('head.py')),'people2_pose','steps=dump','to='+f.as_posix()],capture_output=True,text=True,encoding='utf-8',errors='replace').stdout[-300:])
    ims=[]
    for l,o,h,c,M in poses(f):
        if want and l not in want:continue
        v=View();build(v,o,h,c,M,lod);r=np.radians(az);sit=o.endswith('sit');ay=1.05 if sit else .9;ims.append(v.shoot((3.4*np.sin(r),1.35,-3.4*np.cos(r)),(0,ay,-.12 if sit else 0),33,(420,640),aa=2,power=3.4))
    sheet(ims,TMP/'t_pose.jpg',min(8,len(ims)))
