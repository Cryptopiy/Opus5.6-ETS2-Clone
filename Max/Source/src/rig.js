// The player's tractor and semitrailer. Origin: front axle contact on the road, front along -Z; the
// trailer's origin is its kingpin. One mesh per vehicle: moving pieces are matrices in the shader,
// so a mirror or a bumper can tear off without extra draw calls.
import * as T from 'three'
import {body,sus,damage,crushData,toTractor} from './crash.js'
import {geometry,lacquer,pane,lettering,centre,extra,PARTS,mood} from './vehicles.js'
import {height,wrap} from './path.js'
const {sin,cos,min,max,abs,exp,PI,sign,hypot}=Math,V=T.Vector3,M4=T.Matrix4,sides=[-1,1]
export const MAKES=['sern','varde','elan'],LOADS=['curtain','tanker','box','deck'],AXLES=[6.99,8.30,9.61],REAR=[12.05,11.25,10.92,12.05]
const PART={chassis:0,cab:1,glass:1,bumper:2,grille:3,visor:4,mirrorR:5,mirrorL:6,lightR:7,lightL:8,deflectors:9,lamps:10,beacon:11,bar:12,inside:13}
const RIMS=[{},{rim:{c:[.055,.058,.065],r:.34,m:.7},hub:{c:[.05,.052,.058],r:.4,m:.7}},{rim:{c:[.76,.77,.79],r:.10,m:1},hub:{c:[.74,.75,.77],r:.12,m:1}}]
// Head lamp, fog lamp and roof lamp places used by the glow sprites; wiper pivots.
const FACE=[{lamp:[.91,.872,-1.52],roof:3.945,zf:-.62,wy:2.040,wz:-1.432,tilt:.169},{lamp:[.915,.83,-1.52],roof:3.705,zf:-.44,wy:2.000,wz:-1.458,tilt:.238},{lamp:[.985,.70,-1.50],roof:4.015,zf:-.32,wy:1.930,wz:-1.478,tilt:.233}]
const PLAIN={plastic:{c:[.024,.025,.027],r:.62,m:0,id:0,f:0},glass:{c:[.55,.62,.62],r:.12,m:0,id:0,f:2},alu:{c:[.55,.56,.57],r:.4,m:.7,id:0,f:0}}
export function tinted(g,look){const n=g.attributes.position.count,t=new Uint8Array(n*4),d=new Uint8Array(n*4),s=typeof look==='string'?PLAIN[look]:look;for(let i=0;i<n;i++){t.set([...s.c.map(v=>Math.sqrt(v)*255),255],i*4);d.set([s.r*255,s.m*255,s.id,s.f],i*4)}g.setAttribute('tint',new T.BufferAttribute(t,4,true));g.setAttribute('data',new T.BufferAttribute(d,4,true));return g}
const add=(p,g,m,cast=true)=>{if(!g)return null;const o=new T.Mesh(g,m);o.castShadow=cast;o.receiveShadow=true;o.frustumCulled=false;p.add(o);return o}
// Shadows follow the same pieces and the same crumpling.
function depthFor(u){
 const d=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking});d.defines={CRUSH:1}
 d.onBeforeCompile=s=>{Object.assign(s.uniforms,{partM:u.partM,crushData:{value:crushData},toTractor:{value:toTractor}});s.vertexShader=s.vertexShader.replace('#include <common>',`#include <common>\nattribute vec4 data;uniform mat4 partM[${PARTS}];`).replace('#include <begin_vertex>','#include <begin_vertex>\ntransformed=(partM[int(data.w*255.+.5)>>3&15]*vec4(transformed,1.)).xyz;')};d.customProgramCacheKey=()=>'pieces2';return d
}
function shadows(kit,parent,spots){
 if(!kit.ao){const c=document.createElement('canvas');c.width=c.height=128;const g=c.getContext('2d'),r=g.createRadialGradient(64,64,2,64,64,64);for(const [u,a] of [[0,1],[.4,.74],[.7,.35],[1,0]])r.addColorStop(u,'rgba(0,0,0,'+a+')');g.fillStyle=r;g.fillRect(0,0,128,128);kit.ao=new T.MeshBasicMaterial({map:new T.CanvasTexture(c),transparent:true,opacity:.66,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-2})}
 const o=new T.InstancedMesh(new T.PlaneGeometry(),kit.ao,spots.length),t=new T.Object3D();spots.forEach(([x,z,w,d],i)=>{t.position.set(x,.042,z);t.rotation.x=-PI/2;t.scale.set(w,d,1);t.updateMatrix();o.setMatrixAt(i,t.matrix)});o.renderOrder=1;parent.add(o)
}
function wipers(kit,parent,f){
 const g=new T.BufferGeometry(),list=[];const bar=(a,b,r,w=r)=>{const A=new V(...a),B=new V(...b),h=new T.BoxGeometry(r,A.distanceTo(B),w);h.applyQuaternion(new T.Quaternion().setFromUnitVectors(new V(0,1,0),B.clone().sub(A).normalize()));h.translate(...A.add(B).multiplyScalar(.5).toArray());list.push(h)}
 bar([0,0,-.012],[.34,.03,-.034],.020,.012);bar([.34,.03,-.034],[.52,.018,-.022],.013);bar([.09,.012,-.004],[.95,.012,-.004],.010,.018);bar([.30,.018,-.014],[.74,.018,-.014],.009)
 const P=[],N=[],I=[];let n=0;for(const h of list){P.push(...h.attributes.position.array);N.push(...h.attributes.normal.array);for(const i of h.index.array)I.push(i+n);n+=h.attributes.position.count}
 g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('normal',new T.Float32BufferAttribute(N,3));g.setIndex(I);tinted(g,'plastic')
 const o=new T.InstancedMesh(g,kit.simple,2),a=new T.Object3D();o.instanceMatrix.setUsage(T.DynamicDrawUsage);o.castShadow=false;o.receiveShadow=true;o.frustumCulled=false;parent.add(o);let phase=0
 return (state,dt,cab)=>{if(state.wipers||phase>0){phase+=dt*(state.rain>.7?1.06:.71);if(phase>=1)phase=state.wipers?phase%1:0}
  a.rotation.order='YXZ';for(let i=0;i<2;i++){a.position.set(i?.05:-.94,f.wy,f.wz+(i?0:.055));a.rotation.set(f.tilt,i?0:.13,.022+.630*(1-cos(phase*PI*2)));a.updateMatrix();o.setMatrixAt(i,a.matrix.premultiply(cab))}o.instanceMatrix.needsUpdate=true}
}
// Tyre mist, lamp glow and radiator steam as point sprites.
function effects(kit,tractor,trailer,c){
 const u={weather:kit.weather,move:kit.move,lamps:kit.glow}
 kit.spray??=new T.ShaderMaterial({uniforms:u,transparent:true,depthWrite:false,vertexShader:`uniform vec4 weather,move;attribute vec3 seed;varying float mist;void main(){float q=fract(seed.x+move.x*(1.71+seed.y*.29)),radius=.26+q*(1.7+seed.y*1.1);vec3 o=vec3(sign(position.x)*q*(.21+seed.z*.93),.09+q*(.72+seed.y*.55),q*(3.9+seed.z*2.6));vec4 mv=modelViewMatrix*vec4(position+o,1.);gl_Position=projectionMatrix*mv;gl_PointSize=clamp(347.*projectionMatrix[1][1]*radius/max(-mv.z,.15),3.,240.);mist=(1.-q*q)*smoothstep(0.,.06,q)*.075*move.y*weather.x;}`,
  fragmentShader:`uniform vec4 weather;varying float mist;void main(){float r=distance(gl_PointCoord,vec2(.5))*2.;gl_FragColor=vec4(vec3(.52,.55,.58)*(1.-weather.w*.72),mist*(1.-smoothstep(0.,1.,r)));}`})
 kit.steam??=new T.ShaderMaterial({uniforms:u,transparent:true,depthWrite:false,vertexShader:`uniform vec4 weather,move;attribute vec3 seed;varying float mist;void main(){float q=fract(seed.x+move.x*(.21+seed.y*.12));vec3 o=vec3((seed.z-.5)*(.5+q*1.6)+q*q*.8,q*(1.6+seed.y*1.8),-q*.5+(seed.y-.5)*.3);vec4 mv=modelViewMatrix*vec4(position+o,1.);gl_Position=projectionMatrix*mv;gl_PointSize=clamp(347.*projectionMatrix[1][1]*(.35+q*1.7)/max(-mv.z,.15),3.,240.);mist=(1.-q)*smoothstep(0.,.1,q)*.20*clamp(move.z*2.2-.35,0.,1.);}`,
  fragmentShader:`uniform vec4 weather;varying float mist;void main(){float r=distance(gl_PointCoord,vec2(.5))*2.;gl_FragColor=vec4(vec3(.74,.76,.78)*(1.-weather.w*.75),mist*(1.-smoothstep(0.,1.,r)));}`})
 kit.halo??=new T.ShaderMaterial({uniforms:u,transparent:true,depthWrite:false,blending:T.AdditiveBlending,vertexShader:`uniform vec4 weather,move,lamps;attribute vec3 seed;varying vec3 energy;void main(){vec4 mv=modelViewMatrix*vec4(position,1.);gl_Position=projectionMatrix*mv;float shine=.05+weather.w+.184*weather.x;vec3 fwd=mat3(modelViewMatrix)*vec3(0.,0.,seed.x);float focus=seed.z>.5?1.:smoothstep(.023,.847,dot(fwd,normalize(-mv.xyz)));gl_PointSize=clamp(367.*projectionMatrix[1][1]*seed.y*(.612+shine)/max(-mv.z,.41),4.,214.);energy=shine*focus*(seed.x>0.?vec3(.923,.028,.007)*(.36*lamps.x+.92*lamps.y):vec3(1.,.959,.86)*lamps.x);if(seed.z>.5)energy=vec3(.94,.483,.059)*lamps.z*(.44+shine);}`,
  fragmentShader:`varying vec3 energy;void main(){float r=distance(gl_PointCoord,vec2(.5))*2.;gl_FragColor=vec4(energy,.357*exp(-5.4*r)+.78*exp(-31.*r));}`})
 const pts=(p,m,pos,seed)=>{const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setAttribute('seed',new T.Float32BufferAttribute(seed,3));const o=new T.Points(g,m);o.frustumCulled=false;o.renderOrder=4;p.add(o);return o}
 const mist=[],glow=[],f=FACE[c.truck],rz=REAR[c.trailer]
 for(const [p,zs] of [[tractor,[0,3.8]],[trailer,[AXLES[0],AXLES[2]]]]){
  const a=[],b=[],l=[],q=[];for(const s of sides){for(const z of zs)for(let i=0;i<19;i++){a.push(s*1.05,.01,z+.45);b.push(i/19,.5+.483*sin(i*135.531+z),.52+.471*cos(i*71.217-z))}
   if(p===tractor){l.push(s*f.lamp[0],f.lamp[1],f.lamp[2]);q.push(-1,1.1,0);if(c.beacon){l.push(s*.80,f.roof-.02,.10);q.push(-1,1.68,1)}if(c.lamps)for(const x of [.24,.68]){l.push(s*x,f.roof+.0,f.zf-.10);q.push(-1,.9,0)}}
   else{l.push(s*.92,.78,rz+.06);q.push(1,.95,0)}}
  mist.push(pts(p,kit.spray,a,b));glow.push(pts(p,kit.halo,l,q))}
 const a=[],b=[];for(let i=0;i<26;i++){a.push(.9*sin(i*7.1),1.0+.35*cos(i*3.3),-1.15);b.push(i/26,.5+.5*sin(i*17.3),.5+.5*cos(i*9.7))}const steam=pts(tractor,kit.steam,a,b)
 return (crush,torn)=>{for(const o of mist)o.visible=kit.move.value.y*kit.weather.value.x>.008;for(const o of glow)o.visible=crush<.3&&!torn&&!!(kit.glow.value.x||kit.glow.value.y||c.beacon);steam.visible=crush>.18}
}
// Bodies thrown off by an impact: gravity, bounces and friction on the real road height.
class Flying{
 constructor(p,q,v,w,r){Object.assign(this,{p,q,v,w,r,rest:0})}
 step(dt){if(this.rest>1.2)return;const n=max(1,Math.ceil(dt/.012)),d=dt/n,dq=new T.Quaternion()
  for(let i=0;i<n;i++){this.v.y-=9.81*d;this.p.addScaledVector(this.v,d);const y=height(wrap(-this.p.z))+this.r;if(this.p.y<y){this.p.y=y;if(this.v.y<0){this.v.y*=-.28;if(abs(this.v.y)<.35)this.v.y=0}const k=exp(-d*3.4);this.v.x*=k;this.v.z*=k;this.w.multiplyScalar(exp(-d*4.2))}
   const a=this.w.length()*d;if(a>1e-5)this.q.premultiply(dq.setFromAxisAngle(this.w.clone().normalize(),a))}
  this.rest=this.v.lengthSq()<.02?this.rest+dt:0}
 matrix(o,pivot){return o.compose(this.p,this.q,ONE).multiply(TMP.makeTranslation(-pivot.x,-pivot.y,-pivot.z))}
}
const ONE=new V(1,1,1),TMP=new M4(),INV=new M4(),EU=new T.Euler(),QT=new T.Quaternion()
function shardsOf(kit,parent){
 const g=new T.TetrahedronGeometry(.045,0);tinted(g,'glass');const N=120,o=new T.InstancedMesh(g,kit.simple,N),t=new T.Object3D();o.instanceMatrix.setUsage(T.DynamicDrawUsage);o.frustumCulled=false;o.castShadow=false;o.visible=false;parent.add(o)
 return (time,power)=>{o.visible=time>0&&power>.05;if(!o.visible)return
  for(let i=0;i<N;i++){const s=i%2?1:-1,u=min(2.8,time),k=sin(i*11.931),a=cos(i*27.135),y0=i%3?.72:2.3,x=s*abs(k)*(1.1+power*(u*2.4+.3)),z=-1.5+.25*cos(i)+u*power*(.8+1.5*a)*exp(-u*.5),fly=y0+power*(3+a*2.4)*u-u*u*4.9,y=fly>0?fly:.034+abs(sin(fly*1.86))*.16*exp(fly*.5)
   t.position.set(x,y,z);const settle=fly>0?1:exp(fly*.5);t.rotation.set((k*7+u*5)*settle,(a*7+u*6)*settle,4*k*settle);t.scale.set(.35+.5*abs(a),.12+.2*abs(k),.7+.5*k);t.updateMatrix();o.setMatrixAt(i,t.matrix)}
  o.instanceMatrix.needsUpdate=true}
}
function looseBlocks(kit,parent){
 const {loose,size}=extra('forge','blocks'),g=tinted(new T.BoxGeometry(size[0]-.006,size[1]-.004,size[2]-.006),{c:[1,1,1],r:.92,m:0,id:0,f:0}),o=new T.InstancedMesh(g,kit.stone,loose.length),t=new T.Object3D(),c=new T.Color();o.instanceMatrix.setUsage(T.DynamicDrawUsage);o.castShadow=o.receiveShadow=true;o.frustumCulled=false;parent.add(o)
 loose.forEach(([,,,clay,q],i)=>o.setColorAt(i,clay?c.setRGB(...(q%3?[.36,.135,.075]:[.30,.105,.06])):c.setRGB(...(q%3?[.33,.325,.31]:[.27,.265,.25]))));let prev=-1
 return (elapsed,impact)=>{const time=impact>.30?min(3.2,max(0,elapsed-.09)):0;if(time===prev)return;prev=time
  loose.forEach(([x,y,z],i)=>{const s=sign(x),k=cos(i*13.97),j=sin(i*31.472+1.246),lapse=max(0,time-.03*(k+1)),vy=(1.6+k*.8)*impact,floor=.10,flight=(vy+Math.sqrt(vy*vy+19.62*(y-floor)))/9.81,settle=max(0,lapse-flight),air=min(lapse,flight),q=air+.16*(1-exp(-settle*7)),yy=settle>0?floor+.2*abs(sin(settle*12.98))*exp(-settle*5.9):y+vy*air-4.905*air*air,spin=min(1,lapse/(flight+.18))
   t.position.set(x+s*(1.7+.8*k)*q*min(1,impact*1.4),yy,z-q*(2.6+j*1.1)*impact);t.rotation.set(s*PI*(i%2+1)*spin,j*3.6*q,k*PI*sin(spin*PI)*.39);t.updateMatrix();o.setMatrixAt(i,t.matrix)});o.instanceMatrix.needsUpdate=true}
}
let spare=null
export function createRig(config){
 const c={truck:0,trailer:0,paint:'#315871',rims:0,...config},make=MAKES[c.truck],load=LOADS[c.trailer],f=FACE[c.truck]
 const kit=spare??(()=>{const cab=lacquer({pieces:true}),hold=lacquer({pieces:true}),share={partM:cab.userData.u.partM,lacquer:cab.userData.u.lacquer,power:cab.userData.u.power},stone=lacquer({});stone.vertexColors=false
  const u=stone.userData.u;const old=stone.onBeforeCompile;stone.onBeforeCompile=s=>{old(s);s.fragmentShader=s.fragmentShader.replace('vec3 base=vTint.rgb*vTint.rgb;','vec3 base=vTint.rgb*vTint.rgb;\n#if defined(USE_COLOR)||defined(USE_INSTANCING_COLOR)\nbase*=vColor.rgb;\n#endif\n')};stone.customProgramCacheKey=()=>'stone2'
  return {cab,hold,simple:lacquer({}),wheel:lacquer({}),stone,glass:pane({pieces:true},share),lens:pane({pieces:true,lens:true},share),text:lettering({pieces:true},share),label:lettering({pieces:true},{partM:hold.userData.u.partM}),cabShade:depthFor(cab.userData.u),holdShade:depthFor(hold.userData.u),weather:{value:new T.Vector4()},move:{value:new T.Vector4()},glow:{value:new T.Vector4()}}})()
 spare=null
 const U=kit.cab.userData.u,P=U.partM.value,Q=kit.hold.userData.u.partM.value,tractor=new T.Group(),trailer=new T.Group();tractor.name='Tractor';trailer.name='Semitrailer'
 // Under the open sky a swatch looks a stop lighter than on the screen, so the lacquer itself is mixed deeper.
 for(const v of [U.lacquer.value,kit.hold.userData.u.lacquer.value]){v.set(c.paint);v.setRGB(v.r**1.30,v.g**1.30,v.b**1.30)}
 const on=n=>(n!=='lamps'||c.lamps)&&(n!=='beacon'||c.beacon)&&(n!=='bar'||c.bar),names=Object.keys(PART).filter(on),pick=n=>['forge',make,n,{part:PART[n],variant:c.truck,dim:n==='inside'?.32:1,shade:n==='inside'?.40:1}]
 const solid=add(tractor,geometry(names.map(pick),['solid']),kit.cab);solid.customDepthMaterial=kit.cabShade
 add(tractor,geometry(names.map(pick),['decal']),kit.text,false);const lens=add(tractor,geometry([pick('lightR'),pick('lightL')],['lens']),kit.lens,false),glass=add(tractor,geometry([pick('glass')],['glass']),kit.glass,false);lens.renderOrder=6;glass.renderOrder=7
 const variant=[0,2,1,0][c.trailer],box=add(trailer,geometry([['forge',load,'frame',{part:0}],['forge',load,'load',{part:1,cargo:true}]],['solid']),kit.hold);box.customDepthMaterial=kit.holdShade
 add(trailer,geometry([['forge',load,'frame',{part:0,variant}],['forge',load,'load',{part:1,variant}]],['decal']),kit.label,false)
 const fleet=(p,g,n)=>{const o=new T.InstancedMesh(geometry([['forge','wheels',g,{swap:RIMS[c.rims]}]],['solid']),kit.wheel,n);o.castShadow=o.receiveShadow=true;o.frustumCulled=false;o.userData.prev=new T.InstancedBufferAttribute(new Float32Array(n*16),16);// Rewritten every frame: a static buffer would make the processor wait for the graphics card.
  o.userData.prev.setUsage(T.DynamicDrawUsage);o.instanceMatrix.setUsage(T.DynamicDrawUsage);o.geometry.setAttribute('prevMatrix',o.userData.prev);o.userData.follow=true;p.add(o);return o}
 const steerW=fleet(tractor,'wheelF',2),driveW=fleet(tractor,'wheelR',2),rearW=fleet(trailer,'wheelT',6),wipe=wipers(kit,tractor,f),fx=effects(kit,tractor,trailer,c),shards=shardsOf(kit,tractor),loose=c.trailer===3?looseBlocks(kit,trailer):null
 const T0=REAR[c.trailer],mid=(T0-1.55)/2;shadows(kit,tractor,[[0,0,3.6,4.2],[0,2.2,3.7,6.6],...[0,3.8].flatMap(z=>sides.map(s=>[s*1.02,z,1.3,1.3]))]);shadows(kit,trailer,[[0,mid,4.2,T0+3.2],[0,8.3,3.8,6.4],...AXLES.flatMap(z=>sides.map(s=>[s*1.05,z,1.3,1.3]))])
 const pivots={};for(const n of ['bumper','grille','visor','mirrorR','mirrorL','lightR','lightL','bar','deflectors'])pivots[n]=centre('forge',make,n)
 const gone=new Map();let seed=1,phase=0,last=0;const rnd=()=>((seed=Math.imul(seed,48271)>>>0)/4294967296)
 const cabM=new M4(),bumpM=new M4(),obj=new T.Object3D()
 // A piece leaves with the speed of the truck, thrown away from the point of contact.
 function release(n,power,state){
  if(gone.has(n)||!pivots[n]||!on(n))return;seed=(PART[n]*7919+13)|0;const {c:q,r}=pivots[n],base=(['lightR','lightL','bar','bumper'].includes(n)?bumpM:cabM),W=new M4().multiplyMatrices(tractor.matrixWorld,base),p=q.clone().applyMatrix4(W),rot=new T.Quaternion().setFromRotationMatrix(W)
  const h=body.on?body.h:state.heading||0,fw=new V(-sin(h),0,-cos(h)),rt=new V(cos(h),0,-sin(h)),v=body.on?new V(body.vx,0,body.vz):fw.clone().multiplyScalar(state.speed||0),s=sign(q.x)||(rnd()<.5?-1:1)
  v.multiplyScalar(.75).addScaledVector(fw,-power*(1.5+4*rnd())).addScaledVector(rt,s*power*(1.2+4.5*rnd())).add(new V(0,power*(1.6+3.4*rnd()),0))
  gone.set(n,new Flying(p,rot,v,new V(rnd()-.5,rnd()-.5,rnd()-.5).multiplyScalar(power*13),max(.03,min(r.x,r.y,r.z)*.45)))
 }
 function breakUp(state,power){
  const e=body.on?body.cells:damage,worst=max(...e);if(worst<.02){if(gone.size)gone.clear();return}
  const L=max(e[0],e[1]*.8),R=max(e[4],e[3]*.8),C=max(e[1],e[2],e[3]),p=.35+power
  if(L>.20)release('lightL',p,state);if(R>.20)release('lightR',p,state);if(worst>.26)release('bar',p,state);if(C>.36)release('grille',p,state);if(L>.48)release('mirrorL',p,state);if(R>.48)release('mirrorR',p,state);if(worst>.62)release('bumper',p*.7,state);if(worst>.74)release('visor',p,state)
 }
 function turnWheels(o,zs,steer,dt,power,elapsed,track){
  o.userData.prev.array.set(o.instanceMatrix.array);o.userData.prev.needsUpdate=true;let i=0;obj.rotation.order='YXZ'
  for(const z of zs)for(const s of sides){const front=z===0&&o===steerW,side=body.on?max(body.cells[s<0?0:4]-.35,0):0,fly=front?min(1,side*1.5)*min(1,elapsed*3):0
   obj.position.set(s*(track+fly*.10),.522-(front?0:0)-fly*.05,z+side*(front?.55:0)*min(1,elapsed*6));obj.rotation.set(0,(s<0?PI:0)+(front?-steer*.48-s*fly*.55:0),s*fly*.42);obj.updateMatrix();TMP.makeRotationX(-phase*s);obj.matrix.multiply(TMP);o.setMatrixAt(i++,obj.matrix)}
  o.instanceMatrix.needsUpdate=true
 }
 function update(state,dt){
  const t=state.time||0,v=state.speed||0,elapsed=max(0,state.crash||0),impact=min(1,(state.impact||0)/22),power=impact*(1-exp(-elapsed*18)),crush=state.crush||0,shock=power*sin(elapsed*18)*exp(-elapsed*2.91),settle=power*exp(-elapsed*2.7),blink=sin(t*2*PI*1.33)>=0,night=max(state.night||0,state.tunnel||0)
  const on2=state.lights||state.tunnel>.01||state.night>.9?1:0,pw=U.power.value,flash=c.beacon?max(0,cos(t*9))**6:0
  pw[1]=on2?9:.10;pw[2]=on2*.55+(state.brake?3.6:0)+.02;pw[3]=on2*.9;pw[4]=state.left&&blink?4:0;pw[5]=state.right&&blink?4:0;pw[6]=flash*9;pw[7]=state.engine===false?0:1.5+on2;pw[8]=state.speed<-.1?3:0;kit.hold.userData.u.power.value.set(pw)
  if(crush>.3){pw[1]*=.0;pw[7]=0}
  mood.value.set(state.wet||0,.92,state.weather===6?.85:0,night);kit.weather.value.set(state.wet||0,flash,state.s||0,night);kit.move.value.set(t,min(1,max(0,(v-2)/17)),crush,power);kit.glow.value.set(on2,state.brake?1:0,flash,0)
  fx(crush,gone.has('lightL')||gone.has('lightR'))
  if(!state.paused)phase=(phase+v*dt/.522)%(2*PI)
  const nod=body.on?body.cab:0,lag=body.on?body.roll:0,osc=sin((state.s||0)*.761)*min(.009,abs(v)*.00047)
  cabM.compose(new V(0,osc*.4+sus.h-nod*.10,nod*.16),QT.setFromEuler(EU.set(sus.p-nod*.62,0,lag*1.6+sus.r,'YXZ')),ONE);bumpM.compose(new V(0,-crush*.05,0),QT.setFromEuler(EU.set(0,0,crush*.03)),ONE)
  P[0].identity();for(const n of ['cab','grille','visor','mirrorR','mirrorL','deflectors','lamps','beacon'])P[PART[n]].copy(cabM);for(const n of ['bumper','lightR','lightL','bar'])P[PART[n]].copy(bumpM)
  if(state.inside)P[PART.inside].makeScale(0,0,0);else P[PART.inside].copy(cabM)
  const worst=body.on?max(...body.cells):max(...damage);if(worst>.02||gone.size){tractor.updateMatrixWorld();breakUp(state,body.on?impact:min(1,worst))}
  if(gone.size){INV.copy(tractor.matrixWorld).invert();for(const [n,q] of gone){q.step(min(.1,dt));q.matrix(P[PART[n]],pivots[n].c).premultiply(INV)}}
  // The hanging bumper drops on its weaker side first.
  if(!gone.has('bumper')&&worst>.34){const e=body.on?body.cells:damage,s=e[0]>e[4]?-1:1,a=min(.30,(worst-.34)*1.1);P[PART.bumper].multiply(TMP.makeTranslation(s*-1.1,.8,-1.1)).multiply(new M4().makeRotationFromEuler(EU.set(a*.3,0,-s*a))).multiply(TMP.makeTranslation(s*1.1,-.8,1.1))}
  wipe(state,dt,cabM)
  turnWheels(steerW,[0],state.steer||0,dt,power,elapsed,1.045);turnWheels(driveW,[3.8],0,dt,0,0,1.10);turnWheels(rearW,AXLES,0,dt,0,0,1.05)
  Q[0].identity();Q[1].compose(new V(-.10*power,.10*settle,-power*(c.trailer===3?.10:.24)),QT.setFromEuler(EU.set(.045*settle+sus.tp,.020*power,shock*.026+sus.tr)),ONE)
  loose?.(elapsed,impact);kit.glass.userData.u.broken.value=min(1,max(0,(crush-.05)*2.4));shards(elapsed||(state.thud&&t-state.thud.t<2.8?t-state.thud.t:0),power||(state.thud?.power||0)*.6)
  last=t
 }
 function dispose(){
  for(const root of [tractor,trailer]){root.traverse(o=>{if(o.isInstancedMesh)o.dispose();o.geometry?.dispose()});root.removeFromParent()}
  spare=kit
 }
 update({},0)
 return {tractor,trailer,update,dispose,wheels:[steerW,driveW,rearW],gone,lacquer:U.lacquer.value}
}
