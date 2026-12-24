"""Врезка новых машин в game/traffic.gd и game/crash.gd: python tools/cars_hook.py [папка игры]. Каждая правка ищет точную строку и сообщает, если её нет. Повторный запуск ничего не меняет."""
import sys
from pathlib import Path
sys.stdout.reconfigure(encoding='utf-8')
game=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1]/'game'
E=[
("for i in 24:bodies.append(Cars.fleet(i))","for i in Cars.FLEET.size():bodies.append(Cars.fleet(i))"),
("""   var kind=posmod(rng.randi_range(0,23)+int(s/776.),24)
   var big=Cars.FLEET[kind][0] in [3,6,7,8]
""","""   var all=bodies.size()
   var kind=posmod(rng.randi_range(0,all-1)+int(s/776.),all)
   var big=Cars.heavy(kind)
"""),
("""    kind=(kind+1)%24
    big=Cars.FLEET[kind][0] in [3,6,7,8]
""","""    while Cars.heavy(kind):kind=(kind+1)%all
    big=false
"""),
("   var rear=Cars.size(Cars.FLEET[kind][0]).rear\n","   var dim=Cars.fleet_size(kind)\n   var spots=Cars.light_points(Cars.FLEET[kind][2])\n   Cars.crew(m,Cars.FLEET[kind][2],j*3+lane)\n   var rear=dim.rear\n"),
("   patch.size=Vector2(3.21,12.9) if rear>3. else Vector2(2.42,5.08)\n","   patch.size=Vector2(dim.w+.58,rear-dim.front+.62)\n"),
("Vector3(0,.068,1.61 if rear>3. else 0.)","Vector3(0,.068,(rear+dim.front)*.5)"),
("    lamp.position=Vector3(k*(.87 if rear>3. else .66),.8,-4.52 if rear>3. else -2.26)\n","    lamp.position=spots.head[int(k>0)]+Vector3(0,0,-.14)\n"),
('"rear":rear,"dirt":dirt','"rear":rear,"front":dim.front,"model":Cars.FLEET[kind][2],"color":Cars.FLEET[kind][1],"dirt":dirt'),
("""   if dist<-160. or dist>500.:f.erase("wreck")
""","""   Cars.drive(f.node,-f.s if reverse else f.s,w.v.length(),1.)
   f.lamp.visible=false
   if dist<-160. or dist>500.:
    f.erase("wreck")
    Cars.heal(f.node)
"""),
(""" G.put(n,Cars.body(3,"8f3330"),Vector3(6.737,1.02,1.893),Vector3(.05,1.091,-1.50))
 G.put(n,Cars.body(4,"5d666b"),Vector3(7.928,0,-9.3),Vector3(0,-.619,0))
""",""" # перевернувшаяся фура и ударившаяся о неё легковая, вокруг оторванные детали
 var fallen=G.put(n,Cars.body(3,"8f3330"),Vector3(6.737,1.02,1.893),Vector3(.05,1.091,-1.50))
 Cars.damage(fallen,Vector3(.7,1.3,-4.3),Vector3(-.22,.0,.62),.9)
 var small=G.put(n,Cars.body(4,"5d666b"),Vector3(7.928,0,-9.3),Vector3(0,-.619,0))
 Cars.damage(small,Vector3(-.45,.6,-2.1),Vector3(.12,.02,.50),.85)
 var bits=Cars.wrecked_parts(4,"5d666b")
 for q in [["bumper",Vector3(4.9,.16,-12.2),Vector3(1.35,.7,.2)],["wheel",Vector3(5.6,.12,-6.4),Vector3(0,.4,PI*.5)],["lamp",Vector3(6.4,.10,-12.9),Vector3(.9,2.1,.4)],["mirror",Vector3(8.9,.07,-12.1),Vector3(.2,1.1,1.3)]]:
  if bits.has(q[0]):G.put(n,bits[q[0]],q[1],q[2])
"""),
]
W=[
(""""t":0.,"yaw":0.,"d":f.get("d",0.)}
""",""""t":0.,"yaw":0.,"d":f.get("d",0.)}
 # вмятина на той машине в её координатах: встречной бьём в нос, попутной в корму
 var Cars=preload("res://cars.gd")
 var lx=clampf(d if head_on else -d,-.85,.85)
 var deep=clampf((rel-1.)*(.016 if heavy else .032),.05,.80)
 Cars.damage(f.node,Vector3(lx,.95 if heavy else .62,f.get("front",-f.rear) if head_on else f.rear),Vector3(-lx*.12,.02,deep if head_on else -deep),clampf(rel*.05,.1,1.))
"""),
]
UP=[ # дополнения к первой редакции врезки
("   var spots=Cars.light_points(Cars.FLEET[kind][2])\n   var rear=dim.rear\n","   var spots=Cars.light_points(Cars.FLEET[kind][2])\n   Cars.crew(m,Cars.FLEET[kind][2],j*3+lane)\n   var rear=dim.rear\n"),
(" var deep=clampf(c*(.42 if heavy else .75),.06,.80)"," var deep=clampf((rel-1.)*(.016 if heavy else .032),.05,.80)"),
("deep if head_on else -deep),clampf(c*1.1,.1,1.))","deep if head_on else -deep),clampf(rel*.05,.1,1.))"),
]
bad=0
for name,L in(('traffic.gd',E),('crash.gd',W)):
    p=game/name;s=p.read_text('utf-8')
    for a,b in UP:s=s.replace(a,b)
    for a,b in L:
        if b in s:continue
        if s.count(a)!=1:print(name,'НЕ НАЙДЕНО или не одно:',a.strip()[:90]);bad+=1;continue
        s=s.replace(a,b)
    p.write_text(s,'utf-8',newline='\n')
print('правок не прошло:',bad)
