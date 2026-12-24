extends Node
var sim
var stems={}
var filter
var echo
var hall
var tock=false
var smooth_cut=2300.
var prevgear=0
var prevbrake=false
var sweep=0
func _ready():
 AudioServer.add_bus()
 var idx=AudioServer.bus_count-1
 AudioServer.set_bus_name(idx,"Cab")
 filter=AudioEffectLowPassFilter.new()
 AudioServer.add_bus_effect(idx,filter)
 echo=AudioEffectDelay.new()
 echo.tap1_delay_ms=162
 echo.tap2_delay_ms=340
 AudioServer.add_bus_effect(idx,echo)
 hall=AudioEffectReverb.new()
 hall.room_size=.86
 hall.damping=.28
 hall.spread=1.
 hall.predelay_msec=38.
 hall.predelay_feedback=.12
 hall.wet=0.
 AudioServer.add_bus_effect(idx,hall)
 var guard=AudioEffectHardLimiter.new()
 guard.ceiling_db=-1.
 AudioServer.add_bus_effect(idx,guard)
 for sound in ["idle","load","turbo","road","wind","rain","horn","scrape","start","end","brake","gear","wiper","crash","thunder","tick"]:
  var p=AudioStreamPlayer.new()
  add_child(p)
  p.stream=load("res://audio/"+sound+".wav")
  p.bus="Cab"
  p.volume_db=-65
  stems[sound]=p
  if sound in ["idle","load","turbo","road","wind","rain","horn","scrape"]:
   p.stream.loop_mode=AudioStreamWAV.LOOP_FORWARD
   p.stream.loop_end=int(p.stream.get_length()*p.stream.mix_rate)
   if DisplayServer.get_name()!="headless":p.play()
func fx(name,db=-12.):
 if DisplayServer.get_name()=="headless":return
 var p=stems[name]
 p.volume_db=db
 p.play()
func tick():
 var x=sim
 var cab=x.mode==0
 var moving=abs(x.speed)
 smooth_cut=lerpf(smooth_cut,2100. if cab else 15000.,.12)
 filter.cutoff_hz=smooth_cut
 echo.tap1_level_db=-64.+x.tunnel*36.
 echo.tap2_level_db=-64.+x.tunnel*31.
 hall.wet=x.tunnel*.15
 var dist=x.eye.global_position.distance_to(x.tr.position)
 var d=-clampf(dist*.20,0.,30.) if not cab else -5.
 var engine=x.engine and x.crashed<0
 var pitch=maxf(.45,x.rpm/800.)
 var load_=clampf(x.throttle,0.,1.)
 stems.idle.pitch_scale=pitch
 stems.load.pitch_scale=pitch
 stems.idle.volume_db=(-13.+d-load_*5.) if engine else -70.
 stems.load.volume_db=(-34.+load_*23.+d) if engine else -70.
 stems.turbo.pitch_scale=.35+x.rpm/1700.*(.75+.35*load_)
 stems.turbo.volume_db=(-52.+load_*20.+d) if engine else -75.
 stems.road.volume_db=-66.+minf(45.,moving*2.9)+d*.8+x.wet*4.
 stems.road.pitch_scale=clampf(.7+moving*.018,.7,1.35)
 stems.wind.volume_db=-72.+minf(44.,moving*1.75)+(0. if cab else 4.)+d*.5
 stems.rain.volume_db=((-14. if x.weather==5 else -23.)+(0. if cab else -7.)-40*x.tunnel) if x.weather in [4,5] else -74.
 stems.scrape.volume_db=-12.+d if x.scrape>.1 or x.crashed>=0 and x.hit_kind==3 and x.body_vel.length()>2. else -75.
 var on=x.blinker!=0 and fmod(x.clock,.78)<.39
 if on!=tock:
  tock=on
  if cab and x.blinker!=0:fx("tick",-24. if on else -28.)
 stems.horn.volume_db=-9 if x.down(KEY_H) else -78
 if x.gear!=prevgear and engine and moving>2:fx("gear",-17)
 if prevbrake and not x.braking:fx("brake",-17)
 if int(x.wiping/PI)>sweep and cab:fx("wiper",-27)
 sweep=int(x.wiping/PI)
 prevgear=x.gear
 prevbrake=x.braking
