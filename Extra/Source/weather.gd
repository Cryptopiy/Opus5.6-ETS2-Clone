extends Node3D
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
var env=Environment.new()
var sun=DirectionalLight3D.new()
var sky
var wet=0.
var rain=0.
var snow=0.
var dark=0.
var time=0.
var grey=0.
var night=0.
var fog=0.
var dawn=0.
var weather=0
var world
var timer=0.
var flash=0.
var inside=false
func setup(w):
 world=w
 var we=WorldEnvironment.new()
 add_child(we)
 we.environment=env
 env.background_mode=Environment.BG_SKY
 env.sky=Sky.new()
 sky=G.shader("sky",{"suntex":load("res://data/sky1.hdr"),"clouds":load("res://data/sky2.hdr"),"dawn":load("res://data/sky3.hdr")})
 env.sky.sky_material=sky
 env.sky.radiance_size=Sky.RADIANCE_SIZE_256
 env.sky.process_mode=Sky.PROCESS_MODE_INCREMENTAL
 env.tonemap_mode=Environment.TONE_MAPPER_AGX
 env.ambient_light_source=Environment.AMBIENT_SOURCE_SKY
 env.ambient_light_sky_contribution=.92
 env.reflected_light_source=Environment.REFLECTION_SOURCE_SKY
 env.volumetric_fog_enabled=true
 env.volumetric_fog_length=166.
 env.volumetric_fog_density=.00037
 env.volumetric_fog_sky_affect=.026
 env.volumetric_fog_anisotropy=.53
 env.volumetric_fog_temporal_reprojection_amount=.75
 env.fog_enabled=true
 env.fog_sky_affect=.07
 env.fog_sun_scatter=.21
 env.ssao_enabled=true
 env.ssao_radius=1.1
 env.ssao_intensity=2.2
 env.ssao_power=1.5
 env.ssao_light_affect=.08
 env.ssil_enabled=true
 env.ssil_radius=4.
 env.ssil_intensity=.8
 env.glow_enabled=true
 env.glow_intensity=.59
 env.glow_bloom=.035
 env.glow_hdr_threshold=1.65
 env.adjustment_enabled=true
 env.adjustment_contrast=1.17
 env.adjustment_saturation=1.22
 env.fog_aerial_perspective=.35
 add_child(sun)
 sun.shadow_enabled=true
 sun.directional_shadow_max_distance=164.
 sun.directional_shadow_blend_splits=true
 sun.shadow_bias=.046
 sun.shadow_normal_bias=.85
 sun.light_angular_distance=.55
 set_sky(0,0)
func set_sky(w,t,instant=true):
 weather=w
 time=t
 rain=[0.,0.,0.,0.,.39,1.,0.,0.][w]
 grey=[.02,.37,.91,.93,.97,1.,.865,.16][w]
 fog=[0.,.04,.17,1.,.4,.62,.48,.28][w]
 snow=float(w==6)
 dawn=float(w==7 or t==1)
 night=float(t==2)
 sky.set_shader_parameter("grey",grey)
 sky.set_shader_parameter("dusk",dawn)
 sky.set_shader_parameter("night",night)
 sky.set_shader_parameter("mist",fog*.65)
 sun.rotation_degrees=Vector3(-42.+dawn*34.+grey*5.,-137.-dawn*23.,0)
 sky.set_shader_parameter("sun",sun.basis.z)
 sun.light_color=Color("fff3db").lerp(Color("ffb365"),dawn).lerp(Color("c3d6fd"),night)
 sun.shadow_enabled=grey<.85 and night<.5
 if instant:wet=1. if rain or w==7 else 0.
 env.ssr_enabled=bool(rain or wet or w==7)
 env.ssr_max_steps=56
func tick(dt,s):
 timer+=dt
 if fmod(timer,.35)<dt:sky.set_shader_parameter("scroll",timer*.00032)
 var depth=R.tunnel(s)
 inside=depth>0.
 dark=move_toward(dark,clamp(depth/17.,0.,1.),dt*1.03)
 flash=0.
 if weather==5:
  var f=fmod(timer,8.5)
  flash=max(0.,max(1.-abs(f-2.)*9.,1.4-abs(f-2.27)*14.))
 if rain:wet=min(1.,wet+dt*.064)
 else:wet=max(0.,wet-dt*.017)
 world.glow=lerp(lerp(.15+.4*grey,1.2,dawn),2.,night)
 world.climate(wet,snow,1.+rain)
 var gain=(1.-night*.96)*(1.-dark*.945)
 sky.set_shader_parameter("intensity",(1.-dark*.16)*(1.-rain*.12)+flash)
 sky.set_shader_parameter("storm",rain)
 sun.light_energy=(3.05-1.09*dawn)*(1.-.94*grey)*(1.-night*.96)*(1.-.09*dark)+flash*6.
 env.ambient_light_color=Color("c4d7ed").lerp(Color("dde4ed"),grey).lerp(Color("efe1d9"),dawn).lerp(Color("849dd6"),night)
 env.ambient_light_energy=(1.05+grey*.25-.10*dawn)*(1.-dark*.80)+.25*night+flash*.3
 env.volumetric_fog_density=(.00012+.00030*rain+.0012*fog+.00044*dawn+.00023*night)*(1.-dark*.77)
 env.fog_density=(.00016+.00062*fog+.0142*pow(fog,9.))*(1.-dark*.84)
 env.fog_light_color=Color("bccfdd").lerp(Color("ffe7c0"),dawn).lerp(Color("d4d7d9"),grey)
 env.fog_light_energy=(1.-night*.96)*(1.-.29*dark)*(.65-.41*rain)+.023
 var air=env.fog_light_color.srgb_to_linear()
 world.far.param("air_color",Vector3(air.r,air.g,air.b)*env.fog_light_energy)
 world.far.param("blue",Vector3(.20,.31,.47)*(1.-grey*.35)*(1.-dawn*.4)*(1.-night*.97)*(1.-.45*rain))
 var hz=(.000055+.00006*grey+.00010*dawn+.00010*fog*fog+.012*pow(fog,16.))*(1.-dark*.84)
 world.far.param("haze",hz)
 world.far.param("grey",grey)
 var veil=Vector3(air.r,air.g,air.b)*env.fog_light_energy*(1.06+.52*rain)
 world.far.param("veil",veil)
 world.water.set_shader_parameter("air_color",Vector3(air.r,air.g,air.b)*env.fog_light_energy)
 world.seabed.set_shader_parameter("air_color",Vector3(air.r,air.g,air.b)*env.fog_light_energy)
 world.water.set_shader_parameter("haze",hz)
 world.water.set_shader_parameter("grey",grey)
 world.far.param("cloud",lerp(9000.,520.,smoothstep(.55,.95,grey)))
 world.road.set_shader_parameter("rain",rain)
 env.tonemap_exposure=(1.06-.06*dawn+.42*grey-.10*rain)*(1.+.42*dark)*(1.+.95*night)*(1.-.40*snow*night)
 env.background_energy_multiplier=1.
 env.adjustment_contrast=1.17+.07*rain*(1.-night)*(1.-dark)
 for l in get_tree().get_nodes_in_group("street"):l.visible=night>0 or dawn>0 or rain>.5


func look_env(evening=false):
 # окружение для стенда моделей
 env.background_mode=Environment.BG_SKY
 env.sky=Sky.new()
 var m=G.shader("sky",{"suntex":load("res://data/sky1.hdr"),"clouds":load("res://data/sky2.hdr"),"dawn":load("res://data/sky3.hdr"),"dusk":float(evening),"intensity":1.,"sun":Vector3(.5,.6,.6)})
 env.sky.sky_material=m
 env.tonemap_mode=Environment.TONE_MAPPER_AGX
 env.ambient_light_source=Environment.AMBIENT_SOURCE_SKY
 env.reflected_light_source=Environment.REFLECTION_SOURCE_SKY
 env.ssao_enabled=true
 env.ssao_radius=1.1
 env.ssao_intensity=2.2
 env.adjustment_enabled=true
 env.adjustment_contrast=1.17
 env.adjustment_saturation=1.22
 env.tonemap_exposure=1.06
 return env
