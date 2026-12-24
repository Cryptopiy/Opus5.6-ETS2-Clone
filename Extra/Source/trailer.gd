extends "res://tr_kit.gd"
# Полуприцепы: 0 шторный, 1 цистерна, 2 контейнеровоз с 40-футовым контейнером, 3 низкорамная платформа
# Координаты узла box: шкворень z=0, оси 8.14/9.43/10.72, кузов от -1.5 до 11.75
const BLK="15171a"
const FRM="24272b"
const ALU="c0c4c6"
const PTD=Color(.80,.81,.80,.4)
const AMB=Color(1.,.62,.16,.25)
var kind:=0
var out:={}
static func get_set(t:int)->Dictionary:
 var key:="trailer%d"%t
 if not meshes.has(key):meshes[key]=load("res://trailer.gd").new().run(t)
 return meshes[key]
func run(t:int)->Dictionary:
 kind=t
 materials()
 out={"items":[],"straps":[],"loose":[],"parts":{},"side":[],"blink":[]}
 chassis()
 match t:
  0:curtain()
  1:tanker()
  2:skeleton()
  3:lowbed()
 out["box"]=mesh()
 var L=load("res://wreck_load.gd").new()
 L.kind=t
 L.out=out
 if t==0:
  for k in [-1.,1.]:
   sheet(k,1.365,3.87)
   buckles(k)
   out.side.append(mesh())
  L.pallets()
 if t==1:
  fittings()
 if t==2:
  container()
  out.items.append({"mesh":mesh(),"pos":Z,"tag":"container","mass":21500.,"half":Vector3(1.22,1.45,6.1),"c":Vector3(0,2.65,5.196)})
 if t==3:L.freight()
 for k in [-1.,1.]:
  bb(Vector3(k*1.125,.880,11.752),Vector3(.128,.150,.022),Color("ff6a06",7./16.),"tr_lamp",Z,.008)
  out.blink.append(mesh())
 return out
# ---- ходовая часть
func chassis():
 var fc=FRM if kind!=3 else "223140"
 if kind!=3:
  for k in [-1.,1.]:
   # лонжерон с гузнеком: стенка и полки
   var web:=PackedVector2Array([Vector2(-1.25,1.215),Vector2(-1.25,1.13),Vector2(1.30,1.13),Vector2(2.30,.80),Vector2(11.42,.80),Vector2(11.42,1.215)])
   prism(web,Vector3(k*.583,0,0),Basis(Vector3(0,0,1),U,Vector3(-1,0,0)),.012,fc,"tr_trim")
   bb(Vector3(k*.583,.80,6.86),Vector3(.14,.018,9.12),fc,"tr_trim",Z,.004)
   bb(Vector3(k*.583,.965,1.80),Vector3(.14,.018,1.053),fc,"tr_trim",Vector3(.3187,0,0),.004)
   bb(Vector3(k*.583,1.13,.03),Vector3(.14,.018,2.55),fc,"tr_trim",Z,.004)
  for i in 15:bb(Vector3(0,1.07,2.6+i*.62),Vector3(2.36 if kind==0 else 1.15,.11,.055),fc,"tr_trim",Z,.006)
  # плита со шкворнем
  bb(Vector3(0,1.150,.05),Vector3(1.10,.016,2.3),"3a3d40","tr_metal",Z,.004)
  legs(2.62,fc)
 else:legs(2.35,fc)
 cyl(Vector3(0,1.10,0),.045,.09,"6b6f72","tr_metal",U,14)
 for z in [8.14,9.43,10.72]:axle(z,fc)
 # пневморесиверы, магистрали
 for i in 2:
  lathe(Vector3(-.24+i*.48,.93 if kind!=3 else .60,7.05 if kind!=3 else 6.5),B,PackedVector2Array([Vector2(-.42,.0),Vector2(-.41,.07),Vector2(-.36,.12),Vector2(.36,.12),Vector2(.41,.07),Vector2(.42,.0)]),"33373a","tr_metal",16)
 for i in 3:
  var y:float=.90 if kind!=3 else .64
  pipe([Vector3(.50-i*.02,y,2.4),Vector3(.50-i*.02,y,7.6),Vector3(.44,y-.03,8.0),Vector3(.44,y-.03,10.7)],.008,["b0261c","d2a41c","16181a"][i],"tr_trim",5,false)
 if kind!=3:
  # боковая защита от подката
  for k in [-1.,1.]:
   for y in [.47,.76]:
    bb(Vector3(k*1.200,y,5.03),Vector3(.030,.115,4.10),ALU,"tr_metal",Z,.010)
    bb(Vector3(k*1.217,y,5.03),Vector3(.006,.035,4.06),"8f9496","tr_metal",Z,.002)
   for z in [3.35,5.05,6.75]:
    bb(Vector3(k*1.172,.74,z),Vector3(.035,.72,.06),fc,"tr_trim",Z,.006)
    pipe([Vector3(k*1.16,1.08,z),Vector3(k*.62,1.10,z)],.022,fc,"tr_trim",6)
   # ящики: слева инструментальный, справа паллетный
   var z0:float=[4.55,5.60][int(k>0.)]
   var L0:float=[1.05,1.75][int(k>0.)]
   bb(Vector3(k*.93,.72,z0),Vector3(.42,.52,L0),"1f2225","tr_trim",Z,.05)
   for j in 2:
    bb(Vector3(k*1.145,.62,z0+(j-.5)*L0*.6),Vector3(.02,.09,.05),"8d9294","tr_metal",Z,.005)
    bb(Vector3(k*1.142,.86,z0+(j-.5)*L0*.6),Vector3(.012,.03,.12),BLK,"tr_trim",Z,.004)
  bb(Vector3(-1.146,.78,4.55),Vector3(.004,.10,.22),"c8322a","tr_trim",Z,.001)
 stern(fc)
 # кромка: боковые маркеры
 for k in [-1.,1.]:
  for j in 7:
   var z:=-.95+1.95*j
   var y:=1.115 if kind!=3 else (1.165 if z<1.4 or z>7.9 else .77)
   bb(Vector3(k*1.252,y,z),Vector3(.022,.036,.105),Color("ffa02c",4./16.),"tr_lamp",Z,.006)
   bb(Vector3(k*1.242,y,z),Vector3(.016,.050,.130),BLK,"tr_trim",Z,.005)
func legs(z:float,fc):
 var top:=1.10 if kind!=3 else 1.02
 for k in [-1.,1.]:
  var x:float=k*.70
  bb(Vector3(x,.80,z),Vector3(.135,.62,.125),"3a3e42","tr_metal",Z,.012)
  bb(Vector3(x,.47,z),Vector3(.105,.24,.095),"8d9294","tr_metal",Z,.010)
  bb(Vector3(x,.335,z),Vector3(.25,.030,.25),"53585b","tr_metal",Z,.008)
  cyl(Vector3(x,.37,z),.045,.17,"53585b","tr_metal",X,12)
  pipe([Vector3(x,.60,z+.05),Vector3(k*.585,top-.10,z+.75)],.024,fc,"tr_trim",7)
  pipe([Vector3(x*.98,.62,z),Vector3(-x*.4,1.0,z)],.020,fc,"tr_trim",6)
  bb(Vector3(x+k*.085,.92,z),Vector3(.06,.16,.14),"4a4f53","tr_metal",Z,.012)
 pipe([Vector3(-.70,.94,z),Vector3(1.02,.94,z),Vector3(1.10,.94,z),Vector3(1.10,.70,z),Vector3(1.17,.70,z)],.013,"9a9fa1","tr_metal",7)
func axle(z:float,fc):
 cyl(Vector3(0,.51,z),.073,1.64,"2c2f32","tr_trim",X,14)
 for k in [-1.,1.]:
  var x:float=k*.583
  prism(PackedVector2Array([Vector2(-.62,1.0 if kind!=3 else 1.12),Vector2(-.42,1.0 if kind!=3 else 1.12),Vector2(-.46,.56),Vector2(-.50,.53),Vector2(-.56,.53),Vector2(-.60,.58)]),Vector3(x,0,z),Basis(Vector3(0,0,1),U,Vector3(-1,0,0)),.13,fc,"tr_trim",.008)
  pipe(curve([Vector3(x,.58,z-.52),Vector3(x,.585,z-.2),Vector3(x,.575,z+.05),Vector3(x,.50,z+.42)],3),.045,"33373a","tr_metal",7,true,.6)
  lathe(Vector3(x,.665,z+.40),U,PackedVector2Array([Vector2(-.15,.0),Vector2(-.15,.09),Vector2(-.10,.115),Vector2(-.04,.140),Vector2(.02,.142),Vector2(.07,.125),Vector2(.10,.10),Vector2(.10,.0)]),BLK,"tr_trim",16)
  pipe([Vector3(k*.50,.95,z-.40),Vector3(k*.50,.45,z+.12)],.024,"585d60","tr_metal",7)
  cyl(Vector3(k*.76,.513,z),.21,.14,Color("5a4437",.5),"tr_metal",X,24)
  cyl(Vector3(k*.47,.60,z+.17),.082,.17,FRM,"tr_trim",B,12)
  # крыло: дуга с отбортовкой
  var rows:=[]
  for i in 9:
   var a:=lerpf(2.72,.42,i/8.)
   var d:=Vector3(0,sin(a),cos(a))
   var row:=PackedVector3Array()
   for e in [[.552,1.215],[.560,1.222],[.578,1.212],[.584,1.18],[.584,.79],[.584,.79],[.574,.79],[.574,1.18],[.552,1.21]]:row.append(Vector3(0,.513,z)+d*e[0]+X*k*e[1])
   rows.append(row)
  grid(rows,"1d1f22","tr_trim",k<0.)
func stern(fc):
 # задний брус, фонари, номер, буферы, брызговики
 bb(Vector3(0,.405,11.68),Vector3(2.38,.13,.07),ALU,"tr_metal",Z,.018)
 bb(Vector3(0,.405,11.720),Vector3(2.34,.035,.012),"8f9496","tr_metal",Z,.004)
 for k in [-1.,1.]:
  tape(Vector3(k*.80,.445,11.7165),.62,.05,Z,Color(.85,.12,.08))
  bb(Vector3(k*.583,.62,11.56),Vector3(.09,.50,.12),fc,"tr_trim",Vector3(.18,0,0),.01)
  bb(Vector3(k*.93,.40,11.40),Vector3(.44,.50,.010),BLK,"tr_trim",Vector3(-.05,0,0),.003)
  bb(Vector3(k*.93,.66,11.41),Vector3(.50,.05,.03),fc,"tr_trim",Z,.008)
  decal("fleet",Vector3(k*.93,.34,11.4085),Vector2(.34,.045),Vector3(-.05,0,0),"a5a5a2")
  # корпус фонаря и секции
  bb(Vector3(k*.92,.88,11.67),Vector3(.60,.215,.13),BLK,"tr_trim",Z,.025)
  bb(Vector3(k*.92,.88,11.739),Vector3(.565,.182,.010),Color(.03,.03,.033,.75),"tr_trim",Z,.012)
  for i in 4:
   var ch:int=[9,1,2,3][i]
   var w:float=[.128,.158,.132,.092][i]
   var x:float=[1.125,.978,.830,.714][i]
   bb(Vector3(k*x,.880,11.746),Vector3(w,.150,.018),Color(["d9600c","c00806","c00806","e6e6e2"][i],ch/16.),"tr_lamp",Z,.010)
  tape(Vector3(k*.978,.880,11.7565),.05,.05,Z,Color(.9,.1,.06))
  bb(Vector3(k*1.235,.86,11.62),Vector3(.035,.045,.09),"e8e0d2","tr_trim",Z,.01)
 bb(Vector3(0,.86,11.62),Vector3(1.24,.23,.05),fc,"tr_trim",Z,.012)
 bb(Vector3(0,.855,11.652),Vector3(.565,.150,.025),BLK,"tr_trim",Z,.008)
 decal("plate_t",Vector3(0,.855,11.668),Vector2(.52,.110))
 for k in [-1.,1.]:bb(Vector3(k*.17,.948,11.68),Vector3(.09,.030,.05),BLK,"tr_trim",Z,.008)
 if kind!=2:
  for k in [-1.,1.]:bb(Vector3(k*1.155,1.13,11.785),Vector3(.105,.17,.07),"1a1b1c","tr_trim",Z,.02)
# ---- 0 шторный
func curtain():
 var y0:=1.335
 var y1:=3.955
 var zf:=-1.47
 var zr:=11.70
 var fr="c6cacc"
 # пол и бортовой профиль
 bb(Vector3(0,1.235,5.115),Vector3(2.44,.11,13.15),"54483a","tr_trim",Z,.006)
 for k in [-1.,1.]:
  var pf:=PackedVector2Array([Vector2(-.03,-.075),Vector2(.020,-.075),Vector2(.026,-.066),Vector2(.026,-.030),Vector2(.018,-.024),Vector2(.018,.018),Vector2(.028,.026),Vector2(.028,.070),Vector2(.020,.078),Vector2(-.03,.078)])
  var pr:=PackedVector2Array()
  for p in pf:pr.append(Vector2(p.x*k,p.y))
  rail(pr,Vector3(k*1.222,1.245,zf),Vector3(k*1.222,1.245,zr),ALU,"tr_metal")
  for i in 7:tape(Vector3(k*1.2525,1.2155,-.55+i*1.95),1.55,.030,Vector3(0,k*PI*.5,0),Color(.95,.95,.92))
  # верхний рельс с роликами
  var tp:=PackedVector2Array([Vector2(-.05,-.09),Vector2(.026,-.09),Vector2(.030,-.082),Vector2(.030,.020),Vector2(.018,.036),Vector2(-.05,.040)])
  pr=PackedVector2Array()
  for p in tp:pr.append(Vector2(p.x*k,p.y))
  rail(pr,Vector3(k*1.216,y1,zf),Vector3(k*1.216,y1,zr),fr,"tr_metal")
  # угловые стойки
  bb(Vector3(k*1.205,2.64,zf+.02),Vector3(.095,2.70,.10),fr,"tr_metal",Z,.018)
  bb(Vector3(k*1.205,2.63,zr-.035),Vector3(.095,2.72,.11),fr,"tr_metal",Z,.014)
 # передняя стенка: алюминиевый профиль со скруглением
 for i in 6:
  var yy:=1.57+i*.43
  var rows:=[]
  for q in [[-.211,.010],[-.211,-.006],[-.201,-.0225],[-.201,-.0225],[-.10,-.0225],[.0,-.0225],[.10,-.0225],[.201,-.0225],[.201,-.0225],[.211,-.006],[.211,.010]]:
   var row:=PackedVector3Array()
   for j in 25:row.append(Vector3(1.16-2.32*j/24.,yy+q[0],zf-.005+q[1]))
   rows.append(row)
  grid(rows,Color(.74,.75,.75,.4),"tr_paint",false)
  plate(Vector3(0,yy,zf+.022),X*1.16,U*.211,24,4,Color(.62,.63,.63,.4),"tr_paint",0.)
 loft(rect(.07,.16),Vector3(-1.23,1.27,zf-.01),Vector3(1.23,1.27,zf-.01),20,fr,"tr_metal")
 loft(rect(.07,.10),Vector3(-1.23,3.955,zf-.005),Vector3(1.23,3.955,zf-.005),20,fr,"tr_metal")
 decal("fleet",Vector3(0,3.45,zf-.031),Vector2(1.5,.20),Vector3(0,PI,0),"17324f")
 connectors(zf-.05)
 # крыша: натянутый тент на дугах
 var rows:=[]
 for i in 45:
  var z:=lerpf(zf,zr,i/44.)
  var row:=PackedVector3Array()
  var bow:=absf(fposmod((z-zf)/1.65,1.)-.5)*2.
  for j in 13:
   var x:=lerpf(-1.22,1.22,j/12.)
   row.append(Vector3(x,y1+.038+.030*(1.-pow(absf(x)/1.22,2.))-.014*(1.-bow*bow),z))
  rows.append(row)
 grid(rows,Color("c9cbc8",.3),"tr_cloth",true)
 portal(zr,fr)
func sheet(k:float,y0:float,y1:float):
 var rows:=[]
 var z0:=-1.40
 var L0:=13.08
 var n:=174
 for i in n+1:
  var u:=float(i)/n
  var m:=u*L0
  var z:=z0+m if k<0. else z0+L0-m
  var s:=absf(fposmod(m/.594+.5,1.)-.5)*2.
  var row:=PackedVector3Array()
  for q in [0.,.025,.05,.08,.12,.16,.20,.25,.30,.35,.40,.45,.50,.55,.60,.65,.70,.75,.80,.85,.90,.95,1.]:
   var y:=lerpf(y0-.030*(1.-s*s*.6)*(1. if q==0. else 0.),y1,q)
   var low:=exp(-q*7.)
   var x:=1.240+.010*s*low-.006*(1.-s)*low+.007*sin(m*1.18+q*2.)*sin(q*PI)+.004*sin(m*3.3+1.)*sin(q*PI)
   row.append(Vector3(k*x,y,z))
  rows.append(row)
 var h=part("tr_cloth")
 var a:int=h.uv.size()
 grid(rows,Color("c4c6c3",1.),"tr_cloth",true)
 var w:int=rows[0].size()
 for i in n+1:
  for j in w:h.uv[a+i*w+j]=Vector2(float(i)/n,1.-(rows[i][j].y-y0)/2.6)
 # нижний кант
 for i in 2:bb(Vector3(k*1.236,2.65,z0+i*L0),Vector3(.03,2.58,.045),"aeb2b2","tr_metal",Z,.008)
func buckles(k:float):
 for i in 22:
  var z:float=-1.40+.594*(i+1) if k<0. else 11.68-.594*(i+1)
  if z>11.55 or z<-1.3:continue
  var x:float=k*1.250
  # лента, усиление, пряжка, рычаг, крюк
  bb(Vector3(x+k*.002,1.520,z),Vector3(.004,.155,.105),Color("a9aba8",.98),"tr_trim",Z,.001)
  bb(Vector3(x+k*.006,1.470,z),Vector3(.005,.30,.046),"2b2d2f","tr_trim",Z,.0015)
  bb(Vector3(x+k*.016,1.395,z),Vector3(.020,.105,.056),"7f8587","tr_metal",Z,.006)
  bb(Vector3(x+k*.029,1.405,z),Vector3(.009,.082,.036),"9da2a4","tr_metal",Vector3(0,0,-k*.12),.003)
  bb(Vector3(x+k*.008,1.262,z),Vector3(.006,.165,.044),"2b2d2f","tr_trim",Z,.0015)
  bb(Vector3(x+k*.008,1.172,z),Vector3(.018,.030,.050),"8b9092","tr_metal",Z,.006)
func connectors(z:float):
 bb(Vector3(0,1.26,z),Vector3(.62,.18,.05),FRM,"tr_trim",Z,.012)
 for j in 3:
  var c=["b0261c","d2a41c","2a2c2e"][j]
  cyl(Vector3((j-1)*.18,1.28,z-.04),.032,.05,c,"tr_trim",B,12)
  cyl(Vector3((j-1)*.18,1.28,z-.07),.022,.02,"8c9193","tr_metal",B,10)
 decal("interior",Vector3(.40,1.28,z-.0275),Vector2(.11,.03),Vector3(0,PI,0))
 for k in [-1.,1.]:bb(Vector3(k*1.17,1.44,z),Vector3(.07,.05,.03),Color("f2f2ee",4./16.),"tr_lamp",Z,.008)
func portal(zr:float,fr):
 var pc:=Color(.70,.715,.71,.4)
 # рама
 bb(Vector3(0,3.945,zr-.03),Vector3(2.50,.125,.12),fr,"tr_metal",Z,.014)
 bb(Vector3(0,1.255,zr-.02),Vector3(2.50,.175,.12),fr,"tr_metal",Z,.012)
 for k in [-1.,1.]:
  var x:float=k*.578
  # резиновый контур и створка из экструдированных досок
  bb(Vector3(x,2.612,zr+.004),Vector3(1.150,2.548,.034),"101112","tr_trim",Z,.006)
  for i in 6:bb(Vector3(x,1.372+.2055+i*.4145,zr+.020),Vector3(1.112,.411,.036),pc,"tr_paint",Z,.007)
  for e in [[x,1.358,1.128,.050],[x,3.866,1.128,.050]]:bb(Vector3(e[0],e[1],zr+.022),Vector3(e[2],e[3],.042),fr,"tr_metal",Z,.008)
  for s in [-1.,1.]:bb(Vector3(x+s*.552,2.612,zr+.022),Vector3(.036,2.50,.042),fr,"tr_metal",Z,.008)
  # петли
  for j in 5:
   var y:=1.52+.545*j
   bb(Vector3(k*1.075,y,zr+.048),Vector3(.185,.060,.014),"8e9395","tr_metal",Z,.005)
   cyl(Vector3(k*1.182,y,zr+.040),.018,.115,"a1a6a8","tr_metal",U,10)
   bb(Vector3(k*1.215,y,zr+.028),Vector3(.07,.085,.030),"8e9395","tr_metal",Z,.008)
   bolts([Vector3(k*1.03,y,zr+.055),Vector3(k*1.09,y,zr+.055)],B,.010)
  # запорные штанги с кулачками, направляющими и ручками
  for i in 2:
   var bx:float=k*[.115,.800][i]
   pipe([Vector3(bx,1.225,zr+.068),Vector3(bx,3.965,zr+.068)],.0145,"b3b8ba","tr_metal",9)
   for y in [1.245,3.942]:
    bb(Vector3(bx,y,zr+.064),Vector3(.075,.045,.048),"7e8486","tr_metal",Z,.010)
    bb(Vector3(bx,y,zr+.045),Vector3(.115,.075,.018),"6d7375","tr_metal",Z,.006)
   for y in [1.56,2.05,2.95,3.60]:
    bb(Vector3(bx,y,zr+.056),Vector3(.082,.050,.046),"8e9395","tr_metal",Z,.010)
   var hy:=1.80
   bb(Vector3(bx+k*.025,hy,zr+.088),Vector3(.075,.05,.020),"8e9395","tr_metal",Z,.006)
   pipe(curve([Vector3(bx,hy,zr+.090),Vector3(bx+k*.10,hy,zr+.100),Vector3(bx+k*.30,hy-.012,zr+.092)],4),.0125,"b3b8ba","tr_metal",8,true,.7)
   bb(Vector3(bx+k*.285,hy-.012,zr+.062),Vector3(.055,.075,.045),"7e8486","tr_metal",Z,.010)
  # контурная лента, щит, фонари габарита
  tape(Vector3(k*.60,3.80,zr+.0385),.96,.05,Z,Color(.9,.10,.07))
  tape(Vector3(k*1.02,2.75,zr+.0385),2.0,.05,Vector3(0,0,PI*.5),Color(.9,.10,.07))
  tape(Vector3(k*.60,1.425,zr+.0385),.96,.05,Z,Color(.9,.10,.07))
  decal("marker",Vector3(k*.925,1.80,zr+.0395),Vector2(.14,.56))
  bb(Vector3(k*1.13,3.955,zr+.034),Vector3(.12,.040,.022),Color("d0150f",1./16.),"tr_lamp",Z,.008)
 bb(Vector3(0,2.612,zr+.024),Vector3(.018,2.50,.046),"0d0e0f","tr_trim",Z,.004)
 var zs:=zr+.040
 decal("s80",Vector3(-.60,1.68,zs),Vector2(.20,.20))
 decal("s90",Vector3(-.365,1.68,zs),Vector2(.20,.20))
 decal("len",Vector3(.40,1.70,zs),Vector2(.30,.182))
 decal("tri",Vector3(.625,1.69,zs),Vector2(.165,.165))
 decal("xl",Vector3(.40,2.42,zs),Vector2(.21,.157))
 decal("fleet",Vector3(-.46,3.42,zs),Vector2(.62,.083),Z,"17324f")
 decal("url",Vector3(-.46,3.32,zs),Vector2(.62,.041),Z,"17324f")
 decal("unit",Vector3(.46,3.42,zs),Vector2(.24,.096),Z,"17324f")
# ---- 1 цистерна
func tanker():
 var c:=Vector3(0,2.501,0)
 var pr:=PackedVector2Array()
 var z0:=-.98
 var z1:=11.02
 for i in 21:
  var a:=PI*.5*i/20.
  pr.append(Vector2(z0-.30*cos(a),1.150*pow(sin(a),.72)+.001))
 for i in 8:
  var z:=-.822+i*1.685
  # поясной бандаж шва
  for q in [[-.040,1.1500],[-.040,1.1500],[-.036,1.1565],[.036,1.1565],[.040,1.1500],[.040,1.1500]]:pr.append(Vector2(z+q[0],q[1]))
  if i<7:
   var m:int=12 if i<3 else 4
   for j in range(1,m):pr.append(Vector2(z+1.685*j/m,1.150))
 for i in 9:
  var a:=PI*.5*(1.-i/8.)
  pr.append(Vector2(z1+.30*cos(a),1.150*pow(sin(a),.72)+.001))
 lathe(c,B,pr,"ffffff","tr_steel",96)
 for z in [z0,z1]:lathe(c,B,PackedVector2Array([Vector2(z-.025,1.151),Vector2(z-.022,1.172),Vector2(z+.022,1.172),Vector2(z+.025,1.151)]),"9da2a4","tr_metal",64)
 # ложементы и подрамник
 for z in [.55,3.0,5.4,8.14,9.43,10.72]:
  var pl:=PackedVector2Array()
  for i in 11:
   var a:=PI*(1.5+.27*(i/5.-1.))
   pl.append(Vector2(1.158*cos(a),2.501+1.158*sin(a)))
  pl.append(Vector2(.74,1.22))
  pl.append(Vector2(-.74,1.22))
  prism(pl,Vector3(0,0,z),Basis.IDENTITY,.10,"4b5053","tr_metal")
 # боковые трубы под рукава с крышками, рельс с лентой
 for k in [-1.,1.]:
  bb(Vector3(k*1.22,1.17,5.1),Vector3(.05,.10,12.9),"8e9395","tr_metal",Z,.012)
  for i in 7:tape(Vector3(k*1.2465,1.185,-.55+i*1.95),1.55,.045,Vector3(0,k*PI*.5,0),Color(1.,.80,.12))
  for i in 9:pipe([Vector3(k*1.20,1.17,-1.0+i*1.55),Vector3(k*.62,1.17,-1.0+i*1.55)],.024,"53585b","tr_metal",6)
  barrel_decal(k)
 # мостик: решётка, перила, люки
 for i in 38:bb(Vector3(0,3.716,-.55+i*.30),Vector3(.60,.022,.016),"9da2a4","tr_metal",Z,.003)
 for i in 7:bb(Vector3((i-3)*.095,3.722,5.0),Vector3(.010,.026,11.2),"b2b7b9","tr_metal",Z,.002)
 for k in [-1.,1.]:
  bb(Vector3(k*.315,3.715,5.0),Vector3(.022,.075,11.2),"a4a9ab","tr_metal",Z,.004)
  for i in 9:bb(Vector3(k*.30,3.675,-.45+1.36*i),Vector3(.03,.09,.05),"8e9395","tr_metal",Z,.006)
 for j in 5:
  var z:=1.0+2.05*j
  var o:=Vector3(.0,3.70,z)
  lathe(o,U,PackedVector2Array([Vector2(-.08,.27),Vector2(.05,.27),Vector2(.05,.27),Vector2(.056,.30),Vector2(.076,.30),Vector2(.084,.285),Vector2(.105,.18),Vector2(.115,.0)]),"b6bbbd","tr_metal",26)
  for q in 6:
   var a:=TAU*q/6.
   cyl(o+Vector3(cos(a)*.30,.07,sin(a)*.30),.016,.07,"8e9395","tr_metal",U,7)
  bb(o+Vector3(.0,.13,0),Vector3(.30,.022,.03),"8e9395","tr_metal",Vector3(0,.4,0),.006)
  cyl(o+Vector3(.36,.06,.32),.055,.16,"c4c8ca","tr_metal",U,12)
 # сливной шкаф и арматура
 for i in 3:
  var x:=-.25+i*.36
  pipe(curve([Vector3(x,1.50,10.9),Vector3(x,1.22,11.05),Vector3(x,1.16,11.40)],4),.062,"b6bbbd","tr_metal",12,false)
  lathe(Vector3(x,1.16,11.40),B,PackedVector2Array([Vector2(-.02,.085),Vector2(.035,.085),Vector2(.035,.085),Vector2(.045,.075),Vector2(.10,.072),Vector2(.115,.06),Vector2(.115,.0)]),["b32a1e","b9bec0","b9bec0"][i],"tr_trim" if i==0 else "tr_metal",18)
  bb(Vector3(x,1.27,11.36),Vector3(.022,.13,.03),"b32a1e","tr_trim",Vector3(.4,0,0),.006)
 bb(Vector3(0,1.055,11.46),Vector3(2.44,.10,.32),"8e9395","tr_metal",Z,.014)
 for k in [-1.,1.]:
  tape(Vector3(k*.86,1.055,11.622),.60,.06,Z,Color(.9,.10,.07))
 # таблички опасного груза и контур по днищу
 var zr:=11.36
 bb(Vector3(.62,1.72,zr+.10),Vector3(.42,.32,.012),"5b6063","tr_metal",Z,.004)
 decal("adr",Vector3(.62,1.72,zr+.108),Vector2(.40,.30))
 decal("flame",Vector3(.14,1.86,zr+.045),Vector2(.32,.32))
 decal("env",Vector3(-.21,1.86,zr+.045),Vector2(.32,.32))
 for i in 28:
  var a:=PI*(-.08+1.16*(i+.5)/28.)
  var d:=Vector3(cos(a),sin(a),0)
  tape(c+d*.985+B*(11.02+.30*pow(1.-pow(.985/1.15,2.777),.5)+.012),.085,.045,Basis(Vector3(-d.y,d.x,0),d,B)*Basis(X,-.55),Color(.9,.10,.07))
 decal("adr",Vector3(0,1.95,-1.31),Vector2(.40,.30),Vector3(0,PI,0))
 decal("s80",Vector3(.95,1.62,zr+.07),Vector2(.18,.18))
 bb(Vector3(0,1.30,-1.18),Vector3(1.1,.30,.10),FRM,"tr_trim",Z,.02)
 connectors(-1.27)
func barrel_decal(k:float):
 # эмблема перевозчика, обёрнутая по бочке
 var h=part("tr_decal")
 var r:Rect2=AT["tank"]
 var a:int=h.pt.size()
 var n:=15
 for i in n:
  var f:=float(i)/(n-1)
  var th:=lerpf(.30,-.42,f)
  for j in 41:
   var u:=j/40.
   var z:=5.1+(3.0*(u-.5)*2.)*(1. if k<0. else -1.)
   var d:=Vector3(k*cos(th),sin(th),0)
   h.v(Vector3(0,2.501,z)+d*1.1605,d,r.position+r.size*Vector2(u,f),Color(1,1,1,.3))
  if i:
   for j in 40:
    var l:=a+i*41+j
    h.face(l,l+1,l-40,l-41)
 var rot:=Vector3(0,k*PI*.5,0)
 decal("adr",Vector3(k*1.142,2.02,.35),Vector2(.40,.30),Vector3(0,k*PI*.5,0)+Vector3(.42,0,0))
 decal("flame",Vector3(k*1.165,2.42,9.7),Vector2(.30,.30),rot)
 decal("env",Vector3(k*1.165,2.42,10.05),Vector2(.30,.30),rot)
func fittings():
 # навесное цистерны: срывается отдельными деталями
 # складные перила слева
 for y in [3.99,4.10]:pipe([Vector3(-.36,y,-.4),Vector3(-.36,y,10.55)],.017,"b9bec0","tr_metal",8)
 for i in 9:pipe([Vector3(-.36,3.70,-.4+i*1.368),Vector3(-.36,4.10,-.4+i*1.368)],.015,"b9bec0","tr_metal",7)
 out.parts["rail"]=keyed(Vector3(-.36,3.70,5.0))
 # лестница сзади
 for x in [-.86,-.50]:pipe(curve([Vector3(x,1.05,11.52),Vector3(x,3.30,11.50),Vector3(x,3.80,11.30),Vector3(x,4.05,11.0),Vector3(x,3.75,10.8)],4),.020,"c4c8ca","tr_metal",9)
 for j in 9:bb(Vector3(-.68,1.18+j*.272,11.515),Vector3(.34,.024,.042),"b2b7b9","tr_metal",Z,.006)
 for y in [1.7,2.9]:
  for x in [-.86,-.50]:pipe([Vector3(x,y,11.51),Vector3(x,y,11.18)],.014,"8e9395","tr_metal",6)
 out.parts["ladder"]=keyed(Vector3(-.68,1.2,11.51))
 for k in [-1.,1.]:
  pipe([Vector3(k*1.075,1.335,2.2),Vector3(k*1.075,1.335,7.35)],.093,"a9aeb0","tr_metal",16)
  for z in [2.2,7.35]:
   lathe(Vector3(k*1.075,1.335,z),B if z>5. else -B,PackedVector2Array([Vector2(-.03,.100),Vector2(.014,.100),Vector2(.022,.092),Vector2(.022,.0)]),"2a2d30","tr_trim",16)
  for z in [2.9,4.8,6.7]:bb(Vector3(k*1.05,1.335,z),Vector3(.21,.21,.05),"53585b","tr_metal",Z,.02)
  out.parts["tubeL" if k<0. else "tubeR"]=keyed(Vector3(k*1.075,1.335,4.8))
  # огнетушитель в кожухе
  bb(Vector3(k*1.06,.86,3.05 if k>0. else 7.35),Vector3(.26,.52,.27),"a32219","tr_trim",Z,.05)
  var fz:=3.05 if k>0. else 7.35
  out.parts["fireL" if k<0. else "fireR"]=keyed(Vector3(k*1.06,.86,fz))
# ---- 2 контейнеровоз
func skeleton():
 # шасси: поперечины под фитинги, твистлоки, передний упор
 for z in [-.80,5.2,11.20]:
  bb(Vector3(0,1.135,z),Vector3(2.42,.11,.17),FRM,"tr_trim",Z,.012)
  for k in [-1.,1.]:
   bb(Vector3(k*1.17,1.125,z),Vector3(.15,.135,.20),"3a3e42","tr_metal",Z,.012)
   cyl(Vector3(k*1.17,1.05,z),.030,.10,"b88a1e","tr_trim",U,10)
   bb(Vector3(k*1.17,1.03,z-.06),Vector3(.026,.022,.16),"b88a1e","tr_trim",Z,.006)
 for k in [-1.,1.]:
  pipe([Vector3(k*.60,1.10,-.72),Vector3(k*1.10,1.13,-.80)],.03,FRM,"tr_trim",7)
  bb(Vector3(k*1.236,1.115,5.2),Vector3(.022,.05,.60),FRM,"tr_trim",Z,.006)
  for i in 6:tape(Vector3(k*1.236,1.115,-.2+i*1.95+.55),.42,.045,Vector3(0,k*PI*.5,0),Color(1.,.80,.12))
  for i in 6:bb(Vector3(k*1.20,1.115,-.2+i*1.95+.55),Vector3(.066,.07,.50),FRM,"tr_trim",Z,.008)
  for i in 6:pipe([Vector3(k*1.18,1.115,-.2+i*1.95+.55),Vector3(k*.60,1.115,-.2+i*1.95+.55)],.026,FRM,"tr_trim",6)
  decal("chevw",Vector3(k*.86,1.09,11.605),Vector2(.42,.105))
 bb(Vector3(0,1.09,11.52),Vector3(2.44,.13,.16),FRM,"tr_trim",Z,.012)
 bb(Vector3(0,1.28,-1.02),Vector3(1.6,.36,.06),FRM,"tr_trim",Z,.02)
 connectors(-1.08)
func container():
 var y0:=1.200
 var H:=2.896
 var z0:=-.90
 var L0:=12.192
 var z1:=z0+L0
 var y1:=y0+H
 var c:=Color("1d3f66",.4)
 var cw:=Color("1d3f66",1.)
 var ed:=Color("1a385b",.4)
 # гофра бортов: шаг 278 мм, глубина 36 мм
 for k in [-1.,1.]:
  var row0:=PackedVector3Array()
  var a:=z0+.16
  var b:=z1-.12
  var n:=int((b-a)/.278)
  var st:=(b-a)/n
  for i in n:
   for q in [[0.,0.],[.262,0.],[.262,0.],[.50,-.036],[.50,-.036],[.762,-.036],[.762,-.036],[1.,0.]]:
    row0.append(Vector3(k*(1.213+q[1]),0,a+st*(i+q[0])))
  if k>0.:row0.reverse()
  var rows:=[]
  for yi in 17:
   var y:=lerpf(y0+.155,y1-.11,yi/16.)
   var r:=PackedVector3Array()
   for p in row0:r.append(Vector3(p.x,y,p.z))
   rows.append(r)
  var h=part("tr_box")
  var u0:int=h.uv.size()
  grid(rows,cw,"tr_box",false)
  var w:=row0.size()
  for i in rows.size():
   for j in w:h.uv[u0+i*w+j]=Vector2((rows[i][j].z-z0)/L0 if k<0. else (z1-rows[i][j].z)/L0,1.-(rows[i][j].y-y0)/H)
  # нижняя и верхняя обвязка, угловые стойки
  loft(mir([Vector2(-.05,-.075),Vector2(.004,-.075),Vector2(.006,.070),Vector2(-.012,.078),Vector2(-.05,.078)],k),Vector3(k*1.213,y0+.080,z0+.17),Vector3(k*1.213,y0+.080,z1-.17),46,ed,"tr_box")
  loft(rect(.060,.10),Vector3(k*1.189,y1-.062,z0+.17),Vector3(k*1.189,y1-.062,z1-.17),46,ed,"tr_box")
  for z in [z0+.085,z1-.075]:loft(rect(.146,.150),Vector3(k*1.145,y0+.115,z),Vector3(k*1.145,y1-.115,z),18,ed,"tr_box")
  for i in 21:bb(Vector3(k*1.222,y0+.06,z0+.6+i*.555),Vector3(.004,.045,.10),"0c0f12","tr_trim",Z,.001)
  # карманы вилочного погрузчика
  for z in [z0+L0*.5-1.03,z0+L0*.5+1.03]:bb(Vector3(k*1.2215,y0+.075,z),Vector3(.004,.115,.36),"070809","tr_trim",Z,.001)
  # угловые фитинги с овальными окнами
  for z in [z0+.089,z1-.089]:
   for y in [y0+.059,y1-.059]:
    bb(Vector3(k*1.130,y,z),Vector3(.180,.120,.180),Color("22476f",.4),"tr_box",Z,.014)
    sball(Vector3(k*1.2175,y,z),Vector3(.006,.034,.052),.7,"050607","tr_trim",Z,5)
    var fz:=signf(z-5.)
    sball(Vector3(k*1.130,y,z+fz*.088),Vector3(.040,.034,.006),.7,"050607","tr_trim",Z,5)
 # крыша: поперечная гофра
 var rr:=[]
 var m:=int((L0-.36)/.32)
 for i in m:
  var a:=z0+.18+(L0-.36)*i/m
  var s:=(L0-.36)/m
  for q in [[0.,0.],[.30,0.],[.30,0.],[.42,-.020],[.42,-.020],[.80,-.020],[.80,-.020],[.99999,0.]]:
   var r:=PackedVector3Array()
   for x in 11:r.append(Vector3(lerpf(-1.165,1.165,x/10.),y1-.012-.010*absf(x-5.)/5.+q[1],a+s*q[0]))
   rr.append(r)
 grid(rr,c,"tr_box",true)
 for z in [z0+.09,z1-.09]:loft(rect(.17,.070),Vector3(-1.04,y1-.045,z),Vector3(1.04,y1-.045,z),14,ed,"tr_box")
 # передняя стенка
 var fw:=PackedVector3Array()
 for i in 8:
  for q in [[0.,0.],[.26,0.],[.26,0.],[.5,.045],[.5,.045],[.76,.045],[.76,.045],[1.,0.]]:fw.append(Vector3(1.075-2.15*(i+q[0])/8.,0,z0+.030+q[1]))
 var fr:=[]
 for yi in 15:
  var y:=lerpf(y0+.12,y1-.10,yi/14.)
  var r:=PackedVector3Array()
  for p in fw:r.append(Vector3(p.x,y,p.z))
  fr.append(r)
 grid(fr,c,"tr_box",false)
 loft(rect(.10,.13),Vector3(-1.04,y0+.075,z0+.06),Vector3(1.04,y0+.075,z0+.06),14,ed,"tr_box")
 bb(Vector3(0,y0+.075,(z0+z1)*.5),Vector3(2.30,.10,L0-.3),"2a2520","tr_trim",Z,.006)
 doors(y0,y1,z1,c,ed)
 var side:=Vector3(0,PI*.5,0)
 for k in [-1.,1.]:
  decal("box_side",Vector3(k*1.2165,y1-.36,z1-.95 if k<0. else z1-1.02),Vector2(1.15,.287),side*k)
  decal("high",Vector3(k*1.2165,y1-.27,z0+.62),Vector2(.30,.19),side*k)
 decal("box_side",Vector3(-.45,y1-.40,z0+.0285),Vector2(1.0,.25),Vector3(0,PI,0))
func mir(p:Array,k:float)->PackedVector2Array:
 var o:=PackedVector2Array()
 for q in p:o.append(Vector2(q.x*k,q.y))
 return o
func doors(y0:float,y1:float,z1:float,c:Color,ed:Color):
 var zd:=z1-.030
 bb(Vector3(0,y0+.075,z1-.075),Vector3(2.10,.145,.14),ed,"tr_box",Z,.010)
 bb(Vector3(0,y1-.075,z1-.075),Vector3(2.10,.13,.14),ed,"tr_box",Z,.010)
 var ya:=y0+.165
 var yb:=y1-.155
 for k in [-1.,1.]:
  var x:float=k*.535
  bb(Vector3(x,(ya+yb)*.5,zd-.035),Vector3(1.074,yb-ya+.02,.03),"0d0e10","tr_trim",Z,.004)
  # рама створки и гофра с крупным шагом
  for s in [-1.,1.]:bb(Vector3(x+s*.487,(ya+yb)*.5,zd),Vector3(.080,yb-ya-.01,.050),c,"tr_box",Z,.008)
  for y in [ya+.045,yb-.045]:bb(Vector3(x,y,zd),Vector3(1.04,.085,.050),c,"tr_box",Z,.008)
  var pr:=PackedVector3Array()
  for i in 3:
   for q in [[0.,0.],[.20,0.],[.20,0.],[.36,-.032],[.36,-.032],[.80,-.032],[.80,-.032],[1.,0.]]:pr.append(Vector3(x-.450+.90*(i+q[0])/3.,0,zd+.014+q[1]))
  var g:=[]
  for y in [ya+.08,yb-.08]:
   var r:=PackedVector3Array()
   for p in pr:r.append(Vector3(p.x,y,p.z))
   g.append(r)
  grid(g,c,"tr_box",false)
  # петли
  for j in 4:
   var y:=lerpf(ya+.22,yb-.22,j/3.)
   bb(Vector3(k*1.055,y,zd+.022),Vector3(.11,.10,.030),c,"tr_box",Z,.008)
   cyl(Vector3(k*1.110,y,zd+.028),.020,.14,"5d6366","tr_metal",U,9)
  # штанги, кулачки, хомуты, рукояти с фиксаторами
  for i in 2:
   var bx:float=k*[.215,.790][i]
   var rc:=Color("8c9092",.62)
   pipe([Vector3(bx,y0+.045,zd+.062),Vector3(bx,y1-.045,zd+.062)],.0175,rc,"tr_metal",9)
   for y in [y0+.075,y1-.075]:
    bb(Vector3(bx,y,zd+.050),Vector3(.115,.080,.034),Color("6a6f72",.6),"tr_metal",Z,.008)
    bb(Vector3(bx,y,zd+.080),Vector3(.060,.036,.036),rc,"tr_metal",Z,.008)
   for j in 5:bb(Vector3(bx,lerpf(ya+.12,yb-.12,j/4.),zd+.058),Vector3(.094,.052,.044),c if j%2 else rc,"tr_box" if j%2 else "tr_metal",Z,.010)
   var hy:=y0+(1.02 if i==0 else 1.10)
   pipe(curve([Vector3(bx,hy,zd+.082),Vector3(bx+k*(.12 if i==0 else -.12),hy,zd+.092),Vector3(bx+k*(.40 if i==0 else -.40),hy-.02,zd+.080)],4),.0155,rc,"tr_metal",8,true,.7)
   bb(Vector3(bx+k*(.36 if i==0 else -.36),hy-.015,zd+.055),Vector3(.075,.10,.045),Color("6a6f72",.6),"tr_metal",Z,.012)
   if i==0 and k>0.:cyl(Vector3(bx+.40,hy-.075,zd+.085),.014,.05,"d8b51c","tr_trim",U,9)
 var zs:=zd+.0275
 decal("box_rear",Vector3(.545,y1-.80,zs),Vector2(.80,.59))
 decal("csc",Vector3(-.36,y0+.62,zs),Vector2(.22,.161))
 decal("high",Vector3(-.56,y1-.36,zs),Vector2(.26,.165))
 for k in [-1.,1.]:tape(Vector3(k*.52,y0+.205,zs),.80,.05,Z,Color(1.,.80,.12))
# ---- 3 низкорамная платформа
func wood(p:Vector3,s:Vector3,c,seed_:float,rot=Z,rad:=.004):
 var h=part("tr_wood")
 var a:int=h.uv.size()
 bb(p,s,Color(Color(c),fposmod(seed_*.37,1.)),"tr_wood",rot,rad)
 var bs:Basis=(Basis.from_euler(rot) if rot is Vector3 else rot).inverse()
 var g:=0 if s.x>s.y and s.x>s.z else (1 if s.y>s.z else 2)
 for i in range(a,h.uv.size()):
  var q:Vector3=bs*(h.pt[i]-p)
  h.uv[i]=Vector2(q[g],q[(g+1)%3]+q[(g+2)%3])
func lowbed():
 var fc:=Color("27394a",.4)
 var n:=0
 for e in [[-1.5,1.36,0.],[1.94,7.44,-.395],[7.98,11.70,0.]]:
  var a:float=e[0]
  var b:float=e[1]
  var y:float=e[2]
  var L0:=b-a
  var m:=(a+b)*.5
  # доски вдоль, между ними стальные полосы
  for i in 9:
   wood(Vector3((i-4)*.262,1.322+y,m),Vector3(.236,.046,L0-.02),["8a6a4a","7a5c40","94754f"][(i+n)%3],i*3.1+n)
   if i:bb(Vector3((i-4.5)*.262,1.326+y,m),Vector3(.018,.040,L0-.02),"5b6063","tr_metal",Z,.003)
  n+=1
  for k in [-1.,1.]:
   # бортовая балка с карманами и увязочными кольцами
   bb(Vector3(k*1.215,1.242+y,m),Vector3(.070,.215,L0),fc,"tr_box",Z,.012)
   bb(Vector3(k*1.246,1.325+y,m),Vector3(.012,.030,L0),"7d8285","tr_metal",Z,.003)
   var c:=ceili(L0/.78)
   for i in c:
    var z:=a+L0*(i+.5)/c
    bb(Vector3(k*1.2505,1.262+y,z),Vector3(.010,.105,.075),"0a0b0c","tr_trim",Z,.003)
    ring(Vector3(k*1.258,1.215+y,z+.20),.034,.0065,"9da2a4","tr_metal",X,8,3)
    bb(Vector3(k*1.250,1.250+y,z+.20),Vector3(.012,.035,.05),"6d7275","tr_metal",Z,.004)
    if i%2==0:tape(Vector3(k*1.2505,1.200+y,z-.18),.24,.045,Vector3(0,k*PI*.5,0),Color(1.,.80,.12))
   # главная двутавровая балка
   bb(Vector3(k*.55,1.10+y,m),Vector3(.022,.30 if y==0. else .26,L0),fc,"tr_box",Z,.004)
   bb(Vector3(k*.55,.955+y if y==0. else .975+y,m),Vector3(.16,.022,L0),fc,"tr_box",Z,.005)
  for i in ceili(L0/.62):bb(Vector3(0,1.20+y,a+.3+i*.62),Vector3(2.36,.10,.06),fc,"tr_box",Z,.006)
  bb(Vector3(0,1.285+y,m),Vector3(2.36,.012,L0),"17191b","tr_trim",Z,.002)
 bb(Vector3(0,1.150,.05),Vector3(1.10,.016,2.3),"3a3d40","tr_metal",Z,.004)
 # переломы рамы у гузнека и перед тележкой
 for e in [[1.36,1.94,0.,-.395],[7.44,7.98,-.395,0.]]:
  for k in [-1.,1.]:
   var pl:=PackedVector2Array([Vector2(e[0]-.05,1.345+e[2]),Vector2(e[1]+.05,1.345+e[3]),Vector2(e[1]+.05,1.08+e[3]),Vector2(e[0]-.05,1.08+e[2])])
   prism(pl,Vector3(k*1.215,0,0),Basis(Vector3(0,0,1),U,Vector3(-1,0,0)),.066,fc,"tr_box",.006)
   prism(pl,Vector3(k*.55,-.06,0),Basis(Vector3(0,0,1),U,Vector3(-1,0,0)),.05,fc,"tr_box",.004)
  var m:float=(e[0]+e[1])*.5
  var ang:=atan2(e[3]-e[2],e[1]-e[0])
  bb(Vector3(0,1.318+(e[2]+e[3])*.5,m),Vector3(2.36,.020,Vector2(e[1]-e[0],.395).length()+.02),"4d5255","tr_metal",Vector3(-ang,0,0),.004)
  for i in 6:
   var f:float=(i+.5)/6.
   bb(Vector3(0,1.332+lerpf(e[2],e[3],f),lerpf(e[0],e[1],f)),Vector3(2.2,.012,.022),"7d8285","tr_metal",Vector3(-ang,0,0),.003)
 # корма: торцевая балка, щиты, трапы
 bb(Vector3(0,1.225,11.69),Vector3(2.48,.24,.07),fc,"tr_box",Z,.014)
 for k in [-1.,1.]:
  tape(Vector3(k*.80,1.300,11.7265),.72,.055,Z,Color(1.,.80,.12))
  bb(Vector3(k*.98,1.155,11.735),Vector3(.44,.20,.010),"5b6063","tr_metal",Z,.003)
  decal("chevw",Vector3(k*.98,1.155,11.7415),Vector2(.42,.18))
  bb(Vector3(k*.93,.72,4.75),Vector3(.40,.34,1.1),"1f2225","tr_trim",Z,.04)
 decal("heavy",Vector3(0,1.232,11.7265),Vector2(.92,.092))
 bb(Vector3(0,1.44,-1.44),Vector3(2.44,.26,.05),fc,"tr_box",Z,.012)
 connectors(-1.50)
func ribbon(pts:Array,w:float,ax:Vector3,c,key:="tr_trim"):
 # тонкая лента с двумя сторонами по точкам
 var rows:=[]
 for p in pts:rows.append(PackedVector3Array([p-ax*w*.5,p+ax*w*.5]))
 grid(rows,c,key,false)
 grid(rows,c,key,true)
func strap(z:float,x0:float,hw:float,top:float,deck:float,c):
 # ремень через груз: от бортового кольца, по углам, с храповиком
 var p:=[Vector3(-x0,deck-.09,z),Vector3(-hw-.004,top-.02,z),Vector3(-hw+.02,top+.006,z),Vector3(0,top+.008,z),Vector3(hw-.02,top+.006,z),Vector3(hw+.004,top-.02,z),Vector3(x0,deck-.09,z)]
 ribbon(p,.050,B,c)
 for k in [-1.,1.]:
  bb(Vector3(k*x0,deck-.10,z),Vector3(.035,.07,.055),"9da2a4","tr_metal",Z,.008)
  bb(Vector3(k*hw,top,z),Vector3(.05,.05,.085),BLK,"tr_trim",Z,.010)
 var a:Vector3=p[5].lerp(p[6],.62)
 var d:Vector3=(p[6]-p[5]).normalized()
 var bs:=Basis(d.cross(B).normalized(),d,B)
 bb(a+bs.x*.02,Vector3(.045,.17,.070),"8e9395","tr_metal",bs,.010)
 bb(a+bs.x*.05+d*-.04,Vector3(.018,.16,.075),"70767a","tr_metal",bs*Basis(B,.18),.006)
 cyl(a+bs.x*.035,.018,.085,"b2b7b9","tr_metal",B,10)
func chain(p:Array,c="8b8f91"):
 var j:=0
 for i in p.size()-1:
  var a:Vector3=p[i]
  var b:Vector3=p[i+1]
  var d:=(b-a).normalized()
  var s:=d.cross(B if absf(d.z)<.9 else U).normalized()
  var n:=maxi(1,roundi(a.distance_to(b)/.084))
  for q in n:
   var m:=a.lerp(b,(q+.5)/n)
   var w:=s if j&1 else s.cross(d)
   var o:=PackedVector3Array()
   # звено овалом из шести точек
   for e in 7:
    var t:=TAU*e/6.+PI/6.
    o.append(m+d*(.046*sin(t))+w*(.021*cos(t)))
   pipe(o,.0085,c,"tr_metal",3,false)
   j+=1
