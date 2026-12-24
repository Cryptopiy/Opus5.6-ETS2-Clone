extends Node
# Подготовка атласов растительности из моделей Poly Haven (CC0). Запускается только из исходников: qa=bake
const SRC="../work/src/"
const CODE="""shader_type spatial;
render_mode unshaded,cull_disabled,fog_disabled;
uniform sampler2D tex:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D nrm:filter_linear_mipmap_anisotropic,repeat_enable,hint_normal;
uniform int pass_id;
uniform vec4 slab; // высота, наклон, полутолщина, полуугол
uniform float phi;
uniform vec2 axis;
uniform vec4 crop; // центр xyz, полуразмер
varying vec3 p;
vec3 lin(vec3 c){return mix(c/12.92,pow((c+.055)/1.055,vec3(2.4)),step(.04045,c));}
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
 if(slab.z>0.){
  vec2 q=p.xz-axis;float r=length(q);
  float a=atan(q.y,q.x)-phi;a=atan(sin(a),cos(a));
  float edge=sin(p.x*31.+p.z*17.)*.05+sin(p.x*71.-p.z*43.)*.03;
  if(abs(p.y-slab.x-slab.y*r)>slab.z*(1.+edge)||abs(a)*max(r,.35)>slab.w*(.55+.5*r)*(1.+edge*2.)||r<.02)discard;
 }
 if(crop.w>0.&&length((p-crop.xyz)*vec3(1.,1.12,1.))>crop.w*(1.+.13*sin(p.x*19.)*cos(p.y*23.+p.z*11.)))discard;
 vec3 n=normalize(NORMAL);
 if(!FRONT_FACING)n=-n;
 if(n.z<0.)n=-n;
 ALBEDO=pass_id==0?lin(texture(tex,UV).rgb):lin(n*.5+.5);
}"""
var app
var vp
var cam
var mats=[]
var out=""
func run(a):
 app=a
 out=ProjectSettings.globalize_path("res://").path_join("../work/bake/")
 DirAccess.make_dir_recursive_absolute(out)
 vp=SubViewport.new()
 vp.own_world_3d=true
 vp.transparent_bg=true
 vp.msaa_3d=Viewport.MSAA_4X
 vp.render_target_update_mode=SubViewport.UPDATE_DISABLED
 add_child(vp)
 cam=Camera3D.new()
 vp.add_child(cam)
 cam.projection=Camera3D.PROJECTION_ORTHOGONAL
 cam.near=.05
 cam.far=120.
 for job in [["fir_tree_01",[0,1,2]],["fir_sapling_medium",[0,1,2]],["tree_small_02",[0]]]:
  var root=load_model(job[0])
  var list=[]
  for n in root.find_children("*","MeshInstance3D",true,false):list.append(n)
  for i in job[1]:
   for n in list:n.visible=false
   var n=list[i]
   n.visible=true
   n.position=Vector3.ZERO
   var box=n.get_aabb()
   print("INFO ",job[0]," ",i," ",n.name," ",box)
   var c=box.get_center()
   var ax=Vector2(c.x,c.z)
   if job[0]!="tree_small_02":ax=trunk(n.mesh)
   for j in 8:
    var d=Vector3.BACK.rotated(Vector3.UP,TAU*j/8.)
    await shot("%s_%d_v%d"%[job[0],i,j],Vector3(ax.x,box.position.y+box.size.y*.5,ax.y)+d*40.,d,Vector3.UP,box.size.y*1.02,Vector2i(640,1280))
   if job[0]=="tree_small_02":
    var k=0
    for q in [Vector3(.0,.80,.0),Vector3(.5,.66,.3),Vector3(-.45,.7,-.35),Vector3(.1,.62,-.55)]:
     set_all("crop",Vector4(c.x+q.x,box.position.y+box.size.y*q.y,c.z+q.z,.62))
     await shot("leaf_%d"%k,Vector3(c.x+q.x,box.position.y+box.size.y*q.y,c.z+q.z)+Vector3.BACK*30.,Vector3.BACK,Vector3.UP,1.36,Vector2i(1024,1024))
     k+=1
    set_all("crop",Vector4.ZERO)
   elif i<2:
    var m=0
    for spec in ([[.50,-.12],[.62,-.05],[.73,.12],[.42,-.16]] if job[0]=="fir_tree_01" else [[.34,.02],[.46,.1],[.58,.2],[.25,-.02]]):
     for w in 2:
      var ph=1.1+m*1.37+w*2.6
      var y=box.position.y+box.size.y*spec[0]
      set_all("slab",Vector4(y,spec[1],.27,.62))
      set_all("axis",ax)
      set_all("phi",ph)
      var dir=Vector3(cos(ph),0,sin(ph))
      var mid=Vector3(ax.x,y,ax.y)+dir*1.3
      await shot("bough_%s%d_%d%d_top"%[job[0].left(5),i,m,w],mid+Vector3.UP*30.,Vector3.UP,dir,2.7,Vector2i(700,1400))
      await shot("bough_%s%d_%d%d_side"%[job[0].left(5),i,m,w],mid+dir.cross(Vector3.UP)*30.,dir.cross(Vector3.UP),dir,2.7,Vector2i(700,1400))
     m+=1
    set_all("slab",Vector4.ZERO)
  root.queue_free()
  mats.clear()
  await app.get_tree().process_frame
 print("QA END bake")
 app.exit_game()
func trunk(m):
 var s=0
 for i in m.get_surface_count():
  if "trunk" in m.surface_get_material(i).resource_name:s=i
 var a=m.surface_get_arrays(s)[Mesh.ARRAY_VERTEX]
 var v=Vector2.ZERO
 for p in a:v+=Vector2(p.x,p.z)
 return v/a.size()
func load_model(name):
 var doc=GLTFDocument.new()
 var st=GLTFState.new()
 var path=ProjectSettings.globalize_path("res://").path_join(SRC+name+"/"+name+".gltf").simplify_path()
 var err=doc.append_from_file(path,st)
 if err:print("ERROR gltf ",err," ",path)
 var root=doc.generate_scene(st)
 vp.add_child(root)
 var sh=Shader.new()
 sh.code=CODE
 for n in root.find_children("*","MeshInstance3D",true,false):
  for i in n.mesh.get_surface_count():
   var old=n.mesh.surface_get_material(i)
   var m=ShaderMaterial.new()
   m.shader=sh
   m.set_shader_parameter("tex",old.albedo_texture)
   n.set_surface_override_material(i,m)
   mats.append(m)
 return root
func set_all(k,v):
 for m in mats:m.set_shader_parameter(k,v)
func shot(name,eye,back,up,span,size):
 vp.size=size
 cam.global_transform=Transform3D(Basis(up.cross(back).normalized(),up,back),eye)
 cam.size=span
 for p in 2:
  set_all("pass_id",p)
  vp.render_target_update_mode=SubViewport.UPDATE_ONCE
  await RenderingServer.frame_post_draw
  await RenderingServer.frame_post_draw
  vp.get_texture().get_image().save_png(out+name+("_n" if p else "")+".png")
func far_trees(a):
 # дальние виды теперь снимает tools/pack_far.py с тех же мешей, без окна и видеокарты
 print("INFO bake2: python tools/pack_far.py")
 print("QA END bake2")
 a.exit_game()
