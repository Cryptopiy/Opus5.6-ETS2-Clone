"""Кости персонажа, веса и запись сеток для движка."""
from core import *
import atlas
BONES=['hips','spine','chest','neck','head','lids','eyeR','eyeL','jaw','clavR','armR','foreR','handR','fingR','clavL','armL','foreL','handL','fingL','thighR','shinR','footR','toeR','thighL','shinL','footL','toeL','elbR','elbL','kneeR','kneeL','hipR','hipL','twR','twL','aux']
IX={n:i for i,n in enumerate(BONES)};NB=len(BONES)
def joints(b,pose):
    """Положение суставов в позе покоя сетки"""
    J=b.J;k=b.k;M=np.array([-1,1,1]);o=np.zeros((NB,3));put=lambda n,p:o.__setitem__(IX[n],p);put('hips',J['pelvis']);put('spine',J['spine']);put('chest',J['chest']);put('neck',J['neck']);put('head',J['head']);put('aux',J['pelvis'])
    for sd,m in(('R',1),('L',-1)):
        mm=M if m<0 else 1;put('clav'+sd,J['clav']*mm);Rf,w=pose['fa'+sd][0],pose['ha'+sd][1];put('arm'+sd,pose['ua'+sd][1]);put('fore'+sd,pose['fa'+sd][1]);put('hand'+sd,w);d=nrm(w-pose['fa'+sd][1]);put('fing'+sd,w+pose['ha'+sd][0]@((b.fore*mm if m<0 else b.fore)*.089*k));put('elb'+sd,pose['fa'+sd][1]);put('tw'+sd,pose['ua'+sd][1])
        put('thigh'+sd,pose['th'+sd][1]);put('hip'+sd,pose['th'+sd][1]);put('shin'+sd,pose['sh'+sd][1]);put('knee'+sd,pose['sh'+sd][1]);put('foot'+sd,pose['ft'+sd][1]);put('toe'+sd,pose['ft'+sd][1]+pose['ft'+sd][0]@((J['ball']-J['ankle'])*mm))
    return o
def W(n):return np.zeros((n,NB),'f')
def norm(w):w=np.maximum(w,0);return w/np.maximum(w.sum(1,keepdims=True),1e-6)
def hinge(w,t,at,r,up,half,low,mask):
    """Сустав с половинной костью: до at - up, после - low, в самом сгибе - half"""
    h=np.clip(1-np.abs(t-at)/r,0,1)*mask;w[:,IX[half]]+=h*.75;q=mask-h*.75;s=ss(at-r*.62,at+r*.62,t);w[:,IX[up]]+=q*(1-s);w[:,IX[low]]+=q*s
def torso(w,b,V0,mask,skirt=0.):
    k=b.k;y=V0[:,1]/k;x=V0[:,0]/k;hip=ss(1.07,.95,y);ch=ss(1.08,1.27,y);nk=ss(1.475,1.56,y)*.55;leg=ss(.97,.70,y)*skirt;r=ss(-.075,.075,x);w[:,IX['thighR']]+=mask*hip*leg*r;w[:,IX['thighL']]+=mask*hip*leg*(1-r);w[:,IX['hips']]+=mask*hip*(1-leg);w[:,IX['spine']]+=mask*(1-hip)*(1-ch);cl=ss(.06,.15,np.abs(x))*ss(1.32,1.44,y)*.7
    c=mask*ch*(1-nk);w[:,IX['clavR']]+=c*cl*(x>0);w[:,IX['clavL']]+=c*cl*(x<=0);w[:,IX['chest']]+=c*(1-cl);w[:,IX['neck']]+=mask*ch*nk
def top(b,f,V0,skirt=.55):
    """Верх с рукавами: f - поля Fit"""
    n=len(V0);w=W(n);k=b.k;a=np.clip(f['w'],0,1);t=f['t']
    for sd,m in(('R',f['sd']>0),('L',f['sd']<=0)):
        q=a*m;c=np.clip(ss(.0,-.0,t)+0,0,1)*0;hinge(w,t,b.lu,.058*k,'arm'+sd,'elb'+sd,'fore'+sd,q);cu=ss(b.lu+b.lf*.93,b.lu+b.lf*1.06,t)*q*.45;w[:,IX['hand'+sd]]+=cu;w[:,IX['fore'+sd]]-=cu
    torso(w,b,V0,1-a,skirt);return norm(w)
def legs(b,V0):
    n=len(V0);w=W(n);k=b.k;y=V0[:,1];x=V0[:,0];up=ss(.985*k,.85*k,y);J=b.J
    r=np.where(y<.80*k,(x>0)*1.,ss(-.030*k,.030*k,x));w[:,IX['hips']]+=(1-up)
    for sd,m in(('R',r),('L',1-r)):
        q=up*m;h=np.clip(1-np.abs(y-.90*k)/(.10*k),0,1)*.45*q;w[:,IX['hip'+sd]]+=h;t=-y;hinge(w,t,-J['knee'][1],.062*k,'thigh'+sd,'knee'+sd,'shin'+sd,q-h);c=ss(.17*k,.06*k,y)*.40*m;w[:,IX['foot'+sd]]+=c;w[:,IX['shin'+sd]]-=c
    return norm(w)
def shoe(V,sd,b,V0):
    """V0 - координаты обуви (нос к -Z, начало под лодыжкой)"""
    w=W(len(V));y,z=V0[:,1],V0[:,2];toe=ss(-.086,-.118,z)*ss(.10,.05,y);sh=ss(.092,.135,y);w[:,IX['toe'+sd]]=toe;w[:,IX['shin'+sd]]=sh*(1-toe);w[:,IX['foot'+sd]]=(1-sh)*(1-toe);return norm(w)
def hand(V,sd,V0):
    w=W(len(V));d=-V0[:,1];thumb=(V0[:,2]<-.030-.10*np.maximum(d-.06,0))&(d<.115);f=ss(.080,.102,d)*(~thumb);w[:,IX['fing'+sd]]=f;fr=ss(.012,-.030,d)*.8;w[:,IX['fore'+sd]]=fr*(1-f);w[:,IX['hand'+sd]]=(1-f)*(1-fr);return norm(w)
def solid(n,**k):
    w=W(n)
    for a,v in k.items():w[:,IX[a]]=v
    return norm(w)
def collar(b,V):y=V[:,1]/b.k;w=W(len(V));a=ss(1.49,1.58,y)*.42;w[:,IX['neck']]=a;w[:,IX['chest']]=1-a;return w
def top4(w):
    i=np.argsort(-w,1)[:,:4];v=np.take_along_axis(w,i,1);v=v/np.maximum(v.sum(1,keepdims=True),1e-6);q=np.round(v*255).astype(int);q[:,0]+=255-q.sum(1);return i.astype('u1'),q.astype('u1')
def lodfield(p,L,A):
    """Поле высокой сетки в вершинах уровня L"""
    return (A[L['tri']]*L['bar'][...,None]).sum(1)
class Out:
    """Уровни одной фигуры: списки поверхностей {имя: массивы}"""
    def __init__(s,J,pose='stand',**meta):s.J=J;s.meta=meta;s.lods=[]
    def level(s):s.lods.append({});return s
    def put(s,surf,V,N,T,uv,F,skin,color=(0,0,0,255),sgn=1.):
        n=len(V);c=np.broadcast_to(np.asarray(color),(n,4)) if np.ndim(color)<2 else color;i,w=skin if isinstance(skin,tuple) else top4(skin);T4=np.c_[T,np.full(n,sgn)] if T.shape[1]==3 else T;s.lods[-1].setdefault(surf,[]).append((np.asarray(V,'<f4'),np.asarray(N,'<f4'),np.asarray(T4,'<f4'),np.asarray(uv,'<f4'),np.asarray(np.clip(c,0,255),'u1'),i,w,np.asarray(F,'<i4')))
    def save(s,name):
        names=[];[names.append(k) for l in s.lods for k in l if k not in names]
        with(STAGE/f'folk_{name}.dat').open('wb') as f:
            f.write(b'FOLK');f.write(struct.pack('<iii',1,NB,len(s.lods)));f.write(np.asarray(s.J,'<f4').tobytes());meta=json.dumps(s.meta).encode();f.write(struct.pack('<i',len(meta)));f.write(meta);tot=[]
            for l in s.lods:
                f.write(struct.pack('<i',len(l)));t=0
                for k,parts in l.items():
                    b=np.cumsum([0]+[len(p[0]) for p in parts]);F=np.concatenate([p[7]+b[i] for i,p in enumerate(parts)]);cat=[np.concatenate([p[j] for p in parts]) for j in range(7)];nm=k.encode();f.write(struct.pack('<i',len(nm)));f.write(nm);f.write(struct.pack('<ii',len(cat[0]),len(F)))
                    for a in cat:f.write(np.ascontiguousarray(a).tobytes())
                    f.write(np.ascontiguousarray(F,'<i4').tobytes());t+=len(F)
                tot.append(t)
        print(f'folk_{name}.dat',tot,'треугольников',round((STAGE/f"folk_{name}.dat").stat().st_size/1e6,2),'МБ');return tot
def save_maps(name,A,B,size=None):
    """A - цвет sRGB и доля окраски, B - нормаль xy, затенение, шероховатость"""
    from PIL import Image
    a=(np.clip(A,0,1)*255+.5).astype('u1');b=np.dstack([B[...,0]*.5+.5,B[...,1]*.5+.5,B[...,2],B[...,3]]);b=(np.clip(b,0,1)*255+.5).astype('u1');Image.fromarray(a).save(STAGE/f'folk_{name}_a.png');Image.fromarray(b).save(STAGE/f'folk_{name}_b.png')
IMPORT='''[remap]

importer="texture"
type="CompressedTexture2D"

[deps]

source_file="res://Textures/{name}"

[params]

compress/mode=2
compress/high_quality=true
compress/lossy_quality=0.7
compress/hdr_compression=1
compress/normal_map=2
compress/channel_pack=0
mipmaps/generate=true
mipmaps/limit=-1
roughness/mode=1
roughness/src_normal=""
process/fix_alpha_border=false
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=0
'''
def importer(name):
    f=OUT/(name+'.import')
    if not f.exists():f.write_text(IMPORT.format(name=name),encoding='utf-8')
