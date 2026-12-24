extends Node3D
const PI2=TAU
const UP=Vector3.UP
const RT=Vector3.RIGHT
const FW=Vector3.FORWARD
const Z=Vector3.ZERO
const O=Vector3.ONE
const O2=Vector2.ONE
const sides=[-1,1]
var mats={}
var shapes={}
var batches={}
var batch_root
# --- worker threads never touch engine resources. They write recipes (Ghost, Shape, Field),
# the main thread turns them into nodes, a few milliseconds per frame
var threaded=false
var ghosts=[]
var desk
class Desk:
 var gate=Mutex.new()
 var jobs=[]
class Shape:
 var arrays
 var raw=false # normals are still to be generated
 var real
class Field:
 var mesh
 var count=0
 var custom=false
 var colors=false
 var buffer
class Ghost extends Node3D:
 var kind="mesh"
 var props={}
 var calls=[]
 var real
 const OWN=["position","rotation","rotation_degrees","quaternion","scale","basis","transform","visible","name","top_level"]
 func _set(p,x):
  if p in OWN or String(p).begins_with("metadata/"):return false # Node3D keeps these itself
  props[p]=x
  return true
 func _get(p):return props.get(p)
 func set_surface_override_material(i,m):calls.append(["set_surface_override_material",i,m])
 func set_instance_shader_parameter(n,x):calls.append(["set_instance_shader_parameter",n,x])
func spawn(kind):
 if threaded:
  var q=Ghost.new()
  q.kind=kind
  ghosts.append(q)
  return q
 match kind:
  "multi":return MultiMeshInstance3D.new()
  "label":return Label3D.new()
  "spot":return SpotLight3D.new()
  "omni":return OmniLight3D.new()
  "smoke":return call("chimney_smoke")
 return MeshInstance3D.new()
func on_main(fn):
 # a worker orders a missing resource and sleeps until the main thread has made it
 var job={"fn":fn,"out":null,"bell":Semaphore.new(),"who":self}
 desk.gate.lock()
 desk.jobs.append(job)
 desk.gate.unlock()
 job.bell.wait()
 return job.out
func slow_step(what,since):
 var ms=(Time.get_ticks_usec()-since)*.001
 if ms>8. and OS.get_cmdline_user_args().size():print("SLOW ",snappedf(ms,.1)," ms ",what)
func serve():
 if desk==null:return
 while true:
  desk.gate.lock()
  var job=desk.jobs.pop_front() if desk.jobs.size() else null
  desk.gate.unlock()
  if job==null:return
  job.who.threaded=false
  var t0=Time.get_ticks_usec()
  job.out=job.fn.call()
  slow_step("order "+str(job.fn.get_method())+str(job.fn.get_bound_arguments()).left(60),t0)
  job.who.threaded=true
  job.bell.post()
func solid(x):
 if x is Shape:
  if x.real==null:
   x.real=ArrayMesh.new()
   x.real.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,x.arrays)
   if x.raw:
    var st=SurfaceTool.new()
    st.create_from(x.real,0)
    st.generate_normals()
    x.real=st.commit()
  return x.real
 if x is Field:
  var mm=MultiMesh.new()
  mm.transform_format=MultiMesh.TRANSFORM_3D
  mm.use_custom_data=x.custom
  mm.use_colors=x.colors
  mm.mesh=solid(x.mesh)
  mm.instance_count=x.count
  mm.buffer=x.buffer
  return mm
 return x
func realize(q):
 var a=spawn(q.kind)
 for p in q.props:a.set(p,solid(q.props[p]))
 for c in q.calls:a.callv(c[0],[c[1],c[2]])
 a.transform=q.transform
 a.visible=q.visible
 for m in q.get_meta_list():a.set_meta(m,q.get_meta(m))
 q.real=a
 q.get_parent().add_child(a)
 for ch in q.get_children():
  q.remove_child(ch)
  a.add_child(ch)
func transforms(list,extra=null):
 # row-major 3x4 matrices, optionally followed by a colour
 var w=12 if extra==null else 16
 var data=PackedFloat32Array()
 data.resize(list.size()*w)
 var i=0
 for n in list.size():
  var t=list[n]
  var x=t.basis.x;var y=t.basis.y;var z=t.basis.z;var o=t.origin
  data[i]=x.x;data[i+1]=y.x;data[i+2]=z.x;data[i+3]=o.x
  data[i+4]=x.y;data[i+5]=y.y;data[i+6]=z.y;data[i+7]=o.y
  data[i+8]=x.z;data[i+9]=y.z;data[i+10]=z.z;data[i+11]=o.z
  if extra!=null:
   var c=extra[n]
   data[i+12]=c.r;data[i+13]=c.g;data[i+14]=c.b;data[i+15]=c.a
  i+=w
 return data
var pen=1 # render layer given to everything created now
var cube=BoxMesh.new()
var clock=0.0
var rng=RandomNumberGenerator.new()
var eye=Camera3D.new()
var weather=0
var tod=0
var region=0
var speed=0.0
var s=370.0
var off=2.0
var heading=0.0
var trailer_yaw=0.0
var steer=0.0
var rpm=620.0
var gear=1
var throttle=0.0
var wet=0.0
var engine=true
var beam=false
var blinker=0
var shake=true
var pilot=false
var slow=false
var photo=false
var clean=false
var wiper=true
var crash=false
var crashed=-1.0
var wall_s=7480.
var destination=-1.0
var cruise=0.
var mode=1
var model=0
var cargo=0
var paint=0
var rims=1
var density=2
var options=[true,false,true,true]
var tr=Node3D.new()
var semi=Node3D.new()
var cam_yaw=0.
var cam_pitch=0.
var zoom=1.
var keys={}
var lights=false
var tunnel=0.0
var audio
var test=""
var ui
var locations=[370,6350,12420,18360,24340,1720,8400,7160]
var towns=["Hochgrat","Westfeld","Lindenau","Kai 7","Storvik"]
var colors=["234d68","812d25","d1d6db","294e43","e19728","252935","e9e3da"]
var finish=30000.
func v(x,y,z)->Vector3:return Vector3(x,y,z)
func rr(a,b):return rng.randf_range(a,b)
func choose(a):return a[rng.randi()%a.size()]
func node(parent,pos=Z):
 var g=Node3D.new()
 parent.add_child(g)
 g.position=pos
 return g
func mat(c,metal=0.,rough=.72,tex="",scale=0.,glow=0.):
 if c is Material:return c
 var id=str(c,"/",metal,"/",rough,"/",tex,"/",scale,"/",glow)
 if id in mats:return mats[id]
 if threaded:return on_main(mat.bind(c,metal,rough,tex,scale,glow))
 var m=StandardMaterial3D.new()
 mats[id]=m
 m.albedo_color=Color(c)
 m.metallic=metal
 m.roughness=rough
 if tex!="":
  m.albedo_texture=load("res://maps/"+tex+".jpg")
  m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
  if scale>0:
   m.uv1_triplanar=true
   m.uv1_scale=O*scale
 if glow>0:
  m.emission_enabled=true
  m.emission=Color(c)
  m.emission_energy_multiplier=glow
 return m
func lit(c,g=1.):return mat(c,.05,.35,"",0.,g)
func begin(g):
 batch_root=g
 batches={}
func seal():
 for b in batches.values():
  var f=Field.new()
  f.mesh=b[0]
  f.count=b[2].size()
  f.buffer=transforms(b[2])
  var a=spawn("multi")
  a.multimesh=f if threaded else solid(f)
  a.material_override=b[1]
  a.layers=pen
  batch_root.add_child(a)
 batch_root=null
 batches={}
func put(g,mesh,c,p=Z,b=Basis.IDENTITY):
 var m=mat(c)
 if batch_root==g:
  var id=Vector2i(mesh.get_instance_id(),m.get_instance_id())
  if not batches.has(id):batches[id]=[mesh,m,[]]
  batches[id][2].append(Transform3D(b,p))
  return
 var a=spawn("mesh")
 a.mesh=mesh
 a.material_override=m
 a.layers=pen
 g.add_child(a)
 a.transform=Transform3D(b,p)
 return a
func box(g,c,p,d,rot=Z):
 return put(g,cube,c,p,(rot if rot is Basis else Basis.from_euler(rot))*Basis.from_scale(d))
func cyl_shape(n,t):
 var k=str(n,"c",t)
 if not shapes.has(k):
  if threaded:return on_main(cyl_shape.bind(n,t))
  var sh=CylinderMesh.new()
  sh.radial_segments=n
  sh.rings=0
  sh.height=1
  sh.bottom_radius=1
  sh.top_radius=t
  shapes[k]=sh
 return shapes[k]
func cyl(g,c,p,r,h,rot=Z,n=20,t=1.):
 return put(g,cyl_shape(n,t),c,p,(rot if rot is Basis else Basis.from_euler(rot))*Basis.from_scale(v(r,h,r)))
func rod(g,c,a,b,r,n=10):
 var dir=(b-a).normalized()
 return cyl(g,c,(a+b)*.5,r,a.distance_to(b),Basis(Quaternion(UP,dir)),n)
func oval_shape():
 if not shapes.has("o"):
  if threaded:return on_main(oval_shape)
  var sh=SphereMesh.new()
  sh.radial_segments=24
  sh.rings=12
  shapes.o=sh
 return shapes.o
func oval(g,c,p,r,rot=Z):
 return put(g,oval_shape(),c,p,Basis.from_euler(rot)*Basis.from_scale(r*2))
func tor_shape(r,t,n):
 var k=str("t",r,"_",t,n)
 if not shapes.has(k):
  if threaded:return on_main(tor_shape.bind(r,t,n))
  var a=TorusMesh.new()
  a.inner_radius=r-t
  a.outer_radius=r+t
  a.ring_segments=14
  a.rings=n
  shapes[k]=a
 return shapes[k]
func tor(g,c,p,r,t,rot=Z,n=48):
 return put(g,tor_shape(r,t,n),c,p,Basis.from_euler(rot))
func soft_shape(d,r):
 var id=str(d,"s",r)
 if not shapes.has(id):
  if threaded:return on_main(soft_shape.bind(d,r))
  r=min(r,d[d.min_axis_index()]*.49)
  var st=SurfaceTool.new()
  st.begin(Mesh.PRIMITIVE_TRIANGLES)
  for axis in 3:
   var e=O*0.
   e[axis]=1.
   var a=e.abs()
   var u=v(a.z,a.x,a.y)
   var w=e.cross(u)
   for side in sides:
    for j in 7:
     for i in 7:
      for step in [0,2,3,0,3,1]:
       var uv=Vector2(i+(step%2),j+(step>>1))
       var q=e*d*.5*side
       for ax in 2:
        var vec=u*side if ax==0 else w
        var full=vec.abs().dot(d)*.5
        var t=uv[ax]
        q+=vec*((-full+r*min(t/3.,1.)) if t<=3 else (full-r*(7-t)/3.))
       var m=d*.5-O*r
       var core=q.clamp(-m,m)
       var normal=(q-core).normalized()
       st.set_normal(normal)
       st.set_uv(Vector2(.5+q.dot(u)*side/d.dot(u),.5-q.dot(w)/d.dot(w)))
       st.add_vertex(core+normal*r)
  st.index()
  shapes[id]=st.commit()
 return shapes[id]
func soft(g,c,p,d,r=.04,rot=Z):
 return put(g,soft_shape(d,r),c,p,Basis.from_euler(rot))
func label(g,txt,p,h,c="ffffff",angle=0.):
 var a=spawn("label")
 a.text=txt
 a.font_size=96
 a.modulate=Color(c)
 a.outline_size=0
 a.pixel_size=h/96.
 a.position=p
 a.rotation.y=angle
 a.double_sided=false
 a.alpha_cut=Label3D.ALPHA_CUT_DISCARD
 a.alpha_scissor_threshold=.45
 a.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
 a.layers=pen
 g.add_child(a)
 return a
func spot(g,p,c,power,reach):
 var a=spawn("spot")
 a.position=p
 a.light_color=Color(c)
 a.light_energy=power
 a.spot_range=reach
 a.spot_angle=32
 a.light_cull_mask=0xFFFFB # cab interior has its own layer
 g.add_child(a)
 return a
func meshdata(vertices,uvs,idx,normals=null):
 var arr=[]
 arr.resize(Mesh.ARRAY_MAX)
 arr[Mesh.ARRAY_VERTEX]=PackedVector3Array(vertices)
 arr[Mesh.ARRAY_TEX_UV]=PackedVector2Array(uvs)
 arr[Mesh.ARRAY_INDEX]=PackedInt32Array(idx)
 if normals!=null:arr[Mesh.ARRAY_NORMAL]=PackedVector3Array(normals)
 if threaded:
  var q=Shape.new()
  q.arrays=arr
  q.raw=normals==null
  return q
 var mesh=ArrayMesh.new()
 mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
 if normals==null:
  var st=SurfaceTool.new()
  st.create_from(mesh,0)
  st.generate_normals()
  mesh=st.commit()
 return mesh
func solid_mesh(arr):
 var q=Shape.new()
 q.arrays=arr
 return q if threaded else solid(q)
func custom(file,params):
 if threaded:return on_main(custom.bind(file,params))
 var m=ShaderMaterial.new()
 m.shader=load("res://"+file+".gdshader")
 for k in params:m.set_shader_parameter(k,params[k])
 return m
