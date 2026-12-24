// Road traffic: forged cars and lorries in two levels of detail, emergency services, spray, glow.
import * as T from 'three'
import {band,sm,mix,clamp,route,highway,wrap,pitch,tunnel,rand} from './path.js'
import {geometry,lacquer,pane,lettering} from './vehicles.js'
import {tinted} from './rig.js'
const pi=Math.PI,sides=[-1,1],{sin,cos,abs,min,max,floor}=Math,V=T.Vector3,M4=T.Matrix4
// Every kind: half length, width, mass, meshes with their frames, axles [frame, z, wheel, radius, track].
const car=(m,half,width,za,zr,R,mass,o={})=>({parts:[[m,'car']],half,width,mass,L:half,axles:[['car',za,'alloy',R],['car',zr,'alloy',R]],track:width/2-.115,lamp:[width*.36,.70,.72],...o})
const artic=(t,l,rear)=>({parts:[[t,'tractor'],[l,'trailer']],half:8.55,width:2.53,mass:31000,heavy:true,artic:true,L:1.45,rear,axles:[['tractor',0,'wheelF',.522],['tractor',3.8,'wheelR',.522],...[6.99,8.30,9.61].map(z=>['trailer',z,'wheelT',.522])],track:1.05,lamp:[.92,.87,.78]})
export const KIND=[
 car('hatch',2.13,1.79,-1.31,1.30,.316,1250),car('estate',2.39,1.83,-1.44,1.42,.33,1500),car('suv',2.31,1.87,-1.36,1.34,.368,1800),car('van',2.96,2.0,-2.0,1.66,.345,2700,{lamp:[.78,.92,1.35]}),
 {parts:[['vcab','front'],['rigid','front']],half:4.80,width:2.53,mass:11000,heavy:true,L:1.45,axles:[['front',0,'wheelF',.522],['front',5,'wheelR',.522]],track:1.05,lamp:[.92,.83,.73],rear:8.12},
 artic('sern','curtain',12.05),car('police',2.39,1.83,-1.44,1.42,.33,1600,{police:true}),car('hatch',2.13,1.79,-1.31,1.30,.316,1250),car('estate',2.39,1.83,-1.44,1.42,.33,1500),
 car('sedan',2.36,1.83,-1.43,1.40,.33,1450),car('mpv',2.27,1.84,-1.37,1.38,.325,1600),artic('varde','box',10.92),artic('elan','curtain',12.05),artic('varde','tanker',11.25)]
const half=KIND.map(k=>k.half),width=KIND.map(k=>k.width)
const PAINT=[0xc4c8c8,0x4b5661,0x20262d,0x7d1f1e,0xe6e5df,0x2c3036,0x83888a,0x2d4d6b,0x3f4a40,0x142e4c,0x1b1e22,0xa3abac,0x9c8d74,0x5b1a20,0xd9dad6,0x0f1114].map(c=>new T.Color(c)),CABS=[0xe8e8e4,0x9a2a22,0x1f4d78,0x2d3338,0xd3a02c,0x2f6248,0xc9cccb,0x7a2632].map(c=>new T.Color(c))
const v=new V(),scale=new V(1,1,1),e=new T.Euler(),q=new T.Quaternion(),rt=new M4(),tint=new T.Color(),NEAR=52,CAP=90
// Matrix, previous matrix, paint, lamps and damage of one vehicle: 44 numbers in a single buffer.
class Stream{
 constructor(root,geo,mat,cap,cast,tier){
  this.text=mat.transparent;
  const g=new T.BufferGeometry();for(const [n,a] of Object.entries(geo.attributes))g.setAttribute(n,a);g.setIndex(geo.index);g.boundingSphere=geo.boundingSphere
  const d=this.data=new T.InstancedInterleavedBuffer(new Float32Array(cap*44),44,1),at=(n,s,o)=>g.setAttribute(n,new T.InterleavedBufferAttribute(d,s,o));d.setUsage(T.DynamicDrawUsage);at('prevMatrix',16,16);at('iPaint',4,32);at('iLamp',4,36);at('iCrash',4,40)
  const o=this.mesh=new T.InstancedMesh(g,mat,1);o.instanceMatrix=new T.InterleavedBufferAttribute(d,16,0);o.count=0;o.castShadow=cast;o.receiveShadow=true;o.frustumCulled=false;this.cap=cap;this.tier=tier;this.n=0;this.first=0;root.add(o)
 }
 push(m,old,z0,p,l,c){if(this.n>=this.cap)return;const a=this.data.array,i=this.n++*44;a.set(m.elements,i);a[i+14]-=z0;a.set(old.elements,i+16);a[i+30]-=z0;a.set(p,i+32);a.set(l,i+36);a.set(c,i+40)}
 begin(){this.n=0}
 end(){const o=this.mesh;o.count=this.n;if(!this.n)return;const d=this.data;d.clearUpdateRanges();d.addUpdateRange(0,this.n*44);d.needsUpdate=true}
}
function lathe(rows,seg){
 // Rows of [height, radius, colour]; used for cones and lamps on the road.
 const p=[],n=[],t=[],x=[];for(let k=1;k<rows.length;k++){const [y0,r0]=rows[k-1],[y1,r1,c]=rows[k],l=Math.hypot(y1-y0,r0-r1)||1;for(let i=0;i<=seg;i++){const a=i/seg*2*pi,b=p.length/3;p.push(cos(a)*r0,y0,sin(a)*r0,cos(a)*r1,y1,sin(a)*r1);for(let q=0;q<2;q++)n.push(cos(a)*(y1-y0)/l,(r0-r1)/l,sin(a)*(y1-y0)/l);t.push(c,c);if(i){x.push(b-2,b-1,b+1,b-2,b+1,b)}}}
 const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setAttribute('normal',new T.Float32BufferAttribute(n,3));g.setIndex(x);tinted(g,{c:[1,1,1],r:.6,m:0,id:0,f:0});const a=g.attributes.tint.array;t.forEach((c,i)=>{tint.setHex(c);a[i*4]=Math.sqrt(tint.r)*255;a[i*4+1]=Math.sqrt(tint.g)*255;a[i*4+2]=Math.sqrt(tint.b)*255});g.computeBoundingSphere();return g
}
function triangle(){
 const list=[];for(let i=0;i<3;i++){const a=i/3*2*pi+pi/2,b=a+2*pi/3,A=new V(cos(a)*.50,sin(a)*.50+.36,0),B=new V(cos(b)*.50,sin(b)*.50+.36,0),h=new T.BoxGeometry(.075,A.distanceTo(B)+.06,.02);h.applyQuaternion(q.setFromUnitVectors(new V(0,1,0),B.clone().sub(A).normalize()));h.translate(...A.add(B).multiplyScalar(.5).toArray());list.push(h)}
 const p=[],n=[],x=[];let k=0;for(const h of list){p.push(...h.attributes.position.array);n.push(...h.attributes.normal.array);for(const i of h.index.array)x.push(i+k);k+=h.attributes.position.count}
 const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setAttribute('normal',new T.Float32BufferAttribute(n,3));g.setIndex(x);return tinted(g,{c:[.72,.025,.015],r:.3,m:0,id:3,f:0})
}
function points(root,capacity,wet){
 const g=new T.BufferGeometry(),a=new T.Float32BufferAttribute(new Float32Array(capacity*3),3),b=new T.Float32BufferAttribute(new Float32Array(capacity*4),4);a.setUsage(T.DynamicDrawUsage);b.setUsage(T.DynamicDrawUsage);g.setAttribute('position',a);g.setAttribute('luminance',b)
 const m=new T.ShaderMaterial({transparent:true,depthWrite:false,blending:wet?T.NormalBlending:T.AdditiveBlending,vertexShader:`attribute vec4 luminance;varying vec3 energy;void main(){vec4 mv=modelViewMatrix*vec4(position,1.);gl_Position=projectionMatrix*mv;gl_PointSize=clamp(600.*luminance.w*projectionMatrix[1][1]/max(.5,-mv.z),2.,196.);energy=luminance.xyz*(1.-smoothstep(80.,290.,-mv.z));}`,
  fragmentShader:`varying vec3 energy;void main(){float d=distance(gl_PointCoord,vec2(.5))*2.,a=1.-smoothstep(0.,1.,d);gl_FragColor=${wet?'vec4(vec3(energy.x)*vec3(.94,.97,1.),a*energy.y)':'vec4(energy,.54*a*a+.59*exp(-23.*d))'};}`})
 const o=new T.Points(g,m);root.add(o);o.frustumCulled=false;let n=0
 return {mesh:o,begin(){n=0},add(p,w,r,y,z){if(n>=capacity)return;a.setXYZ(n,p.x,p.y,p.z);b.setXYZW(n++,r,y,z,w)},end(){g.setDrawRange(0,n);o.visible=!!n;a.needsUpdate=b.needsUpdate=true}}
}
function ground(root,shadow){
 const g=new T.PlaneGeometry(1,1);g.rotateX(-pi/2)
 const m=new T.ShaderMaterial({transparent:true,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-2,blending:shadow?T.NormalBlending:T.AdditiveBlending,vertexShader:'varying vec2 tex;varying vec3 tint;void main(){tex=uv;tint=instanceColor;gl_Position=projectionMatrix*modelViewMatrix*instanceMatrix*vec4(position,1.);}',
  fragmentShader:`varying vec2 tex;varying vec3 tint;void main(){vec2 d=abs(tex-.5)*2.;float a=${shadow?'(1.-smoothstep(.44,1.,d.x))*(1.-smoothstep(.59,1.,d.y))':'(1.-smoothstep(.0,1.,d.x))*(1.-smoothstep(.0,1.,d.y))'};gl_FragColor=vec4(tint,a*${shadow?'.78':'.61'});}`})
 const o=new T.InstancedMesh(g,m,300);o.instanceMatrix.setUsage(T.DynamicDrawUsage);o.instanceColor=new T.InstancedBufferAttribute(new Float32Array(900),3).setUsage(T.DynamicDrawUsage);o.frustumCulled=false;o.renderOrder=shadow?1:2;root.add(o)
 return {mesh:o,begin(){o.count=0},push(matrix,x,z,w,d,r=0,g=0,b=0){if(o.count>=300)return;rt.makeScale(w,1,d).setPosition(x,.025,z).premultiply(matrix);o.setMatrixAt(o.count,rt);o.setColorAt(o.count++,tint.setRGB(r,g,b))},end(){o.visible=o.count>0;if(o.visible){o.instanceMatrix.needsUpdate=true;o.instanceColor.needsUpdate=true}}}
}
function laneX(s,dir,pass,api){let x=dir>0?route(s):api.lane(s);if(pass)x=mix(x,2.7,highway(s));return x*dir}
function speedFor(s,c){
 const u=wrap(s),town=band(u,18180,23720,130);let v=mix(c.v,c.v*.61,town);if(u>24020||u<20)v=mix(v,c.v*.686,band(u,24180,29800,150))
 v=mix(v,c.pass?c.v*1.48:c.v*1.13,highway(s));if(c.dir>0)v=mix(v,min(c.v*.72,16),band(s,14692,14850,294));return v
}
// The autobahn carries more vehicles than the country roads: spacing factor for each traffic setting.
const CROWD=[1,.72,.60,.52]
const DRAW=[0,1,2,9,0,3,1,10,2,9,1,5,4,0,1,11,3,9,12,2,10,1,13,5]
export function createTraffic(api){
 const root=new T.Group(),cars=[];root.name='Nordspur / Transit'
 const body=lacquer({fleet:true}),glassM=pane({fleet:true}),text=lettering({fleet:true}),streams=new Map(),all=[]
 const stream=(key,geo,mat,cap,cast,tier)=>{const s=new Stream(root,geo,mat,cap,cast,tier);streams.set(key,s);all.push(s);return s}
 for(const m of new Set(KIND.flatMap(k=>k.parts.map(p=>p[0])))){
  const cargo=['curtain','box','tanker','rigid'].includes(m),variant={varde:1,elan:2,box:1,tanker:2}[m]??0,G=(g,k)=>geometry([['traffic',m,g,{cargo,variant}]],k),cap=m==='police'?4:CAP
  stream(m+'N',G('near',['solid']),body,24,false,'near');const l=G('near',['decal']);if(l)stream(m+'T',l,text,24,false,'near');const w=G('glass',['glass']);if(w){stream(m+'G',w,glassM,24,false,'near').mesh.renderOrder=6}
  stream(m+'F',G('far',['solid']),body,cap,true,'far');const d=G('far',['decal']);if(d)stream(m+'D',d,text,cap,false,'far')
 }
 for(const w of ['alloy','wheelF','wheelR','wheelT']){const src=w==='alloy'?'alloy':'wheels';stream(w+'N',geometry([['traffic',src,w+'N']],['solid']),body,96,false,'near');stream(w+'F',geometry([['traffic',src,w+'F']],['solid']),body,360,true,'far')}
 const cone=stream('cone',lathe([[0,.20,0],[0,.20,0x1b1d1e],[.035,.195,0x1b1d1e],[.04,.145,0xd8420e],[.30,.095,0xd8420e],[.30,.097,0xe9e7df],[.42,.075,0xe9e7df],[.42,.073,0xd8420e],[.52,.055,0xd8420e],[.52,.057,0xe9e7df],[.62,.040,0xe9e7df],[.62,.038,0xd8420e],[.72,.022,0xd8420e],[.725,.001,0xd8420e]],18),body,46,true,'both')
 const sign=stream('sign',triangle(),body,2,true,'both'),bits=stream('bits',tinted(new T.TetrahedronGeometry(.10,0),{c:[.6,.6,.6],r:.5,m:0,id:0,f:1}),body,40,true,'both')
 const halo=points(root,310,false),spray=points(root,880,true),shade=ground(root,true),streak=ground(root,false),fx=[halo,spray,shade,streak]
 let seed=rand(810),last=-10000,density=-1,step=72,serial=0
 function spawn(s,d,dir){
  const idx=serial++,type=DRAW[seed()*DRAW.length|0],k=KIND[type],pass=!k.heavy&&type!==3&&idx%3!==0,c={d,dir,type,pass,v:(k.heavy?19.1:20.8)+seed()*3.408,angle:seed()*pi,id:idx,dirt:.35+seed()*.75,crush:null}
  c.paint=(k.heavy?CABS:PAINT)[seed()*(k.heavy?CABS:PAINT).length|0];if(type===3&&seed()<.66)c.paint=PAINT[4]
  c.x=laneX(s+d,dir,pass,api);c.speed=speedFor(s+d,c);cars.push(c)
 }
 function reset(state){
  cars.length=0;density=state.density??2;last=state.s;serial=0;if(!density)return
  seed=rand(1918+floor(wrap(state.s)*.01));step=[0,123,72,44][density]||72
  for(const dir of sides)for(const a of sides){let gap=(a<0?43:53)+seed()*22;for(let x=gap;x<594;x+=step*(.825+seed()*.32)*mix(1,CROWD[density]??.62,highway(state.s)))spawn(state.s,x*a,dir)}
  for(const c of cars)if(c.dir===1&&c.d<0&&(abs(c.x-state.x)<2.57||state.s>14410&&state.s<14865||state.s>17750&&state.s<18175))c.speed=min(c.speed,Math.sqrt(max(0,state.speed)**2+11*max(0,-c.d-24-half[c.type])))
  // A clear foreground followed by a regional delivery vehicle.
  const lead=cars.find(c=>c.d>0&&c.dir>0);if(lead){lead.type=highway(last)>.5?5:4;lead.pass=false;lead.paint=CABS[lead.type===5?6:0];lead.x=route(last+lead.d)}
 }
 function advance(state,dt){
  const s=state.s;let shift=s-last;if(abs(shift)>15000)shift-=Math.sign(shift)*30000
  if(abs(shift)>60||density!==(state.density??2)){reset(state);shift=0}
  last=s;if(!density)return
  for(const c of cars){c.d-=shift;c.stop=false;if(c.hit)continue;c.x=laneX(s+c.d,c.dir,c.pass,api);c.target=speedFor(s+c.d,c)}
  const change=(s>14410&&s<14865)||(s>17750&&s<18175)
  for(const c of cars){
   if(c.hit)continue;const merge=laneX(s+c.d+147*c.dir,c.dir,c.pass,api)
   for(const o of cars){
    if(c===o||c.dir!==o.dir&&!o.hit)continue;const dd=(o.d-c.d)*c.dir;if(dd<.001||dd>112)continue
    const dx=abs(o.x-c.x);if(dx>2.42&&abs(merge-laneX(s+c.d+147*c.dir,c.dir,o.pass,api))>2.42)continue
    const gap=dd-half[c.type]-half[o.type];c.target=min(c.target,max(0,o.speed+(gap-5-c.speed*.97)*.48))
   }
   if(c.dir>0&&c.d<0&&(abs(c.x-state.x)<2.57||change)){const gap=-c.d-16-half[c.type];c.target=min(c.target,max(0,state.speed+(gap-5-c.speed*.822)*.68))}
  }
  for(let i=cars.length-1;i>=0;i--){
   const c=cars[i]
   if(c.hit){
    // A struck vehicle slides, spins, tilts and comes to rest against the edge of the road.
    const h=c.hit,moving=abs(h.vs)+abs(h.vx)>.4;h.t+=dt;h.vs-=Math.sign(h.vs)*min(abs(h.vs),dt*(5.2-1.6*(state.wet||0)));h.vx*=Math.exp(-dt*(moving?1.5:8));h.w*=Math.exp(-dt*(moving?1.1:9))
    c.d+=h.vs*dt;c.x+=h.vx*dt;h.yaw+=h.w*dt;h.roll=(h.roll||0)+((clamp(-h.vx*.035-h.w*h.vs*.0035,-.16,.16))-(h.roll||0))*(1-Math.exp(-dt*7));c.speed=0
    const lim=api.edge(s+c.d)-width[c.type]*.5+.1;if(abs(c.x)>lim){c.x=Math.sign(c.x)*lim;h.vx*=-.18;h.w*=.6}
    if(abs(c.d)>655)cars.splice(i,1);continue
   }
   c.stop=c.target<c.speed-1.2;c.speed+=clamp(c.target-c.speed,-dt*9.5,dt*1.94);c.d+=c.dir*dt*c.speed*cos(api.yaw(s+c.d));c.angle=(c.angle-dt*c.speed/KIND[c.type].axles[0][3])%(pi*2);if(abs(c.d)>655)cars.splice(i,1)
  }
  for(const dir of sides)for(const a of sides){let d=0;for(const c of cars)if(dir===c.dir)d=max(c.d*a,d);if(d<553)spawn(s,a*(d+step*(.867+seed()*.26)*mix(1,CROWD[density]??.62,highway(s+a*d))),dir)}
 }
 function obstacle(state){
  if(state.test)return null;let gap=Infinity,speed=0;const merging=(state.s>14530&&state.s<14855)||(state.s>17940&&state.s<18185)
  for(const c of cars)if((c.dir===1||c.hit)&&c.d>0&&(abs(state.x-c.x)<1.17+.5*width[c.type]||merging)){const h=c.d-1.6-half[c.type];if(h<gap){gap=h;speed=c.speed}}
  if(state.s>14585&&state.s<14824&&state.x>4.31){const h=max(0,14768-state.s);if(h<gap){gap=h;speed=0}}
  return Number.isFinite(gap)?{gap,speed}:null
 }
 const world=new M4(),trailM=new M4(),wm=new M4(),wp=new M4();let now=0,wet=0,night=0,z0=0
 function locate(o,s,x,yaw=0,dir=1,h=0,roll=0){o.makeRotationFromEuler(e.set(pitch(s)*dir,api.yaw(s)+yaw+(dir<0?pi:0),roll,'YXZ')).setPosition(api.pos(s,x,h));return o}
 // Origin at p, heading from q to p.
 function chord(o,p,q){const d=v.subVectors(p,q).normalize();return o.makeRotationFromEuler(e.set(Math.asin(clamp(d.y,-1,1)),Math.atan2(-d.x,-d.z),0,'YXZ')).setPosition(p)}
 const P4=[0,0,0,0],L4=[0,0,0,0],C4=[0,0,0,0],still=new M4()
 function vehicle(c,s,x,yaw,dir,d){
  const k=KIND[c.type],w=k.width,L=k.half,police=k.police,near=d<NEAR;let front=world,tail=null
  if(k.artic&&!c.hit&&!c.still){
   // The tractor rides its own chord, the trailer hangs between the fifth wheel and its bogie.
   const at=z=>{const u=s-z*dir;return api.pos(u,laneX(u,dir,c.pass,api)+x-laneX(s,dir,c.pass,api))},A=at(-7.10),B=at(-3.30);chord(world,A,B);const K=A.clone().lerp(B,3.65/3.8);tail=chord(trailM,K,at(4.85))
  }else{locate(world,s,x,yaw,dir,0,c.hit?.roll||0);if(k.parts[0][1]!=='car'){rt.makeTranslation(0,0,k.artic?-7.10:-3.35);world.multiply(rt);if(k.artic){tail=trailM.copy(world).multiply(rt.makeTranslation(0,0,3.65))}}}
  const old=c.old??=[new M4().copy(world),new M4().copy(tail??world)],jump=abs(old[0].elements[14]-world.elements[14])>60;if(jump){old[0].copy(world);old[1].copy(tail??world)}
  const lit=c.still?0:max(night,tunnel(s),wet*.39),blink=sin(now*8.4)>=0,flash=police?[+(sin(now*23)>.03),+(sin(now*23+pi)>.03)]:c.hit?[+blink,+blink]:[0,0],stop=c.stop||c.hit&&c.hit.t<4?1:0
  P4[0]=c.paint.r;P4[1]=c.paint.g;P4[2]=c.paint.b;P4[3]=c.dirt;L4[0]=min(1,lit*1.3);L4[1]=stop;L4[2]=flash[0]*(police?3:1);L4[3]=flash[1]*(police?3:1);C4[0]=c.crush?.[0]??0;C4[1]=c.crush?.[1]??0;C4[2]=c.crush?.[2]??0
  for(const [m,frame] of k.parts){const t=frame==='trailer',M=t?tail:world,O=old[+t];C4[3]=frame==='car'?k.L:frame==='trailer'?99:1.45
   for(const n of near?['N','T','G']:[])streams.get(m+n)?.push(M,O,z0,P4,L4,C4);streams.get(m+'F').push(M,O,z0,P4,L4,C4);if(!near)streams.get(m+'D')?.push(M,O,z0,P4,L4,C4)
  }
  C4[0]=C4[1]=0;const spin=c.spin??c.angle
  for(const [frame,z,wh,R] of k.axles){const M=frame==='trailer'?tail:world,O=old[+(frame==='trailer')],f=wh==='alloy'?R/.32:1
   for(const a of sides){wm.makeRotationY(a<0?pi:0).multiply(rt.makeRotationX(a*c.angle)).scale(scale.setScalar(f)).setPosition(a*k.track,R,z);wp.makeRotationY(a<0?pi:0).multiply(rt.makeRotationX(a*spin)).scale(scale.setScalar(f)).setPosition(a*k.track,R,z);wm.premultiply(M);wp.premultiply(O)
    if(near)streams.get(wh+'N').push(wm,wp,z0,P4,L4,C4);streams.get(wh+'F').push(wm,wp,z0,P4,L4,C4)}}
  c.spin=c.angle;old[0].copy(world);if(tail)old[1].copy(tail)
  // Soft contact shade, lamp glow, light on wet asphalt, tyre mist.
  world.elements[14]-=z0;if(tail)trailM.elements[14]-=z0;const nose=k.parts[0][1]==='car'?-L:-1.5,rear=k.parts[0][1]==='car'?L:k.rear,R=tail??world
  if(tail){shade.push(world,0,2.0,w*1.5,6.4);shade.push(tail,0,rear*.45,w*1.5,rear+3)}else shade.push(world,0,(nose+rear)/2,w*1.54,(rear-nose)*1.17)
  if(d<268&&!c.still)for(const a of sides){
   const u=a*k.lamp[0],b=.20+lit*.84;halo.add(v.set(u,k.lamp[1],nose-.10).applyMatrix4(world),.42+lit*1.42,b,.905*b,.74*b);halo.add(v.set(a*(k.heavy?.92:w*.40),k.lamp[2],rear+.08).applyMatrix4(R),.30+lit*.80+stop*.35,.60*b+stop*.7,.06*b+stop*.03,.02*b)
   if(lit>.02){const p=lit*(.48+.38*wet);streak.push(world,u,nose-3.41,2.87,8.52,p,p*.815,p*.601)}
   if(wet>.05)streak.push(R,a*w*.36,rear+1.43,1.01,4.153,(.564*lit+.5*stop)*wet,.041*wet,.011*wet)
   if(police&&flash[a>0?0:1]){halo.add(v.set(a*.42,1.60,.18).applyMatrix4(world),2.65,.029,.842,2.78);streak.push(world,a*1.42,.09,5.05,9.43,.013,.147,.698)}
   if(wet>.04&&c.speed>3&&d<135){const n=d<42?14:7,t=now*1.54+c.id*.53;for(let i=0;i<n;i++){const h=(t+i*.61803399)%1,sp=h*(.85+.334*sin(i*31.21+c.id));v.set(a*(w*.44+sp*.41),.137+h*(.735+.37*cos(i*27.52)),rear-1+sp*5.61).applyMatrix4(R);spray.add(v,.57+h*2.36,(.60-.40*night),(1-h*h)*.21*wet*min(c.speed/15,1),0)}}
  }
 }
 const scene=[[6,6.89,14773,-.206,1],[6,7.23,14822,-.124,-1],[7,6.61,14796,-.509,1,[.62,0,.6]],[8,7.48,14799.7,.152,1,[0,.55,-.5]]].map(([type,x,s,yaw,dir,crush],i)=>({c:{type,paint:[PAINT[4],PAINT[4],PAINT[1],PAINT[13]][i],dirt:.6,angle:0,speed:0,id:900+i,crush:crush??null},x,s,yaw,dir})),flat=[1,1,1,.5],off=[1,0,0,0],none=[0,0,0,9]
 function accident(s,close){
  if(abs(s-14800)>552)return;for(const q of scene)if(abs(q.s-s)<NEAR===close)vehicle(q.c,q.s,q.x,q.yaw,q.dir,abs(q.s-s));if(!close)return
  const put=(o,c=flat)=>{o.push(world,world,z0,c,off,none)}
  for(let k=0;k<=26;k++){const u=14726+k*4.28,x=4.49+3.843*(1-sm(14726,14761,u))+3.721*sm(14824,14838,u);locate(world,u,x);put(cone)}
  locate(world,14754,6.66);put(sign);const r=rand(5169);for(let k=0;k<34;k++){locate(world,14793+r()*9,5.027+r()*3.467,r()*pi,1,.03);world.scale(scale.set(.5+r(),.25+r()*.3,.6+r()*1.4));scale.set(1,1,1);put(bits,r()<.35?[.45,.46,.48,.5]:r()<.5?[.02,.02,.022,.5]:[.10,.105,.11,.5])}
 }
 // Lorries standing at the docks of the loaded sections.
 function docks(blocks,s,close){
  for(const b of blocks)if(b.n>=-2&&b.n<=3&&b.land.parked.length)for(const q of b.land.parked){
   let d=q.s-s;d-=30000*Math.round(d/30000);if(abs(d)>430||(abs(d)<NEAR)!==close)continue
   q.c??=(()=>{const type=q.kind==='artic'?[5,11,12,13,5,12][q.pick*6|0]:q.kind==='rigid'?4:3,k=KIND[type],p=k.heavy?CABS:PAINT;return {type,paint:p[(q.pick*97|0)%p.length],dirt:.4+.5*((q.pick*31)%1),angle:0,speed:0,id:2000+(q.pick*900|0),crush:null,still:true}})()
   vehicle(q.c,s+d,q.x+(q.kind==='artic'?8.6:q.kind==='rigid'?4.8:3.0),-pi/2+((q.pick*13)%1-.5)*.03,1,abs(d))
  }
 }
 function update(state,dt,blocks){
  if(state.test){root.visible=false;return}
  root.visible=true;advance(state,dt);now=state.time||0;wet=state.wet||0;night=state.night||0;z0=-floor(state.s/256)*256;root.position.z=z0;root.updateMatrixWorld()
  for(const o of all)o.begin();for(const o of fx)o.begin()
  // Far vehicles first: the picture then draws only the head of every light stream.
  for(const close of [false,true]){
   for(const c of cars){const d=abs(c.d),s=state.s+c.d;if(d>560||d<NEAR!==close)continue;if(!c.hit)c.x=laneX(s,c.dir,c.pass,api);const yaw=c.hit?c.hit.yaw:-Math.atan((laneX(s+2,c.dir,c.pass,api)-laneX(s-2,c.dir,c.pass,api))*.25);vehicle(c,s,c.x,yaw,c.dir,d)}
   accident(state.s,close);docks(blocks,state.s,close);if(!close)for(const o of all)o.mark=o.n}
  for(const o of all)o.end();for(const o of fx){o.end();o.live=o.mesh.visible}stage('main')
 }
 // Detailed bodies only in the picture itself; shadows, mirrors and wet asphalt use the light copies.
 function stage(mode){
  const main=mode==='main';for(const o of all){const n=o.tier==='far'&&main?o.mark:o.n;o.mesh.count=n;o.mesh.visible=n>0&&(main||o.tier!=='near'&&!o.text)}
  const flat=mode!=='shadow';for(const o of fx)o.mesh.visible=flat&&o.live
 }
 // Contact of the front bumper with any vehicle, in either direction; the flanks push cars aside.
 function collide(state){
  for(const c of cars){
   if(c.hit&&c.hit.t<.22||abs(c.d)>22)continue;const L=half[c.type],w=width[c.type],W=(2.5+w)/2-.1,dx=c.x-state.x;if(abs(dx)>=W)continue
   const near=c.d-L,far=c.d+L,vc=c.hit?c.hit.vs:c.dir*c.speed,rel=state.speed-vc
   if(near<1.42&&near>-1.6-abs(rel)*.05&&rel>.35)return {car:c,rel,dx,width:w,mass:KIND[c.type].mass}
   if(far>-12.8&&near<1.42){c.x=state.x+Math.sign(dx||1)*W;c.hit??={vs:vc*.7,vx:Math.sign(dx||1)*1.2,w:0,yaw:0,t:0}}
  }
  return null
 }
 // Nearest neighbours for the stereo mix, closest first.
 function heard(){const s=last;if(!density)return [];return cars.filter(c=>abs(c.d)<75).map(c=>({id:c.id,d:-c.d,x:c.x-(heard.x??0),speed:c.speed,rel:c.dir*c.speed-(heard.v??0),heavy:!!KIND[c.type].heavy})).sort((a,b)=>abs(a.d)-abs(b.d))}
 return {root,movers:()=>all.filter(o=>o.mesh.visible&&o.mesh.material!==glassM&&o.mesh.material!==text).map(o=>o.mesh),stage,update(state,dt,blocks=[]){heard.x=state.x;heard.v=state.speed;update(state,dt,[...blocks])},reset,obstacle,collide,heard}
}
