extends Node3D
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
const Cars=preload("res://cars.gd")
const Fix=preload("res://fixtures.gd")
const People=preload("res://people.gd")
const U=Vector3.UP
const B=Vector3.BACK
const X=Vector3.RIGHT
const Z=Vector3.ZERO
const AL="a7abad"
const BK="111418"
const GL="21313d"
const COLORS=["d6d3cc","42647f","2b3439","8f3330","a6afb4","41504d","dfdbce","2a2a2a","485973","9f816a"]
var bodies=[]
var fleets=[]
var panic=[]
var blink=[]
var obstacle
var spray_mesh
var spray_mat
var spray=[]
var nearest=1000.
var opposing=2000.
var ahead_speed=0.
var near_car=null
var whoosh=Vector2(0.,1.)
var heavy=0.
var opp_car=null
var density=2
var pool
var ready_at=-100.
const STEEL="83888a"
func setup():
 spray_mat=G.shader("spray",{})
 var g=G.new()
 var h=g.part(spray_mat)
 for k in [-1,1]:
  for i in 46:
   var fine=i>=30
   var p=Vector3(k*(.86+randf()*.34),.10+randf()*(.22 if fine else .30),-.35+randf()*.5)
   var c=Color(randf(),randf(),float(fine))
   var q=h.pt.size()
   for e in [Vector2(0,0),Vector2(1,0),Vector2(1,1),Vector2(0,1)]:h.v(p,U,e,c)
   h.face(q,q+1,q+2,q+3)
 spray_mesh=g.mesh()
 spray_mesh.custom_aabb=AABB(Vector3(-3,-1,-1),Vector3(6,5,9))
 for i in Cars.FLEET.size():bodies.append(Cars.fleet(i))
 pool=G.group(self)
 incident()
 testwall()
func incident():
 var n=G.group(self,R.at(R.INCIDENT,0))
 for j in [-1,1]:
  var p=Vector3(6.53,0,22.*j)
  var kind=2 if j<0 else 5
  var a=G.put(n,Cars.body(kind,"dfe3e6",true),p,Vector3(0,j*.252,0))
  var spots=Cars.light_points(kind)
  G.label(a,"POLIZEI",spots.label,.115,Z,"f4f6f8")
  if spots.has("side"):
   for e in 2:G.label(a,"POLIZEI",spots.side[e],.17,Vector3(0,[-PI*.5,PI*.5][e],0),"f4f6f8")
  for k in [-1,1]:
   var g=G.new()
   var at=spots.beacon[int(k>0)] if spots.beacon.size()>1 else Vector3(k*.5,1.7,0)
   g.b(at,Vector3(.40,.09,.24),"1a5ffe","blue",Z,.03)
   var m=g.done(a)
   var l=OmniLight3D.new()
   m.add_child(l)
   l.omni_range=10.
   l.position=at+U*.25
   l.light_cull_mask=0xFFFFD
   l.light_color=Color("1370ff")
   l.light_energy=23.
   blink.append([m,j*k])
 # перевернувшаяся фура и ударившаяся о неё легковая, вокруг оторванные детали
 var fallen=G.put(n,Cars.body(3,"8f3330"),Vector3(6.737,1.02,1.893),Vector3(.05,1.091,-1.50))
 Cars.damage(fallen,Vector3(.7,1.3,-4.3),Vector3(-.22,.0,.62),.9)
 var small=G.put(n,Cars.body(4,"5d666b"),Vector3(7.928,0,-9.3),Vector3(0,-.619,0))
 Cars.damage(small,Vector3(-.45,.6,-2.1),Vector3(.12,.02,.50),.85)
 var bits=Cars.wrecked_parts(4,"5d666b")
 for q in [["bumper",Vector3(4.9,.16,-12.2),Vector3(1.35,.7,.2)],["wheel",Vector3(5.6,.12,-6.4),Vector3(0,.4,PI*.5)],["lamp",Vector3(6.4,.10,-12.9),Vector3(.9,2.1,.4)],["mirror",Vector3(8.9,.07,-12.1),Vector3(.2,1.1,1.3)]]:
  if bits.has(q[0]):G.put(n,bits[q[0]],q[1],q[2])
 var g=G.new()
 for i in 20:
  var p=Vector3(4.491+max(0.,i-14.)*.524,.0,5.*i-39.)
  g.b(p+U*.049,Vector3(.451,.091,.451),BK)
  g.cyl(p+U*.396,.213,.691,"d95216","",U,12,.04)
  g.cyl(p+U*.472,.14,.164,"edebe2","lit",U,12,.094)
 for i in 2:
  var p=Vector3(6.281+i*.674,0,7.123-i*.693)
  People.place(n,p,1.742-1.11*i,[9,7][i],"radio")
 People.roadwork(n,Vector3(7.9,0,31.),PI,0)
 People.place(n,Vector3(8.6,0,3.4),-2.2,12,"phone")
 People.police(n,Vector3(7.9,0,1.9),.9,"guard",true)
 for t in range(21):
  var y=sin(t*12.971)
  var chip=Vector3(5.77+1.23*y,.047,cos(t*3.179)*5.18)
  g.b(chip,Vector3(.049+.051*abs(y),.069,.38-.31*y),BK if t%2 else AL,"alloy",Vector3(.073,y,0.))
 var p=Vector3(6.71,1.762,34.)
 g.b(p,Vector3(2.23,1.41,.138),BK)
 g.b(p-U*1.16,Vector3(.13,1.214,.132),STEEL)
 for i in 12:g.cyl(p+Vector3(-.855+i*.15,0,.089),.054,.051,"ee992f","amber",B,9)
 for j in [-1,1]:
  for i in 5:g.cyl(p+Vector3(-.814+i*.103,j*i*.103,.082),.064,.06,"eab841","amber",B,9)
 g.done(n)
const DK="212731"
func testwall():
 var g=G.new()
 # Measurement frames, floodlights, scale marks and instrument shed
 for k in [-1,1]:
  for t in range(13):
   var z=t*36.+9.
   var p=Vector3(8.7*k,0,z)
   g.cyl(p+U*5.,.092,10.22,STEEL,"alloy",U,12,.052)
   g.b(p+U*9.74,Vector3(1.46,.86,.219),DK,"alloy")
   for j in 3:g.b(p+Vector3(j*.441-.44,9.74,-.131),Vector3(.396,.649,.047),"f5ead6","lamp")
   var t1=Vector3(k*4.,1.16,z)
   g.cyl(t1-U*.55,.039,1.22,STEEL,"alloy")
   g.b(t1,Vector3(.733,.35,.035),BK)
   if k==1:G.label(self,str(int(z)),R.at(R.HIT)+t1+B*.025,.213,Z,"eee8c2",true).add_to_group("testnums")
  for i in range(32):
   if k<0:continue
   var p=Vector3(k*5.84,0.,i*1.6-12.)
   # стена с мерной лентой: бетонные панели, рельс, жёлто-чёрная полоса
   Fix.cbox(g,p+U*1.20,Vector3(.24,2.44,1.585),Fix.conc(.64,.55),"pconc",Basis(),.02)
   Fix.cbox(g,p+U*2.46,Vector3(.32,.09,1.60),Fix.zinc(.62,.3),"enamel",Basis(),.01)
   g.b(p+U*2.24+X*-k*.122,Vector3(.012,.22,1.60),"191a1c" if i%2 else "e0a52c","trim")
   for j in 9:g.b(p+Vector3(-k*.122,j*.22+.30,.62),Vector3(.010,.022,.22 if j%2==0 else .12),"1c1d1f","trim")
  for z in [2.,6.,11.]:
   if k<0:continue
   var p=Vector3(k*4.871,1.97,z)
   g.b(p,Vector3(.432,.262,.245),"373636","trim")
   g.cyl(p-X*k*.237,.083,.194,STEEL,"alloy",X)
   g.cyl(p-X*k*.34,.071,.023,BK,"darkglass",X)
   for i in 3:g.tube(p,p-U*1.919+X.rotated(U,i*TAU/3.)*.45,.023,STEEL,"alloy")
  for i in range(21):
   g.b(Vector3(k*3.93,.009,i*4.),Vector3(.143,.012,2.344),"f0bd45")
   if i%3==0:
    var p=Vector3(k*4.319,.093,i*4.)
    g.b(p,Vector3(.357,.074,.357),BK)
    g.cyl(p+U*.271,.134,.55,"d55521","",U,12,.025)
    g.cyl(p+U*.314,.084,.093,"eee5cc","lit",U,12,.067)
 shed(g)
 obstacle=g.done(self,R.at(R.HIT))
 obstacle.hide()
 for n in get_tree().get_nodes_in_group("testnums"):n.visible=false
func shed(g):
 # пост наблюдения: бетонный цоколь, профлист, лента окон с рамами, лестница, кондиционеры
 var x0=11.92
 var x1=20.9
 var z0=-10.5
 var z1=10.5
 Fix.cbox(g,Vector3((x0+x1)*.5,.62,0),Vector3(x1-x0+.10,1.34,z1-z0+.10),Fix.conc(.60,.7),"pconc",Basis(),.03)
 var wall=Fix.clad("c3c9cc",1.)
 var dark=Fix.clad("2d3b46",1.)
 for band in [[1.28,4.05,wall],[5.55,7.35,dark]]:
  Fix.quad(g,Vector3(x0,band[0],z0),Vector3(x0,band[0],z1),Vector3(x0,band[1],z1),Vector3(x0,band[1],z0),band[2],"pclad",0.,band[0])
  Fix.quad(g,Vector3(x0,band[0],z1),Vector3(x1,band[0],z1),Vector3(x1,band[1],z1),Vector3(x0,band[1],z1),band[2],"pclad",0.,band[0])
  Fix.quad(g,Vector3(x1,band[0],z0),Vector3(x0,band[0],z0),Vector3(x0,band[1],z0),Vector3(x1,band[1],z0),band[2],"pclad",0.,band[0])
 # окна: стекло утоплено, за ним перекрытие и светлые жалюзи
 g.b(Vector3((x0+x1)*.5+.14,4.80,0),Vector3(x1-x0-.10,1.50,z1-z0-.14),"26343e","darkglass")
 for j in 15:
  var z=z0+.06+j*(z1-z0-.12)/14.
  Fix.cbox(g,Vector3(x0+.03,4.80,z),Vector3(.10,1.52,.075),Fix.paint("2b2f33",.1),"enamel",Basis(),.008)
  if j<14 and j%4!=2:
   for q in 9:g.b(Vector3(x0+.155,5.44-q*.075*(1.+.5*float(j%3)),z+.72),Vector3(.012,.012,1.28),"cfcbc0","trim")
 for y in [4.05,5.55]:Fix.cbox(g,Vector3(x0-.01,y,0),Vector3(.20,.09,z1-z0+.12),Fix.paint("d6dadc",.2),"enamel",Basis(),.01)
 # парапет, водосточные трубы, ограждение крыши, кондиционеры
 Fix.cbox(g,Vector3((x0+x1)*.5,7.42,0),Vector3(x1-x0+.34,.20,z1-z0+.34),Fix.paint("8b2f22",.25),"enamel",Basis(),.02)
 Fix.rail(g,[Vector3(x0+.25,7.52,z0+.3),Vector3(x0+.25,7.52,z1-.3)],Fix.zinc(.6,.3))
 for z in [z0+.35,z1-.35]:Fix.pipe(g,Vector3(x0-.07,.2,z),Vector3(x0-.07,7.3,z),.055,Fix.zinc(.6,.3),"enamel",10)
 for z in [-6.,-3.4,5.2]:
  Fix.cbox(g,Vector3(14.2,8.0,z),Vector3(1.5,.95,1.1),Fix.paint("c8cbca",.35),"enamel",Basis(),.03)
  g.cyl(Vector3(14.2,8.50,z),.40,.05,"2a2d2f","trim",U,24)
 # дверь с козырьком и ступени
 Fix.cbox(g,Vector3(x0-.02,1.62,-8.2),Vector3(.10,2.16,1.06),Fix.paint("41505b",.2),"enamel",Basis(),.015)
 g.b(Vector3(x0-.08,2.12,-8.2),Vector3(.02,.62,.52),"33424c","darkglass")
 Fix.cbox(g,Vector3(x0-.55,2.86,-8.2),Vector3(1.15,.08,1.7),Fix.zinc(.58,.3),"enamel",Basis(),.01)
 for q in 3:Fix.cbox(g,Vector3(x0-.25-q*.30,.45-q*.17,-8.2),Vector3(.34,.18,1.5),Fix.conc(.6,.5),"pconc",Basis(),.015)
 var plate=Vector3(x0-.05,3.35,1.5)
 g.b(plate,Vector3(.05,.92,7.6),"f0f1ee","trim")
 g.b(plate-X*.012,Vector3(.05,.80,7.48),"16466f","trim")
 G.label(self,"NORDKAI  ·  PRÜFGELÄNDE",R.at(R.HIT)+plate-X*.05,.35,Vector3(0,-PI*.5,0),"f3f6f8").add_to_group("testnums")
func reset(s,count,crash):
 if pool:
  for child in pool.get_children():child.queue_free()
 fleets.clear()
 obstacle.visible=crash
 for n in get_tree().get_nodes_in_group("testnums"):n.visible=crash
 density=count
 if crash or count==0:return
 var rng=RandomNumberGenerator.new()
 rng.seed=336
 for lane in 4:
  var step=[200.,128.,89.,61.][count]
  var begin=fleets.size()
  var n=int(990./step)
  for j in n:
   var all=bodies.size()
   var kind=posmod(rng.randi_range(0,all-1)+int(s/776.),all)
   var big=Cars.heavy(kind)
   # на двухполосной дороге навстречу идут в основном легковые
   if lane>1 and big or lane==1 and big and rng.randf()<.8:
    while Cars.heavy(kind):kind=(kind+1)%all
    big=false
   var m=G.put(pool,bodies[kind])
   var dim=Cars.fleet_size(kind)
   var spots=Cars.light_points(Cars.FLEET[kind][2])
   Cars.crew(m,Cars.FLEET[kind][2],j*3+lane)
   var rear=dim.rear
   var dirt=G.put(m,spray_mesh,B*rear)
   var where=(j-3)*step+[48.,22.,-28.,12.][lane]+rng.randf_range(-6.,6.)
   if lane==0 and where>-46. and where<32.:where=-52.-rng.randf()*6.
   var patch=PlaneMesh.new()
   patch.size=Vector2(dim.w+.58,rear-dim.front+.62)
   var shade=G.put(m,patch,Vector3(0,.068,(rear+dim.front)*.5))
   shade.material_override=G.mats.shadow
   shade.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
   var light=G.group(m)
   for k in [-1,1]:
    var lamp=SpotLight3D.new()
    light.add_child(lamp)
    lamp.position=spots.head[int(k>0)]+Vector3(0,0,-.14)
    lamp.rotation.x=-.075
    lamp.spot_angle=27.
    lamp.spot_angle_attenuation=1.15
    lamp.spot_range=62.
    lamp.light_energy=1.7
    lamp.light_specular=.3
    lamp.light_volumetric_fog_energy=.2
    lamp.spot_attenuation=.42
    lamp.light_cull_mask=0xFFFFD
    lamp.distance_fade_enabled=true
    lamp.distance_fade_begin=52.
    lamp.distance_fade_length=23.
   fleets.append({"node":m,"next":begin+(j+1)%n,"s":s+where,"lane":lane,"v":[23.,-21.,32.,-30.][lane],"rear":rear,"front":dim.front,"model":Cars.FLEET[kind][2],"color":Cars.FLEET[kind][1],"dirt":dirt,"lamp":light,"shade":shade})
func update(dt,st):
 var s=st.s
 Cars.mood(st.sky.wet,st.sky.snow,max(st.sky.night,st.sky.dark*.7))
 for pair in blink:pair[0].visible=sin(st.clk*19.)*pair[1]>0
 spray_mat.set_shader_parameter("clock",st.clk)
 spray_mat.set_shader_parameter("strength",st.sky.wet)
 nearest=2000.
 opposing=2000.
 near_car=null
 opp_car=null
 var loud=0.
 var tune=1.
 var big=0.
 var ear=st.cam.global_position.z-st.stage.position.z
 var span=int(990./[200.,128.,89.,61.][density])*[200.,128.,89.,61.][density]
 for f in fleets:
  var v=f.v
  var dist=f.s-s
  var reverse=v<0.
  var speed_limit=lerp(1.,.61,R.band(f.s,18300.,22600.,241.))
  if s>23400:speed_limit=.64
  v*=speed_limit
  var back=230. if span>850 else 190.
  if dist< -back:f.s+=span
  elif dist>span-back:f.s-=span
  dist=f.s-s
  var hw=R.highway(f.s)
  var over=f.lane>1
  f.node.visible=(not over or (hw>.96 and abs(f.s-R.INCIDENT)>185.)) and (not over or f.s>11540)
  var fade=min(smoothstep(11540.,11670.,f.s),1.-smoothstep(17240.,17405.,f.s))
  if over:
   fade*=smoothstep(182.,282.,abs(f.s-R.INCIDENT))
  else:fade=1.
  var near_fade=smoothstep(-back,-back+58.,dist)*(1.-smoothstep(span-back-116.,span-back,dist))
  f.node.transparency=1.-near_fade*fade
  f.shade.visible=abs(dist)<118. and fade>.64
  var d=R.auto_lane(f.s) if not reverse else -R.lane(f.s)
  if over:d=sign(v)*2.429
  var blocked=abs(st.side-d)<2.13 and f.node.visible
  f.d=d
  # громкость проезжающей машины относительно камеры
  var gap=-f.s-ear
  var rel=abs(v-(st.speed if st.camera<5 or st.camera==6 else 0.))
  var near=rel*.016/(1.+gap*gap*.012)*float(f.node.visible)
  if near>loud:
   loud=near
   tune=clamp(.72+rel*.016+.10*clamp(gap*v*-.02,-1.,1.),.5,1.7)
   big=float(f.rear>4.)
  if f.has("wreck"):
   # разбитая машина скользит, крутится и остаётся на дороге
   var w=f.wreck
   w.t+=dt
   var slow=6.2*dt
   w.v=w.v.move_toward(Vector2.ZERO,slow)
   w.spin=move_toward(w.spin,0.,dt*(.5+abs(w.spin)*.8))
   w.yaw+=w.spin*dt
   w.d=clamp(w.d+w.v.y*dt,-R.edge(f.s)+1.,R.edge(f.s)-1.)
   f.s+=w.v.x*dt
   f.node.visible=abs(dist)<400.
   f.node.position=R.at(f.s,w.d)
   f.node.rotation=Vector3(R.pitch(f.s),R.yaw(f.s)+(PI if reverse else 0.)+w.yaw,0.)
   if abs(st.side-w.d)<2.1 and dist>0. and dist-f.rear<nearest:
    nearest=dist-f.rear
    ahead_speed=w.v.x
    near_car=f
   Cars.drive(f.node,-f.s if reverse else f.s,w.v.length(),1.)
   f.lamp.visible=false
   if dist<-160. or dist>500.:
    f.erase("wreck")
    Cars.heal(f.node)
   continue
  if reverse and blocked and dist>0. and dist-(4.31 if f.rear>4. else 2.15)<opposing:
   opposing=dist-(4.31 if f.rear>4. else 2.15)
   opp_car=f
  if not reverse:
   var lead=fleets[f.next]
   var diff=fposmod(lead.s-f.s,span)
   v=min(v,max(0.,(diff-lead.rear-7.5)*.81))
   if blocked and dist<0. and dist> -65.:
    v=min(v,max(0.,st.speed+(-dist-41.)*.6))
  f.s+=v*dt*cos(R.yaw(f.s))
  var pos=R.at(f.s,d)
  f.node.position=pos
  f.node.rotation=Vector3(R.pitch(f.s)*sign(v),R.yaw(f.s)+(PI if reverse else 0.),0.)
  Cars.drive(f.node,-f.s if reverse else f.s,abs(v),1. if v<f.get("was",v)-dt*.8 and dt>0. else 0.)
  f.was=v
  # дальние машины без тени от солнца: под ними остаётся мягкое пятно
  var cast=GeometryInstance3D.SHADOW_CASTING_SETTING_ON if abs(dist)<78. else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  if f.node.cast_shadow!=cast:f.node.cast_shadow=cast
  f.dirt.visible=st.sky.wet>.15 and not R.tunnel(f.s)>0. and abs(dist)<97.
  f.lamp.visible=st.lights or R.tunnel(f.s)>0.
  if f.lamp.visible and abs(dist)<140.:
   var shine=1.7*clamp(max(st.sky.night,st.sky.dark)+st.sky.grey*.16+st.sky.dawn*.06,.04,1.)
   for q in f.lamp.get_children():q.light_energy=shine
  if blocked and dist>=0 and dist-f.rear<nearest and not reverse:
   nearest=dist-f.rear
   ahead_speed=v
   near_car=f
 whoosh=whoosh.lerp(Vector2(loud,tune),min(1.,dt*9.+.02))
 heavy=lerp(heavy,big,min(1.,dt*6.))
