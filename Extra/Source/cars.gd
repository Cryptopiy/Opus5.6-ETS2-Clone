extends RefCounted
# Машины потока. Сетки и карты готовит tools/cars_build.py, здесь загрузка, окраска, движение и смятие
# body(kind,цвет,полиция) -> ArrayMesh. Начало координат на дороге под центром, нос в -Z
# drive(узел,путь,скорость,стоп,поворот) крутит и подруливает колёса, качает кузов; mood(мокро,снег,ночь) меняет материалы всех
# damage(узел,точка,сдвиг,сила) мнёт, heal(узел) чинит, wrecked_parts(kind) отдаёт детали для разлёта
const G=preload("res://geo.gd")
const U=Vector3.UP
const X=Vector3.RIGHT
const B=Vector3.BACK
const Z=Vector3.ZERO
# 0-8 прежние номера: 3 фура с тентом, 6 рефрижератор, 7 цистерна, 8 контейнер
const NAMES=["sedan","cross","wagon","tent_a","hatch","van","reefer","tanker","container","suv","mpv","coupe","pickup","ev","city","tent_b","tent_c","tent_d","tipper","timber","flat","box"]
const HEAVY=[3,6,7,8,15,16,17,18,19,20,21]
# набор потока: семья по старым номерам, цвет, модель
const FLEET=[
 [0,"9fa8ae",0],[2,"23292f",2],[4,"b3271f",4],[3,"e4e4e0",3],[1,"3a5675",1],[5,"e6e6e1",5],[0,"e9ebea",13],[2,"8d9499",2],[8,"2f5d8a",18],[4,"d9dad6",4],
 [1,"1d1f21",9],[0,"d8d3c8",0],[2,"2f4a6b",10],[7,"7e2a22",7],[4,"49575f",14],[1,"b9bdbe",1],[0,"c23a20",11],[4,"22252a",4],[8,"3d4f45",8],[2,"6b5a45",2],
 [0,"14161a",0],[5,"6f7b84",12],[1,"dfe0dc",9],[6,"eceae4",6],[0,"5f676c",13],[4,"2f5a86",4],[2,"cfcfca",2],[0,"2f3a48",11],[3,"a8781f",15],[1,"6e2c2a",1],
 [2,"a9aeb1",10],[5,"d9dcdc",5],[8,"8d3428",19],[0,"4a5a4c",0],[4,"c8b07a",14],[1,"4c5358",9],[3,"24466e",16],[2,"7a1f24",2],[0,"b7bcc0",13],[1,"33473a",12]]
const EDGES=[0.,.0095,.030,.080]
static var pack:={}
static var raw:PackedByteArray
static var cache:={}
static var parts:={}
static var crews:=[]
static var paints:={}
static var told:=Vector3(-9,0,0)
static var known:=-1
static var gate:=Mutex.new() # port.gd зовёт body из потока участков
static func open()->void:
 if pack.size():return
 var f:=FileAccess.get_file_as_bytes("res://data/car_models.bin")
 var n:=f.decode_u32(0)
 pack=JSON.parse_string(f.slice(4,4+n).get_string_from_utf8())
 raw=f.slice(4+n).decompress(int(pack.raw),FileAccess.COMPRESSION_DEFLATE)
static func atlas3d()->Array:
 # два массива текстур: нормали и расстояние до щелей, слой на машину
 var f:=FileAccess.open("res://data/car_maps.bin",FileAccess.READ)
 var n:=f.get_32()
 var h:Array=JSON.parse_string(f.get_buffer(n).get_string_from_utf8())
 var a:Array[Image]=[]
 var b:Array[Image]=[]
 for q in h:
  f.seek(4+n+int(q[0]))
  a.append(Image.create_from_data(1024,1024,true,Image.FORMAT_RGH,f.get_buffer(int(q[1])).decompress(int(q[2]),FileAccess.COMPRESSION_DEFLATE)))
  b.append(Image.create_from_data(1024,1024,true,Image.FORMAT_RGTC_R,f.get_buffer(int(q[4])).decompress(int(q[5]),FileAccess.COMPRESSION_DEFLATE)))
 var r:=[]
 for e in [a,b]:
  var t:=Texture2DArray.new()
  t.create_from_images(e)
  r.append(t)
 return r
static func ready()->void:
 if G.mats.has("car_paint"):return
 open()
 var t:=atlas3d()
 var axle:=PackedVector4Array()
 for q in pack.dim:axle.append(Vector4(q[0],q[1],q[2],q[3]))
 while axle.size()<32:axle.append(Vector4(0,0,.3,1.))
 var base=G.tx("base")
 var atlas=load("res://data/car_atlas.png")
 G.mats["car_trim"]=G.shader("car_trim",{"grain":base,"atlas":atlas})
 G.mats["car_glass"]=G.shader("car_glass",{"grain":base,"nmap":t[0],"smap":t[1]})
 G.mats["car_tent"]=G.shader("car_tent",{"grain":base,"atlas":atlas})
 G.mats["car_tail"]=G.shader("car_tail",{"lamp":load("res://data/car_lamp.png"),"gain":.5})
 G.mats["car_head"]=G.shader("car_head",{"gain":.35})
 G.mats["car_paint"]=G.shader("car_paint",{"grain":base,"fleck":G.tx("gravel"),"nmap":t[0],"smap":t[1],"axle":axle})
 paints[""]=G.mats["car_paint"]
static func lacquer(color:String,police:bool,dirt:float)->ShaderMaterial:
 # один материал на краску: металлик у серых и тёмных, гладкая эмаль у белых и ярких
 var id:=str(color,police,dirt)
 if paints.has(id):return paints[id]
 var c:=Color(color)
 var flake:=.10 if c.v>.80 and c.s<.14 or c.s>.70 and c.v>.5 else .85
 if police:flake=.85
 var m:ShaderMaterial=paints[""].duplicate()
 m.set_shader_parameter("paint",Vector4(c.r,c.g,c.b,flake))
 m.set_shader_parameter("livery",float(police))
 m.set_shader_parameter("dirt",dirt)
 paints[id]=m
 return m
static func arrays(q:Dictionary)->Array:
 var a:=[]
 a.resize(Mesh.ARRAY_MAX)
 var g:=func(k):return raw.slice(int(q[k][0]),int(q[k][0])+int(q[k][1]))
 a[Mesh.ARRAY_VERTEX]=g.call("v").to_vector3_array()
 a[Mesh.ARRAY_NORMAL]=g.call("nm").to_vector3_array()
 a[Mesh.ARRAY_TEX_UV]=g.call("uv").to_vector2_array()
 a[Mesh.ARRAY_TEX_UV2]=g.call("uv2").to_vector2_array()
 a[Mesh.ARRAY_COLOR]=g.call("c").to_color_array()
 return a
static func level(q:Dictionary,i:int)->PackedInt32Array:
 var l=q.lods[i]
 return raw.slice(int(l[1]),int(l[1])+int(l[2])).to_int32_array()
static func make(name:String,color:String,police:bool,logo:int)->ArrayMesh:
 ready()
 var id:=str(name,color,police)
 if cache.has(id):return cache[id]
 var d:Dictionary=pack.models[name]
 var m:=ArrayMesh.new()
 var dirt:float=d.meta.get("dirt",.8)
 var cloth:=Color(["2b4a7c","8c9391","7a2a24","c4c3b9","2f5647","5b6469"][logo%6])
 for q in d.surf:
  var a:=arrays(q)
  var ix:=[]
  for i in 4:ix.append(level(q,i))
  if police and q.m=="car_trim":beacon(a,ix,d.meta.beacon)
  if q.m=="car_tent":
   # MARK в цвете: r=1 b=1 полотнище красится в цвет перевозчика
   var col:PackedColorArray=a[Mesh.ARRAY_COLOR]
   var u2:PackedVector2Array=a[Mesh.ARRAY_TEX_UV2]
   for i in col.size():
    if col[i].r==0. and col[i].g==1.:col[i]=Color(cloth.r,cloth.g,cloth.b,col[i].a)
    if u2[i].x==9.:u2[i].x=logo%5
   a[Mesh.ARRAY_COLOR]=col
   a[Mesh.ARRAY_TEX_UV2]=u2
  a[Mesh.ARRAY_INDEX]=ix[0]
  var lods:={}
  for i in range(1,4):
   if ix[i].size()>=ix[0].size():continue
   lods[EDGES[i]]=ix[i] if ix[i].size() else PackedInt32Array([0,0,0])
  m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,a,[],lods)
  m.surface_set_material(m.get_surface_count()-1,lacquer(color,police,dirt) if q.m=="car_paint" else G.mats[q.m])
 # запас рамки под смятие и крен
 var box:=m.get_aabb()
 m.custom_aabb=box.grow(.25)
 cache[id]=m
 return m
static func beacon(a:Array,ix:Array,at:Array)->void:
 # балка маячков без свечения ставится на крышу
 var q:Dictionary=pack.models.beacon.surf[0]
 var b:=arrays(q)
 var n:int=a[Mesh.ARRAY_VERTEX].size()
 var v:PackedVector3Array=b[Mesh.ARRAY_VERTEX]
 for i in v.size():v[i]+=Vector3(0,at[1],at[2])
 b[Mesh.ARRAY_VERTEX]=v
 for k in [Mesh.ARRAY_VERTEX,Mesh.ARRAY_NORMAL,Mesh.ARRAY_TEX_UV,Mesh.ARRAY_TEX_UV2,Mesh.ARRAY_COLOR]:
  var c=a[k]
  c.append_array(b[k])
  a[k]=c
 for i in 4:
  var l:=level(q,mini(i,1))
  if i>2:continue
  for j in l.size():l[j]+=n
  ix[i].append_array(l)
static func body(kind:int,color:String,police:=false)->ArrayMesh:
 G.grab(gate)
 var m:=make(NAMES[kind],color,police,posmod(color.hash(),5))
 gate.unlock()
 return m
static func fleet(i:int)->ArrayMesh:
 var q:Array=FLEET[i%FLEET.size()]
 return body(q[2],q[1])
static func info(kind:int)->Dictionary:
 G.grab(gate)
 open()
 var m:Dictionary=pack.models[NAMES[kind]].meta
 gate.unlock()
 return m
static func size(kind:int)->Dictionary:
 # габариты для логики потока: перед и зад по z, ширина, высота
 var m:=info(kind)
 return {"front":m.front,"rear":m.rear,"w":m.w,"h":m.h}
static func fleet_size(i:int)->Dictionary:return size(FLEET[i%FLEET.size()][2])
static func heavy(i:int)->bool:return FLEET[i%FLEET.size()][2] in HEAVY
static func light_points(kind:int)->Dictionary:
 # места ламп, маячков и надписей POLIZEI (борта: поворот вокруг Y на -90 и 90 градусов)
 var m:=info(kind)
 var v:=func(a):return Vector3(a[0],a[1],a[2])
 var r:={"head":[],"tail":[],"turn":[],"beacon":[],"label":v.call(m.label)}
 for e in [-1.,1.]:
  var s:=Vector3(e,1,1)
  r.head.append(v.call(m.head)*s)
  r.tail.append(v.call(m.tail)*s)
  r.turn.append(v.call(m.turn)*s)
  r.turn.append(v.call(m.tail)*s)
  if m.has("beacon"):r.beacon.append(v.call(m.beacon)*s)
 if m.has("side"):r.side=[v.call(m.side)*Vector3(-1,1,1),v.call(m.side)]
 return r
static func drive(n:GeometryInstance3D,path:float,speed:float,brake:=0.,turn:=0.)->void:
 # колёса катятся по пройденному пути и подруливают по кривизне, кузов ходит на подвеске и клюёт при торможении
 var v:=absf(speed)
 var yaw:=n.rotation.y
 var w:PackedFloat32Array=n.get_meta("ride",PackedFloat32Array([path,yaw,0.,0.,v,fposmod(n.get_instance_id()*.37,60.),0.]))
 var ds:=path-w[0]
 if ds>.0005 and ds<6.:
  var dt:=ds/maxf(v,.5)
  var k:=clampf(wrapf(yaw-w[1],-PI,PI)/ds,-.12,.12)
  w[2]=lerpf(w[2],-atan(2.8*k),minf(1.,dt*5.))
  w[3]=lerpf(w[3],clampf((w[4]-v)/maxf(dt,.004)*.0036+brake*.006,-.010,.026),minf(1.,dt*5.))
  w[6]=lerpf(w[6],clampf(-k*v*v*.0045,-.035,.035),minf(1.,dt*4.))
 w[0]=path
 w[1]=yaw
 w[4]=v
 n.set_meta("ride",w)
 var q:=clampf(v*.05,0.,1.)
 var s:=path+w[5]*7.
 var big:=n.get_aabb().size.z>9.
 n.set_instance_shader_parameter("roll",fposmod(path,10000.))
 n.set_instance_shader_parameter("spin",v)
 n.set_instance_shader_parameter("brake",brake)
 n.set_instance_shader_parameter("turn",turn)
 n.set_instance_shader_parameter("steer",w[2])
 n.set_instance_shader_parameter("bounce",Vector4((sin(s*.31)*.0045+sin(s*.83+w[5])*.003)*q,w[3]*(1.6 if big else 1.)+sin(s*.47)*.0022*q,w[6]+sin(s*.21+2.)*.0025*q,float(big)))
static func damage(n:GeometryInstance3D,at:Vector3,push:Vector3,energy:float)->void:
 # at точка удара и push сдвиг металла в координатах машины (метры), energy 0..1 доля гофры, трещин и выбитых стёкол
 energy=clampf(energy,0.,1.)
 var big:=n.get_aabb().size.z>9.
 var old:Vector4=n.get_meta("hit_d",Vector4.ZERO)
 push=push.limit_length(1.1 if big else .85)
 if Vector3(old.x,old.y,old.z).length()>push.length():
  # слабый повторный удар добавляет глубины к прежней вмятине
  push=Vector3(old.x,old.y,old.z)*1.06
  at=n.get_meta("hit_at",at)
  energy=maxf(energy,old.w)
 var r:=clampf(.55+push.length()*1.5+energy*.35,.5,2.1 if big else 1.75)
 var d:=Vector4(push.x,push.y,push.z,.35+.65*energy)
 n.set_meta("hit_d",d)
 n.set_meta("hit_at",at)
 n.set_instance_shader_parameter("hit_p",Vector4(at.x,at.y,at.z,r))
 n.set_instance_shader_parameter("hit_d",d)
static func heal(n:GeometryInstance3D)->void:
 for k in ["hit_d","hit_at"]:
  if n.has_meta(k):n.remove_meta(k)
 n.set_instance_shader_parameter("hit_p",Vector4.ZERO)
 n.set_instance_shader_parameter("hit_d",Vector4.ZERO)
static func crew(n:Node3D,kind:int,pick:int)->void:
 # водитель и пассажиры из people.gd: восемь заготовок на весь поток, видны до 25 м
 if crews.is_empty():
  var folk=load("res://people.gd")
  for q in [0,1,2,5,12,13,8,3]:crews.append([folk.figure(q,"car"),folk.figure(q,"sit")])
 var seats:Array=info(kind).get("seats",[])
 for i in seats.size():
  if i and (pick*7+i*3)%5<2:continue # часть мест пустует
  var who:=posmod(pick*5+i*3,8)
  if kind in HEAVY:who=[0,4,5,6][posmod(pick,4)]
  var f:MeshInstance3D=G.put(n,crews[who][mini(i,1)],Vector3(seats[i][0],seats[i][1],seats[i][2]))
  f.visibility_range_end=25.
  f.visibility_range_end_margin=1.5
  f.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
static func wrecked_parts(kind:int,color:="8a8f93")->Dictionary:
 # детали для разлёта: bumper, bumper_r, hood, lamp, tail, wheel, mirror, plate. Начало координат в середине детали; "at" место на машине
 var id:=str(kind,color)
 G.grab(gate)
 ready()
 if not parts.has(id):
  var r:={}
  var name:String=NAMES[kind]
  for k in pack.models:
   if k.begins_with(name+"."):
    r[k.get_slice(".",1)]=make(k,color,false,posmod(color.hash(),5))
    r[k.get_slice(".",1)].set_meta("at",Vector3(pack.models[k].meta.at[0],pack.models[k].meta.at[1],pack.models[k].meta.at[2]))
  parts[id]=r
 gate.unlock()
 return parts[id]
static func mood(wet:float,snow:float,night:float)->void:
 # погода и ночь сразу для всех машин, материалы трогаются только при изменении
 if not gate.try_lock():return # участок мира как раз красит машину, повтор в следующем кадре
 ready()
 var now:=Vector3(snappedf(wet,.004),snappedf(snow,.004),snappedf(night,.004))
 if now!=told or known!=paints.size():
  told=now
  known=paints.size()
  for k in paints:
   paints[k].set_shader_parameter("wet",now.x)
   paints[k].set_shader_parameter("snow",now.y)
  for k in ["car_trim","car_glass","car_tent","car_tail"]:G.mats[k].set_shader_parameter("wet",now.x)
  for k in ["car_trim","car_tent","car_glass"]:G.mats[k].set_shader_parameter("snow",now.y)
  for k in ["car_trim","car_head"]:G.mats[k].set_shader_parameter("night",now.z)
  G.mats["car_tail"].set_shader_parameter("gain",lerpf(.45,1.,now.z))
  G.mats["car_head"].set_shader_parameter("gain",lerpf(.35,1.,now.z))
 gate.unlock()
static func clear()->void:
 cache.clear()
 parts.clear()
 crews.clear()
 paints.clear()
 pack.clear()
 raw=PackedByteArray()
 told=Vector3(-9,0,0)
# ---------- стенд ----------
class Eye extends Camera3D:
 # подменяет камеру стенда: четыре кадра из списка [точка, цель, угол]
 var shots=[]
 var other
 var last=Vector3.INF
 var j=-1
 func _process(_d):
  if other==null:
   for c in get_viewport().find_children("*","Camera3D",true,false):
    if c!=self:other=c
   make_current()
  if other and other.position!=last:
   last=other.position
   j=mini(j+1,shots.size()-1)
  if j>=0:
   position=shots[j][0]
   look_at(shots[j][1])
   fov=shots[j][2]
static func demo(i:int)->Node3D:
 # 0-39 вид, 100+вид крупно, 200 колонна на автобане, 201 ряд машин, 210+n удары, 300+вид дождь, 400+вид снег, 500+вид ночь, 600+вид детали, 700+вид на ходу
 var root:=Node3D.new()
 var put:=func(kind,c,p,police:=false,ry:=0.,v:=0.):
  var n:=MeshInstance3D.new()
  var t:=Time.get_ticks_usec()
  n.mesh=body(kind,c,police)
  var note:=""
  for q in n.mesh.get_surface_count():note+=" "+str(n.mesh.surface_get_array_index_len(q)/3)
  print("INFO build ",NAMES[kind]," ms ",(Time.get_ticks_usec()-t)/1000.," tris",note)
  root.add_child(n)
  n.position=p
  n.rotation.y=ry
  drive(n,3.1*p.z,v)
  crew(n,kind,int(p.x*3.+p.z)+kind)
  if v>0. and p.z<-12.:n.set_instance_shader_parameter("brake",1.)
  return n
 var cols:=["9fa8ae","3a5675","23292f","e4e4e0","b3271f","e6e6e1","eceae4","7e2a22","3d4f45","1d1f21","2f4a6b","c23a20","6f7b84","e9ebea","49575f","a8781f","24466e","d8d8d4","2f5d8a","8d3428","6b7a3a","c9c9c4"]
 mood(1. if i/100==3 else 0.,1. if i/100==4 else 0.,1. if i/100==5 else 0.)
 var eye:=func(shots):
  var e:=Eye.new()
  root.add_child(e)
  e.shots=shots
 if i<40:put.call(i,cols[i],Z)
 elif i<100:put.call(i-50,"dfe3e6",Z,true)
 elif i<200 or i>=300 and i<800:
  var kind:=i%100
  var big:=kind in HEAVY
  if i>=600 and i<700:
   var ps:=wrecked_parts(kind,cols[kind])
   var x:=-2.4
   for k in ps:
    var n:MeshInstance3D=G.put(root,ps[k],Vector3(x,.5,0))
    x+=1.0
   eye.call([[Vector3(0,2.,-6.),Vector3(0,.5,0),40.],[Vector3(0,2.,6.),Vector3(0,.5,0),40.],[Vector3(-3.,1.,-2.5),Vector3(-1.5,.5,0),40.],[Vector3(3.,1.,2.5),Vector3(1.5,.5,0),40.]])
   return root
  var l:float=size(kind).rear
  put.call(kind,cols[kind],Z,false,0.,25. if i>=700 else 0.)
  if i>=500 and i<600:
   var s:=OmniLight3D.new()
   s.position=Vector3(0,4,0)
   s.omni_range=14.
   s.light_energy=.6
   root.add_child(s)
  if big:eye.call([[Vector3(-4.6,2.7,17.5),Vector3(0,1.9,5.5),36.],[Vector3(5.6,2.0,9.6),Vector3(.9,1.5,4.4),46.],[Vector3(-4.7,2.3,-8.6),Vector3(0,1.9,-3.),42.],[Vector3(5.4,1.4,-1.),Vector3(1.,1.4,-2.2),50.]])
  else:eye.call([[Vector3(-3.0,1.7,l+3.0),Vector3(0,.72,.7),34.],[Vector3(4.4,1.25,3.0),Vector3(.3,.70,.15),36.],[Vector3(-3.2,1.45,-l-2.6),Vector3(0,.68,-.7),34.],[Vector3(1.5,.95,-l-1.5),Vector3(.45,.55,-l+.5),36.]])
 elif i>=210 and i<230:
  # удары: лоб, угол, борт, зад
  var kinds=[0,1,2,4,5,3]
  var kind:int=kinds[(i-210)%6]
  var l:float=size(kind).rear
  var hits=[[Vector3(0,.55,-l),Vector3(0,.02,.62),1.],[Vector3(-.7,.6,-l+.1),Vector3(.18,.0,.45),.7],[Vector3(.9,.6,.1),Vector3(-.42,0,.05),.8],[Vector3(.2,.65,l),Vector3(0,.04,-.55),.9]]
  for k in 4:
   var n:MeshInstance3D=put.call(kind,cols[(kind+k*3)%cols.size()],Vector3(k*6.,0,0))
   damage(n,hits[k][0],hits[k][1],hits[k][2])
  eye.call([[Vector3(-2.6,1.7,-l-3.),Vector3(0,.6,-l*.4),34.],[Vector3(3.4,1.6,-l-2.8),Vector3(6.,.6,-l*.4),34.],[Vector3(16.6,1.4,-1.6),Vector3(12.4,.7,.1),36.],[Vector3(15.6,1.6,l+3.),Vector3(18.,.7,l*.4),34.]])
 else:
  var road:=G.new()
  if i==200:
   put.call(2,"23292f",Vector3(-3.6,0,2.),false,0.,30.)
   put.call(0,"9fa8ae",Vector3(-3.5,0,-11.),false,0.,30.)
   put.call(3,"e4e4e0",Vector3(.1,0,-14.),false,0.,23.)
   put.call(1,"3a5675",Vector3(3.7,0,-19.),false,0.,28.)
   put.call(4,"b3271f",Vector3(-3.6,0,-29.),false,0.,28.)
   put.call(6,"eceae4",Vector3(.1,0,-40.),false,0.,23.)
   put.call(5,"e6e6e1",Vector3(3.7,0,-36.),false,0.,26.)
   put.call(9,"1d1f21",Vector3(-9.2,0,-9.),false,PI,30.)
   put.call(10,"2f4a6b",Vector3(-12.6,0,-22.),false,PI,30.)
   put.call(15,"24466e",Vector3(-12.6,0,-44.),false,PI,23.)
   put.call(13,"e9ebea",Vector3(-9.2,0,-34.),false,PI,30.)
   for x in [-1.75,1.85]:
    for n in 9:road.b(Vector3(x,.003,8.-n*9.),Vector3(.15,.008,4.),"d9d9d2")
   for x in [-5.5,5.6,-14.6,-7.3]:road.b(Vector3(x,.003,-30.),Vector3(.2,.008,90.),"d9d9d2")
  else:
   for n in 10:put.call([0,1,2,4,9,10,11,12,13,14][n],cols[[0,1,2,4,9,10,11,12,13,14][n]],Vector3((n%5)*2.6-5.2,0,-6.5*(n/5)))
  G.standard("asph",.88,0.,"asphalt",.3)
  road.b(Vector3(0,-.02,-30),Vector3(60,.03,120),"6a6a6a","asph")
  road.done(root)
  if i==200:eye.call([[Vector3(1.2,6.2,15.),Vector3(-1.6,0.,-10.),40.],[Vector3(-.6,2.45,9.),Vector3(-1.,1.0,-14.),46.],[Vector3(3.6,2.5,-4.),Vector3(-6.4,.6,-16.),52.],[Vector3(-.2,1.3,-1.),Vector3(-3.6,.8,-9.),46.]])
  else:eye.call([[Vector3(-6.5,2.5,10.),Vector3(0,.7,0),42.],[Vector3(6.,2.5,10.),Vector3(0,.7,-1.),42.],[Vector3(-4.,2.2,-17.),Vector3(1,.7,-5.),42.],[Vector3(0.,2.,-14.),Vector3(0,.7,-5.),52.]])
 return root
