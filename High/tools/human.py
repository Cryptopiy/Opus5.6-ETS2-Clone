# Blender: hands gripping the wheel, sleeves and a pedestrian from the CC0 MakeHuman base mesh
import bpy,bmesh,json,sys,math,numpy as np
A,OUT=sys.argv[-2],sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[];T=[];F=[];FT=[];grp=None;G={}
for l in open(A+'/human/base.obj'):
    p=l.split()
    if not p: continue
    if p[0]=='v': V.append([float(x) for x in p[1:4]])
    elif p[0]=='vt': T.append([float(x) for x in p[1:3]])
    elif p[0]=='g': grp=p[1]; G.setdefault(grp,[])
    elif p[0]=='f':
        q=[x.split('/') for x in p[1:]]; G[grp].append(len(F)); F.append([int(x[0])-1 for x in q]); FT.append([int(x[1])-1 if len(x)>1 and x[1] else 0 for x in q])
V=np.array(V)*.1; T=np.array(T); sk=json.load(open(A+'/human/default.mhskel')); W=json.load(open(A+'/human/default_weights.mhw'))['weights']; J=sk['joints']
jp=lambda n:V[J[n]].mean(0)
bones={n:dict(parent=b['parent'],head=jp(b['head']),tail=jp(b['tail'])) for n,b in sk['bones'].items()}
def rot(ax,a):
    ax=ax/np.linalg.norm(ax); K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]); return np.eye(3)+math.sin(a)*K+(1-math.cos(a))*K@K
def pose(local):
    M={}
    def m(n):
        if n in M:return M[n]
        p=bones[n]['parent']; P=m(p) if p else np.eye(4); L=np.eye(4)
        if n in local: h=bones[n]['head']; L[:3,:3]=local[n]; L[:3,3]=h-local[n]@h
        M[n]=P@L; return M[n]
    acc=np.zeros((len(V),3)); tot=np.zeros(len(V))
    for n,ws in W.items():
        if n not in bones or not len(ws): continue
        ws=np.array(ws); i=ws[:,0].astype(int); w=ws[:,1]; X=m(n); np.add.at(acc,i,(V[i]@X[:3,:3].T+X[:3,3])*w[:,None]); np.add.at(tot,i,w)
    tot0=np.maximum(tot,1e-6); r=np.where(tot[:,None]>.01,acc/tot0[:,None],V); return r,M
def weight(names):
    w=np.zeros(len(V))
    for n in names:
        if n in W and len(W[n]): a=np.array(W[n]); w[a[:,0].astype(int)]+=a[:,1]
    return w
def out(P,keep,name,mats,sub=1,uv=True,col=None):
    """P in Godot coordinates; mats: per face material name"""
    ids=np.unique([v for f in keep for v in F[f]]); re={v:i for i,v in enumerate(ids)}
    me=bpy.data.meshes.new(name); me.from_pydata([(P[v][0],-P[v][2],P[v][1]) for v in ids],[],[[re[v] for v in F[f]] for f in keep])
    u=me.uv_layers.new(name='UVMap'); k=0
    for f in keep:
        for t in FT[f]: u.data[k].uv=T[t]; k+=1
    ms=sorted(set(mats)); 
    for m in ms: me.materials.append(bpy.data.materials.new(m))
    for pl,m in zip(me.polygons,mats): pl.material_index=ms.index(m); pl.use_smooth=True
    if col is not None:
        c=me.color_attributes.new('Color','FLOAT_COLOR','POINT')
        for i,v in enumerate(ids): c.data[i].color=(*col[v],1)
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me)
    if sub: d=o.modifiers.new('s','SUBSURF'); d.levels=sub; d.render_levels=sub
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb',use_selection=True,export_materials='EXPORT',export_apply=True,export_vertex_color='ACTIVE' if col is not None else 'NONE',export_all_vertex_colors=False)
    print('##',name,len(me.polygons)); return o
body=[f for f in G['body']]
# ---- left hand
kn=bones['finger3-1.L']['head']; wr=bones['wrist.L']['head']; f=kn-wr; f/=np.linalg.norm(f); lat=bones['finger2-1.L']['head']-bones['finger5-1.L']['head']; lat-=f*(lat@f); lat/=np.linalg.norm(lat)
n=np.cross(f,lat); tip=bones['finger3-3.L']['tail']
if n@(np.array([0,-1,0]))<0: n=-n   # the palm of the rest pose looks down
print('## palm',n.round(2),'f',f.round(2),'lat',lat.round(2),'hand length',np.linalg.norm(tip-wr).round(3))
def curl(name,deg): 
    d=bones[name]['tail']-bones[name]['head']; ax=np.cross(d,n); return rot(ax,math.radians(deg))
loc={}
for i,(a,b,c) in {2:(48,62,38),3:(54,66,42),4:(58,68,44),5:(60,66,44)}.items():
    loc[f'finger{i}-1.L']=curl(f'finger{i}-1.L',a); loc[f'finger{i}-2.L']=curl(f'finger{i}-2.L',b); loc[f'finger{i}-3.L']=curl(f'finger{i}-3.L',c)
loc['finger1-1.L']=rot(f,math.radians(-26))@curl('finger1-1.L',10); loc['finger1-2.L']=rot(lat,math.radians(0))@curl('finger1-2.L',14); loc['finger1-3.L']=curl('finger1-3.L',18)
P,_=pose(loc)
C=kn+n*.031+f*.016 # rim axis inside the grip
# target frame at the 9:30 position in wheel space (wheel plane XY, z towards the driver)
ang=math.radians(168); R=.224; t=np.array([math.sin(ang),-math.cos(ang),0]); c0=np.array([math.cos(ang)*R,math.sin(ang)*R,0]); inward=-c0/np.linalg.norm(c0)
f1=np.array([0,0,-1.])*.84+inward*-.16+t*.44; f1/=np.linalg.norm(f1)
l1=t-f1*(t@f1); l1/=np.linalg.norm(l1); n1=np.cross(f1,l1); 
if n1@inward<0: n1=-n1; 
S=np.stack([f,lat,n],1); D=np.stack([f1,l1,n1],1)
print('## det',np.linalg.det(S)*np.linalg.det(D))
Rm=D@S.T; Q=(P-C)@Rm.T+c0
# bend the stub of the forearm towards the elbow
wr0=(bones['wrist.L']['head']-C)@Rm.T+c0; el0=(bones['lowerarm02.L']['head']-C)@Rm.T+c0; d0=el0-wr0; d0/=np.linalg.norm(d0); d1=np.array([-.375,-.488,.463])-wr0; d1/=np.linalg.norm(d1)
la=np.clip(weight(['lowerarm01.L','lowerarm02.L']),0,1); an=math.acos(np.clip(d0@d1,-1,1)); ax=np.cross(d0,d1); print('## wrist bend',round(math.degrees(an)))
for i in np.nonzero(la>0)[0]: Q[i]=wr0+rot(ax,an*la[i])@(Q[i]-wr0)
w=weight([k for k in bones if k.endswith('.L') and (k.startswith('finger') or k.startswith('metacarpal') or k=='wrist.L' or k in('lowerarm02.L','lowerarm01.L'))])
keep=[i for i in body if all(w[v]>.55 for v in F[i])]
wrist=(bones['wrist.L']['head']-C)@Rm.T+c0; el=(bones['lowerarm01.L']['head']-C)@Rm.T+c0; print('## wrist',wrist.round(3).tolist(),'elbow',el.round(3).tolist())
out(Q,keep,'hand_l',['skin']*len(keep)); Q2=Q*np.array([-1,1,1]); out(Q2,keep,'hand_r',['skin']*len(keep))
json.dump(dict(wrist=wrist.tolist(),elbow=el.tolist()),open(OUT+'/hand.json','w'))
# ---- pedestrian: arms down, clothes inflated from the body
loc={}
for s,k in ((1,'L'),(-1,'R')):
    d=bones['lowerarm01.'+k]['head']-bones['upperarm01.'+k]['head']; want=np.array([s*.16,-1,.04]); want/=np.linalg.norm(want); d/=np.linalg.norm(d); ax=np.cross(d,want); loc['upperarm01.'+k]=rot(ax,math.acos(d@want))
    for i in (2,3,4,5): loc[f'finger{i}-1.{k}']=rot(np.cross(bones[f'finger{i}-1.{k}']['tail']-bones[f'finger{i}-1.{k}']['head'],np.array([0,-1,0])),.5)
P,_=pose(loc); ymin=P[[v for i in body for v in F[i]]][:,1].min(); P[:,1]-=ymin; H=P[[v for i in body for v in F[i]]][:,1].max(); P*=1.76/H
nor=np.zeros_like(P)
for i in body:
    a=P[F[i][0]];b=P[F[i][1]];c=P[F[i][2]]; q=np.cross(b-a,c-a)
    for v in F[i]: nor[v]+=q
nor/=np.linalg.norm(nor,axis=1,keepdims=True)+1e-9
arm=weight([k for k in bones if 'arm' in k or k.startswith('shoulder')]); hand=weight([k for k in bones if k.startswith('finger') or k.startswith('metacarpal') or k.startswith('wrist')]); leg=weight([k for k in bones if 'leg' in k]); foot=weight([k for k in bones if 'foot' in k or 'toe' in k]); head=weight([k for k in bones if k in('head','jaw','neck01','neck02','neck03') or 'eye' in k or 'oris' in k or 'tongue' in k or 'levator' in k or 'temporalis' in k or 'special' in k or 'risorius' in k])
hip=.93; col=np.zeros((len(P),3)); zone=[]
y=P[:,1]; X=P.copy()
top=(hand<.4)&(head<.5)&(y>.86); X[top]+=nor[top]*np.where(arm[top]>.5,.016,.026)[:,None]; jac=(y>.80)&(y<1.02)&(hand<.4)&(arm<.4); X[jac,0]*=1.10; X[jac,2]*=1.12
low=(y<=.86)&(hand<.4)&(foot<.5); X[low]+=nor[low]*.019; X[foot>.5]+=nor[foot>.5]*.012
hair=(head>.5)&(y>1.60)&((P[:,2]<.055)|(y>1.70)); X[hair]+=nor[hair]*.012
swing=np.zeros(len(P)); swing[(y<.90)&(hand<.3)&(arm<.3)]=1; swing[(arm>.4)|(hand>.4)]=-.7
col[:,0]=.5+.5*np.where(swing>0,1,np.where(swing<0,-.7,0)); col[:,1]=(P[:,0]>0).astype(float)
def z(i):
    v=F[i]; 
    if np.mean(foot[v])>.5: return 'shoe'
    if np.mean(hand[v])>.4: return 'skin'
    if np.mean([hair[k] for k in v])>.5: return 'hair'
    if np.mean(head[v])>.5: return 'skin'
    return 'cloth_top' if np.mean(y[v])>.86 or np.mean(arm[v])>.4 else 'cloth_low'
out(X,body,'person',[z(i) for i in body],sub=0,col=col)
