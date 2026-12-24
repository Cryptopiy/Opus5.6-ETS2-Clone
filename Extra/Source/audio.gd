extends Node
var tracks={}
var echo=AudioEffectReverb.new()
var wall=AudioEffectLowPassFilter.new()
var was_on=false
var gear=0
var brake=false
var stroke=false
var spark=false
var idx=0
var mute=false
func setup():
 AudioServer.add_bus()
 idx=AudioServer.bus_count-1
 AudioServer.set_bus_name(idx,"Nordspur")
 AudioServer.add_bus_effect(idx,wall)
 AudioServer.add_bus_effect(idx,echo)
 echo.room_size=.82
 echo.damping=.36
 echo.predelay_msec=95.
 echo.wet=0.
 AudioServer.add_bus_effect(idx,AudioEffectLimiter.new())
 for name in ["diesel0","diesel1","air","rain","turbo","horn","scrape","skid","pass","roar","shift","brake","on","off","wiper","impact","thunder"]:
  var p=AudioStreamPlayer.new()
  p.stream=load("res://sound/"+{"pass":"air","roar":"diesel1"}.get(name,name)+".wav").duplicate()
  p.bus="Nordspur"
  add_child(p)
  tracks[name]=p
  if tracks.size()<=10:
   p.stream.loop_mode=AudioStreamWAV.LOOP_FORWARD
   p.stream.loop_end=p.stream.get_length()*p.stream.mix_rate
   p.volume_db=-65
   p.play()
  else:p.volume_db={"impact":-1.,"thunder":-7.,"brake":-9.}.get(name,-11.)
func fx(name):
 tracks[name].play()
func mix_stem(name,level,pitch=1.):
 var p=tracks[name]
 p.volume_db=lerp(p.volume_db,linear_to_db(max(.0003,level)),.29)
 p.pitch_scale=pitch
func update(st,internal,paused):
 var on=st.engine and st.hit<0
 var speed=abs(st.speed)
 var load=st.throttle
 AudioServer.set_bus_mute(idx,mute)
 var far=0. if internal or st.camera<5 else -20.*log(max(1.,st.cam.global_position.distance_to(st.car.rig.global_position)/15.))/log(10.)
 AudioServer.set_bus_volume_db(idx,-24. if paused else (-6.5 if internal else -3.+max(-34.,far)))
 # в момент удара звук слышен и в кабине целиком, потом снова глухо
 var bang=tracks.impact.playing and tracks.impact.get_playback_position()<1.6
 wall.cutoff_hz=lerp(wall.cutoff_hz,(7200. if bang else 2090.) if internal else 16350.,.23)
 echo.wet=lerp(echo.wet,.36 if st.sky.inside else .017,.12)
 if was_on!=on:fx("on" if on else "off")
 if gear!=st.gear and was_on and speed>2.:fx("shift")
 if brake and not st.brake:fx("brake")
 if stroke and st.cab.wipe_pos<PI:fx("wiper")
 if st.sky.flash>.18 and not spark:fx("thunder")
 spark=st.sky.flash>.18
 stroke=st.cab.wipe_pos>=PI
 was_on=on
 gear=st.gear
 brake=st.brake
 var pitch=clamp(st.rpm/720.,.76,3.1)
 mix_stem("diesel0",(.39-.28*load) if on else 0.,pitch)
 mix_stem("diesel1",(.08+.45*load) if on else 0.,pitch*.996)
 mix_stem("air",min(.37,speed*.012),.7+speed*.021)
 mix_stem("turbo",load*.106 if on and speed>1. else 0.,pitch*.52+.38)
 mix_stem("rain",st.sky.rain*(.018 if st.sky.inside else .39))
 mix_stem("horn",.56 if st.horn else 0.)
 mix_stem("scrape",clamp(st.crash.scrape*.09,0.,.62) if not paused else 0.,.86+speed*.008)
 mix_stem("skid",st.skid*.40*clamp(speed*.08,0.,1.),.8+st.skid*.25)
 # встречные и обгоняющие машины
 mix_stem("pass",clamp(st.traffic.whoosh.x,0.,.6),st.traffic.whoosh.y)
 mix_stem("roar",clamp(st.traffic.whoosh.x*.6,0.,.4)*st.traffic.heavy,1.1+st.traffic.whoosh.y*.3)

