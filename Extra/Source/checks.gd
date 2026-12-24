extends Node
const R=preload("res://road.gd")
var app
var prefix=""
func frames(n):
 while app and app.world.loading:await get_tree().process_frame
 for i in n:await get_tree().process_frame
func snap(n,count=20):
 await frames(count)
 await RenderingServer.frame_post_draw
 var img=get_viewport().get_texture().get_image()
 if prefix=="scan":img.resize(1088,612,Image.INTERPOLATE_LANCZOS)
 img.save_jpg(app.capture_dir.path_join(prefix+"-"+n+".jpg"),.95)
 print("SHOT ",n," ",snapped(app.s,.01)," ",snapped(app.speed*3.6,.01)," km/h "," lane ",snapped(app.side,.02)," yaw ",snapped(app.heading-app.trail_yaw,.001)," t = ",Time.get_ticks_msec())
func command(k):
 var ev=InputEventKey.new()
 ev.physical_keycode=k
 ev.pressed=true
 app._input(ev)
func set_scene(loc,weather=0,time=0,truck=0,trailer=0,cam=0,v=17.):
 var g=app
 g.cfg.merge({"place":loc,"mode":2 if loc==12 else 0,"hour":time,"weather":weather,"truck":truck,"paint":truck,"trailer":trailer,"camera":cam,"pilot":true,"sway":false,"hud":false,"density":3},true)
 g.rebuild()
 g.begin(true)
 g.cam.fov=[63.,41.,35.,71.,65.,45.,38.,55.][cam]
 g.speed=v
 g.sky.timer=4.
 g.sky.dark=0.
func log_sound(name):
 print(name," engine=",app.engine," peak=",snapped(AudioServer.get_bus_peak_volume_left_db(app.sound.idx,0),.01)," dB cutoff=",snapped(app.sound.wall.cutoff_hz,1.)," echo=",snapped(app.sound.echo.wet,.01)," rain=",snapped(app.sound.tracks.rain.volume_db,1.)," horn=",snapped(app.sound.tracks.horn.volume_db,1.))
func motion(count,tag):
 var a=Time.get_ticks_usec()
 var init=a
 var samples=[]
 var s=app.s
 var delta=0.
 var tick=0
 for i in count:
  await get_tree().process_frame
  var b=Time.get_ticks_usec()
  samples.append((b-a)*.001)
  a=b
  delta=max(delta,abs(app.side-R.auto_lane(app.s)))
  tick+=int(not app.world.idle())
 samples.sort()
 print("PERF ",tag," ",count," frames avgFPS=",snapped(count*1000000./(a-init),.1)," median=",snapped(samples[count/2],.01)," p95=",snapped(samples[int(count*.95)],.01)," p99=",snapped(samples[int(count*.99)],.01)," worst=",snapped(samples[-1],.01)," ms ds=",snapped(app.s-s,.1)," max lateral=",snapped(delta,.01)," worker frames=",tick, " drawcalls=",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
func fly(s):
 var g=app
 g.s=s
 g.reset_pose()
 g.speed=20.
 g.traffic.reset(s,g.cfg.density,g.cfg.mode==2)
 g.world.load_area(s,true)
func gallery():
 var g=app
 await snap("menu")
 command(KEY_TAB)
 await snap("garage",10)
 command(KEY_TAB)
 await snap("studio",10)
 command(KEY_ENTER)
 for p in [[0,0,0,0,0],[1,1,0,1,1],[2,6,0,0,0],[3,5,0,1,2],[4,4,0,2,1],[5,1,0,0,0],[6,0,0,1,3],[7,2,2,0,1],[8,0,1,2,1],[9,7,1,0,3],[10,4,0,1,2],[11,2,0,2,0]]:
  set_scene(p[0],p[1],p[2],p[3],p[4])
  if p[0]==7:fly(15176.)
  if p[0]==3:g.cab.water=1.1
  await snap(str(p[0])+"-inside",32)
  command(KEY_2)
  await snap(str(p[0])+"-chase",29)
  if p[0] in [0,5,8,10]:
   command(KEY_3)
   await snap(str(p[0])+"-face",26)
  if p[0]==2:
   command(KEY_1)
   fly(3300.)
   g.sky.dark=1.
   await snap("tunnel",32)
  if p[0]==3:
   g.sky.set_sky(3,0)
   await snap("fog")
 set_scene(12,1,0,0,3,2)
 fly(R.HIT-18.)
 await frames(70)
 await snap("impact")
func run(g,mode):
 app=g
 prefix=mode
 if mode in ["scan","frames"]:
  await gallery()
 elif mode=="check":
  await full_check()
  return
 elif mode.begins_with("wreck"):
  var v=load("res://wreck_view.gd").new()
  add_child(v)
  await v.run(app,mode)
 elif mode.begins_with("crash"):
  await crashes(mode)
 elif mode.begins_with("film"):
  await film(mode)
 elif mode=="sound":
  await sounds()
 elif mode.begins_with("cost"):
  await cost(mode)
 elif mode=="trip":
  await trip()
 elif mode.begins_with("quick"):
  await quick(mode)
 elif mode=="long":
  await long_drive()
 elif mode=="flow":
  await full_traffic()
 elif mode=="controls":
  await controls()
 elif mode=="road":
  await route()
 elif mode=="perf":
  await speed_test()
 else:
  await snap("start")
  g.begin(true)
  await snap("seat")
  g.cfg.pilot=true
  await frames(150)
  g.select(1)
  await snap("rear")
  g.select(2)
  await snap("front")
  log_sound("AUDIO")
 print("QA END ",mode)
 g.exit_game()
func speed_test():
 set_scene(0)
 await frames(46)
 await motion(430,"Alps cab")
 command(KEY_2)
 await frames(24)
 await motion(276,"Alps chase")
 set_scene(3,5,0,1,2)
 await frames(61)
 await motion(396,"Rain cab")
 set_scene(5,0,0,0,0,1,24.)
 await frames(52)
 await motion(360,"Motorway chase")
 set_scene(8,0,1,2,1)
 await frames(46)
 await motion(323,"Village cab")
 set_scene(10,4,0,0,0,1)
 await frames(46)
 await motion(349,"Port chase")
func controls():
 var g=app
 command(KEY_TAB)
 for i in 8:
  command(KEY_RIGHT)
  command(KEY_DOWN)
  await frames(3)
 print("GARAGE ",g.cfg)
 command(KEY_ENTER)
 g.debug_input[KEY_W]=true
 await frames(137)
 g.debug_input[KEY_D]=true
 await frames(9)
 g.debug_input[KEY_D]=false
 g.debug_input[KEY_W]=false
 print("DRIVE ",g.speed," ",g.side," ",g.steer)
 g.debug_input[KEY_SPACE]=true
 await frames(64)
 print("BRAKE ",g.speed)
 g.debug_input.clear()
 command(KEY_E)
 await frames(22)
 log_sound("STOP")
 command(KEY_E)
 g.debug_input[KEY_H]=true
 command(KEY_P)
 command(KEY_B)
 command(KEY_L)
 await frames(44)
 log_sound("HORN")
 g.debug_input.clear()
 for i in range(8):
  command(KEY_1+i)
  await frames(19)
  print("VIEW ",g.camera," ",g.cam.position," ",g.cam.fov)
  if i in [3,4,5,6]:await snap("cam"+str(i))
 command(KEY_F2)
 command(KEY_K)
 command(KEY_J)
 command(KEY_F)
 var x=g.cam.position
 var s=g.s
 g.debug_input[KEY_D]=true
 await frames(32)
 print("PHOTO ",g.photo," speed ",g.cfg.slow," hidden ",not g.cfg.hud," swing ",g.cfg.sway," motion ",s-g.s," free ",g.cam.position.distance_to(x))
 g.debug_input.clear()
 command(KEY_F12)
 await frames(4)
 command(KEY_F)
 command(KEY_K)
 command(KEY_K)
 set_scene(5,0,0,0,0,0,0.)
 for i in 3:
  g.cfg.truck=i
  g.cfg.paint=i
  g.rebuild()
  g.cfg.pilot=false
  g.reset_pose()
  await snap("axis"+str(i),28)
  print("CENTER ",i," ",g.cam.unproject_position(g.cab.to_global(g.cab.HUB))," steer ",g.steer," vp ",g.get_viewport().get_visible_rect().size)
 for i in 8:
  command(KEY_F5)
  await frames(10)
  print("WEATHER ",g.cfg.weather," ",g.sky.wet)
 command(KEY_F6)
 print("TIME ",g.cfg.hour)
 set_scene(2,0,0,0,1,0)
 fly(3111.)
 await frames(16)
 log_sound("PORTAL")
 await frames(150)
 log_sound("TUNNEL")
 command(KEY_2)
 await frames(35)
 log_sound("OUTSIDE CAMERA")
 fly(3556.)
 await frames(148)
 log_sound("EXIT")
 print("LIGHT ",g.sky.dark," ",g.sky.env.tonemap_exposure)
 set_scene(7,2,2,0,0,1,23.)
 fly(15124.)
 await motion(489,"Bypass approach")
 await snap("bypass")
 await motion(485,"Bypass exit")
 print("AFTER BYPASS ",g.s," x=",g.side)
 g.cfg.runup=0
 set_scene(12,0,0,0,3,2,0.)
 var timeout=g.clk+48.
 while g.hit<.5 and g.clk<timeout:await get_tree().process_frame
 print("IMPACT ",g.hit," ",g.s," ",g.impact_kmh," km/h ",g.speed," cargo ",g.car.load_node.position," wheel ",g.car.fronts[0].rotation)
 await snap("impact")
 command(KEY_T)
 await frames(5)
 print("Reset ",g.s," hit=",g.hit," wheel=",g.car.fronts[0].rotation)
func route():
 var g=app
 set_scene(0,0,0,0,0,1)
 g.cfg.mode=1
 g.new_goal()
 g.traffic.reset(340.,0,false)
 var dev=0.
 var angle=0.
 var bad=0
 var times=0
 var last=0.
 var stop=0
 for i in 174000:
  g.traffic.update(.025,g)
  g.drive(.025)
  dev=max(dev,abs(g.side-R.auto_lane(g.s)))
  angle=max(angle,abs(g.heading-g.trail_yaw))
  if abs(g.side-R.auto_lane(g.s))>.49:bad+=1
  if g.s-last>1000.:
   print("KM ",snapped(g.s,.1)," ",snapped(g.speed*3.6,.1)," ",g.goal)
   last=g.s
  times+=1
  if not g.cfg.pilot:break
 var length=0.
 var at=R.at(0.)
 for i in range(1,30001):
  var to=R.at(i)
  length+=at.distance_to(to)
  at=to
 print("CENTERLINE ",snapped(length,.1)," m")
 print("ROUTE s=",g.s," t=",times*.025," delivery=",g.goal," max_dev=",dev," angle=",angle," bad=",bad)
 await frames(1)
func long_drive():
 var g=app
 set_scene(2,0,0,0,1,0,19.)
 g.cfg.mode=1
 g.new_goal()
 g.cfg.hud=true
 await snap("nav",45)
 print("GOAL ",g.destination," ",g.goal)
 var record=AudioEffectRecord.new()
 record.format=AudioStreamWAV.FORMAT_16_BITS
 AudioServer.add_bus_effect(0,record)
 record.set_recording_active(true)
 var start=g.clk
 var distance=0.
 var previous=g.car.box.global_position
 var wheels=0.
 var deviation=0.
 var worst=.0
 var count=0
 var tick=Time.get_ticks_usec()
 var init=tick
 var targets=[3100,3121,3128,3138,3210,3390,3538,3553,3562,3570,3590,3640]
 for s in targets:
  while g.s<s and g.clk-start<90.:
   await get_tree().process_frame
   var b=Time.get_ticks_usec()
   worst=max(worst,(b-tick)*.001)
   tick=b
   count+=1
   deviation=max(deviation,abs(g.side-R.auto_lane(g.s)))
   wheels=max(wheels,abs(g.car.angle))
   distance+=abs(g.speed)*get_process_delta_time()
   previous=g.car.box.global_position
  print("STATION ",snapped(g.s,.1)," seconds=",snapped(g.clk-start,.01)," v=",snapped(g.speed,.1)," gain=",snapped(g.sky.env.tonemap_exposure,.001)," dark=",snapped(g.sky.dark,.01)," nearest=",snapped(g.traffic.nearest,.1)," layers=",g.world.chunks.size())
  log_sound("MIX")
  if s==3210:command(KEY_2)
  if s==3390:command(KEY_1)
  if s==3538:g.cfg.hud=false
  if s in [3100,3138,3538,3562,3590]:await snap("t"+str(s),1)
  tick=Time.get_ticks_usec()
 print("REAL DRIVE ",count," frames elapsed=",snapped((tick-init)*.000001,.01)," ds=",snapped(distance,.1)," wheels=",snapped(wheels,.01)," max_delay_ms=",snapped(worst,.1)," deviation=",snapped(deviation,.01))
 record.set_recording_active(false)
 var mix=record.get_recording()
 if mix:
  var result=mix.save_to_wav(g.capture_dir.path_join("drive-mix.wav"))
  print("RECORD ",mix.get_length()," seconds status=",result)
 AudioServer.remove_bus_effect(0,AudioServer.get_bus_effect_count(0)-1)
 set_scene(3,5,0,1,2,0,17.)
 g.sky.timer=.08
 g.cab.water=1.
 g.cfg.pilot=true
 await snap("rain",48)
 log_sound("STORM")
 g.wipe=false
 await frames(158)
 var thunder=false
 var t=g.clk
 while g.clk-t<9.0:
  if g.sky.flash>.44:
   thunder=true
   await snap("flash",0)
   break
  await get_tree().process_frame
 print("FLASH ",thunder," wet=",g.sky.wet," drops=",g.cab.water)
 await snap("drops",38)
 command(KEY_X)
 await snap("sweep",36)
 g.look=Vector2(-1.073,.028)
 await snap("mirror-right",32)
 g.look=Vector2.ZERO
 g.debug_input[KEY_SHIFT]=true
 await snap("window",45)
 g.debug_input.clear()
 command(KEY_HOME)
 g.sky.set_sky(0,0,false)
 var water=g.sky.wet
 await frames(76)
 print("DRY ",water," -> ",g.sky.wet)
 g.goal=g.s+31.
 g.cfg.mode=1
 g.destination="Скарвик"
 await frames(232)
 print("DELIVERY ",g.goal," ",g.ui.notice)
 command(KEY_F)
 command(KEY_F12)
 await frames(5)
 command(KEY_F)
 command(KEY_ESCAPE)
 g.ui.select_tab(2)
 g.ui.change(0,-1)
 g.ui.change(1,1)
 await snap("runway",18)
 print("STUDIO ",g.cfg.mode," ",g.cfg.runup," offset=",R.HIT-g.s)
 command(KEY_ENTER)
 print("BEGIN ",g.traffic.obstacle.visible," ",g.car.trailer," ",g.camera)
 for truck in 3:
  for trailer in 4:
   g.cfg.truck=truck
   g.cfg.trailer=trailer
   g.rebuild()
   await frames(4)
   print("PAIR ",g.car.type," ",g.car.trailer," ",g.car.wheels.size()," wheels ",g.cab.mirrors.size()," mirror lenses")


func full_traffic():
 var g=app
 set_scene(0,0,0,0,0,1,0.)
 var substeps=0
 var stall=0
 var dev=0.
 var next=1
 var side_at_site=0.
 while g.s<R.FINISH-4. and g.cfg.pilot and substeps<130000:
  if substeps%4==0:g.traffic.update(.1,g)
  g.drive(.025)
  substeps+=1
  dev=max(dev,abs(g.side-R.auto_lane(g.s)))
  if g.speed<.5:stall+=1
  else:stall=0
  if stall>800:break
  if abs(g.s-R.INCIDENT)<1.:side_at_site=g.side
  if g.s>next*1000:
   print("DENSE ",next," at ",snapped(g.s,.1)," target=",snapped(g.traffic.nearest,.1)," velocity=",snapped(g.speed,.1))
   next+=1
  if substeps%1800==0:
   g.shift_origin()
   await get_tree().process_frame
 print("TRAFFIC ROUTE ",g.s," time=",substeps*.025," stall=",stall," dev=",dev," bypass x=",side_at_site)
 g.sky.set_sky(1,0)
 g.shift_origin()
 fly(29914.)
 g.shift_origin()
 command(KEY_1)
 await snap("receive",48)
 command(KEY_2)
 await snap("north",41)
 fly(15210.)
 g.shift_origin()
 command(KEY_5)
 await snap("rescue",45)
 fly(760.)
 g.shift_origin()
 g.cfg.pilot=false
 g.side=-1.94
 for car in g.traffic.fleets:
  if car.lane==1:
   car.s=g.s+7.
   break
 g.traffic.update(.01,g)
 g.drive(.01)
 print("ONCOMING ",g.side," ",g.speed," ",g.ui.notice)
 await frames(3)


func quick(mode):
 # qa=quick:0i,0c,5c  место + i кабина, c сзади, f спереди, w колесо, r крыша
 prefix="q"
 var g=app
 var plan={0:[0,0,0,0,0],1:[1,1,0,1,1],2:[2,6,0,0,0],3:[3,5,0,1,2],4:[4,4,0,2,1],5:[5,1,0,0,0],6:[6,0,0,1,3],7:[7,2,2,0,1],8:[8,0,1,2,1],9:[9,7,1,0,3],10:[10,4,0,1,2],11:[11,2,0,2,0]}
 var last=-1
 for t in mode.get_slice(":",1).split(","):
  # 0c@2: тот же кадр в качестве 0 «Съёмка», 1 «Высокое», 2 «Быстрое»
  var level=int(t.get_slice("@",1)) if "@" in t else 1
  if level!=int(g.cfg.quality):
   g.cfg.quality=level
   g.apply_quality()
  if "@" in t:prefix="q%d"%level
  t=t.get_slice("@",0)
  var cam="icfwrsof".find(t.right(1))
  var i=int(t.left(-1))
  if "." in t:
   # место.погода.время.тягач.прицеп и камера: 8.6.0.1.2c
   var v=t.left(-1).split(".")
   i=1000+hash(t.left(-1))%100000
   plan[i]=[int(v[0]),int(v[1]),int(v[2]),int(v[3]),int(v[4])]
  var now=Time.get_ticks_msec()
  if i!=last:
   var p=plan[i]
   set_scene(p[0],p[1],p[2],p[3],p[4])
   if i==7:fly(15176.)
   if i==3:g.cab.water=1.1
   await frames(1)
   print("INFO load ",i," ",Time.get_ticks_msec()-now," ms")
   last=i
   await frames(12)
  if t.right(1) in ["h","m","g","n"]:
   # h руки, m зеркало, g консоль крупно
   g.select(0)
   g.zoom={"h":2.1,"m":2.4,"g":2.2,"n":1.25}[t.right(1)]
   g.look={"h":Vector2(0,-.40),"m":Vector2(.60,.10),"g":Vector2(-.62,-.38),"n":Vector2(-1.02,.06)}[t.right(1)]
   await snap(t,40)
   continue
  g.select({"i":0,"c":1,"f":2,"w":3,"r":4,"s":5,"o":6}[t.right(1)])
  await snap(t,34)
  print("INFO draw ",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)," prim ",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)," fps ",Performance.get_monitor(Performance.TIME_FPS))

func crashes(mode):
 # qa=crash:00,13,22  первая цифра скорость 30/60/90, вторая угол; третья необязательная прицеп
 prefix="crash"
 var g=app
 var list=mode.get_slice(":",1).split(",") if ":" in mode else PackedStringArray(["00","10","20","21","22","23"])
 for t in list:
  g.cfg.strike=int(t[0])
  g.cfg.angle=int(t[1])
  set_scene(12,1,0,int(t[3]) if t.length()>3 else 0,int(t[2]) if t.length()>2 else 3,2,0.)
  g.s=R.HIT-46.
  g.reset_pose()
  g.speed=[30.,60.,90.][g.cfg.strike]/3.6
  g.cfg.pilot=true
  var end=g.clk+12.
  while g.hit<0. and g.clk<end:await get_tree().process_frame
  while g.hit>=0. and g.hit<.10:await get_tree().process_frame
  await snap(t+"-a",0)
  while g.hit>=0. and g.hit<3.2:await get_tree().process_frame
  print("IMPACT ",t," ",g.crash.report)
  await snap(t+"-b",0)
  if t==list[-1]:
   command(KEY_1)
   await snap(t+"-cab",30)
   command(KEY_2)
   await snap(t+"-back",30)
  command(KEY_T)
  await frames(4)
  print("CHECK reset ",t," hit=",g.hit," s=",snapped(g.s,.1)," parts=",g.crash.pieces.size())

const SPOTS=[["Альпы",0,0,0,0,0],["Фьорд",3,5,0,1,2],["Автобан",5,1,0,0,0],["Деревня",8,0,1,2,1],["Порт",10,4,0,1,2]]
func full_check():
 # Готовая сборка: пять регионов в кабине и снаружи, кадры и check/result.json, код 0 при успехе
 var g=app
 prefix="check"
 var watch=load("res://watch.gd").new()
 OS.add_logger(watch)
 DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
 Engine.max_fps=0
 var scenes=[]
 var notes=[]
 var good=true
 for p in SPOTS:
  for cam in 2:
   set_scene(p[1],p[2],p[3],p[4],p[5],cam,17. if p[1]!=5 else 23.)
   if p[1]==3:g.cab.water=1.
   await frames(90)
   var start=g.s
   var stamp=Time.get_ticks_usec()
   var last=stamp
   var ms=[]
   while Time.get_ticks_usec()-stamp<8000000:
    await get_tree().process_frame
    var now=Time.get_ticks_usec()
    ms.append((now-last)*.001)
    last=now
   var seconds=(last-stamp)*.000001
   var file="%s-%s.jpg"%[["alps","fjord","autobahn","village","port"][scenes.size()/2],["cab","chase"][cam]]
   await RenderingServer.frame_post_draw
   get_viewport().get_texture().get_image().save_jpg(g.capture_dir.path_join(file),.92)
   ms.sort()
   var n=ms.size()
   scenes.append({"region":p[0],"camera":["кабина","сзади"][cam],"weather":g.UI.WEATHER[p[2]]+", "+g.UI.DAY[p[3]],"seconds":snapped(seconds,.01),"frames":n,"avg_fps":snapped(n/seconds,.1),"p95_ms":snapped(ms[int(n*.95)],.01),"p99_ms":snapped(ms[mini(n-1,int(n*.99))],.01),"max_ms":snapped(ms[-1],.01),"shot":file,"distance_m":snapped(g.s-start,.1)})
   print("PERF ",scenes[-1])
   if g.s-start<40.:
    good=false
    notes.append("Мало пройдено: "+file)
   # на занятом ПК бывают чужие паузы, поэтому ошибкой считается только явное зависание
   if ms[-1]>100.:notes.append("Рывок %d мс: %s"%[int(ms[-1]),file])
   if ms[-1]>400.:good=false
   if abs(g.side-R.auto_lane(g.s))>.6:
    good=false
    notes.append("Уход из полосы: "+file)
 # ступица руля по центру кадра у трёх тягачей
 var hubs=[]
 var wide=g.get_viewport().get_visible_rect().size.x
 set_scene(5,0,0,0,0,0,0.)
 for i in 3:
  g.cfg.truck=i
  g.cfg.paint=i
  g.rebuild()
  g.cfg.pilot=false
  g.reset_pose()
  await frames(26)
  var x=g.cam.unproject_position(g.cab.to_global(g.cab.HUB)).x
  hubs.append(snapped(x/wide,.0001))
  await RenderingServer.frame_post_draw
  get_viewport().get_texture().get_image().save_jpg(g.capture_dir.path_join("hub-%d.jpg"%i),.9)
  if abs(x/wide-.5)>.002:
   good=false
   notes.append("Руль не по центру у тягача %d"%i)
 # удар
 g.cfg.strike=1
 g.cfg.angle=0
 set_scene(12,1,0,0,3,2,0.)
 g.s=R.HIT-40.
 g.reset_pose()
 g.speed=60./3.6
 g.cfg.pilot=true
 var limit=Time.get_ticks_msec()+15000
 while g.hit<2. and Time.get_ticks_msec()<limit:await get_tree().process_frame
 await RenderingServer.frame_post_draw
 get_viewport().get_texture().get_image().save_jpg(g.capture_dir.path_join("impact.jpg"),.92)
 var impact=g.crash.report.duplicate()
 if g.hit<2. or impact.get("crush",0.)<.2:
  good=false
  notes.append("Удар не отработал")
 # данные дальнего плана должны попасть в сборку
 if g.world.far.nodes.size()!=3:
  good=false
  notes.append("Нет дальних гор")
 if watch.list.size():good=false
 var size=get_viewport().get_texture().get_image().get_size()
 var out={"game":"Nordspur (Godot)","version":"Claude Extra 2.0","engine":Engine.get_version_info().string,"gpu":RenderingServer.get_video_adapter_name(),"preset":g.UI.QUALITY[g.cfg.quality] if "quality" in g.cfg else "","resolution":"%dx%d"%[size.x,size.y],"vsync":false,"fps_limit":0,"errors":watch.list,"notes":notes,"engine_notices":watch.engine,"wheel_hub_x":hubs,"impact":impact,"scenes":scenes}
 var f=FileAccess.open(g.capture_dir.path_join("result.json"),FileAccess.WRITE)
 f.store_string(JSON.stringify(out,"  ",false))
 f.close()
 OS.remove_logger(watch)
 print("CHECK ",good," ",notes," ",watch.list)
 print("QA END check")
 g.exit_code=0 if good else 1
 g.exit_game()

func trip():
 # полторы минуты непрерывной езды с отрисовкой через границы участков, плюс шесть кадров подряд
 var g=app
 prefix="trip"
 DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
 for part in [[0,0,0,0,0,"Alps"],[5,1,0,0,0,"Autobahn"],[8,0,1,2,1,"Village"]]:
  set_scene(part[0],part[1],part[2],part[3],part[4],1,23.)
  await frames(80)
  await motion(3600,part[5])
 set_scene(0,0,0,0,0,1,19.)
 await frames(60)
 for i in 6:
  await snap(str(i),0)
  var t=g.clk
  while g.clk-t<.16:await get_tree().process_frame

func film(mode):
 # запись проезда для покадрового просмотра: qa=film:0c:90 вместе с --write-movie путь.png --fixed-fps 60
 var t=mode.get_slice(":",1)
 var n=int(mode.get_slice(":",2))
 var i=int(t.left(-1))
 var plan={0:[0,0,0,0,0],1:[1,1,0,1,1],2:[2,6,0,0,0],3:[3,5,0,1,2],4:[4,4,0,2,1],5:[5,1,0,0,0],6:[6,0,0,1,3],7:[7,2,2,0,1],8:[8,0,1,2,1],9:[9,7,1,0,3],10:[10,4,0,1,2],11:[11,2,0,2,0]}
 var p=plan[i]
 set_scene(p[0],p[1],p[2],p[3],p[4],{"i":0,"c":1,"f":2,"w":3,"r":4,"s":5,"o":6}[t.right(1)],19. if i!=5 else 24.)
 if i==7:fly(15176.)
 if i==3:app.cab.water=1.
 app.cfg.sway=true
 await frames(30)
 print("INFO film start ",Engine.get_process_frames())
 for k in n:await get_tree().process_frame

func sounds():
 # запись выхода микшера: кабина, снаружи, тоннель, дождь, гудок, пневматика, удар. Метки времени идут в консоль
 var g=app
 var rec=AudioEffectRecord.new()
 rec.format=AudioStreamWAV.FORMAT_16_BITS
 AudioServer.add_bus_effect(0,rec)
 set_scene(2,0,0,0,1,0,19.)
 fly(2990.)
 await frames(40)
 rec.set_recording_active(true)
 var t0=Time.get_ticks_msec()
 var mark=func(n):print("INFO mark ",n," ",(Time.get_ticks_msec()-t0)*.001)
 var hold=func(sec):
  var e=Time.get_ticks_msec()+int(sec*1000.)
  while Time.get_ticks_msec()<e:await get_tree().process_frame
 mark.call("cab")
 await hold.call(5.)
 command(KEY_2)
 mark.call("chase")
 await hold.call(5.)
 command(KEY_1)
 while g.s<3150.:await get_tree().process_frame
 mark.call("tunnel_cab")
 await hold.call(4.)
 command(KEY_2)
 mark.call("tunnel_chase")
 await hold.call(4.)
 set_scene(3,5,0,1,2,0,17.)
 await frames(10)
 mark.call("rain_cab")
 await hold.call(6.)
 g.debug_input[KEY_H]=true
 mark.call("horn")
 await hold.call(1.5)
 g.debug_input.clear()
 g.debug_input[KEY_SPACE]=true
 mark.call("brake")
 await hold.call(5.)
 g.debug_input.clear()
 mark.call("stopped")
 await hold.call(2.)
 g.cfg.strike=2
 g.cfg.angle=0
 set_scene(12,1,0,0,3,2,0.)
 g.s=R.HIT-46.
 g.reset_pose()
 g.speed=25.
 g.cfg.pilot=true
 while g.hit<0.:await get_tree().process_frame
 mark.call("impact")
 await hold.call(4.)
 rec.set_recording_active(false)
 var w=rec.get_recording()
 if w:print("INFO record ",w.get_length()," ",w.save_to_wav(g.capture_dir.path_join("mix.wav")))
 AudioServer.remove_bus_effect(0,AudioServer.get_bus_effect_count(0)-1)

func cost(mode):
 # qa=cost:0i  цена частей кадра: поочерёдно выключаем и меряем время видеокарты и процессора
 var g=app
 DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
 Engine.max_fps=0
 var plan={0:[0,0,0,0,0],1:[1,1,0,1,1],2:[2,6,0,0,0],3:[3,5,0,1,2],5:[5,1,0,0,0],8:[8,0,1,2,1],10:[10,4,0,1,2]}
 var F=load("res://flora.gd")
 for t in mode.get_slice(":",1).split(","):
  var p=plan[int(t.left(-1))]
  set_scene(p[0],p[1],p[2],p[3],p[4],0 if t.right(1)=="i" else 1,17.)
  await frames(90)
  # машина стоит, чтобы набор участков не менялся
  g.cfg.pilot=false
  g.speed=0.
  g.debug_input[KEY_SPACE]=true
  await frames(30)
  var vp=get_viewport().get_viewport_rid()
  RenderingServer.viewport_set_measure_render_time(vp,true)
  var pick=func(kind):
   var o=[]
   for c in g.world.chunks.values():
    for n in c.find_children("*","MultiMeshInstance3D",true,false):
     var m=n.multimesh.mesh
     var k="other"
     if F.near.has(m):k="near"
     elif m==F.far_quad:k="far"
     elif g.world.grass.find(m) in [0,1,2,3]:k="fine"
     elif g.world.grass.has(m):k="rough"
     if k==kind:o.append(n)
   return o
  var measure=func(name):
   for i in 8:await get_tree().process_frame
   var a=Time.get_ticks_usec()
   var gpu=0.
   var cpu=0.
   for i in 50:
    await get_tree().process_frame
    gpu+=RenderingServer.viewport_get_measured_render_time_gpu(vp)
    cpu+=RenderingServer.viewport_get_measured_render_time_cpu(vp)
   print("PERF ",t," ",name," frame ",snapped((Time.get_ticks_usec()-a)/50000.,.01)," gpu ",snapped(gpu/50.,.01)," cpu ",snapped(cpu/50.,.01)," prim ",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)," draw ",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
  await measure.call("всё")
  if mode.begins_with("costq"):
   # цена шейдеров против прежних из work/before_1755: меняем на ходу и чередуем, чтобы помехи соседей делились поровну
   var W=g.world
   var set={"грунт":["soil",[W.soil]],"вода":["water",[W.water]],"горы":["peaks",W.far.mats]}
   var fresh={}
   var old={}
   for k in set:
    set[k][1]=set[k][1].filter(func(m):return m!=null)
    if set[k][1].is_empty():continue
    fresh[k]=set[k][1][0].shader
    var sh=Shader.new()
    sh.code=FileAccess.get_file_as_string("res://../work/before_1755/"+set[k][0]+".gdshader")
    old[k]=sh
   var res={}
   for turn in 14:
    for k in ["всё"]+old.keys():
     if k!="всё":
      for m in set[k][1]:m.shader=old[k]
     for i in 6:await get_tree().process_frame
     var o=[]
     for i in 14:
      await get_tree().process_frame
      o.append(RenderingServer.viewport_get_measured_render_time_gpu(vp))
     o.sort()
     if turn>1:res.get_or_add(k,[]).append(o[3])
     if k!="всё":
      for m in set[k][1]:m.shader=fresh[k]
   for k in res:
    res[k].sort()
    print("PERF ",t," ",k," gpu min ",snapped(res[k][0],.01)," q1 ",snapped(res[k][3],.01)," med ",snapped(res[k][6],.01))
   g.debug_input.erase(KEY_SPACE)
   continue
  for kind in ["near","far","fine","rough","other"]:
   var list=pick.call(kind)
   for n in list:n.visible=false
   await measure.call("без "+kind)
   for n in list:
    if is_instance_valid(n):n.visible=true
  g.traffic.visible=false
  await measure.call("без машин")
  g.traffic.visible=true
  g.car.box.visible=false
  g.car.rig.visible=false
  await measure.call("без тягача")
  g.car.box.visible=true
  g.car.rig.visible=true
  g.world.far.visible=false
  await measure.call("без гор")
  g.world.far.visible=true
  var e=g.sky.env
  e.ssil_enabled=false
  await measure.call("без ssil")
  e.ssao_enabled=false
  await measure.call("без ssao и ssil")
  e.ssao_enabled=true
  e.ssil_enabled=true
  e.volumetric_fog_enabled=false
  await measure.call("без объёмного тумана")
  e.volumetric_fog_enabled=true
  g.sky.sun.shadow_enabled=false
  await measure.call("без тени солнца")
  g.sky.sun.shadow_enabled=true
  RenderingServer.directional_soft_shadow_filter_set_quality(RenderingServer.SHADOW_QUALITY_SOFT_LOW)
  await measure.call("тень LOW")
  RenderingServer.directional_soft_shadow_filter_set_quality(RenderingServer.SHADOW_QUALITY_SOFT_HIGH)
  get_viewport().msaa_3d=Viewport.MSAA_2X
  await measure.call("msaa2")
  get_viewport().msaa_3d=Viewport.MSAA_4X
  g.world.visible=false
  await measure.call("без мира")
  g.world.visible=true
