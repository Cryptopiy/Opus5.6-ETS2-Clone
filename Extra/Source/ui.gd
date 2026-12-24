extends Control
const R=preload("res://road.gd")
const Truck=preload("res://vehicle.gd")
const WEATHER=["Солнце","Облачно с прояснениями","Пасмурно","Густой туман","Мелкий дождь","Гроза и ливень","Снегопад","После дождя"]
const CAMERA=["Из кабины","Сзади","Спереди","У колеса","На крыше","У дороги","Облёт","Свободная"]
const MODE=["Свободная езда","Доставка","Краш-тест"]
const QUALITY=["Съёмка","Высокое","Быстрое"]
const DAY=["День","Золотой час","Ночь"]
const VIEWS=["РЕЙС","ГАРАЖ","СЪЁМКА","КЛАВИШИ"]
const MINT=Color("c4ee76")
const WHITE=Color("eef2f4")
const SMOKE=Color("a7b3b9")
const INK=Color("10181e")
var font=ThemeDB.fallback_font
var game
var tab=0
var cursor=0
var buttons=[]
var hover=Vector2(-1,-1)
var notice=""
var duration=0.
var config
var changed=false
var cold=true
var hints=[
 ["W / S","Газ  /  тормоз и задний ход"],
 ["A / D","Управление рулём"],
 ["Пробел","Ручной тормоз"],
 ["E  H  L  X","Дизель, гудок, свет, дворники"],
 ["Q  Z  B","Левый, правый, аварийка"],
 ["P  T","Автопилот, в полосу"],
 ["1 – 8","Переключить камеру"],
 ["ЛКМ  /  СКМ","Обзор  /  сброс взгляда"],
 ["Колесо","Зум  /  скорость камеры"],
 ["Shift","Выглянуть  /  ускорить камеру"],
 ["F  F2  F12","Фоторежим, скрыть, сохранить"],
 ["K  J  M","Замедление, качка, звук"],
 ["F5  /  F6","Погода  /  время суток"],
 ["Esc  /  F11","Меню  /  полный экран"]]
func setup(st):
 game=st
 config=game.cfg
 set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 mouse_filter=Control.MOUSE_FILTER_IGNORE
func note(t,seconds=2.2):
 notice=t
 duration=seconds
func fill(x,y,w,h,c):
 draw_rect(Rect2(x,y,w,h),c)
func txt(x,y,text,sz=18,c=WHITE,right=false):
 var w=font.get_string_size(str(text),HORIZONTAL_ALIGNMENT_LEFT,-1,sz).x if right else 0
 draw_string(font,Vector2(x-w,y),str(text),HORIZONTAL_ALIGNMENT_LEFT,-1,sz,c)
func button(x,y,w,h,id):
 var rect=Rect2(x,y,w,h)
 buttons.append([rect,id])
 return rect.has_point(hover)
func value(name):
 var c=config
 match name:
  "Режим":return MODE[c.mode]
  "Старт":return R.NAMES[c.place] if c.mode!=2 else str([150,300,480][c.runup])+" м до барьера"
  "Скорость удара":return ["30 км/ч","60 км/ч","90 км/ч"][c.strike]
  "Угол удара":return ["Лоб","Лоб, 40% ширины","Косой, 30°","Касательный, 12°"][c.angle]
  "Тягач":return Truck.NAMES[c.truck]
  "Полуприцеп":return Truck.TRAILERS[c.trailer]
  "Погода":return WEATHER[c.weather]
  "Время":return DAY[c.hour]
  "Движение":return ["Без трафика","Редкое","Обычное","Плотное"][c.density]
  "Камера":return CAMERA[c.camera]
  "Автопилот":return "Вкл" if c.pilot else "Выкл"
  "Окраска":return ["Петроль","Медь","Фарфор","Гранат","Хвоя","Графит","Лёд","Охра"][c.paint]
  "Диски":return ["Сплав","Антрацит","Хром"][c.rim]
  "Качка кабины":return "Вкл" if c.sway else "Выкл"
  "Скорость сцены":return ["1 ×","0,5 ×","0,2 ×"][c.slow]
  "Интерфейс":return "Вкл" if c.hud else "Выкл"
  "Качество":return QUALITY[c.quality]
  _:return "Вкл" if c.extras[["Верхний свет","Защитная дуга","Маячки","Вещи в салоне"].find(name)] else "Выкл"
func rows():
 if tab==2 and config.mode==2:return ["Режим","Старт","Скорость удара","Угол удара","Тягач","Полуприцеп","Камера","Погода","Время","Скорость сцены","Автопилот","Качка кабины","Интерфейс","Качество"]
 return [["Режим","Старт","Тягач","Полуприцеп","Погода","Время","Движение","Камера","Автопилот"],["Тягач","Полуприцеп","Окраска","Диски","Верхний свет","Защитная дуга","Маячки","Вещи в салоне"],["Режим","Старт","Тягач","Полуприцеп","Камера","Погода","Время","Движение","Скорость сцены","Автопилот","Качка кабины","Интерфейс","Качество"],[]][tab]
func change(i,d):
 var r=rows()
 if r.is_empty():return
 if i>=r.size():return
 var name=r[i]
 var c=config
 match name:
  "Режим":
   c.mode=posmod(c.mode+d,3)
   if c.mode==2:c.trailer=3
   elif c.place==12:c.place=0
   changed=true
  "Старт":
   if c.mode==2:c.runup=posmod(c.runup+d,3)
   else:c.place=posmod(c.place+d,12)
   changed=true
  "Скорость удара":
   c.strike=posmod(c.strike+d,3)
   changed=true
  "Угол удара":
   c.angle=posmod(c.angle+d,4)
   changed=true
  "Тягач":
   c.truck=posmod(c.truck+d,3)
   c.paint=c.truck
  "Полуприцеп":c.trailer=posmod(c.trailer+d,4)
  "Окраска":c.paint=posmod(c.paint+d,8)
  "Диски":c.rim=posmod(c.rim+d,3)
  "Камера":c.camera=posmod(c.camera+d,8)
  "Погода":
   c.weather=posmod(c.weather+d,8)
   if c.weather==7:c.hour=1
  "Время":c.hour=posmod(c.hour+d,3)
  "Движение":c.density=posmod(c.density+d,4)
  "Автопилот":c.pilot=not c.pilot
  "Качка кабины":c.sway=not c.sway
  "Скорость сцены":c.slow=posmod(c.slow+d,3)
  "Интерфейс":c.hud=not c.hud
  "Качество":
   c.quality=posmod(c.quality+d,3)
   game.apply_quality()
  _:
   var idx=["Верхний свет","Защитная дуга","Маячки","Вещи в салоне"].find(name)
   c.extras[idx]=not c.extras[idx]
 game.preview(name)
func select_tab(index):
 tab=posmod(index,4)
 cursor=0
 game.menu_angle=.81
func event(e):
 if e is InputEventMouseMotion:hover=e.position
 if e is InputEventMouseButton and e.pressed:
  hover=e.position
  for it in buttons:
   if not it[0].has_point(hover):continue
   var id=it[1]
   if id>=20:
    cursor=id-20
    change(cursor,-1 if e.button_index in [MOUSE_BUTTON_RIGHT,MOUSE_BUTTON_WHEEL_DOWN] or hover.x<222 else 1)
   elif e.button_index==MOUSE_BUTTON_LEFT:
    if id<=3:select_tab(id)
    if id==10:game.begin(changed or cold or game.hit>=0)
    if id==11:game.begin(true)
    if id==12:game.exit_game()
   break
 if e is InputEventKey and e.pressed and not e.echo:
  match e.physical_keycode:
   KEY_TAB:select_tab(tab+1)
   KEY_ESCAPE,KEY_ENTER,KEY_KP_ENTER:game.begin(changed or cold or game.hit>=0)
   KEY_LEFT,KEY_A:change(cursor,-1)
   KEY_RIGHT,KEY_D:change(cursor,1)
   KEY_UP,KEY_W:cursor=posmod(cursor-1,max(1,rows().size()))
   KEY_DOWN,KEY_S:cursor=posmod(cursor+1,max(1,rows().size()))
   KEY_R:game.begin(true)
func menu():
 fill(0,0,532,size.y,Color("10181ef8"))
 fill(532,0,1,size.y,Color("ffffff22"))
 for i in 3:
  var p=Vector2(45+i*11,47)
  draw_line(p,p+Vector2(-10,26),MINT,6.,true)
 txt(82,73,"N O R D S P U R",31)
 txt(487,68,"E 16   /   30 КМ",15,SMOKE,true)
 fill(37,103,449,1,Color("ffffff28"))
 for i in 4:
  var w=[89,104,121,123][i]
  var x=[39,128,232,353][i]
  var hot=button(x,113,w,52,i)
  txt(x,146,VIEWS[i],18,MINT if i==tab else WHITE if hot else SMOKE)
  if i==tab:fill(x,158,w-25,3,MINT)
 if tab<3:
  var list=rows()
  var stride=(36 if list.size()>12 else 41) if tab==2 else 55
  var h=stride-3
  for i in list.size():
   var y=183+i*stride
   var focus=button(33,y,467,h,i+20) or i==cursor
   if focus:fill(33,y,467,h,Color("29363d"))
   if i==cursor:fill(33,y,3,h,MINT)
   var name=list[i]
   txt(47,y+h*.5+7,name,17,WHITE if focus else SMOKE)
   var v=value(name)
   txt(458,y+h*.5+7,v,16 if v.length()>20 else 18,MINT if focus else WHITE,true)
   txt(481,y+h*.5+7,"›",22,SMOKE,true)
   fill(37,y+h,451,1,Color("ffffff10"))
   if name=="Окраска":
    for j in 8:draw_circle(Vector2(185+j*20,y+26),8. if j==config.paint else 6.,Color(Truck.SWATCH[j]))
  txt(40,709,["Ехать по трассе до конца маршрута","Доехать до пункта «"+game.destination+"»","Дистанция разгона меняется в строке «Старт»"][config.mode],17,SMOKE)
 else:
  for i in hints.size():
   txt(41,204+36*i,hints[i][0],17,MINT)
   txt(479,204+36*i,hints[i][1],17,WHITE,true)
 var hot=button(38,742,449,61,10)
 fill(38,742,449,61,Color("dcff9a") if hot else MINT)
 txt(60,781,("В ПУТЬ" if cold or changed or game.hit>=0 else "ПРОДОЛЖИТЬ"),22,INK)
 txt(463,779,"ENTER   →",16,INK,true)
 txt(40,850,"R    Сначала",17,WHITE if button(32,811,168,62,11) else SMOKE)
 txt(488,850,"Выйти",17,WHITE if button(367,811,134,62,12) else SMOKE,true)
 var x=size.x-53.
 fill(x-372,size.y-112,372,72,Color("10181edf"))
 fill(x-372,size.y-112,4,72,MINT)
 txt(x-20,size.y-81,Truck.NAMES[config.truck]+"    /    "+Truck.TRAILERS[config.trailer],20,WHITE,true)
 txt(x-20,size.y-56,"4 × 2     •     "+str([24,27,23,26][config.trailer])+" т     •     12-ступ. АКП",15,SMOKE,true)
func veil():
 # занавес на время построения местности
 var a=clamp(game.curtain,0.,1.)
 fill(0,0,size.x,size.y,Color(.045,.062,.075,a))
 if game.world.loading:
  var p=game.world.progress
  txt(64,size.y-112,R.NAMES[config.place] if config.mode!=2 else "Полигон  /  Удар",30)
  txt(64,size.y-80,WEATHER[config.weather]+"    •    "+DAY[config.hour],17,SMOKE)
  fill(64,size.y-58,420,3,Color("ffffff22"))
  fill(64,size.y-58,420*p,3,MINT)
func _draw():
 buttons.clear()
 if not game:return
 if game.curtain>0.:
  veil()
  if game.world.loading and not game.menu:return
 if game.menu:menu()
 elif config.hud and not game.photo:
  if game.camera!=0:
   var y=size.y-106
   fill(31,y,318,77,Color("10181eeb"))
   fill(31,y,4,77,MINT)
   txt(54,y+51,"%03d"%int(abs(game.speed)*3.6),37)
   txt(132,y+49,"км/ч",15,SMOKE)
   txt(195,y+33,"D"+str(game.gear) if game.gear>0 else "R",19)
   txt(195,y+57,"%.1f км"%(game.s/1000.),15,SMOKE)
   txt(327,y+48,"АВТО" if config.pilot else "РУЛЬ",17,MINT,true)
  if game.goal>game.s:
   fill(size.x-342,32,308,46,Color("10181edf"))
   txt(size.x-322,62,game.destination,17,WHITE)
   txt(size.x-55,62,"%.1f км"%((game.goal-game.s)*.001),17,MINT,true)
  if duration>0.:
   var w=font.get_string_size(notice,HORIZONTAL_ALIGNMENT_LEFT,-1,18).x+51
   fill((size.x-w)*.5,35,w,48,Color("10181eee"))
   txt((size.x-w)*.5+25,66,notice,18,MINT)

