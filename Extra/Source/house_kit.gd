extends RefCounted
# Набор для построек: брусья, лофты, стены с настоящими проёмами, окна, двери, ставни, кровля по рядам, желоба, трубы, плющ.
# g основной меш, d мелочь (видна до DETAIL метров). Используется из houses.gd
const G=preload("res://geo.gd")
const U=Vector3.UP
const X=Vector3.RIGHT
const B=Vector3.BACK
const Z=Vector3.ZERO
const Z2=Vector2.ZERO
# виды материала house_trim (альфа вершины): камень, крашеное дерево, глина, металл, пластик/ткань
const ST=0.
const PA=.25
const CL=.5
const ME=.75
const FA=1.
# виды материала house_timber: брёвна, доски, цельный брус
const LOG=1.
const BRD=.5
const BEAM=0.
var g=G.new()
var d=G.new()
var rng=RandomNumberGenerator.new()
var marks=[]   # надписи: [текст, позиция, размер, поворот, цвет]
var low=false   # дальняя модель: те же стены, окна и ряды кровли, без мелочи
var smoke=[]   # верх дымоходов, координаты дома
var lit=.34
var pane="e9e4d8"
var ivytop=99.   # выше этой отметки плющ не лезет (карниз)
#----------------------------------------------------------------- примитивы
static func C(h,a=1.):
 var c=Color(h)
 c.a=a
 return c
func jit(c,k=.10):
 var f=1.+rng.randf_range(-k,k)
 return Color(clampf(c.r*f,0,1),clampf(c.g*f,0,1),clampf(c.b*f,0,1),c.a)
# зерно по месту: ближняя и дальняя модели получают одинаковые окна и кусты
func spot(fr,x,y=0.):
 var p=fr*Vector3(x,y,0)
 rng.seed=hash(Vector3i((p*40.).round()))
func quad(h,a,b,c,e,ua,ub,uc,ue,t):
 var n=(b-a).cross(e-a).normalized()
 var i=h.pt.size()
 h.v(a,n,ua,t)
 h.v(b,n,ub,t)
 h.v(c,n,uc,t)
 h.v(e,n,ue,t)
 h.face(i,i+1,i+2,i+3)
# четырёхугольник в плоскости рамки: UV берутся из локальных x,y
func flat(h,fr,a,b,c,e,t):
 quad(h,fr*a,fr*b,fr*c,fr*e,Vector2(a.x,-a.y),Vector2(b.x,-b.y),Vector2(c.x,-c.y),Vector2(e.x,-e.y),t)
# брусок. skip: 1 -x, 2 +x, 4 -y, 8 +y, 16 -z, 32 +z. grain ось волокна (идёт в V)
func bx(h,fr,c,s,t,skip=0,grain=1):
 for i in 3:
  var j=(i+1)%3
  var k=(i+2)%3
  var va=grain if grain!=i else (1 if i!=1 else 2)
  var ua=3-i-va
  for sg in 2:
   if skip&(1<<(i*2+sg)):continue
   var o=c
   o[i]+=s[i]*(sg-.5)
   var r=Z
   r[j]=s[j]*(sg-.5)
   var v=Z
   v[k]=s[k]*.5
   var n=Z
   n[i]=sg*2.-1.
   n=(fr.basis*n).normalized()
   var m=h.pt.size()
   for q in [o-r-v,o+r-v,o+r+v,o-r+v]:h.v(fr*q,n,Vector2(q[ua],-q[va]),t)
   h.face(m,m+1,m+2,m+3)
# брус от a до b, side направление ширины
func beam(h,fr,a,b,w,dp,t,side=X,skip=0):
 var z=(b-a)
 var l=z.length()
 if l<.001:return
 z/=l
 var y=z.cross(side).normalized()
 var x=y.cross(z)
 bx(h,fr*Transform3D(Basis(x,y,z),(a+b)*.5),Z,Vector3(w,dp,l),t,skip,2)
func tube(h,fr,a,b,r,t,n=8,r2=-1.,cap=true):
 var y=(b-a)
 var l=y.length()
 if l<.0005:return
 y/=l
 if r2<0.:r2=r
 var x=y.cross(B if abs(y.z)<.9 else X).normalized()
 var z=x.cross(y)
 var k=h.pt.size()
 for i in n+1:
  var f=TAU*i/n
  var o=x*cos(f)+z*sin(f)
  var m=(fr.basis*(o+y*((r-r2)/l))).normalized()
  h.v(fr*(a+o*r),m,Vector2(f*r,0),t)
  h.v(fr*(b+o*r2),m,Vector2(f*r,l),t)
  if i:
   var q=k+i*2
   h.face(q-2,q-1,q+1,q)
 if cap:
  for e in 2:
   var c=h.pt.size()
   var m=fr.basis*(y if e else -y)
   for i in n:
    var f=TAU*i/n
    var o=(x*cos(f)+z*sin(f))*(r2 if e else r)
    h.v(fr*((b if e else a)+o),m,Vector2(o.x+o.y,o.z),t)
   for i in range(1,n-1):
    if e:h.ix.append_array(PackedInt32Array([c,c+i,c+i+1]))
    else:h.ix.append_array(PackedInt32Array([c,c+i+1,c+i]))
# тело вращения: prof [радиус, высота]
func lathe(h,fr,p,prof,t,n=10):
 var k=h.pt.size()
 var m=prof.size()
 for j in m:
  var a=prof[max(0,j-1)]
  var b=prof[min(m-1,j+1)]
  var s=Vector2(b[1]-a[1],a[0]-b[0]).normalized()
  for i in n+1:
   var f=TAU*i/n
   var o=Vector3(cos(f),0,sin(f))
   h.v(fr*(p+o*prof[j][0]+U*prof[j][1]),(fr.basis*(o*s.x+U*s.y)).normalized(),Vector2(f*prof[j][0],-prof[j][1]),t)
   if i and j:
    var q=k+j*(n+1)+i
    h.face(q-n-2,q-1,q,q-n-1)
# лофт по сечениям [центр, полуширина x, полуширина z, цвет], скругление k (2 эллипс, больше: квадратнее)
func loft(h,fr,sec,n=12,k=2.2,cap=3):
 var base=h.pt.size()
 var m=sec.size()
 var P=[]
 for j in m:
  var row=[]
  for i in n+1:
   var f=TAU*i/n
   var c=cos(f)
   var s=sin(f)
   row.append(sec[j][0]+Vector3(sign(c)*pow(abs(c),2./k)*sec[j][1],0,sign(s)*pow(abs(s),2./k)*sec[j][2]))
  P.append(row)
 for j in m:
  for i in n+1:
   var a=P[j][(i+1)%n]-P[j][(i+n-1)%n]
   var b=P[min(j+1,m-1)][i]-P[max(j-1,0)][i]
   var nn=b.cross(a)
   if nn.length()<1e-9:nn=(P[j][i]-sec[j][0])
   h.v(fr*P[j][i],(fr.basis*nn).normalized(),Vector2(TAU*i/n*max(sec[j][1],.02),P[j][i].y),sec[j][3])
   if i and j:
    var q=base+j*(n+1)+i
    h.face(q-n-2,q-1,q,q-n-1)
 for e in 2:
  if not cap&(1<<e):continue
  var j=0 if e==0 else m-1
  var c=h.pt.size()
  for i in n:h.v(fr*P[j][i],fr.basis*(U if e else -U),Vector2(P[j][i].x,P[j][i].z),sec[j][3])
  for i in range(1,n-1):
   if e:h.ix.append_array(PackedInt32Array([c,c+i,c+i+1]))
   else:h.ix.append_array(PackedInt32Array([c,c+i+1,c+i]))
#----------------------------------------------------------------- стены и проёмы
static func W_(x,y,w,h,o={}):
 var r={"x":float(x),"y":float(y),"w":float(w),"h":float(h)}
 r.merge(o,true)
 return r
static func side(W,D,k):
 match k:
  "F":return Transform3D(Basis.IDENTITY,Vector3(0,0,D*.5))
  "B":return Transform3D(Basis(U,PI),Vector3(0,0,-D*.5))
  "R":return Transform3D(Basis(U,PI*.5),Vector3(W*.5,0,0))
 return Transform3D(Basis(U,-PI*.5),Vector3(-W*.5,0,0))
func uniq(a):
 a.sort()
 var r=[]
 for v in a:
  if r.is_empty() or v-r[-1]>.004:r.append(v)
 return r
func topat(prof,x):
 for i in prof.size()-1:
  if x<=prof[i+1].x+.0001:
   var w=prof[i+1].x-prof[i].x
   return prof[i].y if w<.0001 else lerpf(prof[i].y,prof[i+1].y,clampf((x-prof[i].x)/w,0.,1.))
 return prof[-1].y
# стена с проёмами: сетка по краям проёмов, верх по ломаной prof
func wall(key,fr,prof,holes,t,y0=-2.,uo=0.):
 var h=g.part(key)
 var xs=[]
 var ys=[y0]
 for p in prof:xs.append(p.x)
 for o in holes:
  xs.append(o.x-o.w*.5)
  xs.append(o.x+o.w*.5)
  ys.append(o.y)
  ys.append(o.y+o.h)
  if o.y>.7:ys.append(max(.35,o.y-1.05))
 ys=uniq(ys)
 for y in ys:
  for i in prof.size()-1:
   var a=prof[i]
   var b=prof[i+1]
   if (y-a.y)*(y-b.y)<-.00001:xs.append(lerpf(a.x,b.x,(y-a.y)/(b.y-a.y)))
 xs=uniq(xs)
 ys.append(99.)
 var n=fr.basis.z
 var off=Vector2(uo,0)
 var tim=key=="house_timber"
 var lg=tim and t.a>.75
 for i in xs.size()-1:
  var xa=xs[i]
  var xb=xs[i+1]
  var ta=topat(prof,xa+.0008)
  var tb=topat(prof,xb-.0008)
  var xm=(xa+xb)*.5
  for j in ys.size()-1:
   var ya=ys[j]
   if ya>=max(ta,tb)-.001:break
   var yb=ys[j+1]
   var ym=(ya+min(yb,(ta+tb)*.5))*.5
   var skip=false
   var st=false
   for o in holes:
    if abs(xm-o.x)<o.w*.5:
     if ym>o.y and ym<o.y+o.h:
      skip=true
      break
     if o.y>.7 and ym<o.y and ym>o.y-1.1:st=true
   if skip:continue
   var a=Vector3(xa,min(ya,ta),0)
   var b=Vector3(xb,min(ya,tb),0)
   var c=Vector3(xb,min(yb,tb),0)
   var e=Vector3(xa,min(yb,ta),0)
   var m=h.pt.size()
   var k=t
   if not tim:k.a=.25 if st else 1.
   if lg:
    for q in [a,b,c,e]:h.v(fr*q,n,Vector2(q.y,q.x+uo),t)
   else:
    h.v(fr*a,n,Vector2(a.x,-a.y)+off,t)
    h.v(fr*b,n,Vector2(b.x,-b.y)+off,t)
    h.v(fr*c,n,Vector2(c.x,-c.y)+off,k)
    h.v(fr*e,n,Vector2(e.x,-e.y)+off,k)
   h.face(m,m+1,m+2,m+3)
 for o in holes:opening(key,fr,t,o)
static func arc(w,rise,n,pointed=false):
 var r=[]
 if rise<.002:return [Vector2(-w*.5,0),Vector2(w*.5,0)]
 for i in n+1:
  var x=-w*.5*cos(PI*i/n)
  var y=0.
  if pointed:y=sqrt(max(0.,w*w-pow(abs(x)+w*.5,2)))/(.866*w)*rise
  else:
   var R=(w*w*.25+rise*rise)/(2.*rise)
   y=sqrt(max(0.,R*R-x*x))-(R-rise)
  r.append(Vector2(x,y))
 return r
static func arch_at(ar,x):
 for i in ar.size()-1:
  if x<=ar[i+1].x+.0001:return lerpf(ar[i].y,ar[i+1].y,clampf((x-ar[i].x)/max(.0001,ar[i+1].x-ar[i].x),0.,1.))
 return 0.
func opening(key,fr,t,o):
 var x=o.x
 var y=o.y
 var w=o.w
 var h=o.h
 var dp=o.get("dep",.15)
 var rise=o.get("arch",0.)
 var sp=y+h-rise
 var ar=arc(w,rise,8 if w<2. else 12,o.get("point",false))
 var p=g.part(o.get("rev",key))
 var rt=Color(t.r*.86,t.g*.86,t.b*.86,BEAM if key=="house_timber" else 1.)
 if o.has("revt"):rt=C(o.revt)
 for s in 2:
  var xx=x+w*(s-.5)
  var a=Vector3(xx,y,-dp if s else 0.)
  var b=Vector3(xx,y,0. if s else -dp)
  quad(p,fr*a,fr*b,fr*(b+U*(sp-y)),fr*(a+U*(sp-y)),Vector2(x+a.z,-y),Vector2(x+b.z,-y),Vector2(x+b.z,-sp),Vector2(x+a.z,-sp),rt)
 var x0=x-w*.5
 var x1=x+w*.5
 quad(p,fr*Vector3(x0,y,0),fr*Vector3(x1,y,0),fr*Vector3(x1,y,-dp),fr*Vector3(x0,y,-dp),Vector2(x0,0),Vector2(x1,0),Vector2(x1,-dp),Vector2(x0,-dp),rt)
 for i in ar.size()-1:
  var a=ar[i]
  var b=ar[i+1]
  quad(p,fr*Vector3(x+a.x,sp+a.y,-dp),fr*Vector3(x+b.x,sp+b.y,-dp),fr*Vector3(x+b.x,sp+b.y,0),fr*Vector3(x+a.x,sp+a.y,0),Vector2(a.x,dp),Vector2(b.x,dp),Vector2(b.x,0),Vector2(a.x,0),rt)
  if rise>.002:flat(g.part(key),fr,Vector3(x+a.x,sp+a.y,0),Vector3(x+b.x,sp+b.y,0),Vector3(x+b.x,y+h,0),Vector3(x+a.x,y+h,0),t)
 match o.get("kind","sash"):
  "door":door(fr,o,dp)
  "louvre":louvre(fr,o,dp,ar,sp)
  "void":bx(g.part("house_trim"),fr,Vector3(x,y+h*.5,-dp-.02),Vector3(w,h,.04),C("0a0908",FA),1|2|4|8|16)
  "gate":gate(fr,o,dp)
  "none":pass
  _:glazing(fr,o,dp,ar,sp)
 head(fr,o,ar,sp)
func glass(fr,x,y,z,w,h,cur,cols,chance):
 spot(fr,x,y)
 if cur<0.:cur=rng.randf()
 var gl=g.part("house_lit" if rng.randf()<chance else "house_glass")
 var gc=Color(rng.randf(),cur,cols/16.,1.)
 var i0=gl.pt.size()
 for q in [Vector2(0,0),Vector2(w,0),Vector2(w,h),Vector2(0,h)]:
  gl.v(fr*Vector3(x-w*.5+q.x,y+q.y,z),fr.basis.z,q,gc)
  gl.extra.append(Vector2(w,h))
 gl.face(i0,i0+1,i0+2,i0+3)
# стекло, рама, переплёт
func glazing(fr,o,dp,ar,sp):
 var x=o.x
 var y=o.y
 var w=o.w
 var h=o.h
 var kind=o.get("kind","sash")
 var cols=o.get("cols",2 if w<.9 else (4 if kind=="case" and w>1.25 else (3 if kind=="sash" and w>1. else 2)))
 glass(fr,x,y,-dp,w,h,o.get("cur",-1.),cols,o.get("lit",lit))
 var t=C(o.get("frame",pane),PA)
 var p=d.part("house_trim")
 var pg=g.part("house_trim")
 var fw=o.get("fw",.058)
 var z=-dp+.028
 var zz=.056
 var ih=sp-y
 for s in [-1,1]:bx(pg,fr,Vector3(x+s*(w*.5-fw*.5),y+ih*.5,z),Vector3(fw,ih,zz),t,16|4|8|(2 if s>0 else 1))
 bx(pg,fr,Vector3(x,y+fw*.6,z+.012),Vector3(w-fw*2.,fw*1.2,zz+.02),t,16|1|2|4,0)
 for i in ar.size()-1:
  var a=ar[i]
  var b=ar[i+1]
  var za=z+zz*.5
  var A=Vector3(x+a.x,sp+a.y-fw,za)
  var E=Vector3(x+b.x,sp+b.y-fw,za)
  flat(pg,fr,A,E,E+U*fw,A+U*fw,t)
  quad(pg,fr*(A-B*zz),fr*(E-B*zz),fr*E,fr*A,Vector2(0,0),Vector2(.05,0),Vector2(.05,.3),Vector2(0,.3),t)
 var iw=w-fw*2.
 if low:
  # издали остаются средник и горбылёк
  if kind!="plain" and kind!="lead":
   bx(pg,fr,Vector3(x,(y+sp)*.5,z+.012),Vector3(.05,sp-y,zz),t,1|2|4|8|16)
   bx(pg,fr,Vector3(x,y+h*(.5 if kind=="sash" else .70),z+.012),Vector3(iw,.05,zz),t,1|2|4|8|16,0)
  return
 var bar=o.get("bar",.022)
 if kind=="sash":
  bx(p,fr,Vector3(x,y+h*.5,z+.012),Vector3(iw,.045,zz+.01),t,16|1|2,0)
  bx(p,fr,Vector3(x,y+h*.25+.02,z-.008),Vector3(iw,bar,.034),t,16|1|2,0)
  bx(p,fr,Vector3(x,y+h*.75-(h*.02),z+.004),Vector3(iw,bar,.034),t,16|1|2,0)
  for i in range(1,cols):
   var xx=x-iw*.5+iw*i/cols
   var tp=sp+arch_at(ar,xx-x)-fw*.5
   bx(p,fr,Vector3(xx,(y+tp)*.5,z-.002),Vector3(bar,tp-y-.05,.036),t,16|4|8)
 elif kind=="case":
  var ty=y+h*o.get("trans",.70) if h>1.05 else y+h
  var tt=min(ty,sp)
  var mt=y+h-fw*.6
  bx(p,fr,Vector3(x,(y+mt)*.5,z+.014),Vector3(.075,mt-y-.03,zz+.02),t,16|4|8)
  if h>1.05:bx(p,fr,Vector3(x,ty,z+.016),Vector3(iw,.070,zz+.03),t,16|1|2,0)
  for s in [-1,1]:
   var cx=x+s*iw*.25
   for e in [-1,1]:bx(p,fr,Vector3(cx+e*(iw*.25-.032),(y+tt)*.5,z+.006),Vector3(.040,tt-y-.12,zz),t,16|4|8)
   bx(p,fr,Vector3(cx,y+fw*1.9,z+.006),Vector3(iw*.5-.08,.05,zz),t,16|1|2,0)
   bx(p,fr,Vector3(cx,tt-.06,z+.006),Vector3(iw*.5-.08,.04,zz),t,16|1|2,0)
   if cols>2:bx(p,fr,Vector3(cx,(y+tt)*.5+.05,z),Vector3(iw*.5-.08,bar,.03),t,16|1|2,0)
 elif kind=="plain":
  for i in range(1,cols):bx(p,fr,Vector3(x-iw*.5+iw*i/cols,(y+sp)*.5,z),Vector3(.05,sp-y,zz),t,16|4|8)
 elif kind=="lead":
  # церковное окно: каменный средник, свинцовый переплёт
  var tk=C(o.get("stone","b8ab93"),ST)
  if w>.8:
   bx(pg,fr,Vector3(x,(y+sp)*.5+.05,z+.02),Vector3(.11,sp-y+.1,.10),tk,16|4|8)
   for s in [-1,1]:
    var sm=arc(w*.5,w*.42,6,true)
    for i in sm.size()-1:beam(pg,fr,Vector3(x+s*w*.25+sm[i].x,sp-.04+sm[i].y,z+.02),Vector3(x+s*w*.25+sm[i+1].x,sp-.04+sm[i+1].y,z+.02),.10,.075,tk,B)
  for i in int((sp-y)/.34):bx(p,fr,Vector3(x,y+.34*(i+1),z-.01),Vector3(iw,.014,.02),C("2a2a2a",ME),16|1|2,0)
  for i in range(1,int(w/.17)):bx(p,fr,Vector3(x-w*.5+.17*i,(y+sp)*.5,z-.012),Vector3(.010,sp-y,.015),C("2a2a2a",ME),16|4|8)
# перемычка, подоконник, ставни, ящик с цветами
func head(fr,o,ar,sp):
 var x=o.x
 var y=o.y
 var w=o.w
 var h=o.h
 var p=g.part("house_trim")
 var pd=d.part("house_trim")
 var st=C(o.get("stone","b8ab93"),ST)
 var top=y+h
 var lint=o.get("lint","brick")
 match lint:
  "brick":
   # клинчатая перемычка из отдельных кирпичей
   var hh=o.get("lh",.215)
   var L=0.
   for i in ar.size()-1:L+=ar[i].distance_to(ar[i+1])
   var n=int(L/.078)|1
   if low:n=5
   var mort=C("8f8778",ST)
   var pts=[]
   for i in n+1:
    var s=L*i/n
    for j in ar.size()-1:
     var l=ar[j].distance_to(ar[j+1])
     if s<=l+.0001 or j==ar.size()-2:
      var q=ar[j].lerp(ar[j+1],clampf(s/l,0.,1.))
      var tg=(ar[j+1]-ar[j]).normalized()
      var nn=Vector2(-tg.y,tg.x)
      if ar.size()==2:nn=Vector2((q.x/w)*.55,1.)
      pts.append([q,nn])
      break
     s-=l
   for i in n:
    var a=pts[i][0]
    var b=pts[i+1][0]
    var c=b+pts[i+1][1]*hh
    var e=a+pts[i][1]*hh
    if low:
     flat(p,fr,Vector3(x+a.x,sp+a.y,.012),Vector3(x+b.x,sp+b.y,.012),Vector3(x+c.x,sp+c.y,.012),Vector3(x+e.x,sp+e.y,.012),C("86483a",CL))
     continue
    flat(p,fr,Vector3(x+a.x,sp+a.y,.004),Vector3(x+b.x,sp+b.y,.004),Vector3(x+c.x,sp+c.y,.004),Vector3(x+e.x,sp+e.y,.004),mort)
    var m=(a+b+c+e)*.25
    var k=Vector2(.86,.97)
    a=m+(a-m)*k
    b=m+(b-m)*k
    c=m+(c-m)*k
    e=m+(e-m)*k
    var tc=jit(C(["8c4a34","9a5238","7a4034","a86345"][rng.randi()%4],CL),.12)
    flat(p,fr,Vector3(x+a.x,sp+a.y,.016),Vector3(x+b.x,sp+b.y,.016),Vector3(x+c.x,sp+c.y,.016),Vector3(x+e.x,sp+e.y,.016),tc)
    quad(pd,fr*Vector3(x+a.x,sp+a.y,.004),fr*Vector3(x+b.x,sp+b.y,.004),fr*Vector3(x+b.x,sp+b.y,.016),fr*Vector3(x+a.x,sp+a.y,.016),Z2,Z2,Z2,Z2,tc)
  "stone":
   bx(p,fr,Vector3(x,top+.105,-.02),Vector3(w+.34,.21,.09),st,16,0)
   if o.get("key",false):bx(p,fr,Vector3(x,top+.13,.0),Vector3(.17,.27,.12),jit(st),16,1)
  "beam":bx(g.part("house_timber"),fr,Vector3(x,top+.09,-.02),Vector3(w+.42,.18,.08),C("5b4938",BEAM),16,0)
  "band","sand":
   var bt=C(o.get("band","d9d2c2"),ST)
   var bw=o.get("bw",.13)
   for s in [-1,1]:bx(p,fr,Vector3(x+s*(w*.5+bw*.5),(y+sp)*.5,.008),Vector3(bw,sp-y,.045),bt,16|4)
   if ar.size()==2:bx(p,fr,Vector3(x,top+bw*.5,.012),Vector3(w+bw*2.,bw,.055),bt,16,0)
   else:
    for i in ar.size()-1:
     var a=ar[i]
     var b=ar[i+1]
     var na=(ar[min(i+1,ar.size()-1)]-ar[max(i-1,0)]).normalized()
     var nb=(ar[min(i+2,ar.size()-1)]-ar[i]).normalized()
     var a2=a+Vector2(-na.y,na.x)*bw
     var b2=b+Vector2(-nb.y,nb.x)*bw
     flat(p,fr,Vector3(x+a.x,sp+a.y,.03),Vector3(x+b.x,sp+b.y,.03),Vector3(x+b2.x,sp+b2.y,.03),Vector3(x+a2.x,sp+a2.y,.03),bt)
     var A=fr*Vector3(x+a2.x,sp+a2.y,.03)
     var E=fr*Vector3(x+b2.x,sp+b2.y,.03)
     quad(p,A,E,E-fr.basis.z*.04,A-fr.basis.z*.04,Z2,Z2,Z2,Z2,bt)
     A=fr*Vector3(x+a.x,sp+a.y,.03)
     E=fr*Vector3(x+b.x,sp+b.y,.03)
     quad(p,A-fr.basis.z*.04,E-fr.basis.z*.04,E,A,Z2,Z2,Z2,Z2,bt)
   if o.get("key",false):bx(p,fr,Vector3(x,top+.08,.02),Vector3(.18,.26,.08),jit(bt,.06),16)
 if o.get("sill",y>.7):
  var sw=w+(.34 if lint!="band" else .26)
  bx(p,fr,Vector3(x,y-.035,.045),Vector3(sw,.075,.17),st,16,0)
  bx(p,fr,Vector3(x,y-.085,.015),Vector3(sw-.06,.03,.08),st,16|8,0)
 if o.has("shut"):shutters(fr,o,C(o.shut,PA))
 if o.get("box",false):
  var bz=.20
  bx(p,fr,Vector3(x,y+.06,bz),Vector3(w*.94,.17,.19),C(o.get("boxc","6b4a33"),PA),0,0)
  flowers(fr,Vector3(x,y+.12,bz),w*.92)
func shutters(fr,o,t):
 var p=d.part("house_trim")
 var pg=g.part("house_trim")
 var lw=o.get("sw",o.w*.5+.01)
 var h=o.h-o.get("arch",0.)*.35
 var th=.036
 var rail=.075
 for s in [-1,1]:
  var c=Vector3(o.x+s*(o.w*.5+lw*.5+.03+(.13 if o.get("lint","") in ["band","sand"] else 0.)),o.y+h*.5,.052)
  var f=fr*Transform3D(Basis(U,-s*rng.randf_range(.01,.05)),c)
  if low:
   bx(pg,f,Z,Vector3(lw,h,th),Color(t.r*.92,t.g*.92,t.b*.92,PA),16)
   continue
  for e in [-1,1]:bx(pg,f,Vector3(e*(lw*.5-rail*.5),0,0),Vector3(rail,h,th),t,16)
  for e in [-1.,0.,1.]:bx(pg,f,Vector3(0,e*(h*.5-rail*.5),0),Vector3(lw-rail*2.,rail,th),t,16|1|2,0)
  if o.get("solid",false):
   bx(pg,f,Vector3(0,0,-.004),Vector3(lw-rail*2.,h-rail*2.,.01),C(o.get("shut2",o.shut),PA),16|1|2|4|8)
   for e in [-.5,.5]:bx(p,f,Vector3(0,e*(h*.5-rail*.5),.002),Vector3(lw-rail*2.-.09,h*.5-rail*1.5-.09,.018),t,16)
  else:
   bx(pg,f,Vector3(0,0,-.012),Vector3(lw-rail*2.,h-rail*2.,.006),Color(t.r*.45,t.g*.45,t.b*.45,PA),16|1|2|4|8)
   for e in [-.5,.5]:
    var hh=h*.5-rail*1.5
    var n=int(hh/.060)
    for i in n:
     var yy=e*(h*.5-rail*.5)-hh*.5+hh*(i+.5)/n
     var a=Vector3(-lw*.5+rail,yy-.026,.014)
     var b=Vector3(lw*.5-rail,yy-.026,.014)
     var k=Vector3(0,.052,-.021)
     quad(p,f*a,f*b,f*(b+k),f*(a+k),Vector2(0,0),Vector2(0,.4),Vector2(.05,.4),Vector2(.05,0),t)
  for e in [-.36,.36]:bx(p,f,Vector3(-s*(lw*.5-.09),e*h,th*.5+.004),Vector3(.20,.028,.008),C("26282a",ME),16)
func louvre(fr,o,dp,ar,sp):
 var p=g.part("house_trim")
 bx(p,fr,Vector3(o.x,o.y+o.h*.5,-dp-.01),Vector3(o.w,o.h,.02),C("0d0c0b",FA),1|2|4|8|16)
 for i in int(o.h/.21):
  var y=o.y+.21*(i+.4)
  var hw=o.w*.5
  if y>sp:
   hw=0.
   for q in ar:
    if q.y>=y-sp and q.x<=0.:
     hw=-q.x
     break
  if hw>.05:beam(p,fr,Vector3(o.x-hw,y+.06,-dp+.05),Vector3(o.x+hw,y+.06,-dp+.05),.19,.03,C("7d776c",PA),Vector3(0,-.62,.78),0)
func door(fr,o,dp):
 var x=o.x
 var y=o.y
 var w=o.w
 var h=o.h
 var rise=o.get("arch",0.)
 var t=C(o.get("col","2f4a40"),PA)
 var ft=C(o.get("frame",pane),PA)
 var p=g.part("house_trim")
 var pd=d.part("house_trim")
 var z=-dp+.03
 var fw=.075
 var lh=min(h-rise,2.06)
 if rise>0. and h-lh<.35:lh=h
 for s in [-1,1]:bx(p,fr,Vector3(x+s*(w*.5-fw*.5),y+h*.5,z),Vector3(fw,h,.09),ft,16|4)
 if lh<h:bx(p,fr,Vector3(x,y+lh+.035,z),Vector3(w-fw*2.,.07,.09),ft,16|1|2,0)
 if h-lh>.12:
  var hh=h-lh-.07
  glass(fr,x,y+lh+.07,z-.02,w,hh,.9,3,.55)
  for i in 2:bx(pd,fr,Vector3(x-w*.17+w*.34*i,y+lh+.07+hh*.5,z),Vector3(.022,hh,.03),ft,16|4|8)
 var n=2 if w>1.35 else 1
 var lw=(w-fw*2.)/n
 var brass=C("b39a62",ME)
 for i in n:
  var cx=x-w*.5+fw+lw*(i+.5)
  var zl=z-.012
  if o.get("plank",false):
   bx(g.part("house_timber"),fr,Vector3(cx,y+lh*.5,zl),Vector3(lw-.01,lh,.05),C(o.col,BRD),16|8)
   for e in [.22,.80]:bx(pd,fr,Vector3(cx-.04,y+lh*e,zl+.03),Vector3(lw*.78,.05,.012),C("202122",ME),16,0)
  else:
   var sr=.11
   var glz=o.get("glz",false)
   var mid=.98 if glz else .90
   for e in [-1,1]:bx(p,fr,Vector3(cx+e*(lw*.5-sr*.5),y+lh*.5,zl),Vector3(sr,lh,.05),t,16)
   for q in [[0.,.21],[mid,.13],[lh-.12,.12]]:bx(p,fr,Vector3(cx,y+q[0]+q[1]*.5,zl),Vector3(lw-sr*2.,q[1],.05),t,16|1|2,0)
   for e in 2:
    var a=.21 if e==0 else mid+.13
    var b=mid if e==0 else lh-.12
    if glz and e==1:
     glass(fr,cx,y+a,zl,lw-sr*2.,b-a,.6,2,.5)
     bx(pd,fr,Vector3(cx,y+(a+b)*.5,zl+.01),Vector3(.024,b-a,.03),t,16|4|8)
     for q in 2:bx(pd,fr,Vector3(cx,y+lerpf(a,b,(q+1)/3.),zl+.01),Vector3(lw-sr*2.,.024,.03),t,16|1|2,0)
    else:
     var pw=(lw-sr*2.-.08)*.5
     for s in [-1,1]:
      var pc=cx+s*(pw*.5+.04)
      bx(p,fr,Vector3(pc,y+(a+b)*.5,zl+.003),Vector3(pw,b-a,.014),t,16|1|2|4|8)
      bx(pd,fr,Vector3(pc,y+(a+b)*.5,zl+.012),Vector3(pw-.07,b-a-.09,.018),t,16)
     bx(p,fr,Vector3(cx,y+(a+b)*.5,zl),Vector3(.08,b-a,.05),t,16|4|8)
  if i==0:
   var kx=cx+lw*.5-.055
   tube(pd,fr,Vector3(kx,y+1.0,zl+.02),Vector3(kx,y+1.0,zl+.075),.012,brass,6)
   tube(pd,fr,Vector3(kx,y+1.0,zl+.07),Vector3(kx-.11,y+1.0,zl+.07),.010,brass,6)
   bx(pd,fr,Vector3(kx,y+.97,zl+.028),Vector3(.045,.22,.008),brass,16)
   if not o.get("plank",false):bx(pd,fr,Vector3(cx,y+(.98 if o.get("glz",false) else .90)+.065,zl+.028),Vector3(.24,.05,.010),brass,16)
 bx(p,fr,Vector3(x,y+.02,-dp*.5+.03),Vector3(w,.05,dp+.10),C("9d9484",ST),16|1|2,0)
# ворота: доски на раме с коваными полосами
func gate(fr,o,dp):
 var p=g.part("house_timber")
 var pd=d.part("house_trim")
 var n=2 if o.w>1.5 else 1
 var lw=(o.w-.04)/n
 var b=C(o.get("col","5a4533"),BEAM)
 for i in n:
  var f=fr*Transform3D(Basis.IDENTITY,Vector3(o.x-o.w*.5+.02+lw*(i+.5),o.y+o.h*.5,-dp+.02))
  bx(p,f,Z,Vector3(lw-.02,o.h-.03,.05),C(o.get("col","5a4533"),BRD),16)
  for e in [-.40,0.,.40]:bx(p,f,Vector3(0,o.h*e,.04),Vector3(lw-.05,.14,.035),b,16,0)
  var s=1. if i else -1.
  for e in [0.,.40]:beam(p,f,Vector3(s*(lw*.44),o.h*(e-.37),.038),Vector3(-s*(lw*.42),o.h*(e-.03),.038),.11,.03,b,Vector3(.5,.5,0),0)
  for e in [-.38,.38]:bx(pd,f,Vector3(s*lw*.16,o.h*e,.062),Vector3(lw*.62,.055,.012),C("232425",ME),16,0)
 if n==2:bx(pd,fr,Vector3(o.x,o.y+o.h*.48,-dp+.09),Vector3(.30,.05,.03),C("232425",ME),16,0)
#----------------------------------------------------------------- кровля
# Скаты по рядам: у каждого ряда своя ступенька, провис по длине, неровность. Конёк вдоль x рамки.
func roof(key,fr,L,hw,ye,rise,o={}):
 var oe=o.get("eave",.35)
 var X0=-L*.5-o.get("v0",.22)
 var X1=L*.5+o.get("v1",.22)
 var e=o.get("step",.235)
 var th=o.get("th",.024)
 var sag=o.get("sag",.06)
 var ln=Vector2(hw,rise).length()
 var cs=hw/ln
 var sn=rise/ln
 var Q=ln+oe/cs
 var rows=int(ceil(Q/e))
 e=Q/rows
 var nx=max(3,int((X1-X0)/1.35))
 var jump=1
 if low:
  jump=6
  nx=3
 var lift=o.get("lift",.10)
 var h=g.part(key)
 spot(fr,L,ye)
 var seed=rng.randf()
 var nz=[]
 for i in (nx+1)*4:nz.append(rng.randf_range(-1.,1.)*.012*o.get("rough",1.))
 var surf=func(s,x,q):
  var k=clampf((x-X0)/(X1-X0),0.,1.)
  var z=0.
  if q>0.:
   var a=k*nx
   var i=mini(int(a),nx-1)
   var j=clampf(q/Q*3.,0.,2.999)
   var jj=int(j)
   z=lerpf(lerpf(nz[jj*(nx+1)+i],nz[jj*(nx+1)+i+1],a-i),lerpf(nz[mini(3,jj+1)*(nx+1)+i],nz[mini(3,jj+1)*(nx+1)+i+1],a-i),j-jj)
  return Vector3(x,ye+rise+lift-q*sn-sag*sin(PI*k)*(1.-.35*q/Q)+z,s*q*cs)
 var pt=g.part("house_trim")
 var tb=g.part("house_timber")
 var tc=C(o.get("barge","6b4f3a"),o.get("bkind",PA))
 var tim=not o.has("bkind") and tc.get_luminance()<.45
 for s in o.get("sides",[1,-1]):
  var nl=Vector3(0,cs,s*sn)
  var N=fr.basis*nl
  var dn=fr.basis*Vector3(0,-sn,s*cs)
  var prev=[]
  var r0=0
  var rl=[]
  for r in range(0,rows,jump):rl.append(r)
  rl.append(rows)
  for r in rl:
   var row=[]
   for i in nx+1:row.append(fr*surf.call(s,lerpf(X0,X1,float(i)/nx),r*e))
   if r:
    var k=h.pt.size()
    var c0=Color(float(r-1)/rows,seed,0,1)
    var c1=Color(float(r)/rows,seed,0,1)
    var c2=Color(float(r)/rows,seed,0,0)
    var tt=.020 if r==rows else 0.
    for i in nx+1:
     var u=lerpf(X0,X1,float(i)/nx)
     var top=row[i]+N*(th+rng.randf_range(-.004,.005))
     h.v(prev[i],N,Vector2(u,r0+.002),c0)
     h.v(top,N,Vector2(u,r-.002),c1)
     h.v(top,dn,Vector2(u,r-.003),c2)
     h.v(row[i]-N*tt,dn,Vector2(u,r-.002),c2)
     if i:
      var q=k+i*4
      if s>0:
       h.face(q-3,q+1,q,q-4)
       h.face(q-1,q+3,q+2,q-2)
      else:
       h.face(q+1,q-3,q-4,q)
       h.face(q+3,q-1,q-2,q+2)
    # торец у фронтона
    for en in 2:
     var i=nx if en else 0
     var m=(fr.basis.x if en else -fr.basis.x)
     var q=h.pt.size()
     var u=X1 if en else X0
     h.v(prev[i]-N*.045,m,Vector2(u,r0+.01),c2)
     h.v(row[i]-N*.045,m,Vector2(u,r-.01),c2)
     h.v(row[i]+N*th,m,Vector2(u,r-.01),c2)
     h.v(prev[i],m,Vector2(u,r0+.01),c2)
     if (s>0)==(en==0):h.face(q,q+1,q+2,q+3)
     else:h.face(q+1,q,q+3,q+2)
   prev=row
   r0=r
  # изнанка: доски
  var bc=C(o.get("board","6f5b47"),BRD)
  var n2=max(2,int(nx/2))
  for i in n2:
   var xa=lerpf(X0,X1,float(i)/n2)
   var xb=lerpf(X0,X1,float(i+1)/n2)
   var a=fr*surf.call(s,xa,0.)-N*.05
   var b=fr*surf.call(s,xb,0.)-N*.05
   var c=fr*surf.call(s,xb,Q)-N*.05
   var f=fr*surf.call(s,xa,Q)-N*.05
   if s>0:quad(tb,a,b,c,f,Vector2(0,xa),Vector2(0,xb),Vector2(Q,xb),Vector2(Q,xa),bc)
   else:quad(tb,b,a,f,c,Vector2(0,xb),Vector2(0,xa),Vector2(Q,xa),Vector2(Q,xb),bc)
  # ветровые доски
  var bh=o.get("bargeh",.17)
  if bh>0.:
   for en in 2:
    var xx=(X1-.05) if en else (X0+.05)
    beam(tb if tim else pt,fr,surf.call(s,xx,0.)-nl*(bh*.5+.012),surf.call(s,xx,Q)-nl*(bh*.5+.012),.045,bh,C(o.get("barge","6b4f3a"),BEAM) if tim else tc,X)
  # хвосты стропил
  if o.get("raft",0.)>0. and not low:
   var n=int(L/o.raft)
   var rc=C(o.get("rafc","5d4a39"),BEAM)
   for i in n+1:
    var xx=lerpf(-L*.5+.1,L*.5-.1,float(i)/n)
    beam(tb,fr,surf.call(s,xx,ln-.25)-nl*.13,surf.call(s,xx,Q-.05)-nl*.12,.09,.13,rc,X)
  # подшивка карниза, лобовая доска, жёлоб
  var ed=surf.call(s,0.,Q)
  if o.get("fascia",true):
   bx(pt,fr,Vector3((X0+X1)*.5,ed.y-.07,s*(abs(ed.z)-.035)),Vector3(X1-X0-.1,.15,.03),tc,1|2,0)
   if o.get("raft",0.)<=0.:bx(pt,fr,Vector3((X0+X1)*.5,ed.y-.125,s*(hw+oe*.5)),Vector3(X1-X0-.12,.02,oe+.04),tc,1|2|8,0)
  if o.get("gutter",true) and not low:gutter(fr,X0+.05,X1-.05,s,abs(ed.z)+.055,ed.y-.035,hw,o.get("gcol","6e6a62"),o.get("pipe",[1]),o.get("jog"),L*.5-.16)
 # конёк: полукруглые черепицы внахлёст
 if o.get("ridge",true):
  var n=int((X1-X0)/.36) if not low else 2
  var rc=C(o.get("ridgec","7c4635"),CL)
  var rr=o.get("ridger",.125)
  for i in n:
   var xa=lerpf(X0,X1,float(i)/n)-.02
   var xb=lerpf(X0,X1,float(i+1)/n)+.02
   var ya=surf.call(1,xa,0.)+U*(-.045+rng.randf_range(-.006,.006))
   var yb=surf.call(1,xb,0.)+U*(-.045+.014)
   var k=pt.pt.size()
   var c=jit(rc,.16)
   var dk=Color(c.r*.5,c.g*.5,c.b*.5,c.a)
   for j in 6:
    var f=lerpf(-.12*PI,1.12*PI,j/5.)
    var o2=Vector3(0,sin(f)*.95,cos(f))
    pt.v(fr*(ya+o2*rr),fr.basis*o2,Vector2(j*.08,xa),c)
    pt.v(fr*(yb+o2*rr*1.06),fr.basis*o2,Vector2(j*.08,xb),c)
    pt.v(fr*(yb+o2*rr*1.06),fr.basis.x,Z2,dk)
    pt.v(fr*(yb+o2*rr*.86),fr.basis.x,Z2,dk)
    if j:
     var q=k+j*4
     pt.face(q-4,q-3,q+1,q)
     pt.face(q-1,q+3,q+2,q-2)
 return surf
func gutter(fr,x0,x1,s,z,y,hw,col,pipes,jog=null,lim=99.):
 var p=d.part("house_trim")
 var t=C(col,ME)
 var dk=Color(t.r*.4,t.g*.4,t.b*.4,t.a)
 var r=.062
 for e in 2:
  var k=p.pt.size()
  for j in 7:
   var f=PI+PI*j/6.
   var o=Vector3(0,sin(f),cos(f)*s)
   for w in 2:p.v(fr*(Vector3(x1 if w else x0,y,s*z)+o*(r if e==0 else r-.006)),fr.basis*(o if e==0 else -o),Vector2(j*.03,x1 if w else x0),t if e==0 else dk)
   if j:
    var q=k+j*2
    if (s>0)==(e==0):p.face(q-2,q-1,q+1,q)
    else:p.face(q-1,q-2,q,q+1)
 var n=int((x1-x0)/.95)
 for i in n+1:bx(p,fr,Vector3(lerpf(x0+.06,x1-.06,float(i)/n),y-.032,s*(z-.005)),Vector3(.022,.075,.145),t,4)
 for q in pipes:
  var x=min(x1-.32,lim) if q>0 else max(x0+.32,-lim)
  var a=Vector3(x,y-r,s*z)
  var b=Vector3(x,y-.16,s*z)
  var c=Vector3(x,y-.36-.34*(z-hw),s*(hw+.075))
  if jog!=null:
   var e=Vector3(x,jog[0],c.z)
   var e2=Vector3(x,jog[0]-.45,s*(hw+.075-jog[1]))
   tube(p,fr,c+U*.02,e,.042,t,8)
   tube(p,fr,e,e2,.042,t,8)
   c=e2
  var f=Vector3(x,.16,c.z)
  tube(p,fr,a+U*.01,b,.050,t,8)
  tube(p,fr,b,c,.042,t,8)
  tube(p,fr,c+U*.02,f,.042,t,8)
  tube(p,fr,f,f+Vector3(0,-.10,s*.13),.044,t,8)
  for i in 4:
   var yy=lerpf(f.y+.2,c.y-.1,i/3.)
   tube(p,fr,Vector3(x,yy-.02,c.z),Vector3(x,yy+.02,c.z),.050,t,8)
#----------------------------------------------------------------- трубы, крыльцо, прочее
func chimney(fr,p,w,dp,h,key,t,pots=2,o={}):
 var q=g.part(key)
 smoke.append(fr*(p+U*(h+.75)))
 bx(q,fr,p+U*h*.5,Vector3(w,h,dp),t,4|8)
 var y=p.y+h
 for i in 3:
  var k=[.035,.065,.03][i]
  var hh=[.075,.15,.075][i]
  bx(q,fr,Vector3(p.x,y+hh*.5,p.z),Vector3(w+k*2.,hh,dp+k*2.),t,0)
  y+=hh
 var m=g.part("house_trim")
 var mo=C("8d877b",ST)
 loft(m,fr,[[Vector3(p.x,y-.01,p.z),w*.5+.05,dp*.5+.05,mo],[Vector3(p.x,y+.10,p.z),w*.5-.10,dp*.5-.08,mo]],12,8.,2)
 if o.has("flash"):
  # свинцовый фартук лежит на скате: [верх стены, подъём, полупролёт]
  var fl=o.flash
  var an=atan2(fl[1],fl[2])
  for s in [-1,1]:
   var z0=max(0.,s*p.z-dp*.5-.07)
   var z1=s*p.z+dp*.5+.09
   if z1<=.02:continue
   var zc=(z0+z1)*.5
   bx(m,fr*Transform3D(Basis(X,s*an),Vector3(p.x,fl[0]+fl[1]*(1.-zc/fl[2])+.135,s*zc)),Z,Vector3(w+.20,.05,(z1-z0)/cos(an)),C("5b5f61",ST),4)
 for i in pots:
  var x=p.x+(i-(pots-1)*.5)*(w/pots)*.92
  var z=p.z
  if dp>w:
   x=p.x
   z=p.z+(i-(pots-1)*.5)*(dp/pots)*.92
  var hh=rng.randf_range(.36,.52)
  lathe(m,fr,Vector3(x,y+.05,z),[[.115,0.],[.115,.05],[.095,.09],[.088,hh-.08],[.115,hh-.05],[.115,hh],[.082,hh],[.078,hh-.15]],jit(C(["a4684a","96593f","b08561"][i%3],CL)),10)
  if o.get("cowl",false) and i==0:
   var mt=C("57595a",ME)
   for j in 3:bx(d.part("house_trim"),fr,Vector3(x+cos(TAU*j/3.)*.09,y+hh+.12,z+sin(TAU*j/3.)*.09),Vector3(.015,.18,.015),mt,4|8)
   lathe(m,fr,Vector3(x,y+hh+.21,z),[[.17,0.],[.02,.09],[.0,.09]],mt,8)
func antenna(fr,p,h=1.9):
 if low:return
 var q=d.part("house_trim")
 var t=C("7b7e80",ME)
 var a=Basis(U,.5)
 tube(q,fr,p,p+U*h,.018,t,5)
 var c0=p+U*(h-.12)
 tube(q,fr,c0-a*X*.55,c0+a*X*.75,.010,t,4)
 for i in 8:
  var c=c0+a*X*(-.5+i*.17)
  var l=.34-.02*i
  tube(q,fr,c-a*B*l,c+a*B*l,.006,t,4,-1.,false)
func dish(fr,p):
 if low:return
 var q=d.part("house_trim")
 var f=fr*Transform3D(Basis(X,1.15)*Basis(U,.4),p)
 lathe(q,f,Z,[[.0,-.09],[.16,-.06],[.33,.02],[.34,.025],[.33,.03],[.16,-.05],[.0,-.08]],C("c9c8c2",ME),12)
 tube(q,f,Vector3(0,-.06,.2),Vector3(0,.32,.0),.010,C("77787a",ME),4)
 tube(q,fr,p-B*.02,p-Vector3(0,.12,.30),.018,C("77787a",ME),5)
func lantern(fr,p):
 if low:return
 var q=d.part("house_trim")
 var k=C("1f2122",ME)
 bx(q,fr,p+B*.012,Vector3(.09,.16,.02),k,16)
 tube(q,fr,p+B*.02,p+Vector3(0,.10,.17),.011,k,5)
 loft(q,fr,[[p+Vector3(0,.05,.17),.11,.11,k],[p+Vector3(0,.12,.17),.015,.015,k]],4,2.,3)
 loft(q,fr,[[p+Vector3(0,-.13,.17),.04,.04,k],[p+Vector3(0,-.10,.17),.065,.065,k]],4,2.,3)
 loft(q,fr,[[p+Vector3(0,-.10,.17),.058,.058,C("f3dfb0",FA)],[p+Vector3(0,.05,.17),.085,.085,C("f3dfb0",FA)]],4,2.,0)
# двускатный козырёк на деревянных кронштейнах
func hood(fr,x,y,w,dep,key,o={}):
 var tb=g.part("house_timber")
 var c=C(o.get("wood","4b3a2c"),BEAM)
 var hw=w*.5
 var rise=hw*o.get("pitch",.95)
 for s in [-1,1]:
  var xx=x+s*(hw-.07)
  beam(tb,fr,Vector3(xx,y-.62,.05),Vector3(xx,y+.02,.05),.09,.09,c,X)
  beam(tb,fr,Vector3(xx,y-.03,.0),Vector3(xx,y-.03,dep),.09,.10,c,X)
  beam(tb,fr,Vector3(xx,y-.55,.06),Vector3(xx,y-.07,dep-.14),.07,.08,c,X)
 beam(tb,fr,Vector3(x-hw+.03,y+.02,dep-.06),Vector3(x+hw-.03,y+.02,dep-.06),.08,.12,c,B)
 beam(tb,fr,Vector3(x,y+.02,dep-.06),Vector3(x,y+rise-.02,dep-.06),.07,.07,c,X)
 var f=fr*Transform3D(Basis(U,-PI*.5),Vector3(x,0,dep*.5))
 roof(key,f,dep,hw,y,rise,{"eave":.12,"v0":.04,"v1":.10,"step":.17,"sag":0.,"lift":.05,"gutter":false,"fascia":false,"bargeh":.11,"barge":o.get("barge","4b3a2c"),"ridger":.08,"ridgec":o.get("ridgec","7c4635"),"rough":.4})
 flat(g.part("house_plaster"),fr,Vector3(x-hw+.1,y+.04,dep-.10),Vector3(x+hw-.1,y+.04,dep-.10),Vector3(x+.002,y+rise-.08,dep-.10),Vector3(x-.002,y+rise-.08,dep-.10),C(o.get("fill","d8cfbc")))
func steps(fr,x,y,w,n,t="a59c8b"):
 var q=g.part("house_trim")
 for i in n:
  var hh=y*(n-i)/n
  var z=.30*(i+1)
  bx(q,fr,Vector3(x,hh*.5-.2,z*.5),Vector3(w+.12*i,hh+.4,z),jit(C(t,ST),.05),4|16,0)
func quoins(fr,W,D,h,t="b7a98f",y=0.):
 var q=g.part("house_trim")
 for sx in [-1,1]:
  for sz in [-1,1]:
   var yy=y
   var i=0
   while yy<h-.12:
    var hh=rng.randf_range(.24,.32) if not low else h
    if yy+hh>h:hh=h-yy
    var a=.44 if i%2 else .24
    var b=.24 if i%2 else .44
    if low:
     a=.34
     b=.34
    bx(q,fr,Vector3(sx*(W*.5+.012-a*.5),yy+hh*.5,sz*(D*.5+.012-b*.5)),Vector3(a,hh-.014,b),jit(C(t,ST),.09),(1 if sx>0 else 2)|(16 if sz>0 else 32))
    yy+=hh
    i+=1
func dentils(fr,W,y,t,key="house_trim"):
 var q=d.part(key)
 var n=int(W/.17) if not low else 0
 for i in n:bx(q,fr,Vector3(-W*.5+W*(i+.5)/n,y,.035),Vector3(.085,.075,.07),t,16|8)
 var p=g.part(key)
 bx(p,fr,Vector3(0,y+.075,.045),Vector3(W+.08,.075,.09),t,16,0)
 bx(p,fr,Vector3(0,y+.15,.06),Vector3(W+.10,.075,.12),t,16,0)
#----------------------------------------------------------------- зелень
func card(p,c,n,up,w,h,cell,col,bend=.35):
 var k=p.pt.size()
 var xx=up.cross(n).normalized()
 var flip=rng.randf()<.5
 var u0=Vector2(cell%2,int(cell/2))*.5
 for i in 4:
  var sx=-.5 if i in [0,3] else .5
  var sy=0. if i<2 else 1.
  var u=(sx+.5) if not flip else (.5-sx)
  p.v(c+xx*w*sx+up*h*sy,(n+xx*sx*bend*2.+up*(sy-.4)*bend).normalized(),u0+Vector2(.004+u*.492,.004+(1.-sy)*.492),col)
 p.face(k,k+1,k+2,k+3)
# плющ: пятна [x, y, полуширина, полувысота], обходит проёмы
func ivy(fr,blobs,holes,dens=11.,zmax=.20):
 var p=g.part("house_leaf")
 for b in blobs:
  spot(fr,b[0],b[1])
  var n=int(b[2]*b[3]*PI*dens*.95)+6
  for i in n:
   var a=rng.randf()*TAU
   var r=sqrt(rng.randf())
   var edge=i%4==0
   if edge:r=rng.randf_range(.86,1.20)
   var x=b[0]+cos(a)*r*b[2]*(1.+.16*sin(a*3.+b[0]))
   var y=b[1]+sin(a)*r*b[3]*(1.+.12*sin(a*5.+b[1]))
   if y<.02:y=rng.randf()*.3
   var bad=false
   var s=rng.randf_range(.42,.70) if edge else rng.randf_range(.66,1.02)*(1.-.22*r)
   for o in holes:
    if abs(x-o.x)<o.w*.5+s*.20 and y>o.y-s*.22 and y<o.y+o.h+s*.12:bad=true
   if bad or y+s*.42>ivytop:continue
   if low and i%3:continue
   if low:s*=1.35
   var z=.02+rng.randf()*zmax*(1.-.85*r*r) if not edge else .025
   var nn=(B+Vector3(rng.randfn(0,.20)+cos(a)*r*.30,rng.randf_range(.0,.38),0)).normalized()
   var up=(U+Vector3(rng.randfn(0,.60),0,0)).normalized()
   up=(up-nn*up.dot(nn)).normalized()
   card(p,fr*(Vector3(x,y,z)-up*s*.5),fr.basis*nn,fr.basis*up,s,s,1 if edge or rng.randf()<.3 else 0,Color(clampf(.60+z*1.9+rng.randfn(0,.035),.45,1.),.6,clampf(.42+rng.randfn(0,.12),0.,1.),1.),.12)
func stems(fr,x,y,n=4):
 if low:return
 var p=d.part("house_timber")
 for i in n:
  var a=Vector3(x+rng.randfn(0,.12),-.1,.05)
  for k in 5:
   var b=a+Vector3(rng.randfn(0,.16),y/5.,0)
   b.z=.03+rng.randf()*.03
   tube(p,fr,a,b,.030-.004*k,C("5a4a3a",BEAM),5,.026-.004*k,false)
   a=b
func flowers(fr,p,w,hue=-1.):
 var q=g.part("house_leaf")
 if low:hue=max(hue,.0)
 spot(fr,p.x,p.y)
 var hr=rng.randf()
 if hue<0.:hue=hr
 var n=max(2,int(round(w/.30)))
 for i in n:
  var x=-w*.5+w*(i+.5)/n+rng.randfn(0,.03)
  for k in (1 if low else 2):
   var nn=(B*(1. if k else .6)+X*rng.randf_range(-.7,.7)+U*.15).normalized()
   var s=rng.randf_range(.46,.62)
   card(q,fr*(p+Vector3(x,-.13-.06*k,.03+.06*k)),fr.basis*nn,(fr.basis*(U+B*.18*k)).normalized(),s,s*.95,2,Color(rng.randf_range(.66,.92),.35,hue,1.),.5)
func shrub(fr,p,s,n=6,cell=3):
 var q=g.part("house_leaf")
 spot(fr,p.x,p.z)
 var hue=rng.randf()
 for i in range(0,n*2+2,3 if low else 1):
  var a=i*2.4+rng.randf()*.8
  var f=(i+.5)/(n*2.+2.)
  var o=Vector3(cos(a)*sqrt(1.-f*f*.92),f,sin(a)*sqrt(1.-f*f*.92))
  var c=p+Vector3(o.x*s*.34,s*(.16+o.y*.50),o.z*s*.30)*rng.randf_range(.82,1.12)
  var nn=(o+Vector3(rng.randfn(0,.25),.15,rng.randfn(0,.25))).normalized()
  var up=(U+o*.5+Vector3(rng.randfn(0,.4),0,rng.randfn(0,.4))).normalized()
  up=(up-nn*up.dot(nn)).normalized()
  var w=s*rng.randf_range(.50,.74)*(1.5 if low else 1.)
  card(q,fr*(c-up*w*.5),fr.basis*nn,fr.basis*up,w,w,cell,Color(lerpf(.50,1.02,sqrt(f))*rng.randf_range(.92,1.06),.7,clampf(hue+rng.randfn(0,.08),0.,1.),1.),.45)
# палисадник вдоль фасада: кусты разного роста, местами цветы, двери обходятся
func planting(fr,x0,x1,holes,z=.35,dens=1.):
 var x=x0
 var q=g.part("house_leaf")
 while x<x1:
  spot(fr,x,.1)
  var bad=false
  for o in holes:
   if o.y<.7 and abs(x-o.x)<o.w*.5+.5:bad=true
  if not bad and rng.randf()<.88*dens:
   var k=rng.randf()
   if k<.24:
    var hue=rng.randf()
    for i in 5:
     var s=rng.randf_range(.34,.56)
     var nn=Vector3(rng.randfn(0,.6),.35,1.).normalized()
     card(q,fr*Vector3(x+rng.randfn(0,.22),-.10,z*.6+rng.randf()*.35),fr.basis*nn,U,s*1.15,s,2,Color(rng.randf_range(.62,.86),.5,hue,1.),.5)
   else:
    var s=rng.randf_range(.45,.85) if k<.8 else rng.randf_range(1.0,1.5)
    shrub(fr,Vector3(x,-.08,z+rng.randf()*.2),s,6 if s<.9 else 9)
  spot(fr,x,.2)
  x+=rng.randf_range(.38,.95)
#----------------------------------------------------------------- коробка дома
func shell(base,W,D,H,rise,keys,tones,holes,o={}):
 var n=0
 for k in ["F","R","B","L"]:
  var w=W if k in ["F","B"] else D
  var pr=[Vector2(-w*.5,H-.04),Vector2(w*.5,H-.04)]
  if k in ["R","L"]:pr=[Vector2(-w*.5,H),Vector2(0,H+rise),Vector2(w*.5,H)]
  wall(keys.get(k,keys.F),base*side(W,D,k),pr,holes.get(k,[]),tones.get(k,tones.F),o.get("y0",-2.),n*3.3)
  n+=1
 var ph=o.get("plinth",.34)
 if ph>0.:bx(g.part(o.get("plk","house_ashlar")),base,Vector3(0,(ph-2.)*.5,0),Vector3(W+.12,ph+2.,D+.12),C(o.get("plt","8c8c8c")),4)
# слуховое окно с двускатной крышей, лицом по +z базы, z плоскость окна, dep глубина до ската
func gablet(base,x,z,ybot,w,dep,h,rise,key,t,rk,o={}):
 var fr=base*Transform3D(Basis.IDENTITY,Vector3(x,0,z))
 var win=W_(0.,ybot+.10,w-.30,h-.16,{"kind":"case","lint":"none","dep":.07,"sill":true,"frame":o.get("frame",pane)})
 wall(key,fr,[Vector2(-w*.5,ybot+h),Vector2(0,ybot+h+rise),Vector2(w*.5,ybot+h)],[win],t,ybot-.5)
 for s in [-1,1]:
  var f=fr*Transform3D(Basis(U,s*PI*.5),Vector3(s*w*.5,0,-dep*.5))
  flat(g.part(key),f,Vector3(-dep*.5,ybot-.6,0),Vector3(dep*.5,ybot-.6,0),Vector3(dep*.5,ybot+h,0),Vector3(-dep*.5,ybot+h,0),t)
 roof(rk,fr*Transform3D(Basis(U,-PI*.5),Vector3(0,0,-dep*.5)),dep,w*.5,ybot+h,rise,{"eave":.16,"v0":.0,"v1":.14,"step":.2,"sag":0.,"lift":.04,"gutter":false,"fascia":false,"bargeh":.12,"barge":o.get("barge","6b4f3a"),"ridger":.085,"ridgec":o.get("ridgec","7c4635"),"rough":.4})
