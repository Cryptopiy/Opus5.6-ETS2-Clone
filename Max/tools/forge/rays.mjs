// Worker pool for ray casting against a shared hierarchy: occlusion, visibility and shadows.
import {Worker,isMainThread,parentPort,workerData} from 'node:worker_threads'
import {fileURLToPath} from 'node:url'
import {Bvh,DIRS} from './mesh.mjs'
const {abs,min,max,sqrt,hypot,cos,sin}=Math,SIZE=512
const share=a=>{const b=new SharedArrayBuffer(max(4,a.byteLength)),c=new a.constructor(b,0,a.length);c.set(a);return c}
if(!isMainThread&&workerData?.rays){
 parentPort.on('message',({bvh,job})=>{
  const T=Object.create(Bvh.prototype);Object.assign(T,bvh,{st:new Int32Array(256)});const next=new Int32Array(job.next)
  for(;;){const a=Atomics.add(next,0,SIZE);if(a>=job.n)break;work(T,job,a,min(job.n,a+SIZE))}
  parentPort.postMessage(1)
 })
}
function basis(nx,ny,nz){const a=abs(ny)>.9?[1,0,0]:[0,1,0];let x=a[1]*nz-a[2]*ny,y=a[2]*nx-a[0]*nz,z=a[0]*ny-a[1]*nx;const l=hypot(x,y,z)||1;x/=l;y/=l;z/=l;return [x,y,z,ny*z-nz*y,nz*x-nx*z,nx*y-ny*x]}
function work(T,j,from,to){
 if(j.kind==='cast'){for(let i=from;i<to;i++){if(j.skip&&j.skip[i]){j.out[i]=0;continue}j.out[i]=T.cast(j.o[i*3],j.o[i*3+1],j.o[i*3+2],j.d[0],j.d[1],j.d[2],j.far)}return}
 if(j.kind==='ao'){
  for(let i=from;i<to;i++){
   const n0=j.nor[i*3],n1=j.nor[i*3+1],n2=j.nor[i*3+2],B=basis(n0,n1,n2),px=j.pos[i*3]+n0*j.eps,py=j.pos[i*3+1]+n1*j.eps,pz=j.pos[i*3+2]+n2*j.eps,turn=(i*.618034%1)*6.2832,c=cos(turn),s=sin(turn);let sum=0
   for(const d of DIRS){const u=d[0]*c-d[1]*s,v=d[0]*s+d[1]*c,w=d[2],dx=B[0]*u+B[3]*v+n0*w+1e-9,dy=B[1]*u+B[4]*v+n1*w+1e-9,dz=B[2]*u+B[5]*v+n2*w+1e-9;let t=T.cast(px,py,pz,dx,dy,dz,j.reach);if(j.ground!==null&&dy<-.02)t=min(t,max(0,(py-j.ground)/-dy));sum+=t>=j.reach?1:t/j.reach}
   j.out[i]=(sum/DIRS.length)**j.power
  }return}
 // Faces: is there any straight way out from four points of the triangle?
 const W=[[1/3,1/3,1/3],[.62,.19,.19],[.19,.62,.19],[.19,.19,.62],[.97,.015,.015],[.015,.97,.015],[.015,.015,.97]]
 for(let f=from;f<to;f++){
  const a=j.idx[f*3]*3,b=j.idx[f*3+1]*3,c=j.idx[f*3+2]*3,P=j.pos;let nx=(P[b+1]-P[a+1])*(P[c+2]-P[a+2])-(P[b+2]-P[a+2])*(P[c+1]-P[a+1]),ny=(P[b+2]-P[a+2])*(P[c]-P[a])-(P[b]-P[a])*(P[c+2]-P[a+2]),nz=(P[b]-P[a])*(P[c+1]-P[a+1])-(P[b+1]-P[a+1])*(P[c]-P[a]);const l=hypot(nx,ny,nz)||1;nx/=l;ny/=l;nz/=l;const B=basis(nx,ny,nz);let open=0
  for(let q=0;q<7&&!open;q++){const w=W[q],px=P[a]*w[0]+P[b]*w[1]+P[c]*w[2]+nx*j.eps,py=P[a+1]*w[0]+P[b+1]*w[1]+P[c+1]*w[2]+ny*j.eps,pz=P[a+2]*w[0]+P[b+2]*w[1]+P[c+2]*w[2]+nz*j.eps,turn=((f+q*.31)*.618034%1)*6.2832,cc=cos(turn),s=sin(turn)
   for(let k=0;k<DIRS.length;k++){const d=DIRS[(k*7)%DIRS.length],u=d[0]*cc-d[1]*s,v=d[0]*s+d[1]*cc;if(T.cast(px,py,pz,B[0]*u+B[3]*v+nx*d[2]+1e-9,B[1]*u+B[4]*v+ny*d[2]+1e-9,B[2]*u+B[5]*v+nz*d[2]+1e-9,25)>=25){open=1;break}}}
  j.out[f]=open
 }
}
let team=null
export function crew(n=+(process.env.RAYS??4)){return team??=Array.from({length:n},()=>new Worker(fileURLToPath(import.meta.url),{workerData:{rays:true}}).setMaxListeners(0))}
export function dismiss(){team?.forEach(w=>w.terminate());team=null}
export class Rays{
 constructor(meshes){const b=new Bvh(meshes);this.bvh={t:share(b.t),b:share(b.b),n:share(b.n),id:share(b.id)}}
 run(job){job.next=new SharedArrayBuffer(4);return Promise.all(crew().map(w=>new Promise((ok,no)=>{w.removeAllListeners();w.once('message',ok);w.once('error',no);w.postMessage({bvh:this.bvh,job})}))).then(()=>job.out)}
 cast(o,d,far,skip=null){return this.run({kind:'cast',o:share(o),d,far,n:o.length/3,skip:skip&&share(skip),out:new Float32Array(new SharedArrayBuffer(max(4,o.length/3*4)))})}
 ao(m,{reach=.7,power=1,ground=null,eps=.0025}={}){const n=m.pos.length/3;return this.run({kind:'ao',pos:share(m.pos),nor:share(m.nor),n,reach,power,ground,eps,out:new Float32Array(new SharedArrayBuffer(max(4,n*4)))})}
 open(m,eps=.002){const n=m.idx.length/3;return this.run({kind:'open',pos:share(m.pos),idx:share(m.idx),n,eps,out:new Uint8Array(new SharedArrayBuffer(max(4,n)))})}
}
