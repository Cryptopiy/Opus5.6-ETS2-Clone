extends Node3D
const G=preload("res://geo.gd")
const Screen=preload("res://display.gd")
const V0=Vector3.ZERO
const B=Vector3.BACK
const U=Vector3.UP
const X=Vector3.RIGHT
const EYE=Vector3(-.61,2.77,-3.695)
const HUB=Vector3(0.,-.369,-.497)
const BK="141618"
const RIM=.232
# тон верха, тон низа, отделка, потолок, обод руля
# значки клавиш руля отрезками: слева громкость, без звука, вперёд, тише, меню, назад; справа круиз, принять, дистанция, сброс, отмена, прибавить
const ICONS=[[[-1,0,1,0],[0,-1,0,1]],[[-1,-.35,-1,.35],[-1,.35,-.4,.35],[-.4,.35,.2,.9],[.2,.9,.2,-.9],[.2,-.9,-.4,-.35],[-.4,-.35,-1,-.35],[.7,.5,.7,-.5]],[[-.8,.8,0,0],[0,0,-.8,-.8],[.2,.8,1,0],[1,0,.2,-.8]],
 [[-1,0,1,0]],[[-.9,.6,.9,.6],[-.9,0,.9,0],[-.9,-.6,.9,-.6]],[[.8,.8,0,0],[0,0,.8,-.8],[-.2,.8,-1,0],[-1,0,-.2,-.8]],
 [[1,0,.62,.78],[.62,.78,-.22,.97],[-.22,.97,-.9,.43],[-.9,.43,-.9,-.43],[-.9,-.43,-.5,-.86],[1,0,.8,-.6],[-.1,-.1,.45,.4]],[[-.8,0,-.2,-.6],[-.2,-.6,.9,.7]],[[-1,-.7,-1,.7],[1,-.7,1,.7],[-.6,0,.6,0],[.25,.35,.6,0],[.25,-.35,.6,0]],
 [[-1,0,1,0],[-.5,.6,.5,.6]],[[-.7,-.7,.7,.7],[-.7,.7,.7,-.7]],[[-1,0,1,0],[0,-1,0,1]]]
const STYLE=[["1c1e21","34373a","9a9ea1","77766f","17181a"],["22262b","4a5056","b9c3c9","8b9094","1b1d20"],["2b211b","6b543f","b79a6c","a0927c","3a2719"]]
var wheel
var base
var sleeves=[]
var wrists=[]
var panels=[]
var mirrors=[]
var blades=[]
var visor
var mats=[]
var airbag
var palms=[]
var car
var type
var st
var water=0.
var tick=0
var wipe_pos=0.
var last_wipe=24.
var visible_cam=true
func setup(truck):
 car=truck
 type=car.type
 st=STYLE[type]
 position=EYE
 for k in [["c_soft",0,"grain_n",7.5],["c_hard",1,"grain_n",10.],["c_gloss",2,"grain_n",9.],["c_hide",3,"hide_n",5.5],["c_cloth",4,"weave_n",6.],["c_metal",5,"weave_n",3.],["c_rubber",6,"grain_n",12.],["c_paper",7,"grain_n",12.]]:
  G.mats[k[0]]=G.shader("interior",{"finish":k[1],"grain":load("res://data/"+k[2]+".png"),"scale":k[3]})
  mats.append(G.mats[k[0]])
 shell()
 dashboard()
 cluster()
 console()
 steering()
 if car.flags[3]:props()
 windshield()
 for k in [-1,1]:mirror(k)
 # наружная кабина не видна водителю, но отбрасывает тень в салон и видна в зеркалах
 for o in car.outer.find_children("*","GeometryInstance3D",true,false):o.layers=8
 for n in find_children("*","VisualInstance3D",true,false):
  if not n is Light3D:n.layers=2
  if n is GeometryInstance3D:n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
# ---- поверхности ----
static func skin(g,mat,rows,cols,closed=false,flip=false):
 # rows: ряды точек одинаковой длины; cols[i] или cols[i][j] цвет; нормали гладкие по сетке
 var h=g.part(mat)
 var k=h.pt.size()
 var m=rows.size()
 var n=rows[0].size()
 for i in m:
  for j in n:
   var a=rows[i][j-1] if j>0 else (rows[i][n-2] if closed else rows[i][0])
   var b=rows[i][j+1] if j<n-1 else (rows[i][1] if closed else rows[i][n-1])
   var c=rows[maxi(0,i-1)][j]
   var d=rows[mini(m-1,i+1)][j]
   var nn=(b-a).cross(d-c).normalized()
   if flip:nn=-nn
   var co=cols[i] if not cols[i] is Array else cols[i][j]
   h.v(rows[i][j],nn,Vector2(float(j)/(n-1),float(i)/(m-1)),G.color(co))
   if i and j:
    var l=k+i*n+j
    if flip:h.face(l-1,l,l-n,l-n-1)
    else:h.face(l-n-1,l-n,l,l-1)
static func rrect(w,h,r,seg=5):
 # скруглённый прямоугольник против часовой стрелки
 var o=[]
 r=min(r,min(w,h)*.499)
 for q in 4:
  var c=Vector2((w*.5-r)*[1,-1,-1,1][q],(h*.5-r)*[1,1,-1,-1][q])
  for i in seg+1:
   var a=PI*.5*(q+float(i)/seg)
   o.append(c+Vector2(cos(a),sin(a))*r)
 o.append(o[0])
 return o
static func pod(g,mat,xf,layers,col,cap=true):
 # layers: [ширина, высота, радиус, z] стопкой к водителю
 var rows=[]
 for l in layers:
  var row=[]
  for q in rrect(l[0],l[1],l[2]):row.append(xf*Vector3(q.x,q.y,l[3]))
  rows.append(row)
 var cols=[]
 for i in rows.size():cols.append(col)
 skin(g,mat,rows,cols,true)
 if cap:
  var h=g.part(mat)
  var last=rows[-1]
  var k=h.pt.size()
  var n=(xf.basis*B).normalized()
  var mid=V0
  for p in last:mid+=p/last.size()
  h.v(mid,n,Vector2(.5,.5),G.color(col))
  for p in last:h.v(p,n,Vector2(0,0),G.color(col))
  for i in range(1,last.size()):h.ix.append_array(PackedInt32Array([k,k+i+1,k+i]))
func viewport(size,two=true):
 var vp=SubViewport.new()
 vp.size=size
 vp.disable_3d=two
 vp.render_target_update_mode=SubViewport.UPDATE_ALWAYS
 if not two:
  vp.msaa_3d=Viewport.MSAA_2X
  vp.use_occlusion_culling=false
 add_child(vp)
 return vp
func screen(parent,p,size,mode):
 var vp=viewport(Vector2i(1200 if mode==0 else 720,420))
 var draw=Screen.new()
 draw.type=type
 draw.mode=mode
 vp.add_child(draw)
 panels.append(draw)
 var m=ShaderMaterial.new()
 m.shader=load("res://glasspanel.gdshader")
 m.set_shader_parameter("face",vp.get_texture())
 var quad=QuadMesh.new()
 quad.size=size
 quad.material=m
 G.put(parent,quad,p)
 mats.append(m)
func mirror(k):
 var side=G.group(self,Vector3(-.885 if k<0 else 2.105,.095,-1.03 if k<0 else -.966),Vector3(0,.60 if k<0 else -.95,0))
 if k>0:side.scale=Vector3.ONE*1.4
 var g=G.new()
 # корпус зеркала с выпуклой спинкой
 pod(g,"c_hard",Transform3D(Basis.IDENTITY,Vector3(0,-.03,0)),[[.05,.50,.02,-.155],[.16,.80,.07,-.142],[.25,.93,.08,-.10],[.292,.985,.075,-.04],[.300,.992,.07,.012],[.296,.988,.068,.022],[.284,.976,.06,.022],[.280,.970,.058,.008]],BK)
 for j in 2:
  var y=.115 if not j else -.352
  var h=.600 if not j else .255
  var vp=viewport(Vector2i(320,680 if not j else 290),false)
  var lens=Camera3D.new()
  vp.add_child(lens)
  lens.fov=48 if not j else 60
  lens.far=9000.
  lens.near=.09
  lens.cull_mask=13
  mirrors.append([vp,lens,k,j])
  var mat=ShaderMaterial.new()
  mat.shader=load("res://mirror.gdshader")
  mat.set_shader_parameter("view",vp.get_texture())
  mat.set_shader_parameter("size",Vector2(.262,h))
  var qm=QuadMesh.new()
  qm.size=Vector2(.262,h)
  qm.material=mat
  G.put(side,qm,Vector3(0,y,.016))
 pod(g,"c_rubber",Transform3D(Basis.IDENTITY,Vector3(0,-.204,0)),[[.272,.030,.006,.004],[.270,.026,.006,.019]],BK)
 g.done(side)
 for a in [-1,1]:
  var from=side.position+Vector3(k*-.02,a*.36,-.10)
  var to=Vector3(.61+k*1.18,a*.42+.02,-1.12)
  g.tube(from,from.lerp(to,.55)+U*a*.03,.021,BK,"c_hard",12)
  g.tube(from.lerp(to,.55)+U*a*.03,to,.021,BK,"c_hard",12)
 g.done(self)
func shell():
 var g=G.new()
 var roof=st[3]
 # потолок и полка над стеклом
 var rows=[]
 var cols=[]
 for i in 13:
  var x=-.60+i*.2017
  var e=smoothstep(.8,1.,abs(x-.61)/1.21)
  var row=[]
  for q in [[-1.18,.735],[-1.14,.640],[-1.105,.480],[-1.065,.420],[-1.01,.402],[-.92,.415],[-.74,.500],[-.60,.575],[-.45,.630],[-.1,.655],[.5,.660],[1.0,.655]]:row.append(Vector3(x,q[1]-e*.07,q[0]))
  rows.append(row)
  var cc=[]
  for j in 12:cc.append(BK if j<2 else (Color(st[0]).lightened(.06) if j<6 else roof))
  cols.append(cc)
 skin(g,"c_cloth",rows,cols,false,true)
 # козырьки, консоль над головой
 for k in [-1,1]:
  var m=Vector3(.61+.56*k,.432,-.905)
  pod(g,"c_soft",Transform3D(Basis.from_euler(Vector3(1.30,0,0)),m),[[.94,.20,.05,-.012],[.98,.235,.05,-.004],[.98,.235,.05,.006],[.95,.21,.05,.014]],Color(roof).darkened(.22))
  g.tube(m+Vector3(-.45,.012,-.10),m+Vector3(.45,.012,-.10),.006,BK,"c_metal",8)
  for j in [-1,1]:pod(g,"c_hard",Transform3D(Basis.IDENTITY,m+Vector3(j*.42,-.002,-.098)),[[.05,.03,.01,0.],[.044,.026,.01,.02]],BK)
 pod(g,"c_hard",Transform3D(Basis.from_euler(Vector3(.52,0,0)),Vector3(.61,.512,-.70)),[[.62,.15,.03,-.01],[.60,.13,.03,.014],[.56,.10,.02,.016],[.55,.09,.02,-.02]],Color(st[0]))
 for k in 3:pod(g,"c_gloss",Transform3D(Basis.from_euler(Vector3(.52,0,0)),Vector3(.44+k*.17,.511,-.703)),[[.14,.055,.008,.002],[.136,.05,.008,.012]],BK)
 # стойки: лофт скруглённого сечения вдоль наклонной оси
 for k in [-1,1]:
  var x=.61+k*1.165
  var line=[Vector3(x-k*.012,-.62,-1.10),Vector3(x-k*.012,-.36,-1.145),Vector3(x-k*.016,-.05,-1.135),Vector3(x-k*.024,.28,-1.105),Vector3(x-k*.040,.50,-1.07),Vector3(x-k*.075,.62,-1.02)]
  rows=[]
  cols=[]
  for i in line.size():
   var row=[]
   var w=[.080,.074,.062,.060,.070,.10][i]
   for q in rrect(w*2.,w*2.5,w*.62,5):row.append(line[i]+Vector3(q.x,0,q.y))
   rows.append(row)
   cols.append(Color(st[0]).lightened(.03) if i<5 else Color(roof))
  skin(g,"c_soft",rows,cols,true,true)
  # поручень на стойке
  var p=Vector3(x-k*.105,-.215,-1.03)
  var last=p
  for i in 15:
   var f=(i+1)/15.
   var o=p+Vector3(-k*.045*pow(sin(PI*min(f,.999)),.45),.40*f,.012*sin(PI*f)-.035*f)
   g.tube(last,o,.0145,BK,"c_rubber",12)
   g.ball(o,Vector3(.0145,.0145,.0145),BK,"c_rubber",V0,6)
   last=o
  for f in [0.,.40]:pod(g,"c_hard",Transform3D(Basis.IDENTITY,p+Vector3(k*.01,f,-.035*f*2.5-.006)),[[.05,.06,.02,-.02],[.036,.048,.016,.012]],BK)
  # дверь: подоконник, вставка, подлокотник
  rows=[]
  cols=[]
  for i in 12:
   var z=-1.13+i*.135
   var row=[]
   var dip=.045*smoothstep(-.35,.3,z)
   for q in [[.018,-.262],[-.012,-.238],[-.055,-.240],[-.092,-.262],[-.106,-.300],[-.098,-.350],[-.088,-.385],[-.120,-.430],[-.146,-.462],[-.150,-.500],[-.120,-.560],[-.070,-.700],[-.075,-.90],[-.09,-1.1]]:row.append(Vector3(x+k*q[0],q[1]-dip*float(q[1]>-.4),z))
   rows.append(row)
   var cc=[]
   for j in 14:cc.append(Color(st[0]) if j<6 else (Color(st[1]) if j<10 else Color(st[0]).lightened(.05)))
   cols.append(cc)
  skin(g,"c_soft",rows,cols,false,k<0)
  for i in 11:
   var z=-1.10+i*.135
   g.tube(Vector3(x-k*.093,-.372-.045*smoothstep(-.35,.3,z),z),Vector3(x-k*.093,-.372-.045*smoothstep(-.35,.3,z+.135),z+.135),.0045,st[2],"c_metal",8)
  # уплотнители бокового окна
  g.b(Vector3(x+k*.012,.470,-.40),Vector3(.05,.05,1.5),BK,"c_rubber",V0,.015)
  g.b(Vector3(x+k*.010,.115,.335),Vector3(.075,.80,.07),st[0],"c_soft",V0,.02)
  g.b(Vector3(x+k*.02,-.222,-.40),Vector3(.022,.03,1.5),BK,"c_rubber",V0,.008)
  if k<0:
   # клавиши стёкол и ручка настройки зеркал
   var o=Transform3D(Basis.from_euler(Vector3(-PI*.5,0,0)),Vector3(x+.060,-.243,-.66))
   pod(g,"c_gloss",o,[[.066,.215,.018,0.],[.062,.21,.018,.008],[.056,.205,.016,.009]],BK)
   for j in 4:pod(g,"c_hard",o*Transform3D(Basis.IDENTITY,Vector3(-.013+.026*(j%2),-.010-.036*(j/2),.009)),[[.022,.030,.005,0.],[.019,.026,.005,.007]],"26282b")
   g.cyl(Vector3(x+.060,-.226,-.735),.016,.022,"26282b","c_hard",U,24,.014)
   for j in 3:g.b(o*Vector3(-.02+j*.02,-.085,.0095),Vector3(.008,.001,.002),"d8d8d2","lit")
 # пол, задняя стена, пассажирское кресло
 g.b(Vector3(.61,-1.08,-.086),Vector3(2.42,.17,2.4),"15171a","c_rubber")
 g.b(Vector3(.61,-.217,.88),Vector3(2.5,1.75,.12),roof,"c_cloth")
 for part in [[Vector3(1.228,-.25,.42),Vector3(.52,.80,.17),-.13],[Vector3(1.228,-.70,.14),Vector3(.55,.17,.62),0.],[Vector3(1.228,.235,.46),Vector3(.30,.24,.13),-.1]]:
  g.b(part[0],part[1],Color(st[1]).darkened(.35),"c_cloth",Vector3(part[2],0,0),.07)
  for k in [-1,1]:g.b(part[0]+Vector3(k*(part[1].x*.5-.05),0,-.02),Vector3(.10,part[1].y*.96,part[1].z*1.05),st[0],"c_hide",Vector3(part[2],0,0),.045)
 g.done(self)
func profile(x):
 # сечение панели на поперечной координате x: от лобового стекла к коленям
 var b=smoothstep(.400,.315,abs(x))
 var c=smoothstep(.46,.60,x)*(1.-smoothstep(.78,.93,x))
 var p=smoothstep(.90,1.05,x)
 var ends=smoothstep(1.,.86,abs(x-.61)/1.2)
 var o=[Vector2(-1.245,-.402),Vector2(-1.13,-.366),Vector2(-1.00,-.334),Vector2(-.90,-.318+.030*b),Vector2(-.82,-.306+.086*b),Vector2(-.745,-.300+.106*b),
  Vector2(-.690+.040*b+.03*c,-.302+.105*b-.006*c),Vector2(-.655+.045*b+.045*c-.02*p,-.311+.097*b-.012*c),Vector2(-.640+.043*b+.052*c-.02*p,-.327+.088*b-.016*c),Vector2(-.637+.036*b+.050*c-.02*p,-.343+.083*b-.016*c),
  Vector2(-.652-.055*b+.046*c-.01*p,-.360+.060*b),Vector2(-.652-.062*b+.040*c,-.395+.002*b),Vector2(-.644-.050*b+.036*c+.02*p,-.440-.02*b),Vector2(-.636+.034*b+.034*c+.02*p,-.470-.022*b),
  Vector2(-.640+.034*b+.030*c+.01*p,-.505-.010*b),Vector2(-.668+.02*b+.03*c,-.590),Vector2(-.715+.03*c,-.700),Vector2(-.80,-.86),Vector2(-.84,-1.0)]
 for i in o.size():o[i]=Vector2(o[i].x,o[i].y-(1.-ends)*.018)
 return o
func dashboard():
 var g=G.new()
 var xs=[]
 for i in 74:xs.append(-.585+i*2.39/73.)
 for part in [["c_soft",0,10],["c_hard",9,14],["c_soft",13,19]]:
  var rows=[]
  var cols=[]
  for x in xs:
   var o=profile(x)
   var row=[]
   var cc=[]
   for j in range(part[1],part[2]):
    row.append(Vector3(x,o[j].y,o[j].x))
    cc.append(Color(st[0]) if j<13 else (Color(st[1]) if j<15 else Color(st[1]).darkened(.25)))
   rows.append(row)
   cols.append(cc)
  skin(g,part[0],rows,cols)
 # строчка по козырьку и вставка перед пассажиром
 for i in 73:
  var a=profile(xs[i])
  var b=profile(xs[i+1])
  if abs(xs[i])<.33:
   for j in 3:
    var f=(j+.2)/3.
    var h=(j+.75)/3.
    var u=Vector3(lerp(xs[i],xs[i+1],f),lerp(a[6].y,b[6].y,f)+.0016,lerp(a[6].x,b[6].x,f)-.012)
    var v=Vector3(lerp(xs[i],xs[i+1],h),lerp(a[6].y,b[6].y,h)+.0016,lerp(a[6].x,b[6].x,h)-.012)
    g.tube(u,v,.0011,"8a7a63" if type!=1 else "7f97a6","c_hide",5)
 for part in [[.905,1.60,0.,.022]]:
  var rows=[]
  var cols=[]
  for i in 24:
   var x=lerp(part[0],part[1],i/23.)
   var o=profile(x)
   var row=[]
   for q in [[.026,.001],[.024,.007],[.018,.010],[-.010,.010],[-.016,.007],[-.018,.001]]:row.append(Vector3(x,o[12].y+q[0]+.004,o[12].x+q[1]+.002))
   rows.append(row)
   cols.append(st[2])
  skin(g,"c_metal" if type!=2 else "c_gloss",rows,cols)
 # щели обдува стекла
 for k in 2:
  pod(g,"c_rubber",Transform3D(Basis.from_euler(Vector3(-PI*.5+.29,0,0)),Vector3(.02+k*1.16,-.347,-1.055)),[[.78,.052,.02,-.006],[.77,.046,.02,.003],[.75,.03,.015,.003],[.745,.026,.012,-.012]],BK)
  for i in 30:g.b(Vector3(-.345+k*1.16+i*.0252,-.348,-1.055),Vector3(.004,.006,.036),"232528","c_hard",Vector3(-.29,0,0))
 # перчаточный ящик, лоток
 g.b(Vector3(1.36,-.60,-.648),Vector3(.62,.17,.02),Color(st[1]).darkened(.12),"c_hard",Vector3(-.28,0,0),.009)
 g.b(Vector3(1.36,-.535,-.628),Vector3(.12,.018,.012),BK,"c_gloss",Vector3(-.2,0,0),.005)
 var tray=Transform3D(Basis.from_euler(Vector3(-PI*.5+.05,0,0)),Vector3(1.30,-.303,-.86))
 pod(g,"c_rubber",tray,[[.70,.24,.04,-.004],[.69,.232,.04,.012],[.672,.215,.035,.013],[.665,.208,.03,.002]],"191b1d")
 vent(g,Transform3D(Basis.from_euler(Vector3(-.10,.10,0)),Vector3(-.455,-.385,-.627)),.085,.125)
 vent(g,Transform3D(Basis.from_euler(Vector3(-.06,-.10,0)),Vector3(1.665,-.385,-.625)),.12,.085)
 vent(g,Transform3D(Basis.from_euler(Vector3(-.06,0,0)),Vector3(.985,-.392,-.612)),.12,.085)
 # поворотный выключатель света
 var q=Vector3(-.455,-.505,-.600)
 g.cyl(q,.026,.012,BK,"c_gloss",B,36)
 g.cyl(q+B*.012,.021,.018,"2a2c2f","c_hard",B,36,.019)
 g.b(q+B*.024,Vector3(.006,.036,.012),"2a2c2f","c_hard",V0,.003)
 g.b(q+Vector3(0,.014,.031),Vector3(.0016,.007,.001),"f2efe6","lit")
 g.done(self)
func vent(g,xf,w,h):
 pod(g,"c_metal" if type==2 else "c_gloss",xf,[[w*1.18,h*1.14,.018,-.01],[w*1.16,h*1.12,.018,.007],[w*1.10,h*1.07,.015,.010],[w*1.04,h*1.02,.012,.006],[w*1.0,h*.98,.011,-.03]],st[2] if type==2 else BK)
 var n=int(h/.0165)
 for i in n:
  var y=(i-(n-1)*.5)*h/n*.94
  g.b(xf*Vector3(0,y,-.002),Vector3(w*.97,.0032,.020),"26282b","c_hard",xf.basis*Basis(X,.42),.0012)
 for i in 5:g.b(xf*Vector3((i-2)*w*.21,0,-.018),Vector3(.0025,h*.94,.016),"1a1c1e","c_hard",xf.basis*Basis(U,.2))
 pod(g,"c_hard",xf*Transform3D(Basis.IDENTITY,Vector3(w*.10,0,.006)),[[.014,.020,.004,0.],[.011,.016,.004,.008]],st[2])
func cluster():
 var g=G.new()
 var xf=Transform3D(Basis.from_euler(Vector3(-.23,0,0)),Vector3(0,-.350,-.664))
 # глубокая ниша: внешняя рамка, скос, стекло
 pod(g,"c_soft",xf,[[.660,.230,.085,-.02],[.652,.224,.085,.030],[.630,.208,.080,.034],[.600,.186,.072,.022],[.560,.170,.062,-.004],[.545,.166,.058,-.018]],st[0])
 pod(g,"c_metal",xf,[[.566,.178,.066,-.001],[.562,.174,.065,.003],[.556,.170,.063,.001]],st[2],false)
 g.done(self)
 var n=G.group(self,V0)
 n.transform=xf
 screen(n,Vector3(0,.0,-.008),Vector2(.470,.1645),0)
 # подрулевые рычаги
 for k in [-1,1]:
  var a=HUB+Vector3(k*.045,-.005,-.115)
  var b=HUB+Vector3(k*.205,.030,-.085)
  g.tube(a,b,.0075,BK,"c_hard",12)
  pod(g,"c_hard",Transform3D(Basis(U,k*PI*.5),b),[[.020,.018,.008,-.02],[.026,.022,.010,0.],[.026,.022,.010,.040],[.018,.016,.007,.052]],BK)
  for j in 3:g.b(b+Vector3(k*(.004+j*.014),.0115,.0),Vector3(.006,.0008,.003),"c9c9c4","lit")
 pod(g,"c_hard",Transform3D(Basis.from_euler(Vector3(-.421,0,0)),HUB),[[.115,.105,.03,-.19],[.125,.115,.035,-.11],[.112,.10,.04,-.05],[.09,.085,.04,-.03]],BK)
 g.done(self)
func key(g,xf,p,w,h,lit,c="23262a"):
 pod(g,"c_hard",xf*Transform3D(Basis.IDENTITY,p),[[w,h,.004,-.002],[w*.97,h*.95,.004,.004],[w*.86,h*.82,.003,.0055]],c)
 var ink="e9e4d8" if type!=1 else "bfe2f5"
 if lit:g.b(xf*(p+Vector3(0,h*.12,.0062)),Vector3(w*.34,h*.10,.0006),ink,"lit",xf.basis)
 g.b(xf*(p+Vector3(0,-h*.16,.0062)),Vector3(w*.16,h*.16,.0006),ink,"lit",xf.basis)
func console():
 var g=G.new()
 var turn=Vector3(-.17,-.34,0.)
 var xf=Transform3D(Basis.from_euler(turn),Vector3(.568,-.505,-.566))
 # тело консоли
 pod(g,"c_soft",xf,[[.50,.560,.06,-.17],[.485,.545,.055,-.03],[.470,.525,.050,.012],[.448,.505,.042,.024]],st[0])
 # рамка мультимедиа
 var m=xf*Transform3D(Basis.IDENTITY,Vector3(0.,.138,.024))
 pod(g,"c_metal",m,[[.424,.222,.022,-.004],[.422,.220,.022,.004],[.416,.214,.020,.006]],st[2],false)
 pod(g,"c_gloss",m,[[.416,.214,.020,.0],[.414,.212,.020,.009],[.406,.204,.017,.012]],BK)
 var n=G.group(self,V0)
 n.transform=m
 screen(n,Vector3(0,.006,.0128),Vector2(.276,.161),1)
 var ax=xf.basis*B
 for k in [-1,1]:
  for j in 4:key(g,m,Vector3(k*.172,.062-j*.030,.012),.048,.024,true,"17191b")
  var o=m*Vector3(k*.172,-.070,.012)
  g.cyl(o+ax*.004,.0205,.008,st[2],"c_metal",ax,36)
  g.cyl(o+ax*.014,.0175,.018,"1b1d1f","c_rubber",ax,30,.0165)
  g.cyl(o+ax*.0235,.0145,.002,"2a2c2f","c_gloss",ax,30)
  # климат
  o=xf*Vector3(k*.158,-.026,.024)
  g.ring(o+ax*.003,.030,.0025,st[2],"c_metal",ax,44,8)
  g.cyl(o+ax*.010,.026,.020,"1b1d1f","c_rubber",ax,36,.0245)
  g.cyl(o+ax*.0205,.022,.002,"2a2c2f","c_gloss",ax,36)
  g.b(o+ax*.0218+xf.basis*Vector3(k*.006,.015,0),Vector3(.0018,.008,.0008),"f2c98a","lit",xf.basis)
  for i in 9:
   var a=PI*(.5+(i-4)*.17)
   g.b(o+ax*.0012+xf.basis*Vector3(cos(a),sin(a),0)*.037,Vector3(.0022,.0022,.0006),Color("5f8fd0").lerp(Color("d0523a"),i/8.),"lit",xf.basis)
 pod(g,"c_gloss",xf*Transform3D(Basis.IDENTITY,Vector3(0,-.012,.024)),[[.20,.034,.006,-.002],[.198,.032,.006,.004],[.194,.028,.005,.0045]],BK)
 G.label(self,"A/C   21.5°      19.0°",xf*Vector3(0,-.012,.0295),.0082,turn,"e2a45c" if type!=1 else "9fd4ee",true)
 for i in 5:key(g,xf,Vector3((i-2)*.040,-.050,.024),.036,.026,i%2==0)
 for j in 2:
  for i in 8:key(g,xf,Vector3((i-3.5)*.050,-.108-j*.040,.024),.045,.034,(i+j)%3==0,"8e1f1a" if j==0 and i==3 else "23262a")
 # селектор и стояночный тормоз
 var q=Vector3(.318,-.470,-.590)
 pod(g,"c_gloss",Transform3D(Basis.from_euler(Vector3(-.12,-.1,0)),q),[[.075,.145,.016,-.02],[.073,.143,.016,.008],[.066,.136,.013,.010]],BK)
 g.tube(q+Vector3(0,.02,.006),q+Vector3(.0,.052,.046),.0085,BK,"c_rubber",12)
 pod(g,"c_hard",Transform3D(Basis.from_euler(Vector3(-.75,0,0)),q+Vector3(0,.052,.046)),[[.024,.018,.008,-.012],[.034,.024,.011,.0],[.036,.026,.012,.022],[.026,.018,.008,.032]],"1c1d1f")
 g.cyl(q+Vector3(0,-.042,.014),.018,.02,"2a2c2f","c_hard",B,30,.016)
 g.ring(q+Vector3(0,-.042,.011),.0205,.0016,st[2],"c_metal",B,36,6)
 g.b(Vector3(.70,-.80,-.40),Vector3(.52,.10,.55),st[0],"c_hard",Vector3(.12,0,0),.04)
 g.done(self)
func steering():
 base=G.group(self,HUB,Vector3(-.421,0.,0.))
 wheel=G.group(base)
 var g=G.new()
 # обод: овальное сечение, утолщения под пальцы
 var rows=[]
 var cols=[]
 for i in 121:
  var a=TAU*i/120.
  var d=Vector3(cos(a),sin(a),0)
  var grip=.0022*smoothstep(.55,.95,abs(cos(a)))+.0006*sin(a*2.)
  var row=[]
  for j in 21:
   var b=TAU*j/20.
   row.append(d*(RIM+cos(b)*(.0158+grip))+B*sin(b)*(.0182+grip))
  rows.append(row)
  cols.append(st[4])
 skin(g,"c_hide",rows,cols,true,true)
 # шов по внутренней стороне обода
 for i in 132:
  var a=TAU*i/132.
  var d=Vector3(cos(a),sin(a),0)
  var e=Vector3(-sin(a),cos(a),0)
  var p=d*(RIM-.0135)+B*.0118
  g.tube(p-e*.0036-d*.0008,p+e*.0036+d*.0008,.0009,"8f7d62" if type!=1 else "71828d","c_hide",5)
 # спицы: лофт от ступицы к ободу
 for k in [-1,1]:
  for low in 2:
   var from=Vector3(k*.070,.0,.004) if low==0 else Vector3(k*.040,-.075,.004)
   var to=Vector3(k*(RIM-.012),.016,.0) if low==0 else Vector3(k*.112,-.199,-.0)
   var dir=(to-from).normalized()
   var nx=dir.cross(B)
   rows=[]
   cols=[]
   for i in 7:
    var f=i/6.
    var w=lerp(.070,.046,f) if low==0 else lerp(.052,.028,f)
    w+=.010*pow(f,6.)
    var row=[]
    for q in rrect(w,.026,.010,4):row.append(from.lerp(to,f)+nx*q.x+B*(q.y+.010*sin(PI*f)))
    rows.append(row)
    cols.append(BK if low==0 else Color(st[2]).darkened(.42))
   skin(g,"c_hard" if low==0 else "c_metal",rows,cols,true,true)
  # блок клавиш на спице
  var o=Transform3D(Basis(B,k*.07),Vector3(k*.142,.008,.0245))
  pod(g,"c_metal",o,[[.106,.062,.020,-.010],[.104,.060,.020,.0],[.100,.056,.018,.002]],st[2],false)
  pod(g,"c_gloss",o,[[.100,.056,.018,-.004],[.098,.054,.018,.004],[.094,.050,.016,.005]],"111315")
  var i=0
  for q in [[-.026,.011],[.0,.011],[.026,.011],[-.026,-.012],[.0,-.012],[.026,-.012]]:
   pod(g,"c_hard",o*Transform3D(Basis.IDENTITY,Vector3(q[0],q[1],.005)),[[.023,.019,.005,0.],[.021,.017,.005,.003]],"24272a")
   for l in ICONS[(0 if k<0 else 6)+i]:
    var u=Vector2(l[0],l[1])*.0043
    var v=Vector2(l[2],l[3])*.0043
    var c=(u+v)*.5
    g.b(o*Vector3(q[0]+c.x,q[1]+c.y,.0084),Vector3(u.distance_to(v)+.0007,.0008,.0004),"cfcabd" if type!=1 else "bfe2f5","lit",o.basis*Basis(B,(v-u).angle()))
   i+=1
 # подушка: гладкий купол
 rows=[]
 cols=[]
 var round=[.046,.030,.075][type]
 for i in 15:
  var f=i/14.
  var row=[]
  var s=pow(1.-f,.42)
  for q in rrect(max(.0005,.176*s),max(.0005,.150*s),max(.0002,round*s),8):row.append(Vector3(q.x*(1.-.10*smoothstep(0.,-.08,q.y)),q.y-.014,-.012+.062*pow(f,.55)))
  rows.append(row)
  cols.append(Color(st[0]).lightened(.02))
 skin(g,"c_soft",rows,cols,true)
 pod(g,"c_metal",Transform3D(Basis.IDENTITY,Vector3(0,-.014,0)),[[.186,.160,round+.004,-.020],[.186,.160,round+.004,.006],[.178,.152,round,.010]],Color(st[2]).darkened(.15),false)
 # эмблема
 g.ring(Vector3(0,-.010,.0512),.0135,.0011,st[2],"c_metal",B,40,8)
 for k in [-1,1]:g.beam(Vector3(k*.0095,-.004,.0512),Vector3(0,-.0205,.0512),.0022,st[2],"c_metal",.0012)
 G.label(wheel,["FALK","VARDE","LYRA"][type],Vector3(0,-.040,.0495),.0105,V0,Color(st[2]).lightened(.1))
 g.done(wheel)
 # подушка безопасности, раскрывается при ударе
 var r2=[]
 var c2=[]
 for i in 12:
  var f=i/11.
  var row=[]
  for j in 41:
   var a=TAU*j/40.
   var q=sin(PI*pow(f,.8)*.5+.0)
   var rr=.30*cos(PI*.5*f)*(1.+.035*sin(a*8.)*f)
   row.append(Vector3(cos(a)*rr,sin(a)*rr,.03+.19*q))
  r2.append(row)
  c2.append("d9d7d0")
 skin(g,"c_cloth",r2,c2,true)
 airbag=g.done(base,Vector3(0,-.01,.02))
 if G.mats.has("wreck_bag"):
  airbag.material_override=G.mats.wreck_bag
  airbag.set_instance_shader_parameter("ride",1.)
  mats.append(G.mats.wreck_bag)
 airbag.hide()
 hands()
func hands():
 var sk_mat=G.shader("skin",{"albedo":load("res://data/hand.png"),"relief":load("res://data/hand_n.png")})
 mats.append(sk_mat)
 for k in [-1,1]:
  var n=load("res://data/hand_%s.gltf"%("l" if k<0 else "r")).instantiate()
  var sk=n.find_children("*","Skeleton3D",true,false)[0]
  var m=n.find_children("*","MeshInstance3D",true,false)[0]
  m.material_override=sk_mat
  var tag="_L" if k<0 else "_R"
  # угол на ободе, наклон кисти
  var at=PI-.20 if k<0 else .20
  var rim=Vector3(cos(at),sin(at),0)*RIM
  var rot=Basis(B,(at-PI) if k<0 else at)*Basis(X,.30)*Basis(U,k*.12)
  wheel.add_child(n)
  palms.append(n)
  n.transform=Transform3D(rot.scaled(Vector3.ONE*1.03),rim-rot*Vector3(-k*.017,.004,-.089)*1.03)
  var i=0
  for f in ["Index","Middle","Ring","Little"]:
   bend(sk,f+"_Proximal"+tag,U,k*[.86,.98,1.04,1.06][i])
   bend(sk,f+"_Intermediate"+tag,U,k*[1.18,1.26,1.28,1.22][i])
   bend(sk,f+"_Distal"+tag,U,k*[.62,.66,.70,.72][i])
   i+=1
  bend(sk,"Thumb_Metacarpal"+tag,X,.22)
  bend(sk,"Thumb_Proximal"+tag,(U*.8+B*.6).normalized(),k*.22)
  bend(sk,"Thumb_Distal"+tag,(U*.8+B*.6).normalized(),k*.35)
  var w=G.group(wheel)
  w.position=n.transform*Vector3(0,-.004,.034)
  wrists.append([w,k])
  # рукав: ткань со складками от манжеты к локтю, вдоль +Z
  var g=G.new()
  var rows=[]
  var cols=[]
  var cloth=["2a3038","3b3f38","30343f"][type]
  for q in 46:
   var f=q/45.
   var row=[]
   for j in 33:
    var a=TAU*j/32.
    var r=lerp(.040,.062,smoothstep(0.,.9,f))
    r+=.0042*sin(f*58.+1.7*sin(a+f*3.)+.8*cos(a*2.))*smoothstep(.12,.30,f)*(1.-.55*f)
    r+=.0030*sin(a*3.+f*17.)*smoothstep(.1,.4,f)
    if f<.13:r+=.0035+.0008*sin(a*44.)
    if f<.012:r-=.004
    row.append(Vector3(cos(a)*r*1.06,sin(a)*r*.96,f*.52))
   rows.append(row)
   cols.append(Color(cloth).darkened(.12 if f<.13 else 0.))
  skin(g,"c_cloth",rows,cols,true)
  var s=G.group(self)
  g.done(s)
  sleeves.append([s,k])
func bend(sk,name,axis,angle):
 var i=sk.find_bone(name)
 if i<0:return
 var gr=sk.get_bone_global_rest(i).basis.orthonormalized()
 var lo=sk.get_bone_rest(i).basis.orthonormalized()
 sk.set_bone_pose_rotation(i,(lo*gr.inverse()*Basis(axis,angle)*gr).get_rotation_quaternion())
func props():
 var g=G.new()
 # рация с витым шнуром на панели
 var turn=Vector3(-.03,-.16,0)
 var xf=Transform3D(Basis.from_euler(turn),Vector3(.735,-.262,-.930))
 pod(g,"c_hard",xf,[[.196,.056,.007,-.085],[.200,.060,.008,-.07],[.200,.060,.008,.070],[.196,.056,.007,.076]],BK)
 pod(g,"c_gloss",xf,[[.188,.050,.005,.075],[.186,.048,.005,.079]],BK)
 g.b(xf*Vector3(-.012,.005,.0795),Vector3(.082,.024,.001),"5a2c08","lit",xf.basis)
 G.label(self,"19  FM  27.185",xf*Vector3(-.012,.004,.0806),.0085,turn,"ffb347",true)
 for q in [[-.076,.013],[.052,.009],[.080,.015]]:
  var o=xf*Vector3(q[0],-.004,.080)
  g.cyl(o,q[1],.022,"232528","c_rubber",xf.basis*B,24,q[1]*.9)
  g.cyl(o+xf.basis*B*.0115,q[1]*.8,.001,st[2],"c_metal",xf.basis*B,24)
 var a=xf*Vector3(-.076,-.018,.085)
 var last=a
 for i in 170:
  var f=i/169.
  var o=a.lerp(Vector3(.50,-.300,-.76),f)-U*.030*sin(PI*f)+Vector3(cos(f*TAU*26.)*.0065,sin(f*TAU*26.)*.0065,sin(f*TAU*26.)*.003)
  if i:g.tube(last,o,.0023,"17181a","c_rubber",5)
  last=o
 pod(g,"c_hard",Transform3D(Basis.from_euler(Vector3(-1.2,.5,0)),Vector3(.495,-.280,-.775)),[[.050,.074,.014,-.012],[.058,.082,.016,0.],[.056,.080,.016,.014],[.044,.066,.012,.020]],BK)
 # прибор у стекла
 pod(g,"c_hard",Transform3D(Basis.from_euler(Vector3(.10,0,0)),Vector3(.905,-.235,-1.13)),[[.070,.150,.03,-.022],[.088,.170,.036,-.010],[.088,.170,.036,.008],[.070,.150,.03,.018]],"1a1b1d")
 # телефон в держателе
 turn=Vector3(-.14,-.20,.02)
 xf=Transform3D(Basis.from_euler(turn),Vector3(.385,-.190,-.900))
 pod(g,"c_hard",xf,[[.066,.140,.011,-.005],[.074,.150,.013,-.003],[.074,.150,.013,.003],[.071,.147,.012,.0045]],"202225")
 pod(g,"c_gloss",xf,[[.069,.145,.011,.0045],[.068,.144,.011,.0052]],"0c0e12")
 G.label(self,"07:42",xf*Vector3(0,.030,.0058),.0170,turn,"d9dde0",true)
 G.label(self,"Mo, 21. Dezember",xf*Vector3(0,.010,.0058),.0052,turn,"b9bfc6",true)
 for k in [-1,1]:g.b(xf*Vector3(k*.040,-.02,0),Vector3(.008,.05,.020),BK,"c_rubber",xf.basis,.003)
 g.tube(xf*Vector3(0,-.03,-.006),Vector3(.385,-.285,-.94),.009,BK,"c_hard",10)
 g.cyl(Vector3(.385,-.290,-.945),.032,.012,BK,"c_rubber",U,30,.028)
 # планшет с накладной и очки в лотке
 var t=Transform3D(Basis(U,.18)*Basis(X,.05),Vector3(1.19,-.293,-.86))
 g.b(t*V0,Vector3(.235,.004,.170),"27405c","c_hard",t.basis,.0015)
 for i in 4:g.b(t*Vector3(.002*i,.003+.0008*i,.001*i),Vector3(.212,.0006,.150),"dcd9cf","c_paper",t.basis*Basis(U,.01*i))
 for i in 13:g.b(t*Vector3(-.02+.02*float(i%4==0),.0062,-.060+i*.0098),Vector3(.13+.04*sin(i*2.7),.0002,.0011),"6a6a66","c_paper",t.basis)
 g.b(t*Vector3(0,.008,-.078),Vector3(.10,.008,.014),st[2],"c_metal",t.basis,.003)
 t=Transform3D(Basis(U,-.35),Vector3(1.50,-.284,-.845))
 for k in [-1,1]:
  pod(g,"c_gloss",t*Transform3D(Basis.from_euler(Vector3(-1.2,k*.12,0)),Vector3(k*.036,.0,0)),[[.056,.044,.02,-.002],[.060,.048,.021,.0],[.056,.044,.02,.002]],"2a1d12")
  g.tube(t*Vector3(k*.066,.004,-.004),t*Vector3(k*.060,-.006,-.125),.0022,"2a1d12","c_gloss",6)
 g.tube(t*Vector3(-.010,.006,0),t*Vector3(.010,.006,0),.002,"2a1d12","c_gloss",6)
 # бумажный стакан в подстаканнике
 var p=Vector3(.862,-.330,-.690)
 g.cyl(p-U*.022,.045,.012,BK,"c_rubber",U,36,.047)
 g.ring(p-U*.012,.0475,.004,"222427","c_hard",U,44,8)
 var rows=[]
 var cols=[]
 for i in 12:
  var y=[-.02,.0,.028,.0282,.074,.0742,.098,.1005,.102,.108,.110,.110][i]
  var r=[.0300,.0315,.0338,.0352,.0385,.0372,.0390,.0412,.0412,.0402,.0375,.0004][i]
  var row=[]
  for j in 33:row.append(p+Vector3(cos(TAU*j/32.)*r,y,sin(TAU*j/32.)*r))
  rows.append(row)
  cols.append("e6e2d8" if i<3 or i==5 or i==6 else ("8a6340" if i<5 else "1c1c1d"))
 skin(g,"c_paper",rows,cols,true,true)
 # наклейка на стекле и карта на торпедо
 g.b(Vector3(1.62,-.285,-1.175),Vector3(.075,.075,.001),"3f7d4a","c_paper",Vector3(.09,0,0))
 g.b(Vector3(1.62,-.285,-1.1742),Vector3(.050,.030,.001),"e6e4d8","c_paper",Vector3(.09,0,0))
 var mp=Transform3D(Basis(U,.35),Vector3(1.02,-.300,-.93))
 g.b(mp*V0,Vector3(.12,.005,.17),"c9cfb8","c_paper",mp.basis)
 g.b(mp*Vector3(0,.0028,-.05),Vector3(.10,.0006,.04),"34567a","c_paper",mp.basis)
 g.done(self)
func windshield():
 var g=G.new()
 visor=G.shader("visor",{"smudge":G.tx("leather")})
 g.q(Vector3(-.581,-.392,-1.23),Vector3(1.809,-.392,-1.23),Vector3(1.809,.741,-1.12),Vector3(-.581,.741,-1.12),Color.WHITE,visor)
 g.done(self)
 for k in 2:
  var n=G.group(self,Vector3(.457+k*1.159,-.373,-1.262))
  g.cyl(V0,.022,.03,BK,"c_hard",B,20)
  g.tube(V0,Vector3(-.30,.030,.006),.0085,BK,"c_hard",10)
  g.tube(Vector3(-.30,.030,.006),Vector3(-.60,.050,.006),.0065,BK,"c_hard",10)
  g.tube(Vector3(-.03,.026,0),Vector3(-.58,.060,.002),.0038,"2a2c2f","c_hard",8)
  var tilt=Vector3(0.,0.,.017)
  g.b(Vector3(-.599,.050,.004),Vector3(.74,.011,.010),BK,"c_rubber",tilt,.003)
  g.b(Vector3(-.599,.058,.004),Vector3(.72,.005,.018),"202224","c_hard",tilt,.002)
  for j in [-.27,-.12,.12,.27]:g.b(Vector3(-.599+j,.062+j*.017,.004),Vector3(.030,.012,.016),BK,"c_hard",tilt,.004)
  g.done(n)
  blades.append(n)
func update(dt,state,view):
 tick+=1
 if visible_cam!=view or tick==1:
  visible_cam=view
  visible=view
  car.cracks.visible=state.hit>=0
 var rate=state.sky.rain if not state.sky.inside else 0.
 water=clamp(water+dt*(rate*.57-.055),0.,1.16)
 if state.wipe or wipe_pos>0:
  wipe_pos+=dt*(4.4+rate*1.9)
  if wipe_pos>=TAU:wipe_pos=0.
  last_wipe=0.
 else:last_wipe+=dt
 var a=(1.-cos(wipe_pos))*.798
 for n in blades:n.rotation=Vector3(-.097,0,-.045-a)
 for n in car.blades:n.rotation=Vector3(.095,0,-.008-a)
 for pair in mirrors:
  var vp=pair[0]
  var k=pair[2]
  var j=pair[3]
  var lens=pair[1]
  var draw=view and (k<0 or state.look.x<-.45) and (tick%(1+j)==0)
  vp.render_target_update_mode=SubViewport.UPDATE_ONCE if draw else SubViewport.UPDATE_DISABLED
  if draw:
   lens.global_position=car.rig.to_global(Vector3(k*1.62,2.77,-4.43))
   lens.global_basis=car.rig.global_basis*Basis.from_euler(Vector3(-.105-.23*j,PI+k*(.150+.13*j),0.))
 for d in panels:
  d.get_parent().render_target_update_mode=SubViewport.UPDATE_ONCE if view and tick%2==0 else SubViewport.UPDATE_DISABLED
 if not view:return
 visor.set_shader_parameter("shattered",false)
 visor.set_shader_parameter("angle",a)
 visor.set_shader_parameter("last",last_wipe)
 visor.set_shader_parameter("wiping",wipe_pos>0.)
 visor.set_shader_parameter("water",water)
 visor.set_shader_parameter("wet",state.sky.wet)
 visor.set_shader_parameter("clock",state.clk)
 var boom=state.hit>=0. and state.impact_kmh>25 and state.crash.time>0.
 airbag.visible=boom
 var held=not boom or state.crash.time<.12
 for n in palms:n.visible=held
 for n in sleeves:n[0].visible=held
 if boom:
  var t=state.crash.time
  airbag.scale=Vector3.ONE*maxf(.05,smoothstep(.0,.045,t))
  airbag.set_instance_shader_parameter("air",1.-smoothstep(.20,2.3,t)*.94)
 var exposure=(1.-state.sky.night*.96)*(1.-state.sky.dark*.87)
 visor.set_shader_parameter("light",exposure)
 var inv=global_transform.affine_inverse()
 var glow=clamp(1.-exposure,0.,1.)
 for m in mats:
  m.set_shader_parameter("to_cab",inv)
  m.set_shader_parameter("night",glow)
  m.set_shader_parameter("lamp",Vector3(.017,.0145,.012)*glow)
 G.mats.lit.emission_energy_multiplier=lerp(.30,.85,glow)
 wheel.rotation.z=-clamp(state.steer*6.7,-1.05,1.05)
 for i in 2:
  # предплечья тянутся от локтей к запястьям при повороте руля
  var k=sleeves[i][1]
  var w=inv*wrists[i][0].global_position
  var elbow=Vector3(k*.285,-.62,.08)
  var d=(elbow-w).normalized()
  var side=U.cross(d).normalized()
  sleeves[i][0].transform=Transform3D(Basis(side,d.cross(side),d),w-d*.012)
 for d in panels:
  d.speed=abs(state.speed*3.6)
  d.gear=state.gear
  d.rpm=state.rpm
  d.night=exposure<.5
  d.s=state.s
  d.engine=state.engine
  d.destination=state.destination
  d.goal=state.goal
  d.sig=state.sig if fmod(state.clk,.74)<.38 else 0
  d.queue_redraw()
