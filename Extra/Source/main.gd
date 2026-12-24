extends Node3D
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
const Truck=preload("res://vehicle.gd")
const Cabin=preload("res://cab.gd")
const UI=preload("res://ui.gd")
const U=Vector3.UP
const Z=Vector3.ZERO
var cfg={"place":0,"mode":0,"weather":0,"hour":0,"camera":0,"truck":0,"trailer":0,"paint":0,"rim":0,"density":2,"pilot":false,"sway":true,"extras":[false,false,false,true],"hud":true,"slow":0,"runup":1,"angle":0,"strike":1,"quality":1}
var world=preload("res://world.gd").new()
var sky=preload("res://weather.gd").new()
var traffic=preload("res://traffic.gd").new()
var cam=Camera3D.new()
var stage=Node3D.new()
var sound=preload("res://audio.gd").new()
var fx=preload("res://precip.gd").new()
var ui=UI.new()
var probe=ReflectionProbe.new()
var crash=preload("res://crash.gd").new()
var trail_rate=0.
var sus={}
var skid=0.
var battered=false
var curtain=0.
var seat=Vector2.ZERO
var headroll=Vector2.ZERO
var car
var cab
var camera=0
var menu=true
var photo=false
var menu_angle=.81
var speed=0.
var rpm=680.
var gear=1
var s=340.
var side=1.94
var heading=0.
var trail_yaw=0.
var steer=0.
var brake=false
var throttle=0.
var engine=true
var lights=false
var wipe=false
var sig=0
var goal=0.
var destination=""
var hit=-1.
var impact_kmh=0
var clk=0.
var look=Vector2.ZERO
var fov=62.
var zoom=1.
var lean=0.
var roll=0.
var accel=0.
var orbit=.91
var free=12.
var freeze_cam=Transform3D.IDENTITY
var horn=false
var sway=0.
var elapsed=0.
var state=0
var last_probe=-300.
var capture_dir=""
var testing=""
var quitting=false
var exit_code=0
var running=false
var debug_input={}
var pending=false
var camera_hold=-1
var delta_meter=[]
var brake_hold=0.
var collision_cooldown=0.
func exit_game():
 if quitting:return
 quitting=true
 running=false
 while not world.finish_jobs():await get_tree().process_frame
 for n in [stage,fx,sound,sky]:n.queue_free()
 var F=preload("res://flora.gd")
 F.near.clear()
 F.far_quad=null
 F.leaf_mat=null
 F.bark_mat=null
 F.far_mat=null
 G.mats.clear()
 G.meshes.clear()
 G.kept.clear()
 preload("res://cars.gd").clear()
 await get_tree().process_frame
 await get_tree().process_frame
 if testing!="":print("INFO scene released")
 get_tree().quit(exit_code)
func _notification(what):
 if what==NOTIFICATION_WM_CLOSE_REQUEST:exit_game()
func _ready():
 get_tree().auto_accept_quit=false
 Engine.max_fps=0
 DisplayServer.window_set_title("NORDSPUR   /   Северный маршрут")
 for arg in OS.get_cmdline_user_args():
  if arg.begins_with("qa="):testing=arg.get_slice("=",1)
 var folder=(OS.get_executable_path().get_base_dir() if OS.has_feature("template") else ProjectSettings.globalize_path("res://"))
 capture_dir=folder.path_join(("../check" if testing=="check" else "../checks/claude") if testing!="" else "Photos").simplify_path()
 DirAccess.make_dir_recursive_absolute(capture_dir)
 print("NORDSPUR  ",DisplayServer.window_get_size(),"  ",RenderingServer.get_video_adapter_name()," / ",OS.get_user_data_dir())
 var splash=CanvasLayer.new()
 add_child(splash)
 var rect=ColorRect.new()
 rect.color=Color("10181e")
 splash.add_child(rect)
 rect.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 var title=Label.new()
 rect.add_child(title)
 title.text="N O R D S P U R"
 title.add_theme_font_size_override("font_size",49)
 title.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
 title.position.y-=43.
 var sub=Label.new()
 rect.add_child(sub)
 sub.text="E 16     /     Подготовка маршрута"
 sub.add_theme_font_size_override("font_size",20)
 sub.modulate=Color("c4ee76")
 sub.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
 sub.position.y+=28.
 await get_tree().process_frame
 await get_tree().process_frame
 if quitting:return
 if testing.begins_with("bake"):
  var oven=load("res://bake.gd").new()
  add_child(oven)
  if testing=="bake":await oven.run(self)
  else:await oven.far_trees(self)
  return
 G.keep_shaders()
 G.setup()
 if testing.begins_with("view"):
  G.mats["shadow"]=G.shader("contact")
  G.mats["enamel"]=G.shader("enamel",{"patina":G.tx("base"),"wear":G.tx("gravel")})
  G.mats["galva"]=G.shader("galva",{"stain":G.tx("base")})
  var stand=load("res://viewer.gd").new()
  add_child(stand)
  splash.queue_free()
  await stand.run(self,testing)
  return
 for n in [stage,sky,cam,sound,fx]:add_child(n)
 for n in [world,traffic,probe,crash]:stage.add_child(n)
 cam.far=17000.
 cam.near=.042
 cam.current=true
 probe.size=Vector3(210.,106.,210.)
 probe.blend_distance=48.
 probe.cull_mask=1
 probe.enable_shadows=false
 probe.max_distance=310.
 probe.intensity=1.
 probe.origin_offset=U*2.7
 probe.box_projection=true
 world.setup()
 world.sky_life()
 sky.setup(world)
 sound.setup()
 fx.setup()
 traffic.setup()
 crash.setup(self)
 var layer=CanvasLayer.new()
 add_child(layer)
 layer.add_child(ui)
 ui.setup(self)
 apply_quality()
 rebuild()
 restart()
 while world.loading:
  world.load_area(s)
  sub.text="E 16     /     Подготовка маршрута   %d%%"%int(world.progress*100.)
  await get_tree().process_frame
  if quitting:return
 get_window().title="NORDSPUR   /   Северный маршрут"
 splash.queue_free()
 running=true
 world.prewarm()
 ui.queue_redraw()
 if testing!="":
  print("TEST ",testing)
  var tester=preload("res://checks.gd").new()
  add_child(tester)
  tester.run(self,testing)
func apply_quality():
 # 0 съёмка, 1 высокое, 2 быстрое
 var q=cfg.quality
 var v=get_viewport()
 v.msaa_3d=[Viewport.MSAA_4X,Viewport.MSAA_4X,Viewport.MSAA_2X][q]
 v.screen_space_aa=Viewport.SCREEN_SPACE_AA_SMAA
 v.scaling_3d_mode=Viewport.SCALING_3D_MODE_BILINEAR if q==0 else Viewport.SCALING_3D_MODE_FSR
 v.scaling_3d_scale=[1.,1.,.77][q]
 RenderingServer.directional_shadow_atlas_set_size([8192,8192,4096][q],true)
 sky.env.ssil_enabled=q<2
 var soft=[RenderingServer.SHADOW_QUALITY_SOFT_ULTRA,RenderingServer.SHADOW_QUALITY_SOFT_HIGH,RenderingServer.SHADOW_QUALITY_SOFT_LOW][q]
 RenderingServer.directional_soft_shadow_filter_set_quality(soft)
 RenderingServer.positional_soft_shadow_filter_set_quality(soft)
 sky.env.volumetric_fog_enabled=q<2
 RenderingServer.environment_set_ssao_quality([RenderingServer.ENV_SSAO_QUALITY_HIGH,RenderingServer.ENV_SSAO_QUALITY_MEDIUM,RenderingServer.ENV_SSAO_QUALITY_LOW][q],true,.5,2,50.,300.)
 sky.sun.directional_shadow_max_distance=[240.,190.,120.][q]
 var F=preload("res://flora.gd")
 for m in [F.leaf_mat,F.bark_mat,F.far_mat]:
  m.set_shader_parameter("swap",[84.,66.,46.][q])
  m.set_shader_parameter("near_swap",[44.,36.,28.][q])
 world.herb.set_shader_parameter("reach",[112.,100.,62.][q])
func rebuild():
 # тягач делит с миром сетку водителя, поэтому сборка идёт под общим замком
 G.grab(world.node_lock)
 if car:
  stage.remove_child(car)
  world.trash.append(car)
 car=Truck.new()
 stage.add_child(car)
 car.setup(cfg)
 cab=Cabin.new()
 car.head.add_child(cab)
 cab.setup(car)
 var sp=G.put(car.box,traffic.spray_mesh,Vector3(0.,0.,11.37))
 sp.layers=4
 sp.name="PlayerMist"
 battered=false
 crash.clear_dents()
 for l in car.spots:
  l.light_projector=load("res://data/beam.png")
  l.spot_range=135.
  l.spot_angle=33.
  l.spot_angle_attenuation=.35
  l.spot_attenuation=.62
  l.light_energy=95. if cfg.extras[0] else 70.
  l.light_volumetric_fog_energy=.35
  l.light_specular=.6
  # проектор работает только вместе с тенью; сам состав свет не закрывает
  l.shadow_enabled=true
  l.light_cull_mask=0xFFFFD
  l.shadow_caster_mask=0xFFFFF&~14
  l.shadow_bias=.06
  l.shadow_blur=.7
  l.rotation=Vector3(-.055,l.rotation.y*.6,0)
 for n in car.wheels:
  var hub=n[0].get_parent()
  hub.set_meta("rest",hub.position)
 pose(0.,0.)
 world.node_lock.unlock()

func preview(name):
 if name in ["Старт","Режим","Скорость удара","Угол удара"]:
  if hit>=0:rebuild()
  restart()
 if name in ["Время","Погода"]:
  sky.set_sky(cfg.weather,cfg.hour)
  wipe=sky.rain>0
  lights=cfg.hour==2 or sky.grey>.85
 if name in ["Тягач","Полуприцеп","Окраска","Диски","Верхний свет","Защитная дуга","Маячки","Вещи в салоне","Режим","Старт"]:rebuild()
 if name=="Движение":traffic.reset(s,cfg.density,cfg.mode==2)
func new_goal():
 var next=[1840.,5770.,10360.,14500.,17650.,20230.,23430.,25580.,27730.,29975.]
 for i in next.size():
  if next[i]>s+420.:
   goal=next[i]
   destination=["Хохвальд","Фалькен","Скарвик","Вестмарк","Кирхен","Линденау","Кайфельд","Нордкай","Терминал","Северный склад"][i]
   return
 goal=29975.
 destination="Северный склад"
func restart():
 s=R.STOPS[cfg.place] if cfg.mode!=2 else R.HIT-[150.,300.,480.][cfg.runup]
 hit=-1.
 crash.clear()
 crash.arrange()
 engine=true
 sig=0
 goal=0.
 if cfg.mode==1:new_goal()
 reset_pose()
 sky.set_sky(cfg.weather,cfg.hour)
 lights=sky.night>.1 or sky.rain>.01 or sky.fog>.45
 wipe=sky.rain>0.
 cab.water=sky.rain
 world.load_area(s,true)
 traffic.reset(s,cfg.density,cfg.mode==2)
 traffic.update(0.,self)
 select(cfg.camera)
 last_probe=-300.
func shift_origin():
 var pos=Vector3.BACK*(floor(s/256.)*256.)
 var inc=pos-stage.position
 if inc.is_zero_approx():return
 stage.position=pos
 cam.position+=inc
 freeze_cam.origin+=inc
func reset_pose():
 shift_origin()
 side=R.auto_lane(s)
 heading=R.yaw(s)
 trail_yaw=R.yaw(s-4.9)
 trail_rate=0.
 sus={"p":Vector2.ZERO,"r":Vector2.ZERO,"h":Vector2.ZERO,"tr":Vector2.ZERO,"th":Vector2.ZERO,"cp":Vector2.ZERO,"cr":Vector2.ZERO}
 speed=0.
 steer=0.
 accel=0.
 roll=0.
 brake_hold=0.
 pose(0.,0.)
func begin(fresh):
 if fresh:
  sound.was_on=false
  if hit>=0:
   hit=-1.
   rebuild()
  restart()
 ui.changed=false
 ui.cold=false
 menu=false
 ui.hover=Vector2(-1,-1)
 photo=false
 select(cfg.camera)
 if cfg.mode==2:ui.note("Полигон   /   W — разгон     P — автопилот",4.)
 elif cfg.mode==1:ui.note("Доставка   •   "+destination,3.)
 else:ui.note("W — газ    •    P — автопилот    •    Esc — меню",3.)
func select(i):
 camera=i
 cfg.camera=i
 look=Vector2.ZERO
 zoom=1.
 lean=0.
 if i==5:
  cam.position=stage.position+R.at(s+43.,R.edge(s+43.)+1.4,1.98)
  cam.look_at(stage.position+R.at(s+31.,R.lane(s+31.),1.81))
  freeze_cam=cam.transform
 if i==7:
  if menu or cam.global_position.distance_to(car.rig.global_position)>80. or cab.visible:
   cam.global_position=car.rig.to_global(Vector3(-5.,3.7,-10.))
   cam.look_at(car.rig.global_position+U*1.993)
  look=Vector2(cam.rotation.y,cam.rotation.x)
  cam.fov=55.
 if not menu:ui.note(UI.CAMERA[i])
func key(code):
 return debug_input.get(code,false) if testing!="" else Input.is_physical_key_pressed(code)
func _input(e):
 if not running:return
 if e is InputEventKey and e.pressed and not e.echo and e.physical_keycode==KEY_F11:
  get_window().mode=Window.MODE_WINDOWED if get_window().mode==Window.MODE_FULLSCREEN else Window.MODE_FULLSCREEN
  return
 if menu:
  ui.event(e)
  return
 if e is InputEventKey and e.pressed and not e.echo:
  var k=e.physical_keycode
  if k>=KEY_1 and k<=KEY_8:select(k-KEY_1)
  match k:
   KEY_ESCAPE:
    if photo:toggle_photo()
    else:
     menu=true
     menu_angle=.81
     Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
   KEY_E:
    if hit<0 and camera!=7:
     engine=not engine
     cfg.pilot=false
     ui.note("Двигатель запущен" if engine else "Двигатель заглушён")
   KEY_P:
    if hit>=0:return
    cfg.pilot=not cfg.pilot
    if cfg.pilot and hit<0:engine=true
    ui.note("Автопилот включён" if cfg.pilot else "Ручное управление")
   KEY_T:
    if hit<0 and not battered:reset_pose()
    elif hit<0:
     rebuild()
     reset_pose()
    else:
     hit=-1.
     rebuild()
     restart()
   KEY_Q:
    if camera!=7:sig=0 if sig==-1 else -1
   KEY_Z:sig=0 if sig==1 else 1
   KEY_B:sig=0 if sig==2 else 2
   KEY_X:wipe=not wipe
   KEY_L:lights=not lights
   KEY_F2:cfg.hud=not cfg.hud
   KEY_M:
    sound.mute=not sound.mute
    ui.note("Звук выключен" if sound.mute else "Звук включён")
   KEY_F5:
    cfg.weather=(cfg.weather+1)%8
    if cfg.weather==7:cfg.hour=1
    sky.set_sky(cfg.weather,cfg.hour,cfg.weather==7)
    wipe=sky.rain>0.
    lights=sky.grey>.72 or sky.night>.1
    ui.note(UI.WEATHER[cfg.weather])
   KEY_F6:
    cfg.hour=(cfg.hour+1)%3
    sky.set_sky(cfg.weather,cfg.hour,false)
    lights=cfg.hour!=0 or sky.grey>.72
    ui.note(UI.DAY[cfg.hour])
   KEY_J:
    cfg.sway=not cfg.sway
    ui.note("Качка включена" if cfg.sway else "Качка выключена")
   KEY_K:
    cfg.slow=(cfg.slow+1)%3
    ui.note("Скорость сцены  "+ui.value("Скорость сцены"))
   KEY_F:toggle_photo()
   KEY_F12:save_photo()
   KEY_HOME:select(camera)
 if e is InputEventMouseButton:
  if e.button_index==MOUSE_BUTTON_LEFT:Input.mouse_mode=Input.MOUSE_MODE_CAPTURED if e.pressed else Input.MOUSE_MODE_VISIBLE
  if e.pressed:
   if e.button_index==MOUSE_BUTTON_MIDDLE:select(camera)
   if e.button_index==MOUSE_BUTTON_WHEEL_UP or e.button_index==MOUSE_BUTTON_WHEEL_DOWN:
    var factor=1.15 if e.button_index==MOUSE_BUTTON_WHEEL_UP else 1./1.15
    if camera==7 and not e.ctrl_pressed:free=clamp(free*factor,.41,118.)
    else:zoom=clamp(zoom*factor,.77,4.7)
 if e is InputEventMouseMotion and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
  look.x-=e.relative.x*.003/zoom
  look.y=clamp(look.y-e.relative.y*.0026/zoom,-1.47,1.46)
func toggle_photo():
 photo=not photo
 if photo:
  camera_hold=camera
  if camera==0:select(1)
  if camera_hold==0:
   cam.position=car.rig.to_global(Vector3(-6.,3.21,-11.))
   cam.look_at(car.rig.global_position+U*1.84)
   cab.visible=false
  select(7)
 else:select(camera_hold)
func save_photo():
 ui.visible=false
 await RenderingServer.frame_post_draw
 get_viewport().get_texture().get_image().save_png(capture_dir.path_join("Nordspur-"+str(Time.get_unix_time_from_system())+".png"))
 ui.visible=true
 ui.note("Кадр сохранён в Photos")
func drive(dt):
 var previous=speed
 var r=R.yaw(s)
 var auto=cfg.pilot
 var left=key(KEY_A) or key(KEY_LEFT)
 var right=key(KEY_D) or key(KEY_RIGHT)
 var pedal=key(KEY_W) or key(KEY_UP)
 var stop=key(KEY_S) or key(KEY_DOWN)
 if camera==7:
  left=false
  right=false
  pedal=false
  stop=false
 if (pedal or left or right or stop or key(KEY_SPACE)) and hit<0:
  cfg.pilot=false
  auto=false
 horn=key(KEY_H)
 if hit>=0:
  hit+=dt
  rpm=move_toward(rpm,0.,dt*3900.)
  car.update(dt,speed*dt,steer,true,lights or sky.inside or hit<4.,2,clk,-1.,0.)
  crash.step(dt)
  return
 var target=[30.,60.,90.][cfg.strike]/3.6+.02 if cfg.mode==2 else [19.9,19.5,24.3,14.4,16.9][R.region(s)]
 if traffic.nearest<72.:target=min(target,max(.0,traffic.ahead_speed+(traffic.nearest-28.)*.39))
 if auto:target=min(target,max(0.,sqrt(7.*max(0.,R.FINISH-3.-s))))
 throttle=clamp((target-speed)*.61,0.,1.) if auto else float(pedal)
 brake=(auto and target<speed-.47) or stop or key(KEY_SPACE)
 if not engine:throttle=0.
 if stop and abs(speed)<.25:brake_hold+=dt
 elif not stop:brake_hold=0.
 var reverse=stop and engine and brake_hold>.41
 if reverse:brake=false
 var shift=clampi(1+int(abs(speed)*.379),1,12)
 gear=-1 if speed<-.12 else shift
 rpm=lerp(rpm,0. if not engine else clamp(645.+abs(speed)*535./pow(1.272,shift-1)+throttle*163.,620.,2110.),min(1.,dt*9.2))
 var engine_force=[2.19,2.4,2.06][car.type]*[1.,.92,.98,.89][car.trailer]*(2.6 if cfg.mode==2 else 1.)
 if brake:speed=move_toward(speed,0.,dt*(8.41 if key(KEY_SPACE) else 5.612)*(1.-sky.wet*.18-sky.snow*.37))
 elif reverse:speed=max(-4.2,speed-dt*1.86)
 else:
  speed+=dt*(throttle*engine_force/(1.+.037*abs(speed))-.00102*speed*abs(speed))
  speed=move_toward(speed,0.,dt*.21)
  if speed>1.8:speed-=dt*7.7*sin(R.pitch(s))
 speed=clamp(speed,-4.2,32.6)
 accel=lerp(accel,(speed-previous)/max(.001,dt),min(1.,dt*6.))
 var angle=0.
 if auto:
  var future=7.1+abs(speed)*.41
  var a=R.at(s,side)
  var b=R.at(s+future,R.auto_lane(s+future))
  var desired=-atan2(b.x-a.x,future)
  angle=clamp(2.*wrapf(heading-desired,-PI,PI)*3.65/future,-.32,.32)
 else:angle=(float(right)-float(left))*.49/(1.+.034*speed*speed)
 steer=lerp(steer,angle,min(1.,dt*(5.6 if not auto else 8.7)))
 # сцепление: на мокром и снегу передок соскальзывает раньше
 var grip=5.6*(1.-sky.wet*.25-sky.snow*.55)
 var limit=atan(grip*3.65/max(1.,speed*speed))
 skid=lerp(skid,clamp(abs(steer)/max(.001,limit)-1.,0.,1.),min(1.,dt*8.))
 var bite=clamp(steer,-limit,limit)
 var dist=speed*dt
 heading-=dist*tan(bite)/3.65
 heading=r+clamp(wrapf(heading-r,-PI,PI),-.81,.81)
 var oldx=R.at(s,side).x
 s=clamp(s+cos(heading)*dist,4.,R.FINISH)
 side=(oldx-sin(heading)*dist-R.x(s))*cos(R.yaw(s))
 var edge=R.edge(s)-1.11
 var minside=1.64 if R.highway(s)>.86 else -edge
 if side<minside or side>edge:
  var over=side>edge
  side=clamp(side,minside,edge)
  var push=wrapf(heading-R.yaw(s),-PI,PI)
  if abs(push)>.004 and abs(speed)>2.:crash.rail(1 if over else -1,abs(sin(push))*abs(speed),dt)
  heading=R.yaw(s)+push*exp(-dt*9.)
  speed=move_toward(speed,0.,dt*(1.2+min(6.,abs(sin(push))*abs(speed)*2.2)))
 collision_cooldown=max(0.,collision_cooldown-dt)
 if cfg.mode!=2 and collision_cooldown<=0.:
  if traffic.opposing<5.18 and traffic.opp_car:
   collision_cooldown=1.1
   crash.bump(traffic.opp_car,speed+abs(traffic.opp_car.v),true)
  elif traffic.nearest<5.18 and traffic.near_car and speed>traffic.ahead_speed+.2:
   collision_cooldown=.6
   crash.bump(traffic.near_car,speed-traffic.ahead_speed,false)
 if abs(s-R.INCIDENT)<38 and side>3.625:
  side=3.32
  heading=0.
  speed*=.43
  ui.note("Объезд по левой полосе")
 if cfg.mode==2 and s>R.HIT-30.:
  pose(0.,0.)
  if crash.reaches():
   impact_kmh=roundi(speed*3.6)
   hit=.0
   engine=false
   cfg.pilot=false
   sound.fx("impact")
   crash.begin(impact_kmh)
   ui.note("Удар  •  %d км/ч  •  %s     T — повтор"%[impact_kmh,crash.ANGLES[cfg.angle]],10.)
   return
 if goal>0 and s>=goal:
  ui.note("Груз доставлен   /   "+destination,6.)
  goal=0.
  cfg.mode=0
 if s>=R.FINISH-.32 or (auto and s>R.FINISH-6. and speed<1.):
  speed=0.
  cfg.pilot=false
  ui.note("Маршрут пройден    •    Esc — новый рейс",6.)
 # прицеп: инерция рыскания, на скорости и скользкой дороге раскачивается дольше
 var want=sin(heading-trail_yaw)*speed/9.41
 var stiff=(9.5/(1.+abs(speed)*.13))*(1.-sky.wet*.22-sky.snow*.45)
 trail_rate+=(want-trail_rate)*min(1.,stiff*dt)
 trail_yaw+=trail_rate*dt
 trail_yaw=heading+clamp(wrapf(trail_yaw-heading,-PI,PI),-1.11,1.11)
 suspend(dt,-speed*speed*tan(bite)/3.65)
 pose(dt,dist)
func bump_at(z,k):
 # микропрофиль дороги под колесом, м
 var q=s-z
 return (.0055*sin(q*.83+k*.7)+.0038*sin(q*1.91+k*1.9)+.0026*sin(q*4.3+k*3.1)+.012*pow(max(0.,sin(q*.043+k)),12.)*sin(q*2.7))*min(1.,abs(speed)*.2)
func spring(v,target,w,z,dt):
 v.y+=((target-v.x)*w*w-v.y*2.*z*w)*dt
 v.x+=v.y*dt
 return v
func suspend(dt,lateral):
 if sus.is_empty():return
 var f=(bump_at(-3.65,0.)+bump_at(-3.65,1.))*.5
 var b=(bump_at(0.,0.)+bump_at(0.,1.))*.5
 var skew=bump_at(-1.8,1.)-bump_at(-1.8,0.)
 var dive=clamp(accel,-9.,4.)
 sus.p=spring(sus.p,dive*.0052+(f-b)/3.65*1.3,9.4,.24,dt)
 sus.r=spring(sus.r,-lateral*.0125*-1.+skew*.45,8.2,.22,dt)
 sus.h=spring(sus.h,(f+b)*.5*1.2,10.5,.26,dt)
 sus.cp=spring(sus.cp,dive*.0042+(f-b)*.16,7.1,.20,dt)
 sus.cr=spring(sus.cr,lateral*.0065+skew*.35,6.4,.20,dt)
 var t=(bump_at(9.4,0.)+bump_at(9.4,1.))*.5
 sus.tr=spring(sus.tr,lateral*.0155+(bump_at(9.4,1.)-bump_at(9.4,0.))*.5,5.6,.20,dt)
 sus.th=spring(sus.th,t*1.3-dive*.004,7.5,.22,dt)
 roll=sus.cr.x
func pose(dt,dist):
 if hit>=0.:return
 var on=float(cfg.sway) if not sus.is_empty() else 0.
 var p=sus.p.x*on if on>0. else 0.
 var q=sus.r.x*on if on>0. else 0.
 var y=sus.h.x*on if on>0. else 0.
 var tr=sus.tr.x*on if on>0. else 0.
 var ty=sus.th.x*on if on>0. else 0.
 var ground=R.at(s,side)
 car.rig.position=ground+U*y
 car.rig.rotation=Vector3(R.pitch(s+1.78)+p,heading,q)
 car.box.position=ground+U*y
 car.box.rotation=Vector3(R.pitch(s-5.)-(ty-y)/9.4,trail_yaw,tr)
 for w in car.wheels:
  var hub=w[0].get_parent()
  var o=hub.get_meta("rest",hub.position)
  var front=hub.get_parent()==car.rig
  # колесо остаётся на дороге, кузов ходит над ним
  if front:hub.position.y=o.y-y+o.z*p-o.x*q
  else:hub.position.y=o.y-y-o.z*(ty-y)/9.4-o.x*tr
 car.update(dt,dist,steer,brake,lights or sky.inside,sig,clk,-1.,roll if cfg.sway else .0)
 if on>0.:car.head.rotation.x=sus.cp.x
func frame_camera(dt):
 var internal=camera==0 and not menu
 cab.update(dt if not photo and not menu else 0.,self,internal)
 cam.near=.034 if internal else .081
 cam.cull_mask=0xFFFFF&~8 if internal else 0xFFFFF&~2
 cam.h_offset=0.
 var a=car.rig
 if menu:
  menu_angle+=dt*.046
  var t=.617+.197*sin(menu_angle)
  var p=a.to_global(Vector3(-12.*sin(t),3.12,-4.2-9.*cos(t)))
  cam.position=p
  cam.look_at(a.to_global(Vector3(0,1.87,1.16)))
  cam.rotate_y(.299)
  cam.fov=40.5
  return
 var lens=[63.,41.,35.,71.,65.,45.,38.,55.][camera]
 if camera==0:
  lean=move_toward(lean,float(key(KEY_SHIFT)),dt*4.)
  var wobble=0.
  var tilt=0.
  if cfg.sway and not sus.is_empty() and hit<0.:
   # голова на пневмокресле: медленно догоняет кабину, мелкая дрожь от дороги почти гасится
   seat=spring(seat,sus.h.x*1.5+sus.cp.x*.8,7.4,.42,dt if not menu and not photo else 0.)
   headroll=spring(headroll,sus.cr.x*.9,6.2,.45,dt if not menu and not photo else 0.)
   wobble=clamp(seat.x-sus.h.x*.35,-.016,.016)+sin(clk*21.)*sin(clk*5.3)*.00022*min(1.,abs(speed)*.1)
   tilt=clamp(headroll.x,-.03,.03)
  var nod=accel*.006 if cfg.sway else 0.
  var head=Vector3(-.847*lean,wobble,.094+nod)+crash.jolt
  cam.global_transform=cab.global_transform*Transform3D(Basis.from_euler(Vector3(-.147+look.y+wobble*.22,look.x+lean*.68,tilt*.35)),head+Vector3(tilt*.25,0,0))
 elif camera==1 or camera==2 or camera==6:
  if camera==6 and not photo:orbit+=dt*.179
  var back=camera==1
  var loc=Vector3(-4.45,5.25,22.6) if back else Vector3(-6.43,2.975,-13.35)
  var target=Vector3(0.,1.84,5.23 if back else -.67)
  if camera==6:
   target=Vector3(0.,1.72,3.2)
   loc=target+Vector3(16.61*sin(orbit),3.386,16.61*cos(orbit))
  if cfg.mode==2 and camera==2:
   loc=Vector3(-8.94,2.44,-7.1)
   target=Vector3(0.,1.35,-2.9)
   lens=47.
  var parent=car.box if back else a
  var base=parent.global_transform if hit<0. else crash.steady(parent)
  var center=base*target
  var offset=(loc-target).rotated(U,look.x)
  var dir=U.cross(offset).normalized()
  offset=offset.rotated(dir,clamp(look.y,-.13,1.31))
  cam.position=base*(target+offset)
  cam.look_at(center)
 elif camera==3 or camera==4:
  var pos=Vector3(-2.12,.80,-1.35) if camera==3 else Vector3(0.,4.362,-4.031)
  cam.global_transform=a.global_transform*Transform3D(Basis.from_euler(Vector3(-.244+look.y,look.x-(.142 if camera==3 else 0.),0)),pos)
 elif camera==5:
  cam.transform=freeze_cam
  cam.rotate_y(look.x)
  cam.rotate_object_local(Vector3.RIGHT,look.y)
 else:
  cam.rotation=Vector3(look.y,look.x,0)
  var d=Vector3(float(key(KEY_D))-float(key(KEY_A)),float(key(KEY_E))-float(key(KEY_Q)),float(key(KEY_S))-float(key(KEY_W)))
  cam.position+=cam.basis*d.normalized()*free*dt*(3.25 if key(KEY_SHIFT) else 1.)
  if cam.position.distance_to(a.global_position)>590.:cam.position=a.global_position+(cam.position-a.global_position).limit_length(590.)
 cam.fov=lerp(cam.fov,lens/zoom,min(1.,dt*12.))
func _process(real_delta):
 if not running:return
 var dt=min(real_delta,.067)
 elapsed+=dt
 ui.duration-=dt
 ui.queue_redraw()
 var step=dt*[1.,.5,.2][cfg.slow] if not menu and not photo else 0.
 clk+=step
 shift_origin()
 world.load_area(s)
 if world.loading:
  # пока участки строятся, время в игре стоит, на экране ход загрузки
  curtain=1.
  clk-=step
  sky.tick(0.,s)
  frame_camera(0.)
  sound.update(self,camera==0,true)
  return
 curtain=max(0.,curtain-dt*2.6)
 sky.tick(step,s)
 traffic.update(step,self)
 crash.loose(step)
 # днём фары почти не видны на асфальте
 var gloom=clamp(max(sky.night,sky.dark)+sky.grey*.10+sky.dawn*.06,.03,1.)
 for l in car.spots:l.light_energy=(95. if cfg.extras[0] else 70.)*gloom
 world.move_props(step,s)
 if step:
  for i in ceili(step/.013):drive(step/ceili(step/.013))
 else:pose(0.,0.)
 if abs(s-last_probe)>46.:
  probe.position=R.at(s,0.,1.72)
  last_probe=s
 frame_camera(dt)
 car.box.get_node("PlayerMist").visible=sky.wet>.11 and not sky.inside and abs(speed)>2.
 fx.update(self)
 sound.update(self,camera==0 and not menu,menu or photo)

