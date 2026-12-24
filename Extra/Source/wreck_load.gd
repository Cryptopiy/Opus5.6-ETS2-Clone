extends "res://trailer.gd"
# Груз прицепов: паллеты шторного, станок, ящик с редуктором и пачки листа на платформе. Всё, что может поехать, упасть
# или сломаться, отдаётся отдельными записями: items (крупное), loose (россыпь), planks (обломки ящика), straps (ремни)
const CARD=["b08a5c","a97f50","b99466","9c7549"]
const WHITE="cfcdc6"
func item(p:Vector3,tag:String,half:Vector3,c:Vector3,mass:float,extra:={})->Dictionary:
 # меш в пуле задан в координатах прицепа, переносим его к точке p
 var d:={"mesh":mesh_at(p),"pos":p,"tag":tag,"half":half,"c":c,"mass":mass}
 d.merge(extra)
 return d
# ---- шторный: 10 рядов по 2 паллеты
func pallet_base(o:Vector3):
 for j in 3:
  wood(o+Vector3((j-1)*.52,.022,0),Vector3(.10,.022,1.16),"8f6f4a",o.z*3.+j)
  for i in 3:bb(o+Vector3((j-1)*.52,.072,(i-1)*.52),Vector3(.10,.078,.10),Color("83633f",.3),"tr_wood",Z,.004)
 for j in 6:wood(o+Vector3(0,.125,-.52+j*.208),Vector3(1.16,.022,.13),["97754c","8a6a44"][j&1],o.z*7.+j*2.)
func carton(p:Vector3,s:Vector3,c,seed_:float,rot=Z):
 bb(p,s,Color(Color(c),.80+.15*fposmod(seed_*.618,1.)),"wreck_goods",rot,.006)
func sack(p:Vector3,rot:Vector3,c="c9c2b0"):
 sball(p,Vector3(.30,.075,.20),.62,Color(Color(c),.55),"wreck_goods",rot,6)
func drum(p:Vector3,rot=Z,c="1c4478"):
 var a:Basis=Basis.from_euler(rot) if rot is Vector3 else rot
 lathe(p,a.y,PackedVector2Array([Vector2(-.44,.0),Vector2(-.44,.262),Vector2(-.425,.278),Vector2(-.17,.288),Vector2(-.155,.298),Vector2(-.13,.298),Vector2(-.115,.288),Vector2(.115,.288),Vector2(.13,.298),Vector2(.155,.298),Vector2(.17,.288),Vector2(.39,.280),Vector2(.40,.292),Vector2(.44,.292),Vector2(.44,.262),Vector2(.425,.255),Vector2(.425,.0)]),Color(Color(c),.70),"wreck_goods",20)
 for k in [-1.,1.]:cyl(p+a*Vector3(k*.16,.430,.0),.035,.022,Color("e6e6e0",.70),"wreck_goods",a.y,12)
func film(o:Vector3,h:float,w:=.60):
 # стрейч-плёнка: оболочка с перетяжками
 var rows:=[]
 for i in 13:
  var y:=.10+(h+.02)*i/12.
  var row:=PackedVector3Array()
  for j in 41:
   var a:=TAU*j/40.
   var e:=.986+.010*sin(i*2.7+a*2.)+.006*sin(a*9.+i)
   row.append(o+Vector3(signf(cos(a))*pow(absf(cos(a)),.16)*w*e,y,signf(sin(a))*pow(absf(sin(a)),.16)*w*e))
  rows.append(row)
 grid(rows,"dfe6e8","wreck_film",true,Vector2.ZERO,true)
func pallets():
 var rng:=RandomNumberGenerator.new()
 rng.seed=311
 var plan:=[["c","c"],["d","c"],["c","s"],["b","c"],["s","c"],["c","d"],["c","b"],["s","c"],["c","c"],["b","s"]]
 for r in 10:
  for k in 2:
   var o:=Vector3(-.605 if k==0 else .605,1.292,-.80+r*1.22)
   var kind_:String=plan[r][k]
   pallet_base(o)
   var h:=0.
   var later:=[]
   match kind_:
    "c":
     var n:=4 if r<2 else rng.randi_range(5,6)
     var tone:String=CARD[rng.randi()%4] if (r+k)%4 else WHITE
     for y in n:
      for i in 3:
       for j in 4:
        if i==1 and (j==1 or j==2) and y<n-1:continue
        carton(o+Vector3((i-1)*.386+rng.randf_range(-.004,.004),.136+.145+y*.292,(j-1.5)*.290+rng.randf_range(-.004,.004)),Vector3(.380,.288,.284),tone,rng.randf()*9.)
     h=n*.292
     if r<2:
      for i in 3:
       for j in 4:later.append(["carton",o+Vector3((i-1)*.386,.136+.145+n*.292+.002,(j-1.5)*.290),tone,rng.randf()*9.])
    "s":
     for y in 7:
      for i in 5:
       var a:=i<3
       var p:=Vector3(-.29,0,(i-1)*.39) if a else Vector3(.31,0,-.29+(i-3)*.58)
       if y&1:p=Vector3(-p.x,0,-p.z)
       sack(o+p+U*(.136+.07+y*.132),Vector3(rng.randf_range(-.03,.03),(0. if a else PI*.5)+rng.randf_range(-.05,.05),0),["c9c2b0","bdb7a6"][y&1])
     h=.95
     if r==2:
      for i in 4:later.append(["sack",o+Vector3(-.29+(i%2)*.58,.136+.07+7*.132+.01,-.25+(i/2)*.5),.2*i])
    "d":
     for tier in 2:
      var y0:=.136+.44+tier*.90
      if tier==1:bb(o+U*(.136+.888),Vector3(1.14,.020,1.14),Color("a88c62",.3),"tr_wood",Z,.003)
      for i in 4:
       var p:=o+Vector3(-.295+(i%2)*.59,y0+(.012 if tier else 0.),-.295+(i/2)*.59)
       if tier==1 and r<2:continue
       drum(p,Vector3(0,i*1.1,0))
     h=1.80
     if r<2:
      h=.92
      for i in 4:later.append(["drum",o+Vector3(-.295+(i%2)*.59,.136+.44+.912,-.295+(i/2)*.59),i*1.1])
    _:
     for y in 2:
      for i in 4:carton(o+Vector3(-.292+(i%2)*.584,.136+.46+y*.93,-.292+(i/2)*.584),Vector3(.578,.92,.578),[WHITE,CARD[2]][y&1 if r&1 else 0],r*3.+i)
     h=1.86
   var held=mesh_at(o)
   film(Z,h)
   # плёнка остаётся отдельной поверхностью того же меша
   var fm=mesh()
   for q in fm.get_surface_count():
    held.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,fm.surface_get_arrays(q))
    held.surface_set_material(held.get_surface_count()-1,fm.surface_get_material(q))
   for q in later:
    var tag:String=q[0]
    var p:Vector3=q[1]
    match tag:
     "carton":
      carton(p,Vector3(.380,.288,.284),q[2],q[3])
      out.loose.append(item(p,tag,Vector3(.19,.144,.142),Z,9.,{"row":r,"col":k}))
     "sack":
      sack(p,Vector3(0,q[2],0))
      out.loose.append(item(p,tag,Vector3(.28,.07,.19),Z,25.,{"row":r,"col":k}))
     "drum":
      drum(p,Vector3(0,q[2],0))
      out.loose.append(item(p,tag,Vector3(.285,.44,.285),Z,55.,{"row":r,"col":k,"round":true}))
   out.items.append({"mesh":held,"pos":o,"tag":"pallet","half":Vector3(.59,(h+.14)*.5,.59),"c":U*(h+.14)*.5,"mass":740.,"row":r,"col":k,"high":h+.14})
# ---- платформа
func lash(z:float,hw:float,top:float,deck:float,item_:int):
 # ремень: целый и две оборванные половины
 strap(z,1.215,hw,top,deck,"d0701f")
 var taut=mesh_at(Vector3(0,deck,z))
 var half:=[]
 for k in [-1.,1.]:
  var o:=Vector3(k*1.215,deck-.09,z)
  # свисает с борта и лежит на земле волной
  var p:=[o,o+Vector3(k*.05,.05,.01),o+Vector3(k*.075,-.05,.02),o+Vector3(k*.085,-.35,.05),o+Vector3(k*.10,-(deck-.09)*.75,.10),o+Vector3(k*.14,-(deck-.12),.14),o+Vector3(k*.30,-(deck-.098),.28),o+Vector3(k*.52,-(deck-.10),.20),o+Vector3(k*.74,-(deck-.098),.38)]
  ribbon(Array(curve(p,4)),.050,B,"d0701f")
  if k>0.:bb(o+Vector3(k*.09,-.30,.045),Vector3(.045,.17,.070),"8e9395","tr_metal",Vector3(.1,0,.1),.010)
  bb(o-U*.01,Vector3(.035,.07,.055),"9da2a4","tr_metal",Z,.008)
  half.append(mesh_at(o))
 out.straps.append({"taut":taut,"slack":half,"pos":Vector3(0,deck,z),"ends":[Vector3(-1.215,deck-.09,z),Vector3(1.215,deck-.09,z)],"item":item_})
func freight():
 # 0: станок под брезентом на поддоне
 var y:=.952
 var z:=3.30
 for j in 3:wood(Vector3((j-1)*.92,y+.05,z),Vector3(.14,.10,2.7),"94754f",j*2.3)
 for j in 7:wood(Vector3(0,y+.115,z-1.2+j*.4),Vector3(2.12,.030,.20),["9c7c55","86684a"][j&1],j*1.7+.4)
 tarp(y,z)
 out.items.append(item(Vector3(0,y,z),"machine",Vector3(1.04,.90,1.27),U*.90,7200.))
 for q in [-.75,0.,.75]:lash(z+q,1.018,y+tall(q)+.012,.95,0)
 # 1: деревянный ящик с раскосами
 z=6.05
 var H:=1.62
 for j in 3:wood(Vector3((j-1)*.88,y+.05,z),Vector3(.14,.10,2.3),"94754f",j*4.1)
 wood(Vector3(0,y+.12+H*.5,z),Vector3(2.06,H,2.16),"5f4a33",.0)
 for k in [-1.,1.]:
  for i in 8:
   wood(Vector3(k*1.038,y+.215+i*.2,z),Vector3(.024,.190,2.20),["b0905f","a3845a","bb9b69"][(i+int(k>0.))%3],i*2.9+k)
   wood(Vector3(0,y+.215+i*.2,z+k*1.088),Vector3(2.08,.190,.024),["b0905f","a3845a","bb9b69"][(i+1)%3],i*1.9+k*3.)
  for q in [-1.,0.,1.]:
   wood(Vector3(k*1.062,y+.12+H*.5,z+q*1.02),Vector3(.026,H,.12),"9a7a50",q+k)
   wood(Vector3(q*.97,y+.12+H*.5,z+k*1.112),Vector3(.12,H,.026),"9a7a50",q-k)
  for q in 2:wood(Vector3(k*1.062,y+.12+H*.5,z-.51+q*1.02),Vector3(.024,1.86,.10),"9a7a50",q*3.+k,Vector3((.55 if q==0 else -.55),0,0))
  decal("crate",Vector3(k*1.0765,y+1.02,z),Vector2(.86,.287),Vector3(0,k*PI*.5,0))
 for i in 10:wood(Vector3(0,y+.135+H,z-.99+i*.22),Vector3(2.14,.028,.205),["b0905f","a3845a"][i&1],i*2.2)
 decal("crate",Vector3(.0,y+1.02,z+1.127),Vector2(.80,.267))
 out.items.append(item(Vector3(0,y,z),"crate",Vector3(1.06,.88,1.12),U*.88,4800.))
 for q in [-.62,.62]:lash(z+q,1.075,y+1.77,.95,1)
 broken(Vector3(0,y,z),H)
 # 2..7: пачки листа по три, цепи и ремни
 y=1.347
 z=9.86
 for j in 4:wood(Vector3(0,y+.05,z-1.26+j*.84),Vector3(2.16,.10,.11),"8c6d49",j*1.3)
 var base_=mesh_at(Vector3(0,y,z))
 var tp:=y+.105+.335+.262
 for s in 2:
  var yy:=y+.105+s*.335
  for b in 3:
   for i in 3:
    var m:=b*3+i
    bb(Vector3(.016*sin(m*5.1+s*2.),yy+.014+m*.0285,z+.022*sin(m*3.7+s)),Vector3(2.02,.024,3.24),Color(["3b3f44","34383c","43474b"][m%3],.4),"tr_box",Vector3(0,.004*sin(m*7.),0),.003)
   if s==0 and b==2:
    for j in 4:wood(Vector3(0,yy+.298,z-1.26+j*.84),Vector3(2.0,.055,.09),"8c6d49",j*2.3+5.)
   var c0:=yy+.043+b*.0855
   out.items.append(item(Vector3(0,c0,z),"sheet",Vector3(1.01,.042,1.62),Z,1350.,{"layer":s*3+b}))
 out.items.append({"mesh":base_,"pos":Vector3(0,y,z),"tag":"dunnage","half":Vector3(1.08,.05,1.4),"c":U*.05,"mass":60.})
 for q in [-1.32,1.32]:
  var p:=[Vector3(-1.24,1.20,z+q),Vector3(-1.045,tp-.01,z+q),Vector3(-1.02,tp+.014,z+q),Vector3(1.02,tp+.014,z+q),Vector3(1.045,tp-.01,z+q),Vector3(1.24,1.20,z+q)]
  chain(p)
  var a:Vector3=p[4].lerp(p[5],.45)
  bb(a+X*.025,Vector3(.045,.24,.045),"a8261c","tr_trim",Vector3(0,0,.27),.012)
  pipe([a+Vector3(.05,.05,0),a+Vector3(.09,-.04,.12),a+Vector3(.09,-.10,.26)],.012,"a8261c","tr_trim",7)
  for k in [-1.,1.]:bb(Vector3(k*1.02,tp,z+q),Vector3(.07,.06,.12),"3a3e42","tr_metal",Z,.012)
  var taut=mesh_at(Vector3(0,1.2,z+q))
  var half:=[]
  for k in [-1.,1.]:
   var o:=Vector3(k*1.24,1.20,z+q)
   chain([o,o+Vector3(k*.03,-.40,.03),o+Vector3(k*.05,-1.16,.06),o+Vector3(k*.35,-1.172,.18),o+Vector3(k*.52,-1.172,.02)])
   half.append(mesh_at(o))
  out.straps.append({"taut":taut,"slack":half,"pos":Vector3(0,1.2,z+q),"ends":[Vector3(-1.24,1.2,z+q),Vector3(1.24,1.2,z+q)],"item":2})
 for q in [-.45,.45]:lash(z+q,1.03,tp,1.345,2)
func tall(q:float)->float:
 # верх станка под брезентом: высокая передняя бабка, к корме ступень вниз
 return lerpf(1.79,1.40,smoothstep(.20,.62,q))+.045*exp(-pow((q+.38)/.16,2.))
func around(s:float,hx:float,hz:float,r:float)->Array:
 # точка скруглённого прямоугольника по длине дуги s от середины правого борта к корме, вместе с наружной нормалью
 hx=maxf(hx,.004)
 hz=maxf(hz,.004)
 r=minf(r,minf(hx,hz)*.98)
 var a:=hz-r
 var b:=hx-r
 var q:=PI*r*.5
 var full:=4.*(a+b+q)
 var u:=fposmod(s,1.)*full
 for i in 4:
  var e:=Vector2(cos(i*PI*.5),sin(i*PI*.5))
  var f:=Vector2(-e.y,e.x)
  var h:=a if i%2==0 else b
  var w:=hx if i%2==0 else hz
  if u<h:return [e*w+f*u,e]
  u-=h
  if u<q:
   var g:=u/r
   var n:=e*cos(g)+f*sin(g)
   return [e*(w-r)+f*h+n*r,n]
  u-=q
  h=b if i%2==0 else a
  if u<h:return [f*(hx if i%2==1 else hz)+e*(h-u),f]
  u-=h
 return [Vector2(hx,0),Vector2(1,0)]
func tarp(y:float,z:float):
 var rows:=[]
 var n:=264
 var hx:=1.030
 var hz:=1.225
 var full:=2.*(hx+hz)*2.-.8*.13
 var hem:=PackedVector3Array()
 var belt:=PackedVector3Array()
 var last:=17
 for i in last+8:
  var row:=PackedVector3Array()
  var side_:=i<=last
  var t:=minf(1.,float(i)/last)
  var k:float=0. if side_ else [.020,.060,.17,.36,.60,.90,1.028][i-last-1]
  for j in n+1:
   var s:=float(j)/n
   var g:Array=around(s,hx-k,hz-k,maxf(.02,.13-k))
   var c:Vector2=g[0]
   var o:Vector2=g[1]
   var m:=s*full
   var top:=y+tall(c.y)
   var p:Vector3
   if side_:
    var h0:=y+.135+.022*sin(m*4.1)+.012*sin(m*11.+1.)
    var h:=lerpf(h0,top-.060,pow(t,.92))
    # складки от увязки: у кромки глубокие и узкие, к верху расходятся и гаснут
    var ph:=m/.335+.42*sin(m*1.7)+.16*sin(t*4.+m*2.3)
    var f:=pow(.5+.5*cos(ph*TAU),2.2)
    var f2:=pow(.5+.5*cos((ph*1.93+.3*t)*TAU+1.),3.)
    var amp:=lerpf(.066,.010,pow(t,.55))
    var strap_:=0.
    for q in [-.75,0.,.75]:strap_=maxf(strap_,exp(-pow((c.y-q)/.05,2.)))
    strap_*=absf(o.x)
    var tie:=exp(-pow((h-y-.50)/.035,2.))
    # между верхом и поясом ткань провисает внутрь, по углам торчит уголком
    var sag:=-.030*sin(PI*clampf((h-y-.50)/(top-y-.56),0.,1.))*(1.-.5*absf(o.x*o.y)*2.)
    var corner_:=absf(o.x*o.y)*2.
    var out_:=(f*.75+f2*.25*(1.-t))*amp*(1.-.75*tie)*(1.-.6*strap_)+sag-.018*tie+corner_*.030*pow(1.-t,1.5)*(1.-tie)
    # косые натяжения от ремней к кромке
    for q in [-.75,0.,.75]:
     var dd:=absf(absf(c.y-q)-(1.-t)*.42)
     out_+=.012*absf(o.x)*exp(-pow(dd/.035,2.))*t*(1.-t)*3.
    p=Vector3(c.x+o.x*out_,h,z+c.y+o.y*out_)
    if i==0:hem.append(p+Vector3(o.x,0,o.y)*.006)
    if i==last/3:belt.append(Vector3(c.x+o.x*(.012+amp*.12),y+.50,z+c.y+o.y*(.012+amp*.12)))
   else:
    var drop:float=[.030,.008,0.,0.,0.,0.,0.][i-last-1]
    var w:=.010*sin(c.x*7.+2.2*sin(c.y*3.1))+.007*sin(c.y*17.+3.*sin(c.x*4.))
    var press:=0.
    for q in [-.75,0.,.75]:press=maxf(press,exp(-pow((c.y-q)/.05,2.)))
    # между станиной и бабкой полотно лежит ямой
    w-=.035*exp(-pow((c.y-.10)/.14,2.)-pow(c.x/.6,2.))
    p=Vector3(c.x,top-drop+w*(1.-press)*smoothstep(0.,.17,k)*smoothstep(1.03,.8,k)-.004*press,z+c.y)
   row.append(p)
  rows.append(row)
 grid(rows,Color("56614a",.3),"tr_cloth",true,Vector2.ONE,true)
 # подшитая кромка с люверсами и верёвка крест-накрест к крюкам настила
 pipe(belt,.008,"b7a883","tr_trim",6)
 var zig:=[[],[]]
 for i in 22:
  var j:=int((i+.5)/22.*n)
  var g:Array=around(float(j)/n,hx,hz,.13)
  var o:=Vector3(g[1].x,0,g[1].y)
  var p:Vector3=hem[j]+Vector3(0,.045,0)+o*.004
  ring(p,.017,.005,"b9a566","tr_metal",o,12,6)
  cyl(p,.012,.004,"08090a","tr_trim",o,8)
  if absf(o.x)>.9:zig[0 if o.x<0. else 1].append(p+o*.008)
 for k in 2:
  var e:Array=zig[k]
  e.sort_custom(func(a,b):return a.z<b.z)
  var pts:=[]
  for i in e.size():
   pts.append(e[i])
   if i<e.size()-1:pts.append(Vector3((1. if k else -1.)*1.135,y+.012,(e[i].z+e[i+1].z)*.5))
  if pts.size()>1:pipe(pts,.0065,"b7a883","tr_trim",6)
func broken(o:Vector3,H:float):
 # обломки ящика: щиты по две-три доски с остатком планки, отдельные доски; внутри редуктор на салазках
 out["planks"]=[]
 var y0:=o.y+.12
 var put=func(p:Vector3,half:Vector3,m:float):out.planks.append(item(p,"plank",half,Z,m))
 for k in [-1.,1.]:
  for s in 2:
   # боковые щиты: низ и верх, каждый надломлен по длине
   for e in 2:
    var len_:float=[1.30,.86][(e+s)&1]
    var zc:=o.z+(-1.10+len_*.5 if e==0 else 1.10-len_*.5)
    var p:=Vector3(k*1.04,y0+.40+s*.80,zc)
    var m:=3+s-e
    for i in m:wood(p+Vector3(0,(i-(m-1)*.5)*.2,.05*sin(i*4.+e*2.+k)),Vector3(.024,.190,len_-.10*absf(sin(i*3.1+s))),["b0905f","a3845a","bb9b69"][(i+s)%3],i*2.9+k+s)
    wood(p+Vector3(k*.025,.02,(len_*.5-.12)*(-1. if e==0 else 1.)),Vector3(.026,m*.2+.05,.12),"9a7a50",k+s)
    put.call(p,Vector3(.04,m*.1,len_*.5),26.)
   var q:=Vector3(0,y0+.42+s*.78,o.z+k*1.10)
   for i in 3:wood(q+Vector3(.06*sin(i*5.+s),(i-1)*.2,0),Vector3(2.0-.35*absf(sin(i*2.+s*3.+k)),.190,.024),["b0905f","a3845a","bb9b69"][(i+1)%3],i*1.9+k*3.)
   wood(q+Vector3(.55*(1. if s else -1.),0,k*.025),Vector3(.12,.62,.026),"9a7a50",s-k)
   put.call(q,Vector3(1.0,.30,.04),30.)
  for i in 2:
   var p:=Vector3(k*.52+.1*i,y0+H+.03+i*.03,o.z-.62+i*.95)
   for j in 3:wood(p+Vector3(.05*sin(j*7.+k),0,(j-1)*.22),Vector3(1.02,.028,.205),["b0905f","a3845a"][j&1],j*2.2+i)
   wood(p+Vector3(k*.3,-.025,0),Vector3(.10,.026,.66),"9a7a50",i+k)
   put.call(p,Vector3(.51,.03,.33),16.)
 for i in 8:
  var len_:=.55+.9*absf(sin(i*2.3))
  var p:=Vector3(-.7+.2*i,y0+.3+.17*i,o.z-.9+.24*i)
  wood(p,Vector3(len_,.024,.12 if i&1 else .19),["b0905f","9a7a50","bb9b69"][i%3],i*3.7,Vector3(0,i*.8,0))
  out.planks.append(item(p,"plank",Vector3(len_*.5,.014,.08),Z,5.))
 # редуктор
 var c:=Vector3(o.x,o.y,o.z)
 for j in 3:wood(c+Vector3((j-1)*.80,.06,0),Vector3(.16,.12,2.1),"94754f",j*4.1)
 var pt:=Color("2f6b52",.4)
 bb(c+Vector3(0,.55,0),Vector3(1.35,.80,1.35),pt,"tr_box",Z,.06)
 bb(c+Vector3(0,1.05,.10),Vector3(1.10,.30,1.0),pt,"tr_box",Z,.05)
 bb(c+Vector3(0,.60,0),Vector3(1.50,.08,1.50),pt,"tr_box",Z,.02)
 for i in 5:
  for k in [-1.,1.]:bb(c+Vector3(k*.70,.52,-.5+i*.25),Vector3(.10,.62,.03),pt,"tr_box",Z,.008)
 for k in [-1.,1.]:
  cyl(c+Vector3(.12*k,.66,k*.80),.20,.26,Color("6d7274",.7),"tr_metal",B,24)
  cyl(c+Vector3(.12*k,.66,k*.98),.085,.30,"b4b8ba","tr_metal",B,18)
  for i in 8:cyl(c+Vector3(.12*k+cos(i*TAU/8.)*.155,.66+sin(i*TAU/8.)*.155,k*.935),.016,.02,"8d9294","tr_metal",B,6)
 cyl(c+Vector3(.25,1.26,.1),.10,.14,"1c1e20","tr_trim",U,16)
 ring(c+Vector3(-.2,1.28,.1),.07,.016,"8d9294","tr_metal",X,14,6)
 bb(c+Vector3(-.76,.62,.1),Vector3(.012,.20,.32),"d8dadb","tr_metal",Z,.004)
 out["gear"]=item(o,"gear",Vector3(.75,.62,1.05),U*.62,4500.)
