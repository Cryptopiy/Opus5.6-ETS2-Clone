extends RefCounted
# Грузовой порт Нордкай, s 23800..30000. Причал справа (кромка d=55.4, рельсы кранов 34.2 и 52.2), склады и двор слева.
# build(parent,start,rng,act) строит участок 192 м и возвращает точки света [[позиция,цвет,сила,радиус,начало затухания по расстоянию],...]
# move(node,mode,param,base,clk) двигает узлы, которые build передал в act
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
const People=preload("res://people.gd")
const F=preload("res://fixtures.gd")
const U=Vector3.UP
const X=Vector3.RIGHT
const B=Vector3.BACK
const Z=Vector3.ZERO
const BA=Basis.IDENTITY
const QUAY=55.4
const RAIL0=34.2
const RAIL1=52.2
const CRANE=43.2
const HC=2.896
# краска линий: 0..9 с логотипом, дальше безымянные
const LINE=["1d3f68","8a2b22","2f5b42","c05a22","6b3324","8f979a","356a94","d5d5ce","5c1f25","3b7672"]
const LIT=Color(1.,.80,.50,.16)
const PLAIN=["7a3a28","2c4a6e","6d2f27","8a8d89","345b46","b4552a","70402d","27405c"]
static func setup():
 F.setup()
static func climate(wet,rain,snow,clk,lit):
 F.climate(wet,rain,snow,clk,lit)
static func apron():
 F.setup()
 return G.mats["pgrd"]
static func fab(key,fn:Callable):
 return F.once("fab_"+key,func():
  var g=G.new()
  fn.call(g)
  return g.pool)
static func made(key,fn:Callable):
 return F.once("mesh_"+key,func():
  var g=G.new()
  fn.call(g)
  return g.mesh())
# копия заготовки в общую сетку участка
static func stamp(g,pool,xf:Transform3D):
 var nx=Transform3D(xf.basis.orthonormalized(),Z)
 for m in pool:
  var a=pool[m]
  var h=g.part(m)
  var k=h.pt.size()
  h.pt.append_array(xf*a.pt)
  h.norm.append_array(nx*a.norm)
  h.uv.append_array(a.uv)
  h.col.append_array(a.col)
  if k==0:h.ix.append_array(a.ix)
  else:
   var n=h.ix.size()
   var src=a.ix
   var dst=h.ix
   dst.resize(n+src.size())
   for i in src.size():dst[n+i]=src[i]+k
   h.ix=dst
static func at(p,yaw=0.)->Transform3D:
 return Transform3D(Basis(U,yaw),p)

# ---------- контейнеры: полная сетка с гофрой и упрощённый уровень в той же поверхности
static func cq(h,a,b,c,d,kind,l,u0=0.,v0=0.,ao=1.,flip=false):
 var n=(b-a).cross(d-a).normalized()
 var i=h.pt.size()
 var u=a.distance_to(b)
 var v=a.distance_to(d)
 var k=Color(ao,ao,ao)
 h.pt.append_array(PackedVector3Array([a,b,c,d]))
 h.norm.append_array(PackedVector3Array([n,n,n,n]))
 h.uv.append_array(PackedVector2Array([Vector2(u0,v0),Vector2(u0+u,v0),Vector2(u0+u,v0+v),Vector2(u0,v0+v)]))
 h.extra.append_array(PackedVector2Array([Vector2(kind,l),Vector2(kind,l),Vector2(kind,l),Vector2(kind,l)]))
 h.col.append_array(PackedColorArray([k,k,k,k]))
 h.ix.append_array(PackedInt32Array([i,i+2,i+1,i,i+3,i+2]))
static func cb(h,c,s,kind,l,ao=1.,skip=[]):
 # коробка без фаски, грани из skip не строятся
 var e=s*.5
 var q=[
  [Vector3(e.x,-e.y,e.z),Vector3(e.x,-e.y,-e.z),Vector3(e.x,e.y,-e.z),Vector3(e.x,e.y,e.z)],
  [Vector3(-e.x,-e.y,-e.z),Vector3(-e.x,-e.y,e.z),Vector3(-e.x,e.y,e.z),Vector3(-e.x,e.y,-e.z)],
  [Vector3(-e.x,e.y,e.z),Vector3(e.x,e.y,e.z),Vector3(e.x,e.y,-e.z),Vector3(-e.x,e.y,-e.z)],
  [Vector3(-e.x,-e.y,-e.z),Vector3(e.x,-e.y,-e.z),Vector3(e.x,-e.y,e.z),Vector3(-e.x,-e.y,e.z)],
  [Vector3(-e.x,-e.y,e.z),Vector3(e.x,-e.y,e.z),Vector3(e.x,e.y,e.z),Vector3(-e.x,e.y,e.z)],
  [Vector3(e.x,-e.y,-e.z),Vector3(-e.x,-e.y,-e.z),Vector3(-e.x,e.y,-e.z),Vector3(e.x,e.y,-e.z)]]
 for i in 6:
  if i in skip:continue
  var a=q[i]
  cq(h,c+a[0],c+a[1],c+a[2],c+a[3],kind,l,0.,.6,ao)
const W=1.219
# level: 0 полная, 1 гладкие борта и подробные двери, 2 упрощённая
static func boxmesh(L,sort="dry",level=0):
 return F.once("box%s%d%d"%[sort,int(L),level],func():
  var lite=level==2
  var h=G.Part.new()
  var half=L*.5
  var share=PackedInt32Array()
  # общая часть обоих уровней: рама, крыша, глухой торец, двери
  for k in [-1.,1.]:
   for z in [-1.,1.]:cb(h,Vector3(k*(W-.075),HC*.5,z*(half-.075)),Vector3(.15,HC-.22,.15),4.,L,1.,[2,3])
   cb(h,Vector3(k*(W-.045),.10,0),Vector3(.085,.16,L-.3),4.,L,.95,[4,5])
   cb(h,Vector3(k*(W-.035),HC-.055,0),Vector3(.07,.10,L-.3),4.,L,1.,[3,4,5])
  for z in [-1.,1.]:
   cb(h,Vector3(0,.10,z*(half-.05)),Vector3(W*2.-.3,.18,.10),4.,L,.95,[0,1])
   cb(h,Vector3(0,HC-.065,z*(half-.05)),Vector3(W*2.-.3,.12,.10),4.,L,1.,[0,1])
  if sort!="tank":
   cq(h,Vector3(-W+.05,HC-.03,half-.08),Vector3(W-.05,HC-.03,half-.08),Vector3(W-.05,HC-.03,-half+.08),Vector3(-W+.05,HC-.03,-half+.08),3.,L)
   # двери на +Z, глухая стенка на -Z
   cq(h,Vector3(-W+.13,.17,half-.055),Vector3(W-.13,.17,half-.055),Vector3(W-.13,HC-.11,half-.055),Vector3(-W+.13,HC-.11,half-.055),1.,W*2.-.26,0.,0.)
   if sort=="dry":cq(h,Vector3(W-.13,.17,-half+.05),Vector3(-W+.13,.17,-half+.05),Vector3(-W+.13,HC-.11,-half+.05),Vector3(W-.13,HC-.11,-half+.05),11.,W*2.-.26)
   else:
    # холодильный агрегат: рама, решётки, вентилятор
    cq(h,Vector3(W-.13,.17,-half+.12),Vector3(-W+.13,.17,-half+.12),Vector3(-W+.13,HC-.11,-half+.12),Vector3(W-.13,HC-.11,-half+.12),8.,W*2.-.26)
    cb(h,Vector3(0,1.36,-half+.09),Vector3(1.9,.06,.09),5.,L)
    cb(h,Vector3(.0,.62,-half+.09),Vector3(1.9,.06,.09),5.,L)
  else:
   # цистерна в раме
   var n=20 if not lite else 12
   var pr=[[-half+.32,.55],[-half+.42,.95],[-half+.62,1.10],[half-.62,1.10],[half-.42,.95],[half-.32,.55]]
   for i in pr.size()-1:
    for j in n:
     var f0=TAU*j/n
     var f1=TAU*(j+1)/n
     var a=Vector3(cos(f0),sin(f0),0)
     var b=Vector3(cos(f1),sin(f1),0)
     var o=U*1.42
     var k0=h.pt.size()
     cq(h,o+a*pr[i][1]+B*pr[i][0],o+b*pr[i][1]+B*pr[i][0],o+b*pr[i+1][1]+B*pr[i+1][0],o+a*pr[i+1][1]+B*pr[i+1][0],9.,L)
     var sl=(pr[i][1]-pr[i+1][1])/max(.01,pr[i+1][0]-pr[i][0])
     for w in 4:
      h.norm[k0+w]=((a if w==0 or w==3 else b)+B*sl).normalized()
      h.uv[k0+w]=Vector2([f0,f1,f1,f0][w]*1.1,pr[i+(1 if w>1 else 0)][0]+half)
     h.ix.resize(h.ix.size()-6)
     h.ix.append_array(PackedInt32Array([k0,k0+1,k0+2,k0,k0+2,k0+3]))
    cq(h,Vector3(-.55,.9,half-.32),Vector3(.55,.9,half-.32),Vector3(.55,1.95,half-.32),Vector3(-.55,1.95,half-.32),9.,L)
    cq(h,Vector3(.55,.9,-half+.32),Vector3(-.55,.9,-half+.32),Vector3(-.55,1.95,-half+.32),Vector3(.55,1.95,-half+.32),9.,L)
   for z in [-1.,1.]:
    for k in [-1.,1.]:
     var p=Vector3(k*(W-.08),.2,z*(half-.08))
     strut(h,p,Vector3(0.,1.42-1.1,z*(half-.35)),.07,L)
     strut(h,Vector3(k*(W-.08),HC-.1,z*(half-.08)),Vector3(0.,2.5,z*(half-.35)),.07,L)
   cb(h,Vector3(0,2.60,0),Vector3(.52,.03,L-.8),5.,L)
  share=h.ix.duplicate()
  var lod=PackedInt32Array()
  if sort!="tank":
   # борта: гладкий уровень
   h.ix=PackedInt32Array()
   var kind=10. if sort=="dry" else 7.
   var x=W-.022 if sort=="dry" else W-.012
   for k in [-1.,1.]:cq(h,Vector3(k*x,.17,k*(half-.15)),Vector3(k*x,.17,-k*(half-.15)),Vector3(k*x,HC-.10,-k*(half-.15)),Vector3(k*x,HC-.10,k*(half-.15)),kind,L,.15,.17)
   lod=h.ix.duplicate()
  h.ix=PackedInt32Array()
  if not lite:
   if level==1:h.ix=lod.duplicate()
   elif sort=="dry":
    # трапеция гофры ISO: шаг 278 мм, глубина 36 мм
    var n=int(round((L-.30)/.278))
    var p=(L-.30)/n
    for k in [-1.,1.]:
     var o=W-.010
     var q=W-.046
     for i in n:
      var u=.15+i*p
      var S=[[0.,o],[.26*p,o],[.50*p,q],[.75*p,q],[p,o]]
      for e in 4:
       var u0=u+S[e][0]
       var u1=u+S[e+1][0]
       var z0=k*(half-u0)
       var z1=k*(half-u1)
       cq(h,Vector3(k*S[e][1],.17,z0),Vector3(k*S[e+1][1],.17,z1),Vector3(k*S[e+1][1],HC-.10,z1),Vector3(k*S[e][1],HC-.10,z0),0.,L,u0,.17,[1.,.92,.74,.92][e])
   elif sort=="reefer":
    h.ix=lod.duplicate()
    for i in 4:
     var f=[Vector2(-.45,2.1),Vector2(.45,2.1),Vector2(-.45,.95),Vector2(.45,.95)][i]
     if i<2:
      for t in 2:cb(h,Vector3(f.x,f.y,-half+.09),Vector3([.62,.05][t],[.05,.62][t],.04),5.,L)
   if sort!="tank":
    # запорные штанги, кулачки, рукояти, петли
    var zd=half-.022
    for x in [-.93,-.30,.30,.93]:
     for e in 4:
      var a0=PI*(e/3.)
      var a1=PI*((e+1)/3.)
      if e<3:cq(h,Vector3(x+cos(a1)*.019,.10,zd+sin(a1)*.019),Vector3(x+cos(a0)*.019,.10,zd+sin(a0)*.019),Vector3(x+cos(a0)*.019,HC-.05,zd+sin(a0)*.019),Vector3(x+cos(a1)*.019,HC-.05,zd+sin(a1)*.019),5.,L)
     for y in [.16,HC-.12]:cb(h,Vector3(x,y,zd),Vector3(.13,.075,.06),5.,L,.8,[5])
     for y in [.62,1.02,1.65,2.25]:cb(h,Vector3(x,y,zd-.005),Vector3(.10,.055,.05),4.,L,.85,[5])
     cb(h,Vector3(x+.15*signf(x)*(-1. if abs(x)>.5 else 1.),1.06,zd+.018),Vector3(.33,.035,.018),5.,L,1.,[5])
    for k in [-1.,1.]:
     for y in [.36,1.05,1.80,2.52]:cb(h,Vector3(k*(W-.115),y,half-.018),Vector3(.12,.11,.035),4.,L,.9,[5])
   # фитинги с овальными окнами
   for k in ([-1.,1.] if level==0 else []):
    for z in [-1.,1.]:
     for y in [.059,HC-.059]:
      var c=Vector3(k*(W-.079),y,z*(half-.087))
      cb(h,c,Vector3(.170,.124,.186),6.,L)
      hole(h,c+Vector3(k*.0865,0,0),Vector3(0,0,-k),U,.040,.030,L)
      hole(h,c+Vector3(0,0,z*.0945),Vector3(z,0,0),U,.034,.032,L)
      if y>1.:hole(h,c+Vector3(0,.0635,0),X,-B,.032,.055,L)
  var det=h.ix
  var full=share.duplicate()
  full.append_array(det)
  var small=share.duplicate()
  small.append_array(lod)
  var ar=[]
  ar.resize(Mesh.ARRAY_MAX)
  ar[Mesh.ARRAY_VERTEX]=h.pt
  ar[Mesh.ARRAY_NORMAL]=h.norm
  ar[Mesh.ARRAY_TEX_UV]=h.uv
  ar[Mesh.ARRAY_TEX_UV2]=h.extra
  ar[Mesh.ARRAY_COLOR]=h.col
  ar[Mesh.ARRAY_INDEX]=small if lite else full
  var m=ArrayMesh.new()
  if lite or sort=="tank":m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
  else:m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar,[],{.024:small})
  m.surface_set_material(0,G.mats["pbox"])
  return m)
static func strut(h,a,b,w,l):
 var d=(b-a).normalized()
 var s=d.cross(U).normalized()*w*.5
 var t=s.cross(d)
 var C=[a-s-t,a+s-t,a+s+t,a-s+t]
 var D=b-a
 for k in 4:cq(h,C[(k+1)%4],C[k],C[k]+D,C[(k+1)%4]+D,4.,l)
static func hole(h,c,r,u,rx,ry,l):
 var i0=h.pt.size()
 var n=r.cross(u)
 for k in 8:
  var f=TAU*k/8.
  h.pt.append(c+r*cos(f)*rx+u*sin(f)*ry)
  h.norm.append(n)
  h.uv.append(Vector2(1.,1.))
  h.extra.append(Vector2(6.,l))
  h.col.append(Color(.02,.02,.02))
  if k>1:h.ix.append_array(PackedInt32Array([i0,i0+k,i0+k-1]))
static func row(rows,xf:Transform3D,col:Color,cust:Color):
 var b=xf.basis
 var o=xf.origin
 rows.append_array(PackedFloat32Array([b.x.x,b.y.x,b.z.x,o.x,b.x.y,b.y.y,b.z.y,o.y,b.x.z,b.y.z,b.z.z,o.z,col.r,col.g,col.b,1.,cust.r,cust.g,cust.b,cust.a]))
static func multi(m,rows):
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.use_colors=true
 mm.use_custom_data=true
 mm.mesh=m
 mm.instance_count=rows.size()/20
 mm.buffer=rows
 return mm
static func scatter(parent,m,rows,limit=1500.):
 if rows.size()==0:return
 var n=MultiMeshInstance3D.new()
 n.multimesh=multi(m,rows)
 n.visibility_range_end=limit
 parent.add_child(n)
 return n
static func copies(parent,m,pts,limit):
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.mesh=m
 mm.instance_count=pts.size()
 for i in pts.size():mm.set_instance_transform(i,Transform3D(BA,pts[i]))
 var n=MultiMeshInstance3D.new()
 n.multimesh=mm
 n.visibility_range_end=limit
 parent.add_child(n)
 return n
static func skin(rng,sort="dry"):
 # [краска, custom(зерно, линия, износ, без логотипа)]
 var wear=pow(rng.randf(),1.8)*.95
 var line=rng.randi()%10
 var c
 var bare=0.
 if sort=="reefer":
  c=Color("d9dad5")
  wear*=.55
 elif sort=="tank":
  c=Color(["c9ccca","a4aaab","d5d6d2"][rng.randi()%3])
  wear*=.7
 elif rng.randf()<.42:
  c=Color(PLAIN[rng.randi()%PLAIN.size()])
  bare=1.
 else:c=Color(LINE[line])
 c=c.lightened(rng.randf()*.07).darkened(rng.randf()*.12)
 c.h=fposmod(c.h+rng.randfn(0.,.006),1.)
 return [c,Color(rng.randf(),float(line),wear,bare)]
# штабель: Y словарь вид->строки, прямоугольник рядов вдоль дороги. hot(r,b) даёт высоту
static func block(Y,shade,rng,s0,d0,rows,bays,hot:Callable,hero=true,pitch=12.62,lane=2.62):
 var H=[]
 var front=0 if d0>0. else rows-1
 for r in rows:
  var a=[]
  for b in bays:a.append(int(hot.call(r,b)))
  H.append(a)
 for r in rows:
  for b in bays:
   var n=H[r][b]
   if n==0:continue
   var s=s0+b*pitch
   var d=d0+r*lane
   var twin=rng.randf()<.16
   var family=skin(rng)
   var y=[0.,0.]
   if shade!=null:
    var c=R.at(s,d,.022)
    shade.q(c+Vector3(-1.95,0,7.3),c+Vector3(1.95,0,7.3),c+Vector3(1.95,0,-7.3),c+Vector3(-1.95,0,-7.3),Color.WHITE,"shadow")
   for h in n:
    var hid=r>0 and r<rows-1 and b>0 and b<bays-1 and h<n-1 and H[r-1][b]>h and H[r+1][b]>h and H[r][b-1]>h and H[r][b+1]>h
    for t in (2 if twin else 1):
     var sort="dry"
     var f=rng.randf()
     if f<.07 and not twin:sort="reefer"
     elif f<.16 and twin and h==n-1:sort="tank"
     var k=skin(rng,sort) if sort!="dry" or rng.randf()<.70 else [family[0],Color(rng.randf(),family[1].g,family[1].b*rng.randf_range(.7,1.2),family[1].a)]
     var sy=1. if sort!="dry" or rng.randf()<.62 else .8945
     var p=R.at(s+((t-.5)*6.1 if twin else 0.)+rng.randfn(0,.02),d+rng.randfn(0,.022),.012+y[t])
     y[t]+=HC*sy
     if hid:continue
     var yaw=(PI if rng.randf()<.5 else 0.)+rng.randfn(0,.003)
     var lv=0 if hero and r==front else (1 if b==0 and hero else 2)
     if sort!="dry":lv=0
     elif twin and lv==1:lv=0
     var key=("c20" if twin else "c40")+sort+(("a" if fposmod(s,192.)<96. else "b") if lv==0 and sort=="dry" else "")+str(lv)
     if not Y.has(key):Y[key]=PackedFloat32Array()
     row(Y[key],Transform3D(Basis(U,yaw)*Basis.from_scale(Vector3(1,sy,1)),p),k[0],k[1])
static func pour(parent,Y):
 var shadow=PackedFloat32Array()
 for key in Y:
  var L=6.058 if key.begins_with("c20") else 12.192
  var sort="reefer" if "reefer" in key else ("tank" if "tank" in key else "dry")
  var mi=scatter(parent,boxmesh(L,sort,int(key.right(1))),Y[key])
  if mi!=null:mi.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  # тень даёт один гладкий ящик на 20 см меньше корпуса: без муара при низком солнце и дешевле
  var src=Y[key]
  var k=L/12.192
  for i in range(0,src.size(),20):
   shadow.append_array(src.slice(i,i+12))
   var j=shadow.size()-12
   for q in [2,6,10]:shadow[j+q]*=k
 if shadow.size()==0:return
 var mm=MultiMesh.new()
 mm.transform_format=MultiMesh.TRANSFORM_3D
 mm.mesh=made("caster",func(g):g.b(U*1.44,Vector3(1.98,2.72,11.8),"808080","enamel"))
 mm.instance_count=shadow.size()/12
 mm.buffer=shadow
 var c=MultiMeshInstance3D.new()
 c.multimesh=mm
 c.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
 c.visibility_range_end=400.
 parent.add_child(c)

# ---------- колёса и мелочь
static func wheel(g,c,r,w,hub="9a9d9e",ax=X,n=18,m="enamel"):
 var rg=[]
 var bas=F.frame(ax)
 for q in [[-.5,.60],[-.5,.90],[-.40,.985],[.40,.985],[.5,.90],[.5,.60]]:rg.append(F.ring(F.circle(r*q[1],n),c+ax*w*q[0],1.,1.,bas))
 F.loft(g,rg,F.RUB,m,true,false,false,.55)
 for k in [-1.,1.]:
  var h=[]
  for q in [[.44,.61],[.30,.56],[.20,.34],[.30,.20],[.34,.02]]:h.append(F.ring(F.circle(r*q[1],n),c+ax*w*q[0]*k,1.,1.,Basis(bas.x*k,bas.y,bas.z*k)))
  F.loft(g,h,F.paint(hub,.35),"enamel",true,false,false,.5)
static func cone(g):
 F.cbox(g,U*.02,Vector3(.38,.04,.38),F.paint("d2491a",.1),"enamel",BA,.012)
 var y=[0.04,.24,.38,.50,.60,.75]
 var c=["d9501c","ecebe4","d9501c","ecebe4","d9501c"]
 for i in 5:F.pipe(g,U*y[i],U*y[i+1],.150*(1.-y[i]/.90),F.paint(c[i],.08),"enamel",10,.150*(1.-y[i+1]/.90),i==4)
static func barrel(g,col="2c5a86"):
 var rr=[]
 for q in [[0.,.27],[.02,.29],[.28,.29],[.295,.302],[.31,.29],[.57,.29],[.585,.302],[.60,.29],[.86,.29],[.88,.27]]:rr.append(F.flat(F.circle(q[1],14),U*q[0]))
 F.loft(g,rr,F.paint(col,.75),"enamel",true,false,false,.8)
 F.disc(g,U*.865,U,.27,F.paint(col,.9),"enamel",14)
static func pallet(g,y=0.):
 var c=F.paint("8d6f4b",.0)
 for k in [-.5,0.,.5]:F.bar(g,Vector3(k,y+.05,-.4),Vector3(k,y+.05,.4),.10,.09,c)
 for k in 5:F.bar(g,Vector3(-.6,y+.115,-.36+k*.18),Vector3(.6,y+.115,-.36+k*.18),.10,.022,c)
static func pallets(g):
 for k in 7:pallet(g,k*.145)
static func goods(g):
 pallet(g)
 F.cbox(g,U*.72,Vector3(1.16,1.18,.78),F.paint("b9b4a2",.0),"enamel",BA,.03)
 for k in [-.28,.28]:F.bar(g,Vector3(k,.13,.395),Vector3(k,1.32,.395),.03,.006,F.paint("22324a",.0),"enamel",B)
static func guard(g):
 var y=[0.,.25,.5,.75,1.0]
 for i in 4:F.pipe(g,U*y[i],U*y[i+1],.085,F.paint("e2aa1a" if i%2 else "1d1d1e",.35),"enamel",10,-1.,i==3)
static func mooring(g):
 # швартовный кнехт с грибком, слегка наклонён к двору
 var rr=[]
 for q in [[0.,.46,0.],[.06,.46,0.],[.07,.30,0.],[.42,.235,.02],[.55,.26,.05],[.62,.40,.10],[.72,.42,.12],[.80,.30,.12]]:rr.append(F.flat(F.circle(q[1],16),Vector3(-q[2],q[0],0),1.,1.25 if q[0]>.5 else 1.))
 F.loft(g,rr,F.paint("d9a417",.75),"enamel",true,false,true,.6)
 for k in 8:F.pipe(g,Vector3(cos(TAU*k/8.)*.39,.05,sin(TAU*k/8.)*.39),Vector3(cos(TAU*k/8.)*.39,.11,sin(TAU*k/8.)*.39),.035,F.paint("4a3a2c",.9),"enamel",6,-1.,true)
static func tyre(g):
 # шина на цепях под кромкой причала, плоскость YZ, центр в нуле
 var rg=[]
 var n=20
 for j in n+1:
  var f=TAU*j/n
  var o=Vector3(0,cos(f),sin(f))
  var r=PackedVector3Array()
  for q in [Vector2(-.17,.36),Vector2(-.20,.52),Vector2(-.13,.62),Vector2(.13,.62),Vector2(.20,.52),Vector2(.17,.36)]:r.append(o*q.y+X*q.x)
  rg.append(r)
 F.loft(g,rg,F.RUB,"enamel",false,false,false,.55)
 for k in [-1.,1.]:F.pipe(g,Vector3(0,.42,k*.35),Vector3(-.16,1.75,k*.62),.022,F.paint("5a4434",.9),"enamel",4)
static func buffer(g):
 # отбойное устройство: стальной щит с пластиком на резиновых цилиндрах
 F.cbox(g,Vector3(.95,0,0),Vector3(.16,3.4,1.9),F.paint("2b2f33",.6),"enamel",BA,.05)
 F.cbox(g,Vector3(1.05,0,0),Vector3(.07,3.2,1.7),F.paint("38536e",.05),"enamel",BA,.03)
 for y in [-.85,.85]:F.pipe(g,Vector3(0,y,0),Vector3(.9,y,0),.42,F.RUB,"enamel",14,.52)
 for k in [-1.,1.]:F.pipe(g,Vector3(.92,1.6,k*.8),Vector3(0,2.3,k*1.1),.025,F.paint("5a4434",.9),"enamel",4)

# ---------- погрузчики
static func cabin(g,p,s,frame_,k=.72):
 # остеклённая кабина: стойки, стёкла, крыша, k сужение кверху
 var e=s*.5
 var lo=[Vector3(e.x,0,e.z),Vector3(-e.x,0,e.z),Vector3(-e.x,0,-e.z),Vector3(e.x,0,-e.z)]
 var hi=[]
 for v in lo:hi.append(Vector3(v.x*.90,s.y,v.z*k))
 for i in 4:
  var j=(i+1)%4
  F.bar(g,p+lo[i],p+hi[i],.09,.09,frame_)
  F.quad(g,p+lo[j]*.985+U*.5*s.y*.55,p+lo[i]*.985+U*.5*s.y*.55,p+hi[i]*.985,p+hi[j]*.985,F.GLASS,"enamel")
  F.quad(g,p+lo[j],p+lo[i],p+lo[i].lerp(hi[i],.30),p+lo[j].lerp(hi[j],.30),frame_,"enamel")
 F.cbox(g,p+U*(s.y+.05),Vector3(s.x*.98,.12,s.z*k*1.12),frame_,"enamel",BA,.04)
static func stacker(g,col="c23a1d"):
 # ричстакер: носом к -Z, стрела со спредером поперёк
 var c=F.paint(col,.4)
 var dk=F.paint("24272a",.4)
 var body=[]
 var bas=F.frame(B)
 for q in [[-3.4,1.7,.55,1.0],[-2.6,2.3,.9,1.05],[1.0,2.4,1.0,1.1],[2.2,2.6,1.5,1.3],[3.6,2.7,1.75,1.4],[4.3,2.5,1.45,1.35]]:body.append(F.ring(F.rrect(q[1],q[2],.12,1),Vector3(0,q[3]+.15,q[0]),1.,1.,bas))
 F.loft(g,body,c,"enamel",true,true,true,.7)
 for k in [-1.,1.]:
  wheel(g,Vector3(k*1.55,.86,-2.5),.86,.62,"d2a21c")
  wheel(g,Vector3(k*2.22,.86,-2.5),.86,.62,"d2a21c")
  wheel(g,Vector3(k*1.55,.80,2.9),.80,.60,"d2a21c")
  F.bar(g,Vector3(k*1.45,1.55,-1.4),Vector3(k*1.45,1.55,1.7),.75,.10,dk)
  F.rail(g,[Vector3(k*1.75,1.6,-1.3),Vector3(k*1.75,1.6,1.6)],F.paint("e0aa22",.3),1.0,1.4,false)
 cabin(g,Vector3(0,1.75,.2),Vector3(1.5,1.75,1.9),dk)
 # стрела: телескоп от кормы вперёд и вверх
 var a=Vector3(0,3.0,3.3)
 var d=Vector3(0,.42,-1.).normalized()
 for k in [-1.,1.]:F.bar(g,Vector3(k*.75,1.9,3.3),Vector3(k*.75,3.1,3.3),.16,.7,c)
 F.bar(g,a-d*.8,a+d*6.6,.95,1.05,c,"enamel",U,true)
 F.bar(g,a+d*6.4,a+d*9.0,.78,.86,F.paint("a9adae",.3),"enamel",U,true)
 for k in [-1.,1.]:
  F.pipe(g,Vector3(k*.8,1.7,-1.6),a+d*4.4+Vector3(k*.62,-.35,0),.17,dk,"enamel",10)
  F.pipe(g,(Vector3(k*.8,1.7,-1.6)).lerp(a+d*4.4+Vector3(k*.62,-.35,0),.55),a+d*4.4+Vector3(k*.62,-.35,0),.10,F.zinc(.75,.0),"enamel",10)
 var t=a+d*9.0
 F.bar(g,t+U*.2,t-U*1.3,.5,.7,dk,"enamel",B,true)
 F.cbox(g,t-U*1.45,Vector3(2.4,.34,1.2),F.paint("e0aa22",.35),"enamel",BA,.04)
 F.cbox(g,t-U*1.72,Vector3(12.0,.30,.42),F.paint("e0aa22",.35),"enamel",BA,.04)
 for k in [-1.,1.]:F.cbox(g,t+Vector3(k*5.95,-1.72,0),Vector3(.28,.34,2.3),F.paint("e0aa22",.35),"enamel",BA,.03)
 F.text(g,"R 07",Vector3(1.36,1.65,2.9),Basis(U,PI*.5),.42,"f2f2ee")
 F.text(g,"R 07",Vector3(-1.36,1.65,2.9),Basis(U,-PI*.5),.42,"f2f2ee")
 for k in [-1.,1.]:
  F.cbox(g,Vector3(k*.55,3.72,-.45),Vector3(.24,.15,.12),Color("fff0d2",.9),"pglow",BA,.02)
  F.cbox(g,Vector3(k*.95,1.5,4.32),Vector3(.3,.14,.05),Color("ff3a1a",.4),"pglow",BA,.02)
 return t-U*1.9
static func forklift(g,col="d9851c",load_=true):
 var c=F.paint(col,.3)
 var dk=F.paint("26282a",.3)
 var bas=F.frame(B)
 var rr=[]
 for q in [[-.95,1.0,.55,.52],[-.3,1.12,.6,.55],[.35,1.14,.95,.70],[1.15,1.14,1.05,.78],[1.45,1.02,.9,.75],[1.55,.8,.6,.72]]:rr.append(F.ring(F.rrect(q[1],q[2],.12,2),Vector3(0,q[3],q[0]),1.,1.,bas))
 F.loft(g,rr,c,"enamel",true,true,true,.6)
 for k in [-1.,1.]:
  wheel(g,Vector3(k*.52,.35,-.72),.35,.27,"d9d4c4",X,14)
  wheel(g,Vector3(k*.50,.29,.95),.29,.24,"d9d4c4",X,14)
  F.bar(g,Vector3(k*.50,.95,-.55),Vector3(k*.46,2.12,-.15),.07,.07,dk)
  F.bar(g,Vector3(k*.50,1.2,1.05),Vector3(k*.46,2.12,.75),.07,.07,dk)
  F.bar(g,Vector3(k*.46,2.12,-.2),Vector3(k*.46,2.12,.8),.06,.06,dk)
  F.bar(g,Vector3(k*.34,.1,-1.12),Vector3(k*.34,2.25,-1.12),.11,.16,dk,"enamel",B)
  F.bar(g,Vector3(k*.24,.3,-1.16),Vector3(k*.24,3.0,-1.16),.08,.12,dk,"enamel",B)
  F.bar(g,Vector3(k*.27,.30,-1.25),Vector3(k*.27,.30,-2.35),.12,.045,F.zinc(.4,.6))
  F.bar(g,Vector3(k*.27,.28,-1.25),Vector3(k*.27,1.0,-1.25),.12,.05,F.zinc(.4,.6),"enamel",B)
  F.cbox(g,Vector3(k*.42,2.0,-.22),Vector3(.13,.13,.08),Color("fff0d2",.9),"pglow",BA,.02)
 for j in 6:F.bar(g,Vector3(-.46,2.14,-.12+j*.16),Vector3(.46,2.14,-.12+j*.16),.045,.03,dk)
 F.cbox(g,Vector3(0,1.02,.35),Vector3(.5,.14,.5),F.RUB,"enamel",BA,.05)
 F.cbox(g,Vector3(0,1.38,.62),Vector3(.5,.62,.14),F.RUB,"enamel",BA,.05)
 F.pipe(g,Vector3(0,.9,-.4),Vector3(0,1.3,-.15),.03,dk,"enamel",6)
 if load_:
  var q=G.new()
  goods(q)
  stamp(g,q.pool,at(Vector3(0,.32,-1.85)))
static func sort_line(col):
 return [6,1,7,4,9][absi(hash(col))%5]
static func trailer(g,col="c9cbc8",sort=0):
 # полуприцеп без тягача, шкворнем к -Z, задние двери на +Z
 var c=F.paint(col,.25)
 var dk=F.paint("2a2c2e",.45)
 var L=13.6
 var h=L*.5
 if sort==0:
  F.cbox(g,Vector3(0,2.62,0),Vector3(2.52,2.72,L),c,"enamel",BA,.05)
  for k in [-1.,1.]:
   F.bar(g,Vector3(k*1.27,1.30,-h),Vector3(k*1.27,1.30,h),.04,.16,F.zinc(.6,.2))
   F.bar(g,Vector3(k*1.26,3.94,-h),Vector3(k*1.26,3.94,h),.05,.09,F.zinc(.6,.2))
   for j in 23:F.bar(g,Vector3(k*1.268,1.20,-h+.3+j*.59),Vector3(k*1.268,1.62,-h+.3+j*.59),.045,.012,dk,"enamel",X)
   for z in [-h+.05,h-.05]:F.bar(g,Vector3(k*1.25,1.2,z),Vector3(k*1.25,3.98,z),.09,.1,F.zinc(.62,.15))
  for k in [-1.,1.]:F.logo(g,sort_line(col),Vector3(k*1.268,2.75,0),Basis(U,k*PI*.5),1.05,"f0f0ea" if Color(col).get_luminance()<.45 else "24476e","d8661e")
  # задние двери
  for x in [-1.,-.28,.28,1.]:F.pipe(g,Vector3(x,1.3,h+.04),Vector3(x,3.95,h+.04),.017,F.zinc(.6,.2),"enamel",6)
  F.bar(g,Vector3(0,1.25,h+.012),Vector3(0,3.97,h+.012),.02,.02,dk)
  F.bar(g,Vector3(-1.2,4.0,-h-.02),Vector3(1.2,4.0,-h-.02),.04,.06,F.zinc(.6,.2))
 else:
  for x in [-.48,.48]:F.hbeam(g,Vector3(x,1.02,-h+.4),Vector3(x,1.02,h-.1),.16,.32,dk,"enamel",U,.02)
  for z in [-h+.6,-2.,2.,h-.35]:F.bar(g,Vector3(-1.2,1.1,z),Vector3(1.2,1.1,z),.16,.18,dk)
 for x in [-.48,.48]:F.bar(g,Vector3(x,1.02,-h+.8),Vector3(x,1.02,h-.2),.12,.30,dk)
 for z in [h-1.6,h-2.91,h-4.22]:
  F.pipe(g,Vector3(-1.,.52,z),Vector3(1.,.52,z),.075,dk,"enamel",8)
  for k in [-1.,1.]:
   wheel(g,Vector3(k*1.06,.52,z),.52,.37,"b9bcbd",X,16)
   var ar=[]
   for f in 5:
    var a=PI*(.12+.76*f/4.)
    ar.append(Vector3(k*1.06,.56+sin(a)*.60,z+cos(a)*.60))
   for f in 4:F.quad(g,ar[f+(0 if k>0. else 0)]-X*.2,ar[f]+X*.2,ar[f+1]+X*.2,ar[f+1]-X*.2,dk,"enamel")
 for k in [-1.,1.]:
  F.bar(g,Vector3(k*.92,1.05,-h+3.1),Vector3(k*.92,.12,-h+3.1),.12,.14,F.zinc(.45,.5),"enamel",B)
  F.cbox(g,Vector3(k*.92,.06,-h+3.1),Vector3(.34,.05,.30),F.zinc(.45,.6),"enamel",BA,.01)
  for y in [.62,.95]:F.bar(g,Vector3(k*1.24,y,-h+4.0),Vector3(k*1.24,y,h-5.2),.03,.13,F.zinc(.62,.2))
  F.cbox(g,Vector3(k*.95,.78,h-.02),Vector3(.42,.15,.09),Color("ff2d18",.35),"pglow",BA,.02)
 F.bar(g,Vector3(-1.2,.56,h-.1),Vector3(1.2,.56,h-.1),.12,.13,F.zinc(.6,.2),"enamel",U,true)
 F.cbox(g,Vector3(-1.0,.85,-h+5.1),Vector3(.5,.5,.9),dk,"enamel",BA,.04)

# ---------- причальный кран. X к воде, Y вверх, Z вдоль причала; ноль на середине колеи
const GX=9.
const GZ=8.6
const GY=37.4
static func crane_mesh(cols,up):
 var g=G.new()
 var c=F.paint(cols[0],.34)
 var y=F.paint(cols[1],.34)
 var dk=F.paint("2b2f33",.5)
 for kx in [-1.,1.]:
  for kz in [-1.,1.]:
   var x=kx*GX
   var z=kz*GZ
   # балансиры и тележки
   F.extrude(g,[Vector2(-3.4,-.35),Vector2(3.4,-.35),Vector2(3.4,.05),Vector2(1.0,.62),Vector2(-1.0,.62),Vector2(-3.4,.05)],Vector3(x-.32,1.55,z),Vector3(x+.32,1.55,z),c)
   for j in [-1.,1.]:
    F.extrude(g,[Vector2(-1.55,-.30),Vector2(1.55,-.30),Vector2(1.55,.12),Vector2(.4,.42),Vector2(-.4,.42),Vector2(-1.55,.12)],Vector3(x-.42,.80,z+j*2.35),Vector3(x+.42,.80,z+j*2.35),F.paint("d8a21c",.5))
    for w in [-.95,.95]:F.pipe(g,Vector3(x-.10,.40,z+j*2.35+w),Vector3(x+.10,.40,z+j*2.35+w),.40,F.zinc(.42,.6),"enamel",12,-1.,true)
    F.cbox(g,Vector3(x+kx*.62,.95,z+j*2.35),Vector3(.36,.42,.62),dk)
   # нога с фланцами
   F.bar(g,Vector3(x,3.6,z),Vector3(x,GY-1.0,z),1.25,1.35,c,"enamel",B)
   for h in [4.2,15.0,17.6,27.,GY-1.4]:F.bar(g,Vector3(x,h-.05,z),Vector3(x,h+.05,z),1.42,1.52,c,"enamel",B,true)
   # буфер
   F.pipe(g,Vector3(x,1.35,z+kz*3.9),Vector3(x,1.35,z+kz*4.7),.22,F.RUB,"enamel",10,-1.,true)
  F.bar(g,Vector3(kx*GX,2.85,-GZ-1.2),Vector3(kx*GX,2.85,GZ+1.2),1.25,1.55,c,"enamel",U,true)
  F.bar(g,Vector3(kx*GX,16.3,-GZ),Vector3(kx*GX,16.3,GZ),1.0,1.5,c)
  F.bar(g,Vector3(kx*GX,GY-.2,-GZ-.7),Vector3(kx*GX,GY-.2,GZ+.7),1.1,1.7,c,"enamel",U,true)
  # чёрно-жёлтые панели на нижней балке
  for j in 14:
   if j%2:F.quad(g,Vector3(kx*(GX+.635),2.15,GZ-j*kx*0.-j*1.2),Vector3(kx*(GX+.635),2.15,GZ-(j+1)*1.2),Vector3(kx*(GX+.635),2.75,GZ-(j+1)*1.2),Vector3(kx*(GX+.635),2.75,GZ-j*1.2),F.paint("e0a91b",.4),"enamel") if kx>0. else F.quad(g,Vector3(-GX-.635,2.15,GZ-(j+1)*1.2),Vector3(-GX-.635,2.15,GZ-j*1.2),Vector3(-GX-.635,2.75,GZ-j*1.2),Vector3(-GX-.635,2.75,GZ-(j+1)*1.2),F.paint("e0a91b",.4),"enamel")
 for kz in [-1.,1.]:
  var z=kz*GZ
  F.bar(g,Vector3(-GX,16.3,z),Vector3(GX,16.3,z),1.0,1.5,c)
  F.pipe(g,Vector3(-GX+.4,17.2,z),Vector3(GX-.4,GY-1.,z),.36,c,"enamel",10)
  F.pipe(g,Vector3(-GX+.4,4.0,z),Vector3(-1.2,15.6,z),.28,c,"enamel",10)
  F.pipe(g,Vector3(GX-.4,4.0,z),Vector3(1.2,15.6,z),.28,c,"enamel",10)
  # А-образная рама и вершина
  var ap=Vector3(GX+1.2,61.,kz*3.0)
  F.bar(g,Vector3(GX,GY+.4,z),ap,.85,1.0,c,"enamel",B)
  F.pipe(g,ap-U*.4,Vector3(-GX,GY+.6,z),.30,c,"enamel",10)
  F.bar(g,Vector3(GX+.52,49.,kz*5.9),Vector3(-1.6,48.4,kz*5.85),.35,.35,c)
 F.bar(g,Vector3(GX+1.2,61.,-3.6),Vector3(GX+1.2,61.,3.6),1.1,1.1,c,"enamel",U,true)
 F.bar(g,Vector3(GX+.55,49.,-5.9),Vector3(GX+.55,49.,5.9),.5,.6,c)
 for k in 4:F.pipe(g,Vector3(GX+1.2,62.1,-2.4+k*1.6-.12),Vector3(GX+1.2,62.1,-2.4+k*1.6+.12),.65,dk,"enamel",14,-1.,true)
 F.pipe(g,Vector3(GX+1.2,61.5,0),Vector3(GX+1.2,65.,0),.05,F.zinc(.5,.4),"enamel",5)
 F.pipe(g,Vector3(GX+1.2,65.,0),Vector3(GX+1.2,65.35,0),.16,Color("ff2a12",.9),"pglow",8,.12,true)
 # хвостовая часть балок
 girder(g,-GX-17.,GX+3.4,Transform3D(BA,Vector3(0,GY,0)),y,false)
 for kz in [-1.,1.]:F.bar(g,Vector3(GX+1.0,60.6,kz*2.6),Vector3(-GX-12.5,GY+1.5,kz*2.9),.16,.34,dk,"enamel",B)
 # стрела на шарнире: рабочая или поднятая
 var hinge=Vector3(GX+3.6,GY,0)
 var bx=Transform3D(Basis(B,1.36) if up else BA,hinge)
 girder(g,0.,38.,bx,y,true)
 for kz in [-1.,1.]:
  if up:
   var m1=bx*Vector3(18.,1.2,kz*2.9)
   var kn=Vector3(GX+8.2,55.,kz*2.9)
   F.bar(g,Vector3(GX+1.2,60.8,kz*2.9),kn,.16,.32,dk,"enamel",B)
   F.bar(g,kn,m1,.16,.32,dk,"enamel",B)
  else:
   F.bar(g,Vector3(GX+1.4,60.8,kz*2.9),bx*Vector3(17.5,1.3,kz*2.9),.16,.34,dk,"enamel",B)
   F.bar(g,Vector3(GX+1.4,61.2,kz*2.6),bx*Vector3(35.,1.3,kz*2.9),.16,.34,dk,"enamel",B)
   F.pipe(g,Vector3(GX+1.2,62.7,kz*.6),bx*Vector3(30.,1.6,kz*.6),.03,dk,"enamel",4)
 # машинное отделение
 var h0=Vector3(-GX-9.2,GY+1.35,0)
 var e=Vector3(6.4,4.7,3.9)
 var wall=F.paint(cols[2],.28)
 F.cbox(g,h0+U*e.y*.5,Vector3(e.x*2.,e.y,e.z*2.),wall,"enamel",BA,.04)
 for k in [-1.,1.]:
  for j in 17:F.bar(g,h0+Vector3(-e.x+.4+j*.75,.1,k*e.z),h0+Vector3(-e.x+.4+j*.75,e.y-.05,k*e.z),.16,.05,wall,"enamel",B)
  for j in 10:F.bar(g,h0+Vector3(k*e.x,.1,-e.z+.5+j*.75),h0+Vector3(k*e.x,e.y-.05,-e.z+.5+j*.75),.16,.05,wall,"enamel",X)
 F.cbox(g,h0+U*(e.y+.12),Vector3(e.x*2.+.5,.26,e.z*2.+.5),c,"enamel",BA,.05)
 F.cbox(g,h0+U*-.12,Vector3(e.x*2.+1.8,.24,e.z*2.+2.0),c,"enamel",BA,.04)
 for k in [-1.,1.]:
  for j in 3:F.cbox(g,h0+Vector3(-4.+j*4.,3.2,k*(e.z+.03)),Vector3(1.7,1.1,.08),F.paint("4a5054",.35),"enamel",BA,.02)
  F.text(g,"NORDKAI",h0+Vector3(0,.75,k*(e.z+.035)),Basis(U,0. if k>0. else PI),1.15,cols[3])
 F.cbox(g,h0+Vector3(1.,e.y+.7,-1.),Vector3(2.2,.95,1.6),F.zinc(.5,.4),"enamel",BA,.05)
 # электрокабинет на портале, кабельный барабан
 F.cbox(g,Vector3(-GX+3.4,18.6,GZ-.2),Vector3(4.6,2.7,2.5),F.paint(cols[2],.3),"enamel",BA,.06)
 for q in [.86,1.0]:F.pipe(g,Vector3(-GX-1.0,5.6,-3.+q*0.),Vector3(-GX-1.0+.5*(q-.86)/.14-.25,5.6,-3.),2.0*q,F.paint("c9a01e",.5),"enamel",22,-1.,true)
 F.bar(g,Vector3(-GX,3.6,-3.),Vector3(-GX,5.7,-3.),.5,.5,c,"enamel",B)
 # прожекторы
 for k in [-1.,1.]:
  for x in [-GX-.7,GX+.7]:
   for j in 3:
    var p=Vector3(x,15.2,k*(GZ-2.2-j*1.2))
    F.cbox(g,p,Vector3(.35,.4,.5),dk,"enamel",BA,.04)
    F.quad(g,p+Vector3(-.15,-.205,-.2),p+Vector3(.15,-.205,-.2),p+Vector3(.15,-.205,.2),p+Vector3(-.15,-.205,.2),Color("fff0d2",1.),"pglow")
 # номер крана на портальной балке
 return g
static func girder(g,x0,x1,xf,col,boom):
 var q=G.new()
 var L=x1-x0
 for k in [-1.,1.]:
  F.bar(q,Vector3(x0,0,k*2.9),Vector3(x1,0,k*2.9),.95,2.1,col,"enamel",U,true)
  # рёбра жёсткости и рельс тележки
  for j in int(L/3.)+1:
   var x=min(x1-.05,x0+.05+j*3.)
   F.bar(q,Vector3(x,-1.05,k*3.39),Vector3(x,1.05,k*3.39),.06,.04,col,"enamel",B)
  F.bar(q,Vector3(x0,-1.12,k*2.75),Vector3(x1,-1.12,k*2.75),.55,.06,col)
 for j in int(L/7.5)+1:
  var x=min(x1-.3,x0+.3+j*7.5)
  F.bar(q,Vector3(x,1.25,-3.4),Vector3(x,1.25,3.4),.45,.45,col,"enamel",U,true)
 for k in [-1.,1.]:
  F.quad(q,Vector3(x0,.62,k*4.35+.5),Vector3(x1,.62,k*4.35+.5),Vector3(x1,.62,k*4.35-.5),Vector3(x0,.62,k*4.35-.5),F.zinc(.42,.5),"enamel")
  F.quad(q,Vector3(x1,.60,k*4.35+.5),Vector3(x0,.60,k*4.35+.5),Vector3(x0,.60,k*4.35-.5),Vector3(x1,.60,k*4.35-.5),F.zinc(.34,.5),"enamel")
  if boom:
   F.text(q,"NORDKAI",Vector3(L*.42,-.42,k*3.41),Basis(U,0. if k>0. else PI),1.05,"f3f3ee")
  for j in int(L/9.):
   var p=Vector3(x0+4.+j*9.,-1.25,k*3.2)
   F.quad(q,p+Vector3(-.2,0,-.15),p+Vector3(.2,0,-.15),p+Vector3(.2,0,.15),p+Vector3(-.2,0,.15),Color("fff0d2",.9),"pglow")
 stamp(g,q.pool,xf)
# мелочь крана отдельной сеткой с коротким радиусом: перила, марши, лестницы
static func crane_detail(up):
 var g=G.new()
 var c=F.zinc(.55,.35)
 var ye=F.paint("d9a41d",.35)
 for k in [-1.,1.]:
  F.rail(g,[Vector3(-GX-17.,GY+.62,k*4.85),Vector3(GX+3.2,GY+.62,k*4.85)],c,1.1,2.6,false)
  if not up:F.rail(g,[Vector3(GX+3.8,GY+.62,k*4.85),Vector3(GX+41.5,GY+.62,k*4.85)],c,1.1,2.8,false)
  F.rail(g,[Vector3(-GX-15.9,GY+1.5,k*4.8),Vector3(-GX-2.6,GY+1.5,k*4.8)],c,1.1,2.2,false)
  F.rail(g,[Vector3(-GX,17.1,k*GZ+.45),Vector3(GX,17.1,k*GZ+.45)],ye,1.05,2.3,false)
  F.rail(g,[Vector3(-GX,17.1,k*GZ-.45),Vector3(GX,17.1,k*GZ-.45)],ye,1.05,2.3,false)
  F.rail(g,[Vector3(k*GX+.55,3.65,-GZ+1.),Vector3(k*GX+.55,3.65,GZ-1.)],ye,1.05,2.2,false)
 F.ladder(g,Vector3(GX+.75,GY+1.,GZ-.4),11.5,X,c)
 F.ladder(g,Vector3(GX+1.9,49.4,2.),11.4,X,c)
 # марши у береговой ноги
 var x=-GX-1.35
 var n=11
 var dy=(GY-1.0-3.6)/n
 for j in n:
  var a=Vector3(x,3.6+dy*j,GZ-.8 if j%2==0 else GZ-4.6)
  var b=Vector3(x,3.6+dy*(j+1),GZ-4.6 if j%2==0 else GZ-.8)
  F.stair(g,a,b,.8,c,"enamel",10)
  var m=b+Vector3(0,0,-.5 if j%2==0 else .5)
  F.quad(g,m+Vector3(-.5,0,.55),m+Vector3(.5,0,.55),m+Vector3(.5,0,-.55),m+Vector3(-.5,0,-.55),c,"enamel")
  F.rail(g,[m+Vector3(-.48,0,-.5),m+Vector3(-.48,0,.5)],c,1.05,1.,false)
  F.bar(g,m+Vector3(.4,-.1,0),Vector3(-GX,m.y-.1,m.z),.10,.12,c)
 F.stair(g,Vector3(x,.1,GZ-5.6),Vector3(x,3.6,GZ-1.0),.8,c)
 return g.mesh()
static func trolley(g):
 var c=F.paint("d8d9d5",.25)
 var dk=F.paint("2b2f33",.4)
 for k in [-1.,1.]:F.bar(g,Vector3(-3.4,-1.55,k*2.4),Vector3(3.4,-1.55,k*2.4),.4,.7,dk,"enamel",U,true)
 for x in [-3.,0.,3.]:F.bar(g,Vector3(x,-1.6,-2.4),Vector3(x,-1.6,2.4),.35,.55,dk)
 F.cbox(g,Vector3(-1.2,-1.0,0),Vector3(3.2,1.1,2.6),F.paint("9aa1a3",.4),"enamel",BA,.05)
 # кабина оператора
 var p=Vector3(4.9,-4.6,1.5)
 var bas=F.frame(X)
 var S=[]
 for q in [[-1.3,1.,1.],[.5,1.,1.],[1.15,.96,.86]]:S.append(F.ring(F.rrect(2.0,2.3,.18,2),p+X*q[0]+U*(1.-q[2])*1.1,q[1],q[2],bas))
 F.loft(g,S,c,"enamel",true,true,true,.6)
 F.quad(g,p+Vector3(1.17,-.75,.85),p+Vector3(1.17,-.75,-.85),p+Vector3(1.17,.95,-.85),p+Vector3(1.17,.95,.85),F.GLASS,"enamel")
 for k in [-1.,1.]:F.quad(g,p+Vector3(-.4*k-.3,-.2,k*1.012),p+Vector3(.6*k-.3+.6*k*0.,-.2,k*1.012),p+Vector3(.6*k-.3,.85,k*1.012),p+Vector3(-.4*k-.3,.85,k*1.012),F.GLASS,"enamel")
 F.quad(g,p+Vector3(-.4,-1.17,-.8),p+Vector3(1.0,-1.17,-.8),p+Vector3(1.0,-1.17,.8),p+Vector3(-.4,-1.17,.8),F.GLASS,"enamel")
 for k in [-.8,.8]:F.bar(g,p+Vector3(k,1.1,0),Vector3(p.x+k,-1.5,1.5),.12,.12,dk)
static func ropes(g):
 # единичная длина вниз, масштабируется по высоте подъёма
 for x in [-1.1,1.1]:
  for z in [-1.0,-.7,.7,1.0]:F.pipe(g,Vector3(x,0,z),Vector3(x,-1,z),.022,F.paint("2a2624",.2),"enamel",4)
static func spreader(g):
 var c=F.paint("d9a21b",.45)
 var dk=F.paint("2b2f33",.4)
 F.cbox(g,U*.95,Vector3(2.9,.55,2.7),dk,"enamel",BA,.05)
 for x in [-1.1,1.1]:
  for z in [-.85,.85]:F.pipe(g,Vector3(x,1.5,z-.1),Vector3(x,1.5,z+.1),.36,c,"enamel",12,-1.,true)
 F.cbox(g,U*.42,Vector3(1.2,.46,8.4),c,"enamel",BA,.04)
 for k in [-1.,1.]:
  F.cbox(g,Vector3(0,.40,k*5.0),Vector3(.8,.36,2.2),F.paint("b9bcbb",.3),"enamel",BA,.03)
  F.cbox(g,Vector3(0,.34,k*6.0),Vector3(2.44,.36,.30),c,"enamel",BA,.03)
  for x in [-1.13,1.13]:
   F.cbox(g,Vector3(x,.12,k*6.0),Vector3(.18,.22,.2),dk,"enamel",BA,.02)
   F.extrude(g,[Vector2(-.25,-.55),Vector2(.25,-.55),Vector2(.30,.05),Vector2(-.30,.05)],Vector3(x*1.13,.30,k*5.6),Vector3(x*1.17,.30,k*5.6),c)
static func node(parent,m,limit,p=Z):
 var n=G.put(parent,m,p)
 if limit>0.:n.visibility_range_end=limit
 return n
static func crane(parent,s,num,act:Callable,up=false,style=0,phase=0.,into=null):
 var cols=[["23588f","cf8424","c9ccc9","1f3f66"],["5f7f93","e0e0da","dcdcd6","8a2b22"],["22507f","2a5f96","c4c9ca","f3f3ee"]][style%3]
 var n=G.group(parent,R.at(s,CRANE))
 var body=node(n,F.once("sts%d%s"%[style%3,up],func():return crane_mesh(cols,up).mesh()),2600.)
 node(n,F.once("stsd%s"%up,func():return crane_detail(up)),330.).cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 var g=G.new()
 for k in [-1.,1.]:
  F.text(g,"%02d"%num,Vector3(k*(GX+.52),15.72,0),Basis(U,k*PI*.5),1.05,"f3f3ee")
  F.text(g,"%02d"%num,Vector3(0,15.72,k*(GZ+.52)),Basis(U,0. if k>0. else PI),1.05,"f3f3ee")
 if into!=null:stamp(into,g.pool,at(R.at(s,CRANE)))
 else:g.done(n)
 var t=node(n,made("trolley",trolley),1500.,Vector3(-6. if up else 14.,GY,0))
 node(t,made("ropes",ropes),700.,Vector3(0,-1.9,0)).scale=Vector3(1,9.,1)
 var sp=node(t,made("spreader",spreader),1500.,Vector3(0,-12.4,0))
 var box=node(sp,boxmesh(12.192),1500.,Vector3(0,-HC,0))
 paintbox(box,num)
 if up:box.visible=false
 else:act.call(n,t,"sts",phase)
 return n
# одиночный контейнер без MultiMesh: краска через копию сетки
static func paintbox(n,k):
 n.mesh=F.once("tinted%d"%(k%5),func():
  var src=boxmesh(12.192)
  var ar=src.surface_get_arrays(0)
  var c=Color(LINE[(k%5)*2])
  var col=ar[Mesh.ARRAY_COLOR]
  for i in col.size():col[i]=Color(c.r*col[i].r,c.g*col[i].g,c.b*col[i].b)
  ar[Mesh.ARRAY_COLOR]=col
  var m=ArrayMesh.new()
  m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
  m.surface_set_material(0,G.mats["pbox"])
  return m)

# ---------- козловой кран на колёсах над штабелями. Пролёт по X 23.6, высота под 1 над 5
static func rtg_mesh():
 var g=G.new()
 var c=F.paint("e1e2dc",.4)
 var b=F.paint("24578c",.35)
 var ye=F.paint("d9a21b",.4)
 var dk=F.paint("2b2f33",.5)
 var w=11.8
 var h=19.4
 for k in [-1.,1.]:
  for z in [-1.,1.]:
   for t in [-.62,.62]:wheel(g,Vector3(k*w,.76,z*3.9+t*1.45),.76,.62,"d9d4c4",X,16)
   F.cbox(g,Vector3(k*w,1.72,z*3.9),Vector3(1.0,.65,2.6),ye,"enamel",BA,.06)
   F.bar(g,Vector3(k*w,2.6,z*3.2),Vector3(k*w,h-.6,z*2.9),.85,1.05,c,"enamel",X)
  F.bar(g,Vector3(k*w,2.4,-5.3),Vector3(k*w,2.4,5.3),.9,1.0,b,"enamel",U,true)
  F.bar(g,Vector3(k*w,h-1.6,-2.9),Vector3(k*w,h-1.6,2.9),.6,.9,c)
  F.pipe(g,Vector3(k*w,3.,3.1),Vector3(k*w,9.6,-3.0),.14,c,"enamel",8)
 for z in [-1.,1.]:
  F.bar(g,Vector3(-w-1.9,h,z*2.9),Vector3(w+1.9,h,z*2.9),.9,1.7,b,"enamel",U,true)
  F.rail(g,[Vector3(-w-1.8,h+.85,z*3.75),Vector3(w+1.8,h+.85,z*3.75)],F.zinc(.55,.3),1.05,2.4,false)
  F.quad(g,Vector3(-w-1.8,h+.84,z*3.6+.35),Vector3(w+1.8,h+.84,z*3.6+.35),Vector3(w+1.8,h+.84,z*3.6-.35),Vector3(-w-1.8,h+.84,z*3.6-.35),F.zinc(.42,.5),"enamel")
  F.text(g,"NORDKAI",Vector3(0,h-.42,z*3.37),Basis(U,0. if z>0. else PI),.9,"f3f3ee")
 for x in [-w-1.7,w+1.7]:F.bar(g,Vector3(x,h,-2.9),Vector3(x,h,2.9),.6,1.2,b)
 # дизель, шкафы, марш
 F.cbox(g,Vector3(-w-1.35,2.55,0),Vector3(1.6,2.2,4.4),F.paint("cfd1cd",.35),"enamel",BA,.08)
 for j in 6:F.bar(g,Vector3(-w-2.17,1.9+j*.22,-1.5),Vector3(-w-2.17,1.9+j*.22,1.5),.03,.10,dk)
 F.pipe(g,Vector3(-w-1.2,3.6,1.6),Vector3(-w-1.2,5.0,1.6),.10,dk,"enamel",8)
 F.cbox(g,Vector3(w+1.25,2.75,1.2),Vector3(1.3,2.4,2.4),F.paint("cfd1cd",.35),"enamel",BA,.06)
 F.ladder(g,Vector3(w+.5,3.0,-3.0),h-2.6,X,F.zinc(.55,.3))
 for k in [-1.,1.]:
  for z in [-3.9,3.9]:
   F.quad(g,Vector3(k*(w+.505),1.45,z+1.2*k),Vector3(k*(w+.505),1.45,z-1.2*k),Vector3(k*(w+.505),1.95,z-1.2*k),Vector3(k*(w+.505),1.95,z+1.2*k),F.paint("1f2021",.4),"enamel")
  for z in [-2.,2.]:
   var p=Vector3(k*8.,h-.95,z)
   F.cbox(g,p,Vector3(.5,.16,.35),dk,"enamel",BA,.03)
   F.quad(g,p+Vector3(-.2,-.085,-.14),p+Vector3(.2,-.085,-.14),p+Vector3(.2,-.085,.14),p+Vector3(-.2,-.085,.14),Color("fff0d2",1.),"pglow")
 return g.mesh()
static func rtg_trolley(g):
 var dk=F.paint("2b2f33",.4)
 F.cbox(g,U*1.35,Vector3(4.6,.5,6.2),dk,"enamel",BA,.05)
 F.cbox(g,U*2.1,Vector3(3.0,1.1,3.2),F.paint("d9a21b",.35),"enamel",BA,.08)
 for x in [-1.1,1.1]:F.pipe(g,Vector3(x,2.0,-1.9),Vector3(x,2.0,1.9),.5,F.zinc(.45,.4),"enamel",14,-1.,true)
 cabin(g,Vector3(3.3,-2.9,0),Vector3(1.7,2.0,1.8),F.paint("d8d9d5",.25),.95)
 for z in [-.8,.8]:F.bar(g,Vector3(3.3,-.8,z),Vector3(2.2,1.3,z),.12,.12,dk)
static func rtg(parent,s,d,act:Callable,phase=0.,num=1):
 var n=G.group(parent,R.at(s,d))
 node(n,F.once("rtg",rtg_mesh),1700.)
 var t=node(n,made("rtgtrolley",rtg_trolley),1300.,Vector3(-3.,19.4,0))
 node(t,made("ropes",ropes),600.,Vector3(0,1.0,0)).scale=Vector3(1,3.2,1)
 var sp=node(t,made("spreader",spreader),1300.,Vector3(0,-3.8,0))
 var box=node(sp,boxmesh(12.192),1300.,Vector3(0,-HC,0))
 paintbox(box,num)
 act.call(n,t,"rtg",phase)
 return n

# ---------- склад 48 м, фасад x=0 смотрит на +X, вдоль z от 0 до -48
static func wq(g,x,za,zb,y0,y1,col,m="pclad"):
 F.quad(g,Vector3(x,y0,za),Vector3(x,y0,zb),Vector3(x,y1,zb),Vector3(x,y1,za),col,m,-za,y0)
static func warehouse(plan,cols,saw,open_seed):
 var g=G.new()
 var low=F.clad(cols[0],1.)
 var hi=F.clad(cols[1],1.)
 var trim=F.paint(cols[2],.2)
 var E=9.6
 var D=42.
 var band=5.6
 for i in 8:
  var z=-i*6.
  var c=z-3.
  var t=plan[i]
  var w=0.
  var y0=0.
  var y1=0.
  if t in ["D","O"]:
   w=1.5
   y0=1.15
   y1=4.35
  elif t in ["G","H"]:
   w=2.35
   y1=5.0
  elif t=="P":
   w=.55
   y1=2.25
  # цоколь и стены вокруг проёма
  wq(g,.05,z,c+w,0.,1.15,F.conc(.55,.9),"pconc")
  wq(g,.05,c-w,z-6.,0.,1.15,F.conc(.55,.9),"pconc")
  if y0>0.:wq(g,.05,c+w,c-w,0.,y0,F.conc(.55,.9),"pconc")
  wq(g,0.,z,c+w,1.15,band,low)
  wq(g,0.,c-w,z-6.,1.15,band,low)
  if y1<band:wq(g,0.,c+w,c-w,max(y1,1.15),band,low)
  wq(g,0.,z,z-6.,band,E,hi)
  if y1>0.:
   # откосы, полотно или нутро
   var dep=.30
   for e in [-1.,1.]:F.quad(g,Vector3(0,y0,c+e*w) if e<0. else Vector3(-dep,y0,c+w),Vector3(-dep,y0,c+e*w) if e<0. else Vector3(0,y0,c+w),Vector3(-dep,y1,c+e*w) if e<0. else Vector3(0,y1,c+w),Vector3(0,y1,c+e*w) if e<0. else Vector3(-dep,y1,c+w),trim,"enamel")
   F.quad(g,Vector3(-dep,y1,c+w),Vector3(0,y1,c+w),Vector3(0,y1,c-w),Vector3(-dep,y1,c-w),trim,"enamel")
   var open=t in ["O","H"]
   if not open:
    if t=="P":
     wq(g,-.12,c+w,c-w,y0,y1,F.paint(cols[2],.35),"enamel")
     wq(g,-.10,c+.28,c-.28,1.35,1.95,F.GLASS,"enamel")
     F.cbox(g,Vector3(-.06,1.0,c-.42),Vector3(.06,.03,.16),F.zinc(.6,.2),"enamel",BA,.01)
     F.cbox(g,Vector3(.7,.08,c),Vector3(1.4,.16,1.6),F.conc(.6,.6),"pconc",BA,.03)
     F.cbox(g,Vector3(.6,2.62,c),Vector3(1.3,.09,1.7),trim,"enamel",BA,.02)
     for q in [-1.9,1.9]:window(g,c+q,1.35,2.55,1.5,trim)
    else:
     wq(g,-dep+.02,c+w,c-w,y0,y1,F.clad(cols[3],.75))
     if t=="G":
      wq(g,-dep+.035,c+1.8,c+.5,2.6,3.12,F.GLASS,"enamel")
      wq(g,-dep+.035,c-.5,c-1.8,2.6,3.12,F.GLASS,"enamel")
   else:interior(g,c,w,y0,y1,open_seed+i)
   if t in ["D","O"]:
    # докшелтер: подушки, отбойники, уравнительная площадка
    for e in [-1.,1.]:
     F.cbox(g,Vector3(.30,2.95,c+e*1.72),Vector3(.60,3.7,.50),F.RUB,"enamel",BA,.09)
     F.bar(g,Vector3(.605,1.2,c+e*1.72),Vector3(.605,4.6,c+e*1.72),.09,.006,F.paint("e2aa1a",.2),"enamel",X)
     F.cbox(g,Vector3(.15,.86,c+e*1.05),Vector3(.24,.50,.28),F.RUB,"enamel",BA,.03)
    F.cbox(g,Vector3(.32,4.98,c),Vector3(.64,.62,3.94),F.RUB,"enamel",BA,.09)
    F.cbox(g,Vector3(.08,1.10,c),Vector3(.5,.06,2.1),F.zinc(.42,.7),"enamel",BA,.01)
    # колёсные направляющие
    for e in [-1.,1.]:F.pipe(g,Vector3(.5,.16,c+e*1.62),Vector3(3.6,.16,c+e*1.62),.09,F.paint("d9a21b",.5),"enamel",8,-1.,true)
   if t in ["G","H"]:
    for e in [-1.,1.]:stamp(g,fab("guard",guard),at(Vector3(.75,0,c+e*2.75)))
    F.bar(g,Vector3(.03,0,c+2.42),Vector3(.03,5.1,c+2.42),.16,.05,F.paint("e2aa1a",.4),"enamel",B)
    F.bar(g,Vector3(.03,0,c-2.42),Vector3(.03,5.1,c-2.42),.16,.05,F.paint("e2aa1a",.4),"enamel",B)
   if t!="P":
    # козырёк на раскосах, номер, светильник
    var cy=5.45
    F.quad(g,Vector3(1.9,cy-.12,c+2.5),Vector3(1.9,cy-.12,c-2.5),Vector3(0,cy+.18,c-2.5),Vector3(0,cy+.18,c+2.5),trim,"enamel")
    F.quad(g,Vector3(0,cy+.14,c+2.5),Vector3(0,cy+.14,c-2.5),Vector3(1.9,cy-.16,c-2.5),Vector3(1.9,cy-.16,c+2.5),F.zinc(.45,.4),"enamel")
    F.bar(g,Vector3(1.9,cy-.14,c+2.5),Vector3(1.9,cy-.14,c-2.5),.05,.20,trim,"enamel",U,true)
    for e in [-2.2,2.2]:F.bar(g,Vector3(1.75,cy-.1,c+e),Vector3(0,cy+1.1,c+e),.05,.05,F.zinc(.5,.4))
    F.cbox(g,Vector3(1.2,cy-.12,c),Vector3(.18,.10,1.5),Color("fff0d2",.9),"pglow",BA,.02)
 # окна лентой, карниз, водосток
 for i in 4:
  for j in 2:window(g,-i*12.-3.-j*6.,6.55,7.75,4.2,trim)
 var peak=2.6 if saw else 0.
 if saw:
  for i in 4:
   var z=-i*12.
   var a=Vector3(0,E,z)
   var b=Vector3(0,E,z-12.)
   var m=Vector3(0,E+peak,z-6.)
   F.quad(g,a,b,m,m,hi,"pclad",-z,E)
   var o=Vector3(-D,0,0)
   F.quad(g,a+X*.25,m+X*.25,m+o,a+o,F.clad("8d9394",1.),"pclad")
   F.quad(g,m+X*.25,b+X*.25,b+o,m+o,F.clad("8d9394",1.),"pclad")
   F.bar(g,a+X*.14,m+X*.14,.30,.24,trim)
   F.bar(g,m+X*.14,b+X*.14,.30,.24,trim)
   F.quad(g,b+o,a+o,m+o,m+o,hi,"pclad")
 else:
  F.quad(g,Vector3(-.1,E,0),Vector3(-.1,E,-48.),Vector3(-D*.5,E+1.5,-48.),Vector3(-D*.5,E+1.5,0),F.clad("9a9f9f",1.),"pclad")
  F.quad(g,Vector3(-D*.5,E+1.5,0),Vector3(-D*.5,E+1.5,-48.),Vector3(-D,E,-48.),Vector3(-D,E,0),F.clad("9a9f9f",1.),"pclad")
  F.bar(g,Vector3(.02,E+.22,0),Vector3(.02,E+.22,-48.),.34,.75,trim,"enamel",U,true)
  for k in 5:
   F.cbox(g,Vector3(-9.-k%2*9.,E+1.25,-5.-k*9.),Vector3(2.4,1.3,2.0),F.zinc(.55,.35),"enamel",BA,.05)
   F.pipe(g,Vector3(-6.,E+.4,-3.-k*9.6),Vector3(-6.,E+1.5,-3.-k*9.6),.28,F.zinc(.55,.35),"enamel",10,-1.,true)
 for i in 5:
  var z=min(-.15,-i*12.) if i<4 else -47.85
  F.pipe(g,Vector3(.16,.1,z),Vector3(.16,E-.05,z),.07,F.zinc(.5,.4),"enamel",8)
  F.cbox(g,Vector3(.16,E-.10,z),Vector3(.26,.28,.34),F.zinc(.5,.4),"enamel",BA,.04)
  for y in [1.4,3.6,5.8,8.]:F.cbox(g,Vector3(.10,y,z),Vector3(.2,.04,.18),F.zinc(.45,.5),"enamel",BA,.005)
 F.bar(g,Vector3(.03,band,0),Vector3(.03,band,-48.),.10,.05,trim)
 # торцы и тыл
 for e in 2:
  var z=0. if e==0 else -48.
  if e==0:
   F.quad(g,Vector3(-D,0,z),Vector3(0,0,z),Vector3(0,band,z),Vector3(-D,band,z),low,"pclad")
   F.quad(g,Vector3(-D,band,z),Vector3(0,band,z),Vector3(0,E+(.5 if not saw else 0.),z),Vector3(-D,E+(.5 if not saw else 0.),z),hi,"pclad",0.,band)
   F.quad(g,Vector3(-D,0,.03),Vector3(0,0,.03),Vector3(0,1.15,.03),Vector3(-D,1.15,.03),F.conc(.55,.9),"pconc")
  else:
   F.quad(g,Vector3(0,0,z),Vector3(-D,0,z),Vector3(-D,band,z),Vector3(0,band,z),low,"pclad")
   F.quad(g,Vector3(0,band,z),Vector3(-D,band,z),Vector3(-D,E+(.5 if not saw else 0.),z),Vector3(0,E+(.5 if not saw else 0.),z),hi,"pclad",0.,band)
 F.quad(g,Vector3(-D,0,-48.),Vector3(-D,0,0),Vector3(-D,E,0),Vector3(-D,E,-48.),hi,"pclad")
 return g.mesh()
static func window(g,z,y0,y1,w,trim):
 wq(g,.025,z+w*.5,z-w*.5,y0,y1,F.GLASS,"enamel")
 for y in [y0,y1]:F.bar(g,Vector3(.04,y,z+w*.5),Vector3(.04,y,z-w*.5),.09,.08,trim)
 var n=maxi(1,int(round(w/1.4)))
 for j in n:
  if (j*5+int(abs(z)*1.7))%3==0:F.quad(g,Vector3(.03,y0,z+w*.5-w*j/n),Vector3(.03,y0,z+w*.5-w*(j+1)/n),Vector3(.03,y1,z+w*.5-w*(j+1)/n),Vector3(.03,y1,z+w*.5-w*j/n),LIT,"pglow",-90.)
 for j in n+1:F.bar(g,Vector3(.04,y0,z+w*.5-w*j/n),Vector3(.04,y1,z+w*.5-w*j/n),.06,.07,trim,"enamel",B)
static func interior(g,c,w,y0,y1,sd):
 var dx=13.
 var e=w+1.6
 var h=y1+1.6
 var wl=F.clad("8f9492",1.)
 var fl=F.conc(.50,.3)
 F.quad(g,Vector3(-dx,y0,c+e),Vector3(-.3,y0,c+e),Vector3(-.3,y0,c-e),Vector3(-dx,y0,c-e),fl,"pconc")
 F.quad(g,Vector3(-dx,y0,c+e),Vector3(-dx,y0,c-e),Vector3(-dx,h,c-e),Vector3(-dx,h,c+e),wl,"pclad",0.,3.)
 F.quad(g,Vector3(-.3,y0,c+e),Vector3(-dx,y0,c+e),Vector3(-dx,h,c+e),Vector3(-.3,h,c+e),wl,"pclad",0.,3.)
 F.quad(g,Vector3(-dx,y0,c-e),Vector3(-.3,y0,c-e),Vector3(-.3,h,c-e),Vector3(-dx,h,c-e),wl,"pclad",0.,3.)
 F.quad(g,Vector3(-dx,h,c-e),Vector3(-.3,h,c-e),Vector3(-.3,h,c+e),Vector3(-dx,h,c+e),wl,"pclad",0.,3.)
 for x in [-3.,-6.5,-10.]:F.quad(g,Vector3(x-.16,h-.12,c+w*.85),Vector3(x-.16,h-.12,c-w*.85),Vector3(x+.16,h-.12,c-w*.85),Vector3(x+.16,h-.12,c+w*.85),Color("ffd9a0",.55),"pglow",0.,-90.)
 var rng=RandomNumberGenerator.new()
 rng.seed=sd*77+5
 for x in 4:
  for z in int(w*2./1.4)+1:
   if rng.randf()<.35:continue
   var p=Vector3(-3.4-x*2.3,y0,c-w+.3+z*1.5+.3)
   if p.z>c+w:continue
   for k in rng.randi_range(1,3 if y1-y0>4. else 2):stamp(g,fab("goods",goods),at(p+U*k*1.32-U*1.32,PI*.5))

# ---------- площадка: полосы по d, разметка теми же слоями
static func kind_at(d):
 if d>0.:
  if d<5.16:return 0.
  if d<5.54:return 2.
  if d<12.4:return 0.
  if d<31.:return 1.
  if d<33.7:return 0.
  return 1.
 if d>-12.4:return 0.
 return 1. if d>-22. and d<-13. else (1. if d<-34. else 0.)
static func strip(h,s0,s1,d0,d1,kind,aux,y,col=Color(0,0,0,0),step=12.):
 # полоса d0<d1 вдоль дороги
 var n=maxi(1,int(ceil((s1-s0)/step-.001)))
 for j in n+1:
  var s=lerp(s0,s1,float(j)/n)
  var i=h.pt.size()
  for d in [d0,d1]:
   h.pt.append(R.at(s,d,y))
   h.norm.append(U)
   h.uv.append(Vector2(d,s))
   h.extra.append(Vector2(kind,aux))
   h.col.append(col)
  if j:h.ix.append_array(PackedInt32Array([i-2,i,i+1,i-2,i+1,i-1]))
const WHITE=Color(.86,.86,.83,1.)
const YELLOW=Color(.86,.60,.10,1.)
static func paintline(h,s0,s1,d,w,col,y=.019):
 strip(h,s0,s1,d-w*.5,d+w*.5,kind_at(d),d,y,col)
static func crossline(h,s,d0,d1,w,col):
 var a=min(d0,d1)
 var b=max(d0,d1)
 # режем по границам покрытий, чтобы под краской был тот же слой
 var cuts=[a]
 for e in [-34.,-22.,-13.,-12.4,5.16,5.54,12.4,31.,33.7]:
  if e>a and e<b:cuts.append(e)
 cuts.append(b)
 for i in cuts.size()-1:strip(h,s-w*.5,s+w*.5,cuts[i],cuts[i+1],kind_at((cuts[i]+cuts[i+1])*.5),0.,.019,col)
static func hatch(h,s0,s1,d0,d1,col,step=1.5,w=.22):
 # косая штриховка прямоугольника с рамкой
 var k=kind_at((d0+d1)*.5)
 for d in [d0,d1]:strip(h,s0,s1,d-.06,d+.06,k,0.,.019,col)
 for s in [s0,s1]:strip(h,s-.06,s+.06,d0,d1,k,0.,.019,col)
 var W2=d1-d0
 var n=int((s1-s0)/step)
 for j in n:
  var s=s0+j*step
  var e=min(1.,(s1-s-w)/W2)
  if e<=0.:continue
  var i=h.pt.size()
  for q in [[0.,0.],[0.,w],[e,W2*e+w],[e,W2*e]]:
   var d=d0+W2*q[0]
   h.pt.append(R.at(min(s1,s+q[1]),d,.019))
   h.norm.append(U)
   h.uv.append(Vector2(d,min(s1,s+q[1])))
   h.extra.append(Vector2(k,0.))
   h.col.append(col)
  h.ix.append_array(PackedInt32Array([i,i+1,i+2,i,i+2,i+3]))
static func floor_(parent,start,left,right,ware):
 var g=G.new()
 var h=g.part("pgrd")
 var e=start+192.
 var y=.012
 for q in [[4.78,5.16,0.,0.],[5.16,5.54,2.,5.35],[5.54,12.4,0.,0.],[12.4,31.,1.,0.],[31.,33.7,0.,0.],[33.7,34.03,1.,0.],[34.03,34.37,3.,RAIL0],[34.37,52.03,1.,0.],[52.03,52.37,3.,RAIL1],[52.37,55.05,1.,0.]]:strip(h,start,e,q[0],q[1],q[2],q[3],y)
 for q in [[-12.4,-4.78,0.],[-13.,-12.4,0.],[-22.,-13.,1.],[-34.,-22.,0.],[-90.,-34.,1.],[-190.,-90.,0.]]:strip(h,start,e,q[0],q[1],q[2],0.,y)
 # полосы движения у дороги
 for k in [-1.,1.]:
  for j in 16:paintline(h,start+j*12.,start+j*12.+5.,k*8.5,.15,WHITE)
  paintline(h,start,e,k*12.05,.16,YELLOW)
 for d in [RAIL0-1.6,RAIL0+1.6,RAIL1-1.6]:paintline(h,start,e,d,.14,YELLOW)
 hatch(h,start+92.,start+104.,13.2,30.6,YELLOW,2.4,.3)
 if ware:
  for j in 33:crossline(h,start+j*6.,-29.6,-24.6 if j%2 else -13.4,.14,WHITE)
  paintline(h,start,e,-23.4,.14,YELLOW)
 else:
  for d in [-13.3,-38.]:paintline(h,start,e,d,.14,WHITE)
 G.put(parent,g.mesh()).cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

static func quay(g,start,shade):
 for j in 16:
  var s=start+j*12.
  var a=R.at(s,QUAY)
  var b=R.at(s+12.,QUAY)
  var w=X
  # облицовка, приливная полоса
  var y0=-R.h(s)
  var bands=[[-4.,.15,Color(.17,.18,.15,1.)],[.15,1.1,Color(.30,.30,.26,1.)],[1.1,2.2,Color(.46,.455,.43,1.)]]
  for q in bands:F.quad(g,a+U*(y0+q[0]),b+U*(y0+q[0]),b+U*(y0+q[1]),a+U*(y0+q[1]),q[2],"pconc",0.,2.)
  F.quad(g,a+U*(y0+2.2),b+U*(y0+2.2),b-U*.55,a-U*.55,F.conc(.58,1.),"pconc",0.,2.)
  # оголовок и жёлтый колесоотбойный брус
  F.bar(g,a+Vector3(-.20,-.26,.02),b+Vector3(-.20,-.26,-.02),.62,.56,F.conc(.60,.8),"pconc",U,true)
  for e in 4:
   var p=a.lerp(b,(e+.06)/4.)
   var q=a.lerp(b,(e+.94)/4.)
   F.bar(g,p+Vector3(-.16,.14,0),q+Vector3(-.16,.14,0),.26,.24,F.paint("d9a41d" if e%2==0 else "2a2a2a",.55),"enamel",U,true)
  if j%2==0:stamp(g,fab("mooring",mooring),at(R.at(s+6.,QUAY-1.15,.012)))
  if j%2==1:stamp(g,fab("buffer",buffer),at(R.at(s+6.,QUAY+.02,-2.1)))
  for t in [1.6,2.9]:
   if j%2==0:stamp(g,fab("tyre",tyre),at(R.at(s+t+7.,QUAY+.24,-1.9)))
  if j%8==3:F.ladder(g,R.at(s+1.,QUAY+.08,-5.6),5.5,X,F.paint("d9a41d",.7),false)
 F.bar(g,R.at(start,RAIL0-.0,.0),R.at(start+.1,RAIL0,.0),.01,.01,F.zinc(.5),"enamel")

static func fence(g,s0,s1,d,h=2.4,barbs=true):
 # рабица на оцинкованных столбах, три нитки колючей проволоки
 var n=int((s1-s0)/3.)
 var c=F.zinc(.58,.3)
 for j in n+1:
  var s=s0+j*3.
  var p=R.at(s,d)
  F.pipe(g,p-U*.1,p+U*h,.03,c,"enamel",6)
  if barbs:F.bar(g,p+U*h,p+U*(h+.38)-X*signf(d)*.30,.03,.03,c)
  if j%8==0:
   for e in [-1.,1.]:F.pipe(g,p+U*h*.8,R.at(s+e*1.3,d),.02,c,"enamel",5)
  if j==n:break
  var q=R.at(s+3.,d)
  F.quad(g,p+U*.05,q+U*.05,q+U*h,p+U*h,Color(.52,.54,.54,1.),"pmesh",s,0.)
  F.pipe(g,p+U*h,q+U*h,.018,c,"enamel",5)
  if barbs:
   for k in 3:
    var o=U*(h+.12+k*.13)-X*signf(d)*(.09+k*.10)
    F.pipe(g,p+o,q+o,.005,c,"enamel",3)
  if j%7==3:
   F.plate(g,F.rrect(.55,.40,.02,1),p.lerp(q,.5)+U*1.55+B*0.,F.paint("e8b21c",.1),Basis(U,PI*.5*(1. if d<0. else -1.)))

# ---------- судно у причала. Ноль на ватерлинии, нос к +Z, борт +X и -X
const SHIPB=14.
static func hull(z):
 # [полуширина палубы, полуширина ватерлинии, высота палубы]
 var P=[[-95.,.80,.55,9.4],[-92.,.93,.74,9.4],[-82.,1.,.94,9.2],[-60.,1.,1.,9.0],[45.,1.,1.,9.0],[60.,.98,.93,9.1],[72.,.88,.72,9.6],[80.,.74,.50,10.6],[87.,.54,.27,11.8],[92.,.32,.11,12.6],[95.5,.025,.012,13.2]]
 for i in P.size()-1:
  if z<=P[i+1][0]:
   var f=clamp((z-P[i][0])/(P[i+1][0]-P[i][0]),0.,1.)
   return [lerp(P[i][1],P[i+1][1],f)*SHIPB,lerp(P[i][2],P[i+1][2],f)*SHIPB,lerp(P[i][3],P[i+1][3],f)]
 return [P[-1][1]*SHIPB,P[-1][2]*SHIPB,P[-1][3]]
static func ship_mesh():
 var g=G.new()
 var dark=F.paint("22303d",.12)
 var red=F.paint("7c2f26",.3)
 var white=F.paint("e4e3dc",.35)
 var deckc=F.paint("6b3a30",.6)
 var bas=BA
 var zs=[-95.,-92.,-86.,-78.,-60.,-35.,-10.,20.,45.,54.,62.,70.,76.,82.,87.,91.,94.,95.5]
 var up=[]
 var lo=[]
 var line_=[]
 for z in zs:
  var q=hull(z)
  var rake=max(0.,z-86.)*.0
  var r=PackedVector3Array()
  var fl=[[1.,1.],[.66,.55],[.36,.24],[0.,0.]]
  for k in [-1.,1.]:
   var side=[]
   for e in fl:
    var w=lerp(q[1],q[0],e[1])
    var y=lerp(1.15,q[2],e[0])
    side.append(Vector3(k*w,y,z+(y-1.15)*.32*smoothstep(78.,95.5,z)))
   if k>0.:side.reverse()
   for v in side:r.append(v)
  # обход: левый борт сверху вниз, правый снизу вверх
  up.append(r)
  lo.append(PackedVector3Array([Vector3(-q[1]*1.0,.95,z),Vector3(-q[1]*.97,-3.,z),Vector3(q[1]*.97,-3.,z),Vector3(q[1],.95,z)]))
  line_.append(PackedVector3Array([Vector3(-q[1]-.02,1.17,z),Vector3(-q[1]-.02,.93,z),Vector3(q[1]+.02,.93,z),Vector3(q[1]+.02,1.17,z)]))
 F.loft(g,up,dark,"enamel",false,false,false,.8)
 F.loft(g,lo,red,"enamel",false,false,false,.8)
 F.loft(g,line_,white,"enamel",false,false,false,.8)
 F.cap_(g,up[0],up[1],dark,"enamel")
 F.cap_(g,lo[0],lo[1],red,"enamel")
 # палуба, фальшборт, леера
 for i in zs.size()-1:
  var a=up[i]
  var b=up[i+1]
  F.quad(g,b[0]-U*.02,b[7]-U*.02,a[7]-U*.02,a[0]-U*.02,deckc,"enamel")
 for k in [0,7]:
  for i in range(11,zs.size()-1):
   var a=up[i][k]
   var b=up[i+1][k]
   var h=1.3
   if k==0:
    F.quad(g,a,b,b+U*h,a+U*h,dark,"enamel")
    F.quad(g,b+X*.06,a+X*.06,a+X*.06+U*h,b+X*.06+U*h,F.paint("7d8486",.3),"enamel")
   else:
    F.quad(g,b,a,a+U*h,b+U*h,dark,"enamel")
    F.quad(g,a-X*.06,b-X*.06,b-X*.06+U*h,a-X*.06+U*h,F.paint("7d8486",.3),"enamel")
   F.bar(g,a+U*h,b+U*h,.18,.08,white)
  var pts=[]
  for i in range(2,12):pts.append(up[i][k]*Vector3(.99,1.,1.))
  F.rail(g,pts,white,1.1,5.,false,"enamel",.07)
 # комингсы, люковые крышки, найтовные мосты
 for j in 10:
  var z=-49.+j*13.1
  var w=min(12.4,hull(z+6.)[0]-1.2)
  F.cbox(g,Vector3(0,9.9,z),Vector3(w*2.,1.9,12.3),F.paint("7a4035",.5),"enamel",BA,.08)
  F.cbox(g,Vector3(0,10.98,z),Vector3(w*2.+.5,.30,12.5),F.paint("8b5145",.5),"enamel",BA,.05)
  if j<9:
   var zb=z+6.55
   for x in [-12.,-7.2,-2.4,2.4,7.2,12.]:F.bar(g,Vector3(x,9.,zb),Vector3(x,18.8,zb),.28,.36,white,"enamel",B)
   for y in [13.8,18.8]:F.bar(g,Vector3(-12.2,y,zb),Vector3(12.2,y,zb),.55,.18,white,"enamel",U,true)
   F.rail(g,[Vector3(-12.2,18.9,zb-.25),Vector3(12.2,18.9,zb-.25)],white,1.0,3.,false,"enamel",.05)
 # надстройка: палубы, окна, крылья мостика
 var zc=-72.
 for j in 7:
  var y=9.2+j*2.85
  var w=[25.,23.6,22.,22.,20.4,20.4,19.][j]
  var d=[15.,14.,13.,13.,12.4,12.4,11.6][j]
  F.cbox(g,Vector3(0,y+1.42,zc),Vector3(w,2.86,d),white,"enamel",BA,.12)
  F.cbox(g,Vector3(0,y+2.86,zc),Vector3(w+1.8,.16,d+1.8),white,"enamel",BA,.04)
  for f in [-1.,1.]:
   F.rail(g,[Vector3(-(w+1.6)*.5,y+2.94,zc+f*(d+1.6)*.5),Vector3((w+1.6)*.5,y+2.94,zc+f*(d+1.6)*.5)],white,1.0,3.2,false,"enamel",.055)
   F.rail(g,[Vector3(f*(w+1.6)*.5,y+2.94,zc-(d+1.6)*.5),Vector3(f*(w+1.6)*.5,y+2.94,zc+(d+1.6)*.5)],white,1.0,3.2,false,"enamel",.055)
  for x in int(w/2.6):
   var px=-w*.5+1.7+x*2.6
   if px>w*.5-1.:continue
   F.quad(g,Vector3(px-.42,y+1.15,zc+d*.5+.015),Vector3(px+.42,y+1.15,zc+d*.5+.015),Vector3(px+.42,y+2.1,zc+d*.5+.015),Vector3(px-.42,y+2.1,zc+d*.5+.015),LIT if (x*7+j*3)%4==0 else F.GLASS,"pglow" if (x*7+j*3)%4==0 else "enamel",-90.)
  for x in int(d/3.):
   for k in [-1.,1.]:
    var pz=zc-d*.5+2.+x*3.
    F.quad(g,Vector3(k*(w*.5+.015),y+1.15,pz+.4*k),Vector3(k*(w*.5+.015),y+1.15,pz-.4*k),Vector3(k*(w*.5+.015),y+2.1,pz-.4*k),Vector3(k*(w*.5+.015),y+2.1,pz+.4*k),LIT if (x*5+j)%3==0 else F.GLASS,"pglow" if (x*5+j)%3==0 else "enamel",-90.)
 var yb=9.2+7*2.85
 F.cbox(g,Vector3(0,yb+1.5,zc+1.),Vector3(17.,3.0,9.),white,"enamel",BA,.15)
 F.cbox(g,Vector3(0,yb+.12,zc+2.),Vector3(SHIPB*2.+1.,.24,5.),white,"enamel",BA,.05)
 for k in [-1.,1.]:
  F.cbox(g,Vector3(k*(SHIPB-1.2),yb+1.3,zc+2.6),Vector3(3.2,2.6,3.4),white,"enamel",BA,.12)
  F.quad(g,Vector3(k*(SHIPB-1.2)-1.4,yb+1.25,zc+4.32),Vector3(k*(SHIPB-1.2)+1.4,yb+1.25,zc+4.32),Vector3(k*(SHIPB-1.2)+1.4,yb+2.35,zc+4.32),Vector3(k*(SHIPB-1.2)-1.4,yb+2.35,zc+4.32),F.GLASS,"enamel")
  F.rail(g,[Vector3(k*8.6,yb+.24,zc+4.4),Vector3(k*SHIPB,yb+.24,zc+4.4)],white,1.1,2.,false,"enamel",.055)
  F.pipe(g,Vector3(k*(SHIPB-1.5),yb,zc+2.),Vector3(k*9.8,yb-4.,zc+2.),.16,white,"enamel",8)
 F.quad(g,Vector3(-8.2,yb+1.15,zc+5.52),Vector3(8.2,yb+1.15,zc+5.52),Vector3(8.2,yb+2.45,zc+5.52),Vector3(-8.2,yb+2.45,zc+5.52),F.GLASS,"enamel")
 for j in 11:F.bar(g,Vector3(-8.+j*1.6,yb+1.15,zc+5.54),Vector3(-8.+j*1.6,yb+2.45,zc+5.54),.1,.05,white,"enamel",B)
 for k in [-1.,1.]:F.quad(g,Vector3(k*8.52,yb+1.15,zc+1.+3.6*k),Vector3(k*8.52,yb+1.15,zc+1.-3.6*k),Vector3(k*8.52,yb+2.45,zc+1.-3.6*k),Vector3(k*8.52,yb+2.45,zc+1.+3.6*k),F.GLASS,"enamel")
 F.cbox(g,Vector3(0,yb+3.1,zc+1.),Vector3(18.,.22,10.),white,"enamel",BA,.05)
 # мачта с радарами, труба, шлюпка
 for x in [-1.1,1.1]:F.bar(g,Vector3(x,yb+3.2,zc-.6),Vector3(x*.35,yb+11.,zc-.6),.25,.25,white)
 for y in [5.4,7.4,9.6]:F.bar(g,Vector3(-2.2 if y<9. else -1.,yb+y,zc-.6),Vector3(2.2 if y<9. else 1.,yb+y,zc-.6),.4,.12,white,"enamel",U,true)
 F.bar(g,Vector3(-1.9,yb+7.9,zc-.3),Vector3(1.9,yb+7.9,zc-.3),.22,.3,F.paint("e8e8e4",.05),"enamel",U,true)
 for k in [-1.,1.]:F.pipe(g,Vector3(k*6.,yb+3.2,zc),Vector3(k*6.,yb+4.1,zc),.6,white,"enamel",12,.25,true)
 var fr=[]
 for q in [[9.2,1.],[26.,1.],[30.5,.94],[31.2,.86]]:fr.append(F.flat(F.rrect(8.,5.4,1.6,3),Vector3(0,q[0],-85.5),q[1],q[1]))
 F.loft(g,fr,F.paint("d3d2ca",.35),"enamel",true,false,true,.6)
 fr=[]
 for y in [24.2,27.8]:fr.append(F.flat(F.rrect(8.1,5.5,1.65,3),Vector3(0,y,-85.5)))
 F.loft(g,fr,F.paint("1d4f86",.3),"enamel",true,false,false,.6)
 for x in [-1.4,0.,1.4]:F.pipe(g,Vector3(x,31.,-85.8),Vector3(x,33.,-86.2),.45,F.paint("222324",.6),"enamel",10,-1.,false)
 for k in [-1.,1.]:F.logo(g,0,Vector3(k*4.08,25.9,-85.5),Basis(U,k*PI*.5),.95,"f2f2ec","f2f2ec")
 var bt=[]
 for q in [[-3.8,.3,.4],[-3.2,.9,.9],[-1.,1.25,1.15],[1.6,1.25,1.15],[3.,.85,.85],[3.8,.2,.35]]:bt.append(F.ring(F.rrect(q[1]*2.,q[2]*2.,min(q[1],q[2])*.6,3),Vector3(-13.2,18.,zc+q[0])))
 F.loft(g,bt,F.paint("d8541c",.25),"enamel",true,true,true,.4)
 # бак: брашпиль, мачта, якоря; названия на бортах
 F.cbox(g,Vector3(0,11.6,82.),Vector3(5.,1.4,2.4),F.paint("4f6f5c",.5),"enamel",BA,.1)
 for k in [-1.,1.]:F.pipe(g,Vector3(k*2.6-.7,11.9,82.),Vector3(k*2.6+.7,11.9,82.),.8,F.paint("4f6f5c",.6),"enamel",14,-1.,true)
 F.pipe(g,Vector3(0,12.4,88.),Vector3(0,22.,88.),.28,white,"enamel",10,.12)
 for k in [-1.,1.]:
  var a=Vector3(k*SHIPB,7.7,54.)
  var b=Vector3(k*SHIPB,7.7,38.)
  var dir=(b-a) if k<0. else (a-b)
  dir=dir.normalized()
  var nn=dir.cross(U).normalized()
  if nn.x*k<0.:nn=-nn
  var rot=Basis(U.cross(nn).normalized(),U,nn)
  F.text(g,"NORDKAI STAR",(a+b)*.5+nn*.06-U*1.1,rot,1.5,"ecebe3")
  F.cbox(g,Vector3(k*(hull(82.)[1]*.5+hull(82.)[0]*.5+.10),7.3,82.6),Vector3(.5,2.,1.5),F.paint("26282a",.6),"enamel",Basis(U,k*.35),.12)
  # грузовая марка и шкала осадки
  for j in 6:F.text(g,str(6+j),Vector3(k*(hull(48.)[1]+.06),1.4+j*.55,48.),Basis(U,k*PI*.5),.24,"ecebe3")
  F.logo(g,0,Vector3(k*(SHIPB+.05),4.6,2.),Basis(U,k*PI*.5),3.3,"e6e5de","e6e5de")
 F.text(g,"NORDKAI STAR",Vector3(0,6.6,-95.06),Basis(U,PI),.95,"ecebe3")
 F.text(g,"SKARVIK",Vector3(0,5.1,-95.06),Basis(U,PI),.7,"ecebe3")
 for x in [-6.,-2.,2.,6.]:F.cbox(g,Vector3(x,yb-.5,zc+7.),Vector3(.5,.35,.3),Color("fff0d2",1.),"pglow",BA,.04)
 return g.mesh()
static func ship_boxes():
 var rng=RandomNumberGenerator.new()
 rng.seed=4410
 var rows=PackedFloat32Array()
 for b in 10:
  var z=-49.+b*13.1
  var n=10 if b<8 else (8 if b==8 else 6)
  var base=[5,5,4,5,4,5,4,4,3,2][b]
  var H=[]
  for r in n:H.append(clampi(base+rng.randi_range(-2,1),1,6))
  for r in n:
   for h in H[r]:
    var out=r==0 or r==n-1 or h>=H[r]-1 or H[r-1]<=h or H[r+1]<=h or b==0 or b==9 or b==5
    if not out:continue
    var k=skin(rng,"reefer" if rng.randf()<.06 else "dry")
    row(rows,Transform3D(Basis(U,PI if rng.randf()<.5 else 0.),Vector3((r-(n-1)*.5)*2.5,11.14+h*2.6,z)*1.),k[0],k[1])
 return multi(boxmesh(12.192,"dry",2),rows)
static func ship(parent,s,act:Callable,g):
 if g==null:g=G.new()
 var n=G.group(parent,R.at(s,QUAY+1.75+SHIPB,-R.h(s)))
 node(n,F.once("ship",ship_mesh),2600.)
 var mm=MultiMeshInstance3D.new()
 mm.multimesh=F.once("shipbox",ship_boxes)
 mm.visibility_range_end=2200.
 mm.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 n.add_child(mm)
 act.call(parent,n,"moor",s*.01)
 # швартовы к кнехтам и трап
 var rope=F.paint("9c927a",.0)
 for q in [[88.,-28.],[84.,-20.],[80.,10.],[-90.,26.],[-88.,18.],[-84.,-12.]]:
  var a=R.at(s-q[0],QUAY+1.9+SHIPB-hull(q[0])[0],-R.h(s)+hull(q[0])[2]-.4)
  var sb=snapped(s-q[0]+q[1]-6.,24.)+6.
  var b=R.at(sb,QUAY-1.2,.62)
  var prev=a
  for i in 8:
   var f=(i+1)/8.
   var p=a.lerp(b,f)-U*1.1*4.*f*(1.-f)
   F.pipe(g,prev,p,.045,rope,"enamel",5)
   prev=p
 var g0=R.at(s+58.,QUAY-2.6,.1)
 var g1=R.at(s+74.,QUAY+1.6,-R.h(s)+9.2)
 F.stair(g,g0,g1,.9,F.zinc(.62,.15))
 return n
static func tug(g):
 # буксир 26 м, нос к +Z, ноль на ватерлинии
 var zs=[[-13.,.78,.70,2.1],[-10.,.95,.92,2.0],[-2.,1.,1.,2.0],[5.,.98,.90,2.4],[9.5,.72,.52,3.1],[12.2,.38,.16,3.8],[13.4,.10,.02,4.1]]
 var up=[]
 var lo=[]
 for q in zs:
  var w=4.6
  up.append(PackedVector3Array([Vector3(-w*q[1],q[3],q[0]),Vector3(-w*q[2],.3,q[0]),Vector3(w*q[2],.3,q[0]),Vector3(w*q[1],q[3],q[0])]))
  lo.append(PackedVector3Array([Vector3(-w*q[2],.32,q[0]),Vector3(-w*q[2]*.95,-2.,q[0]),Vector3(w*q[2]*.95,-2.,q[0]),Vector3(w*q[2],.32,q[0])]))
 F.loft(g,up,F.paint("1f2a33",.5),"enamel",false,false,false,.7)
 F.loft(g,lo,F.paint("7c2f26",.6),"enamel",false,false,false,.7)
 F.cap_(g,up[0],up[1],F.paint("1f2a33",.5),"enamel")
 for i in up.size()-1:
  F.quad(g,up[i+1][0]-U*.6,up[i+1][3]-U*.6,up[i][3]-U*.6,up[i][0]-U*.6,F.paint("5e5147",.5),"enamel")
  for k in [0,3]:
   F.pipe(g,up[i][k]-U*.25,up[i+1][k]-U*.25,.28,F.RUB,"enamel",8)
   F.bar(g,up[i][k],up[i+1][k],.16,.1,F.paint("e0dfd8",.2))
 var w=F.paint("dedcd2",.3)
 F.cbox(g,Vector3(0,3.2,1.5),Vector3(5.4,2.6,9.),w,"enamel",BA,.25)
 F.cbox(g,Vector3(0,5.5,2.6),Vector3(4.4,2.2,5.4),w,"enamel",BA,.25)
 cabin(g,Vector3(0,6.6,3.2),Vector3(3.9,2.3,3.7),w,.92)
 for k in [-1.,1.]:
  F.pipe(g,Vector3(k*1.7,4.4,-1.8),Vector3(k*1.7,8.2,-1.8),.55,F.paint("c9581f",.3),"enamel",12,.5)
  F.pipe(g,Vector3(k*1.7,8.2,-1.8),Vector3(k*1.7,8.9,-1.9),.42,F.paint("1f2021",.5),"enamel",10)
  for z in [-1.,1.5,4.]:F.disc(g,Vector3(k*2.72,3.5,z),X*k,.28,F.GLASS,"enamel",12)
  for j in 6:stamp(g,fab("tyre",tyre),at(Vector3(k*(4.6*[.95,1.,1.,1.,.98,.86][j]+.18),1.1,-10.+j*3.4)))
 F.pipe(g,Vector3(0,9.,2.4),Vector3(0,14.5,2.2),.13,w,"enamel",8,.05)
 for y in [10.8,12.4]:F.bar(g,Vector3(-1.2,y,2.35),Vector3(1.2,y,2.35),.1,.1,w)
 F.pipe(g,Vector3(-1.2,3.,-6.),Vector3(1.2,3.,-6.),.75,F.paint("4c5a50",.5),"enamel",14,-1.,true)
 F.text(g,"HOCHWALD 2",Vector3(4.42,1.05,-5.),Basis(U,PI*.5),.62,"ecebe3")

# ---------- дальний силуэт: элеватор, трубы, резервуары, конвейер
static func skyline(sd):
 var g=G.new()
 var rng=RandomNumberGenerator.new()
 rng.seed=sd*913+11
 var c=F.conc(.62,1.)
 # элеватор: два ряда силосов и рабочая башня
 for r in 2:
  for i in 7:F.pipe(g,Vector3(i*8.6,0,r*8.6),Vector3(i*8.6,38.,r*8.6),4.25,F.conc(.60+.03*(i%2),1.),"pconc",14,-1.,true)
 F.cbox(g,Vector3(26.,41.,4.3),Vector3(62.,6.,9.),F.conc(.56,.8),"pconc",BA,.1)
 F.cbox(g,Vector3(-9.,29.,4.3),Vector3(12.,58.,13.),c,"pconc",BA,.1)
 for y in 8:F.cbox(g,Vector3(-2.9,10.+y*6.,4.3),Vector3(.3,1.6,8.),F.GLASS,"enamel",BA,.05)
 F.logo(g,0,Vector3(26.,32.,12.95),BA,5.4,"ecebe3","ecebe3")
 F.truss(g,Vector3(-14.,40.,4.),Vector3(-92.,9.,4.),3.,3.2,6.,.35,.2,F.paint("5f7f93",.4))
 for i in 3:F.bar(g,Vector3(-34.-i*22.,0,4.),Vector3(-34.-i*22.,32.-i*8.7,4.),1.,1.,F.paint("5f7f93",.4),"enamel",B)
 # резервуары с лестницей по спирали
 for i in 5:
  var p=Vector3(86.+(i%3)*31.,0,-22.+(i/3)*34.)
  var h=[13.,16.,11.,15.,12.][i]
  var r=[12.,11.,12.5,10.,12.][i]
  F.pipe(g,p,p+U*h,r,F.paint("dcdcd5",.35),"enamel",28)
  F.pipe(g,p+U*h,p+U*(h+1.3),r,F.paint("cfd0cb",.35),"enamel",28,1.,false)
  F.pipe(g,p+U*(h-.3),p+U*h,r+.12,F.zinc(.5,.4),"enamel",28)
  var prev=null
  for k in 13:
   var f=k*.13+i
   var o=p+Vector3(cos(f)*(r+.5),k/12.*h,sin(f)*(r+.5))
   if prev!=null:
    F.bar(g,prev,o,.8,.12,F.zinc(.5,.4))
    F.bar(g,prev+U*1.,o+U*1.,.06,.06,F.zinc(.5,.4))
   prev=o
 # трубы с полосами
 for i in 3:
  var p=Vector3(-60.+i*16.,0,-46.+i*9.)
  var h=[78.,64.,92.][i]
  F.pipe(g,p,p+U*h*.72,2.7,F.conc(.62,1.),"pconc",18,2.0)
  for k in 4:F.pipe(g,p+U*h*(.72+.07*k),p+U*h*(.79+.07*k),2.0-.09*k,F.paint("a5342a" if k%2 else "dedcd4",.3),"enamel",18,1.91-.09*k)
  F.pipe(g,p+U*h*.5,p+U*(h*.5+.3),2.9,F.zinc(.45,.4),"enamel",18,-1.,true)
 # корпуса цехов
 for i in 6:
  var p=Vector3(-40.+i*38.+rng.randf()*8.,0,-40.-rng.randf()*30.)
  var s=Vector3(rng.randf_range(22.,34.),rng.randf_range(9.,21.),rng.randf_range(18.,30.))
  F.cbox(g,p+U*s.y*.5,s,F.paint(["8f979a","6d7f8b","a7a392","b8bcba"][rng.randi()%4],.4),"enamel",BA,.2)
  for k in 3:F.pipe(g,p+Vector3(-6.+k*6.,s.y,0),p+Vector3(-6.+k*6.,s.y+3.+k,0),.7,F.zinc(.5,.4),"enamel",10,-1.,true)
 return g.mesh()
static func plume():
 return F.once("plume",func():
  var g=G.new()
  F.quad(g,Vector3(-26,0,0),Vector3(26,0,0),Vector3(26,74,0),Vector3(-26,74,0),Color(.3,0,0,1),"psteam")
  var p=g.pool["psteam"]
  p.uv=PackedVector2Array([Vector2(0,0),Vector2(1,0),Vector2(1,1),Vector2(0,1)])
  var m=g.mesh()
  m.custom_aabb=AABB(Vector3(-40,0,-40),Vector3(80,80,80))
  return m)
static func far_side(parent,start,idx):
 if idx%3==0:
  var o=R.at(start+90.,-(330.+(idx%4)*55.))
  var n=node(parent,F.once("sky%d"%(idx%2),func():return skyline(idx%2)),3200.,o)
  n.rotation.y=PI*.5+(.3 if idx%2 else -.15)
  for i in 3:
   var p=node(n,plume(),3000.,Vector3(-60.+i*16.,[78.,64.,92.][i]-1.,-46.+i*9.))
   p.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 # дальний мол через акваторию с кранами и штабелями
 if idx%2==0:
  var g=G.new()
  var base=R.at(start+96.,520.+(idx%3)*40.,-R.h(start))
  F.cbox(g,base+U*1.2,Vector3(120.,6.,392.),F.conc(.42,1.),"pconc",BA,.3)
  F.cbox(g,base+Vector3(28.,10.,-70.),Vector3(40.,12.,110.),F.paint("7f8b92",.4),"enamel",BA,.2)
  F.cbox(g,base+Vector3(32.,8.,90.),Vector3(46.,9.,80.),F.paint("a3a79f",.4),"enamel",BA,.2)
  g.done(parent).visibility_range_end=2800.
  for k in 2:
   var c=node(parent,F.once("sts%d%s"%[k*2,k==1],func():return crane_mesh([["23588f","cf8424","c9ccc9","1f3f66"],["22507f","2a5f96","c4c9ca","f3f3ee"]][k],k==1).mesh()),2800.,base+Vector3(-40.,4.2,-90.+k*120.))
   c.rotation.y=PI

# ---------- рабочие: одна склеенная сетка
static func worker(k):
 return F.once("worker%d"%k,func():
  var n=Node3D.new()
  G.person(n,true,k)
  var kids=n.get_children()
  for i in kids.size():
   if i==1:kids[i].rotation.x=.22
   if i==3:kids[i].rotation.x=-.18
  var h=G.Part.new()
  for c in kids:
   var xf=Transform3D(Basis.from_euler(c.rotation),c.position)
   for q in c.mesh.get_surface_count():
    var a=c.mesh.surface_get_arrays(q)
    var n0=h.pt.size()
    h.pt.append_array(xf*a[Mesh.ARRAY_VERTEX])
    h.norm.append_array(Transform3D(xf.basis,Z)*a[Mesh.ARRAY_NORMAL])
    h.uv.append_array(a[Mesh.ARRAY_TEX_UV])
    for v in a[Mesh.ARRAY_COLOR]:h.col.append(Color(v,.03))
    for v in a[Mesh.ARRAY_INDEX]:h.ix.append(v+n0)
  var out=ArrayMesh.new()
  h.submit(out,G.mats["enamel"])
  n.free()
  return out)
# фуры из cars.gd, если модуль уже умеет их строить. Нос в -Z
static func lorry(parent,kind,col,p,yaw):
 var C=load("res://cars.gd")
 var ok=false
 for m in C.get_script_method_list():
  if m.name=="body":ok=true
 if not ok:return null
 var m=F.once("lorry%d%s"%[kind,col],func():return C.body(kind,col,false))
 if m==null:return null
 var n=G.put(parent,m,p,Vector3(0,yaw,0))
 n.visibility_range_end=520.
 return n

# ---------- участок
static func build(parent:Node3D,start:float,rng:RandomNumberGenerator,act:Callable):
 setup()
 var idx=int(round(start/192.))
 var lights=[]
 var left=["yard","park","ware","rtg"][idx%4]
 if idx<126:left="gate"
 elif idx%8==0:left="saw"
 var berth=idx%4==3 and idx>=127
 var water=idx>=126
 var g=G.new()
 var shade=G.new()
 floor_(parent,start,left,berth,left in ["ware","saw"])
 quay(g,start,shade)
 # ---- причал справа
 var Y={}
 var low=berth
 var half=func(p):return "_a" if p<start+96. else "_b"
 var pick=func(r,b,top):
  if rng.randf()<.10:return 0
  return clampi(top-int(abs(r-2.5)*.4)+rng.randi_range(-1,1),1,5)
 if idx>=125:
  for part in 2:
   var s0=start+8.+part*96.
   if berth:
    # у судна только низкие ряды в глубине, вид на борт открыт
    block(Y,shade,rng,s0,24.6,2,5 if part else 6,func(r,b):return 0 if rng.randf()<.25 else rng.randi_range(1,2))
   elif idx%4==2 and part==1:
    block(Y,shade,rng,s0+12.6,22.,3,4,func(r,b):return rng.randi_range(0,2))
   elif idx%4==1:
    block(Y,shade,rng,s0,19.2,4,6,func(r,b):return pick.call(r,b,2+part))
   else:
    block(Y,shade,rng,s0,15.0,6,6 if part==0 else 6,func(r,b):return pick.call(r,b,4))
 if water:
  if berth:
   ship(parent,start+96.,act,g)
   crane(parent,start+52.,idx%7+1,act,false,0,.13*idx,g)
   crane(parent,start+132.,idx%7+2,act,false,0,.13*idx+.41,g)
  elif idx%4==0:crane(parent,start+60.,idx%7+3,act,true,0,0.,g)
  elif idx%4==1:
   crane(parent,start+118.,idx%7+4,act,true,2,0.,g)
   var t=node(parent,made("tug",tug),1500.,R.at(start+50.,QUAY+30.,-R.h(start)))
   t.rotation.y=-.35
   act.call(parent,t,"moor",3.1)
  elif idx%4==2:crane(parent,start+96.,idx%7+1,act,idx%8==6,1,.3,g)
 # ---- двор слева
 if left in ["ware","saw"]:
  var saw=left=="saw"
  var W2={}
  var trucks=0
  for i in 4:
   var v=(idx+i)%2
   var m=F.once("ware%d%s"%[v,saw],func():
    var plan=["DDOPDGDD","GDDHDDPO"][v]
    var cols=[["2b567f","c2c7c8","24374a","9aa7b0"],["98a0a2","cfd0ca","2b567f","2b567f"]][int(saw)]
    return warehouse(plan,cols,saw,v))
   if not W2.has(m):W2[m]=[]
   W2[m].append(R.at(start+i*48.,-30.,.0))
   var q=G.new()
   for k in 8:
    if ["DDOPDGDD","GDDHDDPO"][v][k]=="P":continue
    F.text(q,"%02d"%((idx*8+i*8+k)%64+1),Vector3(.045,5.86,-k*6.-3.),Basis(U,PI*.5),.55,"f0f0ea" if not saw else "23405f")
   if i==1:F.logo(q,0,Vector3(.045,8.75,-24.),Basis(U,PI*.5),1.15,"24476e" if not saw else "24476e","24476e")
   if q.pool.size():stamp(g,q.pool,at(R.at(start+i*48.,-30.)))
   # прицепы и фуры у доков
   for k in 8:
    var t=["DDOPDGDD","GDDHDDPO"][v][k]
    if t!="D" or rng.randf()<.38:continue
    var s=start+i*48.+k*6.+3.
    if k%2==0 and trucks<2:
     var l=lorry(parent,[3,6,3][rng.randi()%3],["d9d9d3","7d2b22","2e5d8c","d8a63a"][rng.randi()%4],R.at(s,-22.1),-PI*.5)
     if l!=null:
      trucks+=1
      continue
    var key=["c9cbc8","2d547f","8f3a2a","d8d6cd"][rng.randi()%4]
    stamp(g,fab("trailer"+key,func(h):trailer(h,key)),at(R.at(s,-22.55,.012),-PI*.5))
  for m in W2:copies(parent,m,W2[m],2200.)
  for k in 3:
   var s=start+rng.randf_range(12.,180.)
   var key="d9851c" if k%2 else "c7a51d"
   stamp(g,fab("fork"+key,func(h):forklift(h,key)),at(R.at(s,-rng.randf_range(15.,21.),.012),rng.randf()*TAU))
  # второй ряд за складами: задний двор
 elif left=="rtg":
  for part in 2:block(Y,shade,rng,start+8.+part*96.,-20.6-5*2.62,6,6,func(r,b):return pick.call(r,b,4))
  for part in 2:block(Y,shade,rng,start+8.+part*96.,-47.6-5*2.62,6,6,func(r,b):return pick.call(r,b,4),false)
  rtg(parent,start+58.,-25.4,act,.2,idx)
  rtg(parent,start+146.,-52.4,act,.7,idx+1)
 elif left=="yard":
  block(Y,shade,rng,start+20.,-38.4,5,5,func(r,b):return pick.call(r,b,3))
  block(Y,shade,rng,start+112.,-46.4,4,5,func(r,b):return pick.call(r,b,2))
  var p=R.at(start+101.,-25.,.012)
  var xf=at(p,.9)
  stamp(g,fab("stacker",func(h):stacker(h)),xf)
  var bx=boxmesh(12.192)
  var hang=xf*(Vector3(0,3.0,3.3)+Vector3(0,.42,-1.).normalized()*9.0-U*1.9-U*HC)
  if not Y.has("c40dryb0"):Y["c40dryb0"]=PackedFloat32Array()
  row(Y["c40dryb0"],Transform3D(xf.basis*Basis(U,PI*.5),hang),Color(LINE[3]),Color(.37,3.,.4,0.))
  stamp(g,fab("stackerB",func(h):stacker(h,"d8a21c")),at(R.at(start+168.,-19.,.012),2.6))
  for k in 5:stamp(g,fab("fork"+"d9851c",func(h):forklift(h,"d9851c")),at(R.at(start+30.+k*29.,-rng.randf_range(16.,30.),.012),rng.randf()*TAU)) if k%2==0 else null
 elif left=="park":
  fence(g,start+6.,start+186.,-13.2)
  for k in 12:
   var s=start+16.+k*13.5
   if rng.randf()<.2:continue
   var l=null
   if k%4==1:l=lorry(parent,[3,6,8,7][rng.randi()%4],["d9d9d3","7d2b22","2e5d8c","d8a63a","3c4246"][rng.randi()%5],R.at(s,-27.,.012),-PI*.5+.35)
   if l==null:stamp(g,fab("trailer"+["c9cbc8","2d547f"][k%2],func(h):trailer(h,["c9cbc8","2d547f"][k%2])),at(R.at(s,-27.,.012),-PI*.5+.35))
  block(Y,shade,rng,start+20.,-62.,6,12,func(r,b):return pick.call(r,b,3))
 else:
  fence(g,start+3.,start+189.,-8.9)
  if idx<125:fence(g,start+3.,start+189.,9.4)
  block(Y,shade,rng,start+20.,-40.,5,12,func(r,b):return pick.call(r,b,2))
 # второй план слева: длинные склады и штабели без подробностей
 if not left in ["rtg"]:
  var m=F.once("wareback",func():return warehouse("GDDGDDGD",["7c8688","b9bcb6","39434a","4b6a86"],false,3))
  copies(parent,m,[R.at(start+20.,-96.-idx%3*9.),R.at(start+90.,-96.-idx%3*9.)],1600.)
 pour(parent,Y)
 # ---- мачты, опоры, мелочь
 for q in [[48.,-12.7],[144.,12.75]]:
  var p=F.lamp(parent,start+q[0],q[1],29.,"high")
  lights.append([p,Color("ffe9c8"),78.,75.,300.])
 if left in ["ware","saw"]:
  for k in 4:lights.append([R.at(start+24.+k*48.,-24.5,5.6),Color("ffd9a4"),9.,24.,150.])
 for j in 12:
  var s=start+j*16.
  if j%4==1:
   for k in [-1.,1.]:stamp(g,fab("guard",guard),at(R.at(s,k*12.45+rng.randfn(0,.05),.01)))
  if rng.randf()<.55:
   var d=[rng.randf_range(31.3,33.2),-rng.randf_range(13.6,15.2)][j%2]
   var p=R.at(s+rng.randf()*12.,d,.012)
   match rng.randi()%5:
    0:
     for k in rng.randi_range(2,5):stamp(g,fab("barrel"+["2c5a86","8a3b26","3f5d49"][k%3],func(h):barrel(h,["2c5a86","8a3b26","3f5d49"][k%3])),at(p+Vector3(rng.randf_range(-.9,.9),0,k*.63)))
    1:stamp(g,fab("pallets",pallets),at(p,rng.randf()))
    2:
     stamp(g,fab("goods",goods),at(p,.1))
     stamp(g,fab("goods",goods),at(p+B*1.1,-.06))
    3:
     for k in 4:stamp(g,fab("cone",cone),at(p+Vector3(rng.randfn(0,.1),0,k*2.2)))
    4:stamp(g,fab("pallets",pallets),at(p+B*.4,1.5+rng.randf()*.2))
 for k in rng.randi_range(1,2):
  var d=[-14.6,32.2,-20.][k%3]
  People.place(parent,R.at(start+rng.randf()*180.,d,.012),rng.randf()*TAU,[11,9][k%2],["guard","radio","phone","idle"][rng.randi()%4])
 # указатели рядов
 for j in 4:
  var s=start+j*48.+3.
  var d=13.1 if j%2 else -13.6
  if left in ["park","gate"] and d<0.:continue
  var p=R.at(s,d)
  F.pipe(g,p,p+U*3.2,.045,F.zinc(.58,.3),"enamel",7,-1.,true)
  F.cbox(g,p+U*2.9,Vector3(.9,.7,.05),F.paint("1d4f86",.12),"enamel",BA,.01)
  F.text(g,"%s%d"%["ABCDEFGH"[idx%8],j+1],p+Vector3(0,2.72,.032),BA,.38,"f3f3ee")
 far_side(parent,start,idx)
 # бетонное ограждение полигона
 if start>27600. and start<28800.:
  for k in [-1.,1.]:F.barrier(g,start,k*5.0,192.,6.)
 if start<=29960. and start+192.>29960.:gate(parent,29960.,lights)
 if shade.pool.size():shade.done(parent).cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 g.done(parent).visibility_range_end=1700.
 return lights
# портал въезда в терминал
static func gate(parent,s,lights):
 F.gantry(parent,s,[{"k":"terminal","x":3.3,"w":4.4,"h":2.2},{"k":"trucks","x":-3.3,"w":4.4,"h":2.2}])
 lights.append([R.at(s,0,6.),Color("d4e5ff"),2.3,8.,150.])

# ---------- движение. Вызывать из world.move_props для режимов sts, rtg, moor
static func move(n,mode,par,p,clk):
 match mode:
  "sts":
   # цикл 76 с: судно -> берег с грузом, обратно пустым
   var t=fposmod(clk/76.+par,1.)
   var go=smoothstep(.16,.40,t)-smoothstep(.66,.90,t)
   n.position.x=lerp(29.5,-3.,go)
   var dip=max(1.-smoothstep(.0,.13,min(t,1.-t)),1.-smoothstep(.0,.13,abs(t-.53)))
   var y=lerp(-8.,-20. if go<.5 else -32.,dip)
   n.get_child(0).scale.y=-y-3.4
   n.get_child(1).position.y=y
   n.get_child(1).get_child(0).visible=t>.0 and t<.53
  "rtg":
   var t=fposmod(clk/58.+par,1.)
   n.position.x=lerp(-7.5,7.2,smoothstep(.1,.42,t)-smoothstep(.6,.92,t))
   var dip=max(1.-smoothstep(.0,.09,min(t,1.-t)),1.-smoothstep(.0,.09,abs(t-.51)))
   var y=lerp(-3.8,-9.6,dip)
   n.get_child(0).scale.y=-y-.6
   n.get_child(1).position.y=y
   n.get_child(1).get_child(0).visible=t<.51
  "moor":
   n.position=p+Vector3(.05*sin(clk*.21+par),.09*sin(clk*.47+par),0.)
   n.rotation.z=.0035*sin(clk*.39+par)

static func demo(i):
 setup()
 var n=Node3D.new()
 var act=func(_p,_n,_m,_v):pass
 match int(i):
  0:
   var rng=RandomNumberGenerator.new()
   rng.seed=5
   var k=0
   for q in [["dry",12.192],["dry",12.192],["reefer",12.192],["dry",6.058],["tank",6.058]]:
    for h in 2:
     var s=skin(rng,q[0])
     var r=PackedFloat32Array()
     row(r,Transform3D(Basis(U,PI if h else 0.),Vector3(k*2.75,h*HC,0)),s[0],Color(s[1].r,k*2+h,.35+.4*h,0.))
     scatter(n,boxmesh(q[1],q[0]),r)
    k+=1
   F.shots(n,[[Vector3(-6.,2.2,12.),Vector3(1.5,2.6,3.),45.],[Vector3(2.5,1.9,10.5),Vector3(1.6,1.9,6.),50.],[Vector3(-8.,2.6,3.),Vector3(0.,2.9,-1.),50.],[Vector3(8.,3.4,11.),Vector3(8.,2.6,3.),50.]])
  1:
   crane(n,25080.,4,act)
   n.get_child(0).position=Vector3(0,0,0)
   crane(n,25130.,5,act,true,2)
   n.get_child(1).position=Vector3(0,0,-60)
   F.shots(n,[[Vector3(-46,2.6,60),Vector3(10,30,-10),60.],[Vector3(-24,2.,20),Vector3(-6.,12.,0),65.],[Vector3(60,8.,70),Vector3(10,32,-10),60.],[Vector3(-2,40.,34),Vector3(12.,38.,0),60.]])
  2:
   rtg(n,25080.,0.,act)
   n.get_child(0).position=Z
   F.shots(n,[[Vector3(22,2.6,26),Vector3(0,9,0),55.],[Vector3(17,1.8,9),Vector3(12.,3.,2.),55.],[Vector3(-22,3,14),Vector3(-8,8,0),60.],[Vector3(8,16.,12),Vector3(-2.,18.,0),60.]])
  3:
   node(n,warehouse("DDOPDGHD",["2b567f","c2c7c8","24374a","9aa7b0"],false,1),0.)
   node(n,warehouse("GDDHDDPO",["98a0a2","cfd0ca","2b567f","2b567f"],true,1),0.,Vector3(0,0,48.))
   F.shots(n,[[Vector3(26,2.6,30),Vector3(0,4.5,-10.),55.],[Vector3(11,1.9,-12),Vector3(0,2.8,-17.),60.],[Vector3(16,1.9,-30),Vector3(0,3.5,-40.),55.],[Vector3(30,12.,80),Vector3(-6,6,30.),50.]])
  5:
   var g=G.new()
   stamp(g,fab("stacker",func(h):stacker(h)),at(Z))
   stamp(g,fab("fork",func(h):forklift(h)),at(Vector3(5.5,0,1.)))
   stamp(g,fab("trailer",func(h):trailer(h)),at(Vector3(-9.,0,0)))
   stamp(g,fab("mooring",mooring),at(Vector3(5.,0,-3.)))
   stamp(g,fab("barrel",func(h):barrel(h)),at(Vector3(4.,0,-3.)))
   stamp(g,fab("cone",cone),at(Vector3(3.2,0,-3.)))
   stamp(g,fab("pallets",pallets),at(Vector3(6.4,0,-3.)))
   stamp(g,fab("tyre",tyre),at(Vector3(7.6,.62,-3.)))
   stamp(g,fab("guard",guard),at(Vector3(8.4,0,-3.)))
   g.done(n)
   node(n,worker(0),0.,Vector3(4.3,0,-1.4))
   F.shots(n,[[Vector3(9,3.2,-11),Vector3(0,2.6,0),55.],[Vector3(8,1.7,-6.5),Vector3(5.8,.8,-1.),50.],[Vector3(-14,2.2,9),Vector3(-9,2.,1.),55.],[Vector3(8,3.,10),Vector3(0,2.,0),55.]])
  6:
   var h=G.group(n)
   ship(h,0.,act,null)
   for c in h.get_children():c.position-=R.at(0.,QUAY+1.75+SHIPB,-R.h(0.))
   F.shots(n,[[Vector3(-46,7.,150),Vector3(0,12,50.),55.],[Vector3(-40,7.6,30),Vector3(0,12,-60.),60.],[Vector3(-30,9.,75),Vector3(-6,8,80.),50.],[Vector3(-90,40.,-150),Vector3(0,14,-30.),50.]])
  8:
   node(n,skyline(0),0.)
   F.shots(n,[[Vector3(60,3.,260),Vector3(20,30,0.),50.],[Vector3(20,3.,90),Vector3(10,20,0.),60.],[Vector3(170,20.,90),Vector3(80,10,0.),50.],[Vector3(-90,3.,130),Vector3(-30,40,0.),60.]])
  _:
   # 7 сухо, 9 мокро: участки 129..132 с дороги
   var h=G.group(n,-R.at(25056.))
   var rng=RandomNumberGenerator.new()
   for q in [129,130,131,132]:
    rng.seed=46236+q
    var t=Time.get_ticks_msec()
    build(h,q*192.,rng,act)
    print("INFO port ",q," ms ",Time.get_ticks_msec()-t)
   if int(i)==9:climate(1.,1.,0.,3.7,1.)
   F.shots(n,[[Vector3(1.94,2.6,-18.),Vector3(3.,3.6,-80.),62.],[Vector3(1.94,2.6,-40.),Vector3(40.,9.,-130.),62.],[Vector3(1.94,2.6,-20.),Vector3(-30.,4.,-62.),62.],[Vector3(8.,14.,-10.),Vector3(2.,3.,-110.),62.]])
 return n
