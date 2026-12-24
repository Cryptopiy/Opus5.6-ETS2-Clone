extends Control
var sim
var selected=0
var page=0
var hits=[]
var entries=[]
var locs=["Альпы  /  Хохграт","Автобан  /  Вестфельд","Линденау","Порт  /  Терминал 7","Фьорд  /  Сторвик","Тоннель","ДТП  /  Автобан","Краш-тест"]
var weather=["Солнце","Облачно","Пасмурно","Густой туман","Мелкий дождь","Гроза","Снегопад","После дождя"]
var cams=["За рулём","В погоне","Перед кабиной","Колесо","Крыша","С обочины","Облёт","Свободная"]
var trailers=["Тент","Цистерна","Контейнер","Платформа"]
var green=Color("ade9ce")
var dull=Color("9faeb3")
var white=Color("f7f5ed")
var ink=Color("102127")
var amber=Color("efbb77")
var font=ThemeDB.fallback_font
var thick=FontVariation.new()
func _ready():
 thick.base_font=font
 thick.variation_embolden=.6
func word(x,y,t,k,c=Color.WHITE,bold=false):
 draw_string(thick if bold else font,Vector2(x,y),t,HORIZONTAL_ALIGNMENT_LEFT,-1,k,c)
func rect(x,y,w,h,c):draw_rect(Rect2(x,y,w,h),c)
func rows():
 var x=sim
 if page==0:
  entries=[["Участок",locs[x.location]],["Вид",cams[x.mode]],["Погода",weather[x.weather]],["Свет",["День","Рассвет","Закат","Ночь"][x.tod]],["Тягач",x.cabnames[x.model]],["Прицеп",trailers[x.cargo]],(["Скорость","%d км/ч"%x.HIT_SPEEDS[x.hit_speed]] if x.crash else ["Поток",["Пусто","Редкий","Обычный","Плотный"][x.density]]),["Автопилот","Вкл" if x.pilot else "Выкл"],["Покачивание","Вкл" if x.shake else "Выкл"],(["Удар",x.HITS[x.hit_kind]] if x.crash else ["Режим",("Рейс до "+x.towns[x.station] if x.station>0 else "Свободная езда")]),["Графика",["Быстрая","Высокая","Съёмка"][x.quality]]]
 else:
  entries=[["Тягач",x.cabnames[x.model]],["Прицеп",trailers[x.cargo]],["Эмаль",["Атлантика","Гранат","Облако","Хвоя","Шафран","Базальт","Фарфор"][x.paint]],["Диски",["Стальные","Хром","Графит"][x.rims]]]
  for j in 4:entries.append([["Верхний свет","Передняя дуга","Маячки","В салоне"][j],"Установлено" if x.options[j] else "Снято"])
func _draw():
 if sim==null:return
 hits.clear()
 var x=sim
 var w=size.x
 var h=size.y
 if x.veil>.002:
  rect(0,0,w,h,Color(.012,.018,.022,x.veil))
  if x.loading:
   var ready=0
   var idx=floori(x.s/200.)
   for k in range(idx-1,idx+5):ready+=int(x.chunks.has(k))
   var p=ready/6.
   rect(w*.5-130 if not x.menu else 513+(w-513)*.5-130,h*.5+22,260,3,Color(.16,.22,.24))
   rect(w*.5-130 if not x.menu else 513+(w-513)*.5-130,h*.5+22,260*p,3,green)
   word((w*.5 if not x.menu else 513+(w-513)*.5)-130,h*.5+8,x.towns[x.region],24,white,true)
 if x.menu:
  rows()
  rect(0,0,513,h,Color(.029,.059,.074,.94))
  rect(42,43,9,36,green)
  word(67,76,"NORTH  RELAY",39,white,true)
  word(44,111,"С Е В Е Р Н Ы Й    Р Е Й С      /      E 26",16,dull)
  for i in 2:
   word(46+i*219,170,["Поездка","Гараж"][i],24,green if page==i else dull,true)
   hits.append([Rect2(40+i*219,128,211,57),-1-i,0])
   rect(43+i*219,185,208,3,green if page==i else Color("27383e"))
  for i in entries.size():
   var y=203+i*46
   if i==selected:rect(34,y,442,43,Color("263e43"))
   word(46,y+30,entries[i][0],18,dull)
   word(204,y+30,"‹",23,green,true)
   word(228,y+30,entries[i][1],18,white,true)
   word(450,y+30,"›",23,green,true)
   hits.append([Rect2(34,y,192,46),i,-1])
   hits.append([Rect2(226,y,251,46),i,1])
  if page==1:
   for j in x.colors.size():
    var p=Vector2(70+j*61,640)
    hits.append([Rect2(p-Vector2(24,24),Vector2(48,48)),-5-j,0])
    if x.paint==j:draw_circle(p,24,white)
    draw_circle(p,20,Color(x.colors[j]))
  rect(42,h-157,426,63,green)
  word(67,h-116,"Продолжить" if x.s!=x.locations[x.location] else "Выехать",24,ink,true)
  word(363,h-118,"ENTER",18,ink,true)
  hits.append([Rect2(42,h-157,426,63),-3,0])
  word(44,h-51,"1–8   /   место     Tab   /   раздел     F1   /   помощь",15,dull)
  word(413,h-51,"Выход",17,dull)
  hits.append([Rect2(390,h-79,107,60),-4,0])
  rect(w-368,h-108,326,68,Color(.025,.055,.071,.86))
  word(w-345,h-78,"N R     /     "+x.cabnames[x.model],19,white,true)
  word(w-345,h-52,"4 × 2      •      "+trailers[x.cargo]+"     /     13,4 м",16,green)
 elif not x.clean and not x.photo:
  rect(35,h-107,318,72,Color(.024,.048,.061,.85))
  word(52,h-55,"%03d"%roundi(abs(x.speed)*3.6),40,white,true)
  word(146,h-58,"км/ч",17,dull)
  word(212,h-77,x.towns[x.region],17,white,true)
  word(212,h-52,("АВТО    " if x.pilot else "")+("R" if x.speed<-.02 else "D%02d"%x.gear),16,green)
  if x.destination>0:
   rect(w-365,h-104,327,68,Color(.024,.048,.061,.85))
   word(w-343,h-61,"↑   %s    %.2f км"%[x.towns[x.station],x.km(x.destination)-x.km(x.s)],22,green,true)
  if x.arrival!="":word(44,63,x.arrival,25,white,true)
  if x.slow:word(44,104,"× 0.22",20,amber,true)
 if x.help_open:
  rect(w-805,54,762,694,Color(.023,.055,.074,.969))
  word(w-756,120,"За рулём и в кадре",31,green,true)
  var lines=["W / S     Газ, тормоз, удержание для заднего хода","A / D     Руль       Пробел     Ручной тормоз","E     Дизель       H     Гудок       L     Фары       V     Дворники","Q / R     Поворотники       X     Выглянуть в окно","P     Автопилот       C     Сменить вид       1 – 8     Камеры","ЛКМ + мышь     Обзор       ПКМ     Вернуть взгляд","Колесо     Зум, в свободной камере — скорость","8     Свободно      WASD + Q / E     Полёт      Shift     Быстрее","F     Фоторежим       F12     Сохранить чистый кадр","J     Без интерфейса      T     Замедление      B     Тряска","F5 / F6     Погода / время      F11     Полный экран","Backspace     Заново      Esc     Меню      F1     Справка"]
  for i in lines.size():word(w-756,172+i*44,lines[i],19,white)
func action(i,n):
 if i<=-5:sim.select_option(1,2,-5-i-sim.paint);return
 if i==-4:sim.leave(0);return
 if i==-3:sim.resume();return
 if i<0:page=-1-i;selected=0;return
 selected=i
 sim.select_option(page,i,n)
func handle(e):
 if e is InputEventKey and e.pressed:
  match e.keycode:
   KEY_TAB:page=1-page;selected=0
   KEY_ENTER,KEY_KP_ENTER,KEY_ESCAPE:sim.resume()
   KEY_UP: selected=posmod(selected-1,entries.size())
   KEY_DOWN:selected=posmod(selected+1,entries.size())
   KEY_LEFT,KEY_RIGHT:action(selected,-1 if e.keycode==KEY_LEFT else 1)
 if e is InputEventMouseButton and e.pressed:
  for item in hits:
   if item[0].has_point(e.position):
    action(item[1],-1 if e.button_index==MOUSE_BUTTON_RIGHT else item[2])
    return
