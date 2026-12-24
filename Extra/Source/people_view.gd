extends Node3D
# Стенд людей: python tools/run.py game res://people_view.tscn --resolution 640x360 -- full:0,1,2 face:0,1 порядок важен: d день, e вечер, n ночь с фарами включаются для следующих за ними
# full с 4 м, back сзади, face лицо, hand кисть, walk шесть фаз, run шаги подряд в движении, act занятия, lod уровни, drive водитель
const People=preload("res://people.gd")
const G=preload("res://geo.gd")
var vp
var cam
var root
var sun
var out=[]
var spot
var env
var mode="d"
func _ready():
 G.setup()
 var arg=OS.get_cmdline_user_args()
 var eve=false
 vp=SubViewport.new()
 vp.size=Vector2i(720,960)
 vp.own_world_3d=true
 vp.msaa_3d=Viewport.MSAA_4X
 vp.render_target_update_mode=SubViewport.UPDATE_ALWAYS
 add_child(vp)
 root=Node3D.new()
 vp.add_child(root)
 var w=preload("res://weather.gd").new()
 var we=WorldEnvironment.new()
 we.environment=w.look_env(eve)
 root.add_child(we)
 sun=DirectionalLight3D.new()
 sun.rotation_degrees=Vector3(-14. if eve else -40.,-137.,0)
 sun.light_energy=2.2 if eve else 3.05
 sun.light_color=Color("ffb365") if eve else Color("fff3db")
 sun.shadow_enabled=true
 sun.directional_shadow_max_distance=60.
 sun.shadow_bias=.046
 sun.shadow_normal_bias=.85
 root.add_child(sun)
 var ground=G.new()
 G.standard("viewfloor",.86,0.,"concrete",.5)
 ground.b(Vector3(0,-.5,0),Vector3(160,1,160),"b9b5ad","viewfloor")
 ground.done(root)
 cam=Camera3D.new()
 cam.fov=30.
 root.add_child(cam)
 spot=SpotLight3D.new()
 spot.light_energy=18.
 spot.spot_range=60.
 spot.spot_angle=40.
 spot.shadow_enabled=true
 spot.hide()
 cam.add_child(spot)
 spot.position=Vector3(.3,-.6,0)
 env=we.environment
 for a in arg:
  if a in ["d","e","n"]:
   mode=a
   sun.light_energy={"d":3.05,"e":2.2,"n":.03}[a]
   sun.light_color=Color("ffb365") if a=="e" else Color("fff3db")
   sun.rotation_degrees=Vector3(-14. if a=="e" else -40.,-137.,0)
   env.background_energy_multiplier=.03 if a=="n" else 1.
   env.ambient_light_energy=.05 if a=="n" else 1.
   env.sky.sky_material.set_shader_parameter("dusk",float(a=="e"))
   spot.visible=a=="n"
  var p=a.split(":")
  if p.size()<2:continue
  out=[]
  var t=Time.get_ticks_usec()
  await call("v_"+p[0].rstrip("0123456789"),Array(p[1].split(",")))
  sheet(p[0]+("" if mode=="d" else "-"+mode))
 print("QA END people")
 get_tree().quit()
func shot(eye,at,fov=30.,wait=5):
 cam.fov=fov
 cam.position=eye
 cam.look_at(at)
 for i in wait:await get_tree().process_frame
 await RenderingServer.frame_post_draw
 var im=vp.get_texture().get_image()
 im.convert(Image.FORMAT_RGB8)
 out.append(im)
func sheet(name):
 if out.is_empty():return
 var s=out[0].get_size()
 var c=mini(out.size(),7 if s.x<700 else (5 if s.x<1000 else 2))
 var im=Image.create(s.x*c,s.y*((out.size()+c-1)/c),false,Image.FORMAT_RGB8)
 for i in out.size():im.blit_rect(out[i],Rect2i(Vector2i.ZERO,s),Vector2i(i%c*s.x,i/c*s.y))
 im.save_jpg(ProjectSettings.globalize_path("res://").path_join("../checks/claude/people-%s.jpg"%name),.92)
 print("SHOT people-",name," ",im.get_size())
func one(who,act="idle",yaw=0.):
 var n=People.place(root,Vector3.ZERO,yaw,int(who),act)
 for i in 2:await get_tree().process_frame
 return n
func v_full(l):
 vp.size=Vector2i(560,1000)
 for k in l:
  var n=await one(k)
  await shot(Vector3(.9,1.55,-3.9),Vector3(0,.93,0),29.)
  n.queue_free()
func v_back(l):
 vp.size=Vector2i(560,1000)
 for k in l:
  var n=await one(k)
  await shot(Vector3(-1.5,1.5,3.7),Vector3(0,.93,0),29.)
  n.queue_free()
func v_face(l):
 vp.size=Vector2i(800,900)
 for k in l:
  var n=await one(k)
  var h=n.sk.global_transform*n.sk.get_bone_global_pose(n.sk.find_bone("eyeL")).origin
  h.x=n.sk.get_bone_global_pose(n.sk.find_bone("head")).origin.x
  await shot(h+Vector3(.28,.0,-1.05),h+Vector3(0,-.045,.06),21.)
  n.queue_free()
func v_hand(l):
 vp.size=Vector2i(700,700)
 for k in l:
  var n=await one(k)
  var h=n.sk.global_transform*n.sk.get_bone_global_pose(n.sk.find_bone("handL")).origin
  await shot(h+Vector3(-.75,.25,-.75),h+Vector3(0,-.06,0),20.)
  n.queue_free()
func v_walk(l):
 vp.size=Vector2i(560,900)
 for k in l:
  var n=await one(k,"walk",PI*.5)
  n.driven=true
  for i in 6:
   n.pl.play(n.clip,0.)
   n.pl.seek(i/6.*People.clips.get_animation(n.clip).length,true)
   await shot(Vector3(.7,1.1,-4.2),Vector3(0,.88,0),30.,3)
  n.queue_free()
func v_run(l):
 # камера стоит, человек идёт прогулкой: видно, что опорная стопа на месте
 vp.size=Vector2i(1280,720)
 for k in l:
  var n=await one(k,"walk")
  var q=n.pace()
  for i in 6:
   for j in 6:
    var s=(i*6+j)*q/30.
    n.position=Vector3(-1.6+s,0,0)
    n.rotation.y=-PI*.5
    n.walk(s)
    await get_tree().process_frame
   await shot(Vector3(0,1.,-4.6),Vector3(0,.8,0),36.,1)
  n.queue_free()
func v_act(l):
 vp.size=Vector2i(560,900)
 for k in l:
  var p=k.split("-")
  var n=await one(p[0],p[1],.0)
  for i in 3:
   if not n.driven:n.pl.advance(1.7)
   await shot(Vector3(1.3,1.6,-3.6),Vector3(0,.95,0),30.,3)
  n.queue_free()
func v_line(l):
 vp.size=Vector2i(2560,1440)
 var a=[]
 for k in People.COUNT:a.append(People.place(root,Vector3((k-6.5)*.78,0,.5*(k%2)),.2*sin(k*2.3),k,"idle"))
 await shot(Vector3(0,1.6,-9.5),Vector3(0,.95,0),40.,20)
 for n in a:n.queue_free()
func v_lod(l):
 vp.size=Vector2i(700,700)
 for k in l:
  var n=await one(k)
  for d in [4.,14.,26.,60.]:await shot(Vector3(0,1.5,-d),Vector3(0,.93,0),rad_to_deg(2.*atan(1.1/d)),4)
  n.queue_free()
func v_drive(l):
 vp.size=Vector2i(900,900)
 for k in l:
  var n=People.demo(23)
  root.add_child(n)
  var p=n.get_child(1)
  for a in [-1.2,0.,.8]:
   p.steer(a)
   n.get_child(0).rotation=Vector3(PI*.5-deg_to_rad(42.),0,0)
   await shot(Vector3(1.6,1.9,-1.4),Vector3(0,1.25,.25),34.,3)
  n.queue_free()
func v_perf(l):
 vp.size=Vector2i(1280,720)
 var t=Time.get_ticks_usec()
 People.warm()
 print("INFO warm ms ",(Time.get_ticks_usec()-t)/1000.)
 var a=[]
 t=Time.get_ticks_usec()
 for i in 14:a.append(People.place(root,Vector3(i%7-3,0,i/7*2.),0.,i,"idle" if i%2 else "talk"))
 print("INFO place ms each ",(Time.get_ticks_usec()-t)/14000.)
 cam.position=Vector3(0,1.6,-7.)
 cam.look_at(Vector3(0,1,0))
 for i in 20:await get_tree().process_frame
 var s=0.
 for i in 60:
  await get_tree().process_frame
  t=Time.get_ticks_usec()
  for n in a:n.step(.016)
  s+=(Time.get_ticks_usec()-t)/1000.
 print("INFO step 14 ms ",s/60.)
 t=Time.get_ticks_usec()
 var f=People.figure(12)
 print("INFO figure ms ",(Time.get_ticks_usec()-t)/1000.," tris ",f.surface_get_array_index_len(0)/3)
 for n in a:n.queue_free()
func v_sit(l):
 # лавка 0,47 м, как у домов, и люди на ней
 vp.size=Vector2i(900,900)
 var g=G.new()
 for i in 3:g.b(Vector3(0,.45,.13-.13*i),Vector3(3.2,.045,.115),"7a6048","grain")
 g.b(Vector3(0,.75,.19),Vector3(3.2,.3,.035),"7a6048","grain")
 var b=g.done(root)
 var a=[]
 for i in l.size():a.append(People.place(root,Vector3((i-(l.size()-1)*.5)*.72,0,0),0.,int(l[i]),"sit"))
 await shot(Vector3(1.7,1.3,-3.2),Vector3(0,.7,0),36.,8)
 await shot(Vector3(-3.2,.9,-.4),Vector3(0,.7,0),36.,3)
 b.queue_free()
 for n in a:n.queue_free()
func v_street(l):
 # как видно из кабины: 3-8 м сбоку, рост камеры 2,75 м
 vp.size=Vector2i(1920,1080)
 var a=[]
 for i in 9:a.append(People.place(root,Vector3([4.2,5.1,4.4,6.3,5.2,4.6,7.4,5.5,4.3][i],0,-3.-i*2.1),[PI,.0,PI,-PI*.5,0.,PI,.4,PI,0.][i],People.villager(i),["walk","walk","phone","idle","walk","walk","idle","walk","walk"][i]))
 await shot(Vector3(0,2.75,0),Vector3(3.6,1.4,-10.),50.,20)
 await shot(Vector3(0,2.75,-6.),Vector3(4.6,1.2,-10.5),40.,6)
 for n in a:n.queue_free()
func v_cab(l):
 # водитель в тягаче: спереди через стекло, сбоку, затем без кабины
 vp.size=Vector2i(900,700)
 var V=load("res://vehicle.gd")
 for k in l:
  var o=V.new()
  root.add_child(o)
  o.setup({"truck":int(k),"trailer":0,"paint":int(k),"rim":0,"extras":[false,false,false,true]})
  o.update(0.,0.,.02,false,false,0,1.,-1.,0.)
  var h=Vector3(-.61,2.55,-3.8)
  await shot(h+Vector3(-.8,.15,-3.2),h,34.,10)
  await shot(h+Vector3(-3.2,.2,-.5),h,30.,3)
  for m in o.outer.find_children("*","MeshInstance3D",true,false):
   if not o.driver.is_ancestor_of(m):m.transparency=.72
  await shot(h+Vector3(-1.6,.5,-2.4),h-Vector3(0,.2,0),40.,3)
  print("INFO driver ",o.driver.global_position," head ",o.driver.sk.global_transform*o.driver.sk.get_bone_global_pose(o.driver.sk.find_bone("head")).origin," vis ",o.driver.is_visible_in_tree()," layers ",o.driver.sk.get_child(0).layers)
  o.queue_free()
