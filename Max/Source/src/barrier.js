// The anvil of the proving ground: five cast buttress blocks with worn hazard paint. A hit leaves
// scuffs, chipped concrete and a cloud of dust on the spot the bumper actually struck.
import * as T from 'three'
import {pic} from './flora.js'
import {shared} from './road.js'
import {pos,yaw,height,wrap} from './path.js'
import {wallPose,body} from './crash.js'
const {sin,cos,abs,min,max,exp,PI}=Math,V=T.Vector3
const W=1.94,H=2.58
function cast(){
 // Section across the wall, z against height, with its own chamfers; the ends are bevelled.
 const c=.035,s=new T.Shape([[0,c],[0,H-c],[-c,H],[-.72+c,H],[-.72,H-c],[-.78,1.9],[-1.55,.34],[-1.62,.30],[-1.62,c],[-1.62+c,0],[-c,0]].map(([z,y])=>new T.Vector2(-z,y)))
 const g=new T.ExtrudeGeometry(s,{depth:W-.02-2*c,bevelEnabled:true,bevelThickness:c,bevelSize:0,bevelSegments:1});g.translate(0,0,-(W-.02-2*c)/2);g.rotateY(PI/2);return g
}
function steel(){
 const list=[];for(const x of [-.52,.52]){const g=new T.TorusGeometry(.075,.013,8,14,PI);g.translate(x,H-.01,-.36);list.push(g);for(const y of [.02]){const b=new T.BoxGeometry(.22,.022,.24);b.translate(x,y,-1.74);list.push(b);const q=new T.BoxGeometry(.22,.20,.022);q.translate(x,.11,-1.635);list.push(q);for(const a of [-.06,.06]){const n=new T.CylinderGeometry(.019,.019,.05,6);n.translate(x+a,.05,-1.76);list.push(n)}}}
 const P=[],N=[],I=[];let n=0;for(const h of list){P.push(...h.attributes.position.array);N.push(...h.attributes.normal.array);for(const i of h.index.array)I.push(i+n);n+=h.attributes.position.count}
 const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('normal',new T.Float32BufferAttribute(N,3));g.setIndex(I);return g
}
export function createBarrier(){
 const root=new T.Group(),u={...shared,conT:{value:pic('concrete')},conN:{value:pic('concrete_n',false)},hit:{value:new T.Vector4()},smear:{value:new T.Color()}}
 const m=new T.MeshStandardMaterial({roughness:.9});m.customProgramCacheKey=()=>'anvil3'
 m.onBeforeCompile=s=>{Object.assign(s.uniforms,u)
  s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\nvarying vec3 pL,nL;flat varying float unit;').replace('#include <begin_vertex>','#include <begin_vertex>\npL=(instanceMatrix*vec4(position,1.)).xyz;nL=normal;unit=float(gl_InstanceID);')
  s.fragmentShader=s.fragmentShader.replace('#include <common>',`#include <common>
varying vec3 pL,nL;flat varying float unit;uniform mat3 normalMatrix;uniform sampler2D conT,conN;uniform float wet,snow;uniform vec4 hit;uniform vec3 smear;
float hq(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float vq(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hq(i),hq(i+vec2(1,0)),f.x),mix(hq(i+vec2(0,1)),hq(i+vec2(1,1)),f.x),f.y);}
float worn,chip;`)
  .replace('#include <map_fragment>',`
 vec3 an=abs(nL);bool front=an.z>.8;vec2 q=an.x>.7?pL.zy:an.y>.7?pL.xz:pL.xy;q+=unit*vec2(1.7,.6);
 vec3 t=texture2D(conT,q*.33).rgb/vec3(.263,.232,.157);t=mix(vec3(dot(t,vec3(.33))),t,.35);
 float wide=vq(q*.9+unit*9.),fine=vq(q*7.),grit=vq(q*41.),run=vq(vec2(q.x*6.,pL.y*.35))*vq(vec2(q.x*17.,pL.y*.2));
 vec3 base=vec3(.335,.325,.300)*t*(.80+.26*wide)*(.90+.16*hq(vec2(unit,3.)));
 if(an.y<.7){base*=mix(1.,.50+.85*run,.75);base*=mix(.62,1.,smoothstep(.0,.55,pL.y+.25*fine));
  // Form boards leave a faint ridge every 0.86 m, ties leave plugged holes with a rusty run below.
  float ridge=abs(fract(pL.y/.86+.5)-.5)*.86;base*=1.-.22*(1.-smoothstep(.003,.010,ridge));
  vec2 tie=vec2(abs(mod(pL.x+.97,1.94)-.97)-.56,mod(pL.y,.86)-.43);float td=length(tie);base*=mix(.25,1.,smoothstep(.016,.024,td));base=mix(base,base*vec3(1.05,.72,.48),(1.-smoothstep(.0,.022,abs(tie.x)))*smoothstep(-.42,-.02,tie.y)*step(tie.y,0.)*.6*fine);}
 worn=1.;
 if(front){
  float y1=pL.y-.505,y2=pL.y-2.105,yb=abs(y1)<abs(y2)?y1:y2,edge=.225-abs(yb),px=fwidth(pL.x)+.0015;
  if(edge>-.01){float band=smoothstep(-px,px,edge-.006*fine),st=abs(fract((pL.x+yb*.62)/.62)-.5)*.62-.155;
   worn=smoothstep(.50,.60,fine*.42+grit*.22+wide*.44+.10*smoothstep(.06,.0,edge));
   vec3 paint=mix(vec3(.60,.335,.020),vec3(.018,.018,.019),smoothstep(-px,px,st))*(.72+.4*fine)*(.86+.2*wide);
   base=mix(base,paint*mix(1.,.55+.6*run,.4),band*(1.-worn)*.96);worn=mix(1.,worn,band);}
 }
 // Where the bumper landed: rubber and paint dragged over the face, concrete broken out in the middle.
 chip=0.;
 if(hit.y>.01&&front){vec2 d=vec2((pL.x-hit.x)/1.28,(pL.y-1.15)/1.05);float in_=1.-smoothstep(.72,1.06,max(abs(d.x),abs(d.y))+.22*(fine-.5));
  float drag=vq(vec2(q.x*2.2,pL.y*23.))*vq(vec2(q.x*.9,pL.y*61.));base=mix(base,mix(vec3(.030),smear*.55,step(.55,vq(q*3.3))),in_*smoothstep(.16,.42,drag)*hit.y*.85);
  chip=in_*smoothstep(.60-.20*hit.y,.72-.20*hit.y,vq(q*2.6+4.)*.62+vq(q*8.)*.38)*step(.12,hit.y);base=mix(base,vec3(.40,.385,.35)*(.62+.6*grit),chip);}
 diffuseColor.rgb=base*(1.-.34*wet*step(.3,1.-chip));diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.82,.86,.9),snow*smoothstep(.5,.8,nL.y));`)
  .replace('#include <roughnessmap_fragment>','float roughnessFactor=mix(mix(.52,.93,worn),.40,wet*.8);')
  .replace('#include <normal_fragment_maps>',`{vec3 b=texture2D(conN,q*.33).rgb*2.-1.;float pit=chip*(vq(q*9.)-vq(q*9.+.13))*3.;vec3 nq=an.x>.7?vec3(0.,b.y,b.x):an.y>.7?vec3(b.x,0.,b.y):vec3(b.x+pit,b.y+pit,0.);normal=normalize(normal+normalMatrix*nq*.55);}`)}
 const blocks=new T.InstancedMesh(cast(),m,5),iron=new T.InstancedMesh(steel(),new T.MeshStandardMaterial({color:0x5a4a3c,roughness:.72,metalness:.55}),5),M=new T.Matrix4()
 for(let i=0;i<5;i++){M.makeRotationY((i*37%7-3)*.0011).setPosition((i-2)*W,(i*13%5)*.004-.008,(i*29%5-2)*.004);for(const o of [blocks,iron])o.setMatrixAt(i,M)}
 for(const o of [blocks,iron]){o.castShadow=o.receiveShadow=true;o.frustumCulled=false;root.add(o)}
 // Broken concrete: every piece has its own throw, bounce and place of rest.
 const N=150,geo=new T.IcosahedronGeometry(1,0),p=geo.attributes.position;for(let i=0;i<p.count;i++){const k=.72+.28*sin(p.getX(i)*9.1+p.getY(i)*5.3+p.getZ(i)*7.7);p.setXYZ(i,p.getX(i)*k,p.getY(i)*k*.7,p.getZ(i)*k)}geo.computeVertexNormals()
 const bits=new T.InstancedMesh(geo,new T.MeshStandardMaterial({color:0xa9a498,roughness:.95}),N),t=new T.Object3D();bits.instanceMatrix.setUsage(T.DynamicDrawUsage);bits.castShadow=true;bits.receiveShadow=true;bits.frustumCulled=false;root.add(bits)
 const g=new T.BufferGeometry(),D=64;{const a=[],b=[];for(let i=0;i<D;i++){a.push(0,0,0);b.push((i*.618034)%1,(i*.754878)%1,(i*.569840)%1)}g.setAttribute('position',new T.Float32BufferAttribute(a,3));g.setAttribute('seed',new T.Float32BufferAttribute(b,3))}
 const du={cloud:{value:new T.Vector4()},sunny:{value:new T.Color(.62,.60,.56)}},dust=new T.Points(g,new T.ShaderMaterial({uniforms:du,transparent:true,depthWrite:false,vertexShader:`uniform vec4 cloud;attribute vec3 seed;varying float a;varying float tone;void main(){float t=cloud.y,g=1.-exp(-t*(2.2+seed.x*2.));vec3 o=vec3(cloud.x+(seed.x-.5)*2.6+(seed.x-.5)*g*4.2,.25+seed.y*1.9+g*(.5+seed.z*1.5)*(1.-.3*t),.15+g*(.5+2.6*seed.z));vec4 mv=modelViewMatrix*vec4(o,1.);gl_Position=projectionMatrix*mv;gl_PointSize=clamp(347.*projectionMatrix[1][1]*(.35+g*(1.1+seed.y*1.3))/max(-mv.z,.3),2.,420.);a=cloud.z*(.10+.16*seed.z)*smoothstep(0.,.05,t)*exp(-t*(.55+seed.x*.5));tone=.8+.3*seed.y;}`,fragmentShader:`uniform vec3 sunny;varying float a;varying float tone;void main(){vec2 q=gl_PointCoord-.5;float r=length(q)*2.;gl_FragColor=vec4(sunny*tone*(1.+.25*-q.y),a*(1.-smoothstep(.1,1.,r)));}`}));dust.frustumCulled=false;dust.renderOrder=5;root.add(dust)
 let seen=-1
 function update(k,lacquer,night){
  root.visible=k.test;if(!k.test)return
  const w=wallPose(k.kind),t0=max(0,k.crash),on=k.crash>=0&&body.on,power=on?min(1,(k.impact/25)**1.4):0;root.position.copy(w.p);root.rotation.y=w.a
  if(!on){u.hit.value.set(0,0,0,0);bits.visible=dust.visible=false;seen=-1;return}
  // Middle of the bumper in the frame of the wall at the first contact.
  if(seen<0){const c=cos(body.h),s=sin(body.h),e=-1.42,x=body.x+e*s,z=body.z+e*c;let q=(x-w.p.x)*cos(w.a)-(z-w.p.z)*sin(w.a);if(k.kind===3)q-=.6;seen=max(-4.6,min(4.6,q));u.hit.value.x=seen}
  const push=power*(1-exp(-t0*26)),ring=power*sin(t0*46)*exp(-t0*7);root.position.x-=sin(w.a)*(.045*push+.02*ring);root.position.z-=cos(w.a)*(.045*push+.02*ring);root.rotation.x=0
  u.hit.value.y=power*min(1,t0*14);u.smear.value.copy(lacquer)
  bits.visible=power>.03;const count=Math.ceil(N*min(1,power*1.2));bits.count=count
  for(let i=0;i<count;i++){const a=(i*.618034)%1,b=(i*.754878)%1,c=(i*.569840)%1,r=.012+.055*c*c*c+.006*b,y0=.35+1.6*b,vy=(.6+3.2*a)*power,vx=(a-.5)*5.5*power,vz=(.6+3.4*c)*power,T0=(vy+Math.sqrt(vy*vy+19.62*max(.01,y0-r)))/9.81,f=min(t0,T0),after=max(0,t0-T0),roll=.5*(1-exp(-after*3.2)),hop=abs(sin(after*9))*.12*exp(-after*6)*power
   t.position.set(seen+(b-.5)*2.3+vx*(f+roll*.6),after>0?r*.6+hop:y0+vy*f-4.905*f*f,.05+vz*(f+roll*.6));const e=f*8+roll*4;t.rotation.set(e*(a-.5)*2,e*c,e*(b-.5)*2);t.scale.setScalar(t0>.005?r:0);t.updateMatrix();bits.setMatrixAt(i,t.matrix)}
  bits.instanceMatrix.needsUpdate=true
  dust.visible=t0<7&&power>.03;du.cloud.value.set(seen,t0,min(1,power*1.3),0);du.sunny.value.setRGB(.62,.60,.56).multiplyScalar(1-.86*night)
 }
 return {root,update}
}
