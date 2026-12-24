extends RefCounted
# Тоннель: свод, светильники, кабели, вентиляторы, портал с подпорными стенами
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
const U=Vector3.UP
const RAD=5.75
static var lining
static var ashlar
static func setup():
 var T=func(n):return load("res://data/"+n+".jpg")
 lining=G.shader("masonry",{"kind":1,"stone":G.tx("concrete"),"stone_n":T.call("limestone_n")})
 ashlar=G.shader("masonry",{"kind":0,"stone":T.call("limestone"),"stone_n":T.call("limestone_n")})
 G.mats["ashlar"]=ashlar
static func rim(s,i,n,rad=RAD,dy=1.25):
 # точка свода: дуга чуть больше полукруга
 var a=lerp(-.20,PI+.20,float(i)/n)
 return R.at(s,rad*cos(a),dy+rad*sin(a))
static func build(world,parent,start,length):
 var any=false
 for j in length/4:
  if R.tunnel(start+j*4.)>0:any=true
 if not any:return
 var g=G.new()
 var part=g.part(lining)
 var seg=26
 for j in length/4:
  var s=start+j*4.
  var deep=R.tunnel(s)
  if deep<=0. or R.tunnel(s+4.)<=0.:continue
  var k=part.pt.size()
  for i in seg+1:
   for e in 2:
    var p=rim(s+e*4.,i,seg)
    var c=R.at(s+e*4.,0.,1.25)
    part.v(p,(c-p).normalized(),Vector2(s+e*4.,i*19.6/seg),Color.WHITE)
   if i:
    var l=k+i*2
    part.face(l-2,l,l+1,l-1)
  # тротуары, лоток, кабельные полки
  for side in [-1,1]:
   g.b(R.at(s+2.,side*5.35,.02),Vector3(1.05,.36,4.04),"8f8c86","stone",R.rot(s+2.))
   g.b(R.at(s+2.,side*4.84,.12),Vector3(.10,.17,4.02),"c9c6bd","stone",R.rot(s+2.))
   g.b(R.at(s+2.,side*4.55,4.72),Vector3(.34,.03,4.04),"8d9194","galva",R.rot(s+2.))
   for q in 3:g.b(R.at(s+2.,side*(4.46+q*.09),4.765),Vector3(.045,.045,4.04),"1b1c1e","rubber",R.rot(s+2.))
   if j%2==0:g.b(R.at(s,side*5.60,1.02),Vector3(.03,.10,.12),"f2e9d2" if side>0 else "f0c23c","lit",R.rot(s))
   # светильники двумя рядами
   if j%2==0:
    g.b(R.at(s,side*2.15,6.31),Vector3(.34,.13,1.62),"6e7275","alloy",R.rot(s)*Vector3(1,1,1)+Vector3(0,0,-side*.36))
    g.b(R.at(s,side*2.13,6.235),Vector3(.26,.03,1.50),"ffe7c4","lamp",R.rot(s)+Vector3(0,0,-side*.36))
  if j%5==0:world.light(parent,R.at(s,0.,5.7),Color("ffd2a0"),3.0,15.5,false)
  if j%12==6:
   # эвакуационный знак и ниша SOS
   g.b(R.at(s,5.42,2.35),Vector3(.10,.40,.86),"0d6a3c","lit",R.rot(s))
   for q in [[-.22,.0,.20,.10],[.10,.0,.10,.24],[.24,.0,.18,.05]]:g.b(R.at(s+q[0],5.36,2.35+q[1]),Vector3(.02,q[3],q[2]),"f3f6ef","lit",R.rot(s))
   g.b(R.at(s+2.4,5.47,1.45),Vector3(.12,1.5,1.0),"c8541e","trim",R.rot(s))
  if j%22==10 and deep>40.:
   for side in [-1,1]:
    var c=R.at(s,side*1.25,5.62)
    var ax=(R.at(s+1.,0.)-R.at(s,0.)).normalized()
    g.cyl(c,.44,2.9,"9ba0a2","alloy",ax,26)
    g.cyl(c,.36,2.94,"17191b","rubber",ax,22)
    for q in [-1.,1.]:g.b(c+ax*q+U*.55,Vector3(.5,.5,.06),"7b8083","alloy",R.rot(s))
 for t in R.TUNNELS:
  for end in 2:
   var s=t[end]
   if s>=start and s<start+length:portal(world,parent,g,s,1 if end==0 else -1)
 g.done(parent)
static func portal(world,parent,g,s,dir):
 # стена с аркой: радиальные сегменты до прямоугольного контура, толщина 1.3 м
 var part=g.part("ashlar")
 var seg=26
 var w=10.6
 var top=10.4
 var ax=R.rot(s)
 var basis=Basis.from_euler(Vector3(0,ax.y,0))
 var o=R.at(s-dir*.7,0.)
 var fr=basis*Vector3(0,0,dir)  # наружу, навстречу въезжающему
 var inner=[]
 var outer=[]
 for i in seg+1:
  var a=lerp(-.20,PI+.20,float(i)/seg)
  var c=Vector2(cos(a),sin(a))
  inner.append(Vector2(c.x*5.62,1.25+c.y*5.62))
  var f=min(w/max(.001,abs(c.x)),(top-1.25)/max(.001,c.y) if c.y>0. else 1e3)
  var q=Vector2(c.x*f,1.25+c.y*f)
  if c.y<=0.:q=Vector2(sign(c.x)*w,-.8 if i in [0,seg] else 1.25+c.y*w)
  outer.append(q)
 var at=func(q,z):return o+basis*Vector3(q.x,q.y,0)+fr*z
 for i in seg:
  for face in 2:
   var z=.65 if face==0 else -.6
   var k=part.pt.size()
   var n=fr if face==0 else -fr
   for q in [inner[i],outer[i],outer[i+1],inner[i+1]]:part.v(at.call(q,z),n,Vector2.ZERO,Color.WHITE)
   if (face==0)==(dir>0):part.face(k,k+1,k+2,k+3)
   else:part.face(k+3,k+2,k+1,k)
  # архивольт: выступающее кольцо клинчатых камней и внутренняя щека
  var m0=(inner[i]-Vector2(0,1.25)).normalized()
  var m1=(inner[i+1]-Vector2(0,1.25)).normalized()
  for z in [[inner[i],inner[i+1],inner[i]+m0*.62,inner[i+1]+m1*.62]]:
   var k=part.pt.size()
   for q in [z[0],z[2],z[3],z[1]]:part.v(at.call(q,.82),fr,Vector2.ZERO,Color.WHITE)
   if dir>0:part.face(k,k+1,k+2,k+3)
   else:part.face(k+3,k+2,k+1,k)
   k=part.pt.size()
   for q in [[z[0],.82],[z[1],.82],[z[1],-.6],[z[0],-.6]]:part.v(at.call(q[0],q[1]),basis*Vector3(-m0.x,-m0.y,0),Vector2.ZERO,Color.WHITE)
   if dir>0:part.face(k,k+1,k+2,k+3)
   else:part.face(k+3,k+2,k+1,k)
   k=part.pt.size()
   for q in [[z[2],.82],[z[3],.82],[z[3],.6],[z[2],.6]]:part.v(at.call(q[0],q[1]),basis*Vector3(m0.x,m0.y,0),Vector2.ZERO,Color.WHITE)
   if dir>0:part.face(k+3,k+2,k+1,k)
   else:part.face(k,k+1,k+2,k+3)
 # карниз, крылья подпорных стен вдоль дороги, решётка водостока
 g.b(o+basis*Vector3(0,top+.12,0)+fr*.1,Vector3(w*2+.5,.42,1.75),"cfcac0","ashlar",Vector3(0,ax.y,0))
 g.b(o+basis*Vector3(0,top+.42,0)+fr*.1,Vector3(w*2+.7,.16,1.95),"d9d5cb","stone",Vector3(0,ax.y,0))
 for k in [-1,1]:
  for i in 6:
   var h=top*(1.-i/6.5)
   var c=R.at(s-dir*(1.9+i*2.5),k*(R.edge(s)+2.3+i*.55))
   g.b(c+U*(h*.5-.6),Vector3(.75,h+1.2,2.62),"d9d4ca","ashlar",Vector3(0,ax.y+k*dir*.21,0))
   g.b(c+U*(h+.03),Vector3(.95,.16,2.66),"d9d5cb","stone",Vector3(0,ax.y+k*dir*.21,0))
 # табло с названием, светофоры
 var name=["Falkentunnel  440 m","Hochtal  300 m","Skarvik  400 m"][0 if s<4000. else (1 if s<6000. else 2)]
 var turn=Vector3(0,ax.y+(0. if dir>0 else PI),0)
 var c=o+basis*Vector3(0,8.55,0)+fr*.78
 g.b(c,Vector3(5.2,.86,.08),"f0f0ea","trim",Vector3(0,ax.y,0))
 g.b(c+fr*.03,Vector3(5.08,.74,.06),"0f4c86","trim",Vector3(0,ax.y,0))
 G.label(parent,name,c+fr*.075,.36,turn,"f4f7fb")
 for k in [-1,1]:
  var p=o+basis*Vector3(k*6.9,4.6,0)+fr*.8
  g.b(p,Vector3(.42,1.02,.22),"17191b","trim",Vector3(0,ax.y,0),.03)
  for i in 3:g.cyl(p+U*(.30-i*.30)+fr*.12,.10,.03,["2a0b08","2b1c08","1fd06a"][i],"lit" if i==2 else "trim",fr,18)
  world.light(parent,o+basis*Vector3(k*4.2,7.6,0)+fr*3.2,Color("ffe3bd"),1.6,8.5,true)
