extends Node3D
# Дальний план из настоящих высот: Циллерталь, Sørfjorden, холмы. Набор меняется, когда состав внутри тоннеля.
const R=preload("res://road.gd")
const SETS=["alps","fjord","low"]
# точка начала участка, сдвиг набора поперёк, доля хода, на которую горы отстают от игрока
const START=[0.,5600.,9800.]
const SHIFT=[Vector2(-120.,0.),Vector2(420.,0.),Vector2(0.,0.)]
const SLIP=[.24,.20,.12]
var nodes=[]
var mats=[]
var ridge
func build(name,idx):
 var a=FileAccess.get_file_as_bytes("res://data/far_%s.bin"%name).to_float32_array()
 var half=a[2]
 var n=int(a[3])
 if idx==1:
  # высоты склонов для отражения в воде
  var im=Image.create_from_data(n,n,false,Image.FORMAT_RF,a.slice(4,4+n*n).to_byte_array())
  ridge=ImageTexture.create_from_image(im)
 var pt=PackedVector3Array()
 var uv=PackedVector2Array()
 var ix=PackedInt32Array()
 pt.resize(n*n)
 uv.resize(n*n)
 var step=2.*half/(n-1)
 var low=1e9
 for j in n:
  for i in n:
   var h=a[4+j*n+i]
   pt[j*n+i]=Vector3(i*step-half,h,j*step-half)
   uv[j*n+i]=Vector2(float(i)/(n-1),float(j)/(n-1))
 for j in n-1:
  for i in n-1:
   var x=pt[j*n+i].x
   var z=pt[j*n+i].z
   if Vector2(x,z).length()>half*.99:continue
   var k=j*n+i
   ix.append_array(PackedInt32Array([k,k+1,k+n,k+1,k+n+1,k+n]))
 var ar=[]
 ar.resize(Mesh.ARRAY_MAX)
 ar[Mesh.ARRAY_VERTEX]=pt
 ar[Mesh.ARRAY_TEX_UV]=uv
 ar[Mesh.ARRAY_INDEX]=ix
 var m=ArrayMesh.new()
 m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
 m.custom_aabb=AABB(Vector3(-half,-900,-half),Vector3(2*half,5000,2*half))
 var mat=ShaderMaterial.new()
 mat.shader=load("res://peaks.gdshader")
 mat.set_shader_parameter("relief",load("res://data/far_%s_n.png"%name))
 mat.set_shader_parameter("mask",load("res://data/far_%s_m.png"%name))
 mat.set_shader_parameter("face",load("res://data/limestone.jpg" if idx!=1 else "res://data/granite.jpg"))
 mat.set_shader_parameter("kind",idx)
 m.surface_set_material(0,mat)
 var o=MeshInstance3D.new()
 o.mesh=m
 o.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 o.layers=1
 add_child(o)
 nodes.append(o)
 mats.append(mat)
func setup():
 for i in 3:build(SETS[i],i)
func which(s):
 return 0 if s<5360. else (1 if s<9670. else 2)
func update(s):
 var k=which(s)
 for i in 3:
  nodes[i].visible=i==k
 var o=nodes[k]
 var base=[R.h(s)*.35+38.,.0,8.][k]
 var lag=(s-START[k])*SLIP[k]
 o.position=Vector3(SHIFT[k].x,base,-s+SHIFT[k].y+lag)
 mats[k].set_shader_parameter("mid",Vector2(-SHIFT[k].x,-(SHIFT[k].y+lag)))
func param(name,value):
 for m in mats:m.set_shader_parameter(name,value)
