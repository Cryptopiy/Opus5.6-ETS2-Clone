extends Node3D
# Осколки, пыль, пар, искры, следы и лужи аварии. Узел стоит в точке отсчёта расчёта (дорога у барьера, оси мира).
# Всё движется по времени сцены, которое приходит в tick, поэтому замедление и пауза работают сами.
const G=preload("res://geo.gd")
const U=Vector3.UP
const MARKS=900
var debris=[]                 # [материал, время по группам]
var smoke
var smoke_mat
var clock=[-1.,-1.,-1.,-1.]   # группы осколков: 0 передок, 1 левое стекло, 2 правое стекло, 3 груз и бетон
var puff=[-1.,-1.,-1.,-1.]    # группы дыма: 0 пыль удара, 1 шины и скрежет, 2 пар, 3 струя
var origin=[Vector3.ZERO,Vector3.ZERO,Vector3.ZERO,Vector3.ZERO]
var drift=[Vector3.ZERO,Vector3.ZERO,Vector3.ZERO,Vector3.ZERO]
var spread=[Vector4.ZERO,Vector4.ZERO,Vector4.ZERO,Vector4.ZERO]
var porigin=[Vector3.ZERO,Vector3.ZERO,Vector3.ZERO,Vector3.ZERO]
var extent=[Vector3.ONE,Vector3.ONE,Vector3.ONE,Vector3.ONE]
var wind=[Vector3.ZERO,Vector3.ZERO,Vector3.ZERO,Vector3.ZERO]
var body=[Vector4.ZERO,Vector4.ZERO,Vector4.ZERO,Vector4.ZERO]
var lift=[Vector4.ZERO,Vector4.ZERO,Vector4.ZERO,Vector4.ZERO]
var tone=[Color.WHITE,Color.WHITE,Color.WHITE,Color.WHITE]
var sparks=[]
var mark_mat
var marks
var mark_n=0
var trail={}
var pools=[]
var dirty=true
func setup(paint:Color):
 var gr=load("res://data/tr_grime.png")
 var rng=RandomNumberGenerator.new()
 rng.seed=91
 var g=G.new()
 # крошка закалённого стекла, плоские обломки, бетонный щебень
 g.b(Vector3.ZERO,Vector3(1,.62,.8),"ffffff","",Vector3.ZERO)
 var cube=g.mesh()
 var chip=shape(g,7,.10,rng)
 var stone=shape(g,8,.75,rng)
 var glass=["8fa6a2","a9bcb8","7c9490"]
 var cols=[]
 for i in 1500:cols.append(Color(glass[i%3]))
 debris.append(cloud(cube,cols,func(i):
  var grp=[0,0,1,2][i%4]
  return [rng.randf_range(.005,.013),grp,Vector3(rng.randf_range(-1.05,1.05),rng.randf_range(-.35,.55),rng.randf_range(-.1,.1)) if grp==0 else Vector3(rng.randf_range(-.05,.05),rng.randf_range(-.35,.45),rng.randf_range(-.5,.5)),rng.randf_range(0.,.06)],{"gloss":.05,"glint":.9},rng))
 cols=[]
 for i in 320:cols.append([Color("17191b"),paint,Color("23272a"),paint.lightened(.1),Color("c9d3d6"),Color("17191b"),Color("b5651d") if i%24==6 else Color("8a8f90"),Color("4b5053")][i%8])
 debris.append(cloud(chip,cols,func(i):return [rng.randf_range(.018,.075)*(1.7 if i%11==0 else 1.)*(.5 if i%8==6 else 1.),0,Vector3(rng.randf_range(-1.1,1.1),rng.randf_range(-1.1,.3),rng.randf_range(-.15,.15)),rng.randf_range(0.,.10)],{"gloss":.28,"glint":.15},rng))
 cols=[]
 for i in 240:cols.append(Color(["b9b4a8","a8a398","c4bfb2","8f8b82"][i%4],.2))
 debris.append(cloud(stone,cols,func(i):return [pow(rng.randf(),2.2)*.075+.010,3,Vector3(rng.randf_range(-1.2,1.2),rng.randf_range(-.4,.5),rng.randf_range(-.1,.2)),rng.randf_range(0.,.08)],{"gloss":.9},rng))
 # дым
 smoke_mat=G.shader("wreck_smoke",{"grime":gr})
 var q=QuadMesh.new()
 q.size=Vector2(2,2)
 q.material=smoke_mat
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.use_custom_data=true
 mm.mesh=q
 mm.instance_count=286
 for i in 286:
  mm.set_instance_transform(i,Transform3D.IDENTITY)
  var grp=0 if i<84 else (1 if i<132 else (2 if i<186 else 3))
  var n=[84,48,54,100][grp]
  var k=[i,i-84,i-132,i-186][grp]
  mm.set_instance_custom_data(i,Color(rng.randf(),float(k)/n*([.35,1.,1.,1.][grp]),grp,rng.randf_range(.45,1.1)*[1.,.8,.62,.15][grp]))
 smoke=MultiMeshInstance3D.new()
 smoke.multimesh=mm
 smoke.custom_aabb=AABB(Vector3(-40,-5,-40),Vector3(80,30,80))
 smoke.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 add_child(smoke)
 # следы
 mark_mat=G.shader("wreck_mark",{"grime":gr})
 var h=g.part(mark_mat)
 for e in [Vector2(0,0),Vector2(1,0),Vector2(1,1),Vector2(0,1)]:h.v(Vector3(e.x-.5,0,e.y-.5),U,e,Color.WHITE)
 h.face(3,2,1,0)
 mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.use_colors=true
 mm.mesh=g.mesh()
 mm.instance_count=MARKS
 mm.visible_instance_count=0
 marks=MultiMeshInstance3D.new()
 marks.multimesh=mm
 marks.custom_aabb=smoke.custom_aabb
 marks.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 add_child(marks)
 # лужи
 var pm=PlaneMesh.new()
 pm.size=Vector2(2,2)
 var spill=G.shader("wreck_spill",{"grime":gr,"tar":G.tx("tarmac")})
 for i in 5:
  var n=G.put(self,pm)
  n.material_override=spill
  n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  n.hide()
  pools.append({"node":n,"t":-1.,"size":1.,"time":6.})
 for i in 2:sparks.append(spray())
 reset()
func shape(g,n,thick,rng):
 # неправильный обломок: многоугольник с толщиной или комок
 var h=g.part("")
 var pts=[]
 for i in n:
  var a=TAU*i/n
  pts.append(Vector3(cos(a),0,sin(a))*rng.randf_range(.45,1.))
 for s in [1.,-1.]:
  var top=U*thick*s*.5
  for i in n:
   var a=pts[i]*(1. if thick<.3 else .82)+top*(.8 if i%2 else 1.1)
   var b=pts[(i+1)%n]*(1. if thick<.3 else .82)+top*(1.1 if i%2 else .8)
   var c=top*1.2
   var nn=(b-c).cross(a-c).normalized()*(1. if s>0. else -1.)
   var k=h.pt.size()
   for v in ([c,b,a] if s>0. else [c,a,b]):h.v(v,nn*(1. if nn.y*s>0. else -1.),Vector2.ZERO,Color.WHITE)
   h.ix.append_array(PackedInt32Array([k,k+2,k+1]))
 for i in n:
  var a=pts[i]
  var b=pts[(i+1)%n]
  var k=h.pt.size()
  var nn=(a+b).normalized()
  for v in [a-U*thick*.5,b-U*thick*.5,b+U*thick*.5,a+U*thick*.5]:h.v(v,nn,Vector2.ZERO,Color.WHITE)
  h.face(k,k+1,k+2,k+3)
 return g.mesh()
func cloud(mesh,cols,place:Callable,params,rng):
 var m=G.shader("wreck_debris",params)
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.use_colors=true
 mm.use_custom_data=true
 mm.mesh=mesh
 mm.instance_count=cols.size()
 for i in cols.size():
  var q=place.call(i)
  var b=Basis(U,rng.randf()*TAU).scaled(Vector3.ONE*q[0]*Vector3(1.,1.,rng.randf_range(.55,1.)))
  mm.set_instance_transform(i,Transform3D(b,q[2]))
  mm.set_instance_color(i,cols[i])
  mm.set_instance_custom_data(i,Color(rng.randf(),q[3],q[1],rng.randf_range(.5,1.35)))
 var n=MultiMeshInstance3D.new()
 n.multimesh=mm
 n.material_override=m
 n.custom_aabb=AABB(Vector3(-40,-5,-40),Vector3(80,30,80))
 n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 add_child(n)
 return [m,n]
func spray():
 # искры: вытянутые вдоль полёта, гаснут, отскакивают от дороги
 var n=GPUParticles3D.new()
 n.amount=260
 n.lifetime=.85
 n.local_coords=false
 n.emitting=false
 n.fixed_fps=0
 n.interpolate=false
 n.visibility_aabb=AABB(Vector3(-25,-5,-25),Vector3(50,20,50))
 n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 n.transform_align=GPUParticles3D.TRANSFORM_ALIGN_Z_BILLBOARD_Y_TO_VELOCITY
 var m=ParticleProcessMaterial.new()
 m.emission_shape=ParticleProcessMaterial.EMISSION_SHAPE_BOX
 m.emission_box_extents=Vector3(.35,.10,.35)
 m.spread=38.
 m.initial_velocity_min=2.
 m.initial_velocity_max=11.
 m.gravity=Vector3(0,-9.8,0)
 m.damping_min=.2
 m.damping_max=1.6
 m.scale_min=.4
 m.scale_max=1.2
 m.lifetime_randomness=.6
 m.collision_mode=ParticleProcessMaterial.COLLISION_RIGID
 m.collision_bounce=.35
 m.collision_friction=.2
 var gr=Gradient.new()
 gr.colors=PackedColorArray([Color(1,.95,.8,1),Color(1,.55,.16,1),Color(.8,.14,.02,0)])
 gr.offsets=PackedFloat32Array([0.,.45,1.])
 var t=GradientTexture1D.new()
 t.gradient=gr
 m.color_ramp=t
 n.process_material=m
 var q=QuadMesh.new()
 q.size=Vector2(.010,.17)
 var mat=StandardMaterial3D.new()
 mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
 mat.vertex_color_use_as_albedo=true
 mat.albedo_color=Color(5.5,3.1,1.3,1.)
 mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
 mat.blend_mode=BaseMaterial3D.BLEND_MODE_ADD
 mat.cull_mode=BaseMaterial3D.CULL_DISABLED
 q.material=mat
 n.draw_pass_1=q
 add_child(n)
 return n
func reset():
 for i in 4:
  clock[i]=-1.
  puff[i]=-1.
 mark_n=0
 trail.clear()
 marks.multimesh.visible_instance_count=0
 for p in pools:
  p.t=-1.
  p.node.hide()
 for n in sparks:
  n.emitting=false
  n.restart()
  n.emitting=false
 dirty=true
 push()
func burst(i,pos,vel,out,up,share,amount):
 # облако осколков группы i
 if clock[i]>=0.:return
 clock[i]=0.
 origin[i]=pos
 drift[i]=vel
 spread[i]=Vector4(out,up,share,amount)
 dirty=true
func cloudy(i,pos,box,blow,alpha,life,grow,loop,up,drag,wide,fall,color):
 # облако дыма группы i
 puff[i]=0.
 porigin[i]=pos
 extent[i]=box
 wind[i]=blow
 body[i]=Vector4(alpha,life,grow,float(loop))
 lift[i]=Vector4(up,drag,wide,fall)
 tone[i]=color
 dirty=true
func spark(i,pos,dir,force):
 var n=sparks[i]
 n.position=pos
 n.process_material.direction=dir
 n.process_material.initial_velocity_max=4.+force*.6
 n.amount_ratio=clampf(force*.05,.12,1.)
 n.emitting=true
func hush(i):sparks[i].emitting=false
func skid(key,pos,dir,width,dark,metal=false):
 # отрезок следа от прошлой точки до новой
 var last=trail.get(key)
 if last==null or last.distance_to(pos)>1.2:
  trail[key]=pos
  return
 var d=pos-last
 d.y=0.
 var l=d.length()
 if l<.16:return
 trail[key]=pos
 var z=d/l
 # поперечник пятна зависит от угла колеса к движению
 var across=absf(z.cross(dir).y)
 var w=lerpf(width,width*1.9,across)
 var i=mark_n%MARKS
 mark_n+=1
 var mid=(pos+last)*.5
 marks.multimesh.set_instance_transform(i,Transform3D(Basis(U.cross(z)*w,U,z*(l+.05)),Vector3(mid.x,.024+.0012*(i%5),mid.z)))
 marks.multimesh.set_instance_color(i,Color(0,1. if metal else 0.,fposmod(key*.37,1.),dark))
 marks.multimesh.visible_instance_count=mini(MARKS,mark_n)
func lift_trail(key):trail.erase(key)
func spill(i,pos,size,time,color,lean=Vector2.ZERO):
 var p=pools[i]
 if p.t>=0.:return
 p.t=0.
 p.size=size
 p.time=time
 p.node.position=Vector3(pos.x,.018+.0012*i,pos.z)
 p.node.scale=Vector3(size,1.,size)
 p.node.set_instance_shader_parameter("fluid",color)
 p.node.set_instance_shader_parameter("lean",Vector3(lean.x,i*.37+pos.x*.1,lean.y))
 p.node.set_instance_shader_parameter("grow",0.)
 p.node.show()
func tick(dt,real):
 for i in 4:
  if clock[i]>=0.:clock[i]+=dt
  if puff[i]>=0.:puff[i]+=dt
 var sc=clampf(dt/maxf(real,1e-4),0.,1.)
 for n in sparks:n.speed_scale=sc
 for p in pools:
  if p.t<0.:continue
  p.t+=dt
  p.node.set_instance_shader_parameter("grow",1.-exp(-p.t*2.2/p.time))
 push()
func push():
 var base=global_position if is_inside_tree() else Vector3.ZERO
 var turn=global_basis if is_inside_tree() else Basis.IDENTITY
 for d in debris:
  var m=d[0]
  m.set_shader_parameter("base",base)
  m.set_shader_parameter("frame",turn)
  m.set_shader_parameter("clock",clock)
  if dirty:
   m.set_shader_parameter("origin",origin)
   m.set_shader_parameter("drift",drift)
   m.set_shader_parameter("spread",spread)
  d[1].visible=clock.max()>=0.
 smoke_mat.set_shader_parameter("base",base)
 smoke_mat.set_shader_parameter("frame",turn)
 smoke_mat.set_shader_parameter("clock",puff)
 smoke_mat.set_shader_parameter("origin",porigin)
 smoke.visible=puff.max()>=0.
 if dirty:
  for q in [["extent",extent],["wind",wind],["body",body],["lift",lift],["tone",tone]]:smoke_mat.set_shader_parameter(q[0],q[1])
 dirty=false
