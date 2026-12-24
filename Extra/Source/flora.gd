extends RefCounted
# Деревья и кусты. Меши готовит tools/trees.py (скелет, карты веточек, затенение), здесь только загрузка и материалы.
# После setup() всё только читается: участки мира строятся в нескольких потоках.
const G=preload("res://geo.gd")
const U=Vector3.UP
static var near=[]      # [Mesh] по видам: поверхность 0 листва, 1 кора; виден до near_swap+5 м
static var mid=[]       # то же дерево вчетверо легче, виден от near_swap-6 до swap+11 м
static var far_quad
static var leaf_mat
static var bark_mat
static var far_mat
static var span=[]      # размеры билборда вида (ширина, высота)
# вид: 0,1,2,18 ель, 3 сосна, 4,9 липа, 5,11 клён, 6,10 берёза, 7 лещина, 8,19 дуб, 12 лиственница, 13 пихта, 14 бузина в цвету, 15 шиповник, 16 дикая изгородь, 17 стриженая изгородь 2,4 м вдоль X, 20 молодая ель, 21 молодой клён, 22 молодая берёза, 23 ель
const KINDS=24
# высота меша, к ней приводят желаемую высоту растения
const HEIGHT=[18.,18.,18.,18.,14.,14.,14.,1.9,14.,14.,14.,14.,18.,18.,1.9,1.9,1.9,1.4,18.,14.,4.,5.,6.,18.]
# общая яркость вида
const TONE=[1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.,1.]
const CONIFER=[0,0,1,1,2,18,18,23,23,13,3,12]
const LOWLAND=[4,4,8,8,19,9,5,5,11,6,10]
const UPLAND=[6,6,10,5,11,9,12]
const SHRUB=[7,7,16,16,14,15]
const GARDEN=[7,15,16,14]
# случайный вид: "conifer", "broad", "bush", "garden"; region как в road.gd
static func pick(group,rng,region=2):
 var a=CONIFER if group=="conifer" else (SHRUB if group=="bush" else GARDEN if group=="garden" else (LOWLAND if region>1 else UPLAND))
 return a[rng.randi()%a.size()]
# рост меньше взрослого получает молодая форма, иначе листва мельчает вместе с деревом
static func fit(kind,h):
 if HEIGHT[kind]<2. and kind!=17 and h>2.7:return [21,16,22,21,22][int(h*97.)%5]
 if h>=5.6 or HEIGHT[kind]<9.:return kind
 if kind in [0,1,2,12,13,18,23]:return 20 if h<5. else kind
 return 22 if kind in [6,10] else 21
static func arrays(raw,p,nv,ni,leaf):
 # порядок полей задаёт pack() в tools/trees.py
 var ar=[]
 ar.resize(Mesh.ARRAY_MAX)
 ar[Mesh.ARRAY_VERTEX]=raw.slice(p,p+nv*12).to_vector3_array()
 p+=nv*12
 ar[Mesh.ARRAY_NORMAL]=raw.slice(p,p+nv*12).to_vector3_array()
 p+=nv*12
 ar[Mesh.ARRAY_TEX_UV]=raw.slice(p,p+nv*8).to_vector2_array()
 p+=nv*8
 ar[Mesh.ARRAY_COLOR]=raw.slice(p,p+nv*16).to_color_array()
 p+=nv*16
 if leaf:
  ar[Mesh.ARRAY_CUSTOM0]=raw.slice(p,p+nv*16).to_float32_array()
  p+=nv*16
 ar[Mesh.ARRAY_INDEX]=raw.slice(p,p+ni*4).to_int32_array()
 return [ar,p+ni*4]
static func setup():
 var T=func(n):return load("res://data/"+n)
 leaf_mat=G.shader("foliage",{"atlas":T.call("leaf_cards.png"),"winter":T.call("leaf_winter.png"),"normals":T.call("leaf_cards_n.png")})
 bark_mat=G.shader("bark",{"skin":T.call("bark.jpg"),"relief":T.call("bark_n.jpg"),"skin_b":T.call("leaf_bark.jpg"),"relief_b":T.call("leaf_bark_n.jpg"),"skin_w":T.call("leaf_birch.jpg"),"relief_w":T.call("leaf_birch_n.jpg")})
 far_mat=G.shader("distant",{"atlas":T.call("leaf_far.png"),"winter":T.call("leaf_far_w.png"),"normals":T.call("leaf_far_n.png")})
 G.mats["foliage"]=leaf_mat
 G.mats["bark"]=bark_mat
 var f=FileAccess.get_file_as_bytes("res://data/flora.bin")
 var raw=f.slice(4).decompress(f.decode_s32(0),FileAccess.COMPRESSION_GZIP)
 var n=raw.decode_s32(0)
 var p=4+n*32
 var mips=raw.slice(p,p+48).to_float32_array()
 p+=48
 near.clear()
 mid.clear()
 span.clear()
 var crown=PackedVector4Array()
 var size=PackedVector2Array()
 var leafy=PackedFloat32Array()
 crown.resize(24)
 size.resize(24)
 leafy.resize(24)
 for i in n:
  var h=raw.slice(p,p+28).to_float32_array()
  p+=28
  for lvl in 2:
   var k=4+i*32+lvl*16
   var m=ArrayMesh.new()
   var a=arrays(raw,p,raw.decode_s32(k),raw.decode_s32(k+4),true)
   m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,a[0],[],{},Mesh.ARRAY_CUSTOM_RGBA_FLOAT<<Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
   m.surface_set_material(0,leaf_mat)
   a=arrays(raw,a[1],raw.decode_s32(k+8),raw.decode_s32(k+12),false)
   m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,a[0])
   m.surface_set_material(1,bark_mat)
   p=a[1]
   (mid if lvl else near).append(m)
  span.append(Vector2(h[0],h[1]))
  size[i]=span[i]
  crown[i]=Vector4(h[2],h[3],h[4],h[5])
  leafy[i]=h[6]
 for m in [leaf_mat,bark_mat,far_mat]:m.set_shader_parameter("crown",crown)
 far_mat.set_shader_parameter("span",size)
 far_mat.set_shader_parameter("leafy",leafy)
 leaf_mat.set_shader_parameter("keep_mip",mips.slice(0,6))
 far_mat.set_shader_parameter("keep_mip",mips.slice(6,12))
 var g=G.new()
 # плоскость билборда единичного размера, низ в нуле
 g.q(Vector3(-.5,0,0),Vector3(.5,0,0),Vector3(.5,1,0),Vector3(-.5,1,0),Color.WHITE,far_mat)
 far_quad=g.mesh()
