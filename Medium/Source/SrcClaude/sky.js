// Небо из HDR-панорам Poly Haven, окружение для отражений, солнце, облачность
import {T,S,R,tex,V,gFog,gSun,gSunC,gMisc,suns,mix,clamp,pi,fogFn,exp,sin} from './core.js'
const names=['kloofendal_43d_clear','kloofendal_48d_partly_cloudy','kloofendal_overcast','qwantani_sunset','qwantani_night'],sunU=[.6005,.5951,.5819,.6,.7828]
const maps=names.map(n=>['','_m'].map(k=>{let m=tex('sky_'+n+k+'.webp',1,1,false);m.wrapT=T.ClampToEdgeWrapping;m.generateMipmaps=false;m.minFilter=T.LinearFilter;return m}))
const U={a:{value:null},b:{value:null},rot:{value:0},gain:{value:1},tint:{value:new T.Color()},haze:{value:S.fog.color},hazeH:{value:.1},disc:{value:0},gSun:{value:gSun},gSunC:{value:gSunC},gFog:{value:gFog},ground:{value:new T.Color()},env:{value:0},flash:{value:0},t:{value:0},cover:{value:0}}
const frag=`varying vec3 d;uniform sampler2D a,b;uniform float rot,gain,hazeH,disc,env,flash,t,cover;uniform vec3 tint,haze,ground;uniform vec4 gSun,gSunC,gFog;
void main(){vec3 v=normalize(d);float el=asin(clamp(v.y,-1.,1.));vec2 p=vec2(fract(atan(v.z,v.x)*.15915494+.5+rot),1.-(1.5707963-max(el,-.02))/(3.14159265*.53));
 vec3 s=textureLod(a,p,0.).rgb*textureLod(b,p,0.).r;s=s*s*8.*gain*tint;
 float g=max(dot(v,gSun.xyz),0.);vec3 f=haze+gSunC.rgb*gFog.w*(pow(g,6.)*.5+pow(g,40.)*.9);
 vec3 c=mix(f,s,smoothstep(0.,1.,clamp(v.y/hazeH,0.,1.)));
 c+=disc*gSunC.rgb*(smoothstep(.99985,.99993,g)*120.+pow(g,900.)*1.6);c+=flash*vec3(.5,.6,.8)*(.35+.65*smoothstep(0.,.5,v.y));
 if(env>.5){c=min(c,vec3(9.));c=mix(ground,c,smoothstep(-.06,.02,v.y));}
 gl_FragColor=vec4(c,1.);}`
const m=new T.ShaderMaterial({side:T.BackSide,depthWrite:false,depthTest:true,uniforms:U,vertexShader:`varying vec3 d;void main(){d=position;gl_Position=projectionMatrix*vec4(mat3(viewMatrix)*d,1.);gl_Position.z=gl_Position.w*.9999999;}`,fragmentShader:frag})
export const dome=new T.Mesh(new T.SphereGeometry(100,48,32),m);dome.frustumCulled=false;dome.renderOrder=900;S.add(dome)
const pm=new T.PMREMGenerator(R),es=new T.Scene(),em=m.clone();em.uniforms={...U,env:{value:1},disc:{value:0}};em.depthTest=false
const ed=new T.Mesh(dome.geometry,em);ed.frustumCulled=false;es.add(ed);let envRT,key=''
export const sunDir=V()
// погода 0–7, свет 0 день 1 закат 2 ночь 3 рассвет
export const W=[ // небо,усиление,солнце,туман(плотность),высота тумана,сияние,дымка неба
 {s:0,g:1.02,sun:9.2,f:.000085,h:700,b:.10,z:.16},{s:1,g:1.15,sun:8.4,f:.000105,h:700,b:.10,z:.2},{s:2,g:.92,sun:.5,f:.00024,h:420,b:.02,z:.3},{s:2,g:.85,sun:.35,f:.0150,h:70,b:.02,z:1.6},
 {s:2,g:.62,sun:.25,f:.0006,h:260,b:.01,z:.6},{s:2,g:.36,sun:.12,f:.00115,h:220,b:0,z:.75},{s:2,g:.8,sun:.3,f:.0030,h:260,b:0,z:.9},{s:3,g:.8,sun:5,f:.00065,h:120,b:.3,z:.35}]
const H=[{az:[-.62,.40],el:42},{az:[.33,-1],el:8.5},{az:[-.5,-.8],el:38},{az:[-.42,-1],el:11}]
export const st={dark:false,dusk:false,cloud:false}
export function sky(weather,hour,zone,inside,flash,t){
 let w=W[weather],dark=hour==2,dusk=hour==1||hour==3,cloud=weather>=2&&weather<7,n=dark?4:dusk&&!cloud?3:w.s,h=H[hour]
 Object.assign(st,{dark,dusk,cloud})
 let e=h.el*pi/180,l=Math.hypot(...h.az);sunDir.set(h.az[0]/l*Math.cos(e),sin(e),h.az[1]/l*Math.cos(e))
 let az=Math.atan2(sunDir.z,sunDir.x)/2/pi+.5
 U.a.value=maps[n][0];U.b.value=maps[n][1];U.rot.value=sunU[n]-az+t*.00035
 U.gain.value=w.g*(dark?(cloud?.012:.0055):dusk&&cloud?.55:1);U.tint.value.setRGB(1,1,1);if(dark)U.tint.value.setRGB(.55,.75,1.35);else if(dusk&&cloud)U.tint.value.setRGB(1.12,.94,.82)
 let sc=dark?[.075,.1,.16]:dusk?[1,.56,.27]:cloud?[1,1,1]:[1,.93,.82],si=dark?1:dusk?(cloud?w.sun:7.2):w.sun
 gSunC.set(sc[0]*si,sc[1]*si,sc[2]*si,1);gSun.set(sunDir.x,sunDir.y,sunDir.z,gSun.w);U.disc.value=cloud||dark?0:1
 let f=dark?(cloud?[.007,.0085,.012]:[.006,.0085,.0145]):dusk?(cloud?[.42,.36,.33]:[1.05,.66,.42]):cloud?[.66,.72,.78]:[.52,.66,.86],k=cloud?(dark?1:w.g*.98):dusk?.85:1
 S.fog.color.setRGB(f[0]*k,f[1]*k,f[2]*k);if(flash)S.fog.color.addScalar(flash*.22)
 gFog.set(w.f*(dusk&&!cloud?2.6:1),0,w.h,dark?0:w.b*(dusk&&!cloud?1.3:1)/3);U.hazeH.value=w.z*(dusk&&!cloud?.9:1);U.flash.value=flash
 let gc=[[.085,.09,.065],[.09,.1,.09],[.1,.105,.08],[.1,.095,.075],[.12,.12,.115]][zone],ir=(dark?.02:cloud?w.g*1.7:dusk?1.1:2.9);U.ground.value.setRGB(gc[0]*ir,gc[1]*ir,gc[2]*ir)
 suns.forEach(l=>{l.color.setRGB(...sc);l.intensity=si*(1-inside)})
 let kk=[weather,hour,zone].join();if(kk!=key&&maps[n].every(m=>m.image)){key=kk;let r=pm.fromScene(es,0,.1,200);S.environment=r.texture;envRT?.dispose();envRT=r}
 S.environmentIntensity=(1-inside*.965)*(1+flash*2.2)
}
export const invalidate=()=>key=''
