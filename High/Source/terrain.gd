extends "res://kit.gd"
var chunks={}
var police=[]
var lamps=[]
var pavement
var foliage
var mountain
var lake
var trees=[]
var smoke=[]
var animated=[]
var noise=FastNoiseLite.new()
var ridges={}
var last_chunk=-999
var rock
var grass
var galvan
var stripe
var concrete
var steel
var coal
var amber
var banks
var stone
var support
var railing
var weed_material
var vault={}
func fetch(path):
 if vault.has(path):return vault[path]
 if threaded:return on_main(fetch.bind(path))
 vault[path]=load(path)
 return vault[path]
func tex(n):return fetch("res://maps/"+n+".jpg")
func surf(n,k="diff"):return fetch("res://surf/"+n+"_"+k+".jpg")
func nat(n):return fetch("res://nature/"+n)
var models={}
func asset(n):
 if models.has(n):return models[n]
 if threaded:return on_main(asset.bind(n))
 var root=load("res://nature/"+n+".glb").instantiate()
 var found=root if root is MeshInstance3D else root.find_children("*","MeshInstance3D",true,false)[0]
 models[n]=found.mesh
 root.free()
 return models[n]
func pbr(n,tile=2.,tint="ffffff",rough=1.,metal=0.,depth=1.):
 var id=str("p",n,tile,tint,rough,metal,depth)
 if mats.has(id):return mats[id]
 if threaded:return on_main(pbr.bind(n,tile,tint,rough,metal,depth))
 var m=StandardMaterial3D.new()
 mats[id]=m
 m.albedo_color=Color(tint)
 m.albedo_texture=surf(n)
 m.normal_enabled=true
 m.normal_texture=surf(n,"nor")
 m.normal_scale=depth
 m.roughness=rough
 m.roughness_texture=surf(n,"arm")
 m.roughness_texture_channel=BaseMaterial3D.TEXTURE_CHANNEL_GREEN
 m.metallic=metal
 m.uv1_triplanar=true
 m.uv1_world_triplanar=true
 m.uv1_scale=O/tile
 m.uv1_triplanar_sharpness=6.
 m.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
 return m
var seasonal=[] # materials that take snow and rain
var crags={}
var trees_of={}
var sizes={}
var imposters=[]
const NEAR=[24.,72.]
var needles=[]
var turf
var turf_crop
var turf_mesh=[]
var shrubs=[]
func crag(n,tex_name,tint="ffffff",grey=.85,gain=1.35,green=.6):
 var m=custom("crag",{"albedo":nat(tex_name+"_c.jpg"),"bumps":nat(tex_name+"_n.jpg"),"moss":surf("leafy_grass"),"mask":tex("wet"),"tint":Color(tint),"grey":grey,"gain":gain,"green":green})
 crags[n]=m
 seasonal.append(m)
func nature():
 var bark=[]
 var quad=meshdata([v(-.5,0,0),v(.5,0,0),v(-.5,1,0),v(.5,1,0)],[Vector2(0,0),Vector2(1,0),Vector2(0,1),Vector2(1,1)],[0,1,2,1,3,2])
 shapes.quad=quad
 sizes=JSON.parse_string(FileAccess.get_file_as_string("res://nature/trees.json"))
 for id in ["fir_a","fir_b","fir_c","fir_d","fir_e","oak","ash","birch","maple","poplar"]:
  var needle_tree=id.begins_with("fir")
  var tint={"oak":"b9c79a","ash":"c2cf9c","birch":"cfd6a0","maple":"c4c98e","poplar":"b8c892"}.get(id,"9db596")
  var tiers=[]
  for tier in 2:
   var mesh=asset(id+str(tier))
   var lims={"from":0. if tier==0 else NEAR[0],"reach":NEAR[tier]}
   var twig=custom("needle",{"albedo":nat("twig.png") if needle_tree else nat("leaf_"+id+".png"),"leaf":true,"tint":Color(tint),"round_leaf":not needle_tree}.merged(lims))
   var stem=custom("needle",{"albedo":surf("pine_bark") if id!="birch" else surf("white_plaster_02"),"leaf":false,"tint":Color("b0a79c")}.merged(lims))
   seasonal.append_array([twig,stem])
   needles.append_array([twig,stem])
   for k in mesh.get_surface_count():
    var part=mesh.surface_get_material(k).resource_name
    mesh.surface_set_material(k,twig if "twig" in part or "leafcard" in part else stem)
   tiers.append(mesh)
  var im=custom("imposter",{"atlas":nat("imp_"+id+"_c.png"),"bumps":nat("imp_"+id+"_n.png"),"tint":Color(tint),"reach":NEAR[1],"warm":0. if needle_tree else 1.,"round_leaf":not needle_tree})
  seasonal.append(im)
  imposters.append(im)
  trees_of[id]=[tiers,im]
 for d in [["drone_rock_01","drone_rock_01"],["drone_rock_02","drone_rock_02"],["mountainside","mountainside"],["boulder_01","boulder_01"],["rock_moss","rock_moss"]]:crag(d[0],d[1])
 for d in [["drone_rock_01","drone_rock_01"],["drone_rock_02","drone_rock_02"],["mountainside","mountainside"],["boulder_01","boulder_01"]]:crag(d[0]+"_dark",d[1],"d2d4d4",.90,1.62,.7)
 for d in [["fern_02_b","fern_02"],["fern_02_c","fern_02"],["shrub_02_a","shrub_02"],["shrub_02_b","shrub_02"],["shrub_02_c","shrub_02"],["shrub_04","shrub_04"],["dandelion_01_c","dandelion_01"],["nettle_plant_tall_a","nettle_plant"]]:
  var m=custom("needle",{"albedo":nat(d[1]+"_c.jpg"),"leaf":false,"reach":95.,"tint":Color("b9c79a")})
  seasonal.append(m)
  shrubs.append([asset(d[0]),m])
 turf=custom("turf",{})
 turf_crop=custom("turf",{"reach":128.,"low":Color(.20,.17,.07),"high":Color(.13,.23,.05),"dry":Color(.70,.54,.22)})
 seasonal.append_array([turf,turf_crop])
 var r=RandomNumberGenerator.new()
 for kind in 3:
  r.seed=90+kind
  var pts=[];var uv=[];var ids=[];var nrm=[]
  for i in [120,92,60][kind]:
   var rad=sqrt(r.randf())*1.05
   var a0=r.randf()*TAU
   var p=v(cos(a0)*rad,0,sin(a0)*rad)
   var yw=Basis(UP,r.randf()*TAU)
   var h=r.randf_range(.10,.30)*[1.,1.55,2.5][kind]
   var bend=r.randf_range(.05,.55)*h
   var w0=r.randf_range(.006,.0125)*[1.,1.,.8][kind]
   var tone=r.randf()
   var k=pts.size()
   for j in 4:
    var t=j/3.
    var cc=p+yw*v(0,h*t*(1.-.18*t),bend*t*t)
    var hw=w0*(1.-t*t*.92)
    if j<3:
     pts.append_array([cc-yw.x*hw,cc+yw.x*hw])
     uv.append_array([Vector2(tone,t),Vector2(tone,t)])
     nrm.append_array([yw.z,yw.z])
    else:
     pts.append(cc);uv.append(Vector2(tone,1.));nrm.append(yw.z)
   ids.append_array([k,k+1,k+2,k+1,k+3,k+2,k+2,k+3,k+4,k+3,k+5,k+4,k+4,k+5,k+6])
  turf_mesh.append(meshdata(pts,uv,ids,nrm))
func scatter(g,mesh,m,items,near=0.,range_end=0.,shadow=true):
 # items: [Transform3D, Color]
 if items.is_empty():return
 var c=Z
 for it in items:c+=it[0].origin
 c/=items.size()
 var xs=[];var cs=[]
 for it in items:
  xs.append(Transform3D(it[0].basis,it[0].origin-c))
  cs.append(it[1])
 var f=Field.new()
 f.mesh=mesh
 f.count=items.size()
 f.custom=true
 f.buffer=transforms(xs,cs)
 var a=spawn("multi")
 a.multimesh=f if threaded else solid(f)
 a.position=c
 if m!=null:a.material_override=m
 if range_end>0.:a.visibility_range_end=range_end
 if near>0.:a.visibility_range_begin=near
 a.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_ON if shadow else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 g.add_child(a)
 return a
func resources():
 pavement=custom("paving",{"road":tex("ruts"),"fine":surf("worn_asphalt"),"fine_n":surf("worn_asphalt","nor"),"old":surf("asphalt_02"),"old_n":surf("asphalt_02","nor"),"mask":tex("wet")})
 seasonal.append(pavement)
 mountain=custom("horizon",{"cliff":surf("marble_cliff_03"),"masks":nat("massif.png"),"slopes":nat("massif_n.png")})
 seasonal.append(mountain)
 lake=custom("water",{"ripple":tex("wet")})
 rock=custom("granite",{"stone":tex("rock_face"),"lichen":tex("grass_path_2")})
 concrete_init()
 nature()
 weed_material=custom("brush",{})
 var pts=[]
 var uv=[]
 var ids=[]
 for i in 42:
  var k=pts.size()
  var b=Basis(UP,rr(0.,TAU))
  var p=v(rr(-.385,.385),-.12,rr(-.24,.24))
  var end=p+b*v(rr(-.21,.21),rr(.188,.594),rr(-.12,.12))
  pts.append_array([p-b.x*.017,p+b.x*.017,end])
  uv.append_array([Vector2(i*.02,0),Vector2(i*.02,0),Vector2(i*.02,1)])
  ids.append_array([k,k+2,k+1])
 shapes.weeds=meshdata(pts,uv,ids)
 grass=custom("soil",{"grass":surf("leafy_grass"),"grass_n":surf("leafy_grass","nor"),"forest":surf("forrest_ground_01"),"gravel":surf("gravel_road"),"gravel_n":surf("gravel_road","nor"),"cliff":surf("marble_cliff_03"),"cliff_n":surf("marble_cliff_03","nor"),"mask":tex("wet"),"lawn":Color("7da063"),"stone":Color("b9bcc0")})
 seasonal.append(grass)
 galvan=mat("a9aeb1",.62,.46,"grain",.83)
 stripe=mat("fffef6",0.,.77,"grain")
 concrete=pbr("concrete_wall_008",3.4,"c6c5c1")
 steel=mat("ced6dc",.77,.25)
 coal=mat("232529",.28,.6)
 amber=lit("ff9c23",1.3)
 railing=pbr("concrete_floor_worn_001",1.7,"c9ced2",.62,.55,.35)
 railing.cull_mode=BaseMaterial3D.CULL_DISABLED
 stone=mat("979992",0.,1.,"gravelly_sand")
 support=mat("777978",.23,.54)
 noise.frequency=.004
 noise.fractal_octaves=7
 noise.fractal_gain=.56
 noise.noise_type=FastNoiseLite.TYPE_SIMPLEX_SMOOTH
 var ranges=[Vector2(.016,.233),Vector2(.254,.464),Vector2(.475,.693),Vector2(.707,.997)]
 for u in ranges:
  trees.append(meshdata([v(-.5,0,0),v(.5,0,0),v(-.5,1,0),v(.5,1,0)],[Vector2(u.x,0),Vector2(u.y,0),Vector2(u.x,1),Vector2(u.y,1)],[0,2,1,1,2,3]))
func concrete_init():
 var sh=SphereMesh.new()
 sh.radial_segments=48
 sh.rings=34
 var arrays=sh.get_mesh_arrays()
 var pts=arrays[Mesh.ARRAY_VERTEX]
 for i in pts.size():
  var p=pts[i]
  var n=noise.get_noise_3dv(p*260.)
  var vein=noise.get_noise_3dv(p*1264.)
  var shear=p.y+.33*p.z+.15*p.x
  var ledge=.036*sin(34.*shear+1.4*vein)
  pts[i]=p*(1.+.26*n+.15*vein+ledge)+v(.26*p.y,.016*sin(shear*56.),0.)
 shapes["cliff"]=meshdata(pts,arrays[Mesh.ARRAY_TEX_UV],arrays[Mesh.ARRAY_INDEX])
func reg(q):return clampi(int(q/6000.),0,4)
func ramp(a,b,t):return smoothstep(a,b,t)
func motorway(q):return ramp(5750,6120,q)*(1.-ramp(11600,11990,q))
func width(q):return 4.12+5.73*motorway(q)
func lane(q):return 1.91+.79*motorway(q)
func rx(q):
 var bend=1.-.77*motorway(q)-.71*ramp(17700.,18000.,q)*(1.-ramp(23600.,24100.,q))
 return bend*(49.*sin(q*.0063)+28.*sin(q*.011-1.6)+7.*cos(.019*q))+106.*sin(.0024*q)
func ry(q):
 var hills=(1.-ramp(4250,6090,q))*102.+(1.-ramp(16600,18450,q))*19.
 return 9.+hills+(hills*.16+1.5)*sin(q*.004)+(hills*.042+.45)*cos(q*.0095)
var zero=0. # road position that sits at z=0; keeps every coordinate small
func base(q):return v(rx(q),ry(q),zero-q)
func yaw(q):return -atan((rx(q+.5)-rx(q-.5)))
func pitch(q):return atan((ry(q+.5)-ry(q-.5))*cos(yaw(q)))
func frame(q):return Basis.from_euler(v(pitch(q),yaw(q),0))
func at(q,x=0.,h=0.):return base(q)+v(cos(yaw(q))*x,h,sin(-yaw(q))*x)
func tube(q):return (q>=1880 and q<2220) or (q>=26500 and q<26760)
func bridge(q):return (q>=880 and q<1260) or (q>=25100 and q<25800)
func gorge(q):
 return ramp(810.,930.,q)*(1.-ramp(1200.,1340.,q))*39.+ramp(25040.,25130.,q)*(1.-ramp(25770.,25850.,q))*36.
func cliffy(q,side):
 # road cuts: 0..1 along the uphill side
 if side<0:return 0.
 var t=reg(q)
 var n=noise.get_noise_2d(q*1.15,731.)
 if t==0:return smoothstep(.02,.2,n)*(1.-smoothstep(.0,1.,gorge(q)/8.))*(1.-ramp(5300.,5700.,q))
 if t==4:return (.55+.45*smoothstep(-.2,.1,n))*(1.-smoothstep(.0,1.,gorge(q)/8.))*ramp(24050.,24300.,q)
 return 0.
func relief(t,q,k,d,side):
 var f=noise.get_noise_2d(d*side*1.9,q*1.6)
 var g=noise.get_noise_2d(d*side*.55+900.,q*.5)
 var ditch=-.34*ramp(.4,1.5,k)*(1.-ramp(1.9,3.6,k))
 var h=0.
 match t:
  0:
   var c=cliffy(q,side)
   if side>0:
    h=maxf(0.,k-2.6)*(.24+.22*f)+c*(ramp(5.,8.8,k)*5.2+ramp(9.,17.,k)*2.6)
    h+=maxf(0.,k-20.)*(.17+.22*g)+ramp(70.,320.,k)*64.
    h=h*ramp(0.,9.,k)
    h+=maxf(0.,k-300.)*(.24+.12*g)
   else:
    h=maxf(0.,k-3.)*(-.085+.2*g)+sin(k*.09+q*.013)*.7*ramp(6.,24.,k)-9.*ramp(16.,90.,k)
    h+=maxf(0.,k-170.)*(.36+.2*g)*ramp(150.,420.,k)
   h+=f*ramp(30.,240.,k)*15.
  4:
   if side>0:h=maxf(0.,k-3.)*(.42+.3*f)+cliffy(q,side)*(ramp(4.4,8.6,k)*8.5+ramp(9.,17.,k)*5.)+ramp(24.,210.,k)*(96.+f*50.)+maxf(0.,k-200.)*(.55+.2*g)
   else:h=-minf(k,46.)*(.42+.34*ramp(6.,16.,k))*ramp(0.,8.,k)+f*1.6*ramp(8.,20.,k)
  3:h=(0. if side>0 or d<62. else -17.)-.0
  2:h=ramp(25.,60.,d)*(sin(.041*d*side+.013*q)*1.9+g*k*.17+maxf(0.,k-240.)*.06)
  _:h=ramp(10.,70.,d)*(sin(.035*d*side+.009*q)*1.7+g*k*.16+maxf(0.,k-300.)*.05)+1.1*ramp(4.,9.,k)*(1.-ramp(14.,26.,k))*signf(sin(q*.0071+side))
 return h+(ditch if t!=3 else 0.)
func land(q,d,side):
 var k=maxf(0.,d-width(q)-.35)
 var t=reg(q)
 var h=relief(t,q,k,d,side)
 var e=q-roundf(q/6000.)*6000.
 var edge=roundf(q/6000.)
 if absf(e)<330. and edge>.5 and edge<4.5:
  var other=int(edge)-1 if e>=0. else int(edge)
  h=lerpf(h,relief(other,q,k,d,side),.5-.5*smoothstep(0.,330.,absf(e)))
 if tube(q):
  if k<3.2:return -.2
  return lerpf(9.05+maxf(0.,k-4.)*.42+noise.get_noise_2d(d*side*3.,q*4.)*3.*ramp(5.,20.,k),maxf(h,2.),ramp(26.,120.,k))
 var g=gorge(q)
 return -.012-(.1*ramp(0.,.6,k) if t!=3 else 0.)+h-(g if bridge(q) else g*ramp(0.,4.+g*1.3,k+.4))
func strip(g,a,b,lo,hi,y,c,repeat_len,step=5,uvwidth=1.):
 var pts=[]
 var uv=[]
 var ids=[]
 for q in range(a,b+1,step):
  var i=pts.size()
  var low=lo.call(q) if lo is Callable else lo
  var high=hi.call(q) if hi is Callable else hi
  for x in [low,high]:
   pts.append(at(q,x,y))
   uv.append(Vector2(x,q) if c==pavement else Vector2(0 if x==low else uvwidth,-q/float(repeat_len)))
  if q<b:ids.append_array([i,i+2,i+1,i+1,i+2,i+3])
 var obj=put(g,meshdata(pts,uv,ids),c)
 return obj
const STEPS=[0,.35,.8,1.4,2.2,3.2,4.6,6.2,8.2,10.6,13.5,17,22,28,36,46,58,74,95,122,156,200,255,330,430,560,730,960,1250,1600]
var grid={}      # side -> rows of mesh points of the section being built
var grid_a=0
var steps_f=PackedFloat32Array(STEPS)
func ground_at(q,side,k):
 var r=(q-grid_a)/5.+1.
 if grid.has(side) and r>=0. and r<42. and k<1590.:
  var rows=grid[side]
  var i=int(r)
  var j=clampi(steps_f.bsearch(k,false)-1,0,STEPS.size()-2)
  var u=(k-steps_f[j])/(steps_f[j+1]-steps_f[j])
  return rows[i][j].lerp(rows[i][j+1],u).lerp(rows[i+1][j].lerp(rows[i+1][j+1],u),r-i)
 return ground_exact(q,side,k)
func ground_exact(q,side,k):
 var d=width(q)+k-.04
 var pt=at(q,side*d if k>0. or not bridge(q) else 0.,land(q,d,side))
 pt.z=lerp(pt.z,zero-float(q),ramp(20.,90.,d))
 pt.x=lerp(pt.x,side*d+rx(q),ramp(20.,95.,d))
 return pt
func ground(g,a,t,side):
 var pts=PackedVector3Array();var uv=PackedVector2Array();var uv2=PackedVector2Array();var nrm=PackedVector3Array();var col=PackedColorArray();var ids=PackedInt32Array();var far_ids=PackedInt32Array()
 var n=STEPS.size()
 var rows=[]
 for r in range(-1,42):
  var q=a+r*5
  var row=[]
  for j in n:row.append(ground_exact(float(q),side,STEPS[j]))
  rows.append(row)
 grid[side]=rows
 grid_a=a
 for r in range(1,42):
  var q=a+(r-1)*5
  var w=width(q)
  for j in n:
   var i=pts.size()
   var p=rows[r][j]
   pts.append(p)
   var dq=rows[r+1][j]-rows[r-1][j]
   var dx=(rows[r][mini(j+1,n-1)]-rows[r][maxi(j-1,0)])*side
   nrm.append(dx.cross(-dq).normalized()*-1. if dx.cross(-dq).y<0. else dx.cross(-dq).normalized())
   var k=STEPS[j]
   uv.append(Vector2(side*(w+k),q))
   uv2.append(Vector2(k,0))
   var wood=smoothstep(-.12,.12,grove(q,w+k,side))*ramp(5.,14.,k) if t in [0,4] else 0.
   var crop=ramp(26.,32.,k)*(1.-ramp(300.,420.,k)) if t in [1,2] else 0.
   var bare=cliffy(q,side)*ramp(4.,6.,k)*(1.-ramp(10.,18.,k)) if t in [0,4] else 0.
   if t==4 and side<0:bare=ramp(6.,14.,k)
   var paved=ramp(17920.,18060.,q)*(1.-ramp(23860.,23990.,q))*(1. if side>0 else 1.-ramp(58.,60.,w+k))*(1.-ramp(150.,190.,k))
   col.append(Color(wood,crop,bare,paved))
   if j<n-1 and r<41:(ids if STEPS[j]<95 else far_ids).append_array([i,i+n,i+1,i+1,i+n,i+n+1] if side==1 else [i,i+1,i+n,i+1,i+n+1,i+n])
 var arr=[]
 arr.resize(Mesh.ARRAY_MAX)
 arr[Mesh.ARRAY_VERTEX]=pts;arr[Mesh.ARRAY_NORMAL]=nrm;arr[Mesh.ARRAY_TEX_UV]=uv;arr[Mesh.ARRAY_TEX_UV2]=uv2;arr[Mesh.ARRAY_COLOR]=col;arr[Mesh.ARRAY_INDEX]=ids
 var tan=PackedFloat32Array()
 for i in pts.size():tan.append_array([1.,0.,0.,1.])
 arr[Mesh.ARRAY_TANGENT]=tan
 # distant slopes do not cast: at a low sun they kept entering and leaving the shadow map
 for part in 2:
  arr[Mesh.ARRAY_INDEX]=ids if part==0 else far_ids
  var mesh=solid_mesh(arr.duplicate())
  var obj=spawn("mesh")
  obj.mesh=mesh
  obj.material_override=grass
  if part==1:obj.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  g.add_child(obj)
var range_mesh
func skyline(q):
 if not range_mesh:
  var raw=FileAccess.get_file_as_bytes("res://nature/massif.bin")
  var pts=PackedVector3Array();var uv=PackedVector2Array();var ids=PackedInt32Array()
  for j in 161:
   var r=900.+5800.*pow(j/160.,1.25)
   for i in 1025:
    var a=(i/1024.-.5)*TAU
    pts.append(v(r*sin(a),raw.decode_u16((j*1025+i)*2)*2000./65535.,-r*cos(a)))
    uv.append(Vector2(i/1024.,j/160.))
    if j<160 and i<1024:
     var k=j*1025+i
     ids.append_array([k,k+1025,k+1,k+1,k+1025,k+1026])
  var arr=[]
  arr.resize(Mesh.ARRAY_MAX)
  arr[Mesh.ARRAY_VERTEX]=pts;arr[Mesh.ARRAY_TEX_UV]=uv;arr[Mesh.ARRAY_INDEX]=ids
  var mesh=ArrayMesh.new()
  mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr)
  range_mesh=MeshInstance3D.new()
  range_mesh.mesh=mesh
  range_mesh.material_override=mountain
  range_mesh.cast_shadow=0
  add_child(range_mesh)
 var h=1.-ramp(3900.,6500.,q)+.62*ramp(22400.,24500.,q)
 var lift=.13+1.25*h
 mountain.set_shader_parameter("lift",lift)
 mountain.set_shader_parameter("alpine",ramp(.2,.75,h))
 range_mesh.scale=v(1,lift,1)
 range_mesh.rotation.y=-.12+.42*sin(q*.00021)
 range_mesh.position=v(rx(q)*.6,ry(q)-58.,zero-q)
func grove(q,d,side):
 var t=reg(q)
 var n=noise.get_noise_2d(d*2.3+side*400.,q*2.1)
 if t==4:return n+.3
 return n+.24+.14*ramp(40.,160.,d)
func plant(a,t,side,n,near_edge,far_edge,power):
 var out=[]
 for i in n:
  var q=rr(a,a+200)
  var d=width(q)+lerpf(near_edge,far_edge,pow(rng.randf(),power))
  if bridge(q) and d<90.:continue
  if tube(q) and d<13.:continue
  out.append([q,d])
 return out
func plot_kind(x,q):
 # must match the plot numbering in soil.gdshader
 var cx=floorf((absf(x)-26.)/118.)
 var cy=floorf((q+41.*cx)/157.)
 var lx=fposmod(absf(x)-26.,118.);var ly=fposmod(q+41.*cx,157.)
 if minf(minf(lx,118.-lx),minf(ly,157.-ly))<2.6:return -1.+2.
 return fposmod(sin(cx*12.98+cy*78.23+(4.7 if x>=0. else 0.))*43758.5,1.)
func homestead(a,t):
 if t!=0 or a%1000 not in [400,0,600] or a<300 or bridge(a+100) or tube(a+100):return null
 return Vector2(a+70+a%370*.1,27.+a%7)
func sow(stock,d,id,q,a,p,turn,sc,tone,warm=0.):
 var near=d<92.
 # one tree: far picture for everybody, two detailed meshes close to the road
 var z=sizes[id]
 var close=1. if near else 0.
 if not stock.has(id):stock[id]=[[],{},{},[]]
 stock[id][0 if d<130. else 3].append([Transform3D(Basis(UP,turn)*Basis.from_scale(v(z[0]*2.*sc,z[1]*sc,1.)),p),Color(close,tone,warm,0)])
 if near:
  var cell=int((q-a)/40.)
  if not stock[id][1].has(cell):stock[id][1][cell]=[]
  stock[id][1][cell].append([Transform3D(Basis(UP,turn)*Basis.from_scale(O*sc),p),Color(close,tone,warm,float(d>=40.))]) # last value: no finer tier, stay visible up close
  if d<40.:
   cell=int((q-a)/25.)
   if not stock[id][2].has(cell):stock[id][2][cell]=[]
   stock[id][2][cell].append([Transform3D(Basis(UP,turn)*Basis.from_scale(O*sc),p),Color(close,tone,warm,0)])
func forest(g,a,t,side):
 var stock={}
 var bushes={}
 var home=homestead(a,t)
 if t in [0,4] and not (t==4 and side<0):
  for u in plant(a,t,side,2500,7.,640.,1.5):
   var q=u[0];var d=u[1]
   var k=d-width(q)
   var gv=grove(q,d,side)
   if gv<rr(-.08,.1):continue
   if home!=null and side<0 and absf(q-home.x)<17. and absf(d-home.y)<16.:continue
   if cliffy(q,side)>.25 and k<17.:continue
   var p=ground_at(q,side,k)
   var edge_tree=gv<.2 or k<30.
   var id="fir_"+(choose(["d","e","e","d","a"]) if edge_tree else choose(["e","a","d","b","e","c"]))
   if edge_tree and rng.randf()<(.10 if t==0 else .22):id=choose(["birch","birch","maple","ash"])
   var sc=rr(.72,1.38)*(rr(.28,.65) if rng.randf()<(.34 if edge_tree else .16) else 1.)
   if not id.begins_with("fir"):sc=rr(.62,1.05)
   # branches stay behind the verge and out of the chase camera
   var fit_=(k-2.4)/(sizes[id][0]*.92)
   if fit_<.34:continue
   sc=minf(sc,fit_)
   p.y-=.22
   sow(stock,d,id,q,a,p,rng.randf()*TAU,sc,clampf(.42+rr(-.32,.32)+noise.get_noise_2d(q*3.,d*3.)*.4,0.,1.),rng.randf()*.35)
 var spread=150 if t==1 else (110 if t==2 else (0 if t in [0,4] else 16))
 for u in plant(a,t,side,spread,(24. if t!=3 else 72.),300.,1.5):
  var q=u[0];var d=u[1]
  if t==3 and side<0:continue
  var k=d-width(q)
  if t in [1,2]:
   var line=absf(fposmod(q+d*.4,143.)-71.)<7. or absf(k-28.)<4. and sin(q*.021+side)>.1 or noise.get_noise_2d(q*2.,d*2.+side*300.)>.33
   if not line:continue
  if t==2 and d<34.:continue
  var id=choose(["oak","ash","maple","oak","birch","maple","ash"])
  if t==4:id="birch"
  sow(stock,d,id,q,a,ground_at(q,side,k)-UP*(.15 if t==3 else rr(.2,1.3)),rng.randf()*TAU,rr(.62,1.18),rng.randf(),rng.randf()*.8)
  # shrubs and young growth close the space under the crowns
  if t in [1,2]:
   for j in rng.randi_range(1,3):
    var sc=rr(.30,.62)
    var q2=q+rr(-6.,6.);var k2=k+rr(-3.,3.)
    if q2<a or q2>=a+200. or k2<14.:continue
    sow(stock,k2+width(q2),choose(["maple","ash","oak","maple"]),q2,a,ground_at(q2,side,k2)-UP*3.1*sc,rng.randf()*TAU,sc,rng.randf(),rng.randf()*.7)
 # gardens: a tree or a bush group on the plot borders, orchards behind the houses
 if t==2:
  for i in 11:
   for back in 2:
    var q=a+i*20.-2.6+rr(-.5,.5)
    if q<a:continue
    if q>=a+200. or rng.randf()<(.35 if back==0 else .2):continue
    var k=rr(6.5,9.5) if back==0 else rr(20.,30.)
    if side>0 and absf(fposmod(q,1200.)-550.)<34.:k+=16.
    sow(stock,k+4.,choose(["maple","birch","ash","maple","oak"]),q,a,ground_at(q,side,k)-UP*.12,rng.randf()*TAU,rr(.42,.66) if back==0 else rr(.5,.85),rng.randf(),rng.randf()*.5)
    for j in 3:
     var kind=choose([2,3,4,5,0])
     if not bushes.has(kind):bushes[kind]=[]
     bushes[kind].append([Transform3D(Basis(UP,rng.randf()*TAU)*Basis.from_scale(O*rr(.7,1.2)*[1.,1.,1.,1.05,1.,2.6,1.5,4.6][kind]),ground_at(q+rr(-1.2,1.2),side,k+rr(-2.4,2.4))-UP*.04),Color(0,rng.randf(),0,0)])
 # standing wheat and maize along the near edge
 if t in [1,2]:
  var ears={}
  for j in 2600:
   var q=rr(a,a+200)
   var k=27.5+30.*pow(rng.randf(),1.4)
   var w=width(q)
   var id=plot_kind(side*(w+k),q)
   if not(id<.24 or id>=.42 and id<.58):continue
   var tall=id>=.42
   var cell=int((q-a)/40.)*2+int(tall)
   if not ears.has(cell):ears[cell]=[]
   ears[cell].append([Transform3D(Basis(UP,rng.randf()*TAU)*Basis.from_scale(v(1.1,2.6,1.1) if tall else v(1.15,1.45,1.15)),ground_at(q,side,k)-UP*.05),Color(rng.randf(),.0 if tall else 1.,0,0)])
  for cell in ears:scatter(g,turf_mesh[2],turf_crop,ears[cell],0.,150.,false)
 # avenue of poplars beside some fields
 if t in [1,2] and (a/200+int(side))%5==0:
  for i in 17:
   var q=a+6.+i*11.5
   var k=52.+rr(-.7,.7)
   if q<a+200.:sow(stock,60.,"poplar",q,a,ground_at(q,side,k)-UP*.15,rng.randf()*TAU,rr(.85,1.12),rng.randf(),rng.randf()*.4)
 for id in stock:
  scatter(g,shapes.quad,trees_of[id][1],stock[id][0])
  scatter(g,shapes.quad,trees_of[id][1],stock[id][3],0.,0.,false)
  for cell in stock[id][2]:scatter(g,trees_of[id][0][0],null,stock[id][2][cell],0.,NEAR[0]+22.,false).layers=6 # mirrors skip the finest tier
  for cell in stock[id][1]:
   scatter(g,trees_of[id][0][1],null,stock[id][1][cell],0.,NEAR[1]+30.,false)
 if t==3:
  return
 # verge vegetation
 var blades={}
 for j in (4200 if t!=2 else 2600):
  var q=rr(a,a+200)
  if bridge(q) or tube(q):continue
  var k=.95+16.*pow(rng.randf(),1.55)
  if t==2 and k<2.9:continue
  var dens=noise.get_noise_2d(q*9.,k*40.+side*77.)
  if dens<-.28 or k<1.4 and rng.randf()<.55:continue
  var p=ground_at(q,side,k)
  var kind=2 if dens>.22 and k>1.5 else (1 if dens>-.02 else 0)
  var id=Vector2i(int((q-a)/33.4),kind)
  if not blades.has(id):blades[id]=[]
  blades[id].append([Transform3D(Basis(UP,rng.randf()*TAU)*Basis.from_scale(v(1.,rr(.7,1.3),1.)),p-UP*.02),Color(rng.randf(),clampf(.35+dens*1.1+rr(-.2,.25)+(.25 if k<2.4 else 0.),0.,1.),0,0)])
 if t!=2:
  for j in 1700:
   var q=rr(a,a+200)
   if bridge(q) or tube(q):continue
   var k=rr(15.,48.)
   if t==1 and k>26.:continue
   var dens=noise.get_noise_2d(q*7.,k*22.+side*77.)
   if dens<-.12:continue
   var id=Vector2i(int((q-a)/33.4),2 if dens>.1 else 1)
   if not blades.has(id):blades[id]=[]
   blades[id].append([Transform3D(Basis(UP,rng.randf()*TAU)*Basis.from_scale(v(1.5,rr(.9,1.5),1.5)),ground_at(q,side,k)-UP*.03),Color(rng.randf(),clampf(.3+dens*1.2,0.,1.),0,0)])
 for id in blades:scatter(g,turf_mesh[id.y],turf,blades[id],0.,104.,false).layers=6
 for j in (120 if t in [0,4] else 70):
  var q=rr(a,a+200)
  if bridge(q) or tube(q) or t==2:continue
  var k=2.4+19.*pow(rng.randf(),1.25)
  var kind=choose([0,1,0,1,2,3,4,5,2,3,4,7])
  if t==1 and kind<2:kind=3
  if not bushes.has(kind):bushes[kind]=[]
  bushes[kind].append([Transform3D(Basis(UP,rng.randf()*TAU)*Basis.from_scale(O*rr(.7,1.5)*[1.,1.,1.,1.05,1.,2.6,1.5,4.6][kind]),ground_at(q,side,k)-UP*.04),Color(0,rng.randf(),0,0)])
 for kind in bushes:scatter(g,shrubs[kind][0],shrubs[kind][1],bushes[kind],0.,120.,false).lod_bias=.4
func outcrops(g,a,t):
 var lots={}
 var add=func(n,m,x,far):
  var id=n+"|"+m
  if not lots.has(id):lots[id]=[]
  lots[id].append([x,Color()])
 for side in sides:
  if t==4 and side<0:
   for i in 60:
    var q=rr(a,a+200)
    if bridge(q):continue
    var k=rr(5.,26.)
    add.call("boulder_01","boulder_01_dark",Transform3D(Basis.from_euler(v(rr(0,6),rr(0,6),rr(0,6)))*Basis.from_scale(O*rr(.5,2.1)),ground_at(q,side,k)),0)
   continue
  for i in (72 if t in [0,4] else [0,9,2,0][t]):
   var q=rr(a,a+200)
   if bridge(q) or tube(q) or q>17900. and q<24010.:continue
   var k=2.2+58.*pow(rng.randf(),2.1)
   if t in [1,2]:k=rr(5.,40.)
   add.call("rock_moss_set_01_rock0%d"%rng.randi_range(1,6),"rock_moss",Transform3D(Basis(UP,rr(0,TAU))*Basis.from_scale(O*(.10+.85*pow(rng.randf(),2.2))),ground_at(q,side,k)-UP*.05),0)
  if t not in [0,4] or side<0:continue
  var q=a+rr(0.,5.)
  while q<a+200.:
   var c=cliffy(q,side)
   if c<.3 or tube(q) or bridge(q) or bridge(q+9.) or tube(q+6.) or tube(q-6.):q+=5.;continue
   var kind=choose(["drone_rock_01","drone_rock_02","mountainside","drone_rock_01"])
   var dark="_dark" if t==4 else ""
   var turn=yaw(q)-PI/2+rr(-.16,.16)
   var sc=rr(1.25,1.75)*(1.25 if t==4 else 1.)
   var span=6.5*sc
   var depth=7.4
   if kind=="drone_rock_02":sc*=.78;span=13.*sc;depth=8.6
   if kind=="mountainside":sc*=.82;span=7.8*sc;depth=8.6
   var p=ground_at(q+span*.4,side,depth+rr(-.3,.8))
   p.y=base(q).y-(rr(.6,1.5) if kind=="mountainside" else rr(1.7,2.6))+c*rr(-.2,.4)
   add.call(kind,kind+dark,Transform3D(Basis(UP,turn)*Basis.from_scale(v(sc*rr(.9,1.1)*(1. if rng.randf()<.5 else 1.),sc*rr(.85,1.2),sc)),p),0)
   q+=span*rr(.62,.86)
 for id in lots:
  var pair=id.split("|")
  var o=scatter(g,asset(pair[0]),crags[pair[1]],lots[id])
  if pair[0].begins_with("rock_moss"):o.lod_bias=.3
func ribbon(g,a,b,step,profile,c,side=1.,lift=0.):
 # profile: [offset from road axis, height] pairs swept along the road
 var pts=PackedVector3Array();var uv=PackedVector2Array();var nrm=PackedVector3Array();var ids=PackedInt32Array()
 var n=profile.size()
 var rows=0
 var q=a
 while q<=b:
  var f=v(cos(yaw(q)),0,sin(-yaw(q)))
  for j in n:
   var o=profile[j]
   var x=(o[0].call(q) if o[0] is Callable else o[0])*side
   pts.append(base(q)+f*x+UP*(o[1]+lift))
   var pa=profile[maxi(j-1,0)];var pb=profile[mini(j+1,n-1)]
   var dx=((pb[0].call(q) if pb[0] is Callable else pb[0])-(pa[0].call(q) if pa[0] is Callable else pa[0]))*side
   var dy=pb[1]-pa[1]
   nrm.append((f*-dy+UP*dx).normalized()*(1. if side>0 else -1.))
   uv.append(Vector2(j/float(n-1),q*.25))
   if j<n-1 and q+step<=b:
    var i=rows*n+j
    ids.append_array([i,i+n,i+1,i+1,i+n,i+n+1] if side>0 else [i,i+1,i+n,i+1,i+n+1,i+n])
  rows+=1
  q+=step
 var arr=[]
 arr.resize(Mesh.ARRAY_MAX)
 arr[Mesh.ARRAY_VERTEX]=pts;arr[Mesh.ARRAY_NORMAL]=nrm;arr[Mesh.ARRAY_TEX_UV]=uv;arr[Mesh.ARRAY_INDEX]=ids
 var mesh=solid_mesh(arr)
 var o=spawn("mesh")
 o.mesh=mesh
 o.material_override=c
 g.add_child(o)
 return o
const WAVE=[[-.012,.43],[.018,.455],[.022,.485],[-.038,.515],[-.04,.555],[.02,.585],[.02,.605],[-.04,.635],[-.038,.675],[.022,.705],[.018,.735],[-.012,.76]]
func barrier(g,a,b,offset,side,double=false):
 var prof=[]
 for w in WAVE:prof.append([func(q):return offset.call(q)+w[0]*1.35,w[1]])
 ribbon(g,a,b,2.5,prof,railing,side)
 var q=a
 begin(g)
 while q<b:
  var f=frame(q)
  var p=at(q,side*(offset.call(q)+.13))
  box(g,support,p+UP*.18,v(.012,1.12,.12),f)
  for j in sides:box(g,support,p+f*v(.028*side,.18,j*.056),v(.055,1.12,.009),f)
  box(g,support,p+f*v(-.075*side,.595,0),v(.13,.17,.2),f)
  for j in [.485,.705]:cyl(g,steel,at(q,side*(offset.call(q)-.055),j),.017,.03,f*Basis(FW,PI/2),6)
  if int(q)%20==0:box(g,lit("ff9b2e",.5),at(q,side*(offset.call(q)-.06),.595),v(.02,.07,.09),f)
  q+=2.5
 seal()
const JERSEY=[[-.31,0.],[-.3,.08],[-.17,.29],[-.105,.81],[-.09,.84],[.09,.84],[.105,.81],[.17,.29],[.3,.08],[.31,0.]]
func road(g,a,t):
 var b=a+200
 strip(g,a,b,func(q):return -width(q),func(q):return width(q),0.,pavement,24.,5,1.)
 for side in sides:ground(g,a,t,side)
 # crash barriers in runs, open where the terrain allows it
 for side in sides:
  var run=-1
  for q in range(a,b+1,10):
   var need=q<b and not tube(q) and not tube(q+9) and (t in [1,4] or t==0 and (side<0 or bridge(q) or bridge(q+9) or cliffy(q,1)<.3 and noise.get_noise_2d(q*1.3,55.)>-.1))
   if t in [2,3] and bridge(q):need=q<b
   if need and run<0:run=q
   if not need and run>=0:
    barrier(g,run,q,func(x):return width(x)+(.62 if not bridge(x) else .2),side)
    run=-1
 var from=-1
 for q in range(a,b+1,10):
  var need=q<b and motorway(q)>.93
  if need and from<0:from=q
  if not need and from>=0:
   if (from/1000)%2==0:ribbon(g,from,q,5.,JERSEY,concrete)
   else:
    for side in sides:barrier(g,from,q,func(_x):return .34,side)
   from=-1
 begin(g)
 for q in range(a,b,5):
  var f=frame(q)
  var w=width(q)
  for side in sides:
   if q%50==0 and not tube(q):
    var p=at(q,side*(w+(1.05 if not bridge(q) else .5)))
    soft(g,stripe,p+UP*.42,v(.12,1.16,.075),.028,f.get_euler())
    box(g,coal,p+UP*.83,v(.124,.2,.079),f*Basis(FW,.0))
    box(g,amber if side>0 else lit("f2f2ea",.5),p+UP*.83,v(.045,.13,.084),f)
  if bridge(q):
   box(g,concrete,at(q,0,-.62),v(2.*w+1.6,1.1,5.6/cos(yaw(q))),f)
   box(g,concrete,at(q,0,-1.9),v(5.4,1.7,5.6/cos(yaw(q))),f)
   for side in sides:
    box(g,concrete,at(q,side*(w+.62),.02),v(.55,.34,5.6/cos(yaw(q))),f)
    for h in [.66,.95,1.22]:rod(g,galvan,at(q,side*(w+.72),h),at(q+5,side*(w+.72),h),.028,8)
    box(g,galvan,at(q,side*(w+.72),.7),v(.07,1.12,.09),f)
   if not bridge(q-5) or not bridge(q+5):
    soft(g,concrete,at(q,0,-13.),v(2.*w+3.4,25.,3.),.12,f.get_euler())
   if q%40==0:
    soft(g,concrete,at(q,0,-24.),v(4.6,43,2.1),.5,f.get_euler())
    soft(g,concrete,at(q,0,-2.9),v(8.2,1.5,2.7),.4,f.get_euler())
  if tube(q):
   for j in sides:
    box(g,concrete,at(q,(w+.75)*j,.08),v(1.5,.36,5.3/cos(yaw(q))),f)
    box(g,lit("ffd9a2",3.2),at(q,2.55*j,5.98),v(.2,.09,2.3),f*Basis(FW,-.32*j))
    box(g,"8f8a78",at(q,(w+1.36)*j,3.55),v(.06,.3,5.3/cos(yaw(q))),f)
    if q%25==0:
     box(g,lit("2bd06a",1.2),at(q,(w+1.38)*j,2.3),v(.05,.34,.68),f)
     box(g,"a3281f",at(q,(w+1.36)*j,1.3),v(.16,.7,.5),f)
   if q%20==0:
    var lamp=spot(g,at(q,0,5.8),"ffc78a",7.,17)
    lamp.rotation.x=-1.52
    lamp.spot_angle=72
    lamp.spot_attenuation=.7
   for side in sides:
    if q%60==20:
     cyl(g,mat("3c4043",.5,.5),at(q,side*1.05,5.55),.33,2.6,f*Basis(RT,PI/2),24)
     for e in sides:
      cyl(g,coal,at(q,side*1.05,5.55)+f*v(0,0,e*1.305),.28,.012,f*Basis(RT,PI/2),24)
      box(g,support,at(q,side*1.05,5.98)+f*v(0,0,e*.8),v(.05,.5,.08),f)
 seal()
 for span in [[1880,2220],[26500,26760]]:
  var q0=maxi(a,span[0]);var q1=mini(b,span[1])
  if q0>=q1:continue
  var arch=[]
  for i in 15:
   var t0=PI*i/14.
   arch.append([-cos(t0)*(4.12+1.45),1.5+sin(t0)*4.95])
  arch.push_front([-5.57,0.]);arch.append([5.57,0.])
  var lining=pbr("concrete_wall_008",3.4,"9a978f",.9)
  ribbon(g,q0,q1,5.,arch,lining).material_override=inside_out(lining)
  var cap=[]
  for i in 13:
   var x=-9.+i*1.5
   cap.append([x,9.1+.5*cos(x*.3)])
  ribbon(g,q0,q1,5.,cap,grass)
  for q in span:
   if q<a or q>b or (q==b):continue
   var front=-1. if q==span[0] else 1.
   var u=node(g,at(q,0.))
   u.rotation.y=yaw(q)
   var ring=[]
   for i in 21:
    var t0=PI*i/20.
    ring.append(Vector2(-cos(t0)*5.57,1.5+sin(t0)*4.95))
   ring.push_front(Vector2(-5.57,-1.2));ring.append(Vector2(5.57,-1.2))
   var pv=[];var uvs=[];var idx=[]
   for i in ring.size():
    var c=ring[i]
    var o=Vector2(c.x*1.95,clampf(c.y*1.75,-1.2,10.4))
    if i in [0,ring.size()-1]:o=Vector2(signf(c.x)*10.9,-1.2)
    pv.append_array([v(c.x,c.y,front*.9),v(o.x,o.y,front*.9)])
    uvs.append_array([Vector2.ZERO,Vector2.ZERO])
    if i<ring.size()-1:
     var k=i*2
     idx.append_array([k,k+1,k+2,k+1,k+3,k+2])
   var face=spawn("mesh")
   face.mesh=meshdata(pv,uvs,idx)
   face.material_override=inside_out(concrete)
   u.add_child(face)
   for i in ring.size()-1:
    var c0=ring[i];var c1=ring[i+1]
    rod(u,concrete,v(c0.x,c0.y,front*.95),v(c1.x,c1.y,front*.95),.2,8)
   box(u,concrete,v(0,10.45,front*.6),v(22.6,.5,1.5))
   for side in sides:box(u,concrete,v(side*13.,3.4,front*-.1),v(5.2,9.2,1.4),v(0,side*front*.35,0))
   label(u,"H O C H G R A T   ·   340 m" if q<9000 else "S T O R V I K   ·   260 m",v(0,8.6,front*1.05),.62,"2b2d2c",0. if front>0 else PI)
 if t in [3,4]:
  var sea=spawn("mesh")
  sea.mesh=sea_shape()
  sea.material_override=lake
  sea.position=v(-1500.+rx(a+100.)-7.,-.41,zero-a-100.)
  sea.cast_shadow=0
  g.add_child(sea)
 for side in sides:forest(g,a,t,side)
 outcrops(g,a,t)
func sea_shape():
 if not shapes.has("sea"):
  if threaded:return on_main(sea_shape)
  shapes.sea=PlaneMesh.new()
  shapes.sea.size=Vector2(3000,200)
 return shapes.sea
var flipped={}
func inside_out(m):
 if not flipped.has(m):
  if threaded:return on_main(inside_out.bind(m))
  flipped[m]=m.duplicate()
  flipped[m].cull_mode=BaseMaterial3D.CULL_DISABLED
 return flipped[m]
func build_chunk(i):
 # geometry is written relative to the section start, the node carries the offset
 var a=i*200
 var began=Time.get_ticks_msec()
 var live=zero
 zero=float(a)
 rng.seed=i*7373+3537
 grid={}
 var g=Node3D.new()
 if not threaded:add_child(g)
 road(g,a,reg(a))
 decor(g,a,reg(a))
 zero=live
 grid={}
 g.position.z=zero-a
 chunks[i]=g
 if OS.has_environment("CHUNKLOG"):print("chunk ",i," ",Time.get_ticks_msec()-began," ms threaded ",threaded)
func decor(_g,_a,_t):pass
class Hand:
 var maker
 var thread=Thread.new()
 var index=-1000
var crew=[]
var loading=false
func wanted(idx):return range(idx-4,idx+7)
var assembly=[] # finished recipes on their way into the scene
func harvest(budget=3.):
 serve()
 for hand in crew:
  if not hand.thread.is_started() or hand.thread.is_alive():continue
  hand.thread.wait_to_finish()
  var m=hand.maker
  var root=m.chunks[hand.index]
  m.chunks.clear()
  assembly.append({"index":hand.index,"root":root,"ghosts":m.ghosts,"at":0,"animated":m.animated,"lamps":m.lamps,"police":m.police,"seasonal":m.seasonal})
  m.ghosts=[];m.animated=[];m.lamps=[];m.police=[];m.seasonal=[]
  hand.index=-1000
 var began=Time.get_ticks_usec()
 while assembly.size():
  var w=assembly[0]
  if w.at==0:
   if chunks.has(w.index) or not w.index in wanted(floori(s/200.)):
    w.root.free()
    assembly.pop_front()
    continue
   w.root.position.z=zero-w.index*200.
   var t0=Time.get_ticks_usec()
   add_child(w.root)
   slow_step("root",t0)
  while w.at<w.ghosts.size():
   var t1=Time.get_ticks_usec()
   realize(w.ghosts[w.at])
   slow_step("realize "+w.ghosts[w.at].kind+" "+str(w.ghosts[w.at].props.keys()),t1)
   w.at+=1
   if Time.get_ticks_usec()-began>budget*1000.:return
  var t2=Time.get_ticks_usec()
  settle_in(w)
  slow_step("settle",t2)
  assembly.pop_front()
func settle_in(w):
 for item in w.animated:
  if item[0] is Ghost:item[0]=item[0].real
 for l in w.lamps:lamps.append(l.real if l is Ghost else l)
 animated.append_array(w.animated)
 police.append_array(w.police)
 for k in w.seasonal:
  k.set_shader_parameter("snow",season_snow)
  k.set_shader_parameter("water",season_water)
  seasonal.append(k)
 for q in w.ghosts:q.free()
 chunks[w.index]=w.root
var season_snow=0.
var season_water=0.
func dispatch():
 var idx=floori(s/200.)
 var todo=wanted(idx).filter(func(i):return not chunks.has(i) and not crew.any(func(c):return c.index==i) and not assembly.any(func(w):return w.index==i))
 todo.sort_custom(func(a,b):return absf(a-idx-.6)<absf(b-idx-.6))
 for hand in crew:
  if todo.is_empty():return
  if hand.thread.is_started():continue
  hand.index=todo.pop_front()
  hand.thread.start(hand.maker.build_chunk.bind(hand.index),Thread.PRIORITY_NORMAL if loading or not get("ready_to_drive") else Thread.PRIORITY_LOW)
func near_ready():
 var idx=floori(s/200.)
 for i in range(idx-1,idx+5):
  if not chunks.has(i):return false
 return true
func settle():
 # blocking variant for the scripted checks
 while true:
  harvest(1000.)
  dispatch()
  if wanted(floori(s/200.)).all(func(i):return chunks.has(i)):return
  OS.delay_msec(1)
func stream(force=false):
 var idx=floori(s/200.)
 shift_origin()
 skyline(s)
 if idx!=last_chunk or force:
  last_chunk=idx
  for i in chunks.keys():
   if i<idx-4 or i>idx+6:
    chunks[i].queue_free()
    chunks.erase(i)
    print_verbose("section ",i," released")
 if crew.is_empty():
  for i in wanted(idx):
   if not chunks.has(i):build_chunk(i)
  return
 dispatch()
 if get("test") not in ["","hop","bolt"] and force:settle()
 elif not near_ready():loading=true
# a multiple of every texture period used on world surfaces, so patterns do not jump
const STRIDE=3876.
func shift_origin():
 if get("crash") or absf(s-zero)<STRIDE*.8:return
 var next=roundf(s/STRIDE)*STRIDE
 if next==zero:return
 var delta=next-zero
 zero=next
 for i in chunks:chunks[i].position.z+=delta
 for w in assembly:
  if w.at>0:w.root.position.z+=delta
 RenderingServer.global_shader_parameter_set("zero_z",zero)
 moved(delta)
func moved(_d):pass
func adopt(sim):
 threaded=true
 # the background builder reuses every shared material and mesh of the live scene
 desk=sim.desk
 for field in ["vault","mats","shapes","models","crags","trees_of","sizes","imposters","needles","turf","turf_crop","turf_mesh","shrubs","pavement","mountain","lake","rock","grass","galvan","stripe","concrete","steel","coal","amber","stone","support","railing","weed_material","trees","noise","flipped","rubber","glass","rigs","bake_table","plain_mat","auto_mats","enamel","enamel_plain","paints","ivy_mat","compact","folk_mats","window_lit","smoke_kit","auto_info","wall_mat","lamp_glow","ring_glow","front_bulb","stop_bulb","chassis_paint","cover_glass","hatch_mat","hazard_mat","tarp_side","tarp_roof","panel_paint","deck_wood","timber","trailer_paint","tint_glass"]:
  var value=sim.get(field)
  set(field,value.duplicate() if value is Dictionary else value) # each thread writes to its own tables
 seasonal=[]
