// Driver's cab: forged interior, live instruments and navigation, mirrors on toed-in housings, hands
// that open and take a new hold, wipers on the plane of the real windscreen.
import * as T from 'three'
import {geometry,extra,trim,roomAtlas,lacquer,mood} from './vehicles.js'
import {tinted} from './rig.js'
import {pic} from './flora.js'
import {body,damage} from './crash.js'
const V=T.Vector3,PI=Math.PI,TAU=2*PI,{sin,cos,abs,min,max,round,floor}=Math,clamp=T.MathUtils.clamp,mix=(a,b,t)=>a+(b-a)*t
const surface=(w,h)=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c.getContext('2d')}
const FONT='"Segoe UI",Arial'
function ink(g,x,y,t,size,color='#eef2f4',align='center',weight=600,font=FONT){g.font=`${weight} ${size}px ${font}`;g.fillStyle=color;g.textAlign=align;g.textBaseline='middle';g.fillText(t,x,y)}
const line=(g,p,c,w)=>{g.strokeStyle=c;g.lineWidth=w;g.beginPath();for(let i=0;i<p.length;i+=2)g.lineTo(p[i],p[i+1]);g.stroke()},ring=(g,x,y,r,c,w,a=0,b=TAU)=>{g.strokeStyle=c;g.lineWidth=w;g.beginPath();g.arc(x,y,r,a,b);g.stroke()},fill=(g,x,y,w,h,r,c)=>{g.fillStyle=c;g.beginPath();g.roundRect(x,y,w,h,r);g.fill()}
// --- instruments ------------------------------------------------------------------------------
const A0=.75*PI,A1=1.5*PI,THEME=[{needle:'#ff4a2c',tick:'#e9eef0',tint:'#9fc4dd',text:'#f1f5f6',num:'500'},{needle:'#ff9b3a',tick:'#ffe1b8',tint:'#e0a75c',text:'#ffe7c6',num:'500'},{needle:'#41e2f5',tick:'#d9eef2',tint:'#35d3e8',text:'#ecfbfd',num:'300'}]
function dialFace(g,x,y,r,style,max_,step,sub,unit,red,green){
 const t=THEME[style],f=g.createRadialGradient(x,y-r*.2,r*.1,x,y,r);f.addColorStop(0,'#15181b');f.addColorStop(1,'#060708');g.fillStyle=f;g.beginPath();g.arc(x,y,r,0,TAU);g.fill()
 if(green)ring(g,x,y,r*.93,'#3fae52',r*.035,A0+A1*green[0],A0+A1*green[1]);if(red)ring(g,x,y,r*.93,'#c8301f',r*.035,A0+A1*red,A0+A1)
 const n=max_/step*sub;for(let i=0;i<=n;i++){const a=A0+A1*i/n,big=i%sub===0,mid=i%(sub/2)===0,l=big?.17:mid?.11:.07;line(g,[x+cos(a)*r*.97,y+sin(a)*r*.97,x+cos(a)*r*(.97-l),y+sin(a)*r*(.97-l)],big?t.tick:'#8b959b',big?r*.022:r*.011);if(big)ink(g,x+cos(a)*r*.655,y+sin(a)*r*.655,i/sub*step,r*.175,t.text,'center',t.num,'Bahnschrift,"Segoe UI"')}
 ink(g,x,y+r*.40,unit,r*.115,'#a9b3b8','center',400)
}
function background(W,H,style){
 const g=surface(W,H),t=THEME[style];g.fillStyle='#050607';g.fillRect(0,0,W,H)
 if(style===2){const f=g.createLinearGradient(0,0,0,H);f.addColorStop(0,'#0a1217');f.addColorStop(1,'#04070a');g.fillStyle=f;g.fillRect(0,0,W,H);line(g,[W*.33,H*.08,W*.36,H*.5,W*.33,H*.92],'#1d3a44',2);line(g,[W*.67,H*.08,W*.64,H*.5,W*.67,H*.92],'#1d3a44',2);return g.canvas}
 const r=H*.468,x=W*.302;dialFace(g,W/2-x,H/2,r,style,140,20,4,'km/h');dialFace(g,W/2+x,H/2,r,style,30,5,5,'× 100 r/min',.80,[.30,.50])
 // Fuel and coolant arcs at the foot of the dials.
 fill(g,W*.386,H*.10,W*.228,H*.80,14,style===1?'#15110c':'#0a1014');g.strokeStyle='#23292d';g.lineWidth=2;g.stroke();return g.canvas
}
function paintCluster(g,bg,k,style,trip){
 const W=g.canvas.width,H=g.canvas.height,t=THEME[style],kph=abs(k.speed*3.6),rpm=(k.rpm||0)/100,cx=W/2,cy=H/2;g.drawImage(bg,0,0)
 if(style===2){
  for(const [x,val,top,label,s] of [[W*.165,kph,140,'km/h',round(kph)],[W*.835,rpm,28,'× 100',rpm.toFixed(1)]]){ring(g,x,cy,H*.40,'#12252d',H*.045,A0,A0+A1);const f=g.createLinearGradient(x-H*.4,0,x+H*.4,0);f.addColorStop(0,'#1b8fb0');f.addColorStop(1,'#5cf0ff');ring(g,x,cy,H*.40,f,H*.045,A0,A0+A1*clamp(val/top,0,1));for(let i=0;i<=28;i++){const a=A0+A1*i/28;line(g,[x+cos(a)*H*.345,cy+sin(a)*H*.345,x+cos(a)*H*(i%4?.325:.305),cy+sin(a)*H*(i%4?.325:.305)],'#557078',i%4?1.5:3)}ink(g,x,cy-H*.02,s,H*.26,t.text,'center',300);ink(g,x,cy+H*.17,label,H*.07,'#7fa5af','center',400)}
 }else for(const [x,val,top] of [[cx-W*.302,kph,140],[cx+W*.302,rpm,30]]){const r=H*.468,a=A0+A1*clamp(val/top,0,1);g.save();g.translate(x,cy);g.rotate(a);g.shadowColor='rgba(0,0,0,.8)';g.shadowBlur=8;g.shadowOffsetY=4;g.fillStyle=t.needle;g.beginPath();g.moveTo(-r*.17,-r*.030);g.lineTo(r*.86,-r*.010);g.lineTo(r*.88,0);g.lineTo(r*.86,r*.010);g.lineTo(-r*.17,r*.030);g.fill();g.restore();g.fillStyle='#16191b';g.beginPath();g.arc(x,cy,r*.13,0,TAU);g.fill();ring(g,x,cy,r*.13,'#3a4146',3)}
 // Centre display: gear, speed, distance keeping, trip data.
 const w=W*.228,x0=cx-w/2,hot='#ffb03b';ink(g,x0+w*.10,H*.185,k.gear>0?'A'+k.gear:k.gear<0?'R':'N',H*.095,k.gear<0?hot:t.text,'left',600);ink(g,x0+w*.92,H*.185,(k.rain>.7?8:k.weather===6?-2:12)+' °C',H*.075,'#b8c2c7','right',400);line(g,[x0+w*.06,H*.26,x0+w*.94,H*.26],'#2b343a',2)
 ink(g,cx,H*.43,round(kph),H*.23,t.text,'center',style===2?300:500);ink(g,cx,H*.575,'km/h',H*.062,'#94a0a6','center',400);line(g,[x0+w*.06,H*.645,x0+w*.94,H*.645],'#2b343a',2)
 ink(g,x0+w*.09,H*.72,'Trip',H*.062,'#8c989e','left',400);ink(g,x0+w*.92,H*.72,(k.s/1000).toFixed(1)+' km',H*.068,t.text,'right',500);ink(g,x0+w*.09,H*.815,'Ø',H*.062,'#8c989e','left',400);ink(g,x0+w*.92,H*.815,(k.thirst??32).toFixed(1)+' l/100',H*.068,t.text,'right',500)
 const lamp=(x,y,on,c,p)=>{g.save();g.translate(x,y);g.scale(H/330,H/330);g.fillStyle=g.strokeStyle=on?c:'#1a1f22';if(on){g.shadowColor=c;g.shadowBlur=12}g.lineWidth=3;p();g.restore()},blink=sin(k.time*TAU*1.33)>=0,arrow=d=>()=>{g.beginPath();g.moveTo(d*17,0);g.lineTo(0,-14);g.lineTo(0,-6);g.lineTo(-d*15,-6);g.lineTo(-d*15,6);g.lineTo(0,6);g.lineTo(0,14);g.fill()}
 lamp(cx-W*.095,H*.052,k.left&&blink,'#4cf05a',arrow(-1));lamp(cx+W*.095,H*.052,k.right&&blink,'#4cf05a',arrow(1));lamp(cx-W*.030,H*.052,k.lights,'#58e06a',()=>{g.beginPath();g.arc(0,0,9,PI/2,PI*1.5);g.fill();for(let i=-1;i<2;i++){g.beginPath();g.moveTo(5,i*7);g.lineTo(17,i*7+3);g.stroke()}});lamp(cx+W*.030,H*.052,k.brake&&k.speed<.1||k.crash>=0,'#ff3b2d',()=>{ring(g,0,0,10,g.strokeStyle,3);ink(g,0,1,'P',14,g.strokeStyle,'center',700)})
 lamp(cx,H*.945,k.crash>=0,'#ff3b2d',()=>{g.beginPath();g.moveTo(0,-11);g.lineTo(12,9);g.lineTo(-12,9);g.closePath();g.stroke();g.fillRect(-1.5,-4,3,7);g.fillRect(-1.5,5,3,3)})
}
// Navigation in perspective: the route ahead is projected onto a tilted plane.
function paintMap(g,k){
 const W=g.canvas.width,H=g.canvas.height,night=k.night>.52,hz=H*.30,top=H*.135,cx=W*.47,pt=(d,x)=>{const z=d+46,s=78/z;return [cx+x*s*W/95,hz+(H*1.02-hz)*46/z]},c=d=>clamp(k.curve?.(d)||0,-220,220)
 const sky=g.createLinearGradient(0,top,0,hz);sky.addColorStop(0,night?'#0c1420':'#8fc0e4');sky.addColorStop(1,night?'#1a2a38':'#dcecf4');g.fillStyle=sky;g.fillRect(0,0,W,hz+1);const land=g.createLinearGradient(0,hz,0,H);land.addColorStop(0,night?'#1b2c28':'#b9d49a');land.addColorStop(1,night?'#152420':'#8dbb63');g.fillStyle=land;g.fillRect(0,hz,W,H-hz)
 const quad=(d0,d1,x0,x1,col)=>{const a=pt(d0,x0),b=pt(d0,x1),e=pt(d1,x1),f=pt(d1,x0);g.fillStyle=col;g.beginPath();g.moveTo(...a);g.lineTo(...b);g.lineTo(...e);g.lineTo(...f);g.fill()},base=floor(k.s/70)*70-k.s
 for(let d=base+980;d>-44;d-=70){const n=round((d+k.s)/70),a=max(-40,d),b=max(-39,d+62),h=sin(n*2.7),o=c(max(0,d));quad(a,b,o-190-60*h,o-26-14*sin(n*1.3),night?'#20352d':n%3?'#a7cb7f':'#cddf9f');quad(a,b,o+24+12*cos(n*1.9),o+200+50*h,night?'#1d302a':n%4?'#9fc574':'#d9dba2');if(n%5===0){quad(max(-40,d+20),max(-39,d+27),o-300,o+300,night?'#4a5660':'#f6f2e2')}}
 const strip=(w,off,col)=>{g.fillStyle=col;g.beginPath();const R=[];for(let i=0;i<=34;i++){const d=-40+1000*(i/34)**2.1,o=c(max(0,d))+off;g.lineTo(...pt(d,o-w));R.push(pt(d,o+w))}for(const p of R.reverse())g.lineTo(...p);g.fill()};strip(13.5,0,night?'#0f1519':'#6b6f6c');strip(11.6,0,night?'#59636b':'#f4c35a');strip(4.2,3.2,'#b3246f');strip(3.1,3.2,'#ef4f9b')
 if(k.distance>0&&k.distance<900){const p=pt(k.distance,c(k.distance)+3),s=max(6,900/(k.distance+46)*2.2);line(g,[p[0],p[1],p[0],p[1]-s*2.4],'#20262b',max(1.5,s*.12));for(let i=0;i<4;i++)for(let j=0;j<3;j++)fill(g,p[0]+i*s*.4,p[1]-s*2.4+j*s*.4,s*.4+.5,s*.4+.5,0,(i+j)%2?'#fff':'#1c2126')}
 {const [x,y]=pt(2,3.2);g.fillStyle='#0f3f9e';g.strokeStyle='#fff';g.lineWidth=W*.006;g.beginPath();g.moveTo(x,y-H*.115);g.lineTo(x+W*.036,y+H*.035);g.lineTo(x,y+H*.006);g.lineTo(x-W*.036,y+H*.035);g.closePath();g.fill();g.stroke()}
 fill(g,0,0,W,H*.135,0,'#14533f');g.fillStyle='#1d7257';g.fillRect(0,H*.130,W,H*.006);const s=H*.062;ink(g,W*.035,H*.070,'↑',s*1.4,'#fff','left',700);ink(g,W*.115,H*.070,k.destination||'Свободная езда',s,'#fff','left',600)
 const now=new Date();ink(g,W*.97,H*.070,String(now.getHours()).padStart(2,'0')+':'+String(now.getMinutes()).padStart(2,'0'),s*.95,'#dff1ea','right',500)
 fill(g,W*.775,H*.845,W*.21,H*.125,8,'#10202be0');ink(g,W*.88,H*.909,k.distance>0&&isFinite(k.distance)?k.distance<1000?round(k.distance/10)*10+' м':(k.distance/1000).toFixed(1)+' км':round(abs(k.speed)*3.6)+' км/ч',s*.95,'#fff','center',600)
 for(const [i,t] of ['+','−'].entries()){fill(g,W*.925,H*(.19+i*.135),W*.058,H*.115,6,'#10202bb0');ink(g,W*.954,H*(.246+i*.135),t,s*1.2,'#fff')}
}
function glassDirt(P,rnd){
 // Ceramic border along the real opening with its dot fade, tinted band, road film outside the blades, insects.
 const W=2048,H=round(W*P.h/P.w),g=surface(W,H);g.clearRect(0,0,W,H);const sx=W/(2*P.w),X=x=>W/2+x*sx,Y=y=>H/2-y*sx,top=Y(max(...P.poly.map(p=>p[1]))),low=Y(min(...P.poly.map(p=>p[1]))),T0=y=>top+(low-top)*y,foot=-P.half+.03
 const film=g.createLinearGradient(0,top,0,low);film.addColorStop(0,'rgba(38,58,50,.86)');film.addColorStop(.088,'rgba(46,70,60,.80)');film.addColorStop(.095,'rgba(60,84,76,.30)');film.addColorStop(.100,'rgba(120,128,120,.030)');film.addColorStop(.7,'rgba(128,126,116,.022)');film.addColorStop(1,'rgba(116,108,94,.075)');g.fillStyle=film;g.fillRect(0,0,W,H)
 for(let y=0;y<5;y++)for(let x=0;x<W/6;x++){g.fillStyle='rgba(10,14,13,'+(.60-.10*y)+')';g.beginPath();g.arc(x*6+y%2*3,T0(.095)+y*5,1.9-.26*y,0,TAU);g.fill()}
 // Solid border outside the opening, then rows of shrinking dots that follow its outline.
 const n=P.poly.length,cx=P.poly.reduce((a,p)=>a+p[0],0)/n,cy=P.poly.reduce((a,p)=>a+p[1],0)/n,line_=d=>{const o=[];for(let i=0;i<n;i++){const a=P.poly[(i+n-1)%n],b=P.poly[i],c=P.poly[(i+1)%n],tx=c[0]-a[0],ty=c[1]-a[1],l=Math.hypot(tx,ty)||1;let nx=-ty/l,ny=tx/l;if(nx*(cx-b[0])+ny*(cy-b[1])<0){nx=-nx;ny=-ny}o.push([X(b[0]+nx*d),Y(b[1]+ny*d)])}return o}
 g.fillStyle='#070808';g.beginPath();g.rect(0,0,W,H);line_(.013).forEach((p,i)=>i?g.lineTo(...p):g.moveTo(...p));g.closePath();g.fill('evenodd')
 for(let i=0;i<5;i++){const L=line_(.0155+.0050*i);let carry=i%2*3;for(let j=0;j<L.length;j++){const a=L[j],b=L[(j+1)%L.length],l=Math.hypot(b[0]-a[0],b[1]-a[1]);let t=carry;for(;t<l;t+=6){g.fillStyle='rgba(7,8,8,'+(.92-.13*i)+')';g.beginPath();g.arc(a[0]+(b[0]-a[0])*t/l,a[1]+(b[1]-a[1])*t/l,2.3-.33*i,0,TAU);g.fill()}carry=t-l}}
 for(let i=0;i<2600;i++){const x=rnd()*W,y=T0(.11+rnd()*.88),r=rnd()**7*2.3+.35,px=(x-W/2)/sx,py=(H/2-y)/sx,in1=[-.94,.05].some(q=>{const d=Math.hypot(px-q,py-foot);return d>.14&&d<.93&&py>foot+.02});if(in1&&rnd()<.72)continue;g.fillStyle=rnd()<.8?`rgba(236,230,214,${.10+.26*rnd()})`:`rgba(40,32,22,${.2+.3*rnd()})`;g.beginPath();g.ellipse(x,y,r,r*(1+rnd()),0,0,TAU);g.fill()}
 for(const q of [-.94,.05])for(let j=0;j<120;j++){const r=(.18+rnd()*.76)*sx,a=-.05-rnd()*1.25,l=.05+rnd()*.35;g.strokeStyle=`rgba(235,240,238,${.012+.026*rnd()*(1+(r>.90*sx?1.5:0))})`;g.lineWidth=.6+rnd();g.beginPath();g.arc(X(q),Y(foot),r,a-l,a);g.stroke()}
 for(let i=0;i<8;i++){const x=W*(.14+.72*rnd()),y=T0(.2+.6*rnd());g.fillStyle='rgba(120,96,60,.55)';g.beginPath();g.ellipse(x,y,3.5,2.2,rnd()*3,0,TAU);g.fill();for(let j=0;j<7;j++)line(g,[x,y,x+(rnd()-.5)*26,y+(rnd()-.6)*18],'rgba(214,206,176,.35)',.8)}
 // Emission badge low on the passenger side.
 const bx=X(.92),by=Y(foot+.11);g.fillStyle='#e8ece6';g.beginPath();g.arc(bx,by,34,0,TAU);g.fill();ring(g,bx,by,28,'#2f8f4e',7);ink(g,bx,by,'4',34,'#1d6b38','center',700);return g.canvas
}
function fractures(P,rnd){
 const W=2048,H=round(W*P.h/P.w),g=surface(W,H);g.clearRect(0,0,W,H)
 for(const [u,v,r] of [[.19,.50,520],[.52,.66,430],[.40,.28,240],[.80,.42,380]]){const x0=u*W,y0=v*H,rays=[];for(let j=0;j<34;j++){let a=(j+rnd())/34*TAU,x=x0,y=y0;const p=[x,y];for(let i=0;i<18;i++){a+=(rnd()-.5)*.44;const l=(.6+rnd()*.8)*r/15*(.35+i*.08);x+=cos(a)*l;y+=sin(a)*l;p.push(x,y)}line(g,p,'rgba(24,32,46,.30)',2.8);line(g,p,`rgba(236,247,252,${.5+.4*rnd()})`,.7+rnd());rays.push(p)}
  for(let j=0;j<34;j++)for(let i=1;i<14;i++)if(rnd()<.62-i*.025){const a=rays[j],b=rays[(j+1)%34];line(g,[a[i*2],a[i*2+1],b[i*2],b[i*2+1]],'rgba(240,248,250,.62)',.9)}
  const f=g.createRadialGradient(x0,y0,0,x0,y0,80);f.addColorStop(0,'rgba(250,252,252,.8)');f.addColorStop(1,'rgba(240,244,246,0)');g.fillStyle=f;g.fillRect(x0-80,y0-80,160,160)}
 return g.canvas
}
const roundPane=(w,h,r,lo,hi)=>{
 const s=new T.Shape(),x=w/2,y=h/2;s.moveTo(-x+r,-y);s.lineTo(x-r,-y);s.quadraticCurveTo(x,-y,x,-y+r);s.lineTo(x,y-r);s.quadraticCurveTo(x,y,x-r,y);s.lineTo(-x+r,y);s.quadraticCurveTo(-x,y,-x,y-r);s.lineTo(-x,-y+r);s.quadraticCurveTo(-x,-y,-x+r,-y);const g=new T.ShapeGeometry(s,6),a=g.attributes.position,uv=g.attributes.uv
 // Mirror images are flipped left to right; lo and hi pick the part of the shared picture.
 for(let i=0;i<a.count;i++){const u=.5-a.getX(i)/w,v=.5+a.getY(i)/h;uv.setXY(i,lo[0]+(hi[0]-lo[0])*u,lo[1]+(hi[1]-lo[1])*v)}return g
}
const stub=g=>{const a=g.attributes.position,w=new V(.0245,-.108,.065),f=w.clone().normalize(),p=new V(),q=new V();for(let i=0;i<a.count;i++){p.fromBufferAttribute(a,i).sub(w);const t=p.dot(f);if(t<.004)continue;q.copy(f).multiplyScalar(t);p.sub(q).multiplyScalar(1-.34*smooth(.0,.040,t));q.copy(f).multiplyScalar(.004+(t-.004)*.42);p.add(q).add(w);a.setXYZ(i,p.x,p.y,p.z)}return g}
let shop=null
const kitOf=()=>shop??=(()=>{const maps={hide:pic('leather'),hideN:pic('leather_n',false),clothN:pic('denim_n',false),veneer:pic('planks')};return {maps,room:trim({},maps),letters:new T.MeshStandardMaterial({map:roomAtlas(),transparent:true,depthWrite:false,roughness:.5,metalness:0,emissive:0xffffff,emissiveMap:roomAtlas(),emissiveIntensity:0,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-3}),shell:lacquer({}),hands:[trim({hand:true},maps),trim({hand:true},maps)]}})()
export function createCab(config,leftTexture,rightTexture){
 const kit=kitOf(),style=config.truck|0,make=['sern','varde','elan'][style],id='cab'+style,spec=extra('cockpit','cockpit')[style],root=new T.Group();root.name=make.toUpperCase()+' · салон'
 const eye=new V(...spec.eye),pitch=-.112,fov=62,maps=[],mats=[],geos=[];let seed=81257;const rnd=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
 kit.letters.defines={INTERIOR:1,CRUSH:1};kit.shell.defines={...kit.shell.defines,INTERIOR:1,CRUSH:1}
 const node=(p,o=[0,0,0],rx=0,ry=0,rz=0)=>{const g=new T.Group();g.position.set(...o);g.rotation.set(rx,ry,rz,'YXZ');p.add(g);return g}
 const put=(p,g,m,cast=false)=>{if(!g)return null;geos.push(g);const o=new T.Mesh(g,m);o.receiveShadow=true;o.castShadow=cast;p.add(o);return o}
 const texture=(c,mip=true)=>{const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;if(!mip){t.generateMipmaps=false;t.minFilter=T.LinearFilter}maps.push(t);return t}
 const basic=o=>{const m=new T.MeshBasicMaterial({toneMapped:false,...o});m.defines={CRUSH:1};mats.push(m);return m}
 const load=(p,groups,kinds,m)=>put(p,geometry(groups.map(n=>['cockpit',id,n,{room:true}]),kinds),m)
 const kits=config.extras?['static','extras']:['static'];load(root,kits,['solid'],kit.room);load(root,kits,['decal'],kit.letters)
 const wheel=node(root,spec.hub,spec.tilt);wheel.name='Ступица';load(wheel,['wheel'],['solid'],kit.room);load(wheel,['wheel'],['decal'],kit.letters)
 // Screens.
 const cw=960,C=spec.cluster,cg=surface(cw,round(cw*C.h/C.w)),back=background(cg.canvas.width,cg.canvas.height,style),cm=basic({map:texture(cg.canvas)}),cn=node(root,C.o,C.pitch,C.yaw);put(cn,new T.PlaneGeometry(C.w,C.h),cm).position.z=-.0245
 const N=spec.nav,S=spec.stack,ng=surface(style===2?704:600,round((style===2?704:600)*N.h/N.w)),nm=basic({map:texture(ng.canvas)}),nn=node(root,S.o,S.pitch,S.yaw),screen=put(nn,new T.PlaneGeometry(N.w,N.h),nm);screen.position.set(N.x,N.y,style===2?.0315:.0125)
 if(config.extras){const p=surface(256,540),f=p.createLinearGradient(0,0,0,540);f.addColorStop(0,'#1b3350');f.addColorStop(.55,'#3b6078');f.addColorStop(1,'#0c1720');p.fillStyle=f;p.fillRect(0,0,256,540);for(let i=0;i<4;i++){p.fillStyle=['#33566e','#264658','#183240','#0e212b'][i];p.beginPath();p.moveTo(0,540);for(let x=0;x<=256;x+=8)p.lineTo(x,300+i*42+26*sin(x*.021+i*1.7)+12*sin(x*.057+i));p.lineTo(256,540);p.fill()}const now=new Date();ink(p,128,96,String(now.getHours()).padStart(2,'0')+':'+String(now.getMinutes()).padStart(2,'0'),74,'#f3f7f8','center',300);ink(p,128,152,now.toLocaleDateString('ru-RU',{day:'numeric',month:'long'}),22,'#dbe5ea','center',400);const q=node(root,[-.235,2.425,-1.035],-.16,.16);put(q,new T.PlaneGeometry(.0695,.1475),basic({map:texture(p.canvas),color:0x9aa0a4})).position.z=.0048}
 // Mirrors: forged housings, glass planes with the live rear views.
 const panes=[];for(const [d,g] of [[1,'mirrorR'],[-1,'mirrorL']]){
  const glassy=[];panes.push([d,glassy]);if(d>0)put(root,geometry([['forge',make,'mirrorR',{}],['forge',make,'mirrorL',{}]],['solid']),kit.shell);const varde=style===1,h=node(root,[d*1.478,0,-1.20],0,-d*.30),m=basic({map:d<0?leftTexture:rightTexture,color:0xe6ebee})
  for(const [y,ph,lo,hi] of [[varde?2.585:2.62,.422,[.17,.24],[.83,.90]],[varde?2.225:2.262,.202,[0,.20],[1,.74]]]){const o=put(h,roundPane(.232,ph,.028,lo,hi),m);o.position.set(0,y,.0400);glassy.push(o)}
 }
 // Hands on the rim. They ride beside the turning wheel, so each can let go and take a new hold.
 const pivot=node(root,spec.hub,spec.tilt);pivot.updateMatrix();const R=spec.R,arms=[]
 const hg=stub(geometry([['cockpit','driver','hand',{}]],['solid'])),mirrorG=g=>{const o=g.clone();for(const n of ['position','normal','open']){const a=o.attributes[n];for(let i=0;i<a.count;i++)a.array[i*(a.itemSize)]*=-1}const x=o.index.array;for(let i=0;i<x.length;i+=3){const t=x[i];x[i]=x[i+1];x[i+1]=t}return o}
 const sg=geometry([['cockpit','driver','sleeve',{room:true}]],['solid']),wg=geometry([['cockpit','driver','watch',{room:true}]],['solid'])
 for(const d of [-1,1]){
  const hand=new T.Group(),m=kit.hands[d<0?0:1];pivot.add(hand);put(hand,d<0?mirrorG(hg):hg,m,true)
  if(d<0){const w=node(hand,[-.0225,-.094,.0555],-.62+PI/2*0,0,.10);w.rotation.set(-.60,0,.10,'YXZ');const o=put(w,wg,kit.room);o.rotation.set(0,PI*.86,0);o.scale.set(1.0,1,1.0)}
  const arm=node(root);put(arm,sg.clone(),kit.room,true);arms.push({arm,d,hand,m,wrist:new V(d*.0245,-.108,.0650),fore:new V(d*.0245,-.108,.0650).normalize(),elbow:new V(eye.x+d*.305,1.985,-.250),a:0,t:0,from:0,to:0,moving:false,grip:0})
 }
 // Windscreen plane, outside wipers.
 const P=spec.glass,glass=node(root,P.o,-P.tilt),wy=-P.half+.03,wx=[-.94,.05],wiperG=(()=>{const l=[],bar=(a,b,w,h)=>{const A=new V(...a),B=new V(...b),g=new T.BoxGeometry(w,A.distanceTo(B),h);g.applyQuaternion(new T.Quaternion().setFromUnitVectors(new V(0,1,0),B.clone().sub(A).normalize()));g.translate(...A.add(B).multiplyScalar(.5).toArray());l.push(g)};bar([-.02,0,-.030],[.36,.038,-.052],.024,.014);bar([.36,.038,-.052],[.54,.022,-.036],.015,.010);bar([.09,.010,-.016],[.95,.010,-.016],.012,.020);bar([.26,.020,-.030],[.80,.020,-.030],.011,.010);bar([.50,.022,-.034],[.58,.022,-.034],.030,.016)
  const p=[],n=[],x=[];let k=0;for(const g of l){p.push(...g.attributes.position.array);n.push(...g.attributes.normal.array);for(const i of g.index.array)x.push(i+k);k+=g.attributes.position.count}const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setAttribute('normal',new T.Float32BufferAttribute(n,3));g.setIndex(x);return tinted(g,'plastic')})(),wipers=wx.map(x=>{const w=node(glass,[x,wy,0]);put(w,wiperG,kit.shell);return w})
 const sheet={glass,dirt:texture(glassDirt(P,rnd)),cracks:texture(fractures(P,rnd)),wipe:{phase:0,period:1},ext:[P.w,P.h],pivots:[wx[0],wx[1],wy]}
 let phase=0,gauge=0,map=0,flags=-1,shown='',painted='';const axis=new V(0,1,0),reach=new V(),turnQ=new T.Quaternion(),bendQ=new T.Quaternion(),bendM=new T.Matrix4()
 function update(k,dt){
  const dark=max(k.night,(k.tunnel||0)*.9);kit.room.userData.u.power.value[9]=.9+.6*(1-dark);kit.letters.emissiveIntensity=.05+.62*smooth(.25,.7,dark);kit.letters.emissive.set(['#dfe9f0','#ffc987','#7fe9f7'][style])
  const before=wheel.rotation.z;wheel.rotation.z=-clamp(k.steer,-1,1)*2.35;wheel.updateMatrix();const turned=wheel.rotation.z-before
  for(const h of arms){
   const {arm,hand,d,m}=h,other=arms[h===arms[0]?1:0]
   if(!h.moving){h.a+=turned;if(abs(turned)>1.2)h.a=clamp(wheel.rotation.z,-.4,.4)
    if(abs(h.a)>.62&&!other.moving){h.moving=true;h.t=0;h.from=h.a;h.to=-Math.sign(h.a)*.30}else if(abs(turned)<1e-4&&abs(h.a-wheel.rotation.z)>.12&&abs(wheel.rotation.z)<.3&&!other.moving){h.moving=true;h.t=0;h.from=h.a;h.to=wheel.rotation.z}
   }else{h.t+=dt/.52;const e=clamp((h.t-.16)/.68,0,1);h.a=h.from+(h.to-h.from)*e*e*(3-2*e);if(h.t>=1)h.moving=false}
   // Fingers open before the hand slides and close after it has arrived.
   const t=clamp(h.t,0,1),grip=h.moving?smooth(0,.20,t)*(1-smooth(.78,1,t)):0,lift=h.moving?smooth(.05,.30,t)*(1-smooth(.68,.95,t)):0,ang=h.a+d*.20;m.userData.u.grip.value=grip
   hand.rotation.set(-lift*.10,d*lift*.10,ang);hand.position.set(d*(R+lift*.026)*cos(ang),d*(R+lift*.026)*sin(ang),lift*.030);hand.updateMatrix();turnQ.copy(pivot.quaternion).multiply(hand.quaternion).invert();reach.copy(h.wrist).applyMatrix4(hand.matrix).applyMatrix4(pivot.matrix).sub(h.elbow);arm.position.copy(h.elbow);const l=reach.length();arm.scale.set(1,l,1);arm.quaternion.setFromUnitVectors(axis,reach.normalize());const U=m.userData.u;U.wrist.value.copy(h.wrist);U.fore.value.copy(h.fore);bendQ.setFromUnitVectors(h.fore,reach.clone().negate().applyQuaternion(turnQ));U.bend.value.setFromMatrix4(bendM.makeRotationFromQuaternion(bendQ))
  }
  if(k.wipers||phase>0){phase+=dt*(k.rain>.7?1.06:.71);if(phase>=1)phase=k.wipers?phase%1:0}
  sheet.wipe.phase=phase;sheet.wipe.period=1/(k.rain>.7?1.06:.71);const a=.031+.630*(1-cos(phase*TAU));for(const w of wipers)w.rotation.z=a
  // A mirror struck by the corner of the cab loses its glass.
  const e=body.on?body.cells:damage;for(const [d,l] of panes)for(const o of l)o.visible=e[d<0?0:4]<.30
  k.thirst=mix(k.thirst??32,20+min(18,(k.rpm||0)/160),min(1,dt*.25));k.flip=max(0,(k.flip||0)-1);gauge-=dt;map-=dt;const f=+k.left+2*k.right+4*k.lights+8*k.engine+16*(sin(k.time*TAU*1.33)>=0)+32*k.brake
  if(gauge<=0||flags!==f){
   // The instruments are painted again only when a needle, a digit or a lamp has really moved.
   const kph=abs(k.speed*3.6),trip=(k.s/1000).toFixed(1),sign=round(kph)+'|'+k.gear+'|'+trip,state=round(kph*3)+'|'+round((k.rpm||0)/12)+'|'+sign+'|'+k.thirst.toFixed(1)+'|'+f+'|'+(k.crash>=0)+'|'+k.weather;gauge=.09;flags=f;cm.color.setScalar(mix(1.05,.55,dark))
   if(state!==painted){painted=state;map=max(map,.02);if(sign!==shown){shown=sign;k.flip=3}paintCluster(cg,back,k,style);cm.map.needsUpdate=true}
  }
  if(map<=0){map=.22;k.flip=3;paintMap(ng,k);nm.map.needsUpdate=true;nm.color.setScalar(mix(.95,.42,dark))}
 }
 function dispose(){root.removeFromParent();for(const g of geos)g.dispose();for(const m of mats)m.dispose();for(const t of maps)t.dispose()}
 return {root,eye,pitch,fov,update,dispose,wheel,screen:sheet}
}
const smooth=(a,b,x)=>{const t=min(1,max(0,(x-a)/(b-a)));return t*t*(3-2*t)}
