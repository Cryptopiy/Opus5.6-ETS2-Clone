extends SceneTree
# Сборка ресурсов людей без окна: work/people_out/*.bin -> game/data/people/*.res
#  Godot --headless --path game --script <полный путь>/tools/people_pack.gd
const OUT="res://data/people/"
var src=""
func blob(m,d,k,kind):
 var b=d.slice(int(m.blocks[k][0]),int(m.blocks[k][0]+m.blocks[k][1]))
 return b.to_float32_array() if kind==0 else b.to_int32_array()
func v3(a):
 var r=PackedVector3Array()
 r.resize(a.size()/3)
 for i in r.size():r[i]=Vector3(a[i*3],a[i*3+1],a[i*3+2])
 return r
func _init():
 src=ProjectSettings.globalize_path("res://").path_join("../work/people_out/")
 DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT))
 var only=OS.get_cmdline_user_args()
 for i in 32:
  var f=src+"p%02d.bin"%i
  if not FileAccess.file_exists(f):continue
  if only.size() and not str(i) in only[0].split(","):continue
  var raw=FileAccess.get_file_as_bytes(f)
  var a=raw.decode_u32(0)
  var z=raw.decode_u32(4)
  var m=JSON.parse_string(raw.slice(8,8+a).get_string_from_utf8())
  var d=raw.slice(8+a,8+a+z).decompress(int(m.size),FileAccess.COMPRESSION_DEFLATE)
  var ar=[]
  ar.resize(Mesh.ARRAY_MAX)
  ar[Mesh.ARRAY_VERTEX]=v3(blob(m,d,"v",0))
  ar[Mesh.ARRAY_NORMAL]=v3(blob(m,d,"n",0))
  ar[Mesh.ARRAY_TANGENT]=blob(m,d,"t",0)
  var uv=blob(m,d,"uv",0)
  var u2=PackedVector2Array()
  u2.resize(uv.size()/2)
  for j in u2.size():u2[j]=Vector2(uv[j*2],uv[j*2+1])
  ar[Mesh.ARRAY_TEX_UV]=u2
  var c=blob(m,d,"c",0)
  var c2=PackedColorArray()
  c2.resize(c.size()/4)
  for j in c2.size():c2[j]=Color(c[j*4],c[j*4+1],c[j*4+2],c[j*4+3])
  ar[Mesh.ARRAY_COLOR]=c2
  ar[Mesh.ARRAY_BONES]=blob(m,d,"b",1)
  ar[Mesh.ARRAY_WEIGHTS]=blob(m,d,"w",0)
  var mesh=ArrayMesh.new()
  var low=[]
  var info=[]
  for k in ["f","h"]:
   if m.blocks[k+"0"][1]==0:continue
   # у каждой поверхности только свои вершины
   var s=trim(ar,[blob(m,d,k+"0",1),blob(m,d,k+"1",1),blob(m,d,k+"2",1),blob(m,d,k+"3",1)])
   var lods={}
   for j in 3:
    if s[1][j+1].size():lods[[.0085,.021,.085][j]]=s[1][j+1]
   s[0][Mesh.ARRAY_INDEX]=s[1][0]
   mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,s[0],[],lods)
   mesh.surface_set_name(mesh.get_surface_count()-1,"body" if k=="f" else "hair")
   low.append(s[1][2])
   info.append(s[1].map(func(q):return q.size()/3))
  mesh.custom_aabb=AABB(Vector3(-1.1,-.1,-1.1),Vector3(2.2,2.4,2.2))
  mesh.set_meta("joints",v3(blob(m,d,"j",0)))
  mesh.set_meta("low",low)
  mesh.set_meta("id",m.id)
  print("p%02d "%i,m.id," ",m.verts," ",info," ",ResourceSaver.save(mesh,OUT+"p%02d.res"%i,ResourceSaver.FLAG_COMPRESS))
 if only.size()<2:clips()
 quit()
func trim(ar,ix):
 var mp=PackedInt32Array()
 mp.resize(ar[0].size())
 mp.fill(-1)
 var use=PackedInt32Array()
 var out=[]
 for l in ix:
  var q=PackedInt32Array()
  q.resize(l.size())
  for j in l.size():
   var v=l[j]
   if mp[v]<0:
    mp[v]=use.size()
    use.append(v)
   q[j]=mp[v]
  out.append(q)
 var r=[]
 r.resize(Mesh.ARRAY_MAX)
 for k in [Mesh.ARRAY_VERTEX,Mesh.ARRAY_NORMAL,Mesh.ARRAY_TANGENT,Mesh.ARRAY_TEX_UV,Mesh.ARRAY_COLOR,Mesh.ARRAY_BONES,Mesh.ARRAY_WEIGHTS]:
  var s=ar[k]
  var n=s.size()/ar[0].size()
  var t=s.duplicate()
  t.resize(use.size()*n)
  for j in use.size():
   for e in n:t[j*n+e]=s[use[j]*n+e]
  r[k]=t
 return [r,out]
func clips():
 var m=JSON.parse_string(FileAccess.get_file_as_string(src+"clips.json"))
 var d=FileAccess.get_file_as_bytes(src+"clips.bin").to_float32_array()
 var lib=AnimationLibrary.new()
 var nb=m.bones.size()
 for key in m.clips:
  var c=m.clips[key]
  var n=int(c.frames)
  var at=int(c.at)
  var w=nb*4+3
  var a=Animation.new()
  var loop=key!="steer" and key!="car"
  a.length=n/float(m.fps) if loop else maxf(.01,(n-1)/float(m.fps))
  a.loop_mode=Animation.LOOP_LINEAR if loop else Animation.LOOP_NONE
  a.step=1./m.fps
  var t=a.add_track(Animation.TYPE_POSITION_3D)
  a.track_set_path(t,"Sk:hips")
  for i in n+int(loop):
   var o=at+(i%n)*w
   a.position_track_insert_key(t,i/float(m.fps),Vector3(-d[o],d[o+1],-d[o+2]))
  for b in nb:
   t=a.add_track(Animation.TYPE_ROTATION_3D)
   a.track_set_path(t,"Sk:"+m.bones[b])
   var first=Quaternion(-d[at+3+b*4],d[at+4+b*4],-d[at+5+b*4],d[at+6+b*4]).normalized()
   var move=false
   for i in range(1,n):
    var o=at+i*w+3+b*4
    if absf(first.dot(Quaternion(-d[o],d[o+1],-d[o+2],d[o+3]).normalized()))<.9999999:
     move=true
     break
   if not move:
    a.rotation_track_insert_key(t,0.,first)
    continue
   for i in n+int(loop):
    var o=at+(i%n)*w+3+b*4
    a.rotation_track_insert_key(t,i/float(m.fps),Quaternion(-d[o],d[o+1],-d[o+2],d[o+3]).normalized())
  a.set_meta("stride",float(c.stride))
  lib.add_animation(key,a)
 lib.set_meta("hips",float(m.hips))
 lib.set_meta("bones",PackedStringArray(m.bones))
 var rj=PackedVector3Array()
 for q in m.joints:rj.append(Vector3(-q[0],q[1],-q[2]))
 lib.set_meta("joints",rj)
 var par=PackedInt32Array()
 var raw=FileAccess.get_file_as_bytes(src+"p00.bin")
 for x in JSON.parse_string(raw.slice(8,8+raw.decode_u32(0)).get_string_from_utf8()).parents:par.append(int(x))
 lib.set_meta("parents",par)
 print("clips ",lib.get_animation_list().size()," ",ResourceSaver.save(lib,OUT+"clips.res",ResourceSaver.FLAG_COMPRESS))
