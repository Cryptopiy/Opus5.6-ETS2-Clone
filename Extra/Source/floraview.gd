extends RefCounted
# Стенд растительности: sh tools/view.sh floraview 0,4,100. i вид вблизи, 100+i дальний вид рядом с ближним, 200 полоса леса
const F=preload("res://flora.gd")
static func put(root,list,far,lod=0):
 for t in list:
  var k=t[0]
  var s=t[2]/F.HEIGHT[k]
  var mm=MultiMesh.new()
  mm.transform_format=MultiMesh.TRANSFORM_3D
  mm.use_custom_data=true
  mm.mesh=F.far_quad if far else (F.mid[k] if lod else F.near[k])
  mm.instance_count=1
  var b=Basis(Vector3.UP,t[3])
  mm.set_instance_transform(0,Transform3D(b.scaled(Vector3(F.span[k].x*s,F.span[k].y*s,F.span[k].x*s) if far else Vector3.ONE*s),t[1]))
  mm.set_instance_custom_data(0,Color(F.TONE[k],F.TONE[k],F.TONE[k],k))
  var o=MultiMeshInstance3D.new()
  o.multimesh=mm
  o.extra_cull_margin=20.
  if not far:o.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  root.add_child(o)
static func demo(i):
 if F.near.is_empty():F.setup()
 var root=Node3D.new()
 var winter=i>=1000
 i=i%1000
 for m in [F.leaf_mat,F.bark_mat,F.far_mat]:
  m.set_shader_parameter("snow",1. if winter else 0.)
  m.set_shader_parameter("swap",5000. if i<100 else 78.)
 var k=i%100
 var h=F.HEIGHT[k]
 if i<100:
  put(root,[[k,Vector3.ZERO,h,.3]],false)
  put(root,[[k,Vector3.ZERO,h,.3]],true)
  F.leaf_mat.set_shader_parameter("near_swap",4000.)
  F.bark_mat.set_shader_parameter("near_swap",4000.)
 # рамка для камеры
 var g=F.G.new()
 for y in [0.,h]:
  for x in [-h*.36,h*.36]:g.b(Vector3(x,y,0),Vector3.ONE*.01,"ffffff","viewfloor")
 g.done(root)
 return root
