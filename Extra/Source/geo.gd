extends RefCounted
const U=Vector3.UP
const R=Vector3.RIGHT
const B=Vector3.BACK
const Z=Vector3.ZERO
static var mats={}
static var colors={}
static var meshes={}
var pool={}
class Part:
 var pt=PackedVector3Array()
 var norm=PackedVector3Array()
 var uv=PackedVector2Array()
 var extra=PackedVector2Array()
 var col=PackedColorArray()
 var ix=PackedInt32Array()
 func v(p,n,t,c):
  pt.append(p)
  norm.append(n)
  uv.append(t)
  col.append(c)
 func face(i,j,k,l):
  ix.append(i)
  ix.append(k)
  ix.append(j)
  ix.append(i)
  ix.append(l)
  ix.append(k)
 func submit(m,mat):
  var ar=[]
  ar.resize(Mesh.ARRAY_MAX)
  ar[Mesh.ARRAY_VERTEX]=pt
  ar[Mesh.ARRAY_NORMAL]=norm
  if extra.size():ar[Mesh.ARRAY_TEX_UV2]=extra
  ar[Mesh.ARRAY_TEX_UV]=uv
  ar[Mesh.ARRAY_COLOR]=col
  ar[Mesh.ARRAY_INDEX]=ix
  m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
  m.surface_set_material(m.get_surface_count()-1,mat)

static func color(c):
 if c is Color:return c
 return Color(c)
static func tx(name):
 return load("res://data/"+name+(".png" if name=="trees" else ".jpg"))
# Замок для главного потока: пока сборщик участка держит его и просит что-то у видеокарты, ответить может только
# главный поток. Поэтому он не спит на замке, а выполняет очередь рендера и пробует снова
static func grab(m):
 if OS.get_thread_caller_id()!=OS.get_main_thread_id():
  m.lock()
  return
 while not m.try_lock():
  RenderingServer.force_sync()
  OS.delay_usec(300)
# Тень одной поверхностью: у дома или крана 6–10 материалов, и каждый рисовался бы заново во всех каскадах
static var proxy_mat
static var alpha_code={}
static func opaque(mat):
 if mat==null:return true
 if mat is BaseMaterial3D:return mat.transparency==BaseMaterial3D.TRANSPARENCY_DISABLED
 if mat is ShaderMaterial and mat.shader:
  var id=mat.shader.resource_path
  if not alpha_code.has(id):alpha_code[id]=not "ALPHA" in mat.shader.code and not "discard" in mat.shader.code
  return alpha_code[id]
 return true
static func shade_once(root,least=3):
 for n in root.find_children("*","MeshInstance3D",true,false)+([root] if root is MeshInstance3D else []):
  var m=n.mesh
  if m==null or n.cast_shadow!=GeometryInstance3D.SHADOW_CASTING_SETTING_ON or m.get_surface_count()<least:continue
  if n.material_override:continue
  var q=m.get_meta("shade") if m.has_meta("shade") else null
  if q==null:
   var st=SurfaceTool.new()
   var any=false
   for i in m.get_surface_count():
    if opaque(m.surface_get_material(i)):
     st.append_from(m,i,Transform3D())
     any=true
   if not any:continue
   if proxy_mat==null:proxy_mat=StandardMaterial3D.new()
   st.set_material(proxy_mat)
   q=st.commit()
   m.set_meta("shade",q)
  var c=MeshInstance3D.new()
  c.mesh=q
  c.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
  c.layers=n.layers
  c.visibility_range_begin=n.visibility_range_begin
  c.visibility_range_end=n.visibility_range_end
  c.visibility_range_begin_margin=n.visibility_range_begin_margin
  c.visibility_range_end_margin=n.visibility_range_end_margin
  c.custom_aabb=n.custom_aabb
  n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  n.add_child(c)
static var kept=[]
static func keep_shaders():
 # все шейдеры компилируются на заставке: потом фоновая сборка участков не останавливает кадр
 for f in DirAccess.get_files_at("res://"):
  var n=f.trim_suffix(".remap")
  if n.ends_with(".gdshader") and not kept.has(n):kept.append(load("res://"+n))
static func shader(path,params={}):
 var mat=ShaderMaterial.new()
 mat.shader=load("res://"+path+".gdshader")
 for key in params:mat.set_shader_parameter(key,params[key])
 return mat
static func standard(key,rough=.72,metal=0.0,tex="",scale=1.0,emit="",gain=1.0):
 var m=StandardMaterial3D.new()
 m.roughness=rough
 m.metallic=metal
 m.vertex_color_use_as_albedo=true
 m.vertex_color_is_srgb=true
 if tex!="":
  m.albedo_texture=tx(tex)
  m.uv1_scale=Vector3.ONE*scale
  m.uv1_triplanar=true
  m.uv1_triplanar_sharpness=6.0
  m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
 if emit!="":
  m.emission_enabled=true
  m.emission=color(emit)
  m.emission_energy_multiplier=gain
 mats[key]=m
 return m
static func setup():
 standard("")
 standard("rubber",.78)
 standard("alloy",.32,.68)
 standard("chrome",.18,.87)
 standard("car",.27,.46).clearcoat_enabled=true
 standard("darkglass",.12,.52)
 standard("lens",.21,.17)
 standard("trim",.48,.15)
 standard("metal",.51,.45,"steel",.52)
 standard("stone",.87,.03,"concrete",.3)
 standard("wall",.9,0,"brick",.36)
 standard("slate",.85,0,"slate",.41)
 standard("rock",.91,0,"boulder",.25)
 standard("yard",.8,0,"dock",.12)
 standard("grain",.6,.02,"leather",2.4)
 for e in [["led","effaff",3.0],["red","ff2205",2.0],["amber","ff8d1c",2.3],["blue","126aff",5.5],["lamp","ffd099",4.0],["lit","ffe5bb",.52]]:
  standard(e[0],.25,.1,"",1.,e[1],e[2])
 var m=standard("glass",.11,.38)
 m.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
 m.cull_mode=BaseMaterial3D.CULL_DISABLED
# Волнистая балка отбойника между точками a и b, out смотрит на дорогу
const WAVE=[[0.,.155],[.022,.150],[.070,.118],[.082,.094],[.078,.066],[.050,.034],[.010,.012],[.004,0.],[.010,-.012],[.050,-.034],[.078,-.066],[.082,-.094],[.070,-.118],[.022,-.150],[0.,-.155]]
func wbeam(a,b,oa,ob,t,s0,s1,key="galva"):
 var h=part(key)
 t=color(t)
 var k=h.pt.size()
 var n=WAVE.size()
 for i in n:
  var p=WAVE[maxi(0,i-1)]
  var q=WAVE[mini(n-1,i+1)]
  var d=Vector2(q[0]-p[0],q[1]-p[1]).normalized()
  for e in 2:
   var o=oa if e==0 else ob
   h.v((a if e==0 else b)+o*WAVE[i][0]+U*WAVE[i][1],(o*(-d.y)+U*d.x).normalized(),Vector2(s0 if e==0 else s1,i*.034),t)
  if i:
   var l=k+i*2
   h.face(l-2,l-1,l+1,l)
static func group(parent,p=Z,rot=Z):
 var g=Node3D.new()
 parent.add_child(g)
 g.position=p
 g.rotation=rot
 return g
static func put(parent,m,p=Z,rot=Z):
 var n=MeshInstance3D.new()
 n.mesh=m
 parent.add_child(n)
 n.position=p
 n.rotation=rot
 return n
static func label(parent,text,p,sz,rot=Z,c="faf8ed",em=false):
 var l=Label3D.new()
 parent.add_child(l)
 l.position=p
 l.rotation=rot
 l.font_size=72
 l.text=text
 l.pixel_size=sz/52.0
 l.outline_size=0
 l.modulate=color(c)
 l.shaded=not em
 l.double_sided=false
 l.alpha_cut=Label3D.ALPHA_CUT_DISCARD
 l.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
 return l
func part(k):
 if not pool.has(k):pool[k]=Part.new()
 return pool[k]
func mesh():
 var m=ArrayMesh.new()
 for k in pool:pool[k].submit(m,mats[k] if k is String else k)
 pool.clear()
 return m
func done(node,p=Z,rot=Z):
 return put(node,mesh(),p,rot)
func q(a,b,c,d,t,key="",uv0=Vector2.ZERO,uv1=Vector2.ONE):
 var h=part(key)
 var n=(b-a).cross(d-a).normalized()
 var i=h.pt.size()
 t=color(t)
 h.v(a,n,Vector2(uv0.x,uv1.y),t)
 h.v(b,n,uv1,t)
 h.v(c,n,Vector2(uv1.x,uv0.y),t)
 h.v(d,n,uv0,t)
 h.face(i,i+1,i+2,i+3)
func b(p,s,t,key="",rot=Z,rad=0.0):
 var h=part(key)
 var a=Basis.from_euler(rot) if rot is Vector3 else rot
 var f=[a.x*s.x*.5,a.y*s.y*.5,a.z*s.z*.5]
 t=color(t)
 if rad<=0:
  for i in 3:
   var y=f[(i+2)%3]
   for j in [-1,1]:
    var x=f[(i+1)%3]*j
    var u=p+f[i]*j
    var n=f[i].normalized()*j
    var v=h.pt.size()
    h.v(u-x-y,n,Vector2(0,1),t)
    h.v(u+x-y,n,Vector2(1,1),t)
    h.v(u+x+y,n,Vector2(1,0),t)
    h.v(u-x+y,n,Vector2.ZERO,t)
    h.face(v,v+1,v+2,v+3)
  return
 var e=s*.5
 rad=min(rad,min(e.x,min(e.y,e.z))*.96)
 var inner=e-Vector3.ONE*rad
 for i in 3:
  var ix=(i+1)%3
  var iy=(i+2)%3
  for j in [-1,1]:
   var start=h.pt.size()
   var yy=[-e[iy],-e[iy]+rad*.46,-inner[iy],inner[iy],e[iy]-rad*.46,e[iy]]
   var xx=[-e[ix],-e[ix]+rad*.46,-inner[ix],inner[ix],e[ix]-rad*.46,e[ix]]
   for y in 6:
    for x in 6:
     var o=Z
     o[i]=j*e[i]
     o[ix]=xx[x]*j
     o[iy]=yy[y]
     var base=o.clamp(-inner,inner)
     var n=(o-base).normalized()
     h.v(p+a*(base+n*rad),a*n,Vector2(.5+xx[x]/s[ix],.5-yy[y]/s[iy]),t)
     if x*y:
      var v=start+y*6+x
      h.face(v-7,v-6,v,v-1)
func beam(a,b,w,t,key="",depth=-1.):
 var dir=(b-a).normalized()
 if a.distance_to(b)<.00001:return
 var ax=dir.cross(U if abs(dir.y)<.98 else B).normalized()
 self.b((a+b)*.5,Vector3(w,w if depth<0 else depth,a.distance_to(b)),t,key,Basis(ax,dir.cross(ax),dir))
func cyl(p,r,len,t,key="",axis=U,count=20,top=-1.0):
 var h=part(key)
 var y=axis.normalized()
 var x=y.cross(B if abs(y.z)<.98 else R).normalized()
 var z=x.cross(y)
 var dy=y*(len*.5)
 if top<0:top=r
 t=color(t)
 var k=h.pt.size()
 for i in count+1:
  var phi=TAU*i/count
  var d=x*cos(phi)+z*sin(phi)
  var uv=Vector2(cos(phi),sin(phi))*.5+Vector2(.5,.5)
  var n=(d+y*((r-top)/len)).normalized()
  h.v(p-dy+d*r,n,Vector2(float(i)/count,1),t)
  h.v(p+dy+d*top,n,Vector2(float(i)/count,0),t)
  h.v(p-dy+d*r,-y,uv,t)
  h.v(p+dy+d*top,y,uv,t)
  if i:
   var l=k+i*4
   h.face(l-4,l-3,l+1,l)
   if i>1:
    h.ix.append_array(PackedInt32Array([k+2,l+2,l-2,k+3,l-1,l+3]))
func tube(a,b,r,t,key="",n=10):
 if a.distance_to(b)>.00001:cyl((a+b)*.5,r,a.distance_to(b),t,key,b-a,n)
func ball(p,s,t,key="",rot=Z,n=14):
 var h=part(key)
 var a=Basis.from_euler(rot)
 var k=h.pt.size()
 t=color(t)
 for j in n+1:
  var th=PI*(float(j)/n-.5)
  for i in n*2+1:
   var ph=PI*i/n
   var d=Vector3(cos(ph)*cos(th),sin(th),sin(ph)*cos(th))
   h.v(p+a*(d*s),a*(d/s).normalized(),Vector2(float(i)/(2*n),1.-float(j)/n),t)
   if i*j:
    var l=k+j*(2*n+1)+i
    h.face(l-2*n-2,l-1,l,l-2*n-1)
func ring(p,r,thick,t,key="",axis=B,n=48,m=10):
 var h=part(key)
 var y=axis.normalized()
 var x=y.cross(B if abs(y.z)<.98 else R).normalized()
 var z=x.cross(y)
 var k=h.pt.size()
 t=color(t)
 for j in n+1:
  var phi=TAU*j/n
  var d=x*cos(phi)+z*sin(phi)
  for i in m+1:
   var th=TAU*i/m
   var a=d*cos(th)+y*sin(th)
   h.v(p+d*r+a*thick,a,Vector2(float(j)/n,float(i)/m),t)
   if i*j:
    var l=k+j*(m+1)+i
    h.face(l-m-2,l-m-1,l,l-1)


# Segmented clothing and limbs, using the same body proportions for villagers and road workers.
static func person(n,work=false,variant=0):
 var g=load("res://geo.gd").new()
 var cloth="e86624" if work else ["464d5d","663939","686458","6d5749"][variant%4]
 var pant="1e2936" if work else "333a45"
 var skin="ad7d60"
 var band="ded7ba"
 g.cyl(U*1.14,.176,.575,cloth,"",U,14,.218)
 g.ball(U*1.387,Vector3(.225,.117,.191),cloth,"",Z,8)
 g.ball(U*.887,Vector3(.185,.103,.155),pant,"",Z,8)
 g.cyl(U*1.48,.082,.211,skin,"",U,12)
 g.cyl(U*1.443,.136,.092,cloth,"",U,14,.125)
 g.ball(U*1.63,Vector3(.11,.134,.119),skin,"",Z,11)
 g.ball(U*1.679,Vector3(.117,.106,.125),"402e22","",Z,9)
 g.ball(U*1.604-B*.111,Vector3(.022,.031,.023),skin,"",Z,6)
 g.b(U*1.635-B*.115,Vector3(.165,.033,.026),"282523","trim",Z,.014)
 g.cyl(U*.922,.188,.052,"241f1b","trim",U,16)
 g.b(U*.921-B*.188,Vector3(.075,.051,.023),"7d7972","alloy")
 if work:
  for i in 2:g.cyl(U*(1.045+i*.149),.196+i*.012,.065,band,"lit",U,16)
  g.ball(U*1.732,Vector3(.139,.102,.151),"edad2b","",Z,9)
  g.cyl(U*1.706-B*.017,.158,.021,"f9b635","",U,19)
  g.b(Vector3(-.103,1.308,-.164),Vector3(.071,.121,.052),"1c2733","trim",Z,.012)
  g.tube(Vector3(-.111,1.312,-.163),Vector3(-.12,1.471,-.163),.006,"202328")
 g.done(n)
 var parts=[]
 for k in [-1,1]:
  var knee=Vector3(0,-.394,-.016)
  g.cyl(-U*.197,.083,.423,pant,"",U,10,.097)
  g.ball(knee,Vector3(.083,.104,.09),pant,"",Z,7)
  g.cyl(Vector3(0,-.581,.002),.056,.396,pant,"",U,11,.083)
  g.ball(Vector3(0,-.783,-.044),Vector3(.082,.069,.154),"211f1e","",Z,8)
  g.b(Vector3(0,-.822,-.039),Vector3(.146,.034,.26),"111213","rubber",Z,.014)
  if work:
   for j in 2:g.cyl(Vector3(0,-.613+.064*j,0),.074+j*.004,.037,band,"lit",U,12)
   g.b(Vector3(k*.079,-.204,.0),Vector3(.06,.172,.139),pant,"",Z,.018)
  var leg=g.done(n,Vector3(k*.099,.839,0))
  leg.rotation.z=k*.077
  parts.append([leg,k])
  var a=Vector3(.028*k,-.275,.017)
  var b=Vector3(.038*k,-.505,-.114) if not work or k<0 else Vector3(.0,-.101,-.198)
  g.ball(Z,Vector3(.083,.09,.1),cloth,"",Z,7)
  g.tube(Z,a,.076,cloth,"",10)
  g.ball(a,Vector3(.073,.073,.073),cloth,"",Z,7)
  g.tube(a,b,.065,cloth,"",10)
  if work:g.tube(a.lerp(b,.55),a.lerp(b,.77),.068,band,"lit",10)
  g.ball(b+(b-a).normalized()*.058,Vector3(.048,.073,.055),"24272b" if work else skin,"",Z,8)
  parts.append([g.done(n,Vector3(k*.204,1.382,0)),-k])
 return parts
