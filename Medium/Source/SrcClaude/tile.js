// Дорожные участки по 200 м: ограждения, скалы, тоннели, мосты, дома, автобан, порт. Сборка разбита на шаги, чтобы не было рывков.
import {T,S,V,pbr,mat,M,tex,basic,glow,link,group,obj,box,cyl,orb,panel,label,canvas,unit,plane,ball,rod,steel,black,rubber,glass,chrome,point,pose,road,Y,angle,grade,edge,multi,zone,lane,tunnels,bridge,inTun,noise,fbm,rand,clamp,smooth,mix,sin,cos,abs,min,max,pi,floor,atan2,hypot,gMisc,mergeGroup,dispose,tinted} from './core.js'
import {land,strips,roadStrip,under,roof,water,cutMask,fieldMask} from './terrain.js'
import {plant,rocks} from './flora.js'
import {human,sitter} from './bodies.js'
import {carModel,lorryModel,trailerModel} from './vehicles.js'
export const clock={t:0},night={k:0}
// одноцветные материалы экземпляров сводятся к шести общим, цвет хранит экземпляр
const fI=new Map(),flatI=m=>{if(m.type!='MeshStandardMaterial'||m.map||m.normalMap||m.transparent||m.vertexColors||m.emissive.getHex()||m.customProgramCacheKey!==T.Material.prototype.customProgramCacheKey)return null;let r=m.roughness<.3?.12:m.roughness<.62?.5:.85,k=(m.metalness>.4)+'_'+r;if(!fI.has(k))fI.set(k,new T.MeshStandardMaterial({roughness:r,metalness:m.metalness>.4?.75:0}));return fI.get(k)}
// материал с масштабом текстуры в метрах для экземпляров единичных блоков
export function metre(m,k){m.onBeforeCompile=f=>{f.vertexShader=f.vertexShader.replace('#include <uv_vertex>',`#include <uv_vertex>
 #ifdef USE_INSTANCING
 {vec3 q=vec3(length(instanceMatrix[0].xyz),length(instanceMatrix[1].xyz),length(instanceMatrix[2].xyz));vec2 e=abs(normal.x)>.6?q.zy:abs(normal.y)>.75?q.xz:q.xy;vec2 n=uv*e/${k.toFixed(2)}+fract(instanceMatrix[3].xz*.137);
 #ifdef USE_MAP
 vMapUv=n;
 #endif
 #ifdef USE_NORMALMAP
 vNormalMapUv=n;
 #endif
 #ifdef USE_ROUGHNESSMAP
 vRoughnessMapUv=n;
 #endif
 }
 #endif`);f.fragmentShader=f.fragmentShader.replace('#include <roughnessmap_fragment>','#include <roughnessmap_fragment>\n{vec3 wp=cameraPosition+vFogV*mat3(viewMatrix);float upN=smoothstep(.8,.95,abs(dot(normalize(vNormal),viewMatrix[1].xyz)));vec2 g=wp.xz*.13,i=floor(g),f=fract(g);f=f*f*(3.-2.*f);float n=mix(mix(hash12(i),hash12(i+vec2(1.,0.)),f.x),mix(hash12(i+vec2(0.,1.)),hash12(i+1.),f.x),f.y);float pd=smoothstep(.62,.78,n*.7+gSun.w*.42)*upN*step(.1,gSun.w);{vec2 g2=vec2(dot(wp.xz,vec2(.8,.6))*1.1,wp.y*.22),i2=floor(g2),f2=fract(g2);f2=f2*f2*(3.-2.*f2);float n2=mix(mix(hash12(i2),hash12(i2+vec2(1.,0.)),f2.x),mix(hash12(i2+vec2(0.,1.)),hash12(i2+1.),f2.x),f2.y);diffuseColor.rgb*=mix(vec3(.80,.78,.74),vec3(1.08),n2*.75+n*.25);}roughnessFactor*=1.-gSun.w*.55;roughnessFactor=mix(roughnessFactor,.04,pd);diffuseColor.rgb*=1.-pd*.35;}diffuseColor.rgb*=1.-gSun.w*.3;')};m.customProgramCacheKey=()=>'metre'+k;return m}
const W={brick:metre(pbr('brick_wall_10',{color:0xfff2e6}),2),red:metre(pbr('medieval_red_brick',{color:0xe2cdbd,normalScale:new T.Vector2(.55,.55)}),2.9),stone:metre(pbr('old_stone_wall',{color:0xfff6e6}),2.4),castle:metre(pbr('castle_brick_02_red',{color:0xfff0e0}),2.2),plaster:null,cream:null}
const plB=metre(pbr('plastered_wall_04'),3);W.plaster=tinted(plB,0xf0e6d2);W.cream=tinted(plB,0xe2c795)
const nR=()=>new T.Vector2(1.9,1.9),RF=[metre(pbr('clay_roof_tiles_02',{color:0x9a8278,normalScale:nR()}),3.1),metre(pbr('grey_roof_tiles',{color:0x8f98a4,normalScale:nR()}),3.31),metre(pbr('grey_roof_tiles',{color:0xc09a86,normalScale:nR()}),3.3)]
const wdB=metre(pbr('weathered_planks'),2.2),PL=[0xd9b48a,0xb9c4b4,0xd8a894,0xc9ced2,0xe6d9b8].map(c=>tinted(plB,c)),mat0=mat(0x5a4634,.7),mat1=mat(0x3c4a44,.6)
const wood=tinted(wdB,0xd2a274),darkWood=tinted(wdB,0x9c7656),conc=metre(pbr('concrete_wall_006',{color:0xd6d2ca}),4),conc2=metre(pbr('concrete_wall_008',{color:0xc9c6bf}),4),paver=metre(pbr('concrete_pavers',{color:new T.Color(1.55,1.58,1.6)}),1.6)
const galv=metre(pbr('rusty_metal_02',{color:0xffffff}),3);galv.map=null;galv.color.set(0x9da2a3);galv.metalness=.72;galv.metalnessMap=null;galv.roughness=.62;galv.normalMap=null;galv.roughnessMap=null
const sheet=metre(pbr('box_profile_metal_sheet',{color:0xaab6bd,metalness:.25}),2.2),white=mat(0xc9c5ba,.6),win=mat(0x20292e,.06,.2),winLit=mat(0x20292e,.1),lampOn=glow(0xffd9a0,1),lampW=glow(0xfff0d2,1),refl=mat(0xf0a020,.35),reflR=mat(0xd02818,.35),concRoad=metre(pbr('asphalt_04',{color:new T.Color(1.25,1.27,1.3)}),4)
// комната за стеклом: потолок со светом, шторы, мебель; у витрин полки с товаром
const room=(v)=>canvas(256,256,(c,w,h)=>{let g=c.createLinearGradient(0,0,0,h);g.addColorStop(0,'#f6d9a4');g.addColorStop(.35,'#d79a58');g.addColorStop(1,'#5a341c');c.fillStyle=g;c.fillRect(0,0,w,h);let l=c.createRadialGradient(w*.5,h*.16,4,w*.5,h*.16,120);l.addColorStop(0,'rgba(255,250,225,1)');l.addColorStop(.2,'rgba(255,226,165,.7)');l.addColorStop(1,'rgba(255,200,120,0)');c.fillStyle=l;c.fillRect(0,0,w,h)
 if(v==2){for(let y=0;y<4;y++){let Y=70+y*46;c.fillStyle='#3a2212';c.fillRect(8,Y,w-16,6);for(let x=14;x<w-20;){let k=x*7+y*31,s=9+rand(k)*13,H=12+rand(k+1)*22;c.fillStyle=['#8a4a1e','#d9a45a','#6b2f18','#e8c88a','#54401f','#a8662c'][floor(rand(k+2)*6)];c.beginPath();c.roundRect(x,Y-H,s,H,4);c.fill();x+=s+2+rand(k+3)*6}}c.fillStyle='#2c190d';c.fillRect(0,232,w,24)}
 else{c.fillStyle='rgba(60,32,18,.85)';if(v){c.fillRect(30,176,120,80);c.fillRect(168,120,54,136);c.fillStyle='rgba(240,214,170,.55)';c.fillRect(176,130,38,30)}else{c.fillRect(70,190,150,66);c.fillRect(92,150,14,50);c.fillRect(150,92,60,44);c.fillStyle='rgba(120,90,60,.9)';c.fillRect(155,97,50,34)}
  for(let s of [0,1])for(let i=0;i<9;i++){let x=s?w-1-i*(v?7:9):i*(v?7:9);c.fillStyle=i%2?'rgba(226,190,140,.95)':'rgba(176,132,84,.95)';c.fillRect(s?x-8:x,0,9,h)}}
 c.fillStyle='rgba(0,0,0,.28)';c.fillRect(0,0,w,7)})
const winLit2=winLit.clone(),shopLit=winLit.clone();[winLit,winLit2,shopLit].forEach((m,i)=>{m.emissive.set(0xffc890);m.emissiveMap=room(i)});const ctB=(()=>{let m=pbr('box_profile_metal_sheet',{metalness:0});m.map=m.roughnessMap=null;m.roughness=.6;m.normalScale.set(1.3,1.3);return metre(m,2.6)})(),shB=(()=>{let m=pbr('box_profile_metal_sheet',{metalness:0});m.map=m.roughnessMap=null;m.roughness=.7;return metre(m,3)})();const cont=[0x8d3527,0x20506e,0x2d5e52,0xa86a2a,0x5a6066,0x7a2a30,0x174a7a].map(c=>tinted(ctB,c))
const cone=mat(0xd8480f,.6),coneW=mat(0xeeeeee,.4),dirtW=mat(0x3b3229,.95),flowers=[0xc4777a,0xebdac2,0xd8a62e,0x9b5fae].map(c=>mat(c,.9))
const smoke=new T.MeshBasicMaterial({color:0xb8babc,transparent:true,opacity:.055,depthWrite:false})
const gable=(()=>{let P=[],N=[],U=[],s=[[-.5,0],[.5,0],[0,1]];for(let z of [.5,-.5]){let o=z>0?s:[s[1],s[0],s[2]];for(let [x,y] of o){P.push(x,y,z);N.push(0,0,Math.sign(z));U.push(x+.5,y)}}let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('normal',new T.Float32BufferAttribute(N,3));g.setAttribute('uv',new T.Float32BufferAttribute(U,2));return g})()
const coneG=new T.ConeGeometry(1,1,14),spire=new T.ConeGeometry(.707,1,4);spire.rotateY(pi/4);{let u=spire.attributes.uv;for(let i=0;i<u.count;i++)u.setX(i,u.getX(i)*4)}
// Волна барьера: профиль W, протянутый вдоль дороги
const WB=[[0,.0],[.02,.03],[.075,.06],[.08,.095],[.03,.135],[.0,.155],[.03,.175],[.08,.215],[.075,.25],[.02,.28],[0,.31]]
function rail(q,k,off,y0,step=4){let P=[],U=[],I=[],w=WB.length;for(let j=0;j<=200;j+=step)for(let i=0;i<w;i++){let a=q+j,p=point(a,k*(edge(a)+off-WB[i][0]),y0+WB[i][1]);P.push(p.x,p.y,p.z);U.push(j/4,i/w);if(j&&i){let n=P.length/3-1,m=n-w;k>0?I.push(m-1,n,m,m-1,n-1,n):I.push(m-1,m,n,m-1,n,n-1)}}
 let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(U,2));g.setIndex(I);g.computeVertexNormals();let o=new T.Mesh(g,railMat);o.castShadow=o.receiveShadow=true;o.userData.own=true;return o}
const railMat=new T.MeshStandardMaterial({color:0xa4a9aa,metalness:.75,roughness:.5,side:T.DoubleSide,map:canvas(512,64,(c,w,h)=>{c.fillStyle='#d9dbdc';c.fillRect(0,0,w,h);for(let i=0;i<1600;i++){c.fillStyle=`rgba(${60+rand(i)*70},${50+rand(i)*50},${40+rand(i)*30},${rand(i+9)*.12})`;c.fillRect(rand(i+1)*w,rand(i+2)*h,2+rand(i+4)*18,1+rand(i+5)*3)}c.fillStyle='#4a4340';for(let x of [6,18])for(let y of [16,48]){c.beginPath();c.arc(x,y,2.6,0,7);c.fill()}c.fillStyle='rgba(60,50,45,.5)';c.fillRect(24,0,1.4,h)})})
railMat.map.wrapS=T.RepeatWrapping
// облицовка тоннеля
const lining=(()=>{let m=pbr('concrete_wall_008',{color:0xd9d8d2,side:T.DoubleSide});return m})()
function vault(q){let P=[],U=[],I=[],pr=[[5.75,-.05],[5.75,2.6]];for(let i=0;i<=16;i++){let a=i/16*pi;pr.push([5.75*cos(a),2.6+4.9*sin(a)])}pr.push([-5.75,-.05]);let w=pr.length,L=[0];for(let i=1;i<w;i++)L.push(L[i-1]+hypot(pr[i][0]-pr[i-1][0],pr[i][1]-pr[i-1][1]))
 for(let j=0;j<=50;j++)for(let i=0;i<w;i++){let p=point(q+j*4,pr[i][0],pr[i][1]);P.push(p.x,p.y,p.z);U.push(j,L[i]/4);if(j&&i){let n=P.length/3-1,m=n-w;I.push(m-1,n,m,m-1,n-1,n)}}
 let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(U,2));g.setIndex(I);g.computeVertexNormals();let o=new T.Mesh(g,lining);o.castShadow=true;o.receiveShadow=true;o.userData.own=true;return o}
function portalFace(q,dir){let s=new T.Shape();s.moveTo(-11,-1);s.lineTo(-11,8.2);s.lineTo(-8,10.6);s.lineTo(8,10.6);s.lineTo(11,8.2);s.lineTo(11,-1);s.lineTo(5.5,-1);s.lineTo(5.5,2.6);s.absellipse(0,2.6,5.5,4.7,0,pi,false);s.lineTo(-5.5,-1);let g=new T.ExtrudeGeometry(s,{depth:1.4,bevelEnabled:true,bevelSize:.08,bevelThickness:.08,bevelSegments:1,curveSegments:20}),u=g.attributes.uv;for(let i=0;i<u.count;i++)u.setXY(i,u.getX(i)/4,u.getY(i)/4);let o=new T.Mesh(g,lining2);pose(o,q);if(dir>0)o.translateZ(-1.1);else o.translateZ(-.3);o.castShadow=o.receiveShadow=true;o.userData.own=true;return o}
const lining2=pbr('concrete_wall_006',{color:0xc8c4ba})
const barrier=mat(0x6f7f78,.85),yellow=mat(0xc79a18,.7),sheets=[0xaab6bd,0xc2bba8,0x8aa0ae].map(c=>tinted(shB,c)),taper2=new T.CylinderGeometry(.4,1,1,12);taper2.translate(0,.5,0)
function forklift(o){let y=mat(0xd08a10,.45,.1);box(o,y,0,.75,.35,1.05,.7,1.7,.12,3);box(o,black,0,1.15,.95,1,.5,.5,.1,3);for(let k of [-1,1]){for(let z of [-.55,.95]){let w=cyl(o,rubber,k*.5,.3,z,.3,.2);w.rotation.z=pi/2}link(o,black,[k*.45,1,-.35],[k*.42,2.1,-.1],.035);link(o,black,[k*.45,1.1,1],[k*.42,2.1,.7],.035);box(o,galv,k*.28,1.5,-.72,.08,2.7,.12);box(o,black,k*.25,.12,-1.35,.12,.05,1.2)}box(o,black,0,2.12,.3,.95,.05,.95);box(o,wood,0,.75,-1.4,1.1,1.1,1.0);let d=sitter(3);d.position.set(0,.95,.35);d.scale.setScalar(.9);o.add(d);mergeGroup(o)}
function reach(o){let y=mat(0xb8381a,.45,.1);box(o,y,0,1.7,1.2,3.2,1.3,6.6,.25,3);box(o,black,0,1.1,0,2.2,.6,6);box(o,win,0,3.1,.4,1.5,1.6,1.7,.12,3);box(o,y,0,3.98,.4,1.6,.1,1.8,.04);for(let k of [-1,1])for(let [z,w] of [[-2.2,.75],[3.2,.45]]){let c=cyl(o,rubber,k*1.5,.85,z,.85,w);c.rotation.z=pi/2;let h=cyl(o,y,k*(1.52+w/2),.85,z,.42,.04);h.rotation.z=pi/2}link(o,y,[0,3.2,3.6],[0,7.6,-5.6],.38);link(o,galv,[.0,2.2,-.6],[0,5.6,-2.2],.16);box(o,black,0,6.6,-5.9,12.1,.35,1.4,.05);box(o,cont[1],0,5.1,-5.9,12.1,2.55,2.4);mergeGroup(o)}
export const tiles=new Map()
const animTrain=[]
function*tile(q,chunk){
 const A=chunk.userData.anim=[],z=zone(q),br=bridge(q),tun=inTun(q),B0=new Map();let seed=q+311,r=()=>rand(seed++)
 const e0=new T.Euler(),q0=new T.Quaternion(),m0=new T.Matrix4()
 const put=(g,c,p,s,rx=0,ry=0,rz=0,sh=true)=>{c=M(c);let tint=c.userData.tint,bs=c.userData.base;if(!bs){let f=c.userData.dyn?null:flatI(c);if(f){tint=c.color;bs=f}}if(bs)c=bs;let k=g.uuid+c.uuid,a=B0.get(k);if(!a)B0.set(k,a={g,c,list:[],cl:[],sh});if(tint)a.cl.push(tint);a.list.push(m0.clone().compose(p,q0.setFromEuler(e0.set(rx,ry,rz,'YXZ')),V(...s)))}
 const B=(c,Q,u,h,w,l,d,rx=0,rz=0,ry=0)=>put(unit,c,point(Q,u,h),[w,l,d],rx,angle(Q)+ry,rz)
 const beam=(c,p1,p2,w,d=w)=>{let v=p2.clone().sub(p1),L=v.length();put(unit,c,p1.clone().lerp(p2,.5),[w,d,L+.012],-Math.asin(v.y/L),atan2(v.x,v.z))}
 const L=(c,Q,u,h,Q2,u2,h2,w,d)=>beam(c,point(Q,u,h),point(Q2,u2,h2),w,d)
 const X=chunk.userData.extra=[]
 const flush=()=>{for(let {g,c,list,cl,sh} of B0.values()){let o=new T.InstancedMesh(g,c,list.length);list.forEach((m,i)=>o.setMatrixAt(i,m));if(cl.length)cl.forEach((c,i)=>o.setColorAt(i,c));o.castShadow=sh;o.receiveShadow=true;o.computeBoundingSphere();o.userData.detail=!list.some(m=>{let e=m.elements;return max(hypot(e[0],e[1],e[2]),hypot(e[4],e[5],e[6]),hypot(e[8],e[9],e[10]))*(g==unit||g==rod?1:3)>2.45});o.userData.sh=sh;if(o.userData.detail)o.layers.set(3);chunk.add(o)}B0.clear();chunk.traverse(o=>{if(o.isInstancedMesh)o.matrixAutoUpdate=false})}
 const near=(g,p)=>{g.userData.own=true;chunk.add(g)}
 chunk.add(roadStrip(q));for(let o of strips(q))if(o)chunk.add(o),yield;else yield
 if(br||tun||z==4)chunk.add(under(q));yield
 // ---- ограждения, столбики
 if(!tun){for(let k of [-1,1]){
  if(z<3||br){chunk.add(rail(q,k,.62,.43));for(let a=q;a<q+200;a+=2)B(galv,a,k*(edge(a)+.68),.30,.06,.92,.10);yield}
  else if(z==4){for(let a=q;a<q+200;a+=4)if(k>0)B(conc,a+2,k*(edge(a)+1.1),.28,.42,.6,3.9)}
  for(let a=q;a<q+200;a+=50){let u=k*(edge(a)+(z<3||br?.95:1.1));if(z==4)continue;B(white,a,u,.52,.11,1.06,.09);B(black,a,u,.88,.115,.22,.095);B(k>0?refl:white,a+.05,u,.88,.05,.15,.10)}
  if(k>0&&z<3)for(let a=q;a<q+200;a+=100){let o=pose(group(chunk),a+12,edge(a)+1.5,1.15);cyl(o,galv,0,-.5,0,.025,1.3);panel(o,label((a/1000).toFixed(1),'#1c4f7c','#fff',2),0,.12,.03,.5,.27);mergeGroup(o)}}}
 if(multi(q+100)>.5)for(let k of [-1,1]){let o=rail(q,k,-edge(q)+.42,.43,8);chunk.add(o)}
 if(multi(q+100)>.5)for(let a=q;a<q+200;a+=4){B(galv,a,0,.30,.10,.9,.14);B(concRoad,a+2,0,.06,1.35,.14,4.02)}
 yield
 // ---- скальные стенки из сканов
 if(z<2&&!br){let list=['rock_face_01','rock_face_02','rock_face_01','namaqualand_cliff_02','mountainside','rock_face_02']
  for(let a=q+3;a<q+200;a+=4.6+r()*2.2){let c=cutMask(a);if(c<.35||tun)continue;for(let k of z?[-1]:[-1,1]){if(k>0&&land(a,edge(a)+11)-land(a,edge(a)+4)<4.5)continue;let ch=max(2,land(a,k*(edge(a)+11))-land(a,k*(edge(a)+4))),n=ch>6&&r()<.55?(r()<.6?'mountainside':'namaqualand_cliff_02'):list[floor(r()*6)],e=rocks[n],big=n.startsWith('nama')||n=='mountainside',H=(big?max(8,ch*1.15):6.2)*(.8+r()*.45)*(.55+.45*c),s=H/(e.hi[1]-e.lo[1]),u=k*(edge(a)+4.3+r()*.8+(big?1.2:.2)),p=point(a,u,land(a,k*(edge(a)+3))-H*.10-e.lo[1]*s)
    let w=min(1,13/((e.hi[0]-e.lo[0])*s));put(e.g[0],e.m,p,[s*w,s,s*.9],-.10-r()*.12,angle(a)-k*pi/2+(r()-.5)*.35,(r()-.5)*.16);if(ch>5){let e2=rocks[['rock_face_01','rock_face_02','mountainside'][floor(r()*3)]],H2=ch*(.55+r()*.25),s2=H2/(e2.hi[1]-e2.lo[1]),ww=min(1.25,10/((e2.hi[0]-e2.lo[0])*s2));put(e2.g[1],e2.m,point(a+2.3,k*(edge(a)+8.0+r()*.6),land(a+2.3,k*(edge(a)+7.6))-H2*.14-e2.lo[1]*s2),[s2*ww,s2,s2*.8],-.26-r()*.12,angle(a)-k*pi/2+(r()-.5)*.3,0)}}}
  yield}
 if(z<3&&!tun){let N=z<2?150:22;for(let j=0;j<N;j++){let a=q+r()*200,k=z==1&&r()<.75?1:r()<.7?-1:1,sea=z==1&&k==1,v=sea?1.9+r()*5.5:1.7+r()**2*26,u=k*(edge(a)+v),big=r()<.18,s=br&&(k>0||land(a,u)<(z?-11:-30))?0:(sea?.45+r()*.75:big?.6+r()*1.4:.12+r()*.35)*(v<3.2&&!sea?.45:1);if(!s||!sea&&z<2&&abs(land(a,u-.7)-land(a,u+.7))>1.25)continue;let n=r()<.8?'rock_moss_set_0'+(r()<.5?1:2)+(['','1','2','3','4','5'][floor(r()*6)]):'boulder_01',e=rocks[n];put(e.g[s>.7?0:1],e.m,point(a,u,land(a,u)-.12*s),[s,s*(.8+r()*.5),s],r()*.4,r()*6.3,r()*.4,s>.4)}
  yield}
 // ---- тоннель
 if(tun){let [s,e]=tunnels.find(([s,b])=>q>=s&&q<b);chunk.add(vault(q),roof(q));if(q==s)chunk.add(portalFace(q,1));if(q+200==e)chunk.add(portalFace(e,-1))
  for(let a=q;a<q+200;a+=4)for(let k of [-1,1])B(conc,a+2,k*5.1,.10,1.2,.32,4.02)
  for(let a=q+4;a<q+200;a+=16){for(let k of [-1,1])B(lampW,a,k*2.4,6.98,.34,.07,1.5);B(black,a,0,7.05,.5,.06,3)}
  for(let a=q+8;a<q+200;a+=24)for(let k of [-1,1]){B(refl,a,k*4.52,.38,.05,.10,.14)}
  for(let a=q+20;a<q+200;a+=4)for(let k of [-1,1])L(black,a-4,k*5.66,2.9,a,k*5.66,2.9,.09,.05)
  for(let a of [q+60,q+160]){let g=pose(group(chunk),a,5.6);box(g,0x1d6b3e,0,1.25,0,.1,2.1,1.1);box(g,glow(0x35ff8a,1.6),-.06,2.55,0,.08,.3,.7);for(let k of [-1,1]){let f=cyl(g,galv,-5.6+k*1.1,6.45,3,.48,2.2);f.rotation.x=pi/2}mergeGroup(g)}
  flush();yield}
 // ---- мосты
 if(br){for(let a=q;a<q+200;a+=4){let e=edge(a);B(conc,a+2,0,-.62,e*2+1.5,1.1,4.05);for(let k of [-1,1])B(conc,a+2,k*(e+.75),.08,.55,.3,4.03)}
  for(let a=q+20;a<q+200;a+=40){let h=24+Y(a)-(Y(a)+land(a,8));h=max(14,-land(a,8)+4);for(let k of [-1,1])B(conc2,a,k*2.4,-h/2-1,1.5,h,2.6);B(conc2,a,0,-1.7,9.5,1.3,2.8)}
  if(z==0)for(let a=q;a<q+200;a+=40)for(let k of [-1,1])for(let i=0;i<10;i++){let t0=i/10*pi,t1=(i+1)/10*pi;L(conc,a+20-cos(t0)*18,k*4.6,-10+8.2*sin(t0),a+20-cos(t1)*18,k*4.6,-10+8.2*sin(t1),.9,.95)}
  if(z==1&&q%400==0){for(let k of [-1,1]){B(conc2,q+100,6.6*k,14,1.7,64,2.4);for(let j=-9;j<=9;j++)if(j)L(galv,q+100,k*6.5,44-abs(j)*1.6,q+100+j*11,k*5.2,.3,.11)}B(conc2,q+100,0,41,14,1.6,2.2);B(conc2,q+100,0,-2.6,14,1.8,2.6)}
  yield}
 // ---- фонари
 if(!tun&&(z>=2&&z!=2||br))for(let a=q;a<q+200;a+=40){let H=z==4?14:8.5,k=(a/40)%2?1:-1;if(z==4)k=1;let u=k*(edge(a)+1.15);put(rod,galv,point(a,u,H/2),[.075,H,.075]);L(galv,a,u,H,a,u-k*2.1,H+.25,.07);B(black,a,u-k*2.2,H+.24,.75,.11,.3);B(lampOn,a,u-k*2.2,H+.175,.6,.03,.22)}
 // ---- порталы со знаками
 if(!tun&&!br&&q%800==200&&z!=3&&z!=4||z==2&&q%1000==0){let a=q+100,e=edge(a),u=e+1.5,H=6.6;for(let k of [-1,1]){B(galv,a,u*k,H/2,.34,H+.4,.38);B(conc,a,u*k,.2,.8,.5,.9)}
  for(let y of [H,H+.95])for(let d of [-.3,.3])B(galv,a+d,0,y,2*u,.09,.09);for(let j=0;j<24;j++){let x=-u+j*u/12;L(galv,a+.3,x,H+(j%2?.95:0),a+.3,x+u/12,H+(j%2?0:.95),.05);L(galv,a-.3,x,H+(j%2?.95:0),a-.3,x+u/12,H+(j%2?0:.95),.05)}
  let nm=[['Silbertal','Bergtunnel'],['Nordvik','Fjordbrua'],['Bremen','Hannover']][z],id=['A 8','E 6','A 31'][z]
  for(let k of z==2?[.28,.74]:[.45]){let p=pose(group(chunk),a-.0,u*k,H+.55);p.translateZ(.42);let w=z==2?3.7:3.4;panel(p,sign(nm[k>.6?1:0],id,k>.6),0,0,0,w,w*.62);box(p,mat(0x7c8286,.5,.6),0,0,-.05,w,w*.62,.05);if(z==2){let b=group(p,0,-w*.31-.55,.02);box(b,black,0,0,-.03,.95,.95,.06);panel(b,limit(k>.6?100:120),0,0,.01,.86,.86)}mergeGroup(p,o=>false)}
  if(z==2)for(let k of [-.3,-.72]){let p=pose(group(chunk),a,u*k,H+.55);box(p,mat(0x868c90,.5,.6),0,0,-.42,3.6,2.2,.06);for(let j=0;j<5;j++)box(p,galv,0,-.9+j*.45,-.36,3.6,.05,.06);mergeGroup(p)}yield}
 if(!tun&&!br&&z<4){let list=z==0?[['▲','warn'],['80','lim']]:z==1?[['60','lim'],['E6','rt']]:z==2?[['A','info']]:[['30','lim'],['P','info']];list.forEach(([s,ty],i)=>{let a=q+38+i*96;if(z==2&&q%600||q%400&&z<2)return;let p=pose(group(chunk),a,edge(a)+2.2,0);cyl(p,galv,0,1.35,0,.032,2.7);let o=panel(p,ty=='lim'?limit(+s):ty=='rt'?label(s,'#14703f','#fff',1.8):ty=='info'?label(s,'#1550a0','#fff',1):warn(),0,2.55,.05,ty=='rt'?.95:.72,ty=='rt'?.52:.72);mergeGroup(p)})}
 // ---- регионы
 if(z==0&&!br&&!tun&&q%400==200)for(let j=0;j<2;j++){let a=q+40+j*70+r()*30,u=edge(a)+38+r()*34;chalet(a,u,r()<.5?1:-1);yield}
 function chalet(a,u,o){let h=land(a,u)-.3,w=9,d=11,H=3;B(W.plaster,a,u,h+H/2-.8,w,H+1.6,d);B(wood,a,u,h+H+1.3,w+.5,2.6,d+.5);put(gable,wood,point(a,u,h+H+2.6),[w+.5,2.5,d+.5],0,angle(a));let sl=hypot(w/2+1.5,2.5+.8),an=atan2(2.5,(w+.5)/2);for(let k of [-1,1])B(RF[2],a,u+k*(w/4+.45),h+H+3.72,sl,.2,d+3,0,-k*an)
  for(let k of [-1,1])for(let y of [1.4,4.2])for(let i=-1;i<=1;i++){window_(a+i*3.3,u+k*((y>3?w+.5:w)/2),h+y,1.0,1.15,k,y>3)}
  for(let k of [-1,1]){B(darkWood,a+k*(d/2+.9),u,h+H+.05,w+.6,.14,1.5);for(let j=0;j<16;j++)B(darkWood,a+k*(d/2+1.6),u-w/2+j*(w/15),h+H+.55,.1,.95,.05);B(darkWood,a+k*(d/2+1.6),u,h+H+1.05,w+.6,.1,.12);for(let j of [-1,0,1])B(win,a+k*(d/2+.28),u+j*2.6,h+H+1.5,1.1,1.3,.06)}
  B(W.stone,a+2,u-1.5,h+H+5.2,.9,1.8,.9)}
 function window_(a,u,h,w,H,k,shut){ // окно на стене, обращённой в сторону −k
  B(white,a,u+k*.03,h,.10,H+.16,w+.16);B(r()<.35?winLit:win,a,u+k*.075,h,.03,H,w);B(white,a,u+k*.095,h,.03,H,.05);B(white,a,u+k*.095,h+H*.14,.03,.05,w);B(conc,a,u+k*.12,h-H/2-.1,.26,.09,w+.3);if(shut)for(let s of [-1,1])B(darkWood,a+s*(w*.76),u+k*.06,h,.05,H+.1,w*.46)}
 if(z==3&&!br){let wall=[W.brick,W.red,W.stone,W.red,W.plaster,W.stone,W.cream,...PL]
  for(let k of [-1,1]){
  for(let a=q;a<q+200;a+=4){let gr=Math.atan((Y(a+4)-Y(a))/4);B(conc,a+2,k*(edge(a)+.28),.06,.18,.2,4.02,gr);B(paver,a+2,k*(edge(a)+1.25),.05,1.75,.16,4.02,gr)}
  for(let a=q+12;a<q+196;){if(sin(a*.007+k)<-.62){a+=16;let e=edge(a);if(r()<.7)X.push([a,k*(e+9+r()*8),9+floor(r()*2),9+r()*6,1.2]);continue}
   let ty=[0,1,2,3,4,5,0,1][floor(r()*8)],wm=wall[floor(r()*wall.length)],rf=RF[floor(r()*3)],D=[11,13,9.5,22,16,12][ty]+r()*2;a+=D/2;house(a,k,ty,wm,rf,D);a+=D/2+5+r()*8;yield}
  }
 function house(a,k,ty,wm,rf,d){
  let w=[8,7.6,8.4,7.4,9,8][ty]+r(),H=[5.4,5.2,3.1,5.6,4.6,5.8][ty]+r()*.6,set=[6.5,9,8,4.6,13,3.6][ty]+r()*2,u=k*(edge(a)+set+w/2),Rh=[3,3,4.2,2.9,3.4,3.1][ty],F=u-k*w/2,sash=r()<.5,shut=r()<.35,trim=[white,mat0,mat1][floor(r()*3)],dc=M([0x2f4a3a,0x5a2620,0x2b3c50,0x4b3424,0x7a6a3a,0x20282c][floor(r()*6)]),glassy=()=>{let v=r();return v<.17?winLit:v<.34?winLit2:win}
  const base=(A0,U,W1,D1,H1,m)=>{B(m,A0,U,H1/2-.3,W1,H1+.6,D1);B(conc,A0,U,.18,W1+.12,.5,D1+.12)}
  const roofA=(A0,U,h,W1,D1,R1,m)=>{put(gable,m,point(A0,U,h),[W1,R1,D1],0,angle(A0));let an=atan2(R1,W1/2),sl=hypot(W1/2,R1)+.55;for(let s of [-1,1]){B(rf,A0,U+s*(W1/4+.13),h+R1/2+.02,sl,.17,D1+.75,0,-s*an);B(trim,A0,U+s*(W1/2+.33),h-.17,.05,.24,D1+.7);B(galv,A0,U+s*(W1/2+.42),h-.06,.13,.10,D1+.7)}B(rf,A0,U,h+R1+.10,.28,.18,D1+.8)}
  const roofU=(A0,U,h,W1,D1,R1,m)=>{put(gable,m,point(A0,U,h),[D1,R1,W1],0,angle(A0)+pi/2);let an=atan2(R1,D1/2),sl=hypot(D1/2,R1)+.5;for(let s of [-1,1])B(rf,A0+s*(D1/4+.12),U,h+R1/2+.02,W1+.7,.17,sl,-s*an);B(rf,A0,U,h+R1+.1,W1+.75,.18,.28)}
  // окно: откос, рама, стекло, переплёт, подоконник, перемычка
  const pane=(A0,U,h,W1,H1,s,sh)=>{B(trim,A0,U+s*.02,h,.10,H1+.14,W1+.14);B(glassy(),A0,U+s*.062,h,.03,H1,W1);let n=W1>1.3?2:1;for(let i=-n+1;i<=n-1;i++)B(trim,A0+i*W1/3*(n-1||1)*.5,U+s*.08,h,.03,H1,.05);if(n==1)B(trim,A0,U+s*.08,h,.03,H1,.05);B(trim,A0,U+s*.08,h+(sash?0:H1*.16),.03,.05,W1);B(conc,A0,U+s*.12,h-H1/2-.11,.24,.09,W1+.28);B(wm==W.plaster||wm==W.cream?trim:conc,A0,U+s*.03,h+H1/2+.15,.09,.17,W1+.34);if(sh)for(let e of [-1,1])B(dc,A0+e*(W1*.5+.30),U+s*.06,h,.05,H1+.08,.46)}
  const paneA=(A0,U,h,W1,H1,s)=>{let p=point(A0+s*.03,U,h),t=angle(A0);put(unit,trim,p,[W1+.14,H1+.14,.09],0,t);put(unit,glassy(),point(A0+s*.07,U,h),[W1,H1,.03],0,t);put(unit,trim,point(A0+s*.09,U,h),[.05,H1,.03],0,t);put(unit,conc,point(A0+s*.11,U,h-H1/2-.1),[W1+.26,.08,.22],0,t)}
  const door=(A0,U,s,porch)=>{B(trim,A0,U+s*.03,1.14,.14,2.42,1.2);B(dc,A0,U+s*.09,1.09,.08,2.15,.94);B(win,A0,U+s*.14,1.72,.02,.42,.5);B(conc,A0,U+s*.55,.09,1,.20,1.6);B(chrome,A0+.34,U+s*.15,1.05,.05,.05,.14);B(lampOn,A0+.85,U+s*.12,2.15,.13,.22,.13);if(porch){for(let e of [-1,1])B(trim,A0+e*.85,U+s*1.15,1.2,.1,2.3,.1);let an=.62;for(let e of [-1,1])B(rf,A0+e*.55,U+s*.65,2.75,1.6,.10,1.35,-e*an);put(gable,trim,point(A0,U+s*.65,2.42),[2.1,.70,1.25],0,angle(A0)+pi/2)}else B(rf,A0,U+s*.55,2.55,1.15,.09,1.6,0,-s*.28)}
  const stack=(A0,U,h,m=W.red)=>{B(m,A0,U,h,.85,2.0,.62);B(conc,A0,U,h+1.03,.95,.10,.72);for(let i of [-1,1])put(rod,RF[0],point(A0,U+i*.2,h+1.25),[.11,.42,.11]);let o=group(chunk),c0=point(A0,U,h+1.5);o.userData.range=190;for(let i=0;i<4;i++)orb(o,smoke,0,0,0,1).castShadow=false;if(r()<.22)A.push(()=>o.children.forEach((s,i)=>{let f=(clock.t*.16+i/4+a*.1)%1;s.position.set(c0.x+f*f*5+sin(f*6+a)*.4,c0.y+f*7,c0.z);s.scale.setScalar(.3+f*1.5)}));else o.visible=false,o.userData.range=0}
  let nW=max(2,floor(d/2.7)),dr=floor(nW/2),xs=Array.from({length:nW},(_,i)=>a-d/2+(i+.5)*d/nW)
  if(ty==0||ty==5){base(a,u,w,d,H,wm);roofA(a,u,H,w,d,Rh,wm);xs.forEach((A0,i)=>{pane(A0,F,H*.76,1,1.35,-k,shut);if(i!=dr){if(ty==5){B(dc,A0,F-k*.05,1.55,.14,2.3,2.1);B(r()<.75?shopLit:win,A0,F-k*.13,1.65,.03,1.7,1.85);for(let e of [-.33,.33])B(trim,A0+e*1.85,F-k*.15,1.65,.04,1.7,.05);B(trim,A0,F-k*.15,2.2,.04,.05,1.85)}else pane(A0,F,1.62,1.1,1.45,-k,shut)}pane(A0,u+k*w/2,H*.76,.95,1.2,k,false)});door(xs[dr],F,-k,ty==0&&r()<.5)
   if(ty==5){let nm=['BÄCKEREI','GASTHOF','BLUMEN','APOTHEKE'][floor(r()*4)];let o=pose(group(chunk),a,F-k*.16,3.05);o.rotateY(-k*pi/2);panel(o,label(nm,'#2b2a26','#e8d9b0',9),0,0,0,min(d*.7,6),.62);for(let i=0;i<9;i++)B(i%2?dc:trim,a-d*.36+i*d*.09,F-k*.62,2.74,1.15,.04,d*.09,0,k*.42)}
   stack(a+d*.34,u,H+Rh+.3);if(r()<.6)stack(a-d*.38,u,H+Rh+.2)}
  if(ty==1){base(a,u,w,d,H,wm);roofA(a,u,H,w,d,Rh,wm);let g=a+(r()<.5?-1:1)*d*.27,W2=4.2,Uw=F-k*1.4;base(g,Uw,W2-.0+1.2,5.0,H,wm);roofU(g,Uw,H,W2+3.4,5.0,2.6,wm);pane(g,F-k*3.5-k*.6+k*0,1.6,1.9,1.5,-k,false);pane(g,F-k*4.1,H*.76,1.5,1.35,-k,shut);xs.forEach((A0,i)=>{if(abs(A0-g)<3.4)return;pane(A0,F,H*.76,1,1.3,-k,shut);if(i%2)pane(A0,F,1.6,1.2,1.4,-k,shut);else door(A0,F,-k,true)});stack(a-(g-a)*1.2,u,H+Rh+.3)}
  if(ty==2){base(a,u,w,d,H,wm);roofA(a,u,H,w,d,Rh,wm);xs.forEach((A0,i)=>{i!=dr?pane(A0,F,1.62,1.35,1.35,-k,shut):door(A0,F,-k,true);if(i!=dr||nW<3){let y=H+1.25,U=u-k*w*.30;B(trim,A0,U-k*.3,y,1.6,1.6,1.5);pane(A0,U-k*1.1,y+.05,1.05,1.1,-k,false);roofU(A0,U+k*.2,y+.8,2.6,1.7,.75,trim)}});stack(a+d*.36,u,H+Rh+.2)}
  if(ty==3){let n=4,D1=d/n;for(let i=0;i<n;i++){let A0=a-d/2+(i+.5)*D1,m=[W.cream,W.plaster,PL[floor(r()*PL.length)],W.brick][floor(r()*4)],h2=H+(i%2)*.35;base(A0,u,w,D1-.02,h2,m);roofA(A0,u,h2,w,D1-.72,Rh,m);for(let e of [-1,1])pane(A0+e*D1*.24,F,h2*.76,.95,1.35,-k,false);pane(A0-D1*.22,F,1.6,1.3,1.45,-k,false);door(A0+D1*.26,F,-k,false);if(i%2)stack(A0+D1/2,u,h2+Rh+.3)}}
  if(ty==4){B(conc,a,u,.2,w+.1,.6,d+.1);B(r()<.5?darkWood:W.stone,a,u,H/2-.1,w,H,d);roofA(a,u,H,w,d,Rh+.6,darkWood);for(let e of [-1,1]){B(M(0x4a2018),a+e*1.25,F-k*.07,1.75,.10,3.4,2.4);for(let y of [.5,1.75,3])B(trim,a+e*1.25,F-k*.14,y,.04,.14,2.4)}for(let i of [-1,1])pane(a+i*d*.36,F,2.1,.8,.8,-k,false);for(let i=0;i<5;i++)put(rod,bale,point(a+d/2+1.4+(i%3)*1.4,u+k*(i>2?.8:0),.62+(i>2?1.1:0)),[.68,1.3,.68],pi*.5,angle(a)+pi/2,0)}
  if(ty<4)for(let s of [-1,1])for(let y of ty==2?[1.6,H+1.6]:[1.6,H*.76])for(let i of ty==2&&y>H?[0]:[-1,1])paneA(a+s*d/2,u+i*w*.24,y,.95,1.2,s)
  for(let e of [-1,1])for(let j=0;j<9;j++)if(wm==W.brick||wm==W.red||wm==W.stone)B(conc2,a+e*(d/2-.02),F+k*.02,.5+j*.58,j%2?.34:.22,.3,j%2?.22:.34)
  B(galv,a+d/2-.2,F-k*.08,H/2,.08,H,.08);if(r()<.4){L(black,a-1,u,H+Rh,a-1,u,H+Rh+2,.035);for(let i=0;i<5;i++)B(black,a-1+i*.18-.36,u,H+Rh+1.95,.9-i*.1,.02,.02)}else if(r()<.6){let o=point(a+d*.2,F-k*.35,H*.86);put(ball,trim,o,[.34,.34,.07],-.35,angle(a)-k*pi/2)}
  if(r()<.35&&ty<3)for(let i=0;i<3;i++)X.push([a-d*.30+i*.9,F-k*.35,11+i%3,2.6+r()*2,.75])
  // сад
  let fx=k*(edge(a)+2.6),gate=ty==4?a:ty==1?a:xs[dr],kind=floor(r()*3);if(set>5){for(let j=-d/2-1.5;j<d/2+1.5;j+=kind?2:.24){let A0=a+j;if(abs(A0-gate)<1.1+(kind?.6:0))continue;if(kind==0){B(trim,A0,fx,.5,.03,.95,.10);for(let y of [.28,.78])B(trim,A0,fx+k*.03,y,.03,.07,.26)}else if(kind==1){B(wm==W.stone?W.stone:W.brick,A0+1,fx,.42,.32,.85,2.02);B(conc,A0+1,fx,.88,.40,.08,2.02)}else for(let i=0;i<2;i++)X.push([A0+i,fx+k*.2,11+floor(r()*3),1.25+r()*.3,1.5])}
   B(paver,gate,(fx+F)/2,.03,abs(F-fx),.10,1.3);B(dc,gate+1.4,fx-k*.02,1.1,.3,.32,.42);B(galv,gate+1.4,fx,.5,.06,1,.06);for(let j=0;j<4;j++)X.push([a+(r()-.5)*d,mix(fx,F,.25+r()*.6),11+floor(r()*3),.8+r()*1.1,1.4]);if(r()<.5)X.push([a+(r()<.5?-1:1)*d*.42,fx+k*2,[10,10,9][floor(r()*3)],5+r()*3,1.2]);for(let j=0;j<70;j++){let A0=a+(r()-.5)*d,U=F-k*(.35+r()*.6);put(ball,flowers[floor(noise(A0/2,3)*4)%4],point(A0,U,.2+r()*.35),[.035,.028,.035],0,0,0,false)}}
  else for(let e of [-1,1])for(let i=0;i<2;i++){let A0=a+e*(d*.3+i);put(rod,RF[0],point(A0,F-k*.7,.28),[.24,.42,.24]);X.push([A0,F-k*.7,11+i,1.0,1])}
  if(r()<.30){let c=pose(group(chunk),a+d/2+2.6,k*(edge(a)+7+r()*3));c.rotateY(k*pi/2*(r()<.5?1:-1));c.userData.range=210;carModel(c,[0,1,2,4,5][floor(r()*5)],[0x6f1a14,0x18283e,0xb9b8b4,0x34463c][floor(r()*4)],false,0);B(paver,a+d/2+2.6,k*(edge(a)+7),.0,9,.12,2.8)}
  for(let j=0;j<3;j++)X.push([a+(r()-.5)*d*1.3,u+k*(w/2+4+r()*9),[9,10,9,10,9][floor(r()*5)],7+r()*7,1.15])
 }
  for(let a=q;a<q+200;a+=40){put(rod,darkWood,point(a,edge(a)+2.35,4.3),[.12,8.8,.12]);B(darkWood,a,edge(a)+2.35,8.1,2.1,.13,.13);for(let n of [-.85,0,.85]){put(rod,white,point(a,edge(a)+2.35+n,8.26),[.05,.18,.05]);for(let j=0;j<8;j++)L(black,a+j*5,edge(a)+2.35+n,8.3-1.0*sin(j*pi/8),a+j*5+5,edge(a)+2.35+n,8.3-1.0*sin((j+1)*pi/8),.028)}}
  if(q%1000==0){let a=q+142,u=-27;B(W.stone,a,u,3.2,9,8,20);put(gable,W.stone,point(a,u,7.2),[9,5,20],0,angle(a));let an=atan2(5,4.5);for(let s of [-1,1])B(RF[1],a,u+s*2.4,9.75,hypot(4.5,5)+.4,.2,20.6,0,-s*an);B(W.stone,a+13,u,9,5.6,20,5.6);put(spire,RF[1],point(a+13,u,26),[6.2,15,6.2],0,angle(a));for(let s of [-1,1]){B(black,a+13,u+s*2.82,15.5,.08,2.2,1.1);B(white,a+13,u+s*2.84,12.6,.06,1.5,1.5);for(let i=0;i<4;i++)B(winLit,a-7+i*4.6,u+s*4.52,3.8,.08,3.4,1.1)}B(black,a+13,u,34.2,.09,1.6,.09);B(black,a+13,u,34.4,.8,.09,.09);yield}
  for(let k of [-1,1]){person(q+50+r()*40,k);if(r()<.7)person(q+130+r()*40,k)}}
 function person(a0,k,worker){let o=group(chunk);o.userData.range=230;let h=human(q*.01+a0+k*3,worker);o.add(h.m);let sp=.95+r()*.45,ph=r()*9,dir=r()<.5?-1:1,L0=70
  A.push(()=>{if(!o.visible)return;let d=(clock.t*sp+ph*9)%(2*L0),fw=d<L0?1:-1,at=d<L0?d:2*L0-d;h.walk(clock.t*sp*4.15+ph);pose(o,a0+(at-L0/2)*dir,k*(edge(a0)+1.05+ph*.06),.13);if(fw*dir<0)o.rotateY(pi)})}
 function stander(a,u,ry,worker){let o=pose(group(chunk),a,u);o.rotateY(ry);o.userData.range=230;let h=human(a+u*3,worker);o.add(h.m);A.push(()=>o.visible&&h.stand(clock.t))}
 if(z==2||z==3)for(let k of [-1,1])for(let j=0;j<14;j++){let a=q+r()*200,u=k*(edge(a)+34+r()*70);if(fieldMask(a,u)>.8&&fieldMask(a+3,u+3)>.8)put(rod,bale,point(a,u,land(a,u)+.62),[.72,1.35,.72],pi*.5,r()*pi)}
 if(z==2){let k=r()<.6?-1:1,u=k*(150+r()*190),a=q+45,h=land(a,min(abs(u),200)*k)-6;if(q%400==0){let H=92;put(taper,white,point(a,u,h),[2.5,H,2.5]);let hub=pose(group(chunk),a,u,h+H);box(hub,white,0,0,1,3.4,3.6,10,1.2);let bl=group(hub,0,0,-5.2);orb(bl,white,0,0,0,1.6,1.6,2);for(let i=0;i<3;i++){let p=group(bl);p.rotation.z=i*pi*2/3;let b=new T.Mesh(blade,white);b.castShadow=true;p.add(b)}A.push(()=>bl.rotation.z=clock.t*.9+q)}
  if(q%1000==600){let a=q+140;B(conc,a,0,8.0,190,1.3,9);for(let k of [-1,1]){B(conc2,a,k*12.6,3.4,1.6,8.2,7.5);B(galv,a+4.4*k,0,9.1,190,.9,.08);B(conc,a,k*95,2,2,12,12)}let train=group(chunk);for(let i=0;i<6;i++){box(train,white,19.3*i,1.95,0,18.9,2.9,2.9,.35,3);box(train,mat(0xa0221b,.4),19.3*i,.75,0,18.9,.5,2.94);box(train,win,19.3*i,2.35,0,17.6,.85,2.95);box(train,black,19.3*i,.2,0,17,.5,2.3)}mergeGroup(train);A.push(()=>pose(train,a,(clock.t*24+q)%760-480,8.75))}
  if(q%600==0)for(let a=q;a<q+200;a+=4)for(let y=0;y<5;y++)B(y%2?sheets[1]:barrier,a+2,-(edge(a)+3.6),.45+y*.82,.12,.8,3.9),y||B(galv,a,-(edge(a)+3.6),2.1,.2,4.3,.2)
  yield}
 if(z==1||z==4){let p=point(q+100,0);p.x+=z==4?560:660;p.y=z==4?-3.2:-9;let o=obj(chunk,plane,water,p.x,p.y,p.z,z==4?1005:1640,203,1);o.rotation.x=-pi/2;o.castShadow=false;if(z==1&&(br||bridge(q-200)||bridge(q+200))){let l=obj(chunk,plane,water,p.x-930,-9.5,p.z,420,203,1);l.rotation.x=-pi/2;l.castShadow=false}}
 if(z==4){for(let a=q;a<q+200;a+=8){B(concRoad,a+4,edge(a)+24.5,-.22,47,.4,8.04);B(concRoad,a+4,-edge(a)-23,-.22,46,.4,8.04);B(conc2,a+4,53.2,-2.8,1.2,6.4,8.04);if(a%24==0){put(rod,refl,point(a,51.4,.35),[.26,.75,.26]);put(ball,refl,point(a,51.4,.75),[.38,.16,.38])}}
  // контейнеры: высота штабелей и ряды идут блоками с проездами
  for(let k of [-1,1])for(let row=0;row<(k>0?2:3);row++){let u=k*(k>0?15+row*3.1:14.5+row*3.1);for(let a=q+8;a<q+196;a+=12.7){if(noise(a/38,row*.35+k*9)<(k<0?.52:.40))continue;let n=1+floor(noise(a/25+5,row+k*3)*4.2);for(let j=0;j<n;j++){let c=cont[floor(rand(a*3+j*7+row*13+k)*7)];container(c,a,u,j*2.6+.02,a+j)}}yield}
  function container(c,a,u,h,id){B(c,a,u,h+1.3,2.38,2.5,12.1);for(let s of [-1,1]){for(let e of [-1,1]){B(c,a+e*6.03,u+s*1.16,h+1.3,.13,2.59,.13)}for(let y of [.07,2.53])B(M(0x3a3d3f),a,u+s*1.19,h+y,.07,.13,12.1);for(let i of [-.8,-.32,.32,.8])if(s>0)put(rod,galv,point(a-6.09,u+i,h+1.3),[.022,2.3,.022])}}
  // склад с доками, рольворотами и прицепами у рамп
  {let U=-52,cl=[0x9fb0ba,0xb8b2a2,0x7f98a8][floor(q/200)%3];let sm=sheets[floor(q/200)%3];B(sm,q+100,U,5.6,34,11.2,172);B(conc,q+100,U,.6,34.3,1.4,172.3);for(let s of [-1,1]){B(RF[1],q+100,U+s*8.6,12.2,17.6,.22,174,0,-s*.12);B(galv,q+100,U+s*17.2,11.2,.3,.3,174)}for(let j=0;j<9;j++)B(win,q+24+j*19,U-1,12.9,6,.7,3)
   let o=pose(group(chunk),q+100,U+17.12,8.6);o.rotateY(pi/2);panel(o,label('NORDHAFEN LOGISTIK  '+(1+floor(q/200)%9),'#1f3a50','#e8ecee',11),0,0,.03,26,2.35)
   for(let j=0;j<14;j++){let A0=q+22+j*12;B(black,A0,U+17.2,2.9,.4,4.4,4.0);B(j%4==1?black:M(0xc8ccca),A0,U+17.32,2.95,.2,3.6,3.3);if(j%4!=1)for(let y=0;y<6;y++)B(galv,A0,U+17.44,1.4+y*.6,.03,.04,3.3);for(let e of [-1,1]){B(refl,A0+e*2.15,U+18.1,.5,.24,1.0,.24);B(rubber,A0+e*1.4,U+17.6,1.05,.35,.5,.3)}B(lampOn,A0,U+17.5,5.4,.3,.12,.8);B(white,A0+6,U+23,.012,11,.02,.12);B(M(0x2c3338),A0,U+17.25,5.9,.05,.5,.8)
    if(noise(A0/7,q)>.50&&A0<q+190){let c=pose(group(chunk),A0,U+17.6);c.rotateY(pi/2);c.userData.range=420;trailerModel(c,j+floor(q/200))}}}
  // разметка, лужи, мачты освещения, ограда, люди и техника
  for(let k of [-1,1])for(let a=q;a<q+200;a+=8)B(yellow,a+4,k*(edge(a)+.75),.012,.12,.02,8);for(let j=0;j<9;j++)B(white,q+176,-4+j,.022,.5,.012,3.2)
  for(let k of [-1,1]){put(taper2,galv,point(q+100,k>0?33:-33,0),[.42,28,.42]);for(let i=0;i<6;i++){let t=i/6*2*pi;B(lampOn,q+100+cos(t)*1.3,(k>0?33:-33)+sin(t)*1.3,27.6,.6,.35,.6)}B(galv,q+100,k>0?33:-33,27.9,3,.12,3)}
  for(let i=0;i<4;i++){let k=i%2?1:-1;stander(q+20+i*47+r()*9,k>0?11+r()*2:-(11+r()*2),r()*6,true)}
  for(let i=0;i<2;i++){let o=pose(group(chunk),q+58+i*86,i?-28.5:30.5);o.rotateY(r()*6);o.userData.range=420;i?forklift(o):reach(o)}
  for(let j=0;j<2;j++){let c=pose(group(chunk),q+134+j*17,31);c.userData.range=420;j?lorryModel(c,j+floor(q/200)):trailerModel(c,q/200)}yield
  // козловой кран над штабелями
  if(q%600==400){let a=q+100,c=mat(0xc89a1a,.5,.2);for(let e of [-1,1]){for(let u of [10.9,30.5]){L(c,a+e*5,u,0,a+e*5,u,20,.8,.9);B(black,a+e*5,u,.55,.7,1.1,2.4)}L(c,a+e*5,10.4,20,a+e*5,31,20,1,1.6)}for(let u of [10.9,30.5])L(c,a-5,u,3,a+5,u,3,.5,.7);B(white,a,16,18.2,2.2,2.2,2.4);B(win,a,16,17.6,2.25,1.1,2.45);let h=group(chunk);box(h,black,0,0,0,2.5,.4,12);for(let e of [-1,1])cyl(h,black,e*.8,5,0,.04,10);box(h,cont[3],0,-1.5,0,2.4,2.55,12.1);A.push(()=>pose(h,a,20+sin(clock.t*.13)*5,9+sin(clock.t*.21)*2.5));yield}
  // противоположный берег: краны, штабели, резервуары в дымке
  {let u=430;B(conc2,q+100,u+60,-1.5,120,4,200);for(let j=0;j<9;j++)for(let y=0;y<2+floor(rand(j*5+q)*3);y++)B(cont[floor(rand(j*7+y+q)*7)],q+12+j*21,u+24,1.8+y*2.6,12,2.55,12);if(q%400==0){let a=q+70,c=mat(0x7a3a2a,.6,.2);for(let e of [-1,1])for(let U of [u+6,u+24])L(c,a+e*9,U,0,a+e*9,U,38,1.4);for(let e of [-1,1]){L(c,a+e*4,u-46,39,a+e*4,u+46,39,1.4,1.8);L(c,a+e*4,u+14,39,a+e*4,u+14,62,1.1);L(galv,a+e*4,u+14,62,a+e*4,u-40,40,.3)}}else for(let i=0;i<4;i++){put(rod,white,point(q+30+i*40,u+70,7),[13,15,13]);put(rod,galv,point(q+30+i*40,u+70,14.6),[13.1,.4,13.1])}}yield
  // причальный кран
  if(q%400==200||q%800==0){let a=q+82,c=mat(0x2f6a8c,.55,.25),c2=mat(0xd88a1c,.55,.2);for(let j of [-1,1]){for(let u of [36,51])L(c,a+j*9,u,0,a+j*9,u,34,1.15,1.3);L(c,a+j*9,36,34,a+j*9,51,34,1,1.3);L(c,a+j*9,36,12,a+j*9,51,12,.8,1);L(c,a+j*9,36,12,a+j*9,51,33,.45);L(c,a+j*9,36,34,a+j*3,42,58,.8);L(c,a+j*9,51,34,a+j*3,42,58,.7);L(c2,a+j*3,2,35.5,a+j*3,98,35.5,.7,1.5);for(let x=4;x<96;x+=6){L(c2,a+j*3,x,37.4,a+j*3,x+3,36,.16);L(c2,a+j*3,x+3,36,a+j*3,x+6,37.4,.16)}L(c2,a+j*3,2,37.5,a+j*3,98,37.5,.2);for(let u of [6,68,94])L(galv,a+j*3,42,58,a+j*3,u,37,.18);for(let u of [36,51])B(black,a+j*9,u,.6,1.6,1.2,5)}
   for(let x=4;x<98;x+=8)L(c2,a-3,x,35.5,a+3,x,35.5,.3);for(let u of [36,51]){L(c,a-9,u,12,a+9,u,12,.8,1);L(c,a-9,u,34,a+9,u,34,.9,1.2);L(c,a-9,u,12,a,u,34,.35);L(c,a+9,u,12,a,u,34,.35)}B(white,a,40,38.4,7,3.4,6);B(win,a,36.4,38.9,.1,1.4,5)
   for(let y=1;y<34;y+=1)B(galv,a+9.9,51,y,.9,.05,.05)
   let hook=group(chunk);box(hook,c2,0,16.2,0,3,.7,4,.1);let sp=group(hook);box(sp,refl,0,0,0,2.6,.35,12,.05);box(sp,cont[1],0,-1.55,0,2.4,2.55,12.1);let ro=[-1,1].flatMap(i=>[-1,1].map(j=>cyl(hook,black,i*.8,8,j*1.6,.035,1)));A.push(()=>{let y=-9+sin(clock.t*.16)*6;sp.position.y=y;ro.forEach(o=>{o.scale.y=16-y;o.position.y=(16+y)/2});pose(hook,a,52+sin(clock.t*.11)*26,19)});yield}
  if(q%1200==0){let ship=group(chunk);let hs=new T.Shape();hs.moveTo(-85,0);hs.lineTo(70,0);hs.quadraticCurveTo(84,2,95,13);hs.lineTo(-88,13);hs.closePath();let hg=new T.ExtrudeGeometry(hs,{depth:25,bevelEnabled:true,bevelSize:.6,bevelThickness:1.5,bevelSegments:3});hg.rotateY(pi/2);hg.translate(-12.5,-5,0);let ho=obj(ship,hg,mat(0x1a2a3a,.55));ho.userData.own=true;box(ship,M(0x7a1f18),0,-4.4,-5,25.6,3.2,150);for(let j=0;j<11;j++)for(let i=0;i<9;i++)for(let y=0;y<2+floor(rand(j*9+i+q)*4);y++)box(ship,cont[floor(rand(j*31+i*7+y*3)*7)],-10+i*2.5,9.4+y*2.6,-72+j*12.4,2.42,2.55,12.1);box(ship,white,0,18,72,22,20,12,.3);box(ship,win,0,25.6,65.9,21,1.8,.2);box(ship,white,0,29,72,28,1.2,5);cyl(ship,mat(0x24384c),0,31,76,1.8,7);mergeGroup(ship);A.push(()=>{pose(ship,q+100+sin(clock.t*.012)*60,72+0*q,-1.6+sin(clock.t*.5)*.07)});yield}
  for(let j=0;j<3;j++){let a=q+30+j*62,k=j%2?1:-1;let o=pose(group(chunk),a,k*(k>0?9.6:9.8)+(k>0?1:-1)*2.2);j==1?lorryModel(o,j+q/200):0}
 }
 // ---- ДТП у 14,6 км
 if(q==14600){for(let j=0;j<16;j++){let p=point(14626+j*5.2,8-min(3.35,j*.31),0);for(let i=0;i<4;i++)put(coneG,i%2?coneW:cone,p.clone().add(V(0,.10+i*.17+.09,0)),[.19-i*.04,.62-i*.11,.19-i*.04].map((v,n)=>n==1?.19:v));p.y+=.03;put(unit,black,p,[.42,.05,.42],0,angle(14630))}
  for(let j of [14675,14708]){let o=pose(group(chunk),j,6);carModel(o,1,0xf1ede3,true);let l=[0,1].map(i=>box(o,basic(0x008aff),i?.34:-.34,1.56,.1,.5,.13,.24,.05));A.push(()=>l.forEach((b,i)=>{let f=Math.floor(clock.t*7)%4;b.material.color.setRGB(...(f==(i?0:2)||f==(i?0:2)+0?[1.5,6,40]:[.02,.06,.4]))}))}
  let o=pose(group(chunk),14690,6.7);carModel(o,0,0x7c2218,false,.5);o.rotation.y+=.79;for(let i=0;i<40;i++)put(unit,i%3?glass:black,point(14684+r()*14,4.9+r()*3.2,.03),[.05+r()*.16,.02,.04+r()*.12],0,r()*6);B(reflR,14640,7.4,.9,1.1,.6,.05);B(white,14640,7.4,.9,1.12,.2,.055)
  stander(14672,7.9,-.7,true);stander(14700,8.2,2.2,true);stander(14686,8.0,.4,false)}
 yield;flush();yield
 yield*plant(q,chunk)
}
const taper=new T.CylinderGeometry(.55,1,1,20);taper.translate(0,.5,0)
const blade=(()=>{let s=new T.Shape();s.moveTo(-.6,0);s.quadraticCurveTo(-2.4,9,-.35,46);s.lineTo(.1,46);s.quadraticCurveTo(1.1,8,.7,0);return new T.ExtrudeGeometry(s,{depth:.35,bevelEnabled:true,bevelSize:.12,bevelThickness:.15,bevelSegments:1,curveSegments:8})})()
const bale=metre(new T.MeshStandardMaterial({color:0xc2a258,roughness:1,map:tex('canvas.jpg')}),2)
const texSign=(k,w,h,d)=>{let c=signs.get(k);if(!c)signs.set(k,c=mat(0xffffff,.42,.1,canvas(w,h,d)));return c},signs=new Map()
function sign(name,id,ex){return texSign(name+ex,768,476,(c,w,h)=>{c.fillStyle='#fff';c.fillRect(0,0,w,h);c.fillStyle='#16489a';c.beginPath();c.roundRect(12,12,w-24,h-24,26);c.fill();c.fillStyle='#fff';c.font='600 88px Arial';c.fillText(name,60,300);c.font='600 60px Arial';c.fillText(ex?'2 km':'48 km',60,400);c.fillRect(56,62,190,92);c.fillStyle='#16489a';c.font='bold 64px Arial';c.fillText(id,76,132);c.strokeStyle='#fff';c.lineWidth=20;c.beginPath();if(ex){c.moveTo(600,420);c.lineTo(700,300);c.moveTo(640,300);c.lineTo(702,298);c.lineTo(700,360)}else{c.moveTo(650,420);c.lineTo(650,280);c.moveTo(605,330);c.lineTo(650,280);c.lineTo(695,330)}c.stroke()})}
function limit(n){let k='l'+n;let c=signs.get(k);if(c)return c;let m=mat(0xffffff,.42,0,canvas(256,256,(c,w)=>{c.fillStyle='#c01818';c.beginPath();c.arc(128,128,126,0,7);c.fill();c.fillStyle='#fff';c.beginPath();c.arc(128,128,97,0,7);c.fill();c.fillStyle='#111';c.font=`bold ${n>99?92:122}px Arial`;c.textAlign='center';c.fillText(n,128,n>99?162:172)}));m.alphaTest=.5;signs.set(k,m);return m}
function warn(){let c=signs.get('w');if(c)return c;let m=mat(0xffffff,.42,0,canvas(256,256,c=>{c.fillStyle='#c01818';c.beginPath();c.moveTo(128,14);c.lineTo(250,232);c.lineTo(6,232);c.fill();c.fillStyle='#fff';c.beginPath();c.moveTo(128,62);c.lineTo(212,212);c.lineTo(44,212);c.fill();c.fillStyle='#111';c.beginPath();c.moveTo(70,205);c.lineTo(112,130);c.lineTo(130,160);c.lineTo(150,118);c.lineTo(190,205);c.fill()}));m.alphaTest=.5;signs.set('w',m);return m}
let gen=null
export function stream(s,all){
 let b=floor(s/200)*200,lo=b-400,hi=b+1400
 for(let [q,o] of tiles)if(q<lo-200||q>hi){S.remove(o);o.userData.flora?.();dispose(o);tiles.delete(q);if(gen?.q==q)gen=null}
 const run=ms=>{let e=performance.now();while(!gen.g.next().done)if(ms&&performance.now()-e>ms)return false;gen.o.visible=true;gen=null;return true}
 if(gen){if(!run(all?0:2.2))return}
 for(let i=-2;i<=7;i++){let q=b+[0,1,-1,2,3,-2,4,5,6,7][i+2]*200;if(tiles.has(q))continue;let o=group(S);o.visible=false;tiles.set(q,o);gen={q,o,g:tile(q,o)};if(all)run(0);else return}
}
export function animate(s,camS,eyeP){for(let [q,o] of tiles){let D=abs(q+100-camS);for(let m of o.children){let u=m.userData;if(u.grass)m.visible=D<230;else if(u.detail){m.visible=D<430;m.castShadow=u.sh&&D<170}else if(u.range){m.visible=D<u.range;if(!u.lay){u.lay=1;m.traverse(c=>c.layers.set(3))}if(m.visible&&u.range>=210&&u.range!=230){let f=m.position.distanceTo(eyeP)>45;if(f!=u.lodf){u.lodf=f;for(let c of m.children)if(c.isMesh){let t=c.material,big=t.type=='MeshPhysicalMaterial'||t.userData.dyn||t.vertexColors&&t.roughness>.7||c.userData.merged&&c.geometry.attributes.position.count>1500;c.visible=!f||big;c.castShadow=!f&&!t.transparent}}}}else if(u.far)m.castShadow=D<340}if(abs(q+100-s)<900)for(let f of o.userData.anim||[])f()}
 let k=night.k;smoke.color.setScalar(.72*(1-min(1,k)*.96));winLit.emissiveIntensity=winLit2.emissiveIntensity=.02+k*2.2;shopLit.emissiveIntensity=.05+k*2.4;lampOn.color.setRGB(1,.80,.52).multiplyScalar(.25+k*7);lampW.color.setRGB(1,.90,.72).multiplyScalar(5)}
