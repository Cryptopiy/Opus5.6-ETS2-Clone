import {native} from './native.js'
import {options,config as c,state as k,announce,reset,nav,motion,keys} from './drive.js'
import {createView} from './view.js'
import {createAudio} from './audio.js'
import {createAmbience} from './ambience.js'
const fs=require('fs'),host=require('./platform.node'),{ImageData,createCanvas}=require('@napi-rs/canvas')
const args=process.argv.slice(2),opt=n=>args.find(s=>s.startsWith('--'+n+'='))?.slice(n.length+3)
const test=opt('verify'),plan=opt('shots'),check=opt('check')??(args.includes('--check')?'1920x1080':undefined),auto=!!(test||plan||check)
const log=(...s)=>fs.appendFileSync('run.log',s.map(x=>typeof x==='string'?x:JSON.stringify(x)).join(' ')+'\n')
process.on('uncaughtException',e=>{log(e.stack);process.exit(1)})
console.error=(...m)=>log('ERROR',...m);console.warn=(...m)=>log('WARN',...m)
fs.writeFileSync('run.log','Nordspur Claude '+new Date().toISOString()+'\n')
const screenSize=host.screen(),wanted=(opt('size')??(/^\d+x\d+$/.test(check??'')?check:undefined))?.split('x').map(Number)??(args.includes('--720p')?[1280,720]:args.includes('--1080p')?[1920,1080]:auto?[1920,1080]:null)
let [W,H]=wanted??[Math.min(2560,screenSize[0]),Math.min(1440,screenSize[1])]
if(!wanted&&W*9!==H*16)H=Math.round(W*9/16);W&=~3;H&=~1
const level=opt('quality')??(args.includes('--film')?'film':'game')
const quality={film:{scale:1.25,msaa:0,shutter:.0062,mirror:720,reflect:.75,lod:1.45,grass:1.4,shadow:3072},game:{scale:1,msaa:0,shutter:.0056,mirror:448,reflect:.5},fast:{scale:.72,msaa:0,shutter:.0056,mirror:300,reflect:.36,lod:.72,grass:.70,shadow:1536}}[level]
for(const n of ['ms','mm','lod','grass','shadow','reflect','mirror','scale'])if(opt(n)!==undefined)quality[n]=+opt(n)
quality.trace=args.includes('--trace');quality.draws=args.includes('--draws')
const audioOK=host.open(W,H,auto?1:args.includes('--quiet')?2:0,+(!auto&&!args.includes('--window')),+(!auto&&!args.includes('--quiet')))
log({W,H,audioOK,test,plan,check,level,screenSize})
if(audioOK<0)throw Error('window')
let canvas=createCanvas(W,H),a=canvas.getContext('2d')
function splash(f){a.fillStyle='#12181b';a.fillRect(0,0,W,H);a.textAlign='center';a.fillStyle='#fff4eb';a.font=`600 ${H*.05|0}px Segoe UI`;a.fillText('N O R D S P U R',W*.5,H*.48);a.fillStyle='#c9cdcb';a.font=`${H*.0185|0}px Segoe UI`;a.fillText('Подготовка маршрута   /   30 км',W*.5,H*.56);a.fillStyle='#333b3d';a.fillRect(W*.395,H*.614,W*.21,H*.003);a.fillStyle='#ffb17a';a.fillRect(W*.395,H*.614,W*.21*f,H*.003);host.draw(Buffer.from(a.getImageData(0,0,W,H).data.buffer))}
splash(.04)
const device=native(W,H),gl=device.renderer.getContext()
log(gl.getParameter(gl.RENDERER))
let view=createView(device,W,H,quality),traffic=view.traffic,ui=view.ui
const audio=createAmbience(createAudio())
let slow=1,paused=false,drag=false,px=0,py=0,dirty=false,muted=false,photo=false,prevCam=0,prevHidden=false
function sound(){
 if(!audioOK||muted)return
 for(let j=0;j<6&&host.sound();j++){const samples=audio(k,traffic.heard());host.sound(Buffer.from(samples.buffer,samples.byteOffset,samples.byteLength))}
}
function save(p,b){
 a.putImageData(new ImageData(new Uint8ClampedArray(b.buffer,b.byteOffset,b.byteLength),W,H),0,0)
 fs.writeFileSync(p,canvas.toBuffer(p.endsWith('.jpg')?'image/jpeg':'image/png',95))
}
let timing=[],swapRate=1
// Client rectangle and the centred picture inside it.
function area(){const [w,h]=host.info(),vw=Math.min(w,Math.round(h*W/H)),vh=Math.round(vw*H/W);return [0,0,w,h,(w-vw)>>1,(h-vh)>>1,vw,vh]}
function capture(){view.present(view.shot);return device.read(view.shot)}
function frame(dt,real=dt){
 let t0=performance.now()
 if(k.menu){k.time+=dt;dt=0}
 else{
 k.time+=dt
 if(k.time>k.until)k.message=''
 if(c.camera!==7||k.pilot){
 let n=Math.max(1,Math.ceil(dt*125));for(let j=0;j<n;j++)motion(traffic,dt/n)
 }}
 k.horn=keys.has(72)
 const stats=view.render(dt,real),t1=performance.now()
 let t2=t1
 if(!auto){view.present(null,area());t2=performance.now();host.present(swapRate)}
 let t3=performance.now()
 if(!k.menu)sound()
 if(!auto){
 timing.push([t1-t0,t2-t1,t3-t2,performance.now()-t3])
 if(timing.length>=300){
 let a=timing.length
 log('mean ms',{a,menu:k.menu,cam:c.camera,drawFinalSwapAudio:[0,1,2,3].map(j=>+(timing.reduce((x,v)=>x+v[j],0)/a).toFixed(2)),calls:stats.calls,tris:stats.triangles,workingSet:Math.round(process.memoryUsage().rss/1048576)})
 timing=[]
 }
 }
 if(k.capture){fs.mkdirSync('../Фото',{recursive:true});save('../Фото/Nordspur-'+Date.now()+'.png',capture());k.capture=false;announce('Снимок сохранён в папке «Фото»')}
 return {stats}
}
function start(force=false){
 if(force||dirty)reset(traffic)
 dirty=false;k.menu=0;k.pilot=c.pilot;paused=photo=false;view.resetCam()
}
function choose(prop,delta){
 if(!prop)return
 if(prop==='exit')process.exit(0)
 if(prop==='start'){start();return}
 if(prop==='menu'){k.menu=3-k.menu;view.resetCam();return}
 let list=options[prop]
 if(list)c[prop]=(c[prop]+delta+list.length)%list.length;else c[prop]=!c[prop]
 if(['truck','trailer','paint','lamps','bar','beacon','rims','extras'].includes(prop))view.rebuild()
 if(prop==='place'){dirty=true;reset(traffic);view.resetCam()}
 if(prop==='density'){k.density=c.density;traffic.reset(k)}
 if(prop==='hit'||prop==='blow'){dirty=true;reset(traffic);view.resetCam()}
 if(prop==='job')nav()
 if(prop==='weather'){k.weather=c.weather;k.wipers=c.weather===4||c.weather===5;if(k.menu)k.wet=[0,0,0,.1,.51,1,0,1][k.weather]}
 if(prop==='day'){k.day=c.day;k.lights=c.day===2}
 if(prop==='camera')view.resetCam()
}
function press(n){
 if(n===123){k.capture=true;return}
 if(photo&&(n===27||n===8||n===116||n===80||n===67||n>=49&&n<=56)){press(70);if(n===80)return}
 if(n===27){
 if(k.menu)start()
 else{k.menu=1;view.resetCam();keys.clear();drag=false}
 return
 }
 if(k.menu){
 if(n===13)start()
 if(n===71)choose('menu',1)
 return
 }
 if(n>=49&&n<=56){c.camera=n-49;view.resetCam();return}
 switch(n){
 case 8:reset(traffic);view.resetCam();paused=false;break
 case 9:c.pilot=k.pilot=!k.pilot;if(k.pilot)k.engine=true;announce(k.pilot?'Автопилот включён':'Ручное управление');break
 case 67:choose('camera',1);break
 case 76:k.lights=!k.lights;announce(k.lights?'Ближний свет':'Свет выключен');break
 case 73:k.engine=!k.engine;if(!k.engine)c.pilot=k.pilot=false;announce(k.engine?'Запуск дизеля':'Двигатель остановлен');break
 case 86:k.wipers=!k.wipers;break
 case 81:if(c.camera===7)break;k.left=!k.left;k.right=false;break
 case 69:if(c.camera===7)break;k.right=!k.right;k.left=false;break
 case 90:k.left=k.right=!(k.left&&k.right);break
 case 80:paused=!paused;break
 case 70:
 photo=!photo;paused=photo
 if(photo){prevCam=c.camera;prevHidden=k.hidden;c.camera=7;k.hidden=true}
 else{c.camera=prevCam;k.hidden=prevHidden}
 view.resetCam();break
 case 77:muted=!muted;announce(muted?'Звук выключен':'Звук включён');break
 case 66:c.shake=!c.shake;announce(c.shake?'Качание кабины':'Стабилизированная камера');break
 case 112:k.hidden=!k.hidden;break
 case 113:choose('weather',1);announce(options.weather[c.weather]);break
 case 114:choose('day',1);announce(options.day[c.day]);break
 case 115:slow=slow===1?.25:slow===.25?.1:1;announce('Скорость времени ×'+slow);break
 case 116:choose('place',1);dirty=false;announce(options.place[c.place]);break
 case 123:k.capture=true;break
 case 36:view.resetCam();break
 }
}
function handle(events){
 for(let j=0;j<events.length;j+=3){
 let type=events[j],x=events[j+1],y=events[j+2]
 if(type===-1)process.exit(0)
 if(type===1){keys.add(x);press(x)}
 if(type===2)keys.delete(x)
 if(type===3)view.wheel(x/120)
 if(type===7){drag=false;keys.clear()}
 if(type===8)view.resetCam()
 if(type===4||type===5||type===6){
 x=x*1280/W;y=y*720/H
 if(type===4){ui.hover(x,y);if(drag)view.turn(x-px,y-py)}
 if(type===5){
 let cmd=k.menu?ui.click(x,y):null
 if(cmd){choose(...cmd);if(k.menu)ui.draw(k,c)}
 else drag=true
 }
 if(type===6)drag=false
 px=x;py=y
 }
 }
}
// Compile materials for the main camera, rear views, portals and buildings
// with real depth and shadow targets while the route is being prepared.
const beforePlay=[]
const boot=performance.now()
k.menu=0
if(!auto||check)for(let [n,s] of [1550,6900,9250,14740,18980,24610,500].entries()){
 let events=host.poll()
 for(let j=0;j<events.length;j+=3)if(events[j]===-1)process.exit(0)
 beforePlay.push(...events)
 splash((n+.6)/7)
 reset(traffic,s);view.resetCam()
 let r=view.render(0,1/60)
 if(r.err)throw Error('GPU '+r.err)
}
if(!auto){const r=host.attach();log('swapchain',r,host.info());if(r!==1)throw Error('swapchain '+r)
 const hz=host.info()[6]||60;swapRate=Math.max(1,Math.abs(hz/60-Math.round(hz/60))<.03?Math.round(hz/60):1)}
k.menu=1;view.resetCam();reset(traffic)
log('warmup',performance.now()-boot)
function snap(name,dt=0){
 let f=frame(dt);save(SHOTS+name+'.jpg',capture())
 log(name,{...f.stats,s:k.s,x:k.x,speed:k.speed,truck:c.truck,trailer:c.trailer,cam:c.camera,weather:k.weather,day:k.day,time:k.time})
}
const SHOTS=(opt('out')??'../../tmp/claude/shots')+'/'
async function verify(){
 fs.mkdirSync(SHOTS,{recursive:true})
 snap('menu')
 handle([1,13,0,2,13,0,1,112,0,2,112,0]);snap('first')
 press(50);snap('rear')
 press(51);snap('front')
 if(test==='first')return
 if(test==='operator'){
 const ensure=(ok,m)=>{if(!ok)throw Error(m)}
 Object.assign(c,{weather:2,place:1,pilot:true,day:0,camera:0,density:2});reset(traffic);k.speed=16
 let step=(n=1,dt=.1)=>{for(let i=0;i<n;i++)frame(paused?0:dt*slow,dt)}
 press(113);step();ensure(k.weather===3,'fog');press(113);step(13)
 let damp=k.wet;snap('mistWet');press(113);step(32)
 let wet=k.wet;snap('soaked');ensure(wet>damp&&k.wipers,'rain')
 press(113);step(17);ensure(k.wet<wet,'dry');log('road',{damp,wet,drying:k.wet})
 press(114);press(114);step();ensure(k.lights&&k.night,'night')
 press(115);let start=k.time;step(4);ensure(Math.abs(k.time-start-.1)<.001,'slow')
 press(115);press(115);press(80);let at=k.s;step(4);ensure(at===k.s,'pause');press(80)
 press(66);press(114);press(113);keys.add(88);step();snap('lean');keys.clear();view.turn(330,-34);step();snap('rightMirror')
 press(36);press(56);step();at=k.s;keys.add(87);keys.add(69);step(5);keys.clear();ensure(k.s>at&&k.pilot,'free flight');snap('flyBy')
 press(49);press(70);step();press(27);press(13);ensure(c.camera===0&&!paused,'photo resume')
 press(116);step();ensure(c.place===2,'next');press(8);press(9);keys.add(82);step(9);keys.clear();ensure(k.speed<0,'reverse')
 press(90);press(72);keys.add(72);step();ensure(k.left&&k.right&&k.horn,'hazards');keys.clear();snap('reverse')
 log('operator ok')
 }
 if(test==='endurance'){
 Object.assign(c,{weather:1,day:0,place:2,pilot:true,camera:0,density:2,shake:true,job:5,trailer:0})
 reset(traffic);k.hidden=false
 for(let j=0;j<=1260;j++){
 if(j===420)press(50)
 if(j===840){press(49);choose('weather',4)}
 frame(1/48)
 if(j%105===0)log('continuous',j,k.s,process.memoryUsage())
 await new Promise(resolve=>setImmediate(resolve))
 }}
 if(test==='loop'){
 Object.assign(c,{weather:1,day:0,place:0,pilot:true,camera:0,density:2,shake:true,job:5,trailer:0})
 reset(traffic,0);k.hidden=true
 let last=0,start=k.time,next=150,draw=0,maxMs=[],errors=0,allMs=[]
 for(let j=0;j<25800;j++){
 k.time+=.1
 for(let a=0;a<6;a++)motion(traffic,1/60)
 if(j%13!==0){traffic.update(k,.1);continue}
 let t=performance.now();c.camera=Math.floor(k.s/710)%2
 k.weather=c.weather=[1,4,0,1,7][Math.floor(k.s/6000)]
 k.wipers=k.weather===4
 k.day=c.day=k.s>=18000?1:0
 let stats=view.render(.1,.1);draw++;errors+=stats.err
 let elapsed=performance.now()-t;allMs.push(elapsed);if(elapsed>80)log("long frame",k.s,elapsed)
 await new Promise(resolve=>setImmediate(resolve))
 if(Math.floor(last/200)!==Math.floor(k.s/200))maxMs.push(elapsed)
 if(k.s>next){
 save(SHOTS+'loop'+next+'.jpg',capture());log('km',k.s,'external MB',Math.round(process.memoryUsage().external/1048576),'speed',k.speed,'ram MB',Math.round(process.memoryUsage().rss/1048576),'ms',elapsed)
 next+=1300
 }
 if(k.s<last&&last>29000){log('loop done',{draw,seconds:k.time-start,s:k.s,job:c.job,errors});break}
 last=k.s
 if(!Number.isFinite(k.s)||j>=25790)throw Error('route '+k.s)
 }
 allMs.sort((a,b)=>a-b);log("All frames",{median:allMs[699],p95:allMs[1328],max:allMs.at(-1)});maxMs.sort((a,b)=>a-b); log('Streaming',{count:maxMs.length,median:maxMs[74],p95:maxMs[142],max:maxMs.at(-1)})
 }
 if(test==='borders'||test==='all'){
 for(let [i,s] of [5930,6005,11868,11980,17967,23920,24015,29962,1].entries()){
 Object.assign(c,{weather:1,day:0,place:0,camera:1,shake:false,pilot:true})
 reset(traffic,s);view.resetCam()
 snap('edge'+i+'a',.4);press(49);snap('edge'+i+'b',.07)
 }}
 if(test==='portals'||test==='all'){
 for(let [i,s] of [2014,2045,2068,2390,2415,2444,9220,9262,9289,9640,9674].entries()){
 Object.assign(c,{weather:s>5000?4:0,day:0,place:s>5000?1:0,camera:1,shake:false,pilot:true})
 reset(traffic,s);view.resetCam()
 snap('p'+i+'a',.6);press(49);snap('p'+i+'b',.06)
 }}
 if(test==='scenic'||test==='all'){
 const sequence=[
 [0,0,1,0,1150],[0,1,1,0,1150],[0,2,0,0,3170],[1,1,5,0,6995],[1,0,5,0,6995],[1,6,2,0,8280],[2,1,1,0,13000],[2,0,1,0,16120],[2,2,1,0,16196],[3,0,0,1,21130],[3,2,0,1,21130],[4,0,7,3,25000],[4,1,7,3,25000],[4,1,5,2,25120],[5,1,0,0,2010],[7,2,2,0,14794],[7,1,1,2,14792],[8,5,1,0,15710],[8,2,1,0,15710],[4,1,7,3,25840],[0,1,6,0,1660],[2,3,0,0,13100]]
 k.hidden=true;let old=-1
 for(let [i,[place,camera,weather,day,s]] of sequence.entries()){
 Object.assign(c,{weather,day,place,camera,shake:false,pilot:true,truck:place%3,trailer:place===8?3:place===7?1:place===1?2:place%4})
 reset(traffic,s);view.resetCam()
 if(old!==place)view.rebuild()
 old=place
 k.speed=19
 k.time=27.2
 for(let j=0;j<3;j++)frame(.07)
 if(place===8){k.s=15728.77;k.impact=25;k.speed=0;k.crash=.32;k.pilot=false}
 snap('scene'+i,.03);await new Promise(resolve=>setImmediate(resolve))
 }
 }
 if(test==='garage'||test==='all'){
 k.menu=2;snap('garage');for(let p of ['truck','trailer','paint','rims','lamps','bar','beacon','extras'])choose(p,1);view.turn(-100,-15);snap('newrig');start();press(51);snap('newonroad');press(49);snap('cabitems')
 }
 if(test==='features'||test==='all'){
 function go(place,cam,weather=0,day=0,s,truck=0,trailer=0){
 Object.assign(c,{weather,day,place,truck,trailer,camera:cam,shake:false,pilot:true})
 reset(traffic,s);view.resetCam();view.rebuild();k.hidden=true
 }
 function run(seconds,step=.125){for(let j=0;j<seconds/step;j++)frame(step)}
 go(2,0,1,0,13000);k.hidden=false;press(9);keys.add(87);run(4);keys.delete(87);snap('manual')
 if(k.speed<4)throw Error('manual')
 keys.add(68);run(.33,.033);keys.delete(68);snap('steer')
 press(81);press(76);press(86);keys.add(83);run(1.7);keys.clear();snap('stop')
 if(k.speed>.1||!k.left)throw Error('brake')
 press(73);frame(.12);press(73);press(9);press(112)
 for(let i=0;i<8;i++){press(49+i);snap('cam'+i,.08)}
 press(70);frame(0,.1);view.turn(20,14);view.wheel(2);keys.add(87);frame(0,.2);keys.clear();snap('photo');press(70)
 go(2,0,0,0,15530);for(let truck=0;truck<3;truck++){c.truck=truck;view.rebuild();snap('center'+truck,.02)}
 go(5,0,0,0,2037);k.speed=21;run(3.2);snap('tunnel-in');run(15.4);snap('tunnel-out');run(4);snap('tunnel-sun')
 go(7,1,1,0,14674,2,1);k.speed=22;run(5.5);snap('police');run(2.4);snap('police2');run(6);snap('bypass')
 if(k.s<14844)throw Error('incident')
 go(3,0,0,1,21130,1,0);k.speed=13;c.job=4;nav();k.hidden=false;snap('job');run(6.7);snap('delivery');if(c.job)throw Error('delivery')
 go(8,1,1,0,undefined,1,3)
 for(let j=0;k.crash<0&&j<300;j++){
 if(k.distance<50)c.camera=2
 if(k.distance<30)c.camera=5
 frame(.1)
 }
 if(k.crash<0)throw Error('crash')
 snap('impact');press(51);run(.33,.033);snap('damage');press(49);snap('shards')
 run(1.1);press(55);snap('wreck');log('collision',k.impact)
 go(9,1,0,0,undefined,0,2);run(15);snap('short');if(k.crash<0)throw Error('short')
 go(4,4,0,0,29978);k.speed=15;run(2.6);snap('wrap');if(k.s>50)throw Error('wrap')
 go(1,0,5,0,6950);k.speed=14;run(2.6,.05);snap('wipe1');run(.25,.05);snap('wipe2');run(.3,.05);snap('wipe3');press(50);snap('storm')
 go(0,0,7,3,1180,1,1);snap('dawn');press(50);snap('dawn-out')
 }
 if(test==='perf'||test==='all'){
 await new Promise(resolve=>setImmediate(resolve))
 k.hidden=true;c.shake=false
 for(let [place,cam,w] of [[0,0,1],[2,1,0],[1,0,5],[3,0,0],[4,2,7]]){
 Object.assign(c,{weather:w,place,pilot:true,day:0,camera:cam,density:2});reset(traffic);k.speed=18
 for(let j=0;j<7;j++)frame(.02)
 await new Promise(resolve=>setImmediate(resolve))
 let t=performance.now(),start=t,s0=k.s,dt=[],err=0,steps=96
 for(let j=0;j<steps;j++){
 err+=frame(1/40).stats.err;let n=performance.now();dt.push(n-t);t=n
 }
 dt.sort((a,b)=>a-b)
 log('bench',{place,cam,w,steps,s0,s:k.s,ms:t-start,fps:steps*1000/(t-start),p50:dt[48],p95:dt[91],max:dt[95],err})
 }
 }
 
 if(test==='tour'||test==='all'){
 const shots=[[0,1,0,0,0],[1,5,0,1,2],[2,0,0,2,1],[3,0,1,0,3],[4,7,3,1,2],[5,1,0,0,0,2180],[6,6,0,2,3],[7,2,0,2,0,14736],[1,4,0,1,1,7170],[4,1,2,0,3],[0,3,0,2,2],[0,0,0,1,1,1150],[2,0,2,0,0,12900],[0,0,0,0,0,3180],[1,1,0,2,1,8300]]
 for(let [i,[place,weather,day,truck,trailer,s]] of shots.entries()){
 Object.assign(c,{place,weather,day,truck,trailer,pilot:true,shake:false});reset(traffic,s);view.rebuild();k.speed=17
 for(let j=0;j<3;j++)frame(.08)
 press(49);snap('tour'+i+'a',.017);press(50);snap('tour'+i+'b',.017);await new Promise(resolve=>setImmediate(resolve))
 }
 }

}
// Scripted captures: JSON list of {name,s,place,cam,weather,day,truck,trailer,speed,frames,dt,every,angle,elev,zoom,menu,set}
async function shoot(){
 fs.mkdirSync(SHOTS,{recursive:true});const list=JSON.parse(fs.readFileSync(plan,'utf8'));let rig=''
 for(const q of list){
  Object.assign(c,{weather:q.weather??1,day:q.day??0,place:q.place??0,truck:q.truck??0,trailer:q.trailer??0,camera:q.cam??0,density:q.density??2,shake:q.shake??false,pilot:q.pilot??true,job:q.job??0,look:q.look},q.set)
  const key=[c.truck,c.trailer,c.paint,c.rims,c.lamps,c.bar,c.beacon,c.extras].join();if(key!==rig){view.rebuild();rig=key}
  k.menu=q.menu??0;k.hidden=q.hud===undefined?true:!q.hud;reset(traffic,q.s);view.resetCam();k.speed=q.speed??19;k.time=q.time??27.2;if(q.wet!==undefined)k.wet=q.wet;if(q.x!==undefined)k.x=q.x;k.probe=q.probe
  if(q.angle||q.elev)view.turn(-(q.angle||0)/.004,-(q.elev||0)/.0035);if(q.zoom)view.wheel(q.zoom)
  const n=q.frames??24,dt=q.dt??1/60;for(const x of q.keys??[])keys.add(x)
  let t=performance.now(),ms=[],err=0;
  for(let j=0;j<n;j++){if(view.trace&&j===24)Object.assign(view.trace,{cpu:{},gpu:{},n:0,wait:[]})
  const f=frame(dt,dt);err+=f.stats.err||0;const u=performance.now();ms.push(u-t);t=u;if(q.every&&j%q.every===q.every-1)save(SHOTS+q.name+'-'+Math.floor(j/q.every)+'.jpg',capture());if(j%4===3)await new Promise(r=>setImmediate(r))
   if(view.draws&&j===Math.min(24,n>>1))for(const k in view.draws)delete view.draws[k];if(view.draws&&j===n-1)for(const [p,o] of Object.entries(view.draws)){const f=n-1-Math.min(24,n>>1),e=Object.entries(o).sort((a,b)=>b[1][1]-a[1][1]);log(q.name,'draws',p,'на кадр',(e.reduce((a,b)=>a+b[1][0],0)/f).toFixed(1),(e.reduce((a,b)=>a+b[1][1],0)/f).toFixed(2)+'мс',e.slice(0,40).map(([k,v])=>k+' '+(v[0]/f).toFixed(1)+'/'+(v[1]/f*1000|0)).join(' | '))}
   if(j===n-1&&args.includes('--census'))log(q.name,'census',view.census())
   if(j===n-1){save(SHOTS+q.name+'.jpg',capture());ms.sort((a,b)=>a-b);log(q.name,{ms:+ms[ms.length>>1].toFixed(1),...f.stats,s:+k.s.toFixed(2),x:+k.x.toFixed(2),speed:+k.speed.toFixed(1),crash:k.crash,err})}}
  keys.clear()
 }
}
// Acceptance run of the shipped build: five districts, cabin and chase view, real time, real swap chain.
async function inspect(){
 const out=opt('out')??'../../check';fs.mkdirSync(out,{recursive:true})
 const r=host.attach();if(r!==1)throw Error('swapchain '+r)
 const secs=+(opt('seconds')??8),scenes=[],errors=[]
 const tours=[['Альпы',0,500,1,0,0,0],['Фьорд',1,6850,5,0,1,2],['Автобан А42',2,13000,0,0,2,1],['Деревня',3,19100,0,1,0,3],['Порт',4,25000,7,3,1,2]]
 let id=0
 for(const [region,place,s,weather,day,truck,trailer] of tours)for(const camera of [0,1]){
  Object.assign(c,{place,weather,day,truck,trailer,camera,density:2,shake:true,pilot:true,job:0});k.menu=0;k.hidden=true
  reset(traffic,s);view.rebuild();view.resetCam();k.speed=19;const from=k.s;let last=performance.now(),t0=0,frames=0,ms=[],err=0,stats
  while(true){
   host.poll();const now=performance.now(),raw=now-last,dt=Math.min(.09,raw/1000);last=now
   stats=frame(dt,dt).stats;view.present(null,area());host.present(0);err+=stats.err||0
   frames++;if(frames===90)t0=performance.now()
   if(frames>90){ms.push(raw);if(performance.now()-t0>secs*1000)break}
   if(frames%4===0)await new Promise(r=>setImmediate(r))
  }
  const span=performance.now()-t0
  // The hub is measured with cab sway off, on the same frame that is saved.
  if(camera===0){c.shake=false;stats=frame(0,1/60).stats;c.shake=true}
  const shot=`${++id}-${['alps','fjord','a42','village','port'][place]}-${camera?'outside':'cab'}.jpg`
  save(out+'/'+shot,capture());ms.sort((a,b)=>a-b);const q=p=>+ms[Math.min(ms.length-1,Math.floor(ms.length*p))].toFixed(2)
  const move=(k.s-from+30000)%30000;if(err)errors.push(`${region}: GL ${err}`);if(move<40)errors.push(`${region}: машина не едет (${move.toFixed(1)} м)`);if(camera===0&&Math.abs(stats.hub)>1e-6)errors.push(`${region}: ступица ${stats.hub}`)
  scenes.push({region,camera:options.camera[camera],weather:options.weather[weather]+' / '+options.day[day],seconds:+(span/1000).toFixed(2),frames:ms.length,avg_fps:+(ms.length/span*1000).toFixed(1),p95_ms:q(.95),p99_ms:q(.99),max_ms:+ms.at(-1).toFixed(2),shot,meters:+move.toFixed(1),calls:stats.calls,triangles:stats.triangles,...(camera===0?{hub_x:+stats.hub.toFixed(9)}:{})})
  log('check',scenes.at(-1))
 }
 const text=fs.readFileSync('run.log','utf8');for(const l of text.split('\n'))if(/^ERROR/.test(l))errors.push(l.slice(0,200))
 fs.writeFileSync(out+'/result.json',JSON.stringify({game:'Nordspur (Three.js), Claude Max',version:'2.0.0',resolution:W+'x'+H,vsync:false,fps_limit:0,quality:level,gpu:gl.getParameter(gl.RENDERER),errors,scenes},null,1))
 if(errors.length)throw Error(errors.join('\n'))
}
const fail=e=>{log(e.stack);process.exit(1)}
if(check!==undefined){inspect().then(()=>{log('DONE');process.exit(0)}).catch(fail)}
else if(plan){shoot().then(()=>{log('DONE');process.exit(0)}).catch(fail)}
else if(test){verify().then(()=>{log('DONE');process.exit(0)}).catch(e=>{log(e.stack);process.exit(1)})}
else{
 let last=performance.now(),rolling=[]
 function loop(){
 let now=performance.now(),dt=Math.min(.09,(now-last)/1000);last=now
 if(beforePlay.length)handle(beforePlay.splice(0))
 handle(host.poll())
 if(k.capture)log('photo',{s:k.s,speed:k.speed,truck:c.truck,trailer:c.trailer,cam:c.camera,menu:k.menu})
 if(!k.menu&&!paused&&(keys.has(87)||keys.has(83))&&c.camera!==7){
 rolling.push(now)
 }else if(rolling.length){
 if(rolling.length>10)log('drive',{frames:rolling.length-1,elapsed:rolling.at(-1)-rolling[0],fps:1000*(rolling.length-1)/(rolling.at(-1)-rolling[0]),s:k.s,speed:k.speed,cam:c.camera})
 rolling=[]
 }
 frame(paused?0:dt*slow,dt)
 setImmediate(loop)
 }
 loop()
}
