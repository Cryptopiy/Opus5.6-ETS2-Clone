# Blender: spruces with real needle cards (three tiers) and five broadleaf species, 16-view impostors
import bpy,bmesh,sys,os,math,json,numpy as np
from mathutils import Vector,Matrix,Euler
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
A,OUT=sys.argv[-2],sys.argv[-1]; TMP=os.environ.get('TMPDIR_',OUT+'/../../work/claude/tmp/'); VIEWS=16
WHAT=os.environ.get('WHAT','fir oak ash birch maple poplar').split()
def only(o):
    bpy.ops.object.select_all(action='DESELECT')
    for x in o:x.select_set(True)
    bpy.context.view_layer.objects.active=o[0]
def img(p,data=False):
    i=bpy.data.images.load(p); 
    if data:i.colorspace_settings.name='Non-Color'
    return i
def fixuv(me):
    a=me.attributes.get('UVMap')
    if a is None or a.data_type!='FLOAT_VECTOR': return
    v=np.empty(len(a.data)*3,'f'); a.data.foreach_get('vector',v); v=v.reshape(-1,3)[:,:2].copy(); me.attributes.remove(a); u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',v.ravel())
def emission(mat,kind,col,alpha,tone=(1,1,1)):
    mat.use_nodes=True; nt=mat.node_tree; nt.nodes.clear(); L=nt.links.new; N=nt.nodes.new
    out=N('ShaderNodeOutputMaterial'); em=N('ShaderNodeEmission')
    if kind=='n':
        g=N('ShaderNodeNewGeometry'); t=N('ShaderNodeVectorTransform'); t.vector_type='NORMAL'; t.convert_from='WORLD'; t.convert_to='CAMERA'; m=N('ShaderNodeVectorMath'); m.operation='MULTIPLY_ADD'; m.inputs[1].default_value=(.5,.5,-.5); m.inputs[2].default_value=(.5,.5,.5); L(g.outputs['Normal'],t.inputs[0]); L(t.outputs[0],m.inputs[0]); L(m.outputs[0],em.inputs[0])
    else:
        ao=N('ShaderNodeAmbientOcclusion'); ao.samples=5; ao.inputs['Distance'].default_value=.9; mm=N('ShaderNodeMix'); mm.data_type='RGBA'; mm.inputs[0].default_value=.62; ml=N('ShaderNodeMix'); ml.data_type='RGBA'; ml.blend_type='MULTIPLY'; ml.inputs[0].default_value=1; ml.inputs[7].default_value=(*tone,1)
        if col: i=N('ShaderNodeTexImage'); i.image=col; L(i.outputs[0],ml.inputs[6])
        else: ml.inputs[6].default_value=(.2,.15,.1,1)
        L(ml.outputs[2],ao.inputs['Color']); L(ml.outputs[2],mm.inputs[6]); L(ao.outputs[0],mm.inputs[7]); L(mm.outputs[2],em.inputs[0])
    if alpha:
        a=N('ShaderNodeTexImage'); a.image=alpha; tr=N('ShaderNodeBsdfTransparent'); mx=N('ShaderNodeMixShader'); L(a.outputs[0],mx.inputs[0]); L(tr.outputs[0],mx.inputs[1]); L(em.outputs[0],mx.inputs[2]); L(mx.outputs[0],out.inputs[0])
    else: L(em.outputs[0],out.inputs[0])
def setup(W,H,s=12):
    sc=bpy.context.scene; r=sc.render; r.engine='CYCLES'; sc.cycles.samples=s; sc.cycles.transparent_max_bounces=96; sc.cycles.use_denoising=False; r.film_transparent=True; r.resolution_x=W; r.resolution_y=H; r.resolution_percentage=100; r.image_settings.file_format='PNG'; r.image_settings.color_mode='RGBA'; return sc
def shoot(slots,objs,name,center,dirs,w,h,W,H):
    """slots: [(material, colour, alpha, tone)]; orthographic views, w and h in metres"""
    sc=setup(W,H); [setattr(x,'hide_render',x not in objs) for x in bpy.data.objects]
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.sensor_fit='VERTICAL'; cam.data.ortho_scale=h; cam.data.clip_end=300
    k=(h/H)/(w/W); sc.render.pixel_aspect_x,sc.render.pixel_aspect_y=(1,k) if k>=1 else (1/k,1)
    for kind in 'cn':
        sc.view_settings.view_transform='Raw' if kind=='n' else 'Standard'
        for s in slots: emission(s[0],kind,*s[1:])
        for v,d in enumerate(dirs):
            d=Vector(d).normalized(); cam.location=Vector(center)+d*60; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f'{TMP}{name}_{kind}{v:02d}.png'; bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
RING=[(math.sin(a),-math.cos(a),0) for a in np.arange(VIEWS)*2*math.pi/VIEWS]
def save(o,name):
    for s in o.material_slots:
        n=s.material.name.split('.')[0]; m=bpy.data.materials.new('x_'+n); m.use_nodes=True; s.material=m
    only([o]); bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb',use_selection=True,export_materials='EXPORT',export_apply=True,export_texcoords=True,export_vertex_color='NONE')
    print('##',name,len(o.data.polygons),b'TEXCOORD_0' in open(f'{OUT}/{name}.glb','rb').read())
info=json.load(open(OUT+'/trees.json')) if os.path.exists(OUT+'/trees.json') else {}
def islands(me):
    n=len(me.vertices); e=np.empty(len(me.edges)*2,'i'); me.edges.foreach_get('vertices',e); e=e.reshape(-1,2); l=np.arange(n)
    for _ in range(600):
        m=np.minimum(l[e[:,0]],l[e[:,1]]); k=l.copy(); np.minimum.at(k,e[:,0],m); np.minimum.at(k,e[:,1],m)
        if (k==l).all():break
        l=k
    return l
def polys(me):
    mi=np.empty(len(me.polygons),'i'); me.polygons.foreach_get('material_index',mi); ls=np.empty(len(me.polygons),'i'); me.polygons.foreach_get('loop_start',ls); lv=np.empty(len(me.loops),'i'); me.loops.foreach_get('vertex_index',lv); return mi,ls,lv
def coords(me): c=np.empty(len(me.vertices)*3,'f'); me.vertices.foreach_get('co',c); return c.reshape(-1,3)
def tier(o,share,grow,bark):
    me=o.data.copy(); q=bpy.data.objects.new(o.name+'_t',me); bpy.context.scene.collection.objects.link(q); tw=[i for i,m in enumerate(me.materials) if 'twig' in m.name][0]
    co=coords(me); mi,ls,lv=polys(me)
    if share<1 or grow!=1:
        lab=islands(me); n=len(co); L=np.unique(lab[lv[ls]][mi==tw]); rs=np.random.default_rng(2); keep=np.zeros(n,bool); keep[rs.choice(L,int(len(L)*share),replace=False)]=True; leaf=np.zeros(n,bool); leaf[L]=True; s=leaf[lab]; cnt=np.maximum(np.bincount(lab,minlength=n),1); cen=np.stack([np.bincount(lab,co[:,k],n) for k in range(3)],1)/cnt[:,None]; co[s]=cen[lab[s]]+(co[s]-cen[lab[s]])*grow; me.vertices.foreach_set('co',co.ravel()); kill=s&~keep[lab]
        bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if kill[v.index]],context='VERTS'); bm.to_mesh(me); bm.free()
    q2=q.copy(); q2.data=me.copy(); bpy.context.scene.collection.objects.link(q2)
    for ob,kt in ((q,True),(q2,False)):
        bm=bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if (f.material_index==tw)!=kt],context='FACES'); bm.to_mesh(ob.data); bm.free()
    d=q2.modifiers.new('d','DECIMATE'); d.ratio=bark; only([q2]); bpy.ops.object.modifier_apply(modifier='d')
    # collapsed boughs and roots turn into big flat flakes away from the trunk
    bm=bmesh.new(); bm.from_mesh(q2.data); bad=[f for f in bm.faces if math.hypot(*f.calc_center_median()[:2])>.38 and (f.calc_area()>.05 or f.calc_center_median()[2]<.7)]; print('##',q.name,'flakes',len(bad),'of',len(bm.faces)); bmesh.ops.delete(bm,geom=bad,context='FACES'); bm.to_mesh(q2.data); bm.free(); only([q,q2]); bpy.ops.object.join(); return q
if 'fir' in WHAT:
    bpy.ops.wm.open_mainfile(filepath=A+'/mod/fir_tree_01/fir_tree_01.blend'); td=A+'/mod/fir_tree_01/textures/fir_tree_01_'
    for l in 'abc':
        for k in (1,2):
            o=bpy.data.objects[f'fir_tree_01_{l}_LOD{k}']; fixuv(o.data); o.location=(0,0,0); o.hide_viewport=False; o.hide_set(False)
            for a in [a.name for a in o.data.attributes if a.name=='Col']: o.data.attributes.remove(o.data.attributes[a])
    def axis(q,trunk):
        """moves the trunk axis of a source tree to x=y=0 at every height"""
        c=coords(q.data); near=np.hypot(c[:,0]-np.median(c[trunk,0]),c[:,1]-np.median(c[trunk,1]))
        zz=np.linspace(0,c[:,2].max(),24); xs=[];ys=[]
        for z in zz:
            m=trunk&(abs(c[:,2]-z)<.9); xs.append(np.median(c[m,0]) if m.sum()>5 else (xs[-1] if xs else 0.)); ys.append(np.median(c[m,1]) if m.sum()>5 else (ys[-1] if ys else 0.))
        c[:,0]-=np.interp(c[:,2],zz,xs); c[:,1]-=np.interp(c[:,2],zz,ys); q.data.vertices.foreach_set('co',c.ravel()); q.data.update(); return c
    def stem_mask(me):
        """bark vertices of the biggest upright islands: the trunk without its boughs"""
        mi,ls,lv=polys(me); tw=[i for i,m in enumerate(me.materials) if 'twig' in m.name][0]; lab=islands(me); c=coords(me); n=len(c); leaf=np.zeros(n,bool); L=np.unique(lab[lv[ls]][mi==tw]); leaf[L]=True
        bark=~leaf[lab]; top=np.full(n,-1e9); np.maximum.at(top,lab,c[:,2]); low=np.full(n,1e9); np.minimum.at(low,lab,c[:,2]); span=(top-low)[lab]; return bark&(span>.55*c[:,2].max()),lab,leaf[lab]
    def fuse(name,lod,base,skirt,wide,low):
        parts=[]; rs=np.random.default_rng(11)
        for k,(src,sc,rot,z) in enumerate([(base,(1,1,1),0,0)]+skirt):
            q=bpy.data.objects[f'fir_tree_01_{src}_LOD{lod}'].copy(); q.data=q.data.copy(); bpy.context.scene.collection.objects.link(q); q.hide_set(False); q.hide_viewport=False
            stem,lab,leaf=stem_mask(q.data); print('##',name,src,'stem',int(stem.sum()),'of',len(stem),'bark',int((~leaf).sum())); c=axis(q,stem)
            if k:   # added crowns bring boughs and twigs, never a second trunk
                bm=bmesh.new(); bm.from_mesh(q.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not leaf[v.index] and math.hypot(v.co.x,v.co.y)<.30],context='VERTS'); bm.to_mesh(q.data); bm.free()
            q.location=(0,0,z); q.rotation_euler=(0,0,rot); q.scale=sc; parts.append(q)
        only(parts); bpy.ops.object.join(); q=bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); q.name=f'fir_tree_01_{name}_LOD{lod}'
        c=coords(q.data); h=c[:,2].max(); r=np.hypot(c[:,0],c[:,1]); up=(r>.3)&(c[:,2]>.9); c[up,2]=h-(h-c[up,2])*low; t=np.clip((c[:,2]/h-.10)/.90,0,1); th=np.arctan2(c[:,1],c[:,0]); g=np.where(up,wide*(1-t)**.75+.42,1.); c[:,:2]*=g[:,None]; r=r*g
        # boughs hang, more in the lower crown, and no two of them sit in one plane
        k=np.clip((r-.25)/1.2,0,1)*up; c[:,2]+=up*-(.10+.30*(1-t))*np.maximum(r-.4,0)**1.12*.62+k*(.42*np.sin(th*3+c[:,2]*2.1)+.26*np.sin(th*7-c[:,2]*3.7+1.3))
        c[:,2]=np.where(up,np.maximum(c[:,2],.25+.2*np.sin(th*5)),c[:,2]); q.data.vertices.foreach_set('co',c.ravel()); q.data.update()
    fuse('d',1,'b',[('c',(1.,1.,.80),1.9,-.55),('b',(.96,.96,.93),2.7,-.75),('c',(1.05,1.05,.62),4.1,-.25)],.95,1.2); fuse('e',1,'a',[('b',(1.05,1.05,1.12),2.4,-.9),('c',(1.05,1.05,.95),.7,-.6),('a',(.95,.95,.93),4.0,-.8)],1.0,1.14)
    def drape(o,share,seed):
        """part of the needle cards gets a hanging twin, it closes the gaps between the storeys"""
        me=o.data; mi,ls,lv=polys(me); tw=[i for i,m in enumerate(me.materials) if 'twig' in m.name][0]; lab=islands(me); L=np.unique(lab[lv[ls]][mi==tw]); rs=np.random.default_rng(seed); pick=np.zeros(len(lab),bool); pick[rs.choice(L,int(len(L)*share),replace=False)]=True
        q=o.copy(); q.data=me.copy(); bpy.context.scene.collection.objects.link(q); c=coords(me); n=len(c); cnt=np.maximum(np.bincount(lab,minlength=n),1); cen=np.stack([np.bincount(lab,c[:,k],n) for k in range(3)],1)/cnt[:,None]; ce=cen[lab]; rad=ce[:,:2]/np.maximum(np.hypot(ce[:,0],ce[:,1]),1e-3)[:,None]; ang=(rs.uniform(.85,1.45,n)*rs.choice([-1,1],n))[lab]; d=c-ce
        u=d[:,0]*rad[:,0]+d[:,1]*rad[:,1]; w=-d[:,0]*rad[:,1]+d[:,1]*rad[:,0]; z=d[:,2]; w2=w*np.cos(ang)-z*np.sin(ang); z2=w*np.sin(ang)+z*np.cos(ang)
        c2=np.stack([ce[:,0]+u*rad[:,0]-w2*rad[:,1],ce[:,1]+u*rad[:,1]+w2*rad[:,0],np.maximum(ce[:,2]+z2-.16,.05)],1).astype('f'); q.data.vertices.foreach_set('co',c2.ravel()); bm=bmesh.new(); bm.from_mesh(q.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not pick[lab[v.index]]],context='VERTS'); bm.to_mesh(q.data); bm.free()
        only([o,q]); bpy.ops.object.join(); return o
    for n,x in (('d',.55),('e',.4)): drape(bpy.data.objects[f'fir_tree_01_{n}_LOD1'],x,5)
    for t in os.environ.get('FIRS','abcde'):
        o=bpy.data.objects[f'fir_tree_01_{t}_LOD1']; big=t in 'de'
        if not os.environ.get('NOMESH'): save(tier(o,1. if not big else (.62 if t=='d' else .48),1. if not big else 1.14,.20),f'fir_{t}0'); save(tier(o,.30 if not big else (.17 if t=='d' else .10),1.72 if not big else (2.0 if t=='d' else 2.35),.07),f'fir_{t}1')
        c=coords(o.data); r=float(np.quantile(np.hypot(c[:,0],c[:,1]),.9995))*1.03; h=float(c[:,2].max())*1.01; info['fir_'+t]=[r,h]
        if os.environ.get('NOIMP'): continue
        slots=[]
        for m in o.data.materials:
            n=m.name.split('.')[0].split('01_')[1]; slots.append((m,img(td+'twig_diff_1k.png'),img(td+'twig_alpha_1k.png',True),(1,1,1)) if 'twig' in n else (m,img(td+(n if os.path.exists(td+n+'_diff_1k.png') else 'bark')+'_diff_1k.png'),None,(1,1,1)))
        shoot(slots,[o],'imp_fir_'+t,(0,0,h/2),RING,2*r,h,512,1024)
SPEC={ # source, crown pieces (x,y,z,scale), trunk height, trunk radius, leaf tint, trunk tint
 'oak':dict(src='tree_small_02',n=10,rx=3.2,rz=2.5,cz=5.6,sc=(.95,1.25),th=4.2,tr=.30,leaf=(.72,.80,.42),bark=(1,1,1),lean=.9),
 'ash':dict(src='island_tree_01',n=9,rx=2.3,rz=3.4,cz=6.8,sc=(.85,1.15),th=5.5,tr=.23,leaf=(.80,.92,.50),bark=(1,1,1),lean=.7),
 'birch':dict(src='tree_small_02',n=9,rx=1.2,rz=4.2,cz=7.0,sc=(.62,.86),th=10.5,tr=.13,leaf=(.95,1.02,.52),bark=(3.4,3.5,3.5),lean=.55),
 'maple':dict(src='island_tree_02',n=9,rx=2.9,rz=1.9,cz=4.6,sc=(1.0,1.3),th=3.4,tr=.26,leaf=(.78,.86,.40),bark=(1,1,1),lean=.8),
 'poplar':dict(src='tree_small_02',n=27,rx=.55,rz=6.2,cz=8.0,sc=(.42,.60),th=13.,tr=.20,leaf=(.70,.86,.42),bark=(1.3,1.3,1.2),lean=.12)}
def broad(name,S):
    rs=np.random.default_rng(len(name)*7+3); bpy.ops.wm.read_factory_settings(use_empty=True); d=f"{A}/mod/{S['src']}/"; bpy.ops.import_scene.gltf(filepath=d+S['src']+'.gltf')
    o=[x for x in bpy.data.objects if x.type=='MESH'][0]; only([o]); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(rotation=True,scale=True,location=True); me=o.data
    import glob; T={os.path.basename(f):f for f in glob.glob(d+'textures/*')}; lf=[i for i,m in enumerate(me.materials) if 'leaves' in m.name][0]
    slots=[]
    for i,m in enumerate(me.materials):
        key='leaves_diff' if i==lf else ('branch' if 'branch' in m.name else None); f=[v for k,v in T.items() if ('diff' in k and ((key and key in k) or (not key and 'leaves' not in k and 'branch' not in k)))]; f=f or [v for k,v in T.items() if 'diff' in k and 'leaves' not in k]
        slots.append((m,img(f[0]),img(glob.glob(d+'leaves_alpha.*')[0],True) if i==lf else None,S['leaf'] if i==lf else S['bark']))
    co=coords(me); mi,ls,lv=polys(me); zc=co[lv[ls[mi==lf]]]; cz0=zc[:,2].mean(); H0=co[:,2].max(); print('##',name,'crown centre',round(float(cz0),2),'of',round(float(H0),2))
    # crown pieces: the source tree without its lower trunk, tilted outwards
    cut=float(np.quantile(zc[:,2],.01))-.15; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<cut],context='VERTS'); bm.to_mesh(me); bm.free(); co=coords(me); mi,ls,lv=polys(me); piv=Vector((0,0,cut)); mats=[]; objs=[]
    for i in range(S['n']):
        u=(i+.5)/S['n']; z=1-2*u; ph=i*2.399963+rs.uniform(-.3,.3); rr=math.sqrt(max(0,1-z*z)); p=Vector((rr*math.cos(ph)*S['rx']*rs.uniform(.6,1.),rr*math.sin(ph)*S['rx']*rs.uniform(.6,1.),S['cz']+z*S['rz'])); sc=rs.uniform(*S['sc']); out=Vector((p.x/S['rx'],p.y/S['rx'],max(-.15,z)+.55)).normalized(); q=Vector((0,0,1)).rotation_difference(Vector((0,0,1)).lerp(out,S['lean']).normalized())
        base=p-q@Vector((0,0,(cz0-cut)*sc)); M=Matrix.Translation(base)@q.to_matrix().to_4x4()@Matrix.Rotation(rs.uniform(0,6.28),4,'Z')@Matrix.Scale(sc,4)@Matrix.Translation(-piv); x=bpy.data.objects.new(f'p{i}',me); bpy.context.scene.collection.objects.link(x); x.matrix_world=M; objs.append(x); mats.append((M,base))
    o.hide_render=True
    # trunk and boughs as tapered bent tubes
    vs=[];fs=[];uv=[]
    def limb(a,b,r0,r1,bend,seg=9,n=9):
        a,b=Vector(a),Vector(b); k0=len(vs); ax=(b-a).normalized(); s1=ax.orthogonal().normalized(); s2=ax.cross(s1); ln=(b-a).length
        for i in range(n):
            t=i/(n-1); c=a.lerp(b,t)+Vector(bend)*math.sin(math.pi*t); r=r0+(r1-r0)*t+(.55*r0*max(0,1-t*n/1.6)**2 if r0>.12 else 0)
            for j in range(seg+1): g=2*math.pi*j/seg; vs.append(c+(s1*math.cos(g)+s2*math.sin(g))*r*(1+.06*math.sin(g*3+i))); uv.append((j/seg*max(1,round(r0*8)),t*ln*.7))
        for i in range(n-1):
            for j in range(seg): q=k0+i*(seg+1)+j; fs.append((q,q+1,q+seg+2,q+seg+1))
    top=Vector((rs.uniform(-.3,.3),rs.uniform(-.3,.3),S['th'])); limb((0,0,-.3),top,S['tr'],S['tr']*.42,(rs.uniform(-.2,.2),rs.uniform(-.2,.2),0),12,14)
    for M,b in mats:
        t=min(.96,max(.35,(b.z-.6)/S['th'])); s=Vector((0,0,-.3)).lerp(top,t); limb(s,b,S['tr']*(.42-.12*t),.045,((b-s).length*.05*rs.uniform(-1,1),(b-s).length*.05*rs.uniform(-1,1),-(b-s).length*.06),7,7)
    tm=bpy.data.meshes.new('trunk'); tm.from_pydata(vs,[],fs); u=tm.uv_layers.new(name='UVMap')
    for l in tm.loops:u.data[l.index].uv=uv[l.vertex_index]
    for f in tm.polygons:f.use_smooth=True
    bark=bpy.data.materials.new('bark'); tm.materials.append(bark); tr=bpy.data.objects.new('trunk',tm); bpy.context.scene.collection.objects.link(tr); slots.append((bark,img(A+'/tex/pine_bark_diff.jpg') if name!='birch' else img(A+'/tex/white_plaster_02_diff.jpg'),None,(.62,.60,.56) if name!='birch' else (.92,.92,.90)))
    # leaf cluster atlas 2x2 from the source crown
    L=co[lv[ls[mi==lf]]]; cc=L.mean(0); R=.40; pk=[]
    for k in range(4):
        d_=Vector((math.cos(k*1.7),math.sin(k*1.7),.25+.2*k)).normalized(); w=L-cc; pr=w@np.array(d_); j=np.argsort(-pr)[int(len(pr)*.02)]; c=L[j]-np.array(d_)*.22; sub=bpy.data.objects.new('s',me.copy()); bpy.context.scene.collection.objects.link(sub); bm=bmesh.new(); bm.from_mesh(sub.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if (v.co-Vector(c)).length>R*(1.+.25*math.sin(v.co.x*19)*math.sin(v.co.z*23))],context='VERTS'); bm.to_mesh(sub.data); bm.free(); shoot(slots,[sub],f'leaf_{name}_{k}',tuple(c),[tuple(d_)],2.25*R,2.25*R,512,512); bpy.data.objects.remove(sub)
    # card positions: voxel-thinned leaf points of all pieces
    pts=[]; sel=L[rs.choice(len(L),6000,replace=False)]
    for M,b in mats: m=np.array(M); pts.append(sel@m[:3,:3].T+m[:3,3])
    P=np.concatenate(pts); vx=.46; key=np.floor(P/vx).astype(int); _,ix,cn=np.unique(key,axis=0,return_index=True,return_counts=True); ix=ix[cn>5]; C=P[ix]; cen=P.mean(0); ext=P.max(0)-P.min(0); print('##',name,'cards',len(C),'size',ext.round(1),'top',P[:,2].max().round(2))
    for tag,cut_,size in (('0',1.,.50),('1',.42,.80)):
        S_=C[rs.random(len(C))<cut_]; vs2=[];fs2=[];uv2=[];nr=[]
        for c in S_:
            out=(c-cen)/ext; out/=np.linalg.norm(out)+1e-6
            for x in range(2):
                nrm=Vector(out)*.55+Vector(rs.normal(0,.6,3)); nrm.normalize(); a=nrm.orthogonal().normalized(); a=Matrix.Rotation(rs.uniform(0,6.28),3,nrm)@a; b=nrm.cross(a); s=size*rs.uniform(.8,1.2); k=len(vs2); t=rs.integers(0,4); u0,v0=(t%2)*.5,(t//2)*.5
                for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1)): vs2.append(Vector(c)+a*s*sx+b*s*sy); uv2.append((u0+.25+sx*.245,v0+.25+sy*.245)); nr.append(tuple((Vector(out)*.8+Vector((0,0,.25))+nrm*.12).normalized()))
                fs2.append((k,k+1,k+2,k+3))
        cm=bpy.data.meshes.new('leaf'); cm.from_pydata(vs2,[],fs2); u=cm.uv_layers.new(name='UVMap')
        for l in cm.loops:u.data[l.index].uv=uv2[l.vertex_index]
        for f in cm.polygons:f.use_smooth=True
        cm.normals_split_custom_set_from_vertices(nr); lm=bpy.data.materials.get('leafcard') or bpy.data.materials.new('leafcard'); cm.materials.append(lm); co_=bpy.data.objects.new('cards',cm); bpy.context.scene.collection.objects.link(co_); t2=tr.copy(); t2.data=tm.copy(); bpy.context.scene.collection.objects.link(t2)
        if tag=='1': dd=t2.modifiers.new('d','DECIMATE'); dd.ratio=.3; only([t2]); bpy.ops.object.modifier_apply(modifier='d')
        only([co_,t2]); bpy.ops.object.join(); save(co_,f'{name}{tag}'); bpy.data.objects.remove(co_)
    r=float(np.quantile(np.hypot(P[:,0],P[:,1]),.999))*1.04; h=float(P[:,2].max())*1.02; info[name]=[r,h]
    shoot(slots,objs+[tr],'imp_'+name,(0,0,h/2),RING,2*r,h,512,768)
for n in WHAT:
    if n in SPEC: broad(n,SPEC[n])
json.dump(info,open(OUT+'/trees.json','w'),indent=1)
