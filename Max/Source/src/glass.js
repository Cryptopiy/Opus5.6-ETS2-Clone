// Windscreen as a screen-space layer. Rays from the eye are intersected with the real glass plane,
// drops refract the finished frame, and every point knows how long ago a blade swept it.
import * as T from 'three'
const V=T.Vector3,M=T.Matrix4
export function createGlass(){
 const val=v=>({value:v}),u={cur:val(null),vel:val(null),tanH:val(new T.Vector2()),toGlass:val(new M()),clock:val(0),rain:val(0),film:val(0),phase:val(0),period:val(1),wiping:val(0),speed:val(0),dirt:val(null),cracks:val(null),broken:val(0),light:val(new T.Color(1,1,1)),sunG:val(new V(0,1,0)),sunC:val(new T.Color()),ext:val(new T.Vector2(1.1,.5)),piv:val(new V(-.94,.05,-.47))}
 const material=new T.ShaderMaterial({uniforms:u,depthTest:false,depthWrite:false,blending:T.NoBlending,vertexShader:'varying vec2 st;void main(){st=uv;gl_Position=vec4(position.xy,0.,1.);}',fragmentShader:`varying vec2 st;
 uniform sampler2D cur,vel,dirt,cracks;uniform vec2 tanH;uniform mat4 toGlass;uniform float clock,rain,film,phase,period,wiping,speed,broken;uniform vec3 light,sunG,sunC,piv;uniform vec2 ext;
 vec4 h4(vec2 p){vec4 q=vec4(dot(p,vec2(127.1,311.7)),dot(p,vec2(269.5,183.3)),dot(p,vec2(419.2,371.9)),dot(p,vec2(71.7,227.3)));return fract(sin(q)*43758.5453);}
 float since(vec2 p){
  if(wiping<.5)return 60.;float best=9.;
  for(int i=0;i<2;i++){vec2 q=p-vec2(i==0?piv.x:piv.y,piv.z);float r=length(q),a=atan(q.y,q.x);
   if(r<.12||r>.95||a<.02||a>1.30)continue;float f=acos(clamp(1.-(a-.031)/.630,-1.,1.))/6.2831853;
   best=min(best,min(fract(phase-f),fract(phase-1.+f))*period);}
  return best>8.?60.:best;}
 // One generation of beads: xy normal, z coverage, w rim.
 vec4 beads(vec2 p,float cell,float size,float dens,float t,float seed){
  vec2 g=p/cell,id=floor(g);vec4 o=vec4(0.);
  for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec2 c=id+vec2(x,y);vec4 h=h4(c+seed);if(h.z>dens)continue;
   float born=h.w*(.35+2.6*(1.-rain*.72)),age=t-born;if(age<0.)continue;
   vec2 q=(g-c-.18-.64*h.xy);q.y*=.82+.2*h.x;q+=.10*vec2(sin(q.y*9.+h.z*30.),sin(q.x*8.+h.w*30.))*step(.5,h.x);
   float r=size*(.35+.65*h.w*h.w)*smoothstep(0.,.07,age),d=length(q)/max(r,.001);if(d<1.){float k=1.-d*d;o=vec4(q/max(r,.001),smoothstep(0.,.25,k),smoothstep(.5,1.,d));}}
  return o;}
 void main(){
 vec3 col=texture2D(cur,st).rgb;vec3 ray=vec3((st*2.-1.)*tanH,-1.),o=(toGlass*vec4(0.,0.,0.,1.)).xyz,d=mat3(toGlass)*ray;
 float t=-o.z/d.z;vec2 p=(o+d*t).xy;float z=texture2D(vel,st).z,arm=1.-smoothstep(.12,.20,z-t);
 // The layer reaches one pixel over the trim: no bright line is left between the frame and the ceramic border.
 {vec2 e=1.25/vec2(textureSize(vel,0));z=max(max(z,max(texture2D(vel,st+vec2(e.x,0.)).z,texture2D(vel,st-vec2(e.x,0.)).z)),max(texture2D(vel,st+vec2(0.,e.y)).z,texture2D(vel,st-vec2(0.,e.y)).z));}
 if(t>0.&&abs(p.x)<ext.x&&abs(p.y)<ext.y&&z>t-.03){
  float age=since(p),wetness=film;vec2 bend=vec2(0.);float cover=0.,rim=0.;
  if(wetness>.01){
   float run=min(age,14.);vec2 w=p+vec2(0.,clock*mix(.0,.012,speed));
   vec4 a=beads(p,.030,.40,.30+.55*wetness,run,1.),b=beads(p,.0145,.42,.45+.45*wetness,run,7.),c=beads(p,.0075,.44,.5+.4*wetness,run,19.);
   // Heavy beads break loose, run down in town and creep upward in the airstream.
   vec2 g=vec2(p.x/.052,0.);float cid=floor(g.x);vec4 h=h4(vec2(cid,3.));float dir=mix(-1.,.75,smoothstep(.45,.95,speed)),yy=p.y*2.1+h.y*7.-dir*clock*(.10+.22*h.x)+.02*sin(clock*3.+h.z*20.);
   float cy=floor(yy);vec4 k=h4(vec2(cid,cy));float x0=(fract(g.x)-.5)-(k.x-.5)*.55+.10*sin(p.y*31.+k.z*20.);float yd=(fract(yy)-.5);
   if(k.w<wetness*.5&&run>.5){float dd=length(vec2(x0*.052,yd/2.1)*vec2(1.,.8))/.0085;if(dd<1.){a=vec4(vec2(x0*6.,yd*24.),smoothstep(0.,.25,1.-dd*dd),smoothstep(.5,1.,dd));}
    float tail=smoothstep(.10,.0,abs(x0))*smoothstep(0.,.1,-yd*dir)*smoothstep(.45,.05,-yd*dir);bend.x+=x0*tail*.9;cover=max(cover,tail*.28);}
   vec4 e=a.z>0.?a:b.z>0.?b:c;float near=e.z;bend+=e.xy*near;cover=max(cover,near);rim=e.w*near;
   // Smear left right behind the rubber.
   float sm=exp(-age*5.)*wetness*step(age,8.);vec2 q=p-vec2(p.x<piv.y?piv.x:piv.y,piv.z);float rr=length(q);bend+=normalize(q+1e-4)*sin(rr*420.+sin(rr*90.)*3.)*.05*sm;
   // The wiper stays a solid silhouette: beads neither break it up nor scatter it around.
   cover*=1.-arm;sm*=1.-arm;
   vec2 uv=st-bend*vec2(.020,.034)*(1.+.4*cover);if(texture2D(vel,clamp(uv,.002,.998)).z-t<.16)uv=st;
   vec3 refr=texture2D(cur,clamp(uv,.002,.998)).rgb;
   if(cover>.01){refr=mix(refr,refr*.62+light*.10,rim*.8);refr+=light*.34*smoothstep(.80,.95,dot(normalize(vec3(-e.xy,.7)),normalize(vec3(-.35,.62,.70))))*near;}
   col=mix(col,refr,clamp(cover*1.4+sm*.8,0.,1.));
   col=mix(col,(texture2D(cur,st+vec2(.004,.002)).rgb+texture2D(cur,st-vec2(.003,.004)).rgb)*.5,(1.-exp(-min(run,3.)*.25))*.25*wetness);
  }
  vec4 dt=texture2D(dirt,p/ext*.5+.5);vec3 dc=pow(dt.rgb,vec3(2.2));float glare=pow(max(dot(normalize(d),sunG),0.),6.);
  col=mix(col,dc*(light*.75+sunC*(.02+glare*.16)),mix(clamp(dt.a*(.72+glare*.45),0.,.985),1.,smoothstep(.86,.97,dt.a)));
  if(broken>.5){vec4 ck=texture2D(cracks,p/ext*.5+.5);vec2 gx=vec2(dFdx(ck.a),dFdy(ck.a));vec3 sh=texture2D(cur,clamp(st+gx*.03,.0,1.)).rgb;col=mix(sh,pow(ck.rgb,vec3(2.2))*(light*1.1+sunC*.06),ck.a*.9);}
 }
 gl_FragColor=vec4(col,1.);}`})
 const inv=new M()
 return {material,update(k,cab,camera,pipe,weather){
  const s=cab.screen;u.vel.value=pipe.vel.texture;u.tanH.value.set(1/camera.projectionMatrix.elements[0],1/camera.projectionMatrix.elements[5])
  s.glass.updateWorldMatrix(true,false);u.toGlass.value.copy(inv.copy(s.glass.matrixWorld).invert()).multiply(camera.matrixWorld)
  const wet=k.rain*(1-(k.tunnel||0));u.film.value+=(Math.min(1,wet*1.35)-u.film.value)*Math.min(1,wet>u.film.value?.03:.006)
  if(k.fresh){u.film.value=Math.min(1,wet*1.35);k.fresh=false}
  u.clock.value=k.time%600;u.rain.value=Math.max(k.rain,.2);u.phase.value=s.wipe.phase;u.period.value=s.wipe.period;u.wiping.value=+(k.wipers||s.wipe.phase>0);u.speed.value=Math.min(1,Math.abs(k.speed)/22)
  u.dirt.value=s.dirt;u.ext.value.set(...s.ext);u.piv.value.set(...s.pivots);u.cracks.value=s.cracks;u.broken.value=+(k.crush>.09);u.light.value.copy(weather.u.skyUp.value).multiplyScalar(1.1).addScalar(.012)
  u.sunG.value.copy(weather.u.sun.value).transformDirection(inv);u.sunC.value.copy(weather.u.sunColor.value).multiplyScalar(weather.u.disc.value*(1-(k.tunnel||0)))
 }}
}
