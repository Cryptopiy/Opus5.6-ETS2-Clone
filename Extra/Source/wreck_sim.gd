extends RefCounted
# Расчёт аварии: чистые данные без узлов сцены, идёт в фоновом потоке с опережением показа.
# Тягач и полуприцеп: два твёрдых тела в пространстве с шаровой сцепкой, колёсами на пружинах, пластичным передком
# и бортами. Кабина качается на передних петлях, груз едет отдельными массами, оторванные детали и россыпь падают сами.
# Начало координат у барьера на уровне дороги: x вправо, y вверх, z навстречу машине (вперёд это -z). Метры, секунды, кг.
const H:=1./600.
const HB:=1./300.
const REC:=1./120.
const G0:=9.81
const FRONT:=-5.08
const HL:=5.2                 # полудлина барьера
const HT:=1.26                # высота барьера
const TEND:=13.
const HINGE:=Vector3(0,1.10,-4.72)
# раскладка кадра записи
const I_WHEEL:=40
const I_CRUSH:=140
const I_SIDE:=180
const I_BOX:=310
const I_PAL:=510
const I_RIP:=580
const I_PART:=600
const I_HEAVY:=650
const I_BITS:=730
# настил платформы: от, до, высота
const DECK:=[[-1.5,1.42,1.347],[1.42,1.72,1.16],[1.72,7.50,.952],[7.50,7.76,1.15],[7.76,11.70,1.347]]
class Body:
 var p:=Vector3.ZERO
 var b:=Basis.IDENTITY
 var v:=Vector3.ZERO
 var w:=Vector3.ZERO
 var im:=0.
 var ii:=Vector3.ZERO
 var I:=Basis.IDENTITY
 func mass(m:float,i:Vector3):
  im=1./m
  ii=Vector3(1./i.x,1./i.y,1./i.z)
 func refresh():I=Basis(b.x*ii.x,b.y*ii.y,b.z*ii.z)*b.transposed()
 func at(l:Vector3)->Vector3:return p+b*l
 func vel(q:Vector3)->Vector3:return v+w.cross(q-p)
 func push(q:Vector3,j:Vector3):
  v+=j*im
  w+=I*((q-p).cross(j))
 func soft(q:Vector3,n:Vector3)->float:
  var r:=(q-p).cross(n)
  return im+r.dot(I*r)
 func move(h:float):
  p+=v*h
  var l:=w.length()
  if l>1e-6:b=(Basis(w/l,l*h)*b).orthonormalized()
# груз, пока он держится: точечная масса на прицепе, ездит только вдоль него
class Lump:
 var m:=1.
 var c:=Vector3.ZERO       # центр в координатах прицепа (от шкворня, y от земли)
 var s:=0.                 # смещение вдоль прицепа, вперёд минус
 var v:=Vector3.ZERO
 var hold:=0.              # перегрузка обрыва креплений, м/с2
 var mu:=.35
 var gap:=0.               # свободный ход вперёд
 var wall:=0.              # усилие упора, Н
 var stiff:=0.
 var bulge:=0.
 var give:=0.              # предел пластичного хода упора
 var off:=false
# свободное тело: деталь, коробка, доска, колесо
class Bit:
 var b:=Body.new()
 var com:=Vector3.ZERO     # центр масс относительно начала узла
 var pts:=PackedVector3Array()
 var rad:=.2
 var state:=0              # 0 на месте, 1 летит, 2 лежит
 var calm:=0.
 var mu:=.55
 var hop:=.18
 var kind:=0               # 0 обычное, 1 колесо, 2 бочка
 var hx:=Vector3.ONE*.1
 var mass_:=5.
 var big:=false
 var t0:=0.
 var warp:=Vector3.ZERO
 var stand:=0.             # насколько ещё не легло плашмя
 var home:=Vector3.ZERO    # место центра на прицепе
 var row:=0
 var col:=0
 var tag:=-1               # номер предмета, детали или доски
var A:=Body.new()
var B:=Body.new()
var OA:=Vector3(0,1.02,-2.25) # центр масс тягача в узле rig
var OB:=Vector3(0,1.9,5.75)
var kind:=0
var truck:=0
var kmh:=0.
var time:=0.
var hitt:=-1.              # время первого касания
var wallc:=Vector2.ZERO
var wn:=Vector2(0,1)
var wt:=Vector2(1,0)
var solid:=true
var rails:=true
var grip:=1.
var xs:=PackedFloat32Array()
var crush:=PackedFloat32Array() # 13 сечений x 2 ряда
var rub:=PackedFloat32Array()   # потёртость передка
var side_a:=[PackedFloat32Array(),PackedFloat32Array()] # борта тягача: 16 точек по 4 (низ, верх, царапины, кабина)
var side_b:=[PackedFloat32Array(),PackedFloat32Array()] # борта прицепа: 24 точки по 4 (выпирание, отрыв, -, вмятина)
var lumps:Array[Lump]=[]
var items:=[]
var heavy:Array[Bit]=[]
var bits:Array[Bit]=[]
var loose_n:=0
var planks:=[]
var sheets:=[]
var crate_broken:=false
var parts:=[]                 # {name,pivot,keys,zone,mass,mode,ang,rate}: mode 0 на месте, 1 болтается, 3 оторвана
var wheels:=[]
var tilt:=0.
var tilt_v:=0.
var lock:=true
var jam:=0.
var hinge_dz:=0.
var ram:=0.                   # с какой скоростью контейнер пришёл в кабину
var push_back:=0.             # на сколько груз вмял заднюю стенку кабины
var push_yaw:=0.
var tank_push:=0.
var decel:=0.
var peak:=0.
var lat:=0.
var jolt:=Vector3.ZERO
var jolt_v:=Vector3.ZERO
var scrape:=0.
var glass:=0.
var glass_side:=Vector2.ZERO
var hog:=0.
var ring:=0.
var ring_ang:=.4
var ring_z:=1.4
var bend_max:=0.
var f_soft:=1.
var odd:=false
var roll_max:=0.
var contact:=Vector3.ZERO     # где сейчас скрежещет металл
var rng:=RandomNumberGenerator.new()
var frames:=[]
var events:=[]
var guard:=Mutex.new()
var quit:=false
var over:=false
var rest:=0.
var v0:=0.
var b_dec:=0.
var b_lat:=0.
var pal:=[]                   # паллеты: сдвиг вперёд, скорость, наклон вперёд, скорость, сдвиг вбок, скорость
var flare:=PackedFloat32Array()
var ripped:=[]                # прорехи: z, раскрытие, верх, сторона, цель
func setup(d:Dictionary):
 kind=d.trailer
 truck=d.truck
 kmh=d.kmh
 rng.seed=d.get("seed",7)+roundi(d.kmh/10.)*31+int(d.angle)*7+kind
 wallc=d.wall_c
 wn=Vector2(sin(d.wall_a),cos(d.wall_a))
 wt=Vector2(wn.y,-wn.x)
 grip=d.get("grip",1.)
 for i in 13:xs.append(-1.2+i*.2)
 crush.resize(26)
 rub.resize(13)
 for k in 2:
  side_a[k].resize(64)
  side_b[k].resize(96)
 flare.resize(48)
 # массы: груз отдельно от прицепа
 var load_:float=[14800.,23000.,21500.,0.][kind]
 var own:float=[7200.,6400.,5600.,8600.][kind]
 OB=Vector3(0,[1.35,1.55,.95,.95][kind],5.75)
 A.mass(8300.,Vector3(4.4,4.6,.95)*8300.)
 var tot:=own+load_*.55
 B.mass(own,Vector3(15.5,15.5,1.25)*tot)
 A.b=Basis(Vector3.UP,d.heading)
 B.b=Basis(Vector3.UP,d.trail_yaw)
 var o:Vector3=d.pos
 A.p=o+A.b*OA
 B.p=o+B.b*OB
 v0=d.speed
 A.v=-A.b.z*v0
 B.v=-B.b.z*v0
 A.refresh()
 B.refresh()
 items=d.get("items",[])
 planks=d.get("planks",[])
 match kind:
  0:add_lump(load_,Vector3(0,2.25,5.0),16.,.42,.06,1.6e5,1.1e6,.78)
  1:
   add_lump(load_*.72,Vector3(0,2.45,5.0),0.,.0,.85,1.2e6,9.e6,.16)
   add_lump(load_*.28,Vector3(0,2.2,5.0),1e6,.4,0.,1e8,1e8,.0)
  2:add_lump(load_,Vector3(0,2.55,5.2),13.,.30,1.40,9.e5,3.2e6,1.05)
  3:
   for i in items.size():
    if items[i].tag=="dunnage":continue
    add_lump(items[i].mass,items[i].pos+items[i].c,[62.,74.][i] if i<2 else 1e6,.42,99.,0.,0.,0.)
    if items[i].tag=="sheet":
     # пачки листа едут по одной, верхние дальше
     var l:=lumps[i]
     l.hold=70.+4.*items[i].layer
     l.mu=.34-.028*items[i].layer
     l.wall=9.e5
     l.stiff=0.
     sheets.append(i)
 var mb:=own
 var mz:=own*OB.z
 for l in lumps:
  mb+=l.m
  mz+=l.m*l.c.z
 var axle_b:=mz/9.43
 var pin:=mb-axle_b
 var fa:=8300.*(-OA.z)/3.65
 var ra:=8300.-fa+pin
 for k in [-1.,1.]:
  add_wheel(A,Vector3(k*1.0,0,-3.65),fa*.5,.060,0)
  add_wheel(A,Vector3(k*.93,0,0.),ra*.5,.070,1)
  for z in [8.14,9.43,10.72]:add_wheel(B,Vector3(k*1.0,0,z),axle_b/6.,.072,2)
 for q in d.get("parts",[]):
  var e:Dictionary=q.duplicate()
  # все ключи заведены заранее: показ читает словарь, пока поток в него пишет
  e.merge({"mode":0,"ang":0.,"rate":0.,"lim":0.,"side":1.,"bit":-1,"warp":Vector3.ZERO,"deep":0.})
  parts.append(e)
 for q in d.get("loose",[]):
  var t:=Bit.new()
  t.kind=2 if q.get("round",false) else 0
  shape(t,q.half,q.mass)
  t.com=q.c
  t.home=q.pos+q.c
  t.b.p=B.at(t.home-OB)
  t.row=q.row
  t.col=q.col
  t.mu=.5
  t.hop=.12 if t.kind==0 else .3
  bits.append(t)
 loose_n=bits.size()
 if kind==0:
  for i in 20:pal.append([0.,0.,0.,0.,0.,0.])
 save()
func shape(t:Bit,h:Vector3,m:float):
 t.hx=h
 t.mass_=m
 t.pts=corners(h,t.kind==2)
 t.rad=h.length()
 t.b.mass(m,box_i(m,h))
func add_lump(m:float,c:Vector3,hold:float,mu:float,gap:float,wall:float,stiff:float,give:float):
 var l:=Lump.new()
 l.m=m
 l.c=c
 l.hold=hold
 l.mu=mu
 l.gap=gap
 l.wall=wall
 l.stiff=stiff
 l.give=give
 l.v=B.v
 lumps.append(l)
func add_wheel(b:Body,c:Vector3,m:float,sag:float,kind_:int):
 wheels.append({"b":b,"c":c,"n":m*G0,"sag":sag,"kind":kind_,"hub":0.,"dz":0.,"toe":0.,"camber":0.,"flat":0.,"gone":false,"spin":v0/.513,"ang":0.,"slip":0.,"load":1.,"at":Vector3.ZERO,"oval":0.,"bit":-1})
static func box_i(m:float,h:Vector3)->Vector3:
 return Vector3(h.y*h.y+h.z*h.z,h.x*h.x+h.z*h.z,h.x*h.x+h.y*h.y)*(m/3.)+Vector3.ONE*(m*.002)
static func corners(h:Vector3,round_:=false)->PackedVector3Array:
 var o:=PackedVector3Array()
 if round_:
  for s in [-1.,1.]:
   for i in 8:o.append(Vector3(cos(i*PI*.25)*h.x,s*h.y,sin(i*PI*.25)*h.z))
  return o
 for i in 8:o.append(Vector3(h.x if i&1 else -h.x,h.y if i&2 else -h.y,h.z if i&4 else -h.z))
 return o
static func vec4(n:Vector3,w:float)->Vector4:return Vector4(n.x,n.y,n.z,w)
# ---- неподвижное окружение: нормаль и глубина w, ноль снаружи
static func halfw(y:float)->float:
 return .62 if y<.22 else (.62-(y-.22) if y<.34 else .50-.095*(y-.34))
func wall_hit(q:Vector3)->Vector4:
 if not solid or q.y>HT:return Vector4.ZERO
 var dx:=q.x-wallc.x
 var dz:=q.z-wallc.y
 var u:=dx*wt.x+dz*wt.y
 if absf(u)>HL:return Vector4.ZERO
 var w:=dx*wn.x+dz*wn.y
 var hw:=halfw(q.y)
 if absf(w)>hw:return Vector4.ZERO
 var f:=hw-absf(w)
 var top:=(HT-q.y)*1.2
 var end_:=HL-absf(u)
 if f<=top and f<=end_:
  var sg:=1. if w>0. else -1.
  if q.y>.22 and q.y<.34:return Vector4(wn.x*sg*.707,.707,wn.y*sg*.707,f*.707)
  return Vector4(wn.x*sg,0,wn.y*sg,f)
 if top<=end_:return Vector4(0,1,0,HT-q.y)
 var se:=1. if u>0. else -1.
 return Vector4(wt.x*se,0,wt.y*se,end_)
func rail_hit(q:Vector3)->Vector4:
 if not rails:return Vector4.ZERO
 var ax:=absf(q.x)
 if q.x>5.70 and q.y<2.6 and q.z>-12.8 and q.z<38.4:return Vector4(-1,0,0,q.x-5.70)
 if q.y>.9 or ax<4.70 or ax>5.30:return Vector4.ZERO
 var hw:=.30 if q.y<.075 else (.30-.686*(q.y-.075) if q.y<.33 else .125-.088*(q.y-.33))
 var w:=ax-5.
 if absf(w)>hw:return Vector4.ZERO
 var f:=hw+w
 var sx:=-signf(q.x)
 # перелететь отбойник можно только поверху, изнутри он всегда выталкивает на дорогу
 if .9-q.y<f*.7:return Vector4(0,1,0,.9-q.y)
 if q.y>.075 and q.y<.33:return Vector4(sx*.824,.566,0,f*.824)
 return Vector4(sx,0,0,f)
# толчок в точке: возвращает импульс и копит скрежет
func hit(body:Body,q:Vector3,n:Vector3,pen:float,fmax:float,mu:float,e:=0.)->float:
 var vq:=body.vel(q)
 var vn:=vq.dot(n)
 var want:=-vn*(1.+e)+minf(pen*10.,1.2)
 if want<=0.:return 0.
 var j:=minf(want/body.soft(q,n),fmax*H)
 body.push(q,n*j)
 var t:=vq-n*vn
 var s:=t.length()
 if s>.02:
  t/=s
  body.push(q,t*-minf(mu*j,s*.5/body.soft(q,t)))
 if s+absf(vn)>1.2 and j>60.:
  scrape=maxf(scrape,s+absf(vn))
  contact=q
 return j
func pair(a:Body,b:Body,q:Vector3,n:Vector3,pen:float,fmax:float)->float:
 var want:=-(a.vel(q)-b.vel(q)).dot(n)+minf(pen*8.,.8)
 if want<=0.:return 0.
 var j:=minf(want/(a.soft(q,n)+b.soft(q,n)),fmax*H)
 a.push(q,n*j)
 b.push(q,n*-j)
 return j
# ---- один малый шаг
func sub():
 time+=H
 var va:=A.v
 var fwd:=-A.b.z
 A.v.y-=G0*H
 B.v.y-=G0*H
 for l in lumps:
  if not l.off:l.v.y-=G0*H
 A.refresh()
 B.refresh()
 nose()
 # борта касаются редко и скользят, им хватает половины шагов
 odd=not odd
 if odd:skins()
 cab_box()
 roll()
 for i in 2:
  hitch(.2 if i==0 else 0.)
  for l in lumps:
   if not l.off:carry(l)
 hitch(0.)
 for l in lumps:
  if not l.off:slide(l)
 couple()
 lay(A)
 lay(B)
 droop()
 A.move(H)
 B.move(H)
 A.w*=1.-H*.25
 B.w*=1.-H*.25
 var acc:=(A.v-va)/H
 acc.y+=G0
 decel=lerpf(decel,-acc.dot(fwd),minf(1.,H*85.))
 lat=lerpf(lat,acc.dot(A.b.x),minf(1.,H*85.))
 peak=maxf(peak,decel/G0)
 cab()
 jolt_v+=(-jolt*240.-jolt_v*16.+Vector3(-lat*.6,-absf(decel)*.10,-decel*.60).limit_length(140.))*H
 jolt+=jolt_v*H
 jolt=jolt.clamp(Vector3(-.24,-.16,-.36),Vector3(.24,.10,.16))
func touched(q:Vector3):
 if hitt>=0.:return
 hitt=time
 glass=.02
 note("hit",q)
func nose():
 # передок о барьер: 13 сечений в два ряда, каждое сминается со своим пределом текучести
 var c0:=A.at(Vector3(0,.7,FRONT)-OA)
 if (c0.x-wallc.x)*wn.x+(c0.z-wallc.y)*wn.y>4.5:return
 for r in 2:
  var y:float=[.50,.98][r]
  for i in 13:
   var k:=i+r*13
   var c:=crush[k]
   var q:=A.at(Vector3(xs[i],y,FRONT+c)-OA)
   var h:=wall_hit(q)
   if h.w<=0.:continue
   touched(q)
   var n:=Vector3(h.x,h.y,h.z)
   var side:=n.dot(A.b.z)
   # бампер, рама, двигатель: предел растёт с глубиной
   var f:=(1.9e6+2.3e6*pow(c,1.15)+maxf(0.,c-1.15)*6.5e6)/26.
   if c>2.05:f=9.e5
   if side<.30:f=1.1e5+7.e5*c
   var vq:=A.vel(q)
   var vn:=vq.dot(n)
   # смятый металл чуть отдаёт назад
   var back:=.20+minf(.8,c*.45)
   var j:=0.
   if vn<back:
    j=minf((back-vn)/A.soft(q,n),f*H)
    A.push(q,n*j)
   var t:=vq-n*vn
   var s:=t.length()
   if s>.05:A.push(q,t/s*-minf(j*.42,s*.35/A.soft(q,t/s)))
   if s>1.:
    scrape=maxf(scrape,s)
    contact=q
   if side<.30 and vn<-.4 and (i<2 or i>10):
    # скользящий удар срывает угол бампера с фарой
    crush[k]=minf(.40,c+h.w*.8)
    var in_:=k+(1 if i<2 else -1)
    crush[in_]=maxf(crush[in_],crush[k]*.62-.02)
    crush[in_*2-k]=maxf(crush[in_*2-k],crush[k]*.30-.02)
    rub[i]=1.
   if side>=.30 and vn<0.:
    var add:=h.w/maxf(.35,side)
    crush[k]=minf(2.30,c+add)
    rub[i]=minf(1.,rub[i]+add*3.)
    for e in [-1,1]:
     if i+e>=0 and i+e<13:crush[k+e]=maxf(crush[k+e],crush[k]*.90-.05)
    var o:=k+(13 if r==0 else -13)
    crush[o]=maxf(crush[o],crush[k]*(.86 if r==0 else .80)-.03)
func skins():
 # борта тягача и прицепа о барьер, отбойники, стену и землю
 for s in 2:
  var k:=s*2.-1.
  for i in 7:
   var z:float=[-4.45,-3.65,-2.8,-1.9,-.9,.2,.9][i]
   var cell:=clampi(roundi((z+5.)*2.5),0,15)*4
   for r in 3:
    if r==2 and i>2:continue
    var zz:=z
    if i==0 and r<2:zz=maxf(z,FRONT+.25+crush[s*12+13*r])
    var dent:float=side_a[s][cell+[0,1,3][r]]
    touch(A,A.at(Vector3(k*(1.24-dent),[.42,1.02,3.3][r],zz)-OA),s,cell,r,true)
  var top:float=[3.98,3.4,4.08,1.55][kind]
  var wide:float=.80 if kind==1 else 1.25
  for i in 9:
   var z:float=[-1.42,.2,2.,3.8,5.6,7.4,9.2,10.6,11.65][i]
   var cell:=clampi(roundi((z+1.5)/.58),0,23)*4
   for r in 3:
    if r==2 and i%2 or r==0 and i<2:continue
    var x:float=1.25 if r==0 else (1.25-side_b[s][cell+3] if r==1 else wide)
    touch(B,B.at(Vector3(k*x,[.50,1.22,top][r],z)-OB),s,cell,r,false)
func touch(body:Body,q:Vector3,s:int,cell:int,r:int,own:bool):
 # далеко от барьера, отбойников и земли проверять нечего
 if q.y>=0. and absf(q.x)<4.69 and (not solid or absf((q.x-wallc.x)*wn.x+(q.z-wallc.y)*wn.y)>.63):return
 var h:=wall_hit(q)
 if h.w<=0.:h=rail_hit(q)
 if h.w<=0.:
  if q.y>=0.:return
  h=Vector4(0,1,0,-q.y)
 var arr:PackedFloat32Array=side_a[s] if own else side_b[s]
 var n:=Vector3(h.x,h.y,h.z)
 var slot:int=[0,1,3][r] if own else 3
 var dent:=arr[cell+slot] if r<2 or own else .5
 var facing:=absf(n.dot(body.b.x))
 if own and cell<16 and r<2:f_soft=.45
 else:f_soft=1.
 var f:=(1.5e5+1.5e6*dent)*f_soft if r<2 else 1.6e5+1.2e6*dent
 f*=2.
 var j:=hit(body,q,n,h.w,f*(1. if facing>.4 else 3.),.38 if n.y<.5 else .55,.05)
 if n.y<.5:touched(q)
 if facing<.4 or n.y>.7 and r<2:return
 if j>=f*H*.98 and (own or r<2):
  arr[cell+slot]=minf(.42 if r<2 else .30,dent+h.w*.6)
  for e in [-4,4]:
   var o:int=cell+e+slot
   if o>=0 and o<arr.size():arr[o]=maxf(arr[o],arr[cell+slot]*.70-.015)
 if own:
  arr[cell+2]=minf(1.,arr[cell+2]+.02+dent*.1)
  if cell>0:arr[cell-2]=maxf(arr[cell-2],arr[cell+2]*.8)
  if cell<60:arr[cell+6]=maxf(arr[cell+6],arr[cell+2]*.8)
  side_a[s]=arr
 else:side_b[s]=arr
func cab_box():
 # складывание: задние углы кабины и передние углы прицепа друг об друга
 if absf(A.b.x.dot(B.b.z))<.30 and push_back<=0.:return
 var top:float=[3.98,3.4,4.08,1.58][kind]
 var front:float=[-1.50,-1.05,-.92+lumps[0].s,-1.56][kind]
 for s in 2:
  var k:=s*2.-1.
  for y in [1.35,2.9]:
   if y>top:continue
   var q:=A.at(Vector3(k*1.24,y,-2.37)-OA)
   var l:=B.b.transposed()*(q-B.p)+OB
   if absf(l.x)<1.26 and l.z>front and l.z<4.:
    var df:=l.z-front
    var ds:=1.26-absf(l.x)
    var pen:=minf(df,ds)
    var j:=pair(A,B,q,-B.b.z if df<ds else B.b.x*signf(l.x),pen,6.e5+3.e6*pen)
    if j>200.:
     var o:=0 if l.x<0. else 1
     var c:=clampi(roundi((l.z+1.5)/.58),0,22)*4
     side_b[o][c+3]=minf(.38,maxf(side_b[o][c+3],pen*.8))
     side_b[o][c+7]=maxf(side_b[o][c+7],pen*.5)
     scrape=maxf(scrape,2.)
   var q2:=B.at(Vector3(k*1.24,y,front+.02)-OB)
   var m:=A.b.transposed()*(q2-A.p)+OA
   if absf(m.x)<1.25 and m.y>1.1 and m.y<3.8 and m.z<-2.37 and m.z>-4.6:
    var pen:=-2.37-m.z
    var give:=push_back+push_yaw*m.x
    if pen>give:
     pair(B,A,q2,A.b.z,pen-give,2.5e5+8.e5*push_back)
     push_back=minf(.55 if kind==2 else .7,push_back+(pen-give)*.25)
     push_yaw=clampf(push_yaw+signf(m.x)*(pen-give)*.2,-.45,.45)
func hitch(bias:float):
 var la:=Vector3(0,1.16,0)
 var qa:=A.at(la-OA)
 var qb:=B.at(la-OB)
 var ra:=qa-A.p
 var rb:=qb-B.p
 var K:=Basis()
 for i in 3:
  var e:=Vector3.ZERO
  e[i]=1.
  K[i]=e*(A.im+B.im)+(A.I*ra.cross(e)).cross(ra)+(B.I*rb.cross(e)).cross(rb)
 var j:=K.inverse()*(A.vel(qa)-B.vel(qb)+(qa-qb)*(bias/H))
 A.push(qa,-j)
 B.push(qb,j)
func lay(b:Body):
 # машина ложится на бок и дальше не катится: борт широкий, угол кабины и колёса держат
 var up:=b.b.y.y
 if up>-.03:return
 var z:=b.b.z
 var turn:=(b.b.y.cross(Vector3.UP)).dot(z)
 var spin:=b.w.dot(z)
 # turn>0: чтобы встать, надо крутить в плюс
 var sg:=1. if turn>=0. else -1.
 if spin*sg<0.:b.w-=z*(spin*minf(1.,H*22.))
 b.w+=z*(sg*(-.03-up)*16.*H)
func droop():
 # на боку ось седла горизонтальна, и складывание задирало бы тягач носом в небо: вес кладёт его вдоль прицепа
 if A.b.y.y>.55:return
 var f:=-A.b.z
 var over:=absf(f.y)-.16
 if over<=0.:return
 var to:=-B.b.z
 to.y=0.
 if to.length_squared()<.05:return
 var ax:=f.cross(to.normalized())
 if ax.length_squared()<1e-4:return
 ax=ax.normalized()
 var w:=A.w.dot(ax)
 if w<1.6:A.w+=ax*(over*30.*H)
 if w<0.:A.w-=ax*(w*minf(1.,H*12.))
func couple():
 # седло передаёт крен через податливую раму, продольный угол ограничен упорами
 var ax:=B.b.z
 var ph:=atan2(-A.b.y.dot(B.b.x),A.b.y.dot(B.b.y))
 var rel:=(A.w-B.w).dot(ax)
 var t:=clampf(-(ph*4.2e5+rel*3.6e4),-2.6e5,2.6e5)*maxf(0.,A.b.z.dot(ax))*H
 A.w+=A.I*(ax*t)
 B.w-=B.I*(ax*t)
 # складываться дальше прямого угла не даёт кабина, упёршаяся в борт
 var fold:=atan2(A.b.z.cross(B.b.z).y,A.b.z.dot(B.b.z))
 if absf(fold)>1.62:
  var rw:=(A.w-B.w).y
  var ft:=(fold-signf(fold)*1.62)*4.e6-rw*2.5e5
  ft=clampf(ft,-3.e6,3.e6)*H
  A.w+=A.I*Vector3(0,ft,0)
  B.w-=B.I*Vector3(0,ft,0)
 var px:=A.b.x
 # угол вокруг поперечной оси тягача: плюс это нос вверх
 var pt:=atan2(-A.b.z.dot(B.b.y),maxf(.2,A.b.y.dot(B.b.y)))
 if absf(pt)>.17:
  var rr:=(A.w-B.w).dot(px)
  var t2:=clampf(-(pt-signf(pt)*.17)*3.e6-rr*8.e4,-1.2e6,1.2e6)*H
  A.w+=A.I*(px*t2)
  B.w-=B.I*(px*t2)
func carry(l:Lump):
 var q:=B.at(l.c+Vector3(0,0,l.s)-OB)
 for i in 2:
  var ax:Vector3=B.b.x if i==0 else B.b.y
  var j:=(l.v-B.vel(q)).dot(ax)/(1./l.m+B.soft(q,ax))
  l.v-=ax*(j/l.m)
  B.push(q,ax*j)
func slide(l:Lump):
 var ax:=B.b.z
 var q:=B.at(l.c+Vector3(0,0,l.s)-OB)
 var rel:=(l.v-B.vel(q)).dot(ax)
 var k:=1./l.m+B.soft(q,ax)
 var j:=0.
 if kind==1 and l.hold<1.:
  # жидкость: стенки её почти не держат, уклон зеркала возвращает назад
  j=clampf(l.s*l.m*3.+rel*l.m*.5,-6.e4,6.e4)*H
 else:
  var need:=rel/k
  var lim:=l.m*(G0*l.mu+l.hold)*H
  if l.hold>0. and l.hold<1e5 and absf(B.b.x.y)>.62:l.hold=0.
  if absf(need)>lim and l.hold>0.:
   l.hold=maxf(0.,l.hold-H*650.)
   if l.hold<=0.:note("loose",q,lumps.find(l))
  j=clampf(need,-lim,lim)
 l.v-=ax*(j/l.m)
 B.push(q,ax*j)
 rel=(l.v-B.vel(q)).dot(ax)
 l.s+=rel*H
 var edge:=-l.gap-l.bulge
 if l.s<edge:
  var f:=l.wall+l.stiff*l.bulge
  if l.bulge>=l.give:f=4.e7
  if rel<.05:
   if rel<-1.5 and l.bulge<.01:note("slam",q,lumps.find(l))
   var j2:=maxf((rel-.05)/k,-f*H)
   l.v-=ax*(j2/l.m)
   if kind==2:
    ram=maxf(ram,-rel)
    # контейнер давит в кабину, а не в прицеп
    # усилие приходит на пол кабины и раму, верх кабины лишь опрокидывается вперёд
    A.push(A.at(Vector3(0,1.2,-2.4)-OA),ax*j2)
    push_back=maxf(push_back,minf(.55,l.bulge*.6))
   else:B.push(q,ax*j2)
   l.bulge=minf(l.give,l.bulge+edge-l.s)
  l.s=maxf(l.s,-l.gap-l.give)
 l.s=minf(l.s,.12)
func roll():
 for w in wheels:
  if w.gone:continue
  var b:Body=w.b
  var q:=b.at(w.c+Vector3(0,0,w.dz)-(OA if b==A else OB))
  w.at=q
  var pen:float=-q.y-w.flat*.095
  var sag:float=w.sag
  w.hub=clampf(pen,-.115,.10)
  if pen<-sag*1.55 or b.b.y.y<.25:
   w.load=0.
   w.slip=0.
   continue
  var vq:=b.vel(q)
  var F:float=w.n*(1.+pen/sag)-vq.y*.434*w.n/sqrt(sag*G0)
  if pen>.085:F+=(pen-.085)*w.n/sag*7.
  F=clampf(F,0.,w.n*7.)
  w.load=F/w.n
  b.push(q,Vector3(0,F*H,0))
  var f:=(-b.b.z).rotated(b.b.y,-w.toe) if w.kind==0 else -b.b.z
  f.y=0.
  f=f.normalized()
  var r:=Vector3(-f.z,0,f.x)
  var vl:=vq.dot(f)
  var vs:=vq.dot(r)
  var mu:float=(.72 if w.kind<2 else .66)*grip
  var hold:float=[.62,.50,.55][w.kind] if hitt>=0. else 0.
  if w.kind==0 and w.flat>.5:hold=.9
  var share:=.42/b.soft(q,r)
  b.push(q,(r*clampf(-vs*share,-mu*F*H,mu*F*H)+f*clampf(-vl*share,-mu*hold*F*H,mu*hold*F*H)).limit_length(mu*F*H))
  # обороты: заторможено почти до юза, смятая арка колесо зажимает
  var want:=vl/.513*(1. if hitt<0. else .25)
  if w.kind==0 and w.dz>.15 or w.flat>.8:want=0.
  w.spin=move_toward(w.spin,want,H*260.)
  w.ang=fposmod(w.ang+w.spin*H,TAU)
  w.slip=absf(vs)+absf(vl-w.spin*.513) if hitt>=0. else 0.
func cab():
 # кабина на передних петлях: замки держат до перегрузки, потом она клюёт вперёд
 var c:=0.
 for i in 13:c+=crush[13+i]
 c/=13.
 hinge_dz=c*.92
 var h:=1.10
 var l:=1.12
 var up:=h*cos(tilt)+l*sin(tilt)
 var back:=l*cos(tilt)-h*sin(tilt)
 var acc:=(decel*up-G0*A.b.y.y*back)/(h*h+l*l+.75)
 # контейнер упёрся в заднюю стенку: чем быстрее он пришёл, тем дальше опрокидывает кабину
 if kind==2 and lumps[0].s<-1.35 and tilt<clampf((ram-6.5)*.040,0.,.70):acc+=minf(30.,6.+lumps[0].v.distance_to(A.v)*9.)
 if lock:
  acc-=tilt*1100.+tilt_v*30.
  if tilt>.036 and decel>140.:
   lock=false
   note("cab",A.at(HINGE-OA))
 else:
  # петли, торсион, рулевой вал и смятый пол сопротивляются тем сильнее, чем дальше ушла кабина
  if tilt_v>0.:acc-=tilt_v*3.+(13.+tilt*44.)*minf(1.,tilt_v*4.)
  else:acc-=tilt_v*5.
 tilt_v+=acc*H
 tilt+=tilt_v*H
 # дальше кабину держит кромка барьера; с контейнером за спиной она стоит круче
 var most:=.72 if kind==2 else .82
 if tilt>most:
  tilt=most
  tilt_v=-tilt_v*.22 if tilt_v>.25 else 0.
 # смятые крепления не дают кабине лечь обратно до конца
 if not lock:jam=maxf(jam,tilt*lerpf(.45,.86,smoothstep(.1,.5,tilt)))
 if tilt<jam:
  tilt=jam
  tilt_v=-tilt_v*.18 if tilt_v<-.3 else 0.
static func head_tf(a:float,dz:float,sink_:float)->Transform3D:
 # кабина повёрнута вокруг петли, сдвинутой назад
 var o:=HINGE+Vector3(0,0,dz)
 return Transform3D(Basis(Vector3.RIGHT,-a),o-Vector3(0,sink_,0))*Transform3D(Basis.IDENTITY,-o)
func rig_tf()->Transform3D:return Transform3D(A.b,A.p-A.b*OA)
func box_tf()->Transform3D:return Transform3D(B.b,B.p-B.b*OB)
func sink()->float:return clampf((crush[6]+crush[19])*.5-.5,0.,1.)*.10
# ---- события с деталями, раз в кадр записи
static func cut(c:PackedFloat32Array,x:float,r:int)->float:
 var u:=clampf((x+1.2)*5.,0.,11.999)
 var i:=int(u)
 return lerpf(c[i+13*r],c[i+1+13*r],u-i)
static func deep(c:PackedFloat32Array,x:float)->float:return maxf(cut(c,x,0),cut(c,x,1))
func worst(x:float)->float:return deep(crush,x)
# гладкая часть смятия из dent.gdshaderinc: где окажется точка кабины
static func squash(cr:PackedFloat32Array,p:Vector3)->Vector3:
 var cl:=lerpf(cut(cr,p.x,0),cut(cr,p.x,1),clampf((p.y-.45)/.55,0.,1.))
 var ct:=maxf(0.,cl*.58-.10)
 var c:=lerpf(cl,ct,clampf((p.y-1.24)/.88,0.,1.))
 c=lerpf(c,ct*.45,clampf((p.y-2.12)/1.18,0.,1.))
 c=lerpf(c,ct*.16,clampf((p.y-3.30)/.80,0.,1.))
 if c<.004:return p
 var q:=1.-clampf((p.z+5.07-.055*maxf(0.,p.y-1.7))/(.55+1.45*c),0.,1.)
 p.z+=c*pow(q,1.35)
 p.y-=c*.12*clampf((p.y-1.3)/2.,0.,1.)*q
 return p
# распахнувшаяся деталь: место узла с началом в pivot, d сдвиг опоры из-за смятия
static func swing(name:String,pivot:Vector3,ang:float,side:float,cr:PackedFloat32Array)->Transform3D:
 var k:=signf(pivot.x)
 var m:=Vector3(-side*.80,0,0) if name=="bumper" else Vector3.ZERO
 var l:=squash(cr,pivot+m)-pivot
 var r:=Basis.IDENTITY
 match name:
  "bumper":r=Basis(Vector3.BACK,-side*ang)
  "hood":r=Basis(Vector3.RIGHT,ang)
  "door","doorR","mirrorL","mirrorR":r=Basis(Vector3.UP,k*ang)
 return Transform3D(r,pivot+l-r*l)
func note(what:String,q:Vector3,id:=0):
 guard.lock()
 events.append([time,what,q,id])
 guard.unlock()
func free_part(e:Dictionary,kick:Vector3,spin:float,warp:Vector3):
 # деталь отрывается в том виде, в каком смята, и получает собственный изгиб warp
 var t:=Bit.new()
 var tf:=box_tf() if e.zone==3 else rig_tf()
 if e.zone==1:tf=tf*head_tf(tilt,hinge_dz,sink())
 var node:=tf*(swing(e.name,e.pivot,e.ang,e.side,crush) if e.mode==1 else Transform3D(Basis.IDENTITY,e.pivot))
 # оторванная деталь смята не сильнее .75 м, иначе от неё остаётся лента; центр при этом не прыгает
 var full:=worst(clampf(e.pivot.x,-1.2,1.2))
 var cap:=minf(1.,.75/maxf(.01,full))
 e.deep=full*cap
 var cr:=crush.duplicate()
 if cap<1.:
  for i in 26:cr[i]*=cap
  if e.zone<3:
   var mid:=Vector3.ZERO
   for k in e.keys:mid+=k/e.keys.size()
   node=node*Transform3D(Basis.IDENTITY,squash(crush,e.pivot+mid)-squash(cr,e.pivot+mid))
 var lo:=Vector3.ONE*99.
 var hi:=-lo
 var pts:=PackedVector3Array()
 for k in e.keys:
  var q:Vector3=k+e.pivot
  if e.zone<3:q=squash(cr,q)
  q-=e.pivot
  q.z+=warp.x*k.x*k.x
  q.y+=warp.y*k.x*k.z
  pts.append(q)
  lo=lo.min(q)
  hi=hi.max(q)
 var c:=(lo+hi)*.5
 var few:=PackedVector3Array()
 var gap:=((hi-lo)*.5).max(Vector3.ONE*.04)
 for q in pts:
  var ok:=true
  for g in few:
   if ((g-q+c)/gap).length_squared()<.12:ok=false
  if ok:few.append(q-c)
 pts=few
 shape(t,((hi-lo)*.5).max(Vector3.ONE*.03),e.mass)
 t.pts=pts
 t.com=c
 t.b.b=node.basis.orthonormalized()
 t.b.p=node*c
 var body:=B if e.zone==3 else A
 t.b.v=body.vel(t.b.p)+body.b*kick
 t.b.w=body.w+Vector3(rng.randf_range(-1.,1.),rng.randf_range(-1.,1.),rng.randf_range(-1.,1.))*spin
 t.warp=warp
 t.state=1
 t.t0=time
 t.mu=.45
 t.hop=.16
 t.tag=parts.find(e)
 e.bit=bits.size()
 e.mode=3
 e.warp=warp
 bits.append(t)
 note("part",t.b.p,t.tag)
func hinge(e:Dictionary,k:float):
 # распахнувшаяся деталь: затухающее качание к углу lim
 e.rate+=(-(e.ang-e.lim)*k-e.rate*2.4)*REC
 e.ang+=e.rate*REC
func tear():
 var mean:=0.
 for i in 13:mean+=maxf(crush[i],crush[i+13])/13.
 var c2:=[worst(-1.),worst(1.)]
 var big:=maxf(c2[0],c2[1])
 if mean>.10 or big>.45:glass=move_toward(glass,clampf(.08+mean*1.25+big*.32,0.,1.),REC*9.)
 var scars:=[0.,0.]
 for s in 2:
  for i in 5:scars[s]=maxf(scars[s],maxf(side_a[s][i*4+1],side_a[s][i*4+3]))
  if c2[s]>.62 or scars[s]>.15:glass_side[s]=move_toward(glass_side[s],1.,REC*7.)
 for e in parts:
  if e.mode==3:continue
  var x:float=e.pivot.x
  var k:=signf(x)
  var c:=worst(clampf(x,-1.2,1.2))
  var scar:float=scars[0 if k<0. else 1]
  var out_:=Vector3(k*rng.randf_range(.6,2.4),rng.randf_range(1.,3.2),rng.randf_range(-1.6,1.8))
  match e.name:
   "bumper":
    if e.mode==0 and big>.24:
     # сначала рвётся крепление на стороне удара
     e.mode=1
     e.side=1. if c2[1]>c2[0] else -1.
     if absf(c2[1]-c2[0])<.06:e.side=1. if rng.randf()<.5 else -1.
     e.lim=.17
     e.rate=2.2
    if e.mode==1:
     hinge(e,60.)
     if mean>.86 or big>1.15:free_part(e,Vector3(rng.randf_range(-1.2,1.2),1.2,rng.randf_range(-.6,.8)),2.2,Vector3(rng.randf_range(-.10,.16),rng.randf_range(-.12,.12),.035))
   "lampL","lampR":
    if c>.20 or scar>.24:free_part(e,out_*Vector3(.8,.9,1.),7.,Vector3(0,0,.012))
   "grille":
    if mean>.52:free_part(e,Vector3(rng.randf_range(-1.4,1.4),rng.randf_range(2.2,3.6),-.8),4.,Vector3(rng.randf_range(-.18,.26),.10,.030))
   "hood":
    if e.mode==0 and mean>.30:
     e.mode=1
     e.lim=.35+.5*clampf(mean,0.,1.)
     e.rate=6.
    if e.mode==1:
     hinge(e,42.)
     if mean>1.02:free_part(e,Vector3(rng.randf_range(-1.,1.),4.2,-1.4),3.4,Vector3(.16,rng.randf_range(-.18,.18),.045))
   "cornerL","cornerR":
    if c>.56 or scar>.26:free_part(e,out_,5.,Vector3(.2,0,.025))
   "mirrorL","mirrorR":
    if e.mode==0 and (c>.34 or decel>190. or scar>.12):
     e.mode=1
     e.lim=1.15+.3*rng.randf()
     e.rate=9.
    if e.mode==1:
     hinge(e,30.)
     if c>1.0 or scar>.3:free_part(e,Vector3(k*1.8,rng.randf_range(1.,2.6),-1.5),6.,Vector3.ZERO)
   "door","doorR":
    if e.mode==0 and (c>.80 or scar>.30):
     e.mode=1
     e.lim=.55+.45*rng.randf()+.25*float(c>1.2)
     e.rate=5.5
    if e.mode==1:
     hinge(e,9.)
     if c>1.62 and time-hitt>.12:free_part(e,Vector3(k*2.6,1.6,.4),2.2,Vector3(.10,.05,.03))
   _:
    if e.zone==3 and decel>float(e.get("g",150.)) and rng.randf()<.30:free_part(e,Vector3(k*1.6,rng.randf_range(.8,2.),-2.5),1.2,Vector3(rng.randf_range(-.02,.02),0,0))
 for w in wheels:
  if w.kind!=0 or w.gone:continue
  var s:=0 if w.c.x<0. else 1
  var k:=s*2.-1.
  var c:float=c2[s]
  var scar:float=side_a[s][12]
  w.dz=maxf(w.dz,minf(.98,maxf(0.,c-.74)*.98))
  var tw:=clampf(maxf((c-.45)*.75,scar*1.2),0.,.75)
  w.toe=lerpf(w.toe,-k*tw*(1. if c>scar*2. else -.6),.4)
  w.camber=lerpf(w.camber,k*clampf((c-.6)*.35+scar*.4,0.,.42),.4)
  w.oval=clampf((c-.7)*.10,0.,.075)
  if c>.52 or scar>.16:
   if w.flat==0.:note("tyre",w.at)
   w.flat=move_toward(w.flat,1.,REC*5.)
  if c>1.52 and (c2[1-s]<c-.35 or c>1.95) and time-hitt>.10:
   w.gone=true
   note("wheel",w.at,s)
   var t:=Bit.new()
   t.kind=1
   shape(t,Vector3(.17,.50,.50),145.)
   t.b.mass(145.,Vector3(.16,.09,.09)*145.)
   t.b.b=A.b*Basis(Vector3.UP,PI if k<0. else 0.)
   t.b.p=w.at+A.b*Vector3(k*.15,.52,0)
   t.b.v=A.vel(t.b.p)+A.b*Vector3(k*2.6,1.4,2.2)
   t.b.w=A.b*Vector3(rng.randf_range(4.,8.),rng.randf_range(-1.,1.),k*-1.)
   t.state=1
   t.t0=time
   t.mu=.6
   t.hop=.35
   w.bit=bits.size()
   bits.append(t)
# ---- груз: подробности для показа и развал
func cargo_step():
 var h:=REC
 if kind==0:
  curtain(h)
 if kind==1:
  tank_push=maxf(tank_push,lumps[0].bulge*1.9)
  if hitt>=0.:ring=maxf(ring,(clampf((peak-15.)*.0045,0.,.13)+(.03 if bend_max>.7 else 0.))*clampf((time-hitt)*9.,0.,1.))
 if hitt>=0. and time-hitt>.05:hog=move_toward(hog,clampf((peak-14.)*.0035,0.,.13),h*.9)
func curtain(h:float):
 var l:=lumps[0]
 for i in 20:
  var e:Array=pal[i]
  var r:=i/2
  var target:=maxf(-.05-l.bulge*.60,minf(0.,l.s*(1.-.055*r)))-.012*r*minf(1.,absf(l.s)*4.)
  e[1]+=((target-e[0])*160.-e[1]*20.)*h
  e[0]+=e[1]*h
  # наклон стопки: качнулась вперёд, вернулась, часть осталась
  e[3]+=(-(e[2]-l.bulge*.14)*70.-e[3]*7.+clampf(b_dec,-40.,160.)*.62)*h
  e[2]=clampf(e[2]+e[3]*h,-.08,.05+l.bulge*.17)
  e[5]+=(-e[4]*42.-e[5]*6.+clampf(-b_lat-B.b.x.y*G0*2.2,-90.,90.)*.75)*h
  e[4]=clampf(e[4]+e[5]*h,-.34,.34)
 # шторы: стопки давят изнутри, пряжки не держат
 for k in 2:
  var sg:=k*2.-1.
  for j in range(1,22):
   var z:=-1.5+j*.58
   var u:=clampf((z+.80)/1.22,0.,8.999)
   var r:=int(u)
   var a:Array=pal[r*2+k]
   var b:Array=pal[r*2+2+k]
   var lean:=absf(lerpf(a[2],b[2],u-r))
   var press:=maxf(0.,lerpf(a[4],b[4],u-r)*sg)*.95+lean*1.25*exp(-pow((z-.3)/2.6,2.))
   side_b[k][j*4]=maxf(side_b[k][j*4],clampf(press,0.,.42))
   var fl:=flare[j+k*24]
   if press>.115 and fl==0.:
    fl=.02
    if ripped.size()<4 and (ripped.is_empty() or rng.randf()<.35):
     ripped.append([z+rng.randf_range(-.2,.2),0.,rng.randf_range(2.3,3.5),sg,rng.randf_range(.16,.42)])
     note("rip",B.at(Vector3(sg*1.24,2.2,z)-OB),j)
   if fl>0.:fl=move_toward(fl,maxf(fl*.8,clampf(press*2.3+.16,0.,.66)),h*(3.2 if fl<.3 else 1.2))
   # соседние крюки тянут край плавно
   var m:=maxf(flare[j-1+k*24],flare[j+1+k*24])
   if m>.12 and fl<m*.55:fl=move_toward(fl,m*.60,h*1.5)
   flare[j+k*24]=fl
   side_b[k][j*4+1]=fl
 for q in ripped:q[1]=move_toward(q[1],q[4],h*1.6)
 # россыпь уходит в открывшийся борт
 for i in loose_n:
  var t:=bits[i]
  if t.state!=0:continue
  var e:Array=pal[t.row*2+t.col]
  var lift:=t.home.y-1.29
  t.b.p=B.at(t.home+Vector3(e[4]*(.35+.65*lift/2.2),-absf(e[2])*lift*.12,e[0]-e[2]*lift)-OB)
  t.b.b=B.b*Basis(Vector3.RIGHT,-e[2])*Basis(Vector3.BACK,-e[4]*.35)
  t.b.v=B.vel(t.b.p)
  t.b.w=B.w
  var j:=clampi(int((t.home.z+e[0]+1.5)/.58),0,22)
  var open:=maxf(flare[j+t.col*24],flare[j+1+t.col*24])
  if open>.24 and time-hitt>.10+.05*(i%7) or absf(B.b.x.y)>.55:
   t.state=1
   t.t0=time
   var sg:=t.col*2.-1.
   t.b.v+=B.b*Vector3(sg*rng.randf_range(1.0,2.6),rng.randf_range(.1,.9),rng.randf_range(-1.6,.4))
   t.b.w=B.b*Vector3(rng.randf_range(-2.,2.),rng.randf_range(-1.,1.),-sg*rng.randf_range(1.,4.))
# ---- тяжёлые предметы платформы после обрыва ремней
func unlash():
 for i in lumps.size():
  var l:=lumps[i]
  if l.off or l.hold>0. or i>1:continue
  l.off=true
  var t:=Bit.new()
  t.big=true
  shape(t,items[i].half,l.m)
  for s in [-1.,1.]:
   t.pts.append(Vector3(s*t.hx.x,-t.hx.y,0))
   t.pts.append(Vector3(0,-t.hx.y,s*t.hx.z))
  t.b.b=B.b
  t.b.p=B.at(l.c+Vector3(0,0,l.s)-OB)
  t.b.v=l.v
  t.b.w=B.w
  t.com=items[i].c
  t.state=1
  t.t0=time
  t.mu=.42
  t.tag=i
  heavy.append(t)
func stop_sheets():
 # пачки листа упираются в ящик, а расколов его, в редуктор или уступ гузнека
 var z:=1.75
 var box:Bit=null
 for t in heavy:
  if t.tag!=1:continue
  var l:=B.b.transposed()*(t.b.p-B.p)+OB
  if l.y<2.3 and absf(l.x)<1.6:
   z=maxf(z,l.z+t.hx.z)
   box=t
 if not lumps[1].off:z=lumps[1].c.z+lumps[1].s+1.12
 for i in sheets:
  var l:=lumps[i]
  var g:=maxf(-l.s,l.c.z-1.62-z)
  if l.s<-.02 and -l.s>=l.gap-.03:
   # удар пачки по ящику
   var rel:=(l.v-B.v).dot(B.b.z)
   if box and rel<-.6:
    box.b.v+=B.b.z*(rel*l.m/(l.m+box.mass_)*.7)
    if rel<-2.6:smash(box)
  l.gap=g
static func sheet_pose(z0:float,s:float,n:int)->Transform3D:
 # лист лежит на настиле, свешивается с уступа, переваливается на нижнюю площадку; каждый со своим разворотом
 var c:=z0+s
 var f:=c-1.62
 var a:=0.
 var y:=0.
 if f<7.76 and c<7.76:
  if c+1.62>7.76:
   a=asin(clampf(.395/maxf(.45,7.76-f),0.,.55))*smoothstep(0.,.5,7.76-c)
   y=-sin(a)*(7.76-c)
  else:y=-.395
 var d:=minf(1.,absf(s)*.5)
 var o:=Vector3(.16*sin(n*2.4+1.)*d,y,s)
 return Transform3D(Basis(Vector3.UP,.11*sin(n*1.9+.6)*d)*Basis(Vector3.RIGHT,-a),o)
func push2(t:Bit,b:Body,q:Vector3,n:Vector3,pen:float,mu:float):
 # тяжёлый предмет и прицеп (тягач, другой предмет) обмениваются импульсом
 var rv:=t.b.vel(q)-b.vel(q)
 var vn:=rv.dot(n)
 var want:=-vn+minf(pen*9.,1.)
 if want<=0.:return
 var j:=minf(want/(t.b.soft(q,n)+b.soft(q,n)),2.2e6*HB)
 t.b.push(q,n*j)
 b.push(q,n*-j)
 var tv:=rv-n*vn
 var s:=tv.length()
 if s>.01:
  tv/=s
  var jt:=minf(mu*j,s*.6/(t.b.soft(q,tv)+b.soft(q,tv)))
  t.b.push(q,tv*-jt)
  b.push(q,tv*jt)
func deck_hit(l:Vector3)->Vector4:
 # точка в координатах прицепа против настила, уступов и передней стенки; нормаль там же
 if absf(l.x)>1.28 or l.z<(-2.9 if kind==0 else -1.56) or l.z>11.72 or l.y<.3:return Vector4.ZERO
 if kind==0 and l.y>1.2 and l.y<3.9 and absf(l.x)<1.22:
  # россыпь изнутри упирается в переднюю стенку там, куда её выгнуло
  var w:=l.z+1.42+lumps[0].bulge*.75
  if w<0. and w>-.7:return Vector4(0,0,1,-w)
 if kind!=3:return Vector4(0,1,0,1.292-l.y) if l.y<1.292 and l.y>.85 else Vector4.ZERO
 if l.z<-1.40 and l.y<1.57 and l.y>1.2:
  return Vector4(0,0,1,-1.40-l.z) if -1.40-l.z<1.57-l.y else Vector4(0,1,0,1.57-l.y)
 for d in DECK:
  if l.z<d[0] or l.z>=d[1] or l.y>d[2] or l.y<d[2]-.42:continue
  var up:float=d[2]-l.y
  if d[0]==1.42:return Vector4(0,.826,.563,up*.826)
  if d[0]==7.50:return Vector4(0,.826,-.563,up*.826)
  # вертикальный уступ гузнека работает упором
  if d[0]==-1.5 and 1.42-l.z<up*.8:return Vector4(0,0,1,1.42-l.z)
  if d[0]==7.76 and l.z-7.76<up*.8:return Vector4(0,0,-1,l.z-7.76)
  return Vector4(0,1,0,up)
 return Vector4.ZERO
func inside_box(t:Bit,q:Vector3)->Vector4:
 # глубина точки в ящике, нормаль наружу
 var l:=t.b.b.transposed()*(q-t.b.p)
 var d:=t.hx-l.abs()
 if d.x<=0. or d.y<=0. or d.z<=0.:return Vector4.ZERO
 if d.x<d.y and d.x<d.z:return vec4(t.b.b.x*signf(l.x),d.x)
 if d.y<d.z:return vec4(t.b.b.y*signf(l.y),d.y)
 return vec4(t.b.b.z*signf(l.z),d.z)
func heavies():
 see_cab()
 for t in heavy:
  if t.state==2:continue
  t.b.v.y-=G0*HB
  t.b.refresh()
  var bi:=B.b.transposed()
  for k in t.pts:
   var q:=t.b.at(k)
   var h:=deck_hit(bi*(q-B.p)+OB)
   if h.w>0.:
    push2(t,B,q,B.b*Vector3(h.x,h.y,h.z),h.w,t.mu)
    continue
   var m:=cabin*q
   if absf(m.x)<1.24 and m.y>1.15 and m.y<3.85 and m.z<-2.37-push_back and m.z>-4.7:
    var pen:=-2.37-push_back-m.z
    if 3.85-m.y<pen:push2(t,A,q,cabin_b.y,3.85-m.y,.3)
    else:
     push2(t,A,q,cabin_b.z,pen,.3)
     if t.b.vel(q).distance_to(A.vel(q))>1.:push_back=minf(.75,push_back+pen*.5)
    continue
   var e:=wall_hit(q)
   if e.w<=0.:e=rail_hit(q)
   if e.w<=0. and q.y<0.:e=Vector4(0,1,0,-q.y)
   if e.w>0.:hitb(t,q,Vector3(e.x,e.y,e.z),e.w)
  # кромки гузнека и стенки против граней предмета
  for f in [Vector3(-1.1,1.347,1.42),Vector3(0,1.347,1.42),Vector3(1.1,1.347,1.42),Vector3(-1.1,1.57,-1.42),Vector3(1.1,1.57,-1.42)]:
   var q:=B.at(f-OB)
   var h:=inside_box(t,q)
   if h.w>0.:push2(t,B,q,-Vector3(h.x,h.y,h.z),h.w,t.mu)
  for o in heavy:
   if o==t or t.b.p.distance_to(o.b.p)>t.rad+o.rad:continue
   for k in t.pts:
    var q:=t.b.at(k)
    var h:=inside_box(o,q)
    if h.w<=0.:continue
    if (t.b.v-o.b.v).length()>2.4:
     if o.tag==1:smash(o)
     elif t.tag==1:smash(t)
    push2(t,o.b,q,Vector3(h.x,h.y,h.z),h.w,.3)
 for t in heavy:
  if t.state==2:continue
  t.b.move(HB)
  var late:=maxf(0.,time-hitt-2.2)*1.5
  t.b.w*=1.-minf(.5,HB*(.6+late))
  if late>0. and t.b.p.y<3.:t.b.v*=1.-minf(.5,HB*late*.5)
  if t.b.v.length()<.05 and t.b.w.length()<.05 and time-hitt>1.:
   t.calm+=HB
   if t.calm>.35 and B.v.length()<.1:t.state=2
  else:t.calm=0.
func hitb(t:Bit,q:Vector3,n:Vector3,pen:float):
 var vq:=t.b.vel(q)
 var vn:=vq.dot(n)
 var want:=-vn*(1.+(t.hop if vn<-1.1 else 0.))+minf(pen*12.,1.6)
 if want<=0.:return
 var j:=want/t.b.soft(q,n)*(1. if t.big else .7)
 t.b.push(q,n*j)
 var tv:=vq-n*vn
 var s:=tv.length()
 if s>.005:
  tv/=s
  t.b.push(q,tv*-minf(t.mu*j,s*.7/t.b.soft(q,tv)))
 if t.big and s>1.5:
  scrape=maxf(scrape,s*.5)
  contact=q
func smash(t:Bit):
 # ящик раскалывается: доски получают его скорость и разлетаются, редуктор едет дальше
 if crate_broken:return
 crate_broken=true
 note("crate",t.b.p)
 var base:=t.b.p-t.b.b*t.com
 for i in planks.size():
  var q:Dictionary=planks[i]
  var c:=Bit.new()
  shape(c,q.half,q.mass)
  c.com=q.c
  c.b.b=t.b.b
  var l:Vector3=q.pos+q.c-items[1].pos
  c.b.p=base+t.b.b*l
  c.b.v=t.b.vel(c.b.p)+t.b.b*((l-Vector3(0,.9,0)).normalized()*rng.randf_range(.8,3.2)+Vector3(0,rng.randf_range(.2,2.),0))
  c.b.w=t.b.w+Vector3(rng.randf_range(-3.,3.),rng.randf_range(-3.,3.),rng.randf_range(-3.,3.))
  c.state=1
  c.t0=time
  c.mu=.5
  c.hop=.2
  q.bit=bits.size()
  bits.append(c)
 shape(t,Vector3(.75,.62,1.05),t.mass_)
 t.com=Vector3(0,.62,0)
 t.b.p=base+t.b.b*t.com
# ---- лёгкие тела
var cabin:=Transform3D.IDENTITY   # из мира в узел кабины с учётом наклона
var cabin_b:=Basis.IDENTITY
func see_cab():
 var t:=rig_tf()*head_tf(tilt,hinge_dz,sink())
 cabin_b=t.basis
 cabin=t.affine_inverse()
func bits_step(h:float):
 see_cab()
 var bi:=B.b.transposed()
 var bt:=B.p-B.b*OB
 var ai:=A.b.transposed()
 for t in bits:
  if t.state!=1:continue
  t.b.v.y-=G0*h
  t.b.refresh()
  var n:=0
  var o:=t.b.p
  var age:=time-t.t0
  # сначала грубо: что вообще рядом. Далёкие от всего обломки знают только землю
  var l:=bi*(o-bt)
  var tall:=4. if kind==0 else 1.7
  var dw:=(o.x-wallc.x)*wn.x+(o.z-wallc.y)*wn.y
  near_box=l.z>-3.-t.rad and l.z<11.8+t.rad and absf(l.x)<1.3+t.rad and l.y<tall+t.rad
  near_cab=age>.18 and A.p.distance_squared_to(o)<(3.6+t.rad)*(3.6+t.rad)
  near_wall=solid and absf(dw)<.64+t.rad or rails and absf(o.x)+t.rad>4.66
  if not near_box and not near_cab and not near_wall:
   if o.y>t.rad and t.kind!=1:
    t.b.move(h)
    continue
   if t.kind!=1:
    for k in t.pts:
     var q:=t.b.at(k)
     if q.y<0.:
      hitb(t,q,Vector3.UP,-q.y)
      n+=1
    settle(t,n,age,h)
    continue
  if t.kind==1:
   # колесо: нижняя точка каждого борта, чтобы катилось гладко
   var ax:=t.b.b.x
   var d:=ax*ax.y-Vector3.UP
   d=d.normalized() if d.length_squared()>1e-4 else t.b.b.z
   var d2:=ax.cross(d)
   for s in [-1.,1.]:
    for r in [d,d2,-d2,-d]:n+=bit_env(t,t.b.p+ax*(s*.16)+r*.50,bi,bt,ai)
   t.b.w*=1.-h*.10
  else:
   for k in t.pts:n+=bit_env(t,t.b.at(k),bi,bt,ai)
  settle(t,n,age,h)
var near_box:=false
var near_cab:=false
var near_wall:=false
func flat(t:Bit)->float:
 # насколько тело не легло: 0 лежит плашмя, 1 стоит на торце. Кубики и бочки ложатся как придётся
 var a:=t.hx.min_axis_index()
 var c:=t.hx.max_axis_index()
 var m:=3-a-c if a!=c else a
 var o:=0.
 lean=Vector3.ZERO
 if t.hx[a]<t.hx[m]*.55:
  # тонкая ось должна смотреть вверх
  var n:=t.b.b[a]
  if n.y<0.:n=-n
  o=1.-n.y
  lean=n.cross(Vector3.UP)
 elif t.hx[c]>t.hx[m]*1.8:
  # у палки и трубы горизонтальна длинная ось
  var l:=t.b.b[c]
  if l.y<0.:l=-l
  o=l.y
  lean=l.cross(Vector3(l.x,0,l.z).normalized()) if absf(l.y)<.995 else t.b.b[a]
 return o
var lean:=Vector3.ZERO
func settle(t:Bit,n:int,age:float,h:float):
 # со временем лежащее гасится сильнее, чтобы куча успокоилась
 var stand:=0.
 if n and t.kind==0:
  stand=flat(t)
  if stand>.03 and age>.35:
   # стоящую на ребре доску или прислонённую дверь тянет вниз, опора под ней скользит
   t.b.w+=lean.normalized()*(h*(3.+9.*minf(1.,age)))
   t.mu=.16 if t.b.v.length_squared()<2. else .5
  else:t.mu=.5
  t.stand=stand
 if n and stand>.03:
  t.b.w*=1.-h*1.2
 elif n:
  var late:=maxf(0.,age-2.5)*1.6
  t.b.w*=1.-minf(.5,h*((1.1 if t.kind==0 else .25)+late))
  t.b.v*=1.-minf(.5,h*((.4 if t.kind==0 else .10)+late*.6))
 t.b.move(h)
 if n and t.b.v.length_squared()+t.b.w.length_squared()*.05<.014 and (stand<.06 or age>6.):
  t.calm+=h
  if t.calm>.25:t.state=2
 else:t.calm=0.
 if age>7.:t.state=2
var turn_:=false
func spread_bits():
 # россыпь не лежит друг в друге; через кадр записи этого довольно
 turn_=not turn_
 if turn_:return
 var list:Array[Bit]=[]
 var at:=PackedVector3Array()
 var rr:=PackedFloat32Array()
 for t in bits:
  if t.state==0 or t.kind==1:continue
  list.append(t)
  at.append(t.b.p)
  rr.append(minf(t.hx.y,t.hx.x)*.96)
 var n:=list.size()
 for i in n:
  var a:=list[i]
  if a.state!=1:continue
  var p:=at[i]
  var r:=rr[i]
  for j in n:
   var d:=p-at[j]
   var m:=r+rr[j]
   if absf(d.x)>=m or absf(d.z)>=m or absf(d.y)>=m or j==i:continue
   var c:=list[j]
   if c.state==1 and j<i:continue
   var l:=d.length()
   if l>=m or l<1e-3:continue
   var u:=d/l
   var jn:=minf((m-l)*9.,1.2)-(a.b.v-c.b.v).dot(u)
   if jn<=0.:continue
   if c.state==2:a.b.v+=u*jn*.8
   else:
    var ms:=c.mass_/(a.mass_+c.mass_)
    a.b.v+=u*jn*ms*.8
    c.b.v-=u*jn*(1.-ms)*.8
func bit_env(t:Bit,q:Vector3,bi:Basis,bt:Vector3,ai:Basis)->int:
 var h:=Vector4(0,1,0,-q.y)
 if h.w<=0. and near_wall:
  h=wall_hit(q)
  if h.w<=0.:h=rail_hit(q)
  if h.w>0. and h.y>.9 and t.stand>.05:
   # деталь зацепилась за верхнюю кромку: опора идёт по нормали к самой детали, и она соскальзывает
   var a:=t.b.b[t.hx.min_axis_index()]
   if a.y<0.:a=-a
   h=vec4((a+Vector3(0,.15,0)).normalized(),h.w)
 if h.w>0.:
  hitb(t,q,Vector3(h.x,h.y,h.z),h.w)
  return 1
 # настил и тягач движутся: контакт относительно их скорости
 var body:=B
 h=Vector4.ZERO
 var l:=bi*(q-bt) if near_box else Vector3(9,9,99)
 if l.z>-2.9 and l.z<11.72 and (l.y<1.6 or kind==0):
  h=deck_hit(l)
  if h.w>0.:h=vec4(B.b*Vector3(h.x,h.y,h.z),h.w)
 if h.w<=0. and near_cab:
  var m:=ai*(q-A.p)+OA
  if absf(m.x)<1.22 and m.y>.45 and m.y<1.05 and m.z<.9 and m.z>-5.05+cut(crush,m.x,1):
   # рама и подножки
   body=A
   var pen:=1.22-absf(m.x)
   h=vec4(A.b.y,minf(1.05-m.y,.15)) if 1.05-m.y<pen else vec4(A.b.x*signf(m.x),minf(pen,.15))
  else:
   var c:=cabin*q
   if absf(c.x)<1.24 and c.y>1.15 and c.y<3.75 and c.z<-2.35 and c.z>-5.02+cut(crush,c.x,1)*lerpf(1.,.4,clampf((c.y-1.2)*.8,0.,1.)):
    body=A
    var pen:=1.24-absf(c.x)
    var n:=cabin_b.x*signf(c.x)
    if 3.75-c.y<pen:
     pen=3.75-c.y
     n=cabin_b.y
    if c.z<-4.2 and .3<pen:
     pen=.12
     n=-cabin_b.z
    if -2.35-c.z<pen:
     pen=-2.35-c.z
     n=cabin_b.z
    h=vec4(n,minf(pen,.15))
 if h.w<=0.:return 0
 var bv:=body.vel(q)
 t.b.v-=bv
 hitb(t,q,Vector3(h.x,h.y,h.z),h.w)
 t.b.v+=bv
 return 1
# ---- ход расчёта
func advance():
 var vb:=B.v
 for i in roundi(REC/H):
  if rest<.5:sub()
  else:time+=H
  if heavy.size() and i&1:heavies()
 var ac:=(B.v-vb)/REC
 b_dec=lerpf(b_dec,ac.dot(B.b.z),.5)
 b_lat=lerpf(b_lat,ac.dot(B.b.x),.5)
 if hitt>=0.:
  if time-hitt<3.:tear()
  if kind==3 and time-hitt<4.:unlash()
 cargo_step()
 if kind==3:stop_sheets()
 for i in 2:bits_step(REC*.5)
 spread_bits()
 scrape=move_toward(scrape,0.,REC*30.)
 bend_max=maxf(bend_max,A.b.z.angle_to(B.b.z))
 roll_max=maxf(roll_max,maxf(absf(A.b.x.y),absf(B.b.x.y)))
 # покой
 var calm:=hitt>=0. and A.v.length()<.10 and B.v.length()<.10 and A.w.length()<.05 and B.w.length()<.05 and absf(tilt_v)<.03
 for t in heavy:
  if t.state==1:calm=false
 if rest<.5:rest=rest+REC if calm else 0.
 if rest>=.5:
  for t in heavy:t.state=2
 save()
func run():
 # фоновый поток: опережает показ, пока всё не ляжет
 while not quit and time<TEND and not over:
  advance()
  if hitt>=0. and rest>=.5 and time-hitt>2.5:
   over=true
   for t in bits:
    if t.state==1:over=false
  if hitt<0. and time>3.:over=true
 over=true
static func pack_q(f:PackedFloat32Array,o:int,p:Vector3,b:Basis):
 var q:=b.get_rotation_quaternion()
 f[o]=p.x
 f[o+1]=p.y
 f[o+2]=p.z
 f[o+3]=q.x
 f[o+4]=q.y
 f[o+5]=q.z
 f[o+6]=q.w
func save():
 var f:=PackedFloat32Array()
 f.resize(I_BITS+bits.size()*8)
 var r:=rig_tf()
 var x:=box_tf()
 pack_q(f,0,r.origin,r.basis)
 pack_q(f,7,x.origin,x.basis)
 var s:=[tilt,hinge_dz,sink(),push_back,push_yaw,glass,glass_side.x,glass_side.y,jolt.x,jolt.y,jolt.z,decel,scrape,contact.x,contact.y,contact.z,hog,ring,ring_ang,ring_z,tank_push,lumps[0].s,lumps[0].bulge,float(crate_broken)]
 for i in s.size():f[14+i]=s[i]
 for i in wheels.size():
  var w:Dictionary=wheels[i]
  var o:=I_WHEEL+i*9
  f[o]=w.hub
  f[o+1]=w.dz
  f[o+2]=w.toe
  f[o+3]=w.camber
  f[o+4]=w.flat
  f[o+5]=w.ang
  f[o+6]=w.slip*float(w.load>.05)
  f[o+7]=float(w.gone)
  f[o+8]=w.oval
 for i in 26:f[I_CRUSH+i]=crush[i]
 for i in 13:f[I_CRUSH+26+i]=rub[i]
 for k in 2:
  for i in 64:f[I_SIDE+k*64+i]=side_a[k][i]
  for i in 96:f[I_BOX+k*96+i]=side_b[k][i]
 for i in pal.size():
  f[I_PAL+i*3]=pal[i][0]
  f[I_PAL+i*3+1]=pal[i][2]
  f[I_PAL+i*3+2]=pal[i][4]
 for i in ripped.size():
  for j in 4:f[I_RIP+i*4+j]=ripped[i][j]
 for i in parts.size():
  f[I_PART+i*2]=parts[i].mode*(parts[i].side if parts[i].mode==1 else 1.)
  f[I_PART+i*2+1]=parts[i].ang
 if kind==3:
  for i in lumps.size():
   f[I_HEAVY+i*8]=float(lumps[i].off)
   f[I_HEAVY+i*8+1]=lumps[i].s
  for t in heavy:pack_q(f,I_HEAVY+t.tag*8+1,t.b.p-t.b.b*t.com,t.b.b)
 for i in bits.size():
  var t:=bits[i]
  pack_q(f,I_BITS+i*8,t.b.p-t.b.b*t.com,t.b.b)
  f[I_BITS+i*8+7]=t.state
 guard.lock()
 frames.append(f)
 guard.unlock()
