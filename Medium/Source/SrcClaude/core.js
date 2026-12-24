// Общие инструменты: рендерер, профиль дороги, материалы, глобальные uniform-переменные
import * as T from './three.module.js'
import {RoundedBoxGeometry} from './RoundedBoxGeometry.js'
export {T,RoundedBoxGeometry}
export const {PI:pi,sin,cos,abs,min,max,sqrt,atan2,floor,hypot,exp}=Math
export const V=(...a)=>new T.Vector3(...a),clamp=(x,l=0,h=1)=>max(l,min(h,x)),mix=(a,b,t)=>a+(b-a)*t,smooth=x=>{x=clamp(x);return x*x*(3-2*x)},rand=s=>{let x=sin(s*42.125)*45879;return x-floor(x)}
export const $=s=>document.getElementById(s)
// ---- глобальные uniform'ы, общие для всех встроенных материалов
const shared=()=>{let v=new T.Vector4();v.clone=()=>v;return v}
export const gFog=shared(),gSun=shared(),gSunC=shared(),gMisc=shared(),gTun=shared(),gTunX=shared(),gTunY=shared() // тоннель: начало, длина, верх, включён; ось по 4 точкам
// плотность,y0,высота,сияние | направление+влага | цвет | снег,время,ветер,ночь
for(let k of ['standard','physical','lambert','basic','phong'])Object.assign(T.ShaderLib[k].uniforms,{gFog:{value:gFog},gSun:{value:gSun},gSunC:{value:gSunC},gMisc:{value:gMisc},gTun:{value:gTun},gTunX:{value:gTunX},gTunY:{value:gTunY}})
const C=T.ShaderChunk
C.common+='\n#define roughnessTun .4\nuniform vec4 gSun,gSunC,gMisc;\nfloat hash12(vec2 p){vec3 q=fract(vec3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}\n'
export const fogFn=`
vec3 applyFog(vec3 c,vec3 base,vec3 v){float d=length(v);vec3 r=v/max(d,.001);float h=gFog.z,a=v.y/h;
 float k=abs(a)>.001?(1.-exp(-a))/a:1.;float tau=gFog.x*d*exp(-max(cameraPosition.y-gFog.y,-60.)/h)*min(k,60.);
 float g=max(dot(r,gSun.xyz),0.);vec3 f=base+gSunC.rgb*gFog.w*(pow(g,6.)*.5+pow(g,40.)*.9);
 return mix(f,c,exp(-tau));}`
C.fog_pars_vertex='#ifdef USE_FOG\nvarying vec3 vFogV;\n#endif'
C.fog_vertex='#ifdef USE_FOG\nvFogV=mvPosition.xyz;\n#endif'
C.fog_pars_fragment='#ifdef USE_FOG\nuniform vec3 fogColor;uniform vec4 gFog;varying vec3 vFogV;'+fogFn+'\n#endif'
C.fog_pars_fragment+=`
#ifdef USE_FOG
uniform vec4 gTun,gTunX,gTunY;
// x — доля света снаружи, y — свет ламп
vec2 tunnelK(vec3 v){if(gTun.w<.5)return vec2(1.,0.);vec3 w=cameraPosition+v;float t=(-w.z-gTun.x)/gTun.y;if(t<0.||t>1.)return vec2(1.,0.);
 float a=t*3.;vec4 lg=vec4((1.-a)*(2.-a)*(3.-a)/6.,a*(2.-a)*(3.-a)/2.,a*(a-1.)*(3.-a)/2.,a*(a-1.)*(a-2.)/6.);float c=dot(gTunX,lg),yr=w.y-dot(gTunY,lg);if(yr>8.9||yr<-3.)return vec2(1.,0.);
 float s=smoothstep(8.6,7.0,abs(w.x-c));float d=min(t,1.-t)*gTun.y;float l=mod(-w.z-gTun.x-4.,16.)-8.;l=8.-abs(l);
 return vec2(mix(1.,exp(-d/9.),s),s*(.30+.95*exp(-l*l*.09)));}
#endif
`
C.fog_fragment='#ifdef USE_FOG\ngl_FragColor.rgb=applyFog(gl_FragColor.rgb,fogColor,vFogV*mat3(viewMatrix));\n#endif'
// три каскада: один свет, три карты теней
C.lights_fragment_begin=C.lights_fragment_begin.replace(/#if \( NUM_DIR_LIGHTS > 0 \) && defined\( RE_Direct \)[\s\S]*?#pragma unroll_loop_end\s*#endif/,`
#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )
 getDirectionalLightInfo(directionalLights[0],directLight);
 #ifdef USE_FOG
 vec2 tunK=tunnelK(vFogV*mat3(viewMatrix));directLight.color*=step(.9,tunK.x);
 #endif
 #if defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 0
 float csmL=1.,csmS=0.;
 #pragma unroll_loop_start
 for ( int i = 0; i < NUM_DIR_LIGHT_SHADOWS; i ++ ) {
  if(csmL>.001&&receiveShadow){vec4 sc=vDirectionalShadowCoord[ i ];vec2 e=abs(sc.xy-.5);float w=csmL*(1.-smoothstep(.43,.49,max(e.x,e.y)))*step(sc.z,1.);
  if(w>0.)csmS+=w*getShadow( directionalShadowMap[ i ], directionalLightShadows[ i ].shadowMapSize, 1., directionalLightShadows[ i ].shadowBias, directionalLightShadows[ i ].shadowRadius, sc );csmL-=w;}
 }
 #pragma unroll_loop_end
 directLight.color*=csmS+csmL;
 #endif
 RE_Direct( directLight, geometryPosition, geometryNormal, geometryViewDir, geometryClearcoatNormal, material, reflectedLight );
#endif`)
C.lights_fragment_end+=`
#if defined(USE_FOG) && NUM_DIR_LIGHTS>0
 reflectedLight.indirectDiffuse*=tunK.x;reflectedLight.indirectSpecular*=tunK.x;
 if(tunK.y>0.){vec3 up=normalize((viewMatrix*vec4(0.,1.,0.,0.)).xyz);float nu=dot(geometryNormal,up);vec3 L=vec3(1.,.86,.66)*tunK.y*1.7;reflectedLight.directDiffuse+=L*(.42+.38*nu)*diffuseColor.rgb;
  float sp=pow(max(dot(reflect(-geometryViewDir,geometryNormal),up),0.),12.);reflectedLight.directSpecular+=L*sp*.10*(1.-roughnessTun);}
#endif`
// ближний свет: чёткая светотеневая граница, выше неё остаётся слабая засветка знаков
C.lights_fragment_begin=C.lights_fragment_begin.replace('getSpotLightInfo( spotLight, geometryPosition, directLight );',`getSpotLightInfo( spotLight, geometryPosition, directLight );
 {vec3 upV=viewMatrix[1].xyz;float el=dot(-directLight.direction,upV)-dot(spotLight.direction,upV)*-1.;directLight.color*=mix(.030,1.,smoothstep(.052,.030,el))*mix(.05,1.,smoothstep(-.42,-.02,el));}`)
// ---- рендерер
export const tinted=(base,c)=>{let o=base.clone();o.userData={base,tint:new T.Color(c)};return o}
export const R=new T.WebGLRenderer({canvas:$('view'),antialias:false,powerPreference:'high-performance',stencil:false}),S=Object.assign(new T.Scene(),{matrixWorldAutoUpdate:false}),cam=new T.PerspectiveCamera(60,1,.05,9000)
R.shadowMap.enabled=true;R.shadowMap.type=T.PCFShadowMap;R.shadowMap.autoUpdate=false;R.info.autoReset=false
S.fog=new T.FogExp2(0xc8d7e6,.001)
export const suns=[13,62,260].map((r,i)=>{let l=new T.DirectionalLight(0xffffff,1);l.castShadow=true;Object.assign(l.shadow.camera,{left:-r,right:r,top:r,bottom:-r,near:1,far:1400});l.shadow.mapSize.set(2048,2048);l.shadow.bias=[-.00012,-.0003,-.0006][i];l.shadow.normalBias=[.016,.10,.28][i];l.shadow.radius=[1.6,1.2,1][i];l.r=r;S.add(l,l.target);return l})
// ---- текстуры и материалы
export const manager=new T.LoadingManager(),loader=new T.TextureLoader(manager),A='assets/'
export function tex(n,a=1,b=a,srgb=true){let m=loader.load(A+n);if(srgb)m.colorSpace=T.SRGBColorSpace;m.wrapS=m.wrapT=T.RepeatWrapping;m.repeat.set(a,b);m.anisotropy=8;return m}
const pt=new Map(),ptex=(n,s,a,b)=>{let k=[n,a,b].join();if(!pt.has(k))pt.set(k,tex(n,a,b,s));return pt.get(k)}
export function pbr(id,o={},a=1,b=a){return new T.MeshStandardMaterial({map:ptex(id+'_diff.webp',true,a,b),normalMap:ptex(id+'_nor.webp',false,a,b),roughnessMap:ptex(id+'_arm.webp',false,a,b),roughness:1,...o})}
export const cache=new Map(),unit=new T.BoxGeometry(),plane=new T.PlaneGeometry(),ball=new T.SphereGeometry(1,24,16),rod=new T.CylinderGeometry(1,1,1,24)
export function mat(c,r=.75,m=0,map=null){return new T.MeshStandardMaterial({color:c,roughness:r,metalness:m,map})}
export function M(c){if(c.isMaterial)return c;if(!cache.has(c))cache.set(c,mat(c));return cache.get(c)}
export const basic=(color,map=null)=>new T.MeshBasicMaterial({color,map})
export const glow=(c,k)=>{let m=basic(c);m.color.multiplyScalar(k);return m}
export function group(p,x=0,y=0,z=0){let a=new T.Group();p.add(a);a.position.set(x,y,z);return a}
export function obj(p,g,c,x=0,y=0,z=0,w=1,h=1,d=1){let a=new T.Mesh(g,M(c));a.position.set(x,y,z);a.scale.set(w,h,d);a.castShadow=a.receiveShadow=true;p.add(a);return a}
const rb=new Map()
export function box(p,c,x,y,z,w,h,d,r=0,seg=2){if(!r)return obj(p,unit,c,x,y,z,w,h,d);let k=[w,h,d,r,seg].map(v=>v.toFixed(3)).join();if(!rb.has(k))rb.set(k,new RoundedBoxGeometry(w,h,d,seg,min(r,w/2,h/2,d/2)));return obj(p,rb.get(k),c,x,y,z)}
export const cyl=(p,c,x,y,z,r,h)=>obj(p,rod,c,x,y,z,r,h,r),orb=(p,c,x,y,z,a,b=a,d=a)=>obj(p,ball,c,x,y,z,a,b,d)
export function link(p,c,a,b,r){let f=V(...a),g=V(...b),l=f.distanceTo(g),o=cyl(p,c,...f.clone().lerp(g,.5).toArray(),r,l);o.quaternion.setFromUnitVectors(V(0,1,0),g.sub(f).normalize());return o}
export function tube(p,c,pts,r,n=24,k=8){return obj(p,new T.TubeGeometry(new T.CatmullRomCurve3(pts.map(a=>V(...a))),n,r,k),c)}
export function canvas(w,h,draw){let a=document.createElement('canvas');a.width=w;a.height=h;let ctx=a.getContext('2d');draw?.(ctx,w,h);let m=new T.CanvasTexture(a);m.colorSpace=T.SRGBColorSpace;m.anisotropy=8;return m}
export function label(str,bg='#17212a',fg='#ffffff',ratio=4,lit=false){let k=str+bg+fg+ratio+lit;if(!cache.has(k)){let m=canvas(512,512/ratio,(c,w,h)=>{c.fillStyle=bg;c.fillRect(0,0,w,h);c.fillStyle=c.strokeStyle=fg;c.lineWidth=5;c.strokeRect(7,7,w-14,h-14);c.font='bold '+h*.62+'px Arial';c.textAlign='center';c.textBaseline='middle';c.fillText(str,w/2,h*.54,w-36)});cache.set(k,lit?basic(0xffffff,m):mat(0xffffff,.5,0,m))}return cache.get(k)}
export function panel(p,c,x,y,z,w,h,ang=0){let o=obj(p,plane,c,x,y,z,w,h);o.rotation.y=ang;o.castShadow=false;return o}
// склейка группы в одну сетку на материал
const flats=new Map(),flatOf=m=>{if(m.type!='MeshStandardMaterial'||m.map||m.normalMap||m.bumpMap||m.transparent||m.vertexColors||m.userData.dyn||m.emissive.getHex()||m.customProgramCacheKey!==T.Material.prototype.customProgramCacheKey)return null;let r=m.roughness<.3?.16:m.roughness<.55?.42:.82,k=(m.metalness>.4?'m':'d')+r+(m.side==T.DoubleSide?'2':'');if(!flats.has(k))flats.set(k,new T.MeshStandardMaterial({vertexColors:true,roughness:r,metalness:m.metalness>.4?.8:0,side:m.side}));return flats.get(k)}
export {flatOf}
export function mergeGroup(p,keep=o=>false){
 p.updateMatrixWorld(true);let inv=p.matrixWorld.clone().invert(),by=new Map(),dead=[]
 p.traverse(o=>{if(o.isMesh&&!o.isInstancedMesh&&!o.isSkinnedMesh&&!o.userData.keep&&!keep(o)&&!o.material.transparent){if(!o.visible){dead.push(o);return}let fm=flatOf(o.material);o.userData.fm=fm;let k=(fm||o.material).uuid+o.castShadow;if(!by.has(k))by.set(k,[]);by.get(k).push(o);dead.push(o)}})
 for(let l of by.values()){
  let n=0,m=0;for(let o of l){n+=o.geometry.attributes.position.count;m+=(o.geometry.index||o.geometry.attributes.position).count}
  let P=new Float32Array(n*3),N=new Float32Array(n*3),U=new Float32Array(n*2),I=new Uint32Array(m),fl=l[0].userData.fm,vc=l.some(o=>o.material.vertexColors),CL=(fl||vc)&&new Float32Array(n*3),a=0,b=0,v=V(),q=new T.Matrix4(),r=new T.Matrix3()
  for(let o of l){q.multiplyMatrices(inv,o.matrixWorld);r.getNormalMatrix(q);let g=o.geometry,p0=g.attributes.position,n0=g.attributes.normal,u0=g.attributes.uv,flip=q.determinant()<0,c=p0.count
   for(let i=0;i<c;i++){v.fromBufferAttribute(p0,i).applyMatrix4(q);P.set([v.x,v.y,v.z],(a+i)*3);v.fromBufferAttribute(n0,i).applyMatrix3(r).normalize();N.set([v.x,v.y,v.z],(a+i)*3);if(u0)U.set([u0.getX(i),u0.getY(i)],(a+i)*2);if(CL){let q=g.attributes.color;CL.set(o.material.vertexColors&&q?[q.getX(i),q.getY(i),q.getZ(i)]:[o.material.color.r,o.material.color.g,o.material.color.b],(a+i)*3)}}
   let k=g.index?.array,t=(g.index||p0).count;for(let i=0;i<t;i++){let j=flip&&i%3?3-i%3-i%3+i:i;I[b+i]=a+(k?k[j]:j)}a+=c;b+=t}
  let g=new T.BufferGeometry();g.setAttribute('position',new T.BufferAttribute(P,3));g.setAttribute('normal',new T.BufferAttribute(N,3));g.setAttribute('uv',new T.BufferAttribute(U,2));g.setIndex(new T.BufferAttribute(I,1));if(CL)g.setAttribute('color',new T.BufferAttribute(CL,3))
  let o=new T.Mesh(g,fl||l[0].material);o.castShadow=l[0].castShadow;o.receiveShadow=true;o.userData.merged=true;p.add(o)}
 dead.forEach(o=>o.parent.remove(o));return p
}
export function dispose(p){p.traverse(o=>{if(o.isInstancedMesh)o.dispose();if(o.isSkinnedMesh)o.skeleton.dispose();if(o.userData.merged||o.userData.own)o.geometry.dispose()})}
// ---- дорога
const sinwave=q=>sin(q*.004)*115+sin(q*.009)*17
export function road(q){let h=smooth((q-11000)/1400),m=1-smooth((q-10600)/1400);return sinwave(q)*(.27+.73*m)+m*12*sin(q*.016)+h*22*sin(q*.002)}
export const Y=q=>(32+16*sin(q*.003)+4*sin(q*.007))*(1-smooth((q-4600)/1400))+smooth((q-11500)/1400)*(1-smooth((q-21600)/2000))*(6+5*sin(q*.004))
export const angle=q=>-Math.atan((road(q+1)-road(q-1))*.5),grade=q=>Math.atan((Y(q+1)-Y(q-1))*.5)
export function point(q,u=0,h=0){let a=angle(q),d=clamp(u,-48,48);return V(road(q)+u+d*(cos(a)-1),Y(q)+h,-q-d*sin(a))}
export function pose(o,q,u=0,h=0){o.position.copy(point(q,u,h));o.rotation.set(grade(q),angle(q),0,'YXZ');return o}
export const zone=q=>clamp(floor(q/6000),0,4),multi=q=>smooth((q-11900)/200)*(1-smooth((q-17900)/200)),lane=q=>1.9+multi(q)*4.3,edge=q=>4.35+multi(q)*4.6
export const tunnels=[[1600,2000],[4800,5200],[9600,10000]],bridge=q=>q>=800&&q<1400||q>=7000&&q<7800,inTun=(q,p=0)=>tunnels.some(([a,b])=>q>=a-p&&q<b+p)
export function noise(x,y){let i=floor(x),j=floor(y),a=smooth(x-i),b=smooth(y-j),k=i+j*715;return mix(mix(rand(k),rand(k+1),a),mix(rand(k+715),rand(k+716),a),b)}
export const fbm=(x,y,n=4)=>{let s=0,a=.5;for(let i=0;i<n;i++){s+=a*noise(x,y);x=x*2.03+17.1;y=y*2.01+9.7;a*=.5}return s/(1-2**-n)}
export const steel=mat(0xa9adad,.42,.85),chrome=mat(0xe4e7e9,.12,1),black=mat(0x111214,.6),rubber=mat(0x101113,.72),glass=mat(0x1a2226,.04,.0)
