extends "res://terrain.gd"
var shell
var loadbed
var wheels=[]
var fronts=[]
var light_beams=[]
var direction=[]
var beacons=[]
var enamel
var rubber
var glass
var front_bulb
var stop_bulb
var shattered
var cabnames=["VARD  560","HAMN  470","LYNG  620"]
var braking=false
var incident_s=8610.
func assign_layer(g,i):
 if g is GeometryInstance3D and g.layers!=i:g.layers=i
 for ch in g.get_children():assign_layer(ch,i)
func finish_car():
 rubber=mat("202021",0.,.84)
 glass=custom("window",{"dirt":tex("wet")})
 front_bulb=lit("fff3dc",.9).duplicate()
 stop_bulb=lit("ff2319",.68).duplicate()
var rigs={}
func rig(n):
 if not rigs.has(n):
  if threaded:return on_main(rig.bind(n))
  var root=load("res://rig/"+n+".glb").instantiate()
  var m=root if root is MeshInstance3D else root.find_children("*","MeshInstance3D",true,false)[0]
  rigs[n]=m.mesh
  root.free()
 return rigs[n]
var lamp_glow
var ring_glow
var trailer_paint
var tint_glass
func rig_mat(n):
 match n:
  "paint","paint2":return enamel if n=="paint" else enamel_plain
  "pane":return tint_glass
  "dark":return mat("191b1d",0.,.68,"grain",2.2)
  "black","gasket","smoke":return mat("070809",.0,.38 if n!="gasket" else .8)
  "rubber","rubberarm":return rubber
  "rim":return mat(["b4b9bd","d9dde0","2c2f33"][rims],.92,[.34,.13,.36][rims],"grain",1.1)
  "chrome":return mat("d4d8db",1.,.10)
  "nut":return mat("c4c8ca",1.,.24)
  "chromedark":return mat("3b3f43",.9,.28)
  "chromeline":return mat("aeb3b7",1.,.2)
  "mirror":return mat("dfe6ea",1.,.02)
  "steel":return mat("8d9296",.95,.36,"grain",1.7)
  "zinc":return mat("a4a9ab",.85,.42,"grain",2.1)
  "galv":return mat("8f9497",.7,.52,"grain",1.3)
  "alu","checker":return mat("b8bdc1",.92,.33,"grain",1.6)
  "inox":return mat("cdd1d4",1.,.15)
  "inoxband":return mat("bfc4c8",1.,.24)
  "drum":return mat("3a2f2a",.5,.7)
  "chassis":return chassis_paint
  "grease":return mat("1b1a17",.3,.32)
  "drl":return front_bulb
  "lens","fog":return lamp_glow
  "cover":return cover_glass
  "amber":return lit("ff9a1f",.55)
  "amberlamp":return mat("b8560f",0.,.16)
  "stop":return stop_bulb
  "stopring":return ring_glow
  "stop2":return lit("d11608",.5)
  "white2","reverse":return mat("d9dcdc",0.,.18)
  "plate":return stripe
  "hatch":return hatch_mat
  "hazard":return hazard_mat
  "redtape":return lit("b3150c",.09)
  "redline":return mat("7c1d14",0.,.42)
  "blueline":return mat("14407a",0.,.42)
  "ply":return mat("3f3122",0.,.8)
  "roof":return tarp_roof
  "tarpl","tarpr":return tarp_side
  "strap":return mat("1b1d1f",0.,.85)
  "strapband":return mat("c4570f",0.,.8,"grain",3.)
  "panel":return panel_paint
  "steelpaint","trailerblue":return trailer_paint
  "deckwood":return deck_wood
  "timber0":return timber[0]
  "timber1":return timber[1]
  "timber2":return timber[2]
  "placardo":return mat("d9590c",0.,.4)
  "placardw":return mat("dcdcd6",0.,.4)
 return coal
var enamel_plain
var chassis_paint
var cover_glass
var hatch_mat
var hazard_mat
var tarp_roof
var tarp_side
var panel_paint
var deck_wood
var timber=[]
func paintwork(c,p={}):
 var d={"base":Color(c),"dirt":tex("wet"),"surface":tex("grain")}
 d.merge(p,true)
 return custom("lacquer",d)
func mount(parent,n,p=Z,b=Basis.IDENTITY):
 var m=spawn("mesh")
 m.mesh=rig(n)
 for i in m.mesh.get_surface_count():
  var src=m.mesh.surface_get_material(i)
  m.layers=pen
  m.set_surface_override_material(i,rig_mat(src.resource_name.split(".")[0].split("_0")[0] if src else ""))
 parent.add_child(m)
 m.transform=Transform3D(b,p)
 return m
const KEEP=["paint","paint2","pane","drl","lens","stop","stopring","tarpl","tarpr","steelpaint","trailerblue","roof","panel","inox","inoxband","skin"]
var plain_mat
func plain():
 if plain_mat==null:
  if threaded:return on_main(plain)
  plain_mat=custom("plain",{})
  seasonal.append(plain_mat)
 return plain_mat
func baked(n):
 # [mesh, names]: everything outside KEEP becomes a single coloured surface
 if call("bake_store").has(n):return call("bake_store")[n]
 if threaded:return on_main(baked.bind(n))
 var src=rig(n)
 var im=ImporterMesh.new()
 var names=[]
 var pts=PackedVector3Array();var nrm=PackedVector3Array();var col=PackedColorArray();var uv2=PackedVector2Array();var ids=PackedInt32Array();var uv=PackedVector2Array()
 for i in src.get_surface_count():
  var id=src.surface_get_material(i).resource_name.split(".")[0].split("_0")[0]
  var arr=src.surface_get_arrays(i)
  if id in KEEP:
   im.add_surface(Mesh.PRIMITIVE_TRIANGLES,arr,[],{},src.surface_get_material(i))
   names.append(id)
   continue
  if id=="cover":continue
  var m=rig_mat(id) if id!="skinplain" else null
  var c=Color(1,1,1,.3)
  if m is StandardMaterial3D:c=Color(m.albedo_color,clampf(m.metallic,0.,1.)) if not m.emission_enabled else Color(m.emission.r,m.emission.g,m.emission.b,0.)
  elif m is ShaderMaterial and m.get_shader_parameter("base") is Color:c=Color(m.get_shader_parameter("base"),.1)
  if id=="rim":c=Color("9a9ea1",.9)
  var from=pts.size()
  var k=arr[Mesh.ARRAY_VERTEX].size()
  pts.append_array(arr[Mesh.ARRAY_VERTEX]);nrm.append_array(arr[Mesh.ARRAY_NORMAL])
  var cc=PackedColorArray();cc.resize(k);cc.fill(c.srgb_to_linear() if not (m is StandardMaterial3D and false) else c);col.append_array(cc)
  var u=PackedVector2Array();u.resize(k);u.fill(Vector2(1. if id=="skinplain" else 0.,0.));uv2.append_array(u);uv.append_array(u)
  for q in arr[Mesh.ARRAY_INDEX]:ids.append(q+from)
 if pts.size():
  var arr=[];arr.resize(Mesh.ARRAY_MAX)
  arr[Mesh.ARRAY_VERTEX]=pts;arr[Mesh.ARRAY_NORMAL]=nrm;arr[Mesh.ARRAY_COLOR]=col;arr[Mesh.ARRAY_TEX_UV]=uv;arr[Mesh.ARRAY_TEX_UV2]=uv2;arr[Mesh.ARRAY_INDEX]=ids
  im.add_surface(Mesh.PRIMITIVE_TRIANGLES,arr,[],{},plain())
  names.append("*")
 im.generate_lods(25.,60.,[])
 call("bake_store")[n]=[im.get_mesh(),names]
 return call("bake_store")[n]
var bake_table={}
func bake_store():return bake_table
func mount_lite(parent,n,p=Z,b=Basis.IDENTITY):
 var pack=baked(n)
 var m=spawn("mesh")
 m.mesh=pack[0]
 m.layers=pen
 for i in pack[1].size():m.set_surface_override_material(i,plain() if pack[1][i]=="*" else rig_mat(pack[1][i]))
 parent.add_child(m)
 m.transform=Transform3D(b,p)
 return m
var print_view
func livery():
 # curtain print is drawn once into a texture
 if print_view:return print_view.get_texture()
 print_view=SubViewport.new()
 print_view.size=Vector2i(4096,860)
 print_view.transparent_bg=true
 print_view.disable_3d=true
 print_view.render_target_update_mode=SubViewport.UPDATE_ONCE
 add_child(print_view)
 var art=preload("res://print.gd").new()
 print_view.add_child(art)
 return print_view.get_texture()
func tyre(parent,z,side,front=false):
 var p=node(parent,v(side*(1.04 if front else 1.02),.519,z))
 axles.append(p)
 if front:fronts.append(p)
 var h=node(p)
 wheels.append(h)
 mount(h,"wheel_drive" if parent==tr and not front else "wheel_front",Z,Basis(UP,0. if side>0 else PI))
 if parent==tr and not front:mount(h,"wheel_front",v(-side*.335,0,0),Basis(UP,PI if side>0 else 0.))
func indicators(g,side,p,size):
 var m=lit("ff8412",.33).duplicate()
 direction.append([m,side])
 soft(g,m,p,size,.013)
const CABS=[
 {"screen":Vector4(2.09,3.10,1.115,1.03),"a":Vector4(.44,2.15,3.05,-.985),"b":Vector4(-.80,.07,1.30,.60),"top":3.96,"lamp":[3.42,-1.20],"file":"vard","badge":[2.015,-1.475]},
 {"screen":Vector4(2.10,3.03,1.12,1.07),"a":Vector4(.30,2.14,2.99,-1.10),"b":Vector4(-.97,.045,1.32,.45),"top":3.42,"lamp":[3.36,-1.17],"file":"hamn","badge":[2.03,-1.452]},
 {"screen":Vector4(2.07,3.06,1.09,.98),"a":Vector4(.48,2.14,3.0,-.90),"b":Vector4(-.65,.10,1.28,.66),"top":4.02,"lamp":[3.36,-1.16],"file":"lyng","badge":[1.80,-1.535]}]
var cabmesh
var chassis_node
var axles=[] # 4 of the tractor, then 6 of the trailer
func body():
 for parent in [tr,semi]:
  for ch in parent.get_children():ch.free()
 wheels.clear()
 axles.clear()
 fronts.clear()
 direction.clear()
 beacons.clear()
 light_beams.clear()
 pen=2
 var k=CABS[model]
 var cutter={"cut":true,"screen":k.screen,"light_a":k.a,"light_b":k.b}
 enamel=paintwork(colors[paint],cutter.merged({"metal":[.42,.12,.62][model]}))
 enamel_plain=paintwork(colors[paint],{"metal":[.42,.12,.62][model]})
 tint_glass=custom("window",{"dirt":tex("wet"),"dark":.42}.merged(cutter))
 panes=panes.filter(func(x):return x!=old_pane)
 old_pane=tint_glass
 panes.append(tint_glass)
 lamp_glow=lit("fff1d8",1.).duplicate()
 lamp_glow.roughness=.06
 ring_glow=lit("e01208",1.).duplicate()
 if chassis_paint==null:
  chassis_paint=paintwork("232629",{"metal":.1,"gloss":.35,"mud":1.3,"rust":.25})
  cover_glass=StandardMaterial3D.new()
  cover_glass.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
  cover_glass.albedo_color=Color(.9,.95,1.,.10)
  cover_glass.roughness=.03
  cover_glass.metallic_specular=.6
  hatch_mat=custom("hatch",{})
  hazard_mat=custom("hatch",{"a":Color("c81a0c"),"b":Color("e9930f")})
  tarp_side=custom("tarp",{"dirt":tex("wet"),"weft":tex("canvas"),"print":livery()})
  tarp_roof=custom("tarp",{"dirt":tex("wet"),"weft":tex("canvas"),"roof":true})
  panel_paint=paintwork("c9c8c2",{"metal":0.,"gloss":.55,"mud":1.15})
  deck_wood=pbr("weathered_planks",1.9,"b79a78",.95)
  for c in ["d8b27c","c79a63","e2c293"]:
   var w=mat(c,0.,.82,"grain",2.).duplicate()
   w.normal_enabled=true
   w.normal_texture=surf("weathered_planks","nor")
   w.normal_scale=.5
   timber.append(w)
  seasonal.append_array([chassis_paint,tarp_side,tarp_roof,panel_paint])
 for m in last_paint:seasonal.erase(m)
 last_paint=[enamel,enamel_plain]
 seasonal.append_array(last_paint)
 shell=node(tr)
 chassis_node=mount(tr,"chassis")
 cabmesh=mount(shell,k.file)
 var top=k.top
 var seat_cloth=mat("2a2d32",0.,.92,"grain",6.)
 var lining=mat("4d4c49",0.,.9,"grain",3.)
 begin(shell)
 soft(shell,lining,v(0,2.2,.72),v(2.3,1.9,.06),.02)
 soft(shell,lining,v(0,3.12 if model==1 else 3.2,-.1),v(2.2,.06,1.5),.02)
 soft(shell,coal,v(0,2.02,-.92),v(2.26,.22,.62),.08)
 for j in sides:
  soft(shell,seat_cloth,v(j*.589,2.35,.22),v(.52,.92,.17),.07)
  soft(shell,seat_cloth,v(j*.589,2.90,.24),v(.30,.22,.12),.05)
  soft(shell,seat_cloth,v(j*.589,1.93,-.08),v(.52,.16,.56),.07)
 if options[2]:
  for j in sides:
   var bulb=amber.duplicate()
   beacons.append(bulb)
   cyl(shell,coal,v(j*.72,top-.10,-.16 if model!=1 else -.5),.075,.16)
   cyl(shell,bulb,v(j*.72,top+.05,-.16 if model!=1 else -.5),.068,.135,Z,24,.82)
   cyl(shell,coal,v(j*.72,top+.125,-.16 if model!=1 else -.5),.05,.012)
 if options[0]:
  var ly=k.lamp[0];var lz=k.lamp[1]
  rod(shell,steel,v(-.92,ly-.10,lz+.06),v(.92,ly-.10,lz+.06),.021)
  for j in [-.72,-.27,.27,.72]:
   cyl(shell,mat("16181a",0.,.4),v(j,ly,lz+.05),.098,.10,v(PI/2,0,0),32,.72)
   tor(shell,mat("d4d8db",1.,.10),v(j,ly,lz),.098,.009,v(PI/2,0,0),32)
   cyl(shell,front_bulb,v(j,ly,lz-.002),.09,.006,v(PI/2,0,0),32)
   rod(shell,steel,v(j,ly-.10,lz+.06),v(j,ly-.04,lz+.06),.012)
 if options[1]:
  for h in [.52,.86]:rod(shell,mat("d4d8db",1.,.10),v(-.95,h,-1.72),v(.95,h,-1.72),.036,16)
  for j in [-.95,-.32,.32,.95]:
   rod(shell,mat("d4d8db",1.,.10),v(j,.50,-1.72),v(j,1.0 if absf(j)<.5 else .88,-1.72),.036,16)
   rod(shell,steel,v(j*.8,.56,-1.72),v(j*.8,.56,-1.40),.03)
  rod(shell,mat("d4d8db",1.,.10),v(-.33,1.0,-1.72),v(.33,1.0,-1.72),.036,16)
 seal()
 for j in sides:indicators(shell,j,v([1.10,1.16,1.17][model]*j,[1.20,.88,.92][model],[-1.40,-1.565,-1.475][model]),[v(.12,.03,.05),v(.055,.22,.03),v(.05,.12,.05)][model])
 # driver behind the glass, seen only from outside
 rim_outside=node(shell)
 tor(rim_outside,coal,v(-.591,2.36,-.52),.224,.019,v(1.04,0,0))
 var man=MeshInstance3D.new()
 manikin=man
 man.mesh=call("dressed","driver")
 man.layers=2
 man.set_instance_shader_parameter("stride",0.)
 man.set_instance_shader_parameter("wear",Color(["7f8f80","8f9aa6","6f7a8c"][model]))
 shell.add_child(man)
 man.transform=Transform3D(Basis(UP,PI),v(-.591,1.12,-.02))
 shattered=node(shell)
 shattered.visible=false
 label(shell,["NR·VD 560","HB·N 470","SV·L 620"][model],v(0,[.50,.46,.47][model],[-1.561,-1.616,-1.592][model]),.094,"12151a",PI)
 var badge=label(shell,["V A R D","H A M N","L Y N G"][model],v(0,k.badge[0],k.badge[1]-.012),.115,"d9dee0",PI)
 badge.shaded=true
 for j in sides:
  var beam_light=spot(tr,v(.954*j,.98,-1.72),"ffeccb",430.,170)
  beam_light.rotation.x=-.02
  beam_light.spot_angle=36.
  beam_light.spot_attenuation=1.25
  beam_light.spot_angle_attenuation=.35
  beam_light.light_projector=beam_mask()
  beam_light.light_specular=.6
  beam_light.shadow_enabled=true
  beam_light.shadow_bias=.06
  light_beams.append(beam_light)
  tyre(tr,0.,j,true)
  tyre(tr,3.64,j)
 pen=1
 build_semi()
 pen=2
 mists.clear()
 for j in sides:
  for spec in [[tr,.6],[tr,4.3],[semi,11.6]]:
   var m=particles(spec[0],false,true)
   m.position=v(j*1.0,.22,spec[1])
   mists.append(m)
 pen=1
 assign_layer(tr,2)
 assign_layer(semi,1)
var last_paint=[null,null]
var beam_map
func beam_mask():
 # dipped beam: sharp cut-off, brighter kerb side
 if beam_map==null:
  var im=Image.create(256,256,false,Image.FORMAT_RGB8)
  for y in 256:
   for x in 256:
    var u=(x-127.5)/127.5;var w=(y-127.5)/127.5
    var cut=.02-maxf(0.,u)*.22
    var g0=smoothstep(cut-.015,cut+.05,w)
    var i=g0*(exp(-u*u*5.)*exp(-maxf(0.,w-.06)*5.2)*1.0+exp(-u*u*1.8)*.16)*(1.-smoothstep(.75,1.,sqrt(u*u+w*w)))
    im.set_pixel(x,y,Color(i,i,i))
  im.convert(Image.FORMAT_RGBA8)
  im.generate_mipmaps()
  beam_map=ImageTexture.create_from_image(im)
 return beam_map
var mists=[]
var panes=[]
var old_pane
var bundles=[]
var semimesh
var manikin
var rim_outside
var tarp_torn
func pallets(g):
 begin(g)
 for i in 10:
  for side in sides:
   var p=v(side*.60,1.24,-.80+i*1.27)
   box(g,mat("9a7a52",0.,.9,"grain",2.),p+UP*.07,v(1.12,.14,1.18))
   for r in 4:
    for c in 2:box(g,mat(["b08a5c","a47d50","bd9a6c"][(i+r+c)%3],0.,.92,"grain",2.6),p+v((c-.5)*.55,.38+r*.50,0),v(.53,.48,1.12-.02*r))
 seal()
func build_semi():
 seasonal.erase(tarp_torn)
 bundles.clear()
 trailer_paint=paintwork(["2d4a6e","2d4a6e","a5521b","23456b"][cargo],{"metal":0.,"gloss":.42,"rust":.75 if cargo==2 else .3,"mud":1.2})
 loadbed=node(semi)
 semimesh=mount(loadbed,["curtain","tank","box","flat"][cargo],v(0,0,0))
 if cargo==0:
  tarp_torn=tarp_side.duplicate()
  seasonal.append(tarp_torn)
  for i in semimesh.mesh.get_surface_count():
   if semimesh.mesh.surface_get_material(i).resource_name.begins_with("tarp"):semimesh.set_surface_override_material(i,tarp_torn)
  pallets(loadbed)
 if cargo==3:
  for i in 3:bundles.append(mount(loadbed,"timber%d"%i,v(0,1.195,.95+i*4.1)))
 if cargo==2:
  label(loadbed,"NRLU 705401 5",v(.62,3.72,12.035),.105,"efeae0")
  label(loadbed,"45G1",v(.62,3.56,12.035),.09,"efeae0")
  for t in 4:label(loadbed,["MAX GROSS  32 500 KG","TARE        3 900 KG","PAYLOAD  28 600 KG","CU.CAP.   76.4 CU.M"][t],v(.60,3.28-.075*t,12.035),.05,"e6dfd2")
  for j in sides:label(loadbed,"N O R T H   R E L A Y",v(1.212*j,3.02,5.2),.62,"efe6d8",j*PI/2).shaded=true
 if cargo==1:
  label(loadbed,"30\n1202",v(-.42,1.79,11.82),.10,"14110d")
  label(loadbed,"3",v(-.42,2.28,11.81),.12,"a01208")
 if cargo==0:label(loadbed,"NRLU 7054\n13,6 m  ·  33 pal.",v(.62,3.55,12.012),.062,"30383c")
 label(semi,"NR·L 8402",v(0,.86,12.029),.092,"12151a")
 for j in sides:
  indicators(semi,j,v(j*1.04,.86,12.064),v(.09,.09,.012))
  for z in [8.14,9.469,10.804]:tyre(semi,z,j)
func particles(_g,_snow=false,_spray=false):return null
func roll(dt):
 for m in mists:m.emitting=get("wet")>.3 and absf(speed)>5. and get("tunnel")<.6
 for x in direction:x[0].emission_energy_multiplier=3. if x[1]==blinker and fmod(clock,.78)<.39 else .04
 for m in beacons:m.emission_energy_multiplier=.4+max(0.,cos(clock*9.))**5*3.
 for b in light_beams:b.visible=lights
 front_bulb.emission_energy_multiplier=5.5 if lights else 1.1
 lamp_glow.emission_energy_multiplier=9. if lights else .12
 ring_glow.emission_energy_multiplier=2.6 if lights else .15
 stop_bulb.emission_energy_multiplier=6. if braking else (1.1 if lights else .16)
 for h in wheels:h.rotate_x(-speed*dt/.519)
 for h in fronts:h.rotation.y=steer
