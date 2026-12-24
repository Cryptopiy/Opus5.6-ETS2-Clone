extends Node3D
# Авария: запускает расчёт wreck_sim.gd в фоновом потоке, показывает его кадры на модели машины,
# пишет карту смятия для шейдеров, выбрасывает детали и груз, управляет эффектами wreck_fx.gd.
const G=preload("res://geo.gd")
const K=preload("res://tr_kit.gd")
const R=preload("res://road.gd")
const Sim=preload("res://wreck_sim.gd")
const FX=preload("res://wreck_fx.gd")
const U=Vector3.UP
const FRONT=-5.08
const EYE=Vector3(-.61,2.77,-3.695)
const ANGLES=["Лоб","Лоб, 40% ширины","Косой 30°","Касательный 12°"]
const MASS={"bumper":62.,"lampL":9.,"lampR":9.,"grille":16.,"hood":34.,"cornerL":7.,"cornerR":7.,"mirrorL":14.,"mirrorR":14.,"door":78.,"doorR":78.,"rail":40.,"ladder":22.,"tubeL":45.,"tubeR":45.,"fireL":18.,"fireR":18.}
var app
var wall                      # узел барьера
var wall_mat
var plan={"c":Vector2.ZERO,"a":0.}
var live=false
var time=0.
var jolt=Vector3.ZERO         # толчок головы водителя
var scrape=0.
var pieces=[]                 # оторванные узлы
var report={}
var sim
var thread
var field                     # точка отсчёта расчёта: дорога у барьера, оси мира
var fx
var shift0=0.                 # время расчёта в момент касания
var blend=Vector3.ZERO        # расхождение прогноза и настоящего места машины, гаснет за 0,2 с
var ticks=0
var frame_dt=0.
var seen=-1
var spin0=0.
var hubs=[]                   # узлы колёс в порядке расчёта
var buf=PackedFloat32Array()
var gone={}                   # деталь -> [узел, номер тела, смятие в момент отрыва]
var rest_at={}                # родные места переставленных узлов
var strap_t=[-1.,-1.,-1.]
var broke=[false,false,false]
var thump=[]
var steam=false
var wet_at=-1.
var hits=[Vector4.ZERO,Vector4.ZERO,Vector4.ZERO,Vector4.ZERO]
# накопленные вмятины обычной поездки
var hurt=PackedFloat32Array()
var sides=[PackedFloat32Array(),PackedFloat32Array()]
var mini
func setup(game):
 app=game
 field=G.group(self)
 fx=FX.new()
 field.add_child(fx)
 fx.setup(Color("2f4a63"))
 build_wall()
 for q in [[.62,-4.],[1.5,-15.]]:
  var p=AudioStreamPlayer.new()
  p.stream=load("res://sound/impact.wav")
  p.bus="Nordspur"
  p.pitch_scale=q[0]
  p.volume_db=q[1]
  add_child(p)
  thump.append(p)
 fresh()
func fresh():
 hurt.resize(39)
 hurt.fill(0.)
 for k in 2:
  sides[k].resize(64)
  sides[k].fill(0.)
func build_wall():
 # пять литых блоков с фаской; грани частые, чтобы сколы были настоящей формой
 wall_mat=G.shader("wreck_wall",{"conc":G.tx("concrete"),"conc_n":G.tx("port_slab_n"),"grime":load("res://data/tr_grime.png")})
 wall=G.group(self)
 var g=G.new()
 var h=g.part(wall_mat)
 var prof=[Vector2(.62,0),Vector2(.62,.22),Vector2(.50,.34),Vector2(.42,1.18),Vector2(.36,1.26),Vector2(-.36,1.26),Vector2(-.42,1.18),Vector2(-.50,.34),Vector2(-.62,.22),Vector2(-.62,0)]
 var line=[]
 for i in prof.size()-1:
  var n=maxi(1,ceili(prof[i].distance_to(prof[i+1])/.045))
  var d=(prof[i+1]-prof[i]).normalized()
  for j in n+1:line.append([prof[i].lerp(prof[i+1],float(j)/n),Vector2(d.y,-d.x),j==0])
 for seg in 5:
  var x0=-5.2+seg*2.08+.010
  var x1=x0+2.060
  var k=h.pt.size()
  var m=line.size()
  for i in 45:
   for q in line:h.v(Vector3(lerpf(x0,x1,i/44.),q[0].y,q[0].x),Vector3(0,q[1].y,q[1].x),Vector2.ZERO,Color.WHITE)
  for i in 44:
   for j in range(1,m):
    if line[j][2]:continue
    var a=k+i*m+j
    h.face(a-1,a-1+m,a+m,a)
  for e in 2:
   var x=x1 if e else x0
   var nn=Vector3(1. if e else -1.,0,0)
   for i in 4:
    var p=prof[i]
    var q=prof[i+1]
    var b=h.pt.size()
    for v in [Vector3(x,p.y,p.x),Vector3(x,p.y,-p.x),Vector3(x,q.y,-q.x),Vector3(x,q.y,q.x)]:h.v(v,nn,Vector2.ZERO,Color.WHITE)
    if e:h.face(b,b+1,b+2,b+3)
    else:h.face(b+1,b,b+3,b+2)
 g.done(wall)
 wall.hide()
 # бетонные куски у подножия: вылетают из пролома и ложатся у стенки
 var rng=RandomNumberGenerator.new()
 rng.seed=17
 var m=StandardMaterial3D.new()
 m.albedo_texture=G.tx("concrete")
 m.albedo_color=Color(1.22,1.28,1.40)
 m.roughness=.95
 m.uv1_triplanar=true
 m.uv1_scale=Vector3.ONE*2.3
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.mesh=fx.shape(G.new(),7,.80,rng)
 mm.instance_count=RUBBLE
 rubble=MultiMeshInstance3D.new()
 rubble.multimesh=mm
 rubble.material_override=m
 rubble.custom_aabb=AABB(Vector3(-9,-1,-6),Vector3(18,5,12))
 wall.add_child(rubble)
 for i in RUBBLE:
  var far=i%5<3
  var a=rng.randfn(0.,.62)
  var z=(.66+pow(rng.randf(),2.)*(1.5 if far else .5))*(-1. if far else 1.)
  lumps.append({"x":a,"z":z,"y":rng.randf_range(.55,1.2),"size":.022+.135*pow(rng.randf(),2.4),"t":rng.randf_range(.03,.13),"rot":Vector3(rng.randf()*TAU,rng.randf()*TAU,rng.randf()*TAU),"spin":rng.randf_range(-9.,9.),"flat":Vector3(rng.randf_range(.8,1.2),rng.randf_range(.55,1.),rng.randf_range(.7,1.2))})
 rubble.hide()
const RUBBLE=130
var rubble
var lumps=[]
var push=Vector3.ZERO         # насколько машина сдвинула блоки, в координатах полигона
var push_x=0.
var push_max=0.
func shift_wall():
 # блоки не вкопаны: средний едет вместе с тягачом, соседние тянутся за ним и разворачиваются
 var p=push_max*smoothstep(0.,.30,time)
 push=Basis(U,plan.a)*Vector3(0,0,-p)
 var list=[]
 for b in 5:
  var cx=-4.16+2.08*b
  var e=[0.,0.]
  for k in 2:e[k]=p*clampf(1.-maxf(0.,absf(cx+[-1.03,1.03][k]-push_x)-1.15)/2.3,0.,1.)
  var mid=(e[0]+e[1])*.5
  list.append(Vector4(mid,(e[1]-e[0])/2.06+mid*.10*sin(b*2.1+1.),mid*.20,mid*.12*sin(b*3.3+.6)))
 wall_mat.set_shader_parameter("shove",list)
 if time>1.6 and rubble_done:return
 var power=0.
 for i in 3:power=maxf(power,hits[i].w)
 var n=int(RUBBLE*clampf((power-.30)*1.5,0.,1.)) if power>.36 else 0
 rubble.visible=n>0 and time>.02
 rubble.multimesh.visible_instance_count=n
 for i in n:
  var q=lumps[i]
  var u=maxf(0.,time-q.t)
  var fall=sqrt(2.*q.y/9.81)
  var k=clampf(u/fall,0.,1.)
  var z0=signf(q.z)*.40
  var o=Vector3(clampf(push_x,-4.9,4.9)+q.x*lerpf(.7,1.15,k),q.y-4.905*minf(u,fall)*minf(u,fall)+q.size*.34,lerpf(z0,q.z,k)-p)
  var size=q.size*(1. if u>0. else .001)
  rubble.multimesh.set_instance_transform(i,Transform3D(Basis.from_euler(q.rot+Vector3(q.spin,0,q.spin*.6)*minf(u,fall))*Basis.from_scale(q.flat*size),o))
 rubble_done=time>1.6
var rubble_done=false
func still_wall():
 push=Vector3.ZERO
 push_max=0.
 rubble_done=false
 if rubble:rubble.hide()
 wall_mat.set_shader_parameter("shove",[Vector4.ZERO,Vector4.ZERO,Vector4.ZERO,Vector4.ZERO,Vector4.ZERO])
# ---- подготовка полигона
func arrange():
 var mode=app.cfg.get("angle",0)
 var on=app.cfg.mode==2
 wall.visible=on
 var s=R.HIT
 plan.a=[0.,0.,.5236,-1.361][mode]
 var c=R.at(s,R.lane(s)+[0.,5.45,0.,1.0][mode])
 plan.c=Vector2(c.x,c.z)
 wall.position=c
 wall.rotation=Vector3(0,plan.a,0)
 field.transform=Transform3D(Basis.IDENTITY,Vector3(R.x(s),R.h(s),-s))
 for i in 4:hits[i]=Vector4.ZERO
 wall_mat.set_shader_parameter("hits",hits)
 still_wall()
 if app.car==null:return
 wall_mat.set_shader_parameter("smear",app.car.paint)
 app.car.stow(on)
 # первый кадр с осколками не должен ждать сборки шейдеров: показываем их один раз под дорогой
 if on:warm()
func warm():
 for d in fx.debris:d[1].show()
 fx.smoke.show()
func reaches():
 # касается ли передок барьера; заодно за полсекунды до касания запускает расчёт, чтобы он ушёл вперёд показа
 var h=app.heading
 var o=app.car.rig.position
 var f=Vector2(-sin(h),-cos(h))
 var r=Vector2(cos(h),-sin(h))
 var n=Vector2(sin(plan.a),cos(plan.a))
 var t=Vector2(n.y,-n.x)
 var go=maxf(.1,app.speed)
 var soon=9.
 for k in 27:
  # 13 точек передка и по 7 точек на бортах
  var p=Vector2(o.x,o.z)+(f*5.08+r*(-1.2+k*.2) if k<13 else f*(4.4-(k-13)/2*.9)+r*(-1.24 if k%2 else 1.24))
  var w=(p-plan.c).dot(n)-.45
  var vn=-f.dot(n)*go
  if w<=0. and w>-.95:
   if absf((p-plan.c).dot(t))<=5.2:return true
  if vn>.05 and w>0.:
   var q=w/vn
   if q<soon and absf((p+f*go*q-plan.c).dot(t))<=5.2:soon=q
 if sim==null and app.speed>1.5 and soon<.55:launch()
 return false
func launch():
 stop()
 var car=app.car
 var o=car.rig.position-field.position
 var parts=[]
 var src=[preload("res://tractor.gd").get_set(car.type).parts,preload("res://trailer.gd").get_set(car.trailer).parts]
 for i in 2:
  for name in src[i]:
   parts.append({"name":name,"pivot":src[i][name][1],"keys":src[i][name][2],"mass":MASS.get(name,12.),"zone":3 if i else (2 if name in ["bumper","lampL","lampR"] else 1)})
 var strip=func(list):
  var out=[]
  for e in list:
   var d=e.duplicate()
   for k in ["node","mesh"]:d.erase(k)
   d["bit"]=-1
   out.append(d)
  return out
 sim=Sim.new()
 sim.setup({"trailer":car.trailer,"truck":car.type,"kmh":app.speed*3.6,"angle":app.cfg.get("angle",0),"speed":app.speed,"heading":app.heading,"trail_yaw":app.trail_yaw,"pos":o,"wall_c":plan.c-Vector2(field.position.x,field.position.z),"wall_a":plan.a,"grip":1.-app.sky.wet*.28-app.sky.snow*.55,"parts":parts,"items":strip.call(car.goods),"loose":strip.call(car.loose),"planks":strip.call(car.planks)})
 thread=Thread.new()
 thread.start(sim.run)
func stop():
 if thread:
  sim.quit=true
  thread.wait_to_finish()
 thread=null
 sim=null
func _exit_tree():stop()
func begin(kmh):
 if sim==null:launch()
 live=true
 time=0.
 seen=-1
 # расчёт уже впереди; если его не успели начать заранее, ждём только до касания
 var limit=Time.get_ticks_msec()+120
 while sim.hitt<0. and not sim.over and Time.get_ticks_msec()<limit:OS.delay_usec(200)
 shift0=maxf(0.,sim.hitt)
 var car=app.car
 spin0=car.angle
 yaw0=app.heading
 car.frozen=true
 hubs.clear()
 # порядок расчёта: левые передние, задние, три оси прицепа, затем правые
 for k in 2:
  for i in 5:hubs.append(car.wheels[i*2+k])
 var here=car.rig.position-field.position
 car.position=field.position
 var f=frame(shift0)
 blend=here-Vector3(f[0],f[1],f[2])
 if blend.length()>.6:blend=Vector3.ZERO
 K.wreck_on(1)
 var side_=wall.transform.affine_inverse()*(field.transform*(here+Basis(U,app.heading)*Vector3(0,0,FRONT)))
 push_x=clampf(side_.x,-5.1,5.1)
 push_max=.36*pow(clampf(kmh/90.,.2,1.1),1.45)*[1.,.85,.75,0.][app.cfg.get("angle",0)]
 rubble_done=false
 car.bag.visible=kmh>25
 report={"kmh":kmh,"angle":app.cfg.get("angle",0)}
 var paint=car.paint
 var chips=fx.debris[1][1].multimesh
 for i in chips.instance_count:
  if i%4==1 or i%8==3:chips.set_instance_color(i,paint.darkened(.12*(i%3)))
 strike(clampf(kmh/90.,.2,1.15),f)
 show_frame(f)
func strike(k,f):
 # облако удара: стекло, пластик, бетонная крошка, пыль, искры
 var q=Quaternion(f[3],f[4],f[5],f[6])
 var fwd=q*Vector3.FORWARD
 var hit=sim.contact if sim.contact!=Vector3.ZERO else Vector3(f[0],f[1],f[2])+q*Vector3(0,.8,FRONT)
 var nose=Vector3(f[0],f[1],f[2])+q*Vector3(0,1.55,FRONT-.05)
 var mode=app.cfg.get("angle",0)
 if mode==1:nose+=q*Vector3(.6,0,0)
 if mode==3:nose+=q*Vector3(1.0,-.3,.4)
 var v=fwd*app.speed
 var damp=1.-app.sky.wet*.75
 var part=1. if mode<3 else .30
 fx.burst(0,nose,v,4.6*k,5.2*k,.55,clampf(k*part,.1,1.))
 fx.burst(3,Vector3(hit.x,.75,hit.z),v,5.2*k,5.6*k,.30,clampf(k*.95*part,.1,1.))
 var n=Vector3(sin(plan.a),0,cos(plan.a))
 fx.cloudy(0,Vector3(hit.x,.7,hit.z)+n*.3,Vector3(1.3,.5,.4)*maxf(.45,part),v*.20+n*1.2*k,(.17+.20*k)*damp*maxf(.5,part),1.3+1.2*k,2.8,false,1.5*k,1.5,3.2*k,0.,Color("a39d90").lerp(Color("c9ccd0"),app.sky.snow))
 fx.spark(0,hit+n*.05,(n+U*.6).normalized(),app.speed)
func frame(t)->PackedFloat32Array:
 # кадр записи на момент t с плавным переходом между соседними
 var x=t/Sim.REC
 var i=int(x)
 sim.guard.lock()
 var n=sim.frames.size()
 sim.guard.unlock()
 var limit=Time.get_ticks_msec()+6
 while i+1>=n and not sim.over and Time.get_ticks_msec()<limit:
  OS.delay_usec(300)
  sim.guard.lock()
  n=sim.frames.size()
  sim.guard.unlock()
 if i+1>=n and not sim.over:shift0-=(i+2-n)*Sim.REC*.5  # расчёт не успел: чуть притормаживаем показ
 sim.guard.lock()
 var a=sim.frames[mini(i,n-1)]
 var b=sim.frames[mini(i+1,n-1)]
 sim.guard.unlock()
 var k=x-i
 if i+1>=n or k<.002:return b if i+1>=n else a
 var o=b.duplicate()
 for j in mini(a.size(),b.size()):o[j]=lerpf(a[j],b[j],k)
 # режимы и флаги не усредняются, повороты берутся по короткой дуге
 for w in 10:
  var j=Sim.I_WHEEL+w*9
  o[j+5]=a[j+5]+wrapf(b[j+5]-a[j+5],-PI,PI)*k
  o[j+7]=b[j+7]
 for j in range(Sim.I_PART,Sim.I_HEAVY,2):o[j]=b[j]
 for j in range(Sim.I_HEAVY,Sim.I_BITS,8):
  o[j]=b[j]
  if b[j]>.5:
   if a[j]<.5:
    for e in range(1,8):o[j+e]=b[j+e]
   else:turn(o,a,b,j+4,k)
 turn(o,a,b,3,k)
 turn(o,a,b,10,k)
 for j in range(Sim.I_BITS,b.size(),8):
  if j>=a.size():continue
  o[j+7]=b[j+7]
  turn(o,a,b,j+3,k)
 return o
static func turn(o,a,b,j,k):
 var p=Quaternion(a[j],a[j+1],a[j+2],a[j+3])
 var q=Quaternion(b[j],b[j+1],b[j+2],b[j+3])
 if p.length_squared()<.5 or q.length_squared()<.5:return
 p=p.normalized().slerp(q.normalized(),k)
 o[j]=p.x
 o[j+1]=p.y
 o[j+2]=p.z
 o[j+3]=p.w
static func pose(f,j)->Transform3D:
 var q=Quaternion(f[j+3],f[j+4],f[j+5],f[j+6])
 return Transform3D(Basis(q.normalized()) if q.length_squared()>.5 else Basis.IDENTITY,Vector3(f[j],f[j+1],f[j+2]))
# ---- шаг показа
func step(dt):
 if not live or sim==null:return
 var now=Engine.get_process_frames()
 if seen==now:return
 # main дробит кадр на части, а запись достаточно показать один раз
 time+=frame_dt if seen>=0 else dt
 seen=now
 show_frame(frame(shift0+time))
 effects()
var last_f=PackedFloat32Array()
func show_frame(f):
 last_f=f
 var car=app.car
 shift_wall()
 var fade=blend*(1.-smoothstep(0.,.2,time))
 var rig=pose(f,0)
 var box=pose(f,7)
 rig.origin+=fade+push
 box.origin+=fade+push
 car.rig.transform=rig
 car.box.transform=box
 var cr=f.slice(Sim.I_CRUSH,Sim.I_CRUSH+26)
 var head=Sim.head_tf(f[14],f[15],f[16])
 car.head.transform=head
 wall_mat.set_shader_parameter("to_head",car.head.global_transform.affine_inverse())
 fx.smoke_mat.set_shader_parameter("to_head",car.head.global_transform.affine_inverse())
 jolt=Vector3(f[22],f[23],f[24])
 # глаза водителя не оказываются в бетоне и в асфальте, как бы низко ни легла кабина
 var tf=rig*head
 var eye=tf*(EYE+jolt)
 var w=Transform3D(Basis(U,plan.a),Vector3(plan.c.x-field.position.x,0,plan.c.y-field.position.z)+push).affine_inverse()*eye
 var low=.45
 if absf(w.x)<5.4 and absf(w.z)<1.15:low=1.26+.42
 if eye.y<low:jolt+=tf.basis.inverse()*Vector3(0,low-eye.y,0)
 scrape=maxf(scrape,f[26])
 # колёса
 for i in 10:
  var j=Sim.I_WHEEL+i*9
  var m=hubs[i][0]
  var k=hubs[i][1]
  var hub=m.get_parent()
  if f[j+7]>.5:
   if not gone.has(hub):drop_wheel(i,hub)
   continue
  var o=hub.get_meta("rest",hub.position)
  hub.position=o+Vector3(0,f[j],f[j+1])
  hub.basis=Basis(Vector3.BACK,f[j+3])*Basis(U,(PI if k<0. else 0.)-f[j+2])
  var a=(spin0-f[j+5])*k
  m.basis=Basis(Vector3.RIGHT,a)*Basis.from_scale(Vector3(1.,1.-f[j+8],1.+f[j+8]*.5))
  if f[j+4]>.001:m.set_instance_shader_parameter("slack",Vector2(f[j+4]*(.125 if i%5==0 else .10),a))
 # детали кузова
 var c_now=PackedFloat32Array(cr)
 for i in sim.parts.size():
  var e=sim.parts[i]
  var mode=f[Sim.I_PART+i*2]
  if absf(mode)<.5:continue
  var n=car.parts[e.name]
  if absf(mode)<2.:
   n.transform=Sim.swing(e.name,e.pivot,f[Sim.I_PART+i*2+1],signf(mode),c_now)
   continue
  if not gone.has(n):free_part(n,e,c_now)
  place(n,f,gone[n][1])
  unstick(n)
  var was=gone[n][2]
  if was>0.:n.set_instance_shader_parameter("held",clampf(was/maxf(was,Sim.deep(c_now,clampf(e.pivot.x,-1.2,1.2))),0.,1.))
 # подушка: хлопок за 45 мс, потом газ уходит и полотно обвисает на руль
 car.bag.scale=Vector3.ONE*maxf(.05,smoothstep(0.,.045,time))
 car.bag.set_instance_shader_parameter("air",1.-smoothstep(.20,2.3,time)*.94)
 cargo(f,box)
 paint_map(f,cr,head)
 if f[19]>.01:car.cracks.show()
 for i in 2:
  if Sim.deep(cr,[-1.,1.][i])>.17 and not car.broken[i]:
   car.broken[i]=true
   car.parts[["lampL","lampR"][i]].set_instance_shader_parameter("dead",1.)
 # координаты игры следуют за тягачом
 app.s=clamp(-(field.position.z+rig.origin.z),4.,R.FINISH)
 app.side=rig.origin.x
 var z=rig.basis.z
 app.heading=atan2(z.x,z.z)
 app.trail_yaw=atan2(box.basis.z.x,box.basis.z.z)
 app.speed=speed_of(f)
 var worst=0.
 for v in cr:worst=maxf(worst,v)
 # в сильно смятой кабине водителя не показываем: панели прошли бы сквозь него
 if worst>.9 or f[17]>.35:
  car.driver.hide()
 # руль и подушка отъезжают вместе с торпедо, полотно остаётся висеть на ободе
 var grip_=Vector3(-.61,2.40,-4.19)
 var moved=Sim.squash(cr,grip_)-grip_
 car.helm.position=grip_+moved
 car.column.position=moved
 car.bag.position=Vector3(-.61,2.42,-4.02)+moved
 car.helm.visible=worst<1.9 and f[17]<.55
 car.column.visible=car.helm.visible
 var scar=0.
 for i in 32:
  for e in [0,1,3]:scar=maxf(scar,f[Sim.I_SIDE+i*4+e])
 report.merge({"side":snapped(scar,.01),"crush":snapped(worst,.01),"crush_left":snapped(Sim.deep(cr,-1.2),.01),"crush_right":snapped(Sim.deep(cr,1.2),.01),"yaw":snapped(rad_to_deg(app.heading),.1),"fold":snapped(rad_to_deg(wrapf(app.heading-app.trail_yaw,-PI,PI)),.1),"roll":snapped(rad_to_deg(asin(clampf(rig.basis.x.y,-1.,1.))),.1),"trailer_roll":snapped(rad_to_deg(asin(clampf(box.basis.x.y,-1.,1.))),.1),"cab_tilt":snapped(rad_to_deg(f[14]),.1),"cargo":snapped(f[35],.01),"g":snapped(maxf(report.get("g",0.),f[25]/9.81),.1),"loose":pieces.size(),"v_end":snapped(app.speed*3.6,.1)},true)
var last_p=Vector3.ZERO
var last_t=0.
func steady(n):
 # опора камеры после удара: место узла, а курс и горизонт как в момент касания, чтобы вид не кувыркался с машиной
 var p=n.global_position
 return Transform3D(Basis(U,yaw0),Vector3(p.x,field.global_position.y,p.z))
var yaw0=0.
func speed_of(f):
 var p=Vector3(f[0],f[1],f[2])
 var v=(p-last_p).length()/maxf(.001,time-last_t) if time>last_t and last_t>0. else (app.speed if time<=0. else 0.)
 if time>last_t or time<=0.:
  last_p=p
  last_t=time
 return minf(v,45.)
func place(n,f,b):
 var j=Sim.I_BITS+b*8
 if j+7<f.size():
  n.transform=pose(f,j)
  n.position+=push
func unstick(n):
 # длинная деталь опирается на барьер концами, середина оказывалась внутри бетона: выводим её на ближнюю сторону и кладём
 var g=gone[n]
 if g[3].is_empty() or time<.10 or app.cfg.get("angle",0)==3:return
 var m=Transform3D(Basis(U,plan.a),Vector3(plan.c.x-field.position.x,0,plan.c.y-field.position.z)+push).affine_inverse()*n.transform
 var lo=Vector3.ONE*99.
 var hi=-lo
 for k in g[3]:
  var q=m*k
  lo=lo.min(q)
  hi=hi.max(q)
 var mid=(lo+hi)*.5
 var want=Vector3.ZERO
 if lo.z<-.36 and hi.z>.36 and mid.y<1.24 and absf(mid.x)<5.6:
  want=Vector3(0,-maxf(0.,lo.y-.01),(.72-lo.z) if mid.z>0. else (-.72-hi.z))
 g[4]=g[4].move_toward(want,frame_dt*5.)
 n.position+=Basis(U,plan.a)*g[4]
func move_to_field(n):
 if n.get_parent()!=field:
  n.get_parent().remove_child(n)
  field.add_child(n)
 if n is GeometryInstance3D:n.layers=4
func free_part(n,e,cr):
 move_to_field(n)
 n.set_instance_shader_parameter("zone",10.+n.get_meta("zone"))
 n.set_instance_shader_parameter("warp",e.warp)
 for q in n.find_children("*","GeometryInstance3D",true,false):
  q.layers=4
  q.set_instance_shader_parameter("zone",10.+n.get_meta("zone"))
  if q in app.car.blink[0] or q in app.car.blink[1]:q.transparency=1.
 # крайние точки смятой детали: по ним видно, не проткнула ли она бетон
 var pts=[]
 var c=PackedFloat32Array(cr)
 var now=Sim.deep(cr,clampf(e.pivot.x,-1.2,1.2))
 if e.zone<3 and live:
  for i in 26:c[i]*=clampf(e.deep/maxf(now,.01),0.,1.)
  for k in e.keys:pts.append(Sim.squash(c,k+e.pivot)-e.pivot)
 gone[n]=[n,e.bit,e.deep if e.zone<3 else 0.,pts,Vector3.ZERO]
 pieces.append(n)
func drop_wheel(i,hub):
 for w in sim.wheels:
  if w.bit>=0 and w.b==sim.A and (w.c.x<0.)==(i<5) and w.kind==0:
   move_to_field(hub)
   gone[hub]=[hub,w.bit,0.]
   pieces.append(hub)
   wheel_bits.append([hub,w.bit])
   var m=hubs[i][0]
   m.set_instance_shader_parameter("slack",Vector2.ZERO)
   m.basis=Basis(Vector3.RIGHT,m.basis.get_euler().x)
var wheel_bits=[]
# ---- груз
func cargo(f,box):
 var car=app.car
 for q in wheel_bits:place(q[0],f,q[1])
 match car.trailer:
  0:
   for i in car.goods.size():
    var d=car.goods[i]
    var j=Sim.I_PAL+(d.row*2+d.col)*3
    # стопка кренится сдвигом слоёв, а не падает плитой
    var x=f[j+2]
    d.node.transform=Transform3D(Basis(Vector3.RIGHT,Vector3(x*.30,1.-.10*absf(f[j+1]),-tan(f[j+1])),Vector3.BACK),d.pos+Vector3(x*.35,0,f[j]))
   for i in car.loose.size():
    var n=car.loose[i].node
    var on=f[Sim.I_BITS+i*8+7]>.5
    if on or n.get_parent()!=field:
     if n.get_parent()!=field:
      move_to_field(n)
      pieces.append(n)
    place(n,f,i)
  2:car.load_node.transform=Transform3D(Basis(U,.018*f[35])*Basis(Vector3.RIGHT,-.008*f[35]),Vector3(.03*f[35],0,f[35]))
  3:
   for i in car.goods.size():
    var d=car.goods[i]
    var j=Sim.I_HEAVY+i*8
    if d.tag=="sheet":
     var t=Sim.sheet_pose(d.pos.z,f[j+1],i)
     d.node.transform=Transform3D(t.basis,t.origin+d.pos)
    elif i<2:
     if f[j]>.5:
      var n=car.gear.node if i==1 and f[37]>.5 else d.node
      if n.get_parent()!=field:
       move_to_field(n)
       pieces.append(n)
      n.transform=pose(f,j+1)
      n.position+=push
      if n!=d.node:
       d.node.hide()
       n.show()
     else:d.node.position=d.pos+Vector3(0,0,f[j+1])
   if f[37]>.5:
    for i in car.planks.size():
     var n=car.planks[i].node
     var b=sim.planks[i].bit
     if b<0:continue
     if n.get_parent()!=field:
      move_to_field(n)
      n.show()
      pieces.append(n)
     place(n,f,b)
   for s in car.straps:
    if not broke[s.item]:continue
    var u=time-strap_t[s.item]
    s.node.hide()
    for i in 2:
     # оборванный конец раскручивается от груза к борту и повисает
     var h=s.ends[i]
     h.show()
     h.rotation.z=(1. if i else -1.)*2.3*exp(-u*7.)*cos(u*11.)-asin(clampf(box.basis.x.y,-1.,1.))*smoothstep(.2,1.2,u)
# ---- карта смятия
func put(x,y,a,b,c,d):
 var o=(y*32+x)*4
 buf[o]=a
 buf[o+1]=b
 buf[o+2]=c
 buf[o+3]=d
func paint_map(f,cr,head):
 var car=app.car
 if buf.size()!=32*12*4:buf.resize(32*12*4)
 buf.fill(0.)
 for i in 13:put(i,0,cr[i],cr[13+i],f[Sim.I_CRUSH+26+i],0.)
 for k in 2:
  for i in 16:
   var j=Sim.I_SIDE+k*64+i*4
   put(i,1+k,f[j],f[j+1],f[j+2],f[j+3])
  for i in 24:
   var j=Sim.I_BOX+k*96+i*4
   put(i,4+k,f[j],f[j+1],0.,f[j+3])
 var low=[1.3,1.6,1.2,1.2][car.trailer]
 put(0,3,f[17],f[18],low,[3.8,3.4,4.0,2.6][car.trailer])
 put(1,3,f[16]*.8,.02*minf(1.,cr[19]),0.,0.)
 put(2,3,0.,0.,f[19],smoothstep(.55,1.45,(cr[13]+cr[19]+cr[25])/3.))
 put(3,3,f[20],f[21],0.,0.)
 var bulge=f[36]
 put(0,6,(bulge if car.trailer==0 else (f[34] if car.trailer==1 else 0.)),.08,[2.55,2.45,0.,0.][car.trailer],car.trailer)
 put(1,6,f[31],f[32],f[33],0.)
 put(2,6,f[30],0.,0.,0.)
 put(3,6,bulge*.62 if car.trailer==2 else 0.,.05,.55,0.)
 # матрицы «узел -> барьер»
 var inv=Transform3D(Basis(U,plan.a),Vector3(plan.c.x-field.position.x,0,plan.c.y-field.position.z)+push).affine_inverse()
 var rig=inv*car.rig.transform
 var box=inv*car.box.transform
 var list=[rig*head,rig,box,box*car.load_node.transform]
 for i in 4:
  var m=list[i]
  for r in 3:put(i*3+r,7,m.basis.x[r],m.basis.y[r],m.basis.z[r],m.origin[r])
 put(0,8,5.2,1.26,1.,0.)
 put(1,8,time,0.,0.,0.)
 for i in 4:
  var j=Sim.I_RIP+i*4
  put(i,9,f[j],f[j+1],f[j+2],f[j+3])
 K.wreck_send(buf)
# ---- эффекты по ходу записи
func effects():
 var car=app.car
 var f=last_f
 sim.guard.lock()
 var list=sim.events.slice(ticks)
 sim.guard.unlock()
 for e in list:
  if e[0]>shift0+time:break
  event(e)
  ticks+=1
 var rig=car.rig.transform
 var fwd=-rig.basis.z
 for i in 2:
  if f[20+i]>.2 and fx.clock[1+i]<0.:
   var k=i*2.-1.
   fx.burst(1+i,rig*car.head.transform*Vector3(k*1.22,2.45,-4.05),fwd*app.speed+rig.basis.x*k*1.6,1.7,1.5,.75,1.)
 # скрежет: искры у точки контакта, пыль
 if f[26]>2.2 and time>.05:
  var c=Vector3(f[27],f[28],f[29])+push
  fx.spark(1,c+U*.03,(rig.basis.z*.8+U*.45).normalized(),f[26])
 else:fx.hush(1)
 if time>.10:fx.hush(0)
 # следы колёс
 for i in 10:
  var j=Sim.I_WHEEL+i*9
  var slip=f[j+6]
  var hub=hubs[i][0].get_parent()
  if slip>1.6 and f[j+7]<.5:
   var p=(car.rig if i%5<2 else car.box).transform*hub.position
   var heading=(car.rig if i%5<2 else car.box).basis.z
   var dark=clampf(.30+slip*.045,0.,.85)
   if i%5==1:
    for e in [-.17,.17]:fx.skid(i*2+(1 if e>0. else 0),p+(car.rig.basis.x*e),heading,.26,dark)
   else:fx.skid(i*2,p,heading,.30 if i%5==0 else .36,dark,f[j+4]>.95 and i%5==0 and f[j+1]>.5)
  else:
   fx.lift_trail(i*2)
   fx.lift_trail(i*2+1)
 var c0=(f[Sim.I_CRUSH+13]+f[Sim.I_CRUSH+19]+f[Sim.I_CRUSH+25])/3.
 var deep=maxf(maxf(f[Sim.I_CRUSH+13],f[Sim.I_CRUSH+25]),f[Sim.I_CRUSH+19])
 var core=rig*Vector3(.0,1.05,FRONT-.05+maxf(0.,c0))
 # пар из радиатора и лужи под ним
 if time>.30 and deep>.28 and not steam:
  steam=true
  fx.cloudy(2,core,Vector3(.95,.25,.15),Vector3(.35,0,.25),.24+.16*minf(1.,deep),2.3,2.6,true,1.6,.55,.35,0.,Color("dfe4e6"))
 if steam:
  fx.porigin[2]=core
  fx.dirty=true
  if time>11.:fx.body[2].x=lerpf(fx.body[2].x,0.,.01)
 if app.speed<1.2 and time>.5 and deep>.28 and wet_at<0.:
  wet_at=time
  var p=Vector3(core.x,0,core.z)
  fx.spill(0,p+rig.basis.z*.5,.7+.8*minf(1.4,deep),7.,Color(.030,.060,.040,.80),Vector2(.4,.3))
  if deep>.9:fx.spill(1,p+rig.basis*Vector3(.35,0,1.2),.55+.35*deep,10.,Color(.012,.010,.008,.94),Vector2(-.3,.2))
  if report.side>.24 or deep>1.55:fx.spill(2,rig*Vector3(-.9 if report.crush_left>report.crush_right else .9,0,-1.4),1.5,12.,Color(.075,.060,.030,.62),Vector2(-.5,.4))
 if car.trailer==1 and time>.25 and (f[31]>.035 or f[34]>.12):
  var o=car.box.transform*Vector3(-.96,1.92,1.75)
  var out_=-car.box.basis.x
  if fx.puff[3]<0.:fx.cloudy(3,o,Vector3(.02,.03,.02),Vector3.ZERO,.50,.66,1.1,true,.35,.25,.22,9.81,Color("b9c2c4"))
  fx.porigin[3]=o
  fx.wind[3]=out_*3.6*exp(-maxf(0.,time-3.)*.10)+U*.3
  fx.dirty=true
  if app.speed<1.5:fx.spill(3,o+out_*2.1,4.4,11.,Color(.030,.034,.033,.90),Vector2(-.6,.3))
 scar_wall(f)
func scar_wall(f):
 var inv=wall.transform.affine_inverse()*field.transform
 for i in 3:
  var c=f[Sim.I_CRUSH+[2,6,10][i]]
  if c<.04:continue
  var p=inv*(app.car.rig.transform*Vector3([-.8,0.,.8][i],.75,FRONT+c))
  if hits[i].w==0. or time<.2:hits[i]=Vector4(p.x,clampf(p.y,.3,1.1),.34+.16*minf(1.6,c),clampf(.35+c*.55,0.,1.))
 # скольжение вдоль грани оставляет длинную полосу
 if f[26]>2. and f[28]<1.3:
  var p=inv*Vector3(f[27],f[28],f[29])
  if absf(p.z)<.75 and absf(p.x)<5.3:
   var h=hits[3]
   if h.w==0.:hits[3]=Vector4(p.x,.75,.3,.55)
   else:
    var lo=minf(h.x-h.z*.6,p.x)
    var hi=maxf(h.x+h.z*.6,p.x)
    hits[3]=Vector4((lo+hi)*.5,.75,maxf(.3,(hi-lo)*.5/.6),.62)
 wall_mat.set_shader_parameter("hits",hits)
func event(e):
 match e[1]:
  "loose":
   if app.car.trailer==3:
    var i=mini(2,e[3])
    if not broke[i]:
     broke[i]=true
     strap_t[i]=e[0]-shift0
  "slam":
   thump[0].volume_db=-3.
   thump[0].play()
   fx.cloudy(1,app.car.box.transform*Vector3(0,1.6,-1.3),Vector3(1.1,.9,.3),Vector3.ZERO,.22,2.2,2.2,false,.5,1.2,1.4,0.,Color("a8a196"))
  "crate":
   thump[1].play()
   fx.cloudy(1,e[2],Vector3(1.,.8,1.),Vector3.ZERO,.24,1.8,2.,false,.7,1.4,1.6,0.,Color("a58e6c"))
  "tyre":
   if fx.puff[1]<0.:fx.cloudy(1,e[2]+U*.35,Vector3(.6,.3,.6),Vector3.ZERO,.16,1.7,3.2,false,1.,1.3,2.0,0.,Color("77787a"))
  "part":
   if time>.35:thump[1].play()
func clear():
 stop()
 wall_mat.set_shader_parameter("to_head",Transform3D(Basis(),Vector3(0,1e4,0)))
 fx.smoke_mat.set_shader_parameter("to_head",Transform3D(Basis(),Vector3(0,1e4,0)))
 still_wall()
 live=false
 time=0.
 last_t=0.
 ticks=0
 seen=-1
 jolt=Vector3.ZERO
 scrape=0.
 steam=false
 wet_at=-1.
 gone.clear()
 wheel_bits.clear()
 strap_t=[-1.,-1.,-1.]
 broke=[false,false,false]
 drop()
 fx.reset()
 clear_dents()
func drop():
 for n in pieces:
  if is_instance_valid(n) and n.get_parent():
   n.get_parent().remove_child(n)
   n.queue_free()
 pieces.clear()
 mini=null
func clear_dents():
 gone.clear()
 drop()
 fresh()
 K.wreck_on(0)
# ---- столкновения в обычной поездке
func energy_crush(e):return min(1.5,pow(max(0.,e)/2.3e6,.58))
func local_map():
 # вмятины поездки: передок и борта, без барьера
 if buf.size()!=32*12*4:buf.resize(32*12*4)
 buf.fill(0.)
 for i in 13:put(i,0,hurt[i],hurt[13+i],hurt[26+i],0.)
 for k in 2:
  for i in 16:put(i,1+k,sides[k][i*4],sides[k][i*4+1],sides[k][i*4+2],sides[k][i*4+3])
 var c=PackedFloat32Array(hurt.slice(0,26))
 var big=0.
 for v in c:big=maxf(big,v)
 var g=clampf((big-.34)*1.7,0.,1.)
 put(2,3,0.,0.,g,smoothstep(.9,1.6,big))
 put(3,3,float(Sim.deep(c,-1.)>.7),float(Sim.deep(c,1.)>.7),0.,0.)
 put(0,6,0.,0.,0.,app.car.trailer)
 K.wreck_send(buf)
 K.wreck_on(1)
 if g>0.:app.car.cracks.show()
func bump(f,rel,head_on):
 # f: запись машины потока; обмен импульсом, вмятины, развал потока
 var car=app.car
 var heavy=f.rear>4.
 var m=21000. if heavy else 1500.
 var own=8200.+7200.+[16000.,23000.,21500.,19500.][app.cfg.trailer]
 var me=m*own/(m+own)
 var c=energy_crush(.5*me*rel*rel)
 app.speed=max(-1.,app.speed-rel*m/(m+own)*1.12)
 app.collision_cooldown=1.
 app.sound.fx("impact" if rel>4. else "shift")
 if rel<1.6:return
 var d=f.get("d",0.)-app.side
 app.trail_rate+=clamp(-d*.05*rel*m/own,-.3,.3)
 app.heading+=clamp(-d*.012*rel*m/own,-.12,.12)
 var along=(app.speed if not head_on else app.speed*.4-4.)+rel*(.10 if heavy else .22)
 f.wreck={"v":Vector2(along,signf(d if abs(d)>.05 else 1.)*rel*(.05 if heavy else .16)),"spin":signf(d if abs(d)>.05 else 1.)*rel*(.012 if heavy else .10),"t":0.,"yaw":0.,"d":f.get("d",0.)}
 # вмятина на той машине в её координатах: встречной бьём в нос, попутной в корму
 var Cars=preload("res://cars.gd")
 var lx=clampf(d if head_on else -d,-.85,.85)
 var deep=clampf((rel-1.)*(.016 if heavy else .032),.05,.80)
 Cars.damage(f.node,Vector3(lx,.95 if heavy else .62,f.get("front",-f.rear) if head_on else f.rear),Vector3(-lx*.12,.02,deep if head_on else -deep),clampf(rel*.05,.1,1.))
 # полоса перекрытия передков: вмятина ровно там, где был удар; легковая бьёт низко
 var half=1.25 if heavy else .90
 for i in 13:
  var x=-1.2+i*.2
  var w=1.-smoothstep(half-.15,half+.25,absf(x-d))
  hurt[i]=maxf(hurt[i],c*w)
  hurt[13+i]=maxf(hurt[13+i],c*w*(.95 if heavy else .62))
  hurt[26+i]=maxf(hurt[26+i],w*minf(1.,c*3.))
 app.battered=true
 local_map()
 spill_out(rel,d)
 app.ui.note("Столкновение  •  %d км/ч     T — ремонт"%int(rel*3.6),4.)
 if c>.75:
  app.engine=false
  app.cfg.pilot=false
func ground_field():
 # точка отсчёта осколков переезжает к машине, оси по дороге
 field.transform=Transform3D(Basis.from_euler(R.rot(app.s)),R.at(app.s,app.side))
func spill_out(rel,d):
 # в поездке детали считает малая копия расчёта без барьера и потока
 var car=app.car
 ground_field()
 fx.reset()
 var yaw=app.heading-R.yaw(app.s)
 var fwd=Vector3(-sin(yaw),0,-cos(yaw))
 var nose=Basis(U,yaw)*Vector3(clampf(d,-1.,1.)*.7,.95,FRONT-.05)
 var k=clampf(rel/22.,.15,1.)
 fx.burst(0,nose,fwd*app.speed,3.6*k,3.6*k,.8,k)
 fx.cloudy(0,nose,Vector3(.8,.35,.3),fwd*app.speed*.3,.16+.2*k,1.6,2.2,false,.8,1.4,2.*k,0.,Color("9d978b"))
 fx.spark(0,nose,(-fwd+U*.5).normalized(),rel)
 var c=PackedFloat32Array(hurt.slice(0,26))
 var list=[]
 for name in ["lampL","lampR","cornerL","cornerR","grille","bumper"]:
  var n=car.parts[name]
  if gone.has(n):continue
  var pivot=n.get_meta("pivot")
  var deep=Sim.deep(c,clampf(pivot.x,-1.2,1.2))
  if deep>{"lampL":.13,"lampR":.13,"cornerL":.45,"cornerR":.45,"grille":.5,"bumper":.6}[name]:list.append(name)
 for i in 2:
  if Sim.deep(c,[-1.,1.][i])>.13:car.broken[i]=true
 if list.is_empty():return
 if mini==null:
  mini=Sim.new()
  mini.solid=false
  mini.rails=false
  mini.kind=1
  mini.B.p=Vector3(0,-90,0)
  mini.crush=c
  for a in 13:mini.xs.append(-1.2+a*.2)
 mini.crush=c
 mini.A.b=Basis(U,yaw)
 mini.OA=Vector3(0,1.02,-2.25)
 mini.A.p=mini.A.b*mini.OA
 mini.A.v=fwd*app.speed
 var set_=preload("res://tractor.gd").get_set(car.type).parts
 for name in list:
  var n=car.parts[name]
  var e={"name":name,"pivot":set_[name][1],"keys":set_[name][2],"mass":MASS[name],"zone":n.get_meta("zone"),"mode":0,"ang":0.,"side":1.}
  mini.parts.append(e)
  var s=signf(e.pivot.x)
  mini.free_part(e,Vector3(s*randf_range(.5,2.)+randf_range(-.4,.4),randf_range(.6,2.),randf_range(-1.,1.)),5.,Vector3(randf_range(-.08,.12),0,.02))
  free_part(n,e,c)
 # тягач едет дальше сам, детали его больше не касаются
 mini.A.p=Vector3(0,-90,0)
 mini.OA=Vector3.ZERO
var rail_t=0.
func rail(k,force,dt):
 # скольжение бортом по отбойнику: искры, скрежет, царапины вдоль борта и лёгкая вмятина
 scrape=max(scrape,force)
 if live:return
 var side=sides[0 if k<0 else 1]
 for i in 16:
  # выступающие места трутся сильнее, след длинный и неровный
  var w=.55+.45*sin(i*2.3+k)
  side[i*4+2]=minf(1.,side[i*4+2]+force*dt*w*.9)
  if i<9:side[i*4]=minf(.055,side[i*4]+force*dt*.030*w)
  if i<4:side[i*4+1]=minf(.035,side[i*4+1]+force*dt*.012*w)
 sides[0 if k<0 else 1]=side
 if rail_t>0.:return
 rail_t=.10
 app.battered=true
 local_map()
 if mini==null:ground_field()
 var p=field.global_transform.affine_inverse()*app.car.rig.to_global(Vector3(k*1.26,.72,-4.3+randf()*3.))
 fx.spark(1,p,(app.car.rig.basis.z+Vector3(-k*.3,.35,0)).normalized(),2.+force*4.)
func loose(dt):
 # вызывается каждый кадр: время эффектов и детали, упавшие в обычной поездке
 frame_dt=dt
 fx.tick(dt,get_process_delta_time())
 fx.mark_mat.set_shader_parameter("wet",app.sky.wet)
 wall_mat.set_shader_parameter("wet",app.sky.wet)
 wall_mat.set_shader_parameter("snow",app.sky.snow)
 if live:
  # после конца записи звук скрежета гаснет сам
  scrape=move_toward(scrape,0.,dt*24.)
  return
 scrape=move_toward(scrape,0.,dt*6.)
 if rail_t<=-.05 or scrape<.3:fx.hush(1)
 rail_t=maxf(rail_t-dt,-1.)
 if mini and dt>0.:
  var n=maxi(1,ceili(dt/.0045))
  for i in n:
   mini.time+=dt/n
   mini.bits_step(dt/n)
  for q in gone:
   var t=mini.bits[gone[q][1]]
   q.transform=Transform3D(t.b.b,t.b.p-t.b.b*t.com)
 if fx.clock[0]>.12:fx.hush(0)
