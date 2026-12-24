extends "res://drive.gd"
var help_open=false
var grab=false
var old_mode=1
var photo_name=""
var sim_frames=0
var ready_to_drive=false
var veil=0.
var last_us=0
var arc=PackedFloat32Array()
func km(q):
 var t=clampf(q*.2,0.,arc.size()-1.)
 var i=int(t)
 return lerpf(arc[i],arc[mini(i+1,arc.size()-1)],t-i)*.001
func _ready():
 get_tree().auto_accept_quit=false
 var distance=0.
 arc.append(0.)
 for q in range(5,30001,5):
  distance+=base(q).distance_to(base(q-5))
  arc.append(distance)
 print("Road centreline m = ",distance)
 print("NR • ",RenderingServer.get_video_adapter_name()," / ",get_viewport().size," / ",AudioServer.output_device)
 if OS.get_cmdline_user_args().size():
  test=OS.get_cmdline_user_args()[0]
  DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_NO_FOCUS,true)
 elif DisplayServer.get_name()!="headless" and not "--windowed" in OS.get_cmdline_args():DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN)
 add_child(eye)
 add_child(tr)
 add_child(semi)
 desk=Desk.new()
 resources()
 finish_car()
 climate_init()
 climate()
 audio=preload("res://engine.gd").new()
 audio.sim=self
 add_child(audio)
 rebuild()
 spawn_flow()
 ui=preload("res://interface.gd").new()
 var layer=CanvasLayer.new()
 add_child(layer)
 layer.add_child(ui)
 ui.sim=self
 ui.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 init_capture()
 pond_init()
 town_mat("glasslit")
 town_wall()
 ivy_green()
 chimney_smoke().free()
 for who in CAST:dressed(who)
 for c in BOXES+["ffffff","26567c","d49a16"]:port_paint(c)
 # shared meshes are prepared once, the workers only place them
 for n in ["ship","rotor"]:rig(n)
 for n in ["drone_rock_01","drone_rock_02","mountainside","boulder_01"]:asset(n)
 for i in 6:asset("rock_moss_set_01_rock0%d"%(i+1))
 pbr("aerial_grass_rock",1.2,"e8c98a")
 shapes_bale()
 sea_shape()
 for m in [concrete,pbr("concrete_wall_008",3.4,"9a978f",.9)]:inside_out(m)
 for n in ["house0","house1","house2","house3","house4","chalet","church","sts","rtg","shed","mast"]:silhouette(n)
 for n in ["curtain","box","flat","wheel_front","saloon","estate","hatch","suv","van"]:baked(n)
 for n in ["cargobox","cargolow"]:
  var warm=node(self)
  stacks(warm,n,[[Transform3D.IDENTITY,Color.WHITE]])
  warm.free()
 var warm_=node(self) # the harbour machines are assembled once before the drive
 stacker(warm_)
 tyre_shape()
 warm_.free()
 if test!="route":
  for i in clampi(OS.get_processor_count()/3,2,4):
   var hand=Hand.new()
   hand.maker=preload("res://places.gd").new()
   hand.maker.adopt(self)
   crew.append(hand)
 for a in OS.get_cmdline_user_args():
  if a.begins_with("out="):shot_dir=a.split("=")[1]
  if a.begins_with("quality="):quality=int(a.split("=")[1])
 start_at(0)
 set_quality(quality)
 ready_to_drive=true
 traffic(0.)
 roll(0.)
 climate_tick(0.)
 if test=="route":
  set_process(false)
  verify_route()
 elif test!="":evaluate()
func retry():
 rebuild()
 start_at(location)
 pilot=true
func rebuild():
 dented=false
 body()
 cab()
 climate()
 if ready_to_drive:set_quality(quality)
func select_option(page,i,n):
 if page==0:
  match i:
   0:
    if crashed>=0:rebuild()
    station=0
    start_at(posmod(location+n,locations.size()))
    if crash:pilot=true;cargo=3;rebuild();choose_view(2)
   1:choose_view(posmod(mode+n,8))
   2:
    weather=posmod(weather+n,8)
    if weather==7:tod=1
    climate()
    wet=1. if weather in [4,5,7] else 0.
   3:tod=posmod(tod+n,4);climate()
   4:model=posmod(model+n,3);paint=model;rebuild()
   5:cargo=posmod(cargo+n,4);rebuild()
   6:
    if crash:hit_speed=posmod(hit_speed+n,3);retry()
    else:density=posmod(density+n,4);set_traffic()
   7:pilot=not pilot
   8:shake=not shake
   10:set_quality(posmod(quality+n,3))
   9:
    if crash:hit_kind=posmod(hit_kind+n,4);retry()
    else:
     var jobs=[0]
     for j in range(1,5):
      if j*6000+600>s+30:jobs.append(j)
     station=jobs[posmod(jobs.find(station)+n,jobs.size())]
     destination=station*6000.+600. if station!=0 else -1.
 else:
  match i:
   0:model=posmod(model+n,3);paint=model
   1:cargo=posmod(cargo+n,4)
   2:paint=posmod(paint+n,colors.size())
   3:rims=posmod(rims+n,3)
   _:options[i-4]=not options[i-4]
  rebuild()
 traffic(0.)
 roll(0.)
 climate_tick(0.)
var leaving=false
func leave(code=0):
 # workers may be waiting for the render queue, so they are drained before the engine goes down
 if leaving:return
 leaving=true
 drain()
 get_tree().quit(code)
func drain():
 for hand in crew:
  while hand.thread.is_started() and hand.thread.is_alive():
   serve()
   OS.delay_msec(1)
  if hand.thread.is_started():hand.thread.wait_to_finish()
 if forge.is_started():forge.wait_to_finish()
func _exit_tree():
 drain()
 for w in assembly:
  if w.at==0:w.root.free()
 assembly.clear()
 for hand in crew:
  for c in hand.maker.chunks.values():c.free()
  for k in ["tr","semi","eye"]:hand.maker.get(k).free()
  hand.maker.free()
 crew.clear()
func resume():
 if loading:return
 menu=false
 help_open=false
 choose_view(mode)
 keys.clear()
 Input.mouse_mode=Input.MOUSE_MODE_HIDDEN
var cam_probe
func init_capture():
 cam_probe=ReflectionProbe.new()
 cam_probe.size=v(152,64,152)
 cam_probe.cull_mask=1
 cam_probe.intensity=.967
 cam_probe.box_projection=false
 cam_probe.ambient_mode=ReflectionProbe.AMBIENT_DISABLED
 cam_probe.enable_shadows=false
 cam_probe.max_distance=700.
 cam_probe.blend_distance=12.
 add_child(cam_probe)
 cam_probe.position=tr.to_global(v(0,6.5,-7.))
func snap():
 var was=ui.visible
 ui.hide()
 await RenderingServer.frame_post_draw
 var path=OS.get_executable_path().get_base_dir().path_join("Photos")
 DirAccess.make_dir_recursive_absolute(path)
 var ret=get_viewport().get_texture().get_image().save_png(path+"/NR-"+str(Time.get_unix_time_from_system())+".png")
 ui.visible=was
 if ret==OK:arrival="Снимок сохранён в Photos"
func _notification(what):
 if what==NOTIFICATION_WM_CLOSE_REQUEST:leave(0)
 if what==NOTIFICATION_APPLICATION_FOCUS_OUT:keys.clear();grab=false
func _input(e):
 if not ready_to_drive:return
 if e is InputEventKey and not e.echo:
  if e.physical_keycode>=KEY_A and e.physical_keycode<=KEY_Z:
   e=e.duplicate()
   e.keycode=e.physical_keycode
  keys[e.keycode]=e.pressed
  if e.pressed:
   match e.keycode:
    KEY_F11:DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED if DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_FULLSCREEN else DisplayServer.WINDOW_MODE_FULLSCREEN)
    KEY_F1:help_open=not help_open;return
 if menu:
  if e is InputEventKey and e.pressed and not e.echo and e.keycode>=KEY_1 and e.keycode<=KEY_8:
   select_option(0,0,e.keycode-KEY_1-location)
  else:ui.handle(e)
  return
 if e is InputEventKey and e.pressed and not e.echo:
  var k=e.keycode
  if k>=KEY_1 and k<=KEY_8:choose_view(k-KEY_1)
  match k:
   KEY_ESCAPE:
    if photo:photo=false;choose_view(old_mode)
    elif help_open:help_open=false
    else:menu=true;grab=false;Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
   KEY_P:pilot=not pilot;engine=true
   KEY_E:
    if mode!=7:
     engine=not engine
     pilot=false
     audio.fx("start" if engine else "end")
   KEY_Q,KEY_R:
    if mode!=7:
     var sign_dir=-1 if k==KEY_Q else 1
     blinker=0 if blinker==sign_dir else sign_dir
   KEY_L:beam=not beam
   KEY_V:wiper=not wiper
   KEY_C:choose_view((mode+1)%8)
   KEY_J:clean=not clean
   KEY_T:slow=not slow
   KEY_B:shake=not shake
   KEY_F:
    photo=not photo
    if photo:old_mode=mode;choose_view(7)
    else:choose_view(old_mode)
   KEY_F12:snap()
   KEY_F5:
    weather=(weather+1)%8
    if weather==7:tod=1;wet=1.
    climate()
   KEY_F6:tod=(tod+1)%4;climate()
   KEY_BACKSPACE:
    if crash:retry()
    else:
     rebuild()
     start_at(location)
    station=0
 if e is InputEventMouseButton:
  if e.button_index==MOUSE_BUTTON_LEFT:
   grab=e.pressed
   Input.mouse_mode=Input.MOUSE_MODE_CAPTURED if grab else Input.MOUSE_MODE_HIDDEN
  if e.button_index==MOUSE_BUTTON_RIGHT:
   if mode==7:eye.look_at(tr.position+UP*2);free_angle=Vector2(eye.rotation.y,eye.rotation.x)
   else:choose_view(mode)
  if e.pressed and e.button_index in [MOUSE_BUTTON_WHEEL_UP,MOUSE_BUTTON_WHEEL_DOWN]:
   var z=1.16 if e.button_index==MOUSE_BUTTON_WHEEL_UP else .862
   if mode==7 and not down(KEY_CTRL):free_speed=clamp(free_speed*z,.4,142.)
   else:zoom=clamp(zoom*z,.72,3.8)
 if e is InputEventMouseMotion and grab:
  if mode==7:
   free_angle-=e.relative*.003/zoom
   free_angle.y=clamp(free_angle.y,-1.56,1.56)
  else:
   cam_yaw-=e.relative.x*.003/zoom
   cam_pitch=clamp(cam_pitch-e.relative.y*.003/zoom,-1.31,1.27)
func _process(delta):
 if not ready_to_drive or leaving:return
 var now_us=Time.get_ticks_usec()
 var dt=minf((now_us-last_us)*1e-6,.085)
 if OS.has_feature("movie"):dt=1./60. # recorded passes run on a fixed step
 last_us=now_us
 Engine.time_scale=0. if menu or photo else (.22 if slow else 1.)
 if not loading:harvest(1.2)
 if loading:
  harvest(9.)
  dispatch()
  if near_ready():loading=false
 veil=move_toward(veil,1. if loading else 0.,dt*(8. if loading else 1.6))
 if not menu and not photo and not loading:
  var h=minf(dt,.05)*(.22 if slow else 1.)
  clock+=h
  drive(h)
  climate_tick(h)
  animate_places()
 if menu:
  eye.cull_mask=3
  eye.fov=35
  var t=Time.get_ticks_msec()*.000112
  eye.position=tr.to_global(v(-5.01+sin(t)*.6,2.55+cos(t)*.36,-9.1))
  eye.look_at(tr.to_global(v(1.828,1.9,1.33)))
  for m in mirrors:m[1].render_target_update_mode=SubViewport.UPDATE_DISABLED
 else:
  camera_tick(dt)
  if eye.cull_mask!=5:
   for m in mirrors:m[1].render_target_update_mode=SubViewport.UPDATE_DISABLED

 RenderingServer.global_shader_parameter_set("eye_pos",eye.global_position)
 RenderingServer.global_shader_parameter_set("beat",Vector2(Engine.get_process_frames()%32,get_window().size.x))
 pond_tick()
 if cam_probe.global_position.distance_to(tr.position)>28:
  cam_probe.position=tr.to_global(v(0,6.5,-7.))
 audio.tick()
 ui.queue_redraw()
 sim_frames+=1
 if sim_frames%200==0 and test!="":print("frame ",sim_frames," s ",s," v ",speed*3.6," fps ",Engine.get_frames_per_second()," draw ",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
var shot_dir="../work/claude/shots/"
func take(file,wait=.54):
 while loading or veil>.01:await get_tree().process_frame
 await get_tree().create_timer(wait,true,false,true).timeout
 await RenderingServer.frame_post_draw
 var view=get_viewport()
 var path=shot_dir+file+".jpg"
 var err=view.get_texture().get_image().save_jpg(path,.938)
 print("audio dB=",AudioServer.get_bus_peak_volume_left_db(0,0)," filter=",audio.filter.cutoff_hz," delay=",audio.echo.tap1_level_db," rain=",audio.stems.rain.volume_db," exp=",env.tonemap_exposure)
 print(file," #" ,sim_frames," err=",err," s=",s," off=",off," v=",speed," rpm=",rpm," fov=",eye.fov," fps=",Engine.get_frames_per_second()," steer=",steer," hub=",eye.unproject_position(hub.global_position) if mode==0 else Vector2.ZERO)
func key(code,on=true):
 var e=InputEventKey.new()
 e.pressed=on
 e.keycode=code
 _input(e)
func verify_route():
 menu=false
 pilot=true
 density=2
 station=4
 destination=24600.
 s=16.
 off=lane(s)
 heading=yaw(s)
 trailer_yaw=heading
 speed=20.
 set_traffic()
 place_rig()
 var travelled=0.
 var maxerr=0.
 var old=tr.position
 var seams=0
 var maxangle=0.
 for i in 48000:
  drive(.055)
  maxerr=max(maxerr,abs(off-lane(s)))
  maxangle=max(maxangle,abs(trailer_yaw-heading))
  if tr.position.distance_to(old)<100.:travelled+=tr.position.distance_to(old) # an origin shift is not a distance
  old=tr.position
  if i%600==0:
   print("route ",s," v ",speed," off ",off," error ",maxerr," m ",travelled)
   await get_tree().process_frame
  if s>=finish:break
 for p in audio.stems.values():p.stop()
 await get_tree().process_frame
 print("ROUTE-RESULT s ",s," v ",speed," max lane error ",maxerr," metres ",travelled," angle ",maxangle," jobs ",job_count)
 leave(0)
func jump(q,v0=20.):
 s=q
 region=reg(s)
 off=lane(s)
 heading=yaw(s)
 trailer_yaw=yaw(s-6.)
 speed=v0
 steer=0.
 stream(true)
 set_traffic()
 calm()
 place_rig()
func probe():
 # name:s:view:weather:time:truck:trailer[:yaw[:seconds]]
 menu=false
 clean=true
 for spec in OS.get_cmdline_user_args().slice(1):
  if "=" in spec:continue
  var p=spec.split(":")
  if p[0].begins_with("hit"):
   # hitNAME:kind:speed:view:truck:trailer
   hit_kind=int(p[1]);hit_speed=int(p[2]);model=int(p[4]);paint=model;cargo=int(p[5])
   weather=1;tod=0;wet=0.
   rebuild()
   start_at(7)
   pilot=true
   choose_view(int(p[3]))
   s=wall_s-70.;speed=HIT_SPEEDS[hit_speed]/3.6
   heading=yaw(s);trailer_yaw=yaw(s-6.);off=lane(s)
   stream(true)
   while crashed<0:await get_tree().process_frame
   var worst=0.
   var t1=Time.get_ticks_usec()
   for i in 12:
    await get_tree().process_frame
    var t2=Time.get_ticks_usec()
    worst=maxf(worst,(t2-t1)*.001)
    t1=t2
   print("HITCH ",p[0]," ",worst," ms")
   await take(p[0]+"_0",.10)
   await take(p[0]+"_1",.45)
   await take(p[0]+"_2",2.6)
   print("HIT ",HITS[hit_kind]," v ",impact_speed*3.6," crush ",crush," goal ",crush_goal," peak g ",peak_g," yaw ",rad_to_deg(wrapf(body_yaw-yaw(s),-PI,PI))," trailer ",rad_to_deg(trailer_yaw-heading)," left ",body_vel.length())
   continue
  if crash:
   crash=false
   rebuild()
   start_at(0)
  weather=int(p[3]);tod=int(p[4])
  if model!=int(p[5]) or cargo!=int(p[6]):
   model=int(p[5]);paint=model;cargo=int(p[6]);rebuild()
  wet=1. if weather in [4,5,7] else 0.
  climate()
  pilot=true
  engine=true
  jump(float(p[1]))
  choose_view(int(p[2]))
  cam_yaw=float(p[7]) if p.size()>7 else 0.
  for warm in 24:await get_tree().process_frame
  var t0=Time.get_ticks_msec()
  if OS.has_environment("NOPROJ"):
   for b in light_beams:b.light_projector=null
  print("beams ",lights," ",light_beams.map(func(b):return [b.visible,b.is_inside_tree(),b.light_energy,b.global_position-tr.position,-b.global_basis.z]))
  await take(p[0],float(p[8]) if p.size()>8 else 1.3)
  print("TIME ",p[0]," ",Time.get_ticks_msec()-t0," gpu ",RenderingServer.viewport_get_measured_render_time_gpu(get_viewport().get_viewport_rid())," prim ",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)," vram ",Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)/1e6)
 leave(0)
class Tally extends Logger:
 var lines=[]
 func _log_error(_f,file,line,code,rationale,_b,type,_t):
  if type!=1:lines.append("%s:%d %s %s"%[file,line,code,rationale]) # warnings are not counted
 func _log_message(_m,_e):pass
func reel():
 # name:s:view:weather:time:truck:trailer:seconds, run together with --write-movie --fixed-fps 60
 menu=false
 clean=true
 for spec in OS.get_cmdline_user_args().slice(1):
  var p=spec.split(":")
  if p.size()<8:continue
  weather=int(p[3]);tod=int(p[4])
  model=int(p[5]);paint=model;cargo=int(p[6])
  rebuild()
  wet=1. if weather in [4,5,7] else 0.
  climate()
  pilot=true
  engine=true
  jump(float(p[1]),20.)
  choose_view(int(p[2]))
  for warm in 40:await get_tree().process_frame
  print("REEL ",p[0]," from ",Engine.get_frames_drawn()," s ",s)
  for i in int(float(p[7])*60.):await get_tree().process_frame
  print("REEL ",p[0]," to ",Engine.get_frames_drawn()," s ",s)
 leave(0)
func springs():
 # numbers for the suspension: free run in every region, a curve and hard braking
 for loc_ in 5:
  start_at(loc_)
  pilot=true
  speed=22.
  var st=[0.,0.,0.,0.,0.];var n=0
  for i in 1500:
   drive(1./60.)
   if i<120:continue
   n+=1
   st[0]+=body_t.x.x*body_t.x.x
   st[1]=maxf(st[1],absf(rad_to_deg(body_t.x.y)));st[2]=maxf(st[2],absf(rad_to_deg(body_t.x.z)));st[3]=maxf(st[3],absf(rad_to_deg(body_s.x.z)))
   var spread=0.
   for h in body_t.h:spread=maxf(spread,absf(h-body_t.h[0]))
   st[4]=maxf(st[4],spread)
  print("SPRING ",towns[reg(s)]," heave rms mm ",snappedf(sqrt(st[0]/n)*1000.,.1)," pitch ",snappedf(st[1],.01)," roll ",snappedf(st[2],.01)," trailer roll ",snappedf(st[3],.01)," wheel spread mm ",snappedf(st[4]*1000.,.1)," km/h ",snappedf(speed*3.6,.1)," off ",snappedf(off-lane(s),.01))
 pilot=false
 keys[KEY_S]=true
 var dive=0.
 for i in 200:
  drive(1./60.)
  dive=minf(dive,body_t.x.y)
 print("SPRING braking dive ",rad_to_deg(dive)," cab ",rad_to_deg(sway.x)," stopped ",speed)
 keys.clear()
 leave(0)
func cut_off():
 # closes the game while sections are still being built
 menu=false
 var n=int(OS.get_cmdline_user_args()[1])
 select_option(0,0,1+n%4)
 for f in 2+n%9:await get_tree().process_frame
 print("BOLT ",n," alive ",crew.filter(func(h):return h.thread.is_alive()).size())
 leave(0)
func hop():
 # region changes as a player sees them: nothing is allowed to block a frame
 menu=false
 var rounds=1
 for a in OS.get_cmdline_user_args():
  if a.begins_with("rounds="):rounds=int(a.split("=")[1])
 var tour=[]
 for r in rounds:tour.append_array([1,2,3,4,0,5,6,2,4])
 for i in tour:
  if rounds>1:
   # stress: rebuild the truck and change the weather while sections are being built
   model=(model+1)%3;cargo=(cargo+1)%4;weather=(weather+3)%8
   rebuild()
  var t0=Time.get_ticks_usec();var prev=t0;var worst=0.;var ready=0.
  s=float(locations[location])
  select_option(0,0,posmod(i-location,8))
  var call_ms=(Time.get_ticks_usec()-t0)*.001
  prev=Time.get_ticks_usec()
  for f in 600:
   await get_tree().process_frame
   var now=Time.get_ticks_usec()
   worst=maxf(worst,(now-prev)*.001)
   prev=now
   if ready==0. and not loading:ready=(now-t0)*.001
   if ready>0. and veil<.01:break
  print("HOP ",i," call ",snappedf(call_ms,.1)," ms, picture ",snappedf(ready,1.)," ms, longest frame ",snappedf(worst,.1)," ms, sections ",chunks.size())
 leave(0)
func check():
 # drives all five regions on autopilot, cab and chase view, writes check/result.json
 var tally=Tally.new()
 OS.add_logger(tally)
 var root=OS.get_executable_path().get_base_dir().path_join("../check") if not OS.has_feature("editor") else ProjectSettings.globalize_path("res://../check")
 root=root.simplify_path()
 DirAccess.make_dir_recursive_absolute(root)
 var plan=[[380,0,0,0,0,"Альпы"],[6500,1,0,1,1,"Автобан"],[12430,1,2,2,2,"Деревня"],[18380,4,0,0,3,"Порт"],[24360,5,0,1,0,"Фьорд"]]
 var names=["Солнце","Облачно","Пасмурно","Туман","Дождь","Гроза","Снегопад","После дождя"]
 var scenes=[]
 var bad=[]
 menu=false
 clean=true
 # borderless window keeps the requested size, the taskbar cannot clip it
 for i in OS.get_cmdline_args().size():
  if OS.get_cmdline_args()[i]=="--resolution":
   var q=OS.get_cmdline_args()[i+1].split("x")
   DisplayServer.window_set_flag(DisplayServer.WINDOW_FLAG_BORDERLESS,true)
   for w in 3:await get_tree().process_frame
   DisplayServer.window_set_position(Vector2i(0,0))
   DisplayServer.window_set_size(Vector2i(int(q[0]),int(q[1])))
   for w in 3:await get_tree().process_frame
 RenderingServer.viewport_set_measure_render_time(get_viewport().get_viewport_rid(),true)
 for r in plan.size():
  var p=plan[r]
  weather=p[1];tod=p[2]
  model=p[3];paint=model;cargo=p[4]
  wet=1. if weather in [4,5,7] else 0.
  rebuild()
  engine=true
  for view in [0,1]:
   jump(float(p[0]),19.)
   pilot=true
   choose_view(view)
   for i in 40:await get_tree().process_frame
   await get_tree().create_timer(1.6,true,false,true).timeout
   var samples=[]
   var mark=[0,0]
   var before=func():mark[0]=Time.get_ticks_usec()
   var after=func():mark[1]=Time.get_ticks_usec()
   RenderingServer.frame_pre_draw.connect(before)
   RenderingServer.frame_post_draw.connect(after)
   var s0=s
   var worst_off=0.
   var start=Time.get_ticks_usec()
   var prev=start
   while prev-start<8000000:
    await get_tree().process_frame
    var now=Time.get_ticks_usec()
    samples.append((now-prev)*.001)
    if samples[-1]>40.:print("LONG ",snappedf(samples[-1],.1)," ms at ",snappedf(s,.1)," assembling ",assembly.size()," workers ",crew.filter(func(h):return h.thread.is_started()).size()," sections ",chunks.size()," script ",snappedf((mark[0]-prev)*.001,.1)," draw ",snappedf((mark[1]-mark[0])*.001,.1)," rest ",snappedf((now-mark[1])*.001,.1)," gpu ",snappedf(RenderingServer.viewport_get_measured_render_time_gpu(get_viewport().get_viewport_rid()),.1))
    prev=now
    worst_off=maxf(worst_off,absf(off-lane(s)))
   RenderingServer.frame_pre_draw.disconnect(before)
   RenderingServer.frame_post_draw.disconnect(after)
   var seconds=(prev-start)*1e-6
   await RenderingServer.frame_post_draw
   var lit_=[]
   var shot="%d_%s.jpg"%[r+1,"cab" if view==0 else "ext"]
   var im=get_viewport().get_texture().get_image()
   last_size=im.get_size() if im else Vector2i.ZERO
   if im==null or im.save_jpg(root.path_join(shot),.93)!=OK:bad.append("кадр не записан "+shot)
   if view==0:
    # outside the timing: a single frame would miss a flickering plate
    lit_=[999.,999.,999.]
    for f in 60:
     await RenderingServer.frame_post_draw
     var fr=get_viewport().get_texture().get_image()
     for z in 3:lit_[z]=minf(lit_[z],plate_light([mirrors[0][3],mirrors[0][5],nav_plate][z],fr))
    for z in 3:
     if lit_[z]<[14.,14.,30.][z]:bad.append("%s чёрный кадр, яркость %.1f: %s"%[["большое зеркало","широкоугольное зеркало","навигатор"][z],lit_[z],p[5]])
   samples.sort()
   var n=samples.size()
   var total=0.
   for x in samples:total+=x
   if samples[-1]>100.:bad.append("рывок %.0f мс: %s"%[samples[-1],p[5]])
   if s-s0<60.:bad.append("состав почти не двигался: "+p[5])
   if worst_off>.9:bad.append("сход с полосы %.2f м: %s"%[worst_off,p[5]])
   if view==0:
    var hx=eye.unproject_position(hub.global_position).x/get_viewport().get_visible_rect().size.x
    if absf(hx-.5)>.03:bad.append("ступица не по центру %.3f: %s"%[hx,p[5]])
   scenes.append({"region":p[5],"camera":"cab" if view==0 else "exterior","weather":names[p[1]],"seconds":snappedf(seconds,.01),"frames":n,"avg_fps":snappedf(1000.*n/total,.1),"p95_ms":snappedf(samples[int(n*.95)],.01),"p99_ms":snappedf(samples[int(n*.99)],.01),"max_ms":snappedf(samples[-1],.01),"shot":shot,"distance_m":snappedf(s-s0,.1),"truck":cabnames[model],"preset":quality})
   if view==0:scenes[-1]["mirror_large"]=snappedf(lit_[0],.1);scenes[-1]["mirror_wide"]=snappedf(lit_[1],.1);scenes[-1]["navigator"]=snappedf(lit_[2],.1)
   var vr=get_viewport().get_viewport_rid()
   print("CHECK ",scenes[-1]," gpu ",RenderingServer.viewport_get_measured_render_time_gpu(vr)," cpu ",RenderingServer.viewport_get_measured_render_time_cpu(vr)," setup ",RenderingServer.get_frame_setup_time_cpu()," proc ",Performance.get_monitor(Performance.TIME_PROCESS)*1000.," draws ",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)," prim ",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)/1e6," vram ",Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)/1e6)
 OS.remove_logger(tally)
 for l in tally.lines.slice(0,20):bad.append(l)
 var size_=last_size
 var data={"game":"North Relay","version":ProjectSettings.get_setting("application/config/version","2.0"),"resolution":"%dx%d"%[size_.x,size_.y],"vsync":DisplayServer.window_get_vsync_mode()!=DisplayServer.VSYNC_DISABLED,"fps_limit":Engine.max_fps,"gpu":RenderingServer.get_video_adapter_name(),"errors":bad,"scenes":scenes}
 var file=FileAccess.open(root.path_join("result.json"),FileAccess.WRITE)
 file.store_string(JSON.stringify(data," ",false))
 file.close()
 print("CHECK DONE errors ",bad.size())
 for x in bad:print("  ",x)
 leave(0 if bad.is_empty() and scenes.size()==10 else 1)
func plate_light(plate,im):
 # mean brightness 0..255 over a grid inside a mirror plate, -1 when it is outside the frame
 var half=plate.mesh.size*.5
 var view=get_viewport().get_visible_rect().size
 var k=Vector2(im.get_size())/view
 var total=0.;var n=0
 for i in range(-3,4):
  for j in range(-3,4):
   var w=plate.to_global(v(half.x*i*.24,half.y*j*.24,0.))
   if eye.is_position_behind(w):continue
   var q=eye.unproject_position(w)*k
   if q.x<0 or q.y<0 or q.x>=im.get_width() or q.y>=im.get_height():continue
   total+=im.get_pixelv(Vector2i(q)).get_luminance()*255.
   n+=1
 return total/n if n>12 else -1.
func mirror_trace():
 # frame by frame brightness of both left plates, one factor changed at a time
 menu=false;clean=true
 var factor="none"
 for a in OS.get_cmdline_user_args():
  if a.begins_with("factor="):factor=a.split("=")[1]
 weather=5;tod=0;wet=1.
 var dark=[0,0];var nav_dark=0;var all_=0
 for i in 8:
  choose_view(1)
  model=1;paint=1;cargo=0
  rebuild()
  climate()
  if factor=="taa":get_viewport().use_taa=false
  if factor=="msaa":RenderingServer.viewport_set_msaa_3d(get_viewport().get_viewport_rid(),RenderingServer.VIEWPORT_MSAA_DISABLED)
  for k in mirrors:
   for z in [3,5]:
    if factor=="old":k[z].material_override.set_shader_parameter("guard",0.);nav_plate.position.z=.0665
    if factor=="lift":k[z].position.z+=.02
    if factor=="flat":k[z].set_surface_override_material(0,mat("ffffff"));k[z].material_override=lit("ffffff",1.)
    if factor=="still":k[z].material_override.set_shader_parameter("view",tex("grain"))
  if factor=="pond":pond_off=true
  jump((400. if factor=="near" else 24360.)+i*25.,19.)
  pilot=true
  choose_view(0)
  var line=""
  for f in 70:
   await RenderingServer.frame_post_draw
   if f<8:continue
   var im=get_viewport().get_texture().get_image()
   var s0=""
   for part in 2:
    var b=plate_light(mirrors[0][3+part*2],im)
    if b<14.:dark[part]+=1
    s0+="#" if b<14. else ("+" if b<40. else ".")
   if plate_light(nav_plate,im)<30.:nav_dark+=1
   all_+=1
   line+=s0+" "
   if s0.contains("#") and dark[0]+dark[1]<4:im.save_jpg(shot_dir+"trace_%s_%d.jpg"%[factor,dark[0]+dark[1]],.9)
  print("TRACE ",factor," ",i," ",line)
 print("MIRROR TRACE ",factor," frames ",all_," dark large ",dark[0]," wide ",dark[1]," navigator ",nav_dark)
 leave(0)
func mirror_test():
 # fjord in a thunderstorm, every pass builds the cab and the scene anew
 menu=false
 clean=true
 var passes=12
 var legacy=false
 for a in OS.get_cmdline_user_args():
  if a.begins_with("passes="):passes=int(a.split("=")[1])
  if a=="legacy":legacy=true
 var failed=0
 for i in passes:
  choose_view(1)
  weather=[1,4,0][i%3];tod=0
  climate()
  model=i%3;paint=model;cargo=i%4
  rebuild()
  jump(float([6500,18380,380][i%3]),19.)
  for w in 20:await get_tree().process_frame
  weather=5;wet=1.
  model=1;paint=1;cargo=0
  rebuild()
  if legacy:
   for k in mirrors:
    k[2].set_shader_parameter("guard",0.);k[4].set_shader_parameter("guard",0.)
  jump(24360.+i*25.,19.)
  pilot=true
  choose_view(0)
  var low=[999.,999.,999.,999.]
  var raw=[999.,999.]
  for look in 2:
   cam_yaw=0. if look==0 else -1.05
   await get_tree().create_timer(.8,true,false,true).timeout
   for step in 40:
    await RenderingServer.frame_post_draw
    var im=get_viewport().get_texture().get_image()
    for part in 2:
     var b=plate_light(mirrors[look][3+part*2],im)
     if b>=0.:low[look*2+part]=minf(low[look*2+part],b)
    if step==39:
     var r=mirrors[look][1].get_texture().get_image()
     r.resize(1,1,Image.INTERPOLATE_TRILINEAR)
     raw[look]=r.get_pixel(0,0).get_luminance()
     im.save_jpg(shot_dir+"mirror_%02d_%s.jpg"%[i,"left" if look==0 else "right"],.85)
  var bad=low.any(func(x):return x<14.)
  failed+=int(bad)
  print("MIRROR ",i," left ",snappedf(low[0],.1)," wide ",snappedf(low[1],.1)," right ",snappedf(low[2],.1)," wide ",snappedf(low[3],.1)," camera ",raw," ","FAULT" if bad else "ok")
 print("MIRROR DONE passes ",passes," faults ",failed," legacy ",legacy)
 leave(1 if failed else 0)
var quality=1
var last_size=Vector2i.ZERO
func set_quality(q):
 quality=q
 var rid=get_viewport().get_viewport_rid()
 RenderingServer.directional_shadow_atlas_set_size([4096,8192,8192][q],true)
 RenderingServer.directional_soft_shadow_filter_set_quality([2,3,5][q])
 RenderingServer.positional_soft_shadow_filter_set_quality([1,2,4][q])
 RenderingServer.environment_set_ssao_quality([1,2,4][q],q<2,.5,2,50.,300.)
 RenderingServer.viewport_set_msaa_3d(rid,[RenderingServer.VIEWPORT_MSAA_DISABLED,RenderingServer.VIEWPORT_MSAA_DISABLED,RenderingServer.VIEWPORT_MSAA_2X][q])
 var fsr=not OS.has_environment("TAA")
 get_viewport().use_taa=not fsr
 get_viewport().scaling_3d_mode=Viewport.SCALING_3D_MODE_FSR2 if fsr else Viewport.SCALING_3D_MODE_BILINEAR
 get_viewport().scaling_3d_scale=1.
 get_viewport().fsr_sharpness=.55
 get_viewport().mesh_lod_threshold=[1.6,1.,.7][q]
 sun.directional_shadow_max_distance=[190.,260.,300.][q]
 turf.set_shader_parameter("reach",[58.,78.,96.][q])
 for m in mirrors:m[1].size=[Vector2i(264,488),Vector2i(400,740),Vector2i(560,1036)][q]
func evaluate():
 if test=="trace":
  await get_tree().process_frame
  await mirror_trace()
  return
 if test=="mirrors":
  await get_tree().process_frame
  await mirror_test()
  return
 if test=="springs":
  await get_tree().process_frame
  springs()
  return
 if test=="bolt":
  await get_tree().process_frame
  await cut_off()
  return
 if test=="hop":
  await get_tree().process_frame
  await hop()
  return
 if test=="reel":
  await get_tree().process_frame
  await reel()
  return
 if test=="check":
  await get_tree().process_frame
  await check()
  return
 if test=="probe":
  RenderingServer.viewport_set_measure_render_time(get_viewport().get_viewport_rid(),true)
  await get_tree().process_frame
  await probe()
  return
 await take("menu",1.25)
 key(KEY_ENTER)
 key(KEY_W)
 await take("drive",1.45)
 key(KEY_W,false)
 key(KEY_P)
 clean=true
 if test=="film":
  choose_view(0)
  start_at(0,20.)
  weather=7
  tod=1
  wet=1.
  climate()
  await take("sunrise",2.)
  key(KEY_X)
  await take("lean",.61)
  key(KEY_X,false)
  cam_yaw=-1.05
  await take("right",.51)
  cam_yaw=0.
  var e=InputEventMouseButton.new()
  e.button_index=MOUSE_BUTTON_WHEEL_UP
  e.pressed=true
  for i in 3:_input(e)
  await take("zoom",.58)
  choose_view(1)
  s=1001.
  stream()
  heading=yaw(s)
  trailer_yaw=yaw(s-6.)
  set_traffic()
  await take("viaduct",1.2)
  weather=2
  tod=0
  wet=0.
  climate()
  start_at(4,17.)
  s=25111.
  heading=yaw(s)
  trailer_yaw=yaw(s-6.)
  stream()
  set_traffic()
  await take("bridge",1.36)
  choose_view(0)
  await take("bridgecab",1.2)
  weather=5
  tod=3
  wet=1.
  climate()
  start_at(3,14.)
  await take("nightport",1.46)
  choose_view(1)
  await take("nightportout",.85)
  choose_view(0)
  tod=0
  weather=4
  climate()
  wet=0.
  await take("rainbegin",.19)
  await take("rainend",8.06)
  key(KEY_V)
  await take("nowiper",1.42)
  key(KEY_V)
  weather=0
  climate()
  await take("drying",1.)
  print("drying ",wet)
  key(KEY_F)
  key(KEY_F12)
  await take("pause",.6)
  key(KEY_D)
  await get_tree().create_timer(.388,true,false,true).timeout
  key(KEY_D,false)
  key(KEY_F)
  await take("resumed",.56)
 elif test=="trip":
  for idx in range(5):
   model=idx%3
   cargo=idx%4
   paint=model
   rebuild()
   start_at(idx,17.)
   weather=[0,1,7,4,5][idx]
   tod=[0,0,2,0,0][idx]
   wet=1. if idx>2 else 0.
   climate()
   choose_view(0)
   await take("cab"+str(idx),1.2)
   choose_view(1)
   await take("ext"+str(idx),.97)
   choose_view(2)
   await take("front"+str(idx),.73)
 elif test=="qa":
  start_at(1)
  pilot=false
  shake=false
  choose_view(0)
  for i in 3:
   model=i
   paint=i
   rebuild()
   await take("center"+str(i),.86)
   print("center offset ",eye.unproject_position(hub.global_position).x-get_viewport().get_visible_rect().size.x*.5)
  key(KEY_ESCAPE)
  key(KEY_TAB)
  for i in range(2,8):ui.action(i,1)
  await take("garage",.83)
  key(KEY_TAB)
  ui.action(9,1)
  ui.action(6,1)
  key(KEY_ENTER)
  key(KEY_E)
  await take("stop",.63)
  key(KEY_E)
  key(KEY_H)
  key(KEY_R)
  key(KEY_W)
  await take("ignition",1.3)
  key(KEY_D)
  await get_tree().create_timer(.388,true,false,true).timeout
  key(KEY_D,false)
  key(KEY_S)
  key(KEY_W,false)
  key(KEY_H,false)
  await get_tree().create_timer(.49).timeout
  key(KEY_S,false)
  key(KEY_P)
  for i in range(1,8):
   key(KEY_1+i)
   await take("lens"+str(i),.717)
  key(KEY_F)
  key(KEY_W)
  await take("free",.66)
  key(KEY_W,false)
  key(KEY_F)
  key(KEY_T)
  key(KEY_1)
  await take("slowed",.64)
  key(KEY_T)
  key(KEY_J)
  s=destination-12.
  off=lane(s)
  heading=yaw(s)
  trailer_yaw=heading
  speed=14.
  stream()
  set_traffic()
  await take("job",1.6)
  print("deliveries ",job_count)
  start_at(6,23.)
  clean=true
  s=8557.
  heading=yaw(s)
  trailer_yaw=heading
  set_traffic()
  await take("police",1.15)
  choose_view(1)
  await take("bypass",1.799)
  await take("clear",5.5)
 elif test=="weather":
  start_at(0,20.)
  choose_view(0)
  for i in [3,6,7,5,4,2,1,0]:
   weather=i
   tod=1 if i==7 else 0
   wet=1. if i in [5,4,7] else 0.
   climate()
   await take("weather"+str(i),1.2)
  tod=3
  climate()
  await take("night",1.46)
  choose_view(1)
  await take("night_ext",1.)
 elif test=="bench":
  choose_view(0)
  start_at(0,19.)
  await get_tree().create_timer(1.7).timeout
  for i in [0,1]:
   choose_view(i)
   await get_tree().create_timer(.72).timeout
   var samples=[]
   var worst=0.
   var then=Time.get_ticks_usec()
   var prev=then
   var dist0=s
   while prev-then<12500000:
    await get_tree().process_frame
    var now=Time.get_ticks_usec()
    var ms=(now-prev)*.001
    worst=max(worst,ms)
    if ms>45:print("long ",s," frame ",ms)
    samples.append(ms)
    prev=now
   samples.sort()
   print("BENCH ",i," frames ",samples.size()," seconds ",(prev-then)/1e6," FPS ",1e6*samples.size()/(prev-then)," P95ms ",samples[int(samples.size()*.95)]," maxms ",worst," s0 ",dist0," s1 ",s)
 elif test=="orbit":
  start_at(0,17.)
  pilot=true
  choose_view(6)
  cam_yaw=.77
  for i in range(16):
   await take("swing"+str(i),1.672)
 elif test=="fleet" or test=="pairs":
  key(KEY_ESCAPE)
  key(KEY_TAB)
  for m in 3:
   ui.action(0,1)
   for i in 4:
    ui.action(1,1)
    key(KEY_ENTER)
    choose_view(6)
    pilot=true
    await take("pair%d%d"%[model,cargo],.41)
    print("PAIR ",model," ",cargo," wheels ",wheels.size()," active mirrors ",mirrors.size()," pos ",s," km ",km(s))
    key(KEY_ESCAPE)
  if test=="pairs":
   print("complete ",test)
   leave(0)
   return
  key(KEY_TAB)
  key(KEY_5)
  key(KEY_ENTER)
  pilot=true
  start_at(4,17.)
  weather=5
  tod=0
  wet=1.
  climate()
  choose_view(0)
  await take("stormstart",2.4)
  while fmod(clock+1.24,7.53)>.06:await get_tree().process_frame
  await take("bolt",.05)
  choose_view(1)
  await take("stormsplash",1.3)
  weather=1
  climate()
  print("after rain ",wet)
  await take("dryout",39.7)
  print("dry asphalt ",wet)
 elif test=="roll":
  start_at(5,21.)
  choose_view(0)
  await take("entry",4.)
  while s<1882.:await get_tree().process_frame
  print("transition in ",s," exposure ",env.tonemap_exposure)
  await take("inside",1.56)
  choose_view(1)
  await take("tunnel_rear",1.)
  choose_view(0)
  while s<2222.:await get_tree().process_frame
  print("transition out ",s," exposure ",env.tonemap_exposure)
  await take("exit",2.63)
 elif test=="crash":
  cargo=3
  rebuild()
  key(KEY_ESCAPE)
  key(KEY_8)
  await take("wall_menu",.56)
  key(KEY_ENTER)
  print("Wall start ",s," initial speed ",speed," auto ",pilot)
  choose_view(2)
  await take("approach",16.)
  while crashed<.35:await get_tree().process_frame
  await take("impact",.15)
  print("km/h on impact ",impact_speed*3.6)
  key(KEY_BACKSPACE)
  await take("reset",.65)
 else:
  choose_view(0)
  await take("testcab",1.2)
  choose_view(2)
  await take("testfront",1.)
 print("complete ",test)
 leave(0)
