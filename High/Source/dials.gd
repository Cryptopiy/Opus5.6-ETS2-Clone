extends Node2D
var sim
var nav=false
func txt(p,t,size,col,span=0):
 draw_string(ThemeDB.fallback_font,p,t,HORIZONTAL_ALIGNMENT_CENTER if span>0 else HORIZONTAL_ALIGNMENT_LEFT,span if span>0 else -1,size,col)
func _draw():
 var white=Color("f7f3e8")
 var black=Color("121619")
 var orange=Color("ffb659")
 if nav:
  draw_rect(Rect2(0,0,512,310),Color("304047") if sim.lights else Color("829978"))
  var night=sim.lights
  var field=Color("2d3b3e") if night else Color("98aa83")
  var road=Color("4a5a61") if night else Color("dad2ae")
  var river=Color("274557") if night else Color("609db4")
  for i in 9:
   var idx=floori(sim.s*.012)-i
   var y=fmod(sim.s*.6,50.)+i*50.-50.
   var j=abs(idx*51)%127
   draw_rect(Rect2(j-29,y,145+j*.57,45.),field)
   draw_rect(Rect2(352+j*.3,y,155.,49.),field)
   if idx%3==0:
    draw_line(Vector2(49,y),Vector2(211,y+35),road,5.,true)
    draw_line(Vector2(211,y+35),Vector2(512,y-9),road,4.,true)
    for k in 6:
     draw_rect(Rect2(78+k*17,y-14+3.4*k,11,14),Color(.12,.22,.21,.46))
     draw_rect(Rect2(320+k*26,y+29-3.74*k,16,16),Color(.12,.22,.21,.38))
  draw_line(Vector2(459,-10),Vector2(346,324),road,6.,true)
  var stream=PackedVector2Array()
  for i in 23:stream.append(Vector2(52+sin((sim.s+i*25)*.017)*24.,311-i*15.))
  draw_polyline(stream,river,115. if sim.region>2 else 18.,true)
  var pts=PackedVector2Array()
  for i in 56:
   var q=sim.s+i*10-80
   var x=sim.rx(q)-sim.rx(sim.s)
   pts.append(Vector2(256+clamp(x,-202.,202.),296-i*6.))
  draw_polyline(pts,white,33,true)
  draw_polyline(pts,Color("d49635"),23,true)
  draw_polyline(pts,Color("90344f"),10,true)
  draw_colored_polygon([Vector2(256,210),Vector2(230,267),Vector2(256,254),Vector2(282,267)],Color("142f64"))
  draw_rect(Rect2(364,255,140,48),Color("1a313b"))
  txt(Vector2(370,289),"%d km/h"%roundi(abs(sim.speed)*3.6),27,white,125)
  draw_rect(Rect2(12,82,85,42),Color("235774"))
  txt(Vector2(15,113),"E %d"%(26+9*sim.region),27,white,77)
  draw_rect(Rect2(0,0,512,56),Color("124440"))
  var end=sim.destination if sim.destination>0 else (sim.region+1)*6000
  txt(Vector2(14,39),"↑   "+sim.towns[clampi(int(end/6000),0,4)],35,white)
  txt(Vector2(370,39),"%.1f km"%(sim.km(end)-sim.km(sim.s)),31,white)
  return
 draw_rect(Rect2(0,0,1024,416),black)
 var style=sim.model
 var day=style==1 and not sim.lights
 for j in [0,1]:
  var p=Vector2(208+j*608,210)
  var col=black if day else (orange if style==2 else white)
  draw_circle(p,179,Color("64696b"))
  draw_circle(p,173,Color("e2d4b7") if day else Color("0d1116"))
  var big=14 if not j else 12
  for i in range(big*5+1):
   var a=2.43+i*4.54/(big*5)
   var u=Vector2.from_angle(a)
   draw_line(p+u*161,p+u*(137 if i%5==0 else 149),col if i<big*4 else Color("ff5948"),4 if i%5==0 else 2,true)
   if i%5==0:txt(p+u*114+Vector2(-30,9),str((i/5)*(10 if j==0 else 2)),25,col,60)
  var val=abs(sim.speed)*3.6/140. if not j else sim.rpm/2400.
  var vec=Vector2.from_angle(2.43+4.54*val)
  draw_line(p-vec*28,p+vec*148,Color("ff5039"),7,true)
  draw_circle(p,19,Color("303639"))
  draw_circle(p,14,Color("5d656a"))
  draw_circle(p,11,Color("22272b"))
  for i in 20:
   var f=Vector2.from_angle(1.13+i*.046)
   var fill=.72 if j else (1.-.56*sim.s/30000.)
   draw_line(p+f*148,p+f*158,col if i<fill*20 else Color("424747"),5.,true)
  txt(p+Vector2(-94,132),"FUEL" if not j else "TEMP",16,col,188)
  txt(p+Vector2(-94,90),"km/h" if not j else "rpm x100",23,col,188)
 var ink=orange if style else Color("cce8cd")
 draw_rect(Rect2(398,69,228,273),Color("202826") if sim.engine else Color("17181b"))
 if sim.engine:
  txt(Vector2(400,199),str(roundi(abs(sim.speed)*3.6)),94,ink,224)
  txt(Vector2(400,247),"R      km/h" if sim.speed<-.02 else "D %02d    km/h"%sim.gear,32,ink,224)
  txt(Vector2(400,310),"%05.1f km"%sim.km(sim.s),29,white,224)
  draw_line(Vector2(417,263),Vector2(606,263),ink,2.)
  if sim.lights:txt(Vector2(448,120),"◀ ≡",31,Color("6aa4ff"))
 if sim.blinker and fmod(sim.clock,.78)<.39:txt(Vector2(472,60),"◀" if sim.blinker<0 else "▶",60,Color("46ef8a"))
