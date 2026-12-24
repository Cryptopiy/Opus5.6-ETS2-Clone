// NORDLINE 2.0 — цикл игры, вождение, подвеска, трафик, удары, камеры, звук, меню
import {T,S,R,cam,V,$,pi,sin,cos,abs,min,max,floor,hypot,exp,clamp,mix,smooth,rand,noise,suns,gFog,gSun,gSunC,gMisc,gTun,gTunX,gTunY,manager,group,obj,box,mat,basic,mergeGroup,dispose,road,Y,angle,grade,point,pose,zone,multi,lane,edge,tunnels,bridge,inTun,pbr} from './core.js'
import {sky,st,W as WX,sunDir,invalidate} from './sky.js'
import * as post from './post.js'
import {wet,reflT,reflM,plane4,reflOn,roadMat,groundMat,streamMountains,massif,water,land} from './terrain.js'
import {updateFlora} from './flora.js'
import {stream,tiles,animate,clock as anim,night} from './tile.js'
import {makeTractor,makeTrailer,loads,carPaint,carModel,lorryModel,lampsOf,autoGlass} from './vehicles.js'
import {makeCab,dials,glowLevel,mirrors,mirCams,sceneCopy,GU,eye,driver} from './cab.js'
import {audioStart,updateSound,hitSound,audioState,record} from './sound.js'
let s=420,x=2,yaw=0,v=0,t=0,mode=1,hour=0,weather=0,wetK=0,snowK=0,region=0,auto=false,engine=true,gear=1,rpm=600,signal=0,wiper=true,steer=0,lights=true,aim=0,pitch=0,zoom=1,zoomTo=1,slow=1,freeSpeed=10,hide=false,paused=false,shake=true,goal=0,density=2,variant=0,kind=0,acc=0,art=0,inside=0,rain=0,flash=0,spin=0,brake=false,thr=0,shiftT=0
const controls={},keys={},opts=[
 ['place','Участок','Альпы|Фьорд|Автобан|Деревня|Порт|Тоннель|ДТП, объезд|Краш-тест, 450 м|Краш-тест, 180 м|Виадук'],
 ['sky','Погода','Солнце|Облака|Пасмурно|Туман|Морось|Гроза|Снег|После дождя'],['hour','Свет','День|Закат|Ночь|Рассвет'],
 ['truck','Тягач','Vela 540|Runa 460|Kask 610'],['load','Полуприцеп','Тент|Цистерна|Контейнер|Сталь на трале'],['paint','Цвет','Балтика|Медь|Фарфор|Кармин|Графит'],
 ['traffic','Движение','Пусто|Редкое|Обычное|Плотное'],['camera','Камера','Кабина|Погоня|Передняя|Колесо|Крыша|Обочина|Облёт|Свободная'],['job','Задание','Свободная езда|Доставка, 2 км|Доставка, 5 км'],
 ['cspeed','Скорость удара','30 км/ч|60 км/ч|90 км/ч'],['cangle','Угол удара','Лоб|Смещение 40 %|Касательный 30°'],['gfx','Графика','Игра|Съёмка|Быстро']]
for(let [id,name,list] of opts){let l=document.createElement('label');l.append(name);let e=controls[id]=document.createElement('select');for(let a of list.split('|'))e.add(new Option(a));l.append(e);$('fields').append(l)}
for(let [id,name] of Object.entries({rim:'Тёмные диски',lamp:'Верхние фары',bar:'Защитная дуга',beacon:'Маячки',stuff:'Вещи в салоне',pilot:'Автопилот'})){let l=document.createElement('label'),e=controls[id]=document.createElement('input');e.type='checkbox';e.checked=['lamp','stuff'].includes(id);l.append(e,name);$('garage').append(l)}
controls.traffic.selectedIndex=2;controls.cspeed.selectedIndex=2
const opt=id=>controls[id].selectedIndex,on=id=>controls[id].checked,colors=[0x0d3d55,0x8f4322,0xdfddd2,0x6f120e,0x1d2023]
// ---- автопоезд: неподрессоренная часть, рама с кабиной, полуприцеп
const truck=group(S),sprung=group(truck),shell=group(sprung),cab=group(sprung),trailer=group(S),tSprung=group(trailer),body=group(tSprung),cargo=group(tSprung)
let rig,trl,room,paintM
const lay=(o,n)=>o.traverse(m=>m.layers.set(n))
for(let l of suns)l.layers.enableAll()
function makeTruck(){
 for(let o of [shell,cab,body,cargo]){dispose(o);o.clear()}for(let c of [...truck.children])if(c!=sprung)truck.remove(c);for(let c of [...trailer.children])if(c!=tSprung)trailer.remove(c)
 paintM=carPaint(colors[opt('paint')],.27,.35);rig=makeTractor(shell,{v:variant,paint:paintM,rim:on('rim'),lamp:on('lamp'),bar:on('bar'),beacon:on('beacon')})
 for(let w of rig.wheels)truck.add(w.a)
 trl=makeTrailer(body,cargo,{kind,rim:on('rim')});for(let w of trl.wheels)trailer.add(w.a)
 room=makeCab(cab,{v:variant,stuff:on('stuff')});room.wheel.parent.userData.z0=room.wheel.parent.position.z;cabCrush.list=null;cabCrush.d=0;lay(truck,2);cab.traverse(o=>o.layers.set(1));crush.reset()
}
// ---- деформация: вершины кабины сминаются по плоскости препятствия
// салон: панель, стойки и стекло уходят назад, на водителя
const cabCrush={list:null,d:0,apply(depth,side){let am=clamp((depth-.42)*.62,0,.50);if(am<=this.d+.008)return;if(!this.list){this.list=[];cab.updateMatrixWorld(true);let inv=cab.matrixWorld.clone().invert();cab.traverse(o=>{if(o.isMesh&&!room.wheel.getObjectById(o.id)&&o.geometry.attributes.position.count>3)this.list.push([o,(o.geometry=o.geometry.clone()).attributes.position.array.slice(),new T.Matrix4().multiplyMatrices(inv,o.matrixWorld)])})}this.d=am;let v=V();for(let [o,p,m] of this.list){let A=o.geometry.attributes.position.array,mi=m.clone().invert();for(let i=0;i<p.length;i+=3){v.set(p[i],p[i+1],p[i+2]).applyMatrix4(m);let k=smooth((-.28-v.z)/.55)*(side?clamp(.5-v.x*side*.5,.25,1):1),w=noise(v.x*3+7,v.y*4)-.5;v.z+=am*k*(.85+.5*w);v.y+=am*k*(.32*(noise(v.x*2.3,v.z*3+4)-.5)+.10);v.x+=am*k*.22*(noise(v.y*3+9,v.x*2)-.5);v.applyMatrix4(mi);A[i]=v.x;A[i+1]=v.y;A[i+2]=v.z}o.geometry.attributes.position.needsUpdate=true;if(am>.06&&!o.material.isShaderMaterial)o.geometry.computeVertexNormals()}
 let w=room.wheel.parent;w.position.z=w.userData.z0+am*.42;w.rotation.x=-.60-am*.35;w.rotation.y=(side||.3)*am*.35}}
const crush={list:null,d:0,reset(){this.list=null;this.d=0;for(let o of rig.wheels)o.dx=o.dy=o.rz=0},
 apply(depth,n,off){ // depth, м; n — нормаль стены в осях тягача (x,z); off — граница перекрытия по X
  if(!this.list){this.list=[];rig.front.traverse(o=>{if(o.isMesh){let a=o.geometry.attributes.position;this.list.push([a,a.array.slice(),o])}})}
  if(depth<this.d+.012)return;this.d=depth;let f0=-1.42
  for(let [a,p,o] of this.list){let A=a.array;for(let i=0;i<p.length;i+=3){let X=p[i],YY=p[i+1],Z=p[i+2],hit=n.z*(Z-f0)+n.x*(X-(n.x>0?-1.25:1.25)),lat=n.x?1:smooth((off-X)/.35+.5),ht=1-smooth((YY-1.9)/2.2)*.55,D=depth*lat*ht,in_=D-hit;if(in_>-.25){let k=in_>0?in_+.12*D:smooth((in_+.25)/.25)*.12*D,w=noise(X*3.1+7,YY*2.7)-.5,w2=noise(YY*5+Z*3,X*4+3)-.5;A[i]=X+n.x*k*.7+w2*k*.42+Math.sign(X)*k*.10;A[i+1]=YY+w*k*.36+k*.05*(YY>2?1:-1);A[i+2]=Z+n.z*k*(.92+.35*w)}}
   a.needsUpdate=true;if(depth>.05)o.geometry.computeVertexNormals()}
 }}
// ---- трафик
const cars=[],colorsC=[0x6f1a14,0x18283e,0xb9b8b4,0x55595d,0x26282a,0x8d9498,0x34463c,0xe0dfda]
const sprayT=new T.CanvasTexture((()=>{let c=document.createElement('canvas');c.width=c.height=64;let g=c.getContext('2d'),r=g.createRadialGradient(32,32,2,32,32,32);r.addColorStop(0,'rgba(255,255,255,.55)');r.addColorStop(.5,'rgba(255,255,255,.18)');r.addColorStop(1,'rgba(255,255,255,0)');g.fillStyle=r;g.fillRect(0,0,64,64);return c})())
// частицы: брызги, пыль, дым, искры — один буфер
const PN=1400,pp=new Float32Array(PN*3),pd=new Float32Array(PN*4),pv=new Float32Array(PN*3),pl=new Float32Array(PN*3);let pi_=0
const pg=new T.BufferGeometry();pg.setAttribute('position',new T.BufferAttribute(pp,3));pg.setAttribute('d',new T.BufferAttribute(pd,4))
const pm=new T.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{t:{value:sprayT},col:{value:new T.Color()},h:{value:900}},vertexShader:'attribute vec4 d;varying vec4 vd;uniform float h;void main(){vd=d;vec4 m=modelViewMatrix*vec4(position,1.);gl_Position=projectionMatrix*m;gl_PointSize=min(d.x*h/max(-m.z,.3),420.)*step(.001,d.y);}',fragmentShader:'uniform sampler2D t;uniform vec3 col;varying vec4 vd;void main(){float a=texture2D(t,gl_PointCoord).a*vd.y;vec3 c=vd.z>.5?vec3(14.,6.,1.5)*vd.w:col*vd.w;gl_FragColor=vec4(c,vd.z>.5?step(.3,a)*vd.y:a);}'})
const parts=new T.Points(pg,pm);parts.frustumCulled=false;parts.renderOrder=950;S.add(parts)
function puff(p,vel,size,alpha,life,kind=0,tone=1,grow=2){let i=pi_=(pi_+1)%PN;pp.set([p.x,p.y,p.z],i*3);pv.set(vel,i*3);pd.set([size,alpha,kind,tone],i*4);pl.set([life,life,grow],i*3)}
function stepParts(dt){for(let i=0;i<PN;i++){if(pl[i*3]<=0){pd[i*4+1]=0;continue}pl[i*3]-=dt;let spark=pd[i*4+2]>.5;pv[i*3+1]-=dt*(spark?9.8:pl[i*3+2]>2.5?-.5:2.2);let dr=exp(-dt*(spark?.4:1.7));for(let k=0;k<3;k++){pv[i*3+k]*=dr;pp[i*3+k]+=pv[i*3+k]*dt}if(!spark){pd[i*4]+=dt*pl[i*3+2];pd[i*4+1]*=exp(-dt*2.2/pl[i*3+1])}if(pl[i*3]<=0)pd[i*4+1]=0}pg.attributes.position.needsUpdate=pg.attributes.d.needsUpdate=true}
// обломки
const DN=260,debM=[mat(0x9fb4ba,.08,.1),mat(0x16181a,.6),carPaint(0x0d3d55),mat(0x9c9b96,.95)],deb=debM.map((m,k)=>{let g=k==0?new T.BoxGeometry(.020,.006,.017):k==1?new T.BoxGeometry(.09,.02,.13):k==2?new T.BoxGeometry(.16,.01,.11):new T.DodecahedronGeometry(.06,0);let o=new T.InstancedMesh(g,m,DN);o.frustumCulled=false;o.castShadow=true;o.count=0;S.add(o);return o}),ds=[]
function burst(p,n,k,sp,dir){for(let i=0;i<n;i++)ds.push({k,p:p.clone().add(V((rand(i+t)-.5)*1.6,(rand(i+3)-.3)*1.2,(rand(i+5)-.5)*.5)),v:dir.clone().multiplyScalar(rand(i+9)*sp).add(V((rand(i+11)-.5)*sp*.8,rand(i+13)*sp*.55,(rand(i+15)-.5)*sp*.8)),a:V(rand(i)*6,rand(i+1)*6,rand(i+2)*6),w:(rand(i+7)-.5)*24,s:.5+rand(i+21)*1.6,rest:false});while(ds.length>DN*3)ds.shift()}
const dm=new T.Matrix4(),dq=new T.Quaternion(),de=new T.Euler()
function stepDebris(dt){let c=[0,0,0,0];for(let o of ds){if(!o.rest&&dt){o.v.y-=9.8*dt;o.p.addScaledVector(o.v,dt);o.a.x+=o.w*dt;o.a.z+=o.w*.6*dt;let g=Y(-o.p.z)+.02;if(o.p.y<g){o.p.y=g;o.v.multiplyScalar(.42);o.v.y=abs(o.v.y)*.5;o.w*=.5;if(o.v.lengthSq()<.12){o.rest=true;o.a.x=0;o.a.z=0}}}if(c[o.k]<DN)deb[o.k].setMatrixAt(c[o.k]++,dm.compose(o.p,dq.setFromEuler(de.set(o.a.x,o.a.y,o.a.z)),V(o.s,o.s,o.s)))}deb.forEach((m,k)=>{m.count=c[k];m.instanceMatrix.needsUpdate=true})}
function dentCar(a,rel){let dep=min(.95,rel*.05+.05),side=a.k*(v>=0?1:-1)>0?1:-1,L0=a.long?a.L:2.3,xo=clamp((x-a.l)*a.k,-.8,.8);a.b.traverse(o=>{if(!o.isMesh||o.material.transparent&&o.material!=autoGlass)return;if(!o.userData.dented){o.geometry=o.geometry.clone();o.userData.dented=1}let p=o.geometry.attributes.position,A=p.array,f0=a.k>0?L0:-(a.long?a.F:2.3);for(let i=0;i<A.length;i+=3){let X=A[i],yy=A[i+1],Z=A[i+2],h=a.k>0?f0-Z:Z-f0,lat=1-smooth((abs(X-xo)-.55)/.8)*.75,D=dep*lat*(a.long?.6:1);if(h<D*2.2){let k=(1-h/(D*2.2))**1.5*D,w=noise(X*5+3,yy*5)-.5,w2=noise(Z*7,yy*6+X*3)-.5;A[i+2]+=(a.k>0?-1:1)*k*(.95+w*.5);A[i+1]+=k*(.22*w+.16*(yy>.7?1:-.2));A[i]+=k*w2*.5+Math.sign(X)*k*.10}}p.needsUpdate=true;o.geometry.computeVertexNormals()})}
function traffic(){
 cars.forEach(a=>S.remove(a.o));cars.length=0
 for(let i=0;i<density*12;i++){let o=group(S),b=group(o),k=i%2?-1:1,l=i%7==0||i%7==4&&density>2,ty=[0,5,2,1,4,3,1,2,5,0,4][(i*3+1)%11];l?lorryModel(b,i):carModel(b,ty,colorsC[(i*5)%8])
  let offset=52+floor(i/2)*1180/(density*6)+rand(i)*18-(i>=density*8?1180:0);if(offset<44)offset=min(offset,-58)
  cars.push({o,b,k,long:l,L:l?9.8:2.3,F:l?7:2.3,q:s+offset,speed:l?17:20+rand(i)*9,fast:i%4>=2&&!l,m:l?26:1.5,sp:0,r:0,off:0,spinV:0})}
}
// ---- стена краш-теста
const wall=group(S),wallM=pbr('concrete_wall_008',{color:0xc4cad4},.42);let wallG=[];{for(let j=0;j<4;j++){let g=new T.BoxGeometry(1.86,2.7,1.5,22,32,18),p=g.attributes.position,n=g.attributes.normal,u=g.attributes.uv;for(let i=0;i<p.count;i++){let x=p.getX(i),y=p.getY(i),z=p.getZ(i),e=[abs(x)-.93,abs(y)-1.35,abs(z)-.75].map(v=>max(0,v+.07));let c=hypot(...e);if(c>.07){let k=.07/c;x=Math.sign(x)*(.86+max(0,abs(x)-.86)*k);y=Math.sign(y)*(1.28+max(0,abs(y)-1.28)*k);z=Math.sign(z)*(.68+max(0,abs(z)-.68)*k)}if(z>.6&&y<-.9)z+=smooth((-.9-y)/.45)*.16;p.setXYZ(i,x,y,z);u.setXY(i,abs(n.getX(i))>.5?z+j*.37:x+j*2.1,abs(n.getY(i))>.5?z:y)}g.computeVertexNormals();let b=new T.Mesh(g,wallM);b.position.set((j-1.5)*1.9,1.35,0);b.castShadow=b.receiveShadow=true;b.userData.keep=1;wall.add(b);wallG.push([b,p.array.slice()])}let st1=mat(0xe2a21a,.6),st2=mat(0x17181a,.6);for(let m of [st1,st2]){m.polygonOffset=true;m.polygonOffsetFactor=-6;m.polygonOffsetUnits=-60}for(let j=0;j<16;j++){let g=new T.PlaneGeometry(.47,.34,8,6),b=new T.Mesh(g,j%2?st1:st2);b.position.set(-3.6+j*.48,2.32,.772);b.receiveShadow=true;b.userData.keep=1;wall.add(b);wallG.push([b,g.attributes.position.array.slice()])}mergeGroup(wall)}
// выкрашивание бетона в месте удара
function spall(px,e){for(let [b,o] of wallG){let a=b.geometry.attributes.position.array;for(let i=0;i<o.length;i+=3){let X=o[i]+b.position.x,Yy=o[i+1]+b.position.y,x=X-px,y=Yy-1.25,z=o[i+2]+b.position.z;a[i]=o[i];a[i+1]=o[i+1];a[i+2]=o[i+2];if(z>.3&&e>0){let r=hypot(x*.75,y),n=noise(X*9+40,Yy*9)+.5*noise(X*23+90,Yy*21),k=smooth((1.25*e+.25-r+n*.5)/.35);a[i+2]-=k*(.05+.16*e*n)}}b.geometry.attributes.position.needsUpdate=true;b.geometry.computeVertexNormals()}}
let crash=null
const WALL_S=16950
function setupCrash(){let a=opt('cangle');crash={mode:a,v0:[30,60,90][opt('cspeed')]/3.6,phase:0,t:0,d:0,peak:0,g:0,vx:0,wy:0,cz:0,cv:0,cx:0,rx:0,rv:0,ry:0,done:false};wall.visible=true;spall(0,0);let u=5.1
 if(a==0)pose(wall,WALL_S,u);else if(a==1){pose(wall,WALL_S,u-3.3-1.25+1.0);}else{pose(wall,WALL_S+1.5,u+1.5);wall.rotateY(-pi/3)}
 crash.n=a==2?V(sin(-pi/3)*-1,0,cos(pi/3)):V(0,0,1);let l=hypot(crash.n.x,crash.n.z);crash.n.multiplyScalar(1/l)}
const head=[-1,1].map(k=>{let h=new T.SpotLight(0xfff0d8,0,190,.50,.65,1.25);h.layers.enableAll();h.castShadow=false;S.add(h,h.target);h.k=k;return h})
const street=Array.from({length:6},()=>{let l=new T.PointLight(0xffcf98,0,34,1.6);l.layers.set(0);l.layers.enable(2);l.layers.enable(3);S.add(l);return l}),cop=new T.PointLight(0x1676ff,0,34,1.5);cop.layers.enableAll();S.add(cop)
const cabL=new T.PointLight(0xffd9a8,0,2.6,1.6);cabL.layers.enableAll();S.add(cabL)
let track=V(),delay=0,msg='',started=false,dirty=true,frames=0,cutF=true
const note=a=>{msg=a;delay=3}
function view(n){mode=n;controls.camera.selectedIndex=n-1;aim=pitch=0;zoom=zoomTo=1;cutF=true;post.eye.snap();track.copy(crash?(crash.mode==0?point(WALL_S-5,-5.4,2.3):crash.mode==1?point(WALL_S-3,-8.5,3.2):point(WALL_S+13,-8.2,3.4)):point(s+46,edge(s+46)+1.6,1.9));if(n==8){cam.position.copy(point(s+12,x+6,3));aim=angle(s)+pi-.39;pitch=-.089}}
// ---- вождение
const mass=()=>7.6+6.4+loads[kind]*.82
const gears=[11.7,9.2,7.1,5.6,4.4,3.45,2.7,2.1,1.65,1.29,1,.79],fin=2.85,Rw=.522
const sus={h:0,hv:0,p:0,pv:0,r:0,rv:0,th:0,thv:0,tp:0,tpv:0,tr:0,trv:0}
const bump=(q,u)=>{let r=bridge(q)&&(q%40)<.35?.012:0;return (noise(q*.55,u*.8)-.5)*.018+(noise(q*2.3,u*2+9)-.5)*.007+(noise(q/23,floor(u/2))-.5)*.03+r}
function spring(o,k,target,f,z,dt){let n=max(1,Math.ceil(dt/.008)),h=dt/n,w=2*pi*f;for(let i=0;i<n;i++){o[k+'v']+=(-w*w*(o[k]-target)-2*z*w*o[k+'v'])*h;o[k]+=o[k+'v']*h}}
function drive(dt){
 let u=lane(s),high=multi(s)>.6,pass=s>14540&&s<14790;if(pass)u-=3.9*smooth((s-14540)/75)*smooth((14790-s)/65);if(crash)u=5.1
 let input=Number(keys.KeyD||keys.ArrowRight||false)-Number(keys.KeyA||keys.ArrowLeft||false),gas=keys.KeyW||keys.ArrowUp,stop=keys.KeyS||keys.ArrowDown
 let curve=abs(angle(s+30)-angle(s)),target=crash?crash.v0:region==3?14:high?24.5:min(22,max(14,24-curve*26))
 if(rain>.5||weather==6)target*=crash?1:.86
 for(let a of cars){
  if(a.q-s>590)a.q-=1180;if(a.q-s<-590)a.q+=1180
  let j=multi(a.q),l=a.k*(lane(a.q)-(a.fast?j*3.98:0));if(a.k==1)l=mix(l,2.19,smooth((a.q-14546)/55)*smooth((14808-a.q)/73))
  a.l=l+a.off;let sp=a.speed*(zone(a.q)==3?.57:zone(a.q)<2?.86:1)
  for(let b of cars){let g=(b.q-a.q)*a.k;if(a.k==b.k&&g>0&&g<48&&abs(l-b.l)<1.9)sp=min(sp,max(0,(b.cur??b.speed)+(g-a.F-b.L-8)*.6))}
  if(!crash&&a.k==1&&abs(l-x)<2.2){if(a.q<s&&a.q>s-60)sp=min(sp,max(0,v+(s-a.q-42-a.F)*.5));if(a.q>s&&a.q<s+90)target=min(target,max(0,(a.cur??sp)+(a.q-s-a.L-14)*.30))}
  if(a.stun>0){a.stun-=dt;sp=0}
  a.cur=mix(a.cur??sp,sp,1-exp(-dt*(sp<(a.cur??sp)?2.6:.8)));a.brk=sp<(a.cur??sp)-1;a.q+=dt*a.k*a.cur
  // столкновение по габаритам
  if(!crash&&abs(a.l-x)<(a.long?2.35:2.1)){let gap=(a.q-s)-(a.k>0?a.L+1.5:a.F+1.5),rel=v-a.k*a.cur;if(gap<0&&a.q-s>-1&&rel>.5){let M=mass(),dv=rel*(1+.15)*a.m/(M+a.m);v=max(0,v-dv);a.cur=clamp(a.k*(a.k*a.cur+rel*1.15*M/(M+a.m)),-30,34);if(a.k<0){a.cur=0;a.q=s+a.F+1.6}else a.q=s+a.L+1.55;a.stun=6;a.spinV=(a.l-x)*rel*.05;a.off+=Math.sign(a.l-x||1)*min(1.4,rel*.05);hitSound(clamp(rel/14,.2,1));sus.pv-=dv*.03;let p=truck.localToWorld(V(clamp(a.l-x,-1,1),1,-1.5));burst(p,min(60,12+rel*4),0,3+rel*.3,V(0,.4,0));burst(p,min(24,4+rel),1,3+rel*.3,V(0,.4,0));if(rel>5)crush.apply(min(.6,rel*rel*a.m/M*.012),V(0,0,1),a.l<x?0:9);if(rel>1.5)dentCar(a,rel);note('Столкновение, '+Math.round(rel*3.6)+' км/ч')}}
  a.r+=a.spinV*dt;a.spinV*=exp(-dt*1.6)
  pose(a.o,a.q,a.l);if(a.k<0)a.o.rotateY(pi);a.o.rotateY(a.r);a.o.position.y+=bump(a.q,a.l)*.6;a.b.rotation.x=clamp((a.cur-sp)*.008,-.03,.03);{let D=a.o.position.distanceTo(cam.position),f=D>75?2:D>38?1:0;if(f!=a.lod){a.lod=f;for(let m of a.b.children){if(!m.isMesh)continue;let t=m.material,big=t.type=='MeshPhysicalMaterial'||t.userData.dyn||t.transparent||t.type=='MeshBasicMaterial'||t.map||t.vertexColors&&t.roughness>.7;m.castShadow=t!=autoGlass&&!t.transparent&&(f==0||f==1&&t.type=='MeshPhysicalMaterial'||a.long&&f<2);m.visible=f<2||(a.long?!t.transparent||t==autoGlass:t.customProgramCacheKey()=='paint'||t==autoGlass||t.userData.dyn||t.vertexColors&&t.roughness>.7||t.type=='MeshBasicMaterial'&&!t.transparent&&!t.map)}}}a.o.visible=!crash&&abs(a.q-s)<580&&!(mode==2&&a.o.position.distanceTo(cam.position)<(a.long?14:8))
  if((wetK>.25)&&a.cur>8&&abs(a.q-s)<120&&!inside&&rand(t*91+a.q)<dt*48*wetK)for(let k of [-.7,.7]){let p=point(a.q-a.k*(a.L-.2),a.l+k,.25);puff(p,[(rand(t+k)-.5)*1.4,1.1+rand(t*3+k),-a.k*a.cur*.35],a.long?.9:.55,.20*wetK,1.1,0,.9,2.2)}
 }
 if(mode==8&&!auto){input=0;gas=stop=false}
 thr=auto?clamp((target-v)*.55+max(0,sin(grade(s))*4)):gas?1:0;let br=auto?clamp((v-target-.7)*.35):stop?.72:0;if(keys.Space)br=1;if(!engine)thr=0;brake=br>.05
 // тяга через передачи, сопротивление, масса состава
 let M=mass(),gmax=1;if(shiftT>0)shiftT-=dt;let wr=v/Rw*60/2/pi*fin;rpm=engine?max(600,wr*gears[gear-1]):0
 if(engine&&shiftT<=0){if(rpm>(thr>.85?1750:1420)&&gear<12){gear++;shiftT=.55;hitSound(0,'shift')}else if(rpm<940&&gear>1&&v>.5){gear--;shiftT=.35;hitSound(0,'shift')}else if(v<.8)gear=1}
 let tq=[2650,2250,3000][variant]*clamp(.62+rpm/2600,0,1)*(rpm>1850?.6:1),Fd=shiftT>0?0:min(tq*gears[gear-1]*fin*thr*.92/Rw/1000,M*3.4),mu=mix(.78,weather==6?.24:.5,max(wetK,snowK)),Fb=br*min(M*6.2,M*9.8*mu)
 let Fr=v>.05?M*9.8*.006+.0042*v*v+(thr<.05&&engine?1.6*gears[gear-1]*.6:0):0;acc=(Fd-Fr-(v>.02?Fb:0))/M-sin(grade(s))*9.8;if(v<.05&&(Fb>0||auto||acc<0))acc=max(0,acc)
 if(crash&&crash.phase){acc=0}else v=clamp(v+dt*acc,0,33);if(v<.02&&thr<.05&&!crash?.phase)v=0
 if(!crash?.phase){
  let a=angle(s),b=angle(s+v*dt),r=auto?clamp((u-x)*.15+(a-angle(s+14))*1.36,-.67,.67):input*(1-v*.012);steer=mix(steer,r,1-exp(-dt*(auto?5:2.6)))
  let slip=clamp(v*v*abs(steer)*.0024/mu-.6,0,.6)
  if(auto)yaw=mix(yaw,clamp((u-x)*.16,-.25,.25),1-exp(-dt*5));else yaw=clamp(yaw*(1-dt*(input?0:.46))+(b-a)+steer*(1-slip)*v*dt*(.078/(1+v*.19)),-.57,.57)
  s+=dt*v*cos(yaw);x+=v*sin(yaw)*dt
 }
 let lim=edge(s)-1;if(abs(x)>lim&&!crash){let vn=abs(v*sin(yaw)),side=Math.sign(x);x=side*lim;if(vn>.25){hitSound(clamp(vn/4,.1,.8));sus.rv+=side*vn*.05;for(let i=0;i<14+vn*10;i++)puff(truck.localToWorld(V(side*1.27,.6,-1+rand(i)*6)),[side*-(rand(i+2)*3),1+rand(i+4)*3,-v*.4+rand(i+5)*4],.035,1,.7,1,1,0)}yaw=-side*min(.02,vn*.02);v*=exp(-dt*(.35+vn))}
 if(multi(s)>.55&&abs(x)<1.75&&!crash){x=Math.sign(x||1)*1.75;yaw=0;v*=exp(-dt*.8)}
 if(!crash&&s>14671&&s<14713&&x>4.42){v=0;s=14671;x=4.4;note('Полоса закрыта, объезд слева')}
 if(crash)crashStep(dt)
 if(goal&&s>=goal){goal=0;note('Рейс завершён, груз доставлен')}
 if(s>29990){note('Маршрут пройден, начинается новый круг');s=25;x=lane(s);art=angle(s);traffic();stream(s,true);streamMountains(s,true);invalidate();cutF=true}
 spin+=dt*v
 // сочленение: ось прицепа тянется за седлом, на мокрой дороге сцепление меньше
 let ta=angle(s)-yaw;art+=sin(ta-art)*v/7.9*dt
 // подвеска: крен от поперечного ускорения, клевок от торможения, неровности по колёсам
 let lat=v*v*((angle(s+3)-angle(s-3))/6)+(auto?0:-steer*v*v*.008),W1=rig.wheels,b=W1.map(w=>bump(s-w.z,x+w.k)),T1=trl.wheels,tb=T1.map(w=>bump(s-3.68-w.z,x+w.k)),k=v>.3?1:0
 W1.forEach((w,i)=>w.by=b[i]*k);T1.forEach((w,i)=>w.by=tb[i]*k)
 spring(sus,'h',(b[0]+b[1]+b[2]+b[3])/4*k*.9,1.7,.28,dt);spring(sus,'p',clamp(acc*.0085,-.05,.03)+(b[0]+b[1]-b[2]-b[3])/2/3.7*k,1.35,.24,dt);spring(sus,'r',clamp(lat*.012,-.06,.06)+((b[1]+b[3]-b[0]-b[2])/2)/2.1*k,1.05,.22,dt)
 let ld=loads[kind]/27,avg=tb.reduce((a,b)=>a+b,0)/6;spring(sus,'th',avg*k*.8,1.5-.3*ld,.25,dt);spring(sus,'tr',clamp(lat*(.016+.012*ld*(kind==1?1.5:1)),-.10,.10)+(tb[1]+tb[3]+tb[5]-tb[0]-tb[2]-tb[4])/3/2.1*k,(kind==1?.55:.75)-.12*ld,kind==1?.09:.17,dt);spring(sus,'tp',acc*.0012,1.1,.2,dt)
}
// ---- удар: пружинно-пластичное смятие, кинетика по массе, инерция груза
function crashStep(dt){let c=crash,M=mass(),nz=c.n.z
 if(!c.phase){let front=s+1.42,reach=c.mode==2?WALL_S-.9:WALL_S-.75;if(front>=reach){c.phase=1;c.v0r=v;c.vl=v;auto=false;engine=v<6;hitSound(clamp(v/22,.3,1),'crash');let e=v/25,p=truck.localToWorld(V(c.mode==1?-.7:c.mode==2?.9:0,1.2,-1.45));debM[2].color.copy(paintM.color);burst(p,floor(30+170*e),0,2+9*e,V(0,.35,.5));burst(p,floor(10+60*e),1,2+8*e,V(0,.3,.5));burst(p,floor(4+26*e),2,1+7*e,V(0,.4,.4));{let q=wall.worldToLocal(p.clone());spall(q.x,min(1.3,e));burst(p,floor(14+90*e),3,1.5+5*e,V(0,.3,.7))}for(let i=0;i<30+60*e;i++)puff(p.clone().add(V((rand(i)-.5)*2.4,rand(i+1)*-.9,0)),[(rand(i+2)-.5)*5*e,rand(i+3)*2.4,rand(i+4)*4*e],.35+rand(i)*.5,.34,1.8,0,.75,1.4);if(c.mode==2)for(let i=0;i<60;i++)puff(p.clone().add(V(.3,rand(i)-.6,0)),[-rand(i+2)*4,1+rand(i+4)*4,-v*.5+rand(i+5)*5],.04,1,.9,1,1,0)}
  else return}
 c.t+=dt;let n=max(1,Math.ceil(dt/.002)),h=dt/n
 for(let i=0;i<n;i++){let vn=c.vl*nz; // скорость сближения со стеной
  let ov=c.mode==1?.55:1,K=5200*ov,F=c.phase==1?min(K*c.d+900*(c.d>0),16500*ov):0,cr=c.cz<(kind==3?1.9:kind==1?.05:.35),fr=cr?loads[kind]*(kind==3?4.2:6.5):loads[kind]*60*clamp(c.cv,0,2)
  let Me=M-loads[kind]*.6,a=F/Me*nz;if(c.phase==1){if(vn>.05){c.vl-=a*h;c.d+=vn*h;c.g=max(c.g,F/Me/9.8)}else{c.phase=2;c.vl=c.mode==2?c.vl:-min(1.1,c.v0r*.045);c.reb=c.t}}
  // груз движется по инерции относительно платформы
  let rel=a-(c.cv>0||a*loads[kind]>fr?fr/loads[kind]:a);c.cv=max(0,c.cv+rel*h);if(!cr)c.cv*=exp(-h*40);c.cz+=c.cv*h
  if(c.mode==1)c.wy+=F*.55/(M*7)*h*1.0;if(c.mode==2){let push=F*.9/M;c.vx-=push*sin(pi/3)*h*.55;c.wy+=push*h*.055}
  c.rv+=(a*.050-26*c.rx-3.4*c.rv)*h*(c.d>.02?1:.2);c.rx+=c.rv*h}
 if(c.phase>=2){let f=exp(-dt*(c.mode==2?.75:3.2));c.vl*=f;c.vx*=f}c.wy*=exp(-dt*1.7);c.ry+=c.wy*dt;yaw=clamp(yaw+(c.mode==2?-1:-1)*c.wy*dt*(c.mode==1?1:1),-1.1,1.1)
 s+=c.vl*dt*(c.mode==2?.97:1);x+=c.vx*dt;v=max(0,c.vl);art+=(c.mode==0?.05*(c.v0r/25)*exp(-c.t*2):c.mode==1?.10*(c.v0r/25)*exp(-c.t*1.8):.06*exp(-c.t))*dt*(c.t<2.5?5:0)
 if(x>edge(s)+.4&&c.mode!=1)x=edge(s)+.4;if(x<-edge(s)+1)x=-edge(s)+1
 let w=V(c.mode==2?c.n.x*-1:0,0,nz).normalize();crush.apply(min(c.d,1.55),c.mode==2?V(-.86,0,.5):w,c.mode==1?-.15:9)
 cabCrush.apply(c.d,c.mode==1?1:c.mode==2?-1:0);let k=smooth((c.d-.32)/.8);for(let o of rig.wheels)if(o.kind=='steer'){let hit=c.mode==0?1:c.mode==1?(o.k<0?1:.1):(o.k>0?1:.1);o.dz=hit*k*.42;o.dx=hit*k*.16*o.k;o.rz=hit*k*.34;o.ry=hit*k*.5*(o.k>0?1:-1)}
 if(c.phase>=2&&c.t>.5&&engine)engine=false
 if(c.d>.35&&c.t>.3&&c.t<14&&rand(t*77)<dt*26)puff(truck.localToWorld(V((rand(t*5)-.5)*1.4,1.5,-1.1)),[(rand(t*3)-.5)*.5,.9+rand(t*4)*.6,.2],.4,.20,3.2,0,.85,2.8)
 if(!c.done&&c.phase>=2&&c.t>1.2){c.done=true;note(`Удар ${Math.round(c.v0r*3.6)} км/ч, смятие ${c.d.toFixed(2)} м, пик ${c.g.toFixed(0)} g. R — повтор`)}
}
const pj=V()
function place(dt){
 pose(truck,s,x);truck.rotation.y-=yaw;let c=crash;sprung.position.set(0,sus.h+(c?abs(c.rx)*.25:0),0);sprung.rotation.set(sus.p-(c?c.rx*.35:0),0,-sus.r)
 if(rig.front){rig.front.rotation.x=-(c?c.rx*1.15:0);rig.front.position.set(0,c?c.rx*.25:0,0);rig.front.rotation.z=c?-c.ry*.10:0}
 truck.updateMatrixWorld(true);let hitch=V(0,1.08,3.68).applyMatrix4(sprung.matrixWorld);trailer.position.copy(hitch);trailer.position.y-=1.08+sus.h;trailer.rotation.set(grade(s-9),art,0,'YXZ');if(c&&c.phase){trailer.updateMatrixWorld(true);wall.updateMatrixWorld(true);let inv=wall.matrixWorld.clone().invert(),pen=()=>{trailer.updateMatrixWorld(true);let d=0;for(let k of [-1.27,1.27])for(let z=-1.4;z<12.1;z+=.9){let q=V(k,1.5,z).applyMatrix4(trailer.matrixWorld).applyMatrix4(inv);if(abs(q.x)<3.8&&abs(q.z)<.78)d=max(d,min(3.8-abs(q.x),.78-abs(q.z)))}return d};let d0=pen();if(d0>.01){let best=art,bd=d0;for(let i=1;i<60&&bd>.01;i++)for(let g of [-1,1]){trailer.rotation.y=art+g*i*.012;let d=pen();if(d<bd-1e-4){bd=d;best=art+g*i*.012}}art=best}trailer.rotation.y=art}tSprung.position.set(0,sus.th*.6+sus.h*.4,0);tSprung.rotation.set(sus.tp,0,-sus.tr)
 cargo.position.z=c?-c.cz:0;cargo.position.y=0;if(trl.packs)trl.packs.forEach((p,i)=>{let m=c?c.cz:0;p.position.set(m*(i-1)*.12,m>.4&&i==0?min(.16,(m-.4)*.2):0,(i-1)*-m*.10);p.rotation.y=m*(i-1)*.07;p.rotation.x=i==0?-m*.05:0})
 for(let w of [...rig.wheels,...trl.wheels]){w.o.rotation.z=-spin/w.r*w.k;w.a.position.set(w.x+(w.dx||0),w.r+(w.by||0)*.6,w.z+(w.dz||0));w.a.rotation.set(0,w.k*pi/2+(w.kind=='steer'?-steer*.42:0)+(w.ry||0),0);if(w.rz)w.a.rotateX(w.rz*w.k*-1)}
 let bl=sin(t*8.4)>0;for(let [m,k] of rig.blink)m.emissive.set(0xff8c10),m.emissiveIntensity=signal==k&&bl?7:0;for(let m of rig.beacons)m.emissiveIntensity=max(0,sin(t*9+(m==rig.beacons[0]?0:pi)))**6*16
 let L=lights&&engine,dk=st.dark||inside>.4;lampsOf.head.color.setRGB(1,.94,.82).multiplyScalar(L?(dk?46:5):.35);lampsOf.drl.color.setRGB(1,.97,.9).multiplyScalar(L?(dk?14:6):.4);lampsOf.tail.emissiveIntensity=L?(dk?2.6:1.1):0;lampsOf.brake.emissiveIntensity=brake?9:L?(dk?1.4:.5):0
 let kk=L?(st.dark?430:inside>.3?160:st.cloud||st.dusk?90:0):0;if(c&&c.d>.5)kk*=.25;for(let h of head){h.intensity=kk;h.position.copy(sprung.localToWorld(pj.set(h.k*.9,.92,-1.6)));h.target.position.copy(sprung.localToWorld(pj.set(h.k*1.6+.8,-.45,-34)));h.target.updateMatrixWorld()}
 room.wheel.rotation.z=-steer*2.2;let per=GU.w.value,ph=GU.wip.value?(1-cos(t*per))*.5:0;for(let w of room.wipers)w.rotation.z=.06+ph*1.32
}
// ---- камеры
const camS={x:0,y:0,z:0,xv:0,yv:0,zv:0}
function camera(dt){zoom=mix(zoom,zoomTo,1-exp(-dt*8));let sm=shake?1:0
 const L=(a,b,c)=>truck.localToWorld(V(a,b,c))
 if(mode==1){spring(camS,'z',clamp(-acc*.010,-.05,.05)*sm+(crash?-min(.42,crash.rx*1.5):0),1.3,.4,dt||.0001);spring(camS,'x',clamp(-sus.r*.35,-.03,.03)*sm,1.2,.4,dt||.0001);let vib=sm*(engine?.00035*sin(t*rpm*.2):0)+sm*(noise(t*3.1,4)-.5)*.0016*min(1,v/12);let e=V(keys.KeyX?-1.62:driver+camS.x,eye[1]+vib,eye[2]+camS.z-(crash?crash.rx*.4:0));let s0=V().copy(e);if(shake||crash)cam.position.copy(sprung.localToWorld(s0));else cam.position.copy(truck.localToWorld(s0))
  cam.quaternion.setFromEuler(new T.Euler(-.204+pitch+(shake?-sus.p*.55:0),aim,shake?sus.r*.5:0,'YXZ'));cam.quaternion.premultiply(truck.quaternion.clone());if(shake)cam.quaternion.multiply(new T.Quaternion().setFromEuler(new T.Euler(sus.p*.45,0,0)));if(!shake&&!crash){cab.position.set(0,0,0)}
 }else if(mode==8){cam.rotation.set(pitch,aim,0,'YXZ');let n=freeSpeed*dt*(keys.ShiftLeft?4:1);cam.translateX(n*((+!!keys.KeyD)-(+!!keys.KeyA)));cam.translateZ(n*((+!!keys.KeyS)-(+!!keys.KeyW)));cam.position.y+=n*((+!!keys.KeyE)-(+!!keys.KeyQ));cam.updateMatrixWorld();let q=-cam.position.z,g=Y(q)+.35;if(cam.position.y<g&&abs(cam.position.x-road(q))<30)cam.position.y=g
 }else{let o=!started,a=mode==2?[-4.4,4.1,23.5]:mode==3?(o?[-5.4,1.75,-7.6]:[-4.9,1.9,-10.5]):mode==4?[-2.35,.78,1.9]:mode==5?[.0,4.35,.5]:[sin(t*.19+.6)*13.5,3.4+sin(t*.11)*1.4,5+cos(t*.19+.6)*17],b=mode==2?[.4,1.9,-6]:mode==3?[.2,1.75,2.4]:mode==4?[-1.0,.62,-1.6]:mode==5?[0,2.2,-23]:mode==6&&crash?[0,1.5,.8]:[0,1.75,4.6]
  if(mode==7||mode==3){let q=clamp(s-a[2],0,3e4),u=x+a[0];if(land(q,u)>1.2||bridge(q)||zone(s)==3){a[0]=clamp(u,-edge(q)-2.4,edge(q)+2.4)-x;if(mode==7)a[1]+=1.9}}let p=mode==6?track.clone():L(...a);if(mode==2){let u=clamp(0,-1,1);p=point(s-25,lerpX()-3.5,4.9)}cam.position.copy(p);let q=-p.z;if(mode!=6)cam.position.y=max(cam.position.y,Y(q)+.4);cam.lookAt(mode==2?point(s+9,x*.55+.2,2.35):L(...b));if(o)cam.rotateY(.30);cam.rotateY(aim);cam.rotateX(pitch)
  if(mode==6&&!crash){let d=(s-(-track.z));if(d>70){track.copy(point(s+60,edge(s+60)+1.6,1.7+rand(floor(s))*1.2));cutF=true}}}
 cam.fov=(mode==1?65:mode==6?(crash?44:34):mode==2?46:mode==4?58:52)/zoom;cam.updateProjectionMatrix();cam.updateMatrixWorld()}
const lerpX=()=>mix(x,lane(s-23),.4)
// ---- дождь и снег частицами вокруг камеры
const RN=5200,rg=new T.InstancedBufferGeometry();rg.setAttribute('position',new T.Float32BufferAttribute([-.5,0,0,.5,0,0,.5,1,0,-.5,1,0],3));rg.setIndex([0,1,2,0,2,3]);{let a=new Float32Array(RN*4);for(let i=0;i<RN*4;i++)a[i]=Math.random();rg.setAttribute('seed',new T.InstancedBufferAttribute(a,4))}rg.instanceCount=0
const rm=new T.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{t:{value:0},vel:{value:V()},col:{value:new T.Color()},snow:{value:0},cp:{value:V()}},vertexShader:`attribute vec4 seed;uniform float t,snow;uniform vec3 vel,cp;varying float a;varying vec2 u;void main(){vec3 B=vec3(34.,18.,46.);vec3 fall=vec3(.6+snow*sin(t+seed.w*6.)*.6,-(snow>.5?1.7:9.5)*(.8+.4*seed.w),0.);vec3 p=seed.xyz*B+fall*t;p=mod(p-cp,B)-B*.5;vec3 dir=normalize(fall-vel*1.);vec3 vp=(viewMatrix*vec4(p+cp,1.)).xyz;vec3 dv=(viewMatrix*vec4(dir,0.)).xyz;float dist=-vp.z;
 if(snow>.5){float sz=.010+.012*seed.w;vp.xy+=(position.xy-vec2(0.,.5))*sz*2.2;vp+=dv*(position.y-.5)*min(length(vel)*.010,.35);}else{vec3 sd=normalize(cross(dv,normalize(vp)));vp+=dv*position.y*(.30+length(vel)*.022)+sd*position.x*(.0035+dist*.00042);}
 a=smoothstep(.7,2.6,dist)*(1.-smoothstep(14.,23.,dist))*(snow>.5?.9:.34);u=position.xy;gl_Position=projectionMatrix*vec4(vp,1.);}`,fragmentShader:'uniform vec3 col;uniform float snow;varying float a;varying vec2 u;void main(){float k=snow>.5?smoothstep(1.,.2,length(vec2(u.x*2.,u.y*2.-1.))):1.-abs(u.x*2.);gl_FragColor=vec4(col,a*k);}'})
const rainO=new T.Mesh(rg,rm);rainO.frustumCulled=false;rainO.renderOrder=960;S.add(rainO)
const bolt=new T.Mesh(new T.BufferGeometry(),basic(0xffffff));bolt.material.color.setRGB(30,34,46);bolt.material.fog=false;bolt.frustumCulled=false;bolt.visible=false;S.add(bolt);let boltT=-9,nextB=3
function strike(){let P=[],I=[],a0=angle(s)+(rand(t)-.5)*1.1,d=900+rand(t+1)*900,X=cam.position.x-sin(a0)*d,Z=cam.position.z-cos(a0)*d;let arm=(x0,y0,h,n,w,sd)=>{let px=x0,py=y0;for(let i=0;i<n;i++){let nx=px+(rand(sd+i)-.5)*h/n*1.7,ny=py-h/n,b=P.length/3;P.push(px-w,py,Z,px+w,py,Z,nx+w,ny,Z,nx-w,ny,Z);I.push(b,b+1,b+2,b,b+2,b+3,b,b+2,b+1,b,b+3,b+2);px=nx;py=ny;if(rand(sd+i*7)>.86&&w>1)arm(px,py,h*.3,7,w*.45,sd+i*13)}};arm(X,520,560,26,2.1,floor(t*10));let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setIndex(I);bolt.geometry.dispose();bolt.geometry=g;boltT=t;hitSound(.9,'thunder',d/340)}
// ---- среда
function environment(dt){
 let sim=paused?0:dt*slow;inside=tunnels.reduce((v,[a,b])=>max(v,smooth((s-a+2)/8)*smooth((b-s+2)/8)),0)
 rain=(weather==4?.38:weather==5?1:0);let cr=rain&&!inTun(-cam.position.z);wetK=clamp(wetK+sim*(rain?rain*.06+.02:weather==6?0:-.007));snowK=clamp(snowK+sim*(weather==6?.022:-.05));wet.value=wetK
 let fl=0;if(weather==5){if(t>nextB){strike();nextB=t+4+rand(t)*7}let d=t-boltT;fl=d<.09?1:d<.16?.15:d<.30?.8*(1-(d-.16)/.14):0;bolt.visible=d<.22}else{bolt.visible=false;nextB=max(nextB,t+2)}flash=fl*(1-inside)
 sky(weather,hour,zone(s),0,fl,t);night.k=st.dark?1:st.dusk?.42:st.cloud&&weather>3?.12:0
 gMisc.set(snowK,t,weather==5?1:weather==4||weather==6?.6:.25,st.dark?1:0);gSun.w=wetK;water.roughness=weather==5?.16:.07
 let tn=tunnels.find(([a,b])=>s>a-900&&s<b+500);if(tn){let [a,b]=tn;gTun.set(a,b-a,(Y(a)+Y(b))/2,1);gTunX.set(...[0,1,2,3].map(i=>road(a+(b-a)*i/3)));gTunY.set(...[0,1,2,3].map(i=>Y(a+(b-a)*i/3)))}else gTun.w=0
 // каскады теней с привязкой к текселям
 let f=V(0,0,-1).applyQuaternion(cam.quaternion);f.y=0;f.normalize();let c0=mode==1?truck.position:mode==6||mode==8?cam.position.clone().lerp(truck.position,.0):truck.position
 suns.forEach((l,i)=>{let r=l.r,c=i==0?(mode==1?truck.localToWorld(V(0,0,-7)):truck.localToWorld(V(0,0,4))):cam.position.clone().addScaledVector(f,r*(i==1?.72:.80));if(i==0&&(mode==8||mode==6)&&cam.position.distanceTo(truck.position)>40)c=cam.position.clone().addScaledVector(f,9);c.y=Y(clamp(-c.z,0,30000));let up=V(0,1,0),z=sunDir,xA=V().crossVectors(up,z).normalize(),yA=V().crossVectors(z,xA),q=2*r/l.shadow.mapSize.x,a=floor(c.dot(xA)/q)*q,b=floor(c.dot(yA)/q)*q,d=c.dot(z);let p=xA.multiplyScalar(a).addScaledVector(yA,b).addScaledVector(z,d);l.target.position.copy(p);l.position.copy(p).addScaledVector(z,700);l.target.updateMatrixWorld();l.updateMatrixWorld()})
 // местный свет
 let nt=st.dark;street.forEach((l,i)=>{let D=40,a=floor((mode==8?-cam.position.z:s)/D)*D+(i-1)*D,z=zone(a),lit=nt&&(z>=3||bridge(a))&&!inTun(a),H=z==4?13.6:8.2,k=z==4?1:(a/40)%2?1:-1;l.position.copy(point(a,k*(edge(a)-1.05),H));l.distance=z==4?52:34;l.intensity=lit?(z==4?230:110):0})
 let nr=abs(s-14690)<220;cop.position.copy(point(14682,6,2.6));let bl=floor(t*7)%4;cop.color.set(0x1a56ff);cop.intensity=nr&&(bl==0||bl==2)?(nt?190:12):0
 let am=nt?1:inside>.4?.8:st.dusk?.5:0;let g=glowLevel(st.dark?.62:inside>.4?.85:st.dusk?1.0:st.cloud?1.5:2.3,variant);room.accent.color.copy(g).multiplyScalar(st.dark?.55:.7);cabL.position.copy(sprung.localToWorld(V(driver,2.42,-.42)));cabL.color.set([0xffc890,0xe8f2ff,0x9ffff8][variant]);let sd=min(...street.map(l=>l.intensity?abs(-l.position.z-s-1):99));cabL.intensity=mode==1?am*.030+.075*exp(-((sd/8)**2)):0
 let lum=hypot(S.fog.color.r,S.fog.color.g,S.fog.color.b)*.6;pm.uniforms.col.value.copy(S.fog.color).multiplyScalar(nt?1.6:.95);rm.uniforms.col.value.copy(S.fog.color).multiplyScalar(nt?3.0:1.25)
 rg.instanceCount=cr||weather==6&&!inTun(-cam.position.z)?floor(RN*(weather==6?.9:rain)):0;rainO.visible=rg.instanceCount>0;rm.uniforms.t.value=t;rm.uniforms.snow.value=weather==6?1:0;rm.uniforms.cp.value.copy(cam.position);let vv=mode==6||mode==8?0:v,a=angle(s);rm.uniforms.vel.value.set(-sin(a)*vv,0,-cos(a)*vv)
 let mist=weather==5?1:0
 // стекло
 let w=wiper&&(rain||weather==6||wetK>.6&&weather==7&&t%14<4)&&engine;GU.time.value=t;GU.rain.value=rain;GU.amt.value=mix(GU.amt.value,inside>.5?0:weather==7?.10*wetK:rain?.45+.55*rain:0,1-exp(-sim*.9));GU.w.value=weather==5?5.6:3.1;GU.wip.value=w?1:0;GU.snow.value=weather==6&&inside<.5?1:0;GU.sun.value=st.cloud||st.dark||inside>.3?0:st.dusk?1:.55;GU.dark.value=lum;GU.crack.value=crash&&crash.d>.12?clamp(crash.d*1.1,.2,1.1):0;GU.cp.value.set(crash?.mode==1?.22:crash?.mode==2?.80:.48,.36)
 massif.position.set(road(clamp(s+2500,0,30000))*.6,0,-s);let mk=1-smooth((s-7200)/2400);massif.visible=mk>.01;massif.scale.set(1,mk,1)
}
const reflRT=new T.WebGLRenderTarget(960,540,{type:T.HalfFloatType,generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter}),refCam=new T.PerspectiveCamera(),dumCam=new T.OrthographicCamera(-.01,.01,.01,-.01,.1,.2),dumRT=new T.WebGLRenderTarget(1,1)
reflT.value=reflRT.texture;dumCam.layers.enableAll();dumCam.position.set(0,-9000,0);dumCam.updateMatrixWorld()
const blitM=new T.ShaderMaterial({vertexShader:'varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}',fragmentShader:'uniform sampler2D t;varying vec2 v;void main(){gl_FragColor=vec4(min(texture2D(t,v).rgb,vec3(30.)),1.);}',uniforms:{t:{value:null}},depthTest:false,depthWrite:false})
// косая ближняя плоскость: отсекает всё под дорогой без пересборки шейдеров
function oblique(c,n,p){let pl=new T.Plane().setFromNormalAndCoplanarPoint(n,p.clone().addScaledVector(n,.02)).applyMatrix4(c.matrixWorldInverse),v=new T.Vector4(pl.normal.x,pl.normal.y,pl.normal.z,pl.constant),e=c.projectionMatrix.elements,q=new T.Vector4((Math.sign(v.x)+e[8])/e[0],(Math.sign(v.y)+e[9])/e[5],-1,(1+e[10])/e[14]);v.multiplyScalar(2/v.dot(q));e[2]=v.x;e[6]=v.y;e[10]=v.z+1;e[14]=v.w;c.projectionMatrixInverse.copy(c.projectionMatrix).invert()}
const boxA=new T.Matrix4(),boxB=new T.Matrix4()
function render(dt,target=null){
 let cabV=mode==1,far=[];R.info.reset();S.updateMatrixWorld()
 suns.forEach((l,i)=>{l.shadow.autoUpdate=false;l.shadow.needsUpdate=i==0||cutF||(i==1?frames%2==0:frames%4==1)});R.shadowMap.needsUpdate=true;sun0();R.setRenderTarget(dumRT);R.render(S,dumCam);R.shadowMap.needsUpdate=false
 if(cabV){let list=[0,2,1,3].filter(i=>cutF||(i%2==0?(frames%2==(i?1:0)):(aim<-.12?frames%2==(i==1?0:1):frames%24==i*3)));rainO.visible=false;for(let i of list){let k=i%2?1:-1,c=mirCams[i],lo=i>1;c.position.copy(sprung.localToWorld(V(k*1.52,lo?2.2:2.6,-1.0)));c.lookAt(sprung.localToWorld(V(k*(lo?2.9:2.02),lo?.3:1.62,12)));c.layers.set(0);c.layers.enable(2);c.updateMatrixWorld();R.setRenderTarget(mirrors[i]);R.clear();R.render(S,c)}rainO.visible=rg.instanceCount>0}
 let rf=wetK>.03&&!inside;reflOn.value=rf&&reflM.ok?1:0
 if(!rf)reflM.ok=false;if(rf&&(!cabV||frames%2||cutF||!reflM.ok)){reflM.ok=true;reflOn.value=0;let q=s+(mode==2?0:mode==1?16:0),n=V(0,cos(grade(q)),sin(grade(q))).normalize(),p0=point(q,0,0);plane4.value.set(n.x,n.y,n.z,n.dot(p0));refCam.copy(cam,false);let mir=new T.Matrix4().set(1-2*n.x*n.x,-2*n.x*n.y,-2*n.x*n.z,2*plane4.value.w*n.x,-2*n.x*n.y,1-2*n.y*n.y,-2*n.y*n.z,2*plane4.value.w*n.y,-2*n.x*n.z,-2*n.y*n.z,1-2*n.z*n.z,2*plane4.value.w*n.z,0,0,0,1)
  let e=cam.position.clone().applyMatrix4(mir),fd=cam.position.clone().add(V(0,0,-1).applyQuaternion(cam.quaternion)).applyMatrix4(mir),upv=V(0,1,0).applyQuaternion(cam.quaternion).applyMatrix4(new T.Matrix4().extractRotation(mir));refCam.position.copy(e);refCam.up.copy(upv);refCam.matrixAutoUpdate=true;refCam.lookAt(fd);refCam.up.set(0,1,0);refCam.updateMatrixWorld();refCam.layers.set(0);refCam.layers.enable(2);if(cabV)refCam.layers.disable(2)
  let hid=[];for(let o of tiles.values())for(let m of o.children)if(m.userData.road||m.userData.grass){if(m.visible){m.visible=false;hid.push(m)}}rainO.visible=parts.visible=false;oblique(refCam,n,p0);R.setRenderTarget(reflRT);R.clear();R.render(S,refCam);hid.forEach(m=>m.visible=true);rainO.visible=rg.instanceCount>0;parts.visible=true
  reflM.value.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse).multiply(mir.clone());reflM.value.multiplyMatrices(refCam.projectionMatrix,refCam.matrixWorldInverse);reflOn.value=1}
 cam.layers.set(0);cam.layers.enable(3);if(!cabV)cam.layers.enable(2);R.setRenderTarget(post.hdr);R.clear();R.render(S,cam)
 if(cabV){sceneCopy.setSize(post.W>>1,post.H>>1);blitM.uniforms.t.value=post.hdr.texture;R.autoClear=false;post.draw(blitM,sceneCopy);GU.res.value.set(post.W,post.H);cam.layers.set(1);let sv=S.environmentIntensity;S.environmentIntensity=sv*1.6;R.setRenderTarget(post.hdr);R.render(S,cam);S.environmentIntensity=sv;R.autoClear=true}
 cam.layers.enableAll()
 let h=(o,sx,sy,sz,ox,oy,oz)=>o.matrixWorld.clone().multiply(new T.Matrix4().makeTranslation(ox,oy,oz)).multiply(new T.Matrix4().makeScale(sx,sy,sz)).invert();boxA.copy(h(truck,1.75,2.3,3.9,0,2.12,1.9));boxB.copy(h(trailer,1.5,2.2,7.1,0,2.05,5.3))
 if(cutF)post.cut();post.present(max(dt,.001),{cab:cabV,boxA,boxB,blur:paused||cutF?0:.5*clamp(1/60/max(dt,.004),.5,2)*(slow<1?.6:1),rays:st.cloud||st.dark||inside>.5?0:st.dusk?1:.35,max:st.dark?(crash?16:6):12,target});cutF=false;frames++}
function sun0(){}
// ---- запуск
const startAt=[420,6850,13040,19030,24820,1510,14560,16500,16770,790]
function start(){
 let reset=dirty||!started;if(reset){let p=opt('place');s=startAt[p];x=lane(s);v=yaw=spin=steer=0;engine=true;gear=1;art=angle(s);crash=null;wall.visible=false;for(let k in sus)sus[k]=0;ds.length=0;goal=opt('job')?min(29900,s+(opt('job')==1?2000:5000)):0;if(p==7||p==8){setupCrash();x=5.1;v=p==8?crash.v0*.9:crash.v0*.4;gear=max(1,floor(v/2.4))}}
 started=true;auto=on('pilot')||!!crash;density=opt('traffic');weather=opt('sky');hour=opt('hour');if(weather==7&&reset){hour=3;controls.hour.selectedIndex=3}
 if(weather==7)wetK=.92;else if(reset)wetK=weather==5?.75:weather==4?.5:0;if(reset)snowK=weather==6?.55:0;GU.amt.value=weather==5?1:weather==4?.6:0
 post.quality.scale=[1,1.25,.75][opt('gfx')];post.quality.msaa=[4,4,2][opt('gfx')];size()
 let nv=opt('truck'),nk=opt('load');variant=nv;kind=nk;makeTruck();if(reset||cars.length!=density*12)traffic();dirty=false;invalidate();stream(s,true);streamMountains(s,true);view(opt('camera')+1);place(0);camera(0);updateFlora(true)
 $('menu').hidden=true;paused=false;audioStart();clock.getDelta()}
controls.place.onchange=controls.job.onchange=controls.cspeed.onchange=controls.cangle.onchange=()=>dirty=true
controls.truck.onchange=()=>controls.paint.selectedIndex=[0,1,2][opt('truck')]
for(let id of ['truck','load','paint','rim','bar','beacon','lamp','stuff'])controls[id].addEventListener('change',()=>{variant=opt('truck');kind=opt('load');makeTruck();if(started){let w=opt('camera');view(id=='stuff'?1:3);controls.camera.selectedIndex=w}})
controls.place.addEventListener('change',()=>{if([7,8].includes(opt('place'))){controls.camera.selectedIndex=5;controls.pilot.checked=true}})
$('go').onclick=start
function menu(){let h=$('menu').hidden=!$('menu').hidden;paused=!h;controls.pilot.checked=auto;controls.camera.selectedIndex=mode-1;$('go').textContent='Продолжить';for(let k in keys)keys[k]=false}
let photoPrev=1,saveHide=false
onkeydown=e=>{let k=e.code;keys[k]=true;if(e.repeat)return;if(!$('load').hidden)return
 if(k=='Enter'&&!$('menu').hidden){e.preventDefault();start();return}if(k=='Escape'&&started){if(!$('menu').hidden)start();else menu();return}if(!$('menu').hidden)return
 if(k.startsWith('Digit')&&+k.slice(-1)>0&&+k.slice(-1)<9)view(+k.slice(-1))
 if(k=='KeyP'&&!crash?.phase){auto=!auto;note(auto?'Автопилот включён':'Ручное управление')}if(k=='KeyC')view(mode);if(k=='KeyH')hide=!hide
 if(k=='KeyR'){dirty=true;controls.pilot.checked=auto||!!crash;controls.camera.selectedIndex=mode-1;start()}
 if(k=='KeyT'){slow=slow==1?.25:slow==.25?.1:1;note('Скорость времени × '+slow)}
 if(k=='KeyF'){paused=!paused;if(paused){photoPrev=mode;saveHide=hide;hide=true;let p=cam.position.clone(),q=new T.Euler().setFromQuaternion(cam.quaternion,'YXZ');mode=8;cam.position.copy(p);aim=q.y;pitch=q.x}else{hide=saveHide;view(photoPrev)}}
 if(k=='KeyV'){wiper=!wiper;note(wiper?'Дворники включены':'Дворники выключены')}if(k=='KeyL')lights=!lights;if(k=='KeyI'&&!crash?.phase){engine=!engine;hitSound(.3,engine?'start':'stop')}
 if(k=='KeyZ'||k=='KeyG')signal=signal==0?k=='KeyZ'?-1:1:0;if(k=='KeyM'){shake=!shake;note(shake?'Инерция камеры включена':'Камера стабилизирована')}
 if(k=='KeyN'){hour=(hour+1)%4;controls.hour.selectedIndex=hour;post.eye.snap()}if(k=='KeyJ'){weather=(weather+1)%8;controls.sky.selectedIndex=weather;if(weather==7){hour=3;controls.hour.selectedIndex=3;wetK=max(wetK,.92)}}
 if(k=='Equal'||k=='Minus')freeSpeed=clamp(freeSpeed*(k=='Equal'?2:.5),.5,160)}
onkeyup=e=>keys[e.code]=false;let look=false;onblur=()=>{look=false;for(let k in keys)keys[k]=false}
$('view').onmousedown=()=>look=true;onmouseup=()=>look=false;onmousemove=e=>{if(look){aim-=e.movementX*.003/zoom;pitch=clamp(pitch-e.movementY*.003/zoom,-1.47,1.47)}}
$('view').onwheel=e=>zoomTo=clamp(zoomTo*exp(-e.deltaY*.0017),.68,4)
function size(){let a=innerWidth,b=innerHeight,d=devicePixelRatio;R.setPixelRatio(d);R.setSize(a,b);post.resize(a*d,b*d);cam.aspect=a/b;pm.uniforms.h.value=b*d*.9}
onresize=size;const clock=new T.Clock(),regions=['Зильберталь','Нордвик','Автобан','Линденау','Вестхавен'],dest=()=>regions[zone(goal||min(29999,s+6000))]
let lastDial=-1
function step(dt){let sim=paused||!started?0:slow*dt;if(sim){t+=sim;anim.t=t;region=zone(s);let n=Math.ceil(sim/.034);for(let i=0;i<n;i++)drive(sim/n);stepParts(sim)}stepDebris(sim)
 if(started&&wetK>.25&&v>5&&!inside&&sim)for(let k of [-1,1])if(rand(t*37+k)<sim*52*wetK){let w=[3.69,11.4,13.8][floor(rand(t*13+k)*3)],p=w<5?truck.localToWorld(V(k*1.0,.25,w)):trailer.localToWorld(V(k*1.0,.25,w-3.68));puff(p,[k*(.6+rand(t)*1.2),.9+rand(t+2),-v*.45],.7,.17*wetK,1.2,0,.9,2.4)}
 let q0=performance.now();stream(s,false);tick('участки',q0);q0=performance.now();streamMountains(s,false);tick('горы',q0);place(dt);camera(dt);environment(dt);q0=performance.now();updateFlora(cutF);tick('лес',q0);q0=performance.now();animate(s,-cam.position.z,cam.position);tick('живое',q0)
 if(mode==1&&(t-lastDial>=.045||t<lastDial||cutF)){lastDial=t;let m=[],a0=angle(s);for(let i=-90;i<430;i+=12){let p=point(clamp(s+i,0,30000),0),dx=p.x-truck.position.x,dz=-(p.z-truck.position.z),a=-truck.rotation.y;m.push([dx*cos(a)-dz*sin(a),dz*cos(a)+dx*sin(a)])}
  let left=(goal||30000)-s,eta=left/max(v,14)/60,mm=763+floor(t/60)+Math.round(eta);dials({v:variant,rpm,kmh:v*3.6,gear,engine,s,sig:signal,blink:signal&&sin(t*8.4)>0,lights,auto,brake,temp:weather==6?-3:st.dark?4:st.cloud?9:17,zone:zone(s),dark:st.dark,map:m,dest:dest(),left:left>1000?(left/1000).toFixed(1)+' км':Math.round(left/10)*10+' м',eta:floor(mm/60)%24+':'+String(mm%60).padStart(2,'0')})}
 updateSound({rpm,v,thr,engine:engine&&!paused,rain:rain*(1-inside),inside,cab:mode==1,horn:keys.KeyB,brake,wiper:GU.wip.value,wphase:sin(t*GU.w.value),wet:wetK,paused,slow,shift:shiftT>0,blink:signal&&sin(t*8.4)>0})
 delay-=dt}
let hudT=0
function hud(dt){$('hud').hidden=hide||!$('menu').hidden||!started;$('msg').textContent=!hide&&delay>0&&$('menu').hidden?msg:'';hudT-=dt;if(hudT>0)return;hudT=.1;$('hud').innerHTML=`<b>${Math.round(v*3.6)}</b><div>км/ч, ${engine?'передача '+gear:'двигатель выключен'}<br><i>${regions[region]}</i>${auto?', автопилот':''}, ${goal?'до цели '+((goal-s)/1000).toFixed(1):(s/1000).toFixed(1)} км</div>`}
let manual=false,rec=null
let plog=null,seg={};const tick=(n,t0)=>{if(plog)seg[n]=(seg[n]||0)+performance.now()-t0};
function frame(){if(manual)return;let real=clock.getDelta(),dt=min(real,.1),t0=performance.now();seg={};step(dt);let t1=performance.now();render(dt);if(plog)plog.push({кадр:+(real*1e3).toFixed(1),шаг:+(t1-t0).toFixed(1),рис:+(performance.now()-t1).toFixed(1),...Object.fromEntries(Object.entries(seg).map(([k,v])=>[k,+v.toFixed(1)]))});hud(real);if(rec)rec.push(real*1000);requestAnimationFrame(frame)}
// ---- проверка
const names={place:['Альпы','Фьорд','Автобан','Деревня','Порт','Тоннель','ДТП','Краш','Краш','Виадук'],w:opts[1][2].split('|'),c:opts[7][2].split('|')}
const pick=(p,w=0,h=0,m=1,b=0,l=0,o={})=>{for(let [id,i] of Object.entries({place:p,sky:w,hour:h,camera:m-1,truck:b,load:l,paint:b,...o}))if(controls[id].type=='checkbox')controls[id].checked=i;else controls[id].selectedIndex=i;controls.pilot.checked=o.pilot??true;dirty=true;hide=true;start()}
const test={plog:async sec=>{plog=[];manual=false;clock.getDelta();requestAnimationFrame(frame);await new Promise(r=>setTimeout(r,sec*1e3));let a=plog;plog=null;manual=true;let k=['кадр','шаг','рис','участки','горы','лес','живое'],o={n:a.length};for(let n of k){let v=a.map(x=>x[n]||0).sort((x,y)=>x-y);o[n]=[v[v.length>>1],v[floor(v.length*.95)],v.at(-1)]}o.худшие=a.slice(3).sort((x,y)=>y.кадр-x.кадр).slice(0,4);return o},where:()=>{let O=R.render.bind(R),L=[];R.render=(s,c)=>{let a=R.info.render.calls;O(s,c);if(s==S)L.push(R.info.render.calls-a)};let rs=R.info.reset;for(let i=0;i<3;i++){step(1/60);L.push('|');render(1/60)}R.render=O;let F=new T.Frustum().setFromProjectionMatrix(new T.Matrix4().multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse)),C={};S.traverseVisible(o=>{if(!o.isMesh&&!o.isPoints||o.layers.mask==2)return;if(o.frustumCulled){let b=o.boundingSphere||(o.geometry.boundingSphere||(o.geometry.computeBoundingSphere(),o.geometry.boundingSphere)),q=b.clone().applyMatrix4(o.matrixWorld);if(!F.intersectsSphere(q))return}let p=o;while(p.parent&&p.parent!=S)p=p.parent;let k=cars.some(c=>c.o==p)?'поток':p==truck||p==trailer?'автопоезд':o.isSkinnedMesh?'люди':o.userData.far?'импосторы':o.userData.grass?'трава':o.isInstancedMesh&&p.userData.anim?'экземпляры':p.userData.anim?(o.parent==p?'сетки участка':'группы участка'):o.isInstancedMesh?'ближние деревья':'прочее';C[k]=(C[k]||0)+1});return {проходы:L.join(' '),главный:C}},prof:(n=20)=>{manual=true;let G=R.getContext(),px=new Uint8Array(4),fin=()=>{G.bindBuffer(G.PIXEL_PACK_BUFFER,null);R.setRenderTarget(dumRT);G.readPixels(0,0,1,1,G.RGBA,G.UNSIGNED_BYTE,px)},a=0,b=0,c=0;fin();for(let i=0;i<n;i++){let t0=performance.now();step(1/60);let t1=performance.now();render(1/60);let t2=performance.now();fin();let t3=performance.now();a+=t1-t0;b+=t2-t1;c+=t3-t2}return {шаг:+(a/n).toFixed(1),отрисовка_cpu:+(b/n).toFixed(1),ожидание_gpu:+(c/n).toFixed(1),вызовы:R.info.render.calls,млн:+(R.info.render.triangles/1e6).toFixed(1)}},
 pick:f=>{let l=[];S.traverse(f?o=>{if(f(o)&&o.visible){o.visible=false;l.push(o)}}:()=>0);return ()=>l.forEach(o=>o.visible=true)},scene_:S,suns_:suns,audio:s=>record(s),live:()=>{manual=false;clock.getDelta();requestAnimationFrame(frame)},key:(c,d)=>d?onkeydown({code:c,preventDefault(){}}):onkeyup({code:c}),film:async(sec,fps=30,w=640)=>{let h=Math.round(w*9/16),n=Math.round(sec*fps),out=[];manual=true;let r=new T.WebGLRenderTarget(post.W,post.H,{depthBuffer:false}),d=new Uint8Array(post.W*post.H*4),c=document.createElement('canvas');c.width=post.W;c.height=post.H;let g=c.getContext('2d',{willReadFrequently:true}),e=document.createElement('canvas');e.width=w;e.height=h;let eg=e.getContext('2d');for(let i=0;i<n;i++){step(1/fps);render(1/fps,r);let G=R.getContext();G.bindBuffer(G.PIXEL_PACK_BUFFER,null);R.readRenderTargetPixels(r,0,0,post.W,post.H,d);g.putImageData(new ImageData(new Uint8ClampedArray(d.buffer.slice(0)),post.W,post.H),0,0);eg.save();eg.scale(1,-1);eg.imageSmoothingQuality='high';eg.drawImage(c,0,-h,w,h);eg.restore();out.push(e.toDataURL('image/jpeg',.85))}r.dispose();return out},fly:(q,u,h,a,p=-.08)=>{mode=8;cam.position.copy(point(q,u,h));aim=angle(q)+a;pitch=p;zoom=zoomTo=1;cutF=true;post.eye.snap()},car:(i,d,a)=>{let c=i<cars.length&&i>=0?cars.filter(c=>!c.long)[i]:cars[0];test.cam(c.o.position.clone().add(V(0,.9,0)),d,a+c.o.rotation.y,.7)},ram:()=>{let b=cars.filter(c=>c.k>0&&!c.long&&!c.fast).sort((a,b)=>abs(a.q-s)-abs(b.q-s))[0];b.q=s+30;b.speed=6;b.cur=6;x=b.l??lane(s);return cars.filter(c=>!c.long).indexOf(b)},people:()=>{let l=[];S.traverse(o=>{if(o.isSkinnedMesh&&o.parent.visible)l.push(o.parent.localToWorld(V(0,1.2,0)))});return l.sort((a,b)=>a.distanceTo(truck.position)-b.distanceTo(truck.position))},cam:(p,d,a,h=.25)=>{mode=8;cam.position.set(p.x+sin(a)*d,p.y+h,p.z+cos(a)*d);aim=a;pitch=-Math.atan2(h,d);zoom=zoomTo=1.15;cutF=true},run:(...a)=>pick(...a),view:n=>view(n),jump:q=>{s=q;art=angle(s);x=lane(s);yaw=0;traffic();invalidate();stream(s,true);streamMountains(s,true);cutF=true;post.eye.snap();place(0);camera(0);updateFlora(true)},speed:n=>{v=n;gear=clamp(floor(n/2.05),1,12)},look:(a,p=0,z=1)=>{aim=a;pitch=p;zoom=zoomTo=z},set:f=>f({get s(){return s},set shake(k){shake=k},set wiper(k){wiper=k},set slow(k){slow=k},set hour(k){hour=k},set weather(k){weather=k},set wet(k){wetK=k},set signal(k){signal=k},set auto(k){auto=k},set steer(k){steer=k},set v(k){v=k},cam}),
 go:async(sec,dt=1/60,draw=6)=>{manual=true;let n=Math.round(sec/dt);for(let i=0;i<n;i++){step(dt);if(i>=n-draw)render(dt);else cutF=cutF}},
 shot:async()=>{manual=true;let w=post.W,h=post.H,r=new T.WebGLRenderTarget(w,h,{depthBuffer:false}),f=cutF;render(1/60,r);let G=R.getContext();G.bindBuffer(G.PIXEL_PACK_BUFFER,null);let d=new Uint8Array(w*h*4);R.readRenderTargetPixels(r,0,0,w,h,d);r.dispose();let c=document.createElement('canvas');c.width=w;c.height=h;let g=c.getContext('2d'),im=g.createImageData(w,h);for(let y=0;y<h;y++)im.data.set(d.subarray((h-1-y)*w*4,(h-y)*w*4),y*w*4);for(let i=3;i<im.data.length;i+=4)im.data[i]=255;g.putImageData(im,0,0);return c.toDataURL('image/jpeg',.93)},
 stats:()=>{let p=room.wheel.getWorldPosition(V()).project(cam);return {s,x,v,region,mode,variant,kind,hub:[p.x,p.y],art,yaw,inside,wetK,ex:post.eye.v,calls:R.info.render.calls,tris:R.info.render.triangles,geo:R.info.memory.geometries,tex:R.info.memory.textures,crash:crash&&{d:crash.d,g:crash.g,cz:crash.cz,phase:crash.phase,ry:crash.ry},goal,audio:audioState()}},
 gpu:()=>{let g=R.getContext(),e=g.getExtension('WEBGL_debug_renderer_info');return e?g.getParameter(e.UNMASKED_RENDERER_WEBGL):''},
 plan:[[0,0,0,1,0,0],[0,0,0,2,0,0],[5,0,0,1,0,0],[1,5,0,1,1,1],[1,5,0,2,1,1],[2,1,0,1,2,2],[2,1,0,2,2,2],[3,0,1,1,0,3],[3,0,1,2,0,3],[4,4,0,1,1,1],[4,4,0,2,1,1],[0,6,0,2,2,2],[3,0,2,1,1,0]],
 scene:async i=>{let [p,w,h,c,b,l]=test.plan[i];manual=false;pick(p,w,h,c,b,l);test.speed([19,18,24,13,14,20,20][p]||18);await new Promise(r=>setTimeout(r,2200));clock.getDelta();rec=[];requestAnimationFrame(frame);let q0=s,t0=performance.now();await new Promise(r=>setTimeout(r,9000));let a=rec.slice(2).sort((x,y)=>x-y);rec=null;let sec=(performance.now()-t0)/1000,n=a.length,q=k=>+a[min(n-1,floor(n*k))].toFixed(2),img=await test.shot();manual=true;return {region:names.place[p],camera:names.c[c-1],weather:names.w[w]+(h?', '+opts[2][2].split('|')[h].toLowerCase():''),seconds:+sec.toFixed(2),frames:n,avg_fps:+(1000*n/a.reduce((x,y)=>x+y,0)).toFixed(1),p95_ms:q(.95),p99_ms:q(.99),max_ms:+a[n-1].toFixed(2),distance_m:+(s-q0).toFixed(0),draw_calls:R.info.render.calls,triangles:R.info.render.triangles,id:['alps','fjord','autobahn','village','port','tunnel'][p]+'_'+['cab','chase'][c-1]+'_'+w+h,img}},
 checks:async()=>{let o={};manual=true;for(let b=0;b<3;b++){pick(2,0,0,1,b,b);shake=false;test.jump(15714);v=0;auto=false;steer=0;yaw=0;await test.go(.3,1/60,1);let h=test.stats().hub;o['ступица по центру, тягач '+(b+1)]=abs(h[0])*innerWidth/2<1}shake=true
  // полный круг расчётом с проверкой высоты и сцепки
  pick(0);density=0;traffic();let slip=0,ok=true,reg=new Set();v=20;for(let i=0;i<60000&&s<29950;i++){region=zone(s);drive(.05);reg.add(region);slip=max(slip,abs(sin(art-angle(s))));if(!isFinite(s+x+v)||abs(x)>edge(s))ok=false}o['пройдены пять регионов']=reg.size==5&&s>=29900;o['траектория в пределах полосы']=ok;o['угол прицепа, рад']=+slip.toFixed(3)
  pick(0,0,0,1,0,0,{job:1});v=20;density=0;traffic();for(let i=0;i<6000&&goal;i++){region=zone(s);drive(.05)}o['рейс 2 км завершён']=goal==0
  pick(6);v=18;let mn=9;for(let i=0;i<1200&&s<14790;i++){region=zone(s);drive(.05);if(s>14672&&s<14712)mn=min(mn,x)}o['ДТП объезжается']=s>=14780&&mn<4.4
  for(let a=0;a<3;a++){let ds0=[];for(let k=0;k<3;k++){pick(8,0,0,6,0,3,{cspeed:k,cangle:a});for(let i=0;i<2600&&!crash.done;i++)drive(.0166);ds0.push(+crash.d.toFixed(2))}o['удар '+['лоб','смещение','касательный'][a]+', смятие м']=ds0;o['смятие растёт со скоростью, '+(a+1)]=ds0[0]>.02&&ds0[0]<ds0[1]&&ds0[1]<ds0[2]}
  let z=n=>{pick(n%5,0,0,1,n%3,n%4)};z(0);await test.go(.1,1/60,1);let g0=R.info.memory.geometries;for(let i=1;i<=12;i++){z(i);await test.go(.05,1/60,1)}z(0);await test.go(.1,1/60,1);o['прирост геометрий после 12 смен гаража']=R.info.memory.geometries-g0;return o}}
if(location.search)window.test=test
manager.onProgress=(u,a,b)=>{$('bar').firstChild.style.width=a/b*100+'%'}
window.ready=(async()=>{await new Promise(r=>{let c=()=>manager.itemsDone?r():0;manager.onLoad=r;setTimeout(r,20000)});$('ls').textContent='Подготовка дороги';await new Promise(r=>setTimeout(r,30));size();makeTruck();traffic();stream(s,true);streamMountains(s,true);view(3);
 // прогрев: все виды материалов собираются на экране загрузки, а не в пути
 {let s0=s;$('ls').textContent='Подготовка света и погоды';for(let [q,w,h,m] of [[6850,5,0,1],[6850,5,0,2],[14560,6,0,1],[19030,0,2,1],[24820,4,0,2],[1700,0,0,1]]){s=q;x=lane(s);art=angle(s);weather=w;hour=h;wetK=w==5||w==4?.8:0;started=true;stream(s,true);streamMountains(s,true);view(m);step(.016);render(.016);await new Promise(r=>setTimeout(r,10))}s=s0;x=lane(s);art=angle(s);weather=hour=0;wetK=snowK=0;started=false;traffic();stream(s,true);streamMountains(s,true);v=0;sus.h=sus.p=sus.r=0;ds.length=0;view(3);cutF=true}
 controls.camera.selectedIndex=0;t=2;step(.016);render(.016);render(.016);$('load').hidden=true;$('menu').hidden=!!location.search;if(!location.search)requestAnimationFrame(frame);return true})()
