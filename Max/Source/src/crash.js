// Impact dynamics of the proving ground. The front bumper is five crushable cells; each cell yields
// against the concrete with a hardening force, so speed, overlap and angle give different damage.
import {pos,yaw,wrap,clamp} from './path.js'
import * as T from 'three'
const {sin,cos,abs,min,max,exp,sign,PI}=Math
export const WALL=15730,HITS=[30,60,90],BLOWS=[{name:'Лоб',x:0,a:0},{name:'Смещение 40 %',x:6.05,a:0},{name:'Угол 15°',x:0,a:.262},{name:'Касательно 30°',x:2,a:-1.05}]
export const crushData=new Float32Array(12),toTractor=new Float32Array(16)
toTractor[0]=toTractor[5]=toTractor[10]=toTractor[15]=1
const CELLS=[-1.12,-.56,0,.56,1.12],NOSE=-1.42
for(const n of ['standard','physical','basic'])Object.assign(T.ShaderLib[n].uniforms,{crushData:{value:crushData},toTractor:{value:toTractor}})
T.ShaderChunk.uv_pars_vertex+='\n#ifdef CRUSH\nuniform float crushData[12];uniform mat4 toTractor;varying float vCrumple;\n#ifdef INTERIOR\n#define CRUMPLE .060\n#else\n#define CRUMPLE .115\n#endif\n#endif'
T.ShaderChunk.begin_vertex+=`
#ifdef CRUSH
vCrumple=0.;
if(crushData[5]>.5){
 #ifdef USE_INSTANCING
 mat4 cm=modelMatrix*instanceMatrix;
 #else
 mat4 cm=modelMatrix;
 #endif
 vec3 l=(toTractor*(cm*vec4(transformed,1.))).xyz,l0=l;
 float cu=clamp((l.x+1.12)/.56,0.,3.999),cf=fract(cu);int ci=int(cu);
 float cd=(ci==0?mix(crushData[0],crushData[1],cf):ci==1?mix(crushData[1],crushData[2],cf):ci==2?mix(crushData[2],crushData[3],cf):mix(crushData[3],crushData[4],cf))*(crushData[6]>.5?mix(1.,.55,smoothstep(2.5,3.2,l.y)):mix(1.,.18,smoothstep(1.0,2.0,l.y)));
 float z0=l.z+1.55,D=cd*1.7+.28;
 if(cd>.012&&z0<D){float q=clamp(z0/D,0.,1.),amp=min(cd,.85)*CRUMPLE*(1.-q*q);
  l.z=-1.55+cd+(D-cd)*pow(q,1.25)+min(z0,0.)*.55;
  l.x+=amp*sin(l0.y*8.3+l0.z*21.)+sign(l0.x)*cd*.20*q*(1.-q)*2.;l.y+=amp*.9*sin(l0.x*10.7+l0.z*17.+l0.y*4.)-cd*.05*(1.-q);l.z+=amp*.7*sin(l0.x*13.+l0.y*11.);
  vCrumple=clamp(cd*2.2*(1.-q),0.,1.);
  mat3 cr=mat3(cm);vec3 dw=transpose(mat3(toTractor))*(l-l0);transformed+=vec3(dot(cr[0],dw)/dot(cr[0],cr[0]),dot(cr[1],dw)/dot(cr[1],cr[1]),dot(cr[2],dw)/dot(cr[2],cr[2]));}
}
#endif`
T.ShaderChunk.normal_pars_fragment+='\n#ifdef CRUSH\nvarying float vCrumple;\n#endif'
T.ShaderChunk.normal_fragment_maps+='\n#ifdef CRUSH\nif(vCrumple>.02){vec3 fn=normalize(cross(dFdx(vViewPosition),dFdy(vViewPosition)));if(dot(fn,vViewPosition)<0.)fn=-fn;\n#ifdef INTERIOR\nnormal=normalize(mix(normal,fn,vCrumple*.22));\n#else\nnormal=normalize(mix(normal,fn,vCrumple*.85));\n#endif\n}\n#endif'
export const body={on:false}
export function wallPose(kind){
 const b=BLOWS[kind]??BLOWS[0],p=pos(WALL,b.x===0?5.75:b.x===6.05?11.68:9.0,0);return {p,a:yaw(WALL)+b.a,half:4.85}
}
// World frame: x right, forward is −Z at zero heading.
export function begin(k,kind){
 const w=wallPose(kind),h=k.heading,f=[-sin(h),-cos(h)],p=pos(k.s,k.x)
 Object.assign(body,{on:true,kind,x:p.x,z:p.z,h,vx:f[0]*k.speed,vz:f[1]*k.speed,w:0,tr:k.trailer,tw:0,cells:[0,0,0,0,0],wall:{x:w.p.x,z:w.p.z,nx:sin(w.a),nz:cos(w.a),half:w.half},pitch:0,pv:0,roll:0,rv:0,heave:0,hv:0,tp:0,tpv:0,cab:0,cv:0,peak:0,t:0,rest:0,dec:0})
 k.impact=abs(k.speed)
}
const M=33500,I=2.6e5,MT=24500,FY=1.72e6
export function step(k,dt){
 if(!body.on)return
 const b=body,n=max(1,Math.ceil(dt/.0011)),d=dt/n,w=b.wall
 for(let i=0;i<n;i++){
  const c=cos(b.h),s=sin(b.h);let fx=0,fz=0,tq=0
  CELLS.forEach((cx,j)=>{
   const lz=NOSE+b.cells[j],rx=cx*c+lz*s,rz=-cx*s+lz*c,px=b.x+rx,pz=b.z+rz,dx=px-w.x,dz=pz-w.z,gap=dx*w.nx+dz*w.nz,along=dx*w.nz-dz*w.nx
   if(gap>0||gap<-2.2||abs(along)>w.half)return
   const vx=b.vx+b.w*rz,vz=b.vz-b.w*rx,vn=vx*w.nx+vz*w.nz,vt=vx*w.nz-vz*w.nx
   const deep=b.cells[j],yieldF=FY*(1+2.6*(deep/1.25)**2),F=vn<0?min(yieldF,-gap*3.2e7):max(0,min(yieldF*.18,-gap*2.4e6))
   if(vn<0&&-gap*3.2e7>yieldF)b.cells[j]=min(1.75,deep+max(0,-gap-yieldF/3.2e7)*max(.2,abs(w.nx*s+w.nz*c)))
   const fr=-sign(vt)*min(abs(vt)*2e5,F*.42),X=w.nx*F+w.nz*fr,Z=w.nz*F-w.nx*fr;fx+=X;fz+=Z;tq+=rz*X-rx*Z
  })
  // Neighbouring cells drag each other along.
  for(let j=1;j<5;j++){const g=b.cells[j]-b.cells[j-1];if(abs(g)>.42){if(g>0)b.cells[j-1]+=(g-.42)*.5;else b.cells[j]+=(-g-.42)*.5}}
  // The semitrailer keeps pushing through the fifth wheel.
  const ax=fx/M,az=fz/M,dec=-(ax*-s+az*-c),art=b.h-b.tr;tq+=clamp(dec,0,260)*MT*sin(art)*3.65*.5
  const speed=Math.hypot(b.vx,b.vz),slide=min(speed,5.6*d);if(speed>.001){b.vx-=b.vx/speed*slide;b.vz-=b.vz/speed*slide}
  const side=b.vx*c-b.vz*s;b.vx-=side*c*min(1,3.2*d);b.vz+=side*s*min(1,3.2*d)
  b.vx+=ax*d;b.vz+=az*d;b.w+=tq/I*d;b.w*=exp(-d*(speed<1?6:1.6));b.x+=b.vx*d;b.z+=b.vz*d;b.h+=b.w*d
  // Guard rails on both sides stop a sliding combination.
  const axis=w.x-(b.kind===3?9:b.kind===1?11.68:5.75),rx=b.x-axis;if(rx>9.55||rx<1.5){const out=rx>9.55?1:-1;b.x=axis+(out>0?9.55:1.5);if(b.vx*out>0){b.w-=b.vx*.10;b.vx*=-.12;b.vz*=.985}}
  const kick=clamp(dec,-20,240);b.tw+=(sin(b.h-b.tr)*(speed*speed/8.3*.12+min(kick,60)*.018)-b.tw*2.4)*d;b.tr+=b.tw*d+sin(b.h-b.tr)*(-b.vx*s-b.vz*c)*d/8.3
  b.tr=clamp(b.tr,b.h-1.15,b.h+1.15)
  b.pv+=(kick*.030-b.pitch*96-b.pv*7)*d;b.pitch+=b.pv*d;b.rv+=((ax*c-az*s)*.018-b.roll*70-b.rv*6)*d;b.roll+=b.rv*d
  b.hv+=(-kick*.012-b.heave*120-b.hv*8)*d;b.heave+=b.hv*d;b.tpv+=(kick*.022-b.tp*52-b.tpv*4.4)*d;b.tp=max(-.01,b.tp+b.tpv*d);b.cv+=(kick*.075-b.cab*180-b.cv*9)*d;b.cab=clamp(b.cab+b.cv*d,-.1,.34);b.peak=max(b.peak,dec);b.dec=dec
 }
 b.t+=dt;b.rest=Math.hypot(b.vx,b.vz)<.12?b.rest+dt:0
 k.heading=b.h;k.trailer=b.tr;k.speed=0;k.crush=max(...b.cells)
}
export function publish(matrix){
 const worn=!body.on&&damage.some(v=>v>.004);crushData[5]=+(body.on||worn);crushData[6]=+(body.on||tall);if(!body.on&&!worn)return
 crushData.set(body.on?body.cells:damage,0);toTractor.set(matrix.clone().invert().elements)
}
export function clear(){body.on=false;crushData.fill(0);heal();for(const n in sus)sus[n]=0}
// --- collisions on the open road: damage stays on the bumper while the trip goes on ------------
export const damage=[0,0,0,0,0],TRAILER_MASS=[24500,27000,23000,29500]
export function bump(k,c,rel,dx,width,trailer=0,m=1500){
 const MT2=8200+TRAILER_MASS[trailer],mu=m/(m+MT2),E=.5*m*MT2/(m+MT2)*rel*rel,hit=CELLS.map((x,j)=>abs(x-dx)<width/2+.28?j:-1).filter(j=>j>=0)
 const old=k.speed,away=sign(dx||.3),deep=min(.95,E*.80/(FY*max(1,hit.length)*.8))
 for(const j of hit)damage[j]=min(1.15,max(damage[j],deep*(1-.25*abs(CELLS[j]-dx)))+damage[j]*.25*+(deep>.05))
 if(m>5000&&deep>.10)tall=true
 k.speed-=rel*mu*1.12;k.heading+=away*rel*mu*.02*abs(dx);k.crush=max(...damage)*(tall?1:.45)
 // The struck car folds on the side that was hit, deeper where the bumper overlaps it.
 const face=c.hit?(cos(c.hit.yaw)>0===c.dir>0?1:0):c.dir>0?1:0,old2=c.crush??[0,0,0],give=min(1.15,E*.62/(m>5000?1.4e6:2.3e5));c.crush=face?[old2[0],min(1.2,max(old2[1],give)+old2[1]*.25),0]:[min(1.2,max(old2[0],give)+old2[0]*.25),old2[1],0];c.crush[2]=clamp(-dx*c.dir*.9,-1,1)
 const vs=(c.hit?c.hit.vs:c.dir*c.speed)+rel*(1-mu)*1.12
 c.hit={vs,vx:away*min(7,rel*.10+abs(dx)*rel*.12)*min(1,3000/m+.15),w:away*c.dir*min(5,rel*.16)*min(1,2600/m+.1),yaw:c.hit?.yaw??0,t:0,power:min(1,rel/22)}
 k.thud={t:k.time,power:min(1,.15+rel*(m/3000+.4)/26)};k.jolt=min(1,abs(old-k.speed)*.4+rel*.02)
}
let tall=false
export function heal(){damage.fill(0);tall=false}
// Two spring-damper sets: driver's cab on its own suspension and the loaded body of the semitrailer.
export const sus={p:0,pv:0,r:0,rv:0,h:0,hv:0,tp:0,tpv:0,tr:0,trv:0}
export function suspend(k,dt,lateral,rough){
 const n=max(1,Math.ceil(dt/.008)),d=dt/n,a=clamp(k.accel||0,-9,5),spring=(x,v,w,z,goal)=>v+((goal-x)*w*w-2*z*w*v)*d
 for(let i=0;i<n;i++){
  const road=rough*(sin(k.s*1.37)*.5+sin(k.s*3.1+1)*.3+sin(k.s*.53)*.6)*min(1,abs(k.speed)/18)
  sus.pv=spring(sus.p,sus.pv,8.2,.24,a*.0062);sus.p+=sus.pv*d;sus.rv=spring(sus.r,sus.rv,6.8,.22,lateral*.0105+road*.004);sus.r+=sus.rv*d
  sus.hv=spring(sus.h,sus.hv,9.5,.26,road*.012);sus.h+=sus.hv*d;sus.tpv=spring(sus.tp,sus.tpv,5.6,.2,a*.0016+road*.0012);sus.tp+=sus.tpv*d;sus.trv=spring(sus.tr,sus.trv,4.3,.16,lateral*.0125+road*.0035);sus.tr+=sus.trv*d
 }
}
