extends Node
# Стенд для моделей: qa=view:cars:0,1,5[:вечер] -> checks/view-cars-<i>.jpg (4 ракурса на листе). Скрипт отдаёт static func demo(i)->Node3D
const G=preload("res://geo.gd")
var app
func run(a,spec):
 app=a
 var part=spec.split(":")
 var name=part[1]
 var list=part[2].split(",") if part.size()>2 else ["0"]
 var evening=part.size()>3
 var vp=SubViewport.new()
 vp.size=Vector2i(1280,720)
 vp.own_world_3d=true
 vp.msaa_3d=Viewport.MSAA_4X
 vp.render_target_update_mode=SubViewport.UPDATE_ALWAYS
 add_child(vp)
 var root=Node3D.new()
 vp.add_child(root)
 var sky=preload("res://weather.gd").new()
 var we=WorldEnvironment.new()
 we.environment=sky.look_env(evening)
 root.add_child(we)
 var sun=DirectionalLight3D.new()
 sun.rotation_degrees=Vector3(-14. if evening else -40.,-137.,0)
 sun.light_energy=2.2 if evening else 3.05
 sun.light_color=Color("ffb365") if evening else Color("fff3db")
 sun.shadow_enabled=true
 sun.directional_shadow_max_distance=90.
 root.add_child(sun)
 var ground=G.new()
 G.standard("viewfloor",.86,0.,"tarmac",.4)
 ground.b(Vector3(0,-.5,0),Vector3(160,1,160),"cfcbc4","viewfloor")
 ground.done(root)
 var probe=ReflectionProbe.new()
 probe.size=Vector3(60,30,60)
 probe.position=Vector3(0,2.5,0)
 root.add_child(probe)
 var cam=Camera3D.new()
 cam.fov=34.
 root.add_child(cam)
 var script=load("res://"+name+".gd")
 for id in list:
  var n=script.demo(int(id))
  root.add_child(n)
  await get_tree().process_frame
  var box=AABB()
  var first=true
  var count=0
  for m in n.find_children("*","MeshInstance3D",true,false)+([n] if n is MeshInstance3D else []):
   if m.mesh==null:continue
   var b=m.global_transform*m.get_aabb()
   box=b if first else box.merge(b)
   first=false
   for k in m.mesh.get_surface_count():
    var l=m.mesh.surface_get_array_index_len(k)
    count+=(l if l>0 else m.mesh.surface_get_array_len(k))/3
  print("INFO view ",name," ",id," box ",box," tris ",count)
  var sheet=Image.create(2560,1440,false,Image.FORMAT_RGB8)
  var c=box.get_center()
  var size=box.size.length()
  for j in 4:
   var d=[Vector3(-.75,.28,-1.),Vector3(.8,.32,1.),Vector3(-1.,.10,.05),Vector3(-.42,.10,-1.)][j].normalized()
   cam.position=c+d*size*[1.45,1.45,1.6,.82][j]
   if cam.position.y<.4:cam.position.y=.4
   cam.look_at(c)
   for w in 8:await get_tree().process_frame
   await RenderingServer.frame_post_draw
   var im=vp.get_texture().get_image()
   im.convert(Image.FORMAT_RGB8)
   sheet.blit_rect(im,Rect2i(0,0,1280,720),Vector2i(j%2*1280,j/2*720))
  sheet.save_jpg(app.capture_dir.path_join("view-%s-%s.jpg"%[name,id]),.9)
  root.remove_child(n)
  n.queue_free()
 print("QA END view")
 vp.queue_free()
 app.exit_game()
