extends Node3D
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
const Flora=preload("res://flora.gd")
const Port=preload("res://port.gd")
const Fix=preload("res://fixtures.gd")
const Tunnel=preload("res://tunnel.gd")
const Homes=preload("res://houses.gd")
const People=preload("res://people.gd")
var glow=.15
var far=preload("res://far.gd").new()
# у каждого потока свой генератор случайных чисел и свой список деревьев
var ctx={}
var ctx_lock=Mutex.new()
# общие меши и материалы нельзя раздавать узлам из двух потоков сразу, сами расчёты идут параллельно
var node_lock=Mutex.new()
func mine():
 var id=OS.get_thread_caller_id()
 ctx_lock.lock()
 if not ctx.has(id):ctx[id]=[RandomNumberGenerator.new(),[]]
 var c=ctx[id]
 ctx_lock.unlock()
 return c
var stock:
 get:return mine()[1]
const D=192
const U=Vector3.UP
const Z=Vector3.ZERO
const B=Vector3.BACK
const X=Vector3.RIGHT
var noise=FastNoiseLite.new()
var broad_noise=FastNoiseLite.new()
var rng:
 get:return mine()[0]
var chunks={}
var last=-1
var road
var soil
var woods
var herb
var peaks
var apron
var water
var seabed
var sea
var mountains
var forest=[]
var grass=[]
var props
var animated=[]
var clk=0.
var crash=false
var incident
var barrier
var day=true
func texture(kind):
 var rng=self.rng
 var img=Image.create(1024,1024,false,Image.FORMAT_RGBA8)
 rng.seed=4287
 if kind==0:
  img.fill(Color(.99,.31,.25))
  for i in 145000:
   var p=Vector2i(rng.randi()%1024,rng.randi()%1024)
   img.set_pixelv(p,Color(1.,rng.randf()*.18,.22))
  for i in 42:
   var p=Vector2(rng.randf()*1024,rng.randf()*1024)
   var ang=rng.randf()*TAU
   for j in rng.randi_range(10,110):
    var dr=Vector2.from_angle(ang+rng.randfn(0,.47))
    ang+=rng.randfn(0.,.21)
    for k in rng.randi_range(2,7):
     p+=dr
     var a=Vector2i(p)
     img.set_pixel(posmod(a.x,1024),posmod(a.y,1024),Color(.12,.06,.19))
     if i%4==0:img.set_pixel(posmod(a.x+1,1024),posmod(a.y,1024),Color(.36,.14,.12))
 else:
  img.fill(Color(0,0,0,0))
  for i in 250:
   var x=rng.randf_range(170,854)
   var length=rng.randf_range(96,780)
   var dx=rng.randfn(0,136)
   var c=Color("858447").lerp(Color("bba36f"),rng.randf()*.53)*rng.randf_range(.62,1.3)
   c.a=1.
   for j in int(length):
    var f=float(j)/length
    var u=int(x+dx*f*f)
    var rad=int((1.-f)*4.)
    if u<10 or u>1014:continue
    for a in range(-rad,rad+1):
     var col=c.darkened(.68*(1.-f))
     if j>length-17 and i%28==0:col=Color("ffefb9")
     img.set_pixel(a+u,1023-j,col)
 img.generate_mipmaps()
 return ImageTexture.create_from_image(img)
func setup():
 G.mats["enamel"]=G.shader("enamel",{"patina":G.tx("base"),"wear":G.tx("gravel")})
 G.mats["shadow"]=G.shader("contact")
 G.mats["galva"]=G.shader("galva",{"stain":G.tx("base")})
 noise.seed=941
 noise.frequency=.0041
 noise.fractal_octaves=5
 noise.fractal_gain=.51
 broad_noise.seed=941
 broad_noise.frequency=.0032
 broad_noise.fractal_octaves=2
 broad_noise.fractal_gain=.38
 var T=func(n):return load("res://data/"+n+".jpg")
 road=G.shader("road",{"tar":T.call("tarmac"),"tar_n":T.call("tarmac_n"),"worn":G.tx("asphalt"),"bumps":G.tx("asphalt_n"),"edge_tex":T.call("grit"),"edge_n":T.call("grit_n"),"wear":texture(0),"flaws":load("res://data/cracks.png")})
 soil=G.shader("soil",{"turf":T.call("turf"),"turf_n":T.call("turf_n"),"duff":T.call("duff"),"duff_n":T.call("duff_n"),"grit":T.call("grit"),"grit_n":T.call("grit_n"),"pale":T.call("limestone"),"pale_n":T.call("limestone_n"),"dark":T.call("granite"),"dark_n":T.call("granite_n"),"field":G.tx("field")})
 Flora.setup()
 Tunnel.setup()
 Homes.setup()
 People.setup()
 G.mats["pavement"]=G.shader("pavement",{"stone":T.call("limestone"),"stone_n":T.call("limestone_n")})
 smoke_mesh=puff()
 herb=G.shader("grass",{})
 build_grass()
 models("res://data/rock_moss_set_01/rock_moss_set_01.gltf",rocks)
 models("res://data/mountainside/mountainside.gltf",cliffs)
 models("res://data/fern_02/fern_02.gltf",ferns,true)
 apron=Port.apron()
 water=G.shader("water",{"noise_tex":G.tx("asphalt_n")})
 water.render_priority=-40
 sea=G.put(self,PlaneMesh.new())
 sea.mesh.size=Vector2(4900,3700)
 sea.material_override=water
 seabed=G.shader("seabed",{})
 var under=G.put(sea,PlaneMesh.new(),Vector3(0,-.45,0))
 under.mesh.size=Vector2(4900,3700)
 under.material_override=seabed
 under.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 add_child(far)
 far.setup()
 water.set_shader_parameter("ridge",far.ridge)
func build_grass():
 for level in 2:build_tufts(level)
func build_tufts(level):
 var g=RandomNumberGenerator.new()
 g.seed=5150
 for kind in 4:
  var a=G.new()
  var p=a.part(herb)
  # лоскуты дерна радиусом около 0,8 м, четвёртый вид узкий для кромки дороги
  var n=([112,92,78,34] if level==0 else [34,30,30,10])[kind]
  for i in n:
   var an=g.randf()*TAU
   var rad=sqrt(g.randf())*[.82,.86,.80,.46][kind]*(1.+.12*sin(an*3.+kind))
   var base=Vector3(cos(an)*rad,-.02,sin(an)*rad)
   var h=[.30,.42,.62,.20][kind]*g.randf_range(.5,1.18)*(1.12-.35*pow(rad/.86,3.))
   var tone=g.randf()
   var face=Vector3.RIGHT.rotated(U,g.randf()*TAU)
   var out=(Vector3(cos(an),0,sin(an))*g.randf_range(.2,1.)+Vector3(g.randfn(0,.5),0,g.randfn(0,.5)))*h*[.42,.5,.30,.55][kind]
   var w=[.0065,.0075,.0045,.009][kind]*g.randf_range(.8,1.3)*(1. if level==0 else 2.3)
   var norm=(face.cross(U)+U*.4).normalized()
   var k=p.pt.size()
   for j in 3:
    var f=j/2.6
    var q=base+U*h*f*(1.-.12*f)+out*f*f
    for e in [-1,1]:p.v(q+face*w*e*(1.-f*.72),(norm+face*e*.5).normalized(),Vector2(tone,1.-f),Color(0,0,0,f))
   p.v(base+U*h*.93+out*1.1,norm,Vector2(tone,0),Color(0,0,0,1.))
   p.face(k,k+1,k+3,k+2)
   p.face(k+2,k+3,k+5,k+4)
   p.ix.append_array(PackedInt32Array([k+4,k+6,k+5]))
   if (kind==2 and i%4==0) or (kind==1 and i%(23 if level==0 else 9)==4):
    # метёлки и цветки
    var tip=base+U*h*.93+out*1.1
    var c=Color(.62,.53,.34,1.) if kind==2 else [Color(.98,.97,.90,1.),Color(1.,.86,.18,1.),Color(.72,.60,.95,1.)][i%3]
    var r=.008 if kind==2 else .013
    for m in 2:
     var d=face.rotated(U,m*1.57)*r
     var l=p.pt.size()
     var up=U*(r*(5.5 if kind==2 else 1.2))
     p.v(tip-d-up*.2,U,Vector2.ZERO,c)
     p.v(tip+d-up*.2,U,Vector2.ZERO,c)
     p.v(tip+d*.5+up,U,Vector2.ZERO,c)
     p.v(tip-d*.5+up,U,Vector2.ZERO,c)
     p.face(l,l+1,l+2,l+3)
  grass.append(a.mesh())
func climate(wet,snow,wind):
 var rn=road.get_shader_parameter("rain")
 var st=get_tree().get_first_node_in_group("street") if is_inside_tree() else null
 Port.climate(wet,rn if rn!=null else 0.,snow,clk,1. if st!=null and st.visible else 0.)
 far.param("snow",snow)
 road.set_shader_parameter("clock",clk)
 for m in [Tunnel.ashlar,Tunnel.lining,G.mats["pavement"]]:
  m.set_shader_parameter("wet",wet)
  m.set_shader_parameter("snow",snow)
 Homes.climate(wet,snow,wind,glow)
 People.climate(wet,snow)
 for m in stones:
  m.set_shader_parameter("wet",wet)
  m.set_shader_parameter("snow",snow)
 for m in [road,soil,G.mats["galva"],Flora.leaf_mat,Flora.bark_mat,Flora.far_mat,herb]:
  m.set_shader_parameter("wet",wet)
  m.set_shader_parameter("snow",snow)
  m.set_shader_parameter("wind",wind)
 water.set_shader_parameter("rain",wind-1.)
 for m in [Flora.leaf_mat,Flora.bark_mat,herb,water]:m.set_shader_parameter("clock",clk)
func elevation(s,d):
 var r=abs(d)
 var w=R.edge(s)
 var f=r-w
 var m=noise.get_noise_2d(d,s)
 var high=R.band(s,-1000.,10650.,1200.)
 var mb=broad_noise.get_noise_2d(d,s)
 var bank=(.6+mb*.95)*min(r,230.)*.60+m*min(26.,f*.11)
 var foot=noise.get_noise_2d(d*5.,s*5.)*min(5.,f*.18)
 var hill=smoothstep(8.,190.,f)*((23.+40.*mb+9.*m)+min(r,330.)*.23*high)
 var h=lerp(foot*.36+max(-2.,f*.047)*m+hill,foot+bank+hill,high)
 h=lerp(h,foot*.32+hill,R.band(s,900.,2470.,700.) if d<0 else R.band(s,0.,1130.,700.))
 if d<0:h+=R.band(s,6000.,10400.,750.)*min(120.,f*1.35)*(1.+m*.77)
 h=lerp(h,-53.+m*13.,R.band(s,1800.,2270.,124.)*(1.-smoothstep(141.,350.,f)))
 if d>0:h=lerp(h,-R.h(s)-14.+foot,R.band(s,5930.,10800.,400.)*smoothstep(.0,14.,f))
 h=lerp(h,-R.h(s)-13.,R.band(s,7980.,8720.,90.)*(1.-smoothstep(305.,540.,f)))
 h=lerp(h,0.,R.band(s,18450.,20300.,310.)*(1.-smoothstep(23.,44.,f)))
 if s<11000 and d<0.:h*=.78
 if h>0. and s<11200.:
  var cap=lerp(118.,190.,R.band(s,6000.,10800.,500.)*float(d<0.))
  h=cap*(1.-exp(-h/cap))
 h*=1.-.62*smoothstep(420.,1250.,r)*(1.-R.band(s,6000.,10600.,500.)*float(d>0.))
 if s>22900.:h=lerp(h,(-12. if d>53 else 0.),smoothstep(22900.,24000.,s))
 h*=smoothstep(0.,6.,f)
 # над тоннелем склон накрывает свод
 var deep=R.tunnel(s)
 if deep>0. and f>1.2:h=max(h,lerp(5.2,9.6+m*2.2,smoothstep(0.,5.,deep))+min(f,30.)*.12*(1.-smoothstep(40.,160.,f)))
 elif f>2.:
  var cut=R.cutting(s)
  if cut>0.:h=max(h,(9.8+m*2.)*pow(cut,1.25)*smoothstep(2.2,10.5,f)+min(f,40.)*.14*cut*(1.-smoothstep(40.,120.,f)))
 return -.09+h
func worldpt(s,d,dy=0.):
 var x=R.x(s)+d*lerp(1./cos(R.yaw(s)),1.,smoothstep(18.,95.,abs(d)))
 return Vector3(x,R.h(s)+dy,-s)
func ground(s,d):
 return worldpt(s,d,elevation(s,d))
func strip(part,left,right,s,u,v,n=U):
 var i=part.pt.size()
 part.v(left,n,Vector2(u,s),Color.WHITE)
 part.v(right,n,Vector2(v,s),Color.WHITE)
 if i:part.face(i-2,i-1,i+1,i)
const XOFF=[-.55,0.,1.,2.,3.5,6.,9.,13.,18.,25.,34.,45.,59.,75.,98.,118.,137.,155.,173.,194.,220.,245.,267.,291.,319.,355.,393.,439.,490.,535.,585.,645.,710.,845.,1020.,1350.]
func surface(field,start,s,d):
 var r=abs(d)-R.edge(s)
 var row=(s-start)/6.
 var seg=min(floori(row),D/6-1)
 var z=row-seg
 var i=clampi(XOFF.bsearch(r)-1,0,XOFF.size()-2)
 var x=inverse_lerp(XOFF[i],XOFF[i+1],r)
 var pts=field[int(d>0)]
 var a=seg*XOFF.size()+i
 var b=a+XOFF.size()
 if x<z:return pts[a]*(1.-z)+pts[b]*(z-x)+pts[b+1]*x
 return pts[a]*(1.-x)+pts[a+1]*(x-z)+pts[b+1]*z
func pave(parent,start):
 var g=G.new()
 var a=g.part(road)
 for j in D/3+1:
  var s=start+j*3.
  var e=R.edge(s)
  var i=a.pt.size()
  var p=R.at(s,0.)
  var normal=Vector3(0.,1.,tan(R.pitch(s))).normalized()
  for k in [-1,1]:
   var d=(e+1.)*k
   a.v(R.at(s,d),normal,Vector2(d,s),Color.WHITE)
   a.extra.append(Vector2(R.highway(s),e))
  if i:a.face(i-2,i-1,i+1,i)
 node_lock.lock()
 var mesh=g.mesh()
 var field=[]
 G.put(parent,mesh).cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 node_lock.unlock()
 var xoff=XOFF
 for k in [-1,1]:
  a=g.part(soil)
  var uv=PackedVector2Array()
  for j in D/6+1:
   var s=start+j*6.
   for l in xoff.size():
    var d=k*(R.edge(s)+xoff[l])
    var h=elevation(s,d)
    var i=a.pt.size()
    var p=worldpt(s,d,h)
    if abs(d)<R.edge(s)+1.2:p.y=R.h(s)-.14
    if R.viaduct(s)>.05 and l<5:p.y-=R.viaduct(s)*29.
    if s>23800. and d>54:p.y=-8.
    var normal=U
    if j*l:
     var r=xoff.size()
     normal=((p-a.pt[i-1]).cross(p-a.pt[i-r])).normalized()*k
     if k>0:a.face(i-r-1,i-r,i,i-1)
     else:a.face(i-1,i,i-r,i-r-1)
     a.norm[i-1]=(a.norm[i-1]+normal).normalized()
    a.v(p,normal,Vector2(d,s),Color(grove(s,d) if l>2 else 0.,0.,0.))
    uv.append(Vector2(float(d<0 and R.region(s)==1),xoff[l]))
  # крайние ряды берут нормаль соседнего, иначе на стыке участков видна полоса
  var rn=xoff.size()
  for l in rn:
   a.norm[l]=a.norm[rn+l]
   a.norm[(D/6)*rn+l]=a.norm[(D/6-1)*rn+l]
  for j in D/6+1:a.norm[j*rn]=a.norm[j*rn+1]
  a.extra=uv
  field.append(a.pt)
  if k<0 and R.tunnel(start+D*.5)>0. or k<0 and (R.tunnel(start+3.)>0. or R.tunnel(start+D-3.)>0.):
   # земля над сводом
   var n=a.pt.size()
   for j in D/6+1:
    var s=start+j*6.
    var deep=R.tunnel(s)
    var w=R.edge(s)+2.
    for l in 5:
     var d=lerp(-w,w,l/4.)
     var hh=(elevation(s,-w) if d<0. else elevation(s,w))
     var pp=worldpt(s,d,lerp(hh,max(elevation(s,-w),elevation(s,w))+.7,1.-abs(d)/w) if deep>0. else -3.)
     a.v(pp,U,Vector2(d,s),Color(.35,0,0))
     uv.append(Vector2(0,9.))
     if j*l and (deep>0. and R.tunnel(s-6.)>0.):
      var q=n+j*5+l
      a.face(q-6,q-5,q,q-1)
   a.extra=uv
  node_lock.lock()
  mesh=g.mesh()
  G.put(parent,mesh)
  node_lock.unlock()
 return field
func grove(s,d):
 # густота леса 0..1, общая для деревьев и подстилки
 var r=abs(d)-R.edge(s)
 if s>23400. or r<3.:return 0.
 if R.viaduct(s)>.04 and r<84.:return 0.
 var n=noise.get_noise_2d(d*3.,s*3.)
 var reg=R.region(s)
 var f=smoothstep(-.36,-.12,n) if reg<2 else smoothstep(.03,.16,n)
 if reg==1 and d>0.:return 0.
 # альпийские склоны у дороги держим лесистыми, поляна справа остаётся
 if reg==0:f=max(f,.62 if d<0. else .40)
 if reg==1:f=max(f,.45)
 if d>0 and r<126.:f*=1.-.97*R.band(s,130.,1140.,30.)
 if r<38. and reg>1:f*=1.-max(R.band(s,18400.,20350.,40.),max(R.band(s,13400.,14150.,40.),R.band(s,12000.,12600.,40.)))
 if s>17900. and s<23000. and r<100.:f*=.0 if r>12. else .5
 if reg==2:f*=smoothstep(5.,16.,r)
 return f*smoothstep(3.,7.5,r)
func batch(parent,m,rows,limit,shadow=true,mat=null):
 # rows: PackedFloat32Array по 16 чисел (3x4 и custom)
 var n=rows.size()/16
 if n==0:return null
 node_lock.lock()
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.use_custom_data=true
 mm.mesh=m
 mm.instance_count=n
 mm.buffer=rows
 var mi=MultiMeshInstance3D.new()
 mi.multimesh=mm
 if mat:mi.material_override=mat
 if limit>0.:mi.visibility_range_end=limit
 if not shadow:mi.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 parent.add_child(mi)
 node_lock.unlock()
 return mi
static func row(b,p,c0,c1,c2,c3):
 return [b.x.x,b.y.x,b.z.x,p.x,b.x.y,b.y.y,b.z.y,p.y,b.x.z,b.y.z,b.z.z,p.z,c0,c1,c2,c3]
func tree(kind,p,h,swap=78.):
 stock.append([Flora.fit(kind,h),p,h,swap])
func flush(parent,start):
 var rng=self.rng
 var ar=stock
 var near={}
 var far_rows=PackedFloat32Array()
 for t in ar:
  var kind=t[0]
  var p=t[1]
  var sp=Flora.span[kind]
  var k=t[2]/Flora.HEIGHT[kind]
  var fat=k*rng.randf_range(.9,1.18)
  var turn=rng.randf()*TAU
  var lum=rng.randf_range(.74,1.16)
  var hue=rng.randf()
  var tone=Vector3(lum*lerp(.92,1.12,hue),lum,lum*lerp(1.06,.82,hue))*Flora.TONE[kind]
  var b=Basis(U,turn)
  far_rows.append_array(PackedFloat32Array(row(b.scaled(Vector3(sp.x*fat,sp.y*k,sp.x*fat)),p,tone.x,tone.y,tone.z,kind)))
  if t[3]>0.:
   var cell=kind*16+clampi(int((-p.z-start)/32.),0,5)*2+int(p.x>R.x(-p.z))
   if not near.has(cell):near[cell]=PackedFloat32Array()
   near[cell].append_array(PackedFloat32Array(row(b.scaled(Vector3(fat,k,fat)),p,tone.x,tone.y,tone.z,kind)))
 var f=batch(parent,Flora.far_quad,far_rows,0.)
 if f:f.extra_cull_margin=12.
 for c in near:
  for lvl in 2:
   var q=batch(parent,(Flora.mid if lvl else Flora.near)[c/16],near[c],140. if lvl else 92.,false)
   if q:q.layers=16
 ar.clear()
func plant(parent,start,field):
 var rng=self.rng
 var g=G.new()
 var reg=R.region(start+80)
 if start<23400:
  # ближний пояс: сетка с дрожанием, дальше редеет
  var bands=[[4.,30.,4.4],[30.,78.,6.2],[78.,190.,8.2],[190.,460.,11.5],[460.,900.,19.]] if reg<2 else [[5.,40.,7.],[40.,90.,8.],[90.,240.,10.5],[240.,620.,16.]]
  for b in bands:
   var gap=b[2]
   for i in int(D/gap):
    for j in int((b[1]-b[0])/gap):
     for k in [-1,1]:
      var s=start+(i+rng.randf())*gap
      var r=b[0]+(j+rng.randf())*gap
      if s>=start+D:continue
      var d=k*(R.edge(s)+r)
      if reg==1 and k>0:continue
      if rng.randf()>grove(s,d):continue
      if R.tunnel(s)>0. and r<20.:continue
      var p=surface(field,start,s,d)
      if reg==1 and p.y<.3:continue
      var edge_row=smoothstep(4.,22.,r)
      var broadleaf=rng.randf()<(.10 if reg==0 else (.24 if reg==1 else .80))
      var kind=Flora.pick("broad" if broadleaf else "conifer",rng,reg)
      var h=rng.randf_range(9.,21.)*(1. if reg<2 else .82)*lerp(.55,1.,edge_row)
      if rng.randf()<.13 and r<40.:h=rng.randf_range(1.6,5.)
      if broadleaf:h=min(h,16.)
      if r>78. and reg<2:h*=1.18
      tree(kind,p-U*.12*(h/18.),h,1. if r<74. else 0.)
      if r<14. and rng.randf()<.55:
       var sb=s+rng.randf_range(-2.,2.)
       if sb>start and sb<start+D:tree(Flora.pick("bush",rng),surface(field,start,sb,k*(R.edge(sb)+rng.randf_range(3.4,9.)))-U*.1,rng.randf_range(.8,2.4),1.)
  # автобан: полосы кустарника и молодых деревьев вдоль откосов, живые изгороди между полями
  if reg==2:
   for i in 230:
    var s=start+rng.randf()*D
    var k=-1 if i%2 else 1
    var r=7.5+pow(rng.randf(),1.4)*34.
    if noise.get_noise_2d(s*2.1+k*400.,r*3.)<.02+r*.004 or (s>13780. and s<13930.):continue
    if s>12250. and s<12420. or s>16100. and s<16280.:continue
    var p=surface(field,start,s,k*(R.edge(s)+r))
    if rng.randf()<.72:tree(Flora.pick("bush",rng),p-U*.12,rng.randf_range(1.2,3.6),1.)
    else:tree(Flora.pick("broad",rng),p-U*.1,rng.randf_range(3.5,9.),1.)
   for k in [-1,1]:
    for line in 2:
     var r0=[62.,150.][line]+rng.randf()*24.
     if rng.randf()<.35:continue
     for i in 46:
      var s=start+i*4.17+rng.randf()*2.
      var p=surface(field,start,s,k*(R.edge(s)+r0+sin(s*.03)*5.))
      if rng.randf()<.8:tree(Flora.pick("bush",rng),p-U*.12,rng.randf_range(1.8,3.8),1. if line==0 else 0.)
      else:tree(Flora.pick("broad",rng),p-U*.1,rng.randf_range(6.,12.),1. if line==0 else 0.)
  # отдельные кусты и берёзки на открытых местах
  for i in (26 if reg!=1 else 14):
   var s=start+rng.randf()*D
   var k=-1 if i%2 else 1
   if reg==1 and k>0:continue
   var r=rng.randf_range(5.,70.)
   if R.tunnel(s)>0. or R.viaduct(s)>.02 or (s>18400. and s<20350. and r<30.) or (s>120. and s<1150. and k>0 and r<24.):continue
   var p=surface(field,start,s,k*(R.edge(s)+r))
   if rng.randf()<.7:tree(Flora.pick("bush",rng),p-U*.1,rng.randf_range(1.,3.2),1.)
   else:tree(Flora.pick("broad",rng),p-U*.1,rng.randf_range(4.,10.),1.)
 if start<23700:
  # трава: ячейки 32 м, чтобы отсекать по дальности; лоскуты ложатся по наклону грунта
  var nx=XOFF.size()
  var open=[]
  for j in 65:
   var s=start+j*3.
   open.append(not (R.viaduct(s)>.02 or R.tunnel(s)>0.))
  for c in 6:
   var rows=[PackedFloat32Array(),PackedFloat32Array(),PackedFloat32Array(),PackedFloat32Array()]
   for i in 1300:
    var rim=i<190
    var t=(c+rng.randf())*32.
    if not open[int(t/3.)]:continue
    var s=start+t
    var right=i%2
    var r=.55+rng.randf()*1.1 if rim else 1.45+pow(rng.randf(),1.7)*26.
    if not rim and rng.randf()<smoothstep(13.,27.,r)*.8:continue
    if s>18450. and s<20300. and r<2.9:continue
    var seg=mini(int(t/6.),D/6-1)
    var z=t/6.-seg
    var q=1 if r<1. else (2 if r<2. else (3 if r<3.5 else (4 if r<6. else (5 if r<9. else (6 if r<13. else (7 if r<18. else (8 if r<25. else 9)))))))
    var x=(r-XOFF[q])/(XOFF[q+1]-XOFF[q])
    var pts=field[right]
    var o=seg*nx+q
    var pa=pts[o]
    var ex=pts[o+1]-pa
    var ez=pts[o+nx]-pa
    if absf(ex.x)<.01:continue
    var gx=ex.y/ex.x
    var gz=(ez.y-gx*ez.x)/ez.z
    var steep=absf(gx)+absf(gz)
    if steep>1.05:
     # на скальном берегу фьорда трава и вереск держатся клочьями
     if right or s<6000. or s>10800. or steep>2.3 or rng.randf()<.40:continue
     if noise.get_noise_2d(s*4.,pa.y*5.)<-.08:continue
    var p=pa+ex*x+ez*z
    if p.y<.4 and s>5900. and s<11000.:continue
    var d=(1. if right else -1.)*(R.edge(s)+r)
    if r>3. and rng.randf()<grove(s,d)*.62:continue
    var kind=3
    if not rim:
     var y=rng.randf()
     kind=0 if y<.58 else (1 if y<.80 else 2)
    var h=(.72+rng.randf()*.63)*lerpf(.62,1.,smoothstep(.6,2.4,r))*lerpf(1.,.62,smoothstep(8.,24.,r))
    var w=.86+rng.randf()*.34
    var an=rng.randf()*TAU
    var ca=cos(an)*w
    var sa=sin(an)*w
    var rr=rows[kind]
    var k=rr.size()
    rr.resize(k+16)
    rr[k]=ca
    rr[k+2]=sa
    rr[k+3]=p.x
    rr[k+4]=ca*gx-sa*gz
    rr[k+5]=h
    rr[k+6]=sa*gx+ca*gz
    rr[k+7]=p.y-.02
    rr[k+8]=-sa
    rr[k+10]=ca
    rr[k+11]=p.z
    rr[k+12]=rng.randf()
    rr[k+13]=s/30000.
    rows[kind]=rr
   for i in 4:
    var fine=batch(parent,grass[i],rows[i],52.,false)
    var rough=batch(parent,grass[4+i],rows[i],112.,false)
    if rough:rough.visibility_range_begin=52.
    for q in [fine,rough]:
     if q:q.layers=16
  # валуны и камни
  if rocks.size():
   var rr=[]
   for i in rocks.size():rr.append(PackedFloat32Array())
   for i in 64:
    var s=start+rng.randf()*D
    var k=-1. if i%2 else 1.
    if R.viaduct(s)>.02 or R.tunnel(s)>0 or (reg==1 and k>0.) or (s>18400 and s<20350):continue
    var r=1.5+pow(rng.randf(),1.6)*42.
    var p=surface(field,start,s,k*(R.edge(s)+r))
    var z=rng.randf_range(.05,.20) if r<6. else rng.randf_range(.14,.75)*(1. if reg<2 else .5)
    var b=Basis.from_euler(Vector3(rng.randfn(0,.2),rng.randf()*TAU,rng.randfn(0,.2))).scaled(Vector3.ONE*z)
    rr[i%rocks.size()].append_array(PackedFloat32Array(row(b,p-U*z*.35,.95,.95,.92,.55 if reg==0 else .8)))
   for i in rocks.size():batch(parent,rocks[i],rr[i],240.)
  if reg<2 and ferns.size():
   var fr=[]
   for i in ferns.size():fr.append(PackedFloat32Array())
   for i in 170:
    var s=start+rng.randf()*D
    var k=-1. if i%2 else 1.
    if R.viaduct(s)>.02 or R.tunnel(s)>0 or (reg==1 and k>0.):continue
    var d=k*(R.edge(s)+rng.randf_range(3.5,20.))
    if rng.randf()>grove(s,d)+.12:continue
    var b=Basis(U,rng.randf()*TAU).scaled(Vector3.ONE*rng.randf_range(.8,1.6))
    fr[i%ferns.size()].append_array(PackedFloat32Array(row(b,surface(field,start,s,d)-U*.03,1,1,1,1)))
   for i in ferns.size():batch(parent,ferns[i],fr[i],110.)
 if g.pool.size():g.done(parent)
var rocks=[]
var cliffs=[]
var stones=[]
var ferns=[]
func models(path,out,leaf=false):
 var n=load(path).instantiate()
 for m in n.find_children("*","MeshInstance3D",true,false):
  var mesh=m.mesh
  for i in mesh.get_surface_count():
   var old=mesh.surface_get_material(i)
   if old is ShaderMaterial:continue
   var mat=G.shader("rock",{"skin":old.albedo_texture,"relief":old.normal_texture,"leaf":leaf})
   mesh.surface_set_material(i,mat)
   stones.append(mat)
  out.append(mesh)
 n.free()

func o_lift(o,v):return o*.082
func infrastructure(parent,start):
 var rng=self.rng
 var g=G.new()
 for j in D/4:
  var s=start+j*4.
  var e=R.edge(s)
  var vi=R.viaduct(s+16.)+R.viaduct(s-16.)
  var tunnel=R.tunnel(s)
  if vi>0. or tunnel>0:
   g.b(R.at(s+2.,0.,-.59),Vector3(11.9,1.08,4.7),"e8e5e0","stone",R.rot(s+2.))
  if vi>.97 and fmod(s,32)==0 and not (s>7970. and s<8730.):
   g.b(R.at(s,0.,-33.),Vector3(4.5,65.,3.),"dedacf","stone",R.rot(s))
   g.b(R.at(s,0.,-1.6),Vector3(10.,1.5,3.),"cacaca","stone",R.rot(s))
  for k in [-1,1]:
   if tunnel>0:continue
   if R.highway(s)>.86:
    var o1=X.rotated(U,R.yaw(s))*k
    var tint=Color(.68,.70,.71).darkened(rng.randf()*.12)
    tint.a=rng.randf_range(.2,.9)
    g.wbeam(R.at(s,k*.17,.62),R.at(s+4.,k*.17,.62),o1,o1,tint,s,s+4.)
    if k>0:
     for h in 2:
      var q=R.at(s+h*2.,0.,.16)
      g.b(q,Vector3(.10,1.10,.06),Color(.58,.60,.61,.9),"galva",R.rot(s))
      g.b(q+U*.46,Vector3(.32,.12,.06),Color(.6,.62,.63,.7),"galva",R.rot(s))
   if s>17900 or (s<5990 and (vi==0 and R.viaduct(s+92.)==0) and sin(.017*s+k)<-.13 and tunnel==0):
    if j%6==0 and s<23800 and not (s>18450 and s<20300):
     Fix.delineator(g,s,k)
    continue
   var d=k*(e+.16)
   var end=k*(R.edge(s+4.)+.16)
   var a=R.at(s,d,.62)
   var b=R.at(s+4.,end,.62)
   var oa=X.rotated(U,R.yaw(s))*-k
   var ob=X.rotated(U,R.yaw(s+4.))*-k
   var tint=Color(.70,.72,.73).darkened(rng.randf()*.10)
   tint.a=rng.randf_range(.25,1.)
   g.wbeam(a,b,oa,ob,tint,s,s+4.)
   for h in ([0.,2.] if R.highway(s)>.5 or vi>0. else [0.]):
    var q=a.lerp(b,h/4.)
    var o=oa.lerp(ob,h/4.).normalized()
    var rot=Basis(o,U,o.cross(U))
    g.b(q-o*.16-U*.36,Vector3(.058,1.16,.115),Color(.60,.62,.63,.9),"galva",rot)
    g.b(q-o*.085,Vector3(.15,.17,.075),Color(.64,.66,.67,.6),"galva",rot)
    g.cyl(q+o*.014,.017,.03,"77736c","alloy",o,6)
   for w in [-.105,-.045,.045,.105]:
    for v in [-.09,.09]:g.cyl(a+o_lift(oa,v)+U*(v+w*.18)+(b-a)*(w*.42),.011,.022,"6f6a63","alloy",oa,6)
   if j%6==0:
    # катафот в ложбине балки
    var rf=a+oa*.052
    g.b(rf,Vector3(.03,.055,.105),"8d9194","galva",Basis(oa,U,oa.cross(U)))
    for y in [-1,1]:g.b(rf+oa.cross(U)*y*.054+oa*.004,Vector3(.024,.045,.004),"f3ede0" if k>0 else "f0a63a","lit",Basis(oa,U,oa.cross(U)))
 if posmod(int(start/D),3)==1 and (start<17700) and R.tunnel(start+126)==0:
  gantry(parent,g,start+126)
 if start>0 and start<23800 and posmod(int(start/D),2)==0 and R.tunnel(start+42.)==0 and R.viaduct(start+42.)<.1:
  var mark=start+42.
  var x=R.edge(mark)+.82
  Fix.road_sign(parent,mark,x,"limit%d"%[70,70,90,50,40][R.region(mark)])
 if start>0 and start<18000:
  var s=start+64
  Fix.road_sign(parent,s,R.edge(s)+.8,"km:%.1f"%(s/1000.))
 if g.pool.size():g.done(parent)
func gantry(parent,_g,s):
 Fix.gantry(parent,s)
 for k in [-1,1]:light(parent,R.at(s,k*2.35+R.highway(s)*4.,8.3)+B*2.4,Color("c5dafa"),1.12,5.,true)
func light(parent,p,col,power,reach,street):
 var l=OmniLight3D.new()
 parent.add_child(l)
 l.position=p
 l.omni_range=reach
 l.omni_attenuation=1.28
 l.light_color=col
 l.light_energy=power*(1.59 if street else 1.)
 l.distance_fade_enabled=true
 l.distance_fade_begin=125.
 l.distance_fade_length=38.
 if street:l.add_to_group("street")
 return l
func chunk(i):
 var parent=Node3D.new()
 rng.seed=46236+i
 var s=i*D
 var field=pave(parent,s)
 plant(parent,s,field)
 # замок отпускаем между шагами, чтобы главный поток не ждал весь участок
 for step in [infrastructure.bind(parent,s),Tunnel.build.bind(self,parent,s,D),extras.bind(parent,s),landmarks.bind(parent,s),flush.bind(parent,s),G.shade_once.bind(parent)]:
  node_lock.lock()
  step.call()
  node_lock.unlock()
 return parent
func extras(parent,start):
 var g=G.new()
 if start<17800 and start>200:
  var mark=start+150.
  var turn=R.yaw(mark+70.)-R.yaw(mark)
  if abs(turn)>.10 and R.tunnel(mark)==0. and R.viaduct(mark)<.1:Fix.road_sign(parent,mark,R.edge(mark)+.95,"bend_left" if turn>0. else "bend_right")
 for s in [18452.,23010.]:
  if s>=start and s<start+D:Fix.road_sign(parent,s,R.edge(s)+1.5,"town:Lindenau" if s<19000. else "townend:Lindenau")
 if start<2300 and start+D>1780:
  for k in [-1,1]:
   for j in D/16:
    var s=start+j*16.
    if s>=1790. and s<2264.:Fix.barrier(g,s,k*(R.edge(s)+.42),16.)
 if g.pool.size():g.done(parent)
# ---- подгрузка: участки строятся задачами в пуле потоков ----
# общие меши помнят, какие узлы их показывают. Поэтому узлы удаляем только под замком: иначе главный поток
# и сборщик участка правят один список одновременно, и игра может упасть
var trash=[]
func sweep(force=false):
 if trash.is_empty():return
 if force:node_lock.lock()
 elif not node_lock.try_lock():return
 var t=Time.get_ticks_usec()
 while trash.size() and (force or Time.get_ticks_usec()-t<2500):
  var n=trash.back()
  if n.get_child_count()>24 and not force:
   for i in 24:n.get_child(n.get_child_count()-1).free()
  else:
   trash.pop_back()
   n.free()
 node_lock.unlock()
var jobs={}                    # номер участка -> задача
var ready_blocks={}            # номер участка -> готовый узел
var arriving=[]                # [узел-источник, узел в сцене]
var loading=false
var progress=1.
const ORDER=[0,-1,1,2,-2,3,4,-3,5,6,7,-4]
func job(i):
 var block=chunk(i)
 ctx_lock.lock()
 ready_blocks[i]=block
 ctx_lock.unlock()
func idle():return jobs.is_empty()
# прогрев: дома, краны, мосты и порталы собираются один раз заранее, тогда переезд в другой регион быстрый
var warm=-1
var stop_warm=false
func prewarm():
 if warm<0:warm=WorkerThreadPool.add_task(func():
  People.warm()
  for i in [100,131,103,64,71,72,41,16,112,133,146,48]:
   if stop_warm:return
   var c=chunk(i)
   node_lock.lock()
   c.free()
   node_lock.unlock(),false)
func finish_jobs():
 sweep()
 stop_warm=true
 if warm>=0:
  if not WorkerThreadPool.is_task_completed(warm):return false
  WorkerThreadPool.wait_for_task_completion(warm)
  warm=-1
 # при выходе: дождаться задач, не блокируя главный поток надолго
 for i in jobs.keys():
  if WorkerThreadPool.is_task_completed(jobs[i]):
   WorkerThreadPool.wait_for_task_completion(jobs[i])
   jobs.erase(i)
 if jobs.is_empty():
  for i in ready_blocks:ready_blocks[i].free()
  ready_blocks.clear()
  for q in arriving:q[0].free()
  arriving.clear()
 return jobs.is_empty()
func _exit_tree():
 stop_warm=true
 if warm>=0:WorkerThreadPool.wait_for_task_completion(warm)
 warm=-1
 for i in jobs:WorkerThreadPool.wait_for_task_completion(jobs[i])
 jobs.clear()
 for i in ready_blocks:ready_blocks[i].free()
 ready_blocks.clear()
 for q in arriving:q[0].free()
 arriving.clear()
 for n in trash:n.free()
 trash.clear()
func load_area(s,immediate=false):
 var mid=floori(s/D)
 if immediate:loading=true
 for i in jobs.keys():
  if not WorkerThreadPool.is_task_completed(jobs[i]):continue
  WorkerThreadPool.wait_for_task_completion(jobs[i])
  jobs.erase(i)
  ctx_lock.lock()
  var block=ready_blocks[i]
  ready_blocks.erase(i)
  ctx_lock.unlock()
  if i<mid-4 or i>mid+7 or chunks.has(i):
   trash.append(block)
   continue
  if loading:
   chunks[i]=block
   add_child(block)
  else:
   # узлы готового участка входят в сцену порциями, чтобы не было рывка
   var holder=Node3D.new()
   chunks[i]=holder
   add_child(holder)
   arriving.append([block,holder])
 for i in chunks.keys():
  if i<mid-4 or i>mid+7:
   var gone=chunks[i]
   remove_child(gone)
   trash.append(gone)
   chunks.erase(i)
 sweep()
 var budget=9 if not loading else 100000
 while arriving.size() and budget>0:
  var block=arriving[0][0]
  var holder=arriving[0][1]
  var left=block.get_child_count()
  if left==0 or not is_instance_valid(holder) or not holder.is_inside_tree():
   trash.append(block)
   arriving.pop_front()
   continue
  var n=block.get_child(left-1)
  block.remove_child(n)
  holder.add_child(n)
  budget-=1
 var have=0
 for j in ORDER:
  var i=mid+j
  if chunks.has(i):
   have+=1
   continue
  if jobs.has(i):continue
  if loading:jobs[i]=WorkerThreadPool.add_task(job.bind(i),true)
  elif jobs.is_empty() and arriving.is_empty():jobs[i]=WorkerThreadPool.add_task(job.bind(i),false)
 progress=have/12.
 if loading and have==12:loading=false
 sea.visible=(s>4900. and s<12000.) or s>22600.
 sea.position.z=-s
 for m in [Flora.leaf_mat,Flora.bark_mat,herb,water]:m.set_shader_parameter("origin",get_parent().position.z)
 far.update(s)
 water.set_shader_parameter("far_pos",far.nodes[1].position)

const BUILD=["985c38","ac7145","98664a","d6c6a9","d5c7b5"]
const LOAD=["9a4632","847261","294963","31586c","8e4632","456860","a36d31"]
func action(parent,node,mode,param=0.):
 node.set_meta("task",mode)
 node.set_meta("par",param)
 node.set_meta("base",node.position)
 node.add_to_group("motion")
func polelamp(parent,_g,s,d,h):
 var p=Fix.lamp(parent,s,d,h,"town" if h<6.5 and R.region(s)==3 else "single")
 light(parent,p-U*.3,Color("ffe1ad"),4.3,h*1.76,true)
func windmill(parent,s,d):
 var rng=self.rng
 Fix.windmill(parent,ground(s,d),action,rng.randf_range(.7,1.1))
func rail(parent,s):
 Fix.railway(parent,s,action)
const BK_COLOR="171a1d"
var smoke_mesh
func puff():
 var q=QuadMesh.new()
 q.size=Vector2(1.5,1.5)
 var m=StandardMaterial3D.new()
 m.albedo_color=Color(.78,.79,.80,.17)
 m.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
 m.billboard_mode=BaseMaterial3D.BILLBOARD_PARTICLES
 m.vertex_color_use_as_albedo=true
 var t=GradientTexture2D.new()
 var gr=Gradient.new()
 gr.colors=PackedColorArray([Color(1,1,1,.9),Color(1,1,1,.4),Color(1,1,1,0)])
 gr.offsets=PackedFloat32Array([0.,.45,1.])
 t.gradient=gr
 t.fill=GradientTexture2D.FILL_RADIAL
 t.fill_from=Vector2(.5,.5)
 t.fill_to=Vector2(1.,.5)
 m.albedo_texture=t
 q.material=m
 return q
func smoke(home):
 # дым из трубы
 var at=home.get_meta("smoke",[])
 if at is Vector3:at=[at]
 if at.is_empty():return
 var n=GPUParticles3D.new()
 n.amount=26
 n.lifetime=6.5
 n.preprocess=6.
 n.local_coords=false
 n.position=at[0]
 n.visibility_aabb=AABB(Vector3(-14,-1,-14),Vector3(28,22,28))
 n.visibility_range_end=260.
 n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 var m=ParticleProcessMaterial.new()
 m.direction=Vector3(.35,1.,.1)
 m.spread=9.
 m.initial_velocity_min=.9
 m.initial_velocity_max=1.4
 m.gravity=Vector3(.13,.03,.03)
 m.scale_min=.5
 m.scale_max=.9
 var c=Curve.new()
 c.max_value=3.
 c.add_point(Vector2(0,.22))
 c.add_point(Vector2(1,2.6))
 var ct=CurveTexture.new()
 ct.curve=c
 m.scale_curve=ct
 var gr=Gradient.new()
 gr.colors=PackedColorArray([Color(1,1,1,0),Color(1,1,1,1),Color(1,1,1,0)])
 gr.offsets=PackedFloat32Array([0.,.08,1.])
 var gt=GradientTexture1D.new()
 gt.gradient=gr
 m.color_ramp=gt
 n.process_material=m
 n.draw_pass_1=smoke_mesh
 home.add_child(n)
func facing(s,k):return R.yaw(s)+(PI*.5 if k<0 else -PI*.5)
func street(parent,start,g):
 var rng=self.rng
 for k in [-1,1]:
  var s=start+rng.randf_range(1.,5.)
  var n=int(start/D)*7+(3 if k>0 else 0)
  var church=false
  while s<start+D-6.:
   if s<18472. or s>20262.:
    s+=8.
    continue
   var style="village"
   var v=[0,1,3,7,2,9,4,8,5,1,0,6][posmod(n,12)]
   if s>19236. and s<19300. and k<0 and int(start/D)==100 and not church:
    church=true
    style="church"
    v=0
   var box=Homes.bounds(style,v)
   var w=box.size.x
   var mid=s+w*.5
   if mid+w*.5>start+D+4.:break
   var back=2.1 if style=="village" and v in [3,4,8] else rng.randf_range(3.0,6.2)
   if style=="church":back=6.
   var d=k*(R.edge(mid)+2.1+back+box.end.z)
   var home=Homes.place(parent,R.at(mid,d,-.05),facing(mid,k),style,v)
   if style=="village" and n%2==0:smoke(home)
   # палисадник: ограда, изгородь, кусты, мелочи у входа
   var f=k*(R.edge(mid)+2.25)
   if back>2.6 and style!="church":
    var kind=["wall","hedge","fence","wall","hedge"][posmod(n*3+1,5)]
    var x=-w*.5-1.
    while x<w*.5+1.:
     var q=mid+x+1.
     if abs(x+1.)>1.5:
      if kind=="fence":
       for t in 7:g.b(R.at(q-.86+t*.285,f,.46),Vector3(.022,.92+.05*sin(t*9.),.085),"b9b4a6" if n%2 else "7c6248","grain",R.rot(q))
       for y in [.24,.72]:g.b(R.at(q,f+k*.03,y),Vector3(.03,.07,2.02),"8d7a62","grain",R.rot(q))
      else:Homes.prop(parent,R.at(q,f,-.02),facing(q,k),kind)
     x+=2.
    for t in 5:tree(Flora.pick("garden",rng),R.at(mid+rng.randf_range(-w*.5,w*.5),f+k*rng.randf_range(.8,back-.9),-.08),rng.randf_range(.6,1.3),1.)
    if n%3==0:Homes.prop(parent,R.at(mid+2.1,f-k*.32,.02),facing(mid,k),"mailbox")
    if n%4==1:Homes.prop(parent,R.at(mid-w*.32,f+k*1.3,.0),facing(mid,k),"bench")
    if n%8==1:People.place(parent,R.at(mid-w*.32+.3,f+k*1.3,.0),facing(mid,k)+PI,People.villager(n+3),"sit")
    if n%5==2:Homes.prop(parent,R.at(mid+w*.36,f+k*1.1,.0),facing(mid,k),"woodpile")
   # дорожка от калитки и отмостка вдоль фасада
   var h0=g.part("pavement")
   var wall=k*(R.edge(mid)+2.1+back)
   for z in [[mid-.62,mid+.62,k*(R.edge(mid)+2.03),wall],[s+.2,s+w-.2,wall-k*1.15,wall+k*.25]]:
    var nd=5
    var ns=maxi(1,int((z[1]-z[0])/2.))
    for a in ns:
     for b in nd:
      var q=h0.pt.size()
      for u in [[a,b],[a,b+1],[a+1,b+1],[a+1,b]]:
       var ss=lerpf(z[0],z[1],float(u[0])/ns)
       var dd=lerpf(z[2],z[3],float(u[1])/nd)
       var at=R.at(ss,dd,.035)
       at.y=maxf(at.y,ground(ss,dd).y+.03)
       h0.v(at,U,Vector2(ss,dd),Color(.75,.55 if u[0] in [0,ns] else .15,0.))
      if k>0:h0.face(q,q+1,q+2,q+3)
      else:h0.face(q+3,q+2,q+1,q)
   for t in 2:
    if rng.randf()<.55:Homes.prop(parent,R.at(mid+(t*2-1)*rng.randf_range(1.3,2.4),d-k*(box.end.z+.55),.02),facing(mid,k),"planter")
   if n%3==1:Homes.prop(parent,R.at(mid+w*.4,k*(R.edge(mid)+1.75),.12),facing(mid,k),"bin")
   if n%2==0:tree(Flora.pick("broad",rng),R.at(mid+w*.5+1.6,k*(R.edge(mid)+rng.randf_range(5.,16.)),-.1),rng.randf_range(6.,11.),1.)
   for t in 2:tree(Flora.pick("broad" if rng.randf()<.8 else "conifer",rng),ground(mid+rng.randf_range(-8.,8.),k*rng.randf_range(30.,58.))-U*.1,rng.randf_range(7.,13.),0.)
   s+=w+rng.randf_range(2.6,7.5)
   n+=1
 # тротуары: брусчатка, гранитный борт с фаской, лоток из булыжника
 var h=g.part("pavement")
 for i in D/4:
  var s=start+i*4.
  if s<18460. or s>20280.:continue
  for k in [-1,1]:
   # профиль поперёк: [d от кромки, высота, вид, грязь]
   var prof=[[-.14,.006,.5,.2],[.17,.004,.5,.7],[.17,.004,.25,.9],[.175,.105,.25,.3],[.20,.124,.25,.1],[.335,.126,.25,.1],[.335,.122,0.,.1],[1.2,.133,0.,0.],[2.02,.139,0.,.75],[2.06,-.12,0.,1.]]
   for j in prof.size()-1:
    if prof[j][2]!=prof[j+1][2]:continue
    var q=h.pt.size()
    for m in 2:
     var ss=s+m*4.
     for w in 2:
      var o=prof[j+w]
      var n=Vector3(-k*(prof[j+1][1]-prof[j][1]),prof[j+1][0]-prof[j][0],0.).normalized()
      h.v(R.at(ss,k*(R.edge(ss)+o[0]),o[1]),n,Vector2(ss,o[0]+o[1]),Color(o[2],o[3],0.))
    if k>0:h.face(q,q+1,q+3,q+2)
    else:h.face(q+2,q+3,q+1,q)
func village(parent,start,g):
 var rng=self.rng
 if start+D>18470. and start<20270.:street(parent,start,g)
 for j in 8:
  var s=start+j*24.
  var town=s>18480 and s<20270
  if town:
   if j%2==0:polelamp(parent,g,s,-(R.edge(s)+1.9),6.)
   if j in [1,4,6]:walker(parent,s)
   if j==5 and int(start/D)%3==0:Homes.prop(parent,R.at(s,-(R.edge(s)+2.6),.05),facing(s,-1),"bus_stop")
   if j==5 and int(start/D)%3==0:
    People.place(parent,R.at(s-.7,-(R.edge(s)+1.45),.134),facing(s,-1)+PI+.35,People.villager(int(s/7.)),"idle")
    People.place(parent,R.at(s+.5,-(R.edge(s)+3.0),.05),facing(s,-1)+PI,3,"sit")
   if j==3 and int(start/D)%2==0:People.pair(parent,R.at(s+6.,-(R.edge(s)+1.3),.134),R.yaw(s)+.4,People.villager(int(s/11.)),People.villager(int(s/11.)+4))
   if j==7 and int(start/D)%2==1:People.place(parent,R.at(s+3.,-(R.edge(s)+1.5),.134),facing(s,-1)+PI-.5,5,"phone")
  # опоры и провода
  var side=R.edge(s)+(2.2 if town else 5.4)
  var side2=R.edge(s+24.)+(2.2 if s+24.>18480 and s+24.<20270 else 5.4)
  var a=R.at(s,side)
  Homes.prop(parent,a if town else ground(s,side),R.yaw(s),"pole")
  var y0=(a if town else ground(s,side)).y
  var y1=(R.at(s+24.,side2) if town else ground(s+24.,side2)).y
  for q in [-.702,0.,.702]:
   var u=Vector3(a.x+q,y0+7.72,a.z)
   var b=R.at(s+24.,side2)
   b=Vector3(b.x+q,y1+7.72,b.z)
   var pos=u
   for t in range(1,8):
    var f=t/7.
    var to=u.lerp(b,f)-U*.62*sin(PI*f)
    g.beam(pos,to,.016,"1d1c1b")
    pos=to
  if not town and s<22900.:
   if j%4==1:
    for i in 5:Homes.prop(parent,ground(s+rng.randf()*30.,(1. if rng.randf()<.6 else -1.)*rng.randf_range(16.,95.)),rng.randf()*TAU,"bale")
   if j==6:
    var k=-1 if int(start/D)%2 else 1
    var v=int(start/D)%2
    Homes.place(parent,ground(s,k*rng.randf_range(38.,62.)),facing(s,k)+rng.randf_range(-.4,.4),"farm" if int(start/D)%3 else "barn",v)
    for i in 6:tree(Flora.pick("broad",rng),ground(s+rng.randf_range(-22.,22.),k*rng.randf_range(24.,84.))-U*.1,rng.randf_range(7.,13.),1.)
   # живая изгородь вдоль поля
   if posmod(int(s/24.),5)<3:
    for i in 9:tree(16,ground(s+i*2.7,-(R.edge(s)+rng.randf_range(4.6,6.2)))-U*.12,rng.randf_range(1.2,2.3),1.)
 if start<=18470. and start+D>18470.:Homes.prop(parent,R.at(18470.,R.edge(18470.)+1.4,0.),R.yaw(18470.),"signpost_village")
func walker(parent,s):
 action(parent,People.place(parent,R.at(s,R.edge(s)+1.2,.133),0.,People.villager(int(s/24.)),"walk"),"walk",s)
func port(parent,start,_g):
 var rng=self.rng
 for l in Port.build(parent,start,rng,action):
  var o=light(parent,l[0],l[1],l[2],l[3],true)
  o.distance_fade_begin=l[4]
  o.distance_fade_length=60.
  o.light_cull_mask=0xFFFFD # слой 2 это салон кабины: лампы без теней не должны светить сквозь крышу
func landmark_bridge(parent,start,_g):
 Fix.bridge(parent,start)
func junction(parent,s):
 Fix.overpass(parent,s)
func landmarks(parent,start):
 var rng=self.rng
 var g=G.new()
 if start<5600:
  for i in 3:
   var s=start+i*62.+28.
   if R.tunnel(s)==0 and R.viaduct(s)<.1 and s<1450:
    var at=ground(s,46.+rng.randf()*40.)
    var home=Homes.place(parent,at-U*.35,facing(s,1)+rng.randf_range(-.3,.3),"chalet",int(start/D)*3+i)
    if i==1:smoke(home)
    for t in 5:tree([0,2,4,6,7][t],ground(s+rng.randf_range(-16.,16.),rng.randf_range(34.,100.))-U*.1,rng.randf_range(4.,13.) if t<4 else 1.6,1.)
    Homes.prop(parent,ground(s+7.,rng.randf_range(30.,40.)),rng.randf()*TAU,"woodpile")
  if start<1450:
   for j in 24:
    var s=start+j*8.
    var p=ground(s,8.52)
    g.b(p+U*.5,Vector3(.109,1.446,.122),"7e6043")
    for y in [.346,.817]:g.beam(p+U*y,ground(s+8.,8.52)+U*y,.11,"896b47")
 if start>5500 and start<10950:
  landmark_bridge(parent,start,g)
  var big=[]
  for i in rocks.size():big.append(PackedFloat32Array())
  for i in 120:
   var s=start+rng.randf()*D
   if R.viaduct(s-10.)>.005 or R.viaduct(s+10.)>.005 or R.tunnel(s)>0:continue
   var near=i<80
   var r=rng.randf_range(2.2,9.) if near else rng.randf_range(9.,34.)
   var d=-R.edge(s)-r
   var z=rng.randf_range(.35,1.05) if near else rng.randf_range(.9,2.3)
   var b=Basis.from_euler(Vector3(rng.randfn(0,.4),rng.randf()*TAU,rng.randfn(0,.4))).scaled(Vector3(z,z*rng.randf_range(.8,1.5),z))
   big[i%rocks.size()].append_array(PackedFloat32Array(row(b,ground(s,d)-U*z*.4,.90,.96,1.,.92)))
  for i in rocks.size():batch(parent,rocks[i],big[i],420.)
  # каменная отсыпка у самой воды
  var sea_rows=[]
  for i in rocks.size():sea_rows.append(PackedFloat32Array())
  var m=0
  for i in 48:
   var s=start+i*4.+rng.randf()*2.
   if R.viaduct(s-10.)>.005 or R.viaduct(s+10.)>.005 or R.tunnel(s)>0:continue
   var r0=1.6
   while r0<14. and ground(s,R.edge(s)+r0).y>.25:r0+=.45
   if r0>=14. or r0<2.:continue
   for j in 4:
    var out=[-.75,-.1,.7,1.9][j]+rng.randfn(0,.25)
    var z=rng.randf_range(.42,1.05)*[.75,1.,1.05,.95][j]
    var q=ground(s+rng.randf_range(-1.5,1.5),R.edge(s)+maxf(1.7,r0+out))
    q.y=maxf(q.y,[-1.,-.15,-.25,-.42][j])-.18*z
    var b=Basis.from_euler(Vector3(rng.randfn(0,.5),rng.randf()*TAU,rng.randfn(0,.5))).scaled(Vector3(z,z*rng.randf_range(.7,1.1),z))
    sea_rows[m%rocks.size()].append_array(PackedFloat32Array(row(b,q,.62,.66,.68,.92)))
    m+=1
  for i in rocks.size():batch(parent,rocks[i],sea_rows[i],300.,false)
  if cliffs.size():
   var cr=PackedFloat32Array()
   for i in 30:
    var s=start+(i+rng.randf())*6.4
    if R.viaduct(s-14.)>.005 or R.viaduct(s+14.)>.005 or R.tunnel(s)>0 or noise.get_noise_1d(s*1.3)<-.2:continue
    var d=-R.edge(s)-rng.randf_range(4.2,11.)
    var z=rng.randf_range(.8,1.5)
    var b=Basis.from_euler(Vector3(rng.randfn(-.12,.08),R.yaw(s)+PI*.5+rng.randfn(0,.22),rng.randfn(0,.16))).scaled(Vector3(z,z*rng.randf_range(.7,1.15),z))
    cr.append_array(PackedFloat32Array(row(b,worldpt(s,d,elevation(s,d)-3.4*z),.46,.50,.52,.94)))
   batch(parent,cliffs[0],cr,520.)
 if start>11000 and start<18000:
  if start<=12185 and start+D>12185:gantry(parent,g,12185.)
  if start<=13786 and start+D>13786:gantry(parent,g,13786.)
  windmill(parent,start+80.,-rng.randf_range(95.,389.))
  if int(start/D)%2:windmill(parent,start+98.,rng.randf_range(112.,366.))
  for j in 6:
   var s=start+j*32.
   if int(start/D)%4==0:
    if j==0:Fix.noise_wall(parent,start,1,192.)
   if s>14700 and s<15700:polelamp(parent,g,s,10.,8.)
  if start<=13855 and start+D>13855:rail(parent,13855.)
  for s in [12305.,16160.]:
   if start<=s and start+D>s:junction(parent,s)
 if start>17900 and start<23000:village(parent,start,g)
 if start>=23800:port(parent,start,g)
 if g.pool.size():g.done(parent)
func sky_life():
 var g=G.new()
 var fly=g.part(G.shader("bird",{}))
 for i in 7:
  var p=Vector3(sin(i*2.1)*17.,cos(i*6.7)*5.,i*5.3)
  var ph=fposmod(i*.377,1.)
  for k in [-1,1]:
   var n=fly.pt.size()
   for q in [[0.,-.13,0.],[0.,.11,0.],[.31,-.15,.5],[.31,.03,.5],[.66,.06,1.]]:fly.v(p+Vector3(q[0]*k,0.,q[1]),U,Vector2.ZERO,Color(q[2],ph,.25+.5*(1.-q[2])))
   fly.ix.append_array(PackedInt32Array([n,n+2,n+1,n+1,n+2,n+3,n+2,n+4,n+3]))
   n=fly.pt.size()
   for q in [[0.,.0,-.30],[.055,.0,-.04],[0.,-.05,.02],[.05,.0,.30]]:fly.v(p+Vector3(q[0]*k,q[1],q[2]),U,Vector2.ZERO,Color(0.,ph,.85))
   fly.ix.append_array(PackedInt32Array([n,n+1,n+2,n+1,n+3,n+2]))
 action(self,g.done(self),"birds")
 g.cyl(Z,2.23,31.,"eceded","",X)
 g.b(Z,Vector3(5.2,.81,32.),"ebebeb")
 for k in [-1,1]:g.cyl(Vector3(-193.,.1,k*6.261),1.547,371.,Color(1.,1.,1.,.26),"glass",X,8,.28)
 action(self,g.done(self),"air")
func move_props(dt,s):
 clk+=dt
 for n in get_tree().get_nodes_in_group("motion"):
  var params=n.get_meta("par")
  var p=n.get_meta("base")
  match n.get_meta("task"):
   "sts","rtg","moor":Port.move(n,n.get_meta("task"),params,p,clk)
   "smoke":
    var v=fposmod(clk*.121+params,1.)
    n.position=p+Vector3(v*v*5.,v*9.,0)
    n.scale=Vector3.ONE*(.36+1.6*v)
   "train":n.position.x=fposmod(clk*23.+94.,375.)-223.
   "spin":n.rotation.z=clk*params+params*12.
   "crane":n.position=p+Vector3(12.*sin(clk*.134+params),3.7*sin(clk*.32+params),0.)
   "ship":n.position=Vector3(3.*cos(params),.21*sin(clk*.47),sin(clk*.075)*31.)
   "walk":
    var w=People.stroll(n,clk,params)
    var u=params+w.x
    n.position=R.at(u,R.edge(u)+1.2,.133)
    n.rotation.y=R.yaw(u)+w.y
   "birds":n.position=R.at(s+168.,sin(.071*clk)*90.+18.,40.+sin(.117*clk)*9.)
   "air":n.position=R.at(s+714.,fposmod(clk*36.,2400.)-930.,271.)

