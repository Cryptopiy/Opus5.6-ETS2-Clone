extends "res://places.gd"
var env=Environment.new()
var sun=DirectionalLight3D.new()
var skylight
var precip
var flakes
var thunder=0.
var bolt
var bird
var jet
var sky_maps=[]
var light_amount=1.
var azimuth=0.
var fogthick=0.
var mist_map
var fade_map
var spray_kit
var fog_lit=[]
func particles(g,snow=false,spray=false):
 var p=GPUParticles3D.new()
 p.layers=pen
 p.cast_shadow=0
 g.add_child(p)
 p.emitting=false
 if spray:
  # wheel spray: soft puffs left behind in world space
  if spray_kit==null:
   var m=ParticleProcessMaterial.new()
   m.emission_shape=ParticleProcessMaterial.EMISSION_SHAPE_BOX
   m.emission_box_extents=v(.24,.10,.35)
   m.direction=v(0,.42,1);m.spread=22.
   m.initial_velocity_min=1.4;m.initial_velocity_max=4.6
   m.gravity=v(.25,-1.1,0);m.damping_min=.8;m.damping_max=1.8
   m.scale_min=.7;m.scale_max=1.5
   var cv=Curve.new();cv.add_point(Vector2(0,.16));cv.add_point(Vector2(1,1.));var ct=CurveTexture.new();ct.curve=cv;m.scale_curve=ct
   var gr=Gradient.new();gr.colors=PackedColorArray([Color(1,1,1,.0),Color(1,1,1,0)]);gr.add_point(.05,Color(1,1,1,.20));gr.add_point(.35,Color(1,1,1,.085));var gt=GradientTexture1D.new();gt.gradient=gr;m.color_ramp=gt
   var q=QuadMesh.new();q.size=O2*2.3
   var mist=custom("puff",{"noise":tex("wet"),"tint":Color(.72,.76,.8)})
   fog_lit.append(mist)
   q.material=mist
   spray_kit=[m,q]
  p.process_material=spray_kit[0]
  p.draw_pass_1=spray_kit[1]
  p.amount=44
  p.lifetime=1.15
  p.visibility_aabb=AABB(v(-8,-2,-8),v(16,9,34))
  return p
 p.amount=5200 if snow else 6400
 p.lifetime=3.2 if snow else 1.1
 p.preprocess=1.5
 p.visibility_aabb=AABB(v(-45,-25,-45),v(90,60,90))
 p.local_coords=false
 var m=ParticleProcessMaterial.new()
 m.emission_shape=ParticleProcessMaterial.EMISSION_SHAPE_BOX
 m.emission_box_extents=v(24,.8,30)
 m.direction=v(.12,-1,.03)
 m.spread=9. if snow else 2.
 m.gravity=v(.5,-.6,.1) if snow else v(1.,-6.,.1)
 m.initial_velocity_min=2.2 if snow else 15.
 m.initial_velocity_max=3.8 if snow else 21.
 if snow:
  m.turbulence_enabled=true
  m.turbulence_noise_strength=.6
  m.turbulence_influence_min=.05
  m.turbulence_influence_max=.12
 m.scale_min=.6
 m.scale_max=1.4
 m.particle_flag_align_y=not snow
 p.process_material=m
 var mesh=QuadMesh.new()
 mesh.size=O2*.045 if snow else Vector2(.0065,.62)
 var mt=custom("drop",{"snow":snow})
 fog_lit.append(mt)
 mesh.material=mt
 p.draw_pass_1=mesh
 return p
func climate_init():
 var we=WorldEnvironment.new()
 add_child(we)
 we.environment=env
 eye.environment=env
 env.background_mode=Environment.BG_SKY
 var sky=Sky.new()
 sky_maps=[load("res://surf/kloofendal_48d_partly_cloudy_puresky.hdr"),load("res://surf/overcast_soil_puresky.hdr"),load("res://surf/kloppenheim_06_puresky.hdr"),load("res://surf/qwantani_puresky.hdr")]
 skylight=custom("sky",{"pano":sky_maps[0]})
 sky.sky_material=skylight
 sky.process_mode=Sky.PROCESS_MODE_REALTIME
 env.sky=sky
 env.fog_enabled=true
 env.fog_aerial_perspective=.55
 env.tonemap_mode=Environment.TONE_MAPPER_AGX
 env.tonemap_exposure=1.
 env.ssao_enabled=true
 env.ssao_radius=1.6
 env.ssao_intensity=2.6
 env.ssao_detail=.6
 env.ssao_light_affect=.25
 env.glow_enabled=true
 env.glow_intensity=.55
 env.glow_bloom=.02
 env.glow_hdr_threshold=1.5
 env.glow_blend_mode=Environment.GLOW_BLEND_MODE_SOFTLIGHT
 env.set_glow_level(2,.5);env.set_glow_level(4,.6);env.set_glow_level(5,.35)
 env.adjustment_enabled=true
 env.adjustment_saturation=1.16
 env.adjustment_contrast=1.09
 add_child(sun)
 sun.shadow_enabled=true
 sun.directional_shadow_max_distance=260.
 sun.directional_shadow_split_1=.055
 sun.directional_shadow_split_2=.16
 sun.directional_shadow_split_3=.42
 sun.directional_shadow_blend_splits=true
 sun.shadow_bias=.03
 sun.shadow_normal_bias=1.1
 sun.light_angular_distance=.5
 precip=particles(self)
 flakes=particles(self,true)
 bird=node(self)
 for j in range(10):
  var p=v(j*5,rr(-2,3),abs(j-5)*4)
  for k in sides:rod(bird,"252933",p,p+v(.588*k,.249,.164),.073,5)
 jet=node(self)
 rod(jet,stripe,Z,v(432,29,53),1.3,7)
 oval(jet,stripe,Z,v(6.,1.4,1.43))
 box(jet,stripe,Z,v(1.48,.5,13))
 bolt=node(self)
 var last=Z
 for j in 35:
  var next=last+v(rr(-9.,9.),6,rr(-5.,5.))
  rod(bolt,lit("d1e5ff",23),last,next,.847)
  last=next
# sky picture, its brightness, sun strength, fog density, tint and exposure for every weather and time
var exposure=1.
var wet_sent=-1.
var wet_count=0
func climate():
 var golden=tod in [1,2]
 var night=tod==3
 var over=weather in [2,3,4,5,6]
 var pick=1 if over else (2 if golden else (0 if weather!=0 else 3))
 skylight.set_shader_parameter("pano",sky_maps[pick])
 for p in panes+[glass]:p.set_shader_parameter("horizon",sky_maps[pick])
 var sun_u=[.595,.468,.607,.600][pick]
 var gain=[1.32,1.0,1.30,2.05][pick]
 var power=[1.,1.,.80,.62,.60,.34,.95,1.][weather]
 light_amount=gain*power*(.045 if night else 1.)
 if golden and over:light_amount*=.6
 var hue=Color(.55,.72,1.) if night else (Color(1.,.91,.82) if golden and over else Color(1,1,1))
 for p in panes+[glass]:p.set_shader_parameter("light",light_amount)
 skylight.set_shader_parameter("tint",Vector3(hue.r,hue.g,hue.b))
 skylight.set_shader_parameter("strength",light_amount)
 skylight.set_shader_parameter("glow",0. if over or night else (.9 if golden else .5))
 azimuth=[-1.28,2.66,3.62,1.2][tod]
 var high=[.76,.15,.12,.62][tod]
 sun.rotation=v(-high,azimuth,0)
 # rotation.y=0 shines towards -Z, the picture is turned so that its sun meets the light
 var d=sun.basis.z
 skylight.set_shader_parameter("turn",sun_u-atan2(d.x,-d.z)/TAU)
 for p in panes+[glass]:p.set_shader_parameter("turn",sun_u-atan2(d.x,-d.z)/TAU)
 skylight.set_shader_parameter("sun",d)
 RenderingServer.global_shader_parameter_set("sun_dir",d)
 skylight.set_shader_parameter("stars",1. if night and not over else 0.)
 sun.light_color=Color(.62,.76,1.) if night else (Color(1.,.70,.42) if golden and not over else Color(1.,.86,.72) if golden else Color(1.,.945,.86))
 sun.light_energy=(.17 if night else (5.2 if golden else 4.3))*[1.,.86,.13,.05,.08,.03,.12,.95][weather]
 sun.light_angular_distance=.5 if not over else 6.
 sun.shadow_enabled=not (weather in [2,3,4,5]) and not (night and over)
 fogthick=[.00010,.00013,.00030,.0125,.00095,.0016,.0021,.00030][weather]*(1.6 if golden else 1.)
 env.fog_density=fogthick
 env.fog_sky_affect=[0.,.04,.35,.97,.6,.75,.8,.25][weather]
 var haze=Color(.60,.70,.82) if not golden else Color(.98,.74,.52)
 if over:haze=Color(.70,.75,.80) if not golden else Color(.80,.745,.70)
 env.fog_light_color=haze
 env.fog_light_energy=light_amount*(.80 if not over else .92)
 env.fog_sun_scatter=.16 if golden else .06
 env.ambient_light_source=Environment.AMBIENT_SOURCE_SKY
 env.ambient_light_sky_contribution=.72
 env.ambient_light_color=Color(.62,.6,.56)*light_amount*.62
 env.volumetric_fog_enabled=weather in [3,7] or golden and not over
 env.volumetric_fog_density=[.0016,.0016,.002,.012,.003,.003,.003,.0022][weather]
 env.volumetric_fog_albedo=Color(.95,.95,.96)
 env.volumetric_fog_length=150.
 env.volumetric_fog_anisotropy=.62
 env.volumetric_fog_ambient_inject=.35
 env.volumetric_fog_sky_affect=0.
 exposure=[.92,.95,1.18,1.08,1.42,1.75,1.0,1.0][weather]*[1.,1.05,1.05,2.6][tod]
 cabin_light=light_amount*(1. if not night else 1.1)
 cabin_sun=[.35,.3,0.,0.,0.,0.,0.,.5][weather]*(0. if night else (2.2 if tod==1 or tod==2 else 1.))
 fill_tone=Color(1.,.78,.58) if golden else (Color(.6,.72,1.) if night else Color(.93,.97,1.))
 sync_mirrors()
 season_snow=.8 if weather==6 else 0.
 snow_roofs(weather==6)
 for m in seasonal:
  m.set_shader_parameter("snow",.8 if weather==6 else 0.)
 lake.set_shader_parameter("rain",1. if weather in [4,5] else 0.)
 lake.set_shader_parameter("wind",[.8,.9,1.,.4,1.1,1.7,1.,.55][weather])
func climate_tick(dt):
 var rain=weather in [4,5]
 wet=move_toward(wet,1. if rain else 0.,dt*(.132 if rain else .026))
 if absf(wet-wet_sent)>.004 or seasonal.size()!=wet_count:
  wet_sent=wet
  season_water=wet
  wet_count=seasonal.size()
  for m in seasonal:m.set_shader_parameter("water",wet)
 lights=beam or tod==3 or weather in [3,4,5,6] or tube(s+16.) or tube(s)
 tunnel=move_toward(tunnel,1. if tube(s) else 0.,dt*1.38)
 env.tonemap_exposure=lerpf(exposure,maxf(exposure,2.1),tunnel)
 pavement.set_shader_parameter("from_trailer",semi.transform.affine_inverse())
 pavement.set_shader_parameter("from_truck",tr.transform.affine_inverse())
 pavement.set_shader_parameter("beam",(1.38 if tod==3 else .47) if lights else 0.)
 env.ambient_light_energy=1.9-1.78*tunnel
 mirror_env.ambient_light_energy=env.ambient_light_energy
 mirror_env.fog_density=env.fog_density
 env.fog_density=lerpf(fogthick,.0004,tunnel)
 for m in auto_mats.values():m.set_shader_parameter("lamps",1. if lights else 0.)
 precip.position=eye.global_position+v(0,9,0)-eye.global_basis.z*14.*v(1,0,1)
 flakes.position=eye.global_position+v(0,7,0)-eye.global_basis.z*16.*v(1,0,1)-UP*0.+frame(s)*v(0,0,-speed*1.2)
 for m in fog_lit:m.set_shader_parameter("light",light_amount*(1.5 if tod!=3 else 1.6))
 precip.emitting=rain and tunnel<.48
 precip.amount_ratio=1. if weather==5 else .29
 flakes.emitting=weather==6 and tunnel<.48
 var phase=fmod(clock+1.24,7.53)
 var flash=weather==5 and (phase<.134 or (phase>.215 and phase<.348))
 if flash and not bolt.visible:
  bolt.position=at(s+192,41,-14)
  if phase<.134:audio.fx("thunder",-10.)
 bolt.visible=flash
 skylight.set_shader_parameter("strength",light_amount*2.6 if flash else light_amount)
 skylight.set_shader_parameter("offset",.00041*clock)
 env.background_energy_multiplier=1.5 if flash else 1.
 bird.position=at(s+112,sin(clock*.145)*112,36.+4.*cos(clock*.59))
 jet.position=at(s+890,cos(clock*.047)*760,391.)
func sync_mirrors():
 mirror_env=env_copy()
 for m in mirrors:m[0].environment=mirror_env
func env_copy():
 var e=env.duplicate()
 e.tonemap_mode=Environment.TONE_MAPPER_LINEAR
 e.tonemap_exposure=1.
 e.ssao_enabled=false
 e.ssr_enabled=false
 e.glow_enabled=false
 e.adjustment_enabled=false
 e.volumetric_fog_enabled=false
 return e
var pond
var pond_off=false
var pond_eye
func pond_init():
 # mirrored camera under the road plane: wet asphalt keeps reflections outside the frame too
 pond=SubViewport.new()
 pond.use_hdr_2d=true
 pond.world_3d=get_world_3d()
 pond.positional_shadow_atlas_size=0
 pond.mesh_lod_threshold=4.
 add_child(pond)
 pond_eye=Camera3D.new()
 pond.add_child(pond_eye)
 pond_eye.make_current()
 pond_eye.cull_mask=3
 pond_eye.near=.3
 pond_eye.far=7000.
 for m in [pavement,grass]:m.set_shader_parameter("pond",pond.get_texture())
func pond_tick():
 var on=wet>.04 and not menu_open() and not pond_off
 pond.render_target_update_mode=SubViewport.UPDATE_ALWAYS if on else SubViewport.UPDATE_DISABLED
 for m in [pavement,grass]:m.set_shader_parameter("pond_on",1. if on else 0.)
 if not on:return
 var size=get_viewport().get_visible_rect().size
 var res=Vector2i(get_tree().root.size*(.5 if get("quality")==2 else .42))
 if pond.size!=res:pond.size=res
 var up=frame(s).y
 var o=tr.position
 var e=eye.global_transform
 var f=func(p):return p-up*2.*up.dot(p)
 var b=Basis(-f.call(e.basis.x),f.call(e.basis.y),f.call(e.basis.z))
 pond_eye.global_transform=Transform3D(b,o+f.call(e.origin-o))
 pond_eye.fov=eye.fov
 pond_eye.environment=mirror_env
func menu_open():return false
