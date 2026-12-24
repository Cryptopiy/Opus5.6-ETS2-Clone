// Лес: вблизи объёмные деревья из карточек, запечённых со сканов, вдали 8-ракурсные импосторы. Луговая трава. Сканы скал.
import {T,S,cam,tex,A,V,mix,road,point,edge,zone,bridge,inTun,clamp,smooth,sin,cos,abs,max,min,floor,pi,rand,noise,mat} from './core.js'
import {land,forestMask,fieldMask,cutMask,height,hooks} from './terrain.js'
const names=['fir_a','fir_b','leaf_a','leaf_b','sap_a','sap_b','sap_c','pine_a','pine_c','oak','ash','bush_a','bush_b','bush_c'],D=95,meta=await(await fetch(A+'flora.json')).json(),CAP=620
const wind=`float wx=instanceMatrix[3].x*.13+instanceMatrix[3].z*.17;float sw=sin(gMisc.y*1.3+wx)*.6+sin(gMisc.y*2.9+wx*2.3)*.4;`
const tints=[[.60,.74,.58],[.52,.70,.60],[.62,.80,.50],[.62,.80,.54],[.66,.82,.62],[.58,.76,.62],[.70,.84,.58],[.98,1.25,.80],[.90,1.18,.80],[.56,.76,.42],[.52,.72,.44],[.60,.80,.46],[.86,1.12,.66],[.74,1.0,.60]]
const bent=[2,3]
const common={side:T.DoubleSide,alphaTest:.22,roughness:.86,metalness:0,envMapIntensity:.75}
function leafShade(f,near){ // просвечивание, разброс тона, растворение между уровнями детализации
 f.vertexShader='varying float vVar,vFade,vHt;\n'+f.vertexShader
 f.fragmentShader='varying float vVar,vFade,vHt;\n'+f.fragmentShader.replace('#include <alphatest_fragment>',`#include <alphatest_fragment>
 {float d=fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))));if(${near?'d>=vFade':'d<1.-vFade'})discard;}
 diffuseColor.rgb*=mix(vec3(.74,.86,.90),vec3(1.22,1.10,.82),vVar);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.72,.77,.84),gMisc.x*smoothstep(.0,1.,vHt)*.62);diffuseColor.rgb*=1.-gSun.w*.22;`)
 .replace('#include <lights_fragment_end>',`#include <lights_fragment_end>
 #if NUM_DIR_LIGHTS>0
 {vec3 L=directionalLights[0].direction;float b=pow(max(dot(normalize(-vViewPosition),L),0.),3.)*.85+max(dot(-normal,L),0.)*.35;reflectedLight.directDiffuse+=directLight.color*b*diffuseColor.rgb*vec3(.55,.62,.25)*.5;}
 #endif`).replace('#include <normal_fragment_begin>','vec3 normal=normalize(vNormal);vec3 nonPerturbedNormal=normal;')
}
const depthOf=(map,patch)=>{let m=new T.MeshDepthMaterial({depthPacking:T.RGBADepthPacking,map,alphaTest:.35,side:T.DoubleSide});m.onBeforeCompile=patch;m.customProgramCacheKey=()=>'d'+map.uuid;return m}
const geo=(P,N,U,I)=>{let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(U,2));g.setAttribute('normal',new T.Float32BufferAttribute(N,3));g.setIndex(I);return g}
export const species=names.map((n,si)=>{
 let d=meta[n],g=geo(d.pos,d.nor,d.uv,d.ix),TP=[],TN=[],TU=[],TI=[]
 if(bent.includes(si)){let a=d.trunk[0],b=d.trunk[Math.floor(d.trunk.length*.7)];d.trunk=d.trunk.slice(0,10).map((p,j)=>{let k=j/9;return [mix(a[0],b[0],k*k),mix(a[1],b[1],k),mix(a[2],b[2],k*k),p[3]]})}
 if(si>3&&si<7)for(let p of d.trunk)p[0]=p[2]=0
 d.trunk??=[[0,0,0,.03],[0,.02,0,.03]]
 d.trunk.forEach((p,j)=>{let r=max(.025,min(p[3],bent.includes(si)?.10:.2))*(1-j/16)*(j?1:1.3);for(let i=0;i<=8;i++){let a=i/8*2*pi;TP.push(p[0]+cos(a)*r,j?p[1]:-1.5,p[2]+sin(a)*r);TN.push(cos(a),0,sin(a));TU.push(i/4,p[1]*.45);if(j&&i){let v=TP.length/3-1,w=v-9;TI.push(w-1,v,w,w-1,v-1,v)}}})
 if(si<11){let v=g.attributes,n0=v.position.count,c=cos(2.1),s=sin(2.1),dup=(a,n,k)=>{let o=new Float32Array(a.array.length*2);o.set(a.array);for(let i=0;i<n0;i++){let j=i*n,q=j+n0*n,b=a.array;if(n==2){o[q]=b[j];o[q+1]=b[j+1]}else{o[q]=(b[j]*c+b[j+2]*s)*k;o[q+1]=b[j+1]*(k<1?.975:1);o[q+2]=(-b[j]*s+b[j+2]*c)*k}}return new T.Float32BufferAttribute(o,n)},ix=[...g.index.array];g.setAttribute('position',dup(v.position,3,.94));g.setAttribute('normal',dup(v.normal,3,1));g.setAttribute('uv',dup(v.uv,2,1));g.setIndex([...ix,...ix.map(i=>i+n0)])}
 let map=tex(`flora_${n}.webp`),far=null;for(let m of [map]){m.flipY=false;m.wrapS=m.wrapT=T.ClampToEdgeWrapping;m.anisotropy=4}
 let tint=new T.Color(...tints[si]),nm=new T.MeshStandardMaterial({...common,map,color:tint,alphaToCoverage:true})
 const np=sh=>f=>{if(!sh)leafShade(f,true);f.vertexShader=f.vertexShader.replace('#include <begin_vertex>',`#include <begin_vertex>
  {${wind}float hh=clamp(position.y/${d.h.toFixed(1)},0.,1.);transformed.x+=sw*hh*hh*.16*(.4+gMisc.z);transformed.z+=sin(gMisc.y*2.1+wx+position.x*1.7+position.y)*.035*(.3+gMisc.z);
  ${sh?'':`vVar=fract(instanceMatrix[3].x*.37+instanceMatrix[3].z*.71);vHt=clamp(normal.y*.7+.35,0.,1.);vFade=1.-smoothstep(${D-9}.,${D}.,distance(cameraPosition.xz,instanceMatrix[3].xz));`}}`).replace(sh?'#include <common>':'@@','#include <common>\nuniform vec4 zz;')
  if(sh)f.vertexShader=f.vertexShader.replace(/gMisc\.y/g,'0.').replace(/gMisc\.z/g,'0.')}
 nm.onBeforeCompile=f=>{np(false)(f);f.fragmentShader=f.fragmentShader.replace('#include <map_fragment>','#include <map_fragment>\ndiffuseColor.a=min(1.,diffuseColor.a*1.9);')};nm.customProgramCacheKey=()=>'near'+si
 let bark=mat(bent.includes(si)?0xb8b0a4:si>6&&si<9?0xa07860:0x8a7c70,.95,0,tex(bent.includes(si)?'bark2_diff.webp':'bark_diff.webp'))
 let near=new T.InstancedMesh(g,nm,CAP),trunk=new T.InstancedMesh(geo(TP,TN,TU,TI),bark,CAP);near.customDepthMaterial=depthOf(map,np(true))
 for(let o of [near,trunk]){o.frustumCulled=false;o.castShadow=o.receiveShadow=true;o.count=0;S.add(o)}
 return {d,near,trunk,h:d.h}
})
// импосторы всех пород в одном атласе 4x4, порода задаётся атрибутом экземпляра
const farTex=tex('flora_farall.webp');farTex.flipY=false;farTex.wrapS=farTex.wrapT=T.ClampToEdgeWrapping;farTex.anisotropy=4
const NS=species.length,sR=`const vec2 SPD[${NS}]=vec2[${NS}](${species.map(p=>`vec2(${(p.d.r*2).toFixed(3)},${p.d.h.toFixed(3)})`).join()});const vec3 SPT[${NS}]=vec3[${NS}](${tints.map(t=>`vec3(${t.map(v=>v.toFixed(2)).join()})`).join()});\n`
const farQ=new T.PlaneGeometry(1,1);farQ.translate(0,.5,0)
const farM=new T.MeshStandardMaterial({...common,map:farTex,alphaToCoverage:true,alphaTest:.4,color:0xd8d8d4})
const fp=sh=>f=>{if(!sh){leafShade(f,false);f.fragmentShader='varying vec3 vTint;\n'+f.fragmentShader.replace('#include <map_fragment>','#include <map_fragment>\ndiffuseColor.rgb*=vTint;')}
 f.vertexShader='attribute float sp;varying vec3 vTint;\n'+sR+f.vertexShader.replace('#include <uv_vertex>',`
  int si=int(sp+.5);vTint=SPT[si];vec3 ip=instanceMatrix[3].xyz;vec3 td=${sh?'vec3(viewMatrix[0][2],viewMatrix[1][2],viewMatrix[2][2])':'cameraPosition-ip'};td.y=0.;td=normalize(td);vec3 rt=vec3(td.z,0.,-td.x);
  float rot=fract(ip.x*.137+ip.z*.093)*8.,an=floor(mod(atan(td.x,td.z)/.7853982+rot+.5,8.));vec2 cu=vec2(uv.x,1.-uv.y);cu=(cu*vec2(.97,.99)+vec2(.015,.005)+vec2(mod(an,4.),floor(an/4.)))*vec2(.25,.5);vMapUv=(cu+vec2(mod(sp,4.),floor(sp/4.+.001)))*.25;`)
  .replace('#include <beginnormal_vertex>','vec3 objectNormal=normalize(rt*(uv.x-.5)*1.5+td*.55+vec3(0.,.25+uv.y*.5,0.));').replace('#include <defaultnormal_vertex>','vec3 transformedNormal=normalMatrix*objectNormal;')
  .replace('#include <begin_vertex>',`float sc=length(instanceMatrix[1].xyz);vec3 transformed=rt*position.x*SPD[si].x*length(instanceMatrix[0].xyz)+vec3(0.,position.y*SPD[si].y*sc,0.);
  ${sh?'':`vVar=fract(ip.x*.37+ip.z*.71);vHt=uv.y*.6+.3;vFade=smoothstep(${D-9}.,${D}.,distance(cameraPosition.xz,ip.xz));if(vFade<=0.)transformed=vec3(0.,-1e5,0.);`}`)
  .replace('#include <project_vertex>','vec4 mvPosition=viewMatrix*vec4(ip+transformed,1.);gl_Position=projectionMatrix*mvPosition;').replace('#include <worldpos_vertex>','vec4 worldPosition=vec4(ip+transformed,1.);')}
farM.onBeforeCompile=fp(false);farM.customProgramCacheKey=()=>'farall';const farD=depthOf(farTex,fp(true))
function farMesh(L){let n=0;for(let l of L)n+=l.length/16;if(!n)return null;let g=farQ.clone(),a=new Float32Array(n),o=new T.InstancedMesh(g,farM,n),k=0;L.forEach((l,i)=>{o.instanceMatrix.array.set(l,k*16);a.fill(i,k,k+l.length/16);k+=l.length/16});g.setAttribute('sp',new T.InstancedBufferAttribute(a,1));o.customDepthMaterial=farD;o.computeBoundingSphere();o.boundingSphere.radius+=30;o.userData.own=o.userData.far=true;o.matrixAutoUpdate=false;return o}
// ---- трава
const gm=new T.MeshStandardMaterial({map:tex('flora_meadow.webp'),side:T.DoubleSide,alphaTest:.22,roughness:.9,alphaToCoverage:true,envMapIntensity:.8});gm.map.flipY=false
gm.onBeforeCompile=f=>{leafShade(f,true);f.fragmentShader=f.fragmentShader.replace('diffuseColor.rgb*=1.-gSun.w*.22;','diffuseColor.rgb*=(1.-gSun.w*.22)*mix(2.1,1.15,min(vHt*1.6,1.));');f.vertexShader='attribute float row;\n'+f.vertexShader.replace('#include <uv_vertex>','vMapUv=vec2(uv.x,(row+1.-uv.y*.985)/5.);').replace('#include <beginnormal_vertex>','vec3 objectNormal=vec3(0.,1.,0.);').replace('#include <defaultnormal_vertex>','vec3 transformedNormal=normalMatrix*objectNormal;')
 .replace('#include <begin_vertex>',`#include <begin_vertex>\n{${wind}transformed.x+=(sw*.10+sin(gMisc.y*4.+wx*9.)*.03)*uv.y*uv.y*(.5+gMisc.z);vVar=fract(instanceMatrix[3].x*.7+instanceMatrix[3].z*.31);vHt=.25+uv.y*.6;vFade=1.-smoothstep(70.,120.,distance(cameraPosition.xz,instanceMatrix[3].xz));transformed.y*=1.-.62*gMisc.x*(.55+.45*vVar);vHt+=gMisc.x*.45;if(vFade<=0.)transformed*=0.;}`)};gm.customProgramCacheKey=()=>'meadow'
const cross=(()=>{let P=[],U=[],N=[],I=[];for(let k=0;k<2;k++){let a=k*1.45,b=P.length/3;for(let [x,y] of [[-.5,0],[.5,0],[.5,1],[-.5,1]]){P.push(x*cos(a),y,x*sin(a));U.push(x+.5,y);N.push(0,1,0)}I.push(b,b+1,b+2,b,b+2,b+3)}return geo(P,N,U,I)})()
const tiles=new Map(),mx=new T.Matrix4(),qt=new T.Quaternion(),up=V(0,1,0)
export function*plant(q,chunk){
 let z=zone(q),seed=q+77,r=()=>rand(seed++),lists=species.map(()=>[]),tun=inTun(q),br=bridge(q),n=0
 const tree=(a,u,k,H,sink=0,w=1)=>{let h=land(a,u),p=point(a,u,h-H*sink-.15),s=H/species[k].h;qt.setFromAxisAngle(up,r()*6.283);lists[k].push(...mx.compose(p,qt,V(s*w,s,s*w)).elements)}
 for(let k of [-1,1]){
  if(z==4||z==1&&k==1)continue
  let N=z<2?(k<0?1500:1250):620
  for(let j=0;j<N;j++){let a=q+r()*200,v=z<2?r()**1.35*330:r()**1.1*330,u=k*(edge(a)+4.6+v);if(j%150==149)yield;if(bridge(a)&&(abs(u)<30&&k>0||land(a,u)<(z?-7.5:-34))||tun&&abs(u)<16)continue
   let f=forestMask(a,u);if(r()>f)continue
   let R=r();if(z<2){let c=cutMask(a);if(k<0&&c>.3&&v<9.5)continue;let con=noise(a/70+7,u/60)>(z?.26:.13)||v>60
    if(con){let pine=noise(a/110+3,u/90)>.62;if(v<34&&R<.42)tree(a,u,4+floor(r()*3),3.5+r()*6.5,.03,1);else if(pine&&v>7)tree(a,u,7+(r()<.5),12+r()*9,.02+r()*.06,1);else if(r()<.45)tree(a,u,4+floor(r()*3),(9+r()*9)*(v<14?.75:1),.03+r()*.05,.92+r()*.25);else tree(a,u,r()<.55?0:1,(11+r()*13)*(v<14?.7:1),.20+r()*.14,.95+r()*.3)}
    else{if(v<8)continue;tree(a,u,[10,9,10,4][floor(r()*4)],8+r()*7,.04,1.15)}}
   else{let e=v<60?.8:1;tree(a,u,R<.12?1:R<.24?7:R<.56?9:R<.76?10:R<.88?9:10,(10+r()*8)*e,.03+r()*.05,1.12)}}
  let B=z<2?230:z==2?210:110;for(let j=0;j<B;j++){let a=q+r()*200,v=z==3?22+r()*90:3.2+r()**1.6*46,u=k*(edge(a)+v);if(br&&(k>0||land(a,u)<(z?-7.5:-34))||tun&&abs(u)<16||z<2&&k<0&&cutMask(a)>.35&&v<11||fieldMask(a,u)>.3)continue
   if(noise(a/24,u/16+5)<(z==2?.46:.40))continue;let R=r();if(z<2&&R<(z?.35:.55))tree(a,u,4+floor(r()*3),1.4+r()**2*(v>7?8:3),.03,1.05);else if(v>15&&R>.86)tree(a,u,z<2?10:9+(r()<.4),9+r()*6,.03,1.1);else tree(a,u,11+floor(r()*3),1.1+r()*(v>6?2.4:1.0),.05,1.15+r()*.5)}
  yield
 }
 for(let [a,u,k,H,w] of chunk.userData.extra||[])tree(a,u,k,H,.03,w||1.1)
 let rec={q,lists};tiles.set(q,rec);chunk.userData.flora=()=>tiles.delete(q)
 {let o=farMesh(lists);if(o){o.castShadow=o.receiveShadow=true;chunk.add(o)}}
 yield
 if(z<4&&!tun){let G=[],row=[],N=z==3?8000:16000
  for(let j=0;j<N;j++){if(j%400==399)yield;let a=q+r()*200,k=r()<.5?-1:1,v=z==3?1.9+r()**1.6*26:1.15+r()**1.9*32,u=k*(edge(a)+v);if(br&&(k>0||land(a,u)<(z?-8:-14))||z<2&&v>2.6&&v<20&&abs(land(a,u-.4)-land(a,u+.4))>.75)continue;if(z==1&&k==1&&v>3.4||z==3&&v>3&&v<10&&noise(a/9,3)>.5||fieldMask(a,u)>.5&&r()<.6)continue
   if(z<2&&k<0&&cutMask(a)>.5&&v>3.6&&v<7.5)continue;if(v<2.4&&noise(a/5,k*3)<.42)continue
   let p=point(a,u,land(a,u)-.04),tall=noise(a/16,u/10+20),sh=(z==3&&v<9?.35:.75+tall*.9)*(v<2.5?.6:1),s=.75+r()*.75;qt.setFromAxisAngle(up,r()*6.283);G.push(...mx.compose(p,qt,V(s*1.15,.60*sh*(.8+r()*.5),s*1.15)).elements);let R=r();if(z==3&&v<15){let l=.28+r()*.3;G.length-=16;G.push(...mx.compose(p,qt,V(l,.10+r()*.16,l)).elements);R=.4+R*.2}row.push(forestMask(a,u)>.5&&R<.5?3:R<.34?0:R<.62?1:R<.72?2:R<.95?4:3)}
  let c=row.length;if(c){let g=cross.clone();g.setAttribute('row',new T.InstancedBufferAttribute(new Float32Array(row),1));let o=new T.InstancedMesh(g,gm,c);o.instanceMatrix.array.set(G);o.receiveShadow=true;o.castShadow=false;o.userData.grass=true;o.matrixAutoUpdate=false;o.userData.own=true;o.computeBoundingSphere();chunk.add(o)}}
}
// лес на дальних склонах: только импосторы, без теней
hooks.forest=function*(start,parent){for(let c=0;c<8;c++){let q0=start+c*550,L=species.map(()=>[]),seed=start+c*977,r=()=>rand(seed++);if(q0<0||q0>23000)continue;let alp=q0<12300
  for(let j=0;j<6400;j++){if(j%260==259)yield;let Q=q0+r()*550,k=r()<.5?-1:1,a=228+r()**1.25*(alp?1250:1000);if(Q>5800&&Q<11800&&k>0&&a<620)continue;let X=road(clamp(Q,0,30000))+k*a,y=height(X,Q);if(y>(alp?395:200)+60*noise(X/90,Q/90)||y<-4)continue
   let m=alp?noise(X/210+9,Q/210)-.16+.25*(noise(X/60,Q/60)-.5):noise(X/300,Q/300)-.50;if(m<0)continue;let i=alp?(r()<.72?(r()<.5?0:1):4+floor(r()*3)):r()<.3?1:9+floor(r()*2),H=alp?14+r()*12:11+r()*8,s=H/species[i].h;L[i].push(...mx.compose(V(X,y-1.5,-Q),qt.identity(),V(s*1.25,s,s*1.25)).elements)}
  {let o=farMesh(L);if(o)parent.add(o)}yield}}
let last=V(1e9,0,0)
export function updateFlora(force){ // пул ближних деревьев вокруг камеры
 if(!force&&last.distanceToSquared(cam.position)<9)return;last.copy(cam.position);let c=species.map(()=>0),x=cam.position.x,z=cam.position.z,R2=(D+4)**2
 for(let {q,lists} of tiles.values()){if(-z<q-D-60||-z>q+260+D)continue
  for(let k=0;k<species.length;k++){let l=lists[k],near=species[k].near.instanceMatrix.array,tr=species[k].trunk.instanceMatrix.array;for(let i=0;i<l.length&&c[k]<CAP;i+=16){let dx=l[i+12]-x,dz=l[i+14]-z;if(dx*dx+dz*dz<R2){let o=c[k]++*16;for(let j=0;j<16;j++)near[o+j]=tr[o+j]=l[i+j]}}}}
 species.forEach((p,k)=>{for(let o of [p.near,p.trunk]){o.count=c[k];o.instanceMatrix.clearUpdateRanges();o.instanceMatrix.addUpdateRange(0,c[k]*16);o.instanceMatrix.needsUpdate=true}});return c}
// ---- сканы скал
const bin=await(await fetch(A+'rocks.bin')).arrayBuffer(),rj=await(await fetch(A+'rocks.json')).json(),rmat={}
const tone={rock_face_01:[.95,.97,1],rock_face_02:[.95,.97,1],mountainside:[.75,.78,.8],namaqualand_cliff_02:[.62,.68,.74],boulder_01:[.8,.8,.8]}
export const rocks={};for(let e of rj){let id=e.id
 if(!rmat[id]){let m=rmat[id]=new T.MeshStandardMaterial({map:tex(id+'_diff.webp'),normalMap:tex(id+'_nor.webp',1,1,false),roughnessMap:tex(id+'_arm.webp',1,1,false),roughness:1,side:T.DoubleSide});for(let k of ['map','normalMap','roughnessMap'])m[k].flipY=false
  if(tone[id])m.color.setRGB(...tone[id])
  m.onBeforeCompile=f=>{f.fragmentShader=f.fragmentShader.replace('#include <normal_fragment_maps>','#include <normal_fragment_maps>\nvec3 wn=inverseTransformDirection(normal,viewMatrix);float sn=gMisc.x*smoothstep(.35,.75,wn.y);diffuseColor.rgb=mix(vec3(dot(diffuseColor.rgb,vec3(.33))),diffuseColor.rgb,.45);diffuseColor.rgb=mix(diffuseColor.rgb*(1.-gSun.w*.45),vec3(.72,.77,.84),sn);roughnessFactor=mix(roughnessFactor,.32,gSun.w*.75*(1.-sn));')};m.customProgramCacheKey=()=>'scan'}
 rocks[e.name]={lo:e.lo,hi:e.hi,m:rmat[id],g:e.lod.map(l=>{let g=new T.BufferGeometry();for(let [k,s,n] of [['position','pos',3],['normal','nor',3],['uv','uv',2]])g.setAttribute(k,new T.BufferAttribute(new Float32Array(bin,...l[s]),n));g.setIndex(new T.BufferAttribute(new Uint32Array(bin,...l.ix),1));return g})}}
