# Blender: near meshes, 8-view impostors (albedo+alpha, normal) and light rocks from CC0 Poly Haven models
import bpy,sys,os,math,numpy as np
from mathutils import Vector
A,OUT=sys.argv[-2],sys.argv[-1]
def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def only(obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
def export(obs,name):
    # plain copies of the materials keep their names; with placeholders the exporter drops the uv maps
    obs=[o for o in obs]; keep=[]
    for o in obs:
        for sl in o.material_slots:
            if sl.material is None: continue
            keep.append((sl,sl.material)); n=sl.material.name.split('.')[0]; m=bpy.data.materials.new('x_'+n); m.use_nodes=True; sl.material=m
    only(obs)
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb',use_selection=True,export_materials='EXPORT',export_apply=True,export_normals=True,export_tangents=False,export_texcoords=True,export_vertex_color='NONE')
    d=open(f'{OUT}/{name}.glb','rb').read()
    if b'TEXCOORD_0' not in d: print('## NO UV',name)
    for sl,m in keep: sl.material=m
    print('##',name,sum(len(o.data.polygons) for o in obs))
def emit(mat,kind,img,alpha):
    """albedo or object normal as emission"""
    mat.use_nodes=True; nt=mat.node_tree; nt.nodes.clear()
    out=nt.nodes.new('ShaderNodeOutputMaterial'); em=nt.nodes.new('ShaderNodeEmission')
    if kind=='n':
        g=nt.nodes.new('ShaderNodeNewGeometry'); m=nt.nodes.new('ShaderNodeVectorMath'); m.operation='MULTIPLY_ADD'
        t=nt.nodes.new('ShaderNodeVectorTransform'); t.vector_type='NORMAL'; t.convert_from='WORLD'; t.convert_to='CAMERA'
        nt.links.new(g.outputs['Normal'],t.inputs[0]); nt.links.new(t.outputs[0],m.inputs[0]); m.inputs[1].default_value=(.5,.5,-.5); m.inputs[2].default_value=(.5,.5,.5)
        nt.links.new(m.outputs[0],em.inputs[0])
    elif img:
        i=nt.nodes.new('ShaderNodeTexImage'); i.image=img; ao=nt.nodes.new('ShaderNodeAmbientOcclusion'); ao.samples=6; ao.inputs['Distance'].default_value=.7
        nt.links.new(i.outputs[0],ao.inputs['Color']); mm=nt.nodes.new('ShaderNodeMix'); mm.data_type='RGBA'; mm.inputs[0].default_value=.72
        nt.links.new(i.outputs[0],mm.inputs[6]); nt.links.new(ao.outputs[0],mm.inputs[7]); nt.links.new(mm.outputs[2],em.inputs[0])
    if alpha:
        a=nt.nodes.new('ShaderNodeTexImage'); a.image=alpha; alpha.colorspace_settings.name='Non-Color'
        tr=nt.nodes.new('ShaderNodeBsdfTransparent'); mx=nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(a.outputs[0] if alpha!=img else a.outputs[1],mx.inputs[0]); nt.links.new(tr.outputs[0],mx.inputs[1]); nt.links.new(em.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],out.inputs[0])
    else: nt.links.new(em.outputs[0],out.inputs[0])
def impostor(o,name,slots,W=512,H=1024,views=8):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=12; sc.cycles.transparent_max_bounces=64; sc.cycles.use_denoising=False
    try:
        p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='NONE'
    except Exception: pass
    sc.render.film_transparent=True; sc.view_settings.view_transform='Raw'; sc.render.resolution_x=W; sc.render.resolution_y=H; sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGBA'
    for x in bpy.data.objects:
        x.hide_render=x is not o; 
    o.location=(0,0,0); co=np.empty(len(o.data.vertices)*3,'f'); o.data.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    r=float(np.quantile(np.hypot(co[:,0],co[:,1]),.9995))*1.03; h=float(co[:,2].max())*1.01
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'
    sc.render.pixel_aspect_x=1; sc.render.pixel_aspect_y=(h/H)/(2*r/W) if (h/H)>=(2*r/W) else 1
    if sc.render.pixel_aspect_y==1 and (2*r/W)>(h/H): sc.render.pixel_aspect_x=(2*r/W)/(h/H)
    cam.data.sensor_fit='VERTICAL'; cam.data.ortho_scale=h; cam.data.clip_end=200
    # vertical fit measured in world units, horizontal scale via pixel aspect
    for kind in ['c','n']:
        sc.view_settings.view_transform='Raw' if kind=='n' else 'Standard'
        for s,(img,al) in slots.items(): emit(o.data.materials[s],kind,img,al)
        for v in range(views):
            a=v*2*math.pi/views
            cam.location=(math.sin(a)*60,-math.cos(a)*60,h/2); cam.rotation_euler=(math.pi/2,0,a)
            sc.render.filepath=f'{OUT}/../../work/claude/tmp/imp_{name}_{kind}{v}.png'; bpy.ops.render.render(write_still=True)
    print('## impostor',name,'radius %.3f height %.3f'%(r,h))
def islands(me):
    n=len(me.vertices); e=np.empty(len(me.edges)*2,'i'); me.edges.foreach_get('vertices',e); e=e.reshape(-1,2); l=np.arange(n)
    for _ in range(400):
        m=np.minimum(l[e[:,0]],l[e[:,1]]); k=l.copy(); np.minimum.at(k,e[:,0],m); np.minimum.at(k,e[:,1],m)
        if (k==l).all():break
        l=k
    return l
def thin(o,share,grow):
    # drop part of the needle cards, enlarge the rest about their centres
    import bmesh
    me=o.data.copy(); q=bpy.data.objects.new(o.name+'_thin',me); bpy.context.scene.collection.objects.link(q)
    tw=[i for i,m in enumerate(me.materials) if 'twig' in m.name][0]
    lab=islands(me); n=len(me.vertices); co=np.empty(n*3,'f'); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    mi=np.empty(len(me.polygons),'i'); me.polygons.foreach_get('material_index',mi); ls=np.empty(len(me.polygons),'i'); me.polygons.foreach_get('loop_start',ls); lv=np.empty(len(me.loops),'i'); me.loops.foreach_get('vertex_index',lv)
    L=np.unique(lab[lv[ls]][mi==tw]); rs=np.random.default_rng(2); keep=np.zeros(n,bool); keep[rs.choice(L,int(len(L)*share),replace=False)]=True
    leaf=np.zeros(n,bool); leaf[L]=True; s=leaf[lab]; cnt=np.maximum(np.bincount(lab,minlength=n),1); cen=np.stack([np.bincount(lab,co[:,k],n) for k in range(3)],1)/cnt[:,None]
    co[s]=cen[lab[s]]+(co[s]-cen[lab[s]])*grow; me.vertices.foreach_set('co',co.ravel()); bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); kill=s&~keep[lab]
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if kill[v.index]],context='VERTS'); bm.to_mesh(me); print('## cards',len(L))
    # branches and trunks need far fewer triangles than the needle cards
    q2=q.copy(); q2.data=q.data.copy(); bpy.context.scene.collection.objects.link(q2)
    for ob,keep_twig in ((q,True),(q2,False)):
        bm=bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if (f.material_index==tw)!=keep_twig],context='FACES'); bm.to_mesh(ob.data)
    only([q2]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0005); bpy.ops.object.mode_set(mode='OBJECT')
    d=q2.modifiers.new('d','DECIMATE'); d.ratio=.16; bpy.ops.object.modifier_apply(modifier='d')
    only([q,q2]); bpy.ops.object.join(); return q
what=os.environ.get('WHAT','firs broad small rocks').split()
if 'firs' in what:
    bpy.ops.wm.open_mainfile(filepath=A+'/mod/fir_tree_01/fir_tree_01.blend')
    td=A+'/mod/fir_tree_01/textures/fir_tree_01_'
    I=lambda n:bpy.data.images.load(td+n+'_1k.png')
    def fuse(name,lod,base,skirt,k):
        parts=[]
        for src,sc,rot,z in [(base,(1,1,1),0,0)]+skirt:
            q=bpy.data.objects[f'fir_tree_01_{src}_LOD{lod}'].copy(); q.data=q.data.copy(); bpy.context.scene.collection.objects.link(q)
            q.location=(0,0,z); q.rotation_euler=(0,0,rot); q.scale=sc; q.hide_set(False); q.hide_viewport=False; parts.append(q)
        only(parts); bpy.ops.object.join(); q=bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); q.name=f'fir_tree_01_{name}_LOD{lod}'
        c=np.empty(len(q.data.vertices)*3,'f'); q.data.vertices.foreach_get('co',c); c=c.reshape(-1,3); h=c[:,2].max(); t=np.clip((c[:,2]/h-.16)/.84,0,1)
        c[:,:2]*=(1.24*(1-t)**.8+.17)[:,None]*np.where(np.hypot(c[:,0],c[:,1])<.32,np.clip(.8/(1.24*(1-t)**.8+.17),.5,1.4),1)[:,None]; q.data.vertices.foreach_set('co',c.ravel()); q.data.update()
    for l in (1,2):
        for q in 'abc':
            z=bpy.data.objects[f'fir_tree_01_{q}_LOD{l}']; z.hide_viewport=False; z.hide_set(False)
        fuse('d',l,'b',[('c',(1.12,1.12,.66),1.9,-1.3),('c',(1.2,1.2,.4),4.1,-.9)],0)
        fuse('e',l,'a',[('c',(1.22,1.22,.82),2.4,-1.6),('c',(1.38,1.38,.5),.7,-1.3)],0)
    for t in 'abcde':
        o=bpy.data.objects[f'fir_tree_01_{t}_LOD1']; 
        for c in list(o.users_collection): pass
        for l in 'abc':
            for k in range(3):
                q=bpy.data.objects[f'fir_tree_01_{l}_LOD{k}']; q.location=(0,0,0); q.hide_viewport=False; q.hide_set(False)
        export([thin(bpy.data.objects[f'fir_tree_01_{t}_LOD1'],.30,1.42)],'fir_'+t)
        sl={}
        for i,m in enumerate(o.data.materials):
            n=m.name
            sl[i]=(I('twig_diff'),I('twig_alpha')) if 'twig' in n or 'needle' in n else ((I(n.split('01_')[1]+'_diff') if os.path.exists(td+n.split('01_')[1]+'_diff_1k.png') else I('bark_diff')),None)
        if not os.environ.get('NOIMP'): impostor(o,'fir_'+t,sl)
if 'broad' in what:
    fresh(); bpy.ops.import_scene.gltf(filepath=A+'/mod/tree_small_02/tree_small_02.gltf')
    o=[x for x in bpy.data.objects if x.type=='MESH'][0]; me=o.data; only([o]); bpy.ops.object.transform_apply(rotation=True,scale=True)
    print('## broad mats',[m.name for m in me.materials])
    imgs={}
    for i,m in enumerate(me.materials):
        im=[n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and 'diff' in n.image.name]; im=im[0] if im else None
        leaf='lea' in m.name.lower() or 'twig' in m.name.lower() or 'branch' in m.name.lower() and False
        imgs[i]=(im,im if 'leaves' in m.name else None); print('##',m.name,im and im.name,im and im.depth)
    mi=np.empty(len(me.polygons),'i'); me.polygons.foreach_get('material_index',mi); print('## per mat',np.bincount(mi))
    co=np.empty(len(me.vertices)*3,'f'); me.vertices.foreach_get('co',co); co=co.reshape(-1,3).copy()
    lab=islands(me); leafm=[i for i in imgs if imgs[i][1]]
    lead=np.empty(len(me.polygons),'i'); ls=np.empty(len(me.polygons),'i'); me.polygons.foreach_get('loop_start',ls); lv=np.empty(len(me.loops),'i'); me.loops.foreach_get('vertex_index',lv); lead=lab[lv[ls]]
    if leafm:
        L=np.unique(lead[np.isin(mi,leafm)]); rs=np.random.default_rng(4); keep=np.zeros(len(co),bool); keep[rs.choice(L,int(len(L)*.075),replace=False)]=True
        isleaf=np.zeros(len(co),bool); isleaf[L]=True
        cnt=np.bincount(lab,minlength=len(co)); cen=np.stack([np.bincount(lab,co[:,k],len(co)) for k in range(3)],1)/np.maximum(cnt,1)[:,None]
        small=me.copy(); p=bpy.data.objects.new('near',small); bpy.context.scene.collection.objects.link(p)
        c2=co.copy(); s=isleaf[lab]; c2[s]=cen[lab[s]]+(co[s]-cen[lab[s]])*3.1; small.vertices.foreach_set('co',c2.ravel())
        import bmesh; bm=bmesh.new(); bm.from_mesh(small); bm.verts.ensure_lookup_table(); kill=s&~keep[lab]
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if kill[v.index]],context='VERTS'); bm.to_mesh(small)
        q=p.copy(); 
        d=p.modifiers.new('d','DECIMATE'); d.ratio=.35 if len(small.polygons)>60000 else 1.
        export([p],'broad')
        p.hide_render=True
    impostor(o,'broad',imgs,768,768)
def light(files,name,target):
    fresh()
    for f in files: bpy.ops.import_scene.gltf(filepath=f'{A}/mod/{f}/{f}.gltf')
    for o in [x for x in bpy.data.objects if x.type=='MESH']:
        only([o]); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=False,rotation=True,scale=True); o.location=(0,0,0)
        bpy.ops.mesh.primitive_cube_add if False else None
        if len(o.data.polygons)>target:
            bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0004); bpy.ops.object.mode_set(mode='OBJECT')
            d=o.modifiers.new('d','DECIMATE'); d.ratio=target/len(o.data.polygons)
        n=o.name.replace('_LOD0','').split('.')[0]
        export([o],n)
if 'rocks' in what:
    for f,t in [('rock_face_01',9000),('rock_face_02',9000),('namaqualand_cliff_01',14000),('namaqualand_cliff_02',20000),('mountainside',20000),('boulder_01',3500),('concrete_road_barrier',2500),('rock_moss_set_01',3500)]: light([f],f,t)
if 'small' in what:
    for f,t in [('fern_02',800),('shrub_02',5200),('shrub_04',5000),('grass_medium_02',700),('nettle_plant',900),('dandelion_01',900)]: light([f],f,t)
