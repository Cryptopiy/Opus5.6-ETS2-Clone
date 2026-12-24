extends RefCounted
# Стенд: 0..2 тягачи с прицепами, 3 цистерна, 4 контейнер, 5 низкорамник, 6 колёса крупно,
# 7..9 одни тягачи, 11 шторный, 12 тягач с навесным, 13 смятый передок, 14..19 крупные планы узлов
const V=preload("res://vehicle.gd")
const CLOSE={14:[0,0,Vector3(.65,1.15,11.7),.75],15:[0,0,Vector3(-1.1,.85,-4.35),.9],16:[1,2,Vector3(.5,1.9,11.2),.95],17:[0,0,Vector3(-1.25,1.75,8.9),.85],18:[2,1,Vector3(.2,1.6,11.4),.95],19:[1,3,Vector3(-1.05,.80,-4.6),.95]}
static func demo(i):
 if CLOSE.has(i):
  var c=CLOSE[i]
  var o=V.new()
  o.setup({"truck":c[0],"trailer":c[1],"paint":c[0],"rim":0,"extras":[false,false,false,true]})
  o.update(0.,0.,0.,true,true,2,.1,-1.,0.)
  frame(o,AABB(c[2]-Vector3.ONE*c[3],Vector3.ONE*c[3]*2.))
  return o
 var cfg={"truck":[0,1,2,0,1,2,0,0,1,2,0,0,1,0][i],"trailer":[0,2,1,1,2,3,0,0,0,0,0,0,3,0][i],"paint":[0,1,2,0,5,6,0,0,1,2,0,0,4,0][i],"rim":[0,0,0,0,1,2,0,0,1,2,0,0,2,0][i],"extras":[i==12,i==12,i==12,true]}
 var n=V.new()
 var t=Time.get_ticks_usec()
 n.setup(cfg)
 print("INFO setup ",i," ms ",(Time.get_ticks_usec()-t)/1000.)
 var c={}
 for m in n.find_children("*","MeshInstance3D",true,false):
  var k="box" if n.box.is_ancestor_of(m) else "rig"
  for s in m.mesh.get_surface_count():c[k]=c.get(k,0)+(m.mesh.surface_get_array_index_len(s) if m.mesh is ArrayMesh else 0)/3
 print("INFO tris ",c)
 n.update(0.,0.,0.,false,true,0,.1,-1.,0.)
 # стенд считает треугольники только у ArrayMesh, тени-плоскости убираем
 for m in n.find_children("*","MeshInstance3D",true,false):
  if m.mesh is PlaneMesh:m.free()
 if i in [3,4,5,11]:
  n.remove_child(n.rig)
  n.rig.free()
  n.rig=null
 elif i>5:
  n.remove_child(n.box)
  n.box.free()
 if i==6:
  # только колёса с осями: остальное прячем за пределы рамки удалением
  n.head.free()
  var w=preload("res://tr_wheel.gd")
  for m in n.rig.find_children("*","MeshInstance3D",true,false):m.free()
  for j in 3:
   var q=MeshInstance3D.new()
   q.mesh=w.get_wheel(j,0)
   n.rig.add_child(q)
   q.position=Vector3(.6*j,.513,-1.15*j)
   q.rotation=Vector3(.3,PI+.5,0)
 if i==13:n.crush(1.)
 return n
static func frame(n,a):
 # вырезаем из мешей кусок внутри рамки, чтобы стенд подъехал к нему вплотную
 for m in n.find_children("*","MeshInstance3D",true,false):
  if m.mesh is PlaneMesh:
   m.mesh=null
   continue
  var t=Transform3D.IDENTITY
  var p=m
  while p!=n:
   t=p.transform*t
   p=p.get_parent()
  var out=ArrayMesh.new()
  for s in m.mesh.get_surface_count():
   var ar=m.mesh.surface_get_arrays(s)
   var pt=ar[Mesh.ARRAY_VERTEX]
   var world=t*pt
   var ix=ar[Mesh.ARRAY_INDEX]
   var map={}
   var keep=PackedInt32Array()
   var id=PackedInt32Array()
   for i in range(0,ix.size(),3):
    if not (a.has_point(world[ix[i]]) and a.has_point(world[ix[i+1]]) and a.has_point(world[ix[i+2]])):continue
    for j in 3:
     var v=ix[i+j]
     if not map.has(v):
      map[v]=keep.size()
      keep.append(v)
     id.append(map[v])
   if id.is_empty():continue
   var o=[]
   o.resize(Mesh.ARRAY_MAX)
   for e in [Mesh.ARRAY_VERTEX,Mesh.ARRAY_NORMAL,Mesh.ARRAY_TEX_UV,Mesh.ARRAY_COLOR]:
    var q=ar[e].duplicate()
    q.resize(keep.size())
    for i in keep.size():q[i]=ar[e][keep[i]]
    o[e]=q
   o[Mesh.ARRAY_INDEX]=id
   out.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,o)
   out.surface_set_material(out.get_surface_count()-1,m.mesh.surface_get_material(s))
  m.mesh=out if out.get_surface_count() else null
