extends RefCounted
# Дорожная арматура и общий набор строителей для port.gd.
# UV в метрах. Краска "enamel" (альфа 0..0.5 ржавчина, 0.5..0.99 цинк), бетон "pconc" (альфа потёки), лист "pclad" (альфа вид профиля).
const G=preload("res://geo.gd")
const R=preload("res://road.gd")
const U=Vector3.UP
const X=Vector3.RIGHT
const B=Vector3.BACK
const Z=Vector3.ZERO
const ADV=[.2109,.2109,.2969,.4883,.4492,.5352,.5078,.1406,.2656,.2656,.3359,.4141,.1758,.375,.1758,.2969,.4297,.2617,.4023,.4141,.4453,.4258,.4023,.3945,.4414,.4023,.1758,.1758,.332,.3594,.3359,.3359,.6953,.5078,.5039,.4844,.5117,.4688,.4375,.5039,.5312,.2148,.3945,.5,.4492,.6094,.5469,.5039,.4883,.5117,.5078,.4805,.375,.5117,.457,.6602,.4414,.3945,.4258,.2305,.2969,.2305,.3945,.3398,.2305,.4141,.4258,.3906,.4219,.418,.2461,.4219,.4375,.1953,.2109,.4141,.2266,.668,.4375,.4258,.4258,.4219,.332,.4062,.2539,.4336,.3906,.6055,.4023,.3789,.3867,.2812,.2148,.2812,.4023,.5078,.5039,.5117,.4141,.4258,.4336,.4336,.2852,.86,.86,.86]
const SPECIAL="ÄÖÜäöüß°→←↑"
const CAP=.5547
const BA=Basis.IDENTITY
const GLASS=Color(.10,.13,.16,.5)
const RUB=Color(.105,.10,.095,.02)
static var store={}
static var gate=Mutex.new()
static var made=false
static var wets=[]
static var lits=[]
static func tex(n):
 return load("res://data/"+n)
static func setup():
 if made:return
 made=true
 var st=tex("port_stain.jpg")
 var ru=tex("port_rust.jpg")
 var mk=tex("port_marks.png")
 var M=G.mats
 M["enamel"]=G.shader("enamel",{"patina":st,"wear":G.tx("gravel"),"rustmap":ru})
 M["pconc"]=G.shader("port_conc",{"stain":st,"stain_n":tex("port_stain_n.jpg")})
 M["pclad"]=G.shader("port_clad",{"stain":st,"rustmap":ru})
 M["pink"]=G.shader("port_ink",{"marks":mk})
 M["psign"]=G.shader("port_sign",{"face":tex("port_signs.png"),"stain":st})
 M["pmesh"]=G.shader("port_mesh")
 M["pbox"]=G.shader("port_box",{"marks":mk,"stain":st,"rustmap":ru})
 M["pglow"]=G.shader("port_glow",{"lit":1.})
 M["psteam"]=G.shader("port_steam")
 M["pgrd"]=G.shader("harbour",{"yard":G.tx("dock"),"stone":G.tx("concrete"),"tar":G.tx("tarmac"),"tar_n":G.tx("tarmac_n"),"worn":G.tx("asphalt"),"slab":tex("port_slab.jpg"),"slab_n":tex("port_slab_n.jpg"),"stain":st})
 G.standard("prub",.86,0.)
 # в игре их создаёт world.setup, здесь запас для стенда
 if not M.has("shadow"):M["shadow"]=G.shader("contact")
 if not M.has("galva"):M["galva"]=G.shader("galva",{"stain":G.tx("base")})
 for k in ["enamel","pconc","pclad","pink","psign","pmesh","pbox","pgrd"]:wets.append(M[k])
 for k in ["pglow","psign"]:lits.append(M[k])
# вызывать из world.climate: мокрый слой, дождь, снег, часы, 0..1 горят ли фонари
static func climate(wet,rain,snow,clk,lit):
 for m in wets:
  m.set_shader_parameter("wet",wet)
  m.set_shader_parameter("snow",snow)
 var g=G.mats["pgrd"]
 g.set_shader_parameter("rain",rain)
 g.set_shader_parameter("clock",clk)
 for m in lits:m.set_shader_parameter("lit",lit)
 G.mats["psteam"].set_shader_parameter("clock",clk)
static func once(key,make:Callable):
 G.grab(gate)
 var r=store.get(key)
 if r==null:
  r=make.call()
  store[key]=r
 gate.unlock()
 return r
static func paint(hex,rust=.3)->Color:
 return Color(Color(hex),rust*.49)
static func zinc(v=.64,wear=.2)->Color:
 return Color(v*.97,v,min(1.,v*1.01),.505+.48*wear)
static func conc(v=.62,run=.6)->Color:
 return Color(v,v*.985,v*.95,run)
static func clad(hex,kind=1.)->Color:
 return Color(Color(hex),kind)

# ---------- примитивы
static func quad(g,a,b,c,d,col,m,u0=0.,v0=0.):
 var h=g.part(m)
 var n=(b-a).cross(d-a).normalized()
 var i=h.pt.size()
 var u=a.distance_to(b)
 var v=a.distance_to(d)
 h.pt.append_array(PackedVector3Array([a,b,c,d]))
 h.norm.append_array(PackedVector3Array([n,n,n,n]))
 h.uv.append_array(PackedVector2Array([Vector2(u0,v0),Vector2(u0+u,v0),Vector2(u0+u,v0+v),Vector2(u0,v0+v)]))
 h.col.append_array(PackedColorArray([col,col,col,col]))
 h.ix.append_array(PackedInt32Array([i,i+2,i+1,i,i+3,i+2]))
# четырёхгранный брусок от a до b: 8 треугольников, с торцами 12
static func bar(g,a,b,w,h,col,m="enamel",up=U,cap=false):
 var d=b-a
 var l=d.length()
 if l<.0001:return
 d/=l
 if abs(d.dot(up.normalized()))>.985:up=B if abs(d.z)<.9 else X
 var s=d.cross(up).normalized()
 var t=s.cross(d)
 var S=s*w*.5
 var T=t*h*.5
 var q=g.part(m)
 var C=[a-S-T,a+S-T,a+S+T,a-S+T]
 var D=d*l
 var N=[-t,s,t,-s]
 for k in 4:
  var i=q.pt.size()
  var p0=C[k]
  var p1=C[(k+1)%4]
  var e=w if k%2==0 else h
  var n=N[k]
  q.pt.append_array(PackedVector3Array([p0,p1,p1+D,p0+D]))
  q.norm.append_array(PackedVector3Array([n,n,n,n]))
  q.uv.append_array(PackedVector2Array([Vector2(0,0),Vector2(0,e),Vector2(l,e),Vector2(l,0)]))
  q.col.append_array(PackedColorArray([col,col,col,col]))
  q.ix.append_array(PackedInt32Array([i,i+1,i+2,i,i+2,i+3]))
 if cap:
  quad(g,C[0],C[1],C[2],C[3],col,m)
  quad(g,C[3]+D,C[2]+D,C[1]+D,C[0]+D,col,m)
# труба с гладкими нормалями, торцы по желанию
static func pipe(g,a,b,r,col,m="enamel",n=6,r2=-1.,cap=false):
 var d=b-a
 var l=d.length()
 if l<.0001:return
 d/=l
 if r2<0.:r2=r
 var s=d.cross(U if abs(d.y)<.95 else X).normalized()
 var t=s.cross(d)
 var q=g.part(m)
 var i0=q.pt.size()
 var vo=10. if m is String and m=="pconc" else 0.
 for k in n+1:
  var f=TAU*k/n
  var o=s*cos(f)+t*sin(f)
  var nn=(o+d*((r-r2)/l)).normalized()
  q.v(a+o*r,nn,Vector2(0.,f*r+vo),col)
  q.v(b+o*r2,nn,Vector2(l,f*r+vo),col)
  if k:
   var i=i0+k*2
   q.ix.append_array(PackedInt32Array([i-2,i+1,i-1,i-2,i,i+1]))
 if cap:
  disc(g,b,d,r2,col,m,n)
  disc(g,a,-d,r,col,m,n)
static func disc(g,c,d,r,col,m="enamel",n=8):
 var s=d.cross(U if abs(d.y)<.95 else X).normalized()
 var t=s.cross(d)
 var q=g.part(m)
 var i0=q.pt.size()
 for k in n:
  var f=TAU*k/n
  q.v(c+(s*cos(f)+t*sin(f))*r,d,Vector2(cos(f),sin(f))*r+Vector2(r,r),col)
  if k>1:q.ix.append_array(PackedInt32Array([i0,i0+k-1,i0+k]))
static var CI=PackedInt32Array()
# коробка с фаской: 24 вершины, 44 треугольника, нормали граней тянутся через фаску
static func cbox(g,p,s,col,m="enamel",rot=BA,ch=.03):
 if rot is Vector3:rot=Basis.from_euler(rot)
 var h=g.part(m)
 var e=s*.5
 ch=min(ch,min(e.x,min(e.y,e.z))*.7)
 var i0=h.pt.size()
 var first=CI.is_empty()
 var id={}
 var P=[]
 for i in 3:
  var a=(i+1)%3
  var b=(i+2)%3
  for j in [-1.,1.]:
   var n=Z
   n[i]=j
   n=rot*n
   for c in [[-1.,-1.],[1.,-1.],[1.,1.],[-1.,1.]]:
    var o=Z
    o[i]=j*e[i]
    o[a]=c[0]*(e[a]-ch)
    o[b]=c[1]*(e[b]-ch)
    if first:
     var sg=Vector3i()
     sg[i]=int(j)
     sg[a]=int(c[0])
     sg[b]=int(c[1])
     id["%d%s"%[i,sg]]=P.size()
     P.append(o)
    h.v(p+rot*o,n,Vector2(o.x+e.x,o.y+e.y) if i==2 else (Vector2(o.z+e.z,o.y+e.y) if i==0 else Vector2(o.x+e.x,o.z+e.z)),col)
 if first:
  # индексы граней, рёбер и углов считаются один раз
  var C=PackedInt32Array()
  var T=[]
  for k in 6:T.append_array([[k*4,k*4+1,k*4+2],[k*4,k*4+2,k*4+3]])
  for i in 3:
   var a=(i+1)%3
   var b=(i+2)%3
   for ja in [-1,1]:
    for jb in [-1,1]:
     var v0=Vector3i()
     v0[i]=-1
     v0[a]=ja
     v0[b]=jb
     var v1=v0
     v1[i]=1
     var q=[id["%d%s"%[a,v0]],id["%d%s"%[a,v1]],id["%d%s"%[b,v1]],id["%d%s"%[b,v0]]]
     T.append_array([[q[0],q[1],q[2]],[q[0],q[2],q[3]]])
  for x in [-1,1]:
   for y in [-1,1]:
    for z in [-1,1]:
     var v=Vector3i(x,y,z)
     T.append([id["0%s"%v],id["1%s"%v],id["2%s"%v]])
  for t in T:
   var n=(P[t[1]]-P[t[0]]).cross(P[t[2]]-P[t[0]])
   if n.dot(P[t[0]]+P[t[1]]+P[t[2]])>0.:C.append_array(PackedInt32Array([t[0],t[2],t[1]]))
   else:C.append_array(PackedInt32Array(t))
  CI=C
 for k in CI:h.ix.append(i0+k)
# лофт. Кольца идут вдоль оси, точки против часовой, если смотреть навстречу ходу
static func loft(g,rings,col,m="enamel",closed=true,capa=true,capb=true,sharp=.72,cols=null):
 var q=g.part(m)
 var nr=rings.size()
 var np=rings[0].size()
 var ne=np if closed else np-1
 var N=[]
 for i in nr-1:
  var row=PackedVector3Array()
  for j in ne:
   var k=(j+1)%np
   row.append((rings[i+1][k]-rings[i][j]).cross(rings[i+1][j]-rings[i][k]).normalized())
  N.append(row)
 var l=0.
 var us=PackedFloat32Array([0.])
 for i in nr-1:
  l+=((rings[i+1][0]+rings[i+1][np/2])*.5).distance_to((rings[i][0]+rings[i][np/2])*.5)
  us.append(l)
 var vs=PackedFloat32Array([10. if m is String and m=="pconc" else 0.])
 var big=rings[nr/2]
 for j in ne:vs.append(vs[-1]+big[j].distance_to(big[(j+1)%np]))
 for i in nr-1:
  var c0=col if cols==null else cols[i]
  for j in ne:
   var n0=N[i][j]
   var k0=q.pt.size()
   for w in 4:
    var ii=i+(1 if w==1 or w==2 else 0)
    var jj=j+(1 if w>1 else 0)
    var nn=n0
    for a in [ii-1,ii]:
     if a<0 or a>=nr-1:continue
     for b in [jj-1,jj]:
      if closed:b=posmod(b,ne)
      elif b<0 or b>=ne:continue
      if a==i and b==j:continue
      var o=N[a][b]
      if o.dot(n0)>sharp:nn+=o
    q.v(rings[ii][jj%np],nn.normalized(),Vector2(us[ii],vs[jj]),c0)
   q.ix.append_array(PackedInt32Array([k0,k0+1,k0+2,k0,k0+2,k0+3]))
 for e in 2:
  if not (capa if e==0 else capb):continue
  cap_(g,rings[0] if e==0 else rings[-1],rings[1] if e==0 else rings[-2],col if cols==null else cols[0 if e==0 else -1],m)
static func cap_(g,r,inner,col,m):
 var q=g.part(m)
 var c=Z
 for p in r:c+=p
 c/=r.size()
 var ci=Z
 for p in inner:ci+=p
 var nrm=Z
 for j in r.size():nrm+=(r[j]-c).cross(r[(j+1)%r.size()]-c)
 nrm=nrm.normalized()
 if nrm.dot(c-ci/inner.size())<0.:nrm=-nrm
 var k0=q.pt.size()
 q.v(c,nrm,Vector2(c.x+c.z,c.y),col)
 for p in r:q.v(p,nrm,Vector2(p.x+p.z,p.y),col)
 for j in r.size():
  var a=k0+1+j
  var b=k0+1+(j+1)%r.size()
  if (r[j]-c).cross(r[(j+1)%r.size()]-c).dot(nrm)>0.:q.ix.append_array(PackedInt32Array([k0,b,a]))
  else:q.ix.append_array(PackedInt32Array([k0,a,b]))
static func ring(poly,p,sx=1.,sy=1.,bas=BA)->PackedVector3Array:
 var o=PackedVector3Array()
 for v in poly:o.append(p+bas*Vector3(v.x*sx,v.y*sy,0.))
 return o
# кольцо в горизонтальной плоскости для лофта вверх
static func flat(poly,p,sx=1.,sy=1.)->PackedVector3Array:
 var o=PackedVector3Array()
 for v in poly:o.append(p+Vector3(v.x*sx,0.,-v.y*sy))
 return o
static func rrect(w,h,r,n=2):
 var o=[]
 for k in 4:
  var c=Vector2([1,-1,-1,1][k]*(w*.5-r),[1,1,-1,-1][k]*(h*.5-r))
  for j in n+1:o.append(c+Vector2.from_angle(PI*.5*(k+float(j)/n))*r)
 return o
static func circle(r,n=28):
 var o=[]
 for k in n:o.append(Vector2.from_angle(TAU*k/n)*r)
 return o
static func frame(d,up=U):
 if abs(d.dot(up))>.985:up=B if abs(d.z)<.9 else X
 var s=up.cross(d).normalized()
 return Basis(s,d.cross(s),d)
static func extrude(g,poly,a,b,col,m="enamel",up=U,sharp=.8,caps=true):
 var bas=frame((b-a).normalized(),up)
 loft(g,[ring(poly,a,1.,1.,bas),ring(poly,b,1.,1.,bas)],col,m,true,caps,caps,sharp)
static func hbeam(g,a,b,w,h,col,m="enamel",up=U,t=.02):
 var x=w*.5
 var y=h*.5
 var k=t*.6
 extrude(g,[Vector2(-x,-y),Vector2(x,-y),Vector2(x,-y+t),Vector2(k,-y+t),Vector2(k,y-t),Vector2(x,y-t),Vector2(x,y),Vector2(-x,y),Vector2(-x,y-t),Vector2(-k,y-t),Vector2(-k,-y+t),Vector2(-x,-y+t)],a,b,col,m,up,.8,false)
# перила по ломаной: стойки, поручень, колено, бортик
static func rail(g,pts,col,h=1.1,step=1.6,toe=true,m="enamel",t=.045):
 for i in pts.size()-1:
  var a=pts[i]
  var b=pts[i+1]
  var n=maxi(1,int(round(a.distance_to(b)/step)))
  for j in n+(1 if i==pts.size()-2 else 0):
   var p=a.lerp(b,float(j)/n)
   bar(g,p,p+U*h,t,t,col,m,b-a)
  bar(g,a+U*h,b+U*h,t*1.15,t,col,m)
  bar(g,a+U*h*.54,b+U*h*.54,t*.8,t*.7,col,m)
  if toe:bar(g,a+U*.07,b+U*.07,.012,.14,col,m)
# вертикальная лестница с дугами ограждения; face_ направление наружу
static func ladder(g,a,h,face_,col,cage=true,m="enamel",w=.46):
 var s=U.cross(face_).normalized()
 for k in [-1,1]:bar(g,a+s*k*w*.5,a+s*k*w*.5+U*h,.05,.02,col,m,face_)
 for j in int(h/.3):pipe(g,a+U*(.25+j*.3)-s*w*.5,a+U*(.25+j*.3)+s*w*.5,.013,col,m,3)
 if cage and h>3.:
  var n=maxi(1,int((h-2.2)/1.1))
  for j in n+1:
   var y=2.3+(h-2.4)*j/n
   var prev=null
   for i in 6:
    var f=PI*i/5.
    var p=a+U*y+s*cos(f)*w*.72+face_*sin(f)*.68
    if prev!=null:bar(g,prev,p,.012,.05,col,m)
    prev=p
  for i in [1,2,3,4]:
   var f=PI*i/5.
   var p=a+s*cos(f)*w*.72+face_*sin(f)*.68
   bar(g,p+U*2.3,p+U*(h-.1),.035,.012,col,m,face_)
# наклонный марш
static func stair(g,a,b,w,col,m="enamel",steps=0):
 var d=b-a
 var f=Vector3(d.x,0,d.z)
 var s=f.cross(U).normalized()*w*.5
 var e=f.normalized()*.14
 if steps==0:steps=int(abs(d.y)/.24)
 for k in [-1,1]:bar(g,a+s*k,b+s*k,.05,.24,col,m)
 for j in steps:
  var p=a+d*(j+.5)/steps
  quad(g,p-s-e,p+s-e,p+s+e,p-s+e,col,m)
 for k in [-1,1]:
  var n=maxi(1,int(f.length()/1.6))
  for j in n+1:
   var p=a.lerp(b,float(j)/n)+s*k
   bar(g,p,p+U*1.05,.04,.04,col,m)
  bar(g,a+s*k+U*1.05,b+s*k+U*1.05,.045,.045,col,m)
  bar(g,a+s*k+U*.55,b+s*k+U*.55,.03,.03,col,m)
# решётчатая ферма прямоугольного сечения, a и b по оси нижней грани
static func truss(g,a,b,w,h,bay,chord,web,col,m="enamel",up=U,floor_=true):
 var d=(b-a).normalized()
 var s=d.cross(up).normalized()*w*.5
 var t=up*h
 var n=maxi(1,int(round(a.distance_to(b)/bay)))
 for k in [-1,1]:
  for y in 2:bar(g,a+s*k+t*y,b+s*k+t*y,chord,chord,col,m,up)
 for j in n+1:
  var p=a.lerp(b,float(j)/n)
  for k in [-1,1]:bar(g,p+s*k,p+s*k+t,web,web,col,m,d)
  for y in 2:bar(g,p-s+t*y,p+s+t*y,web,web,col,m,up)
  if j<n:
   var q=a.lerp(b,float(j+1)/n)
   for k in [-1,1]:
    if j%2==0:bar(g,p+s*k,q+s*k+t,web,web,col,m,s)
    else:bar(g,p+s*k+t,q+s*k,web,web,col,m,s)
   var e=1. if j%2 else -1.
   bar(g,p+s*e+t,q-s*e+t,web*.8,web*.8,col,m,up)
   if floor_:bar(g,p+s*e,q-s*e,web*.8,web*.8,col,m,up)
static func glyph(ch):
 var i=SPECIAL.find(ch)
 return 95+i if i>=0 else clampi(ch.unicode_at(0)-32,0,94)
static func width(s,size):
 var w=0.
 for ch in s:w+=ADV[glyph(ch)]
 return w*size/CAP
# строка текста прямо в сетку: size высота прописной буквы в метрах, p точка базовой линии, лицом к +Z базиса
static func text(g,s,p,rot,size,col="f3f3ee",align=0,m="pink"):
 if rot is Vector3:rot=Basis.from_euler(rot)
 var h=g.part(m)
 var cell=size/CAP
 var x=-width(s,size)*[.5,0.,1.][align]
 col=Color(col)
 for ch in s:
  var i=glyph(ch)
  var w=ADV[i]*cell
  var c=x+w*.5
  x+=w
  if ch==" ":continue
  var o=Vector2(i%16*128,1000+i/16*128)
  var e=min(.5,ADV[i]*.5+.05)
  var k=h.pt.size()
  for v in 4:
   var a=[-e,e,e,-e][v]
   var b=[.01,.01,.99,.99][v]
   h.v(p+rot*Vector3(c+a*cell,(b-.219)*cell,0),rot.z,(o+Vector2((.5+a)*128.,(1.-b)*128.))/2048.,col)
  h.ix.append_array(PackedInt32Array([k,k+2,k+1,k,k+3,k+2]))
# логотип линии из атласа контейнеров
static func logo(g,line,p,rot,size,col="f3f3ee",accent=null):
 if rot is Vector3:rot=Basis.from_euler(rot)
 var h=g.part("pink")
 var o=Vector2(line%2*1024,line/2*200)
 for e in 2:
  var c=Color(col) if e==0 or accent==null else Color(accent)
  if e:c.a=.5
  var k=h.pt.size()
  for v in 4:
   var a=Vector2([0,1,1,0][v],[0,0,1,1][v])
   h.v(p+rot*Vector3((a.x-.5)*size*5.12,(a.y-.5)*size,.002*e),rot.z,(o+Vector2(a.x*1024.,(1.-a.y)*200.))/2048.,c)
  h.ix.append_array(PackedInt32Array([k,k+2,k+1,k,k+3,k+2]))
# прямоугольник из атласа щитов: 0..11 большие, 100+i мелкие
static func region(cell):
 var S=Vector2(4096,2048)
 if cell<100:return Rect2(Vector2(cell%4*1024+3,cell/4*512+3)/S,Vector2(1018,506)/S)
 cell-=100
 return Rect2(Vector2(cell%16*256+4,1536+cell/16*256+4)/S,Vector2(248,248)/S)
# лицо щита произвольной формы против часовой, к +Z базиса
static func face(g,cell,poly,sz,p,rot=BA,shift=Vector2.ZERO):
 var h=g.part("psign")
 var r=region(cell)
 var i0=h.pt.size()
 for v in poly:h.v(p+rot*Vector3(v.x,v.y,0.),rot.z,r.position+r.size*(Vector2(v.x/sz.x+.5,.5-v.y/sz.y)+shift),Color.WHITE)
 for j in range(1,poly.size()-1):h.ix.append_array(PackedInt32Array([i0,i0+j+1,i0+j]))
static func trigon(r,c=.05):
 var o=[]
 for k in 3:
  var f=PI*.5+TAU*k/3.
  for j in 4:o.append(Vector2.from_angle(f)*(r-2.*c)+Vector2.from_angle(f-PI/3.+j*TAU/9.)*c)
 return o
# тыл и торец пластины из алюминия
static func blank(g,poly,p,rot,col,t=.012):
 loft(g,[ring(poly,p-rot.z*t,1.,1.,rot),ring(poly,p-rot.z*.0015,1.,1.,rot)],col,"enamel",true,true,false,.6)
static func plate(g,poly,p,col,rot=BA):
 var h=g.part("enamel")
 var i0=h.pt.size()
 for v in poly:h.v(p+rot*Vector3(v.x,v.y,0),rot.z,v,col)
 for j in range(1,poly.size()-1):h.ix.append_array(PackedInt32Array([i0,i0+j+1,i0+j]))

# ---------- портал автобана
const SIGN={"westmark":0,"nordkai":1,"alpensee":2,"hochwald":3,"skarvik":4,"ausfahrt":5,"kirchen":6,"lanes":7,"distance":8,"terminal":9,"trucks":10,"skarvik_exit":11}
const LED={"v60":109,"v80":110,"v100":111,"v120":112}
# щит на стойках: лицо к +Z или тыл, если back
static func board(g,cell,c,w,h,back):
 var rot=Basis(U,PI) if back else BA
 var f=rot.z
 var sd=rot.x
 var poly=rrect(w,h,.17,4)
 var al=zinc(.56,.12)
 var p=c+f*.86
 face(g,cell,poly,Vector2(w,h),p,rot)
 blank(g,poly,p,rot,al,.035)
 var n=int(h/.30)
 for j in n:
  var y=-h*.5+.15+j*(h-.30)/max(1,n-1)
  bar(g,p-f*.075-sd*(w*.5-.10)+U*y,p-f*.075+sd*(w*.5-.10)+U*y,.075,.05,al)
 for k in [-.33,.33]:
  hbeam(g,p-f*.18+sd*w*k-U*(h*.5+.02),p-f*.18+sd*w*k+U*(h*.5+.06),.11,.13,zinc(.50,.35),"enamel",f,.012)
  for y in [-.55,.52]:bar(g,p-f*.18+sd*w*k+U*y,c+f*.44+sd*w*k+U*y,.09,.12,zinc(.48,.4))
static func gantry(parent,s,signs:Array=[]):
 var w=R.edge(s)+1.75
 var n=G.group(parent,R.at(s),R.rot(s))
 G.put(n,once("gantry%d"%int(w*10.),func():return portal(w)))
 var g=G.new()
 if signs.is_empty():signs=[["alpensee","hochwald"],["skarvik","-hochwald"],["westmark","ausfahrt","v100","v100","-lanes","-hochwald"],["kirchen"],["nordkai"]][R.region(s)]
 var big=w>8.
 var front=[]
 var back=[]
 var leds=[]
 for q in signs:
  if q is Dictionary:
   board(g,SIGN.get(q.k,0),Vector3(q.x,7.02,0.),q.get("w",4.7),q.get("h",2.35),q.get("back",false))
   continue
  var name=String(q)
  if LED.has(name.trim_prefix("-")):leds.append(name)
  elif name.begins_with("-"):back.append(name.substr(1))
  else:front.append(name)
 var W=4.9 if big else 4.1
 for set_ in 2:
  var L=back if set_ else front
  var side=-1. if set_ else 1.
  for i in L.size():
   var span=(w-.9)/max(1,L.size()) if big else w-.3
   var x=side*(.55+span*(i+.5)) if big else side*(w*.5-.30)*(1. if i==0 else -1.)
   var ww=min(W,span-.30)
   board(g,SIGN.get(L[i],0),Vector3(x,7.02,0.),ww,ww*.5,set_==1)
 for i in leds.size():
  var neg=leds[i].begins_with("-")
  var f=-1. if neg else 1.
  var x=(1.94+4.37+(i%2*2-1)*1.94 if big else 1.94)*f
  var rot=Basis(U,PI) if neg else BA
  var p=Vector3(x,5.22,.62*f)
  cbox(g,p,Vector3(1.12,1.12,.24),paint("1a1c1e",.1),"enamel",BA,.04)
  face(g,LED[leds[i].trim_prefix("-")],rrect(.98,.98,.05,1),Vector2(.98,.98),p+Vector3(0,0,.125*f),rot)
  bar(g,p+Vector3(-.58,.585,.14*f),p+Vector3(.58,.585,.14*f),.40,.03,paint("1a1c1e",.1))
  for k in [-.4,.4]:bar(g,p+Vector3(k,.5,0),p+Vector3(k,1.05,0),.07,.07,zinc(.5,.3))
 g.done(n)
 for c in n.get_children():c.visibility_range_end=1400.
 return n
static func portal(w):
 var g=G.new()
 var c=zinc(.60,.28)
 var d=zinc(.53,.40)
 var y=6.05
 truss(g,Vector3(-w,y,0),Vector3(w,y,0),1.0,1.15,1.35,.16,.08,c)
 quad(g,Vector3(-w,y+1.24,.45),Vector3(w,y+1.24,.45),Vector3(w,y+1.24,-.45),Vector3(-w,y+1.24,-.45),Color(.42,.43,.43,.5),"pmesh")
 for k in [-1,1]:rail(g,[Vector3(-w,y+1.22,k*.52),Vector3(w,y+1.22,k*.52)],d,1.0,1.9,false)
 for k in [-1,1]:
  var x=k*w
  for z in [-.5,.5]:
   bar(g,Vector3(x,.35,z),Vector3(x,y+1.22,z),.28,.28,c,"enamel",B,true)
   cbox(g,Vector3(x,.40,z),Vector3(.62,.05,.52),d)
   for b in [Vector2(-.24,-.18),Vector2(.24,-.18),Vector2(-.24,.18),Vector2(.24,.18)]:pipe(g,Vector3(x+b.x,.4,z+b.y),Vector3(x+b.x,.52,z+b.y),.022,d,"enamel",5,-1.,true)
  for j in 5:
   var y0=.9+j*1.02
   bar(g,Vector3(x,y0,-.5),Vector3(x,y0,.5),.09,.09,c)
   bar(g,Vector3(x,y0,-.5 if j%2 else .5),Vector3(x,y0+1.02,.5 if j%2 else -.5),.07,.07,c)
  cbox(g,Vector3(x,.02,0),Vector3(1.05,.70,1.9),conc(.60,.6),"pconc",BA,.05)
  for z in [-.5,.5]:bar(g,Vector3(x,y-1.0,z),Vector3(x-k*1.35,y+.02,z),.11,.11,c)
 ladder(g,Vector3(w+.24,.5,0),7.9,X,d)
 cbox(g,Vector3(w+.62,.85,-1.5),Vector3(.55,1.25,.85),zinc(.63,.2),"enamel",BA,.03)
 pipe(g,Vector3(w+.15,1.2,-.66),Vector3(w+.15,y,-.66),.03,d,"enamel",5)
 return g.mesh()

# ---------- мачты освещения. Возвращает точку света в координатах parent
static func lamp(parent,s,d,h=9.,kind="single"):
 if not kind in ["single","double","high","town"]:kind="single"
 var side=-1. if d>0. else 1.
 var m=once("lamp%s%d"%[kind,int(h*10.)],func():return mast(kind,h))
 var rot=Vector3(0,R.yaw(s)+(0. if side>0. else PI),0)
 var p=R.at(s,d)
 var n=G.put(parent,m,p,rot)
 n.visibility_range_end=1500. if kind=="high" else 900.
 var tip={"single":Vector3(2.25,h,0),"double":Vector3(0,h-.1,0),"high":Vector3(0,h-1.2,0),"town":Vector3(0,h-.4,0)}[kind]
 return p+Basis.from_euler(rot)*tip
static func led_head(g,p,dir,s=1.):
 var bas=frame(dir)
 var rr=[]
 for q in [[-.30,.05,.045],[-.24,.09,.075],[.02,.17,.085],[.34,.175,.07],[.46,.13,.035]]:rr.append(ring(rrect(q[1]*2.*s,q[2]*2.*s,q[2]*.8*s,2),p+dir*q[0]*s,1.,1.,bas))
 loft(g,rr,paint("5d6266",.08),"enamel",true,true,true,.55)
 quad(g,p+bas*Vector3(.12,-.088,.32)*s,p+bas*Vector3(-.12,-.088,.32)*s,p+bas*Vector3(-.12,-.092,-.02)*s,p+bas*Vector3(.12,-.092,-.02)*s,Color("ffe6bd",.95),"pglow")
static func mast(kind,h):
 var g=G.new()
 var c=zinc(.58,.25)
 if kind=="town":
  c=paint("23282a",.2)
  pipe(g,-U*.2,U*.9,.10,c,"enamel",12,.085)
  pipe(g,U*.9,U*(h-.62),.055,c,"enamel",10,.042)
  for y in [.02,.9,h-.66]:pipe(g,U*y,U*(y+.07),.125 if y<1. else .07,c,"enamel",12,-1.,true)
  for k in 4:
   var o=Vector3(cos(TAU*k/4.),0,sin(TAU*k/4.))
   bar(g,U*(h-.60)+o*.10,U*(h-.12)+o*.20,.018,.018,c)
  pipe(g,U*(h-.60),U*(h-.12),.092,Color("ffd9a0",.7),"pglow",4,.187)
  pipe(g,U*(h-.12),U*(h+.10),.24,c,"enamel",4,.05,true)
  pipe(g,U*(h+.10),U*(h+.2),.03,c,"enamel",6,.004)
  return g.mesh()
 var r=.055+min(h,14.)*.0062+max(0.,h-14.)*.0012
 var tall=h>20.
 pipe(g,-U*.1,U*h*.5,r*(1.7 if tall else 1.25),c,"enamel",16 if tall else 12,r*(1.2 if tall else 1.))
 pipe(g,U*h*.5,U*h,r*(1.2 if tall else 1.),c,"enamel",16 if tall else 12,r*.7,true)
 cbox(g,U*.03,Vector3(r*7.,.05,r*7.),zinc(.5,.5),"enamel",BA,.01)
 cbox(g,Vector3(0,.95,r*1.22),Vector3(r*1.3,.62,.03),zinc(.5,.3),"enamel",BA,.012)
 for k in 4:
  var o=Vector3(cos(TAU*(k+.5)/4.),0,sin(TAU*(k+.5)/4.))*r*4.1
  pipe(g,o,o+U*.13,.018,zinc(.45,.7),"enamel",5,-1.,true)
 if kind=="high":
  pipe(g,-U*.2,U*.75,.95,conc(.62,.6),"pconc",16,.95,true)
  for k in range(0,16,2):
   var a=Vector3(cos(TAU*k/16.),0,sin(TAU*k/16.))*.965
   var b=Vector3(cos(TAU*(k+1)/16.),0,sin(TAU*(k+1)/16.))*.965
   quad(g,b+U*.24,a+U*.24,a+U*.68,b+U*.68,paint("e0a81c",.4),"enamel")
  for y in [h-.75,h-.35]:
   var prev=null
   for k in 17:
    var o=U*y+Vector3(cos(TAU*k/16.),0,sin(TAU*k/16.))*1.25
    if prev!=null:pipe(g,prev,o,.035,c,"enamel",4)
    prev=o
    if k%4==0 and k<16:bar(g,U*y,o,.06,.06,c)
  for k in 10:
   var f=TAU*k/10.
   var o=Vector3(cos(f),0,sin(f))
   var bas=Basis(U.cross(o).normalized(),U,o)*Basis(X,.62)
   var q=U*(h-.55)+o*1.42
   cbox(g,q,Vector3(.46,.36,.17),paint("50565a",.15),"enamel",bas,.05)
   var e=q+bas.z*.09
   quad(g,e+bas*Vector3(-.19,-.14,0),e+bas*Vector3(.19,-.14,0),e+bas*Vector3(.19,.14,0),e+bas*Vector3(-.19,.14,0),Color("fff0d2",1.),"pglow")
  pipe(g,U*h,U*(h+1.5),.03,c,"enamel",5,.008)
  cbox(g,U*(h+.05),Vector3(.5,.12,.5),c)
  return g.mesh()
 for k in ([1.] if kind=="single" else [1.,-1.]):
  var prev=U*(h-.55)
  for j in 6:
   var f=(j+1)/6.
   var p=Vector3(k*1.75*sin(f*PI*.5),h-.55+.66*sin(f*PI*.5)*f,0)
   pipe(g,prev,p,r*.62-.006*j,c,"enamel",8,r*.62-.006*(j+1))
   prev=p
  led_head(g,prev+Vector3(k*.30,.02,0),Vector3(k,.06,0).normalized(),1.25)
 return g.mesh()

# ---------- знаки
# limit30..limit120, bend_left, bend_right, bend_double, danger, rocks, wind, slippery, no_truck, priority, e16, chevron_l, chevron_r, parking, bake1..3,
# "town:Название", "townend:Название", "km:12.4", "place:Название"
const PLATE={"bend_left":113,"bend_right":114,"bend_double":115,"danger":116,"rocks":117,"wind":118,"slippery":119,"no_truck":120,"priority":121,"e16":122,"chevron_r":123,"chevron_l":124,"parking":125,"bake3":126,"bake2":127,"bake1":128}
static func sign(parent,s,d,kind):
 return road_sign(parent,s,d,kind)
static func road_sign(parent,s,d,kind):
 var n=G.group(parent,R.at(s,d),Vector3(0.,R.yaw(s)-.05*signf(d),0.))
 var mi=G.put(n,sign_mesh(kind) if ":" in kind else once("sign"+kind,func():return sign_mesh(kind)))
 mi.visibility_range_end=520.
 return n
static func post(g,x,h,r=.038):
 var c=zinc(.58,.3)
 pipe(g,Vector3(x,-.45,0),Vector3(x,h,0),r,c,"enamel",8,-1.,true)
 pipe(g,Vector3(x,h,0),Vector3(x,h+.02,0),r*1.12,paint("2b2d2f"),"enamel",8,r*.8,true)
 pipe(g,Vector3(x,-.30,0),Vector3(x,.05,0),.15,conc(.55,.5),"pconc",8,.13,true)
static func clamps(g,x,ys,r=.038):
 for y in ys:cbox(g,Vector3(x,y,.004),Vector3(r*3.4,.045,r*2.6),zinc(.50,.4),"enamel",BA,.008)
static func sign_mesh(kind):
 var g=G.new()
 var al=zinc(.55,.15)
 var f=Vector3(0,0,.062)
 if kind.begins_with("limit") or kind=="no_truck":
  var c=PLATE.get(kind,100+maxi(0,[30,40,50,60,70,80,90,100,120].find(int(kind.trim_prefix("limit")))))
  var poly=circle(.315)
  face(g,c,poly,Vector2(.735,.735),U*2.35+f)
  blank(g,poly,U*2.35+f,BA,al)
  post(g,0.,2.62)
  clamps(g,0.,[2.18,2.52])
 elif kind in ["bend_left","bend_right","bend_double","danger","rocks","wind","slippery"]:
  var poly=trigon(.58)
  face(g,PLATE[kind],poly,Vector2(1.09,1.09),U*2.26+f,BA,Vector2(0.,.1006))
  blank(g,poly,U*2.26+f,BA,al)
  post(g,0.,2.75)
  clamps(g,0.,[2.10,2.5])
 elif kind.begins_with("chevron"):
  var poly=[Vector2(-.31,-.31),Vector2(.31,-.31),Vector2(.31,.31),Vector2(-.31,.31)]
  for j in 3:
   var p=Vector3((j-1)*.62,1.25,0)+f
   face(g,PLATE[kind],poly,Vector2(.62,.62),p)
   blank(g,poly,p,BA,al)
  for x in [-.6,.6]:
   post(g,x,1.62)
   clamps(g,x,[1.05,1.45])
 elif kind.begins_with("bake"):
  var poly=rrect(.30,1.0,.03,1)
  face(g,PLATE[kind],poly,Vector2(1.0,1.0),U*.95+f)
  blank(g,poly,U*.95+f,BA,al)
  post(g,0.,1.5)
  clamps(g,0.,[.6,1.3])
 elif kind=="e16":
  var poly=rrect(1.0,.62,.035,2)
  plate(g,poly,U*2.3+f,paint("f2f2ec",.02))
  plate(g,rrect(.945,.565,.025,2),U*2.3+f+B*.003,paint("0b7443",.04))
  blank(g,poly,U*2.3+f,BA,al)
  text(g,"E 16",Vector3(0,2.3-.145,.070),BA,.29,"f5f5f0")
  post(g,0.,2.62)
  clamps(g,0.,[2.12,2.48])
 elif kind=="priority":
  var poly=[Vector2(0,-.43),Vector2(.43,0),Vector2(0,.43),Vector2(-.43,0)]
  face(g,121,poly,Vector2(1.08,1.08),U*2.3+f)
  blank(g,poly,U*2.3+f,BA,al)
  post(g,0.,2.72)
  clamps(g,0.,[2.12,2.48])
 elif kind=="parking":
  var poly=rrect(.72,.72,.035,2)
  face(g,125,poly,Vector2(.72,.72),U*2.3+f)
  blank(g,poly,U*2.3+f,BA,al)
  post(g,0.,2.68)
  clamps(g,0.,[2.08,2.52])
 elif ":" in kind:
  var t=kind.get_slice(":",1)
  var km=kind.begins_with("km")
  var size=.24 if km else .27
  var w=max(.7 if km else 1.5,width(t,size)+.36)
  var h=.46 if km else .92
  var y=1.35 if km else 2.05
  var bg="1a4b97" if km else ("e9e7dc" if kind.begins_with("place") else "f0b51c")
  var ink="f4f4ef" if km else "17181a"
  var poly=rrect(w,h,.05,3)
  plate(g,poly,U*y+f,paint("f0f0ea" if km else ink,.02))
  plate(g,rrect(w-.05,h-.05,.035,3),U*y+f+B*.003,paint(bg,.06))
  blank(g,poly,U*y+f,BA,al,.02)
  text(g,t,Vector3(0,y-size*.5+(0. if km else .10),.070),BA,size,ink)
  if not km:text(g,"Kreis Nordkai",Vector3(0,y-.32,.070),BA,.095,ink)
  if kind.begins_with("townend"):bar(g,Vector3(-w*.46,y-h*.42,.072),Vector3(w*.46,y+h*.42,.072),.05,.004,paint("b5161f",.02),"enamel",B)
  for x in ([0.] if w<1. else [-w*.36,w*.36]):
   post(g,x,y+h*.45,.038 if w<1. else .045)
   clamps(g,x,[y-h*.3,y+h*.3])
 return g.mesh()

# ---------- направляющий столбик, k сторона дороги (1 справа)
static func delineator_mesh(k=1):
 return once("post%d"%k,func():
  var g=G.new()
  posted(g,Z,BA,k)
  return g.mesh())
static func posted(g,p,bas,k):
 # обход против часовой, если смотреть сверху навстречу ходу вверх: x вправо, y назад от водителя
 var prof=[Vector2(.060,.050),Vector2(-.060,.050),Vector2(-.060,-.010),Vector2(-.042,-.040),Vector2(0.,-.052),Vector2(.042,-.040),Vector2(.060,-.010)]
 var white=paint("e9e8e2",.02)
 var top=func(o,y,t):
  var r=PackedVector3Array()
  for v in prof:r.append(p+bas*Vector3(v.x*o,y+t*v.x*-k/.06,-v.y*o))
  return r
 loft(g,[top.call(1.,-.15,0.),top.call(1.,.5,0.),top.call(1.,1.0,.035)],white,"enamel",true,false,true,.5)
 loft(g,[top.call(1.03,.655,.05),top.call(1.03,.845,.05)],paint("17181a",.02),"enamel",true,false,false,.5)
 var h=g.part("psign")
 var c0=region(129).get_center()
 for e in [1.,-1.]:
  var i=h.pt.size()
  var c=p+bas*Vector3(0,.752,.0565 if e>0. else -.054)
  for v in [Vector2(-.022,-.07),Vector2(.022,-.07),Vector2(.022,.07),Vector2(-.022,.07)]:h.v(c+bas*Vector3(v.x*e,v.y,0),bas.z*e,c0,Color.WHITE)
  h.ix.append_array(PackedInt32Array([i,i+2,i+1,i,i+3,i+2]))
# to: узел (поставит MeshInstance3D) или накопитель G (добавит в общую сетку)
static func delineator(to,s,k):
 var p=R.at(s,k*(R.edge(s)+.5))
 if to is Node:
  var n=G.put(to,delineator_mesh(k),p,Vector3(0,R.yaw(s),0))
  n.visibility_range_end=260.
  return n
 posted(to,p,Basis(U,R.yaw(s)),k)

# ---------- бетонный отбойник нью-джерси секциями. to узел или G
const JERSEY=[Vector2(-.30,0.),Vector2(-.30,.075),Vector2(-.125,.33),Vector2(-.085,.87),Vector2(-.055,.90),Vector2(.055,.90),Vector2(.085,.87),Vector2(.125,.33),Vector2(.30,.075),Vector2(.30,0.)]
static func barrier(to,s,d,length,unit=4.,high=.9):
 var g=to
 if to is Node:g=G.new()
 var n=maxi(1,int(round(length/unit)))
 var h=g.part("pconc")
 for j in n:
  var s0=s+j*unit+.012
  var s1=s+(j+1)*unit-.012
  var col=conc(.60+.07*sin(s0*12.9898+d*3.),.75+.25*sin(s0*7.3))
  var y0=.009*sin(s0*5.1)
  var off=d+.012*sin(s0*9.7)
  var E=[]
  for e in 2:
   var ss=s1 if e else s0
   var bx=X.rotated(U,R.yaw(ss))
   var o=R.at(ss,off)
   var r=PackedVector3Array()
   for p in JERSEY:r.append(o+bx*p.x+U*(p.y*high/.9+y0))
   E.append([r,bx])
  for i in JERSEY.size()-1:
   var a=JERSEY[i]
   var b=JERSEY[i+1]
   var nn=Vector2(-(b.y-a.y),b.x-a.x).normalized()
   var k=h.pt.size()
   for w in [[0,i],[1,i],[1,i+1],[0,i+1]]:h.v(E[w[0]][0][w[1]],E[w[0]][1]*nn.x+U*nn.y,Vector2(w[0]*unit,JERSEY[w[1]].y),col)
   h.ix.append_array(PackedInt32Array([k,k+1,k+2,k,k+2,k+3]))
  for e in 2:
   var r=E[e][0]
   var nn=(r[0]-r[9]).cross(U).normalized()*(1. if e else -1.)
   var k=h.pt.size()
   for i in r.size():h.v(r[i],nn,JERSEY[i],col.darkened(.3))
   for t in [[0,1,9],[1,8,9],[1,2,8],[2,7,8],[2,3,7],[3,6,7],[3,4,6],[4,5,6]]:
    if e:h.ix.append_array(PackedInt32Array([k+t[0],k+t[2],k+t[1]]))
    else:h.ix.append_array(PackedInt32Array([k+t[0],k+t[1],k+t[2]]))
  for z in [.25,.75]:
   var c=s0+(s1-s0)*z
   var bb=Basis(U,R.yaw(c))
   for e in [-1.,1.]:
    var o=R.at(c,off)+bb*Vector3(.301*e,.034,0)
    var a=o-bb*Vector3(0,0,.20)*-e
    var b=o+bb*Vector3(0,0,.20)*-e
    quad(g,a-U*.032,b-U*.032,b+U*.032,a+U*.032,Color(.02,.02,.02,0.),"pconc")
 if to is Node:
  var m=g.done(to)
  m.visibility_range_end=900.
  return m

# ---------- шумозащитная стена вдоль дороги, k сторона
static func noise_wall(parent,s,k,length,high=4.2):
 var g=G.new()
 var n=int(ceil(length/4.))
 var tones=["7d5c45","73523f","83634c","6d5140"]
 for j in n+1:
  var a=s+j*4.
  var p=R.at(a,k*(R.edge(a)+2.6))
  var bas=Basis(U,R.yaw(a))
  hbeam(g,p-U*.6,p+U*(high+.12),.18,.20,zinc(.52,.4),"enamel",bas.x,.016)
  cbox(g,p+U*(high+.14),Vector3(.26,.04,.26),zinc(.5,.4),"enamel",bas,.008)
  if j==n:break
  var q=R.at(a+4.,k*(R.edge(a+4.)+2.6))
  var t=(q-p).normalized()
  var o=t.cross(U).normalized()*.065
  p+=t*.07
  q-=t*.07
  bar(g,p+U*.12,q+U*.12,.16,.95,conc(.56,.7),"pconc")
  bar(g,p+U*(high+.03),q+U*(high+.03),.20,.07,zinc(.50,.35))
  for y in 3:
   var y0=.6+y*(high-.6)/3.
   var y1=.6+(y+1)*(high-.6)/3.-.012
   var c=clad(tones[(j*3+y)%4],0.)
   quad(g,q-o+U*y0,p-o+U*y0,p-o+U*y1,q-o+U*y1,c,"pclad",a,y0)
   quad(g,p+o+U*y0,q+o+U*y0,q+o+U*y1,p+o+U*y1,c,"pclad",a,y0)
 var m=g.done(parent)
 m.visibility_range_end=1200.
 return m

# ---------- путепровод поперёк дороги
const DECK=[Vector2(-2.6,-1.9),Vector2(2.6,-1.9),Vector2(3.5,-.50),Vector2(5.9,-.30),Vector2(5.9,-.62),Vector2(6.3,-.62),Vector2(6.3,.20),Vector2(5.75,.20),Vector2(5.75,0.),Vector2(-5.75,0.),Vector2(-5.75,.20),Vector2(-6.3,.20),Vector2(-6.3,-.62),Vector2(-5.9,-.62),Vector2(-5.9,-.30),Vector2(-3.5,-.50)]
static func pier(g,p,h,w,t,col):
 # опора: скруглённый столб с оголовком, p точка верха
 var rr=[]
 for q in [[-h,1.],[-1.5,1.],[-.75,1.12],[-.02,1.36]]:rr.append(flat(rrect(w,t,min(w,t)*.42,3),p+U*q[0],1.+(q[1]-1.)*.35,q[1]))
 loft(g,rr,col,"pconc",true,false,true,.6)
static func overpass(parent,s):
 var n=G.group(parent,R.at(s),Vector3(0,R.yaw(s),0))
 var e=R.edge(s)
 var mi=G.put(n,once("overpass%d"%int(e*10.),func():return overpass_mesh(e)))
 mi.visibility_range_end=1600.
 return n
static func overpass_mesh(e):
 var g=G.new()
 var L=104.
 var y=7.62
 var cc=conc(.63,1.)
 extrude(g,DECK,Vector3(-L,y,0),Vector3(L,y,0),cc,"pconc")
 quad(g,Vector3(-L,y+.012,5.75),Vector3(L,y+.012,5.75),Vector3(L,y+.012,-5.75),Vector3(-L,y+.012,-5.75),Color(.33,.33,.34,.2),"pconc")
 for i in [e+3.4,e+34.,e+66.]:
  for k in [-1,1]:
   for z in [-1.9,1.9]:
    pier(g,Vector3(k*i,y-2.02,z),20.,1.5,1.35,conc(.60,1.))
    cbox(g,Vector3(k*i,y-1.95,z),Vector3(.7,.13,.7),paint("2a2c2e",.3))
   # шов, водосток
   for z in [-1,1]:
    bar(g,Vector3(k*i,y-.62,z*6.305),Vector3(k*i,y+.2,z*6.305),.05,.012,Color(.05,.05,.05,0.),"pconc",B)
    pipe(g,Vector3(k*i+.95,y-.45,z*3.55),Vector3(k*i+.95,y-1.9,z*2.75),.075,zinc(.5,.5),"enamel",7)
    pipe(g,Vector3(k*i+.95,y-1.9,z*2.75),Vector3(k*i+.95,-6.,z*2.75),.075,zinc(.5,.5),"enamel",7)
 for k in [-1,1]:
  cbox(g,Vector3(k*(L+1.),-2.,0),Vector3(4.,18.6,13.2),conc(.58,1.),"pconc",BA,.08)
  rail(g,[Vector3(-L,y+.2,k*6.05),Vector3(L,y+.2,k*6.05)],zinc(.56,.35),1.05,2.4,false,"enamel",.055)
  for j in range(0,int(L*2./.4)):
   var x=-L+j*.4
   if abs(x)<30.:bar(g,Vector3(x,y+.30,k*6.05),Vector3(x,y+1.2,k*6.05),.018,.018,zinc(.5,.35))
  # волна отбойника
  var tint=Color(.62,.64,.65,.7)
  for f in [-1.,1.]:
   var a=Vector3(-L*f*k,y+.62,k*5.45)
   var b=Vector3(L*f*k,y+.62,k*5.45)
   if f>0.:g.wbeam(a,b,Vector3(0,0,-k),Vector3(0,0,-k),tint,0.,L*2.)
  for j in 52:cbox(g,Vector3(-L+2.+j*4.,y+.45,k*5.55),Vector3(.11,.9,.09),zinc(.5,.5),"enamel",BA,.01)
 # номер сооружения
 plate(g,rrect(.9,.42,.03,2),Vector3(e+3.4,3.1,2.62),paint("e8e8e2",.1))
 text(g,"BW 47",Vector3(e+3.4,3.02,2.63),BA,.17,"1c1d1f")
 for z in [-1.,1.]:
  for x in [-4.,4.]:
   cbox(g,Vector3(x,y-.95,z*5.2),Vector3(.5,.18,.3),paint("55595c",.3))
 return g.mesh()

# ---------- железнодорожный мост с поездом. act(parent,node,mode,param) из world.gd
const RAILDECK=[Vector2(-2.9,-1.55),Vector2(2.9,-1.55),Vector2(3.6,-.35),Vector2(4.35,-.20),Vector2(4.35,.72),Vector2(4.05,.72),Vector2(4.05,.05),Vector2(-4.05,.05),Vector2(-4.05,.72),Vector2(-4.35,.72),Vector2(-4.35,-.20),Vector2(-3.6,-.35)]
static func railway(parent,s,act:Callable):
 var n=G.group(parent,R.at(s),Vector3(0,R.yaw(s),0))
 G.put(n,once("railway",railway_mesh)).visibility_range_end=1700.
 var t=G.put(n,once("train",train_mesh),Vector3(0,7.86,2.05))
 t.visibility_range_end=1700.
 act.call(n,t,"train",0.)
 return n
static func railway_mesh():
 var g=G.new()
 var y=7.5
 var L=146.
 extrude(g,RAILDECK,Vector3(-L,y,0),Vector3(L,y,0),conc(.64,1.),"pconc")
 # балластная призма и два пути
 for k in [-1,1]:
  var c=k*2.05
  extrude(g,[Vector2(-1.9,.05),Vector2(1.9,.05),Vector2(1.45,.30),Vector2(-1.45,.30)],Vector3(-L,y,c),Vector3(L,y,c),Color(.36,.33,.30,.0),"pconc",U,.9,false)
  for j in int(L*2./.9):bar(g,Vector3(-L+.4+j*.9,y+.31,c-1.25),Vector3(-L+.4+j*.9,y+.31,c+1.25),.24,.08,Color(.50,.49,.46,.2),"pconc")
  for r in [-.7535,.7535]:
   bar(g,Vector3(-L,y+.43,c+r),Vector3(L,y+.43,c+r),.07,.15,paint("6a5040",.9))
   bar(g,Vector3(-L,y+.512,c+r),Vector3(L,y+.512,c+r),.05,.014,zinc(.66,.0))
 for j in range(-6,7):
  if j!=0:
   for z in [0.]:pier(g,Vector3(j*22.,y-1.62,z),20.,2.0,4.6,conc(.60,1.))
  bar(g,Vector3(j*22.,y-.2,4.36),Vector3(j*22.,y+.72,4.36),.05,.012,Color(.05,.05,.05,0.),"pconc",B)
  bar(g,Vector3(j*22.,y-.2,-4.36),Vector3(j*22.,y+.72,-4.36),.05,.012,Color(.05,.05,.05,0.),"pconc",B)
 for k in [-1,1]:
  rail(g,[Vector3(-L,y+.72,k*4.2),Vector3(L,y+.72,k*4.2)],zinc(.55,.35),.95,2.2,false)
  cbox(g,Vector3(k*(L+1.),-2.,0),Vector3(4.,18.4,9.4),conc(.58,1.),"pconc",BA,.08)
 var mc=paint("5b6b5e",.35)
 var prev={}
 for j in 8:
  var x=-L+4.+j*40.
  for k in [-1,1]:
   var c=k*2.05
   hbeam(g,Vector3(x,y-.1,k*4.62),Vector3(x,y+7.9,k*4.62),.26,.26,mc,"enamel",B,.02)
   bar(g,Vector3(x,y+.2,k*4.32),Vector3(x,y+.2,k*4.7),.3,.4,mc)
   # консоль: наклонная, фиксатор, изоляторы
   var tip=Vector3(x,y+6.95,c)
   pipe(g,Vector3(x,y+5.7,k*4.5),tip,.035,zinc(.55,.3),"enamel",6)
   pipe(g,Vector3(x,y+7.1,k*4.5),tip+U*.05,.025,zinc(.55,.3),"enamel",6)
   pipe(g,Vector3(x,y+6.05,k*3.95),Vector3(x,y+5.85,c-.25*k),.02,zinc(.55,.3),"enamel",5)
   for q in [[5.7,4.35],[7.1,4.35]]:pipe(g,Vector3(x,y+q[0]+.04,k*q[1]),Vector3(x,y+q[0]+.22*(.0 if q[0]>6. else 1.)+.04,k*(q[1]-.35)),.07,paint("5c3a2a",.1),"enamel",8,.055)
   var con=Vector3(x,y+5.80,c)
   if prev.has(k):
    var a=prev[k]
    var pm=a[0]
    for i in 8:
     var f=(i+1)/8.
     var pt=a[0].lerp(tip,f)-U*1.0*(1.-pow(f*2.-1.,2.))*.92
     pipe(g,pm,pt,.013,paint("33302c",.1),"enamel",3)
     if i<7:pipe(g,pt,Vector3(pt.x,y+5.80,c),.006,paint("33302c",.1),"enamel",3)
     pm=pt
    pipe(g,a[1],con,.014,paint("3a3229",.1),"enamel",3)
   prev[k]=[tip,con]
 return g.mesh()
static func train_mesh():
 var g=G.new()
 var white=paint("e6e6e1",.03)
 var red=paint("b3201f",.03)
 var dark=paint("26282b",.2)
 # сечение кузова: против часовой, если смотреть навстречу +X (базис frame)
 var sec=[Vector2(1.30,.0),Vector2(1.47,.35),Vector2(1.49,1.9),Vector2(1.40,2.75),Vector2(1.12,3.35),Vector2(.6,3.62),Vector2(-.6,3.62),Vector2(-1.12,3.35),Vector2(-1.40,2.75),Vector2(-1.49,1.9),Vector2(-1.47,.35),Vector2(-1.30,0.)]
 var bas=frame(X)
 var car=25.4
 var N=6
 for i in N:
  var x0=(i-N*.5)*car+.25
  var x1=x0+car-.5
  var head=1 if i==N-1 else (-1 if i==0 else 0)
  var rr=[]
  if head==0:rr=[ring(sec,Vector3(x0,0,0),.96,.99,bas),ring(sec,Vector3(x0+.25,0,0),1.,1.,bas),ring(sec,Vector3(x1-.25,0,0),1.,1.,bas),ring(sec,Vector3(x1,0,0),.96,.99,bas)]
  else:
   var S=[[0.,.96,.99],[.25,1.,1.],[car-9.,1.,1.],[car-7.,.985,.97],[car-5.2,.95,.87],[car-3.6,.88,.72],[car-2.0,.74,.52],[car-1.0,.55,.36],[car-.5,.30,.22]]
   if head>0:
    for q in S:rr.append(ring(sec,Vector3(x0+q[0],.0 if q[2]>.9 else (1.-q[2])*.18,0),q[1],q[2],bas))
   else:
    for q in S:rr.append(ring(sec,Vector3(x1-q[0],.0 if q[2]>.9 else (1.-q[2])*.18,0),q[1],q[2],bas))
    rr.reverse()
  loft(g,rr,white,"enamel",true,true,true,.5)
  var w0=x0+(1.2 if head>=0 else 8.4)
  var w1=x1-(1.2 if head<=0 else 8.4)
  for k in [-1,1]:
   # лента окон, красная полоса, двери
   var z=k*1.485
   var P=func(xa,xb,ya,yb,za,zb,c,m):
    if k>0:quad(g,Vector3(xa,ya,za),Vector3(xb,ya,za),Vector3(xb,yb,zb),Vector3(xa,yb,zb),c,m)
    else:quad(g,Vector3(xb,ya,za),Vector3(xa,ya,za),Vector3(xa,yb,zb),Vector3(xb,yb,zb),c,m)
   P.call(w0+1.4,w1-1.4,1.55,2.42,k*1.502,k*1.452,GLASS,"enamel")
   P.call(w0,w1,.98,1.12,k*1.492,k*1.494,red,"enamel")
   for q in 11:
    var x=lerp(w0+1.4,w1-1.4,(q+.5)/11.)+.85
    P.call(x-.05,x+.05,1.55,2.42,k*1.506,k*1.456,dark,"enamel")
   for x in [w0+.55,w1-.55]:
    P.call(x-.46,x+.46,.32,2.45,k*1.50,k*1.462,paint("cfd0cc",.03),"enamel")
    P.call(x-.24,x+.24,1.5,2.25,k*1.508,k*1.470,GLASS,"enamel")
  if head!=0:
   # лобовое стекло и фары
   var f=float(head)
   var bx=(x0+car) if head>0 else (x1-car)
   var gl=[]
   for q in [[5.6,.905,.90],[4.4,.93,.80],[3.2,.86,.66]]:
    var r=PackedVector3Array()
    for v in [Vector2(1.13,3.28),Vector2(.6,3.66),Vector2(-.6,3.66),Vector2(-1.13,3.28)]:r.append(Vector3(bx-f*q[0],(1.-q[2])*.18+v.y*q[2]+.03,v.x*q[1]*f))
    gl.append(r)
   loft(g,gl,GLASS,"enamel",false,false,false,.3)
   for k in [-1,1]:cbox(g,Vector3(bx-f*1.75,1.06,k*.80),Vector3(.5,.16,.28),Color("fff2da",.9),"pglow",Basis(U,-k*f*.55),.05)
  bar(g,Vector3(x0+1.,-.22,0),Vector3(x1-1.,-.22,0),2.5,.55,dark)
  for q in [4.0,car-4.5]:
   var x=x0+q
   cbox(g,Vector3(x,-.45,0),Vector3(3.4,.4,2.5),dark)
   for w in [-1.25,1.25]:
    for z in [-.75,.75]:pipe(g,Vector3(x+w,-.42,z-.07),Vector3(x+w,-.42,z+.07),.44,paint("4a4642",.7),"enamel",14,-1.,true)
  if i<N-1:bar(g,Vector3(x1-.05,1.85,0),Vector3(x1+.55,1.85,0),2.6,3.1,dark)
 for x in [-26.,38.]:
  cbox(g,Vector3(x,3.72,0),Vector3(2.4,.2,1.5),dark)
  pipe(g,Vector3(x-.8,3.8,0),Vector3(x+.6,4.7,0),.04,zinc(.4,.4),"enamel",5)
  pipe(g,Vector3(x+.6,4.7,0),Vector3(x-.3,5.42,0),.03,zinc(.4,.4),"enamel",5)
  bar(g,Vector3(x-.3,5.44,-.85),Vector3(x-.3,5.44,.85),.3,.05,dark)
 return g.mesh()

# ---------- вантовый мост 7980..8720, пилоны на 8200 и 8500. Строит кусок для участка start..start+192
const TOWERS=[8200.,8500.]
const SPAN=150.
static func bridge(parent,start):
 var g=G.new()
 var cc=conc(.66,.9)
 for j in 16:
  var s=start+j*12.
  if s<7980. or s>=8720.:continue
  var a=R.at(s)
  var b=R.at(s+12.)
  var x0=X.rotated(U,R.yaw(s))
  var x1=X.rotated(U,R.yaw(s+12.))
  for k in [-1.,1.]:
   # стальной обтекатель с пешеходной кромкой и коробка снизу
   var P=[Vector2(5.75,-.02),Vector2(5.9,.10),Vector2(7.15,.10),Vector2(7.55,-.55),Vector2(5.9,-1.75),Vector2(0.,-2.75)]
   var r0=PackedVector3Array()
   var r1=PackedVector3Array()
   for v in P:
    r0.append(a+x0*v.x*k+U*v.y)
    r1.append(b+x1*v.x*k+U*v.y)
   # направление хода вперёд, порядок точек зависит от стороны
   if k<0.:
    r0.reverse()
    r1.reverse()
   loft(g,[r0,r1],paint("a9b1b4",.35),"enamel",false,false,false,.9)
   var i0=a+x0*5.80*k+U*.115
   var i1=b+x1*5.80*k+U*.115
   var o0=a+x0*7.12*k+U*.115
   var o1=b+x1*7.12*k+U*.115
   if k>0.:quad(g,i0,o0,o1,i1,Color(.36,.36,.36,.2),"pconc")
   else:quad(g,o0,i0,i1,o1,Color(.36,.36,.36,.2),"pconc")
   bar(g,i0+U*.04,i1+U*.04,.16,.10,conc(.6,.6),"pconc")
   # перила с сеткой
   rail(g,[a+x0*7.0*k+U*.10,b+x1*7.0*k+U*.10],zinc(.60,.3),1.15,2.,false,"enamel",.05)
   for y in [.35,.55,.90]:bar(g,a+x0*7.0*k+U*(.10+y),b+x1*7.0*k+U*(.10+y),.016,.016,zinc(.55,.3))
   if j%3==1:
    var q=a.lerp(b,.5)+x0.lerp(x1,.5)*6.6*k+U*.10
    cbox(g,q+U*.45,Vector3(.16,.9,.16),zinc(.5,.3),"enamel",BA,.02)
 # анкерные пролёты на обычных опорах
 for s in [7996.,8028.,8672.,8704.]:
  if s>=start and s<start+192.:
   var p=R.at(s)
   var bas=Basis(U,R.yaw(s))
   for k in [-1,1]:
    var rr=[]
    for q in [[-R.h(s)-9.,1.],[-4.6,1.],[-3.4,1.1],[-2.72,1.3]]:rr.append(xf(flat(rrect(1.9,1.7,.7,3),Vector3(k*2.6,q[0],0),q[1],q[1]),bas,p))
    loft(g,rr,cc,"pconc",true,false,true,.6)
 for t in TOWERS:
  if t>=start and t<start+192.:pylon(g,t)
 if g.pool.size():
  var m=g.done(parent)
  return m
static func xf(r,bas,p):
 return Transform3D(bas,p)*r
static func pylon(g,t):
 var o=R.at(t)
 var bas=Basis(U,R.yaw(t))
 var cc=conc(.70,.9)
 var y0=-R.h(t)
 var top=64.
 for k in [-1.,1.]:
  var rr=[]
  # ромбовидная нога: от ростверка к палубе наружу, выше внутрь
  for q in [[y0-8.,5.6,3.0,5.2],[y0+1.6,5.6,3.0,5.2],[-3.4,9.2,2.6,4.6],[-1.2,9.35,2.5,4.4],[22.,5.6,2.2,3.9],[40.,1.75,2.0,3.5]]:
   rr.append(xf(flat(cut(q[2],q[3],.32),Vector3(k*q[1],q[0],0)),bas,o))
  loft(g,rr,cc,"pconc",true,false,false,.92)
 # верхняя стойка с анкерами
 var up=[]
 for q in [[38.6,5.0,3.6],[41.,3.9,3.5],[44.,3.3,3.4],[top-1.,2.9,3.1],[top,2.4,2.6]]:up.append(xf(flat(cut(q[1],q[2],.4),U*q[0]),bas,o))
 loft(g,up,cc,"pconc",true,true,true,.92)
 # ригель под палубой, ростверк, лестница, огни
 bar(g,o+bas*Vector3(-9.2,-4.35,0),o+bas*Vector3(9.2,-4.35,0),3.6,2.4,cc,"pconc",U,true)
 var cap=[]
 for q in [[-7.,1.],[1.7,1.],[2.3,.96]]:cap.append(xf(flat(rrect(19.,11.,4.,5),Vector3(0,y0+q[0],0),q[1],q[1]),bas,o))
 loft(g,cap,conc(.52,1.),"pconc",true,false,true,.6)
 for y in [top+.1]:
  pipe(g,o+U*y,o+U*(y+3.),.05,zinc(.5,.4),"enamel",6)
  pipe(g,o+U*(y+.1),o+U*(y+.6),.22,Color("ff2a12",.9),"pglow",8,.18,true)
 for k in [-1.,1.]:pipe(g,o+bas*Vector3(k*7.4,14.2,-2.15),o+bas*Vector3(k*7.4,14.7,-2.15),.16,Color("ff2a12",.9),"pglow",8,.13,true)
 # ванты веером, через 12 м
 var w=paint("d9dcdb",.02)
 for dir in [-1.,1.]:
  for j in 12:
   var s=t+dir*(16.+j*11.6)
   var ax=X.rotated(U,R.yaw(s))
   for k in [-1.,1.]:
    var a=o+bas*Vector3(k*1.25,43.2+j*1.62,-dir*1.4)
    var b=R.at(s,0.)+ax*k*6.62+U*.05
    var d=(a-b).normalized()
    pipe(g,b+d*3.2,a,.085,w,"enamel",6)
    pipe(g,b-d*.6,b+d*3.2,.15,zinc(.58,.3),"enamel",8,.13,true)
    pipe(g,b+d*3.1,b+d*3.45,.19,paint("23262a",.1),"enamel",8,.12,true)
    pipe(g,a-d*1.1,a,.17,zinc(.55,.4),"enamel",7)
    cbox(g,b+U*.10,Vector3(.55,.24,.75),paint("8f979b",.4),"enamel",Basis(U,R.yaw(s)),.03)
static func cut(w,h,c):
 var x=w*.5
 var y=h*.5
 return [Vector2(x,-y+c),Vector2(x,y-c),Vector2(x-c,y),Vector2(-x+c,y),Vector2(-x,y-c),Vector2(-x,-y+c),Vector2(-x+c,-y),Vector2(x-c,-y)]

# ---------- ветряк: мачта 90 м, лопасти 56 м. pos точка основания в координатах parent
static func windmill(parent,pos,act:Callable,speed=.95):
 var n=G.group(parent,pos,Vector3(0.,-.35,0.))
 G.put(n,once("windmast",windmast)).visibility_range_end=3200.
 var r=G.put(n,once("rotor",rotor),Vector3(0,91.6,5.0))
 r.visibility_range_end=3200.
 act.call(n,r,"spin",speed)
 return n
static func windmast():
 var g=G.new()
 var c=paint("dfe0db",.10)
 pipe(g,-U*8.,U*.5,3.4,conc(.62,.6),"pconc",20,3.2,true)
 pipe(g,U*.4,U*30.,2.25,c,"enamel",24,1.95)
 pipe(g,U*30.,U*60.,1.95,c,"enamel",24,1.62)
 pipe(g,U*60.,U*90.,1.62,c,"enamel",24,1.25)
 for y in [30.,60.]:pipe(g,U*(y-.06),U*(y+.06),2.0 if y<40. else 1.67,zinc(.6,.2),"enamel",24)
 for y in [0.,2.2,4.4,6.6]:pipe(g,U*(8.+y),U*(9.1+y),2.21-.01*y,paint("a92c22" if fmod(y,4.4)<.1 else "e9e9e4",.05),"enamel",24)
 cbox(g,Vector3(0,2.4,2.2),Vector3(.95,2.1,.2),paint("9aa0a2",.2),"enamel",BA,.04)
 stair(g,Vector3(0,.2,4.1),Vector3(0,1.4,2.5),.9,zinc(.55,.3))
 var bas=frame(B)
 var rr=[]
 for q in [[-7.2,1.2,1.3,.2],[-6.8,1.75,1.85,.05],[-2.,2.0,2.05,0.],[2.2,1.95,2.0,0.],[3.3,1.55,1.6,0.]]:rr.append(ring(rrect(q[1]*2.,q[2]*2.,min(q[1],q[2])*.5,3),Vector3(0,91.6+q[3],q[0]),1.,1.,bas))
 loft(g,rr,paint("e6e6e1",.05),"enamel",true,true,true,.5)
 cbox(g,Vector3(0,93.85,-5.2),Vector3(1.8,.7,1.6),paint("cfd1ce",.1),"enamel",BA,.12)
 for k in [-1,1]:
  pipe(g,Vector3(k*.6,93.6,-3.),Vector3(k*.6,94.7,-3.),.03,zinc(.5,.3),"enamel",5)
  pipe(g,Vector3(k*.6,94.7,-3.),Vector3(k*.6,95.0,-3.),.14,Color("ff2a12",.9),"pglow",8,.11,true)
 return g.mesh()
static func rotor():
 var g=G.new()
 var c=paint("e8e8e3",.05)
 var hub=[]
 for q in [[-1.6,1.5],[-1.2,1.62],[.2,1.62],[1.1,1.35],[1.8,.85],[2.2,.2]]:hub.append(ring(circle(q[1],18),B*q[0]))
 loft(g,hub,c,"enamel",true,true,true,.4)
 var foil=[Vector2(.68,0.),Vector2(.42,.075),Vector2(.12,.13),Vector2(-.12,.135),Vector2(-.26,.09),Vector2(-.31,0.),Vector2(-.26,-.07),Vector2(-.12,-.10),Vector2(.12,-.09),Vector2(.42,-.04)]
 var n=foil.size()
 for i in 3:
  var rot=Basis(B,i*TAU/3.)
  var rr=[]
  var cols=[]
  for q in [[1.2,2.2,1.,0.],[3.0,2.25,1.,0.],[7.,3.3,.35,.28],[11.,3.95,0.,.22],[17.,3.4,0.,.15],[25.,2.75,0.,.10],[35.,2.1,0.,.05],[45.,1.5,0.,.02],[51.,1.15,0.,0.],[55.,.72,0.,-.02],[56.6,.22,0.,-.02]]:
   var r=PackedVector3Array()
   for j in n:
    var circ=Vector2.from_angle(TAU*j/n)*.5
    var v=foil[j].lerp(circ,q[2])*q[1]
    v=v.rotated(q[3])
    r.append(rot*Vector3(v.x,q[0],-v.y-.0009*q[0]*q[0]*-1.))
   rr.append(r)
   cols.append(paint("a92c22",.05) if q[0]>44. and q[0]<52. else c)
  loft(g,rr,c,"enamel",true,false,true,.45,cols)
 return g.mesh()

# камера стенда: viewer.gd снимает четыре кадра по 8 тактов, ракурсы берутся отсюда
class Shots extends Camera3D:
 var list=[]
 var f=0
 func _process(_d):
  f+=1
  current=true
  far=4000.
  var q=list[clampi((f-3)/8,0,list.size()-1)]
  fov=q[2]
  look_at_from_position(q[0],q[1])
static func shots(n,list):
 var c=Shots.new()
 c.list=list
 n.add_child(c)
static func demo(i):
 setup()
 var n=Node3D.new()
 var act=func(_p,_n,_m,_v):pass
 var S=12185.
 var hold=func(s):return G.group(n,-R.at(s))
 match int(i):
  0:
   gantry(hold.call(S),S)
   shots(n,[[Vector3(2,2.6,24),Vector3(3.2,5.6,0),50.],[Vector3(-7,2.6,-17),Vector3(-3.,5.8,0),50.],[Vector3(17,2.5,8),Vector3(9,4.5,0),45.],[Vector3(5,6.,6),Vector3(4.,6.4,0),60.]])
  1:
   var p=hold.call(S)
   var k=0
   for q in ["limit80","bend_right","chevron_r","e16","priority","town:Lindenau","km:12.4","bake2","wind"]:
    road_sign(p,S,-9.+k*2.1,q)
    k+=1
   for d in 3:delineator(p,S+d*4.-6.,1.)
   shots(n,[[Vector3(-5.5,1.8,4.8),Vector3(-5.,1.7,0),50.],[Vector3(3.5,1.8,4.8),Vector3(3.5,1.6,0),50.],[Vector3(-3,1.8,-4.8),Vector3(-3.,1.7,0),50.],[Vector3(8.8,1.3,8.),Vector3(10.,.6,6.),40.]])
  2:
   var p=hold.call(S)
   noise_wall(p,S-14.,1,28.)
   barrier(p,S-14.,R.edge(S)-1.6,28.)
   shots(n,[[Vector3(2,2.6,18),Vector3(9.,1.2,0),50.],[Vector3(4.5,1.6,6),Vector3(8.2,.5,1.),45.],[Vector3(17,2.6,12),Vector3(12.,2.,0),50.],[Vector3(8,2.,5),Vector3(12.,2.2,2.),55.]])
  3:
   var p=hold.call(S)
   lamp(p,S,-6.,9.,"single")
   lamp(p,S,0.,10.,"double")
   lamp(p,S,6.,5.,"town")
   lamp(p,S,16.,29.,"high")
   shots(n,[[Vector3(-1,1.6,14),Vector3(-1.,6.,0),55.],[Vector3(-3.,7.5,3.),Vector3(-4.,9.,0),45.],[Vector3(12,1.8,9),Vector3(16.,12.,0),75.],[Vector3(6.,3.4,2.6),Vector3(6.,4.2,0),45.]])
  5:
   overpass(hold.call(S),S)
   shots(n,[[Vector3(2,2.6,46),Vector3(2.,5.5,0),50.],[Vector3(2,2.6,16),Vector3(8.,6.5,0),60.],[Vector3(18,2.,14),Vector3(12.9,5.,0),55.],[Vector3(26,11.,12),Vector3(10.,7.6,0),50.]])
  6:
   railway(hold.call(S),S,act)
   shots(n,[[Vector3(2,2.6,70),Vector3(12.,8.5,0),45.],[Vector3(60,9.5,24),Vector3(70.,9.6,0),45.],[Vector3(2,2.,16),Vector3(12.,8.5,0),70.],[Vector3(30,14.,22),Vector3(-20.,9.,0),45.]])
  7:
   var p=hold.call(8200.)
   for q in [8064.,8256.,8448.,8640.,7872.]:bridge(p,q)
   var a=func(s,d,h):return R.at(s,d,h)-R.at(8200.)
   shots(n,[[a.call(8020.,1.9,2.6),a.call(8200.,0.,20.),60.],[a.call(8150.,1.9,2.6),a.call(8200.,0.,24.),75.],[a.call(8000.,180.,20.),a.call(8330.,0.,10.),55.],[a.call(8230.,1.9,2.6),a.call(8330.,2.,8.),60.]])
  8:
   windmill(n,Z,act)
   shots(n,[[Vector3(60,2.,150),Vector3(0,70.,0),50.],[Vector3(9,88.,26),Vector3(0,93.,0),50.],[Vector3(9,2.,16),Vector3(0,5.,0),50.],[Vector3(300,2.,420),Vector3(0,70.,0),35.]])
 return n
