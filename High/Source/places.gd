extends "res://cabin.gd"
func local(g,q,x,h=0.):
 var u=node(g,at(q,x,h))
 u.rotation.y=yaw(q)
 return u
func moving(g,kind):
 animated.append([g,kind,g.position])
func signpost(g,q,t):
 var u=local(g,q,0.)
 var b=width(q)+.97
 var blue=mat("114a83",.1,.4)
 var green=mat("116953",.05,.5)
 begin(u)
 for j in sides:
  box(u,galvan,v(j*b,3.98,0),v(.23,8.5,.37))
  for h in [7.,8.12]:box(u,galvan,v(0,h,0),v(2*b,.15,.37))
 for k in range(-int(b),int(b)):
  box(u,galvan,v(k,7.53,0),v(.063,1.56,.092),v(0,0,.68))
 for i in (2 if t==1 else 1):
  var x=2.21+i*4.68
  box(u,stripe,v(x,6.99,.23),v(4.385,2.553,.144))
  box(u,green if t==4 else blue,v(x,6.99,.309),v(4.28,2.44,.024))
  label(u,("Rastplatz\nP    ↗" if i else ["Hochgrat","Westfeld","Lindenau","Terminal","Storvik"][t]+"\n↑    E %d    ↑"%(26+t*9)),v(x,7.,.344),.637)
 seal()
var window_lit
var roofs={}
func roof_mat(n,tile,tint):
 if not roofs.has(n+tint) and threaded:return on_main(roof_mat.bind(n,tile,tint))
 if not roofs.has(n+tint):roofs[n+tint]=[town_pbr(n,tile,tint),Color(tint),surf(n)]
 return roofs[n+tint][0]
func snow_roofs(on):
 # tiles disappear under snow, their relief stays readable
 for r in roofs.values():
  r[0].albedo_texture=null if on else r[2]
  r[0].albedo_color=Color(.83,.87,.92) if on else r[1]
func town_mat(n):
 match n:
  "stone":return town_pbr("stone_wall_04",2.4,"b9b09c")
  "brick":return town_pbr("red_brick",1.9,"cfc0b4")
  "brick2":return town_pbr("brick_wall_006",2.4,"d2c3b2")
  "plaster":return town_pbr("white_plaster_02",3.,"f1ead9")
  "stonetrim":return town_pbr("concrete_floor_worn_001",2.,"e6dfcf")
  "slate","shingle":return roof_mat("roof_slates_02",2.6,"6b6f76" if n=="slate" else "8a7f72")
  "claytile":return roof_mat("clay_roof_tiles_02",2.8,"c3a08e")
  "ridge","claypot":return mat("8a4a30",0.,.85,"grain",1.6)
  "timberwall","oldwood":return town_pbr("weathered_planks",1.7,"8d6a4c" if n=="timberwall" else "a88c70")
  "white":return mat("e2dfd6",0.,.55,"grain",1.)
  "white2":return mat("cfccc4",0.,.7,"grain",1.)
  "gutter","iron":return mat("26282a",.3,.5)
  "brass":return mat("a8842f",.9,.35)
  "doorpaint":return mat("27473a",0.,.4,"grain",1.)
  "shutter":return mat("3c5a4c",0.,.6,"grain",1.)
  "glassdark":return mat("0b1014",.0,.05)
  "glasslit":
   if window_lit==null:
    if threaded:return on_main(town_mat.bind(n))
    window_lit=mat("0c1013",0.,.05).duplicate()
    window_lit.emission_enabled=true
    window_lit.emission=Color("ffbe73")
    window_lit.emission_energy_multiplier=0.
   return window_lit
  "flower0":return mat("b3283a",0.,.8)
  "flower1":return mat("d8748c",0.,.8)
  "flower2":return mat("e2d9c8",0.,.8)
  "craneblue":return port_paint("26567c")
  "craneyellow":return port_paint("d49a16")
  "cladding":return town_pbr("box_profile_metal_sheet",2.2,"c9d2d6",.55,.2,"grey")
  "trimblue":return port_paint("1f4666")
  "roofsheet":return town_pbr("corrugated_iron_02",2.4,"9aa1a4",.6,.4)
  "shutterdoor":return port_paint("a9aeb0")
  "lampbox":return lit("ffd59a",2.2)
  "hull":return port_paint("16242e")
  "hullred":return port_paint("742219")
  "deck":return port_paint("6e3a2b")
  "concrete":return concrete
 return rig_mat(n)
var paints={}
func port_paint(c):
 if not paints.has(c):
  if threaded:return on_main(port_paint.bind(c))
  paints[c]=paintwork(c,{"metal":0.,"gloss":.35,"rust":.55,"mud":.8})
  seasonal.append(paints[c])
 return paints[c]
func town_pbr(n,tile,tint,rough=1.,metal=0.,_mode=""):
 var key="t"+n+tint
 if mats.has(key):return mats[key]
 if threaded:return on_main(town_pbr.bind(n,tile,tint,rough,metal,_mode))
 var m=pbr(n,tile,tint,rough,metal).duplicate()
 if _mode=="grey":m.albedo_texture=null
 m.uv1_world_triplanar=false
 mats[key]=m
 return m
var compact={}
func merged(n):
 # surfaces that share an engine material become one draw call
 if compact.has(n):return compact[n]
 if threaded:return on_main(merged.bind(n))
 var src=rig(n)
 var groups={}
 for i in src.get_surface_count():
  var m=town_mat(src.surface_get_material(i).resource_name.split(".")[0].split("_0")[0])
  if small_mats.has(m):m=small_mats[m]
  if not groups.has(m):groups[m]=[]
  groups[m].append(i)
 var im=ImporterMesh.new()
 for m in groups:
  var st=SurfaceTool.new()
  for i in groups[m]:st.append_from(src,i,Transform3D.IDENTITY)
  im.add_surface(Mesh.PRIMITIVE_TRIANGLES,st.commit_to_arrays(),[],{},m)
 im.generate_lods(25.,60.,[])
 compact[n]=im.get_mesh()
 return compact[n]
var small_mats={}
func silhouette(n):
 # one surface with every triangle of the building, used by the shadow passes only
 var key="shade_"+n
 if compact.has(key):return compact[key]
 if threaded:return on_main(silhouette.bind(n))
 var src=merged(n)
 var pts=PackedVector3Array();var ids=PackedInt32Array()
 for i in src.get_surface_count():
  var arr=src.surface_get_arrays(i)
  var from=pts.size()
  pts.append_array(arr[Mesh.ARRAY_VERTEX])
  for k in arr[Mesh.ARRAY_INDEX]:ids.append(k+from)
 var arr=[];arr.resize(Mesh.ARRAY_MAX)
 arr[Mesh.ARRAY_VERTEX]=pts;arr[Mesh.ARRAY_INDEX]=ids
 var im=ImporterMesh.new()
 var m=mat("808080").duplicate()
 m.cull_mode=BaseMaterial3D.CULL_DISABLED
 im.add_surface(Mesh.PRIMITIVE_TRIANGLES,arr,[],{},m)
 im.generate_lods(25.,60.,[])
 compact[key]=im.get_mesh()
 return compact[key]
func build(g,n,p=Z,b=Basis.IDENTITY):
 if n!="ship" and n!="rotor":
  var o=spawn("mesh")
  o.mesh=merged(n)
  o.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  g.add_child(o)
  o.transform=Transform3D(b,p)
  var shade=spawn("mesh")
  shade.mesh=silhouette(n)
  shade.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
  o.add_child(shade)
  return o
 var m=spawn("mesh")
 m.mesh=rig(n)
 for i in m.mesh.get_surface_count():m.set_surface_override_material(i,town_mat(m.mesh.surface_get_material(i).resource_name.split(".")[0].split("_0")[0]))
 g.add_child(m)
 m.transform=Transform3D(b,p)
 return m
const CAST={"p0":["male_casualsuit02","shoes04","short02","skin_p0"],"p1":["male_casualsuit04","shoes05","short04","skin_p1"],"p2":["male_casualsuit06","shoes06","short03","skin_p2"],"p3":["female_casualsuit01","shoes02","ponytail01","skin_p3"],"p4":["female_casualsuit02","shoes01","bob01","skin_p4"],"p5":["male_worksuit01","shoes05","short01","skin_p2"],"driver":["male_casualsuit06","shoes06","short03","skin_p2"]}
var folk_mats={}
func dressed(who):
 if folk_mats.has(who):return folk_mats[who]
 if threaded:return on_main(dressed.bind(who))
 var c=CAST[who]
 var one=func(img,p):
  var d={"dirt":tex("wet"),"cloth":false,"albedo":fetch("res://people/"+img)}
  d.merge(p,true)
  return custom("person",d)
 var src=rig(who)
 var m=src.duplicate()
 var pick={"suit":one.call(c[0]+".jpg",{"cloth":true,"bumpy":true,"bumps":fetch("res://people/"+c[0]+"_n.jpg")}),"shoes":one.call(c[1]+".jpg",{}),"hair":one.call("hair_"+c[2]+".png",{"cutout":true,"base":Color(choose(["ffffff","c9b49a","8f8377"]))}),"eyes":one.call("eye.jpg",{}),"skin":one.call(c[3]+".jpg",{"base":Color("e6dcd6")})}
 for i in m.get_surface_count():m.surface_set_material(i,pick[m.surface_get_material(i).resource_name.split(".")[0].split("_0")[0]])
 folk_mats[who]=m
 return m
func folk(g,p,turn=0.,stride=1.,role=""):
 var root=node(g,p)
 root.rotation.y=turn
 var o=spawn("mesh")
 o.mesh=dressed("p5" if role!="" else choose(["p0","p1","p2","p3","p4","p0","p3"]))
 o.layers=pen
 o.set_instance_shader_parameter("stride",stride)
 o.set_instance_shader_parameter("shift",rng.randf()*6.)
 o.set_instance_shader_parameter("wear",Color({"port":"c9cf1c","police":"26314a"}.get(role,choose(["b8b8b4","8f9aa6","a3937c","7f8f80","9a7d74","c4bca8","6f7a8c"]))))
 o.visibility_range_end=120.
 o.lod_bias=.6
 root.add_child(o)
 root.scale=O*rr(.95,1.04)
 return root
func lantern(g,q,side,x,h=7.6):
 var u=local(g,q,side*x)
 u.rotation.y+=0. if side>0 else PI
 begin(u)
 cyl(u,support,UP*h*.5,.075,h,Z,14,.62)
 cyl(u,support,UP*.5,.115,1.,Z,14,.92)
 rod(u,support,UP*(h-.03),v(-1.1,h+.26,0),.034,10)
 rod(u,support,v(-1.1,h+.26,0),v(-1.7,h+.28,0),.03,10)
 soft(u,mat("3a3e41",.5,.4),v(-2.0,h+.29,0),v(.72,.085,.27),.035)
 box(u,lit("ffe2b0",2.2),v(-2.03,h+.244,0),v(.52,.012,.19))
 seal()
 var l=spot(u,v(-2.0,h+.2,0),"ffd9a0",7.,24)
 l.rotation.x=-PI/2
 l.spot_angle=62.
 l.spot_attenuation=.8
 l.distance_fade_enabled=true
 l.distance_fade_begin=130.
 l.distance_fade_length=30.
 lamps.append(l)
var ivy_mat
func ivy_green():
 if ivy_mat==null:
  if threaded:return on_main(ivy_green)
  ivy_mat=custom("needle",{"albedo":nat("leaf_oak.png"),"leaf":true,"tint":Color("7f9a68"),"reach":170.,"band":20.,"sway":.15})
  seasonal.append(ivy_mat)
 return ivy_mat
func ivy(h,n):
 # climbs the corner of the front wall and one strip between the windows
 var d={"house0":[9.6,6.4,5.1,2.35,1.6],"house1":[10.4,7.0,5.5,4.75,.9],"house2":[17.4,6.8,5.3,2.2,1.5],"house3":[9.,7.6,3.2,2.35,1.3]}[n]
 var list=[]
 var strips=[[0.,1.0,d[2]*rr(.6,1.)],[d[3],d[4],d[2]*rr(.35,.95)]]
 for st in strips:
  for i in int(st[2]*st[1]*13.):
   var y=pow(rng.randf(),1.25)*st[2]
   var thin=1.-.55*y/st[2]
   var x=st[0]+st[1]*(.5+(rng.randf()-.5)*thin)-d[0]*.5
   var b=Basis(FW,rng.randf()*TAU)*Basis.from_euler(v(rr(-.35,.2),rr(-.4,.4),0))
   var sc=rr(.55,.95)
   list.append([Transform3D(b*Basis.from_scale(O*sc),v(x,y,d[1]*.5+rr(.03,.12))-b.y*sc*.5),Color(0,rng.randf()*.7,0,0)])
 for i in int(d[2]*9.):
  # round the corner to the gable wall
  var y=pow(rng.randf(),1.2)*strips[0][2]
  var b=Basis(UP,-PI/2)*Basis(FW,rng.randf()*TAU)
  var sc=rr(.55,.95)
  list.append([Transform3D(b*Basis.from_scale(O*sc),v(-d[0]*.5-rr(.03,.12),y,d[1]*.5-rng.randf()*1.3)-b.y*sc*.5),Color(0,rng.randf()*.7,0,0)])
 scatter(h,shapes.quad,ivy_green(),list,0.,190.,false)
func village(g,a):
 for side in sides:
  ribbon(g,a,a+200,4.,[[4.14,-.02],[4.155,.115],[4.18,.13],[4.31,.13]],concrete,side)
  ribbon(g,a,a+200,4.,[[4.31,.128],[6.28,.145],[6.36,-.15]],pbr("concrete_pavers",1.5,"bfb8ab"),side)
  var hedge=[]
  for q in range(a,a+200,20):
   var lot=(q/20*7+int(side)*3+q/140)%10
   var church=q%1200==540 and side==1
   var before=q%1200==520 and side==1 or q%1200==560 and side==1
   var face=Basis(UP,yaw(q+10)-side*PI/2)
   var fence=(q/20+int(side)+1)%3
   var open=before
   if church:
    build(g,"church",at(q+10,24.,-.05),face*Basis(UP,PI/2+.12))
   elif not before:
    var kinds=["house0","house1","house2","house1","house3","house0","house3","","house4","house2"]
    var n=kinds[lot]
    if n!="":
     var d={"house0":13.6,"house1":12.6,"house2":11.6,"house3":13.4,"house4":19.}[n]+rr(0.,2.)
     var h=build(g,n,at(q+10+rr(-1.,1.),side*d,-.05),face*Basis(UP,rr(-.05,.05)))
     if n!="house4" and rng.randf()<.5:ivy(h,n)
     if n in ["house0","house1","house3"] and rng.randf()<.75:
      var puff=node(h,v({"house0":-4.3,"house1":-2.6,"house3":1.8}[n],{"house0":9.4,"house1":10.6,"house3":8.6}[n],0))
      puff.add_child(chimney_smoke())
     if n!="house2":
      begin(h)
      soft(h,pbr("concrete_pavers",1.5,"b3aa9c"),v(0,.09,6.),v(1.5,.08,5.2),.02)
      seal()
     if rng.randf()<.5:
      var c=parked(g,false,choose(["hatch","estate","suv","saloon"]))
      c.transform=Transform3D(face*Basis(UP,rr(-.06,.06)+(0. if rng.randf()<.5 else PI)),at(q+1.6,side*10.4,.02))
    else:
     open=true
     for i in 7:
      var b=Basis(UP,rr(0,PI))
      put(g,shapes_bale(),pbr("sparse_straw" if false else "aerial_grass_rock",1.2,"e8c98a"),ground_at(q+rr(0.,18.),side,rr(16.,60.))+UP*.68,b*Basis(FW,PI/2)*Basis.from_scale(v(.72,1.3,.72)))
   # plot boundary
   var x=6.95
   if open:continue
   for q2 in [[q+.6,q+8.6],[q+11.4,q+19.4]]:
    if fence==0:ribbon(g,q2[0],q2[1],2.,[[x-.22,-.1],[x-.21,.86],[x-.27,.88],[x-.26,.97],[x+.26,.97],[x+.27,.88],[x+.21,.86],[x+.22,-.1]],town_wall(),side)
    elif fence==1:
     var qq=q2[0]
     while qq<q2[1]:
      hedge.append([Transform3D(Basis(UP,rng.randf()*TAU)*Basis.from_scale(v(.62,rr(.78,.95),.62)),at(qq,side*x,-.02)),Color(0,rr(.2,.7),0,0)])
      qq+=.62
    else:
     begin(g)
     var qq=q2[0]
     while qq<q2[1]:
      box(g,town_mat("white"),at(qq,side*x,.52),v(.02,.92,.085),frame(qq))
      qq+=.15
     for h in [.28,.76]:rod(g,town_mat("white"),at(q2[0],side*(x+.03),h),at(q2[1],side*(x+.03),h),.024,6)
     seal()
   if not church and lot!=7:
    begin(g)
    var post=at(q+9.,side*6.75)
    box(g,town_mat("oldwood"),post+UP*.55,v(.07,1.1,.07),frame(q))
    soft(g,mat(choose(["8f2a20","2f5a48","274a78"]),.1,.4),post+UP*1.15,v(.20,.24,.36),.05,frame(q).get_euler())
    box(g,town_mat("glassdark"),at(q+12.,side*6.6,.45),v(.34,.9,.3),frame(q))
    seal()
  scatter(g,shrubs[2][0],shrubs[2][1],hedge,0.,150.)
  begin(g)
  for q in range(a,a+200,40):
   var p=at(q,side*6.52)
   cyl(g,town_mat("oldwood"),p+UP*4.1,.13,8.4,Z,14,.72)
   box(g,town_mat("oldwood"),p+UP*7.75,v(2.2,.13,.11),frame(q))
   for j in [-1,0,1]:
    cyl(g,mat("6e3a22",0.,.2),p+frame(q)*v(j*.92,7.9,0),.04,.16,Z,10)
    var start=p+frame(q)*v(j*.92,7.98,0)
    var end=at(q+40,side*6.52)+frame(q+40)*v(j*.92,7.98,0)
    for i in 10:rod(g,coal,start.lerp(end,i/10.)-UP*sin(i*PI/10.)*.75,start.lerp(end,(i+1)/10.)-UP*sin((i+1)*PI/10.)*.75,.014,5)
   if q%80==0:
    var e=at(q+10,side*11.,5.2)
    for i in 6:rod(g,coal,(p+UP*7.6).lerp(e,i/6.)-UP*sin(i*PI/6.)*.35,(p+UP*7.6).lerp(e,(i+1)/6.)-UP*sin((i+1)*PI/6.)*.35,.012,5)
  seal()
  for k in 4:
   var u=folk(g,at(a+20+47*k+rr(-9.,9.),side*rr(4.9,5.9),.13),yaw(a)+(0. if k%2==0 else PI),1. if k!=3 else 0.)
   if k!=3:moving(u,"walk")
var wall_mat
func town_wall():
 if wall_mat==null:
  if threaded:return on_main(town_wall)
  wall_mat=pbr("stone_wall_04",1.7,"b5ab98").duplicate()
  wall_mat.cull_mode=BaseMaterial3D.CULL_DISABLED
 return wall_mat
func shapes_bale():
 if not shapes.has("bale"):
  if threaded:return on_main(shapes_bale)
  var c=CylinderMesh.new()
  c.top_radius=1.;c.bottom_radius=1.;c.height=1.;c.radial_segments=26;c.rings=1
  shapes.bale=c
 return shapes.bale
var smoke_kit
func chimney_smoke():
 if threaded:return spawn("smoke")
 var p=GPUParticles3D.new()
 if smoke_kit==null:
  var m=ParticleProcessMaterial.new()
  m.direction=v(.35,1,0);m.spread=9.;m.initial_velocity_min=.7;m.initial_velocity_max=1.2
  m.gravity=v(.42,.10,.12);m.scale_min=.7;m.scale_max=1.3
  m.angle_min=0.;m.angle_max=360.
  var cv=Curve.new();cv.add_point(Vector2(0,.16));cv.add_point(Vector2(1,1.))
  var ct=CurveTexture.new();ct.curve=cv;m.scale_curve=ct
  var gr=Gradient.new();gr.colors=PackedColorArray([Color(1,1,1,0),Color(1,1,1,0)]);gr.add_point(.12,Color(1,1,1,.34));gr.add_point(.5,Color(1,1,1,.13))
  var gt=GradientTexture1D.new();gt.gradient=gr;m.color_ramp=gt
  var qm=QuadMesh.new();qm.size=O2*4.2
  var puff=custom("puff",{"noise":tex("wet"),"tint":Color(.62,.63,.65)})
  qm.material=puff
  smoke_kit=[m,qm]
  if get("fog_lit")!=null:get("fog_lit").append(puff)
 p.process_material=smoke_kit[0]
 p.draw_pass_1=smoke_kit[1]
 p.amount=22
 p.lifetime=6.
 p.preprocess=6.
 p.cast_shadow=0
 p.visibility_aabb=AABB(v(-6,-2,-6),v(16,18,16))
 return p
const BOXES=["8c3a26","9c4a22","2a4a68","365a4a","b07a24","7d8083","6e2320","204a6e","b9b4a6","454b50"]
func stacks(g,n,items):
 if items.is_empty():return
 var f=Field.new()
 f.mesh=stack_shape(n)
 f.count=items.size()
 f.colors=true
 var xs=[];var cs=[]
 for it in items:
  xs.append(it[0]);cs.append(it[1])
 f.buffer=transforms(xs,cs)
 var o=spawn("multi")
 o.multimesh=f if threaded else solid(f)
 g.add_child(o)
func stack_shape(n):
 var key="stack_"+n
 if not shapes.has(key):
  if threaded:return on_main(stack_shape.bind(n))
  var m=rig(n).duplicate()
  for i in m.get_surface_count():
   var id=m.surface_get_material(i).resource_name.split(".")[0]
   m.surface_set_material(i,port_paint("ffffff") if id=="steelpaint" else town_mat(id))
  shapes[key]=m
 return shapes[key]
func harbour(g,a):
 # quay side: container blocks under gantries
 var xf={}
 for bay in 13:
  var q=a+8+bay*14.2
  if bay in [6]:continue
  for c in 6:
   var h=clampi(int(rr(-1.2,5.4)+sin(q*.02+c)*1.4),0,5)
   for k in h:
    var tone=Color(choose(BOXES))
    if not xf.has(0):xf[0]=[]
    xf[0].append([Transform3D(Basis(UP,yaw(q)+(PI if rng.randf()<.5 else 0.))*Basis.from_scale(v(1.,1.,.985)),at(q,-16.6-c*2.62,.03+k*2.91)-frame(q).z*5.3),tone])
 var near_boxes=[];var far_boxes=[]
 for it in xf[0]:
  var iq=zero-it[0].origin.z
  var lateral=absf((it[0].origin-base(iq)).dot(frame(iq).x))
  (near_boxes if lateral<18.5 and it[0].origin.y-ry(a)<6. else far_boxes).append(it)
 stacks(g,"cargobox",near_boxes)
 stacks(g,"cargolow",far_boxes)
 var r=build(g,"rtg",at(a+93,-23.2),Basis(UP,yaw(a+93)))
 moving(r,"roll")
 var crane=build(g,"sts",at(a+60,-51.),Basis(UP,yaw(a+60)))
 var lift=node(crane,v(-30.,24.,0))
 begin(lift)
 for j in sides:
  for k in sides:rod(lift,coal,v(j*.9,1.4,k*3.),v(j*.7,15.,k*2.),.03,5)
 soft(lift,town_mat("craneyellow"),v(0,1.2,0),v(2.3,.5,12.4),.06)
 seal()
 mount(lift,"cargobox",v(0,-2.,-5.3))
 moving(lift,"lift")
 if (a/200)%3==0:
  var ship=build(g,"ship",at(a+90,-75.5,-ry(a+90)-.4),Basis(UP,yaw(a+90)))
  var load_=[]
  for z in range(-26,52,14):
   for x in 8:
    for y in rng.randi_range(2,5):load_.append([Transform3D(Basis.from_scale(O),v(-9.2+x*2.62,12.3+y*2.91,z-5.3)),Color(choose(BOXES))])
  stacks(ship,"cargolow",load_)
  moving(ship,"ship")
 ribbon(g,a,a+200,10.,[[60.4,-12.],[60.4,.25],[59.6,.3],[59.5,-.1]],inside_out(concrete),-1.)
 begin(g)
 for q in range(a,a+200,20):
  cyl(g,town_mat("craneyellow"),at(q,-58.6,.35),.28,.75,Z,18,.86)
  soft(g,rubber,at(q,-60.7,-1.5),v(.6,2.6,1.4),.2)
 for q in range(a+4,a+200,9):
  cyl(g,town_mat("craneyellow"),at(q,-10.3,.5),.10,1.1,Z,16)
  cyl(g,coal,at(q,-10.3,.86),.103,.16,Z,16)
 seal()
 # warehouse with docked trailers
 var c=a+52.
 var f=Basis(UP,yaw(c))
 build(g,"shed",at(c,56.,-.05),f)
 label(g,"KAI %d"%(a/200-87),at(c-13,33.55,8.95),1.5,"e8edf0",yaw(c)-PI/2).shaded=true
 var tyres=[]
 for k in [0,1,3,4,6,7,9]:
  if rng.randf()<.25:continue
  var z=-26.8+k*5.35
  var t=node(g,at(c,56.)+f*v(-34.6,.0,z))
  t.basis=f*Basis(UP,PI/2)
  mount_lite(t,choose(["curtain","box","curtain"]))
  for z2 in [8.14,9.469,10.804]:
   for j in sides:tyres.append([Transform3D(t.basis,at(c,56.)+f*v(-34.6,.0,z))*Transform3D(Basis(UP,0. if j>0 else PI),v(j*1.02,.519,z2)),Color.WHITE])
 tyre_rows(g,tyres)
 for k in 3:
  var cc=parked(g,k==0,"" if k==0 else choose(["hatch","estate","suv"]))
  cc.transform=Transform3D(Basis(UP,yaw(a)+PI/2+rr(-.08,.08)),at(a+128+k*3.4,20.,.0))
 for k in 7:
  var walk_q=a+14.+k*27+rr(-4.,4.)
  # they walk along the lanes, never across the road
  var u=folk(g,at(walk_q,[-13.2,13.,34.2,12.7,-12.6,34.,13.1][k],.0),yaw(walk_q)+(rr(0,TAU) if k in [1,4] else (0. if rng.randf()<.5 else PI)),0. if k in [1,4] else 1.,"port")
  if not(k in [1,4]):moving(u,"walk")
 yard(g,a)
 for q in [a+30,a+130]:
  for side in sides:
   var p=at(q,side*(13.2 if side<0 else 32.8) if false else (-12.6 if side<0 else 12.9))
   if side>0 and q==a+30:continue
   begin(g)
   cyl(g,galvan,p+UP*14.,.24,28.,Z,16,.5)
   cyl(g,galvan,p+UP*27.9,1.1,.12,Z,20)
   for k in 6:
    var b=Basis(UP,k*TAU/6.)
    soft(g,mat("3a3e41",.5,.4),p+UP*27.7+b*v(0,0,1.25),v(.62,.36,.22),.04,(b*Basis(RT,.75)).get_euler())
    soft(g,lit("fff0d6",4.),p+UP*27.66+b*v(0,0,1.37),v(.52,.28,.02),.01,(b*Basis(RT,.75)).get_euler())
   seal()
   if true:
    var l=spawn("omni")
    l.position=p+UP*17.+(Z if side<0 else frame(q).x*9.)
    l.omni_range=48.
    l.light_cull_mask=0xFFFFB
    l.omni_attenuation=.7
    l.light_color=Color("ffe4bd")
    l.light_energy=5.
    l.distance_fade_enabled=true
    l.distance_fade_begin=170.
    g.add_child(l)
    lamps.append(l)
func tyre_shape():
 # wheels of the standing trailers share one mesh, a whole section is one draw call
 if not shapes.has("tyres"):
  if threaded:return on_main(tyre_shape)
  var pack=baked("wheel_front")
  var m=pack[0].duplicate()
  for i in pack[1].size():m.surface_set_material(i,plain() if pack[1][i]=="*" else rig_mat(pack[1][i]))
  shapes["tyres"]=m
 return shapes["tyres"]
func tyre_rows(g,items):
 if items.is_empty():return
 var o=scatter(g,tyre_shape(),null,items,0.,170.,false)
 o.lod_bias=.12
func yard(g,a):
 # the shed gable that faces the road traffic
 var c=a+52.
 var w=node(g,at(c,56.,-.05))
 w.basis=Basis(UP,yaw(c))
 var yellow=town_mat("craneyellow")
 begin(w)
 for z in sides:
  box(w,concrete,v(0,.7,z*31.06),v(44.1,1.5,.16))
  box(w,town_mat("trimblue"),v(0,9.9,z*31.05),v(44.3,1.1,.14))
  box(w,town_mat("trimblue"),v(0,5.7,z*31.05),v(44.1,.34,.12))
  for x in [-14.5,-4.8,14.8]:
   box(w,town_mat("shutterdoor"),v(x,2.5,z*31.12),v(4.7,4.9,.12))
   for j in 9:box(w,coal,v(x,.55+j*.5,z*31.19),v(4.6,.03,.02))
   for j in sides:box(w,yellow,v(x+j*2.55,1.1,z*31.35),v(.16,2.2,.3))
   box(w,town_mat("lampbox"),v(x,5.25,z*31.3),v(.5,.16,.3))
  for i in 9:box(w,town_mat("glassdark"),v(-17.8+i*4.45,7.5,z*31.1),v(3.4,1.1,.06))
  for x in [-21.6,-9.6,9.6,21.6]:box(w,galvan,v(x,5.,z*31.2),v(.14,10.,.14))
 seal()
 for z in sides:label(w,"NORTH RELAY   TERMINAL %d"%(a/200-87),v(0,9.9,z*31.14),.78,"eef1f2",0. if z>0 else PI).shaded=true
 # trailers waiting on the marked bays
 var onto=[]
 var tyres=[]
 for q in range(a+88,a+196,5):
  if q>a+122 and q<a+144 or rng.randf()<.24:continue
  var t=node(g,at(q+.35,16.6))
  t.basis=Basis(UP,yaw(q)+PI/2+rr(-.012,.012))
  var kind=choose(["curtain","box","curtain","flat","flat"])
  mount_lite(t,kind).lod_bias=.3
  if kind=="flat" and rng.randf()<.85:onto.append([Transform3D(t.basis,at(q+.35,16.6))*Transform3D(Basis.IDENTITY,v(0,1.27,-.2)),Color(choose(BOXES))])
  for z2 in [8.14,9.469,10.804]:
   for j in sides:tyres.append([Transform3D(t.basis,at(q+.35,16.6))*Transform3D(Basis(UP,0. if j>0 else PI),v(j*1.02,.519,z2)),Color.WHITE])
 stacks(g,"cargolow",onto)
 tyre_rows(g,tyres)
 # container blocks behind the lorry lanes
 var far_=[]
 for bay in 8:
  if bay==3:continue
  var q=a+94+bay*14.2
  for row in 8:
   for y in clampi(int(rr(.4,4.6)+sin(q*.03+row)*1.2),0,4):
    far_.append([Transform3D(Basis(UP,yaw(q)+(PI if rng.randf()<.5 else 0.)),at(q,47.+row*2.62,.03+y*2.91)-frame(q).z*5.3),Color(choose(BOXES))])
 stacks(g,"cargolow",far_)
 for i in 2:
  var u=local(g,a+101+i*72,37.6)
  if i==1:u.rotation.y+=PI
  stacker(u)
  moving(u,"roll")
 # terminal vans, pallets of goods, yellow posts and concrete blocks along the lanes
 for i in 2:
  var van=parked(g,true,"")
  van.transform=Transform3D(Basis(UP,yaw(a)+rr(-.05,.05)+PI*i),at(a+70+i*92,31.8,0.))
 begin(g)
 for q in range(a+6,a+200,12):
  cyl(g,yellow,at(q,11.15,.5),.10,1.1,Z,14)
  cyl(g,coal,at(q,11.15,.86),.103,.16,Z,14)
 for i in 9:
  var q=a+88.+i*3.1+(74. if i>4 else 0.)
  soft(g,concrete,at(q,31.,.4),v(.62,.8,2.4),.06,Vector3(0,yaw(q),0))
 for i in 12:
  var q=a+126.+(i%4)*1.5
  var p=at(q,28.4+int(i/4.)*1.7)
  box(g,town_mat("oldwood"),p+UP*.08,v(1.2,.15,.8))
  soft(g,mat(["b08a5a","d8dadb","45627a"][i%3],0.,.8),p+UP*(.18+.5),v(1.1,1.,.74),.04)
 seal()
func stacker(u):
 # reach stacker with a container held across the front
 var yellow=town_mat("craneyellow")
 begin(u)
 soft(u,yellow,v(0,1.35,1.2),v(2.5,.9,6.4),.12)
 soft(u,coal,v(0,.95,1.2),v(2.1,.5,6.9),.08)
 soft(u,yellow,v(0,2.1,3.9),v(2.7,1.3,1.6),.16)
 soft(u,coal,v(0,2.75,.7),v(1.5,1.7,1.8),.1)
 box(u,town_mat("glassdark"),v(0,2.95,.7),v(1.54,.95,1.5))
 box(u,town_mat("glassdark"),v(0,2.95,.7),v(1.2,.95,1.84))
 rod(u,yellow,v(0,3.7,3.7),v(0,6.7,-4.6),.34,8)
 rod(u,yellow,v(0,6.3,-3.3),v(0,7.2,-6.0),.24,8)
 for j in sides:
  rod(u,galvan,v(j*.55,1.9,-.9),v(j*.4,5.2,-.7),.11,10)
  box(u,stripe,v(j*1.26,1.35,1.2),v(.02,.25,4.))
  for z in [-1.7,3.9]:
   cyl(u,rubber,v(j*1.3,.82,z),.82,.72,v(0,0,PI/2),26)
   cyl(u,yellow,v(j*1.3,.82,z),.40,.75,v(0,0,PI/2),18)
 soft(u,yellow,v(0,6.35,-6.),v(1.2,.6,1.1),.06)
 soft(u,yellow,v(0,5.95,-6.),v(11.9,.34,2.2),.06)
 soft(u,lit("ff9c23",1.3),v(0,3.72,.7),v(.25,.2,.25),.05)
 seal()
 mount(u,"cargobox",v(-5.3,2.85,-6.),Basis(UP,PI/2)).lod_bias=.4
func viaduct(g,q,train):
 var u=local(g,q,0.)
 begin(u)
 box(u,concrete,UP*7.,v(191,1.591,10.4))
 for j in sides:
  for i in 6:box(u,concrete,v(j*(14+15*i),.76,0),v(2.,13.,5.3))
  for y in [8.,8.67]:box(u,galvan,v(0,y,j*4.99),v(191,.13,.14))
  for i in 58:box(u,galvan,v(3.28*i-94,8.28,j*4.99),v(.134,1.,.139))
 seal()
 if train:
  var car=node(u,UP*9.646)
  for i in 6:
   soft(car,"e4e6df",v(i*13.8,0,0),v(13.55,3.671,3.27),.395)
   box(car,"a03128",v(i*13.8,-.611,0),v(13.146,.416,3.31))
   for j in 8:box(car,glass,v(i*13.8+j*1.579-5.47,.626,0),v(1.342,1.241,3.33))
  moving(car,"train")
func autobahn(g,a):
 if a%400==0:
  viaduct(g,a+90,a%800==0)
  for j in sides:
   var q=a+22.
   var u=node(g,ground_at(q,int(j),rr(75.,135.)))
   build(u,"mast",UP*-.4)
   var fan=build(u,"rotor",v(0,79.,0))
   fan.rotation.z=rr(0.,2.)
   moving(fan,"fan")
 if a%1000 in [200,400]:
  # noise barrier on the outer side
  begin(g)
  for q in range(a,a+200,4):
   var f=frame(q)
   var x=width(q)+2.4
   box(g,support,at(q,x,1.7),v(.16,3.7,.16),f)
   for k in 6:box(g,town_mat("oldwood"),at(q+2,x,.42+k*.56),v(.09,.54,3.98/cos(yaw(q))),f)
  seal()
func fjord(g,a):
 if a in [25000,25400]:
  var q=a+184
  var u=local(g,q,0.)
  begin(u)
  for j in sides:
   box(u,concrete,v(6*j,10,0),v(2.,55.,3.8))
   for sign_dir in sides:
    for i in 8:rod(u,galvan,v(6*j,36.-i,0),u.transform.affine_inverse()*at(q+sign_dir*(13+i*11),j*4.7,.1),.101)
  box(u,concrete,v(0,29,0),v(13,1.,2.))
  seal()
func decor(g,a,t):
 if t in [0,1,4] and (a%600==0 or a==400) and not tube(a+128):signpost(g,a+128,t)
 if t==1:autobahn(g,a)
 if t==2:village(g,a)
 if t==3:harbour(g,a)
 if t==4:fjord(g,a)
 if a%1200==400 and t==0:viaduct(g,a+184,true)
 for q in range(a,a+200,50):
  if tube(q):continue
  var x=width(q)+1.08
  if q%200==0:
   var board=local(g,q,x+.862)
   box(board,"a8aca5",v(0,.761,-.072),v(.084,1.9,.071))
   box(board,"295478",UP*1.66,v(1.21,.68,.069))
   label(board,"E 26\n%.1f"%(q*.001),v(0,1.66,.042),.219)
  if t in [2,3] or bridge(q) or t==1 and (q/1000)%3==0:lantern(g,q,1 if (q/50)%2 or t==1 else -1,(width(q)+1.15) if t!=2 else 6.4,7.6 if t!=1 else 9.6)
 var home=homestead(a,t)
 if home!=null:
  var spot_=ground_at(home.x,-1,home.y-width(home.x))
  build(g,"chalet",spot_-UP*.35,Basis(UP,yaw(home.x)+.35))
  var c=parked(g,false,"estate")
  c.transform=Transform3D(Basis(UP,yaw(home.x)+.6),ground_at(home.x-9.,-1,home.y-width(home.x)-6.))
 if a==8600:incident(g)
func animate_places():
 for i in range(animated.size()-1,-1,-1):
  var item=animated[i]
  var p=item[0]
  if not is_instance_valid(p):animated.remove_at(i);continue
  var orig=item[2]
  match item[1]:
   "blue":p.light_energy=4.2 if int(clock*8+p.position.x*1.1)%2==0 else .03
   "fan":p.rotation.z+=.0095
   "lift":p.position=orig+v(sin(clock*.21)*16.,sin(clock*.34+1.)*8.-3.,0)
   "ship":p.position.z=orig.z+sin(clock*.05)*7.
   "train":p.position.x=fmod(clock*24,297)-175
   "roll":p.position=orig+p.basis.z*sin(clock*.05+orig.z)*30.
   "walk":
    var ph=fposmod(clock*.045+orig.x*.13+orig.z*.07,2.)
    var way=1. if ph<1. else -1.
    var ahead=(ph if ph<1. else 2.-ph)*27.-13.
    if not item.size()>3:item.append(p.rotation.y)
    p.rotation.y=item[3]+(0. if way>0 else PI)
    p.position=orig+Basis(UP,item[3])*v(0,0,ahead)
   "smoke":p.position=orig+v(sin(clock)*.24,fmod(clock,2.)*.38,0)
 for i in range(lamps.size()-1,-1,-1):
  if not is_instance_valid(lamps[i]):lamps.remove_at(i)
  else:lamps[i].visible=lights
 if window_lit!=null:window_lit.emission_energy_multiplier=2.2 if tod==3 else (.7 if tod==2 else 0.)
 for j in police.size():
  if is_instance_valid(police[j]):police[j].emission_energy_multiplier=12. if int(clock*9+j)%2==0 else .19
const PAINTS=["c9cccd","8f9497","26292c","14171a","e4e5e2","233349","5e1715","3d4a3f","6b6256","1d3f5e","a9a294","46494d"]
var auto_info
var auto_mats={}
func car(g,tone,van=false,cop=false,estate=false,kind=""):
 var root=node(g)
 if auto_info==null:auto_info=JSON.parse_string(FileAccess.get_file_as_string("res://rig/cars.json"))
 if kind=="":kind="van" if van else ("estate" if estate or cop else "saloon")
 var d=auto_info[kind]
 car_shader(kind,d)
 var pack=baked(kind)
 var o=spawn("mesh")
 o.mesh=pack[0]
 for i in pack[1].size():o.set_surface_override_material(i,auto_mats[kind] if pack[1][i]=="skin" else plain())
 o.set_instance_shader_parameter("tone",Color(tone))
 root.add_child(o)
 root.set_meta("skin",o)
 if cop:
  var top=1.47
  soft(root,"0d1013",v(0,top+.03,.12),v(1.12,.05,.26),.02)
  for j in sides:
   var flash=siren()
   var beacon=spawn("omni")
   root.add_child(beacon)
   beacon.position=v(.42*j,1.95,.1)
   beacon.light_color=Color("2a6aff")
   beacon.omni_range=11.
   moving(beacon,"blue")
   police.append(flash)
   soft(root,flash,v(.36*j,top+.095,.12),v(.40,.09,.24),.03)
   box(root,mat("134f9c",0.,.3),v(.925*j,.72,.1),v(.012,.20,2.9))
   box(root,lit("d8e02a",.25),v(.926*j,.60,.1),v(.012,.05,2.9))
   var word_=label(root,"POLIZEI",v(.936*j,.72,-.30),.19,"f2f2e9",j*PI/2)
   word_.shaded=true
  label(root,"POLIZEI",v(0,.99,-1.62),.24,"134f9c",PI).rotation=v(-PI/2+.12,PI,0)
 return root
func siren():
 if threaded:return on_main(siren)
 return lit("1f6bff",7.).duplicate()
func car_shader(kind,d):
 if auto_mats.has(kind):return
 if threaded:
  on_main(car_shader.bind(kind,d))
  return
 auto_mats[kind]=custom("autobody",{"dirt":tex("wet"),"glass":Vector4(d.glass[0],d.glass[1],d.glass[2],d.glass[3]),"flank":Vector4(d.side[0],d.side[1],d.belt[0],d.belt[1]),"roofline":Vector2(d.roof[0],d.roof[1]),"doors":v(d.doors[0],d.doors[1],d.doors[2]),"frame":Vector4(d.arch[0],d.arch[1],d.R,d.w),"ends":Vector2(d.ends[0],d.ends[1]),"deck":{"saloon":.665,"estate":.67,"hatch":.70,"suv":.84,"van":.92}[kind]})
func parked(g,van,kind):
 var c=car(g,choose(PAINTS),van,false,false,kind)
 c.get_meta("skin").set_instance_shader_parameter("flick",1.)
 return c
func incident(g):
 for i in 4:
  var q=incident_s+i*11
  var obj=car(g,["dfe2e2","6e1f1a","2b3036","dfe2e2"][i],false,i in [0,3],false,["estate","hatch","saloon","estate"][i])
  obj.transform=Transform3D(frame(q)*Basis(UP,[.26,-.97,.35,-.2][i]),at(q,7.33))
 for i in 3:
  folk(g,at(incident_s+4.+i*9.,6.1 if i<2 else 10.6),rr(0,TAU),0.,"police" if i<2 else "")
 for i in 22:
  var q=incident_s-29+i*3.4
  var p=at(q,max(4.83,8.917-i*.423))
  cyl(g,"e75724",p+UP*.377,.217,.754,Z,9,.18)
  cyl(g,stripe,p+UP*.49,.125,.146,Z,9,.79)
  box(g,rubber,p+UP*.04,v(.49,.09,.49))
