extends "res://climate.gd"
var flow=[]
var wall
var debris=[]
var wheel_angle=0.
var prev_speed=0.
var last_clock=0.
var free_speed=14.
var orbit=0.
var tripod
var brakehold=0.
var location=0
var arrival=""
var job_count=0
var menu=true
var acceleration=0.
var gap=999.
var req_wheel=0.
var time_shift=0.
var free_angle=Vector2()
var impact_speed=0.
var marker
var slip=0.
var scrape=0.
var dented=false
var sway=Z # cab pitch, cab roll on top of the chassis
var sway_v=Z
# sprung bodies: heave, pitch, roll. Every wheel keeps its own contact height
class Body:
 var x=Vector3.ZERO
 var u=Vector3.ZERO
 var spots=[]   # x, z of the wheels
 var h=[]
 var hv=[]
 var mid=0.
 var stiff=0.
 var damp=0.
 var ix=.75
 var iz=3.2
 func _init(list,k,c,ix_,iz_):
  spots=list;stiff=k;damp=c;ix=ix_;iz=iz_
  for p in list:mid+=p.y/list.size();h.append(0.);hv.append(0.)
 func step(dt,push,lean):
  var n=spots.size()
  var f=-x.x*0.
  var a=Vector3(0,push,lean)
  for i in n:
   var p=spots[i]
   var arm=p.y-mid
   var y=x.x-x.y*arm+x.z*p.x
   var vy=u.x-u.y*arm+u.z*p.x
   var force=((h[i]-y)*stiff+(hv[i]-vy)*damp)/n
   a.x+=force
   a.y-=force*arm/iz
   a.z+=force*p.x/ix
  u+=a*dt
  x+=u*dt
var body_t=Body.new([Vector2(-1.04,0.),Vector2(1.04,0.),Vector2(-1.02,3.64),Vector2(1.02,3.64)],150.,15.,.95,3.3)
var body_s=Body.new([Vector2(-1.02,8.14),Vector2(1.02,8.14),Vector2(-1.02,9.469),Vector2(1.02,9.469),Vector2(-1.02,10.804),Vector2(1.02,10.804)],110.,9.,1.1,14.)
var thump=0.
func bump(q,x):
 # road profile in metres: long waves, coarse grain, patches, bridge joints, gravel verge
 var t=reg(q)
 var worn=[.9,.55,1.35,1.1,1.05][t]
 var y=noise.get_noise_2d(q*38.,x*60.)*.0065*worn+noise.get_noise_2d(q*170.,x*210.+90.)*.0030*worn
 var slab=fposmod(q,19.)
 if fposmod(floorf(q/19.)*.618+x*.13,1.)<.22:y+=.006*smoothstep(0.,.25,slab)*(1.-smoothstep(9.,9.25,slab))
 for joint in [880.,1260.,25100.,25800.]:
  var e=absf(q-joint)
  if e<.35:y-=.016*(1.-e/.35)
 if bridge(q):y+=.0035*signf(sin(q*.157))*float(absf(fposmod(q,40.)-20.)>19.8)
 if absf(x)>width(q)-.75:y+=noise.get_noise_2d(q*420.,x*300.)*.022
 return y
func contacts(b,z0,turn,side_off,dt):
 for i in b.spots.size():
  var p=b.spots[i]
  var y=bump(z0-p.y*cos(turn),side_off+p.x)
  b.hv[i]=clampf((y-b.h[i])/maxf(dt,.004),-1.6,1.6)
  thump=maxf(thump*.96,absf(b.hv[i])*float(absf(y-b.h[i])>.0045))
  b.h[i]=y
func suspension(dt,yaw_rate):
 var lat=yaw_rate*speed
 var n=clampi(ceili(dt/.006),1,10)
 contacts(body_t,s,heading-yaw(s),off,dt)
 contacts(body_s,s-3.32,trailer_yaw-yaw(s),off,dt)
 for i in n:
  body_t.step(dt/n,acceleration*.085,lat*.11)
  body_s.step(dt/n,acceleration*.010,lat*.13)
  # the cab floats on its own bellows above the chassis
  var goal=v(acceleration*.0055,lat*.0085,0.)
  sway_v+=((goal-sway)*58.-sway_v*6.4)*dt/n+v(body_t.u.x*.05,body_t.u.z*.10,0.)*dt/n*20.
  sway+=sway_v*dt/n
 apply_springs()
func apply_springs():
 if shell==null:return
 var b=body_t.x
 var hull=Transform3D(Basis(RT,b.y)*Basis(v(0,0,1),b.z),v(0,b.x+b.y*body_t.mid,0))
 chassis_node.transform=hull
 var cab=Transform3D(Basis(RT,sway.x)*Basis(v(0,0,1),sway.y),v(0,sway.x*.4,0))
 shell.transform=hull*cab
 cockpit.transform=(hull*cab*Transform3D(Basis.IDENTITY,seat)) if shake else Transform3D(Basis.IDENTITY,seat)
 var t=body_s.x
 # front of the trailer rides on the fifth wheel of the tractor
 var pin=b.x-b.y*(3.32-body_t.mid)
 loadbed.transform=Transform3D(Basis(RT,(pin-t.x)*.09+t.y*.25)*Basis(v(0,0,1),t.z),v(0,pin,0))
 for i in 4:axles[i].position.y=.519+body_t.h[i]
 for i in 6:axles[4+i].position.y=.519+body_s.h[i]
func calm():
 for b in [body_t,body_s]:
  b.x=Z;b.u=Z
  for i in b.h.size():b.h[i]=bump(s-b.spots[i].y,off+b.spots[i].x);b.hv[i]=0.
 sway=Z;sway_v=Z
func moved(delta):
 # everything that does not follow the road by itself
 if tripod!=null:tripod.z+=delta
 eye.position.z+=delta
 if cam_probe_node()!=null:cam_probe_node().position.z+=delta
 tr.position.z+=delta
 semi.position.z+=delta
func cam_probe_node():return get("cam_probe")
var station=0
func down(k):return keys.get(k,false)
var haul_mats={}
func freight(i):
 # tractor and semitrailer follow the lane separately, so long vehicles bend in curves
 var g=node(self)
 var k=[1,0,2][i%3]
 var tone=["6b7176","1e3d66","a3a8aa","7c1c17","d7d9d8","274d3c"][i%6]
 var c=CABS[k]
 var saved=[enamel,enamel_plain,tint_glass,trailer_paint,tarp_side,front_bulb,stop_bulb]
 var cutter={"cut":true,"screen":c.screen,"light_a":c.a,"light_b":c.b}
 enamel=paintwork(tone,cutter)
 enamel_plain=paintwork(tone)
 tint_glass=custom("window_solid",{"dirt":tex("wet")}.merged(cutter))
 panes.append(tint_glass)
 trailer_paint=paintwork(["7d2a1d","2c5a68","8a8f92","9a6a22"][i%4],{"metal":0.,"gloss":.42,"rust":.8,"mud":1.2})
 tarp_side=tarp_side.duplicate()
 tarp_side.set_shader_parameter("base",Color(["c8c6bf","7c1d18","27496f","a7a9a6","3a5a49"][i%5]))
 tarp_side.set_shader_parameter("print",blank())
 seasonal.append_array([enamel,enamel_plain,trailer_paint,tarp_side])
 var a=node(g)
 mount_lite(a,"chassis")
 mount_lite(a,c.file)
 begin(a)
 soft(a,coal,v(0,2.05,-.7),v(2.2,.3,1.),.05)
 soft(a,mat("35363a",0.,.9),v(0,2.4,.66),v(2.2,1.6,.05),.02)
 seal()
 for j in sides:
  mount_lite(a,"wheel_front",v(j*1.04,.519,0),Basis(UP,0. if j>0 else PI))
  mount_lite(a,"wheel_drive",v(j*1.02,.519,3.64),Basis(UP,0. if j>0 else PI))
 var t=node(g)
 mount_lite(t,["curtain","box","curtain","tank"][i%4])
 for z in [8.14,9.469,10.804]:
  for j in sides:mount_lite(t,"wheel_front",v(j*1.02,.519,z),Basis(UP,0. if j>0 else PI))
 for q in [[tarp_side,"x"]]:pass
 enamel=saved[0];enamel_plain=saved[1];tint_glass=saved[2];trailer_paint=saved[3];tarp_side=saved[4]
 g.set_meta("semi",t)
 g.set_meta("cab",a)
 return g
var blank_map
func blank():
 if blank_map==null:blank_map=ImageTexture.create_from_image(Image.create(4,4,false,Image.FORMAT_RGBA8))
 return blank_map
func spawn_flow():
 for i in 48:
  var heavy=i%6==0
  var g=freight(i/6) if heavy else car(self,PAINTS[(i*7)%12],false,false,false,["saloon","estate","suv","hatch","van","saloon","estate","hatch","suv"][(i*5)%9])
  var spray=particles(g,false,true)
  spray.position=v(0,.3,9. if heavy else 2.0)
  flow.append({"obj":g,"dir":1 if i%2==0 else -1,"q":0.,"spray":spray,"x":0.,"v":17.,"outer":i%4<2 and not heavy,"heavy":heavy})
 marker=node(self)
 for j in sides:
  var m=lit("55d7aa",1.4)
  rod(marker,m,v(j*3.,0,0),v(j*3.,5.,0),.09)
  box(marker,m,v(j*2.7,4.87,0),v(.75,.151,.134))
 label(marker,"NORTH   /   RELAY",UP*5.45,.619)
func set_traffic():
 var count=[0,12,26,48][density]
 for i in flow.size():
  var item=flow[i]
  var step=(900. if region==1 else 1500.)/max(1,count/2)
  item.q=s+(45. if i%2==0 else 76.)+step*(i/2)
  if item.q>s+(550. if region==1 else 900.):item.q-=900. if region==1 else 1500.
  item.obj.visible=i<count and not crash
  if not item.obj.visible:item.spray.emitting=false
  item.v=17. if item.dir==1 else 19.
var oncoming=[]
func light_traffic():
 # the four nearest vehicles get real beams at night
 if oncoming.is_empty():
  for i in 4:
   var l=spot(self,Z,"fff0d8",260.,70)
   l.spot_angle=34.
   l.spot_attenuation=1.25
   l.light_projector=beam_mask()
   l.shadow_enabled=true
   l.visible=false
   oncoming.append(l)
 var list=[]
 if lights and (tod==3 or tunnel>.4):
  for item in flow:
   var ahead=item.q-s
   if item.obj.visible and ahead>-30. and ahead<190.:list.append([absf(ahead-20.),item])
  list.sort_custom(func(a,b):return a[0]<b[0])
 for i in 4:
  var on=i<list.size()
  oncoming[i].visible=on
  if on:
   var item=list[i][1]
   var turn=Basis(UP,0. if item.dir>0 else PI)
   var b=frame(item.q)*turn
   oncoming[i].transform=Transform3D(b,at(item.q,item.x)+b*v(0,.75,-2.45))
func traffic(dt):
 light_traffic()
 gap=999.
 for item in flow:
  if not item.obj.visible:continue
  var q=item.q
  var side=item.dir
  var w=motorway(q)
  var other=w*3.59 if item.outer else 0.
  var inc=ramp(8460.,8566.,q)*(1.-ramp(8653.,8720.,q))
  var x=side*(lane(q)+other*(1.-inc))
  var speed_want=18.9+w*(6.6 if not item.outer else 1.4)-(5.8 if reg(q) in [2,3] else 0.)
  if side==1 and s>q and s-q<83. and abs(x-off)<2.41:
   speed_want=min(speed_want,max(0.,speed+(s-q-34.)*.53))
   item.v=min(item.v,maxf(0.,speed+(s-q-26.)*.89))
  if item.has("knock"):speed_want=0.
  item.v=move_toward(item.v,speed_want,dt*4.8)
  if side==1:
   for next in flow:
    if next.dir!=side or not next.obj.visible:continue
    var spacing=next.q-q-(9. if next.heavy else 0.)
    if spacing>0 and spacing<18. and abs(x-next.x)<2.26:item.v=min(item.v,maxf(0.,next.v+(spacing-11.)*.74))
  q+=side*item.v*dt*cos(yaw(q))
  if q<s-(348. if region==1 else 608.):q+=900. if region==1 else 1500.
  if q>s+(554. if region==1 else 906.):q-=900. if region==1 else 1500.
  item.q=q
  item.x=x
  if item.has("knock"):
   var kn=item.knock
   kn[2]+=dt
   item.v=move_toward(item.v,0.,dt*6.)
   kn[0].x=move_toward(kn[0].x,0.,dt*2.2)
   item.x+=kn[0].x*dt
   item.slide=item.get("slide",0.)+kn[0].x*dt
   kn[1]=move_toward(kn[1],0.,dt*1.3)
   item.turn=item.get("turn",0.)+kn[1]*dt
   if kn[2]>14. or absf(q-s)>220.:
    item.erase("knock");item.slide=0.;item.turn=0.
  if item.heavy:
   item.obj.transform=Transform3D.IDENTITY
   var turn=Basis(UP,0 if side>0 else PI)
   item.obj.get_meta("cab").transform=Transform3D(frame(q)*turn,at(q,x))
   var hitch=at(q-side*3.32,x)
   var tail=at(q-side*11.6,x)
   item.obj.get_meta("semi").transform=Transform3D(Basis.looking_at(hitch-tail),hitch)
   item.spray.position=tail+UP*.3
  else:
   item.obj.transform=Transform3D(frame(q)*Basis(UP,(0. if side>0 else PI)+item.get("turn",0.)),at(q,x+item.get("slide",0.)))
   item.obj.get_meta("skin").set_instance_shader_parameter("brake",1. if item.v<item.get("last",0.)-.02 else 0.)
  item.last=item.v
  item.spray.emitting=wet>.34 and item.v>2.5 and abs(s-q)<89 and not tube(q)
  if side==1 and abs(off-x)<2.05 and q>s:gap=min(gap,q-s-(12. if item.heavy else 0.))
  if not crash and not pilot and not item.has("knock") and (absf(q-s)<3.9 and absf(x-off)<2.05 or item.heavy and side==1 and q-s>-2. and q-s<14. and absf(x-off)<2.2) and speed>3.:
   if not item.has("knock"):
    var rel=speed-item.v*side
    item.knock=[v(signf(x-off+.01)*clampf(rel*.22,.6,4.),0,0),signf(x-off+.01)*clampf(rel*.12,.2,2.2),0.]
    item.v=clampf(speed*.9,0.,30.)*float(side==1)
    speed*=clampf(1.-rel*(.05 if item.heavy else .016),.12,.96)
    sway_v.x-=rel*.03
    audio.fx("crash",-14.+minf(9.,rel*.5))
    if not item.heavy and rel>3. and not item.obj.has_meta("bent"):
     var skin=item.obj.get_meta("skin")
     var dir=v(0,0,-1 if side==1 else 1)
     var c=clampf(rel*rel/620.,.06,.75)
     var from=v(clampf((off-x)*side,-.8,.8),.7,2.35 if side==1 else -2.35)
     wear_shape(skin,shape_arrays(surfaces(skin.mesh),func(p):return car_offset(p,c,from,dir),true),true)
     skin.set_blend_shape_value(0,1.)
     skin.set_instance_shader_parameter("bent",1.)
     item.obj.set_meta("bent",true)
    arrival="Столкновение  ·  %d км/ч"%roundi(rel*3.6)
    if not dented and rel>4.:
     crush_dir=v(0,0,1)
     crush_at=clampf(x-off,-1.,1.)*.9
     hit_kind=0
     dent(cabmesh,clampf(rel*rel/1100.,.05,.42))
     cabmesh.set_blend_shape_value(0,1.)
     dented=true
func choose_view(n):
 mode=n
 zoom=1.
 cam_pitch=0.
 cam_yaw=0.
 orbit=-.77
 if mode==5:
  var q=s+41
  if fmod(q,50.)<7. or fmod(q,50.)>42.:q+=13.
  tripod=at(q,width(q)-.11,2.38)
 if mode==7:free_angle=Vector2(eye.rotation.y,eye.rotation.x)
func start_at(idx,roll_speed=0.):
 throttle=0.
 acceleration=0.
 brakehold=0.
 braking=false
 blinker=0
 location=idx
 s=float(locations[idx])
 region=reg(s)
 crash=idx==7
 crashed=-1.
 engine=true
 heading=yaw(s)
 trailer_yaw=yaw(s-6.)
 off=lane(s)
 steer=0.
 speed=roll_speed
 destination=-1.
 arrival=""
 if is_instance_valid(wall):wall.free()
 if is_instance_valid(wreck):wreck.free()
 bag=null;steam=null;sparks=null
 if forge.is_started():forge.wait_to_finish()
 forged_for=-1.
 lost=[false,false]
 crush=0.
 calm()
 stream(true)
 tr.position=at(s,lane(s))
 if crash:build_wall()
 set_traffic()
 place_rig()
 choose_view(mode)
func place_rig():
 var b=Basis.from_euler(v(pitch(s),heading,0.))
 tr.transform=Transform3D(b,at(s,off,.014))
 var hitch=tr.to_global(v(0,0,3.32))
 var f=Basis.from_euler(v(pitch(s-8),trailer_yaw,0))
 semi.transform=Transform3D(f,hitch)
const HITS=["Лоб в лоб","Смещение 40 %","Косой, 30°","Касательный, 14°"]
const HIT_SPEEDS=[30,60,90]
var hit_kind=0
var hit_speed=2
var wreck
var body_pos=Z
var body_vel=Z
var body_yaw=0.
var body_spin=0.
var crush=0.
var crush_goal=0.
var crush_at=0.
var crush_dir=v(0,0,1)
var pitch_off=0.
var pitch_rate=0.
var lift_semi=0.
var peak_g=0.
var bag
var steam
var sparks
var loose=[]
var wall_box=[]
func wall_frame():
 # position, turn and half size of the concrete block for every test
 var f=yaw(wall_s)
 match hit_kind:
  1:return [at(wall_s,off_wall()-2.05),f,v(1.75,1.7,1.4)]
  2:return [at(wall_s,off_wall()),f+deg_to_rad(30.),v(6.5,1.7,1.2)]
  3:return [at(wall_s+16.,off_wall()+.4),f+deg_to_rad(76.),v(22.,.9,.35)]
 return [at(wall_s,off_wall()),f,v(5.2,1.7,1.2)]
func off_wall():return lane(wall_s)
var wall_parts=[]
var wall_v=0.
func build_wall():
 var w=wall_frame()
 wall=node(self,w[0])
 wall.rotation.y=w[1]
 var h=w[2]
 wall_parts.clear()
 wall_v=0.
 var tall=h.y>1.2
 var rows=3 if tall else 2
 var n=maxi(1,roundi(h.x*2./(1.7 if tall else 2.4)))
 var hh=h.y*2./rows
 var ww=h.x*2./n
 for r in rows:
  for i in n:
   var part=node(wall,v(-h.x+ww*(i+.5),hh*(r+.5),0))
   soft(part,concrete,Z,v(ww-.02,hh-.02,h.z*2.),.045)
   if tall and r==1:
    box(part,hazard_mat,v(0,0,h.z+.004),v(ww-.04,.34,.012))
   wall_parts.append([part,v(ww,hh,h.z*2.),r,i])
 wall_box=w
 rehearse()
func rehearse():
 # everything the impact will need is built and shown once under the road, so the hit itself does not stall
 var g=node(wall,v(0,-7.,3.))
 for i in 5:
  var o=MeshInstance3D.new()
  o.mesh=rubble_piece(i)
  o.material_override=concrete_raw()
  g.add_child(o)
 for i in 3:
  var o=MeshInstance3D.new()
  o.mesh=BoxMesh.new()
  o.material_override=cardboard(i)
  g.add_child(o)
 for i in timber.size()+2:
  var o=MeshInstance3D.new()
  o.mesh=BoxMesh.new()
  o.material_override=(timber+[mat("aebfc4",0.,.05),enamel_plain])[i]
  g.add_child(o)
 for kind in ["dust","spark","steam"]:
  var p=burst(kind)
  g.add_child(p)
  p.emitting=true
 mount(g,"wheel_front")
func touching():
 var wn=Basis(UP,wall_box[1])*v(0,0,1)
 var wt=wn.cross(UP)
 for px in [-1.22,0.,1.22]:
  var rel=tr.position+Basis(UP,heading)*v(px,0,-1.55)-wall_box[0]
  if absf(rel.dot(wt))<wall_box[2].x and rel.dot(wn)<wall_box[2].z and rel.dot(wn)>-3.:return true
 return false
func surface_grip():return [.78,.78,.76,.70,.56,.46,.30,.62][weather]*lerpf(1.,.86,wet)
func crush_offset(p,c):
 # plastic folding of the cab skin: p in cab space, c is the crush depth in metres
 var n=crush_dir
 var lead=-1.55 if hit_kind!=3 or not crash else -1.45
 var side=clampf(crush_at,-1.2,1.2)
 var f=(p-v(side if hit_kind>=2 and crash else 0.,0,lead)).dot(n)
 if hit_kind>=2 and crash:f=maxf(0.,f)
 var reach=c*2.1+.35
 if f>reach:return Z
 var k=pow(1.-clampf(f/reach,0.,1.),1.35)
 var across=1.
 if absf(crush_at)>.05 and not(crash and hit_kind>=2):across=smoothstep(1.35,.15,absf(p.x-crush_at*1.15))
 var high=1.
 if p.y>2.1:high=lerpf(1.,.52,smoothstep(2.1,3.3,p.y))
 if p.y<.75:high=.9
 var fold=noise.get_noise_3d(p.x*150.,p.y*150.,p.z*90.)*.55+noise.get_noise_3d(p.x*420.,p.y*420.,p.z*260.)*.35
 var move=n*c*k*across*high*(1.+fold*.30)
 var buckle=c*.34*k*across
 move+=v(signf(p.x)*absf(fold)*buckle*.8+fold*buckle*.35,fold*buckle*.9+(.10*c*k if p.y>1.9 else -.05*c*k),fold*buckle*.4)
 return move
func trailer_offset(p,c):
 # the load bed buckles behind the headboard, side hits scrape one flank
 var z=p.z+1.5
 var o=Z
 var f=noise.get_noise_3d(p.x*130.,p.y*130.,p.z*70.)*.6+noise.get_noise_3d(p.x*360.,p.y*360.,p.z*210.)*.35
 var side=signf(crush_at) if crush_at!=0. else 1.
 if hit_kind==3:
  if p.x*side>.7 and p.y>.7:
   var k=smoothstep(.7,1.2,p.x*side)*smoothstep(.7,1.1,p.y)*(1.-smoothstep(2.0,3.1,p.y))
   o.x-=side*k*(.10+.16*absf(f))*clampf(c*4.,.3,1.)
  return o
 var reach=1.2+c*1.7
 if z<reach:
  var k=pow(1.-maxf(0.,z)/reach,1.4)
  if hit_kind in [1,2]:k*=smoothstep(-1.3,.7,p.x*side)
  o.z+=c*.30*k
  o.x+=signf(p.x)*c*.16*k*(.6+f)*smoothstep(.2,1.,absf(p.x))
  o.y+=c*.12*k*f*2.-c*.05*k*smoothstep(2.5,4.,p.y)
 # long wave through the side walls
 o.x+=sin(p.z*1.35+p.y*.7)*c*.028*smoothstep(.9,1.2,absf(p.x))*smoothstep(1.2,1.8,p.y)
 return o
func car_offset(p,c,from,dir):
 var f=(p-from).dot(dir)
 var side=(p-from-dir*f).length()
 var reach=c*2.+.35
 if f>reach or side>1.7:return Z
 var k=pow(1.-clampf(f/reach,0.,1.),1.3)*(1.-smoothstep(.7,1.7,side))
 var w=noise.get_noise_3d(p.x*260.,p.y*260.,p.z*260.)
 return dir*c*k*(1.+w*.5)+v(w,noise.get_noise_3d(p.z*300.,p.x*300.,5.),0)*c*.35*k
func shape_arrays(src,fn,rest=false):
 # pure arithmetic, safe in a worker thread
 var out=[]
 for i in src.size():
  var arr=src[i]
  var pts=arr[Mesh.ARRAY_VERTEX]
  var nrm=arr[Mesh.ARRAY_NORMAL]
  var p2=pts.duplicate();var n2=nrm.duplicate()
  for j in pts.size():
   var o=fn.call(pts[j])
   if o!=Z:
    p2[j]=pts[j]+o
    var w=minf(1.,o.length()*2.2)
    n2[j]=(nrm[j]+v(noise.get_noise_3d(pts[j].x*300.,pts[j].y*300.,7.),noise.get_noise_3d(pts[j].x*300.,pts[j].y*300.,99.),noise.get_noise_3d(pts[j].y*300.,pts[j].z*300.,55.))*1.5*w).normalized()
  var base_arr=[]
  base_arr.resize(Mesh.ARRAY_MAX)
  for k in [Mesh.ARRAY_VERTEX,Mesh.ARRAY_NORMAL,Mesh.ARRAY_TEX_UV,Mesh.ARRAY_TEX_UV2,Mesh.ARRAY_COLOR,Mesh.ARRAY_INDEX]:base_arr[k]=arr[k]
  if rest:
   var keep=PackedFloat32Array()
   keep.resize(pts.size()*3)
   for j in pts.size():
    keep[j*3]=pts[j].x;keep[j*3+1]=pts[j].y;keep[j*3+2]=pts[j].z
   base_arr[Mesh.ARRAY_CUSTOM0]=keep
  var shape_arr=[]
  shape_arr.resize(Mesh.ARRAY_MAX)
  shape_arr[Mesh.ARRAY_VERTEX]=p2
  shape_arr[Mesh.ARRAY_NORMAL]=n2
  out.append([base_arr,shape_arr])
 return out
func surfaces(mesh):
 var r=[]
 for i in mesh.get_surface_count():r.append(mesh.surface_get_arrays(i))
 return r
func wear_shape(mesh_node,list,rest=false):
 var out=ArrayMesh.new()
 out.add_blend_shape("crash")
 out.blend_shape_mode=Mesh.BLEND_SHAPE_MODE_NORMALIZED
 for q in list:out.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,q[0],[q[1]],{},(Mesh.ARRAY_CUSTOM_RGB_FLOAT<<Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT) if rest else 0)
 var keep=[]
 for i in mesh_node.mesh.get_surface_count():keep.append(mesh_node.get_surface_override_material(i))
 mesh_node.mesh=out
 for i in keep.size():mesh_node.set_surface_override_material(i,keep[i])
 mesh_node.set_blend_shape_value(0,0.)
func dent(mesh_node,c):wear_shape(mesh_node,shape_arrays(surfaces(mesh_node.mesh),func(p):return crush_offset(p,c)))
var forge=Thread.new()
var forged=[]
var forged_for=-1.
func aim(vel,turn):
 # contact geometry of the chosen test, returns the expected crush depth
 var local_n=(Basis(UP,wall_box[1])*v(0,0,1)).rotated(UP,-turn)
 crush_dir=v(local_n.x,0,local_n.z).normalized()
 crush_at=[0.,-.85,.0,0.][hit_kind]
 if hit_kind==2:crush_at=signf(-local_n.x)*1.05
 if hit_kind==3:crush_at=signf(-local_n.x)*1.2
 var vn=absf(vel.dot(Basis(UP,wall_box[1])*v(0,0,1)))
 var stiff=150. if hit_kind!=1 else 105.
 var goal=0.
 var vq=vn
 while vq>0.: # same law as in crash_tick
  goal+=vq*.002
  vq-=(stiff+vq*2.4)*.002
 return clampf(goal*(1. if hit_kind!=3 else 1.6),.05,1.95)
func prepare_forge():
 # bend the sheet metal in the background while the truck is still 60 m away
 if forge.is_started() or forged_for>0. or crashed>=0:return
 var goal=aim(Basis(UP,heading)*v(0,0,-maxf(speed,HIT_SPEEDS[hit_speed]/3.6)),heading)
 forged_for=goal
 var cab_src=surfaces(cabmesh.mesh)
 var bed_src=surfaces(semimesh.mesh)
 forge.start(func():return [shape_arrays(cab_src,func(p):return crush_offset(p,goal)),shape_arrays(bed_src,func(p):return trailer_offset(p,goal))])
func block(size,p,basis_=Basis.IDENTITY):
 var s0=StaticBody3D.new()
 var c=CollisionShape3D.new()
 var b=BoxShape3D.new()
 b.size=size
 c.shape=b
 s0.add_child(c)
 wreck.add_child(s0)
 s0.global_transform=Transform3D(basis_,p)
 return s0
func toss(mesh,m,xf,size,mass,vel,spin=6.):
 var r=RigidBody3D.new()
 r.mass=mass
 r.linear_damp=.12
 r.angular_damp=.4
 var pm=PhysicsMaterial.new()
 pm.friction=.75;pm.bounce=.16
 r.physics_material_override=pm
 var c=CollisionShape3D.new()
 var b=BoxShape3D.new()
 b.size=size
 c.shape=b
 r.add_child(c)
 var o
 if mesh is Node3D:
  o=mesh
  if o.get_parent():o.get_parent().remove_child(o)
  o.transform=Transform3D.IDENTITY
 else:
  o=MeshInstance3D.new()
  o.mesh=mesh
  o.material_override=m
 r.add_child(o)
 wreck.add_child(r)
 r.global_transform=xf
 r.linear_velocity=vel
 r.angular_velocity=v(rr(-1,1),rr(-1,1),rr(-1,1))*spin
 return r
func wreck_stage():
 if is_instance_valid(wreck):wreck.free()
 wreck=node(self)
 var f=frame(s+4.)
 block(v(70,1,120),at(s+10.,0,-.5),f)
 loose.clear()
func burst(kind):
 var p=GPUParticles3D.new()
 var m=ParticleProcessMaterial.new()
 var q=QuadMesh.new()
 if kind=="spark":
  p.amount=260;p.lifetime=.7;p.explosiveness=.1
  m.direction=v(0,.5,.8);m.spread=42.;m.initial_velocity_min=5.;m.initial_velocity_max=14.;m.gravity=v(0,-9.8,0)
  q.size=Vector2(.012,.13)
  q.material=lit("ffb347",14.).duplicate()
  q.material.billboard_mode=BaseMaterial3D.BILLBOARD_FIXED_Y
  m.particle_flag_align_y=true
 else:
  p.amount=90 if kind=="steam" else 70;p.lifetime=3.2 if kind=="steam" else 2.4
  p.explosiveness=0. if kind=="steam" else .95
  m.direction=v(0,1,0);m.spread=24. if kind=="steam" else 80.
  m.initial_velocity_min=.8;m.initial_velocity_max=2.4 if kind=="steam" else 5.
  m.damping_min=.6;m.damping_max=1.4
  m.gravity=v(.3,.9,.1) if kind=="steam" else v(0,.1,0)
  m.scale_min=.5;m.scale_max=1.2
  m.emission_shape=ParticleProcessMaterial.EMISSION_SHAPE_BOX
  m.emission_box_extents=v(.8,.2,.2) if kind=="steam" else v(1.4,.7,.4)
  var cv=Curve.new();cv.add_point(Vector2(0,.22));cv.add_point(Vector2(1,1.));var ct=CurveTexture.new();ct.curve=cv;m.scale_curve=ct
  var gr=Gradient.new();gr.colors=PackedColorArray([Color(1,1,1,0),Color(1,1,1,0)]);gr.add_point(.06,Color(1,1,1,.42));gr.add_point(.45,Color(1,1,1,.18));var gt=GradientTexture1D.new();gt.gradient=gr;m.color_ramp=gt
  q.size=O2*(2.0 if kind=="steam" else 2.8)
  q.material=custom("puff",{"noise":tex("wet"),"tint":Color(.86,.88,.9) if kind=="steam" else Color(.44,.41,.37),"light":cabin_light})
 p.process_material=m
 p.draw_pass_1=q
 p.cast_shadow=0
 p.visibility_aabb=AABB(v(-12,-4,-12),v(24,20,24))
 p.one_shot=kind=="dust"
 return p
func impact():
 pilot=false
 crashed=0.
 impact_speed=absf(speed)
 crush=0.
 pitch_off=0.;pitch_rate=0.;lift_semi=0.;peak_g=0.
 body_pos=tr.position
 body_yaw=heading
 body_vel=Basis(UP,heading)*v(0,0,-speed)
 body_spin=0.
 engine=false
 arrival="Удар  ·  %d км/ч  ·  %s"%[roundi(impact_speed*3.6),HITS[hit_kind]]
 audio.fx("crash",-1.+lerpf(-9.,0.,clampf(impact_speed/25.,0.,1.)))
 crush_goal=aim(body_vel,heading)
 if not forge.is_started():
  forged_for=-1.
  prepare_forge()
 forged=forge.wait_to_finish()
 wear_shape(cabmesh,forged[0])
 wear_shape(semimesh,forged[1])
 wreck_stage()
 var w=wall_box
 break_wall()
 shed_wheels()
 spill()
 var dust=burst("dust")
 wreck.add_child(dust)
 dust.global_position=tr.to_global(v(crush_at*.8,1.4,-1.6))
 dust.emitting=true
 sparks=burst("spark")
 tr.add_child(sparks)
 sparks.position=v(crush_at,1.,-1.5)
 sparks.emitting=true
 var fwd=body_vel
 # glass, trim and lamp fragments
 var hard=clampf(crush_goal/1.2,.08,1.)
 for i in int(24+110*hard):
  var kind=i%5
  var p=tr.to_global(v(clampf(crush_at+rr(-1.3,1.3),-1.25,1.25),rr(.5,2.9 if hard>.35 else 1.4),-1.62))
  var size=v(rr(.02,.09),rr(.008,.02),rr(.02,.10)) if kind<3 else v(rr(.06,.30),rr(.02,.05),rr(.05,.18))
  var bm=BoxMesh.new()
  bm.size=size
  toss(bm,[mat("aebfc4",0.,.05),mat("aebfc4",0.,.05),lamp_glow,coal,enamel_plain][kind],Transform3D(Basis.from_euler(v(rr(0,6),rr(0,6),rr(0,6))),p),size,.2,fwd*rr(-.25,.12)+v(rr(-5,5),rr(.5,6.),rr(-2,3.))*(.35+hard),14.)
 if hard>.3 and hit_kind!=3:
  for j in sides:
   if hit_kind==1 and j>0:continue
   if hit_kind==2 and j!=signf(crush_at):continue
   var m2=node(tr,v(j*1.46,2.6,-1.16))
   soft(m2,mat("191b1d",0.,.68,"grain",2.2),Z,v(.26,.62,.16),.05)
   var x=m2.global_transform
   toss(m2,null,x,v(.26,.62,.16),4.,fwd*.35+v(j*2.5,2.4,0),5.)
 if crush_goal>.45:
  var bump=node(tr,v(0,.55,-1.65))
  soft(bump,enamel_plain,Z,v(2.0,.34,.14),.05)
  var x=bump.global_transform.translated_local(v(crush_at*.4,0,.2))
  toss(bump,null,x,v(2.,.34,.16),22.,v(rr(-2,2),2.2,0)-fwd*.10,2.5)
 # load: straps hold up to about 40 km/h, then bundles slide, at speed the front one bursts
 if cargo==3 and impact_speed>10. and hit_kind!=3:
  deck_body=block(v(2.48,.3,13.4),semi.to_global(v(0,1.04,5.26)),semi.global_basis)
  board_body=block(v(2.46,1.5,.12),semi.to_global(v(0,1.94,-1.47)),semi.global_basis)
  for i in bundles.size():
   var b=bundles[i]
   var x=b.global_transform.translated_local(v(0,.68,0))
   if i==0 and impact_speed>19.:
    b.hide()
    for r in 6:
     for c in 8:
      var bm=BoxMesh.new()
      bm.size=v(.26,.19,3.8)
      loose.append(toss(bm,timber[(r+c)%3],b.global_transform.translated_local(v(-.96+c*.275,.16+r*.20,0)),bm.size,32.,fwd*rr(.94,1.02),.15))
   else:
    b.position=v(0,-.68,0)
    loose.append(toss(b,null,x,v(2.22,1.34,3.86),2400.,fwd*(1. if impact_speed>13. else .55),0.))
    b.transform=Transform3D(Basis.IDENTITY,v(0,-.68,0))
var wall_body
func break_wall():
 var gone={}
 # blocks around the contact point crack into chunks when the hit is hard enough
 var energy=impact_speed*impact_speed*absf(crush_dir.z)
 var hitp=tr.to_global(v(crush_at*.6,1.1,-1.6))
 var into=Basis(UP,wall_box[1])*v(0,0,-1)
 for q in wall_parts:
  var part=q[0];var size=q[1]
  var gap_=(part.global_position-hitp)
  gap_.y*=.8
  var r=gap_.length()
  var k=clampf(1.6-r/1.9,0.,1.)*clampf(energy/420.,0.,1.2)
  if k<.12:continue
  part.position+=v(rr(-.03,.03),0,-.16*k)
  part.rotation=v(rr(-.03,.03),rr(-.05,.05),rr(-.04,.04))*k
  if k>.62 and wall_box[2].y>1.2 or k>.95:
   part.hide()
   gone[q[3]]=maxi(gone.get(q[3],-1),q[2])
   var x=part.global_transform
   for i in 9:
    var cell=v((i%3-1)*size.x*.3,((i/3)-1)*size.y*.3,rr(-.2,.35)*size.z)
    var m=rr(.55,1.05)
    var d3=v(size.x*.36,size.y*.38,size.z*.45)*m
    var chunk=toss(rubble_mesh(),concrete_raw(),x*Transform3D(Basis.from_euler(v(rr(0,6),rr(0,6),rr(0,6))),cell),d3*.9,maxf(8.,d3.x*d3.y*d3.z*2300.),into*rr(.5,5.)*k+v(rr(-2,2),rr(.4,3.2),rr(-1,1.5)),3.)
    chunk.get_child(1).scale=d3
  for i in int(10*k):
   var s1=rr(.03,.14)
   var c=toss(rubble_mesh(),concrete_raw(),Transform3D(Basis.from_euler(v(rr(0,6),rr(0,6),0)),part.global_position-into*(size.z*.5+.15)+v(rr(-.7,.7),rr(-.4,.5),0)),O*s1,maxf(.3,s1*s1*s1*2300.),-into*rr(.5,5.)+v(rr(-3,3),rr(.5,5.),0),9.)
   c.get_child(1).scale=O*s1
 # nothing hangs in the air: blocks above a broken one come down
 for q in wall_parts:
  if q[0].visible and gone.has(q[3]) and q[2]>gone[q[3]]:
   var x=q[0].global_transform
   toss(q[0],null,x.translated(UP*.02),q[1]*.97,9000.,into*impact_speed*.12,.25)
 # collision follows the blocks that are still standing
 wall_body=node(wreck)
 for q in wall_parts:
  if q[0].visible and q[0].get_parent()==wall:
   var b=block(q[1],q[0].global_position,q[0].global_basis)
   b.reparent(wall_body)
var raw_concrete
func concrete_raw():
 if raw_concrete==null:raw_concrete=pbr("concrete_wall_008",1.1,"b9b5ac",1.,0.,1.6).duplicate()
 return raw_concrete
func rubble_mesh():return rubble_piece(rng.randi_range(0,4))
func rubble_piece(index):
 # broken piece with flat irregular faces, unit size
 var key="rubble%d"%index
 if shapes.has(key):return shapes[key]
 var pts=[]
 for i in 22:
  var q=v(rr(-1,1),rr(-1,1),rr(-1,1))
  pts.append(q/maxf(absf(q.x),maxf(absf(q.y),absf(q.z)))*rr(.34,.5))
 var st=SurfaceTool.new()
 st.begin(Mesh.PRIMITIVE_TRIANGLES)
 # brute force hull: every triangle with all points on one side
 var n=pts.size()
 for a in n:
  for b in range(a+1,n):
   for c in range(b+1,n):
    var nr=(pts[b]-pts[a]).cross(pts[c]-pts[a])
    var pos=0;var neg=0
    for q in pts:
     var e=nr.dot(q-pts[a])
     if e>.00001:pos+=1
     elif e<-.00001:neg+=1
    if pos>0 and neg>0:continue
    var tri=[a,b,c] if pos>0 else [a,c,b]
    st.set_smooth_group(-1)
    for q in tri:st.add_vertex(pts[q])
 st.generate_normals()
 shapes[key]=st.commit()
 return shapes[key]
func shed_wheels():
 lost=[false,false]
 for j in 2:
  var side=sides[j]
  var here=hit_kind==0 or signf(crush_at)==side
  if not here or hit_kind==3:continue
  if crush_goal>.95 and (hit_kind!=0 or side<0 or crush_goal>1.6):
   lost[j]=true
   var x=axles[j].global_transform
   var w=mount(tr,"wheel_front",Z,Basis(UP,0. if side>0 else PI))
   axles[j].hide()
   toss(w,null,x,v(.34,1.,1.),85.,v(side*rr(2.,4.5),rr(1.5,3.2),0)-Basis(UP,heading)*v(0,0,-1)*impact_speed*rr(.05,.16),7.)
var lost=[false,false]
func spill():
 # pallets of the curtain trailer break the tarpaulin and fall out
 if cargo!=0 or impact_speed<13. or hit_kind==3:return
 tarp_torn.set_shader_parameter("torn",clampf((impact_speed-11.)/14.,.15,1.))
 var side=signf(crush_at) if absf(crush_at)>.1 else -1.
 var fwd=body_vel
 for i in int(6+impact_speed*.7):
  var size=v(rr(.35,.6),rr(.28,.5),rr(.35,.6))
  var bm=BoxMesh.new()
  bm.size=size
  toss(bm,cardboard(i),semi.global_transform*Transform3D(Basis(UP,rr(-.4,.4)),v(side*rr(.95,1.35),rr(1.5,3.2),rr(-1.2,3.4))),size,rr(6.,16.),fwd*rr(.25,.75)+semi.global_basis.x*side*rr(1.,3.4)+UP*rr(0.,2.),3.)
func cardboard(i):return mat(["b08a5c","a47d50","bd9a6c"][i%3],0.,.92,"grain",2.6)
var deck_body
var board_body
func crash_tick(dt):
 crashed+=dt
 chassis_node.transform=Transform3D.IDENTITY
 loadbed.transform=Transform3D.IDENTITY
 shell.position=Z
 var steps=maxi(1,ceili(dt/.004))
 var h=dt/steps
 var wn=Basis(UP,wall_box[1])*v(0,0,1)
 var wt=wn.cross(UP)
 var last=body_vel
 var shove=0.
 for i in steps:
  var fwd=Basis(UP,body_yaw)
  var com=body_pos+fwd*v(0,0,1.5)
  var deep=-1.
  var where=Z
  for px in [-1.22,-.6,0.,.6,1.22]:
   for pz in ([-1.55] if hit_kind!=3 else [-1.55,.4,2.4]):
    var p=body_pos+fwd*v(px,0,pz)
    var rel=p-wall_box[0]
    if absf(rel.dot(wt))>wall_box[2].x+.05:continue
    var q=wall_box[2].z-rel.dot(wn)
    if q>deep and q<3.2:deep=q;where=p
  if deep>0.:
   var arm=where-com
   var vp=body_vel+UP.cross(arm)*body_spin
   var vn=vp.dot(wn)
   var acc=0.
   if deep>crush and vn<0.:
    acc=(150. if hit_kind!=1 else 105.)+absf(vn)*2.4
    crush=deep
    shove=maxf(shove,acc)
   elif vn<.5:acc=26.*clampf((deep-crush+.12)/.12,0.,1.)
   var force=wn*acc
   var slide=vp.dot(wt)
   force-=wt*signf(slide)*minf(absf(slide)/h*.2,acc*.30)
   body_vel+=force*h
   body_spin+=arm.cross(force).y/11.*h
  # tyres: braking along the wheels, strong resistance sideways
  var loc=fwd.inverse()*body_vel
  var g=surface_grip()*9.8
  loc.x=move_toward(loc.x,0.,g*h*.9)
  loc.z=move_toward(loc.z,0.,g*h*.62)
  body_vel=fwd*loc
  body_spin=move_toward(body_spin*exp(-h*1.1),0.,h*.9)
  body_pos+=body_vel*h
  body_yaw+=body_spin*h
 # 42 t of blocks slide on the asphalt when the push beats friction
 var slide_=wn*-1.
 var size_=wall_box[2]*2.
 var pull=shove*(40./(size_.x*size_.y*size_.z*2.3))*float(hit_kind!=3)-5.2
 if pull>0. or wall_v>0.:
  wall_v=maxf(0.,wall_v+(pull if shove>0. else -5.2)*dt)
  var step_=slide_*wall_v*dt
  wall_box[0]+=step_
  wall.position+=step_
  if is_instance_valid(wall_body):wall_body.position+=step_
 # the outer guard rail catches the truck after it leaves the block
 var rq=zero-body_pos.z
 var out_=frame(rq).x
 var lateral=(body_pos-base(rq)).dot(out_)
 var edge=width(rq)-1.0
 if lateral>edge and hit_kind>=2:
  body_pos-=out_*(lateral-edge)
  var lv=body_vel.dot(out_)
  if lv>0.:body_vel-=out_*lv
  body_vel*=exp(-dt*.7)
  body_spin=wrapf(yaw(rq)-body_yaw,-PI,PI)*3.
  if body_vel.length()>2. and is_instance_valid(sparks):sparks.position=v(1.22,.65,-1.2);sparks.emitting=true
 var dec=(body_vel-last).length()/maxf(dt,.001)
 peak_g=maxf(peak_g,dec/9.81)
 # nose dive and hop of the tail
 pitch_rate+=(-clampf(dec*.0125,0.,3.)*3.-pitch_off*70.-pitch_rate*7.)*dt
 pitch_off=clampf(pitch_off+pitch_rate*dt,-.16,.05)
 lift_semi=lerpf(lift_semi,clampf(dec*.0016,0.,.16),minf(1.,dt*14.))
 s=clampf(zero-body_pos.z,16.,finish)
 speed=body_vel.dot(Basis(UP,body_yaw)*v(0,0,-1))
 heading=body_yaw
 tr.transform=Transform3D(Basis(UP,body_yaw)*Basis(RT,pitch(s)+pitch_off*.35),v(body_pos.x,ry(s)+.014,body_pos.z))
 var hitch=tr.to_global(v(0,0,3.32))
 var hv=body_vel+UP.cross(hitch-tr.position-Basis(UP,body_yaw)*v(0,0,1.5))*body_spin
 trailer_yaw-=hv.dot(Basis(UP,trailer_yaw)*RT)*dt/9.48
 trailer_yaw=heading+clampf(wrapf(trailer_yaw-heading,-PI,PI),-1.25,1.25)
 semi.transform=Transform3D(Basis(UP,trailer_yaw)*Basis(RT,pitch(s-8.)-lift_semi*.35),hitch)
 if is_instance_valid(deck_body):
  deck_body.global_transform=Transform3D(semi.global_basis,semi.to_global(v(0,1.04,5.26)))
  board_body.global_transform=Transform3D(semi.global_basis,semi.to_global(v(0,1.94,-1.47)))
 var k=clampf(crush/maxf(.01,crush_goal),0.,1.12)
 cabmesh.set_blend_shape_value(0,k)
 semimesh.set_blend_shape_value(0,clampf(k,0.,1.))
 shell.position.z=.18*crush
 if is_instance_valid(manikin):
  manikin.position.z=-.02+clampf(crush*.45,0.,.40)
  manikin.visible=crush<.85
  rim_outside.visible=crush<.85
 shell.rotation.x=pitch_off
 shell.rotation.z=.05*crush*signf(crush_at)*(1. if absf(crush_at)>.1 else 0.)
 cockpit.rotation=shell.rotation
 cockpit.position=seat+v(0,-.05*crush,maxf(.10*crush,crush-.24)) # the cab interior stays behind the block
 for j in 2:
  var side=sides[j]
  var near_=1. if hit_kind==0 or signf(crush_at)==side else 0.
  if hit_kind==3:near_*=.5
  var give=near_*smoothstep(.45,1.3,crush)
  if lost[j]:continue
  fronts[j].position=v(side*(1.04+.10*give),.519-.05*give,.55*maxf(0.,crush-.5)*near_)
  fronts[j].rotation=v(0,steer+side*.55*give,side*-.42*give)
 tint_glass.set_shader_parameter("cracked",clampf(crush*1.6,0.,1.6) if crush>.08 else 0.)
 tint_glass.set_shader_parameter("hit",Vector2(crush_at*.6,2.35))
 if bag==null and crush>.22 and hit_kind!=3:
  bag=node(helm,v(0,0,.03))
  pen=4
  var sm=SphereMesh.new()
  sm.radius=1.;sm.height=2.;sm.radial_segments=40;sm.rings=20
  put(bag,sm,interior("d9d6cd",.9,0.,{"grain":14.,"depth":.9,"dust":0.}))
  pen=1
  bag.set_meta("t",0.)
 if bag!=null and is_instance_valid(bag):
  var t=bag.get_meta("t")+dt
  bag.set_meta("t",t)
  var full=smoothstep(0.,.05,t)*lerpf(1.,.62,smoothstep(.25,2.2,t))
  bag.scale=v(.215*full+.01,.205*full+.01,.12*full+.01)
  bag.position.z=.05+.10*full
 if steam==null and crush>.35 and crashed>.35:
  steam=burst("steam")
  tr.add_child(steam)
  steam.position=v(crush_at*.4,1.25,-1.35+crush*.8)
  steam.emitting=true
 if sparks!=null and is_instance_valid(sparks):sparks.emitting=crashed<.35 or hit_kind==3 and body_vel.length()>2.
 rpm=0.
 lights=beam or tod==3
 roll(dt)
func drive(dt):
 var old_region=region
 region=reg(s)
 if old_region!=region and (old_region==1 or region==1):set_traffic()
 traffic(dt)
 marker.visible=destination>s and destination-s<530
 if marker.visible:marker.transform=Transform3D(frame(destination),at(destination,lane(destination)))
 if crashed>=0:
  crash_tick(dt)
  return
 var turn=float(down(KEY_A) or down(KEY_LEFT))-float(down(KEY_D) or down(KEY_RIGHT))
 var accel=down(KEY_W) or down(KEY_UP)
 var stop=down(KEY_S) or down(KEY_DOWN)
 if mode==7:turn=0.;accel=false;stop=false
 if turn!=0 or stop or accel or down(KEY_SPACE):pilot=false
 var target=([20.4,24.8,13.2,13.6,17.9][region] if not crash else HIT_SPEEDS[hit_speed]/3.6+.25)
 if gap<65 and not crash:target=min(target,max(0.,(gap-11.)*.7))
 var diff=wrapf(heading-yaw(s),-PI,PI)
 var maxturn=.39/(1.+speed*speed*.022)
 if pilot:
  var ahead=clamp(speed*.61,6.,19.)
  var dir=at(s+ahead,lane(s+ahead))-tr.position
  var error=wrapf(atan2(-dir.x,-dir.z)-heading,-PI,PI)
  req_wheel=clamp(atan(7.28*sin(error)/ahead),-.257,.257)
  accel=speed<target
  stop=speed>target+.65
 else:
  req_wheel=turn*maxturn
  if turn==0 and speed>1.3:req_wheel=clamp((yaw(s+4.)-heading)*.62,-.085,.085)
 steer=lerp(steer,req_wheel,1.-exp(-dt*(6. if not pilot else 10.)))
 braking=stop or down(KEY_SPACE)
 throttle=move_toward(throttle,1. if engine and accel and not braking else 0.,dt*3.)
 time_shift=max(0.,time_shift-dt)
 var push=3.2 if crash else 1. # the test sled is pulled, so the chosen speed is reached before the block
 var force=push*throttle*(2.22/(1.+.043*abs(speed)))*[1.,.907,1.123][model]*(.31 if time_shift>0 else 1.)
 prev_speed=speed
 if braking:
  speed=move_toward(speed,0.,dt*minf(7. if down(KEY_SPACE) else 4.9,surface_grip()*8.6))
  if speed==0 and stop and not pilot:brakehold+=dt
  if brakehold>.61 and stop and engine:speed=max(-4.,prev_speed-dt*1.5)
 else:
  brakehold=0.
  speed=move_toward(speed,0.,dt*(.128+speed*speed*.00071))
  speed+=dt*(force-3.1*sin(pitch(s))*min(1.,abs(speed)))
 speed=clamp(speed,-4.,32.6)
 acceleration=lerp(acceleration,(speed-prev_speed)/max(.001,dt),min(1.,dt*6.))
 var newgear=clampi(1+floori(abs(speed)/2.59),1,12)
 if gear!=newgear:time_shift=.211;gear=newgear
 rpm=lerp(rpm,(675.+min(abs(speed)*158.,489.)+fmod(abs(speed),2.59)*206.+throttle*197.) if engine else 0.,min(1.,dt*8.))
 var yaw_rate=tan(steer)*speed/3.64
 var most=surface_grip()*7.2/maxf(3.,absf(speed)) # tyres push wide past the grip limit
 slip=absf(yaw_rate)/most
 yaw_rate=clampf(yaw_rate,-most,most)
 heading+=yaw_rate*dt
 suspension(dt,yaw_rate)
 diff=heading-yaw(s)
 s=clamp(s+cos(diff)*speed*dt*cos(yaw(s)),16.,finish)
 off-=sin(diff)*speed*dt
 var road_edge=width(s)-1.24
 var lower=1.88 if motorway(s)>.93 else -road_edge
 scrape=maxf(0.,scrape-dt*3.)
 if off>road_edge or off<lower:
  if speed>4.:scrape=1.
  off=clamp(off,lower,road_edge)
  heading=yaw(s)
  speed*=exp(-dt*1.9)
 if s>8576. and s<8650. and off>4.03:
  speed=move_toward(speed,0.,6.*dt)
  if s>8605. and s<8645.:off=min(off,4.01)
 trailer_yaw+=sin(heading-trailer_yaw)*speed*dt/9.48
 trailer_yaw=heading+clamp(wrapf(trailer_yaw-heading,-PI,PI),-1.01,1.01)
 if crash and s>wall_s-62.:prepare_forge()
 if crash and touching():impact()
 if destination>0 and s>=destination:
  station=0
  job_count+=1
  arrival="Груз доставлен   /   Рейсов   %d"%job_count
  destination=-1.
 if s>=finish:
  arrival="Конец маршрута    •    Esc  —  новый рейс"
  pilot=false
  speed=0.
 place_rig()
 roll(dt)
 stream()
func camera_tick(dt):
 eye.far=9000.
 eye.cull_mask=5 if mode==0 else 3
 eye.near=.04 if mode==0 else .094
 var tilt=sin(clock*rpm*.002)*.00096 if shake else 0.
 var k=sin(s*1.52)*.003+sin(s*.42)*.006 if shake else 0.
 var look=Basis.from_euler(v(cam_pitch,cam_yaw,0))
 var target=tr.to_global(v(0,1.74,5.))
 var fov=48.
 match mode:
  0:
   fov=68
   var lean=down(KEY_X)
   var dip=clamp(acceleration*.004,-.043,.021) if shake else 0.
   eye.global_transform=cockpit.global_transform*Transform3D(Basis.from_euler(v(cam_pitch-.147+tilt+dip,cam_yaw+(1.46 if lean else 0.),-steer*.13 if shake else 0.)),v(-.965 if lean else 0.,k+tilt,.112+dip))
   if lean:eye.cull_mask=3
   update_cab(dt)
  1,2,6:
   if mode==6:orbit+=dt*.235
   var ang=(orbit if mode==6 else (PI+.588 if mode==2 else -.211))+cam_yaw
   var pos=Basis(UP,ang)*v(0,0,14.4 if mode==2 else 20.25)
   pos.y=clamp((1.37 if mode==2 else 3.65)-cam_pitch*15.,-1.,21.)
   if mode==6:
    # An elliptical boom clears both verges. The lowest track is inside tunnels.
    target=tr.to_global(v(0,1.9,6.65))
    var swing=sin(ang)
    var span=4.94+6.6*motorway(s)
    pos.x=swing*span-off*swing*swing
    pos.z=cos(ang)*18.4
    pos.y=clamp(3.64+8.8*swing*swing-cam_pitch*14.,2.,24.)
    if tube(s+15) or tube(s-26):
     pos.x=clamp(pos.x,-3.1,.99)
     pos.y=min(pos.y,3.18)
     pos.z=17.4
   if mode==2:
    target=tr.to_global(v(0,1.85,1.81))
    if crash:pos=Basis(UP,cam_yaw)*v(-12.2,2.7,3.4 if hit_kind!=2 else 7.);target=tr.to_global(v(0,1.7,.3))
   if tube(s) or tube(s-20):pos.x=clamp(pos.x,-3.,.98);pos.y=min(pos.y,2.85)
   eye.position=target+Basis.from_euler(v(pitch(s),trailer_yaw if mode==1 else heading,0))*pos
   if mode!=6 and not crash:
    # keep the turned camera out of cliffs, houses and tree crowns
    var q0=clampf(zero-eye.position.z,0.,finish)
    var out0=frame(q0).x
    var lat0=(eye.position-base(q0)).dot(out0)
    var room=width(q0)+[2.2,1.6 if int(q0/200.)*200%1000 in [200,400] else 9.,3.6,7.,3.2][reg(q0)]
    eye.position+=out0*(clampf(lat0,-room,room)-lat0)
    eye.position.y=maxf(eye.position.y,ry(q0)+.8)
   if mode==6 and not tube(s+15) and not tube(s-26):
    var station_q=s-(6.65+pos.z)*cos(yaw(s))
    var edge=3.64+5.05*motorway(station_q)+(1.2 if region==2 else 0.)
    var outward=frame(station_q).x
    var lateral=(eye.position-base(station_q)).dot(outward)
    eye.position+=outward*(clampf(lateral,-edge,edge)-lateral)
   eye.look_at(target+UP*k)
   fov=42. if mode!=2 else 34.
   if mode==6:
    var aspect=get_viewport().get_visible_rect().size.aspect()
    var fit=.423
    for actor in [tr,semi]:
     var pose=eye.transform.affine_inverse()*actor.transform
     for z in ([-1.64,1.18] if actor==tr else [-1.52,12.12]):
      for j in sides:
       for y in [.01,4.14]:
        var corner=pose*v(1.34*j,y,z)
        var span=maxf(abs(corner.x)/aspect,abs(corner.y))
        fit=maxf(fit,span/maxf(.25,-corner.z)*1.12)
    fov=minf(84.,rad_to_deg(2.*atan(fit)))
  3:eye.transform=tr.transform*Transform3D(Basis(UP,PI+.158)*look,v(-1.62,.39,-1.02));fov=74.
  4:eye.transform=tr.transform*Transform3D(Basis(RT,-.228)*look,v(0,4.421,-.747));fov=63.
  5:eye.position=tripod;eye.look_at(target);eye.basis*=look;fov=44.
  7:
   var inside=cockpit.to_local(eye.position)
   if inside.x>-.675 and inside.x<1.777 and inside.z<.789 and inside.z> -1.25 and inside.y> -1.28 and inside.y<.56:
    eye.cull_mask=5
    update_cab(0.)
   eye.rotation=v(free_angle.y,free_angle.x,0)
   var move=v(float(down(KEY_D))-float(down(KEY_A)),float(down(KEY_E))-float(down(KEY_Q)),float(down(KEY_S))-float(down(KEY_W)))
   eye.position+=eye.basis*move.normalized()*free_speed*dt*(3. if down(KEY_SHIFT) else 1.)
   fov=57.
 eye.fov=lerpf(eye.fov,fov/zoom,1.-exp(-dt*13.))
