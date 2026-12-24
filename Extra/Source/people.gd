extends Node3D
const G=preload("res://geo.gd")
# Люди: сетки и движения собраны заранее (tools/people_*.py, tools/people_pack.gd), здесь только расстановка и проигрывание.
# place(parent,pos,yaw,who,act), stroll(node,clk,seed), walk(node,distance), pair, roadwork, police, seated_driver, steer, figure, climate
# who: 0 мужчина в куртке, 1 женщина в пальто, 2 старик, 3 старушка, 4 подросток, 5 девушка, 6 дорожник, 7 полицейский, 8 фермер,
#      9 дорожник в жилете, 10 полицейская, 11 портовый рабочий, 12 полный мужчина, 13 высокий бородач. who+14*n: те же люди в другой одежде
# act: walk idle talk listen phone sit wave radio guard. Лицом к -Z
const DIR="res://data/people/"
const COUNT=14
const WALK=["walk","walk_f","walk_old","walk_old","walk_t","walk_f","walk","walk","walk2","walk2","walk_f","walk","walk2","walk"]
const REST=["idle","idle_f","idle_old","idle_old","idle_t","idle_f","idle","idle2","idle2","idle","idle_f","idle2","idle","idle2"]
const DYES=[["26364d","2c3038"],["6b2f2c","3f4652"],["41513f","4a4237"],["8a7a5e","23272e"],["4a5560","3a3f4d"],["7d4a2b","2f3a4a"]]
const VILLAGE=[0,1,2,3,12,5,13,4,8]
const FAR=92.
static var lock=Mutex.new()
static var store={}
static var clips
static var mats=[]
static var props={}
static var sky=[0.,0.]
var who=0
var act="idle"
var sk
var pl
var clip=""
var scale_k=1.
var stride=1.
var last=INF
var debt=0.
var rate=1.
var tick=0
var speed=0.
var wait=0.
var clock=0.
var driven=false
static func setup():
 G.grab(lock)
 if clips==null:
  clips=load(DIR+"clips.res")
  var m=StandardMaterial3D.new()
  m.albedo_color=Color(.018,.019,.022)
  m.roughness=.28
  props["dark"]=m
  m=StandardMaterial3D.new()
  m.albedo_color=Color(.9,.10,.03)
  m.roughness=.3
  m.emission_enabled=true
  m.emission=Color(1.,.13,.02)
  m.emission_energy_multiplier=1.6
  props["wand"]=m
 lock.unlock()
static func asset(i):
 # сетка, привязка, суставы. Общие для всех копий
 setup()
 G.grab(lock)
 if not store.has(i):
  var mesh=load(DIR+"p%02d.res"%i)
  var j=mesh.get_meta("joints")
  var skin=Skin.new()
  for b in j.size():skin.add_bind(b,Transform3D(Basis(),-j[b]))
  var tex=load(DIR+"p%02d.png"%i)
  var rel=load(DIR+"p%02d_n.png"%i)
  for s in mesh.get_surface_count():
   var m=ShaderMaterial.new()
   var hair=mesh.surface_get_name(s)=="hair"
   m.shader=load("res://people_hair.gdshader" if hair else "res://people.gdshader")
   m.set_shader_parameter("paint",tex)
   m.set_shader_parameter("relief",rel)
   if not hair:
    m.set_shader_parameter("weave",load(DIR+"weave.png"))
    m.set_shader_parameter("snow",sky[1])
   m.set_shader_parameter("wet",sky[0])
   mesh.surface_set_material(s,m)
   mats.append(m)
  store[i]=[mesh,skin,j]
 var r=store[i]
 lock.unlock()
 return r
static func climate(wet,snow,_wind=0.,_glow=0.):
 if absf(sky[0]-wet)+absf(sky[1]-snow)<.004:return
 sky=[wet,snow]
 for m in mats:
  m.set_shader_parameter("wet",wet)
  m.set_shader_parameter("snow",snow)
static func place(parent,pos,yaw,person,what="idle"):
 var n=load("res://people.gd").new()
 n.build(int(person),what)
 n.position=pos
 n.rotation=Vector3(0,yaw,0)
 parent.add_child(n)
 return n
static func villager(i):
 # житель по порядковому номеру: сперва все разные, дальше те же люди в другой одежде
 i=absi(int(i))
 return VILLAGE[i%VILLAGE.size()]+COUNT*(i/VILLAGE.size()%6)
static func warm():
 # заранее прочитать всех с диска, можно в фоновом потоке
 for i in COUNT:asset(i)
static func pair(parent,pos,yaw,a,b,gap=.86):
 # двое разговаривают лицом друг к другу, чуть вполоборота
 var x=Basis(Vector3.UP,yaw)
 var r=[]
 for k in 2:
  var s=1.-2.*k
  r.append(place(parent,pos+x*Vector3(0,0,s*gap*.5),yaw+k*PI+s*.0-.26,[a,b][k],["talk","listen"][k]))
 return r
static func roadwork(parent,pos,yaw,kind=0):
 # 0 машет жезлом, 1 говорит по рации, 2 стоит, 3 двое разговаривают
 if kind==3:return pair(parent,pos,yaw,6,9)[0]
 return place(parent,pos,yaw,[6,9,6][kind],["wave","radio","guard"][kind])
static func police(parent,pos,yaw,what="radio",woman=false):
 return place(parent,pos,yaw,10 if woman else 7,what)
static func seated_driver(parent,at,person=0):
 # at: центр руля в координатах родителя, -Z вперёд
 var n=load("res://people.gd").new()
 n.build(int(person),"steer")
 var k=n.scale_k
 n.transform=at*Transform3D(Basis(),Vector3(0,-(clips.get_meta("hips")+.36)*k-n.sk.position.y,.47*k))
 parent.add_child(n)
 n.steer(0.)
 return n
func steer(angle,clk=0.):
 # угол поворота руля, рад. Кисти едут за ободом, голова чуть живёт
 pl.seek(clampf(1.+angle/(PI*.5),0.,2.),true)
 var h=sk.find_bone("head")
 sk.set_bone_pose_rotation(h,sk.get_bone_pose_rotation(h)*Quaternion.from_euler(Vector3(.025*sin(clk*.61),.10*sin(clk*.23)+.05*sin(clk*.71)+angle*.12,0)))
static func stroll(n,clk,seed_v,span=26.):
 # прогулка туда и обратно: Vector2(смещение вдоль дороги от точки, разворот). Ноги идут ровно с путём
 var v=n.pace()
 var stop=3.+2.5*fposmod(seed_v*.37,1.)
 var leg=span/v
 var t=fposmod(clk+fposmod(seed_v*7.31,97.),2.*(leg+stop))
 var back=t>=leg+stop
 if back:t-=leg+stop
 # разгон и торможение по 0.7 с
 var e=.7
 var u=clampf(t,0.,leg)
 var q=minf(u,e)-e*.5*(1.-pow(1.-minf(u,e)/e,2.)) if u<e else u-e*.5
 if u<e:q=u*u/(2.*e)
 if u>leg-e:q=leg-e-(leg-u)*(leg-u)/(2.*e)
 var f=clampf(q/(leg-e),0.,1.)
 # поворот в конце, шагами на месте
 var w=smoothstep(leg+stop-1.9,leg+stop-.35,t)
 var way=(f if not back else 1.-f)*span-span*.5
 n.walk(way*(1. if not back else -1.)+(float(back))*span*2.+w*.62,clk)
 return Vector2(way,(PI if back else 0.)+PI*w)
func pace():return stride*30./maxf(1.,clips.get_animation(WALK[who%COUNT]).length*30.)*rate
func build(person,what):
 who=person%COUNT
 act=what
 var a=asset(who)
 var rng=RandomNumberGenerator.new()
 rng.seed=hash([person,what])
 rate=rng.randf_range(.94,1.06)*(.80 if who in [2,3] else 1.)
 sk=Skeleton3D.new()
 sk.name="Sk"
 var names=clips.get_meta("bones")
 var par=clips.get_meta("parents")
 var j=a[2]
 for b in names.size():
  sk.add_bone(names[b])
  if par[b]>=0:sk.set_bone_parent(b,par[b])
  var o=Transform3D(Basis(),j[b]-(j[par[b]] if par[b]>=0 else Vector3.ZERO))
  sk.set_bone_rest(b,o)
  sk.set_bone_pose_position(b,o.origin)
 # шаг масштабируется длиной ноги, остаток высоты даёт сдвиг: стопы ложатся на землю и не ползут
 var r=clips.get_meta("joints")
 var l=[names.find("legL"),names.find("shinL"),names.find("footL")]
 scale_k=(j[l[0]].distance_to(j[l[1]])+j[l[1]].distance_to(j[l[2]]))/(r[l[0]].distance_to(r[l[1]])+r[l[1]].distance_to(r[l[2]]))
 sk.motion_scale=scale_k
 sk.position.y=j[l[2]].y-scale_k*r[l[2]].y+scale_k*(r[l[0]].y-r[0].y)-(j[l[0]].y-j[0].y)
 add_child(sk)
 var m=MeshInstance3D.new()
 m.name="Body"
 m.mesh=a[0]
 m.skin=a[1]
 sk.add_child(m)
 m.skeleton=NodePath("..")
 m.visibility_range_end=FAR
 m.visibility_range_end_margin=4.
 if person>=COUNT and not who in [6,7,9,10,11]:
  var d=DYES[(person/COUNT*5+who)%DYES.size()]
  m.set_instance_shader_parameter("dye1",Color(d[0],.82))
  m.set_instance_shader_parameter("dye2",Color(d[1],.75))
 pl=AnimationPlayer.new()
 pl.name="Pl"
 pl.add_animation_library("",clips)
 pl.callback_mode_process=AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
 pl.playback_default_blend_time=.35
 add_child(pl)
 clip={"walk":WALK[who],"idle":REST[who],"listen":"talk2","talk":"talk","phone":"phone","sit":"sit","wave":"wave","radio":"radio","guard":"guard","steer":"steer","car":"car"}.get(what,REST[who])
 stride=clips.get_animation(WALK[who]).get_meta("stride")*scale_k
 pl.current_animation=clip
 pl.seek(rng.randf()*clips.get_animation(clip).length if clip!="steer" else 1.,true)
 driven=clip=="steer" or clip=="car"
 if what=="phone":hold("handR",[[BoxMesh,Vector3(.008,.069,.140),Vector3(-.016,-.088,.036),"dark",.55]])
 if what=="radio":hold("handL",[[BoxMesh,Vector3(.034,.058,.125),Vector3(.036,-.092,-.03),"dark"],[CylinderMesh,Vector3(.0045,.085,0),Vector3(.036,-.075,-.133),"dark"]])
 if what=="wave":hold("handR",[[CylinderMesh,Vector3(.017,.15,0),Vector3(-.042,-.088,-.02),"dark"],[CylinderMesh,Vector3(.021,.36,0),Vector3(-.042,-.088,-.27),"wand"]])
func hold(bone,list):
 # предмет в кисти: коробка или стержень вдоль -Z кости
 var at=BoneAttachment3D.new()
 sk.add_child(at)
 at.bone_name=bone
 for q in list:
  var m=MeshInstance3D.new()
  if q[0]==BoxMesh:
   m.mesh=BoxMesh.new()
   m.mesh.size=q[1]
   if q.size()>4:m.rotation.x=q[4]
  else:
   m.mesh=CylinderMesh.new()
   m.mesh.top_radius=q[1].x*.85
   m.mesh.bottom_radius=q[1].x
   m.mesh.height=q[1].y
   m.mesh.radial_segments=10
   m.mesh.rings=0
   m.rotation.x=-PI*.5
  m.material_override=props[q[3]]
  m.position=q[2]*scale_k
  m.visibility_range_end=60.
  at.add_child(m)
func walk(distance,clk=0.):
 # фаза шага ведётся пройденным путём, поэтому подошва не скользит
 var d=distance-last
 if last==INF or absf(d)>1.5:d=0.
 last=distance
 driven=true
 debt+=absf(d)
 # время игры, а не кадра: при замедлении и паузе ноги идут вместе с миром
 var dt=clampf(clk-clock,0.,.1) if clk>0. else (get_process_delta_time() if is_inside_tree() else .016)
 clock=clk
 if dt<=0.:return
 speed=lerpf(speed,absf(d)/maxf(dt,.001),minf(1.,dt*9.))
 var go=speed>.12
 var want=WALK[who] if go else REST[who]
 if pl.current_animation!=want:pl.play(want,.28 if go else .4)
 wait+=dt
 if not due():return
 pl.advance(debt/stride*clips.get_animation(want).length if go else wait*rate)
 debt=0.
 wait=0.
func step(dt):
 wait+=dt
 if not due():return
 pl.advance(wait*rate)
 wait=0.
func due():
 # вдали и за спиной кости считаются реже, дальше видимости не считаются
 var c=get_viewport().get_camera_3d() if is_inside_tree() else null
 if c==null:return true
 var v=global_position-c.global_position
 var d=v.length()
 if d>FAR+6.:
  debt=0.
  wait=0.
  return false
 tick+=1
 var every=1 if d<22. else (2 if d<45. else 3)
 if d>12. and v.dot(-c.global_basis.z)<0.:every*=3
 return (tick+who)%every==0
func _process(dt):
 if not driven:step(dt)
static func figure(person,what="car",time=0.):
 # неподвижная упрощённая фигура (до 1.7 тыс. треугольников) одной сеткой: водители машин потока. Начало у таза, -Z вперёд
 var a=asset(int(person)%COUNT)
 var an=clips.get_animation(what)
 var par=clips.get_meta("parents")
 var names=clips.get_meta("bones")
 var j=a[2]
 var k=j[0].y/clips.get_meta("hips")
 var g=[]
 var bone=[]
 for b in names.size():
  var q=an.rotation_track_interpolate(an.find_track(NodePath("Sk:"+names[b]),Animation.TYPE_ROTATION_3D),time)
  if par[b]<0:g.append(Transform3D(Basis(q),Vector3.ZERO))
  else:g.append(g[par[b]]*Transform3D(Basis(q),j[b]-j[par[b]]))
 for b in names.size():bone.append(g[b]*Transform3D(Basis(),-j[b]))
 var out=ArrayMesh.new()
 var low=a[0].get_meta("low")
 for s in a[0].get_surface_count():
  var ar=a[0].surface_get_arrays(s)
  var mp={}
  var r=[]
  r.resize(Mesh.ARRAY_MAX)
  var P=PackedVector3Array()
  var N=PackedVector3Array()
  var T=PackedFloat32Array()
  var UV=PackedVector2Array()
  var C=PackedColorArray()
  var I=PackedInt32Array()
  for i in low[s]:
   if not mp.has(i):
    mp[i]=P.size()
    var p=Vector3.ZERO
    var n=Vector3.ZERO
    var t=Vector3.ZERO
    var t0=Vector3(ar[Mesh.ARRAY_TANGENT][i*4],ar[Mesh.ARRAY_TANGENT][i*4+1],ar[Mesh.ARRAY_TANGENT][i*4+2])
    for e in 4:
     var w=ar[Mesh.ARRAY_WEIGHTS][i*4+e]
     if w>0.:
      var m=bone[ar[Mesh.ARRAY_BONES][i*4+e]]
      p+=m*ar[Mesh.ARRAY_VERTEX][i]*w
      n+=m.basis*ar[Mesh.ARRAY_NORMAL][i]*w
      t+=m.basis*t0*w
    P.append(p)
    N.append(n.normalized())
    t=t.normalized()
    T.append_array(PackedFloat32Array([t.x,t.y,t.z,ar[Mesh.ARRAY_TANGENT][i*4+3]]))
    UV.append(ar[Mesh.ARRAY_TEX_UV][i])
    C.append(ar[Mesh.ARRAY_COLOR][i])
   I.append(mp[i])
  r[Mesh.ARRAY_VERTEX]=P
  r[Mesh.ARRAY_NORMAL]=N
  r[Mesh.ARRAY_TANGENT]=T
  r[Mesh.ARRAY_TEX_UV]=UV
  r[Mesh.ARRAY_COLOR]=C
  r[Mesh.ARRAY_INDEX]=I
  out.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,r)
  out.surface_set_material(s,a[0].surface_get_material(s))
 return out
static func demo(i):
 # 0..13 люди по одному в деле, 20 все в ряд, 21 шесть фаз шага, 22 занятия, 23 водитель за рулём, 24 разговор и работы
 var n=Node3D.new()
 if i<COUNT:place(n,Vector3.ZERO,.3,i,["walk","walk","walk","sit","idle","phone","wave","radio","idle","radio","guard","idle","talk","idle"][i])
 elif i==20:
  for k in COUNT:place(n,Vector3((k-6.5)*.85,0,.35*(k%2)),.15*sin(k*2.),k,"idle" if k%3 else "walk")
 elif i==21:
  for k in 6:
   var p=place(n,Vector3((k-2.5)*1.25,0,0),PI*.5,0,"walk")
   p.driven=true
   p.pl.seek(k/6.*clips.get_animation(p.clip).length,true)
 elif i==22:
  var a=["talk","listen","phone","sit","wave","radio","guard"]
  for k in 7:place(n,Vector3((k-3)*1.15,0,0),0.,[12,1,5,3,6,9,7][k],a[k])
 elif i==23:
  var m=MeshInstance3D.new()
  m.mesh=TorusMesh.new()
  m.mesh.inner_radius=.20
  m.mesh.outer_radius=.232
  n.add_child(m)
  var w=Transform3D(Basis(Vector3.RIGHT,PI*.5-deg_to_rad(42.)),Vector3(0,1.4,0))
  m.transform=w
  seated_driver(n,Transform3D(Basis(),Vector3(0,1.4,0)),12)
 else:
  pair(n,Vector3(-1.4,0,0),PI*.5,0,1)
  roadwork(n,Vector3(.4,0,0),.2,0)
  police(n,Vector3(1.6,0,0),-.2)
 return n
