// Vegetation of the Claude stage. Conifers and broadleaf trees are grown from CC0 twig scans,
// baked into eight-view impostors for the distance, and blended by dithering.
import * as T from 'three'
import {mix} from './path.js'
import {air} from './chunks.js'
const fs=require('fs'),{sin,cos,PI,abs,pow,sqrt,max,min}=Math,V=T.Vector3
// Distances of tree detail and grass, set by the quality preset before the world is built.
export const detail={lod:1,grass:{value:1}}
export const flora={tint:{value:new V(1,1,1)},eye:{value:new V()},clock:{value:0},snow:{value:0},wet:{value:0},lod:{value:new T.Vector4(31,41,80,98)}}
const cache={}
export function pic(name,srgb=true,opts={}){
 if(cache[name])return cache[name]
 const t=new T.TextureLoader().load('assets/claude/'+name+'.jpg');t.colorSpace=srgb?T.SRGBColorSpace:T.NoColorSpace
 t.wrapS=t.wrapT=T.RepeatWrapping;t.anisotropy=8;Object.assign(t,opts);return cache[name]=t
}
const noiseFn=`float leafNoise(vec2 p){return fract(52.9829189*fract(dot(p+5.588238*mod(shadowTick,64.),vec2(.06711056,.00583715))));}`
export const tick={value:0}
// Real-scale twigs composed by tools/botany/sprays.py: uv rectangle, size in metres, root position.
export const sprays=JSON.parse(fs.readFileSync('assets/claude/spray.json','utf8'))
const sprayMaps=()=>({map:pic('spray',true,{wrapS:T.ClampToEdgeWrapping,wrapT:T.ClampToEdgeWrapping,anisotropy:4}),aux:pic('spray_a',false,{wrapS:T.ClampToEdgeWrapping,wrapT:T.ClampToEdgeWrapping,anisotropy:4})})
const sway=k=>`{float ph=clock*1.35+basePos.x*.13+basePos.z*.11;float gust=.6+.4*sin(clock*.37+basePos.x*.021+basePos.z*.017);
 float bend=${k}*gust*transformed.y*transformed.y;transformed.x+=bend*(sin(ph)+.35*sin(ph*2.7));transformed.z+=bend*.6*cos(ph*.9);
 float fl=dat.z*.0125*gust;transformed+=fl*vec3(sin(clock*3.1+position.y*41.+position.x*23.+basePos.x),.6*sin(clock*2.3+position.x*37.+position.z*29.),cos(clock*2.7+position.z*31.+position.y*17.));}`
// Lambert foliage: colour in map, coverage and leaf tilt in aux, light through leaves from the sun side.
// dat: shade/1.3, bark (0 leaf, 1 bark, .5 birch, .75 pine), flutter. Twigs seen edge on dissolve.
export function leafMaterial({wind=.004,lodRole=0,trans=.75,gain=1}={}){
 const {map,aux}=sprayMaps(),u={aux:{value:aux},barkT:{value:pic('bark')},eyeP:flora.eye,clock:flora.clock,snowF:flora.snow,wetF:flora.wet,lodR:flora.lod,shadowTick:tick}
 const m=new T.MeshLambertMaterial({map,side:T.DoubleSide})
 const head='uniform vec3 eyeP;uniform float clock,snowF,wetF,shadowTick;uniform vec4 lodR;varying vec2 vKeep,vLeafUv;varying vec3 vDat;'
 const vs=s=>s.replace('#include <common>','#include <common>\n'+head+'attribute vec4 dat;').replace('#include <begin_vertex>',`#include <begin_vertex>
 vDat=dat.xyz;vLeafUv=uv;
 vec3 basePos=vec3(0.);
 #ifdef USE_INSTANCING
 basePos=(modelMatrix*instanceMatrix*vec4(0.,0.,0.,1.)).xyz;
 #endif
 float gone=distance(basePos.xz,eyeP.xz);
 vKeep=${lodRole===1?'vec2(1.,1.-smoothstep(lodR.x,lodR.y,gone))':lodRole===2?'vec2(smoothstep(lodR.x,lodR.y,gone),1.-smoothstep(lodR.z,lodR.w,gone))':'vec2(1.)'};
 ${wind?sway(wind.toFixed(4)):''}`)
 m.onBeforeCompile=s=>{
  Object.assign(s.uniforms,u);s.vertexShader=vs(s.vertexShader)
  s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nuniform sampler2D aux,barkT;'+head+noiseFn)
  .replace('#include <map_fragment>',`float ln=leafNoise(gl_FragCoord.xy);if(vKeep.y<.999&&ln>vKeep.y||vKeep.x<.999&&1.-ln>vKeep.x)discard;
  bool bark=vDat.y>.25;vec3 fx=texture2D(aux,vMapUv).rgb,tx=texture2D(map,vMapUv).rgb,bk=texture2D(barkT,vMapUv).rgb*.8;
  vec2 tsz=vec2(textureSize(aux,0)),gx=dFdx(vMapUv)*tsz,gy=dFdy(vMapUv)*tsz;float lv=max(0.,.5*log2(max(dot(gx,gx),dot(gy,gy))));
  vec3 gn=normalize(cross(dFdx(vViewPosition),dFdy(vViewPosition)));float face=abs(dot(gn,normalize(vViewPosition)));
  if(!bark&&fx.g*(1.+min(lv,5.)*.17)*smoothstep(.05,.40,face)<.30+.24*ln)discard;
  if(bark){fx=vec3(.5,1.,.5);tx=bk;
   if(vDat.y<.62){float mk=step(1.12,sin(vMapUv.y*61.+sin(vMapUv.x*9.)*3.)+sin(vMapUv.y*23.+vMapUv.x*5.));tx=mix(vec3(.50,.49,.45)*(.72+dot(bk,vec3(2.4))),vec3(.05,.045,.04),mk);}
   else if(vDat.y<.87)tx*=mix(vec3(1.),vec3(3.0,1.52,.88),smoothstep(.28,.55,vHigh));}
  diffuseColor.rgb*=tx*vDat.x*1.3*${gain.toFixed(2)};
  diffuseColor.rgb=mix(diffuseColor.rgb,dot(diffuseColor.rgb,vec3(.3,.6,.1))*vec3(1.02,.86,.66),snowF*(bark?0.:.55));diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.86,.89,.93),snowF*(bark?.2:smoothstep(.44,.98,vDat.x*1.05+fx.b*.35-.2)*.86));diffuseColor.rgb*=1.-.22*wetF;`)
  .replace('#include <normal_fragment_begin>',`#include <normal_fragment_begin>\n normal*=faceDirection;nonPerturbedNormal=normal;
  if(!bark){vec3 q0=dFdx(-vViewPosition),q1=dFdy(-vViewPosition);vec2 t0=dFdx(vMapUv),t1=dFdy(vMapUv);float sg=sign(t0.x*t1.y-t0.y*t1.x);vec3 ux=normalize((q0*t1.y-q1*t0.y)*sg+1e-7),uy=normalize((q1*t0.x-q0*t1.x)*sg+1e-7);
  normal=normalize(normal+(ux*(fx.r*2.-1.)+uy*(fx.b*2.-1.))*.85);}`)
  .replace('#include <lights_fragment_end>',`#include <lights_fragment_end>
  #if NUM_DIR_LIGHTS > 0
  if(!bark){float back=pow(clamp(dot(-normalize(vViewPosition),directionalLights[0].direction),0.,1.),3.);float thru=clamp(dot(-geometryNormal,directionalLights[0].direction)*.5+.5,0.,1.);
  reflectedLight.directDiffuse+=directionalLights[0].color*sunVisible*diffuseColor.rgb*vec3(1.04,1.12,.60)*(${trans.toFixed(2)}*(thru*.34+back*1.25))*.3183;}
  #endif`)
  s.vertexShader=s.vertexShader.replace('attribute vec4 dat;','attribute vec4 dat;varying float vHigh;').replace('vDat=dat.xyz;','vDat=dat.xyz;vHigh=position.y;');s.fragmentShader=s.fragmentShader.replace('uniform sampler2D aux,barkT;','uniform sampler2D aux,barkT;varying float vHigh;')
 }
 m.customProgramCacheKey=()=>'twig2'+lodRole+wind+gain+trans
 const d=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking,side:T.DoubleSide})
 d.onBeforeCompile=s=>{Object.assign(s.uniforms,u);s.vertexShader=vs(s.vertexShader)
 s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nuniform sampler2D aux;'+head+noiseFn).replace('#include <map_fragment>',`if(min(vKeep.x,vKeep.y)<.5)discard;if(vDat.y<.25&&texture2D(aux,vLeafUv).g<.34)discard;`)}
 d.customProgramCacheKey=()=>'twigd2'+lodRole+wind
 m.userData.depth=d;return m
}
// A curved leafy panel for hedges, ivy and small crowns of the road architecture.
export function panel(cell,w=1.25,h=1.25,seg=3){
 const g=new T.PlaneGeometry(w,h,seg,seg),r=sprays[cell].uv,uv=g.attributes.uv,p=g.attributes.position,n=g.attributes.normal,d=new Uint8Array(uv.count*4)
 for(let i=0;i<uv.count;i++){const y=uv.getY(i);d[i*4]=(.62+.16*y)*255;d[i*4+2]=y*40;uv.setXY(i,mix(r[0],r[2],uv.getX(i)),mix(r[1],r[3],y));p.setZ(i,.12*w-.52*p.getX(i)**2/w+.05*sin(i*1.94));n.setXYZ(i,p.getX(i)*.6/w,.62,.62)}
 g.setAttribute('dat',new T.BufferAttribute(d,4,true));return g
}
// Species grown and shaded offline by tools/botany/trees.py; every tree is one unit high.
const forestMeta=JSON.parse(fs.readFileSync('assets/claude/trees.json','utf8')),KN=forestMeta.length
const TINT={spruce0:[1,1,1],spruce1:[.94,.98,1.02],spruce2:[1.04,1,.94],oak:[.98,.98,.92],maple:[1,1,.94],birch:[1.02,1,.94],hazel:[1,1,.92],elm:[1.0,.99,.94],pine:[1.04,1.04,.96]}
export const KINDS=forestMeta.map(k=>({...k,tint:TINT[k.kind]??[1,1,1]}))
const at=n=>forestMeta.findIndex(k=>k.kind===n)
export const SPRUCE=[at('spruce0'),at('spruce1'),at('spruce2')],PINE=at('pine'),OAK=at('oak'),MAPLE=at('maple'),BIRCH=at('birch'),BUSH=[at('hazel'),at('elm')]
let trees
function grown(){
 const b=fs.readFileSync('assets/claude/trees.bin'),buf=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)
 return forestMeta.map(k=>k.lods.map(l=>{
  const g=new T.BufferGeometry(),d=new Uint8Array(buf.slice(l.dat,l.dat+l.n*4)),f=min(1,3/k.Hm),part=k.kind==='birch'?128:k.kind==='pine'?191:255
  for(let i=0;i<d.length;i+=4){if(d[i+1])d[i+1]=part;d[i+2]*=f}
  g.setAttribute('position',new T.BufferAttribute(new Float32Array(buf,l.pos,l.n*3),3));g.setAttribute('normal',new T.BufferAttribute(new Int8Array(buf,l.nor,l.n*4),4,true));g.setAttribute('uv',new T.BufferAttribute(new Float32Array(buf,l.uv,l.n*2),2));g.setAttribute('dat',new T.BufferAttribute(d,4,true))
  g.setIndex(new T.BufferAttribute(l.wide?new Uint32Array(buf,l.idx,l.count):new Uint16Array(buf,l.idx,l.count),1));g.computeBoundingSphere();return g}))
}
export function forestry(renderer){
 if(trees)return trees
 const mats=[1,2].map(r=>leafMaterial({lodRole:r,wind:.011,trans:.72})),geo=grown(),kinds=KINDS,rows=KN*512
 const FRtex=n=>{const t=new T.TextureLoader().load('assets/claude/'+n);t.colorSpace=T.NoColorSpace;t.flipY=false;t.generateMipmaps=true;t.minFilter=T.LinearMipmapLinearFilter;t.anisotropy=4;return t}
 const atA=FRtex('trees_a.jpg'),atB=FRtex('trees_b.png')
 const quad=new T.PlaneGeometry(1,1,1,1);quad.translate(0,.5,0)
 const head='attribute vec4 iTree,iLook;uniform vec3 eyeP;uniform vec4 lodR;uniform float shadowTick,snowF,wetF;varying vec4 fr;varying vec2 vKeep;varying vec3 vTint,bx,bz;'
 // Two neighbouring views are mixed by noise, so a passing tree never snaps from view to view.
 const body=`vec3 basePos=(modelMatrix*vec4(iTree.xyz,1.)).xyz;vec3 look=mix(eyeP-basePos,vec3(viewMatrix[0][2],viewMatrix[1][2],viewMatrix[2][2]),step(.5,float(SHADOWPASS)));look.y=0.;look=normalize(look+vec3(1e-4,0.,0.));
 vec3 rightW=vec3(look.z,0.,-look.x);float gone=distance(basePos.xz,eyeP.xz);vKeep.x=smoothstep(lodR.z,lodR.w,gone);if(vKeep.x<=0.)rightW*=0.;
 float kind=floor(iLook.x+.5),ang=(atan(look.x,look.z)-iLook.y)/6.2831853*8.,f0=floor(ang);vKeep.y=smoothstep(.25,.75,ang-f0);float ux=.5+position.x*.985,vy=(kind+clamp(position.y,.002,.998))/${KN}.;fr=vec4((mod(f0,8.)+ux)/8.,vy,(mod(f0+1.,8.)+ux)/8.,vy);
 vec3 transformed=iTree.xyz+rightW*position.x*iTree.w*iLook.z+vec3(0.,position.y*iTree.w*1.02,0.);float th=fract(iLook.w*37.);vTint=vec3(iLook.w)*mix(vec3(.96,1.02,.96),vec3(1.07,1.02,.90),th);`
 const impU={eyeP:flora.eye,lodR:flora.lod,shadowTick:tick,snowF:flora.snow,wetF:flora.wet,atlasA:{value:atA},atlasB:{value:atB}}
 const imp=new T.MeshLambertMaterial({side:T.DoubleSide});imp.defines={SHADOWPASS:0}
 const fetch=`float ln=leafNoise(gl_FragCoord.xy);vec2 fq=fract(ln*7.31+.37)<vKeep.y?fr.zw:fr.xy;vec2 tg=dFdx(fr.xy)*vec2(2048.,${rows}.),th=dFdy(fr.xy)*vec2(2048.,${rows}.);float lv=max(0.,.5*log2(max(dot(tg,tg),dot(th,th))));vec4 pb=textureGrad(atlasB,fq,dFdx(fr.xy),dFdy(fr.xy)),pa=textureGrad(atlasA,fq,dFdx(fr.xy),dFdy(fr.xy));
 if(pb.b*(1.+min(lv,4.)*.22)<.26+.3*ln||(vKeep.x<.999&&1.-ln>vKeep.x))discard;`
 imp.onBeforeCompile=s=>{Object.assign(s.uniforms,impU)
 s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\n'+head).replace('#include <beginnormal_vertex>',body+'\nvec3 objectNormal=vec3(0.,1.,0.);bx=mat3(viewMatrix)*vec3(look.z,0.,-look.x);bz=mat3(viewMatrix)*look;').replace('#include <begin_vertex>','')
 // The flat picture receives shadow where the near side of the crown would stand, so a tree against the light is dark at any distance.
 .replace('#include <shadowmap_vertex>','worldPosition.xyz+=look*iTree.w*iLook.z*.22;\n#include <shadowmap_vertex>')
 s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nuniform sampler2D atlasA,atlasB;uniform float shadowTick,snowF,wetF;varying vec4 fr;varying vec2 vKeep;varying vec3 vTint,bx,bz;'+noiseFn)
 .replace('#include <map_fragment>',fetch+`diffuseColor.rgb=pow(pa.rgb,vec3(2.2))*vTint*(1.-.22*wetF);diffuseColor.rgb=mix(diffuseColor.rgb,dot(diffuseColor.rgb,vec3(.3,.6,.1))*vec3(1.02,.86,.66),snowF*.55);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.84,.88,.93),snowF*smoothstep(.42,.94,pb.g)*.84);`)
 .replace('#include <normal_fragment_begin>',`float faceDirection=1.;vec2 nn=pb.rg*2.-1.;vec3 upv=(viewMatrix*vec4(0.,1.,0.,0.)).xyz;vec3 normal=normalize(bx*nn.x+upv*nn.y+bz*sqrt(max(.03,1.-dot(nn,nn))));vec3 nonPerturbedNormal=normal;`)
 .replace('#include <lights_fragment_end>',`#include <lights_fragment_end>
 #if NUM_DIR_LIGHTS > 0
 {float back=pow(clamp(dot(-normalize(vViewPosition),directionalLights[0].direction),0.,1.),3.);reflectedLight.directDiffuse+=directionalLights[0].color*sunVisible*diffuseColor.rgb*vec3(1.05,1.1,.5)*(back*.8+.1)*.3183;}
 #endif`)}
 {const c=imp.onBeforeCompile;imp.onBeforeCompile=s=>{c(s);s.fragmentShader=s.fragmentShader.replace('#include <lights_fragment_begin>',T.ShaderChunk.lights_fragment_begin.replace('sunVisible=receiveShadow?sunShadow():1.;','sunVisible=receiveShadow?.24+.76*sunShadow():1.;'))}}
 imp.customProgramCacheKey=()=>'impostor7'
 const impD=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking,side:T.DoubleSide});impD.defines={SHADOWPASS:1}
 impD.onBeforeCompile=s=>{Object.assign(s.uniforms,impU);s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\n'+head).replace('#include <begin_vertex>',body)
 s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nuniform sampler2D atlasA,atlasB;uniform float shadowTick;varying vec4 fr;varying vec2 vKeep;varying vec3 vTint,bx,bz;'+noiseFn).replace('#include <map_fragment>','if(vKeep.x<.5||texture2D(atlasB,fr.xy).b<.4)discard;')}
 impD.customProgramCacheKey=()=>'impostord6'
 // --- dynamic near instances ------------------------------------------------------------
 const near=new T.Group(),CAP=[110,600].map(n=>Math.round(n*Math.max(1,detail.lod**1.6))),slots=kinds.map((k,j)=>[0,1].map(l=>{
  const mat=mats[l],o=new T.InstancedMesh(geo[j][l],mat,CAP[l]);o.instanceColor=new T.InstancedBufferAttribute(new Float32Array(CAP[l]*3),3);o.instanceMatrix.setUsage(T.DynamicDrawUsage);o.instanceColor.setUsage(T.DynamicDrawUsage);o.count=0;o.userData.rm=new Float32Array(CAP[l]*16);o.userData.rc=new Float32Array(CAP[l]*3);o.frustumCulled=false;o.castShadow=true;o.receiveShadow=true;o.customDepthMaterial=mat.userData.depth;near.add(o);return o}))
 const m=new T.Matrix4(),q=new T.Quaternion(),e=new T.Euler(),pv=new V(),sv=new V(),col=new T.Color()
 trees={near,atlas:atA,
 // data: x,y,z,h, kind,rot,-,tint
 field(data,z0){
  const n=data.length/8,g=new T.InstancedBufferGeometry();g.index=quad.index;g.setAttribute('position',quad.attributes.position);g.setAttribute('uv',quad.attributes.uv);g.setAttribute('normal',quad.attributes.normal)
  const a=new Float32Array(n*4),b=new Float32Array(n*4);let box=new T.Box3()
  for(let i=0;i<n;i++){const o=i*8,k=data[o+4];a.set([data[o],data[o+1],data[o+2],data[o+3]],i*4);b.set([k,data[o+5],kinds[k].w*(data[o+6]||1),data[o+7]],i*4);box.expandByPoint(pv.set(data[o],data[o+1],data[o+2]))}
  g.setAttribute('iTree',new T.InstancedBufferAttribute(a,4));g.setAttribute('iLook',new T.InstancedBufferAttribute(b,4));g.instanceCount=n
  if(n){box.expandByScalar(30);g.boundingSphere=box.getBoundingSphere(new T.Sphere())}
  const o=new T.Mesh(g,imp);o.customDepthMaterial=impD;o.castShadow=true;o.receiveShadow=true;o.visible=n>0;return o
 },
 // Matrices and tints of a section are worked out once, together with the section.
 bank(data){
  if(data.bank)return data.bank;const n=data.length/8,M=new Float32Array(n*16),C=new Float32Array(n*3)
  for(let j=0;j<n;j++){const i=j*8,h=data[i+3],w=h*(data[i+6]||1),c=data[i+7],t=kinds[data[i+4]].tint;m.compose(pv.set(data[i],data[i+1],data[i+2]),q.setFromEuler(e.set(0,data[i+5],0)),sv.set(w,h,w)).toArray(M,j*16);C[j*3]=c*t[0];C[j*3+1]=c*t[1];C[j*3+2]=c*t[2]}
  return data.bank={M,C}
 },
 // view: horizontal direction x, z and the cosine of the half angle. Trees outside it go to the end of the list and only cast shadows.
 update(fields,eye,lod,view){
  for(const s of slots)for(const o of s){o.count=0;o.userData.r=0}
  const R=lod.w+3,r1=lod.y+3,r0=lod.x-3
  for(const {data,dz} of fields){
   const {M,C}=this.bank(data)
   for(let i=0,j=0;i<data.length;i+=8,j++){
    const dx=data[i]-eye.x,zz=data[i+2]+dz-eye.z,d=dx*dx+zz*zz;if(d>R*R)continue
    const pair=slots[data[i+4]],front=!view||d<400||dx*view.x+zz*view.z>sqrt(d)*view.c-9
    for(let l=0;l<2;l++){if(l?d<r0*r0:d>r1*r1)continue
     const o=pair[l],u=o.userData;if(o.count+u.r>=CAP[l])continue
     const at=front?o.count++:u.r++,P=front?o.instanceMatrix.array:u.rm,K=front?o.instanceColor.array:u.rc
     for(let q=0;q<16;q++)P[at*16+q]=M[j*16+q];P[at*16+14]+=dz;K[at*3]=C[j*3];K[at*3+1]=C[j*3+1];K[at*3+2]=C[j*3+2]}
   }
  }
  for(const s of slots)for(const o of s){const u=o.userData;u.f=o.count;if(u.r){o.instanceMatrix.array.set(u.rm.subarray(0,u.r*16),u.f*16);o.instanceColor.array.set(u.rc.subarray(0,u.r*3),u.f*3);o.count+=u.r}}
  // The light copies of the nearest trees follow behind the visible ones: only the shadow pass draws them.
  slots.forEach(([a,b])=>{a.userData.n=a.count;b.userData.n=b.count;const A=a.instanceMatrix.array,B=b.instanceMatrix.array;for(let i=0;i<a.count&&b.count<CAP[1];i++){const x=A[i*16+12]-eye.x,z=A[i*16+14]-eye.z;if(x*x+z*z>=r0*r0)continue;B.set(A.subarray(i*16,i*16+16),b.count*16);b.count++}b.userData.all=b.count})
  for(const s of slots)for(const o of s){if(o.count)for(const [a,w] of [[o.instanceMatrix,16],[o.instanceColor,3]]){a.clearUpdateRanges();a.addUpdateRange(0,o.count*w);a.needsUpdate=true}}
  this.stage('main')
 },
 // Full crowns for the picture. Both shadow maps take the light copies: a crown keeps the same shadow at any distance.
 stage(mode){for(const [a,b] of slots){const cast=mode==='c0'||mode==='c1';a.count=a.userData.f??0;a.visible=a.count>0&&!cast;b.count=(cast?b.userData.all:b.userData.f)??0;b.visible=b.count>0}}}
 return trees
}
// --- grass -------------------------------------------------------------------------------
// Tufts are sorted by reach inside short strips of road, so a strip draws only what is still visible.
let grassG,grassM
export const REACH=[17,118]
function grassInit(){
 const p=[],u=[],n=[],ix=[]
 for(let k=0;k<3;k++){const a=k*PI/3,c=cos(a),s=sin(a),off=(k-1)*.12
  for(let j=0;j<=2;j++)for(let i=0;i<2;i++){const x=i-.5,y=j/2;p.push(x*c-s*off,y,x*s+c*off);u.push(i,y);n.push(-s*.25,1,c*.25)}
  const b=k*6;for(let j=0;j<2;j++)ix.push(b+j*2,b+j*2+1,b+j*2+3,b+j*2,b+j*2+3,b+j*2+2)}
 grassG={p:new T.Float32BufferAttribute(p,3),u:new T.Float32BufferAttribute(u,2),n:new T.Float32BufferAttribute(n,3),ix:new T.Uint16BufferAttribute(ix,1)}
 const un={aux:{value:pic('blades_a',false,{wrapS:T.ClampToEdgeWrapping,wrapT:T.ClampToEdgeWrapping})},blades:{value:pic('blades',true,{wrapS:T.ClampToEdgeWrapping,wrapT:T.ClampToEdgeWrapping})},eyeP:flora.eye,clock:flora.clock,snowF:flora.snow,wetF:flora.wet,shadowTick:tick,lawnTint:flora.tint,grassK:detail.grass}
 grassM=new T.MeshLambertMaterial({side:T.DoubleSide});grassM.onBeforeCompile=s=>{Object.assign(s.uniforms,un)
 s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\nattribute vec4 iPos,iDat;uniform vec3 eyeP;uniform float clock,grassK;varying vec2 gu;varying vec4 gt;')
 .replace('#include <beginnormal_vertex>','vec3 objectNormal=normalize(normal+vec3(0.,.9,0.));')
 .replace('#include <begin_vertex>',`vec3 wp=(modelMatrix*vec4(iPos.xyz,1.)).xyz;float far=distance(wp.xz,eyeP.xz);float keep=1.-smoothstep(.70,.98,far/(iDat.w*grassK));
 float cr=cos(iPos.w),sr=sin(iPos.w);vec3 q=position*vec3(iDat.x,iDat.y*keep,iDat.x);q=vec3(q.x*cr-q.z*sr,q.y,q.x*sr+q.z*cr);
 float ph=clock*1.7+wp.x*.31+wp.z*.27,gust=.45+.55*sin(clock*.5+wp.z*.045+wp.x*.03);q.xz+=uv.y*uv.y*iDat.y*(.06+.17*gust)*vec2(sin(ph),cos(ph*.83))+uv.y*uv.y*iDat.y*.10;
 vec3 transformed=iPos.xyz+q;if(keep<=.01)transformed=iPos.xyz;float cell=floor(iDat.z);gu=vec2((mod(cell,2.)+clamp(uv.x,.004,.996))*.5,(1.-floor(cell*.5)+clamp(uv.y,.004,.985))*.5);gt=vec4(uv.y,fract(iDat.z),keep,fract(wp.x*.37+wp.z*.53));`)
 s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\nuniform sampler2D aux,blades;uniform vec3 lawnTint;uniform float snowF,wetF,shadowTick;varying vec2 gu;varying vec4 gt;'+noiseFn)
 .replace('#include <map_fragment>',`float ln=leafNoise(gl_FragCoord.xy);vec3 fx=texture2D(aux,gu).rgb;vec2 ga=dFdx(gu)*2048.,gb=dFdy(gu)*1024.;float lv=max(0.,.5*log2(max(dot(ga,ga),dot(gb,gb))));if(fx.g*(1.+min(lv,4.)*.36)<.22+.24*ln)discard;
 vec3 bl=texture2D(blades,gu).rgb;if(gt.z<2.)bl=mix(bl,vec3(.62,.86,.30)*dot(bl,vec3(.36,.56,.08))*1.05,(gu.y<.5&&gu.x<.5?.25:.62)*smoothstep(-.004,.030,bl.r-bl.g*.92));
	 diffuseColor.rgb=bl*lawnTint*mix(vec3(.90,1.03,.92),vec3(1.12,1.01,.92),gt.y)*(1.02+.26*gt.w)*mix(.80,1.12,gt.x);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.8,.85,.9),snowF*(.3+.6*gt.x));diffuseColor.rgb*=1.-.2*wetF;`)
 .replace('#include <normal_fragment_begin>','float faceDirection=1.;vec3 normal=normalize(vNormal+(viewMatrix*vec4((fx.r*2.-1.)*.30,0.,(fx.r*2.-1.)*.22,0.)).xyz);vec3 nonPerturbedNormal=normal;')
 .replace('#include <lights_fragment_end>',`#include <lights_fragment_end>
 #if NUM_DIR_LIGHTS > 0
 {float back=pow(clamp(dot(-normalize(vViewPosition),directionalLights[0].direction),0.,1.),3.);reflectedLight.directDiffuse+=directionalLights[0].color*sunVisible*diffuseColor.rgb*vec3(1.02,1.10,.66)*(back*.9+.08)*gt.x*.3183;}
 #endif`)}
 grassM.customProgramCacheKey=()=>'meadow7'
}
// list: x,y,z,rot,w,h,cell+tint,reach per tuft; n tufts sorted by falling reach.
export function meadow(list,n){
 if(!grassG)grassInit()
 const a=new Float32Array(n*4),b=new Float32Array(n*4),box=new T.Box3(),v=new V(),order=new Uint32Array(n)
 // Sorted by reach through buckets of ten centimetres: a comparison sort of such a strip would cost a whole frame.
 {const B=1024,at=new Uint32Array(B+1),key=new Uint16Array(n),q=B/(REACH[1]-REACH[0]);for(let i=0;i<n;i++)at[(key[i]=max(0,min(B-1,(REACH[1]-list[i*8+7])*q|0)))+1]++;for(let i=0;i<B;i++)at[i+1]+=at[i];for(let i=0;i<n;i++)order[at[key[i]]++]=i}
 for(let i=0;i<n;i++){const o=order[i]*8,k=i*4;a[k]=list[o];a[k+1]=list[o+1];a[k+2]=list[o+2];a[k+3]=list[o+3];b[k]=list[o+4];b[k+1]=list[o+5];b[k+2]=list[o+6];b[k+3]=list[o+7];if(i%11===0)box.expandByPoint(v.set(a[k],a[k+1],a[k+2]))}
 const g=new T.InstancedBufferGeometry();g.setIndex(grassG.ix);g.setAttribute('position',grassG.p);g.setAttribute('uv',grassG.u);g.setAttribute('normal',grassG.n)
 g.setAttribute('iPos',new T.InstancedBufferAttribute(a,4));g.setAttribute('iDat',new T.InstancedBufferAttribute(b,4));g.instanceCount=n
 box.expandByScalar(1.5);g.boundingSphere=box.getBoundingSphere(new T.Sphere())
 const o=new T.Mesh(g,grassM);o.receiveShadow=true;o.matrixAutoUpdate=false
 // Number of tufts whose reach exceeds the distance to the nearest edge of the strip.
 o.userData.trim=(eye,dz)=>{const c=g.boundingSphere.center,d=max(0,sqrt((c.x-eye.x)**2+(c.z+dz-eye.z)**2)-g.boundingSphere.radius)/detail.grass.value;if(d>REACH[1]){o.visible=false;return}let lo=0,hi=n;while(lo<hi){const m=lo+hi>>1;if(b[m*4+3]>d)lo=m+1;else hi=m}g.instanceCount=lo;o.visible=lo>0}
 return o
}
// --- scanned rocks and plants ---------------------------------------------------------------
let scans
export function scanned(){
 if(scans)return scans
 const list=JSON.parse(fs.readFileSync('assets/claude/meshes.json','utf8')),b=fs.readFileSync('assets/claude/meshes.bin'),buf=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength);scans={}
 for(const d of list){
  const lods=d.lods.map(l=>{const g=new T.BufferGeometry();g.setAttribute('position',new T.BufferAttribute(new Float32Array(buf,...l.pos),3));g.setAttribute('normal',new T.BufferAttribute(new Int8Array(buf,l.nor[0],l.pos[1]),3,true));// The scans count v from the top of the picture, the textures here are stored bottom up.
   const uv=new Float32Array(buf,...l.uv);for(let i=1;i<uv.length;i+=2)uv[i]=1-uv[i];g.setAttribute('uv',new T.BufferAttribute(uv,2));g.setIndex(new T.BufferAttribute(new Uint32Array(buf,...l.idx),1));g.computeBoundingSphere();return g})
  ;(scans[d.model]??=[]).push({lods,lo:d.lo,hi:d.hi})
 }
 return scans
}
