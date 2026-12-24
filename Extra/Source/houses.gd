extends "res://house_kit.gd"
# Постройки Альп и деревни Линденау: дома, шале, церкви, амбары, утварь, люди.
# place(parent,pos,yaw,style,variant), prop(parent,pos,yaw,name), people(parent,pos,yaw,variant), climate(wet,snow,wind,glow)
# Меш строится один раз на вариант и лежит в cache, мелочь отдельным узлом, дальше SWAP метров упрощённая модель тех же стен и окон.
const SWAP=120.   # дальше стоит упрощённая модель
const COUNT={"village":10,"chalet":5,"church":2,"barn":2,"farm":2}
static var cache={}
static var lock=Mutex.new()
static var ready=false

static func setup():
 if ready:return
 ready=true
 var t=func(n):return load("res://data/house_"+n+".jpg")
 var M=G.mats
 M["house_brick"]=G.shader("house_wall",{"tex":t.call("brick"),"nrm":t.call("brick_n"),"tile":4.65,"relief":.48,"moss":.35,"dull":.36,"flatten":.32,"grade":Vector3(.92,.80,.72)})
 M["house_rubble"]=G.shader("house_wall",{"tex":t.call("rubble"),"nrm":t.call("rubble_n"),"tile":2.6,"relief":.95,"mixing":1.,"moss":.6,"dull":.36,"flatten":.12,"grade":Vector3(.84,.80,.73)})
 M["house_ashlar"]=G.shader("house_wall",{"tex":t.call("ashlar"),"nrm":t.call("ashlar_n"),"tile":2.1,"relief":1.1,"mixing":1.,"moss":.6,"dull":.25,"grade":Vector3(1.06,1.,.90)})
 M["house_plaster"]=G.shader("house_wall",{"tex":t.call("plaster"),"nrm":t.call("plaster_n"),"under":t.call("brick"),"tile":1.7,"relief":.8,"render":1.,"moss":.35})
 M["house_oldplaster"]=G.shader("house_wall",{"tex":t.call("plaster"),"nrm":t.call("plaster_n"),"under":t.call("brick"),"tile":1.7,"relief":1.,"render":2.,"moss":.6})
 M["house_straw"]=G.shader("house_wall",{"tex":t.call("straw"),"nrm":t.call("straw_n"),"tile":1.25,"relief":1.5,"moss":0.,"dull":.30,"grade":Vector3(.95,.88,.72)})
 M["house_timber"]=G.shader("house_timber",{"tex":t.call("wood"),"nrm":t.call("wood_n")})
 var grit=G.tx("concrete")
 M["house_slate"]=G.shader("house_roof",{"grain":G.tx("slate"),"width":.27,"course":.235,"c0":Color("4b5054"),"c1":Color("5d6163"),"c2":Color("6d675e"),"c3":Color("43474e"),"moss":.62})
 M["house_stoneroof"]=G.shader("house_roof",{"grain":t.call("ashlar"),"width":.34,"course":.26,"shake":.35,"c0":Color("6b5c4e"),"c1":Color("7d6a57"),"c2":Color("5c5049"),"c3":Color("8a7058"),"moss":.8})
 M["house_clay"]=G.shader("house_roof",{"grain":grit,"width":.185,"course":.165,"c0":Color("7d4b3b"),"c1":Color("8c5a45"),"c2":Color("60403a"),"c3":Color("93694f"),"moss":.62})
 M["house_pantile"]=G.shader("house_roof",{"grain":grit,"width":.23,"course":.33,"wave":1.,"c0":Color("7f4d3d"),"c1":Color("905e48"),"c2":Color("694339"),"c3":Color("977055"),"moss":.65})
 M["house_shingle"]=G.shader("house_roof",{"grain":t.call("wood"),"width":.135,"course":.20,"shake":1.,"c0":Color("6a5a4d"),"c1":Color("7b6b5d"),"c2":Color("594c43"),"c3":Color("8b7f72"),"moss":.5})
 M["house_trim"]=G.shader("house_trim",{"wood":t.call("wood"),"grit":grit})
 M["house_glass"]=G.shader("house_glass",{"lit":0.})
 M["house_lit"]=G.shader("house_glass",{"lit":1.,"glow":1.2})
 M["house_leaf"]=G.shader("house_leaf",{"atlas":load("res://data/house_leaf.png"),"nrm":load("res://data/house_leaf_n.png")})
 M["house_cloth"]=G.shader("house_cloth",{"weave":t.call("straw"),"grit":grit})
# Погода и свет в окнах: glow около .15 днём, 1.2 на закате, 2 ночью (меньше нуля: не менять)
static func climate(wet,snow,wind=1.,glow=-1.):
 if not ready:return
 for k in ["brick","rubble","ashlar","plaster","oldplaster","straw","timber","slate","stoneroof","clay","pantile","shingle","trim","leaf","cloth"]:
  var m=G.mats["house_"+k]
  m.set_shader_parameter("wet",wet)
  m.set_shader_parameter("snow",snow)
 G.mats["house_leaf"].set_shader_parameter("wind",wind)
 if glow>=0.:G.mats["house_lit"].set_shader_parameter("glow",glow)
static func pack(q):
 for k in q.pool.keys():
  if q.pool[k].ix.is_empty():q.pool.erase(k)
 return q.mesh() if q.pool.size() else null
static func build(key,style,v):
 G.grab(lock)
 if not cache.has(key):
  if not ready:setup()
  var h=load("res://houses.gd").new()
  h.rng.seed=hash(key)
  if h.has_method(style+str(v)):h.call(style+str(v))
  else:h.call(style,v)
  cache[key]=[pack(h.g),pack(h.d),h.marks,h.smoke,null]
  if COUNT.has(style):
   var f=load("res://houses.gd").new()
   f.rng.seed=hash(key)
   f.low=true
   f.call(style+str(v))
   cache[key][4]=pack(f.g)
 var r=cache[key]
 lock.unlock()
 return r
static func spawn(parent,r,pos,yaw,far=0.):
 var n=Node3D.new()
 parent.add_child(n)
 n.position=pos
 n.rotation=Vector3(0,yaw,0)
 var box=r[0].get_aabb()
 for i in [0,1,4]:
  if r[i]==null:continue
  var m=MeshInstance3D.new()
  m.mesh=r[i]
  # общий габарит: дальность считается от его центра, модели меняются в одной точке
  m.custom_aabb=box
  if i==4:
   m.visibility_range_begin=SWAP
   m.visibility_range_begin_margin=5.
  else:
   m.visibility_range_end=far if far>0. else SWAP
   m.visibility_range_end_margin=5.
  if i==1:m.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  n.add_child(m)
 for k in r[2]:G.label(n,k[0],k[1],k[2],k[3],k[4])
 if r[3].size():n.set_meta("smoke",r[3])
 return n
static func place(parent:Node3D,pos:Vector3,yaw:float,style:String,variant:int)->Node3D:
 var v=posmod(variant,COUNT[style])
 return spawn(parent,build(style+str(v),style,v),pos,yaw)
static func prop(parent,pos,yaw,name,variant=0):
 return spawn(parent,build("p_"+name+str(variant),"p_"+name,variant),pos,yaw,260. if name in ["pole","bale","bus_stop","hedge","wall"] else 140.)
# точный габарит варианта в координатах дома: x вдоль дороги, фасад в сторону +z
static func bounds(style,variant)->AABB:
 var v=posmod(variant,COUNT[style])
 return build(style+str(v),style,v)[0].get_aabb()
static func demo(i):
 setup()
 var L=[]
 for s in COUNT:
  for v in COUNT[s]:L.append([s,v])
 var n=Node3D.new()
 var t=Time.get_ticks_msec()
 if i<L.size():place(n,Z,PI,L[i][0],L[i][1])
 elif i==30 or i==31:
  var P=["wall","hedge_gate","mailbox","bench","bin","bale","phone","bus_stop","cart","woodpile","well","planter","signpost_village","pole"]
  for k in 7:prop(n,Vector3(-9.+k*3.1,0,0),PI,P[k+(i-30)*7])
 elif i==32:
  for k in 9:people(n,Vector3(-3.2+k*.8,0,0),0.,k)
 elif i==33:
  for k in 3:people(n,Vector3(-.8+k*.8,0,0),0.,[0,6,7][k])
 elif i>=50:G.put(n,build(L[i-50][0]+str(L[i-50][1]),L[i-50][0],L[i-50][1])[4],Z,Vector3(0,PI,0))   # дальняя модель крупно
 elif i>=40:
  # улица: по четыре дома в ряд
  for k in 4:place(n,Vector3(-27.+k*18.,0,0),PI,"village",(i-40)*4+k)
 print("INFO demo ",i," мс ",Time.get_ticks_msec()-t)
 return n
const I=Transform3D.IDENTITY
static func at(x,y,z,yaw=0.):return Transform3D(Basis(U,yaw),Vector3(x,y,z))
#================================================================= ДЕРЕВНЯ
# кирпичный двухэтажный с плющом, каменные щипцы, сарай сбоку
func village0():
 ivytop=4.9
 var W=9.4
 var D=6.6
 var H=5.28
 var R=3.1
 var b=at(2.05,0,0)
 var br=C("8c8076")
 var ru=C("8a8478")
 var s={"arch":.10,"stone":"b5a78c"}
 var f=[]
 for x in [-3.15,-.85,3.25]:f.append(W_(x,.98,1.05,1.52,s))
 for x in [-3.15,-.85,1.25,3.25]:f.append(W_(x,3.28,1.02,1.34,s))
 f.append(W_(1.25,.34,1.0,2.30,{"kind":"door","lint":"stone","col":"3c4a3a","dep":.2}))
 var gb=[W_(-1.7,3.2,.8,1.1,{"lint":"stone"}),W_(.0,6.0,.6,.75,{"lint":"stone","cols":2})]
 shell(b,W,D,H,R,{"F":"house_brick","R":"house_rubble","L":"house_rubble"},{"F":br,"R":ru,"L":ru},{"F":f,"R":gb,"B":[W_(-2.4,3.2,1.,1.3),W_(2.2,3.2,1.,1.3),W_(0.,.9,1.,1.4)],"L":[W_(1.2,3.6,.7,.95,{"lint":"stone"})]},{"plk":"house_rubble","plt":"77736a"})
 var F=b*side(W,D,"F")
 dentils(F,W,H-.44,C("80766c"),"house_brick")
 roof("house_stoneroof",b,W,D*.5,H,R,{"eave":.28,"v0":.10,"v1":.10,"step":.26,"th":.032,"sag":.11,"rough":1.6,"bargeh":.09,"barge":"6f675a","bkind":ST,"pipe":[-1],"ridgec":"7a5a46"})
 for k in [-1,1]:
  bx(g.part("house_brick"),b,Vector3(k*(W*.5+.05),H*.5+.8,0),Vector3(.22,H+3.6,1.15),br,4|8|(2 if k<0 else 1))
  chimney(b,Vector3(k*(W*.5-.30),H+1.9,0),.72,1.15,2.45,"house_brick",br,2,{"flash":[H,R,D*.5],"cowl":k>0})
 quoins(b,W,D,H-.2,"a69a82")
 hood(F,1.25,2.86,1.75,1.05,"house_stoneroof",{"ridgec":"7a5a46"})
 steps(F,1.25,.34,1.5,2)
 lantern(F,Vector3(2.15,2.2,0))
 ivy(F,[[-4.3,2.3,.75,2.5],[-2.02,2.4,.62,2.5],[-2.3,4.65,2.0,.42],[.15,2.7,.42,2.0],[-4.2,4.5,.8,.6]],f,15.)
 ivy(b*side(W,D,"L"),[[2.6,2.6,.9,2.6],[1.6,4.6,.8,1.0]],[],12.)
 stems(F,-2.0,3.,5)
 stems(F,-4.3,3.,4)
 planting(F,-4.4,4.5,f)
 antenna(b,Vector3(1.6,H+R-.5,-.6),2.1)
 # сарай
 var c=b*at(-W*.5-1.95,0,.35)
 var sf=[W_(.45,.05,1.05,1.95,{"kind":"door","plank":true,"col":"6b4c36","lint":"beam","sill":false})]
 shell(c,3.9,5.4,2.35,1.9,{"F":"house_rubble"},{"F":ru},{"F":sf,"L":[W_(0,1.1,.7,.7,{"lint":"beam","cols":2})]},{"plinth":0.})
 roof("house_stoneroof",c,3.9,2.7,2.35,1.9,{"eave":.25,"v0":.12,"v1":0.,"step":.27,"th":.034,"sag":.12,"rough":2.,"bargeh":.09,"barge":"6f675a","bkind":ST,"pipe":[-1],"ridgec":"7a5a46"})
 ivytop=2.05
 ivy(c*side(3.9,5.4,"F"),[[-1.35,1.3,.6,1.4]],sf,13.)
 planting(c*side(3.9,5.4,"F"),-1.9,-.3,sf)
# каменный коттедж, две трубы, каменное крыльцо, пристройка под одним скатом
func village1():
 ivytop=4.6
 var W=10.
 var D=6.4
 var H=4.9
 var R=3.2
 var b=at(1.1,0,-.6)
 var ru=C("948872")
 var s={"lint":"band","band":"c4b596","stone":"bdae90","bw":.16}
 var f=[]
 for x in [-3.4,3.2]:f.append(W_(x,.95,1.1,1.45,s))
 for x in [-3.4,0.,3.2]:f.append(W_(x,3.25,1.0,1.25,s))
 var e=[W_(-1.4,3.2,.85,1.1,s),W_(1.3,.95,.95,1.35,s)]
 shell(b,W,D,H,R,{"F":"house_rubble"},{"F":ru},{"F":f,"R":e,"B":[W_(-2.4,3.2,1.,1.2,s),W_(2.2,.95,1.,1.3,s)],"L":[W_(0.,3.3,.85,1.1,s)]},{"plk":"house_rubble","plt":"726c60"})
 var F=b*side(W,D,"F")
 quoins(b,W,D,H,"c0b294",.3)
 roof("house_slate",b,W,D*.5,H,R,{"eave":.30,"v0":.12,"v1":.12,"sag":.07,"bargeh":.10,"barge":"d5d0c4","pipe":[1],"gcol":"3a3d3e","ridgec":"6c6660"})
 for k in [-1,1]:chimney(b,Vector3(k*(W*.5-.38),H+2.1,0),.70,1.05,2.3,"house_brick",C("8c8076"),2,{"flash":[H,R,D*.5],"cowl":k<0})
 # крыльцо
 var p=F*at(0,0,.75)
 var pf=[W_(0,.30,1.15,2.15,{"kind":"none","lint":"stone","arch":.25,"stone":"c0b294","dep":.3,"sill":false})]
 wall("house_rubble",p*at(0,0,.75),[Vector2(-1.15,2.55),Vector2(0,3.55),Vector2(1.15,2.55)],pf,ru)
 for k in [-1,1]:wall("house_rubble",p*at(k*1.15,0,0,k*PI*.5),[Vector2(-.75,2.55),Vector2(.75,2.55)],[W_(0.,1.15,.45,.8,{"lint":"none","dep":.12,"cols":2,"bar":.018})],ru)
 roof("house_slate",p*at(0,0,0,-PI*.5),1.5,1.15,2.55,1.,{"eave":.16,"v0":0.,"v1":.14,"step":.2,"sag":0.,"gutter":false,"fascia":false,"bargeh":.10,"barge":"d5d0c4","ridger":.085,"ridgec":"6c6660","rough":.5})
 bx(g.part("house_trim"),p,Vector3(0,.15,0),Vector3(2.25,.32,1.5),C("9b9280",ST),4|16)
 opening("house_plaster",F,C("a59a86"),W_(0,.32,1.0,2.15,{"kind":"door","lint":"none","col":"27405a","glz":true,"dep":-.04}))
 steps(p*at(0,0,.75),0,.30,1.6,2)
 # пристройка
 var c=b*at(-W*.5-1.25,0,-.3)
 var cf=[W_(0,.95,.95,1.1,s)]
 wall("house_rubble",c*at(0,0,2.5),[Vector2(-1.25,2.2),Vector2(1.25,3.7)],cf,ru)
 wall("house_rubble",c*at(0,0,-2.5,PI),[Vector2(-1.25,3.7),Vector2(1.25,2.2)],[],ru)
 wall("house_rubble",c*at(-1.25,0,0,-PI*.5),[Vector2(-2.5,2.28),Vector2(2.5,2.28)],[W_(-.6,.95,.9,1.1,s)],ru)
 roof("house_slate",c*at(1.25,0,0,-PI*.5),5.,2.5,2.2,1.5,{"sides":[1],"eave":.25,"v0":.12,"v1":.12,"sag":.04,"ridge":false,"bargeh":.10,"barge":"d5d0c4","gcol":"3a3d3e","pipe":[1]})
 ivy(b*side(W,D,"R"),[[2.5,1.6,.7,1.9]],e,12.)
 ivy(F,[[4.55,1.4,.42,1.7]],f,13.)
 planting(F,-4.8,4.8,f+[W_(0,.3,2.2,2.)])
 planting(b*side(W,D,"R"),-3.,2.5,[],.35,.8)
 antenna(b,Vector3(-2.4,H+R-.4,-.6))
# оштукатуренный дом с эркером под щипцом, ставни, черепица
func village2():
 var W=10.4
 var D=7.6
 var H=5.7
 var R=4.4
 var t=C("d9c08d")
 var s={"kind":"case","lint":"band","band":"b9a184","stone":"b09a7e","shut":"47604a","frame":"efeae0"}
 var f=[]
 for x in [-3.75,3.75]:f.append(W_(x,1.15,1.05,1.45,s))
 for x in [-3.75,3.75]:f.append(W_(x,3.75,1.05,1.35,s))
 f.append(W_(-1.25,.5,1.2,2.45,{"kind":"door","arch":.45,"lint":"band","band":"b9a184","col":"5b3524","glz":true,"key":true,"dep":.22,"bw":.18}))
 f.append(W_(1.55,1.15,1.05,1.45,{"kind":"case","lint":"band","band":"b9a184","stone":"b09a7e"}))
 var gs=[W_(-2.,3.75,1.,1.35,s),W_(2.,3.75,1.,1.35,s),W_(-2.,1.15,1.,1.4,s),W_(2.,1.15,1.,1.4,s),W_(-.75,6.5,.8,1.1,{"kind":"case","lint":"band","band":"b9a184"}),W_(.75,6.5,.8,1.1,{"kind":"case","lint":"band","band":"b9a184"}),W_(0,8.45,.62,.62,{"kind":"case","lint":"band","band":"b9a184","arch":.31,"cols":2})]
 shell(I,W,D,H,R,{"F":"house_plaster"},{"F":t},{"F":f,"R":gs,"L":gs.duplicate(true),"B":[W_(-3,3.7,1.,1.35,s),W_(0,3.7,1.,1.35,s),W_(3,1.1,1.,1.4,s)]},{"plinth":.62,"plk":"house_ashlar","plt":"8c7f74"})
 var F=side(W,D,"F")
 for k in ["F","B"]:
  var fr=side(W,D,k)
  bx(g.part("house_trim"),fr,Vector3(0,3.02,.02),Vector3(W+.06,.16,.07),C("b9a184",ST),16,0)
  bx(g.part("house_trim"),fr,Vector3(0,H-.32,.05),Vector3(W+.06,.20,.13),C("b9a184",ST),16,0)
 quoins(I,W,D,H-.2,"b9a184",.62)
 roof("house_clay",I,W,D*.5,H,R,{"eave":.42,"v0":.25,"v1":.25,"step":.165,"sag":.08,"barge":"5b4636","pipe":[1,-1],"gcol":"7c5a44","ridgec":"7a4c3e"})
 # эркер
 var ew=2.7
 var ed=1.0
 var E=F*at(1.35,0,ed)
 var y0=3.02
 var yt=H+1.35
 var es={"kind":"case","lint":"none","stone":"b09a7e","dep":.10,"frame":"efeae0"}
 var eh=[W_(-.68,3.85,1.05,1.4,es),W_(.68,3.85,1.05,1.4,es),W_(-.0,H+.35,.95,1.05,es)]
 wall("house_plaster",E,[Vector2(-ew*.5,yt),Vector2(0,yt+1.35),Vector2(ew*.5,yt)],eh,t,y0)
 for k in [-1,1]:wall("house_plaster",E*at(k*ew*.5,0,-ed*.5,k*PI*.5),[Vector2(-ed*.5,yt),Vector2(ed*.5,yt)],[W_(0,3.85,.55,1.4,{"kind":"plain","cols":1,"lint":"none","dep":.10,"stone":"b09a7e"})],t,y0)
 for k in [-1,1]:wall("house_plaster",E*at(k*ew*.5,0,-ed-1.2,k*PI*.5),[Vector2(-1.2,yt),Vector2(1.2,yt)],[],t,H-.3)
 var q=g.part("house_trim")
 bx(q,E,Vector3(0,3.62,.02),Vector3(ew+.08,.12,.10),C("b9a184",ST),16,0)
 for j in 4:bx(q,E,Vector3(0,y0-.09-.16*j,-ed*.5-.10*j-.02),Vector3(ew-.22*j,.17,ed-.20*j),jit(C("b9a184",ST),.05),16)
 for k in [-1,1]:loft(q,E,[[Vector3(k*.95,y0-1.15,-ed+.10),.09,.08,C("a99174",ST)],[Vector3(k*.95,y0-.75,-ed+.22),.12,.22,C("a99174",ST)],[Vector3(k*.95,y0-.60,-ed+.30),.13,.32,C("a99174",ST)]],8,4.)
 roof("house_clay",E*at(0,0,-1.65,-PI*.5),3.3,ew*.5,yt,1.35,{"eave":.24,"v0":0.,"v1":.22,"step":.165,"sag":0.,"fascia":false,"gutter":false,"barge":"5b4636","ridger":.10,"ridgec":"7a4c3e","rough":.5})
 for x in [-3.7,-1.45]:gablet(I,x,D*.5-.75,H+.95,1.25,1.6,1.15,.55,"house_plaster",t,"house_clay",{"barge":"5b4636","ridgec":"7a4c3e"})
 steps(F,-1.25,.5,1.9,3,"a8967e")
 lantern(F,Vector3(-.25,2.35,0))
 chimney(I,Vector3(-2.2,H+2.7,-.8),.62,.62,2.9,"house_brick",C("8c7a70"),1,{"flash":[H,R,D*.5],"cowl":true})
 chimney(I,Vector3(3.1,H+2.9,-.5),.75,.55,2.6,"house_brick",C("8c7a70"),2,{"flash":[H,R,D*.5]})
 planting(F,.2,5.,f)
 planting(F,-5.,-2.4,f)
 dish(I,Vector3(-5.35,6.6,1.2))
# длинный ряд: три квартиры
func village3():
 ivytop=4.6
 var u=5.7
 var W=u*3.
 var D=6.8
 var H=5.32
 var R=3.0
 var f=[]
 var cd=["7a2f28","2c4a63","4a5a3a"]
 for i in 3:
  var x=(i-1)*u
  var s={"lint":"stone","stone":"c6b99e","key":i==1,"arch":0.,"frame":["ece7da","ece7da","cfd3cc"][i]}
  f.append(W_(x+1.15,.95,1.45,1.5,s))
  f.append(W_(x-1.35,.34,.98,2.42,{"kind":"door","col":cd[i],"glz":i==1,"lint":"stone","stone":"c6b99e","dep":.2}))
  f.append(W_(x+1.15,3.2,1.05,1.35,s))
  f.append(W_(x-1.35,3.2,1.05,1.35,s))
 var bk=[]
 for i in 6:bk.append(W_((i-2.5)*2.7,3.2 if i%2 else .95,.95,1.3))
 var br=C("93857a")
 shell(I,W,D,H,R,{"F":"house_brick"},{"F":br},{"F":f,"B":bk,"R":[W_(0,5.7,.75,.95)],"L":[W_(0,5.7,.75,.95),W_(1.4,3.2,.85,1.2)]},{"plinth":.42,"plk":"house_brick","plt":"6a625c"})
 var F=side(W,D,"F")
 var st=C("c6b99e",ST)
 bx(g.part("house_trim"),F,Vector3(0,2.98,.015),Vector3(W+.05,.14,.06),st,16,0)
 dentils(F,W,H-.44,C("85796f"),"house_brick")
 dentils(side(W,D,"B"),W,H-.44,C("85796f"),"house_brick")
 roof("house_slate",I,W,D*.5,H,R,{"eave":.24,"v0":.08,"v1":.08,"sag":.12,"rough":1.3,"bargeh":.10,"barge":"ddd8cc","pipe":[1,-1],"gcol":"2c2f30","ridgec":"8a5442"})
 for i in 4:
  var x=-W*.5+u*i
  x=clampf(x,-W*.5+.42,W*.5-.42)
  chimney(I,Vector3(x,H+2.2,0),.62,1.35,2.2,"house_brick",C("8a7c72"),3 if i in [1,2] else 2,{"flash":[H,R,D*.5],"cowl":i==2})
 for i in 3:
  var x=(i-1)*u-1.35
  steps(F,x,.34,1.35,2)
  if i==1:hood(F,x,2.95,1.6,.85,"house_slate",{"ridgec":"8a5442","wood":"ddd8cc"})
  else:
   bx(g.part("house_trim"),F,Vector3(x,3.10,.38),Vector3(1.55,.09,.78),C("8b9094",ME),16,0)
   for k in [-1,1]:beam(g.part("house_trim"),F,Vector3(x+k*.62,2.62,.03),Vector3(x+k*.62,3.06,.52),.05,.05,C("e2ddd1",PA),X)
  lantern(F,Vector3(x+.78,2.15,0))
 shutters(F,f[2],C("51604e",PA))
 flowers(F,Vector3(u+1.15,1.02,.2),1.3)
 bx(g.part("house_trim"),F,Vector3(u+1.15,.96,.2),Vector3(1.35,.17,.19),C("6b4a33",PA))
 ivy(F,[[-W*.5+.35,1.5,.45,1.9],[W*.5-.3,2.2,.5,2.6]],f,13.)
 planting(F,-W*.5,W*.5,f,.3,.75)
 antenna(I,Vector3(4.1,H+R-.4,-.5))
 dish(I,Vector3(-3.1,5.7,-.9)*Vector3(1,1,0)+B*3.6)
# угловой магазин: витрины на две стороны, маркиза, вывеска
func village4():
 var W=10.6
 var D=8.2
 var H=6.2
 var R=3.9
 var t=C("c7a37a")
 var s={"kind":"case","lint":"band","band":"e3dccb","stone":"cfc6b3","frame":"f1ede3"}
 var shop={"kind":"plain","cols":3,"lint":"none","dep":.14,"frame":"2f4238","fw":.075,"cur":.05,"lit":1.,"sill":false}
 var f=[W_(-3.2,.62,2.9,2.05,shop),W_(3.1,.62,3.1,2.05,shop),W_(.05,.32,1.25,2.55,{"kind":"door","glz":true,"col":"2f4238","frame":"2f4238","lint":"none","dep":.3})]
 for x in [-3.6,-1.2,1.2,3.6]:f.append(W_(x,3.95,1.05,1.45,s))
 var r=[W_(-2.0,.62,2.8,2.05,shop),W_(-2.4,3.95,1.05,1.45,s),W_(0,3.95,1.05,1.45,s),W_(2.4,3.95,1.05,1.45,s),W_(2.4,.95,1.,1.4,s),W_(-.8,7.0,.8,1.1,s),W_(.8,7.0,.8,1.1,s)]
 shell(I,W,D,H,R,{"F":"house_plaster"},{"F":t},{"F":f,"R":r,"L":[W_(-2.2,3.95,1.05,1.45,s),W_(2.2,3.95,1.05,1.45,s),W_(0,7.,.9,1.1,s)],"B":[W_(-3,3.9,1.,1.4,s),W_(1,3.9,1.,1.4,s),W_(3,1.,1.,1.4,s)]},{"plinth":.5,"plt":"827b72"})
 var F=side(W,D,"F")
 var RR=side(W,D,"R")
 var q=g.part("house_trim")
 var gn=C("2f4238",PA)
 var wt=C("e3dccb",ST)
 for a in [[F,W,[-4.95,-1.4,-.95,1.05,1.42,4.95]],[RR,D,[-3.75,-.35]]]:
  for x in a[2]:
   bx(q,a[0],Vector3(x,1.62,.05),Vector3(.26,2.62,.13),gn,16)
   bx(q,a[0],Vector3(x,.42,.07),Vector3(.32,.30,.18),gn,16)
   bx(q,a[0],Vector3(x,2.86,.08),Vector3(.33,.14,.20),gn,16)
 # цоколь витрин, фриз с карнизом
 bx(q,F,Vector3(-3.18,.36,.03),Vector3(3.3,.50,.08),gn,16,0)
 bx(q,F,Vector3(3.18,.36,.03),Vector3(3.3,.50,.08),gn,16,0)
 bx(q,RR,Vector3(-2.05,.36,.03),Vector3(3.2,.50,.08),gn,16,0)
 bx(q,F,Vector3(0,3.18,.08),Vector3(W+.1,.52,.16),gn,16,0)
 bx(q,F,Vector3(0,3.48,.14),Vector3(W+.3,.09,.30),gn,16,0)
 bx(q,RR,Vector3(-2.05,3.18,.08),Vector3(4.3,.52,.16),gn,16,0)
 bx(q,RR,Vector3(-2.05,3.48,.14),Vector3(4.3,.09,.30),gn,16,0)
 awning(F,-3.2,3.02,3.1)
 awning(F,3.1,3.02,3.3)
 awning(RR,-2.0,3.02,3.0)
 marks.append(["Bäckerei Linde",Vector3(0,3.18,D*.5+.175),.27,Z,"e9d9a6"])
 marks.append(["Konditorei · Café",Vector3(W*.5+.175,3.18,2.05),.20,Vector3(0,PI*.5,0),"e9d9a6"])
 # крендель на кронштейне
 var dp=d.part("house_trim")
 var au=C("c69a45",ME)
 tube(dp,F,Vector3(5.1,3.95,0),Vector3(5.1,3.95,.95),.016,C("1f2122",ME),6)
 for k in 14:
  var a=TAU*k/14.
  var e=TAU*(k+1)/14.
  tube(dp,F,Vector3(5.1,3.58+sin(a)*.25,.62+cos(a)*.30),Vector3(5.1,3.58+sin(e)*.25,.62+cos(e)*.30),.032,au,6)
 for k in [-1,1]:tube(dp,F,Vector3(5.1,3.42,.62+k*.18),Vector3(5.1,3.76,.62-k*.10),.028,au,6)
 for k in ["F","R","L","B"]:
  var w=W if k in ["F","B"] else D
  bx(q,side(W,D,k),Vector3(0,H-.30 if k in ["F","B"] else H-.02,.05),Vector3(w+.1,.18,.12),wt,16,0)
 quoins(I,W,D,H-.2,"e3dccb",3.55)
 roof("house_clay",I,W,D*.5,H,R,{"eave":.40,"v0":.22,"v1":.22,"step":.165,"sag":.06,"barge":"e3dccb","pipe":[-1],"gcol":"6e6a62","ridgec":"7a4c3e"})
 for x in [-2.6,0.,2.6]:gablet(I,x,D*.5-.9,H+.95,1.2,1.7,1.15,.6,"house_plaster",t,"house_clay",{"barge":"e3dccb","ridgec":"7a4c3e"})
 steps(F,.05,.32,1.6,2)
 chimney(I,Vector3(-3.2,H+2.6,-.7),.8,.6,2.5,"house_brick",C("8c7a70"),2,{"flash":[H,R,D*.5]})
 # уличные столики с горшками
 for x in [-1.9,1.95]:shrub(F,Vector3(x,.42,.55),.75)
 for x in [-1.9,1.95]:lathe(q,F,Vector3(x,0,.55),[[.17,0.],[.23,.38],[.25,.42],[.20,.42],[.18,.36]],C("a4684a",CL),10)
func awning(fr,x,y,w):
 var p=g.part("house_trim")
 var n=int(w/.20)|1
 for i in n:
  var a=x-w*.5+w*i/n
  var b=a+w/n
  var t=C("b9b2a0" if i%2 else "8d3a30",FA)
  var A=Vector3(a,y-.42,1.05)
  var E=Vector3(b,y-.42,1.05)
  var c=Vector3(b,y,.10)
  var f=Vector3(a,y,.10)
  flat(p,fr,A,E,c,f,t)
  flat(p,fr,E,A,f,c,Color(t.r*.6,t.g*.6,t.b*.6,t.a))
  var m=(A+E)*.5-U*.20
  flat(p,fr,A-U*.13,E-U*.13,E,A,t)
  flat(p,fr,m,m+X*.001,E-U*.13,A-U*.13,t)
  flat(p,fr,E-U*.13,A-U*.13,A,E,t)
 for k in [-1,1]:tube(d.part("house_trim"),fr,Vector3(x+k*w*.49,y-.45,.05),Vector3(x+k*w*.49,y-.42,1.04),.012,C("2a2c2d",ME),5)
# полутораэтажный дом с мансардой и гаражом
func village5():
 var W=9.6
 var D=8.0
 var H=3.0
 var R=4.3
 var b=at(-1.9,0,0)
 var t=C("dcd8cd")
 var s={"kind":"case","lint":"none","stone":"9a958a","frame":"5a4434","dep":.16}
 var f=[W_(-3.1,.95,1.9,1.4,s),W_(-.35,.32,1.15,2.15,{"kind":"door","glz":true,"col":"5a4434","frame":"5a4434","lint":"none","dep":.2}),W_(2.8,.95,1.9,1.4,s)]
 var gs=[W_(-2.1,.95,1.2,1.35,s),W_(1.9,.95,1.2,1.35,s),W_(-1.05,3.85,1.15,1.35,s),W_(1.05,3.85,1.15,1.35,s)]
 shell(b,W,D,H,R,{"F":"house_plaster"},{"F":t},{"F":f,"L":gs,"R":[W_(-1.05,3.85,1.15,1.35,s),W_(1.05,3.85,1.15,1.35,s)],"B":[W_(-2.4,.4,2.2,2.1,{"kind":"plain","cols":2,"lint":"none","sill":false,"frame":"5a4434"}),W_(2.4,.95,1.4,1.3,s)]},{"plinth":.36,"plk":"house_plaster","plt":"77726a"})
 var F=b*side(W,D,"F")
 roof("house_pantile",b,W,D*.5,H,R,{"eave":.55,"v0":.45,"v1":.45,"step":.33,"th":.034,"sag":.03,"rough":.7,"barge":"5a4434","pipe":[-1],"gcol":"6d4a38","ridgec":"74493c"})
 for x in [-2.5,1.9]:gablet(b,x,D*.5-1.0,H+1.15,1.9,1.9,1.35,.85,"house_timber",C("6a5443",BRD),"house_pantile",{"frame":"5a4434","barge":"5a4434","ridgec":"74493c"})
 # навес над входом на столбах
 var q=g.part("house_timber")
 var w=C("5a4434",BEAM)
 for k in [-1,1]:
  beam(q,F,Vector3(-.35+k*.95,.0,1.25),Vector3(-.35+k*.95,2.55,1.25),.12,.12,w,X)
  beam(q,F,Vector3(-.35+k*.95,2.55,.0),Vector3(-.35+k*.95,2.55,1.5),.10,.14,w,X)
 roof("house_pantile",F*at(-.35,0,0),2.2,1.5,2.62,.75,{"sides":[1],"eave":.15,"v0":.1,"v1":.1,"step":.33,"sag":0.,"ridge":false,"gutter":false,"fascia":false,"lift":.03,"rough":.4,"barge":"5a4434","bargeh":.12})
 bx(g.part("house_trim"),F,Vector3(-.35,.05,.7),Vector3(2.3,.34,1.4),C("a09a8e",ST),4|16)
 lantern(F,Vector3(.55,2.1,0))
 chimney(b,Vector3(1.0,H+3.2,-.9),.62,.62,2.2,"house_brick",C("8a7f78"),1,{"flash":[H,R,D*.5],"cowl":true})
 antenna(b,Vector3(-3.4,H+R-.6,-.5),1.7)
 # гараж
 var c=b*at(W*.5+1.95,0,-.6)
 var GW=3.9
 var gf=[W_(0,.02,2.65,2.15,{"kind":"none","lint":"none","dep":.16,"sill":false})]
 for k in ["F","R","B"]:
  var ww=GW if k!="R" else 6.4
  wall("house_plaster",c*side(GW,6.4,k),[Vector2(-ww*.5,2.85),Vector2(ww*.5,2.85)],gf if k=="F" else ([W_(0,1.2,.9,.8,s)] if k=="R" else []),t,-2.,2.)
 var gfr=c*side(GW,6.4,"F")
 var p=g.part("house_trim")
 for i in 5:
  bx(p,gfr,Vector3(0,.24+i*.43,-.14),Vector3(2.62,.415,.05),C("e6e4de",ME),16|1|2,0)
  for j in 4:bx(d.part("house_trim"),gfr,Vector3(-.96+j*.64,.24+i*.43,-.115),Vector3(.52,.29,.016),C("dad8d1",ME),16)
 bx(d.part("house_trim"),gfr,Vector3(0,.86,-.10),Vector3(.18,.03,.03),C("2b2c2e",ME),16)
 for k in ["F","R","B"]:
  var ww=GW if k!="R" else 6.4
  bx(p,c*side(GW,6.4,k),Vector3(0,2.92,.0),Vector3(ww+.14,.16,.18),C("6e7173",ME),0,0)
 bx(p,c,Vector3(0,2.84,0),Vector3(GW-.1,.06,6.3),C("5c5a56",ST),1|2|4)
 bx(p,gfr,Vector3(0,-.02,1.2),Vector3(3.2,.10,2.4),C("8f8a80",ST),16)
 planting(F,-4.7,-1.4,f)
 planting(F,1.2,4.7,f)
# полуразрушенный кирпичный сарай
func jag(x0,x1,ys):
 # ступенчатый излом по кирпичу: ys опорные высоты
 var r=[]
 var n=int((x1-x0)/.23)
 var py=-1.
 for i in n+1:
  var x=x0+(x1-x0)*i/n
  var f=float(i)/n*(ys.size()-1)
  var k=mini(int(f),ys.size()-2)
  var y=round((lerpf(ys[k],ys[k+1],f-k)+rng.randf_range(-.16,.10))/.075)*.075
  if py>=0.:r.append(Vector2(x,py))
  r.append(Vector2(x,y))
  py=y
 return r
func shard(key,fr,prof,holes,t,th=.25):
 wall(key,fr,prof,holes,t)
 var ip=[]
 for p in prof:ip.push_front(Vector2(-p.x,p.y))
 var ih=[]
 for o in holes:ih.append(W_(-o.x,o.y,o.w,o.h,{"kind":"none","lint":"none","dep":.0,"sill":false}))
 wall(key,fr*at(0,0,-th,PI),ip,ih,Color(t.r*.85,t.g*.85,t.b*.85,1.))
 var h=g.part(key)
 for i in prof.size()-1:
  var a=prof[i]
  var b=prof[i+1]
  if a.distance_to(b)<.002:continue
  quad(h,fr*Vector3(a.x,a.y,0),fr*Vector3(b.x,b.y,0),fr*Vector3(b.x,b.y,-th),fr*Vector3(a.x,a.y,-th),Vector2(a.x,a.y),Vector2(b.x,b.y),Vector2(b.x,b.y+th),Vector2(a.x,a.y+th),t)
func village6():
 var W=7.8
 var D=5.6
 var H=3.2
 var R=2.5
 var br=C("83766c")
 var F=side(W,D,"F")
 var s={"kind":"void","lint":"brick","arch":.12,"dep":.24,"sill":true,"stone":"8d8474"}
 var f=[W_(-2.4,1.0,.95,1.2,s),W_(-.3,.0,1.35,2.3,{"kind":"gate","col":"5e4a3a","lint":"beam","dep":.12,"sill":false}),W_(2.1,1.0,.95,1.2,{"kind":"none","lint":"brick","arch":.12,"dep":.24,"stone":"8d8474"})]
 shard("house_brick",F,jag(-W*.5,W*.5,[H,H,H,H,H,3.1,2.55,2.9,2.3]),f,br)
 var gp=[Vector2(-D*.5,H),Vector2(0,H+R),Vector2(D*.5,H)]
 shard("house_brick",side(W,D,"L"),gp,[W_(0,3.4,.6,.8,s)],br)
 shard("house_brick",side(W,D,"B"),jag(-W*.5,W*.5,[1.2,1.9,1.5,2.6,H,H,H,H]),[],br)
 shard("house_brick",side(W,D,"R"),jag(-D*.5,D*.5,[2.2,2.7,3.6,4.4,3.3,2.1,1.6]),[W_(-.5,1.1,.9,1.1,{"kind":"none","lint":"beam","dep":.24})],br)
 bx(g.part("house_rubble"),I,Vector3(0,-.9,0),Vector3(W+.1,2.2,D+.1),C("7a756a"),4|8)
 # уцелевшая часть крыши и голые стропила
 var L=4.3
 roof("house_clay",at(-W*.5+L*.5,0,0),L,D*.5,H,R,{"eave":.28,"v0":.12,"v1":.0,"step":.165,"sag":.16,"rough":3.2,"gutter":false,"bargeh":.12,"barge":"5a4a3c","ridgec":"7c4635"})
 var q=g.part("house_timber")
 var w=C("6b5a49",BEAM)
 beam(q,I,Vector3(-W*.5+.2,H+R-.10,0),Vector3(2.7,H+R-.32,0),.10,.18,w,B)
 for i in 5:
  var x=.75+i*.62
  for k in [-1,1]:
   if (i==3 and k>0) or (i==4 and k<0):continue
   beam(q,I,Vector3(x,H+R-.10-.05*i,0),Vector3(x+rng.randf_range(-.06,.06),H-.05,k*(D*.5+.1)),.08,.13,w,X)
 for i in 3:beam(q,I,Vector3(.5,H+R*(.25+.22*i)-.05*i,D*.5*(.75-.22*i)),Vector3(2.+.4*i,H+R*(.25+.22*i)-.12*i,D*.5*(.75-.22*i)),.05,.03,w,B)
 beam(q,I,Vector3(2.3,.1,1.2),Vector3(3.2,2.4,-1.4),.10,.13,w,X)
 # завал из кирпича
 var h=g.part("house_trim")
 for i in 70:
  var a=rng.randf()*TAU
  var r=abs(rng.randfn(0,.8))
  var p=Vector3(3.6+cos(a)*r*1.1,0,1.4+sin(a)*r*1.5)
  p.y=max(0.,.42-r*.25)*rng.randf()+.03
  bx(h,Transform3D(Basis.from_euler(Vector3(rng.randf()*1.2,rng.randf()*TAU,rng.randf()*.9)),p),Z,Vector3(.235,.065,.11),jit(C("8c4a34",CL),.25))
 bx(g.part("house_brick"),I,Vector3(0,.02,0),Vector3(W-.4,.06,D-.4),C("4a443c"),4)
 ivy(F,[[-3.6,1.3,.45,1.7],[1.15,1.9,.55,1.8],[3.2,1.1,.7,1.3]],f,14.,.26)
 ivy(side(W,D,"R"),[[1.6,1.2,1.0,1.4],[-1.8,1.2,.7,1.4]],[],13.,.26)
 stems(F,1.1,2.4,4)
 planting(F,-3.9,3.9,f,.35,1.2)
 planting(side(W,D,"R"),-2.8,2.8,[],.4,1.2)
 shrub(I,Vector3(1.9,.0,-.8),1.7)
 shrub(I,Vector3(3.,.0,.5),1.3)
# фахверк с нависающим этажом
func fach(fr,W,y0,y1,holes,brace=true,gable=0.):
 var q=g.part("house_timber")
 var w=C("4a3426",BEAM)
 var b=.17
 var z=.022
 var put=func(a,c,k):
  var m=(a+c)*.5
  var l=a.distance_to(c)
  var dr=(c-a).normalized()
  bx(q,fr*Transform3D(Basis(Vector3(dr.y,-dr.x,0),Vector3(dr.x,dr.y,0),B),Vector3(m.x,m.y,z-.03)),Z,Vector3(k,l,.07),Color(w.r,w.g,w.b,BEAM),16)
 for y in [y0+b*.5,y1-b*.5]:put.call(Vector3(-W*.5,y,0),Vector3(W*.5,y,0),b)
 var posts=[-W*.5+b*.5,W*.5-b*.5]
 var rail=y0+.95
 for o in holes:
  if o.y<y0 or o.y>y1:continue
  posts.append(o.x-o.w*.5-b*.45)
  posts.append(o.x+o.w*.5+b*.45)
  put.call(Vector3(o.x-o.w*.5-.1,o.y-b*.45,0),Vector3(o.x+o.w*.5+.1,o.y-b*.45,0),b*.9)
  put.call(Vector3(o.x-o.w*.5-.1,o.y+o.h+b*.45,0),Vector3(o.x+o.w*.5+.1,o.y+o.h+b*.45,0),b*.9)
 posts=uniq(posts)
 var add=[]
 for i in posts.size()-1:
  var s=posts[i+1]-posts[i]
  if s>1.7:add.append((posts[i]+posts[i+1])*.5)
 posts=uniq(posts+add)
 for x in posts:put.call(Vector3(x,y0+b,0),Vector3(x,y1-b,0),b*.95)
 for i in posts.size()-1:
  var a=posts[i]
  var c=posts[i+1]
  var hole=false
  for o in holes:
   if o.y>=y0 and o.y<y1 and abs(o.x-(a+c)*.5)<o.w*.5:hole=true
  if hole or c-a<.42:continue
  if brace and (i==0 or i==posts.size()-2):
   var l=i==0
   put.call(Vector3(a+.08 if l else c-.08,y0+b,0),Vector3(c-.08 if l else a+.08,y1-b,0),b*.85)
  else:
   put.call(Vector3(a,rail,0),Vector3(c,rail,0),b*.8)
   put.call(Vector3(a+.05,y0+b,0),Vector3(c-.05,rail,0),b*.62)
   put.call(Vector3(c-.05,y0+b,0),Vector3(a+.05,rail,0),b*.62)
func village7():
 var W=9.4
 var D=7.2
 var H1=2.75
 var H=5.35
 var R=4.6
 var t=C("e2d6ba")
 var s={"kind":"case","lint":"none","stone":"6b4d38","dep":.10,"frame":"efe9db","sill":true}
 var sb=s.duplicate()
 sb.shut="7a3b2c"
 sb.solid=true
 sb.shut2="8c4a38"
 var f=[W_(-3.1,1.05,1.05,1.25,{"kind":"case","lint":"sand","band":"b08a72","stone":"a88269"}),W_(3.1,1.05,1.05,1.25,{"kind":"case","lint":"sand","band":"b08a72","stone":"a88269"}),W_(1.2,1.05,1.05,1.25,{"kind":"case","lint":"sand","band":"b08a72","stone":"a88269"}),W_(-1.0,.36,1.15,2.15,{"kind":"door","col":"4a5d50","arch":.28,"lint":"sand","band":"b08a72","key":true,"dep":.22})]
 shell(I,W,D,H1,0.,{"F":"house_oldplaster"},{"F":C("d8c7a4")},{"F":f,"R":[W_(1.6,1.05,1.,1.2,s),W_(-1.6,1.05,1.,1.2,s)],"L":[W_(0,1.05,1.,1.2,s)]},{"plinth":.7,"plk":"house_ashlar","plt":"8c7a6c"})
 # верхний этаж с выносом
 var W2=W+.24
 var D2=D+.7
 var hx=[W_(-3.35,3.72,.95,1.12,sb),W_(-1.1,3.72,.95,1.12,s),W_(1.1,3.72,.95,1.12,s),W_(3.35,3.72,.95,1.12,sb)]
 var gx=[W_(-1.7,3.72,.95,1.12,s),W_(1.7,3.72,.95,1.12,s),W_(-.62,6.35,.8,1.0,s),W_(.62,6.35,.8,1.0,s)]
 hx[1].box=true
 hx[2].box=true
 for k in ["F","R","B","L"]:
  var w=W2 if k in ["F","B"] else D2
  var pr=[Vector2(-w*.5,H-.04),Vector2(w*.5,H-.04)]
  if k in ["R","L"]:pr=[Vector2(-w*.5,H),Vector2(0,H+R),Vector2(w*.5,H)]
  var hl=hx.duplicate(true) if k=="F" else ([hx[0],hx[3]] if k=="B" else gx)
  if k=="B":hl=[W_(-2,3.72,.95,1.12,s),W_(2,3.72,.95,1.12,s)]
  var fr=side(W2,D2,k)
  wall("house_plaster",fr,pr,hl,t,H1)
  fach(fr,w,H1+.05,H,hl)
  if k in ["R","L"]:
   var w3=w*(1.-1.95/R)
   fach(fr,w3,H+.02,H+1.98,hl,false)
   var q=g.part("house_timber")
   var c=C("4a3426",BEAM)
   for e in [-1,1]:
    beam(q,fr,Vector3(e*(w*.5-.1),H,.0),Vector3(e*.05,H+R-.1,.0),.07,.17,c,B)
   bx(q,fr,Vector3(0,H+3.1,0),Vector3(.16,2.4,.06),c,16)
   for e in [-1,1]:beam(q,fr,Vector3(e*.08,H+2.1,.0),Vector3(e*.85,H+3.0,.0),.06,.12,c,B)
 var tb=g.part("house_timber")
 var c=C("4a3426",BEAM)
 bx(tb,I,Vector3(0,H1+.02,0),Vector3(W2,.10,D2),c,8,0)
 for i in 15:
  for k in [-1,1]:bx(tb,I,Vector3(-W*.5+.15+(W-.3)*i/14.,H1-.09,k*(D*.5+.13)),Vector3(.13,.16,.50),c,16 if k>0 else 32,2)
 roof("house_clay",I,W2,D2*.5,H,R,{"eave":.45,"v0":.30,"v1":.30,"step":.165,"sag":.13,"rough":1.8,"barge":"4a3426","raft":.62,"rafc":"4a3426","pipe":[1],"jog":[H1+.35,.35],"gcol":"6d4a38","ridgec":"7a4c3e"})
 for x in [-2.4,2.4]:gablet(I,x,D2*.5-.95,H+1.05,1.3,1.7,1.05,.75,"house_timber",C("5b4433",BRD),"house_clay",{"barge":"4a3426","ridgec":"7a4c3e"})
 var F=side(W,D,"F")
 steps(F,-1.0,.36,1.7,2,"a88f7a")
 lantern(F,Vector3(-.05,2.05,0))
 chimney(I,Vector3(.6,H+3.6,.9),.75,.62,2.3,"house_brick",C("8a7468"),2,{"flash":[H,R,D2*.5]})
 planting(F,.0,4.8,f,.3,.9)
 ivy(F,[[-4.35,1.2,.42,1.5]],f,13.)
 shrub(F,Vector3(-2.1,0,.35),.8)
# кирпичный дом щипцом к дороге, арочные окна со ставнями и геранью
func village8():
 var W=9.6
 var D=7.6
 var H=3.5
 var R=4.7
 var b=at(0,0,0,-PI*.5)
 var br=C("9a8272")
 var s={"arch":.20,"kind":"case","stone":"b7ab94","shut":"5d4a38","box":true,"frame":"f0ece2","lh":.24}
 var fr=[W_(-2.45,1.15,1.05,1.55,s),W_(2.45,1.15,1.05,1.55,s),W_(0,.45,1.15,2.45,{"kind":"door","arch":.22,"col":"4a3a2c","glz":true,"lh":.24,"dep":.24}),W_(-1.25,4.1,.95,1.4,s),W_(1.25,4.1,.95,1.4,s),W_(0,6.35,.6,.6,{"kind":"case","arch":.29,"stone":"b7ab94"})]
 var sd=[]
 for x in [-3.2,-.2,2.8]:sd.append(W_(x,1.15,1.05,1.5,{"arch":.20,"kind":"case","stone":"b7ab94","lh":.24}))
 shell(b,W,D,H,R,{"F":"house_brick"},{"F":br},{"R":fr,"F":sd,"B":sd.duplicate(true),"L":[W_(0,4.1,1.,1.4,{"arch":.2})]},{"plinth":.72,"plk":"house_ashlar","plt":"948a7e"})
 var F=b*side(W,D,"R")
 var q=g.part("house_brick")
 for e in [-1,1]:
  # лопатки по углам и зубчатый фриз под свесом щипца
  bx(q,F,Vector3(e*(D*.5-.22),H*.5+.3,.04),Vector3(.48,H-.6,.09),br,16)
  var n=17
  for i in n:
   var x=e*(D*.5-.35-(D*.5-.55)*i/n)
   var y=H+R*(1.-abs(x)/(D*.5))-.34
   bx(q,F,Vector3(x,y,.04),Vector3(.12,.26,.09),br,16)
 bx(q,F,Vector3(0,3.62,.03),Vector3(D+.05,.15,.08),br,16,0)
 roof("house_clay",b,W,D*.5,H,R,{"eave":.38,"v0":.25,"v1":.32,"step":.165,"sag":.09,"rough":1.3,"barge":"5d4a38","pipe":[1],"gcol":"5f6466","ridgec":"7a4c3e"})
 for k in [1,-1]:gablet(b*at(0,0,0,0. if k>0 else PI),.6*k,D*.5-1.05,H+1.35,1.7,2.,1.3,.85,"house_timber",C("6e5644",BRD),"house_clay",{"barge":"5d4a38","ridgec":"7a4c3e"})
 steps(F,0,.45,1.7,3,"9f988a")
 lantern(F,Vector3(.95,2.35,0))
 chimney(b,Vector3(-2.6,H+3.5,.0),.62,.95,2.4,"house_brick",C("8a7468"),2,{"flash":[H,R,D*.5]})
 planting(F,-3.7,3.7,fr,.32,.9)
 ivy(b*side(W,D,"F"),[[-4.1,1.3,.6,1.6]],sd,12.)
# длинный приземистый кирпичный дом под жестью
func village9():
 var W=12.6
 var D=7.0
 var H=3.34
 var R=3.7
 var br=C("85746a")
 var s={"arch":.12,"kind":"case","stone":"c9c2b2","frame":"e9e6dd","lh":.22}
 var f=[]
 for x in [-5.0,-2.9,2.5,4.9]:f.append(W_(x,1.0,1.1,1.5,s))
 f.append(W_(-.2,.36,1.1,2.35,{"kind":"door","arch":.12,"col":"6a7378","glz":true,"dep":.22,"lh":.22}))
 var e=[W_(-1.7,1.0,1.05,1.45,s),W_(1.7,1.0,1.05,1.45,s),W_(-.9,4.0,.85,1.2,s),W_(.9,4.0,.85,1.2,s)]
 shell(I,W,D,H,R,{"F":"house_brick","L":"house_oldplaster"},{"F":br,"L":C("b9ad96")},{"F":f,"R":e,"L":e.duplicate(true),"B":[W_(-3.6,1.,1.1,1.4,s),W_(0,1.,1.1,1.4,s),W_(3.6,1.,1.1,1.4,s)]},{"plinth":.62,"plk":"house_plaster","plt":"bdb8ab"})
 var F=side(W,D,"F")
 for k in ["F","B"]:dentils(side(W,D,k),W,H-.44,C("7a6a60"),"house_brick")
 roof("house_pantile",I,W,D*.5,H,R,{"eave":.42,"v0":.25,"v1":.25,"step":.33,"th":.034,"sag":.12,"rough":1.6,"barge":"6d5a4a","pipe":[1,-1],"gcol":"7e8486","ridgec":"74493c"})
 # щипец над входом
 var c=F*at(-.2,0,-.05)
 gablet(I,-.2,D*.5-.35,H+.55,2.4,2.4,1.35,1.05,"house_brick",br,"house_pantile",{"barge":"6d5a4a","ridgec":"74493c"})
 steps(F,-.2,.36,1.7,2)
 bx(g.part("house_trim"),c,Vector3(0,2.98,.42),Vector3(1.9,.07,.85),C("7e8486",ME),16,0)
 for k in [-1,1]:tube(g.part("house_trim"),c,Vector3(k*.8,2.55,.05),Vector3(k*.8,2.94,.6),.018,C("34373a",ME),5)
 for x in [-3.9,3.1]:chimney(I,Vector3(x,H+2.6,0),.6,.6,2.1,"house_brick",C("83685c"),1,{"flash":[H,R,D*.5],"cowl":x>0.})
 planting(F,-6.,6.,f,.32,.8)
 antenna(I,Vector3(5.2,H+R-.5,-.3),2.2)
#================================================================= АЛЬПЫ
# торцы брёвен в обло
func logends(b,W,D,y0,y1):
 if low:return
 var q=g.part("house_timber")
 var n=int((y1-y0)/.21)
 for i in n:
  var y=y0+.21*(i+.5)
  var c=jit(C("5a4a3e",BEAM),.16)
  for sx in [-1,1]:
   for sz in [-1,1]:
    if i%2:bx(q,b,Vector3(sx*(W*.5+.09),y,sz*(D*.5-.085)),Vector3(.24,.19,.15),c,1 if sx>0 else 2,0)
    else:bx(q,b,Vector3(sx*(W*.5-.085),y,sz*(D*.5+.09)),Vector3(.15,.19,.24),c,16 if sz>0 else 32,2)
# балкон с резными балясинами
const BAL=[[0.,.055],[.10,.055],[.16,.030],[.25,.052],[.36,.050],[.45,.022],[.56,.050],[.66,.048],[.74,.030],[.81,.055],[.86,.055]]
func balcony(fr,x,y,w,dep,o={}):
 var q=g.part("house_timber")
 var c=C(o.get("col","4c3d33"),BEAM)
 var n=int(w/1.15)
 for i in n+1:
  var xx=x-w*.5+.08+(w-.16)*i/n
  beam(q,fr,Vector3(xx,y-.12,-.1),Vector3(xx,y-.12,dep+.10),.12,.17,c,X)
 bx(q,fr,Vector3(x,y,dep*.5),Vector3(w,.05,dep),C("7a6250",BRD),0,0)
 bx(q,fr,Vector3(x,y-.02,dep+.01),Vector3(w+.04,.15,.05),c,0,0)
 var runs=[[fr*at(x,y,dep),w]]
 for k in [-1,1]:runs.append([fr*at(x+k*w*.5,y,dep*.5,k*PI*.5),dep])
 for r in runs:
  var f=r[0]
  var l=r[1]
  bx(q,f,Vector3(0,1.0,-.02),Vector3(l+.08,.07,.12),c,0,0)
  bx(q,f,Vector3(0,.90,-.03),Vector3(l,.09,.04),c,0,0)
  bx(q,f,Vector3(0,.10,-.03),Vector3(l,.09,.04),c,0,0)
  if low:
   flat(q,f,Vector3(-l*.5,.12,0),Vector3(l*.5,.12,0),Vector3(l*.5,.92,0),Vector3(-l*.5,.92,0),Color(c.r*.8,c.g*.8,c.b*.8,BRD))
   continue
  var m=int(l/.128)
  for i in m:
   var xx=-l*.5+l*(i+.5)/m
   var t=jit(c,.14)
   for j in BAL.size()-1:
    var a=BAL[j]
    var e=BAL[j+1]
    var p=[Vector3(xx-a[1],.08+a[0],0),Vector3(xx+a[1],.08+a[0],0),Vector3(xx+e[1],.08+e[0],0),Vector3(xx-e[1],.08+e[0],0)]
    quad(q,f*p[0],f*p[1],f*p[2],f*p[3],Vector2(xx,p[0].y),Vector2(xx+.1,p[0].y),Vector2(xx+.1,p[2].y),Vector2(xx,p[2].y),t)
 if o.has("top"):
  for i in o.get("posts",4):
   var xx=x-w*.5+.08+(w-.16)*i/(o.get("posts",4)-1.)
   var tp=o.top.call(xx) if o.top is Callable else o.top
   beam(q,fr,Vector3(xx,y,dep-.05),Vector3(xx,tp,dep-.05),.13,.13,c,X)
   for e in [-1,1]:
    if (i==0 and e<0) or (i==o.get("posts",4)-1 and e>0):continue
    beam(q,fr,Vector3(xx,tp-.55,dep-.05),Vector3(xx+e*.42,tp-.06,dep-.05),.09,.09,c,B)
 if o.get("flowers",true):
  var m2=max(1,int(w/1.75))
  var hue=o.get("hue",.1)
  for i in m2:
   spot(fr,x+i*.7,y)
   if m2>3 and rng.randf()<.16:continue
   var xx=x-w*.5+w*(i+.5)/m2
   bx(g.part("house_trim"),fr,Vector3(xx,y+.93,dep+.13),Vector3(1.12,.17,.19),C("5d4b3c",PA))
   flowers(fr,Vector3(xx,y+.99,dep+.13),1.02,hue if i%3 else hue+.3)
func purlins(b,W,hw,H,R,ov,oe,back=.9):
 # прогоны под свесом щипца с фигурными концами
 var q=g.part("house_timber")
 var c=C("4c3d33",BEAM)
 for z in [0.,-hw*.52,hw*.52,-hw-.02,hw+.02]:
  var y=H+R*(1.-abs(z)/hw)-.10
  beam(q,b,Vector3(W*.5-.3,y,z),Vector3(W*.5+ov-.22,y,z),.20,.24,c,B)
  beam(q,b,Vector3(-W*.5+.3,y,z),Vector3(-W*.5-back+.2,y,z),.20,.24,c,B)
  beam(q,b,Vector3(W*.5-.1,y-.22,z),Vector3(W*.5+ov*.55,y-.22,z),.18,.20,c,B)
  beam(q,b,Vector3(W*.5,y-.85,z),Vector3(W*.5+ov*.5,y-.30,z),.13,.13,c,B)
func shed_roof(key,b,W,hw,H,R,o):
 # общие настройки альпийской кровли
 var r={"step":.20,"th":.026,"sag":.10,"rough":1.5,"bargeh":.26,"barge":"4c3d33","raft":.85,"rafc":"4c3d33","board":"7a6250","fascia":false,"ridgek":"","ridgec":"6a5a4d","ridger":.10,"gcol":"6b5a4c"}
 r.merge(o,true)
 return roof(key,b,W,hw,H,R,r)
func alpine(b,W,D,H1,H,R,low,up,tl,tu,o={}):
 # белый каменный низ, сруб, дощатый щипец
 shell(b,W,D,H1,0.,{"F":o.get("lowk","house_plaster")},{"F":tl},low,{"plinth":o.get("plinth",.75),"plk":"house_rubble","plt":"7c776c"})
 var dw=.10
 for k in ["F","R","B","L"]:
  var w=(W if k in ["F","B"] else D)+dw
  var fr=b*side(W+dw,D+dw,k)
  var hl=[]
  var hg=[]
  for h in up.get(k,[]):
   if h.y>H-.2:hg.append(h)
   else:hl.append(h)
  wall("house_timber",fr,[Vector2(-w*.5,H+.05),Vector2(w*.5,H+.05)],hl,tu,H1-.02)
  if k in ["R","L"]:
   var m=R*(1.-0.)
   wall("house_timber",fr*at(0,0,.05),[Vector2(-w*.5,H),Vector2(0,H+m+.04),Vector2(w*.5,H)],hg,C(o.get("gab","5e4c3f"),BRD),H-.02)
   bx(g.part("house_timber"),fr,Vector3(0,H,.05),Vector3(w+.1,.20,.16),C("4c3d33",BEAM),16,0)
 bx(g.part("house_timber"),b,Vector3(0,H1,0),Vector3(W+dw+.10,.20,D+dw+.10),C("4c3d33",BEAM),8,0)
 logends(b,W+dw,D+dw,H1+.1,H)
# шале щипцом к дороге: два балкона, герань
func chalet0():
 var W=10.6
 var D=9.6
 var H1=2.75
 var H=5.55
 var R=2.55
 var b=at(0,0,-1.2,-PI*.5)
 var pl=C("e4e0d6")
 var lg=C("5c4a3e",LOG)
 var s={"kind":"case","lint":"none","stone":"a89f8e","dep":.18,"frame":"efe9dc","shut":"47553f","solid":true,"shut2":"7b8570"}
 var a={"kind":"case","lint":"band","band":"efe9dc","bw":.10,"stone":"cfc6b4","dep":.10,"frame":"efe9dc","shut":"47553f","solid":true,"shut2":"7b8570","rev":"house_trim","revt":"d8d0c0"}
 var low={"R":[W_(-3.2,1.15,1.05,1.15,s),W_(-.6,.40,1.2,2.15,{"kind":"door","col":"5a3f2c","arch":.3,"lint":"band","band":"cbbfa6","bw":.17,"dep":.24}),W_(2.7,1.15,1.05,1.15,s)],"F":[W_(-3.2,1.2,.85,.95,s),W_(0,1.2,.85,.95,s),W_(3.2,1.2,.85,.95,s)],"B":[W_(-2,1.2,.85,.95,s),W_(2,1.2,.85,.95,s)],"L":[W_(0,1.2,.85,.95,s)]}
 var up={"R":[W_(-3.3,3.75,1.0,1.15,a),W_(-.9,3.02,1.0,2.0,{"kind":"door","glz":true,"col":"6b4a33","lint":"none","dep":.12}),W_(1.3,3.75,1.0,1.15,a),W_(3.5,3.75,1.0,1.15,a),W_(-.75,6.15,.85,1.1,{"kind":"case","lint":"band","band":"efe9dc","bw":.09,"dep":.08}),W_(.75,6.15,.85,1.1,{"kind":"case","lint":"band","band":"efe9dc","bw":.09,"dep":.08})],"F":[W_(-3.2,3.75,.95,1.1,a),W_(0,3.75,.95,1.1,a),W_(3.2,3.75,.95,1.1,a)],"B":[W_(-2.4,3.75,.95,1.1,a),W_(2.4,3.75,.95,1.1,a)],"L":[W_(-2,3.75,.95,1.1,a),W_(2,3.75,.95,1.1,a)]}
 alpine(b,W,D,H1,H,R,low,up,pl,lg)
 var F=b*side(W,D,"R")
 var hw=D*.5
 var rf=func(x):return H+R*(1.-abs(x)/hw)-.12
 balcony(F,0,H1+.17,D+.5,1.25,{"top":rf,"posts":5})
 balcony(F,0,H+.30,4.4,1.05,{})
 purlins(b,W,hw,H,R,2.0,1.35)
 shed_roof("house_shingle",b,W,hw,H,R,{"eave":1.35,"v0":1.1,"v1":2.0,"pipe":[-1]})
 chimney(b,Vector3(-1.4,H+1.3,1.1),.85,.85,2.4,"house_plaster",C("ddd8cc"),0)
 chimney_lid(b,Vector3(-1.4,H+4.0,1.1),.85)
 steps(F,-.6,.40,1.8,2)
 bench_(F*at(2.7,0,.45))
 planting(F,-4.6,-2.,low.R,.4,.8)
 stacked_wood(b*side(W,D,"F")*at(1.7,0,.42),2.2,1.35)
 planting(b*side(W,D,"F"),-5.,.2,[],.4,.7)
func chimney_lid(b,p,w):
 var q=g.part("house_trim")
 for sx in [-1,1]:
  for sz in [-1,1]:bx(q,b,p+Vector3(sx*w*.36,.14,sz*w*.36),Vector3(.13,.30,.13),C("cfc9bb",ST),4|8)
 for k in [-1,1]:beam(q,b,p+Vector3(k*(w*.5+.16),.27,0),p+Vector3(0,.50,0),w+.24,.05,C("6d655a",ST),B)
func bench_(f):
 if low:return
 var q=g.part("house_timber")
 var c=C("7a6048",BEAM)
 for k in [-1,1]:
  bx(q,f,Vector3(k*.68,.21,0),Vector3(.08,.44,.36),c,4)
  beam(q,f,Vector3(k*.68,.42,-.15),Vector3(k*.68,.92,-.24),.07,.05,c,X)
 for i in 3:bx(q,f,Vector3(0,.45,-.13+.13*i),Vector3(1.62,.045,.115),jit(c),0,0)
 for i in 2:bx(q,f,Vector3(0,.66+.18*i,-.17-.03*i),Vector3(1.62,.13,.035),jit(c),0,0)
func stacked_wood(f,w,h):
 var q=g.part("house_timber")
 var e=g.part("house_trim")
 if low:
  bx(e,f,Vector3(0,h*.5,0),Vector3(w,h,.4),C("8a7050",PA),4|16,2)
  return
 var ny=int(h/.135)
 for j in ny:
  var n=int(w/.15)
  for i in n:
   var r=rng.randf_range(.055,.082)
   var x=-w*.5+w*(i+.5)/n+(.04 if j%2 else -.03)
   var y=.07+j*.132
   var z=rng.randf_range(-.03,.03)
   var k=q.pt.size()
   tube(q,f,Vector3(x,y,-.2),Vector3(x,y,.20+z),r,jit(C("6b5644",BEAM),.2),6,-1.,false)
   var c=e.pt.size()
   var t=jit(C(["b48f63","a27d55","c09c72"][rng.randi()%3],PA),.12)
   for m in 6:
    var a=TAU*m/6.
    e.v(f*Vector3(x+cos(a)*r,y+sin(a)*r,.20+z),f.basis.z,Vector2(cos(a)*r,sin(a)*r),t)
   for m in range(1,5):e.ix.append_array(PackedInt32Array([c,c+m+1,c+m]))
 for k in [-1,1]:bx(q,f,Vector3(k*(w*.5+.06),h*.5,0),Vector3(.08,h+.25,.10),C("6b5644",BEAM),4)
# дом вдоль дороги: балкон под свесом, терраса на подпорной стенке, дровяник
func chalet1():
 var W=12.2
 var D=8.6
 var H1=2.7
 var H=5.35
 var R=2.3
 var b=at(0,0,-.8)
 var s={"kind":"case","lint":"none","stone":"a89f8e","dep":.2,"frame":"efe9dc"}
 var a={"kind":"case","lint":"band","band":"efe9dc","bw":.10,"stone":"cfc6b4","dep":.10,"frame":"efe9dc","shut":"7a4438","solid":true,"shut2":"c9beac","rev":"house_trim","revt":"d8d0c0"}
 var low={"F":[W_(-4.6,1.15,1.,1.05,s),W_(-2.2,1.15,1.,1.05,s),W_(.6,.42,1.15,2.1,{"kind":"door","col":"5a3f2c","lint":"beam","dep":.24}),W_(3.9,.1,2.3,2.25,{"kind":"gate","col":"5e4836","lint":"beam","sill":false,"dep":.2})],"R":[W_(-2,1.15,.9,1.,s),W_(2,1.15,.9,1.,s)],"L":[W_(0,1.15,.9,1.,s)],"B":[W_(0,1.15,.9,1.,s)]}
 var up={"F":[W_(-4.7,3.6,1.,1.15,a),W_(-2.3,3.6,1.,1.15,a),W_(.1,2.95,1.,1.95,{"kind":"door","glz":true,"col":"6b4a33","lint":"none","dep":.12}),W_(2.5,3.6,1.,1.15,a),W_(4.9,3.6,1.,1.15,a)],"R":[W_(-2.1,3.6,1.,1.15,a),W_(2.1,3.6,1.,1.15,a),W_(0,5.75,.9,1.05,a)],"L":[W_(-2.1,3.6,1.,1.15,a),W_(2.1,3.6,1.,1.15,a),W_(0,5.75,.9,1.05,a)],"B":[W_(-3,3.6,1.,1.15,a),W_(3,3.6,1.,1.15,a)]}
 alpine(b,W,D,H1,H,R,low,up,C("e7e3da"),C("54443a",LOG),{"gab":"57473b"})
 var F=b*side(W,D,"F")
 balcony(F,0,H1+.16,W+.2,1.15,{"top":H-.70,"posts":6,"hue":.0})
 purlins(b,W,D*.5,H,R,1.5,1.5,1.5)
 shed_roof("house_shingle",b,W,D*.5,H,R,{"eave":1.55,"v0":1.5,"v1":1.5,"sag":.13,"pipe":[1]})
 chimney(b,Vector3(2.3,H+1.6,-.4),1.0,.8,2.0,"house_plaster",C("ddd8cc"),0)
 chimney_lid(b,Vector3(2.3,H+3.9,-.4),.95)
 steps(F,.6,.42,1.7,2)
 stacked_wood(F*at(-3.4,0,.42),1.05,.95)
 bench_(F*at(-.95,0,.45))
 planting(b*side(W,D,"R"),-4.,4.,[],.4,.8)
# гостиница: белёная, два балкона во всю ширину, расписные наличники
func chalet2():
 var W=12.6
 var D=11.6
 var H=8.1
 var R=3.1
 var b=at(0,0,-1.1,-PI*.5)
 var t=C("e9e2cf")
 var s={"kind":"case","lint":"band","band":"c99f5e","bw":.12,"stone":"c0b196","shut":"3f4d3c","solid":true,"shut2":"6f7a66","dep":.17,"frame":"f0ebdf"}
 var fr=[W_(0,.45,1.7,2.4,{"kind":"door","col":"5a3f2c","arch":.5,"glz":false,"lint":"band","band":"c99f5e","bw":.2,"key":true,"dep":.3})]
 for x in [-4.3,-2.2,2.2,4.3]:fr.append(W_(x,1.25,1.05,1.35,s))
 for y in [3.95,6.55]:
  for x in [-4.3,-2.2,2.2,4.3]:fr.append(W_(x,y,1.05,1.3,s))
  fr.append(W_(0,y-.72,1.1,2.05,{"kind":"door","glz":true,"col":"6b4a33","lint":"band","band":"c99f5e","dep":.16}))
 var sd=[]
 for x in [-4.4,-1.5,1.5,4.4]:
  for y in [1.25,3.95,6.4]:sd.append(W_(x,y,1.05,1.3,s))
 shell(b,W,D,H,0.,{"F":"house_plaster"},{"F":t},{"R":fr,"F":sd,"B":[sd[0],sd[1],sd[4],sd[6],sd[7],sd[10]],"L":[W_(-3,3.95,1.,1.3,s),W_(3,3.95,1.,1.3,s)]},{"plinth":.8,"plk":"house_rubble","plt":"7c776c"})
 for k in ["R","L"]:
  var f=b*side(W,D,k)
  var hl=[W_(-1.25,8.75,.95,1.15,{"kind":"case","lint":"band","band":"efe9dc","bw":.09,"dep":.08,"shut":"3f4d3c","solid":true}),W_(1.25,8.75,.95,1.15,{"kind":"case","lint":"band","band":"efe9dc","bw":.09,"dep":.08,"shut":"3f4d3c","solid":true})]
  wall("house_timber",f*at(0,0,.08),[Vector2(-D*.5,H),Vector2(0,H+R+.05),Vector2(D*.5,H)],hl,C("5b493c",BRD),H-.1)
  bx(g.part("house_timber"),f,Vector3(0,H-.05,.07),Vector3(D+.1,.24,.2),C("4c3d33",BEAM),16,0)
 var F=b*side(W,D,"R")
 var hw=D*.5
 balcony(F,0,3.12,D+.3,1.3,{"top":5.55,"posts":6,"hue":.55})
 balcony(F,0,5.72,D+.3,1.3,{"top":func(x):return H+R*(1.-abs(x)/hw)-.12,"posts":6})
 purlins(b,W,hw,H,R,2.2,1.4)
 shed_roof("house_shingle",b,W,hw,H,R,{"eave":1.4,"v0":1.1,"v1":2.2,"pipe":[-1]})
 for z in [-2.,2.4]:
  chimney(b,Vector3(-1.5,H+1.2,z),.8,.8,2.4,"house_plaster",C("ddd8cc"),0)
  chimney_lid(b,Vector3(-1.5,H+3.9,z),.8)
 steps(F,0,.45,2.4,3)
 marks.append(["Gasthof  Zur  Alten  Linde",F*Vector3(0,2.98,1.42),.24,Z,"d9b36c"])
 bx(g.part("house_timber"),F,Vector3(0,2.98,1.375),Vector3(4.6,.42,.05),C("4a3426",BEAM),16,0)
 lantern(F,Vector3(-1.35,2.4,0))
 lantern(F,Vector3(1.35,2.4,0))
 bench_(F*at(-3.2,0,.45))
 bench_(F*at(3.2,0,.45))
 planting(b*side(W,D,"F"),-6.,6.,[],.4,.8)
# сеновал на каменных столбах
func chalet3():
 var W=6.6
 var D=5.6
 var y=.75
 var H=3.2
 var R=1.55
 var b=at(0,0,-.4,-PI*.5)
 var q=g.part("house_timber")
 var c=C("6f5a48",BEAM)
 for sx in [-1,0,1]:
  for sz in [-1,0,1]:loft(g.part("house_rubble"),b,[[Vector3(sx*(W*.5-.35),-2.,sz*(D*.5-.35)),.36,.36,C("80796c")],[Vector3(sx*(W*.5-.35),.52,sz*(D*.5-.35)),.25,.25,C("80796c")]],8,5.,2)
 for k in [-1,0,1]:beam(q,b,Vector3(-W*.5-.25,.64,k*(D*.5-.3)),Vector3(W*.5+.25,.64,k*(D*.5-.3)),.24,.26,c,B)
 var lg=C("745e4b",LOG)
 var gt=[W_(0,y+.1,1.9,1.95,{"kind":"none","lint":"none","dep":.18,"sill":false})]
 for k in ["F","R","B","L"]:
  var w=W if k in ["F","B"] else D
  wall("house_timber",b*side(W,D,k),[Vector2(-w*.5,H+.05),Vector2(w*.5,H+.05)],gt if k=="R" else [],lg,y)
 bx(q,b,Vector3(0,y+.02,0),Vector3(W+.2,.10,D+.2),c,0,0)
 logends(b,W,D,y,H)
 var F=b*side(W,D,"R")
 # щипец решёткой, за ним сено
 for k in ["R","L"]:
  var f=b*side(W,D,k)
  for i in 23:
   var x=-D*.5+.12+(D-.24)*i/22.
   var t=H+R*(1.-abs(x)/(D*.5))
   bx(q,f,Vector3(x,(H+t)*.5,-.03),Vector3(.15,t-H,.035),jit(C("6b5543",BEAM),.15),0)
  bx(q,f,Vector3(0,H,.03),Vector3(D+.2,.18,.14),c,0,0)
 var hay=g.part("house_straw")
 var ht=C("7d7a72")
 var ss=[]
 for i in 7:ss.append([Vector3(rng.randf_range(-.06,.06),y+.06+i*.40,rng.randf_range(-.08,.08)),W*.5-.28-i*.05-(.12 if i%2 else 0.),D*.5-.22-i*.07-(.12 if i%2 else 0.)-(.9 if i==6 else 0.),ht])
 loft(hay,b,ss,18,3.4,2)
 # распахнутые створки
 for k in [-1,1]:
  var f=F*at(k*1.47,y+1.08,.09)
  bx(q,f,Z,Vector3(.93,1.9,.045),C("6b5a4b",BRD))
  for e in [-.32,.32]:bx(q,f,Vector3(0,e*1.9,.04),Vector3(.86,.13,.03),c,0,0)
 purlins(b,W,D*.5,H,R,1.1,.8,.8)
 shed_roof("house_shingle",b,W,D*.5,H,R,{"eave":.85,"v0":.8,"v1":1.1,"sag":.10,"rough":2.4,"gutter":false})
 for i in 9:
  var x=lerpf(-W*.5,W*.5,i/8.)
  for k in [-1,1]:loft(g.part("house_trim"),b,[[Vector3(x+rng.randfn(0,.15),H-.22,k*(D*.5+.45)),.14,.12,C("8f897c",ST)],[Vector3(x,H-.02,k*(D*.5+.45)),.10,.09,C("8f897c",ST)]],7,2.4)
 # лестница
 for k in [-1,1]:beam(q,F,Vector3(-.6+k*.24,-.1,1.0),Vector3(-.6+k*.24,1.25,.10),.05,.08,c,X)
 for i in 5:bx(q,F,Vector3(-.6,.12+i*.22,.86-i*.147),Vector3(.5,.04,.05),c,0,0)
 shrub(F,Vector3(-2.3,-.05,.3),.7)
 shrub(F,Vector3(2.5,-.05,.2),.5)
# небольшое шале с дровяным навесом
func chalet4():
 var W=8.2
 var D=7.8
 var H1=2.6
 var H=4.9
 var R=2.4
 var b=at(-1.6,0,-.9,-PI*.5)
 var s={"kind":"case","lint":"none","stone":"a89f8e","dep":.18,"frame":"efe9dc"}
 var a={"kind":"case","lint":"band","band":"efe9dc","bw":.09,"stone":"cfc6b4","dep":.09,"frame":"efe9dc","rev":"house_trim","revt":"d8d0c0","shut":"8c8f86","solid":true,"shut2":"b9b7aa"}
 var low={"R":[W_(-2.5,1.1,1.,1.05,s),W_(.0,.38,1.05,2.05,{"kind":"door","col":"3e5a52","lint":"beam","dep":.22}),W_(2.3,1.1,1.,1.05,s)],"F":[W_(-2,1.1,.85,.95,s),W_(2,1.1,.85,.95,s)],"B":[W_(0,1.1,.85,.95,s)],"L":[W_(0,1.1,.85,.95,s)]}
 var up={"R":[W_(-2.4,3.45,1.,1.05,a),W_(0,2.86,1.,1.9,{"kind":"door","glz":true,"col":"6b4a33","lint":"none","dep":.1}),W_(2.4,3.45,1.,1.05,a),W_(0,5.35,1.05,1.0,{"kind":"case","lint":"band","band":"efe9dc","bw":.09,"dep":.08})],"F":[W_(-2,3.4,.95,1.05,a),W_(2,3.4,.95,1.05,a)],"B":[W_(-2,3.4,.95,1.05,a),W_(2,3.4,.95,1.05,a)],"L":[W_(0,3.4,.95,1.05,a)]}
 alpine(b,W,D,H1,H,R,low,up,C("ddd3bd"),C("6b5444",LOG),{"lowk":"house_oldplaster","gab":"6b5747"})
 var F=b*side(W,D,"R")
 var hw=D*.5
 balcony(F,0,H1+.16,D+.3,1.15,{"top":func(x):return H+R*(1.-abs(x)/hw)-.12,"posts":4,"flowers":false})
 purlins(b,W,hw,H,R,1.8,1.1)
 shed_roof("house_shingle",b,W,hw,H,R,{"eave":1.1,"v0":.9,"v1":1.8,"pipe":[1]})
 chimney(b,Vector3(-.8,H+1.2,1.4),.75,.75,2.2,"house_rubble",C("8c867a"),0)
 chimney_lid(b,Vector3(-.8,H+3.7,1.4),.75)
 steps(F,0,.38,1.6,2)
 # навес с дровами
 var c=b*side(W,D,"F")*at(.6,0,1.5)
 var q=g.part("house_timber")
 var w=C("6b5543",BEAM)
 for x in [-2.4,0.,2.4]:
  beam(q,c,Vector3(x,-.3,1.35),Vector3(x,2.05,1.35),.15,.15,w,X)
  for k in [-1,1]:
   if abs(x+k*.4)<2.6:beam(q,c,Vector3(x,1.6,1.35),Vector3(x+k*.42,2.0,1.35),.09,.09,w,B)
 bx(q,c,Vector3(0,2.10,1.35),Vector3(5.1,.16,.16),w,0,0)
 roof("house_shingle",c*at(0,0,-1.45),4.9,2.9,2.05,.95,{"sides":[1],"eave":.35,"v0":.25,"v1":.25,"step":.2,"sag":.05,"ridge":false,"gutter":false,"fascia":false,"barge":"4c3d33","raft":.8,"rough":1.8})
 stacked_wood(c*at(-1.2,0,-.9),2.1,1.6)
 stacked_wood(c*at(1.3,0,-.9),1.9,1.2)
 planting(F,-3.6,-1.2,[],.4,.9)
#================================================================= ЦЕРКВИ
# пирамидальный шпиль рядами кровли, n граней
func spire(key,fr,p,r,h,n,e,flare=0.,tone=0.):
 var q=g.part(key)
 var rows=int(sqrt(r*r+h*h)/e)
 spot(fr,p.x,p.y)
 var seed=rng.randf()
 var th=.03
 for k in n:
  var a0=TAU*(k-.5)/n
  var a1=TAU*(k+.5)/n
  var u0=Vector3(sin(a0),0,cos(a0))
  var u1=Vector3(sin(a1),0,cos(a1))
  var mid=(u0+u1).normalized()
  var N=(mid*h+U*r*cos(PI/n)).normalized()
  var st=5 if low else 1
  for i in range(0,rows,st):
   var i1=mini(i+st,rows)
   var f0=1.-float(i)/rows
   var f1=1.-float(i1)/rows
   var ry=func(f):return [r*(1.-f)*(1.+flare*pow(1.-f,7.)),h*f]
   var hi=ry.call(f0-.0001)
   var lo=ry.call(f1)
   var A=p+u0*(lo[0]+th)+U*lo[1]
   var E=p+u1*(lo[0]+th)+U*lo[1]
   var c=p+u1*hi[0]+U*hi[1]
   var f=p+u0*hi[0]+U*hi[1]
   var wl=A.distance_to(E)*.5
   var wh=c.distance_to(f)*.5
   var m=q.pt.size()
   var t0=Color(f1,seed,0,1)
   var nn=(fr.basis*N).normalized()
   q.v(fr*A,nn,Vector2(-wl,i1-.002),t0)
   q.v(fr*E,nn,Vector2(wl,i1-.002),t0)
   q.v(fr*c,nn,Vector2(wh,i+.002),t0)
   q.v(fr*f,nn,Vector2(-wh,i+.002),t0)
   q.face(m,m+1,m+2,m+3)
   flat(q,fr,A-u0*th*1.2-U*.004,E-u1*th*1.2-U*.004,E,A,Color(f1,seed,0,0))
func vane(fr,p,cock=true):
 var q=g.part("house_trim")
 var au=C("a88a45",ME)
 tube(q,fr,p,p+U*2.0,.035,C("3a3b3c",ME),6,.018)
 lathe(q,fr,p+U*.25,[[.0,0.],[.13,.05],[.18,.17],[.13,.29],[.0,.34]],au,10)
 bx(q,fr,p+U*1.15,Vector3(.95,.055,.055),au,0,0)
 bx(q,fr,p+U*1.15,Vector3(.055,.75,.055),au,0)
 if cock:
  var pts=[Vector2(-.42,.30),Vector2(-.20,.10),Vector2(.12,.06),Vector2(.30,.24),Vector2(.40,.42),Vector2(.24,.46),Vector2(.10,.26),Vector2(-.12,.26),Vector2(-.30,.46)]
  for s in 2:
   for i in range(1,pts.size()-1):
    var a=p+U*1.75+Vector3(pts[0].x,pts[0].y,.012-.024*s)
    var b=p+U*1.75+Vector3(pts[i].x,pts[i].y,.012-.024*s)
    var c=p+U*1.75+Vector3(pts[i+1].x,pts[i+1].y,.012-.024*s)
    if s==0:flat(q,fr,a,b,c,c+X*.0005,au)
    else:flat(q,fr,b,a,c+X*.0005,c,au)
func clock(fr,p,r):
 var q=g.part("house_trim")
 var k=C("e8e2cf",FA)
 var dk=C("22242a",ME)
 var au=C("b8954a",ME)
 var f=fr*Transform3D(Basis(X,PI*.5),p)
 lathe(q,f,Z,[[r+.09,0.],[r+.09,.07],[r,.08],[r,.05],[0.,.05]],dk,24)
 lathe(q,f,U*.012,[[r*.97,.04],[0.,.045]],k,24)
 for i in 12:
  var a=TAU*i/12.
  beam(q,fr,p+Vector3(sin(a)*r*.76,cos(a)*r*.76,.075),p+Vector3(sin(a)*r*.93,cos(a)*r*.93,.075),.05,.02,dk,Vector3(cos(a),-sin(a),0))
 for a in [[.95,.82,.05],[5.1,.55,.07]]:beam(q,fr,p-Vector3(sin(a[0]),cos(a[0]),0)*r*.12+B*.10,p+Vector3(sin(a[0])*r*a[1],cos(a[0])*r*a[1],.10),a[2],.02,au,Vector3(cos(a[0]),-sin(a[0]),0))
func buttress(fr,x,h,dep,w,key,t):
 var q=g.part(key)
 var y=0.
 for i in 2:
  var hh=[h*.52,h*.42][i]
  var dd=dep*(1.-.38*i)
  bx(q,fr,Vector3(x,(y+hh)*.5-(1. if i==0 else 0.)+(y*.5 if i else 0.),dd*.5),Vector3(w,hh-y*0.+(2. if i==0 else 0.),dd) if i==0 else Vector3(w,hh,dd),t,4|8|16)
  if i==1:pass
  # скошенный слив
  var top=y+hh
  var d2=dep*.62 if i==0 else 0.
  var s=C("b5aa94",ST)
  var tr=g.part("house_trim")
  flat(tr,fr,Vector3(x-w*.5-.03,top,dd+.03),Vector3(x+w*.5+.03,top,dd+.03),Vector3(x+w*.5+.03,top+(dd-d2)*1.1,d2),Vector3(x-w*.5-.03,top+(dd-d2)*1.1,d2),s)
  bx(tr,fr,Vector3(x,top-.04,dd*.5+.02),Vector3(w+.06,.08,dd+.04),s,8|16,0)
  for k in [-1,1]:
   var a=Vector3(x+k*w*.5,top,d2)
   var b=Vector3(x+k*w*.5,top,dd)
   var c=Vector3(x+k*w*.5,top+(dd-d2)*1.1,d2)
   if k>0:quad(q,fr*b,fr*a,fr*c,fr*(c+B*.001),Vector2(0,0),Vector2(.5,0),Vector2(.5,.5),Vector2(.5,.5),t)
   else:quad(q,fr*a,fr*b,fr*(c+B*.001),fr*c,Vector2(0,0),Vector2(.5,0),Vector2(.5,.5),Vector2(.5,.5),t)
  y=top
func church0():
 var t=C("8c867a")
 var tk="house_ashlar"
 var st=C("bdb29a",ST)
 lit=.0
 # неф
 var W=14.
 var D=8.4
 var H=5.8
 var R=5.2
 var b=at(1.6,0,0)
 var ln={"kind":"lead","point":true,"lint":"band","band":"c4b9a0","bw":.16,"dep":.34,"stone":"bdb29a","cur":.05,"sill":true,"lit":.0}
 var f=[]
 for x in [-4.9,1.0,3.5,5.7]:
  var o=ln.duplicate()
  o.arch=1.05
  f.append(W_(x,1.7,1.25,3.2,o))
 var bk=[]
 for x in [-5.,-2.,1.,4.]:
  var o=ln.duplicate()
  o.arch=1.05
  bk.append(W_(x,1.7,1.25,3.2,o))
 shell(b,W,D,H,R,{"F":tk},{"F":t},{"F":f,"B":bk},{"plinth":.7,"plk":tk,"plt":"7c766b"})
 for k in ["F","B"]:
  var fr=b*side(W,D,k)
  for x in [-6.4,-3.4,-.6,2.25,4.6,6.7]:
   if k=="F" and x==-3.4:continue
   buttress(fr,x,4.6,.95,.62,tk,t)
  bx(g.part("house_trim"),fr,Vector3(0,H-.36,.05),Vector3(W+.1,.22,.14),st,16,0)
  bx(g.part("house_trim"),fr,Vector3(0,1.45,.02),Vector3(W+.1,.12,.10),st,16,0)
 roof("house_slate",b,W,D*.5,H,R,{"eave":.34,"v0":0.,"v1":.15,"step":.235,"sag":.08,"bargeh":.16,"barge":"b5aa94","bkind":ST,"pipe":[1],"gcol":"33363a","ridgec":"77706a"})
 # алтарная часть
 var c=b*at(W*.5+2.4,0,0)
 var o1=ln.duplicate()
 o1.arch=.85
 shell(c,4.8,6.2,4.4,3.9,{"F":tk},{"F":t},{"F":[W_(-.9,1.5,1.,2.5,o1),W_(1.1,1.5,1.,2.5,o1)],"B":[W_(0,1.5,1.,2.5,o1)],"R":[W_(0,1.5,1.7,4.0,ln.merged({"arch":1.45},true))]},{"plinth":.6,"plk":tk,"plt":"7c766b"})
 roof("house_slate",c,4.8,3.1,4.4,3.9,{"eave":.28,"v0":0.,"v1":.14,"sag":.03,"bargeh":.16,"barge":"b5aa94","bkind":ST,"pipe":[1],"gcol":"33363a","ridgec":"77706a"})
 for k in [-1,1]:buttress(c*side(4.8,6.2,"R"),k*2.75,3.4,.8,.55,tk,t)
 # крыльцо
 var p=b*side(W,D,"F")*at(-2.25,0,1.1)
 wall(tk,p*at(0,0,1.1),[Vector2(-1.6,2.7),Vector2(0,4.5),Vector2(1.6,2.7)],[W_(0,.3,1.5,2.75,{"kind":"void","point":true,"arch":1.15,"lint":"band","band":"c4b9a0","bw":.2,"dep":.45,"sill":false})],t)
 for k in [-1,1]:wall(tk,p*at(k*1.6,0,0,k*PI*.5),[Vector2(-1.1,2.75),Vector2(1.1,2.75)],[W_(0,1.2,.35,1.1,{"kind":"lead","point":true,"arch":.28,"lint":"none","dep":.2,"cur":.05})],t)
 roof("house_slate",p*at(0,0,0,-PI*.5),2.2,1.6,2.7,1.8,{"eave":.2,"v0":0.,"v1":.14,"step":.22,"sag":0.,"gutter":false,"fascia":false,"barge":"b5aa94","bkind":ST,"bargeh":.14,"ridger":.09,"ridgec":"77706a"})
 steps(p*at(0,0,1.1),0,.3,2.,2)
 # башня
 var T=5.2
 var TH=15.6
 var a=at(-7.6,0,0)
 var bl={"kind":"louvre","point":true,"lint":"band","band":"c4b9a0","bw":.15,"dep":.30,"sill":true,"stone":"bdb29a"}
 for k in ["F","R","B","L"]:
  var h=[]
  for x in [-.85,.85]:h.append(W_(x,11.0,1.05,3.1,bl.merged({"arch":.95},true)))
  if k!="R":h.append(W_(0,6.0,.7,1.8,ln.merged({"arch":.6,"cols":2},true)))
  if k=="F":h.append(W_(0,.4,1.7,3.2,{"kind":"door","point":true,"arch":1.3,"plank":true,"col":"4a3526","lint":"band","band":"c4b9a0","bw":.24,"dep":.5}))
  var fr=a*side(T,T,k)
  wall(tk,fr,[Vector2(-T*.5,TH),Vector2(T*.5,TH)],h,t,-2.,1.7)
  for y in [4.7,9.9]:
   bx(g.part("house_trim"),fr,Vector3(0,y,.05),Vector3(T+.16,.16,.14),st,16,0)
   bx(g.part("house_trim"),fr,Vector3(0,y+.12,.025),Vector3(T+.08,.10,.08),st,16,0)
  # фриз, парапет с зубцами
  bx(g.part("house_trim"),fr,Vector3(0,TH-.08,.10),Vector3(T+.30,.28,.24),st,16,0)
  for i in 11:bx(d.part("house_trim"),fr,Vector3(-T*.5+T*(i+.5)/11.,TH-.34,.07),Vector3(.18,.24,.16),st,16|8)
  bx(g.part(tk),fr,Vector3(0,TH+.38,.06),Vector3(T+.24,.66,.26),t,4,0)
  for i in 5:
   var x=-T*.5+.52+(T-1.04)*i/4.
   bx(g.part(tk),fr,Vector3(x,TH+.98,.06),Vector3(.62,.56,.26),t,4,0)
   bx(g.part("house_trim"),fr,Vector3(x,TH+1.30,.06),Vector3(.70,.09,.36),st,0,0)
  if k!="R":clock(fr,Vector3(0,9.0,.02),.72)
 bx(g.part("house_trim"),a,Vector3(0,.3,0),Vector3(T+.4,.9,T+.4),C("938b7c",ST),4)
 for sx in [-1,1]:
  for sz in [-1,1]:
   # угловые контрфорсы и пинакли
   var y=0.
   for i in 3:
    var hh=[5.0,5.2,4.6][i]
    var w=[1.35,1.15,.95][i]
    bx(g.part(tk),a,Vector3(sx*T*.5,y+hh*.5-(1. if i==0 else 0.),sz*T*.5),Vector3(w,hh+(2. if i==0 else 0.),w),t,4)
    bx(g.part("house_trim"),a,Vector3(sx*T*.5,y+hh,sz*T*.5),Vector3(w+.08,.12,w+.08),st,4)
    y+=hh
   loft(g.part("house_trim"),a*at(sx*T*.5,0,sz*T*.5),[[U*y,.36,.36,st],[U*(TH+1.5),.34,.34,st],[U*(TH+1.55),.44,.44,st],[U*(TH+1.75),.40,.40,st],[U*(TH+3.7),.04,.04,st],[U*(TH+3.78),.12,.12,st],[U*(TH+3.95),.02,.02,st]],8,2.6)
 bx(g.part("house_trim"),a,Vector3(0,TH+.12,0),Vector3(T,.08,T),C("55585b",ME),4)
 spire("house_slate",a,U*(TH+.12),2.42,11.5,8,.25,.10)
 for k in 4:
  # слуховые щипцы шпиля
  var fr=a*Transform3D(Basis(U,PI*.5*k),Z)*at(0,0,2.02)
  wall(tk,fr,[Vector2(-.42,TH+2.1),Vector2(0,TH+2.95),Vector2(.42,TH+2.1)],[W_(0,TH+.85,.45,1.25,{"kind":"louvre","point":true,"arch":.38,"lint":"none","dep":.12,"sill":false})],t,TH+.3)
  for e in [-1,1]:flat(g.part(tk),fr*at(e*.42,0,-.6,e*PI*.5),Vector3(-.6,TH+.3,0),Vector3(.6,TH+.3,0),Vector3(.6,TH+2.1,0),Vector3(-.6,TH+2.1,0),t)
  roof("house_slate",fr*at(0,0,-.6,-PI*.5),1.2,.42,TH+2.1,.85,{"eave":.08,"v0":0.,"v1":.06,"step":.22,"sag":0.,"lift":.02,"gutter":false,"fascia":false,"bargeh":0.,"ridger":.05,"ridgec":"77706a","rough":.2})
 vane(a,U*(TH+11.5))
 ivy(a*side(T,T,"F"),[[-1.9,2.2,.7,2.6]],[W_(0,.4,2.4,3.4)],12.)
 planting(b*side(W,D,"F"),2.,7.,[],1.2,.7)
# альпийская: белёная, стройная башня с гонтовым шпилем
func church1():
 var t=C("ece8de")
 var tk="house_plaster"
 lit=.0
 var st=C("c9bda4",ST)
 var W=12.
 var D=7.6
 var H=5.4
 var R=4.6
 var b=at(2.,0,0)
 var ln={"kind":"lead","arch":.5,"lint":"band","band":"c2a878","bw":.14,"dep":.32,"stone":"c9bda4","cur":.05,"lit":0.}
 var f=[]
 for x in [-3.6,0.,3.6]:f.append(W_(x,1.9,1.0,2.6,ln))
 shell(b,W,D,H,R,{"F":tk},{"F":t},{"F":f,"B":f.duplicate(true)},{"plinth":.8,"plk":"house_rubble","plt":"7c776c"})
 for k in ["F","B"]:bx(g.part("house_trim"),b*side(W,D,k),Vector3(0,H-.42,.06),Vector3(W+.1,.24,.16),st,16,0)
 roof("house_shingle",b,W,D*.5,H,R,{"eave":.5,"v0":0.,"v1":.35,"step":.2,"sag":.08,"barge":"5a4030","pipe":[1],"ridgec":"6a5a4d"})
 # полигональная апсида
 var ap=b*at(W*.5,0,0)
 for k in 3:
  var fr=ap*Transform3D(Basis(U,PI*.25*(k+1.)),Vector3(0,0,0))*at(0,0,2.55)
  wall(tk,fr,[Vector2(-1.06,4.6),Vector2(1.06,4.6)],[W_(0,1.9,.8,2.0,ln.merged({"arch":.4},true))] if k!=1 else [],t)
  bx(g.part("house_rubble"),fr,Vector3(0,-.6,.03),Vector3(2.2,2.8,.08),C("7c776c"),16)
 spire("house_shingle",ap,U*4.6,2.95,3.3,8,.2)
 var T=4.0
 var TH=13.6
 var a=at(-6.,0,0)
 for k in ["F","R","B","L"]:
  var fr=a*side(T,T,k)
  var h=[W_(0,10.6,1.25,2.1,{"kind":"louvre","arch":.62,"lint":"band","band":"c2a878","bw":.14,"dep":.3,"stone":"c9bda4"})]
  if k!="R":h.append(W_(0,5.6,.5,1.1,{"kind":"void","arch":.25,"lint":"band","band":"c2a878","bw":.1,"dep":.35,"stone":"c9bda4"}))
  if k=="F":h.append(W_(0,.45,1.35,2.7,{"kind":"door","arch":.67,"plank":true,"col":"4a3526","lint":"band","band":"c2a878","bw":.2,"dep":.45}))
  wall(tk,fr,[Vector2(-T*.5,TH),Vector2(T*.5,TH)],h,t,-2.,1.1)
  bx(g.part("house_trim"),fr,Vector3(0,9.8,.05),Vector3(T+.14,.18,.14),st,16,0)
  bx(g.part("house_trim"),fr,Vector3(0,TH-.06,.12),Vector3(T+.34,.30,.28),st,16,0)
  if k!="R":clock(fr,Vector3(0,8.75,.02),.68)
 quoins(a,T,T,TH-.3,"d8ccb2",.8)
 bx(g.part("house_rubble"),a,Vector3(0,-.6,0),Vector3(T+.16,2.8,T+.16),C("7c776c"),4)
 bx(g.part("house_trim"),a,Vector3(0,TH+.08,0),Vector3(T+.5,.10,T+.5),C("5a4030",PA),0)
 # колокольня: перелом шатра
 spire("house_shingle",a,U*(TH+.12),2.05,11.2,8,.2,.42)
 vane(a,U*(TH+11.2),false)
 steps(a*side(T,T,"F"),0,.45,2.2,3)
 planting(b*side(W,D,"F"),-3.5,6.,[],.4,.6)
#================================================================= АМБАРЫ И ФЕРМЫ
func barn0():
 ivytop=4.1
 var W=13.6
 var D=8.0
 var H=4.4
 var R=3.9
 var t=C("8d8371")
 var b=at(1.2,0,0)
 var sl={"kind":"void","lint":"none","dep":.3,"sill":false}
 var f=[W_(0,.05,3.3,3.6,{"kind":"gate","lint":"beam","col":"5f4c3b","dep":.28,"sill":false}),W_(-4.2,.05,1.15,2.1,{"kind":"door","plank":true,"col":"4f5f55","lint":"beam","sill":false,"dep":.24}),W_(4.4,1.3,1.0,1.0,{"kind":"plain","cols":2,"lint":"beam","dep":.24,"stone":"a99f8a"})]
 for x in [-5.6,-2.7,2.7,5.6]:f.append(W_(x,2.6,.16,.85,sl))
 var e=[W_(0,4.6,1.3,1.6,{"kind":"gate","lint":"beam","col":"5f4c3b","dep":.2})]
 for x in [-2.4,2.4]:e.append(W_(x,2.4,.16,.85,sl))
 shell(b,W,D,H,R,{"F":"house_rubble"},{"F":t},{"F":f,"R":e,"L":e.duplicate(true),"B":[f[3],f[4],f[5],f[6]]},{"plinth":0.})
 quoins(b,W,D,H,"ada18a")
 roof("house_stoneroof",b,W,D*.5,H,R,{"eave":.25,"v0":.12,"v1":.12,"step":.26,"th":.034,"sag":.18,"rough":2.4,"bargeh":.09,"barge":"6f675a","bkind":ST,"pipe":[1],"ridgec":"7a5a46"})
 var F=b*side(W,D,"F")
 # пристройка-навес
 var c=b*at(-W*.5-1.3,0,-.4)
 wall("house_rubble",c*at(0,0,-3.2,PI),[Vector2(-1.3,3.9),Vector2(1.3,2.4)],[],t)
 wall("house_rubble",c*at(-1.3,0,0,-PI*.5),[Vector2(-3.2,2.4),Vector2(3.2,2.4)],[],t)
 roof("house_slate",c*at(1.3,0,0,-PI*.5),6.4,2.6,2.4,1.5,{"sides":[1],"eave":.3,"v0":.15,"v1":.2,"sag":.08,"ridge":false,"pipe":[],"barge":"6b5a48"})
 beam(g.part("house_timber"),c,Vector3(-1.1,-.2,3.15),Vector3(-1.1,2.4,3.15),.18,.18,C("6b5a48",BEAM))
 ivy(F,[[5.9,1.7,.7,2.1],[-6.2,1.2,.5,1.6]],f,12.)
 ivy(b*side(W,D,"R"),[[-2.9,1.9,1.1,2.2]],e,12.)
 planting(F,-6.6,-1.9,f,.35,.8)
 planting(F,1.9,6.6,f,.35,.8)
func barn1():
 var W=14.6
 var D=9.
 var H=4.6
 var R=4.4
 var br=C("8a7a70")
 var bd=C("594a3e",BRD)
 var f=[W_(-2.2,.05,3.6,3.7,{"kind":"gate","lint":"beam","col":"5a3b33","dep":.14,"sill":false}),W_(3.6,1.55,1.1,1.0,{"kind":"case","lint":"none","dep":.1,"frame":"d8d2c4"}),W_(5.9,1.55,1.1,1.0,{"kind":"case","lint":"none","dep":.1,"frame":"d8d2c4"})]
 for k in ["F","R","B","L"]:
  var w=W if k in ["F","B"] else D
  var fr=side(W,D,k)
  var hl=f if k=="F" else ([W_(0,5.2,1.4,1.7,{"kind":"gate","lint":"beam","col":"5a3b33","dep":.12})] if k in ["R","L"] else [])
  var pr=[Vector2(-w*.5,H-.04),Vector2(w*.5,H-.04)]
  if k in ["R","L"]:pr=[Vector2(-w*.5,H),Vector2(0,H+R),Vector2(w*.5,H)]
  wall("house_timber",fr,pr,hl,bd,1.2)
  # кирпичный цоколь
  var ph=[W_(-2.2,.05,3.6,3.7,{"kind":"none","lint":"none","dep":.1,"sill":false})] if k=="F" else []
  wall("house_brick",fr*at(0,0,.06),[Vector2(-w*.5-.06,1.22),Vector2(w*.5+.06,1.22)],ph,br,-2.,1.3)
  for e in ([[-w*.25-1.3,w*.5-1.45],[w*.25+.05-.15,w*.5+.3]] if k=="F" else [[0,w+.2]]):
   if k=="F":continue
   bx(g.part("house_timber"),fr,Vector3(0,1.27,.06),Vector3(w+.2,.10,.16),C("594a3e",BEAM),16,0)
  # нащельники и обвязка
  var n=int(w/2.4)
  for i in n+1:
   var x=lerpf(-w*.5+.09,w*.5-.09,float(i)/n)
   if k=="F" and x>-4.1 and x<-.3:continue
   bx(g.part("house_timber"),fr,Vector3(x,(1.25+H)*.5,.02),Vector3(.18,H-1.25,.06),C("4a3d33",BEAM),16)
 roof("house_pantile",I,W,D*.5,H,R,{"eave":.55,"v0":.35,"v1":.35,"step":.33,"th":.036,"sag":.16,"rough":2.,"barge":"4a3d33","raft":.9,"rafc":"4a3d33","fascia":false,"pipe":[1,-1],"gcol":"7e8486","ridgec":"74493c"})
 var F=side(W,D,"F")
 bx(g.part("house_trim"),F,Vector3(-2.2,-.02,1.4),Vector3(4.2,.10,2.8),C("8a8375",ST),16)
 lantern(F,Vector3(-2.2,4.25,0))
 # прислонённое колесо и бочка
 wheel(F*at(1.1,.62,.22),.6)
 lathe(g.part("house_trim"),F,Vector3(2.15,0,.45),[[.27,0.],[.33,.3],[.34,.45],[.33,.6],[.28,.9],[.24,.9],[.24,.8]],C("5a4a3c",PA),12)
 planting(F,2.7,7.2,[],.4,.9)
 planting(F,-7.2,-4.4,[],.4,.9)
func wheel(f,r):
 var q=g.part("house_timber")
 var t=C("6b5746",BEAM)
 for i in 14:
  var a=TAU*i/14.
  var e=TAU*(i+1)/14.
  beam(q,f,Vector3(cos(a)*r,sin(a)*r,0),Vector3(cos(e)*r,sin(e)*r,0),.07,.07,t,B)
  if i%2==0:beam(q,f,Z,Vector3(cos(a)*r,sin(a)*r,0),.045,.045,t,B)
 tube(q,f,Vector3(0,0,-.12),Vector3(0,0,.12),.09,t,8)
# усадьба: жилая часть, под той же крышей хлев и сеновал
func farm0():
 ivytop=4.6
 var W=18.4
 var D=8.6
 var H=5.0
 var R=4.6
 var t=C("e0d6bd")
 var s={"kind":"case","lint":"band","band":"b9a184","stone":"b09a7e","shut":"6a3b2e","frame":"efeae0"}
 var f=[]
 for x in [-7.9,-5.6]:f.append(W_(x,1.05,1.05,1.4,s))
 for x in [-7.9,-5.6,-3.4,-1.2]:f.append(W_(x,3.35,1.0,1.2,s))
 f.append(W_(-3.4,.4,1.1,2.35,{"kind":"door","lint":"band","band":"b9a184","col":"5b3524","glz":true,"key":true,"dep":.22}))
 f.append(W_(-1.2,1.05,1.05,1.4,s))
 f.append(W_(3.1,.05,3.2,3.5,{"kind":"gate","col":"5a4636","arch":.5,"lint":"brick","lh":.26,"dep":.26,"sill":false}))
 for x in [6.1,8.0]:f.append(W_(x,1.4,.9,.8,{"kind":"plain","cols":2,"lint":"brick","arch":.1,"dep":.2,"frame":"d8d2c4"}))
 f.append(W_(7.05,3.2,1.1,1.45,{"kind":"gate","col":"5a4636","lint":"beam","dep":.18}))
 var e=[W_(-2.2,3.35,1.,1.2,s),W_(2.2,3.35,1.,1.2,s),W_(-2.2,1.05,1.,1.4,s),W_(2.2,1.05,1.,1.4,s),W_(-.7,5.8,.8,1.,s),W_(.8,5.8,.8,1.,s)]
 shell(I,W,D,H,R,{"F":"house_oldplaster","R":"house_brick"},{"F":t,"R":C("8a7a70")},{"F":f,"L":e,"R":[W_(0,5.4,1.2,1.4,{"kind":"gate","col":"5a4636","lint":"beam","dep":.18}),W_(-2.4,1.4,.9,.8,{"kind":"plain","lint":"brick","arch":.1})],"B":[W_(-6,1.1,1.,1.3,s),W_(-2,1.1,1.,1.3,s),W_(4,1.4,.9,.8,{"kind":"plain","lint":"brick"})]},{"plinth":.6,"plk":"house_rubble","plt":"7c766b"})
 roof("house_clay",I,W,D*.5,H,R,{"eave":.45,"v0":.28,"v1":.28,"step":.165,"sag":.17,"rough":1.7,"barge":"5b4636","raft":.75,"rafc":"5b4636","pipe":[1,-1],"gcol":"7c5a44","ridgec":"7a4c3e"})
 for x in [-6.6,-2.4]:gablet(I,x,D*.5-1.,H+1.1,1.3,1.8,1.1,.7,"house_oldplaster",t,"house_clay",{"barge":"5b4636","ridgec":"7a4c3e"})
 chimney(I,Vector3(-5.,H+3.2,.6),.8,.62,2.5,"house_brick",C("8a7468"),2,{"flash":[H,R,D*.5]})
 var F=side(W,D,"F")
 steps(F,-3.4,.4,1.7,2)
 bench_(F*at(-6.75,0,.5))
 ivy(F,[[-.05,2.2,.5,2.4],[5.0,1.2,.35,1.5]],f,13.)
 stacked_wood(F*at(7.05,0,.35),2.6,1.1)
 planting(F,-9.1,-4.6,f,.35,.7)
func farm1():
 ivytop=4.65
 var W=13.4
 var D=7.6
 var H=5.32
 var R=3.7
 var b=at(-2.6,0,-.6)
 var br=C("957f70")
 var s={"arch":.12,"stone":"c0b294","frame":"ece7da"}
 var f=[]
 for x in [-5.3,-3.1,3.1,5.3]:f.append(W_(x,.98,1.1,1.55,s))
 for x in [-5.3,-3.1,0.,3.1,5.3]:f.append(W_(x,3.25,1.05,1.35,s))
 f.append(W_(0,.38,1.15,2.5,{"kind":"door","col":"24384c","lint":"stone","stone":"c0b294","key":true,"dep":.22}))
 shell(b,W,D,H,R,{"F":"house_brick"},{"F":br},{"F":f,"R":[W_(-1.5,3.2,1.,1.3,s),W_(1.5,3.2,1.,1.3,s)],"L":[W_(-1.5,3.2,1.,1.3,s),W_(1.5,.98,1.,1.4,s)],"B":[W_(-3,3.2,1.,1.3,s),W_(3,3.2,1.,1.3,s),W_(0,.98,1.,1.4,s)]},{"plinth":.45,"plk":"house_brick","plt":"6a605a"})
 var F=b*side(W,D,"F")
 dentils(F,W,H-.44,C("83705f"),"house_brick")
 quoins(b,W,D,H-.25,"c0b294",.4)
 roof("house_slate",b,W,D*.5,H,R,{"eave":.28,"v0":.12,"v1":.12,"sag":.08,"bargeh":.12,"barge":"ddd8cc","pipe":[1,-1],"gcol":"2c2f30","ridgec":"6c6660"})
 for k in [-1,1]:chimney(b,Vector3(k*(W*.5-.4),H+2.4,0),.72,1.3,2.5,"house_brick",C("8a7468"),3,{"flash":[H,R,D*.5]})
 hood(F,0,2.98,2.0,1.1,"house_slate",{"ridgec":"6c6660","wood":"ddd8cc"})
 steps(F,0,.38,1.7,2)
 ivy(F,[[-4.2,2.6,.45,2.7],[-4.4,4.5,1.7,.45]],f,14.)
 stems(F,-4.2,3.,4)
 planting(F,-6.6,6.6,f,.35,.8)
 # конюшня под прямым углом
 var c=b*at(W*.5+2.5,0,.8,-PI*.5)
 var g2=[W_(0,1.2,.9,.8,{"kind":"plain","cols":2,"dep":.2,"arch":.1})]
 var cf=[W_(0,.05,1.9,2.3,{"kind":"gate","col":"4f5f55","lint":"brick","arch":.25,"dep":.2,"sill":false}),W_(0,3.1,.8,.8,{"kind":"gate","col":"4f5f55","dep":.15})]
 shell(c,8.2,4.9,2.6,2.4,{"F":"house_brick"},{"F":br},{"R":cf,"B":[W_(-2,1.2,.9,.8,{"kind":"plain","cols":2,"arch":.1}),W_(1.6,1.2,.9,.8,{"kind":"plain","cols":2,"arch":.1})],"F":g2},{"plinth":.3,"plk":"house_brick","plt":"6a605a"})
 roof("house_slate",c,8.2,2.45,2.6,2.4,{"eave":.25,"v0":.1,"v1":.12,"sag":.07,"bargeh":.12,"barge":"ddd8cc","pipe":[1],"gcol":"2c2f30","ridgec":"6c6660"})
#================================================================= УТВАРЬ
func p_wall(v):
 # сухая кладка 2 м вдоль x, стыкуется с соседними секциями
 var q=g.part("house_rubble")
 var t=C("847d6f")
 var n=10
 var H=.92
 for s in [1,-1]:
  var P=[]
  for j in 5:
   var row=[]
   for i in n+1:
    var edge=0. if i in [0,n] else 1.
    var y=[-1.2,.12,.40,.68,H][j]
    row.append(Vector3(-1.+2.*i/n,y+edge*rng.randf_range(-.02,.02),s*(lerpf(.30,.19,clampf(y/H,0.,1.))+edge*rng.randf_range(-.025,.025))))
   P.append(row)
  for j in 4:
   for i in n:
    var a=P[j][i]
    var b=P[j][i+1]
    var c=P[j+1][i+1]
    var e=P[j+1][i]
    if s<0:
     a=P[j][i+1]
     b=P[j][i]
     c=P[j+1][i]
     e=P[j+1][i+1]
    quad(q,a,b,c,e,Vector2(a.x,-a.y),Vector2(b.x,-b.y),Vector2(c.x,-c.y),Vector2(e.x,-e.y),t)
 var h=g.part("house_trim")
 var x=-1.
 while x<.98:
  var w=min(rng.randf_range(.10,.19),1.-x)
  var hh=rng.randf_range(.16,.26)
  var c=jit(C("8f8877",ST),.14)
  loft(h,at(x+w*.5,H-.03,0,rng.randf_range(-.06,.06)),[[Z,w*.52,.25,c],[U*hh*.6,w*.50,.23+rng.randf_range(-.02,.02),c],[U*hh,w*.38,.15+rng.randf_range(-.03,.03),c]],8,3.4,2)
  x+=w
func p_hedge(v):
 # подстриженная изгородь, 2 м вдоль x
 hedge(I,2.,1.35,.62)
func hedge(f,w,h,dp):
 var t=C("20281a",FA)
 bx(g.part("house_trim"),f,Vector3(0,h*.5-.06,0),Vector3(w-.24,h-.14,dp-.16),t,4)
 var q=g.part("house_leaf")
 var s=.50
 for sd in [[B,X,U,w,h,dp*.5],[-B,-X,U,w,h,dp*.5],[U,X,-B,w,dp,h],[X,-B,U,dp,h,w*.5],[-X,B,U,dp,h,w*.5]]:
  var nu=int(ceil(sd[3]/.27))
  var nv=int(ceil(sd[4]/.27))
  for i in nu:
   for j in nv:
    var u=-sd[3]*.5+sd[3]*(i+.5)/nu+rng.randfn(0,.04)
    var v=(sd[4]*(j+.5)/nv if sd[0]!=U else -sd[4]*.5+sd[4]*(j+.5)/nv)+rng.randfn(0,.04)
    var c=sd[1]*u+sd[2]*v+sd[0]*(sd[5]-.07+rng.randf()*.05)
    var nn=(sd[0]+Vector3(rng.randfn(0,.35),rng.randfn(0,.25),rng.randfn(0,.35))).normalized()
    var up=(sd[2]+Vector3(rng.randfn(0,.5),rng.randfn(0,.5),rng.randfn(0,.5))).normalized()
    up=(up-nn*up.dot(nn)).normalized()
    var ao=clampf(.55+.5*c.y/h+rng.randfn(0,.06),.35,1.05)
    card(q,f*(c-up*s*.5),f.basis*nn,f.basis*up,s,s,3,Color(ao,.25,rng.randf(),1.),.3)
func p_hedge_gate(v):
 for k in [-1,1]:hedge(at(k*1.05,0,0),1.0,1.35,.6)
 var q=g.part("house_trim")
 var c=C("e4dfd2",PA)
 for k in [-1,1]:
  bx(q,I,Vector3(k*.50,.62,0),Vector3(.11,1.5,.11),c,4)
  lathe(q,I,Vector3(k*.50,1.37,0),[[.075,0.],[.075,.03],[.04,.05],[.065,.10],[.05,.15],[.0,.17]],c,8)
 for y in [.28,.86]:bx(q,I,Vector3(0,y,-.02),Vector3(.88,.07,.035),c,0,0)
 for i in 7:
  var x=-.38+i*.127
  var h=.86+.17*cos((x/.42)*1.4)
  bx(q,I,Vector3(x,.12+h*.5,.01),Vector3(.075,h,.022),c,8)
  flat(q,I,Vector3(x-.0375,.12+h,.021),Vector3(x+.0375,.12+h,.021),Vector3(x+.001,.18+h,.021),Vector3(x-.001,.18+h,.021),c)
 beam(q,I,Vector3(-.4,.30,-.02),Vector3(.4,.84,-.02),.03,.07,c,B)
 bx(d.part("house_trim"),I,Vector3(.40,.74,.04),Vector3(.12,.03,.03),C("26282a",ME))
func p_mailbox(v):
 var q=g.part("house_trim")
 bx(q,I,Vector3(0,.55,0),Vector3(.09,1.3,.09),C("6b5746",PA),4)
 var c=C("b98f2c",ME)
 loft(q,at(0,1.18,0)*Transform3D(Basis(X,PI*.5),Vector3(0,.0,-.22)),[[Z,.13,.115,c],[U*.44,.13,.115,c]],14,2.8)
 bx(q,I,Vector3(0,1.07,0),Vector3(.25,.02,.46),C("3a3b3c",ME))
 bx(q,I,Vector3(0,1.20,.228),Vector3(.19,.16,.012),C("a67f24",ME))
 bx(q,I,Vector3(0,1.25,.237),Vector3(.12,.018,.006),C("191a1b",ME))
 bx(q,I,Vector3(.14,1.26,.05),Vector3(.012,.12,.05),C("8a2a22",ME))
func p_bench(v):
 var q=g.part("house_timber")
 var i2=g.part("house_trim")
 var ir=C("24282a",ME)
 for k in [-1,1]:
  var x=k*.68
  var pr=[Vector3(x,0,.24),Vector3(x,.22,.18),Vector3(x,.42,.22),Vector3(x,.44,-.16),Vector3(x,.62,-.22),Vector3(x,.88,-.30)]
  for i in pr.size()-1:beam(i2,I,pr[i],pr[i+1],.045,.05,ir,X)
  beam(i2,I,Vector3(x,.0,-.26),Vector3(x,.42,-.14),.045,.05,ir,X)
  beam(i2,I,Vector3(x,.64,.20),Vector3(x,.66,-.22),.045,.035,ir,X)
  beam(i2,I,Vector3(x,.42,.20),Vector3(x,.64,.20),.04,.04,ir,X)
 for i in 4:bx(q,I,Vector3(0,.465,-.13+.105*i),Vector3(1.75,.035,.09),jit(C("7d5f45",BEAM)),0,0)
 for i in 3:beam(q,I,Vector3(-.875,.60+.12*i,-.185-.035*i),Vector3(.875,.60+.12*i,-.185-.035*i),.095,.03,jit(C("7d5f45",BEAM)),Vector3(0,1,-.3))
func p_bin(v):
 var q=g.part("house_trim")
 var c=C(["2f4a3a","3b3e42","37506a"][v%3],FA)
 loft(q,I,[[Vector3(0,.07,.02),.21,.23,c],[Vector3(0,.12,.02),.22,.25,c],[Vector3(0,.90,0),.28,.33,c],[Vector3(0,.95,0),.30,.35,c]],16,6.,2)
 loft(q,I,[[Vector3(0,.95,.0),.305,.36,c],[Vector3(0,.99,.0),.30,.355,c],[Vector3(0,1.045,-.02),.24,.28,c]],16,6.,2)
 tube(q,I,Vector3(-.24,1.0,-.36),Vector3(.24,1.0,-.36),.018,c,6)
 for k in [-1,1]:
  tube(q,I,Vector3(k*.23,.10,-.24),Vector3(k*.29,.10,-.24),.10,C("1a1b1c",FA),12)
  beam(q,I,Vector3(k*.12,.2,.262),Vector3(k*.15,.86,.325),.02,.02,Color(c.r*.8,c.g*.8,c.b*.8,c.a),X)
 bx(q,I,Vector3(0,.72,.318),Vector3(.18,.10,.01),C("d9d6cc",FA))
func p_bale(v):
 # рулон 1.25 м, ось вдоль x
 var q=g.part("house_straw")
 var c=C("8c8270")
 var r=.80
 var L=.62
 var y=r-.05
 var n=30
 var sec=[[-L,r*.955],[-L+.07,r],[-L*.3,r*1.012],[L*.3,r*1.008],[L-.07,r],[L,r*.955]]
 var base=q.pt.size()
 for j in 6:
  for i in n+1:
   var a=TAU*i/n
   var k=i%n
   var rr=sec[j][1]*(1.+.012*sin(k*2.7+j)+.010*sin(k*5.3))
   var o=Vector3(0,sin(a),cos(a))
   var p=Vector3(sec[j][0],y+o.y*rr,o.z*rr)
   if p.y<.0:p.y=.0
   var nx=-.8 if j==0 else (.8 if j==5 else 0.)
   q.v(p,(o+X*nx).normalized(),Vector2(sec[j][0],a*r*1.02),c)
   if i and j:
    var m=base+j*(n+1)+i
    q.face(m-n-2,m-1,m,m-n-1)
 # торцы: солома закручена спиралью
 for s in [-1,1]:
  var rings=[.0,.18,.36,.54,.70,.90]
  var b0=q.pt.size()
  for j in rings.size():
   for i in n+1:
    var a=TAU*i/n
    var rr=rings[j]*r*1.06
    if j==5:rr=r*.955*(1.+.012*sin((i%n)*2.7+(0 if s<0 else 5))+.010*sin((i%n)*5.3))
    var p=Vector3(s*(L+.018*sin(j*2.4)*(1. if j<5 else 0.)),max(0.,y+sin(a)*rr),cos(a)*rr)
    q.v(p,(X*s+Vector3(0,sin(a),cos(a))*.12*cos(j*2.4)).normalized(),Vector2(rr+a*.03,a*max(rr,.2)*1.5),Color(c.r*(.86 if j%2 else 1.),c.g*(.86 if j%2 else 1.),c.b*(.84 if j%2 else 1.),1.))
    if i and j:
     var m=b0+j*(n+1)+i
     if s>0:q.face(m-1,m-n-2,m-n-1,m)
     else:q.face(m-n-2,m-1,m,m-n-1)
 # сетка: тонкие витки
 var w=d.part("house_trim")
 for k in 11:
  var x=-L+.08+(2.*L-.16)*k/10.
  for i in n:
   var a=TAU*i/n
   var e=TAU*(i+1)/n
   if sin(a)<-.93:continue
   beam(w,I,Vector3(x+(.03 if (i+k)%2 else -.03),y+sin(a)*r*1.018,cos(a)*r*1.018),Vector3(x+(-.03 if (i+k)%2 else .03),y+sin(e)*r*1.018,cos(e)*r*1.018),.006,.003,C("dfe3dc",FA),X,1|2|4|16|32)
 var h=g.part("house_straw")
 for i in 40:
  var a=rng.randf()*TAU
  var p=Vector3(rng.randf_range(-.8,.8),.01,cos(a)*rng.randf_range(.3,1.1))
  beam(h,I,p,p+Vector3(rng.randf_range(-.2,.2),.02,rng.randf_range(-.2,.2)),.012,.006,c,U,4)
func p_pole(v):
 # опора 8 м, траверса поперёк дороги (вдоль x), крюки проводов на y 7.716 и x ±.702 как в прежней сцене
 var q=g.part("house_timber")
 var c=C("6f5c4b",BEAM)
 var a=Vector3(0,-1.2,0)
 var lean=Vector3(.02,0,.03)
 for i in 4:
  var b=Vector3(0,[2.,4.4,6.6,8.2][i],0)
  tube(q,I,a,b,.145-.012*i,c,10,.133-.012*i,i==3)
  a=b
 var m=g.part("house_trim")
 var st=C("70757a",ME)
 var w=C("cfd6d2",FA)
 lathe(m,I,U*8.18,[[.125,0.],[.12,.03],[.0,.09]],st,10)
 for y in [7.42,6.75]:
  var l=.92 if y>7. else .62
  bx(q,I,Vector3(0,y,.13),Vector3(l*2.,.11,.09),jit(c),0,0)
  for k in [-1,1]:beam(m,I,Vector3(k*l*.62,y-.05,.13),Vector3(k*.06,y-.42,.11),.035,.008,st,B)
  for x in ([-.702,.702] if y>7. else [-.5,.5]):
   tube(m,I,Vector3(x,y+.04,.13),Vector3(x,y+.16,.13),.012,st,6)
   lathe(m,I,Vector3(x,y+.12,.13),[[.030,0.],[.062,.03],[.055,.07],[.034,.085],[.058,.105],[.050,.145],[.026,.165],[.034,.185],[.0,.20]],w,10)
 for y in [7.42,6.75,3.1]:
  lathe(m,I,U*(y-.02),[[.142,0.],[.142,.04]],st,10)
 bx(m,I,Vector3(0,2.3,.145),Vector3(.16,.22,.006),C("d9c23c",ME))
 bx(m,I,Vector3(0,3.1,.17),Vector3(.18,.30,.10),st)
 tube(m,I,Vector3(0,3.2,.15),Vector3(0,6.7,.125),.014,C("26282a",FA),5)
 for i in 6:bx(m,I,Vector3(.13*(1 if i%2 else -1),2.9+.42*i,.0),Vector3(.13,.025,.025),st)
func p_phone(v):
 var q=g.part("house_trim")
 var c=C("b8a23a" if v%2 else "8c2a24",PA)
 var w=.90
 for sx in [-1,1]:
  for sz in [-1,1]:bx(q,I,Vector3(sx*(w*.5-.05),1.2,sz*(w*.5-.05)),Vector3(.10,2.4,.10),c,4)
 bx(q,I,Vector3(0,.10,0),Vector3(w,.24,w),c,4)
 bx(q,I,Vector3(0,2.26,0),Vector3(w+.02,.26,w+.02),c)
 loft(q,I,[[Vector3(0,2.39,0),.49,.49,c],[Vector3(0,2.46,0),.46,.46,c],[Vector3(0,2.56,0),.25,.25,c],[Vector3(0,2.60,0),.02,.02,c]],16,6.,2)
 for k in ["F","R","L"]:
  var f=side(w-.06,w-.06,k)
  glass(f,0,.24,.0,w-.2,1.9,.05,3,0.)
  for i in 6:bx(d.part("house_trim"),f,Vector3(0,.42+i*.31,.01),Vector3(w-.2,.025,.03),c,16|1|2,0)
  for x in [-.17,.17]:bx(d.part("house_trim"),f,Vector3(x,1.18,.01),Vector3(.025,1.9,.03),c,16|4|8)
  bx(q,f,Vector3(0,2.27,.045),Vector3(.60,.13,.02),C("e9e4d4",FA),16)
 bx(q,side(w-.06,w-.06,"B"),Vector3(0,1.2,.0),Vector3(w-.15,2.,.04),c)
 marks.append(["TELEFON",Vector3(0,2.27,w*.5+.035),.10,Z,"2a2320"])
func p_bus_stop(v):
 # деревянный павильон под черепицей, лавка, щиток расписания
 var q=g.part("house_timber")
 var c=C("6b5442",BEAM)
 var W=3.2
 var D=1.5
 for sx in [-1,1]:
  for sz in [-1,1]:beam(q,I,Vector3(sx*(W*.5-.07),-.4,sz*(D*.5-.07)),Vector3(sx*(W*.5-.07),2.25,sz*(D*.5-.07)),.13,.13,c)
 for z in [-1,1]:bx(q,I,Vector3(0,2.28,z*(D*.5-.07)),Vector3(W+.2,.15,.13),c,0,0)
 wall("house_timber",side(W,D,"B"),[Vector2(-W*.5,2.2),Vector2(W*.5,2.2)],[],C("76604d",BRD),.12)
 flat(q,at(0,0,-D*.5+.03),Vector3(-W*.5,.12,0),Vector3(W*.5,.12,0),Vector3(W*.5,2.2,0),Vector3(-W*.5,2.2,0),C("76604d",BRD))
 for k in [-1,1]:
  var f=at(k*W*.5,0,0,k*PI*.5)
  flat(q,f,Vector3(-D*.5,.12,.01),Vector3(D*.5,.12,.01),Vector3(D*.5,1.05,.01),Vector3(-D*.5,1.05,.01),C("76604d",BRD))
  flat(q,f,Vector3(D*.5,.12,-.02),Vector3(-D*.5,.12,-.02),Vector3(-D*.5,1.05,-.02),Vector3(D*.5,1.05,-.02),C("76604d",BRD))
  bx(q,f,Vector3(0,1.08,0),Vector3(D,.07,.09),c,0,0)
 roof("house_clay",I,W,D*.5,2.35,.72,{"eave":.28,"v0":.18,"v1":.18,"step":.33,"sag":.01,"gutter":false,"fascia":false,"bargeh":.12,"barge":"5a4636","ridger":.09,"ridgec":"7a4c3e","rough":.6})
 for i in 3:bx(q,I,Vector3(0,.47,-.56+.13*i),Vector3(W-.4,.04,.115),jit(c),0,0)
 for k in [-1,1]:bx(q,I,Vector3(k*1.1,.23,-.43),Vector3(.09,.46,.36),c,4)
 var m=g.part("house_trim")
 bx(m,I,Vector3(.85,1.5,-D*.5+.06),Vector3(.60,.80,.03),C("e6e3d8",FA))
 for i in 7:bx(m,I,Vector3(.85,1.80-.09*i,-D*.5+.078),Vector3(.46,.018,.004),C("4a4e55",FA))
 # столб со знаком H
 tube(m,I,Vector3(2.2,-.3,.55),Vector3(2.2,2.75,.55),.032,C("8f9599",ME),8)
 var f=Transform3D(Basis(X,PI*.5),Vector3(2.2,2.55,.55))
 lathe(m,f,Vector3(0,-.02,0),[[.24,0.],[.24,.04]],C("d8b52e",ME),20)
 for s in [1,-1]:
  lathe(m,Transform3D(Basis(X,PI*.5*s),Vector3(2.2,2.55,.55)),U*.022,[[.235,0.],[.0,.003]],C("2f7a44",FA),20)
  marks.append(["H",Vector3(2.2,2.55,.55+s*.032),.24,Z if s>0 else Vector3(0,PI,0),"f0d24a"])
func p_cart(v):
 var q=g.part("house_timber")
 var c=C("7a6350",BEAM)
 bx(q,I,Vector3(0,.82,0),Vector3(2.5,.06,1.15),C("7a6350",BRD),0,0)
 for k in [-1,1]:
  for i in 2:beam(q,I,Vector3(-1.25,1.0+.2*i,k*(.60+.06*i)),Vector3(1.25,1.0+.2*i,k*(.60+.06*i)),.16,.035,jit(c),U)
  for x in [-1.1,0.,1.1]:beam(q,I,Vector3(x,.74,k*.58),Vector3(x,1.34,k*.72),.07,.05,c,X)
  beam(q,I,Vector3(-1.2,.76,k*.4),Vector3(2.9,.62,k*.30),.09,.10,c,B)
  wheel(at(-.15,.62,k*.74),.60)
 for x in [-1.25,1.25]:
  for i in 2:beam(q,I,Vector3(x,1.0+.2*i,-.6),Vector3(x,1.0+.2*i,.6),.16,.035,jit(c),U)
 tube(g.part("house_trim"),I,Vector3(-.15,.62,-.8),Vector3(-.15,.62,.8),.035,C("33353a",ME),8)
 beam(q,I,Vector3(1.05,.0,0),Vector3(1.05,.78,0),.09,.09,c)
 var s=[]
 for i in 4:s.append([Vector3(rng.randfn(0,.04),.86+.20*i,0),1.15-.16*i,.52-.07*i,C("8c8270")])
 loft(g.part("house_straw"),I,s,16,3.,2)
 flowers(I,Vector3(-.6,1.36,.62),1.2)
func p_woodpile(v):
 stacked_wood(at(0,0,0),2.4,1.25)
 var q=g.part("house_shingle")
 roof("house_shingle",at(0,0,-.45),2.7,.95,1.45,.28,{"sides":[1],"eave":.12,"v0":.05,"v1":.05,"step":.2,"sag":.02,"ridge":false,"gutter":false,"fascia":false,"bargeh":.08,"barge":"5a4636"})
func p_well(v):
 var q=g.part("house_rubble")
 var c=C("8a8374")
 lathe(q,I,Z,[[.80,-.6],[.78,.0],[.76,.78]],c,18)
 lathe(g.part("house_trim"),I,U*.76,[[.84,0.],[.84,.11],[.80,.13],[.60,.13],[.57,.10],[.57,-.5]],C("a39a87",ST),18)
 lathe(g.part("house_trim"),I,U*.30,[[.57,0.],[.0,.001]],C("0b1012",FA),14)
 var t=g.part("house_timber")
 var w=C("6b5442",BEAM)
 for k in [-1,1]:
  beam(t,I,Vector3(k*.70,.80,0),Vector3(k*.70,2.15,0),.12,.12,w)
  for e in [-1,1]:beam(t,I,Vector3(k*.70,1.75,0),Vector3(k*.70,2.10,e*.42),.07,.07,w,X)
 roof("house_shingle",I,1.5,.62,2.15,.55,{"eave":.16,"v0":.14,"v1":.14,"step":.18,"sag":.01,"gutter":false,"fascia":false,"bargeh":.09,"barge":"5a4636","ridger":.07,"rough":.7})
 tube(t,I,Vector3(-.80,1.45,0),Vector3(.84,1.45,0),.085,w,9)
 var m=g.part("house_trim")
 tube(m,I,Vector3(.84,1.45,0),Vector3(.98,1.45,0),.015,C("33353a",ME),6)
 tube(m,I,Vector3(.97,1.45,0),Vector3(.97,1.20,.08),.015,C("33353a",ME),6)
 tube(m,I,Vector3(0,1.40,.08),Vector3(0,1.12,.08),.012,C("a08c66",FA),5)
 lathe(m,I,Vector3(0,.90,.08),[[.10,0.],[.13,.20],[.11,.20],[.09,.04]],C("7d8386",ME),10)
 flowers(I,Vector3(0,.93,.70),.9)
func p_planter(v):
 var q=g.part("house_trim")
 if v%2:lathe(q,I,Z,[[.30,0.],[.42,.10],[.50,.36],[.56,.42],[.56,.48],[.48,.48],[.46,.40]],C("a59c8b",ST),16)
 else:
  var t=g.part("house_timber")
  for i in 14:
   var a=TAU*i/14.
   var o=Vector3(cos(a),0,sin(a))
   beam(t,I,o*.40,o*.48+U*.46,.21,.03,jit(C("6e5644",BEAM),.12),Vector3(-sin(a),0,cos(a)))
  for y in [.10,.36]:lathe(q,I,U*y,[[.43+y*.17,0.],[.435+y*.17,.045]],C("3a3b3d",ME),16)
 lathe(q,I,U*.40,[[.46,0.],[.0,.02]],C("2e241a",ST),12)
 var h=g.part("house_leaf")
 for i in 16:
  var a=TAU*i/16.+rng.randf()*.3
  var r=.12+.24*(i%3)/2.
  var o=Vector3(cos(a),0,sin(a))
  var s=rng.randf_range(.48,.62)
  card(h,o*r+U*(.32-r*.15),(o+U*.25).normalized(),(U+o*.35).normalized(),s,s,2 if i%4 else 3,Color(rng.randf_range(.75,1.),.4,rng.randf(),1.),.5)
func p_signpost_village(v):
 # жёлтая табличка населённого пункта
 var q=g.part("house_trim")
 var gr=C("9a9fa3",ME)
 for k in [-1,1]:tube(q,I,Vector3(k*.52,-.4,0),Vector3(k*.52,2.55,0),.030,gr,8)
 for s in [0,1]:
  var f=at(0,0,.036 if s==0 else -.036,0. if s==0 else PI)
  loft(q,f*Transform3D(Basis(X,PI*.5),Vector3(0,2.12,-.012)),[[Z,.70,.42,C("1a1a1a",ME)],[U*.016,.70,.42,C("1a1a1a",ME)]],20,9.)
  loft(q,f*Transform3D(Basis(X,PI*.5),Vector3(0,2.12,.0)),[[Z,.68,.40,C("e0bd2c",ME)],[U*.008,.68,.40,C("e0bd2c",ME)]],20,9.,2)
 for s in [1,-1]:
  marks.append(["Lindenau",Vector3(0,2.18,s*.052),.215,Z if s>0 else Vector3(0,PI,0),"151515"])
  marks.append(["Kreis Auental",Vector3(0,1.90,s*.052),.095,Z if s>0 else Vector3(0,PI,0),"151515"])
#================================================================= ЛЮДИ
# Лицом к -Z, как прежний G.person. Возвращает [[узел, фаза]...] для качания конечностей вокруг x.
const SKIN=0.
const TEX=.25
const HAIR=.5
const SHOE=.75
const REFL=1.
const FOLK=[
 {"top":"3f4a5a","pant":"2f3644","skin":"b88a6c","hair":"3a2a1e","shoe":"2a211b"},
 {"top":"6e4542","pant":"3a3836","skin":"c69a7c","hair":"6b4a2c","shoe":"3a2a22","long":true,"coat":true},
 {"top":"5f5a48","pant":"4a4238","skin":"b58a6e","hair":"a9a49a","shoe":"3a2a20","cap":"4a4438"},
 {"top":"9a5f3a","pant":"545048","skin":"b88a6c","hair":"4a3524","shoe":"5a4532","pack":"37506a"},
 {"top":"4f5f55","pant":"27303e","skin":"a87a5c","hair":"211a16","shoe":"c9c5bb","hood":true},
 {"top":"d2c6ae","pant":"5a3f4a","skin":"c99e82","hair":"8a5a30","shoe":"4a3228","long":true,"skirt":true},
 {"top":"d8601c","pant":"26303a","skin":"b08060","hair":"2a2019","shoe":"2a2420","helmet":"e8b22c","vest":"d8601c","band":true},
 {"top":"1f2a3c","pant":"232c3a","skin":"b88a6c","hair":"3a2a1e","shoe":"16171a","police":true,"vest":"c6d42a","band":true},
 {"top":"6f7d5a","pant":"3d5068","skin":"b07c5c","hair":"6a6258","shoe":"3a4030","cap":"b39a62","bib":true}]
func seg(h,a,b,list,n=10,k=2.2,cap=0):
 # лофт вдоль отрезка a→b: [доля, rx, rz, цвет, сдвиг z]
 var y=(b-a)
 var l=y.length()
 y/=l
 var x=X-y*X.dot(y)
 x=x.normalized()
 var fr=Transform3D(Basis(x,y,x.cross(y)),a)
 var s=[]
 for q in list:s.append([Vector3(0,q[0]*l,q[4] if q.size()>4 else 0.),q[1],q[2],q[3]])
 loft(h,fr,s,n,k,cap)
func folk(o):
 var H="house_cloth"
 var top=C(o.top,TEX)
 var pant=C(o.pant,TEX)
 var skin=C(o.skin,SKIN)
 var hair=C(o.hair,HAIR)
 var shoe=C(o.shoe,SHOE)
 var vest=C(o.get("vest",o.top),TEX)
 var band=C("d9dad2",REFL)
 var dk=Color(top.r*.6,top.g*.6,top.b*.6,TEX)
 var out=[]
 var h=g.part(H)
 # таз, туловище
 loft(h,I,[[Vector3(0,.79,.0),.150,.105,pant],[Vector3(0,.86,.004),.172,.120,pant],[Vector3(0,.96,.0),.160,.112,pant]],14,2.6,1)
 var hem=.52 if o.has("coat") else (.86 if not o.has("bib") else .92)
 var bt=[]
 if o.has("coat"):bt=[[Vector3(0,hem,.01),.215,.170,dk],[Vector3(0,hem+.03,.01),.212,.168,top],[Vector3(0,.78,.005),.196,.146,top]]
 elif o.has("skirt"):
  loft(h,I,[[Vector3(0,.42,.0),.235,.19,pant],[Vector3(0,.60,.0),.215,.165,pant],[Vector3(0,.82,.0),.190,.135,pant],[Vector3(0,.99,.0),.150,.108,pant]],18,2.2,1)
  bt=[[Vector3(0,.93,0),.168,.120,top]]
 else:bt=[[Vector3(0,hem,.004),.186,.132,dk],[Vector3(0,hem+.035,.004),.190,.136,dk],[Vector3(0,hem+.05,.004),.194,.140,top]]
 bt+=[[Vector3(0,1.02,-.002),.180,.130,top],[Vector3(0,1.10,-.004),.176,.126,top],[Vector3(0,1.20,-.006),.184,.128,vest],[Vector3(0,1.29,-.004),.196,.130,vest],[Vector3(0,1.355,.002),.200,.118,vest],[Vector3(0,1.400,.006),.182,.104,vest],[Vector3(0,1.436,.009),.142,.090,top],[Vector3(0,1.462,.010),.108,.082,top],[Vector3(0,1.488,.008),.080,.076,top],[Vector3(0,1.520,.002),.074,.074,dk],[Vector3(0,1.522,.002),.062,.062,dk]]
 loft(h,I,bt,16,2.3,1)
 if o.has("band"):
  # жилет: борт, две ленты по кругу, лямки
  loft(h,I,[[Vector3(0,.90,.004),.199,.146,vest],[Vector3(0,1.02,-.002),.192,.142,vest],[Vector3(0,1.10,-.004),.187,.138,vest],[Vector3(0,1.21,-.006),.199,.142,vest]],16,2.5,0)
  for y in [.985,1.13]:loft(h,I,[[Vector3(0,y,-.001),.196,.146,band],[Vector3(0,y+.052,-.003),.193,.143,band]],16,2.5,0)
  for k in [-1,1]:
   beam(h,I,Vector3(k*.105,1.19,-.139),Vector3(k*.105,1.41,-.104),.050,.012,band,X)
   if not o.has("police"):beam(h,I,Vector3(k*.105,1.19,.134),Vector3(k*.105,1.41,.112),.050,.012,band,X)
 # молния, карманы, воротник
 if not o.has("band") and not o.has("skirt"):bx(h,I,Vector3(0,1.14,-.129),Vector3(.007,.50,.010),C("4a4c4c",SHOE),32)
 for k in [-1,1]:
  if not o.has("band") and not o.has("skirt"):beam(h,I,Vector3(k*.082,.985,-.131),Vector3(k*.135,1.055,-.116),.010,.014,dk,Vector3(0,.5,.5))
 loft(h,I,[[Vector3(0,1.462,.006),.092,.088,dk],[Vector3(0,1.515,-.004),.080,.082,dk],[Vector3(0,1.530,-.004),.070,.072,dk]],14,2.2,0)
 # шея и голова
 loft(h,I,[[Vector3(0,1.44,.004),.056,.058,skin],[Vector3(0,1.50,.000),.052,.055,skin],[Vector3(0,1.565,-.006),.053,.058,skin]],12,2.1,0)
 var lip=Color(skin.r*.84,skin.g*.66,skin.b*.62,SKIN)
 var hd=[[1.528,.026,.030,-.066],[1.538,.040,.050,-.050],[1.556,.050,.068,-.034],[1.580,.058,.080,-.022],[1.606,.065,.089,-.013],[1.635,.070,.095,-.006],[1.665,.074,.098,-.001],[1.700,.076,.098,.002],[1.732,.072,.092,.004],[1.758,.060,.077,.006],[1.776,.042,.052,.008],[1.784,.014,.018,.008]]
 var hs=[]
 for q in hd:hs.append([Vector3(0,q[0],q[3]),q[1],q[2],skin])
 loft(h,I,hs,16,2.25,1)
 var zf=-.102
 # нос, брови, глаза, рот, уши
 loft(h,I,[[Vector3(0,1.612,zf-.004),.013,.018,skin],[Vector3(0,1.622,zf-.006),.015,.021,skin],[Vector3(0,1.645,zf-.001),.009,.013,skin],[Vector3(0,1.668,zf+.004),.007,.008,skin]],8,2.,3)
 for k in [-1,1]:
  bx(h,I,Vector3(k*.030,1.661,zf+.012),Vector3(.026,.010,.012),C("2a211c",SHOE),32)
  beam(h,I,Vector3(k*.014,1.677,zf+.007),Vector3(k*.047,1.679,zf+.021),.008,.010,hair,U)
  loft(h,at(k*.076,0,.006),[[Vector3(0,1.618,0),.007,.010,skin],[Vector3(0,1.640,.002),.011,.018,skin],[Vector3(0,1.668,.004),.010,.017,skin],[Vector3(0,1.680,.004),.005,.008,skin]],8,2.,3)
 bx(h,I,Vector3(0,1.588,zf+.006),Vector3(.040,.007,.012),lip,32)
 # волосы
 if not o.has("helmet"):
  var hh=[[1.630 if not o.has("cap") else 1.625,.073,.075,.030],[1.668,.081,.092,.018],[1.705,.084,.104,.006],[1.742,.080,.102,.003],[1.774,.066,.084,.005],[1.795,.042,.052,.008],[1.802,.012,.015,.008]]
  var s2=[]
  for q in hh:s2.append([Vector3(0,q[0],q[3]),q[1],q[2],hair])
  loft(h,I,s2,16,2.2,0)
  # чёлка и виски
  loft(h,I,[[Vector3(0,1.712,-.030),.070,.074,hair],[Vector3(0,1.735,-.020),.079,.088,hair],[Vector3(0,1.765,-.006),.070,.086,hair]],14,2.3,0)
  if o.has("long"):loft(h,I,[[Vector3(0,1.40,.070),.040,.022,hair],[Vector3(0,1.46,.066),.062,.034,hair],[Vector3(0,1.56,.052),.078,.050,hair],[Vector3(0,1.66,.034),.084,.075,hair],[Vector3(0,1.72,.02),.082,.085,hair]],14,2.3,3)
 if o.has("cap"):
  var c=C(o.cap,TEX)
  loft(h,I,[[Vector3(0,1.712,.004),.088,.107,c],[Vector3(0,1.735,.002),.094,.114,c],[Vector3(0,1.772,.004),.084,.102,c],[Vector3(0,1.797,.008),.050,.062,c],[Vector3(0,1.802,.008),.010,.012,c]],16,2.2,0)
  loft(h,I,[[Vector3(0,1.704,-.092),.070,.068,c],[Vector3(0,1.713,-.086),.072,.070,c],[Vector3(0,1.720,-.070),.066,.060,c]],14,2.4,3)
 if o.has("police"):
  var c=C("e8e8e2",TEX)
  var nv=C("1a2233",TEX)
  loft(h,I,[[Vector3(0,1.708,.002),.086,.106,nv],[Vector3(0,1.745,.000),.088,.108,nv],[Vector3(0,1.752,-.002),.118,.136,c],[Vector3(0,1.780,-.006),.122,.140,c],[Vector3(0,1.796,-.002),.090,.105,c],[Vector3(0,1.800,0),.02,.02,c]],18,2.2,0)
  loft(h,I,[[Vector3(0,1.700,-.098),.066,.060,C("121318",SHOE)],[Vector3(0,1.712,-.090),.070,.066,C("121318",SHOE)]],14,2.4,3)
  bx(h,I,Vector3(0,1.752,-.120),Vector3(.030,.034,.02),C("c9a74a",SHOE))
  bx(h,I,Vector3(0,1.265,-.150),Vector3(.20,.060,.006),band,32)
  bx(h,I,Vector3(0,1.275,.128),Vector3(.30,.080,.016),band,16)
  marks.append(["POLIZEI",Vector3(0,1.275,.138),.050,Z,"16202e"])
  loft(h,I,[[Vector3(0,.885,.002),.196,.142,C("15161a",SHOE)],[Vector3(0,.935,.002),.196,.142,C("15161a",SHOE)]],16,2.6,0)
  bx(h,I,Vector3(.20,.84,.0),Vector3(.045,.17,.085),C("15161a",SHOE))
  bx(h,I,Vector3(-.198,.90,-.03),Vector3(.040,.09,.05),C("15161a",SHOE))
 if o.has("helmet"):
  var c=C(o.helmet,SHOE)
  loft(h,I,[[Vector3(0,1.700,-.008),.118,.148,c],[Vector3(0,1.708,-.008),.120,.150,c],[Vector3(0,1.712,.0),.100,.122,c],[Vector3(0,1.760,.002),.096,.116,c],[Vector3(0,1.800,.004),.074,.090,c],[Vector3(0,1.822,.004),.036,.046,c],[Vector3(0,1.825,.004),.008,.01,c]],18,2.2,1)
  bx(h,I,Vector3(0,1.815,.004),Vector3(.028,.022,.15),c)
  loft(h,I,[[Vector3(0,1.62,.045),.066,.050,hair],[Vector3(0,1.70,.02),.079,.080,hair]],12,2.2,0)
  bx(h,I,Vector3(.11,1.31,-.145),Vector3(.050,.105,.030),C("1c1f22",SHOE))
  tube(h,I,Vector3(.125,1.36,-.145),Vector3(.125,1.45,-.145),.005,C("1c1f22",SHOE),5)
 if o.has("hood") or o.has("pack"):
  loft(h,I,[[Vector3(0,1.39,.115),.080,.030,dk],[Vector3(0,1.44,.105),.105,.045,top],[Vector3(0,1.495,.070),.100,.050,top],[Vector3(0,1.525,.050),.078,.040,dk]],12,2.3,3)
 if o.has("pack"):
  var c=C(o.pack,TEX)
  var c2=Color(c.r*.65,c.g*.65,c.b*.65,TEX)
  loft(h,I,[[Vector3(0,.96,.195),.110,.060,c],[Vector3(0,1.00,.205),.140,.082,c],[Vector3(0,1.20,.205),.146,.088,c],[Vector3(0,1.36,.190),.134,.074,c],[Vector3(0,1.42,.180),.100,.050,c2],[Vector3(0,1.44,.178),.05,.02,c2]],14,3.4,3)
  loft(h,I,[[Vector3(0,1.02,.292),.095,.018,c2],[Vector3(0,1.06,.298),.102,.030,c2],[Vector3(0,1.20,.294),.098,.024,c2]],10,3.6,3)
  for k in [-1,1]:
   var ps=[Vector3(k*.105,1.36,.135),Vector3(k*.115,1.452,.03),Vector3(k*.112,1.41,-.095),Vector3(k*.118,1.27,-.142),Vector3(k*.150,1.08,-.105),Vector3(k*.175,1.0,.06)]
   for i in 5:beam(h,I,ps[i],ps[i+1],.042,.012,c2,X)
 if o.has("bib"):
  bx(h,I,Vector3(0,1.17,-.134),Vector3(.22,.26,.014),pant,32)
  for k in [-1,1]:
   var ps=[Vector3(k*.09,1.29,-.139),Vector3(k*.10,1.42,-.09),Vector3(k*.09,1.452,.03),Vector3(k*.04,1.30,.135),Vector3(k*.03,1.0,.128)]
   for i in 4:beam(h,I,ps[i],ps[i+1],.034,.010,pant,X)
 out.append([g.mesh(),Z])
 # ноги
 for k in [-1,1]:
  h=g.part(H)
  var kn=Vector3(0,-.395,-.018)
  var an=Vector3(0,-.760,.012)
  var hp=Vector3(0,.0,.0)
  var lc=skin if o.has("skirt") else pant
  var w=.74 if o.has("skirt") else 1.
  seg(h,an,kn,[[-.02,.054*w,.060*w,Color(lc.r*.8,lc.g*.8,lc.b*.8,lc.a)],[.05,.060*w,.066*w,lc],[.12,.055*w,.062*w,lc],[.40,.062*w,.074*w,lc,.008],[.70,.066*w,.078*w,lc,.010],[1.,.062*w,.068*w,lc]],10,2.2,1)
  seg(h,kn,hp,[[-.04,.060*w,.066*w,lc],[.10,.066*w,.072*w,lc],[.45,.078*w,.088*w,lc],[.85,.090*w,.104*w,lc],[1.08,.080*w,.096*w,lc]],10,2.2,2)
  if o.has("band"):seg(h,an,kn,[[.42,.066,.080,band,.008],[.54,.069,.082,band,.009]],12,2.2,0)
  var so=Color(shoe.r*.5,shoe.g*.5,shoe.b*.5,SHOE)
  loft(h,I,[[Vector3(k*.006,-.839,-.050),.044,.132,so],[Vector3(k*.006,-.816,-.050),.047,.136,so],[Vector3(k*.006,-.814,-.050),.045,.132,shoe],[Vector3(k*.004,-.790,-.044),.044,.120,shoe],[Vector3(0,-.768,-.022),.042,.086,shoe],[Vector3(0,-.735,.008),.044,.056,shoe],[Vector3(0,-.700,.012),.046,.052,shoe]],14,2.5,1)
  out.append([g.mesh(),Vector3(k*.092,.839,0)])
 # руки
 for k in [-1,1]:
  h=g.part(H)
  var el=Vector3(.030*k,-.275,.020)
  var wr=Vector3(.036*k,-.505,-.070)
  var c=top
  if o.get("helmet","")!="" and k>0:wr=Vector3(-.02,-.20,-.215)
  if o.has("police") and k<0:wr=Vector3(.10,-.36,-.215)
  seg(h,el,Vector3(0,.0,0),[[-.05,.044,.046,c],[.10,.050,.052,c],[.45,.052,.058,c],[.78,.057,.064,c],[.93,.056,.063,c],[1.03,.047,.054,c],[1.11,.028,.034,c],[1.14,.010,.012,c]],10,2.1,3)
  seg(h,wr,el,[[-.03,.036,.034,dk],[.06,.038,.037,dk],[.08,.040,.039,c],[.5,.044,.046,c],[1.0,.046,.048,c],[1.08,.030,.032,c]],10,2.2,3)
  if o.has("band"):seg(h,wr,el,[[.45,.048,.050,band],[.68,.050,.052,band]],12,2.2,0)
  var gl=C("26292c",SHOE) if o.has("helmet") else skin
  var dr=(wr-el).normalized()
  var hb=wr+dr*.092
  # кисть: ладонь, согнутые пальцы, большой палец
  seg(h,hb,wr,[[-.06,.014,.036,gl],[.30,.017,.042,gl],[.75,.016,.036,gl],[1.1,.021,.026,gl]],10,2.6,3)
  for i in 4:
   var z=.027-.018*i
   var a0=hb+Vector3(0,0,-z).rotated(X,0.)
   var a1=a0+(dr*.036+Vector3(-k*.008,0,0))
   var a2=a1+(dr*.030+Vector3(-k*.020,0,-.004))
   tube(h,I,a1,a0,.0095,gl,5,.0100)
   tube(h,I,a2,a1,.0075,gl,5,.0092)
  tube(h,I,wr+dr*.085+Vector3(-k*.012,0,-.052),wr+dr*.030+Vector3(-k*.004,0,-.026),.0095,gl,6,.0125)
  if o.has("police") and k<0:
   # жезл с красным диском
   tube(h,I,hb-dr*.04+Vector3(-.03,-.10,0),hb+Vector3(.03,.10,-.02),.011,C("e8e8e2",SHOE),7)
   var f=Transform3D(Basis(X,PI*.5),hb+Vector3(.045,.19,-.03))
   lathe(h,f,U*-.008,[[.095,0.],[.095,.016]],C("e8e8e2",SHOE),16)
   for s in [1,-1]:lathe(h,Transform3D(Basis(X,PI*.5*s),hb+Vector3(.045,.19,-.03)),U*.0085,[[.072,0.],[.0,.002]],C("c0261e",SHOE),16)
  out.append([g.mesh(),Vector3(k*.198,1.362,.004)])
 return out
static func people(parent,pos,yaw,variant):
 var v=posmod(variant,FOLK.size())
 var key="who"+str(v)
 G.grab(lock)
 if not cache.has(key):
  if not ready:setup()
  var h=load("res://houses.gd").new()
  h.rng.seed=v
  cache[key]=[h.folk(FOLK[v]),h.marks]
 var c=cache[key]
 lock.unlock()
 var n=Node3D.new()
 parent.add_child(n)
 n.position=pos
 n.rotation=Vector3(0,yaw,0)
 var r=[]
 var i=0
 for m in c[0]:
  var q=MeshInstance3D.new()
  q.mesh=m[0]
  q.position=m[1]
  q.visibility_range_end=190.
  n.add_child(q)
  if i:
   var k=-1. if i%2 else 1.
   r.append([q,k if i<3 else -k])
  i+=1
 for k in c[1]:G.label(n,k[0],k[1],k[2],k[3],k[4])
 return r
