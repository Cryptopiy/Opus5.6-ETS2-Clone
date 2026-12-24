extends Node3D
const G=preload("res://geo.gd")
var rain
var snow
var arc
func shower(flakes):
 var n=GPUParticles3D.new()
 add_child(n)
 n.amount=7500 if flakes else 14600
 n.lifetime=3.1 if flakes else .89
 n.preprocess=1.2
 n.visibility_aabb=AABB(Vector3(-29,-26,-29),Vector3(58,54,58))
 n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 var mat=ParticleProcessMaterial.new()
 mat.emission_shape=ParticleProcessMaterial.EMISSION_SHAPE_BOX
 mat.emission_box_extents=Vector3(16,3.,22)
 mat.direction=Vector3(.142,-1.,-.052)
 mat.spread=12. if flakes else 4.
 mat.initial_velocity_min=4. if flakes else 21.
 mat.initial_velocity_max=6. if flakes else 26.
 mat.gravity=Vector3(.3,-.6,0)
 mat.scale_min=.51
 mat.scale_max=1.36
 n.process_material=mat
 var m=G.shader("precipitation",{"snow":flakes})
 var q=QuadMesh.new()
 q.size=Vector2(.048,.048) if flakes else Vector2(.009,.226)
 q.material=m
 n.draw_pass_1=q
 return n
func setup():
 rain=shower(false)
 snow=shower(true)
 var g=G.new()
 var p=Vector3(0,0,0)
 for i in 37:
  var q=p+Vector3(randf_range(-4.,5.),6.,0.)
  g.beam(p,q,.454,"ffffff","led")
  if i%4==0:g.beam(q,p+Vector3(16.,-21.,0.),.18,"faffff","led")
  p=q
 arc=g.done(self)
func update(st):
 var rate=0. if st.photo else ([1.,.5,.2][st.cfg.slow] if not st.menu else 1.)
 for particle in [rain,snow]:
  var mat=particle.draw_pass_1.material
  mat.set_shader_parameter("proximity",2.5 if st.camera==0 and not st.menu else .86)
  mat.set_shader_parameter("brightness",1.-st.sky.night*.974)
 rain.speed_scale=rate
 snow.speed_scale=rate
 var p=st.cam.global_position
 var active=not st.sky.inside
 rain.emitting=st.sky.rain>0. and active
 rain.visible=rain.emitting
 rain.amount_ratio=max(.02,st.sky.rain)
 snow.emitting=st.sky.snow>0. and active
 snow.visible=snow.emitting
 rain.global_position=p+Vector3(0,10,-8)
 snow.global_position=p+Vector3(0,7,-9)
 arc.visible=st.sky.flash>.39
 arc.global_position=p+Vector3(80.,-9.,-365.)

