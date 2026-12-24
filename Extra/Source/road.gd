extends RefCounted
const STOPS=[340.,1710.,3010.,6360.,7870.,12100.,13710.,15040.,19120.,21300.,25080.,27360.,28200.]
const NAMES=["Альпы  /  Альпензе","Виадук Хохвальд","Тоннель Фалькен","Фьорд  /  Скарвик","Мост над проливом","Автобан  /  Вестмарк","Железнодорожный мост","ДТП  /  Объезд слева","Деревня  /  Линденау","Поля у Кирхена","Грузовой порт  /  Нордкай","Контейнерный терминал","Полигон  /  Удар"]
const HIT=28500.
const INCIDENT=15240.
const FINISH=30000.
const TUNNELS=[[3120.,3560.],[5210.,5510.],[9470.,9870.]]
static func band(s,a,b,e):
 return smoothstep(a-e,a,s)*(1.-smoothstep(b,b+e,s))
static func highway(s):
 return band(s,11420.,17400.,250.)
static func lane(s):
 return 1.94+highway(s)*4.37
static func auto_lane(s):
 return lane(s)-band(s,INCIDENT-68,INCIDENT+65,95.)*3.86
static func edge(s):
 return 4.65+highway(s)*4.85-.57*band(s,18500,22400,120.)
static func region(s):
 return 0 if s<6000 else (1 if s<11000 else (2 if s<18000 else (3 if s<24000 else 4)))
static func tunnel(s):
 for t in TUNNELS:
  if s>=t[0] and s<=t[1]:return min(s-t[0],t[1]-s)+.1
 return 0.
static func cutting(s):
 # близость портала снаружи: 1 у портала, 0 за 46 м
 var k=0.
 for t in TUNNELS:
  if s<=t[0]:k=max(k,1.-(t[0]-s)/46.)
  elif s>=t[1]:k=max(k,1.-(s-t[1])/46.)
 return clamp(k,0.,1.)
static func viaduct(s):
 return max(band(s,1800.,2270.,65.),band(s,7980.,8720.,90.))
static func x(s):
 var alps=49.*sin(s*.0065)+18.*sin(.0105*s+.8)+51.*sin(.0024*s)
 var low=69.*sin(.0031*s)+21.*sin(.007*s)
 var v=lerp(alps,low,smoothstep(10000.,11400.,s))
 v=lerp(v,28.*sin(s*.0055)+9.*cos(s*.011),smoothstep(17500.,18500.,s))
 return v*(1.-smoothstep(23200.,24300.,s))*(1.-band(s,11800.,12500.,500.))*(1.-band(s,14900.,15700.,500.))
static func h(s):
 var y=50.+.009*(6000.-s)+12.*sin(.004*s+.2)+14.*cos(.0025*s)
 y=lerp(y,16.+7.*sin(s*.004)+4.*cos(s*.0014),smoothstep(4650.,6100.,s))
 y=lerp(y,25.+8.*sin(.0032*s),smoothstep(10400.,11700.,s))
 return lerp(y,5.,smoothstep(22400.,24200.,s))
static func yaw(s):
 return -atan((x(s+1.)-x(s-1.))*.5)
static func pitch(s):
 return atan((h(s+1.)-h(s-1.))*.5*cos(yaw(s)))
static func at(s,d=0.,height=0.):
 return Vector3(x(s)+d/cos(yaw(s)),h(s)+height,-s)
static func rot(s):
 return Vector3(pitch(s),yaw(s),0.)

