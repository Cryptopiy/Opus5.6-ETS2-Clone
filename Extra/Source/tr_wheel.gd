extends "res://tr_kit.gd"
# Колёса. Ось X, наружу +x. kind 0 рулевое (выпуклый диск), 1 ведущее спаренное (вогнутый), 2 прицепное широкое
const LUGS=38
static func get_wheel(kind:int,rim_:int):
 var key:="wheel%d%d"%[kind,rim_]
 if not meshes.has(key):meshes[key]=load("res://tr_wheel.gd").new().build(kind,rim_)
 return meshes[key]
func tyre(x0:float,hw:float,kind:int,seg:int,plain:=false):
 # профиль: внутренняя боковина, протектор с канавками, наружная боковина
 var pr:=PackedVector2Array()
 var uv:=[]
 var th:=hw-.036
 var crown=func(x:float)->float:return .513-.007*pow(absf(x)/th,2.4)
 var sidewall:=[[-.030,.291],[-.013,.312],[-.003,.352],[0.,.398],[-.005,.442],[-.015,.478],[-.025,.497],[-.036,.5055]]
 for i in ([0,3,7] if plain or kind==2 else [0,2,4,6,7]):
  pr.append(Vector2(x0-hw-sidewall[i][0],sidewall[i][1]))
  uv.append(i/7.)
 pr.append(pr[-1])
 uv.append(2.-th)
 var gr:=[]
 if not plain:gr=[-.076,-.026,.026,.076] if kind==0 else ([-.022,.022] if kind==1 else [-.098,-.034,.034,.098])
 var gw:float=[.0065,.0055,.0065][kind]
 if kind==1 and not plain:
  for x in [-.088,-.066]:
   pr.append(Vector2(x0+x,crown.call(x)))
   uv.append(2.+x)
 for g in gr:
  var r:float=crown.call(g)
  for q in [[-gw,0.],[-gw,0.],[-gw*.7,-.013],[gw*.7,-.013],[gw,0.],[gw,0.]]:
   pr.append(Vector2(x0+g+q[0],r+q[1]))
   uv.append(2.+g+q[0])
 if gr.is_empty():
  pr.append(Vector2(x0,.513))
  uv.append(2.)
 if kind==1 and not plain:
  for x in [.066,.088]:
   pr.append(Vector2(x0+x,crown.call(x)))
   uv.append(2.+x)
 pr.append(Vector2(x0+th,.5055))
 uv.append(2.+th)
 for i in range(7,-1,-1):
  if (plain and i in [1,2,4,6]) or (kind==2 and i in [1]):continue
  pr.append(Vector2(x0+hw+sidewall[i][0],sidewall[i][1]))
  uv.append(i/7.)
 var tone:=Color("1b1c1d",[.45,.30,.15][kind])
 var wob:=Callable()
 if kind==1 and not plain:
  wob=func(q:Vector2,ph:float,_i:int)->Vector2:
   var ax:=absf(q.x-x0)
   if ax<.060 or q.y<.470:return q
   var f:=fposmod(ph/TAU*LUGS+.01,1.)
   return Vector2(q.x-signf(q.x-x0)*(.006 if f>.6 and q.y<.505 else 0.),q.y-(.013 if f>.6 else 0.))
 lathe(Z,X,pr,tone,"tr_rubber",seg,null,uv,wob)
func build(kind:int,rim_:int):
 materials()
 var hw:float=[.1575,.148,.1925][kind]
 var rc:Color=[Color("bfc3c5",.56),Color("33383c",.66),Color("e8eaec",.86)][rim_]
 var rk:String=["tr_metal","tr_metal","tr_chrome"][rim_]
 var fx:float=[.128,.122,.150][kind]
 tyre(0.,hw,kind,[60,LUGS*3,36][kind])
 if kind==1:
  tyre(-.335,.148,1,32,true)
  lathe(Z,X,PackedVector2Array([Vector2(-.32,.290),Vector2(-.10,.286)]),Color("2a2826",.4),"tr_metal",28)
 # внутренняя полость обода
 if kind!=1:lathe(Z,X,PackedVector2Array([Vector2(-hw+.028,.300),Vector2(-hw+.034,.288),Vector2(-hw+.08,.272),Vector2(-.05 if kind else .04,.268)]),Color("6d6660",.45),"tr_metal",20)
 if kind!=1:lathe(Z,X,PackedVector2Array([Vector2(-.05 if kind else .04,.255),Vector2(-hw+.08,.262),Vector2(-hw+.03,.288),Vector2(-hw+.028,.300)]),Color("5a534d",.4),"tr_metal",20)
 # обод и диск
 var pr:=[]
 var hole:=[]
 if kind==0:
  pr=[[fx-.012,.303],[fx,.3005],[fx+.004,.2935],[fx-.001,.286],[fx-.001,.286],[fx-.020,.2795],[fx-.044,.272],[fx-.060,.262],[fx-.060,.262],[fx-.056,.252]]
  hole=[[fx-.056,.252],[fx-.034,.236],[fx-.020,.215],[fx-.014,.200]]
 else:
  pr=[[fx-.012,.303],[fx,.3005],[fx+.004,.2935],[fx-.001,.286],[fx-.001,.286],[fx-.020,.2795],[fx-.034,.2715],[fx-.034,.2715],[.0,.2675],[-.030,.264],[-.046,.256]]
  hole=[[-.046,.256],[-.063,.238],[-.076,.215],[-.082,.198]]
 var pv:=PackedVector2Array()
 for p in pr:pv.append(Vector2(p[0],p[1]))
 lathe(Z,X,pv,rc,rk,[40,36,30][kind])
 sectors(hole,rc,rk)
 var fl:float=hole[3][0]+.003
 var tail:=PackedVector2Array([Vector2(hole[3][0],hole[3][1]),Vector2(fl,.191),Vector2(fl,.191),Vector2(fl,.134)])
 lathe(Z,X,tail,rc,rk,30)
 # ступица
 var hc:=Color("8d9193",.55)
 var hub:Array
 if kind==0:hub=[[fl,.134],[fl+.004,.130],[fl+.004,.130],[fl+.030,.126],[fl+.040,.116],[fl+.042,.104],[fl+.042,.104],[fl+.038,.100],[fl+.038,.100],[fl+.046,.050],[fl+.047,.001]]
 elif kind==1:hub=[[fl,.134],[fl+.006,.128],[fl+.006,.128],[fl+.080,.122],[fl+.088,.114],[fl+.088,.114],[fl+.110,.112],[fl+.114,.104],[fl+.114,.104],[fl+.118,.060],[fl+.118,.001]]
 else:hub=[[fl,.134],[fl+.006,.126],[fl+.006,.126],[fl+.115,.116],[fl+.128,.104],[fl+.128,.104],[fl+.150,.085],[fl+.156,.050],[fl+.157,.001]]
 pv=PackedVector2Array()
 for p in hub:pv.append(Vector2(p[0],p[1]))
 lathe(Z,X,pv,hc if rim_!=2 or kind else Color("d6d9db",.8),"tr_metal" if rim_!=2 or kind else "tr_chrome",26)
 if kind:
  for i in (10 if kind==1 else 8):
   var d:=U.rotated(X,i*TAU/(10. if kind==1 else 8.))
   var hx:float=fl+(.114 if kind==1 else .128)
   if kind==1:cyl(X*(hx+.004)+d*.082,.010,.012,Color("a4a8aa",.6),"tr_metal",X,6)
   else:cyl(X*(hx+.004)+d*.092,.008,.010,Color("a4a8aa",.6),"tr_metal",X,6)
 else:decal("fleet",X*(fl+.0475),Vector2(.085,.0115),Vector3(0,PI/2,0),"6a6e70")
 # гайки: шайба, шестигранник, шпилька, указатель затяжки
 for i in 10:
  var a:=i*TAU/10.
  var d:=U.rotated(X,a)
  var c:=X*fl+d*.1625
  cyl(c+X*.003,.021,.006,Color("8f9395",.6),"tr_metal",X,10)
  cyl(c+X*.017,.0165,.024,Color("a9acae" if rim_!=2 else "dfe1e3",.68),"tr_metal" if rim_!=2 else "tr_chrome",X,6,.0155)
  cyl(c+X*.033,.0095,.012,Color("7e8284",.5),"tr_metal",X,7,.008)
  if kind==0:
   # стрелки соседних гаек смотрят друг на друга
   var w:=(1. if i&1 else -1.)*PI*.5
   var b:=Basis(X,a)*Basis(U,PI*.5)
   var pl:=PackedVector2Array()
   for q in 8:
    var e:=PI*(.30+1.40*q/7.)+PI*.5
    pl.append(Vector2(cos(e+w),sin(e+w))*.0245)
   pl.append(Vector2(cos(PI*.5+w),sin(PI*.5+w))*.052)
   prism(pl,c+X*.011,b,.006,"d8b51c","tr_trim",0.,.9,1)
 # тормозной барабан за окнами диска, вентиль, балансировочный груз
 var bx:float=fl-.075
 lathe(Z,X,PackedVector2Array([Vector2(bx-.09,.262),Vector2(bx,.260),Vector2(bx,.260),Vector2(bx+.004,.13)]),Color("4c3a30",.35),"tr_metal",24)
 pipe([Vector3(hole[1][0]+.0,.247,.0),Vector3(fx-.028,.262,.01)],.005,"b7a25c","tr_metal",6)
 bb(Vector3(fx-.012,.0,.283),Vector3(.02,.05,.008),"8a8d8f","tr_metal",Z,.003)
 return mesh()
func sectors(zone:Array,c:Color,key:String):
 # кольцо диска с десятью настоящими овальными окнами
 var h=part(key)
 var r1:float=zone[0][1]
 var r0:float=zone[-1][1]
 var ax=func(r:float)->Vector2:
  for i in zone.size()-1:
   if r<=zone[i][1]+1e-6 and r>=zone[i+1][1]-1e-6:
    var f:float=(zone[i][1]-r)/(zone[i][1]-zone[i+1][1])
    var x:=lerpf(zone[i][0],zone[i+1][0],f)
    var s:float=(zone[i+1][0]-zone[i][0])/(zone[i+1][1]-zone[i][1])
    return Vector2(x,s)
  return Vector2(zone[-1][0],0.)
 var rm:=(r0+r1)*.5
 var n:=16
 for s in 10:
  var mid:=(s+.5)*TAU/10.
  var k:int=h.pt.size()
  for i in n+1:
   var f:=TAU*i/n
   var e:=Vector2(cos(f),sin(f))
   var o:=e/maxf(absf(e.x),absf(e.y))
   for q in 4:
    var r:float
    var a:float
    if q==0:
     r=lerpf(r0,r1,o.y*.5+.5)
     a=mid+o.x*PI/10.
    else:
     r=rm+e.y*.0185
     a=mid+e.x*.031/rm
    var g:Vector2=ax.call(r)
    var d:=U.rotated(X,a)
    var x:float=g.x-(.024 if q==3 else 0.)
    var nn:Vector3=(X-d*g.y).normalized()
    if q>=2:nn=-(d*e.y+d.rotated(X,PI*.5)*e.x)
    h.v(X*x+d*r,nn,Vector2(o.x,o.y),c if q<3 else Color(.08,.07,.06,.3))
   if i:
    for q in [0,2]:
     var b:int=k+(i-1)*4+q
     h.ix.append_array(PackedInt32Array([b,b+5,b+1,b,b+4,b+5]))
