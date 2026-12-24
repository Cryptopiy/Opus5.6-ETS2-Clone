extends Node3D
# Машина игрока: собирает кэшированные меши tractor.gd, trailer.gd, tr_wheel.gd и двигает подвижные части
const G=preload("res://geo.gd")
const K=preload("res://tr_kit.gd")
const Tractor=preload("res://tractor.gd")
const Trailer=preload("res://trailer.gd")
const Wheel=preload("res://tr_wheel.gd")
const People=preload("res://people.gd")
const U=Vector3.UP
const X=Vector3.RIGHT
const B=Vector3.BACK
const Z=Vector3.ZERO
const NAMES=["FALK 540","VARDE 610","LYRA 480"]
const SWATCH=["145271","bd5326","efe1c4","812331","3f5147","292e37","aac2c6","ce9227"]
const TRAILERS=["Шторный","Цистерна","Контейнер","Низкорамный"]
var rig
var head
var outer
var prow                      # бампер, фары, подножки: остаются на раме, когда кабина клюёт
var box
var load_node
var glass
var cracks
var driver                    # человек за рулём, виден только снаружи
var helm
var column
var bag
var wheels=[]
var fronts=[]
var spots=[]
var blink=[[],[]]
var beacon=[]
var rim=0
var type=0
var trailer=0
var paint
var angle=0.
var flags=[]
var blades=[]
# отделяемые детали: bumper lampL lampR (узел prow), grille hood cornerL cornerR mirrorL mirrorR door doorR (узел outer),
# у цистерны rail ladder tubeL tubeR fireL fireR (узел box). Начало узла в точке опоры, она же в meta pivot
var parts={}
# груз: записи wreck_load.gd с полем node
var goods=[]
var loose=[]
var planks=[]
var straps=[]
var gear
var reverse=false
var hull
var power=PackedFloat32Array()
var broken=[false,false]      # разбитые фары
var frozen=false              # колёсами управляет crash.gd
func setup(config):
 type=config.truck
 trailer=config.trailer
 paint=Color(SWATCH[config.paint])
 rim=config.rim
 flags=config.extras
 if not G.mats.has("flasher"):G.standard("flasher",.23,.1,"",1.,"ff7101",2.4)
 K.materials()
 var pm=G.mats.tr_paint
 pm.set_shader_parameter("tint",paint)
 pm.set_shader_parameter("flake",.48-.34*paint.get_luminance())
 G.mats.tr_cloth.set_shader_parameter("ink",Color("16324f"))
 G.mats.tr_cloth.set_shader_parameter("ink2",Color("2f6a86"))
 K.wreck_on(0)
 rig=G.group(self)
 prow=G.group(rig)
 head=G.group(rig)
 outer=G.group(head)
 box=G.group(self)
 load_node=G.group(box)
 chassis()
 cabin()
 payload()
 shade(rig,-1.92,6.45)
 shade(box,5.65,14.01)
 for o in find_children("*","VisualInstance3D",true,false):o.layers=4
 for o in prow.find_children("*","GeometryInstance3D",true,false):o.layers=8
 for s in spots:s.layers=1
 cracks.layers=2
func shade(n,z,span):
 var p=PlaneMesh.new()
 p.size=Vector2(3.12,span)
 var m=G.put(n,p,Vector3(0,.071,z))
 m.material_override=G.shader("contact")
 m.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
func axle(parent,z,kind,front=false):
 for k in [-1,1]:
  var w=G.group(parent,Vector3(.997*k,.513,z),Vector3(0,0 if k>0 else PI,0))
  var m=G.put(w,Wheel.get_wheel(kind,rim))
  wheels.append([m,k])
  if front:fronts.append(w)
func zoned(n,z,pivot=null):
 # z: область смятия, см. tr_base.gdshaderinc
 n.set_instance_shader_parameter("zone",float(z))
 if pivot!=null:
  n.set_instance_shader_parameter("pivot",pivot)
  n.set_meta("pivot",pivot)
 n.set_meta("zone",z)
 return n
func chassis():
 var t=Tractor.get_set(type)
 zoned(G.put(rig,t.rig),2)
 zoned(G.put(prow,t.prow),2)
 axle(rig,-3.65,0,true)
 axle(rig,.0,1)
 for k in [-1,1]:
  var spot=SpotLight3D.new()
  head.add_child(spot)
  spot.position=Vector3(k*.93,.84,-5.16)
  spot.rotation=Vector3(-.107,-.038*k,0)
  spot.spot_range=102.
  spot.spot_angle=23.
  spot.spot_angle_attenuation=2.9
  spot.light_energy=5.72 if flags[0] else 4.33
  spot.spot_attenuation=1.225
  spot.light_color=Color("f6f7ed")
  spots.append(spot)
func piece(parent,mesh,pivot,z=1):
 return zoned(G.put(parent,mesh,pivot),z,pivot)
func cabin():
 var t=Tractor.get_set(type)
 hull=t.sk
 zoned(G.put(outer,t.outer),1)
 glass=zoned(G.put(outer,t.glass),1)
 cracks=zoned(G.put(head,t.web),1)
 cracks.hide()
 column=G.put(outer,t.column)
 helm=G.put(outer,t.helm,Vector3(-.61,2.40,-4.19))
 bag=G.put(outer,t.bag,Vector3(-.61,2.42,-4.02))
 bag.rotation.x=-.42
 bag.set_instance_shader_parameter("span",.33)
 bag.hide()
 for name in t.parts:
  var low=name in ["bumper","lampL","lampR"]
  parts[name]=piece(prow if low else outer,t.parts[name][0],t.parts[name][1],2 if low else 1)
 for i in 2:
  var home=["lampL","lampR"][i]
  var m=G.put(parts[home],t.blink[i])
  zoned(m,2,t.parts[home][1])
  m.hide()
  blink[i].append(m)
 if flags[0]:zoned(G.put(outer,t.bar),1)
 if flags[1]:zoned(G.put(parts.bumper,t.bull,-t.parts.bumper[1]),2)
 if flags[2]:
  G.put(outer,t.beacon_base)
  var y=hull.Y[hull.cnt-1]
  for k in [-1,1]:beacon.append(G.put(outer,t.beacon,Vector3(k*.80,y+.02,-3.55)))
 wipers()
 driver=People.seated_driver(outer,Transform3D(Basis(),Vector3(-.61,2.40,-4.19)),13)
func wipers():
 # поводок и щётка повторяют изгиб стекла в исходном положении
 for k in [-1,1]:
  var o=Vector3(.435+.554*k,2.265,0)
  o.z=hull.at(o.x,2.265,.030).z
  var arm=G.group(outer,o,Vector3(.095,0,-.008))
  var g=K.new()
  var at=func(x,y,d):return Vector3(x,y,hull.at(o.x+x,2.265+y,d).z-o.z+.095*y)
  g.cyl(B*.004,.026,.04,"15171a","tr_trim",B,14)
  g.pipe([Vector3(0,.0,-.012),at.call(-.16,.012,.034),at.call(-.36,.030,.034),at.call(-.52,.050,.028)],.0095,"15171a","tr_trim",7,true,.7)
  g.pipe([at.call(-.05,.030,.026),at.call(-.30,.040,.026),at.call(-.54,.062,.024)],.0045,"0e0f11","tr_trim",6)
  var pts=[]
  for i in 11:pts.append(at.call(lerpf(-.92,-.12,i/10.),.054,.016))
  g.pipe(pts,.011,"0f1012","tr_trim",6,true,1.3)
  pts=[]
  for i in 11:pts.append(at.call(lerpf(-.93,-.11,i/10.),.044,.007))
  g.pipe(pts,.004,"08090a","tr_trim",5)
  g.bb(at.call(-.52,.052,.024),Vector3(.10,.030,.022),"15171a","tr_trim",Z,.006)
  zoned(g.done(arm),1,o)
  blades.append(arm)
func payload():
 var t=Trailer.get_set(trailer)
 zoned(G.put(box,t.box),3)
 for i in t.side.size():zoned(G.put(box,t.side[i]),5)
 for name in t.parts:parts[name]=piece(box,t.parts[name][0],t.parts[name][1],3)
 for z in [8.14,9.43,10.72]:axle(box,z,2)
 for i in 2:
  var m=zoned(G.put(box,t.blink[i]),3)
  m.hide()
  blink[i].append(m)
 var add=func(e,to,z):
  var d=e.duplicate()
  d.node=G.put(load_node,e.mesh,e.pos)
  if z:zoned(d.node,z,e.pos)
  to.append(d)
 for e in t.items:add.call(e,goods,4 if trailer==2 else 0)
 for e in t.loose:add.call(e,loose,0)
 for e in t.get("planks",[]):add.call(e,planks,0)
 if t.has("gear"):
  var g=[]
  add.call(t.gear,g,0)
  gear=g[0]
 for e in t.straps:
  var d=e.duplicate()
  d.node=G.put(load_node,e.taut,e.pos)
  d.ends=[]
  for i in 2:
   var h=G.put(load_node,e.slack[i],e.ends[i])
   h.hide()
   d.ends.append(h)
  straps.append(d)
 for d in planks:d.node.hide()
 if gear:gear.node.hide()
 stow(false)
func stow(on):
 # груз под шторой рисуется только на полигоне, в обычной поездке его не видно
 if trailer!=0:return
 for d in goods+loose:d.node.visible=on
func crush(a):
 # статичное смятие для стенда: сила 0..1
 var buf=PackedFloat32Array()
 buf.resize(32*12*4)
 for i in 13:
  buf[i*4]=1.35*a
  buf[i*4+1]=1.2*a
  buf[i*4+2]=a
 var o=(3*32+2)*4
 buf[o+2]=a
 buf[o+3]=a
 K.wreck_send(buf)
 K.wreck_on(1 if a>0. else 0)
var damp=Vector2(-1,-1)
func weather():
 # мокрый лак и пластик по состоянию неба сцены
 var app=get_tree().current_scene if is_inside_tree() else null
 if app==null or app.get("sky")==null:return
 var now=Vector2(snapped(app.sky.wet,.02),app.sky.snow)
 if now==damp:return
 damp=now
 for k in G.mats:
  if k is String and (k.begins_with("tr_") or k in ["wreck_goods","wreck_film"]):
   G.mats[k].set_shader_parameter("wet",now.x)
   G.mats[k].set_shader_parameter("snow",now.y)
func lamps(light,brake):
 var p=PackedFloat32Array([0.,1.7 if light else .10,5. if brake else 0.,6. if reverse else 0.,1.7 if light else .12,15. if light else .06,1.3 if light else 3.4,3.2,12. if light and flags[0] else .05,0.])
 if p==power:return
 power=p
 G.mats.tr_lamp.set_shader_parameter("power",p)
func update(dt,dist,steer,brake,light,sig,clk,_hit,tilt):
 if not frozen:
  angle-=dist/.513
  for pair in wheels:pair[0].rotation.x=angle*pair[1]
  for n in fronts:n.rotation.y=(PI if n.position.x<0. else .0)-steer
 if driver.visible:
  # руки едут за ободом, плоскость руля поднята на 42 градуса
  var turn=-steer*6.7
  driver.steer(turn,clk)
  helm.basis=Basis(X,-deg_to_rad(42.))*Basis(B,clampf(turn,-PI*.5,PI*.5))
 for i in 2:
  for n in blink[i]:n.visible=bool((sig==2 or i*2-1==sig) and fmod(clk,.74)<.38) and not (broken[i] and n==blink[i][0])
  spots[i].visible=light and not broken[i]
 for i in beacon.size():beacon[i].visible=fmod(clk*3.4+i*.5,1.)<.56
 lamps(light,brake)
 weather()
 head.rotation.z=tilt
