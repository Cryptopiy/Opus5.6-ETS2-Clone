extends Node
# Съёмка аварий. run(app,"wreck:203,213,2000@5.2;sftc;.05,.1,.2,.4,1,3")
# код: скорость 0..2, угол 0..3, прицеп 0..3, тягач 0..2; после @ погода.час (час 0 день, 1 вечер, 2 ночь);
# камеры: s сбоку, f спереди, t сверху, w весь состав, c кабина, d низко у колёс, g прицеп, b сзади справа; времена в секундах
# Время стоит, пока снимаются все камеры, поэтому один заезд даёт сопоставимые кадры. Пишет wreck-<код>-<время>-<камера>.jpg
# run(app,"wreckperf:203") меряет кадры в настоящем времени от 0,3 с до удара до 2 с после
const R=preload("res://road.gd")
const SPOT={"s":[Vector3(-6.6,2.3,1.2),Vector3(2.,1.6,3.0),50.],"f":[Vector3(-3.4,2.5,-8.2),Vector3(1.9,1.4,1.6),46.],"t":[Vector3(-4.2,11.5,-2.5),Vector3(1.8,.6,4.2),50.],"w":[Vector3(-15.,6.2,17.),Vector3(1.,1.4,5.5),52.],"d":[Vector3(-2.6,.75,-3.4),Vector3(2.4,.8,1.8),52.],"g":[Vector3(-6.4,3.4,8.6),Vector3(2.,1.9,8.2),62.],"b":[Vector3(-4.4,2.6,12.5),Vector3(2.,1.7,3.),45.],"n":[Vector3(-1.9,1.9,-2.1),Vector3(2.1,1.5,1.7),48.]}
var app
func frames(n):
 # загрузка участков идёт в потоках и держит паузу
 while app and app.world.get("loading"):await get_tree().process_frame
 for i in n:await get_tree().process_frame
func arrive(code,sky):
 var g=app
 g.cfg.merge({"place":12,"mode":2,"weather":sky[0],"hour":sky[1],"strike":int(code[0]),"angle":int(code[1]),"trailer":int(code[2]) if code.length()>2 else 3,"truck":int(code[3]) if code.length()>3 else 0,"paint":int(code[4]) if code.length()>4 else (int(code[3]) if code.length()>3 else 0),"camera":2,"pilot":true,"sway":true,"hud":false,"density":0,"slow":0},true)
 g.rebuild()
 g.begin(true)
 g.s=R.HIT-46.
 g.reset_pose()
 g.speed=[30.,60.,90.][g.cfg.strike]/3.6
 await frames(6)
func shot(name):
 await RenderingServer.frame_post_draw
 get_viewport().get_texture().get_image().save_jpg(app.capture_dir.path_join(name+".jpg"),.93)
const RIDE={"m":[Vector3(-1.5,2.85,-8.2),Vector3(-.35,2.5,-4.),24.],"o":[Vector3(-4.6,2.7,-5.4),Vector3(-.7,2.45,-3.9),26.],"r":[Vector3(2.7,2.5,-12.),Vector3(.2,1.5,-3.),42.],"l":[Vector3(-6.4,2.5,-10.),Vector3(0.,1.5,-3.),44.],"k":[Vector3(5.4,5.2,-7.5),Vector3(0.,1.3,-1.),50.]}
func look(k):
 var g=app
 if RIDE.has(k):
  # едет вместе с тягачом, курс как в момент удара
  var t=g.crash.steady(g.car.rig)
  g.camera=7
  g.cam.position=t*RIDE[k][0]
  g.cam.look_at(t*RIDE[k][1])
  g.look=Vector2(g.cam.rotation.y,g.cam.rotation.x)
  g.zoom=55./RIDE[k][2]
  g.cam.fov=RIDE[k][2]
  return
 if k=="c":
  g.camera=0
  g.look=Vector2.ZERO
  g.cam.fov=63.
  g.zoom=1.
  return
 var q=SPOT[k]
 var o=g.stage.position+Vector3(R.x(R.HIT),R.h(R.HIT),-R.HIT)
 g.camera=7
 g.cam.position=o+q[0]
 g.cam.look_at(o+q[1])
 g.look=Vector2(g.cam.rotation.y,g.cam.rotation.x)
 g.zoom=55./q[2]
 g.cam.fov=q[2]
func run(a,mode):
 app=a
 if mode.begins_with("wreckperf"):
  await perf(mode)
  return
 if mode.begins_with("wreckface"):
  # водитель у трёх тягачей: спереди (m) и сбоку (o), руль прямо и с поворотом
  for i in 3:
   await arrive("003%d"%i,[1,0])
   app.crash.yaw0=app.heading
   for q in [0.,.12]:
    app.cfg.pilot=false
    app.speed=0.
    app.photo=true
    app.steer=q
    app.car.update(0.,0.,q,false,false,0,app.clk,-1.,0.)
    for k in "mo":
     look(k)
     await frames(4)
     await shot("wreck-face%d-%s-%s"%[i,"0_1" if q==0. else "0_3",k])
   app.photo=false
  return
 if mode.begins_with("wreckexit"):
  await frames(5)
  return
 if mode.begins_with("wreckdrive"):
  await drive()
  return
 var part=mode.get_slice(":",1).split(";")
 var cams=part[1] if part.size()>1 else "sftc"
 var times=[.05,.1,.2,.4,1.,3.]
 if part.size()>2:
  times=[]
  for t in part[2].split(","):times.append(float(t))
 for item in part[0].split(","):
  var code=item.get_slice("@",0)
  var sky=[1,0]
  if "@" in item:sky=[int(item.get_slice("@",1).get_slice(".",0)),int(item.get_slice("@",1).get_slice(".",1))]
  await arrive(code,sky)
  var g=app
  var end=g.clk+14.
  while g.hit<0. and g.clk<end:await get_tree().process_frame
  for t in times:
   while g.hit>=0. and g.hit<t-.004:await get_tree().process_frame
   var keep=g.camera
   g.photo=true
   for k in cams:
    look(k)
    await frames(3 if k!="c" else 5)
    await shot("wreck-%s-%s-%s"%[item.replace("@","_"),str(t).replace(".","_"),k])
   g.photo=false
   g.camera=keep
  print("IMPACT ",item," ",g.crash.report)
  g.hit=-1.
  g.rebuild()
  g.restart()
  await frames(3)
  print("CHECK reset ",item," s=",snapped(g.s,.1)," parts=",g.crash.pieces.size())
func drive():
 # обычная поездка: наезд на попутную легковую и фуру, скольжение бортом по отбойнику
 var g=app
 for part in [["car",5,24.,7.,false],["lorry",5,24.,12.,true],["rail",0,19.,0.,false],["head",0,15.,0.,false],["headlorry",0,15.,0.,true]]:
  g.cfg.merge({"place":part[1],"mode":0,"weather":1,"hour":0,"trailer":0,"truck":0,"paint":0,"camera":2,"pilot":true,"sway":true,"hud":false,"density":3,"slow":0},true)
  g.rebuild()
  g.begin(true)
  g.speed=part[2]
  await frames(20)
  g.cfg.pilot=false
  if part[0].begins_with("head"):
   # встречная машина: наш тягач выехал на её полосу
   g.side=-R.lane(g.s)
   for f in g.traffic.fleets:
    if f.lane!=1 or (f.rear>4.)!=part[4]:continue
    f.s=g.s+34.
    for o in g.traffic.fleets:
     if o!=f and o.lane==1 and absf(o.s-f.s)<60.:o.s+=140.
    break
  elif part[0]!="rail":
   for f in g.traffic.fleets:
    if f.lane!=0 or (f.rear>4.)!=part[4]:continue
    f.s=g.s+14.+f.rear
    f.v=part[3]
    # соседи не должны стоять между нами
    for o in g.traffic.fleets:
     if o!=f and o.lane==0 and absf(o.s-f.s)<40.:o.s+=90.
    break
  else:
   g.side=R.edge(g.s)-1.3
   g.heading=R.yaw(g.s)-.09
   g.debug_input[KEY_D]=true
  var t0=g.clk
  var got=-1.
  while g.clk-t0<4.:
   await get_tree().process_frame
   g.speed=maxf(g.speed,part[2]*.6) if part[0]=="rail" else g.speed
   if g.battered and got<0.:got=g.clk
   if got>=0. and g.clk-got>=0.:break
  for t in [.06,.35,1.2]:
   while g.clk-got<t:await get_tree().process_frame
   g.photo=true
   for k in "rlk":
    g.crash.yaw0=g.heading
    look(k)
    await frames(4)
    await shot("wreck-%s-%s-%s"%[part[0],str(t).replace(".","_"),k])
   g.photo=false
   g.camera=2
  g.debug_input.clear()
  print("SHOT drive ",part[0]," got ",got-t0," speed ",g.speed," crush ",g.crash.hurt.slice(0,26)," pieces ",g.crash.pieces.size())
func perf(mode):
 DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
 for item in mode.get_slice(":",1).split(","):
  await arrive(item.get_slice("@",0),[1,0] if not "@" in item else [int(item.get_slice("@",1).get_slice(".",0)),int(item.get_slice("@",1).get_slice(".",1))])
  var g=app
  g.select(2)
  var list=[]
  var last=Time.get_ticks_usec()
  var mark=-1
  while g.hit<2.:
   await get_tree().process_frame
   var now=Time.get_ticks_usec()
   list.append((now-last)*.001)
   last=now
   if mark<0 and g.hit>=0.:mark=list.size()-1
   if list.size()>8000:break
  var after=list.slice(mark+1)
  var top=after.duplicate()
  top.sort()
  print("PERF wreck ",item," impact frame ",snapped(list[mark],.1)," ms, next ",list.slice(mark+1,mark+7).map(func(v):return snapped(v,.1)),", after avg ",snapped(top.reduce(func(x,y):return x+y,0.)/top.size(),.01)," p95 ",snapped(top[int(top.size()*.95)],.1)," max ",snapped(top[-1],.1)," before avg ",snapped(list.slice(maxi(0,mark-60),mark).reduce(func(x,y):return x+y,0.)/minf(60.,mark),.01))
  g.hit=-1.
  g.rebuild()
  g.restart()
  await frames(3)
