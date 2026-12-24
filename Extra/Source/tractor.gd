extends "res://tr_kit.gd"
# Тягачи FALK (угловатый магистральный), VARDE (высокая кабина, двойная решётка), LYRA (круглый ретро)
# Меши строятся один раз на тип и лежат в meshes["tractor0"..]. Координаты узла head: ось 2 в z=0, передок z=-5.05
const PNT=Color(1,1,1,1)
const BLK="15171a"
const PLA="1d1f22"
const GLO=Color(.035,.038,.042,.75)
const FRM="24272b"
const TAB=[
 [[.20,.20,-4.93,1.19,.30,.12],[.29,.29,-5.02,1.232,.27,.12],[.45,.45,-5.055,1.245,.26,.12],[.95,.95,-5.065,1.248,.26,.12],[1.6,1.6,-5.05,1.248,.26,.12],[2.15,2.15,-5.01,1.245,.26,.10],[2.7,2.7,-4.955,1.236,.26,.095],[3.2,3.2,-4.895,1.216,.26,.095],[3.42,3.416,-4.855,1.202,.27,.10],[3.62,3.606,-4.79,1.182,.28,.11],[3.80,3.745,-4.675,1.152,.30,.12],[3.98,3.812,-4.51,1.105,.32,.13],[4.2,3.835,-4.29,1.02,.34,.14],[4.35,3.84,-4.14,.95,.36,.14]],
 [[.20,.20,-4.95,1.20,.26,.09],[.29,.29,-5.03,1.236,.24,.09],[.45,.45,-5.06,1.247,.23,.09],[.95,.95,-5.07,1.25,.22,.09],[1.6,1.6,-5.055,1.25,.22,.09],[2.15,2.15,-5.01,1.247,.22,.085],[2.7,2.7,-4.96,1.24,.22,.08],[3.2,3.2,-4.905,1.226,.22,.08],[3.42,3.419,-4.88,1.218,.22,.08],[3.7,3.697,-4.835,1.206,.23,.085],[3.92,3.90,-4.755,1.18,.25,.09],[4.10,4.00,-4.61,1.13,.28,.10],[4.32,4.035,-4.395,1.04,.31,.11],[4.48,4.04,-4.235,.96,.33,.11]],
 [[.20,.20,-4.90,1.17,.40,.19],[.29,.29,-4.99,1.22,.37,.19],[.45,.45,-5.045,1.24,.36,.19],[.95,.95,-5.07,1.245,.35,.19],[1.6,1.6,-5.06,1.245,.35,.18],[2.15,2.15,-5.01,1.243,.35,.16],[2.7,2.7,-4.945,1.23,.35,.15],[3.1,3.1,-4.885,1.205,.35,.15],[3.24,3.238,-4.855,1.188,.35,.155],[3.38,3.365,-4.795,1.158,.36,.16],[3.52,3.46,-4.695,1.112,.37,.17],[3.68,3.515,-4.545,1.04,.38,.18],[3.86,3.537,-4.365,.95,.39,.18],[3.96,3.54,-4.265,.89,.40,.18]]]
const ROOF=[3.255,3.255,3.115]
const TOP=[3.17,3.175,3.03]
var type:=0
var sk:=Hull.new()
var out:={}
static func get_set(t:int)->Dictionary:
 var key:="tractor%d"%t
 if not meshes.has(key):meshes[key]=load("res://tractor.gd").new().run(t)
 return meshes[key]
func relief(t:float,v:float)->float:
 var a:=absf(t)
 if v<1.05 or v>3.1:return 0.
 var e:=smoothstep(1.05,1.25,v)*(1.-smoothstep(2.95,3.1,v))
 if type==0:
  if a>1.36:return .013*exp(-pow((v-1.83)/.20,2.))*e*smoothstep(1.36,1.55,a)
  return -.016*exp(-pow((a-1.06)/.16,2.))*exp(-pow((v-1.45)/.34,2.))*e
 if type==1:
  if a>1.36:return .010*exp(-pow((v-2.02)/.16,2.))*e*smoothstep(1.36,1.55,a)
  return 0.
 return .008*exp(-pow((v-1.7)/.4,2.))*e if a>1.3 else 0.
# контур из смеси точек: Vector2(t,v) передок, Vector3(z,v,0) борт
func L(k:float,pts:Array,rad=.03,step:=.1,q:=4)->PackedVector2Array:
 var o:=[]
 for p in pts:
  if p is Vector2:o.append(Vector2(k*p.x,p.y))
  else:o.append(Vector2(k*sk.tz(p.x,p.y),p.y))
 return rnd(o,rad,step,q)
func sym(pts:Array,rad=.03,step:=.08,q:=4)->PackedVector2Array:
 var o:=[]
 for p in pts:o.append(p if p is Vector2 else Vector2(sk.tz(p.x,p.y),p.y))
 var n:=o.size()
 var rr:=[]
 for i in n:rr.append(rad[i] if rad is Array else rad)
 for i in range(n-1,-1,-1):
  if absf(o[i].x)<.001:continue
  o.append(Vector2(-o[i].x,o[i].y))
  rr.append(rr[i])
 return rnd(o,rr,step,q)
# путь слева направо по t между двумя точками
func span(a:float,b:float,v:float,n:int)->PackedVector2Array:
 return line2(Vector2(minf(a,b),v),Vector2(maxf(a,b),v),n)
func seam(pts:Array,w:=.028,off:=-.020):
 # тёмная подложка под щелью между панелями
 for i in pts.size()-1:
  var a:Vector2=pts[i]
  var b:Vector2=pts[i+1]
  var d:=(b-a).normalized()
  var o:=Vector2(-d.y,d.x)*w
  var n:=maxi(1,ceili(a.distance_to(b)/.16))
  var rows:=[]
  for j in n+1:
   var p:=a.lerp(b,float(j)/n)
   rows.append(PackedVector3Array([sk.at(p.x-o.x,p.y-o.y,off),sk.at(p.x+o.x,p.y+o.y,off)]))
  grid(rows,"060607","tr_trim",false)
  grid(rows,"060607","tr_trim",true)
func dz(v:float)->float:
 return lerpf(-4.685,[-4.575,-4.63,-4.515][type],smoothstep(2.0,3.25,v))
func part_out(name:String,p:Vector3):
 out.parts[name]=keyed(p)
func run(t:int)->Dictionary:
 type=t
 materials()
 sk.setup(TAB[t],relief)
 out={"parts":{},"blink":[]}
 body()
 frit()
 firewall()
 out["outer"]=mesh()
 helm()
 out["helm"]=mesh()
 column()
 out["column"]=mesh()
 sball(Z,Vector3(.33,.33,.20),.95,"d9d7d0","wreck_bag",Z,22)
 out["bag"]=mesh()
 for k in [-1.,1.]:lower(k)
 out["prow"]=mesh()
 for k in [-1.,1.]:
  door(k)
  part_out("door" if k<0. else "doorR",Vector3(1.24*k,1.75,-4.66))
  lamp(k)
  mirror(k)
  part_out("mirrorL" if k<0. else "mirrorR",Vector3(1.20*k,2.72,-4.64))
 hood()
 part_out("hood",Vector3(0,2.12,-5.0))
 for k in [-1.,1.]:
  corner(k)
  part_out("cornerL" if k<0. else "cornerR",Vector3(1.16*k,1.60,-4.72))
 grille()
 part_out("grille",Vector3(0,1.9,-4.98))
 bumper()
 part_out("bumper",Vector3(0,.93,-4.78))
 patch(sk,[windloop(0.,.06)],.06,Color(1,0,0),"tr_glass",-.006,.004,.010)
 out["glass"]=mesh()
 patch(sk,[windloop(.02,.06)],.06,Color(1,0,0),"wreck_pane",-.012,0.)
 out["web"]=mesh()
 chassis()
 out["rig"]=mesh()
 roofbar()
 out["bar"]=mesh()
 bull()
 out["bull"]=mesh()
 beacons()
 out["beacon_base"]=mesh()
 cyl(Vector3(0,.075,0),.074,.13,"ff9a1c","flasher",U,18,.062)
 out["beacon"]=mesh()
 out["sk"]=sk
 return out
# ---- кабина без отделяемых деталей
func windloop(d:=0.,step:=.09)->PackedVector2Array:
 var tp:float=TOP[type]
 var x:float=[1.165,1.145,1.12][type]
 var l:=sym([Vector2(0,2.235),Vector2(.7,2.245),Vector2(x,2.285),Vector2(x-.012,tp-.02),Vector2(.6,tp),Vector2(0,tp)],[.2,.4,.10,.09,.4,.2],step,6)
 return l if d==0. else inset(l,d)
func body():
 var rf:float=ROOF[type]
 var hole:=windloop(-.014)
 # маска лобового стекла со стойками, единая штамповка
 var mask:=sym([Vector2(0,2.135),Vector3(dz(2.135)-.009,2.135,0),Vector3(dz(2.7)-.009,2.7,0),Vector3(dz(rf-.01)-.009,rf-.012,0),Vector2(0,rf-.012)],[0.,.02,0.,.02,0.],.10)
 patch(sk,[mask,hole],.055,PNT,"tr_paint",0.,.006,.03)
 # пластиковое жабо с решёткой под стеклом
 strip(sk,line2(Vector2(-1.17,2.165),Vector2(1.17,2.165),22),[Vector2(-.028,.0),Vector2(-.024,.016),Vector2(.0,.021),Vector2(.045,.017),Vector2(.066,.004)],PLA,"tr_trim")
 for i in 34:
  var t:=(i-16.5)*.062
  chip(sk.at(t,2.176,.0235),Vector3(-.020,0,0),Vector3(0,.0068,.0022),"060607")
 var vm:float=TAB[type][-1][0]
 # крыша целиком: от линии дверей до начала купола
 var rl:=[Vector2(0,rf)]
 for i in 9:rl.append(Vector3(-2.372,lerpf(rf,vm,i/8.),0))
 rl.append(Vector2(0,vm))
 var rc:=sym(rl,0.,.16,3)
 patch(sk,[rc,marker(-1.,0.),marker(1.,0.)],.085,PNT,"tr_paint",0.,.006,.03)
 for k in [-1.,1.]:
  var ml:=marker(k,.004)
  rim(sk,ml,[Vector2(0.,-.001),Vector2(.004,-.022)],GLO,"tr_trim")
  patch(sk,[inset(ml,.003)],.05,Color("7c8184" if type!=1 else "a86a20",4./16.),"tr_lamp",-.010,0.)
 dome(vm)
 back(rf,vm)
 visor_shade()
 for k in [-1.,1.]:side(k)
 # швы
 var lz:=[]
 for i in 17:lz.append(Vector2((i-8)/8.*sk.tz(-2.38,rf-.005),rf-.005))
 seam(lz)
 for k in [-1.,1.]:
  seam([Vector2(k*sk.tz(dz(1.0),1.0),1.0),Vector2(k*sk.tz(dz(2.1),2.1),2.1),Vector2(k*sk.tz(dz(2.7),2.7),2.7),Vector2(k*sk.tz(dz(rf),rf),rf)])
  seam([Vector2(k*sk.tz(-3.42,1.16),1.16),Vector2(k*sk.tz(-3.42,rf),rf)])
  seam([Vector2(k*sk.tz(-4.72,1.18),1.18),Vector2(k*sk.tz(-2.38,1.18),1.18)])
 seam([Vector2(-1.38,2.128),Vector2(1.38,2.128)])
 seam([Vector2(-1.38,1.018),Vector2(1.38,1.018)])
 cabin_inside(rf)
 plate_deck()
func marker(k:float,d:float)->PackedVector2Array:
 var p:Array=[[.80,3.47],[.84,3.50],[.72,3.235]][type]
 var w:float=[.135,.10,.07][type]
 var l:=rnd([Vector2(k*(p[0]-w),p[1]-.028),Vector2(k*(p[0]+w),p[1]-.012),Vector2(k*(p[0]+w*.95),p[1]+.036),Vector2(k*(p[0]-w*.8),p[1]+.030)],.014,.09,3)
 return l if d==0. else inset(l,d)
func dome(vm:float):
 var n:=44
 var rows:=[]
 var tl:=sk.tz(-2.372,vm)
 for r in 13:
  var f:=1.-r/12.
  var row:=PackedVector3Array()
  for i in n+1:
   var p:=sk.at(lerpf(-tl,tl,float(i)/n),vm)
   var q:=Vector3(0,p.y,maxf(p.z,-3.35)).lerp(p,f)
   q.y=p.y+.028*(1.-f*f)
   row.append(q)
  rows.append(row)
 grid(rows,PNT,"tr_paint",true)
 var y:float=sk.Y[sk.cnt-1]
 # люк крыши, антенны, пневмосигналы
 bb(Vector3(0,y+.030,-3.55),Vector3(.74,.045,.60),GLO,"tr_trim",Z,.02)
 bb(Vector3(0,y+.052,-3.55),Vector3(.62,.012,.48),Color(.05,.055,.06,.75),"tr_trim",Z,.006)
 for k in [-1.,1.]:
  pipe(curve([Vector3(.86*k,y-.01,-4.0),Vector3(.862*k,y+.10,-3.985),Vector3(.866*k,y+.46,-3.94)],3),.006,BLK,"tr_trim",6)
  cyl(Vector3(.86*k,y,-4.0),.026,.05,BLK,"tr_trim",U,10,.014)
  if type!=0:
   lathe(Vector3(.40*k,y+.075,-4.0),-B,PackedVector2Array([Vector2(-.18,.018),Vector2(.05,.022),Vector2(.16,.036),Vector2(.22,.062),Vector2(.225,.064),Vector2(.225,.064),Vector2(.215,.055),Vector2(.05,.012)]),"d8dcde","tr_chrome",18)
   bb(Vector3(.40*k,y+.03,-3.98),Vector3(.05,.05,.05),BLK)
 deflector(y)
func deflector(y:float):
 # дефлектор за куполом поднимает поток к кромке прицепа
 if type==1:return
 var x1:float=[.98,.99,.96][type]
 var z0:float=[-3.28,-3.05,-3.95][type]
 var rise:float=[.135,.0,.43][type]
 var rows:=[]
 for i in 9:
  var f:=i/8.
  var row:=PackedVector3Array()
  var h:=rise*(1.-pow(1.-f,2.2))+.004
  var n:=22
  for j in n+1:
   var a:=lerpf(-1.,1.,float(j)/n)
   var e:=pow(absf(a),5. if type==0 else 3.6)
   var xx:=x1*lerpf(.80,1.,sqrt(f))
   row.append(Vector3(a*xx,y-.05+(h+.05)*(1.-e*e)+(0. if absf(a)<1. else -.02),lerpf(z0,-2.30,f)+.16*e*(1.-f)))
  rows.append(row)
 grid(rows,PNT,"tr_paint",true)
 bb(Vector3(0,y+rise-.012,-2.29),Vector3(x1*1.72,.03,.03),BLK)
 var bk:=PackedVector2Array()
 for p in rows[8]:bk.append(Vector2(p.x,p.y))
 bk.append(Vector2(x1,y-.12))
 bk.append(Vector2(-x1,y-.12))
 prism(bk,Vector3(0,0,-2.31),Basis.IDENTITY,.01,FRM,"tr_trim",0.,.5,1)
 for k in [-1.,1.]:bb(Vector3(k*.55,y+rise*.45,-2.42),Vector3(.03,rise*.9,.03),FRM)
func back(rf:float,vm:float):
 var poly:=PackedVector2Array()
 var vs:=[1.17,1.6,2.15,2.7,rf,lerpf(rf,vm,.3),lerpf(rf,vm,.55),lerpf(rf,vm,.75),lerpf(rf,vm,.9),vm]
 for v in vs:
  var p:=sk.at(sk.tz(-2.372,v),v,-.003)
  poly.append(Vector2(p.x,p.y))
 poly.append(Vector2(0,sk.Y[sk.cnt-1]+.026))
 for i in range(vs.size()-1,-1,-1):poly.append(Vector2(-poly[i].x,poly[i].y))
 prism(poly,Vector3(0,0,-2.375),Basis.IDENTITY,.012,Color(.62,.62,.62,1),"tr_paint",0.,.5,3)
 for i in 5:bb(Vector3((i-2)*.42,2.3,-2.362),Vector3(.05,1.9,.018),Color(.5,.5,.5,1),"tr_paint",Z,.007)
 bb(Vector3(0,1.42,-2.33),Vector3(1.5,.34,.07),FRM,"tr_trim",Z,.02)
 bb(Vector3(-.45,1.42,-2.29),Vector3(.30,.24,.03),BLK,"tr_trim",Z,.01)
 # боковые обтекатели за кабиной с петлями и резиновой кромкой
 for k in [-1.,1.]:
  var hi:=lerpf(rf,vm,.42)
  var l:=L(k,[Vector3(-2.352,1.14,0),Vector3(-1.985,1.10,0),Vector3(-1.96,2.4,0),Vector3(-1.985,hi-.10,0),Vector3(-2.05,hi,0),Vector3(-2.352,hi,0)],[.01,.05,.0,.05,.05,.01],.14)
  patch(sk,[l],.15,PNT,"tr_paint",-.002,.006,.016)
  patch(sk,[l],.3,FRM,"tr_trim",-.018,0.,0.,true)
  for v in [1.5,2.2,2.9]:cyl(sk.at(k*sk.tz(-2.35,v),v,-.03),.014,.12,BLK,"tr_trim",U,8)
  bb(Vector3(k*1.236,1.95,-1.972),Vector3(.022,1.60,.03),BLK,"tr_trim",Vector3(0,0,k*.006),.01)
func visor_shade():
 var v0:float=[3.235,3.24,3.075][type]
 var x:float=[1.15,1.14,1.04][type]
 var d:float=[.205,.20,.105][type]
 var c=[GLO,Color(.04,.042,.045,.78),PNT][type]
 var key:String="tr_paint" if type==2 else "tr_trim"
 # козырёк незамкнутым профилем: нижняя грань, кромка, верхняя грань
 var pr:=[Vector2(.040,.004),Vector2(.0,d*.45),Vector2(-.060,d*.90),Vector2(-.085,d),Vector2(-.085,d),Vector2(-.076,d+.008),Vector2(-.076,d+.008),Vector2(-.02,d*.86),Vector2(.05,d*.48),Vector2(.105,.02),Vector2(.112,.0)]
 var path:=PackedVector2Array()
 for i in 27:
  var a:=(i-13)/13.
  path.append(Vector2(a*x,v0+.022*(1.-a*a)*(1. if type!=2 else .5)))
 strip(sk,path,pr,c,key)
 for k in [-1.,1.]:
  for j in 2:bb(sk.at(k*(.22+.55*j),v0+.0,d*.3),Vector3(.022,.02,d*.6),BLK,"tr_trim",Vector3(-.5,0,0),.006)
 if type==1:
  for i in 5:
   var p:=sk.at((i-2)*.40,v0+.10,.055)
   bb(p,Vector3(.17,.036,.05),BLK,"tr_trim",Vector3(.25,0,0),.012)
   bb(p+Vector3(0,-.002,-.024),Vector3(.145,.022,.010),Color("ffb04a",4./16.),"tr_lamp",Vector3(.25,0,0),.004)
func side(k:float):
 var rf:float=ROOF[type]
 var o:=L(k,[Vector3(-3.412,1.195,0),Vector3(-2.372,1.195,0),Vector3(-2.372,2.2,0),Vector3(-2.372,rf-.012,0),Vector3(-3.412,rf-.012,0)],[.02,.006,0.,.006,.02],.14)
 var hatch:=L(k,[Vector3(-3.30,1.28,0),Vector3(-2.56,1.28,0),Vector3(-2.56,1.86,0),Vector3(-3.30,1.86,0)],.045,.13)
 var win:=[]
 if type==1:win=[Vector3(-3.22,2.38,0),Vector3(-2.80,2.38,0),Vector3(-2.80,2.93,0),Vector3(-3.22,2.93,0)]
 if type==2:win=[Vector3(-3.20,2.32,0),Vector3(-2.72,2.36,0),Vector3(-2.80,2.86,0),Vector3(-3.20,2.86,0)]
 if type==0:win=[Vector3(-2.72,2.32,0),Vector3(-2.52,2.32,0),Vector3(-2.52,3.0,0),Vector3(-2.72,2.92,0)]
 var wl:=L(k,win,.10 if type==2 else .04,.10,6)
 patch(sk,[o,hatch,wl],.085,PNT,"tr_paint",0.,.006,.03)
 patch(sk,[inset(hatch,.013)],.085,PNT,"tr_paint",0.,.006,.03)
 rim(sk,hatch,[Vector2(-.005,-.024),Vector2(.03,-.024)],"060607")
 bb(sk.at(k*sk.tz(-2.93,1.80),1.80,.003),Vector3(.016,.034,.16),BLK,"tr_trim",Z,.006)
 cyl(sk.at(k*sk.tz(-2.72,1.80),1.80,.004),.013,.010,"9a9ea0","tr_metal",X,10)
 if type!=0:
  rim(sk,wl,[Vector2(-.012,-.004),Vector2(-.010,.005),Vector2(.012,.004),Vector2(.018,-.012)],BLK)
  patch(sk,[wl],.18,Color(.5,0,0),"tr_glass",-.008,0.)
  patch(sk,[wl],.4,"26282b","tr_trim",-.05,0.)
 else:
  rim(sk,wl,[Vector2(-.004,.001),Vector2(.0,.004),Vector2(.010,-.03)],BLK)
  patch(sk,[wl],.4,"0a0b0c","tr_trim",-.032,0.)
  for i in 11:
   var v:=2.37+i*.054
   bb(sk.at(k*sk.tz(-2.62,v),v,-.010),Vector3(.030,.008,.17),PLA,"tr_trim",Vector3(0,0,-.55*k),.003)
 # внутренняя обивка борта, видна через стёкла
 var inn:=L(k,[Vector3(-4.62,1.15,0),Vector3(-2.40,1.15,0),Vector3(-2.40,rf-.02,0),Vector3(-4.50,rf-.02,0)],.0,.4)
 patch(sk,[inn,doorwin(k,-.02)],.4,"3b3c3e","tr_trim",-.055,0.,0.,true)
 # водосток над дверью
 strip(sk,span(k*sk.tz(-4.50,rf-.018),k*sk.tz(-2.42,rf-.018),rf-.018,8),[Vector2(-.010,.0),Vector2(-.008,.012),Vector2(.008,.012),Vector2(.012,.0)],BLK)
 var a:=Basis(Vector3(0,0,-k),U,Vector3(k,0,0))
 decal(["b540","b610","b480"][type],sk.at(k*sk.tz(-2.93,2.06),2.06,.0035),Vector2(.46,.132),a)
 decal("fleet",sk.at(k*sk.tz(-2.93,1.56),1.56,.0035),Vector2(.58,.077),a,"ffffff" if type!=2 else "2b333b")
func doorwin(k:float,d:=0.)->PackedVector2Array:
 var tp:float=TOP[type]-.035
 var f:=.075
 var z1:float=[-3.535,-3.53,-3.56][type]
 var pts:Array
 if type==0:pts=[Vector3(dz(2.0)+f,1.97,0),Vector3(-4.24,1.99,0),Vector3(-4.05,2.16,0),Vector3(z1,2.17,0),Vector3(z1,tp,0),Vector3(dz(tp)+f,tp,0)]
 elif type==1:pts=[Vector3(dz(2.0)+f,2.02,0),Vector3(-4.12,2.05,0),Vector3(-3.92,2.12,0),Vector3(z1,2.12,0),Vector3(z1,tp,0),Vector3(dz(tp)+f,tp,0)]
 else:pts=[Vector3(dz(2.0)+f,2.05,0),Vector3(-4.2,2.05,0),Vector3(-3.9,2.08,0),Vector3(z1,2.12,0),Vector3(z1-.05,tp,0),Vector3(dz(tp)+f+.03,tp,0)]
 var r:=[.05,.10,.10,.05,.05,.05]
 if type==2:r=[.10,.1,.1,.14,.14,.12]
 var l:=L(k,pts,r,.12,5)
 return l if d==0. else inset(l,d)
func door(k:float):
 var rf:float=ROOF[type]
 var o:=L(k,[Vector3(dz(1.19)+.006,1.195,0),Vector3(-3.428,1.195,0),Vector3(-3.428,rf-.012,0),Vector3(dz(rf)+.006,rf-.012,0),Vector3(dz(2.7)+.006,2.7,0),Vector3(dz(2.0)+.006,2.0,0)],[.02,.03,.05,.05,0.,0.],.11)
 var w:=doorwin(k)
 patch(sk,[o,w],.058,PNT,"tr_paint",0.,.006,.035)
 patch(sk,[w],.09,Color(.5,0,0),"tr_glass",-.012,0.)
 rim(sk,w,[Vector2(-.014,.0),Vector2(-.013,.006),Vector2(-.002,.007),Vector2(.006,.003),Vector2(.010,-.014)],BLK)
 # направляющая форточки
 var zq:=dz(2.5)+.34
 if type!=1:
  var h:float=TOP[type]-2.05
  strip(sk,span(k*sk.tz(zq,2.0),k*sk.tz(zq+.03,2.0),2.0,1),[Vector2(.02,-.012),Vector2(.02,.001),Vector2(.02,.001),Vector2(h*.5,.001),Vector2(h,.001),Vector2(h,.001),Vector2(h,-.012)],BLK,"tr_trim",false)
 # ручка в нише
 var hy:=1.43
 var hz:=-3.62
 var n:=L(k,[Vector3(hz-.13,hy-.055,0),Vector3(hz+.13,hy-.055,0),Vector3(hz+.13,hy+.055,0),Vector3(hz-.13,hy+.055,0)],.03,.1)
 patch(sk,[n],.2,"08090a","tr_trim",.002,.004,.01)
 rim(sk,n,[Vector2(-.006,.0),Vector2(-.002,.008),Vector2(.006,.003)],BLK)
 var hp:=sk.at(k*sk.tz(hz,hy),hy,0.)
 pipe(curve([hp+Vector3(k*.004,.018,-.11),hp+Vector3(k*.030,.018,-.085),hp+Vector3(k*.034,.018,0),hp+Vector3(k*.030,.018,.085),hp+Vector3(k*.004,.018,.11)],3),.012,PNT if type==0 else BLK,"tr_paint" if type==0 else "tr_trim",7,true,1.5)
 cyl(hp+Vector3(k*.006,-.030,.095),.011,.010,"a8acae","tr_metal",X,10)
 # молдинг и номер
 var pa:=span(k*sk.tz(dz(1.27)+.03,1.262),k*sk.tz(-3.45,1.262),1.262,8)
 strip(sk,pa,[Vector2(-.045,.0),Vector2(-.040,.012),Vector2(.030,.014),Vector2(.040,.0)],PLA)
 if type==1:strip(sk,pa,[Vector2(.044,.0),Vector2(.046,.012),Vector2(.056,.012),Vector2(.060,.0)],"d2d6d8","tr_chrome")
 decal("unit",sk.at(k*sk.tz(-4.35,1.60),1.60,.0035),Vector2(.17,.066),Basis(Vector3(0,0,-k),U,Vector3(k,0,0)),"ffffff" if type!=2 else "2b333b")
 # изнанка, чтобы оторванная дверь не была плёнкой
 patch(sk,[inset(o,.02),inset(w,-.02)],.10,"3b3c3e","tr_trim",-.05,0.,0.,true)
 rim(sk,inset(o,.004),[Vector2(0.,-.03),Vector2(.018,-.05)],BLK)
func lower(k:float):
 # подножка перед колесом: рамка, ниша, рифлёные ступени
 var f:=L(k,[Vector3(-4.665,.33,0),Vector3(-4.352,.33,0),Vector3(-4.352,1.172,0),Vector3(-4.665,1.172,0)],[.03,.03,.01,.01],.12)
 var hl:=L(k,[Vector3(-4.635,.42,0),Vector3(-4.385,.42,0),Vector3(-4.385,1.135,0),Vector3(-4.635,1.135,0)],.025,.14)
 var c=PNT if type!=1 else PLA
 var key:="tr_paint" if type!=1 else "tr_trim"
 patch(sk,[f,hl],.07,c,key,0.,.006,.03)
 rim(sk,hl,[Vector2(0.,-.004),Vector2(.002,-.215)],"17191b")
 patch(sk,[hl],.4,"131517","tr_trim",-.21,0.)
 for j in 3:
  var y:float=[.435,.685,.925][j]
  var w:float=[.20,.17,.14][j]
  var cx:=k*(1.236-w*.5-.004*j)
  bb(Vector3(cx,y,-4.51),Vector3(w,.034,.246),"6d7276","tr_metal",Z,.008)
  for i in 6:
   for q in 3:chip(Vector3(cx+k*(q-1)*w*.29,y+.0176,-4.51+(i-2.5)*.036),X*w*.10,Vector3(0,0,-.010),"0b0c0d")
  bb(Vector3(k*(1.238-.004*j),y,-4.51),Vector3(.012,.030,.246),"d5a32a" if j==0 and type==1 else "4b5054","tr_metal",Z,.004)
 # крыло с настоящей аркой
 var arc:=[Vector3(-4.337,1.172,0),Vector3(-4.337,.44,0),Vector3(-4.292,.44,0)]
 var rr:=[.01,.03,.0]
 for i in 13:
  var a:=PI*(1.02-1.04*i/12.)
  arc.append(Vector3(-3.65+.637*cos(a),.513+.637*sin(a),0))
  rr.append(0.)
 arc.append(Vector3(-3.008,.40,0))
 arc.append(Vector3(-2.90,.40,0))
 arc.append(Vector3(-2.90,1.172,0))
 rr.append_array([.0,.03,.01])
 patch(sk,[L(k,arc,rr,.06)],.06,c,key,0.,.006,.03)
 # накладка арки и подкрылок
 var rows:=[]
 for i in 25:
  var a:=PI*(1.08-1.16*i/24.)
  var d:=Vector3(0,sin(a),cos(a))
  var row:=PackedVector3Array()
  for e in [[.672,1.249],[.668,1.264],[.655,1.270],[.655,1.270],[.622,1.268],[.612,1.255],[.612,1.255],[.612,.72]]:row.append(Vector3(0,.513,-3.65)+d*e[0]+X*k*e[1])
  rows.append(row)
 grid(rows,PLA,"tr_trim",k>0.)
 # боковина за колесом до заднего края кабины
 var g:=L(k,[Vector3(-2.885,.40,0),Vector3(-2.372,.40,0),Vector3(-2.372,1.172,0),Vector3(-2.885,1.172,0)],[.03,.02,.006,.01],.14)
 patch(sk,[g],.09,PNT if type==0 else PLA,"tr_paint" if type==0 else "tr_trim",-.002,.006,.03)
 if type!=0:
  for i in 7:bb(sk.at(k*sk.tz(-2.63,.55+i*.066),.55+i*.066,.004),Vector3(.014,.018,.36),"0d0e10","tr_trim",Z,.005)
 bb(sk.at(k*sk.tz(-2.63,1.08),1.08,.010),Vector3(.020,.036,.105),Color("ffa02c",4./16.),"tr_lamp",Z,.006)
 bb(Vector3(k*1.0,.44,-2.935),Vector3(.42,.46,.012),BLK,"tr_trim",Vector3(.05,0,0),.004)
func plate_deck():
 bb(Vector3(0,1.165,-3.5),Vector3(2.36,.05,2.24),"0c0d0e","tr_trim")
 for k in [-1.,1.]:
  for z in [-4.55,-2.52]:
   cyl(Vector3(k*.62,1.04,z),.07,.17,BLK,"tr_trim",U,12)
   bb(Vector3(k*.62,.94,z),Vector3(.18,.05,.18),FRM)
func cabin_inside(rf:float):
 # то, что видно сквозь стёкла: торпедо, кресла, водитель, шторка спальника
 var dk:="26282b"
 bb(Vector3(0,2.02,-4.60),Vector3(2.20,.36,.50),"1b1d20","tr_trim",Z,.09)
 bb(Vector3(-.61,2.20,-4.52),Vector3(.62,.12,.30),"141518","tr_trim",Z,.05)
 bb(Vector3(0,rf-.06,-3.5),Vector3(2.2,.03,2.2),"4a4a4a","tr_trim",Z,.01)
 bb(Vector3(0,1.21,-3.5),Vector3(2.3,.03,2.2),"151617","tr_trim",Z,.01)
 var rows:=[]
 for i in 45:
  var x:=lerpf(-1.12,1.12,i/44.)
  rows.append(PackedVector3Array([Vector3(x,1.25,-2.98+.03*sin(i*1.9+.4)),Vector3(x,rf-.1,-2.98+.022*sin(i*1.9))]))
 grid(rows,"4d4640" if type==2 else "33373d","tr_trim",false)
 for k in [-1.,1.]:
  var x:float=.61*k
  sball(Vector3(x,2.36,-3.43),Vector3(.26,.42,.09),.45,dk,"tr_trim",Vector3(.10,0,0),7)
  sball(Vector3(x,2.88,-3.40),Vector3(.15,.13,.06),.5,dk,"tr_trim",Vector3(.10,0,0),6)
  sball(Vector3(x,1.97,-3.68),Vector3(.27,.10,.28),.5,dk,"tr_trim",Z,6)
  bb(Vector3(x,rf-.17,-4.62),Vector3(.86,.20,.018),"57585a","tr_trim",Vector3(-.35,0,0),.006)
func helm():
 # руль снаружи: свой узел с началом в центре обода, ось к водителю по Z. Сам водитель приходит из people.gd
 ring(Z,.216,.0165,BLK,"tr_trim",B,40,8)
 lathe(Vector3(0,0,-.030),B,PackedVector2Array([Vector2(-.02,.0),Vector2(-.015,.070),Vector2(.012,.078),Vector2(.026,.060),Vector2(.030,.0)]),"17191b","tr_trim",20)
 for a in [0.,PI,-PI*.5]:
  var d:=Vector3(cos(a),sin(a),0)
  bb(d*.140-B*.016,Vector3(.150,.040,.012),"1d2023","tr_trim",Vector3(0,0,a),.005)
func column():
 pipe([Vector3(-.61,2.385,-4.215),Vector3(-.61,2.10,-4.45)],.036,BLK,"tr_trim",9)
func frit():
 # чёрная кайма и уплотнитель лобового
 var l:=windloop(0.,.09)
 rim(sk,l,[Vector2(-.016,-.008),Vector2(-.013,.003),Vector2(-.004,.004),Vector2(.004,-.005)],BLK)
 rim(sk,l,[Vector2(.0,-.014),Vector2(.045,-.014)],Color(.012,.012,.014,.75))
 strip(sk,line2(Vector2(-1.05,2.27),Vector2(1.05,2.27),18),[Vector2(-.02,-.0135),Vector2(.055,-.0135)],Color(.012,.012,.014,.75),"tr_trim",false)
 bb(sk.at(0,TOP[type]-.07,-.03),Vector3(.14,.10,.03),BLK,"tr_trim",Z,.01)
# ---- передок
func hood():
 var o:=sym([Vector2(0,1.030),Vector2(.80,1.030),Vector2(.815,2.115),Vector2(0,2.115)],[0.,.03,.03,0.],.075)
 patch(sk,[o]+grillloops(0.),.05,PNT,"tr_paint",0.,.007,.035)
 if type==1:badge(sk,"VARDE",0.,1.995,.105,.052,.024,"dfe3e5")
 if type==2:badge(sk,"LYRA",0.,1.965,.098,.085,.021,"d9dcdd")
func corner(k:float):
 # угловая панель с направляющим каналом воздуха, отдельная деталь
 var e:=L(k,[Vector2(.830,1.030),Vector3(dz(1.03)-.008,1.030,0),Vector3(dz(2.0)-.008,2.115,0),Vector2(.845,2.115)],[.03,.02,.02,.03],.08)
 var loops:=[e]
 var s:PackedVector2Array
 if type==0:s=L(k,[Vector2(.93,1.16),Vector2(1.17,1.24),Vector2(1.20,1.86),Vector2(1.10,1.86)],.03,.09)
 if type==1:s=L(k,[Vector2(.97,1.12),Vector2(1.18,1.12),Vector2(1.18,1.52),Vector2(.97,1.44)],.035,.09)
 if type!=2:loops.append(s)
 patch(sk,loops,.05,PNT,"tr_paint",0.,.007,.03)
 patch(sk,[e],.12,"3b3c3e","tr_trim",-.030,0.,0.,true)
 if type!=2:
  rim(sk,s,[Vector2(.0,-.002),Vector2(.004,-.05)],BLK)
  patch(sk,[s],.3,"070808","tr_trim",-.05,0.)
  for i in 7:
   var v:float=(1.24+i*.092) if type==0 else (1.165+i*.052)
   var t0:float=(lerpf(.955,1.105,i/6.) if type==0 else .975)
   strip(sk,span(k*t0,k*1.185,v,3),[Vector2(-.010,-.045),Vector2(-.018,-.006),Vector2(-.018,-.006),Vector2(-.012,-.004),Vector2(-.002,-.045)],PLA,"tr_trim",false)
func grillloops(d:float)->Array:
 var r:=[]
 if type==0:r=[sym([Vector2(0,1.075),Vector2(.655,1.075),Vector2(.735,2.075),Vector2(0,2.075)],[0.,.06,.05,0.],.08)]
 elif type==1:
  for k in [-1.,1.]:r.append(rnd([Vector2(k*.050,1.075),Vector2(k*.60,1.075),Vector2(k*.655,1.30),Vector2(k*.655,1.885),Vector2(k*.050,1.885)],[.045,.09,.2,.06,.045],.08))
 else:
  for i in 5:
   var y:=1.175+i*.162
   var w:float=.60+.016*i
   r.append(rnd([Vector2(-w,y-.042),Vector2(w,y-.042),Vector2(w,y+.042),Vector2(-w,y+.042)],.041,.085,6))
 if d!=0.:
  for i in r.size():r[i]=inset(r[i],d)
 return r
func grille():
 var ls:=grillloops(.004)
 for l in ls:
  rim(sk,l,[Vector2(0.,-.004),Vector2(.003,-.095)],"0b0c0d")
  patch(sk,[l],.16,Color(.05,.05,.05,.2),"tr_trim",-.090,0.,0.,false,1)
 if type==0:
  # верхняя глянцевая панель с маркой
  var np:=sym([Vector2(0,1.862),Vector2(.700,1.862),Vector2(.718,2.060),Vector2(0,2.060)],[0.,.03,.03,0.],.08)
  patch(sk,[np],.08,GLO,"tr_trim",-.010,.006,.04)
  badge(sk,"FALK",0.,1.965,.108,.062,.026,"e2e6e8","tr_chrome",-.006)
  # лезвия с переломом к углам и хромом по верхней кромке
  for i in 6:
   var y:=1.135+i*.128
   var w:=.655+.080*(y-1.075)
   var pa:=PackedVector2Array()
   for j in 23:
    var a:=(j-11)/11.
    pa.append(Vector2(a*w,y+.052*smoothstep(.62,1.,absf(a))-.010*(1.-absf(a))))
   strip(sk,pa,[Vector2(-.040,-.080),Vector2(-.036,-.020),Vector2(-.030,-.006),Vector2(-.030,-.006),Vector2(.018,.004),Vector2(.018,.004),Vector2(.030,-.012),Vector2(.044,-.080)],Color(.085,.09,.095,.86),"tr_trim",false)
   strip(sk,pa,[Vector2(.012,.0),Vector2(.013,.009),Vector2(.013,.009),Vector2(.026,.007),Vector2(.026,.007),Vector2(.030,-.010)],"d6dadd","tr_chrome",false)
 elif type==1:
  var bare:=grillloops(0.)
  for u in 2:
   var k:=u*2.-1.
   rim(sk,bare[u],[Vector2(-.020,.001),Vector2(-.017,.013),Vector2(-.004,.018),Vector2(.008,.012),Vector2(.014,-.03)],"d8dcde","tr_chrome")
   for i in 13:
    var t:float=k*(.095+i*.0425)
    var y0:=1.09+maxf(0.,(absf(t)-.57)*2.6)
    # вертикальные рейки: хромированный торец, чёрные бока в глубину
    var face:=[]
    var web:=[]
    for j in 8:
     var v:=lerpf(y0,1.872,j/7.)
     face.append(PackedVector3Array([sk.at(t-.0062,v,-.008),sk.at(t-.0042,v,.003),sk.at(t+.0042,v,.003),sk.at(t+.0062,v,-.008)]))
     if j%7==0:web.append(PackedVector3Array([sk.at(t-.0056,v,-.075),sk.at(t-.0056,v,-.008),sk.at(t-.0056,v,-.008),sk.at(t+.0056,v,-.008),sk.at(t+.0056,v,-.008),sk.at(t+.0056,v,-.075)]))
    grid(face,"d3d7da","tr_chrome",true)
    grid(web,"0d0e10","tr_trim",true)
   for v in [1.34,1.61]:strip(sk,span(k*.06,k*.64,v,8),[Vector2(-.008,-.075),Vector2(-.008,-.050),Vector2(.008,-.050),Vector2(.008,-.075)],BLK,"tr_trim",false)
 else:
  var bare:=grillloops(0.)
  for i in 5:
   var y:=1.175+i*.162
   rim(sk,bare[i],[Vector2(-.018,.001),Vector2(-.014,.012),Vector2(-.003,.015),Vector2(.006,.008),Vector2(.010,-.03)],"d8d6cf","tr_chrome")
   for j in 2:
    var w:=.565+.016*i
    strip(sk,span(-w,w,y-.013+j*.027,14),[Vector2(-.006,-.06),Vector2(-.008,-.012),Vector2(-.002,-.006),Vector2(.004,-.012),Vector2(.004,-.06)],PLA,"tr_trim",false)
func lamploop(k:float,d:=0.,st:=.07)->PackedVector2Array:
 var l:PackedVector2Array
 if type==0:l=L(k,[Vector2(.665,.665),Vector2(1.03,.69),Vector2(1.27,.80),Vector2(1.315,.965),Vector2(1.10,.945),Vector2(.70,.83)],[.03,.09,.03,.025,.1,.03],st)
 elif type==1:l=L(k,[Vector2(.70,.675),Vector2(1.20,.695),Vector2(1.275,.975),Vector2(.70,.955)],[.035,.05,.035,.035],st)
 else:l=L(k,[Vector2(.70,.565),Vector2(1.085,.565),Vector2(1.115,.975),Vector2(.72,.975)],[.08,.08,.09,.08],st,6)
 return l if d==0. else inset(l,d)
func bulb(t:float,v:float,r:float,off:float,proj:bool):
 # модуль фары: хромированный отражатель, линза, источник
 var sg:=14 if r<.06 else 22
 var c:=sk.at(t,v,off)
 var n:=(sk.N+Vector3(0,0,-1.2)).normalized()
 lathe(c,n,PackedVector2Array([Vector2(.030,r*1.02),Vector2(.030,r*.90),Vector2(.030,r*.90),Vector2(.004,r*.72),Vector2(-.022,r*.36),Vector2(-.028,.001)]),"d2d6d9","tr_chrome",sg)
 lathe(c,n,PackedVector2Array([Vector2(-.02,r*1.08),Vector2(.030,r*1.08),Vector2(.030,r*1.08),Vector2(.034,r*1.02),Vector2(.030,r*.94)]),"33373b","tr_chrome",sg)
 var pr:=PackedVector2Array()
 var h:float=.030 if proj else .012
 for i in 5:
  var a:=PI*.5*i/4.
  pr.append(Vector2(-.012+h*sin(a),r*(.62 if proj else .40)*cos(a)+.0005))
 lathe(c,n,pr,Color("eef4ff",5./16.),"tr_lamp",sg)
func lamp(k:float):
 var l:=lamploop(k,.004)
 var pv:=Vector3(1.05*k,.82,-4.95)
 var dk:=Color(.09,.095,.10,.80)
 var drl:=Color("f2f7ff",6./16.)
 rim(sk,l,[Vector2(-.001,-.003),Vector2(.006,-.05),Vector2(.022,-.088)],dk,"tr_trim")
 patch(sk,[inset(l,.010)],.10,dk,"tr_trim",-.082,0.)
 patch(sk,[l],.075,Color(0,0,0),"tr_glass",.001,.004,.010)
 var amb:=[]
 if type==0:
  # три линзы по диагонали и L-образный световод
  for i in 3:bulb(k*(.80+i*.135),.755+i*.026,.047,-.055,true)
  var g:=PackedVector2Array()
  for q in [[.700,.708],[.86,.716],[1.02,.726],[1.12,.765],[1.215,.822],[1.262,.90],[1.272,.945]]:g.append(Vector2(k*q[0],q[1]))
  if k<0.:g.reverse()
  strip(sk,g,[Vector2(-.010,-.05),Vector2(-.011,-.020),Vector2(-.006,-.012),Vector2(.007,-.012),Vector2(.011,-.020),Vector2(.011,-.05)],drl,"tr_lamp")
  for i in 7:amb.append([.77+i*.058,.822+i*.0165,.044,.011])
 elif type==1:
  for i in 2:
   bb(sk.at(k*(.815+i*.20),.845,-.058),Vector3(.165,.128,.03),"d2d6d9","tr_chrome",Vector3(0,-k*.10*i,0),.012)
   bulb(k*(.815+i*.20),.845,.054,-.040,true)
  for j in 2:strip(sk,span(k*.735,k*[1.17,1.225][j],[.722,.930][j],6),[Vector2(-.008,-.05),Vector2(-.009,-.018),Vector2(.009,-.018),Vector2(.009,-.05)],drl,"tr_lamp")
  strip(sk,span(k*.722,k*.740,.725,1),[Vector2(-.0,-.05),Vector2(0.,-.018),Vector2(.205,-.018),Vector2(.205,-.05)],drl,"tr_lamp",false)
  for i in 5:amb.append([1.165+.006*i,.75+i*.036,.036,.013])
 else:
  bulb(k*.905,.850,.098,-.045,false)
  bulb(k*.890,.650,.070,-.045,true)
  ring(sk.at(k*.905,.850,-.012),.103,.0065,drl,"tr_lamp",(sk.N+Vector3(0,0,-1.2)).normalized(),32,6)
  for i in 4:amb.append([1.045+.004*i,.665+i*.052,.030,.020])
 out.parts["lampL" if k<0. else "lampR"]=keyed(pv)
 for a in amb:strip(sk,span(k*a[0],k*(a[0]+a[2]),a[1],1),[Vector2(-a[3],-.022),Vector2(-a[3],-.008),Vector2(a[3],-.008),Vector2(a[3],-.022)],Color("ff7a0c",7./16.),"tr_lamp",false)
 out.blink.append(mesh_at(pv))
func bumper():
 var side_z:=-4.682
 var hs:=[sym([Vector2(0,.285),Vector2(.9,.29),Vector3(side_z,.33,0),Vector3(side_z,1.006,0),Vector2(0,1.006)],[0.,.2,.04,.02,0.],.075)]
 for k in [-1.,1.]:hs.append(lamploop(k))
 var gap:PackedVector2Array
 if type==0:gap=sym([Vector2(0,.665),Vector2(.565,.665),Vector2(.60,.925),Vector2(0,.925)],[0.,.03,.03,0.],.08)
 elif type==1:gap=sym([Vector2(0,.70),Vector2(.56,.70),Vector2(.56,.935),Vector2(0,.935)],[0.,.03,.03,0.],.08)
 else:gap=sym([Vector2(0,.60),Vector2(.52,.60),Vector2(.56,.80),Vector2(0,.80)],[0.,.05,.05,0.],.08)
 hs.append(gap)
 var fogs:=[]
 for k in [-1.,1.]:
  var f:PackedVector2Array
  if type==0:f=L(k,[Vector2(.80,.405),Vector2(1.10,.43),Vector2(1.14,.545),Vector2(.80,.50)],.022,.08)
  elif type==1:f=L(k,[Vector2(.74,.40),Vector2(1.13,.41),Vector2(1.13,.585),Vector2(.74,.585)],.03,.08)
  else:f=L(k,[Vector2(.845,.37),Vector2(.985,.37),Vector2(.985,.51),Vector2(.845,.51)],.069,.05,6)
  fogs.append(f)
  hs.append(f)
 patch(sk,hs,.055,PNT,"tr_paint",0.,.008,.035)
 # изнанка бампера: чёрный усилитель
 patch(sk,[inset(hs[0],.03)],.12,"1a1b1d","tr_trim",-.105,0.,0.,true)
 # центральный воздухозаборник
 rim(sk,inset(gap,.004),[Vector2(0.,-.003),Vector2(.004,-.085)],"0b0c0d")
 patch(sk,[gap],.2,Color(.05,.05,.05,.2),"tr_trim",-.08,0.,0.,false,1)
 for j in 2:
  var y:float=[.745,.835][j] if type!=2 else [.665,.735][j]
  var w:=.55 if type!=2 else .50
  strip(sk,span(-w,w,y,12),[Vector2(-.012,-.075),Vector2(-.020,-.018),Vector2(-.016,-.010),Vector2(.006,-.010),Vector2(.010,-.075)],PLA,"tr_trim",false)
 for i in 2:
  var k:=i*2.-1.
  var f:PackedVector2Array=fogs[i]
  rim(sk,inset(f,.003),[Vector2(-.009,.001),Vector2(-.004,.005),Vector2(.003,.001),Vector2(.010,-.055)],BLK)
  patch(sk,[f],.2,"08090a","tr_trim",-.055,0.)
  if type==2:bulb(k*.915,.44,.050,-.042,true)
  else:
   bulb(k*(.90 if type==0 else .85),.465 if type==0 else .495,.034 if type==0 else .062,-.040,true)
   bulb(k*(1.01 if type==0 else 1.02),.48 if type==0 else .495,.034 if type==0 else .062,-.040,type==0)
  patch(sk,[f],.2,Color(0,0,0),"tr_glass",-.006,0.)
 # нижний чёрный спойлер, радар, буксирные заглушки
 var te:=sk.tz(-4.70,.3)
 strip(sk,span(-te,te,.285,24),[Vector2(-.075,-.05),Vector2(-.070,.004),Vector2(-.060,.016),Vector2(-.018,.020),Vector2(.004,.010),Vector2(.008,-.01)],PLA)
 if type!=2:
  for k in [-1.,1.]:
   var x0:=.40 if type==0 else .43
   patch(sk,[L(k,[Vector2(x0,.51),Vector2(x0+.12,.51),Vector2(x0+.12,.61),Vector2(x0,.61)],.02,.1)],.2,Color(.92,.92,.92,1),"tr_paint",.003,.005,.006)
   cyl(sk.at(k*(x0+.06),.56,.007),.012,.004,"0a0b0c","tr_trim",B,8)
 cyl(sk.at(0,.625 if type!=2 else .55,.004),.040,.012,GLO,"tr_trim",B,18)
 # номер на площадке
 var pp:=sk.at(0.,.445,.018)
 var tilt:=Vector3(0,PI,0)
 bb(pp+B*.012,Vector3(.56,.150,.030),BLK,"tr_trim",tilt,.008)
 decal("plate_f",pp-B*.006,Vector2(.52,.110),tilt)
 if type==1:strip(sk,span(-.64,.64,.655,16),[Vector2(-.012,.0),Vector2(-.010,.010),Vector2(.010,.010),Vector2(.012,.0)],"d2d6d8","tr_chrome")
func mirror(k:float):
 var c=[PNT,BLK,PNT][type]
 var key:String=["tr_paint","tr_trim","tr_paint"][type]
 var hx:float=[1.495,1.50,1.485][type]
 var hz:=-4.655
 var yaw:=Vector3(0,-.14*k,0)
 var heads:=[[2.86,.33,.150],[2.345,.150,.150]] if type!=0 else [[2.87,.31,.142],[2.375,.140,.142]]
 for h in heads:
  var p:=Vector3(hx*k,h[0],hz)
  # задний срез плоский, передняя сторона обтекаемая
  sball(p,Vector3(h[2],h[1],.125),.42 if type!=2 else .55,c,key,yaw,9,func(o):return Vector3(o.x,o.y,minf(o.z*.75,.045)))
  bb(p+Vector3(0,0,.048),Vector3(h[2]*1.84,h[1]*1.86,.026),BLK,"tr_trim",yaw,.02)
  bb(p+Vector3(0,0,.064),Vector3(h[2]*1.62,h[1]*1.70,.006),"b9c2c8","tr_chrome",yaw,.002)
  if type==2:sball(p-B*.006,Vector3(h[2]*1.01,h[1]*.42,.127),.55,"dadcdc","tr_chrome",yaw,8,func(o):return Vector3(o.x,o.y,minf(o.z*.75,.0)))
 # кронштейны от стойки
 var s0:=sk.at(k*sk.tz(dz(3.05)-.035,3.05),3.05,-.004)
 var s1:=sk.at(k*sk.tz(dz(2.2)-.03,2.2),2.2,-.004)
 if type==1:
  pipe(curve([s0,Vector3(k*1.36,3.24,-4.70),Vector3(k*1.50,3.235,-4.70),Vector3(k*1.515,3.12,-4.70)],4),.021,BLK,"tr_trim",9)
  pipe(curve([s1,Vector3(k*1.36,2.125,-4.70),Vector3(k*1.50,2.13,-4.70),Vector3(k*1.515,2.24,-4.70)],4),.021,BLK,"tr_trim",9)
  pipe([Vector3(k*1.515,2.2,-4.70),Vector3(k*1.515,3.16,-4.70)],.019,BLK,"tr_trim",8)
 else:
  for e in [[s0,heads[0][0]+heads[0][1]*.62],[s1,heads[1][0]-heads[1][1]*.35]]:
   var q:=Vector3(k*(hx-.06),e[1],-4.665)
   pipe(curve([e[0],e[0].lerp(q,.5)+U*.012,q],4),.034,BLK,"tr_trim",9,false,.62)
   sball(e[0],Vector3(.045,.075,.06),.6,BLK,"tr_trim",Z,6)
 # повторитель поворота на корпусе; справа бордюрное, слева переднее обзорное зеркало
 bb(Vector3(k*(hx+.10),heads[1][0]+.02,-4.735),Vector3(.075,.016,.03),Color("ff9a2c",4./16.),"tr_lamp",Vector3(0,-.6*k,0),.006)
 if k>0.:
  var r:=sk.at(k*sk.tz(-4.30,TOP[type]),TOP[type]+.02,0.)
  pipe(curve([r,r+Vector3(.10,.05,0),r+Vector3(.17,.0,0)],3),.013,BLK,"tr_trim",7)
  sball(r+Vector3(.17,-.05,0),Vector3(.075,.075,.115),.6,BLK,"tr_trim",Z,7)
  bb(r+Vector3(.17,-.118,0),Vector3(.115,.006,.18),"b9c2c8","tr_chrome",Z,.002)
# ---- рама
func chassis():
 var c0:=PackedVector2Array([Vector2(-.04,-.135),Vector2(.04,-.135),Vector2(.04,-.127),Vector2(-.032,-.127),Vector2(-.032,.127),Vector2(.04,.127),Vector2(.04,.135),Vector2(-.04,.135)])
 for k in [-1.,1.]:
  var pr:=PackedVector2Array()
  for p in c0:pr.append(Vector2(-p.x*k,p.y))
  loft(pr,Vector3(k*.43,.865,-4.62),Vector3(k*.43,.865,-2.0),18,FRM,"tr_trim")
  rail(pr,Vector3(k*.43,.865,-2.0),Vector3(k*.43,.865,.98),FRM,"tr_trim")
  for i in 20:
   if i%3==1:continue
   for j in 2:cyl(Vector3(k*.474,.80+j*.13,-2.30+i*.165),.011,.012,"5c6165","tr_metal",X,6)
 for z in [-4.5,-2.9,-1.7,-.62,.62,.96]:bb(Vector3(0,.865,z),Vector3(.80,.20,.07 if z<.9 else .05),FRM,"tr_trim",Z,.012)
 # двигатель, КПП, кардан снизу
 engine()
 radiator()
 sball(Vector3(0,.66,-2.65),Vector3(.24,.25,.42),.7,"55595c","tr_metal",Z,8)
 cyl(Vector3(0,.62,-1.25),.058,2.1,"3c4043","tr_metal",B,14)
 for z in [-2.18,-.38]:cyl(Vector3(0,.62,z),.085,.08,"2c2f32","tr_metal",B,12)
 # настил за кабиной: рифлёный алюминий
 bb(Vector3(0,1.018,-1.66),Vector3(1.10,.018,.92),"9da1a3","tr_metal",Z,.004)
 for i in 7:
  for j in 12:
   var e:=.7 if (i+j)&1 else -.7
   chip(Vector3((i-3)*.15+(.04 if j&1 else 0.),1.0285,-2.06+j*.073),Vector3(cos(e),0,-sin(e))*.026,Vector3(-sin(e),0,-cos(e))*.006,"d4d8da","tr_metal")
 fifth()
 suspension()
 flanks()
 rear()
 coils()
 for z in [-3.65,0.]:axle(z,z<-1.)
func fifth():
 # седло: подкова с пазом, опоры, захват
 var p:=PackedVector2Array()
 for i in 15:
  var a:=PI*(1.12-1.24*i/14.)
  p.append(Vector2(.455*cos(a),.455*sin(a)*.98))
 p.append_array(PackedVector2Array([Vector2(.40,-.40),Vector2(.255,-.50),Vector2(.155,-.47),Vector2(.065,-.10),Vector2(.052,.0),Vector2(.035,.045),Vector2(-.035,.045),Vector2(-.052,.0),Vector2(-.065,-.10),Vector2(-.155,-.47),Vector2(-.255,-.50),Vector2(-.40,-.40)]))
 prism(p,Vector3(0,1.118,0.),Basis(X,Vector3(0,0,-1),U),.052,Color("33363a",.55),"tr_metal",.008)
 cyl(Vector3(0,1.147,.0),.30,.004,Color(.16,.15,.13,.80),"tr_trim",U,26)
 for k in [-1.,1.]:
  bb(Vector3(k*.40,1.045,0),Vector3(.10,.13,.36),FRM,"tr_trim",Z,.02)
  bb(Vector3(k*.43,1.0,0),Vector3(.20,.03,.74),FRM,"tr_trim",Z,.008)
  cyl(Vector3(k*.41,1.055,0),.036,.16,"777c80","tr_metal",X,14)
  bb(Vector3(k*.32,1.045,.42),Vector3(.09,.05,.32),"44484b","tr_metal",Vector3(.18,0,0),.01)
 pipe([Vector3(.30,1.08,.18),Vector3(.62,1.07,.26),Vector3(.68,1.07,.26)],.012,"b8322a","tr_trim",6)
func suspension():
 for k in [-1.,1.]:
  # рессоры спереди, пневмобаллоны сзади
  for i in 3:
   var pts:=[]
   for j in 9:
    var q:=(j-4)/4.
    pts.append(Vector3(k*.43,.58-.046*i+.085*q*q,-3.65+q*(.86-.12*i)))
   pipe(pts,.040,"33373a","tr_metal",6,true,.28)
  for z in [-.36,.42]:lathe(Vector3(k*.43,.60,z),U,PackedVector2Array([Vector2(-.11,.0),Vector2(-.11,.085),Vector2(-.08,.105),Vector2(-.03,.128),Vector2(.02,.10),Vector2(.05,.125),Vector2(.09,.118),Vector2(.12,.09),Vector2(.12,.0)]),BLK,"tr_trim",18)
  bb(Vector3(k*.43,.46,.03),Vector3(.09,.07,1.0),FRM,"tr_trim",Z,.02)
  pipe([Vector3(k*.60,.95,-.55),Vector3(k*.64,.45,-.18)],.030,"3a3e41","tr_metal",9)
  pipe([Vector3(k*.60,.80,-.74),Vector3(k*.64,.38,-.10)],.018,"888d90","tr_metal",8)
  pipe([Vector3(k*.56,.95,-3.30),Vector3(k*.66,.42,-3.56)],.030,"3a3e41","tr_metal",9)
 lathe(Vector3(0,.51,0),X,PackedVector2Array([Vector2(-.24,.10),Vector2(-.12,.17),Vector2(.0,.215),Vector2(.12,.18),Vector2(.24,.10)]),"3b3e40","tr_metal",18)
 sball(Vector3(0,.53,-.19),Vector3(.13,.13,.18),.8,"3b3e40","tr_metal",Z,8)
 pipe([Vector3(-.72,.40,-3.42),Vector3(.72,.40,-3.42)],.019,"474b4e","tr_metal",7)
func axle(z:float,front:bool):
 cyl(Vector3(0,.51,z),.066,1.72,"2d3032","tr_trim",X,14)
 for k in [-1.,1.]:
  if front:bb(Vector3(k*.70,.50,z),Vector3(.12,.26,.16),"33363a","tr_metal",Z,.03)
  cyl(Vector3(k*(.80 if front else .52),.513,z),.205,.10,"4a3f38","tr_metal",X,26)
  cyl(Vector3(k*.58,.62,z-.22),.085,.15,FRM,"tr_trim",B,14)
func tank(k:float,z0:float,z1:float,w:float,h:float,yc:float,xc:float,c):
 # бак: скруглённый прямоугольник, выпуклые донца, ленты, крышка
 var sec:=rnd([Vector2(-w*.5,-h*.5),Vector2(w*.5,-h*.5),Vector2(w*.5,h*.5),Vector2(-w*.5,h*.5)],[.12,.12,.12,.12],.4,6)
 var hoop=func(z:float,s:float):
  var row:=PackedVector3Array()
  for i in sec.size()+1:
   var p:Vector2=sec[i%sec.size()]
   row.append(Vector3(xc*k+p.x*s,yc+p.y*s,z))
  return row
 var rows:=[]
 for e in [[z0,.70],[z0+.012,.88],[z0+.035,.97],[z0+.06,1.],[z0+.06,1.],[(z0+z1)*.5,1.],[z1-.06,1.],[z1-.06,1.],[z1-.035,.97],[z1-.012,.88],[z1,.70]]:rows.append(hoop.call(e[0],e[1]))
 grid(rows,c,"tr_metal",false,Vector2.ZERO,true)
 for s in 2:
  var pl:=PackedVector2Array()
  for p in sec:pl.append(p*.70)
  prism(pl,Vector3(xc*k,yc,z0 if s==0 else z1),Basis.IDENTITY,.002,c,"tr_metal",0.,.5,2 if s==0 else 1)
 for f in [.2,.8]:
  var z:=lerpf(z0,z1,f)
  var rs:=[]
  for e in [[-.036,1.004],[-.034,1.022],[.034,1.022],[.036,1.004]]:rs.append(hoop.call(z+e[0],e[1]))
  grid(rs,"3d4145","tr_metal",false,Vector2.ZERO,true)
  bb(Vector3(xc*k,yc-h*.5-.02,z),Vector3(w*.9,.05,.09),FRM,"tr_trim",Z,.01)
  bb(Vector3(k*(xc-w*.5-.02),yc,z),Vector3(.05,h*.9,.09),FRM,"tr_trim",Z,.01)
 var cp:=Vector3(k*(xc+w*.5-.10),yc+h*.5-.045,lerpf(z0,z1,.36))
 var cn:=Vector3(k*.7,.72,0).normalized()
 lathe(cp,cn,PackedVector2Array([Vector2(-.02,.062),Vector2(.035,.062),Vector2(.045,.056),Vector2(.045,.056),Vector2(.047,.0)]),"17191b","tr_trim",18)
 bb(cp+cn*.05,Vector3(.075,.014,.018),"2a2d30","tr_trim",Basis(Quaternion(U,cn)),.004)
func flanks():
 for k in [-1.,1.]:
  var a:=Basis(Vector3(0,0,-k),U,Vector3(k,0,0))
  if type==0:
   # сплошные боковые юбки в цвет кабины
   for e in [[-2.355,-1.565],[-1.548,-.735]]:
    var l:=L(k,[Vector3(e[0],.36,0),Vector3(e[1],.36,0),Vector3(e[1],1.0,0),Vector3(e[0],1.0,0)],.03,.14)
    var st:=L(k,[Vector3(e[0]+.16,.49,0),Vector3(e[1]-.16,.49,0),Vector3(e[1]-.16,.60,0),Vector3(e[0]+.16,.60,0)],.03,.14)
    patch(sk,[l,st],.14,PNT,"tr_paint",-.004,.007,.03)
    rim(sk,st,[Vector2(0.,-.01),Vector2(.004,-.13)],BLK)
    patch(sk,[st],.3,"0c0d0e","tr_trim",-.12,0.)
    var zm:float=(e[0]+e[1])*.5
    bb(sk.at(k*sk.tz(zm,.505),.505,-.065),Vector3(.12,.02,e[1]-e[0]-.36),"6d7276","tr_metal",Z,.004)
    bb(sk.at(k*sk.tz(zm,.93),.93,.004),Vector3(.018,.034,.10),Color("ffa02c",4./16.),"tr_lamp",Z,.006)
   bb(Vector3(k*.80,.66,-1.55),Vector3(.62,.56,1.5),"34383b","tr_metal",Z,.08)
   patch(sk,[L(k,[Vector3(-1.36,.70,0),Vector3(-1.14,.70,0),Vector3(-1.14,.89,0),Vector3(-1.36,.89,0)],.04,.12)],.2,PNT,"tr_paint",.002,.005,.008)
   decal("diesel" if k<0. else "def",sk.at(k*sk.tz(-1.02,.80),.80,.003),Vector2(.13,.078),a)
   continue
  decal("diesel" if k<0. else "def",Vector3(k*1.2185,.80,-1.25 if k<0. else -1.02),Vector2(.13,.078),a)
  bb(Vector3(k*.90,1.02,-1.5),Vector3(.60,.018,.50),"9da1a3","tr_metal",Z,.004)
  if type==1:pipe(curve([Vector3(k*1.235,.36,-2.30),Vector3(k*1.262,.35,-2.0),Vector3(k*1.262,.35,-1.0),Vector3(k*1.235,.36,-.74)],4),.026,"d2d6d8","tr_chrome",10)
  else:
   for z in [-2.345,-.745]:
    patch(sk,[L(k,[Vector3(z,.34,0),Vector3(z+.09,.34,0),Vector3(z+.09,1.0,0),Vector3(z,1.0,0)],.02,.14)],.16,PNT,"tr_paint",-.004,.006,.03)
  for z in [-1.95,-1.05]:bb(Vector3(k*1.226,1.012,z),Vector3(.02,.034,.10),Color("ffa02c",4./16.),"tr_lamp",Z,.006)
 if type!=0:
  # слева большой бак, справа малый бак и бокс нейтрализатора с выхлопом
  tank(-1.,-2.24,-.76,.66,.64,.665,.885,"b9bdbf")
  tank(1.,-1.62,-.76,.66,.64,.665,.885,"b9bdbf")
  var bx:=Vector3(.90,.665,-2.02)
  bb(bx,Vector3(.60,.62,.60),"8a8f92","tr_metal",Z,.05)
  for i in 9:bb(bx+Vector3(.302,-.22+i*.055,0),Vector3(.008,.018,.46),"1c1e20","tr_trim",Z,.003)
  bb(Vector3(.90,.34,-2.02),Vector3(.52,.05,.52),FRM,"tr_trim",Z,.01)
  pipe(curve([Vector3(.75,.33,-1.86),Vector3(.95,.30,-1.80),Vector3(1.17,.28,-1.72)],4),.055,"6b6660","tr_metal",12,false)
 # ресиверы между лонжеронами
 for i in 2:lathe(Vector3(-.17+i*.34,.60,-1.35),B,PackedVector2Array([Vector2(-.42,.0),Vector2(-.41,.07),Vector2(-.37,.118),Vector2(-.34,.125),Vector2(.34,.125),Vector2(.37,.118),Vector2(.41,.07),Vector2(.42,.0)]),"3a3e41","tr_metal",18)
func rear():
 # трёхсекционные крылья ведущей оси
 for k in [-1.,1.]:
  for seg in 3:
   var a0:float=[2.86,2.02,1.05][seg]
   var a1:float=[2.08,1.11,.18][seg]
   var lift:=.006 if seg==1 else 0.
   var rows:=[]
   for i in 9:
    var a:=lerpf(a0,a1,i/8.)
    var d:=Vector3(0,sin(a),cos(a))
    var row:=PackedVector3Array()
    for e in [[.556,1.205],[.566,1.212],[.586,1.205],[.596,1.17],[.598,.66],[.598,.66],[.588,.64],[.582,.66],[.582,1.17],[.556,1.198]]:row.append(Vector3(0,.513,0)+d*(e[0]+lift)+X*k*e[1])
    rows.append(row)
   grid(rows,PLA,"tr_trim",k<0.)
  for a in [2.05,1.08]:
   var d:=Vector3(0,sin(a),cos(a))
   pipe([Vector3(k*.46,.95,cos(a)*.3),Vector3(k*.72,.513,0)+d*.578,Vector3(k*1.12,.513,0)+d*.578],.016,FRM,"tr_metal",6)
  bb(Vector3(k*.90,.38,.665),Vector3(.56,.46,.010),BLK,"tr_trim",Vector3(-.06,0,0),.003)
  bb(Vector3(k*.90,.60,.655),Vector3(.60,.05,.03),FRM,"tr_trim",Z,.008)
  decal("fleet",Vector3(k*.90,.32,.678),Vector2(.40,.053),Vector3(-.06,0,0),"9b9b98")
  bb(Vector3(k*.62,.80,1.02),Vector3(.40,.17,.09),BLK,"tr_trim",Z,.02)
  for i in 4:bb(Vector3(k*(.765-i*.093),.80,1.066),Vector3(.086,.128,.018),Color(["e0670c","c00806","c00806","e8e8e4"][i],[9,1,2,3][i]/16.),"tr_lamp",Z,.008)
 bb(Vector3(0,.70,1.0),Vector3(.60,.14,.05),FRM,"tr_trim",Z,.01)
 decal("plate_t",Vector3(0,.70,1.028),Vector2(.44,.093))
func coils():
 # пневмо- и электрошланги к прицепу
 for j in 3:
  var c:String=["b0261c","d2a41c","16181a"][j]
  var pts:=[]
  var a:=Vector3((j-1)*.15,1.62,-2.28)
  var b:=Vector3((j-1)*.10,1.36,-1.60)
  for i in 55:
   var f:=i/54.
   var s:=smoothstep(.0,.08,f)*(1.-smoothstep(.92,1.,f))
   pts.append(a.lerp(b,f)-U*.24*sin(f*PI)+Vector3(cos(f*TAU*7.),sin(f*TAU*7.)*.9,0)*.038*s)
  pipe(pts,.0085,c,"tr_trim",5,false)
  bb(a,Vector3(.05,.06,.06),"70757a","tr_metal",Z,.01)
  bb(b,Vector3(.055,.06,.07),c,"tr_trim",Z,.012)
 pipe([Vector3(-.35,1.70,-2.33),Vector3(-.35,1.74,-2.20),Vector3(.35,1.74,-2.20),Vector3(.35,1.70,-2.33)],.013,FRM,"tr_metal",7)
# ---- навесное оборудование
func roofbar():
 var y:float=sk.Y[sk.cnt-1]
 pipe(curve([Vector3(-.98,y-.10,-3.86),Vector3(-.92,y+.07,-3.87),Vector3(.92,y+.07,-3.87),Vector3(.98,y-.10,-3.86)],6),.026,"d6dadc","tr_chrome",12)
 for i in 6:
  var p:=Vector3(.30*(i-2.5),y+.165,-3.88)
  lathe(p,-B,PackedVector2Array([Vector2(-.08,.0),Vector2(-.075,.05),Vector2(-.03,.088),Vector2(.045,.095),Vector2(.055,.095),Vector2(.055,.095),Vector2(.056,.086),Vector2(.056,.086),Vector2(.02,.07),Vector2(-.01,.0)]),"c9cdd0","tr_chrome",20)
  lathe(p,-B,PackedVector2Array([Vector2(.050,.086),Vector2(.054,.05),Vector2(.056,.001)]),Color("fff4dc",8./16.),"tr_lamp",18)
  bb(p-U*.10,Vector3(.03,.05,.03),BLK)
func bull():
 for j in 3:
  var y:=.47+j*.235
  pipe(curve([Vector3(-.86,y,-5.06),Vector3(-.80,y,-5.21),Vector3(-.5,y,-5.265),Vector3(.5,y,-5.265),Vector3(.80,y,-5.21),Vector3(.86,y,-5.06)],4),.030,"d6dadc","tr_chrome",12,false)
 for k in [-1.,1.]:
  pipe(curve([Vector3(k*.52,.36,-5.20),Vector3(k*.52,.47,-5.262),Vector3(k*.52,.94,-5.262),Vector3(k*.52,1.03,-5.20)],4),.026,"d6dadc","tr_chrome",10)
  lathe(Vector3(k*.27,.83,-5.30),-B,PackedVector2Array([Vector2(-.05,.0),Vector2(-.04,.06),Vector2(.03,.085),Vector2(.045,.085),Vector2(.045,.085),Vector2(.046,.076),Vector2(.02,.06),Vector2(-.0,.0)]),"c9cdd0","tr_chrome",18)
  lathe(Vector3(k*.27,.83,-5.30),-B,PackedVector2Array([Vector2(.040,.077),Vector2(.044,.04),Vector2(.045,.001)]),Color("fff4dc",8./16.),"tr_lamp",16)
func beacons():
 var y:float=sk.Y[sk.cnt-1]
 for k in [-1.,1.]:
  cyl(Vector3(k*.80,y+.01,-3.55),.085,.05,BLK,"tr_trim",U,18,.080)
  pipe([Vector3(k*.80,y-.06,-3.55),Vector3(k*.80,y+.0,-3.55)],.04,BLK)
# ---- то, что открывается после удара
func firewall():
 # моторный щит за облицовкой: штампованная стенка, отопитель, трапеция дворников, жгуты
 var g:=Color(.34,.35,.36,1)
 plate(Vector3(0,1.63,-4.80),X*-1.10,U*.50,30,12,g,"tr_trim",.022)
 plate(Vector3(0,1.13,-4.62),X*-1.10,Vector3(0,0,-.20),24,4,g,"tr_trim",0.)
 for k in [-1.,1.]:
  plate(Vector3(k*1.10,1.63,-4.69),Vector3(0,0,.12)*k,U*.50,3,10,g,"tr_trim",0.)
  loft(rect(.07,.05),Vector3(k*.92,1.10,-4.84),Vector3(k*.92,2.12,-4.84),10,"202326")
 loft(rect(.05,.07),Vector3(-1.08,2.10,-4.86),Vector3(1.08,2.10,-4.86),16,"202326")
 loft(rect(.05,.05),Vector3(-1.02,1.20,-4.86),Vector3(1.02,1.20,-4.86),16,"202326")
 bb(Vector3(.38,1.72,-4.86),Vector3(.52,.36,.12),"17191b","tr_trim",Z,.03)
 cyl(Vector3(.38,1.72,-4.93),.13,.03,"24282b","tr_trim",B,20)
 bb(Vector3(-.62,1.45,-4.86),Vector3(.30,.34,.12),Color(.72,.73,.70,1),"tr_trim",Z,.05)
 cyl(Vector3(-.62,1.65,-4.86),.035,.05,"2a5fae","tr_trim",U,12)
 bb(Vector3(-.05,1.96,-4.87),Vector3(.14,.10,.10),"7b8083","tr_metal",Z,.02)
 pipe([Vector3(-.80,2.02,-4.88),Vector3(-.05,1.98,-4.90),Vector3(.62,2.02,-4.88)],.011,"8b9092","tr_metal",6)
 for j in 4:
  var c:String=["b0261c","16181a","2b2d30","c8871c"][j]
  var pts:=[]
  for i in 15:pts.append(Vector3(-1.0+i*.143,1.33+j*.026+.05*sin(i*.9+j*2.1),-4.865+.012*sin(i*1.7+j)))
  pipe(curve(pts,2),.010,c,"tr_trim",5)
 for i in 9:cyl(Vector3(-.96+i*.24,2.03,-4.835),.012,.012,"8b9092","tr_metal",B,6)
func radiator():
 # пакет радиаторов в раме, диффузор вентилятора, передний противоподкатный брус, поперечина
 plate(Vector3(0,.98,-4.66),X*-.46,U*.42,14,12,Color(.05,.05,.05,.2),"tr_trim",0.)
 plate(Vector3(0,.98,-4.60),X*-.44,U*.40,12,10,Color(.42,.43,.44,1),"tr_metal",.012)
 for k in [-1.,1.]:loft(rect(.075,.11),Vector3(k*.49,.55,-4.62),Vector3(k*.49,1.41,-4.62),9,"a9aeb0","tr_metal")
 for y in [.54,1.42]:loft(rect(.09,.05),Vector3(-.52,y,-4.62),Vector3(.52,y,-4.62),10,"1b1d1f")
 lathe(Vector3(0,.96,-4.48),B,PackedVector2Array([Vector2(-.07,.44),Vector2(.0,.36),Vector2(.07,.34),Vector2(.07,.33)]),"17191b","tr_trim",24)
 for i in 9:
  var a:=TAU*i/9.
  bb(Vector3(cos(a)*.18,.96+sin(a)*.18,-4.45),Vector3(.26,.09,.012),"2b2d30","tr_trim",Basis(B,a)*Basis(X,.5),.003)
 cyl(Vector3(0,.96,-4.45),.07,.06,"55595c","tr_metal",B,16)
 loft(rect(.12,.20),Vector3(-1.02,.46,-4.80),Vector3(1.02,.46,-4.80),18,"2c3034")
 for k in [-1.,1.]:
  loft(rect(.08,.22),Vector3(k*.43,.62,-4.62),Vector3(k*.43,.46,-4.74),3,"2c3034")
  bb(Vector3(k*.43,.86,-4.70),Vector3(.13,.24,.14),"33383c","tr_metal",Z,.02)
  cyl(Vector3(k*.30,.80,-4.86),.055,.05,"8f2a22","tr_trim",B,14)
 loft(rect(.10,.16),Vector3(-.52,.90,-4.58),Vector3(.52,.90,-4.58),6,FRM)
 pipe(curve([Vector3(-.40,1.36,-4.52),Vector3(-.36,1.30,-4.36),Vector3(-.20,1.16,-4.24)],5),.036,"15171a","tr_trim",10)
 pipe(curve([Vector3(.42,.62,-4.52),Vector3(.44,.55,-4.34),Vector3(.30,.58,-4.14)],5),.036,"15171a","tr_trim",10)
func engine():
 # рядная шестёрка: блок с рёбрами, крышка головки, коллекторы, турбина, шкивы, фильтры
 var ir:=Color("4a4e50",.75)
 bb(Vector3(0,.66,-3.66),Vector3(.50,.42,1.22),ir,"tr_metal",Z,.05)
 bb(Vector3(0,.42,-3.66),Vector3(.40,.16,1.10),"2a2d30","tr_trim",Z,.05)
 for i in 7:
  for k in [-1.,1.]:bb(Vector3(k*.255,.66,-4.20+i*.18),Vector3(.03,.36,.05),ir,"tr_metal",Z,.01)
 bb(Vector3(0,.92,-3.66),Vector3(.40,.12,1.18),Color("6d7274",.8),"tr_metal",Z,.02)
 bb(Vector3(0,1.02,-3.66),Vector3(.33,.12,1.14),"1c1e20","tr_trim",Z,.04)
 for i in 6:bb(Vector3(0,1.083,-4.10+i*.176),Vector3(.24,.018,.05),"2b2e31","tr_trim",Z,.006)
 cyl(Vector3(.09,1.09,-3.30),.035,.03,"c8a01c","tr_trim",U,12)
 # впуск слева, выпуск и турбина справа
 pipe([Vector3(-.30,.95,-4.12),Vector3(-.30,.95,-3.16)],.062,"8a8f92","tr_metal",10)
 for i in 6:pipe([Vector3(-.18,.90,-4.10+i*.176),Vector3(-.30,.94,-4.10+i*.176)],.032,"8a8f92","tr_metal",7,false)
 pipe(curve([Vector3(-.30,.95,-4.12),Vector3(-.34,.98,-4.30),Vector3(-.38,1.10,-4.50)],4),.050,"1a1c1e","tr_trim",10)
 for i in 6:pipe([Vector3(.18,.92,-4.10+i*.176),Vector3(.28,.86,-4.10+i*.176)],.030,Color("5b4336",.4),"tr_metal",7,false)
 pipe([Vector3(.29,.86,-4.12),Vector3(.29,.86,-3.20)],.045,Color("5b4336",.4),"tr_metal",9)
 lathe(Vector3(.40,.90,-3.55),B,PackedVector2Array([Vector2(-.12,.0),Vector2(-.115,.06),Vector2(-.05,.10),Vector2(.0,.11),Vector2(.05,.085),Vector2(.07,.05),Vector2(.09,.05),Vector2(.10,.09),Vector2(.16,.085),Vector2(.17,.0)]),Color("6b5a4e",.45),"tr_metal",18)
 pipe(curve([Vector3(.42,.88,-3.36),Vector3(.44,.70,-3.10),Vector3(.44,.52,-2.7)],4),.052,Color("5b4336",.4),"tr_metal",9)
 for z in [-3.35,-3.12]:cyl(Vector3(-.33,.52,z),.055,.20,"c9cbc6","tr_trim",U,14)
 for q in [[0.,.56,.13],[-.16,.80,.07],[.17,.78,.08],[0.,.96,.10]]:
  cyl(Vector3(q[0],q[1],-4.33),q[2],.05,"33373a","tr_metal",B,18)
 pipe([Vector3(-.13,.55,-4.345),Vector3(-.23,.80,-4.345),Vector3(-.16,.875,-4.345),Vector3(.0,1.06,-4.345),Vector3(.18,.865,-4.345),Vector3(.25,.77,-4.345),Vector3(.13,.55,-4.345),Vector3(0,.43,-4.345),Vector3(-.13,.55,-4.345)],.016,"0d0e0f","tr_trim",6,true,1.6)
 for j in 5:
  var pts:=[]
  for i in 9:pts.append(Vector3(-.10+j*.045+.03*sin(i*1.3+j),1.085+.02*sin(i*.9+j*2.),-4.2+i*.15))
  pipe(curve(pts,2),.0075,["16181a","b0261c","16181a","c8871c","2b2d30"][j],"tr_trim",5)
