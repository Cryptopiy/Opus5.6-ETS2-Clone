extends "res://geo.gd"
# Лофты, гнутые панели с закатанными кромками, точёные и гнутые детали для тягачей и прицепов
const AT={"plate_f":Rect2(0.00000,0.00000,0.38086,0.08057),"plate_t":Rect2(0.38281,0.00000,0.38086,0.08057),"s80":Rect2(0.76660,0.00000,0.08057,0.08057),"s90":Rect2(0.84961,0.00000,0.08057,0.08057),"len":Rect2(0.00000,0.08398,0.16113,0.09766),"tri":Rect2(0.16406,0.08398,0.09766,0.09766),"adr":Rect2(0.26367,0.08398,0.16113,0.12207),"flame":Rect2(0.42773,0.08398,0.12207,0.12207),"env":Rect2(0.55176,0.08398,0.12207,0.12207),"marker":Rect2(0.67676,0.08398,0.06348,0.25391),"chev":Rect2(0.74414,0.08398,0.25391,0.06348),"chevw":Rect2(0.74414,0.14941,0.25391,0.06348),"csc":Rect2(0.74414,0.21484,0.12695,0.09277),"xl":Rect2(0.87402,0.21484,0.12402,0.09277),"box_rear":Rect2(0.00000,0.21094,0.37109,0.27344),"box_side":Rect2(0.37500,0.21094,0.29297,0.07324),"high":Rect2(0.37500,0.28809,0.14648,0.09277),"diesel":Rect2(0.52539,0.28809,0.07324,0.04395),"def":Rect2(0.60156,0.28809,0.07324,0.04395),"bar":Rect2(0.52539,0.33594,0.07324,0.02930),"nostep":Rect2(0.60156,0.33594,0.07324,0.02930),"crate":Rect2(0.37500,0.38574,0.29297,0.09766),"tank":Rect2(0.00000,0.58398,0.73242,0.12695),"heavy":Rect2(0.00000,0.71484,0.73242,0.07324),"b540":Rect2(0.73730,0.58398,0.14648,0.04199),"b610":Rect2(0.73730,0.62891,0.14648,0.04199),"b480":Rect2(0.73730,0.67383,0.14648,0.04199),"unit":Rect2(0.88867,0.58398,0.10742,0.04199),"fleet":Rect2(0.00000,0.79199,0.43945,0.05859),"url":Rect2(0.00000,0.85449,0.43945,0.02930),"tape":Rect2(0.44922,0.79199,0.53711,0.03125),"hazard":Rect2(0.44922,0.82715,0.53711,0.02930),"interior":Rect2(0.44922,0.86035,0.10742,0.02930)}
const X=Vector3.RIGHT
static func materials():
 if mats.has("tr_paint"):return
 var gr=load("res://data/tr_grime.png")
 var art=load("res://data/tr_art.png")
 var dec=load("res://data/tr_decal.png")
 for k in ["paint","trim","metal","chrome","glass","rubber","cloth","steel","box","lamp","decal","wood"]:
  var m=shader("tr_"+k,{"grime":gr})
  if k in ["cloth","box"]:m.set_shader_parameter("art",art)
  if k in ["decal","rubber"]:m.set_shader_parameter("decal",dec)
  mats["tr_"+k]=m
 var web=load("res://data/wreck_glass.png")
 mats["wreck_pane"]=shader("wreck_pane",{"grime":gr,"web":web})
 mats["wreck_bag"]=shader("wreck_bag",{"grime":gr})
 mats["wreck_goods"]=shader("wreck_goods",{"grime":gr})
 mats["wreck_film"]=shader("wreck_film",{"grime":gr})
 mats["tr_glass"].set_shader_parameter("web",web)
 for k in mats:
  if k is String and (k.begins_with("tr_") or k.begins_with("wreck_")):mats[k].set_shader_parameter("dent_map",wreck_map())
 mats["tr_lamp"].set_shader_parameter("power",PackedFloat32Array([0,.4,0,0,.5,0,2.2,5,0,0]))
# Карта смятия 32x12: одна текстура на все материалы состава, пишет crash.gd
static func wreck_map()->ImageTexture:
 if not meshes.has("wreck_map"):meshes["wreck_map"]=ImageTexture.create_from_image(Image.create(32,12,false,Image.FORMAT_RGBAF))
 return meshes["wreck_map"]
static func wreck_send(buf:PackedFloat32Array):
 wreck_map().update(Image.create_from_data(32,12,false,Image.FORMAT_RGBAF,buf.to_byte_array()))
static func wreck_on(n:int):
 for k in mats:
  if not (k is String and mats[k] is ShaderMaterial):continue
  if k.begins_with("tr_") or k.begins_with("wreck_") or k.begins_with("c_"):
   if k.begins_with("c_"):mats[k].set_shader_parameter("dent_map",wreck_map())
   mats[k].set_shader_parameter("dent_n",n)
# Дешёвая коробка с мягкой фаской: 24 вершины, 44 треугольника
func bb(p:Vector3,s:Vector3,c,key:="tr_trim",rot=Z,rad:=.012):
 var h=part(key)
 var a:Basis=Basis.from_euler(rot) if rot is Vector3 else rot
 var col:Color=color(c)
 var e:Vector3=s*.5
 rad=minf(rad,minf(e.x,minf(e.y,e.z))*.9)
 var k:int=h.pt.size()
 var id:=PackedInt32Array()
 id.resize(24)
 var pts:=PackedVector3Array()
 var nor:=PackedVector3Array()
 var uvs:=PackedVector2Array()
 for ax in 3:
  for q in 8:
   var sg:=Vector3(1. if q&1 else -1.,1. if q&2 else -1.,1. if q&4 else -1.)
   var o:=sg*(e-Vector3.ONE*rad)
   o[ax]=sg[ax]*e[ax]
   var n:=Vector3.ZERO
   n[ax]=sg[ax]
   pts.append(p+a*o)
   nor.append(a*n)
   uvs.append(Vector2(o[(ax+1)%3]/s[(ax+1)%3]+.5,.5-o[(ax+2)%3]/s[(ax+2)%3]))
 h.pt.append_array(pts)
 h.norm.append_array(nor)
 h.uv.append_array(uvs)
 var cc:=PackedColorArray()
 cc.resize(24)
 cc.fill(col)
 h.col.append_array(cc)
 h.ix.append_array(_bbix(k))
static var BBIX:=PackedInt32Array()
static func _bbix(k:int)->PackedInt32Array:
 if BBIX.is_empty():
  var tri=func(i,j,l,out):
   # выбираем обход по внешней нормали куба
   var f=func(v):
    var ax=v/8
    var q=v%8
    var s=Vector3(1 if q&1 else -1,1 if q&2 else -1,1 if q&4 else -1)
    var o=s*.8
    o[ax]=s[ax]
    return o
   var A=f.call(i)
   var B1=f.call(j)
   var C=f.call(l)
   if (B1-A).cross(C-A).dot(A+B1+C)>0:BBIX.append_array([i,l,j])
   else:BBIX.append_array([i,j,l])
  for ax in 3:
   var u=1<<((ax+1)%3)
   var w=1<<((ax+2)%3)
   for sd in 2:
    var b0=ax*8+(sd<<ax)
    tri.call(b0,b0+u,b0+u+w,0)
    tri.call(b0,b0+u+w,b0+w,0)
   # рёбра вдоль оси ax: соединяют грани двух других осей
   var a1=(ax+1)%3
   var a2=(ax+2)%3
   for q1 in 2:
    for q2 in 2:
     var base=(q1<<a1)+(q2<<a2)
     var i0=a1*8+base
     var i1=a1*8+base+(1<<ax)
     var j0=a2*8+base
     var j1=a2*8+base+(1<<ax)
     tri.call(i0,i1,j1,0)
     tri.call(i0,j1,j0,0)
  for q in 8:tri.call(q,8+q,16+q,0)
 var r:=BBIX.duplicate()
 for i in r.size():r[i]+=k
 return r
# Лист по рядам точек, повтор точки даёт острую кромку. Нормаль = вдоль ряда x между рядами
func grid(rows:Array,c,key:="tr_trim",flip:=false,uvf:=Vector2.ZERO,loop:=false):
 var h=part(key)
 var n:=rows.size()
 var m:int=rows[0].size()
 var k:int=h.pt.size()
 var cols:=PackedColorArray()
 cols.resize(n*m)
 cols.fill(color(c))
 var nor:=PackedVector3Array()
 var uvs:=PackedVector2Array()
 var sg:=-1. if flip else 1.
 var runv:=0.
 for i in n:
  var row:PackedVector3Array=rows[i]
  var up:PackedVector3Array=rows[i-1] if i>0 else row
  var dn:PackedVector3Array=rows[i+1] if i<n-1 else row
  if i:runv+=row[m/2].distance_to(up[m/2])
  var runu:=0.
  for j in m:
   var p:=row[j]
   var l:=row[j-1] if j>0 else (row[m-2] if loop else p)
   var r:=row[j+1] if j<m-1 else (row[1] if loop else p)
   if p.distance_squared_to(l)<1e-9:l=p
   if p.distance_squared_to(r)<1e-9:r=p
   var u:=up[j]
   var d:=dn[j]
   if p.distance_squared_to(u)<1e-9:u=p
   if p.distance_squared_to(d)<1e-9:d=p
   var du:=r-l
   if du.length_squared()<1e-10:
    var o:PackedVector3Array=dn if i==0 else up
    du=(o[mini(j+1,m-1)]-o[maxi(j-1,0)])
   nor.append(du.cross(d-u).normalized()*sg)
   if j:runu+=p.distance_to(row[j-1])
   uvs.append(Vector2(float(j)/(m-1),float(i)/(n-1)) if uvf==Vector2.ZERO else Vector2(runu*uvf.x,runv*uvf.y))
 for row in rows:h.pt.append_array(row)
 h.norm.append_array(nor)
 h.uv.append_array(uvs)
 h.col.append_array(cols)
 var ix:=PackedInt32Array()
 for i in n-1:
  for j in m-1:
   var a:=k+i*m+j
   var b:=a+m
   if flip:ix.append_array(PackedInt32Array([a,a+1,b+1,a,b+1,b]))
   else:ix.append_array(PackedInt32Array([a,b+1,a+1,a,b,b+1]))
 h.ix.append_array(ix)
# Тело вращения. prof: (вдоль оси, радиус), обход по возрастанию оси даёт наружную сторону. cols: цвет на точку
func lathe(p:Vector3,axis:Vector3,prof:PackedVector2Array,c,key:="tr_metal",seg:=32,cols=null,uvs=null,wob:=Callable()):
 var h=part(key)
 var y:=axis.normalized()
 var x:=y.cross(Vector3.BACK if absf(y.z)<.98 else Vector3.RIGHT).normalized()
 var z:=x.cross(y)
 var m:=prof.size()
 var k:int=h.pt.size()
 var base:Color=color(c)
 var pn:=PackedVector2Array()
 var run:=PackedFloat32Array()
 var acc:=0.
 for i in m:
  var a:=prof[i-1] if i>0 and prof[i].distance_squared_to(prof[i-1])>1e-10 else prof[i]
  var b:=prof[i+1] if i<m-1 and prof[i].distance_squared_to(prof[i+1])>1e-10 else prof[i]
  var t:=(b-a).normalized()
  pn.append(Vector2(-t.y,t.x))
  if i:acc+=prof[i].distance_to(prof[i-1])
  run.append(acc)
 var P:=PackedVector3Array()
 var N:=PackedVector3Array()
 var T:=PackedVector2Array()
 var C:=PackedColorArray()
 var ix:=PackedInt32Array()
 for s in seg+1:
  var ph:=TAU*s/seg
  var d:=x*cos(ph)+z*sin(ph)
  for i in m:
   var q:=prof[i]
   if wob.is_valid():q=wob.call(q,ph,i)
   P.append(p+y*q.x+d*q.y)
   N.append(y*pn[i].x+d*pn[i].y)
   T.append(Vector2(float(s)/seg,run[i] if uvs==null else uvs[i]))
   C.append(base if cols==null else cols[i])
  if s:
   for i in m-1:
    if prof[i].distance_squared_to(prof[i+1])<1e-10:continue
    var a:=k+(s-1)*m+i
    var b:=a+m
    ix.append_array(PackedInt32Array([a,b+1,a+1,a,b,b+1]))
 h.pt.append_array(P)
 h.norm.append_array(N)
 h.uv.append_array(T)
 h.col.append_array(C)
 h.ix.append_array(ix)
# Гладкая кривая через точки
static func curve(p:Array,k:=5)->PackedVector3Array:
 var out:=PackedVector3Array()
 for i in p.size()-1:
  var a:Vector3=p[maxi(0,i-1)]
  var d:Vector3=p[mini(p.size()-1,i+2)]
  for j in k:out.append(p[i].cubic_interpolate(p[i+1],a,d,float(j)/k))
 out.append(p[-1])
 return out
func pipe(pts,r:float,c,key:="tr_trim",n:=8,caps:=true,flat:=1.):
 var m:int=pts.size()
 var rows:=[]
 var side:=Vector3.ZERO
 for i in m:
  var d:Vector3=(pts[mini(i+1,m-1)]-pts[maxi(i-1,0)]).normalized()
  if side==Vector3.ZERO:side=d.cross(U if absf(d.y)<.95 else B).normalized()
  side=(side-d*side.dot(d)).normalized()
  var w:=d.cross(side)
  var row:=PackedVector3Array()
  for j in n+1:
   var a:=TAU*j/n
   row.append(pts[i]+side*cos(a)*r+w*sin(a)*r*flat)
  rows.append(row)
 grid(rows,c,key,false,Vector2.ZERO,true)
 if caps:
  for e in [0,m-1]:
   var h=part(key)
   var k:int=h.pt.size()
   var d:Vector3=(pts[1]-pts[0]).normalized()*-1. if e==0 else (pts[m-1]-pts[m-2]).normalized()
   for j in n:h.v(rows[e][j],d,Vector2.ZERO,color(c))
   for j in range(1,n-1):
    if e==0:h.ix.append_array(PackedInt32Array([k,k+j,k+j+1]))
    else:h.ix.append_array(PackedInt32Array([k,k+j+1,k+j]))
# Призма: плоский контур (x,y) в базисе a, толщина по z в обе стороны; smooth: угол, до которого бок гладкий
func prism(poly:PackedVector2Array,p:Vector3,a:Basis,depth:float,c,key:="tr_trim",bev:=0.,smooth:=.5,caps:=3):
 var col:Color=color(c)
 var h=part(key)
 if Geometry2D.is_polygon_clockwise(poly):
  poly=poly.duplicate()
  poly.reverse()
 var m:=poly.size()
 var inset:=poly
 if bev>0.:
  inset=PackedVector2Array()
  for i in m:
   var e0:=(poly[i]-poly[i-1]).normalized()
   var e1:=(poly[(i+1)%m]-poly[i]).normalized()
   var n0:=Vector2(-e0.y,e0.x)
   var n1:=Vector2(-e1.y,e1.x)
   var b:=(n0+n1)
   inset.append(poly[i]+b/maxf(.35,b.length_squared()*.5)*bev)
 var tris:=Geometry2D.triangulate_polygon(inset)
 for sd in [1.,-1.]:
  if (sd>0. and not (caps&1)) or (sd<0. and not (caps&2)):continue
  var k:int=h.pt.size()
  for q in inset:h.v(p+a*Vector3(q.x,q.y,depth*.5*sd),a.z*sd,q,col)
  for i in range(0,tris.size(),3):
   var i0:=tris[i]
   var i1:=tris[i+1]
   var i2:=tris[i+2]
   var cw:=(inset[i1]-inset[i0]).cross(inset[i2]-inset[i0])<0.
   if cw==(sd>0.):h.ix.append_array(PackedInt32Array([k+i0,k+i1,k+i2]))
   else:h.ix.append_array(PackedInt32Array([k+i0,k+i2,k+i1]))
 var ew:=depth*.5-bev
 for i in m:
  var q0:=poly[i]
  var q1:=poly[(i+1)%m]
  if q0.distance_squared_to(q1)<1e-10:continue
  var t:=(q1-q0).normalized()
  var nn:=Vector2(t.y,-t.x)
  var tp:=(q0-poly[i-1]).normalized()
  var tn:=(poly[(i+2)%m]-q1).normalized()
  var na:=nn
  var nb:=nn
  if tp.dot(t)>cos(smooth):na=(nn+Vector2(tp.y,-tp.x)).normalized()
  if tn.dot(t)>cos(smooth):nb=(nn+Vector2(tn.y,-tn.x)).normalized()
  var k:int=h.pt.size()
  var A3:=a*Vector3(na.x,na.y,0)
  var B3:=a*Vector3(nb.x,nb.y,0)
  h.v(p+a*Vector3(q0.x,q0.y,ew),A3,Vector2(0,0),col)
  h.v(p+a*Vector3(q0.x,q0.y,-ew),A3,Vector2(0,1),col)
  h.v(p+a*Vector3(q1.x,q1.y,-ew),B3,Vector2(1,1),col)
  h.v(p+a*Vector3(q1.x,q1.y,ew),B3,Vector2(1,0),col)
  h.face(k,k+1,k+2,k+3)
  if bev>0.:
   for sd in [1.,-1.]:
    var z:float=depth*.5*sd
    var b:int=h.pt.size()
    var fa:Vector3=a.z*sd
    var i0:=inset[i]
    var i1:=inset[(i+1)%m]
    h.v(p+a*Vector3(q0.x,q0.y,ew*sd),A3,Vector2.ZERO,col)
    h.v(p+a*Vector3(q1.x,q1.y,ew*sd),B3,Vector2.ZERO,col)
    h.v(p+a*Vector3(i1.x,i1.y,z),fa,Vector2.ZERO,col)
    h.v(p+a*Vector3(i0.x,i0.y,z),fa,Vector2.ZERO,col)
    if sd>0.:h.face(b,b+1,b+2,b+3)
    else:h.face(b+3,b+2,b+1,b)
# Прямая вытяжка открытого или закрытого профиля от a до b (x вправо, y вверх), кромки острые
func rail(prof:PackedVector2Array,a:Vector3,b:Vector3,c,key:="tr_metal",up:=Vector3.UP,closed:=true,smooth:=.45):
 var d:=(b-a)
 var L:=d.length()
 d/=L
 var x:=up.cross(d).normalized()
 var bas:=Basis(x,d.cross(x),d)
 if closed:prism(prof,(a+b)*.5,bas,L,c,key,0.,smooth)
 else:
  var r0:=PackedVector3Array()
  var r1:=PackedVector3Array()
  for i in prof.size():
   for q in (1 if i==0 or i==prof.size()-1 else 2):
    r0.append(a+bas*Vector3(prof[i].x,prof[i].y,0))
    r1.append(b+bas*Vector3(prof[i].x,prof[i].y,0))
  grid([r0,r1],c,key)
# Сверхэллипсоид: e=1 шар, .3 скруглённый брусок
func sball(p:Vector3,s:Vector3,e:float,c,key:="tr_trim",rot=Z,n:=8,cut:=Callable()):
 var h=part(key)
 var a:Basis=Basis.from_euler(rot) if rot is Vector3 else rot
 var k:int=h.pt.size()
 var col:Color=color(c)
 var pw=func(v:float)->float:return signf(v)*pow(absf(v),e)
 var pn=func(v:float)->float:return signf(v)*pow(absf(v),2.-e)
 for j in n+1:
  var th:=PI*(float(j)/n-.5)
  for i in n*2+1:
   var ph:=PI*i/n
   var q:=Vector3(pw.call(cos(ph))*pw.call(cos(th)),pw.call(sin(th)),pw.call(sin(ph))*pw.call(cos(th)))
   var nn:=Vector3(pn.call(cos(ph))*pn.call(cos(th))/s.x,pn.call(sin(th))/s.y,pn.call(sin(ph))*pn.call(cos(th))/s.z)
   var o:=q*s
   if cut.is_valid():o=cut.call(o)
   h.v(p+a*o,a*nn.normalized(),Vector2(float(i)/(2*n),1.-float(j)/n),col)
   if i*j:
    var l:=k+j*(2*n+1)+i
    h.face(l-2*n-2,l-1,l,l-2*n-1)
# вытяжка замкнутого профиля с делением по длине: такая балка гнётся, а не остаётся доской
func loft(prof:PackedVector2Array,a:Vector3,b:Vector3,n:int,c,key:="tr_trim"):
 var d:=(b-a).normalized()
 var x:=U.cross(d).normalized() if absf(d.y)<.95 else X
 var y:=d.cross(x)
 var cw:=area(prof)<0.
 var rows:=[]
 for i in n+1:
  var o:=a.lerp(b,float(i)/n)
  var row:=PackedVector3Array()
  for j in prof.size()+1:
   var q:=prof[j%prof.size()]
   for e in 2:row.append(o+x*q.x+y*q.y)
  row.remove_at(0)
  row.remove_at(row.size()-1)
  rows.append(row)
 grid(rows,c,key,cw,Vector2.ZERO,true)
static func rect(w:float,h:float)->PackedVector2Array:
 return PackedVector2Array([Vector2(-w*.5,-h*.5),Vector2(w*.5,-h*.5),Vector2(w*.5,h*.5),Vector2(-w*.5,h*.5)])
# пластина с делением и рёбрами: центр, полуоси, глубина рёбер
func plate(p:Vector3,hx:Vector3,hy:Vector3,nx:int,ny:int,c,key:="tr_trim",rib:=0.,flip:=false):
 var rows:=[]
 var nn:=hx.cross(hy).normalized()
 for j in ny+1:
  var row:=PackedVector3Array()
  for i in nx+1:
   var u:=i*2./nx-1.
   var v:=j*2./ny-1.
   var e:=rib if (i/2)%2==0 and absf(v)<.86 and absf(u)<.94 else 0.
   row.append(p+hx*u+hy*v+nn*e)
  rows.append(row)
 grid(rows,c,key,flip)
func decal(name:String,p:Vector3,size:Vector2,rot=Z,c="ffffff"):
 var a:Basis=Basis.from_euler(rot) if rot is Vector3 else rot
 var r:Rect2=AT[name]
 var x:=a.x*size.x*.5
 var y:=a.y*size.y*.5
 # крупные наклейки делятся на клетки, чтобы ложиться на смятый металл
 var nx:=clampi(ceili(size.x/.09),1,14)
 var ny:=clampi(ceili(size.y/.09),1,8)
 for j in ny:
  for i in nx:
   var o:=p-x-y+x*2.*i/nx+y*2.*j/ny
   var ex:=x*2./nx
   var ey:=y*2./ny
   var t0:=r.position+r.size*Vector2(float(i)/nx,1.-float(j+1)/ny)
   var t1:=r.position+r.size*Vector2(float(i+1)/nx,1.-float(j)/ny)
   q(o,o+ex,o+ex+ey,o+ey,c,"tr_decal",t0,t1)
# плоская накладка: центр, полуоси x и y, лицом вдоль x cross y
func chip(p:Vector3,x:Vector3,y:Vector3,c,key:="tr_trim"):
 q(p-x-y,p+x-y,p+x+y,p-x+y,c,key)
func tape(p:Vector3,len_:float,w:float,rot,c):
 # отрезок светоотражающей ленты с сотами, вдоль локальной X
 var n:=maxi(1,ceili(len_/1.05))
 var a:Basis=Basis.from_euler(rot) if rot is Vector3 else rot
 var r:Rect2=AT["tape"]
 for i in n:
  var o:=p+a.x*(len_*((i+.5)/n-.5))
  var x:=a.x*len_/n*.5
  var y:=a.y*w*.5
  q(o-x-y,o+x-y,o+x+y,o-x+y,c,"tr_decal",r.position,r.end)
func hexnut(p:Vector3,axis:Vector3,r:float,len_:float,c,key:="tr_metal",cap:=true):
 cyl(p+axis*len_*.5,r,len_,c,key,axis,6,r*.93)
 if cap:cyl(p+axis*(len_+.004),r*.55,.010,c,key,axis,8,r*.42)
func bolts(list,axis:Vector3,r:float,c="8c9092",key:="tr_metal"):
 for p in list:cyl(p+axis*r*.35,r,r*.7,c,key,axis,6,r*.8)
static func fresh():return load("res://tr_kit.gd").new()
# Сдвигает накопленное к опорной точке и отдаёт меш
func mesh_at(o:Vector3):
 var tr:=Transform3D(Basis.IDENTITY,-o)
 for k in pool:pool[k].pt=tr*pool[k].pt
 return mesh()
# Отделяемая деталь: меш, опорная точка и крайние точки формы для расчёта падения
func keyed(o:Vector3)->Array:
 var dirs:=PackedVector3Array()
 for i in 26:
  var q:=i if i<13 else i+1
  dirs.append(Vector3(q%3-1,q/3%3-1,q/9-1).normalized())
 var best:=PackedFloat32Array()
 best.resize(26)
 best.fill(-1e9)
 var at:=PackedVector3Array()
 at.resize(26)
 for k in pool:
  var pt:PackedVector3Array=pool[k].pt
  var st:=maxi(1,pt.size()/260)
  for i in range(0,pt.size(),st):
   var p:=pt[i]
   for j in 26:
    var d:=p.dot(dirs[j])
    if d>best[j]:
     best[j]=d
     at[j]=p
 var keys:=PackedVector3Array()
 for p in at:
  if not keys.has(p-o):keys.append(p-o)
 return [mesh_at(o),o,keys]
# Плоский контур со скруглениями: pts, радиус числом либо массивом; шаг по длинным сторонам
static func rnd(pts,rad,step:=.1,q:=5)->PackedVector2Array:
 var n:int=pts.size()
 var out:=PackedVector2Array()
 var ends:=[]
 for i in n:
  var p:Vector2=pts[i]
  var a:Vector2=pts[i-1]
  var b:Vector2=pts[(i+1)%n]
  var r:float=rad[i] if rad is Array else rad
  var la:=p.distance_to(a)
  var lb:=p.distance_to(b)
  var u:=(a-p)/la
  var w:=(b-p)/lb
  var half:=acos(clampf(u.dot(w),-1.,1.))*.5
  if r<=0. or half>1.5:
   ends.append([p])
   continue
  var d:=minf(r/tan(half),minf(la,lb)*.48)
  var arc:=[]
  var cnt:=maxi(2,q)
  for k in cnt+1:
   var t:=float(k)/cnt
   arc.append((p+u*d)*(1.-t)*(1.-t)+p*2.*t*(1.-t)+(p+w*d)*t*t)
  ends.append(arc)
 for i in n:
  for v in ends[i]:out.append(v)
  var a:Vector2=ends[i][-1]
  var b:Vector2=ends[(i+1)%n][0]
  var c:=ceili(a.distance_to(b)/step)
  for k in range(1,c):out.append(a.lerp(b,float(k)/c))
 return out
static func inset(loop:PackedVector2Array,d:float)->PackedVector2Array:
 var s:=signf(area(loop))
 var o:=PackedVector2Array()
 var n:=loop.size()
 for i in n:
  var t:=(loop[(i+1)%n]-loop[i-1]).normalized()
  o.append(loop[i]+Vector2(-t.y,t.x)*s*d)
 return o
static func area(p:PackedVector2Array)->float:
 var a:=0.
 for i in p.size():a+=p[i-1].cross(p[i])
 return a*.5

# Поверхность кабины. Ряд таблицы: v, y, z передка, полуширина, радиус угла, выпуклость передка (тангенс)
# t: 0 середина передка, растёт к борту (x), после скругления идёт вдоль борта назад (z)
class Hull:
 var v0:=0.
 var cnt:=0
 var Y:=PackedFloat32Array()
 var F:=PackedFloat32Array()
 var W:=PackedFloat32Array()
 var R:=PackedFloat32Array()
 var K:=PackedFloat32Array()
 var DY:=PackedFloat32Array()
 var DF:=PackedFloat32Array()
 var DW:=PackedFloat32Array()
 var N:=Vector3.ZERO
 var relief:Callable
 func setup(tab:Array,rel:=Callable()):
  relief=rel
  v0=tab[0][0]
  var vmax:float=tab[-1][0]
  cnt=int((vmax-v0)*100.)+1
  var seg:=0
  for i in cnt:
   var v:=v0+i*.01
   while seg<tab.size()-2 and v>tab[seg+1][0]:seg+=1
   var a:Array=tab[seg]
   var b:Array=tab[seg+1]
   var p:Array=tab[maxi(0,seg-1)]
   var n:Array=tab[mini(tab.size()-1,seg+2)]
   var f:float=(v-a[0])/(b[0]-a[0])
   var o:=[]
   for c in range(1,6):o.append(cubic_interpolate_in_time(a[c],b[c],p[c],n[c],f,b[0]-a[0],p[0]-a[0],n[0]-a[0]) if p!=a and n!=b else lerpf(a[c],b[c],f))
   Y.append(o[0])
   F.append(o[1])
   W.append(o[2])
   R.append(o[3])
   K.append(o[4])
  for i in cnt:
   var a:=maxi(0,i-3)
   var b:=mini(cnt-1,i+3)
   var s:=100./(b-a)
   DY.append((Y[b]-Y[a])*s)
   DF.append((F[b]-F[a])*s)
   DW.append((W[b]-W[a])*s)
 func at(t:float,v:float,off:=0.)->Vector3:
  var g:=clampf((v-v0)*100.,0.,cnt-1.001)
  var i:=int(g)
  g-=i
  var f0:=lerpf(F[i],F[i+1],g)
  var w:=lerpf(W[i],W[i+1],g)
  var r:=lerpf(R[i],R[i+1],g)
  var k0:=lerpf(K[i],K[i+1],g)
  var al:=atan(k0)
  var x1:=w-r*(1.-sin(al))
  var a:=absf(t)
  var nx:=1.
  var nz:=0.
  var x:=w
  var z:=0.
  if a<=x1:
   var q:=a/x1
   x=a
   z=f0+k0*x1*.5*q*q
   var l:=1./sqrt(1.+k0*k0*q*q)
   nx=k0*q*l
   nz=-l
  else:
   var e:=a-x1
   var arc:=r*(PI*.5-al)
   var zc:=f0+k0*x1*.5+r*cos(al)
   if e<arc:
    var th:=al+e/r
    nx=sin(th)
    nz=-cos(th)
    x=w-r+r*nx
    z=zc+r*nz
   else:z=zc+e-arc
  var m:=lerpf(DW[i],DW[i+1],g)*nx+lerpf(DF[i],DF[i+1],g)*nz
  var dy:=maxf(lerpf(DY[i],DY[i+1],g),.02)
  if t<0.:
   x=-x
   nx=-nx
  N=Vector3(nx*dy,-m,nz*dy).normalized()
  var P:=Vector3(x,lerpf(Y[i],Y[i+1],g),z)
  if relief.is_valid():
   var h:float=relief.call(t,v)
   var hv:float=relief.call(t,v+.01)-h
   var ht:float=relief.call(t+.01,v)-h
   if h!=0. or hv!=0. or ht!=0.:
    var tv:=Vector3(0,1,0)
    tv=(tv-N*tv.dot(N)).normalized()
    var tt:=tv.cross(N)
    P+=N*h
    N=(N-tv*hv*100.-tt*ht*100.).normalized()
  return P+N*off
 # t для точки борта с координатой z
 func tz(z:float,v:float)->float:
  var i:=clampi(int((v-v0)*100.),0,cnt-1)
  var al:=atan(K[i])
  var x1:=W[i]-R[i]*(1.-sin(al))
  return x1+R[i]*(PI*.5-al)+z-(F[i]+K[i]*x1*.5+R[i]*cos(al))
# Сетка внутри контура loops[0] с отверстиями loops[1..] на поверхности sk; кромки закатаны внутрь
func patch(sk:Hull,loops:Array,step:float,c,key:="tr_paint",off:=0.,roll:=.007,depth:=.028,flip:=false,uvm:=0):
 var h=part(key)
 var col:Color=color(c)
 var k0:int=h.pt.size()
 var pts:=PackedVector2Array()
 var cell:=step*.6
 var used:={}
 for l in loops:
  for p:Vector2 in l:
   pts.append(p)
   var ci:=Vector2i((p/cell).floor())
   for dx in [-1,0,1]:
    for dy in [-1,0,1]:used[ci+Vector2i(dx,dy)]=true
 var outer:PackedVector2Array=loops[0]
 var lo:=outer[0]
 var hi:=outer[0]
 for p in outer:
  lo=lo.min(p)
  hi=hi.max(p)
 var nr:=ceili((hi.y-lo.y)/(step*.87))
 var nc:=ceili((hi.x-lo.x)/step)
 for i in range(1,nr):
  for j in nc+1:
   var p:=Vector2(lo.x+(j+(.5 if i&1 else 0.))*step,lo.y+(hi.y-lo.y)*i/nr)
   if used.has(Vector2i((p/cell).floor())) or not Geometry2D.is_point_in_polygon(p,outer):continue
   var ok:=true
   for q in range(1,loops.size()):
    if Geometry2D.is_point_in_polygon(p,loops[q]):
     ok=false
     break
   if ok:pts.append(p)
 var sg:=-1. if flip else 1.
 var sz:=hi-lo
 for p:Vector2 in pts:
  var P:Vector3=sk.at(p.x,p.y,off)
  h.v(P,sk.N*sg,p if uvm==1 else Vector2((p.x-lo.x)/sz.x,(hi.y-p.y)/sz.y),col)
 var tri:=Geometry2D.triangulate_delaunay(pts)
 var ix:=PackedInt32Array()
 for i in range(0,tri.size(),3):
  var a:=pts[tri[i]]
  var b:=pts[tri[i+1]]
  var d:=pts[tri[i+2]]
  var ar:=(b-a).cross(d-a)
  if absf(ar)<1e-7:continue
  var m:=(a+b+d)/3.
  if not Geometry2D.is_point_in_polygon(m,outer):continue
  var ok:=true
  for q in range(1,loops.size()):
   if Geometry2D.is_point_in_polygon(m,loops[q]):
    ok=false
    break
  if not ok:continue
  # спереди x растёт влево от зрителя: против часовой в (t,v) это по часовой снаружи
  if (ar>0.)!=flip:ix.append_array(PackedInt32Array([k0+tri[i],k0+tri[i+1],k0+tri[i+2]]))
  else:ix.append_array(PackedInt32Array([k0+tri[i],k0+tri[i+2],k0+tri[i+1]]))
 h.ix.append_array(ix)
 if roll<=0.:return
 var base:=k0
 for li in loops.size():
  var l:PackedVector2Array=loops[li]
  var n:=l.size()
  var s:=(1. if li==0 else -1.)*signf(area(l))
  var r0:int=h.pt.size()
  for i in n:
   var t2:=(l[(i+1)%n]-l[i-1]).normalized()
   var o2:=Vector2(t2.y,-t2.x)*s
   var P0:Vector3=sk.at(l[i].x,l[i].y,off)
   var N0:Vector3=sk.N
   var q:=l[i]+o2*roll
   var P1:Vector3=sk.at(q.x,q.y,off)
   var od:Vector3=(P1-P0).normalized()
   P1=P0+(P1-P0).normalized()*roll*.72-N0*roll*.28
   var P2:=P0+od*roll-N0*roll
   var P3:=P0+od*roll-N0*depth
   h.v(P1,(N0+od).normalized()*sg,Vector2(l[i].x,l[i].y),col)
   h.v(P2,od*sg,Vector2(l[i].x,l[i].y),col)
   h.v(P3,od*sg,Vector2(l[i].x,l[i].y),col)
  for i in n:
   var j:=(i+1)%n
   var a0:=base+i
   var b0:=base+j
   var a1:=r0+i*3
   var b1:=r0+j*3
   for e in 3:
    var p0:=a0 if e==0 else a1+e-1
    var q0:=b0 if e==0 else b1+e-1
    var p1:=a1+e
    var q1:=b1+e
    if (s>0.)!=flip:h.ix.append_array(PackedInt32Array([p0,p1,q1,p0,q1,q0]))
    else:h.ix.append_array(PackedInt32Array([p0,q1,p1,p0,q0,q1]))
  base+=n
# Профиль prof из (внутрь контура, наружу по нормали) вдоль замкнутого контура: уплотнители, ободки, стенки ниш
func rim(sk:Hull,l:PackedVector2Array,prof:Array,c,key:="tr_trim"):
 var n:=l.size()
 var s:=signf(area(l))
 var rows:=[]
 for i in n+1:
  var a:=l[i%n]
  var t:=(l[(i+1)%n]-l[(i-1+n)%n]).normalized()
  var o:=Vector2(-t.y,t.x)*s
  var row:=PackedVector3Array()
  for p in prof:
   var q:Vector2=a+o*p.x
   row.append(sk.at(q.x,q.y,p.y))
  rows.append(row)
 var fl:=s>0.
 # ряд идёт внутрь контура, контур против часовой в (t,v)
 grid(rows,c,key,not fl)
# Полоса с сечением prof (по v, наружу) вдоль пути (t,v)
func strip(sk:Hull,path:PackedVector2Array,prof:Array,c,key:="tr_trim",caps:=true):
 var rows:=[]
 for p in path:
  var row:=PackedVector3Array()
  for q in prof:row.append(sk.at(p.x,p.y+q.x,q.y))
  rows.append(row)
 grid(rows,c,key)
 if caps:
  for e in 2:
   var row:PackedVector3Array=rows[0 if e==0 else -1]
   var o:PackedVector3Array=rows[1 if e==0 else -2]
   var h=part(key)
   var k:int=h.pt.size()
   var mid:=Vector3.ZERO
   for p in row:mid+=p/row.size()
   var d:=(mid-(o[0]+o[row.size()/2])*.5).normalized()
   h.v(mid,d,Vector2.ZERO,color(c))
   for p in row:h.v(p,d,Vector2.ZERO,color(c))
   for i in range(1,row.size()):
    var cw:=(row[i-1]-mid).cross(row[i]-mid).dot(d)<0.
    if cw:h.ix.append_array(PackedInt32Array([k,k+i,k+i+1]))
    else:h.ix.append_array(PackedInt32Array([k,k+i+1,k+i]))
static func line2(a:Vector2,b:Vector2,n:int)->PackedVector2Array:
 var o:=PackedVector2Array()
 for i in n+1:o.append(a.lerp(b,float(i)/n))
 return o
# Буквы марки из штрихов: свой широкий рисунок
const GLYPH={"F":[[0,0,0,1],[0,1,.86,1],[0,.5,.7,.5]],"A":[[0,0,.42,1],[.42,1,.58,1],[.58,1,1,0],[.16,.33,.84,.33]],"L":[[0,1,0,0],[0,0,.82,0]],"K":[[0,0,0,1],[0,.42,.86,1],[.3,.62,.92,0]],"V":[[0,1,.44,0],[.44,0,.56,0],[.56,0,1,1]],"R":[[0,0,0,1],[0,1,.72,1],[.72,1,.88,.84],[.88,.84,.88,.62],[.88,.62,.72,.46],[.72,.46,0,.46],[.5,.46,.94,0]],"D":[[0,0,0,1],[0,1,.62,1],[.62,1,.92,.72],[.92,.72,.92,.28],[.92,.28,.62,0],[.62,0,0,0]],"E":[[0,0,0,1],[0,1,.82,1],[0,.5,.7,.5],[0,0,.82,0]],"Y":[[0,1,.48,.46],[.48,.46,.96,1],[.48,.46,.48,0]]}
func badge(sk:Hull,word:String,cx:float,cy:float,hh:float,gap:float,w:float,c,key:="tr_chrome",lift:=.004):
 var gw:=hh*1.12
 var tot:=word.length()*gw+(word.length()-1)*gap
 for i in word.length():
  # слева направо для зрителя спереди: x убывает
  var x0:=cx+tot*.5-i*(gw+gap)
  for s in GLYPH[word[i]]:
   var a:=Vector2(x0-s[0]*gw,cy+(s[1]-.5)*hh)
   var b:=Vector2(x0-s[2]*gw,cy+(s[3]-.5)*hh)
   var d:=(b-a).normalized()
   var o:=Vector2(-d.y,d.x)*w*.5
   a-=d*w*.5
   b+=d*w*.5
   var rows:=[]
   for e in [a,b]:
    var row:=PackedVector3Array()
    for q in [[1.,0.],[1.,.010],[1.,.010],[.55,.017],[.55,.017],[-.55,.017],[-.55,.017],[-1.,.010],[-1.,.010],[-1.,0.]]:
     var z:Vector2=e+o*q[0]
     row.append(sk.at(z.x,z.y,lift+q[1]))
    rows.append(row)
   grid(rows,c,key,true)
