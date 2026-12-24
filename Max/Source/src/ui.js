import * as T from 'three'

const demo=['place','weather','day','truck','trailer','density','camera','job','pilot','shake']
const garage=['truck','trailer','rims','paint','lamps','bar','beacon','extras']
const titles={
 place:'Участок',weather:'Погода',day:'Время суток',truck:'Тягач',trailer:'Полуприцеп',density:'Трафик',
 camera:'Камера',job:'Рейс',pilot:'Автопилот',shake:'Качание кабины',rims:'Диски',paint:'Цвет кабины',
 hit:'Скорость удара',blow:'Сценарий удара',lamps:'Верхние фары',bar:'Защитные дуги',beacon:'Маячки',extras:'Вещи в салоне'
}
const white='#fbf7f0',dim='#c5c6c3',orange='#ffb17a',ink='#101419'
export function createUI(options){
 const canvas=document.createElement('canvas')
 canvas.width=1280;canvas.height=720
 const g=canvas.getContext('2d')
 const texture=new T.CanvasTexture(canvas)
 texture.colorSpace=T.SRGBColorSpace
 texture.generateMipmaps=false
 texture.minFilter=T.LinearFilter
 const zones=[]
 let mouseX=-100,mouseY=-100,lastKey=''
 const hover=(x,y)=>{mouseX=x;mouseY=y}
 const hot=(x,y,w,h)=>mouseX>=x&&mouseX<x+w&&mouseY>=y&&mouseY<y+h
 function rect(x,y,w,h,c,r=0){
   g.fillStyle=c
   if(!r)g.fillRect(x,y,w,h)
   else {g.beginPath();g.roundRect(x,y,w,h,r);g.fill()}
 }
 function txt(x,y,text,size,color=white,weight=400,align='left',max=900){
   g.fillStyle=color;g.textAlign=align;g.textBaseline='middle'
   const font=()=>{g.font=weight+' '+size+'px "Segoe UI", Arial, sans-serif'}
   font()
   while(size>12&&g.measureText(text).width>max){size-=.5;font()}
   g.fillText(text,x,y,max)
 }
 function line(points,color=white,width=1.5){
   g.strokeStyle=color;g.lineWidth=width;g.lineCap='round';g.lineJoin='round'
   g.beginPath()
   for(let j=0;j<points.length;j+=2)g.lineTo(points[j],points[j+1])
   g.stroke()
 }
 function polygon(points,c){
   g.beginPath()
   for(let j=0;j<points.length;j+=2)g.lineTo(points[j],points[j+1])
   g.closePath();g.fillStyle=c;g.fill()
 }
 function mark(x,y,s,c){
   g.save();g.translate(x,y);g.scale(s,s)
   for(let d of [-1,1])polygon([6*d,-19,7*d,-19,29*d,19,23*d,19],c)
   for(let [a,b] of [[-19,-16],[-13,-9],[-6,0],[5,18]])
     polygon([-(a+24)/12,a,(a+24)/12,a,(b+24)/12,b,-(b+24)/12,b],c)
   g.restore()
 }
 function icon(k,x,y,c){
   g.save();g.translate(x,y);g.scale(.93,.93)
   const L=(...p)=>line(p,c,1.5)
   function circ(x,y,r,a=0,b=Math.PI*2){g.strokeStyle=c;g.lineWidth=1.5;g.beginPath();g.arc(x,y,r,a,b);g.stroke()}
   function box(x,y,w,h,r=2){g.strokeStyle=c;g.lineWidth=1.5;g.beginPath();g.roundRect(x,y,w,h,r);g.stroke()}
   switch(k){
    case 'place':circ(0,-3,8,Math.PI*.80,Math.PI*2.2);L(-6.5,1.7,0,10,6.5,1.7);circ(0,-3,2.4);break
    case 'weather':circ(-4,-3,5,Math.PI*.9,Math.PI*1.94);L(-4,-10,-4,-12);L(-10,-8,-11,-9);L(-11,-3,-13,-3);L(2,-9,3,-10);circ(0,2,5,Math.PI,Math.PI*2);circ(-5,5,3,Math.PI*.5,Math.PI*1.5);circ(6,5,3,Math.PI*1.5,Math.PI*2.5);L(-5,8,6,8);break
    case 'day':circ(0,0,10);L(0,-6,0,0,4,3);break
    case 'truck':L(-11,5,-11,-2,-5,-2,-4,-7,4,-7,9,-2,10,5,7,5);L(-5,-2,9,-2);L(1,-7,1,-2);L(-4,5,2,5);circ(-6.5,5,2.5);circ(4.5,5,2.5);break
    case 'trailer':box(-11,-7,22,10,1);circ(-7,6,1.9);circ(-2,6,1.9);L(7,3,7,7);break
    case 'density':L(-10,9,-4,-9);L(4,-9,10,9);L(0,-9,0,-6);L(0,-3,0,0);L(0,4,0,9);break
    case 'camera':box(-11,-6,22,14,2);circ(0,1,4.4);L(-5,-6,-3,-9,3,-9,5,-6);break
    case 'job':circ(-8,6,3);circ(8,-6,3);L(-5,6,5,6);circ(5,3,3,-Math.PI*.5,Math.PI*.5);L(5,0,-5,0);circ(-5,-3,3,Math.PI*.5,Math.PI*1.5);L(-5,-6,5,-6);break
    case 'pilot':circ(0,0,10);circ(0,0,3);L(-9,-1,-3,-1);L(3,-1,9,-1);L(0,3,0,10);break
    case 'shake':L(-11,0,-6,0,-3,-9,2,9,5,-3,7,0,11,0);break
    case 'rims':circ(0,0,10);circ(0,0,6);circ(0,0,1.7);for(let a=0;a<6.2;a+=Math.PI/2.5)L(2*Math.cos(a),2*Math.sin(a),6*Math.cos(a),6*Math.sin(a));break
    case 'paint':L(-9,0,0,-9,9,0,0,9,-9,0);L(-8,0,8,0);L(1,-3,-6,-10);circ(10,6,1.7);break
    case 'lamps':L(-3,-8,-3,8);circ(-3,0,8,-Math.PI/2,Math.PI/2);for(let i=-1;i<=1;i++)L(-7,i*4,-12,i*4+2);break
    case 'bar':box(-10,-9,20,18);L(-10,-3,10,-3);L(-10,4,10,4);L(-5,-9,-5,9);L(5,-9,5,9);break
    case 'beacon':box(-9,5,18,4,1);L(-6,5,-6,0);L(6,0,6,5);circ(0,0,6,Math.PI,Math.PI*2);L(0,-9,0,-11);L(-8,-6,-10,-8);L(8,-6,10,-8);break
    case 'extras':L(-8,-3,-6,8,4,8,6,-3,-8,-3);circ(6,1,3,-1.7,1.8);L(-5,-7,-5,-10);L(-1,-7,-1,-10);L(3,-7,3,-10);break
   }
   g.restore()
 }
 function zone(x,y,w,h,k,d=1){zones.push({x,y,w,h,k,d})}
 function click(x,y){
   for(let z of zones)if(x>=z.x&&x<z.x+z.w&&y>=z.y&&y<z.y+z.h)return [z.k,z.d]
   return null
 }
 function panel(state,config){
   const inShop=state.menu===2,rows=inShop?garage:demo.map(v=>state.test?({density:'hit',job:'blow'})[v]??v:v)
   const shade=g.createLinearGradient(0,0,440,700)
   shade.addColorStop(0,'#0d1217f6');shade.addColorStop(.63,'#181c1eed');shade.addColorStop(1,'#111519f4')
   rect(0,0,464,720,shade)
   rect(463,0,1,720,'#ffffff2a')
   mark(59,56,.91,orange)
   txt(102,48,'NORDSPUR',34,white,700)
   txt(103,78,inShop?'Г А Р А Ж':'Д Е М О   /   С Ъ Ё М К А',12,dim,600)
   txt(430,51,'30 КМ',13,orange,600,'right')
   const rh=inShop?56:45,y0=116
   for(const [i,k] of rows.entries()){
     const y=y0+i*rh,mid=y+rh/2,selected=hot(23,y,417,rh)
     if(selected){
       rect(22,y,420,rh,'#ffffff14',3);rect(22,y,3,rh,orange,1)
     }
     rect(33,y+rh-1,398,1,'#fafaf524')
     icon(k,48,mid,selected?orange:'#e0dcd5')
     txt(74,mid,titles[k],16,selected?white:'#e9e9e6',400,'left',144)
     const boolean=!options[k],val=config[k]??0
     if(boolean){
       const on=!!val
       txt(370,mid,on?'Вкл.':'Выкл.',15,on?orange:dim,500,'right')
       rect(388,mid-9,35,18,on?orange:'#50565a',9)
       rect(391+(on?17:0),mid-6,12,12,on?ink:'#dbdad9',6)
       zone(22,y,420,rh,k)
     }else{
       for(let d of [-1,1]){
         let x=d===1?415:231
         if(hot(x-15,y,30,rh))rect(x-14,mid-15,28,30,'#ffb17a2b',3)
         line([x-3*d,mid-5,x+2*d,mid,x-3*d,mid+5],selected?orange:'#f2d9c6',1.6)
       }
       if(k==='paint'){
         const colors=options[k],dx=Math.min(23,146/colors.length)
         colors.forEach((v,n)=>{
           let x=323+(n-(colors.length-1)/2)*dx
           zone(x-dx/2,mid-17,dx,34,k,n-val)
           if(val===n)rect(x-dx*.47,mid-13,dx*.94,26,white,3)
           rect(x-dx*.38,mid-11,dx*.76,22,v,2)
         })
       }else{
         const value=options[k][val]??'—'
         txt(323,mid,value,16,white,600,'center',152)
       }
       zone(22,y,228,rh,k,-1);zone(250,y,192,rh,k)
     }
   }
   const y=593,go=hot(32,y,228,51),swap=hot(274,y,157,51)
   rect(32,y,228,51,go?'#ffc49a':orange,3)
   txt(146,y+25,'В ПУТЬ',18,'#211812',700,'center')
   zone(32,y,228,51,'start')
   if(swap)rect(274,y,157,51,'#ffffff14',3)
   g.strokeStyle=swap?orange:'#c3c4c0';g.lineWidth=1;g.strokeRect(274.5,y+.5,156,50)
   txt(352,y+25,inShop?'К ДЕМО':'ГАРАЖ',16,swap?orange:white,600,'center')
   zone(274,y,157,51,'menu')
   txt(33,681,inShop?'Выберите оснащение тягача':'Выберите параметры поездки',13,'#bfc4c4')
   txt(431,681,'Выйти',15,hot(361,655,80,48)?orange:white,500,'right')
   zone(361,655,80,48,'exit')
 }
 function draw(state,config){
   const speed=Math.round(Math.abs(state.speed||0)*3.6),gear=state.gear||0
   const target=state.test?'Краш-тест':state.destination||'Свободная езда'
   const d=state.distance,dist=d>0&&Number.isFinite(d)?(d>=1000?(d/1000).toFixed(1).replace('.',',')+' км':Math.ceil(d/10)*10+' м'):''
   const key=state.menu?JSON.stringify([state.menu,config,Math.floor(mouseX/4),Math.floor(mouseY/4)]):[speed,gear,target,dist,state.pilot,state.message].join('|')
   if(key===lastKey)return
   lastKey=key;zones.length=0;g.clearRect(0,0,1280,720)
   if(state.menu)panel(state,config)
   else{
     rect(22,631,320,67,'#10151de0',6)
     rect(22,638,3,53,orange,1)
     txt(87,663,speed,32,white,600,'right')
     txt(96,656,'км/ч',12,dim,500)
     txt(96,672,gear>0?'A'+gear:gear<0?'R':'N',14,orange,700)
     rect(137,644,1,41,'#ffffff3c')
     txt(153,653,target,15,white,600,'left',172)
     const status=state.pilot?'Автопилот':'Вручную'
     txt(153,676,dist?dist+'   ·   '+status:status,13,state.pilot?orange:dim,500,'left',170)
     rect(1001,20,258,34,'#10151dcc',4)
     txt(1130,37,'Esc   Меню      F1   Скрыть интерфейс',13,white,500,'center')
     if(state.message){
       const text=String(state.message)
       g.font='600 17px "Segoe UI", sans-serif'
       let w=Math.min(735,Math.ceil(g.measureText(text).width)+54)
       rect(640-w/2,42,w,48,'#11181eed',5)
       txt(640,66,text,17,white,600,'center',w-32)
     }
   }
   texture.needsUpdate=true
 }
 return {texture,draw,click,hover}
}
