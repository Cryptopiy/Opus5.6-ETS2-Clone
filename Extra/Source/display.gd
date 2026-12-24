extends Node2D
const R=preload("res://road.gd")
var mode=0
var type=0
var speed=0.
var rpm=640.
var gear=1
var s=0.
var destination=""
var goal=0.
var sig=0
var night=false
var engine=true
var font=ThemeDB.fallback_font
func text(t,p,sz,col,center=true):
 var w=font.get_string_size(str(t),HORIZONTAL_ALIGNMENT_LEFT,-1,sz).x
 draw_string(font,p+Vector2(-w*.5 if center else 0,sz*.34),str(t),HORIZONTAL_ALIGNMENT_LEFT,-1,sz,col)
func _draw():
 if mode==1:
  gps()
  return
 var ink=Color("f3d9ac") if type==0 else Color("beecff") if type==1 else Color("fcf6ef")
 var accent=[Color("ffa839"),Color("4fc8ff"),Color("f36d3e")][type]
 draw_rect(Rect2(0,0,1200,420),Color("080b0f"))
 if not engine:return
 for side in 2:
  var p=Vector2(244+712*side,208)
  var start=-3.91 if type!=1 else -3.32
  var span=4.68 if type!=1 else 3.47
  var large=12 if side==0 else 10
  var value=speed/120. if side==0 else rpm/2500.
  var rad=178.
  draw_circle(p,rad+9,Color("3a4249"))
  draw_circle(p,rad+5,Color("10141a"))
  draw_arc(p,rad-2,start,start+span,100,ink,3.,true)
  draw_arc(p,rad-7,start+(.42 if side else 0.)*span,start+(.68 if side else value)*span,70,Color("6ca481") if side else accent,7.,true)
  if side:draw_arc(p,rad-7,start+.81*span,start+span,25,Color("f6473a"),8.,true)
  for i in large*5+1:
   var d=Vector2.from_angle(start+span*i/(large*5))
   var k=i%5
   draw_line(p+d*(rad-9),p+d*(rad-18 if k else rad-30),ink,2. if k else 4.,true)
   if not k:text(str(i*2 if not side else snapped(i*.5,.1)),p+d*123.,22,ink)
  var a=Vector2.from_angle(start+span*clamp(value,0.,1.))
  if type==1:draw_arc(p,158,start,start+span*value,60,accent,11.,true)
  draw_line(p-a*24.,p+a*157.,accent,6.,true)
  draw_circle(p,18,Color("515961"))
  draw_circle(p,12,Color("1c1e24"))
  text("km/h" if not side else "rpm ×100",p+Vector2(0,66),17,ink)
  text("  3/4  " if not side else "  86°  ",p+Vector2(0,109),20,ink)
 draw_rect(Rect2(439,66,322,253),Color("15202a"))
 text(["F A L K","V A R D E","L Y R A"][type],Vector2(600,92),20,accent)
 text(str(int(speed)),Vector2(600,175),90 if type==1 else 74,ink)
 text("km/h    •    "+("D"+str(gear) if gear>0 else "R"),Vector2(600,241),26,ink)
 text("%06.1f km   +12°C"%(s*.001),Vector2(600,290),21,ink)
 text("◀" if sig in [-1,2] else "",Vector2(459,39),43,Color("53ff83"))
 text("▶" if sig in [1,2] else "",Vector2(742,39),43,Color("53ff83"))
 for i in 12:
  draw_rect(Rect2(470+21*i,352,16,10),accent if i<9 else Color("36383f"))
func gps():
 var dark=night
 var region=R.region(s)
 var ink=Color("4a5d64") if dark else Color("f6efd4")
 var urban=Color("394146") if dark else Color("ddd4bc")
 var river=Color("205571") if dark else Color("76bfdb")
 draw_rect(Rect2(0,0,720,420),Color("1a3539") if dark else Color("98b473"))
 var pts=PackedVector2Array()
 var yaw=R.yaw(s)
 var origin=R.at(s,R.auto_lane(s))
 var there=R.yaw(s+174.)
 var bend=there-yaw
 var step=floor(s/12.)
 var border=PackedVector2Array()
 var ribbon=PackedVector2Array()
 var branch=PackedVector2Array()
 for i in range(-18,60):
  var at=(step+i)*12.
  var v=(R.at(at,R.auto_lane(at))-origin).rotated(Vector3.UP,-yaw)
  var p=Vector2(360.+v.x*1.14,308.+v.z*.74)
  if abs(at-R.INCIDENT)<160.:p.x-=32.*R.band(at,R.INCIDENT-68,R.INCIDENT+65,95.)
  pts.append(p)
  ribbon.append(p+Vector2(157.+57.*sin(at*.008),0))
  border.append(p+Vector2(-216.+61.*sin(at*.013),0))
  branch.append(p+Vector2(-88.+36.*sin(.019*at),.0))
  var id=floori(at/12.)
  if id%6==0:
   for j in 3:
    var r=23.+fposmod(id*6.31+j*19.,59.)
    draw_circle(p+Vector2(-127.-j*106.+41.*sin(at*.008),0),r,Color("19332c") if dark else Color("649661"))
  if id%15==0:
   var dz=sin(id*.127)*66.
   var a=p+Vector2(-386.,dz)
   var b=p+Vector2(402.,-dz)
   draw_line(a,b,ink,6.,true)
   for j in 10:
    var u=a.lerp(b,(j+.5)/10.)
    if j%5==1:continue
    for k in 2:
     var w=17.+posmod(id*73+j*14,22)
     draw_rect(Rect2(u.x-w*.5,u.y-33.+k*44.,w,18.+posmod(j*9,8)),urban)
 if region in [1,4] and pts.size()>2:
  var coast=ribbon.duplicate()
  coast.append(Vector2(993,-367))
  coast.append(Vector2(993,650))
  draw_colored_polygon(coast,river)
 elif region!=2:draw_polyline(border,river,18,true)
 draw_polyline(branch,ink,7.,true)
 draw_polyline(pts,Color("293f46"),44,true)
 draw_polyline(pts,Color("f7c369"),34,true)
 draw_polyline(pts,Color("be3024") if goal>s else Color("ba4926"),14,true)
 if s>R.INCIDENT-461. and s<R.INCIDENT+46.:
  var p=Vector2(386,308.-(R.INCIDENT-s)*.74)
  draw_circle(p,25,Color("b12b1b"))
  text("!",p,34,Color.WHITE)
 draw_circle(Vector2(360,309),29,Color.WHITE)
 draw_colored_polygon(PackedVector2Array([Vector2(360,276),Vector2(385,326),Vector2(360,318),Vector2(335,326)]),Color("0565ad"))
 draw_rect(Rect2(0,0,720,60),Color("1a413b"))
 text(destination if goal>s else ["Alpensee","Skarvik","Westmark","Lindenau","Nordkai"][region],Vector2(21,29),29,Color.WHITE,false)
 text("%.1f km"%((goal-s)/1000.) if goal>s else "E 16",Vector2(578,29),29,Color.WHITE)
 var dir=Vector2.from_angle(-PI*.5-clamp(bend*1.7,-.85,.85))
 var q=Vector2(670,48)
 var w=q+dir*36.
 draw_line(q,w,Color.WHITE,6,true)
 for k in [-1,1]:draw_line(w,w-dir.rotated(k*.68)*15.,Color.WHITE,5,true)
 draw_circle(Vector2(63,346),43,Color("b32616"))
 draw_circle(Vector2(63,346),34,Color("fdfcf8"))
 text(str([70,70,90,50,40][region]),Vector2(63,346),30,Color("161d22"))
 draw_rect(Rect2(511,350,195,53),Color("193543"))
 text("%d km/h"%int(speed),Vector2(610,377),26,Color.WHITE)
