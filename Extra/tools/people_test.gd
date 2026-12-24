extends SceneTree
# Проверка людей без окна: время, фоновые потоки, скольжение стоп на прогулке.
#  Godot --headless --path game --script <полный путь>/tools/people_test.gd
var People
func _init():
 run()
func run():
 await process_frame
 People=load("res://people.gd")
 var t=Time.get_ticks_usec()
 People.warm()
 print("INFO чтение всех, мс ",(Time.get_ticks_usec()-t)/1000.)
 var top=Node3D.new()
 get_root().add_child(top)
 # из восьми потоков сразу
 var out=[]
 out.resize(40)
 var id=WorkerThreadPool.add_group_task(func(i):
  var h=Node3D.new()
  People.place(h,Vector3(i,0,0),0.,People.villager(i),["walk","idle","talk","phone","sit","wave","radio","guard"][i%8])
  out[i]=h,40)
 WorkerThreadPool.wait_for_group_task_completion(id)
 var bad=0
 for h in out:
  if h==null:bad+=1
  else:top.add_child(h)
 print("INFO потоки, неудач ",bad)
 await process_frame
 t=Time.get_ticks_usec()
 for k in 20:
  for h in out:h.get_child(0).pl.advance(.016)
 print("INFO кадр движения на 14 человек, мс ",(Time.get_ticks_usec()-t)/1000./20.*14./40.)
 t=Time.get_ticks_usec()
 var one=People.place(top,Vector3.ZERO,0.,3,"idle")
 print("INFO поставить одного, мс ",(Time.get_ticks_usec()-t)/1000.)
 t=Time.get_ticks_usec()
 var f=People.figure(12)
 print("INFO фигура водителя, мс ",(Time.get_ticks_usec()-t)/1000.," треугольников ",f.surface_get_array_index_len(0)/3)
 for h in out:h.free()
 # прогулка 40 с при 60 кадрах, вершины подошвы в мире
 for who in [0,1,2,3,4,8]:
  var n=People.place(top,Vector3.ZERO,0.,who,"walk")
  var sk=n.sk
  var feet=[sk.find_bone("footL"),sk.find_bone("footR")]
  var ank=sk.get_bone_global_rest(feet[0]).origin.y
  var pts=[Vector3(0,-ank,-.142),Vector3(0,-ank,.052)]
  var prev=[]
  var clk=300.
  var sum=0.
  var worst=[]
  var low=0.
  var mv=0
  for i in 2400:
   clk+=1./60.
   var w=People.stroll(n,clk,0.)
   n.position=Vector3(0,0,-w.x)
   n.rotation.y=w.y
   n.force_update_transform()
   var now=[]
   for k in 2:
    for e in 2:now.append(n.global_transform*(sk.transform*(sk.get_bone_global_pose(feet[k])*pts[e])))
   var y=INF
   for q in now:y=minf(y,q.y)
   low+=y
   if prev.size() and n.speed>.5:
    # самая неподвижная из четырёх точек подошвы: в любой миг хоть одна должна стоять
    var v=INF
    for q in 4:v=minf(v,(now[q]-prev[q]).length()*60.)
    sum+=v
    worst.append(v)
    mv+=1
   prev=now
  worst.sort()
  print("INFO шаг who ",who," опора ползёт в среднем ",snappedf(sum/mv*100.,.1)," см/с, 95% кадров до ",snappedf(worst[int(mv*.95)]*100.,.1),", низ подошвы в среднем ",snappedf(low/2400.*1000.,.1)," мм, скорость ",snappedf(n.pace(),.01))
  n.free()
 quit()
