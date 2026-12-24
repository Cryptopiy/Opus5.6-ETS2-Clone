import * as T from 'three'
import {pic} from './flora.js'
import {pavementCode,yardCode,pavementUniforms} from './pavement.js'
import {pos,yaw,edge,SCREENS,PARAPETS,parapet,highway,village,region,tunnel,viaduct,bridge,settlement,ground,rand,sm,band,mix,clamp} from './path.js'
const V=T.Vector3,pi=Math.PI, {abs,cos,sin}=Math
const loaded={}
export function tex(name,ext='jpg'){
 if(loaded[name])return loaded[name]
 let t=new T.TextureLoader().load('assets/'+name+'.'+ext);t.colorSpace=T.SRGBColorSpace;t.wrapS=t.wrapT=T.RepeatWrapping;t.anisotropy=8;return loaded[name]=t
}
export function geometry(p,indices,uv,colors){
 let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setIndex(indices)
 if(uv)g.setAttribute('uv',new T.Float32BufferAttribute(uv,2))
 if(colors)g.setAttribute('color',new T.Float32BufferAttribute(colors,3))
 g.computeVertexNormals();return g
}
export function add(root,g,m,cast=true,receive=true){let o=new T.Mesh(g,m);root.add(o);o.castShadow=cast;o.receiveShadow=receive;return o}
export function patch(mat,key,uniforms,vs,fs){
 mat.onBeforeCompile=shader=>{
 Object.assign(shader.uniforms,uniforms)
 for(let [k,v] of Object.entries(vs))shader.vertexShader=shader.vertexShader.replace(k,v)
 for(let [k,v] of Object.entries(fs))shader.fragmentShader=shader.fragmentShader.replace(k,v)}
 mat.customProgramCacheKey=()=>key;return mat
}
const shared={
 wet:{value:0},nightVal:{value:0},clockTime:{value:0},snow:{value:0},reflection:{value:null},projectionR:{value:new T.Matrix4()},lampGlow:{value:0},rainAmt:{value:0},mirrorOn:{value:0}
}
export {shared}
const varying='varying vec2 coord; varying vec3 localP;'
const vShader={'#include <common>':'#include <common>\n'+varying,'#include <begin_vertex>':'#include <begin_vertex>\ncoord=uv; localP=(modelMatrix*vec4(position,1.)).xyz;'}
let screenG,screenM,castMat,yardMat,pavement,metal,glow,liner,gravel,deckMat,rail,bent
function setup(){
 if(pavement)return
 let uniforms={...shared,tar:{value:tex('asphalt')},...pavementUniforms()}
 pavement=patch(new T.MeshStandardMaterial({roughness:.86,side:T.DoubleSide}),'tarmac9',uniforms,vShader,pavementCode)
 yardMat=patch(new T.MeshStandardMaterial({roughness:.86}),'yard9',uniforms,vShader,yardCode)
 metal=new T.MeshStandardMaterial({roughness:.51,metalness:.43})
 // Cast concrete mapped in world space: board marks, rain streaks under every edge, darker when wet.
 const cast={...shared,conT:{value:pic('concrete')},conN:{value:pic('concrete_n',false)}},castV={'#include <common>':'#include <common>\nvarying vec3 wQ;','#include <begin_vertex>':`#include <begin_vertex>
 #ifdef USE_INSTANCING
 wQ=(modelMatrix*instanceMatrix*vec4(position,1.)).xyz;
 #else
 wQ=(modelMatrix*vec4(position,1.)).xyz;
 #endif`},castF={'#include <common>':'#include <common>\nvarying vec3 wQ;uniform sampler2D conT,conN;uniform float wet,snow;float hq(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}float vq(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hq(i),hq(i+vec2(1,0)),f.x),mix(hq(i+vec2(0,1)),hq(i+vec2(1,1)),f.x),f.y);}',
 '#include <roughnessmap_fragment>':'float roughnessFactor=mix(.88,.42,wet);',
 '#include <normal_fragment_maps>':`{vec3 wn=inverseTransformDirection(normal,viewMatrix),b=pow(abs(wn),vec3(6.));b/=b.x+b.y+b.z;vec3 q=wQ*.24;
 vec3 t=(texture2D(conT,q.zy).rgb*b.x+texture2D(conT,q.xz).rgb*b.y+texture2D(conT,q.xy).rgb*b.z)/vec3(.263,.232,.157);t=mix(vec3(dot(t,vec3(.33))),t,.3);
 float along=wQ.x+wQ.z,streak=vq(vec2(along*1.7,wQ.y*.11))*vq(vec2(along*5.3,wQ.y*.06));diffuseColor.rgb*=t*mix(1.,.52+.75*streak,1.-b.y)*(.86+.24*vq(wQ.xz*.13+wQ.y*.2));
 diffuseColor.rgb*=1.-.36*wet;diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.82,.86,.9),snow*smoothstep(.5,.8,wn.y));
 vec3 a=texture2D(conN,q.zy).rgb*2.-1.,c=texture2D(conN,q.xz).rgb*2.-1.,d=texture2D(conN,q.xy).rgb*2.-1.;normal=normalize(normal+(viewMatrix*vec4(vec3(0.,a.y,a.x)*b.x+vec3(c.x,0.,c.y)*b.y+vec3(d.x,d.y,0.)*b.z,0.)).xyz*.5);}`}
 deckMat=patch(new T.MeshStandardMaterial({roughness:.88}),'cast9',cast,castV,castF);deckMat.userData.skipReflection=true
 castMat=patch(new T.MeshStandardMaterial({roughness:.88}),'cast9',cast,castV,castF)
 let profile=new T.Shape()
 const fold=[[-.055,.16],[.025,.128],[.03,.095],[-.045,.012],[-.045,-.012],[.03,-.095],[.025,-.128],[-.055,-.16]]
 fold.forEach(([x,y],j)=>j?profile.lineTo(x,y):profile.moveTo(x,y))
 for(let [x,y] of fold.reverse())profile.lineTo(x+.011,y)
 profile.closePath()
 bent=new T.ExtrudeGeometry(profile,{depth:1,bevelEnabled:false});bent.translate(0,0,-.5)
 rail=patch(new T.MeshStandardMaterial({roughness:.46,metalness:.37}),'guardrail',{wear:{value:tex('rock')}},
 {'#include <common>':'#include <common>\nvarying vec2 vRail;','#include <begin_vertex>':'#include <begin_vertex>\nvRail=vec2(position.z*1.35,position.y*.7);'},
 {'#include <common>':'#include <common>\nvarying vec2 vRail;uniform sampler2D wear;','#include <map_fragment>':'float p=texture2D(wear,vRail).r; diffuseColor.rgb*=mix(vec3(.44,.26,.18),vec3(.74+.74*p),smoothstep(.049,.15,p));'})
 glow=new T.MeshBasicMaterial({color:0xffffff})
 liner=patch(new T.MeshStandardMaterial({side:T.DoubleSide,roughness:.89}),'tube',uniforms,vShader,{'#include <common>':'#include <common>\n'+varying+'uniform sampler2D tar;', '#include <map_fragment>':`
 float grout=step(.024,mod(coord.y,3.8))*step(.02,mod(coord.x,1.4));
 float light=.48+.31*cos(coord.y*.392699);
 vec3 tiles=mix(vec3(.12,.12,.124),vec3(.6,.56,.47),step(coord.x,3.6));
 tiles*=.64+2.7*texture2D(tar,coord*.18).r;
 if(coord.x<1.17)tiles*=.35;
 diffuseColor.rgb=tiles*mix(.48,1.,grout);
 totalEmissiveRadiance=diffuseColor.rgb*vec3(1.,.48,.21)*light;`})
 // Noise screen of the autobahn: battens over a dark absorber, four metres to a bay.
 {const p=[],n=[],u=[],x=[],c=[];const bar=(x0,x1,y0,y1,z0,z1,k)=>{const F=[[[x0,y0,z1],[x1,y0,z1],[x1,y1,z1],[x0,y1,z1],[0,0,1]],[[x1,y0,z0],[x0,y0,z0],[x0,y1,z0],[x1,y1,z0],[0,0,-1]],[[x0,y0,z0],[x0,y0,z1],[x0,y1,z1],[x0,y1,z0],[-1,0,0]],[[x1,y0,z1],[x1,y0,z0],[x1,y1,z0],[x1,y1,z1],[1,0,0]],[[x0,y1,z1],[x1,y1,z1],[x1,y1,z0],[x0,y1,z0],[0,1,0]]];for(const f of F){const b=p.length/3;for(let i=0;i<4;i++){p.push(...f[i]);n.push(...f[4]);u.push((f[i][0]+f[i][2])*.42+k*.37,f[i][1]*.42);c.push(k,k,k)}x.push(b,b+1,b+2,b,b+2,b+3)}}
  bar(-1.96,1.96,.28,3.72,-.07,.07,1);bar(-1.97,1.97,3.70,3.80,-.12,.12,.80);screenG=geometry(p,x,u,c);screenG.setAttribute('normal',new T.Float32BufferAttribute(n,3))
  // Boards and gaps are drawn in the shader and dissolve with distance, so the wall never ripples.
  screenM=patch(new T.MeshStandardMaterial({map:pic('planks'),vertexColors:true,roughness:.92}),'screen1',{},{'#include <common>':'#include <common>\nvarying vec3 vS;','#include <begin_vertex>':'#include <begin_vertex>\nvS=position;'},
  {'#include <common>':'#include <common>\nvarying vec3 vS;','#include <map_fragment>':`float bu=vS.x/.30,bw=fwidth(bu),bf=abs(fract(bu)-.5),far_=smoothstep(.22,.75,bw);vec3 grain=texture2D(map,vec2(vS.x*.42,vS.y*.42)).rgb;float id=floor(bu),tone_=.80+.34*fract(sin(id*37.7+floor(vFogRay.x+cameraPosition.x)*0.)*4375.5),gap=smoothstep(.418-bw,.430+bw*.6,bf);
  diffuseColor.rgb*=grain*mix(tone_*(1.-.66*gap),.86,far_)*mix(1.,.72,smoothstep(1.1,.2,vS.y));`})}
 gravel=patch(new T.MeshStandardMaterial({map:pic('gravel'),normalMap:pic('gravel_n',false),side:T.DoubleSide,color:0xcfc8ba,roughness:.95}),'gravel-s',shared,{},{'#include <common>':'#include <common>\nuniform float snow;','#include <lights_physical_fragment>':'diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.74,.78,.83),snow*.82*smoothstep(.3,.7,inverseTransformDirection(normal,viewMatrix).y));\n#include <lights_physical_fragment>'})
}
// Apron strips on both sides of the port road.
export function apron(root,start,list){
 setup();const p=[],uv=[],ix=[]
 for(const side of [-1,1]){
 const X=side>0?[0,1.2,4,8.5,13.75,20,28,36,44.4]:[0,1.2,4,9,16,26,40,60,85,119],n=X.length,z0=p.length/3
 for(let i=0;i<=25;i++){const s=start+i*8;for(let j=0;j<n;j++){const x=side*(j<4?edge(s)-.02+X[j]:X[j]);p.push(...pos(s,x,-.028).toArray());uv.push(x,s);if(i&&j){const k=z0+i*n+j;side>0?ix.push(k-n-1,k-n,k,k-n-1,k,k-1):ix.push(k-n,k-n-1,k,k,k-n-1,k-1)}}}
 }
 list.push(add(root,geometry(p,ix,uv),yardMat,false))
}
const boxG=new T.BoxGeometry(),boltG=new T.CylinderGeometry(.5,.5,1,6)
export function batching(root){
 const bins=new Map(),tmp=new T.Object3D()
 function put(mat,g,p,w,h,d,c,rot=0,rx=0,rz=0){
 let k=mat.uuid+g.uuid
 if(!bins.has(k))bins.set(k,{mat,g,items:[]})
 tmp.position.copy(p);tmp.rotation.set(rx,rot,rz,'YXZ');tmp.scale.set(w,h,d);tmp.updateMatrix()
 bins.get(k).items.push([tmp.matrix.clone(),new T.Color(c)])
 }
 function build(){
 for(let {mat,g,items} of bins.values()){
 let o=new T.InstancedMesh(g,mat,items.length);o.castShadow=mat!==glow;o.receiveShadow=true
 items.forEach(([m,c],i)=>{o.setMatrixAt(i,m);o.setColorAt(i,c)});root.add(o)
 }}
 return {put,build}
}
const boards={}
function board(root,s,x,h,w,label1,label2,color='#154886'){
 const key=[label1,label2,color,w].join()
 if(!boards[key]){
 let cv=document.createElement('canvas');let shrink=w<1?.15625:w<4?.375:1; cv.width=1024*shrink;cv.height=448*shrink
 let a=cv.getContext('2d');a.scale(shrink,shrink);a.fillStyle=color;a.fillRect(0,0,1024,448);a.strokeStyle='#e7e9e3';a.lineWidth=11;a.strokeRect(13,13,998,422);a.textAlign='center';a.fillStyle='#fffcf6'
 a.font='bold 92px Segoe UI';a.fillText(label1,521,138,924);a.font='600 82px Segoe UI';a.fillText(label2,515,247,907)
 for(let i of [244,780]){a.beginPath();a.moveTo(i,288);a.lineTo(i,394);a.moveTo(i-37,358);a.lineTo(i,395);a.lineTo(i+37,358);a.stroke()}
 let t=new T.CanvasTexture(cv);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8
 boards[key]=new T.MeshStandardMaterial({map:t,emissiveMap:t,emissive:0x757675,roughness:.48})
 }
 let o=add(root,new T.PlaneGeometry(w,w*.4375),boards[key]);o.position.copy(pos(s,x,h));o.rotation.y=yaw(s)
}
export function road(root,start,roads){
 setup()
 const end=start+200,r=rand(start+2),m=region(start),{put,build}=batching(root)
 const box=(s,x,y,w,h,d,c,mat=metal,rz=0)=>put(mat,boxG,pos(s,x,y),w,h,d,c,yaw(s),0,rz)
 function line(a,b,w,h,c,mat=metal,g=boxG){
 let d=b.clone().sub(a);put(mat,g,a.clone().lerp(b,.5),w,h,d.length()+.017,c,Math.atan2(d.x,d.z),-Math.asin(d.y/d.length()))
 }
 // Strips of one material given a common bag leave as a single mesh.
 function strip(profile,mat,step=4,first=start,last=end,cast=false,bag=null){
 const {p,uv,idx}=bag??{p:[],uv:[],idx:[]},n=profile.length,z0=p.length/3
 for(let s=first,i=0;s<=last;s+=step,i++){
 for(let j=0;j<n;j++){
 let [x,h,u]=profile[j](s);p.push(...pos(s,x,h).toArray());uv.push(mat===gravel?u*1.7:u??x,mat===gravel?s/1.6:s)
 if(i&&j){let k=z0+i*n+j;idx.push(k-n-1,k-n,k,k-n-1,k,k-1)}
 }}
 if(bag)return
 let obj=add(root,geometry(p,idx,uv),mat,cast)
 if(mat===pavement)roads.push(obj)
 }
 strip([s=>[-edge(s),0],s=>[0,0],s=>[edge(s),0]],pavement,2)
  // Gravel runs up to the abutments; decks carry concrete kerbs instead.
 const spans=[];if(start<24000){let a=null;for(let s=start;s<=end;s+=2){const on=!(bridge(s)>.01||viaduct(s)>.01);if(on&&a===null)a=s;if((!on||s===end)&&a!==null){if(s-a>=4)spans.push([a,on?s:s-2]);a=null}}}
 const shoulder={p:[],uv:[],idx:[]};for(const [from,to] of spans)for(let sign of [-1,1])strip([s=>[(edge(s)-.07-.06*Math.sin(s*1.9))*sign,.006,0],s=>[(edge(s)+.5+.12*Math.sin(s*.71+sign))*sign,-.028,.42],s=>[(edge(s)+1.25+.22*Math.sin(s*.43+sign*2))*sign,-.085,.95]],gravel,2,from,to,false,shoulder)
 if(shoulder.p.length)add(root,geometry(shoulder.p,shoulder.idx,shoulder.uv),gravel,false)
 // Cast parapets with a stepped foot take over from the rail on two alpine bends.
 for(const [a,b] of PARAPETS)if(a<end&&b>start)for(const sd of [-1,1]){
 const P=[[.06,-.12],[.06,.075],[.10,.085],[.205,.27],[.265,.80],[.285,.825],[.445,.825],[.465,.80],[.525,.27],[.63,.085],[.67,.075],[.67,-.25]],dip=s=>1-Math.min(1,Math.min(s-a,b-s)/9),prof=P.map(([x,y])=>s=>[sd*(edge(s)+x+.10),y>0?y*(1-.72*dip(s)**2):y,0]);strip(sd>0?prof:prof.reverse(),castMat,2,Math.max(start,a),Math.min(end,b),true)
 for(let s=Math.max(start,a+12);s<Math.min(end,b-10);s+=24)box(s,sd*(edge(s)+.300),.62,.012,.11,.085,sd>0?0xff8222:0xfffce9,glow)
 }
 for(const [a,b,sd] of SCREENS)for(let s=Math.max(start,a);s<Math.min(end,b);s+=4){
 const x=sd*(edge(s+2)+3.35),g=ground(s+2,x),q=pos(s+2,x,g-.05),d=pos(s+4,x).sub(pos(s,x));put(screenM,screenG,q,1,1,1,[0xb49a7c,0xa68d70,0xbca284][(s/4)%3|0],Math.atan2(d.x,d.z)+pi/2)
 const c=pos(s,x,ground(s,x)+1.78);put(metal,boxG,c,.17,4.05,.20,0x7f878b,yaw(s));put(castMat,boxG,pos(s+2,x,g+.10),3.9,.46,.16,0xa8a498,Math.atan2(d.x,d.z)+pi/2)
 }
 for(let s=start;s<end;s+=4){
 let w=edge(s),tube=tunnel(s),deck=bridge(s)>.01||viaduct(s)>.01
 if(deck){
 line(pos(s,0,-.55),pos(s+4,0,-.55),w*2+1.4,1.01,0x928e84,deckMat)
 for(const sd of [-1,1])line(pos(s,sd*(w+.42),.02),pos(s+4,sd*(edge(s+4)+.42),.02),.5,.36,0xb4afa5,castMat)
 if(s%40===0){box(s,0,-15.2,5.4,27,1.9,0xa69f94,deckMat);box(s,0,-1.62,w*2-.6,1.25,2.5,0xaaa398,deckMat)}
 }
 for(let sign of [-1,1,...(highway(s)>.95?[0]:[])]){
 let guard=sign===0||deck||m===1||m===2||(m===0&&(s%760<528||tube>.1));if(sign&&parapet(s)>.5)guard=false
 let x=sign*(w+.24),x2=sign*(edge(s+4)+.24)
 if(guard){
 let ra=pos(s,x,.634),rb=pos(s+4,x2,.634)
 if(sign===-1)line(rb,ra,1,1,0x9ca6ad,rail,bent)
 else line(ra,rb,1,1,0x9ca6ad,rail,bent)
 box(s,x+sign*.09,.36,.13,.81,.115,r()<.1?0x816958:0x8c9395)
 box(s,x+sign*.09,.73,.147,.05,.18,0x626260)
 put(metal,boltG,pos(s,x-sign*.07,.63),.052,.087,.052,0x696662,yaw(s),0,1.57)
 if(s%16===0)box(s,x,.805,.115,.067,.067,sign===1?0xff8222:0xfffce9,glow)
 }else if(m<4&&!settlement(s)&&s%40===0&&!(parapet(s)>.5)){
 box(s,x,.51,.12,1.04,.112,0xedece3);box(s,x,.81,.125,.24,.118,0x13181a);box(s,x,.81,.05,.13,.123,0xffefd0,glow)
 }
 if(tube>.99&&sign!==0&&s%16===0)box(s,sign*2.5,6.32,.19,.09,2.1,0xffce84,glow)
 }
 if((m===4||m===2||deck)&&s%40===0){
 let side=s%80?1:-1,xx=(w+.69)*side
 box(s,xx,4.22,.13,8.52,.13,0x959b9e);box(s,xx-side*.95,8.45,2.06,.095,.1,0x969da0)
 box(s,xx-side*2.04,8.39,.95,.1,.38,0x707781);box(s,xx-side*2.04,8.33,.81,.052,.32,0xffecbc,glow)
 }
 }
 if(m<4&&!settlement(start+42)&&!tunnel(start+42)){
 const s=start+42,x=edge(s)+.74
 box(s,x,.49,.078,.96,.08,0x7d8178)
 box(s,x,1.02,.52,.33,.06,0x366e7b)
 board(root,s-.037,x,1.02,.64,Math.floor(s/100)/10+' km',m===2?'A 42':'E 16','#226755')
 }
 for(let [a,b] of [[2060,2420],[9280,9660]]){
 if(a>=end||b<=start)continue
 let prof=[()=>[-5,-.4,0]]
 for(let j=0;j<=32;j++){let t=pi*j/32;prof.push(()=>[-5*cos(t),2.7+4.3*sin(t),2.7+4.3*sin(t)])}
 prof.push(()=>[5,-.4,0]);strip(prof,liner,2,Math.max(a,start),Math.min(end,b),true)
 for(let s of [a,b])if(s>=start&&s<end){
 for(let j=0;j<20;j++){let angle=(j+.5)*pi/20;box(s,-5.7*cos(angle),2.7+5*sin(angle),1.53,.99,.9,0xa9a69e,castMat,-angle)}
 for(let side of [-1,1])box(s,side*6,1.35,2.02,2.9,1,0x9b9890,castMat)
 }
 }
 if(m===2&&start%800===0||start===13000||start===0||start===2800||start===4400||start===24800||start===25000){
 let s=start+104,w=edge(s)
 for(let sign of [-1,1])box(s,sign*(w+.89),3.7,.32,7.44,.32,0x908f87)
 for(let h of [6.82,7.49])box(s,0,h,2*w+2,.16,.32,0xb4b3ad)
 for(let j=-Math.floor(w);j<=w;j++)box(s,j,7.16,.057,.96,.08,0xa8a79d,metal,.88*(j%2?1:-1))
 let data=[['Hochwald','E 16'],[],[s<15000?'Lindenau':'Mühlen','A 42'],[],['Terminal','Westkai']][m]
 board(root,s-.34,w*.47,6.85,m===2?6.6:5,...data)
 }else if(start%400===200&&!settlement(start)&&tunnel(start+84)<.1){
 let s=start+84,x=edge(s)+2.05
 box(s,x,1.46,.1,2.96,.1,0x918e85)
 board(root,s-.09,x,2.56,2.62,['E 16','Viknes','A 42','Mühlen','Kai  4'][m],Math.round(s/100)/10+' km',m===1?'#195747':'#21588c')
 }
 build()
}
