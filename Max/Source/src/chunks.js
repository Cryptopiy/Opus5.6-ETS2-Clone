// Global shader changes shared by every lit material: cascaded sun shadows with a rotated
// disk filter, height fog with a cloud ceiling, and a sun visibility value for foliage.
import * as T from 'three'
// UniformsUtils.clone keeps typed arrays by reference, so one array feeds every material.
// The lamps of the scene follow in the same array, three vectors each.
export const LAMPS=8,air=new Float32Array(20+LAMPS*12),lamps=air.subarray(20)
// 0 sun dir xyz, fog sun lobe | 1 lobe rgb, frame | 2 base y, falloff, low density, clock
// 3 ceiling y, ceiling depth, ceiling amount, noise clock | 4 darker share of the sky opposite the sun, -, -, wet
export function setAir(i,x,y,z,w){air[i*4]=x;air[i*4+1]=y;air[i*4+2]=z;air[i*4+3]=w}
setAir(0,0,1,0,0);setAir(3,1e5,1,0,1e6);setAir(4,1,1,1,0)
const C=T.ShaderChunk
for(let name of ['basic','lambert','phong','standard','physical','points','sprite','toon','matcap'])if(T.ShaderLib[name])T.ShaderLib[name].uniforms.airData={value:air}

C.fog_pars_vertex='#ifdef USE_FOG\nvarying float vFogDepth;varying vec3 vFogRay;\n#endif'
C.fog_vertex='#ifdef USE_FOG\nvFogDepth=-mvPosition.z;vFogRay=(vec4(mvPosition.xyz,0.)*viewMatrix).xyz;\n#endif'
// The sky opposite the sun is darker at the horizon, by a share measured in every panorama; haze takes the same tone.
export const sideCode=`float skySide(vec3 d){vec2 a=d.xz/max(length(d.xz),.001),b=airData[0].xz/max(length(airData[0].xz),.001);return 1.-airData[4].x*(1.-smoothstep(-.35,.30,dot(a,b)));}`
export const fogCode=`
${sideCode}
float airNoise(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
#define AH(q) fract(sin(dot(q,vec2(127.1,311.7)))*43758.5453)
return mix(mix(AH(i),AH(i+vec2(1,0)),f.x),mix(AH(i+vec2(0,1)),AH(i+vec2(1,1)),f.x),f.y);}
// Shadows of drifting clouds, the same pattern for the near terrain and for the relief.
float cloudMask(vec2 p){vec2 q=p*.00058+airData[2].w*vec2(.0026,.0017)+vec2(3.7,1.9);float n=airNoise(q)*.52+airNoise(q*2.13+7.)*.27+airNoise(q*4.7+3.)*.14+airNoise(q*9.6)*.07;return smoothstep(.50,.60,n);}
// Returns inscattered light in rgb and transmittance in a.
vec4 airLight(vec3 ray,vec3 eye,vec3 tint,float density){
 float len=length(ray);vec3 dir=ray/max(len,.001);
 float k=airData[2].y,dy=dir.y*len*k;
 float low=airData[2].z*exp(-clamp((eye.y-airData[2].x)*k,-3.,30.))*len*(abs(dy)<.001?1.:(1.-exp(-clamp(dy,-20.,20.)))/dy);
 // The air thins out with distance in the same way for the road terrain and for the mountains, so their meeting line stays invisible.
 float od=density*len*mix(1.,.62,smoothstep(300.,1900.,len))+low;
 float hy=eye.y+ray.y;
 vec2 w=(eye.xz+ray.xz)*.0042+airData[2].w*vec2(.006,.0035);
 float ragged=airNoise(w)*.6+airNoise(w*2.7+4.)*.28+airNoise(w*7.1)*.12-.5;
 float cloud=smoothstep(airData[3].x-airData[3].y,airData[3].x+airData[3].y,hy+ragged*airData[3].y*3.1)*airData[3].z*smoothstep(60.,420.,len);
 float trans=exp(-od)*(1.-cloud);
 float mu=max(dot(dir,airData[0].xyz),0.);
 vec3 glow=airData[1].rgb*(pow(mu,5.)*.42+pow(mu,28.)*.8)*airData[0].w;
 vec3 sky=tint*mix(1.,1.16,smoothstep(-.05,.3,dir.y))*skySide(dir);
 return vec4((sky+glow*(1.-cloud*.7))*(1.-trans),trans);
}`
C.fog_pars_fragment='uniform vec4 airData['+(5+LAMPS*3)+'];\n#ifdef USE_FOG\nuniform vec3 fogColor;varying float vFogDepth;varying vec3 vFogRay;\n#ifdef FOG_EXP2\nuniform float fogDensity;\n#else\nuniform float fogNear,fogFar;\n#endif'+fogCode+'\n#endif'
C.fog_fragment=`#ifdef USE_FOG
#ifdef FOG_EXP2
 vec4 airL=airLight(vFogRay,cameraPosition,fogColor,fogDensity);
 #ifdef GLOWS
 gl_FragColor.rgb*=airL.a;
 #else
 gl_FragColor.rgb=gl_FragColor.rgb*airL.a+airL.rgb;
 #endif
#else
 gl_FragColor.rgb=mix(gl_FragColor.rgb,fogColor,smoothstep(fogNear,fogFar,vFogDepth));
#endif
#endif`

// --- sun shadows -----------------------------------------------------------------------
C.lights_pars_begin='float sunVisible=1.;\n'+C.lights_pars_begin
const taps=[8,6,5]
C.shadowmap_pars_fragment=C.shadowmap_pars_fragment.replace(/#endif\s*$/,`
 #if NUM_DIR_LIGHT_SHADOWS > 0
 float ignoise(vec2 p){return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));}
 ${taps.map((n,i)=>`
 #if NUM_DIR_LIGHT_SHADOWS > ${i}
 float sunTap${i}(vec3 c){
  float turn=ignoise(gl_FragCoord.xy+fract(shadowClock*.7548776662)*vec2(97.,61.))*6.2831853,sum=0.;
  vec2 px=directionalLightShadows[${i}].shadowRadius/directionalLightShadows[${i}].shadowMapSize;
  float z=c.z+directionalLightShadows[${i}].shadowBias;
  for(int j=0;j<${n};j++){
   float r=sqrt((float(j)+.5)/${n}.),a=float(j)*2.3999632+turn;
   sum+=step(z,unpackRGBAToDepth(texture2D(directionalShadowMap[${i}],c.xy+vec2(cos(a),sin(a))*r*px)));
  }
  return sum/${n}.;
 }
 #endif`).join('')}
 float sunShadow(){
  vec3 c;float e,v=1.,k=1.;
  ${taps.map((n,i)=>`
  #if NUM_DIR_LIGHT_SHADOWS > ${i}
  c=vDirectionalShadowCoord[${i}].xyz/vDirectionalShadowCoord[${i}].w;e=max(abs(c.x-.5),abs(c.y-.5));
  if(k>.001&&e<.492&&c.z<1.){float w=1.-smoothstep(.43,.49,e);v-=k*w*(1.-sunTap${i}(c));k*=1.-w;}
  #endif`).join('')}
  return v;
 }
 #endif
#endif`)
C.shadowmap_pars_fragment=C.shadowmap_pars_fragment.replace('#ifdef USE_SHADOWMAP','#define shadowClock airData[3].w\n#ifdef USE_SHADOWMAP')
// The noise clock travels in the free place of airData: one upload per program instead of two.
export const setClock=v=>{air[15]=v}
{
 const a=C.lights_fragment_begin,i=a.indexOf('#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )'),j=a.indexOf('#if ( NUM_RECT_AREA_LIGHTS')
 if(i<0||j<0)throw Error('three lights chunk')
 C.lights_fragment_begin=a.slice(0,i)+`
#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )
 DirectionalLight directionalLight=directionalLights[0];
 getDirectionalLightInfo(directionalLight,directLight);
 #if defined( USE_SHADOWMAP ) && NUM_DIR_LIGHT_SHADOWS > 0
 sunVisible=receiveShadow?sunShadow():1.;
 #ifdef USE_FOG
 if(airData[1].w>.001)sunVisible*=1.-.82*airData[1].w*cloudMask((cameraPosition+vFogRay).xz)*smoothstep(150.,560.,length(vFogRay));
 #endif
 #ifdef GRAZE
 // Ground almost parallel to the rays would only show the grain of the shadow map.
 sunVisible*=smoothstep(.015,.13,dot(nonPerturbedNormal,directionalLight.direction));
 #endif
 // Surfaces almost parallel to the rays would show the grain of the shadow map as hatching.
 directLight.color*=sunVisible*smoothstep(0.,.07,dot(nonPerturbedNormal,directionalLight.direction));
 #endif
 RE_Direct(directLight,geometryPosition,geometryNormal,geometryViewDir,geometryClearcoatNormal,material,reflectedLight);
 #pragma unroll_loop_start
 for ( int i = 1; i < NUM_DIR_LIGHTS; i ++ ) {
 #if UNROLLED_LOOP_INDEX >= NUM_DIR_LIGHT_SHADOWS
 directionalLight=directionalLights[ i ];getDirectionalLightInfo(directionalLight,directLight);
 RE_Direct(directLight,geometryPosition,geometryNormal,geometryViewDir,geometryClearcoatNormal,material,reflectedLight);
 #endif
 }
 #pragma unroll_loop_end
#endif
`+a.slice(j)
}

{
 const a=C.lights_fragment_maps,k='iblIrradiance += getIBLIrradiance( geometryNormal );'
 if(!a.includes(k))throw Error('three ibl chunk')
 C.lights_fragment_maps=a.replace(k,'')
}

// Lamps live in one world-space array: headlights, street poles, beacons. One upload serves every
// program and every camera, unlike per-light view-space uniforms.
export function setLamp(i,p,range,r,g,b,decay,dx=0,dy=0,dz=0,outer=-2,inner=0){
 // A lamp that is off keeps its place filled with zeros, so nothing is uploaded for it.
 if(!p){lamps.fill(0,i*12,i*12+12);return}
 lamps.set([p?.x??0,p?.y??0,p?.z??0,p?range:0,r,g,b,decay+Math.round(Math.max(0,inner)*1e4)*10,dx,dy,dz,outer],i*12)}
C.lights_fragment_begin=C.lights_fragment_begin.replace('#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )',`#ifdef RE_Direct
 for(int li=0;li<8;li++){
  vec4 la=airData[5+li*3];if(la.w<=0.)continue;
  vec3 lv=(viewMatrix*vec4(la.xyz,1.)).xyz-geometryPosition;float ld=length(lv);if(ld>=la.w)continue;
  vec4 lc=airData[6+li*3],lx=airData[7+li*3];float decay=mod(lc.w,10.),penumbra=floor(lc.w/10.)*1e-4,fall=ld/la.w;fall*=fall;fall=clamp(1.-fall*fall,0.,1.);
  float att=fall*fall/max(pow(ld,decay),.01);vec3 ldir=lv/ld;
  if(lx.w>-1.5){att*=smoothstep(lx.w,penumbra,dot(-ldir,(viewMatrix*vec4(lx.xyz,0.)).xyz));float rise=dot(-ldir,(viewMatrix*vec4(0.,1.,0.,0.)).xyz)-lx.y;att*=mix(.045,1.,smoothstep(.066,.046,rise));}
  if(att<1e-5)continue;
  directLight.color=lc.rgb*att;directLight.direction=ldir;directLight.visible=true;
  RE_Direct(directLight,geometryPosition,geometryNormal,geometryViewDir,geometryClearcoatNormal,material,reflectedLight);
 }
#endif
#if ( NUM_DIR_LIGHTS > 0 ) && defined( RE_Direct )`)
if(!C.lights_fragment_begin.includes('airData[5+li*3]'))throw Error('three lamp chunk')
// Closed interiors receive only the share of sky light that enters through the glass.
export const cabin=new Float32Array([.3])
T.ShaderLib.standard.uniforms.cabinLight={value:cabin};T.ShaderLib.physical.uniforms.cabinLight={value:cabin}
C.lights_pars_begin+='\n#ifdef INTERIOR\nuniform float cabinLight[1];\n#endif'
C.begin_vertex+='\n#ifdef INTERIOR\nvGrain=transformed;\n#endif'
C.uv_pars_vertex+='\n#ifdef INTERIOR\nvarying vec3 vGrain;\n#endif'
C.normal_pars_fragment+=`
#ifdef INTERIOR
varying vec3 vGrain;
float grainHash(vec3 p){p=fract(p*.1031);p+=dot(p,p.zyx+31.32);return fract((p.x+p.y)*p.z);}
float grainNoise(vec3 p){vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(mix(grainHash(i),grainHash(i+vec3(1,0,0)),f.x),mix(grainHash(i+vec3(0,1,0)),grainHash(i+vec3(1,1,0)),f.x),f.y),mix(mix(grainHash(i+vec3(0,0,1)),grainHash(i+vec3(1,0,1)),f.x),mix(grainHash(i+vec3(0,1,1)),grainHash(i+vec3(1,1,1)),f.x),f.y),f.z);}
#endif`
C.lights_fragment_end+='\n#ifdef INTERIOR\n{float iy=inverseTransformDirection(geometryNormal,viewMatrix).y;reflectedLight.indirectDiffuse*=vec3(1.20,1.02,.82)*cabinLight[0]*(.62+.45*clamp(iy+.35,0.,1.)+.60*smoothstep(-.15,.8,-iy)*smoothstep(2.45,2.80,vGrain.y));}reflectedLight.indirectSpecular*=.55;\n#endif'
// A single invalid pixel would spread through the mirror and reflection mip chains.
C.opaque_fragment=C.opaque_fragment.replace('gl_FragColor = vec4( outgoingLight, diffuseColor.a );','gl_FragColor=vec4(min(max(outgoingLight,vec3(0.)),vec3(160.)),clamp(diffuseColor.a,0.,1.));')
if(!C.opaque_fragment.includes('vec3(160.)'))throw Error('three opaque chunk')
// Packed surfaces: normal in RG, roughness in B. Depth is rebuilt, so plain normal maps keep working.
C.normal_fragment_maps=C.normal_fragment_maps.replace('mapN.xy *= normalScale;','mapN.xy*=normalScale;mapN.z=sqrt(max(.06,1.-dot(mapN.xy,mapN.xy)));')
C.roughnessmap_fragment+='\n#ifdef PACKED_ROUGH\nroughnessFactor*=texture2D(normalMap,vNormalMapUv).b;\n#endif'
