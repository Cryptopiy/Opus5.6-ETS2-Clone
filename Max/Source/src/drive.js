import {pos,yaw,pitch,height,edge,highway,lane,route,region,wrap,clamp,mix} from './path.js'
import * as T from 'three'
import {begin,step,clear,publish,body,bump,suspend,sus,TRAILER_MASS,HITS,BLOWS} from './crash.js'
const {abs,min,max,sin,cos,atan2,exp}=Math
export const options={
 place:['Альпы','Фьорд','Автобан','Деревня','Порт','Тоннель','Виадук','ДТП на А42','Краш-тест','Краш · короткий'],
 weather:['Солнце','Облака','Пасмурно','Густой туман','Морось','Гроза','Снегопад','После дождя'],
 day:['День','Закат','Ночь','Рассвет'],truck:['SERN 540','VARDE 610','ELAN 480'],trailer:['Тент','Цистерна','Контейнер','Низкорамник'],
 density:['Пусто','Редко','Обычно','Плотно'],camera:['Кабина','Сзади','Спереди','Колесо','Крыша','Обочина','Облёт','Свободная'],
 hit:HITS.map(v=>v+' км/ч'),blow:BLOWS.map(b=>b.name),
 job:['Свободно','Альпийский лес','Викнес','Линденау','Мюлен','Западный порт'],
 rims:['Сталь','Графит','Хром'],paint:['#275273','#95332b','#e2e1d8','#293035','#b87637','#29635b','#6d798c']
}
export const config={place:0,truck:0,trailer:0,camera:0,weather:1,day:0,density:2,job:0,rims:0,paint:0,pilot:false,shake:true,bar:true,lamps:true,beacon:false,extras:true,hit:2,blow:0}
export const state={s:0,x:0,speed:0,time:0,distance:0,menu:1,engine:true,inside:false,gas:0,brake:false,left:false,right:false,lights:false,wipers:false,crash:-1,impact:0,pilot:false,steer:0,tilt:0,gear:0,rpm:610,night:0,wet:0,rain:0,tunnel:0,message:'',test:false,heading:0,accel:0}
const k=state,c=config
export const starts=[500,6850,13000,19100,25000,1940,3010,14630,15430,15610]
const delivery=[0,4400,8600,15100,21200,27500]
export const keys=new Set()
export function announce(m,duration=2.2){k.message=m;k.until=k.time+duration}
function roadSpeed(s){return [19,18,24,13.4,15][region(s)]}
export function nav(){
 k.goal=k.test?15730:delivery[c.job];k.destination=k.test?'Полигон':c.job?options.job[c.job]:''
 k.distance=k.goal?wrap(k.goal-k.s):0
 if(k.goal&&k.distance<3&&!k.test)k.distance+=30000
}
k.curve=delta=>{
 let p=pos(k.s+delta,route(k.s+delta)).sub(pos(k.s,k.x)),a=yaw(k.s)
 return p.x*cos(a)-p.z*sin(a)
}
export function reset(traffic,s=starts[c.place]){
 Object.assign(k,{s,x:route(s),speed:0,accel:0,heading:yaw(s),trailer:yaw(s-6),tilt:0,steer:0,turn:0,crash:-1,impact:0,gear:0,engine:true,brake:false,gas:0,pilot:c.pilot,test:c.place>=8,left:false,right:false,message:'',density:c.density,weather:c.weather,day:c.day,rain:c.weather===4?.38:c.weather===5?1:0,lights:c.day===2,wipers:c.weather===4||c.weather===5,wet:[0,0,0,.1,.49,.95,.1,.98][c.weather]})
 clear();k.crush=0;k.fresh=true;if(k.test){k.hitSpeed=HITS[c.hit]/3.6;k.speed=k.hitSpeed*.82;k.pilot=c.pilot=true;k.kind=c.blow}
 nav();traffic.reset(k)
}
export function motion(traffic,dt){
 if(!dt)return
 let prev=k.speed,kph=abs(k.speed)*3.6,s=k.s
 if(k.crash>=0){k.crash+=dt;k.rpm*=exp(-4*dt);k.speed=0;k.brake=true;k.engine=false;step(k,dt);return}
 let throttle=keys.has(87)||keys.has(38),down=keys.has(83)||keys.has(40),reverse=keys.has(82),left=keys.has(65)||keys.has(37),right=keys.has(68)||keys.has(39)
 if(c.camera!==7&&(throttle||down||left||right||reverse||keys.has(32)))k.pilot=c.pilot=false
 let obstacle=traffic.obstacle(k),target=k.test?k.hitSpeed:roadSpeed(s)
 if(k.pilot&&obstacle&&obstacle.gap<55)target=min(target,max(0,obstacle.speed+(obstacle.gap-12)*.48))
 let gas=k.engine?(k.pilot?clamp((target-k.speed)*.71):throttle?1:reverse?-.74:0):0
 let brake=k.pilot?clamp((k.speed-target)*.39):down||keys.has(32)?1:0
 k.gas=abs(gas);k.brake=brake>.03
 const load=33500/(8200+TRAILER_MASS[c.trailer]),grip=1-.34*(k.wet||0)*(1-(k.tunnel||0))-(k.weather===6?.3:0)
 let acc=gas*(1.9-.034*abs(k.speed))*[1,1.08,.93][c.truck]*load-(k.speed*.006+.00054*k.speed*abs(k.speed))
 if(abs(k.speed)>.2||gas)acc-=9.81*sin(pitch(s))
 k.speed=clamp(k.speed+acc*dt,-5.7,33.4)
 k.speed=Math.sign(k.speed)*max(0,abs(k.speed)-dt*(min(brake*(keys.has(32)?9:5.4)*load,7.4*grip)+(gas?0:.19)))
 if(abs(k.speed)<.08&&!gas)k.speed=0
 const ds=k.speed*dt,aim=route(s),manual=+!!right-+!!left
 let curve=(yaw(s+2)-yaw(s-2))*.25
 let change=manual*(.37/(1+k.speed*k.speed*.013/grip))
 let goal=k.pilot?clamp((aim-k.x)*.036-curve*3.8,-.4,.4):change
 k.turn=mix(k.turn||0,goal,1-exp(-dt*(manual?4.7:8)))
 k.steer=clamp(k.turn*2.9,-1,1)
 if(k.pilot){
 let old=k.x;k.x=mix(k.x,route(s+ds),1-exp(-dt*min(2,abs(k.speed)*.74)));if(abs(aim-k.x)<.12)k.x=route(s+ds)
 k.heading=yaw(s+ds)-Math.atan2(k.x-old,max(.05,ds))
 }else{
 let a=k.heading-yaw(s)
 a=clamp(a-k.turn*ds/3.8,-.62,.62)
 if(!manual)a*=exp(-abs(ds)*.096)
 k.x-=sin(a)*ds
 k.heading=yaw(s+ds)+a-curve*ds*.45
 }
 let border=edge(s)-1.22,low=highway(s)>.95?1.54:-border
 if(k.x>border||k.x<low){
 k.x=clamp(k.x,low,border)
 k.speed*=exp(-1.5*dt);k.heading=yaw(s+ds);k.turn=0
 }
 // The autopilot keeps its distance; a driver can hit whatever is in the way.
 if(k.pilot&&obstacle&&obstacle.gap>=-.15&&obstacle.gap<max(.4,(k.speed-obstacle.speed)*dt+.06)&&k.speed>obstacle.speed){k.speed=max(0,obstacle.speed*.9);k.brake=true}
 const hit=k.pilot?null:traffic.collide(k)
 if(hit){bump(k,hit.car,hit.rel,hit.dx,hit.width,c.trailer,hit.mass);if(k.speed<0)k.speed=0;if(hit.rel>4)announce('Столкновение   ·   '+Math.round(hit.rel*3.6)+' км/ч',3)}
 let travel=(k.speed===0?0:ds)*cos(k.heading-yaw(s))*cos(yaw(s))*cos(pitch(s))
 k.s=wrap(s+travel)
 k.trailer+=sin(k.heading-k.trailer)*ds/8.3
 k.trailer=clamp(k.trailer,k.heading-.88,k.heading+.88)
 k.tilt=mix(k.tilt,clamp(k.turn*k.speed*k.speed*.0023,-.041,.041),1-exp(-5*dt))
 k.accel=mix(k.accel,(k.speed-prev)/dt,1-exp(-dt*6))
 suspend(k,dt,clamp(k.turn*k.speed*k.speed/3.8*.55-curve*k.speed*k.speed*.5,-3.2,3.2),highway(s)>.5?.5:1)
 k.gear=k.speed<0?-1:k.speed>.01?min(12,1+Math.floor(kph/8.6)):0
 k.rpm=k.engine?min(2280,660+abs(k.speed)*365/(1+.53*max(0,k.gear-1))+abs(gas)*150):0
 if(k.test){
 k.distance=max(0,15730-k.s)
 if(k.s>=(k.kind===3?15723:k.kind===2?15727.2:15728.45)){begin(k,k.kind);k.crash=0;k.pilot=false;k.speed=0;announce('Удар   ·   '+Math.round(k.impact*3.6)+' км/ч     /     Backspace   Повтор',12)}
 }else if(c.job){
 k.distance-=travel
 if(k.distance<=0){
 announce('Груз доставлен   /   '+k.destination,6);c.job=0;nav()
 }}
}
export function pose(rig,cab,dt){
 let {s,x,heading}=k
 let tractor=rig.tractor
 tractor.position.copy(pos(s,x))
 tractor.rotation.set(pitch(s),heading,0,'YXZ')
 let hitch=new T.Vector3(0,0,3.65).applyQuaternion(tractor.quaternion).add(tractor.position)
 if(body.on){
 tractor.position.set(body.x,height(s)+body.heave,body.z);tractor.rotation.set(-body.pitch,body.h,body.roll,'YXZ');tractor.updateMatrixWorld()
 hitch=new T.Vector3(0,0,3.65).applyMatrix4(tractor.matrix)
 }
 rig.trailer.position.copy(hitch);rig.trailer.rotation.set(pitch(s-8)-(body.on?body.tp:0),k.trailer,body.on?body.roll*.5:0,'YXZ')
 publish(tractor.matrixWorld)
 cab.root.position.copy(tractor.position);cab.root.rotation.copy(tractor.rotation)
 rig.update(k,dt)
 if(k.inside)cab.update(k,dt)
}
