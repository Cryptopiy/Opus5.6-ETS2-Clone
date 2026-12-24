// People of the towns, the docks and the crash site. Bodies come from tools/forge/people.mjs; thirteen
// bones per person live in one small float texture, so a whole street costs two or three draws.
import * as T from 'three'
import {geometry} from './vehicles.js'
import {yaw,pos} from './path.js'
import {shared} from './road.js'
const {sin,cos,abs,min,max,floor,PI,hypot}=Math,TAU=2*PI,V=T.Vector3,M4=T.Matrix4,ROWS=64,NEAR=34
export const TYPES=['man','woman','worker','officer']
const J={man:{pelvis:[0,.955,.005],waist:[0,1.10,.005],neck:[0,1.485,.018],shoulder:[.182,1.425,.018],elbow:[.268,1.160,.032],hip:[.092,.915,.004],knee:[.104,.505,-.010],ankle:[.112,.088,.022],toe:[.128,.0,-.155],heel:[.112,.0,.060]},
 woman:{pelvis:[0,.905,.005],waist:[0,1.045,.003],neck:[0,1.395,.016],shoulder:[.160,1.340,.014],elbow:[.236,1.090,.026],hip:[.086,.868,.004],knee:[.094,.482,-.010],ankle:[.098,.086,.020],toe:[.110,.0,-.140],heel:[.098,.0,.056]}}
// Joint angles over one walking cycle from heel strike, degrees, every tenth of the cycle.
const HIP=[27,25,17,7,-3,-10,-6,9,22,28],KNEE=[5,17,16,9,6,14,38,60,46,16],ANKLE=[1,-5,4,8,10,5,-15,-6,1,2]
const wave=(t,a)=>{const x=(t%1+1)%1*10,i=floor(x),f=x-i,p=a[(i+9)%10],q=a[i%10],r=a[(i+1)%10],s=a[(i+2)%10];return (q+.5*f*(r-p+f*(2*p-5*q+4*r-s+f*(3*(q-r)+s-p))))*PI/180}
const COATS=[0x2c3540,0x4a3a2e,0x5b2326,0x33443a,0x6b6457,0x22262c,0x7a6a4c,0x3d4f66,0x8c8a84,0x1f3a4a],JEANS=[0x2b3546,0x1f242c,0x4d4a44,0x3a4658,0x232323,0x5c5346],HAIR=[0x2a1d13,0x15110d,0x5a3c20,0x8a6a3c,0x6d6a66,0x3a2415]
const hash=(a,b)=>{const s=sin(a*127.1+b*311.7)*43758.5453;return s-floor(s)}
export function createPeople(){
 const root=new T.Group(),data=new Float32Array(ROWS*39*4),tex=new T.DataTexture(data,39,ROWS,T.RGBAFormat,T.FloatType);root.name='Люди';tex.needsUpdate=true
 const u={boneT:{value:tex},wetK:shared.wet}
 const head=`attribute vec4 tint,data,iTop,iLegs,iHair;attribute vec3 open;uniform sampler2D boneT;varying vec4 vTone;varying float vR;varying vec3 vRest;flat varying float vWear;
 mat4 boneM(float b){int x=int(b+.5)*3,y=int(iHair.w+.5);vec4 p=texelFetch(boneT,ivec2(x,y),0),q=texelFetch(boneT,ivec2(x+1,y),0),r=texelFetch(boneT,ivec2(x+2,y),0);return mat4(p.x,q.x,r.x,0.,p.y,q.y,r.y,0.,p.z,q.z,r.z,0.,p.w,q.w,r.w,1.);}`
 const move='mat4 bm=boneM(open.x)*(1.-open.z)+boneM(open.y)*open.z;'
 const mat=new T.MeshStandardMaterial({roughness:.9,metalness:0,envMapIntensity:.8});mat.onBeforeCompile=s=>{Object.assign(s.uniforms,u)
  s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\n'+head).replace('#include <beginnormal_vertex>','#include <beginnormal_vertex>\n'+move+'objectNormal=normalize(mat3(bm)*objectNormal);')
  .replace('#include <begin_vertex>','#include <begin_vertex>\ntransformed=(bm*vec4(transformed,1.)).xyz;{int pt=int(data.w*255.+.5)>>3&15;vec3 c=tint.rgb*tint.rgb;if(pt==1)c*=iTop.rgb*1.25;else if(pt==2)c*=iLegs.rgb*1.515;else if(pt==4)c*=iHair.rgb*1.61;else if(pt==0)c*=mix(vec3(1.),vec3(.52,.42,.36),iTop.w);vTone=vec4(c,tint.a);vR=data.x;vRest=position;vWear=pt==1?iLegs.w:0.;}')
  s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nvarying vec4 vTone;varying float vR;varying vec3 vRest;flat varying float vWear;uniform float wetK;')
  .replace('#include <map_fragment>',`float weave=sin(vRest.x*2900.)*sin(vRest.y*2900.);vec3 tone=vTone.rgb;
  // Reflective tape of the working clothes is drawn, not baked: its edges stay sharp.
  if(vWear>.5){float y=vRest.y,ax=abs(vRest.x),e=fwidth(y)+fwidth(vRest.x)+.002;bool tor=ax<.21&&y>.895;float st=tor?max(max(1.-smoothstep(.025,.025+e,abs(y-1.05)),1.-smoothstep(.025,.025+e,abs(y-1.20))),step(1.2,y)*(1.-smoothstep(.023,.023+e,abs(ax-.105)))):1.-smoothstep(.019,.019+e,abs(length(vec2(ax-.268,y-1.16))-.085));tone=mix(vWear<1.5?vec3(.86,.30,.030):tor&&y>.90?vec3(.62,.72,.035):vec3(.020,.028,.060),vec3(.62,.63,.62),st)*(.90+.10*weave);}
  diffuseColor.rgb=tone*(1.-.22*wetK*step(.8,vR));`).replace('#include <roughnessmap_fragment>','float roughnessFactor=mix(vR,vR*.7,wetK);')
  .replace('#include <lights_fragment_end>','#include <lights_fragment_end>\nreflectedLight.indirectDiffuse*=vTone.a;reflectedLight.indirectSpecular*=vTone.a*.7;reflectedLight.directDiffuse*=mix(1.,vTone.a,.35);')};mat.customProgramCacheKey=()=>'people2'
 const deep=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking});deep.onBeforeCompile=s=>{Object.assign(s.uniforms,u);s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\n'+head.replace(/(flat )?varying [^;]+;/g,'')).replace('#include <begin_vertex>','#include <begin_vertex>\n'+move+'transformed=(bm*vec4(transformed,1.)).xyz;')};deep.customProgramCacheKey=()=>'peopled1'
 const PARTS=['skin','top','legs','shoes','hair'],meshes={}
 for(const t of TYPES)for(const far of [0,1]){
  const g=geometry(PARTS.map((n,i)=>['people','p_'+t,n+(far?'F':''),{part:i}]),['solid']);if(!g)continue;const o=new T.InstancedMesh(g,mat,ROWS),at=n=>{const a=new T.InstancedBufferAttribute(new Float32Array(ROWS*4),4);a.setUsage(T.DynamicDrawUsage);g.setAttribute(n,a);return a}
  const I=new M4();for(let i=0;i<ROWS;i++)o.setMatrixAt(i,I);o.userData.a=[at('iTop'),at('iLegs'),at('iHair')];o.count=0;o.castShadow=o.receiveShadow=true;o.customDepthMaterial=deep;o.frustumCulled=false;root.add(o);meshes[t+far]=o}
 const c=new T.Color(),pool=[...Array(13)].map(()=>new M4()),A=new M4(),B=new M4(),R=new M4(),E=new T.Euler(0,0,0,'YXZ'),foot=new V()
 const joint=(out,parent,p,rx,ry=0,rz=0)=>out.copy(parent).multiply(A.makeTranslation(p[0],p[1],p[2])).multiply(B.makeRotationFromEuler(E.set(rx,ry,rz))).multiply(A.makeTranslation(-p[0],-p[1],-p[2]))
 const side=(p,s)=>[p[0]*s,p[1],p[2]]
 // Walkers keep the foot on the ground by construction: the lowest sole sets the height of the hips.
 function pose(q,row,t,x,y,z,heading,z0){
  const j=J[q.type==='woman'?'woman':'man'],w=q.walk,ph=t*q.rate+q.phase,sway=w?sin(ph*TAU)*.022:sin(t*.41+q.phase*9)*.018,breath=sin(t*1.5+q.phase*7)*.008,M=pool,root0=R.identity()
  joint(M[0],root0,j.pelvis,0,w?-.09*sin(ph*TAU):.05*sin(t*.23+q.phase),w?.035*sin(ph*TAU+.6):sway*1.4);M[0].elements[12]+=sway
  joint(M[1],M[0],j.waist,w?-.05:-.01+breath,w?.16*sin(ph*TAU):.10*sin(t*.31+q.phase*5),w?-.03*sin(ph*TAU+.6):-sway*1.2)
  joint(M[2],M[1],j.neck,w?.04:.05+.05*sin(t*.37+q.phase*3),(w?-.10*sin(ph*TAU):.30*sin(t*.29+q.phase*4))+(q.turn||0),0)
  let low=9
  for(const [k,s] of [[0,-1],[1,1]]){
   const f=ph+(s<0?0:.5),a=3+k*2,l=7+k*3,sw=w?.36*cos((f+.5)*TAU):0,talk=!w&&q.talk?max(0,sin(t*1.9+q.phase*6+k*2))*max(0,sin(t*.53+q.phase*2)):0
   joint(M[a],M[1],side(j.shoulder,s),sw+.03+talk*.35+(q.hold===k+1?.35:0),0,s*(-.235+talk*.05+(w?0:.03)));joint(M[a+1],M[a],side(j.elbow,s),w?.34+.20*max(0,cos((f+.5)*TAU)):.22+talk*1.25+(q.hold===k+1?1.25:0),s*-.25,0)
   joint(M[l],M[0],side(j.hip,s),w?wave(f,HIP):.02+s*sway*.6,0,s*-.012);joint(M[l+1],M[l],side(j.knee,s),w?-wave(f,KNEE):-.05-max(0,-s*sway)*4,0,0);joint(M[l+2],M[l+1],side(j.ankle,s),w?wave(f,ANKLE):.03,s*-.14,0)
   for(const p of [j.toe,j.heel]){foot.set(p[0]*s,p[1],p[2]).applyMatrix4(M[l+2]);low=min(low,foot.y)}
  }
  const S=q.size,world=B.makeRotationFromEuler(E.set(0,heading,0));world.scale(foot.set(S,S,S));world.setPosition(x,y-low*S,z-z0);A.copy(world)
  for(let i=0;i<13;i++){const e=R.multiplyMatrices(A,M[i]).elements,o=(row*39+i*3)*4;data[o]=e[0];data[o+1]=e[4];data[o+2]=e[8];data[o+3]=e[12];data[o+4]=e[1];data[o+5]=e[5];data[o+6]=e[9];data[o+7]=e[13];data[o+8]=e[2];data[o+9]=e[6];data[o+10]=e[10];data[o+11]=e[14]}
 }
 function dress(q){
  if(q.size)return q;const h=n=>hash(q.seed,n);q.size=.95+.10*h(1);q.phase=h(2);q.rate=(q.type==='woman'?1.0:.93)*(.94+.12*h(3));q.dark=h(4)<.16?.5+.5*h(5):h(4)*.18
  const pick=(l,n)=>new T.Color(l[floor(h(n)*l.length)]),plain=q.type==='worker'||q.type==='officer';q.top=plain?new T.Color(.8,.8,.8):pick(COATS,6);q.legs=q.type==='officer'?new T.Color(.018,.024,.045):q.type==='worker'?new T.Color(.035,.05,.085):pick(JEANS,7);q.hair=plain?new T.Color(.62,.62,.62):pick(HAIR,8);return q
 }
 // place: {type,s,x,seed, walk: metres of the beat, face, talk, hold, y}
 return {root,update(blocks,state){
  const t=state.time||0,z0=-floor(state.s/256)*256;root.position.z=z0;for(const o of Object.values(meshes))o.count=0;let row=0
  for(const b of blocks){if(abs(b.n)>1&&b.n!==2)continue
   for(const q of b.land.people??[]){
    if(row>=ROWS)break;dress(q);let s=q.s,x=q.x,h=q.face??0;if(q.walk){const L=q.walk*2,v=1.32*q.rate*q.size,u=((t*v+q.phase*L)%L+L)%L,S=x=>{x=min(1,max(0,x/.9+.5));return x*x*(3-2*x)};s+=u<q.walk?u:L-u;h=yaw(s)+PI*(u<.45?1+S(u):u<L-.45?S(u-q.walk):1+S(u-L))}else h+=yaw(s)
    let d=s-state.s;d-=30000*Math.round(d/30000);if(abs(d)>118)continue;const p=pos(s,x,q.y??.14);p.z+=s-(state.s+d);pose(q,row,t,p.x,p.y,p.z,h,z0)
    const o=meshes[q.type+(hypot(d,x-(state.x||0))<NEAR?0:1)];if(!o)continue;const [a,l,g]=o.userData.a,i=o.count++;a.setXYZW(i,q.top.r,q.top.g,q.top.b,q.dark);l.setXYZW(i,q.legs.r,q.legs.g,q.legs.b,q.type==='worker'?1:q.type==='officer'?2:0);g.setXYZW(i,q.hair.r,q.hair.g,q.hair.b,row);row++
   }}
  for(const o of Object.values(meshes)){o.visible=o.count>0;if(o.visible)for(const a of o.userData.a){a.clearUpdateRanges();a.addUpdateRange(0,o.count*4);a.needsUpdate=true}}
  root.visible=row>0;if(row)tex.needsUpdate=true
 }}
}
