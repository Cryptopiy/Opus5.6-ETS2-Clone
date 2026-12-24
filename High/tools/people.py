# Blender: pedestrians and driver's hands from CC0 MakeHuman body, clothes, hair and skins
import bpy,bmesh,json,sys,math,os,numpy as np
A,OUT=sys.argv[-2],sys.argv[-1]; H=A+'/human/'; X=A+'/mhpack/x/'
def obj(p):
    V=[];T=[];F=[];FT=[];G={};g=None
    for l in open(p,encoding='utf8',errors='ignore'):
        q=l.split()
        if not q: continue
        if q[0]=='v': V.append([float(x) for x in q[1:4]])
        elif q[0]=='vt': T.append([float(x) for x in q[1:3]])
        elif q[0]=='g': g=q[1] if len(q)>1 else ''; G.setdefault(g,[])
        elif q[0]=='f': r=[x.split('/') for x in q[1:]]; G.setdefault(g,[]).append(len(F)); F.append([int(x[0])-1 for x in r]); FT.append([int(x[1])-1 if len(x)>1 and x[1] else 0 for x in r])
    return np.array(V),np.array(T if T else [[0,0]]),F,FT,G
V0,T,F,FT,G=obj(H+'base.obj'); sk=json.load(open(H+'default.mhskel')); W=json.load(open(H+'default_weights.mhw'))['weights']; J=sk['joints']; body=G['body']
def target(names):
    V=V0.copy()
    for n in names:
        for l in open(H+n):
            q=l.split()
            if len(q)==4 and q[0].isdigit(): V[int(q[0])]+=[float(x) for x in q[1:]]
    return V
class Rig:
    def __init__(s,V): s.V=V; jp=lambda n:V[J[n]].mean(0); s.b={n:dict(parent=b['parent'],head=jp(b['head']),tail=jp(b['tail'])) for n,b in sk['bones'].items()}
    def pose(s,loc):
        M={}
        def m(n):
            if n in M:return M[n]
            p=s.b[n]['parent']; P=m(p) if p else np.eye(4); L=np.eye(4)
            if n in loc: h=s.b[n]['head']; L[:3,:3]=loc[n]; L[:3,3]=h-loc[n]@h
            M[n]=P@L; return M[n]
        acc=np.zeros_like(s.V); tot=np.zeros(len(s.V))
        for n,w in W.items():
            if n in s.b and len(w): w=np.array(w); i=w[:,0].astype(int); Q=m(n); np.add.at(acc,i,(s.V[i]@Q[:3,:3].T+Q[:3,3])*w[:,1:2]); np.add.at(tot,i,w[:,1])
        return np.where(tot[:,None]>.01,acc/np.maximum(tot,1e-6)[:,None],s.V)
def rot(ax,a): ax=ax/np.linalg.norm(ax); K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]); return np.eye(3)+math.sin(a)*K+(1-math.cos(a))*K@K
def weight(f):
    w=np.zeros(len(V0))
    for n in W:
        if f(n) and len(W[n]): a=np.array(W[n]); w[a[:,0].astype(int)]+=a[:,1]
    return w
arm=weight(lambda k:'arm' in k); hand=weight(lambda k:k.startswith(('finger','metacarpal','wrist'))); 
def clothes(path,P):
    """mhclo: every cloth vertex hangs on three base vertices plus an offset"""
    sc=[1,1,1]; rows=[]; dele=set(); mode=None; ob=None
    for l in open(path,encoding='utf8',errors='ignore'):
        q=l.split()
        if not q or l[0]=='#': continue
        if q[0] in('x_scale','y_scale','z_scale'): k='xyz'.index(q[0][0]); sc[k]=abs(P[int(q[1])][k]-P[int(q[2])][k])/float(q[3])
        elif q[0]=='obj_file': ob=q[1]
        elif q[0]=='verts': mode='v'
        elif q[0]=='delete_verts': mode='d'
        elif mode=='v' and (q[0].lstrip('-').isdigit()): rows.append(q)
        elif mode=='d' and q[0].isdigit():
            i=0
            while i<len(q):
                if i+2<len(q) and q[i+1]=='-': dele|=set(range(int(q[i]),int(q[i+2])+1)); i+=3
                else: dele.add(int(q[i])); i+=1
    out=np.zeros((len(rows),3)); idx=np.zeros((len(rows),3),int); ww=np.zeros((len(rows),3))
    for i,q in enumerate(rows):
        if len(q)==1: idx[i]=int(q[0]); ww[i]=[1,0,0]; out[i]=P[int(q[0])]
        else: a=[int(x) for x in q[:3]]; w=[float(x) for x in q[3:6]]; d=[float(x) for x in q[6:9]] if len(q)>8 else [0,0,0]; idx[i]=a; ww[i]=w; out[i]=P[a].T@w+np.array(d)*sc
    _,t,f,ft,_g=obj(os.path.join(os.path.dirname(path),ob)); return out,t,f,ft,idx,ww,dele
def build(name,parts,sub=0):
    """parts: (points in Godot axes, uvs, faces, face uvs, material, colour per vertex or None)"""
    objs=[]
    for P,t,f,ft,m,c in parts:
        ids=np.unique([v for q in f for v in q]); re={v:i for i,v in enumerate(ids)}; me=bpy.data.meshes.new(name); me.from_pydata([(P[v][0],-P[v][2],P[v][1]) for v in ids],[],[[re[v] for v in q] for q in f]); u=me.uv_layers.new(name='UVMap'); k=0
        for q in ft:
            for x in q: u.data[k].uv=t[x]; k+=1
        mt=bpy.data.materials.new(m); mt.use_nodes=True; me.materials.append(mt)
        for p in me.polygons:p.use_smooth=True
        if c is not None:
            a=me.color_attributes.new('Color','FLOAT_COLOR','POINT')
            for i,v in enumerate(ids): a.data[i].color=(*c[v],1)
            me.color_attributes.active_color=a
        o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); objs.append(o)
        if sub: d=o.modifiers.new('s','SUBSURF'); d.levels=d.render_levels=sub
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active=objs[0]
    if len(objs)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb',use_selection=True,export_materials='EXPORT',export_apply=True,export_vertex_color='ACTIVE' if parts[0][5] is not None else 'NONE',export_all_vertex_colors=False)
    print('##',name,len(o.data.polygons),[m.name for m in o.data.materials]); bpy.data.objects.remove(o)
bpy.ops.wm.read_factory_settings(use_empty=True)
SEATED=('driver','male','young','male_casualsuit06','shoes06','short03',1.80)
P6=[SEATED,('p0','male','young','male_casualsuit02','shoes04','short02',1.80),('p1','male','old','male_casualsuit04','shoes05','short04',1.74),('p2','male','young','male_casualsuit06','shoes06','short03',1.77),('p3','female','young','female_casualsuit01','shoes02','ponytail01',1.67),('p4','female','old','female_casualsuit02','shoes01','bob01',1.64),('p5','male','young','male_worksuit01','shoes05','short01',1.79)]
for name,sex,age,suit,shoe,hair,tall in P6:
    V=target([f'caucasian-{sex}-{age}.target',f'universal-{sex}-{age}-averagemuscle-averageweight.target']); R=Rig(V); loc={}
    for s,k in ((1,'L'),(-1,'R')):
        d=R.b['lowerarm01.'+k]['head']-R.b['upperarm01.'+k]['head']; w=np.array([s*.17,-1,.03]); w/=np.linalg.norm(w); d/=np.linalg.norm(d); loc['upperarm01.'+k]=rot(np.cross(d,w),math.acos(d@w))
        def fore(want):
            d2=R.b['wrist.'+k]['head']-R.b['lowerarm01.'+k]['head']; d2/=np.linalg.norm(d2); U=loc['upperarm01.'+k]; c=U@d2; w2=np.array(want,float); w2/=np.linalg.norm(w2); loc['lowerarm01.'+k]=U.T@rot(np.cross(c,w2),math.acos(np.clip(c@w2,-1,1)))@U
        fore([s*.02,-1,.20])
        for i in (2,3,4,5):
            for j,an in ((1,.35),(2,.45)): q=R.b[f'finger{i}-{j}.{k}']; loc[f'finger{i}-{j}.{k}']=rot(np.cross(q['tail']-q['head'],np.array([0,-1,0])),an)
    if name=='driver':
        ex=np.array([1.,0,0])
        for s,k in ((1,'L'),(-1,'R')):
            loc['upperleg01.'+k]=rot(ex,math.radians(-82)); loc['lowerleg01.'+k]=rot(ex,math.radians(74))
            d=R.b['lowerarm01.'+k]['head']-R.b['upperarm01.'+k]['head']; w=np.array([s*.22,-.72,.66]); w/=np.linalg.norm(w); d/=np.linalg.norm(d); loc['upperarm01.'+k]=rot(np.cross(d,w),math.acos(d@w))
            d2=R.b['wrist.'+k]['head']-R.b['lowerarm01.'+k]['head']; d2/=np.linalg.norm(d2); U=loc['upperarm01.'+k]; c=U@d2; w2=np.array([-s*.12,.30,1.]); w2/=np.linalg.norm(w2); loc['lowerarm01.'+k]=U.T@rot(np.cross(c,w2),math.acos(np.clip(c@w2,-1,1)))@U
    P=R.pose(loc); bv=np.unique([v for f in body for v in F[f]]); lo=P[bv][:,1].min(); k=tall/(P[bv][:,1].max()-lo) if name!='driver' else tall/(V[bv][:,1].max()-V[bv][:,1].min())
    cs=[clothes(X+f'clothes/{suit}/{suit}.mhclo',P),clothes(X+f'clothes/{shoe}/{shoe}.mhclo',P),clothes(X+f'hair/{hair}/{hair}.mhclo',P),clothes(X+'eyes/low-poly/low-poly.mhclo',P)]
    lo=min(lo,cs[1][0][:,1].min()); fit=lambda Q:(Q-[0,lo,0])*k
    def col(ar,ha,Q):
        c=np.zeros((len(Q),3)); y=fit(Q)[:,1]/tall*1.76; a=(ar+ha)>.4; c[:,0]=np.where(a,.15,np.where(y<.92,1.,.5)); c[:,1]=(Q[:,0]>0); return c
    dele=cs[0][6]|cs[1][6]; keep=[f for f in body if not any(v in dele for v in F[f])]
    parts=[(fit(P),T,[F[f] for f in keep],[FT[f] for f in keep],'skin',col(arm,hand,P))]
    for (Q,t,f,ft,ix,w,_),m in zip(cs,('suit','shoes','hair','eyes')): parts.append((fit(Q),t,f,ft,m,col((arm[ix]*w).sum(1),(hand[ix]*w).sum(1),Q)))
    build(name,parts)
# ---- driver's hands
V=target(['caucasian-male-young.target','universal-male-young-averagemuscle-averageweight.target'])*.1; R=Rig(V); b=R.b; kn=b['finger3-1.L']['head']; wr=b['wrist.L']['head']; f=kn-wr; f/=np.linalg.norm(f); lat=b['finger2-1.L']['head']-b['finger5-1.L']['head']; lat-=f*(lat@f); lat/=np.linalg.norm(lat); n=np.cross(f,lat); n=n if n[1]<0 else -n
def curl(name,deg): d=b[name]['tail']-b[name]['head']; return rot(np.cross(d,n),math.radians(deg))
loc={}
for i,(p,q,r) in {2:(44,60,40),3:(52,64,44),4:(57,66,46),5:(58,64,46)}.items(): loc[f'finger{i}-1.L']=curl(f'finger{i}-1.L',p); loc[f'finger{i}-2.L']=curl(f'finger{i}-2.L',q); loc[f'finger{i}-3.L']=curl(f'finger{i}-3.L',r)
loc['finger1-1.L']=rot(f,math.radians(-24))@curl('finger1-1.L',8); loc['finger1-2.L']=curl('finger1-2.L',12); loc['finger1-3.L']=curl('finger1-3.L',16); P=R.pose(loc); C=kn+n*.032+f*.016
ang=math.radians(168); Rr=.224; t=np.array([math.sin(ang),-math.cos(ang),0]); c0=np.array([math.cos(ang)*Rr,math.sin(ang)*Rr,0]); inw=-c0/np.linalg.norm(c0); f1=np.array([0,0,-1.])*.84+inw*-.16+t*.44; f1/=np.linalg.norm(f1); l1=t-f1*(t@f1); l1/=np.linalg.norm(l1); n1=np.cross(f1,l1); n1=n1 if n1@inw>0 else -n1
S=np.stack([f,lat,n],1); D=np.stack([f1,l1,n1],1); M=D@S.T; print('## det',np.linalg.det(M).round(3),'hand',np.linalg.norm(b['finger3-3.L']['tail']-wr).round(3)); Q=(P-C)@M.T+c0; w0=(wr-C)@M.T+c0; e0=(b['lowerarm02.L']['head']-C)@M.T+c0; d0=(e0-w0)/np.linalg.norm(e0-w0); d1=np.array([-.375,-.488,.463])-w0; d1/=np.linalg.norm(d1); la=np.clip(weight(lambda k:k in('lowerarm01.L','lowerarm02.L')),0,1); an=math.acos(np.clip(d0@d1,-1,1)); ax=np.cross(d0,d1)
for i in np.nonzero(la>0)[0]: Q[i]=w0+rot(ax,an*la[i])@(Q[i]-w0)
w=weight(lambda k:k.endswith('.L') and (k.startswith(('finger','metacarpal')) or k in('wrist.L','lowerarm02.L','lowerarm01.L'))); keep=[i for i in body if all(w[v]>.55 for v in F[i])]
for nme,m in (('hand_l',1),('hand_r',-1)):
    fs=[F[i] if m>0 else F[i][::-1] for i in keep]; ft=[FT[i] if m>0 else FT[i][::-1] for i in keep]; build(nme,[(Q*np.array([m,1,1]),T,fs,ft,'skin',None)],sub=1)
json.dump(dict(wrist=w0.tolist(),elbow=e0.tolist()),open(OUT+'/hand.json','w'))
