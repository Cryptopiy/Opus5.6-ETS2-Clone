extends "res://fleet.gd"
var cockpit
var helm
var gloves=[]
var sleeves=[]
var displays=[]
var mirrors=[]
var nav_plate
var blades=[]
var windshield
var wiping=0.
var leather
var dash
var seat=v(-.59,2.822,.006)
var phone_clock
var hub
var cabin_light=1.
var fill_tone=Color.WHITE
var cabin_sun=0.
var mirror_env
var trims={}
func interior(c,rough=.6,metal=0.,extra={}):
 var d={"base":Color(c),"rough":rough,"metal":metal,"bumps":surf("fabric_leather_01","nor"),"dirt":tex("wet")}
 d.merge(extra,true)
 return custom("trim",d)
const DECOR=[
 {"soft":"2a2c2f","leather":"1b1c1e","pillar":"3a3c3e","lining":"5c5d5e","visor":"3f4143","strip":"9fa5a9","softpad":"1f2022","cloth":"33363c","trim":"a3a8ac"},
 {"soft":"33271e","leather":"2a1d15","pillar":"a08c70","lining":"b3a48a","visor":"8f7e66","strip":"5a3418","softpad":"2a211a","cloth":"6b5844","trim":"b39a72"},
 {"soft":"191b1e","leather":"131416","pillar":"26292d","lining":"34373b","visor":"222529","strip":"c9671a","softpad":"141517","cloth":"1f2329","trim":"6d767e"}]
func trim_mat(n):
 var d=DECOR[model]
 match n:
  "soft":return interior(d.soft,.66,0.,{"grain":7.,"depth":.75,"dust":.16})
  "softpad":return interior(d.softpad,.58,0.,{"grain":9.,"depth":.6})
  "leather":return interior(d.leather,.50,0.,{"grain":5.})
  "pillar":return interior(d.pillar,.74,0.,{"grain":9.,"depth":.6})
  "lining":return interior(d.lining,.92,0.,{"grain":14.,"depth":.4})
  "visor","visorclip":return interior(d.visor,.85,0.,{"grain":12.,"depth":.4})
  "cloth":return interior(d.cloth,.95,0.,{"grain":13.,"depth":.8})
  "jeans":return interior("2a3a52",.95,0.,{"grain":17.,"depth":.7})
  "strip":return interior(d.strip,.34 if model!=2 else .4,.75 if model==0 else 0.,{"depth":.1,"glow":.0 if model!=2 else .55})
  "trim":return interior(d.trim,.38,.55,{"depth":.10,"dust":.05})
  "key":return interior("191a1c",.55,0.,{"grain":12.,"depth":.25})
  "redkey":return interior("8f1a12",.4,0.,{"depth":.1})
  "gloss":return interior("08090a",.16,0.,{"depth":.0,"dust":.10})
  "black","rubber":return interior("0d0e0f",.75,0.,{"grain":14.,"depth":.3})
  "glyph":return glyphs
  "amberscreen":return amber_lcd
  "lampglass":return interior("cfcac0",.3,0.,{"depth":0.})
  "floor":return interior("17181a",.9,0.,{"grain":10.})
  "rimleather":return interior(["17181a","2b1c12","131416"][model],.46,0.,{"grain":10.,"depth":.55,"dust":.02})
  "rimwood":return interior("4a2410",.22,0.,{"grain":3.,"depth":.08,"dust":.0})
  "stitch":return interior(["8d8f91","c9a878","c46a22"][model],.8)
  "skin":return custom("skin",{"albedo":load("res://people/hand.jpg"),"bumps":load("res://people/hand_n.jpg"),"arm":load("res://people/hand_arm.jpg"),"arm_n":load("res://people/hand_n_arm.jpg"),"pores":tex("wet")})
  "steel":return interior("9aa0a4",.3,.9,{"depth":.1})
 return interior("202224",.6)
var glyphs
var amber_lcd
func fit(parent,n):
 var m=MeshInstance3D.new()
 m.mesh=rig(n)
 m.layers=pen
 for i in m.mesh.get_surface_count():
  var id=m.mesh.surface_get_material(i).resource_name.split(".")[0].split("_0")[0]
  if not trims.has(id):trims[id]=trim_mat(id)
  m.set_surface_override_material(i,trims[id])
 parent.add_child(m)
 return m
func screen(g,p,d,kind):
 var sub=SubViewport.new()
 sub.size=[Vector2i(1024,416),Vector2i(768,464),Vector2i(400,740)][kind]
 sub.render_target_update_mode=SubViewport.UPDATE_ALWAYS
 g.add_child(sub)
 var panel
 if kind==2:
  sub.use_hdr_2d=true
  sub.positional_shadow_atlas_size=0
  sub.mesh_lod_threshold=5.
  var cam=Camera3D.new()
  sub.add_child(cam)
  sub.world_3d=get_world_3d()
  cam.make_current()
  cam.environment=mirror_env
  cam.fov=50
  cam.near=.25
  cam.far=7000
  cam.cull_mask=1
  panel=custom("mirror",{"view":sub.get_texture(),"dirt":tex("wet"),"size":d,"part":Vector4(0,0,1,.80),"bulge":.10})
  mirrors.append([cam,sub])
 else:
  panel=StandardMaterial3D.new()
  panel.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
  panel.albedo_texture=sub.get_texture()
  panel.albedo_color=Color(1.7,1.7,1.7)
  screens.append(panel)
  sub.disable_3d=true
  var readout=preload("res://dials.gd").new()
  readout.sim=self
  readout.nav=kind==1
  if kind==1:readout.scale=O2*1.5
  sub.add_child(readout)
  displays.append(readout)
 var quad=QuadMesh.new()
 quad.size=d
 var plate=put(g,quad,panel,p)
 if kind==2:mirrors.back().append_array([panel,plate])
 if kind==1:nav_plate=plate
 return panel
var screens=[]
var sleeve_mesh
var wrist_at=v(-.213,.045,.116)
var fill
func sleeve_shape():
 # a jacket sleeve with crumple folds, unit length along Y
 var pts=[];var uv=[];var ids=[]
 var n=40;var m=46
 for i in m:
  var t=i/(m-1.)
  for j in n:
   var a=TAU*j/(n-1.)
   var r=lerpf(.082,.056,pow(t,.85))
   var fold=.0050*sin(t*41.+2.1*sin(a+1.)+1.3*sin(a*2.))*(1.-smoothstep(.86,.94,t))+.0026*sin(t*87.+3.*sin(a*1.5+2.))*(1.-smoothstep(.84,.92,t))
   if t>.90:r=.0565+.0012*sin(a*60.);fold=0.
   pts.append(v(cos(a)*(r+fold),t-.5,sin(a)*(r+fold)))
   uv.append(Vector2(a/TAU,t))
   if i<m-1 and j<n-1:
    var k=i*n+j
    ids.append_array([k,k+n,k+1,k+1,k+n,k+n+1])
 return meshdata(pts,uv,ids)
func cab():
 pen=4
 cockpit=node(tr,seat)
 var g=cockpit
 displays.clear()
 mirrors.clear()
 gloves.clear()
 sleeves.clear()
 blades.clear()
 trims.clear()
 screens.clear()
 if mirror_env==null:mirror_env=env_copy()
 if glyphs==null:
  glyphs=lit("ffb066",.5).duplicate()
  amber_lcd=lit("ff8a1c",.7).duplicate()
 var pad=mat("121315",0.,.5)
 var satin=mat("9da2a6",.8,.32)
 fit(g,"cab_"+CABS[model].file)
 screen(g,v(0,-.348,-.568),Vector2(.462,.180),0)
 for j in sides:
  var m=node(g,v(.585+1.452*j,.165,-.99))
  m.rotation.y=-.60*j
  begin(m)
  soft(m,pad,v(0,-.095,-.062),v(.292,.735,.115),.05)
  soft(m,pad,v(0,-.095,-.004),v(.300,.742,.02),.009)
  for h in [.20,-.42]:rod(m,pad,v(0,h,-.07),v(-j*.26,h+.01,-.05),.024,16)
  seal()
  screen(m,v(0,.022,.008),Vector2(.262,.475),2)
  var low=custom("mirror",{"view":mirrors.back()[1].get_texture(),"dirt":tex("wet"),"size":Vector2(.262,.175),"part":Vector4(-.04,.44,1.08,.56),"bulge":.55})
  var quad=QuadMesh.new()
  quad.size=Vector2(.262,.175)
  mirrors.back().append_array([low,put(m,quad,low,v(0,-.348,.008))])
 var console=node(g,v(.548+[0.,.02,-.012][model],-.381,-.682))
 console.rotation=v(-.04,-.38,0)
 screen(console,v(0,.026,.078),Vector2(.297,.182),1)
 if options[3]:clutter(g)
 for i in 2:
  var w=node(g,v(-.45+1.17*i,-.274,-1.238))
  blades.append(w)
  begin(w)
  rod(w,pad,v(-.02,-.01,0),v(.56,.040,.012),.008,8)
  rod(w,pad,v(.56,.040,.012),v(.64,.046,.004),.006,8)
  rod(w,pad,v(.20,.046,0),v(1.07,.046,0),.0055,8)
  for j in 4:rod(w,pad,v(.64,.050,.006),v(.34+.2*j,.050,.002),.0045,6)
  seal()
 windshield=custom("glass",{"dirt":tex("wet")})
 var plane=QuadMesh.new()
 plane.size=Vector2(2.4,1.18)
 put(g,plane,windshield,v(.60,.27,-1.215)).cast_shadow=0
 hub=node(g,v(0,-.402,-.401))
 hub.rotation.x=-.418
 helm=node(hub)
 fit(helm,"helm_"+CABS[model].file)
 for j in sides:
  var hand=node(helm)
  fit(hand,"hand_l" if j<0 else "hand_r")
  gloves.append(hand)
  if sleeve_mesh==null:sleeve_mesh=sleeve_shape()
  var sleeve=node(g)
  sleeves.append(sleeve)
  put(sleeve,sleeve_mesh,interior(["37402f","2b2f38","202226"][model],.95,0.,{"grain":15.,"depth":.9,"dust":0.}))
 var data=JSON.parse_string(FileAccess.get_file_as_string("res://rig/hand.json")).wrist
 wrist_at=v(data[0],data[1],data[2])
 # daylight bounced from the bonnet and dashboard, reaches the interior only
 fill=OmniLight3D.new()
 fill.position=v(.35,.10,-.72)
 fill.omni_range=2.6
 fill.omni_attenuation=.9
 fill.light_specular=.15
 fill.light_cull_mask=4
 g.add_child(fill)
 # wrist watch
 var watch=node(gloves[0],wrist_at)
 watch.look_at_from_position(watch.position,v(-.375,-.488,.463),v(0,.3,1))
 watch.position=wrist_at.lerp(v(-.375,-.488,.463),.07)
 tor(watch,mat("1a1a1b",0.,.5),v(0,0,.012),.031,.005,v(PI/2,0,0),28)
 cyl(watch,mat("b9bec2",1.,.2),v(-.008,.034,.012),.019,.008,v(0,0,.2),28)
 cyl(watch,mat("0a0c0e",0.,.12),v(-.009,.0385,.012),.0165,.002,v(0,0,.2),28)
 assign_layer(g,4)
 pen=1
func env_copy():return Environment.new()
func clutter(g):
 begin(g)
 # paper cup with sleeve and lid
 var c=v(.835,-.180,-.955)
 cyl(g,mat("e9e4d8",0.,.7),c,.034,.115,Z,40,1.24)
 cyl(g,mat("6e4a2c",0.,.92,"grain",12.),c+UP*.004,.0368,.055,Z,40,1.11)
 cyl(g,mat("15110f",0.,.45),c+UP*.061,.0445,.010,Z,40,.96)
 tor(g,mat("15110f",0.,.45),c+UP*.0585,.0432,.0030,Z,40)
 cyl(g,mat("15110f",0.,.45),c+UP*.070,.036,.010,Z,36,.94)
 # two-way radio with coiled lead
 soft(g,mat("17181a",0.,.55),v(.515,-.218,-1.02),v(.21,.062,.15),.008)
 soft(g,mat("08090a",0.,.2),v(.515,-.216,-.943),v(.19,.046,.006),.002)
 box(g,amber_lcd,v(.500,-.212,-.9395),v(.075,.020,.001))
 for j in sides:
  cyl(g,mat("2a2c2e",0.,.4),v(.515+j*.075,-.218,-.932),.0125,.020,v(PI/2,0,0),24,.9)
 for i in 4:soft(g,mat("2a2c2e",0.,.5),v(.475+.02*i,-.232,-.939),v(.014,.007,.006),.002)
 var last=v(.60,-.232,-.945)
 for i in 130:
  var t=i/129.
  var p=v(.60+.17*t,-.246-.008*sin(t*PI),-.945-.085*t)+v(0,.0075*sin(i*.75),.0075*cos(i*.75))
  rod(g,mat("0e0f10",0.,.5),last,p,.0021,5)
  last=p
 soft(g,mat("121315",0.,.5),v(.775,-.228,-1.035),v(.058,.036,.085),.013,v(0,.4,0))
 # phone on a cradle
 rod(g,mat("121315",0.,.5),v(.318,-.268,-.945),v(.318,-.215,-.938),.008,12)
 soft(g,mat("101113",0.,.35),v(.318,-.170,-.930),v(.076,.156,.010),.005,v(-.16,-.24,0))
 soft(g,mat("05070a",0.,.06),v(.3165,-.169,-.9245),v(.070,.148,.002),.001,v(-.16,-.24,0))
 # clipboard, waybill, pen, glasses, folded map
 var tilt=v(.03,-.16,0)
 soft(g,mat("1d3b6b",0.,.45),v(1.10,-.248,-.945),v(.235,.004,.315),.002,tilt)
 for i in 3:box(g,mat("ece9e1",0.,.9),v(1.10+.002*i,-.2445+.0011*i,-.940),v(.208,.001,.290),v(.03,-.16-.02*i,0))
 box(g,mat("b9bec2",.9,.3),v(1.077,-.238,-1.078),v(.10,.012,.03),tilt)
 for i in 17:box(g,mat("6b6f76",0.,.9),v(1.085+(.0 if i%4 else -.02)+.0024*i-.02,-.2412,-1.045+i*.0135),v(.15-.03*(i%3),.0004,.0016),tilt)
 rod(g,mat("1a2b52",0.,.35),v(1.20,-.238,-.87),v(1.165,-.238,-1.0),.0042,10)
 for j in sides:
  tor(g,mat("2b1a10",0.,.2),v(1.40+j*.031,-.228,-.955),.0235,.0022,v(.35,0,0),28)
  cyl(g,mat("120d09",0.,.05),v(1.40+j*.031,-.228,-.955),.0225,.0016,v(.35,0,0),28)
  rod(g,mat("2b1a10",0.,.2),v(1.40+j*.055,-.228,-.953),v(1.40+j*.048,-.240,-1.075),.0019,8)
 rod(g,mat("2b1a10",0.,.2),v(1.390,-.224,-.955),v(1.410,-.224,-.955),.0018,8)
 for i in 4:box(g,mat(["d9d3bf","c7d3c0","d9d3bf","d3cdbb"][i],0.,.92),v(1.56,-.252+.0035*i,-.98+.006*i),v(.13,.0022,.20),v(.02*i,.35,.0))
 seal()
 label(g,"FM 98.6",v(.500,-.212,-.9385),.013,"1a0d02")
 phone_clock=label(g,"",v(.3155,-.140,-.9190),.020,"dfe6ec",-.24)
 phone_clock.rotation.x=-.16
func update_cab(dt):
 if is_instance_valid(phone_clock):phone_clock.text=["11  28","06  14","18  35","23  46"][tod]
 helm.rotation.z=clamp(steer*9.,-1.42,1.42)
 for i in 2:
  var j=sides[i]
  var a=v(.375*j,-.66,.22)
  var b=cockpit.to_local(gloves[i].to_global(wrist_at*v(-j,1,1)))
  b=b.lerp(a,.24)
  sleeves[i].transform=Transform3D(Basis(Quaternion(UP,(b-a).normalized()))*Basis.from_scale(v(1,(b-a).length(),1)),(a+b)*.5)
  var cam=mirrors[i][0]
  var seen=eye.cull_mask==5 and (j<0 or cam_yaw<-.27 or mode==7)
  mirrors[i][1].render_target_update_mode=SubViewport.UPDATE_ALWAYS if seen else SubViewport.UPDATE_DISABLED
  cam.global_transform=tr.global_transform*Transform3D(Basis.from_euler(v(-.115,PI+j*.085,0)),v(1.47*j,2.72,-.90))
 for d in displays:d.queue_redraw()
 var rain=weather in [4,5] and tunnel<.72
 if wiper and rain:wiping+=dt*(5.32 if weather==5 else 3.36)
 else:wiping=move_toward(fmod(wiping,TAU),0.,dt*6.)
 var angle=(1.-cos(wiping))*.751
 for w in blades:w.rotation.z=angle
 windshield.set_shader_parameter("t",clock)
 windshield.set_shader_parameter("water",(1. if weather==5 else .57) if rain else 0.)
 windshield.set_shader_parameter("phase",wiping if wiper else -1.)
 windshield.set_shader_parameter("damage",clampf(get("crush")*1.5,0.,1.2) if crashed>=0 and get("crush")>.08 else 0.)
 windshield.set_shader_parameter("light",cabin_light*(1.-.8*tunnel))
 windshield.set_shader_parameter("sunny",cabin_sun)
 windshield.set_shader_parameter("speed",clampf(absf(speed)/22.,0.,1.))
 fill.light_energy=clampf(cabin_light*.42*(1.-tunnel*.85),.012,1.)
 fill.light_color=fill_tone
 glyphs.emission_energy_multiplier=1.5 if lights else .25
 amber_lcd.emission_energy_multiplier=1.4 if lights else .8
 for p in screens:p.albedo_color=Color.WHITE*(1.0 if lights else (1.75 if model!=1 or p==screens[1] else 1.05))
 for m in mirrors:m[4].set_shader_parameter("water",wet)
