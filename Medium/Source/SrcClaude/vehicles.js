// Тягачи, полуприцепы, колёса, легковые машины. Кузова — сглаженные поверхности по сечениям.
import {sitter} from './bodies.js'
import {T,V,mat,M,pbr,tex,basic,glow,group,obj,box,cyl,orb,link,tube,panel,label,canvas,steel,chrome,black,rubber,glass,clamp,mix,smooth,rand,sin,cos,abs,min,max,sqrt,pi,floor,hypot,mergeGroup} from './core.js'
const std=(P,N,U,I)=>{let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));if(U)g.setAttribute('uv',new T.Float32BufferAttribute(U,2));else g.setAttribute('uv',new T.Float32BufferAttribute(new Float32Array(P.length/3*2),2));g.setIndex(I);if(N)g.setAttribute('normal',new T.Float32BufferAttribute(N,3));else g.computeVertexNormals();return g}
const curve=(pts)=>x=>{if(x<=pts[0][0])return pts[0][1];for(let i=1;i<pts.length;i++)if(x<=pts[i][0]){let [a,b]=pts[i-1],[c,d]=pts[i],t=(x-a)/(c-a);t=t*t*(3-2*t)*.5+t*.5;return b+(d-b)*t}return pts.at(-1)[1]}
// сетка сечений -> по геометрии на каждый класс поверхности, нормали общие
function skin(rows,cls,mats,p){ // rows[j][i]=[x,y,z]; cls(j,i)->ключ материала или null
 let h=rows.length,w=rows[0].length,P=rows.flat(2),I=[],by={},U=[];for(let j=0;j<h;j++)for(let i=0;i<w;i++)U.push(rows[j][i][2],rows[j][i][1])
 for(let j=1;j<h;j++)for(let i=1;i<w;i++){let k=cls(j-1,i-1),a=(j-1)*w+i-1,b=a+1,c=a+w,d=c+1,t=[a,b,d,a,d,c];I.push(...t);if(k)(by[k]??=[]).push(...t)}
 let g=std(P,null,U,I),n=g.attributes.normal
 for(let k in by){let q=new T.BufferGeometry(),map=new Map(),pp=[],nn=[],uu=[],ii=by[k].map(v=>{if(!map.has(v)){map.set(v,map.size);pp.push(P[v*3],P[v*3+1],P[v*3+2]);nn.push(n.getX(v),n.getY(v),n.getZ(v));uu.push(U[v*2],U[v*2+1])}return map.get(v)});let o=new T.Mesh(std(pp,nn,uu,ii),mats[k]);o.castShadow=k!='g';o.receiveShadow=true;if(k=='g')o.renderOrder=3;p.add(o)}
}
const mirror=r=>[...r.map(([x,y,z])=>[-x,y,z]).reverse().slice(0,-1),...r]
// ---- материалы
const dirtT=canvas(512,512,(c,w,h)=>{c.fillStyle='#fff';c.fillRect(0,0,w,h);c.filter='blur(5px)';for(let i=0;i<2600;i++){let y=rand(i)**.45*h;c.fillStyle=`rgba(${92+rand(i+1)*40},${78+rand(i+2)*34},${58+rand(i+3)*30},${.05+rand(i+4)*.16})`;let s=5+rand(i+5)*16;c.fillRect(rand(i+6)*w,y,s,s*(1+rand(i+7)*3))}})
export function carPaint(c,r=.30,m=.25,cc=1){let o=new T.MeshPhysicalMaterial({color:c,roughness:r,metalness:m,clearcoat:cc,clearcoatRoughness:.05,side:T.DoubleSide})
 o.onBeforeCompile=f=>{f.vertexShader='varying vec3 vO;\n'+f.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nvO=position;');f.fragmentShader='varying vec3 vO;\n'+f.fragmentShader.replace('#include <roughnessmap_fragment>',`float roughnessFactor=roughness;{float a=hash12(floor(vO.zy*vec2(420.,340.))+floor(vO.x*380.)),d;a=mix(a,.5,smoothstep(2.5,9.,length(vViewPosition)));d=smoothstep(1.25,.35,vO.y+(sin(vO.z*7.+vO.x*5.)+sin(vO.z*17.3)*.5)*.08)*(.55+.45*a);d=max(d,.05*a);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.13,.118,.10),d*.36*(1.-gSun.w*.4));roughnessFactor=mix(roughnessFactor,.88,d*.8);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.74,.78,.84),gMisc.x*.35*smoothstep(1.5,3.6,vO.y)*a);}`)};o.customProgramCacheKey=()=>'paint';return o}
export const autoGlass=new T.MeshPhysicalMaterial({color:0x04080a,roughness:.02,metalness:0,clearcoat:1,clearcoatRoughness:.01,envMapIntensity:1.5,transparent:true})
autoGlass.onBeforeCompile=f=>{f.fragmentShader=f.fragmentShader.replace('#include <opaque_fragment>',`{float fr=pow(1.-abs(dot(normalize(vViewPosition),normal)),3.);float a=clamp(.66+fr*.5+dot(outgoingLight,vec3(.3))*.45,.0,.97);outgoingLight/=a;diffuseColor.a=a;}
 #include <opaque_fragment>`)};autoGlass.customProgramCacheKey=()=>'aglass'
const plastic=mat(0x17191b,.62),lens=new T.MeshPhysicalMaterial({color:0xc9d2d6,roughness:.05,metalness:.65,clearcoat:1}),drl=glow(0xfff4e0,1),tailM=mat(0x6d0c08,.22),brakeL=mat(0x6d0c08,.22),amber=mat(0xc8680c,.3),head=glow(0xfff2da,1)
export const lampsOf={drl,head,tail:tailM,brake:brakeL}
tailM.emissive.set(0xff1005);brakeL.emissive.set(0xff1408)
const reflY=mat(0xe9a51c,.3),reflR=mat(0xb01c12,.3),reflW=mat(0xe8e8e6,.3),frameM=mat(0x26282a,.7,.3),alu=mat(0xb9bdbd,.36,.9)
export const contact=new T.MeshBasicMaterial({color:0,transparent:true,depthWrite:false,opacity:.75,map:canvas(128,128,c=>{let g=c.createRadialGradient(64,64,8,64,64,64);g.addColorStop(0,'rgba(0,0,0,.9)');g.addColorStop(.55,'rgba(0,0,0,.55)');g.addColorStop(1,'rgba(0,0,0,0)');c.fillStyle=g;c.fillRect(0,0,128,128)})})
export function grounding(o,z,w,d,x=0){let a=panel(o,contact,x,.03,z,w,d);a.rotation.x=-pi/2;a.receiveShadow=false;a.renderOrder=2;return a}
// ---- колесо: токарные профили, протектор, гайки, барабан
const tread=canvas(256,1024,(c,w,h)=>{c.fillStyle='#c9c9c9';c.fillRect(0,0,w,h);c.fillStyle='#1a1a1a';for(let x of [48,102,154,206])c.fillRect(x-4,0,8,h);for(let j=0;j<52;j++)for(let k=0;k<5;k++){c.save();c.translate([22,75,128,180,232][k],j*h/52+(k%2)*9);c.rotate(k==2?0:(k<2?.35:-.35));c.fillRect(-24,-1.8,48,3.6);c.restore()}})
tread.wrapS=tread.wrapT=T.RepeatWrapping
const tyreM=mat(0x1b1b1c,.88),treadM=new T.MeshStandardMaterial({color:0x202021,roughness:.92,map:tread,bumpMap:tread,bumpScale:3}),rimM=mat(0xc6cacc,.38,.55),rimD=mat(0x3a3d41,.35,.75),brakeM=mat(0x4a4038,.75,.4),_ds=rimM.side=rimD.side=tyreM.side=T.DoubleSide,sideT=label('315/80 R22.5   NORDTYR','#1b1b1c','#3c3c3d',9)
for(let m of [tailM,brakeL,amber])m.userData.dyn=1
const lathe=(pts,n=48)=>{let g=new T.LatheGeometry(pts.map(([r,z])=>new T.Vector2(r,z)),n);g.rotateX(pi/2);return g}
const wc=new Map()
function wheelGeo(r,w,dark,deep){let key=[r,w,dark,deep].join();if(wc.has(key))return wc.get(key)
 let g=new T.Group(),rr=r*.555,h=w/2
 obj(g,lathe([[r*.62,-h*.86],[r*.80,-h*1.02],[r*.93,-h*.96],[r*.985,-h*.82]]),tyreM);obj(g,lathe([[r*.985,h*.82],[r*.93,h*.96],[r*.80,h*1.02],[r*.70,h*.98],[r*.62,h*.86]]),tyreM)
 let t=lathe([[r*.985,-h*.82],[r,-h*.5],[r*1.004,0],[r,h*.5],[r*.985,h*.82]]),u=t.attributes.uv;for(let i=0;i<u.count;i++)u.setXY(i,u.getY(i),u.getX(i));obj(g,t,treadM)
 let rm=dark?rimD:rimM,d=deep?-1:1 // deep — вогнутый задний диск
 obj(g,lathe([[r*.63,h*.90],[rr*1.06,h*.93],[rr*1.01,h*.72],[rr*.96,h*(deep?.1:.55)],[rr*.90,h*(deep?-.25:.62)],[rr*.66,h*(deep?-.42:.80)],[rr*.44,h*(deep?-.40:.78)],[rr*.40,h*(deep?.30:.98)],[rr*.25,h*(deep?.62:1.12)],[.001,h*(deep?.66:1.14)]]),rm)
 for(let i=0;i<10;i++){let a=i*pi/5,z=h*(deep?-.32:.72);let b=cyl(g,black,rr*.78*sin(a),rr*.78*cos(a),z,rr*.105,.012);b.rotation.x=pi/2;let c=cyl(g,chrome,rr*.53*sin(a+.31),rr*.53*cos(a+.31),h*(deep?-.34:.84),.017,.05);c.rotation.x=pi/2;c.scale.y=.05}
 for(let k of [0,pi]){let o=group(g);o.rotation.z=k;panel(o,sideT,0,r*.79,h*1.025,r*.62,r*.075)}
 cyl(g,brakeM,0,0,-h*.35,rr*.86,w*.5).rotation.x=pi/2;mergeGroup(g);wc.set(key,g);return g}
export function wheel(p,k,z,r,wheels,dark,deep,kind){let a=group(p,k*(deep?.98:1.03),r,z);a.rotation.y=k*pi/2;let o=group(a);wheelGeo(r,deep?.60:.34,dark,deep).children.forEach(m=>o.add(m.clone()));wheels.push({o,a,k,z,r,x:a.position.x,kind});return a}
// ---- кабина
const SPEC=[ // Vela, Runa, Kask
 {H:3.96,rake:.36,roof:.95,nose:-1.36,grille:'bars'},{H:3.42,rake:.30,roof:.45,nose:-1.34,grille:'mesh'},{H:3.80,rake:.42,roof:.80,nose:-1.40,grille:'dark'}]
export function cabShell(p,v,paint,lite=false){
 let q=SPEC[v],H=q.H,ws=2.06,wt=3.04,zf=curve([[.38,q.nose+.16],[.62,q.nose+.02],[1.0,q.nose],[1.85,q.nose+.03],[ws,q.nose+.08],[wt,q.nose+q.rake],[wt+.12,q.nose+q.rake-(v==1?.0:.02)],[H-.42,q.nose+q.rake+.16+q.roof*.18],[H-.12,q.nose+q.rake+.38+q.roof*.35],[H,q.nose+q.rake+.95]])
 let hw=curve([[.38,1.18],[.7,1.245],[1.9,1.245],[ws,1.235],[wt,1.185],[H-.35,1.165],[H-.1,1.06],[H,.80]]),rc=y=>y<ws?.30:.24+.1*smooth((y-3)/.8),zr=y=>y>H-.35?1.02-(y-H+.35)*.5:1.05
 let ys=[.38,.50,.62,.80,.98,1.10,1.30,1.60,1.85,1.97,ws,2.25,2.5,2.75,2.95,wt,wt+.10,3.2].concat(v==1?[3.28,3.34,3.39,3.42]:[3.35,3.5,H-.25,H-.14,H-.05,H]).filter((y,i,a)=>!i||y>a[i-1]+.005)
 let fx=[0,.14,.3,.46,.62,.78,.92],na=7,sz=[-.86,-.70,-.64,-.5,-.25,0,.30,.36,.46,.64,.70,.86,1]
 let rows=ys.map(y=>{let w=hw(y),z0=zf(y),r=rc(y),bul=.10,L=[],zc=x=>z0+bul*(x/w)**2*(1+smooth((y-2)/1));let xf=w-r;for(let f of fx)L.push([xf*f,y,zc(xf*f)]);let ze=zc(xf);for(let i=0;i<=na;i++){let a=i/na*pi/2;L.push([xf+r*sin(a)**.92,y,ze+r*(1-cos(a)**.92)])}
  let zs=ze+r;for(let s of sz)L.push([w,y,max(zs+.004*sz.indexOf(s),s==1?zr(y):min(s,zr(y)-.01))]);L.push([w-.09,y,zr(y)+.05],[w*.5,y,zr(y)+.06],[0,y,zr(y)+.06]);return mirror(L)})
 let W=rows[0].length,half=(W-1)/2,cls=(j,i)=>{let k=i>=half?i-half:half-1-i,y=(ys[j]+ys[j+1])/2,z=(rows[j][half+k][2]+rows[j][half+k+1][2])/2,sideS=k>=fx.length+na
  if(y>ws&&y<wt){if(k<fx.length+2)return'g';if(k<fx.length+na+1)return'b';if(sideS&&z>-.80&&z<.36)return'g';if(sideS&&z<.46)return'b'}
  if(y>wt&&y<wt+.1&&k<fx.length+3)return'b'
  if(y<1.10&&sideS&&abs(z)<.64)return null;if(y<.62)return v==0?'p':'b';if(k<5&&y>.98&&y<1.97)return'b';return'p'}
 skin(rows,cls,{p:paint,g:autoGlass,b:plastic},p)
 let top=rows.at(-1),c=[0,H+.015,.1],P=[],I=[];top.forEach(a=>P.push(...a));P.push(...c);for(let i=1;i<W;i++)I.push(i-1,i,W);let cap=new T.Mesh(std(P,null,null,I),paint);cap.castShadow=true;p.add(cap)
 // арки
 for(let k of [-1,1]){let R=.66,P=[],I=[];for(let i=0;i<=20;i++){let a=i/20*pi,z=-cos(a)*R,y=.50+sin(a)*.62;for(let [x,d] of [[1.10,0],[1.262,0],[1.268,.05],[1.24,.10]])P.push(k*x,y+sin(a)*d,z*(1+d*.15));if(i)for(let s=1;s<4;s++){let n=i*4+s,m=n-4;k>0?I.push(m-1,m,n,m-1,n,n-1):I.push(m,m-1,n,n,m-1,n-1)}}let o=new T.Mesh(std(P,null,null,I),plastic);o.material.side=T.DoubleSide;o.castShadow=true;p.add(o)
  let arc=[];for(let i=0;i<=20;i++){let a=i/20*pi;arc.push([k*1.12,.50+sin(a)*.61,-cos(a)*.65])}tube(p,black,arc,.03,20,5)
  box(p,black,k*1.0,.80,0,.35,.6,1.2)}
 // салон, видимый через стекло
 {let sm=mat(0x5a5650,.9),dk=mat(0x17181a,.85),z=zf(ws);box(p,dk,0,1.94,-.62,2.3,.22,.95,.08);box(p,dk,0,2.02,z+.45,2.1,.10,.5,.04);box(p,sm,0,2.5,1.0,2.34,1.7,.05);box(p,sm,0,3.10,.05,2.2,.05,1.9);box(p,dk,0,1.45,.1,2.3,.05,2);for(let k of [-1,1]){box(p,dk,k*.61,1.78,.40,.52,.16,.52,.06);box(p,dk,k*.61,2.22,.70,.50,.82,.14,.06);box(p,dk,k*.61,2.72,.72,.28,.18,.10,.04);box(p,sm,k*1.19,1.72,-.1,.05,.6,1.6)}
  let w=obj(p,new T.TorusGeometry(.23,.02,8,28),dk,-.61,2.22,-.28);w.rotation.x=-.65;let d=sitter(o_seed++);d.position.set(-.61,1.88,.42);p.add(d);if(v==0)for(let k of [-1,1])for(let i=0;i<5;i++)cyl(p,sm,k*(1.06-i*.035),2.55,zf(2.55)+.22+i*.03,.028,.95)}
 return {zf,hw,H,q}}
let o_seed=1
const meshT=canvas(128,128,c=>{c.fillStyle='#5a5c5e';c.fillRect(0,0,128,128);c.fillStyle='#050505';for(let i=0;i<9;i++)for(let j=0;j<9;j++){c.beginPath();c.ellipse(8+i*16+(j%2)*8,8+j*16,6.6,5.8,0,0,7);c.fill()}});meshT.wrapS=meshT.wrapT=T.RepeatWrapping;meshT.repeat.set(9,6)
const meshM=mat(0x6c6f72,.5,.35,meshT)
export function lamp(p,k,x,y,z,w,h,ry,strip){let o=group(p,k*x,y,z);o.rotation.y=-k*ry;box(o,black,0,0,.05,w+.05,h+.05,.16,.04,3);box(o,mat(0x9aa2a6,.2,.9),0,0,-.01,w,h,.07,.03,3);for(let i of [-1,1]){let b=orb(o,head,i*w*.22,.0,-.045,.042,.042,.02);let r=obj(o,new T.TorusGeometry(.05,.009,8,24),chrome,i*w*.22,0,-.045)}
 if(strip){box(o,drl,0,h*.5-.015,-.05,w*.96,.018,.02,.006);box(o,drl,k*w*.46,0,-.05,.016,h*.8,.02,.006)}return o}
export function makeTractor(p,o){ // o:{v,paint,rim,lamp,bar,beacon}
 let r={wheels:[],blink:[],beacons:[],front:group(p)},f=r.front,v=o.v,{zf,H,q}=cabShell(f,v,o.paint),n=q.nose,trim=v==0?chrome:v==1?plastic:alu
 // решётка
 box(f,meshM,0,1.47,n+.055,1.56,.98,.05,.05)
 if(v==0)for(let j=0;j<6;j++){let y=1.08+j*.155,b=.70+j*.018;box(f,o.paint,0,y,n-.012,b*2,.085,.05,.02);box(f,chrome,0,y+.048,n-.032,b*2,.018,.03,.008);for(let k of [-1,1]){let e=box(f,chrome,k*(b+.09),y+.075,n-.004,.20,.018,.035,.008);e.rotation.z=k*.30;e.rotation.y=-k*.12}}
 if(v==1){for(let j=0;j<4;j++)box(f,plastic,0,1.12+j*.24,n-.005,1.5,.10,.06,.03,3);box(f,o.paint,0,1.93,n-.01,1.60,.13,.07,.03,3);for(let k of [-1,1])box(f,o.paint,k*.80,1.47,n+.01,.10,.94,.08,.03,3).rotation.z=-k*.05}
 if(v==2){for(let j=0;j<5;j++){let y=1.06+j*.20;box(f,plastic,0,y,n-.01,1.62-j*.05,.05,.07,.02);for(let i=-7;i<=7;i++)box(f,rubber,i*.105,y+.1,n+.012,.045,.13,.03,.01).rotation.z=.5}box(f,alu,0,1.99,n-.004,1.3,.022,.04,.01);for(let k of [-1,1])box(f,alu,k*.86,1.52,n+.012,.022,1.0,.05,.01).rotation.z=-k*.10}
 panel(f,label(['VELA','RUNA','KASK'][v],'#101214','#cfd3d5',5),0,v==1?1.93:2.0,n-.028+(v==0?-.0:-.02),.40,.08,pi)
 // бампер, фары, туманки, номер
 for(let k of [-1,1]){lamp(f,k,.93,v==2?.90:.84,n+.10,.44,v==1?.26:.21,.32,v!=1);box(f,black,k*.93,.545,n+.12,.40,.15,.08,.03,3).rotation.y=-k*.28;let fg=orb(f,lens,k*.93,.545,n+.075,.058,.058,.02);let bm=mat(0xb8680e,.3);bm.userData.dyn=1;let b=box(f,bm,k*1.175,.86,n+.30,.05,.17,.13,.02);r.blink.push([b.material,k])
  link(f,chrome,[k*.55,.47,n-.02],[k*.55,.47,n+.1],.018)
  // щётки, поручни, ручки, петли, швы дверей
  let z=zf(2.08);link(f,black,[k*.72,2.03,z-.03],[k*.33,2.13,z-.015],.013);link(f,black,[k*.05,2.115,z-.012],[k*.62,2.155,z+.005],.008)
  for(let zz of [-.80,.41]){let s=box(f,black,k*1.248,1.52,zz,.006,.98,.010)}box(f,black,k*1.248,1.04,-.2,.006,.010,1.2);box(f,black,k*1.249,1.80,.20,.012,.085,.24,.02);box(f,o.paint,k*1.262,1.81,.20,.02,.045,.20,.01)
  link(f,chrome,[k*1.262,1.25,.50],[k*1.262,2.75,.52],.015);for(let y of [1.25,2.75])link(f,chrome,[k*1.262,y,.51],[k*1.2,y,.51],.012)
  // ступени
  box(f,plastic,k*1.17,.72,-.74,.16,.62,.16,.03)
  for(let y of [.42,.72]){box(f,black,k*1.14,y,.78,.24,.045,.34,.01);box(f,alu,k*1.14,y+.027,.78,.20,.008,.30)}box(f,o.paint,k*1.215,.80,.83,.06,.80,.42,.03)
  // зеркала
  let m=group(f,k*1.52,2.45,-.98);box(m,o.paint,0,.05,-.02,.26,.86,.17,.07,4);box(m,black,0,.05,.06,.235,.82,.05,.03);for(let y of [-.33,.42])box(f,black,k*1.37,2.5+y,-.92,.30,.05,.07,.02);box(f,black,k*1.33,2.95,-1.12,.20,.22,.24,.06)
  // боковой обтекатель за кабиной
  let sp=box(f,o.paint,k*1.17,2.35,1.27,.045,H-1.75,.50,.02);sp.rotation.y=k*.03
  r.steps=1}
 // козырёк, верхние фары, маячки
 let vz=zf(3.10);let vis=box(f,v==1?plastic:mat(0x0c1012,.12),0,3.10,vz-.13,2.10,.045,.24,.02,3);vis.rotation.x=.42
 for(let i=-2;i<=2;i++)box(f,mat(0xc87a14,.3),i*.42,H-.30+(abs(i)<2?.03:0),zf(H-.28)-.012+abs(i)*.01,.10,.035,.03,.01)
 if(o.lamp){let y=H-.52-(v==1?-.18:0),z=zf(y)-.05;for(let i of [-.72,-.28,.28,.72]){let g=group(f,i,y,z+abs(i)*.05);cyl(g,black,0,0,0,.098,.07).rotation.x=pi/2;cyl(g,chrome,0,0,-.03,.088,.02).rotation.x=pi/2;let b=cyl(g,head,0,0,-.043,.066,.006);b.rotation.x=pi/2}link(f,alu,[-.95,y-.11,z+.02],[.95,y-.11,z+.02],.022)}
 if(o.beacon)for(let k of [-1,1]){let m=mat(0xd87808,.15);m.emissive.set(0xff8a10);cyl(f,black,k*.82,H-.02,.35,.085,.08);let b=cyl(f,m,k*.82,H+.08,.35,.07,.14);r.beacons.push(m)}
 if(o.bar){let z=n-.17;tube(f,chrome,[[-.86,.42,z+.12],[-.80,.50,z],[-.70,1.32,z],[-.55,1.42,z],[.55,1.42,z],[.70,1.32,z],[.80,.50,z],[.86,.42,z+.12]],.034,60,10);for(let y of [.62,.95])link(f,chrome,[-.78,y,z],[.78,y,z],.024);for(let k of [-1,1])link(f,chrome,[k*.72,.8,z],[k*.72,.8,n+.05],.02)}
 panel(f,label('NL 7196','#eeeeea','#15181c',4.6),0,.50,n+.028,.52,.113,pi);box(f,black,0,.50,n+.055,.56,.15,.05,.01)
 // рама, бак, ящик АКБ, седло, шланги, крылья, выхлоп
 let s=p;for(let k of [-1,1]){box(s,frameM,k*.40,.88,1.95,.09,.27,6.3);box(s,alu,k*.93,.66,1.86,.55,.60,k<0?1.35:1.0,.12,4);for(let z of k<0?[1.4,2.3]:[1.55,2.15])box(s,black,k*.93,.66,z,.565,.615,.05,.125,4);cyl(s,black,k*.93,.98,1.5,.055,.05)
  if(k>0){let e=cyl(s,mat(0x7d7a74,.45,.8),k*.90,.62,2.62,.20,.5);e.rotation.z=pi/2}
  // задние крылья
  let P=[],I=[];for(let i=0;i<=18;i++){let a=(-.05+i/18*1.1)*pi,z=3.69-cos(a)*.63,y=.52+sin(a)*.63;for(let x of [.70,1.255])P.push(k*x,y,z);if(i){let n=i*2+1,m=n-2;I.push(m-1,m,n,m-1,n,n-1)}}let g=new T.Mesh(std(P,null,null,I),plastic);g.castShadow=true;s.add(g);box(s,rubber,k*.98,.42,4.36,.54,.42,.02);box(s,o.paint,k*1.235,.66,1.86,.03,.62,2.2,.01).visible=v!=1
  box(s,tailM,k*.92,.78,4.72,.34,.13,.05,.015);box(s,brakeL,k*.80,.78,4.75,.10,.10,.02);box(s,amber,k*1.03,.78,4.75,.08,.10,.02)}
 box(s,frameM,0,.80,4.68,1.9,.14,.08);let fw=cyl(s,mat(0x1c1c1c,.35,.7),0,1.08,3.68,.46,.07);box(s,black,0,.97,3.68,.9,.14,.6);box(s,alu,0,1.03,2.55,.78,.025,1.0)
 for(let [i,c] of [[-.18,0xa01c14],[0,0x16181a],[.18,0xc79a14]]){let pts=[];for(let j=0;j<=46;j++){let t=j/46;pts.push([i+.045*cos(j*1.9),1.78-.32*sin(t*pi)+.045*sin(j*1.9),1.18+t*1.05])}tube(s,mat(c,.5),pts,.012,180,5)}
 cyl(s,black,-.55,1.9,1.18,.09,1.4);box(s,black,.45,1.5,1.13,.5,.5,.12,.03)
 for(let k of [-1,1]){wheel(s,k,0,.522,r.wheels,o.rim,false,'steer');wheel(s,k,3.69,.522,r.wheels,o.rim,true,'drive')}
 for(let z of [0,3.69]){let a=cyl(s,frameM,0,.52,z,.075,1.7);a.rotation.z=pi/2;orb(s,frameM,0,.52,z,.21,.2,.24);for(let k of [-1,1]){box(s,frameM,k*.52,.60,z,.08,.05,1.2);cyl(s,rubber,k*.55,.78,z+.35,.10,.24)}}
 let keep=o=>o.parent==f||r.beacons.includes(o.material)
 mergeGroup(f);for(let c of [...s.children])if(c.isMesh){}let st=group(s);[...s.children].forEach(c=>{if(c.isMesh)st.add(c)});mergeGroup(st);for(let z of [0,3.69])grounding(p,z,2.9,1.9);grounding(p,1.85,2.9,6.2)
 r.shell=st;return r}
// ---- полуприцеп
const canvasT=()=>{let m=mat(0xc4bcab,.62,0,tex('canvas.jpg',3,1));return m}
function sideSheet(p,m,k,z0,z1,y0,y1,fn,nx,ny=8){let P=[],U=[],I=[];for(let j=0;j<=ny;j++)for(let i=0;i<=nx;i++){let z=mix(z0,z1,i/nx),y=mix(y0,y1,j/ny);P.push(k*fn(z,(y-y0)/(y1-y0)),y,z);U.push(z/4,y/2.6);if(i&&j){let n=j*(nx+1)+i,a=n-nx-1;k>0?I.push(a-1,n,a,a-1,n-1,n):I.push(a-1,a,n,a-1,n,n-1)}}let o=new T.Mesh(std(P,null,U,I),m);o.castShadow=o.receiveShadow=true;p.add(o)}
export const loads=[24,29,26.5,27] // тонны груза: тент, цистерна, контейнер, сталь
export function makeTrailer(body,cargo,o){let r={wheels:[],cargoMeshes:[]},K=o.kind,low=K==3
 for(let k of [-1,1]){if(low){box(body,frameM,k*.42,1.06,.7,.12,.24,4.4);box(body,frameM,k*.42,.72,5.2,.12,.26,5.0);box(body,frameM,k*.42,1.0,9.7,.12,.24,4.9)}else{box(body,frameM,k*.42,.98,5.3,.12,.30,13.2);box(body,frameM,k*1.2,1.10,5.25,.06,.14,13.4)}
  for(let z of [7.71,8.93,10.15]){wheel(body,k,z,.50,r.wheels,o.rim,false,'trail');let P=[],I=[];for(let i=0;i<=12;i++){let a=(.12+i/12*.76)*pi;for(let x of [.82,1.24])P.push(k*x,.50+sin(a)*.57,z-cos(a)*.57);if(i){let n=i*2+1,m=n-2;I.push(m-1,m,n,m-1,n,n-1)}}let g=new T.Mesh(std(P,null,null,I),plastic);g.castShadow=true;body.add(g);cyl(body,rubber,k*.55,.80,z+.3,.10,.26);box(body,frameM,k*.55,.62,z-.05,.08,.06,.9)}
  box(body,rubber,k*1.0,.40,10.85,.44,.50,.02);
  if(!low){for(let h of [.52,.80])box(body,alu,k*1.20,h,5.0,.035,.12,3.6,.01);for(let z of [3.4,5,6.6])box(body,frameM,k*1.15,.78,z,.06,.62,.06);cyl(body,alu,k*.95,.72,4.4,.19,1.1).rotation.x=pi/2;cyl(body,frameM,k*.80,.62,2.3,.055,.95);box(body,frameM,k*.80,.13,2.3,.30,.04,.30)}
  for(let j=0;j<7;j++)box(body,reflY,k*1.262,low&&j>1&&j<5?.62:1.06,-.6+j*2.05,.012,.05,.11)
  let t=group(body,k*.90,.70,12.02);box(t,black,0,0,-.03,.56,.20,.08,.03,3);for(let [i,m] of [[-.17,amber],[-.02,tailM],[.15,brakeL]]){box(t,m,k*-i,0,.015,.13,.135,.03,.012);for(let a=-2;a<=2;a++)box(t,m,k*-i,a*.026,.032,.12,.004,.004)}
  box(body,low?reflR:reflY,k*.74,.93,12.03,.95,.13,.01);for(let i=0;i<5;i++){let b=box(body,low?reflY:reflR,k*(.35+i*.2),.93,12.036,.07,.17,.004);b.rotation.z=.7}}
 for(let z=.2;z<12;z+=1.35)box(body,frameM,0,low&&z>2.9&&z<7.3?.72:.98,z,2.3,.12,.07)
 for(let z of [7.71,8.93,10.15])cyl(body,frameM,0,.50,z,.065,1.7).rotation.z=pi/2
 box(body,alu,0,.44,11.95,2.42,.14,.10,.02);for(let k of [-1,1])box(body,frameM,k*.55,.66,11.8,.07,.5,.08);box(body,black,0,.70,11.98,.62,.22,.05);panel(body,label('NL 3026','#eeeeea','#15181c',4.6),0,.70,12.012,.52,.113);cyl(body,frameM,0,.98,0,.045,.3)
 if(low){for(let [z,l,h] of [[.8,4.3,1.18],[5.2,4.5,.88],[9.8,4.5,1.18]]){for(let i=0;i<9;i++)box(body,deck,-1.08+i*.27,h,z,.255,.045,l);for(let k of [-1,1])box(body,alu,k*1.235,h-.03,z,.05,.17,l,.01)}for(let z of [2.95,7.5]){box(body,alu,0,1.03,z,2.5,.32,.05)}box(body,alu,0,1.65,-1.32,2.46,.95,.05,.01);for(let i=-4;i<=4;i++)box(body,frameM,i*.28,1.65,-1.285,.04,.93,.03)}
 else box(body,frameM,0,1.17,5.25,2.46,.06,13.4)
 if(K==0){let m=canvasT();box(cargo,m,0,3.965,5.25,2.46,.045,13.42,.02);box(cargo,alu,0,2.6,-1.44,2.48,2.76,.05,.02)
  for(let k of [-1,1]){sideSheet(cargo,m,k,-1.42,11.93,1.20,3.93,(z,t)=>1.246+.008*sin(z*11.8)*(1-abs(t*2-1)**3)+.0022*sin(z*27+t*5)-.018*sin(t*pi)*sin(z*.94)**2+.006*(1-t)*sin(z*23.6),240,10)
   for(let y of [1.215,3.93])box(cargo,alu,k*1.245,y,5.25,.045,.075,13.42,.01)
   for(let j=0;j<25;j++){let z=-1.2+j*.545;box(cargo,black,k*1.262,1.42,z,.012,.42,.042);box(cargo,chrome,k*1.273,1.27,z,.02,.085,.055,.008)}
   panel(cargo,label('NORDLINE','#c4bcab','#24506e',5.5),k*1.275,2.9,5.2,4.4,.8,k*pi/2)
   box(cargo,alu,k*1.205,2.58,12.0,.07,2.74,.07,.01);box(cargo,reflR,k*1.17,2.58,12.045,.05,2.5,.006)}
  box(cargo,doorM,0,3.925,11.965,2.44,.14,.11,.01);box(cargo,frameM,0,1.215,11.965,2.44,.09,.11,.01);for(let k of [-1,1])box(cargo,frameM,k*1.02,3.93,12.025,.10,.05,.02,.006)
  doors(doorM)
  panel(cargo,label('NORDLINE','#1f4763','#f2f0ea',5.2),-.48,3.38,12.014,.62,.12);panel(cargo,label('SPEDITION · NORDVIK','#1f4763','#f2f0ea',11),-.48,3.27,12.014,.62,.057);panel(cargo,limT,.48,3.36,12.014,.60,.20)
  panel(cargo,label('TIR','#1c56a4','#ffffff',1.6),.48,2.42,12.014,.30,.19);panel(cargo,label('KEIN DIESEL IM TANK','#e8e6df','#8a1a14',8),-.48,2.36,12.014,.52,.065)}
 function doors(m){for(let k of [-1,1]){box(cargo,m,k*.605,2.56,11.985,1.17,2.62,.05,.01);for(let x of [.10,.86]){cyl(cargo,chrome,k*x,2.56,12.045,.017,2.62);for(let y of [1.32,3.8])box(cargo,chrome,k*x,y,12.045,.075,.09,.05,.01)}for(let y of [1.5,2.2,2.95,3.65])box(cargo,black,k*1.16,y,12.03,.10,.065,.05,.01);for(let [x,s] of [[.10,1],[.86,-1]]){box(cargo,chrome,k*(x+s*.17),1.78,12.085,.36,.042,.022,.008);box(cargo,black,k*(x+s*.17),1.78,12.055,.15,.15,.03,.01);box(cargo,chrome,k*x,1.78,12.06,.07,.11,.045,.01);for(let y of [2.15,2.9,3.35])box(cargo,frameM,k*x,y,12.035,.085,.055,.045,.008);for(let y of [1.262,3.862])box(cargo,chrome,k*x,y,12.055,.11,.05,.05,.01)}for(let y of [1.5,2.2,2.95,3.65])box(cargo,chrome,k*1.06,y,12.018,.24,.055,.012,.004);for(let x of [.03,1.18])box(cargo,black,k*x,2.56,12.012,.018,2.58,.012,.004);for(let y of [1.262,3.858])box(cargo,black,k*.605,y,12.012,1.15,.018,.012,.004);box(cargo,reflY,k*.98,1.62,12.015,.20,.52,.01);box(cargo,black,0,2.56,11.99,.012,2.6,.05)}for(let k of [-1,1]){let L=box(cargo,tailM,k*1.12,3.98,12.0,.10,.035,.03)}}
 if(K==2){let c=pbr('box_profile_metal_sheet',{color:0x5e1c14,roughness:1,metalness:0},1,1);c.normalMap=null;c.roughnessMap=null;c.roughness=.62;c.map=sideD;let corr=z=>{let f=((z/.28)%1+1)%1;return clamp(abs(f-.5)*4-.5,0,1)}
  for(let k of [-1,1]){sideSheet(cargo,c,k,-1.38,11.88,1.28,3.80,z=>1.19+.040*corr(z),470,1);for(let y of [1.26,3.86])box(cargo,c,k*1.215,y,5.25,.06,.14,13.4,.01);for(let z of [-1.38,11.9])box(cargo,c,k*1.205,2.57,z,.09,2.72,.12,.01);for(let z of [-1.38,11.9])for(let y of [1.25,3.9])box(cargo,frameM,k*1.19,y,z,.13,.12,.18,.01)}
  let P=[],I=[],n=236;for(let i=0;i<=n;i++){let z=mix(-1.38,11.9,i/n);for(let x of [-1.2,1.2])P.push(x,3.87+.02*corr(z),z);if(i){let b=i*2+1,m=b-2;I.push(m-1,b,m,m-1,b-1,b)}}let rf=new T.Mesh(std(P,null,null,I),c);rf.castShadow=rf.receiveShadow=true;cargo.add(rf);box(cargo,c,0,2.57,-1.4,2.36,2.6,.04)
  let c2=c.clone();c2.map=doorT;box(cargo,c,0,3.83,11.90,2.36,.13,.13,.01);box(cargo,c,0,1.27,11.90,2.36,.13,.13,.01);for(let k of [-1,1]){box(cargo,black,k*.02,2.56,11.962,.02,2.5,.012);for(let x of [.22,.88])box(cargo,black,k*(x-.12),1.88,11.985,.13,.13,.03,.01);box(cargo,c2,k*.59,2.56,11.93,1.14,2.52,.05,.01);for(let x of [.22,.88]){cyl(cargo,alu,k*x,2.56,11.99,.02,2.56);for(let y of [1.36,2.1,3.0,3.76])box(cargo,alu,k*x,y,11.985,.10,.07,.05,.01);box(cargo,alu,k*(x-.12),1.88,12.02,.26,.035,.02,.008)}for(let y=0;y<4;y++)box(cargo,c,k*.59,1.62+y*.62,11.965,1.0,.05,.03,.01);for(let y of [1.5,2.2,2.95,3.65])box(cargo,black,k*1.15,y,11.98,.10,.07,.05,.01)}
  panel(cargo,label('NRDU 719604 2','#5e1c14','#e8e2d8',6),.60,3.40,11.99,.86,.14);panel(cargo,label('MAX GROSS 30480 KG','#5e1c14','#e8e2d8',8),.60,3.18,11.99,.70,.08);for(let k of [-1,1]){panel(cargo,label('NORDLINE','#5e1c14','#ece6da',4.2),k*1.236,2.95,9.0,3.6,.85,k*pi/2)}}
 if(K==1){let tm=new T.MeshPhysicalMaterial({color:0xc9cfd2,roughness:.20,metalness:1,clearcoat:.3}),g=lathe([[.001,-6.72],[.55,-6.68],[.95,-6.52],[1.13,-6.30],[1.18,-6.05],[1.18,6.05],[1.13,6.30],[.95,6.52],[.55,6.68],[.001,6.72]],72);obj(cargo,g,tm,0,2.42,5.25);
  for(let j=0;j<8;j++)obj(cargo,new T.TorusGeometry(1.182,.022,8,64),alu,0,2.42,-.55+j*1.66);for(let k of [-1,1]){box(cargo,alu,k*.36,3.64,5.25,.03,.05,11.2);for(let j=0;j<12;j++)cyl(cargo,alu,k*.62,3.74,-.2+j*1.0,.012,.38);link(cargo,alu,[k*.62,3.92,-.2],[k*.62,3.92,10.8],.016);cyl(cargo,alu,k*1.02,1.30,5.6,.085,9.0).rotation.x=pi/2;box(cargo,frameM,k*.75,1.30,.6,.3,.35,.8);for(let z of [.6,5.2,9.6])box(cargo,frameM,k*.62,1.40,z,.5,.4,.22)}
  for(let j=0;j<11;j++)box(cargo,frameM,0,3.63,.2+j,.72,.02,.55);for(let z of [1.8,5.2,8.6]){cyl(cargo,alu,0,3.68,z,.27,.14);cyl(cargo,chrome,0,3.76,z,.22,.04)}
  for(let k of [.28,.70])link(cargo,alu,[k,1.0,12.05],[k,3.75,11.72],.018);for(let j=0;j<9;j++)link(cargo,alu,[.28,1.2+j*.3,12.03-j*.034],[.70,1.2+j*.3,12.03-j*.034],.014)
  let pl=label('30\n1202','#e07818','#111',1.5);panel(cargo,label('33 / 1203','#e07818','#111',2.6),-.45,1.95,12.0,.42,.17);let d=group(cargo,-.45,2.55,11.96);d.rotation.z=pi/4;box(d,mat(0xb8261a,.4),0,0,0,.34,.34,.012);box(d,reflW,0,0,.004,.30,.30,.012);box(d,mat(0xb8261a,.4),0,0,.008,.28,.28,.012)
  cyl(cargo,alu,0,2.42,11.955,.21,.06).rotation.x=pi/2;obj(cargo,new T.TorusGeometry(.19,.014,6,32),chrome,0,2.42,11.985);for(let i=0;i<8;i++)cyl(cargo,frameM,.155*cos(i*pi/4),2.42+.155*sin(i*pi/4),11.985,.012,.014).rotation.x=pi/2;
  box(cargo,alu,0,1.42,11.7,1.9,.55,.5,.04);for(let i of [-.5,0,.5]){cyl(cargo,chrome,i,1.40,11.98,.075,.08).rotation.x=pi/2;box(cargo,mat(0xc02818,.4),i+.1,1.5,12.0,.10,.03,.04)}obj(cargo,new T.TorusGeometry(1.10,.012,6,64),reflR,0,2.42,11.55)}
 if(K==3){let sm=mat(0x6d7478,.38,.85),dk=mat(0x08090a,.9),st=mat(0xd86a16,.7),pw=pbr('weathered_planks',{color:0xc79a66});r.packs=[]
  for(let j=0;j<3;j++){let z=[.75,5.2,9.75][j],h=[1.2,.90,1.2][j],pk=group(cargo);pk.userData.pack=1;for(let i of [-1.2,-.4,.4,1.2]){box(pk,pw,0,h+.05,z+i,2.2,.10,.12);box(pk,pw,0,h+.72,z+i,2.2,.06,.10)}
   for(let y=0;y<2;y++)for(let b=0;b<4;b++)for(let a=-3;a<=3;a++){let Y0=h+.10+y*.66+b*.142+.07,X=a*.30;box(pk,sm,X,Y0,z,.292,.134,3.9,.012,1);for(let e of [-1,1]){box(pk,dk,X,Y0,z+e*1.951,.262,.105,.004)}}
   for(let i of [-1.35,0,1.35]){box(pk,st,0,h+1.375,z+i,2.16,.012,.07);for(let k of [-1,1]){let s=link(pk,st,[k*1.08,h+1.37,z+i],[k*1.23,h-.02,z+i],.01);s.scale.x=.035;s.scale.z=.008;s.rotateY(pi/2);box(pk,chrome,k*1.17,h+.55,z+i,.03,.14,.08,.01)}}mergeGroup(pk);r.packs.push(pk)}
  }
 mergeGroup(cargo,o=>o.parent?.userData.pack||o.userData.merged);let st=group(body);[...body.children].forEach(c=>{if(c.isMesh)st.add(c)});mergeGroup(st);for(let z of [7.71,8.93,10.15])grounding(body,z,2.9,1.7);grounding(body,5.2,2.8,14);return r}
const limT=mat(0xffffff,.5,0,canvas(384,128,(c,w,h)=>{c.fillStyle='#c2c0b8';c.fillRect(0,0,w,h);c.textAlign='center';c.textBaseline='middle';[60,70,80].forEach((n,i)=>{let x=64+i*128;c.fillStyle='#f4f2ec';c.beginPath();c.arc(x,64,56,0,7);c.fill();c.lineWidth=9;c.strokeStyle='#b81c14';c.beginPath();c.arc(x,64,50,0,7);c.stroke();c.fillStyle='#151515';c.font='bold 54px Arial';c.fillText(n,x,68)})}))
const deck=pbr('weathered_planks',{color:0x8a6a4a}),alu2=mat(0xb2b0a8,.45,.35),doorT=canvas(256,512,(c,w,h)=>{c.fillStyle='#fff';c.fillRect(0,0,w,h);let g=c.createLinearGradient(0,h*.45,0,h);g.addColorStop(0,'rgba(120,108,90,0)');g.addColorStop(.7,'rgba(118,106,88,.30)');g.addColorStop(1,'rgba(92,82,68,.62)');c.fillStyle=g;c.fillRect(0,0,w,h);c.filter='blur(2px)';for(let i=0;i<260;i++){let y=h*(1-rand(i)**1.7*.8),l=10+rand(i+1)*70;c.fillStyle=`rgba(96,86,72,${.02+rand(i+2)*.07})`;c.fillRect(rand(i+3)*w,y-l,1.5+rand(i+4)*4,l)}}),dirtC=(()=>{let m=dirtT.clone();m.wrapS=m.wrapT=T.RepeatWrapping;m.repeat.set(.5,1);return m})(),doorM=mat(0xc2c0b8,.42,.15,doorT),sideD=(()=>{let m=doorT.clone();m.wrapS=T.MirroredRepeatWrapping;m.wrapT=T.ClampToEdgeWrapping;m.repeat.set(.5,1.032);m.offset.set(0,-.508);return m})()
// ---- легковые: профиль станций по длине
const CARS=[ // [z, низ, пояс, верх, полуширина пояса, полуширина крыши]
 {L:4.3,w:.90,wb:1.32,s:[[-2.12,.36,.56,.60,.62,.50],[-2.05,.24,.68,.74,.78,.62],[-1.75,.20,.76,.86,.87,.70],[-1.20,.20,.84,.96,.90,.74],[-.92,.20,.88,1.00,.90,.74],[-.30,.20,.92,1.36,.905,.62],[.05,.20,.93,1.44,.905,.60],[.62,.20,.94,1.46,.905,.60],[1.25,.20,.96,1.43,.90,.59],[1.42,.20,.97,1.40,.89,.58],[1.95,.22,.99,1.10,.86,.62],[2.10,.26,.84,.92,.80,.62],[2.17,.36,.62,.66,.70,.56]]},
 {L:4.8,w:.92,wb:1.42,s:[[-2.40,.36,.54,.58,.64,.52],[-2.32,.24,.66,.72,.80,.64],[-1.95,.19,.75,.84,.89,.72],[-1.30,.19,.84,.95,.92,.76],[-1.00,.19,.87,.98,.92,.76],[-.32,.19,.91,1.34,.925,.62],[.05,.19,.92,1.42,.925,.60],[.75,.19,.94,1.45,.925,.60],[1.55,.19,.96,1.42,.92,.59],[1.95,.19,.97,1.36,.90,.58],[2.28,.22,.97,1.08,.87,.64],[2.38,.28,.84,.92,.82,.66],[2.43,.38,.62,.66,.72,.58]]},
 {L:4.6,w:.95,wb:1.38,s:[[-2.25,.44,.68,.73,.70,.56],[-2.18,.32,.82,.90,.84,.68],[-1.85,.27,.94,1.04,.92,.76],[-1.20,.27,1.02,1.12,.95,.79],[-.95,.27,1.05,1.15,.95,.79],[-.38,.27,1.08,1.56,.955,.68],[0,.27,1.09,1.66,.955,.66],[.7,.27,1.11,1.69,.955,.66],[1.5,.27,1.13,1.66,.95,.65],[1.88,.27,1.14,1.60,.93,.64],[2.18,.30,1.12,1.20,.90,.70],[2.26,.36,.90,.98,.85,.70],[2.30,.46,.70,.74,.76,.62]]},
 {L:5.4,w:.99,wb:1.62,s:[[-2.65,.42,.70,.76,.74,.60],[-2.58,.30,.86,.95,.88,.72],[-2.25,.26,1.02,1.14,.96,.80],[-1.95,.26,1.10,1.24,.98,.82],[-1.25,.26,1.16,1.98,.99,.80],[-.95,.26,1.18,2.22,.99,.82],[-.2,.26,1.2,2.36,.99,.84],[1.2,.26,1.2,2.38,.99,.84],[2.4,.26,1.2,2.36,.985,.84],[2.62,.28,1.2,2.28,.98,.84],[2.70,.34,1.1,2.0,.96,.84],[2.72,.5,1.0,1.4,.94,.84]]},
 {L:3.7,w:.83,wb:1.17,s:[[-1.82,.38,.60,.65,.60,.48],[-1.76,.26,.74,.80,.74,.58],[-1.50,.21,.82,.92,.81,.66],[-1.15,.21,.87,.98,.83,.69],[-.98,.21,.90,1.02,.83,.69],[-.42,.21,.94,1.44,.835,.60],[-.05,.21,.95,1.52,.835,.60],[.5,.21,.97,1.53,.835,.60],[1.0,.21,.99,1.50,.83,.59],[1.25,.21,1.00,1.46,.82,.58],[1.66,.24,1.02,1.18,.80,.62],[1.78,.28,.88,.98,.75,.60],[1.84,.38,.66,.70,.66,.54]]},
 {L:4.75,w:.92,wb:1.42,s:[[-2.36,.36,.56,.60,.64,.52],[-2.28,.24,.68,.74,.80,.64],[-1.92,.19,.77,.86,.89,.72],[-1.28,.19,.86,.97,.92,.76],[-.98,.19,.89,1.00,.92,.76],[-.32,.19,.93,1.36,.925,.63],[.05,.19,.94,1.45,.925,.62],[.75,.19,.96,1.48,.925,.62],[1.65,.19,.98,1.46,.92,.62],[2.02,.19,.99,1.43,.91,.61],[2.26,.22,1.00,1.22,.89,.66],[2.36,.28,.86,.96,.84,.68],[2.41,.38,.64,.70,.74,.60]]}]
const cg=new Map(),carWheel=(()=>{let g=new T.Group();obj(g,lathe([[.21,-.10],[.29,-.112],[.325,-.09],[.33,0],[.325,.09],[.29,.112],[.21,.10]],32),tyreM);obj(g,lathe([[.225,.10],[.21,.06],[.20,.02],[.001,.02]],32),black);for(let i=0;i<5;i++){let a=i*pi*.4;for(let d of [-.13,.13]){let b=box(g,rimM,.115*cos(a+d),.115*sin(a+d),.075,.20,.026,.03,.01);b.rotation.z=a+d*.4}}cyl(g,rimM,0,0,.08,.045,.04).rotation.x=pi/2;obj(g,new T.TorusGeometry(.208,.014,6,32),rimM,0,0,.09);return mergeGroup(g)})()
export function carModel(p,type,color,police=false,wreck=0){let key=[type,color,police,wreck].join();if(!cg.has(key)){let g=new T.Group(),D=CARS[type],S=D.s,paint=carPaint(color,.28,.35)
  // уплотняем станции
  let ST=[];for(let i=1;i<S.length;i++)for(let t=0;t<3;t++)ST.push(S[i-1].map((a,k)=>mix(a,S[i][k],t/3)));ST.push(S.at(-1))
  let row=([z,b,h,t,w,r])=>{let gl=t-h>.22,m=(b+h)/2,p1=min(m+.12,h-.075),p3=min(b+.17,b+(h-b)*.38),L=[[0,t+.020,z],[r*.35,t+.017,z],[r*.65,t+.008,z],[r*.87,t-.008,z],[r,t-.030,z],[r+.022,t-.062*(gl?1:.5),z]];for(let i=1;i<4;i++){let f=i/4;L.push(gl?[mix(r+.022,w*.962,f**.90),mix(t-.062,h+.015,f),z]:[mix(r+.022,w*.965,f),mix(t-.03,h+.01,f),z])}L.push([w*.972,h,z],[w*.996,h-.055,z],[w,p1,z],[w*.984,max(m-.02,p3+.02),z],[w*.992,p3,z],[w*.955,b+.05,z],[w*.86,b,z]);return mirror(L)}
  let rows=ST.map(row);if(wreck)rows=rows.map(r=>r.map(([x,y,z])=>{let d=clamp((-1.0-z)/1.2)*wreck;return [x*(1+.06*d*sin(z*9)),y+d*(.16*sin(x*7+z*5)+.10),z+d*(.75+.2*sin(x*5))]}))
  let W=rows[0].length,half=(W-1)/2,R=.385,za=S[4][0],zc=S.at(-5)[0],zd=S.at(-4)[0],hood=S[3][3]
  skin(rows,(j,i)=>{let k=i>=half?i-half:half-1-i,a=ST[j],b=ST[j+1],z=(a[0]+b[0])/2,ga=a[3]-a[2],gb=b[3]-b[2],sl=abs(b[3]-a[3])/(b[0]-a[0]),up=max(a[3],b[3])>hood+.06
   if(k>=11)for(let c of [-D.wb,D.wb])if(abs(z-c)<R+.02&&(k>=12||abs(z-c)<R*.72))return null
   if(k<4&&up&&sl>.30&&(z<0||z>zc&&type!=5&&type!=3))return k<3?'g':'p'
   if(k>=5&&k<=8&&max(ga,gb)>.26&&z>za+.10){if(type==3)return z<-.42&&z>-1.62?'g':'p';if(abs(z-.40)<.055)return'b';if(z<zd-(type==5||type==2?.16:.02)&&z>S[5][0]-.52)return z>zc-.02&&z<zc+.09?'b':'g'}
   return k>=14?'b':'p'},{p:paint,g:autoGlass,b:plastic},g)
  for(let [rw,f] of [[rows[0],1],[rows.at(-1),-1]]){let P=[],I=[];for(let i=0;i<=half;i++){P.push(...rw[i],...rw[W-1-i]);if(i){let n=i*2;f>0?I.push(n-2,n,n-1,n-1,n,n+1):I.push(n-2,n-1,n,n-1,n+1,n)}}let o=new T.Mesh(std(P,null,null,I),paint);o.castShadow=false;o.receiveShadow=false;g.add(o)}
  let F=S[0][0],E=S.at(-1)[0],hy=S[2][2]
  {let dk=mat(0x141517,.85),sm=mat([0x3a3834,0x1c1d20,0x55504a,0x2a2c30,0x24262a,0x3c3632][type],.9),y0=S[5][2]-.52,sh=type==3?.35:0;box(g,dk,0,S[5][1]+.10,.2,D.w*1.7,.08,D.L*.62);box(g,dk,0,S[5][2]-.06,S[4][0]+.28,D.w*1.62,.16,.42,.05);for(let k of [-1,1])for(let z of type==3?[-.55]:[.05,1.0]){box(g,sm,k*.36,y0+sh+.02,z,.46,.14,.46,.05);box(g,sm,k*.36,y0+sh+.34,z+.24,.44,.58,.12,.05);box(g,sm,k*.36,y0+sh+.72,z+.27,.24,.16,.09,.04)}let w=obj(g,new T.TorusGeometry(.18,.016,8,24),dk,-.36,y0+sh+.42,type==3?-1.05:-.42);w.rotation.x=-.4
   if(!wreck){let d=sitter(type+color%5);d.position.set(-.36,y0+sh+.06,type==3?-.50:.10);d.scale.setScalar(.90);g.add(d)}if(type==3)box(g,sm,0,1.5,-.1,D.w*1.8,1.5,.05)}
  for(let k of [-1,1]){for(let c of [-D.wb,D.wb]){let arc=[];for(let i=0;i<=14;i++){let a=i/14*pi;arc.push([k*(D.w-.02),.33+sin(a)*.41,c-cos(a)*.41])}tube(g,black,arc,.035,14,5);obj(g,new T.RingGeometry(.40,type==3?.68:.55,28,1,0,pi),paint,k*(D.w+.004),.33,c).rotation.y=k*pi/2;box(g,black,k*(D.w-.30),.42,c,.45,.5,.78)
    let w0=group(g,k*(D.w-.09),.33,c);w0.rotation.y=k*pi/2;carWheel.children.forEach(m=>w0.add(m.clone()))}
   let h=group(g,k*(D.w-.27),hy-.10,F+.17);h.rotation.y=-k*.42;box(h,black,0,0,.03,.44,.17,.12,.05,3);box(h,lens,0,0,-.01,.40,.13,.10,.045,3);orb(h,head,k*.06,0,-.055,.045,.045,.02);box(h,drl,0,-.055,-.05,.36,.014,.03,.005)
   let t=group(g,k*(D.w-.20),type==3?1.15:S.at(-3)[2]-.10,E-.12);t.rotation.y=k*.40;box(t,tailM,0,0,.02,type==3?.16:.40,type==3?.5:.13,.10,.03,3);box(t,brakeL,-k*.05,.0,.05,.12,.07,.06,.01)
   let m=group(g,k*(D.w+.09),S[5][2]+.10,S[4][0]+.32);box(m,paint,0,0,0,.20,.13,.10,.045,3);box(m,black,-k*.08,-.05,0,.10,.04,.05)
   for(let z of [S[4][0]+.10,.42,S.at(-5)[0]-.08])if(type!=3||z<0)box(g,black,k*(D.w-.012),(S[5][1]+S[5][2])/2+.12,z,.012,.62,.010);box(g,plastic,k*(D.w-.035),S[5][1]+.05,0,.05,.11,D.wb*2-.86,.02);box(g,plastic,k*(D.w-.002),S[5][2]-.10,.18,.014,.03,.18,.006);if(police)box(g,mat(0x1b52a8,.35),k*(D.w+.001),.66,0,.012,.24,D.L*.62)}
  box(g,black,0,hy-.12,F+.03,.62,.13,.06,.03,3);box(g,black,0,.40,F+.012,.92,.09,.04,.015,3);box(g,plastic,0,.34,E-.09,1.3,.18,.10,.03,3);panel(g,label('BL 4'+type+'7','#eee','#15181c',4.6),0,.52,F-.020,.48,.10,pi);box(g,plastic,0,.525,F-.004,1.12,.20,.022,.008);box(g,plastic,0,type==3?.62:.65,E+.003,1.10,.19,.022,.008);panel(g,label('BL 4'+type+'7','#eee','#15181c',4.6),0,type==3?.62:.65,E+.019,.48,.10)
  if(police)box(g,black,0,S[7][3]+.03,.1,1.15,.05,.26,.02);mergeGroup(g);grounding(g,0,2.5,D.L+.9);cg.set(key,g)}
 cg.get(key).children.forEach(m=>{if(m.isMesh)p.add(m.clone())});return p}
export function lorryModel(p,i){let v=((i%3)+3)%3,col=[0xb4b5b0,0x24507a,0x8a2a22,0x2c3a34][((i%4)+4)%4],key='L'+v+col;if(!cg.has(key)){let g=new T.Group(),paint=carPaint(col,.32,.2),f=group(g,0,0,-5.6);cabShell(f,v,paint,true);let n=SPEC[v].nose
  box(f,meshM,0,1.47,n+.05,1.56,.98,.05,.05);for(let j=0;j<5;j++)box(f,v==1?plastic:alu,0,1.12+j*.18,n-.005,1.5,.045,.05,.015);for(let k of [-1,1]){lamp(f,k,.93,.84,n+.10,.42,.20,.32,true);let m=group(f,k*1.5,2.45,-.98);box(m,black,0,0,0,.25,.85,.16,.06,3);box(f,black,k*1.35,2.7,-.92,.28,.05,.07);box(f,alu,k*.93,.66,1.86,.55,.60,1.2,.12,3);box(f,frameM,k*.4,.88,1.95,.09,.27,6)
   for(let [z,d] of [[0,0],[3.69,1]]){let w=group(f,k*(d?.98:1.03),.522,z);w.rotation.y=k*pi/2;wheelGeo(.522,d?.60:.34,false,!!d).children.forEach(m=>w.add(m.clone()))}
   for(let z of [5.0,6.25,7.5]){let w=group(g,k*1.03,.5,z);w.rotation.y=k*pi/2;wheelGeo(.50,.34,false,false).children.forEach(m=>w.add(m.clone()))}
   box(g,frameM,k*.42,.98,3.2,.12,.28,12.6);box(g,alu,k*1.2,.66,2.6,.035,.35,3.4);let t=group(g,k*.90,.70,9.72);box(t,black,0,0,-.03,.56,.20,.08,.03,3);box(t,tailM,-k*.02,0,.02,.26,.13,.03,.01);box(t,brakeL,k*.17,0,.02,.12,.13,.03,.01);box(g,reflR,k*1.2,2.5,9.72,.04,2.4,.01);box(g,reflY,k*.95,1.6,9.72,.2,.5,.01);for(let x of [.12,.86])cyl(g,chrome,k*x,2.5,9.74,.017,2.6);box(g,rubber,k*1,.4,8.2,.44,.5,.02)}
  let m=[canvasT(),mat(0xa9aba8,.45,.1),canvasT()][v];if(v==2)m.color.set(0x35608a);box(g,m,0,2.56,3.05,2.5,2.78,13.3,.03);if(v!=1)for(let k of [-1,1])for(let j=0;j<24;j++)box(g,black,k*1.258,1.40,-3.4+j*.55,.012,.42,.04);box(g,frameM,0,.44,9.62,2.4,.13,.09);panel(g,label('NL 8'+i,'#eee','#15181c',4.6),0,.68,9.70,.5,.11)
  mergeGroup(g);grounding(g,-5.6,2.9,2.4);grounding(g,2.6,2.9,15);cg.set(key,g)}
 cg.get(key).children.forEach(m=>{if(m.isMesh)p.add(m.clone())});return p}

// отцепленный полуприцеп на опорах: ворота смотрят вперёд по −Z группы
export function trailerModel(p,i){i=((i%4)+4)%4;let key='T'+i;if(!cg.has(key)){let g=new T.Group(),m=canvasT();m.color.set([0xb4b2aa,0x2d5478,0x8a3a2a,0x47604c][i]);box(g,m,0,2.56,-6.9,2.5,2.78,13.4,.03);for(let k of [-1,1]){for(let j=0;j<24;j++)box(g,black,k*1.258,1.40,-13.3+j*.55,.012,.42,.04);for(let z of [-2.2,-3.4,-4.6]){let w=group(g,k*1.03,.5,z);w.rotation.y=k*pi/2;wheelGeo(.50,.34,false,false).children.forEach(m=>w.add(m.clone()))}box(g,frameM,k*.42,.98,-6.9,.12,.28,13);cyl(g,frameM,k*.8,.5,-11,.055,1);let t=group(g,k*.9,.7,-.15);box(t,black,0,0,0,.56,.2,.1,.03,3);box(t,tailM,0,0,.05,.4,.13,.03,.01)}mergeGroup(g);grounding(g,-6.9,2.9,14);cg.set(key,g)}cg.get(key).children.forEach(m=>{if(m.isMesh)p.add(m.clone())});return p}
