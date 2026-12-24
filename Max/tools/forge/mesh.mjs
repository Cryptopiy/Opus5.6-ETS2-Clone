// Meshes for the forge: simplified solids, turned and swept parts, surface seams and decals,
// weighted normals, ray traced occlusion and hidden face removal.
import path from 'node:path'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {contour,grad,land} from './sdf.mjs'
export const ROOT=path.dirname(path.dirname(path.dirname(fileURLToPath(import.meta.url))))
const {MeshoptSimplifier:MS}=await import(pathToFileURL(ROOT+'/tmp/claude/js/node_modules/meshoptimizer/meshopt_simplifier.js'))
await MS.ready
const {abs,min,max,sqrt,hypot,cos,sin,PI,floor,acos}=Math
const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]],cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],norm=a=>{const l=hypot(...a)||1;return [a[0]/l,a[1]/l,a[2]/l]},dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
function compact(m){
 const n=m.pos.length/3,map=new Int32Array(n).fill(-1),pos=[],nor=[],idx=new Uint32Array(m.idx.length);let k=0
 for(let i=0;i<m.idx.length;i++){const v=m.idx[i];if(map[v]<0){map[v]=k++;pos.push(m.pos[v*3],m.pos[v*3+1],m.pos[v*3+2]);nor.push(m.nor[v*3],m.nor[v*3+1],m.nor[v*3+2])}idx[i]=map[v]}
 return {pos:Float32Array.from(pos),nor:Float32Array.from(nor),idx}
}
export function simplify(m,err,ratio=0){
 if(!m.idx.length)return m
 const [idx]=MS.simplifyWithAttributes(m.idx,m.pos,3,m.nor,3,[.022,.022,.022],null,Math.floor(m.idx.length*ratio/3)*3,err,['ErrorAbsolute'])
 return compact({...m,idx})
}
// Split long edges so that a panel can crumple; new points land on the solid.
export function refine(m,limit,node=null,rounds=7){
 let {pos,nor,idx}=m;pos=Array.from(pos);nor=Array.from(nor);idx=Array.from(idx)
 for(let r=0;r<rounds;r++){
  const mid=new Map(),out=[];let any=false
  const cut=(a,b)=>{const k=a<b?a*4194304+b:b*4194304+a;if(mid.has(k))return mid.get(k);const x=(pos[a*3]+pos[b*3])/2,y=(pos[a*3+1]+pos[b*3+1])/2,z=(pos[a*3+2]+pos[b*3+2])/2,L=limit(x,y,z),l=hypot(pos[a*3]-pos[b*3],pos[a*3+1]-pos[b*3+1],pos[a*3+2]-pos[b*3+2]);let v=-1
   if(l>L){v=pos.length/3;pos.push(x,y,z);nor.push(...norm([nor[a*3]+nor[b*3],nor[a*3+1]+nor[b*3+1],nor[a*3+2]+nor[b*3+2]]));any=true}mid.set(k,v);return v}
  for(let i=0;i<idx.length;i+=3){
   const a=idx[i],b=idx[i+1],c=idx[i+2],x=cut(a,b),y=cut(b,c),z=cut(c,a),n=(x>=0)+(y>=0)+(z>=0)
   if(!n)out.push(a,b,c)
   else if(n===3)out.push(a,x,z,x,b,y,z,y,c,x,y,z)
   else if(n===1){if(x>=0)out.push(a,x,c,x,b,c);else if(y>=0)out.push(b,y,a,y,c,a);else out.push(c,z,b,z,a,b)}
   else if(x<0)out.push(c,z,y,z,a,b,z,b,y);else if(y<0)out.push(a,x,z,x,b,c,x,c,z);else out.push(b,y,x,y,c,a,y,a,x)
  }
  idx=out;if(!any)break
 }
 return {pos:Float32Array.from(pos),nor:Float32Array.from(nor),idx:Uint32Array.from(idx)}
}
// Corner normals: the solid's own gradient where a face follows it, area weighted groups at edges.
export function shade(m,soft=38,node=null,base=null){
 const {pos,nor,idx}=m,F=idx.length/3,V=pos.length/3,fn=new Float32Array(F*3),fa=new Float32Array(F),start=new Int32Array(V+1),list=new Int32Array(F*3),lim=cos(soft*PI/180)
 for(let f=0;f<F;f++){const a=idx[f*3]*3,b=idx[f*3+1]*3,c=idx[f*3+2]*3,ux=pos[b]-pos[a],uy=pos[b+1]-pos[a+1],uz=pos[b+2]-pos[a+2],vx=pos[c]-pos[a],vy=pos[c+1]-pos[a+1],vz=pos[c+2]-pos[a+2],x=uy*vz-uz*vy,y=uz*vx-ux*vz,z=ux*vy-uy*vx,l=hypot(x,y,z)||1e-20;fn[f*3]=x/l;fn[f*3+1]=y/l;fn[f*3+2]=z/l;fa[f]=l;for(let k=0;k<3;k++)start[idx[f*3+k]+1]++}
 for(let i=0;i<V;i++)start[i+1]+=start[i];const fill=start.slice()
 for(let f=0;f<F;f++)for(let k=0;k<3;k++)list[fill[idx[f*3+k]]++]=f
 const P=[],N=[],I=new Uint32Array(idx.length),seen=new Map()
 for(let f=0;f<F;f++)for(let k=0;k<3;k++){
  const v=idx[f*3+k],a=fn[f*3],b=fn[f*3+1],c=fn[f*3+2];let x=0,y=0,z=0
  for(let i=start[v];i<start[v+1];i++){const g=list[i],d=a*fn[g*3]+b*fn[g*3+1]+c*fn[g*3+2];if(d>lim){x+=fn[g*3]*fa[g];y+=fn[g*3+1]*fa[g];z+=fn[g*3+2]*fa[g]}}
  let l=hypot(x,y,z)||1;x/=l;y/=l;z/=l
  const gx=nor[v*3],gy=nor[v*3+1],gz=nor[v*3+2],d=gx*a+gy*b+gz*c,t=min(1,max(0,(d-.94)/.05));x+=(gx-x)*t;y+=(gy-y)*t;z+=(gz-z)*t;l=hypot(x,y,z)||1;x/=l;y/=l;z/=l
  // The uncut panel knows the true normal right up to the edge of an opening.
  let own=false;if(base){const px=pos[v*3],py=pos[v*3+1],pz=pos[v*3+2];if(abs(base.at(px,py,pz))<.0022){const g=grad(base,px,py,pz,.0006);if(g[0]*a+g[1]*b+g[2]*c>.955){x=g[0];y=g[1];z=g[2];own=true}}}
  // Beside an edge the solid is asked a few millimetres inside this very face.
  if(!own&&node&&d<.9975){const o=f*3,cx=(pos[idx[o]*3]+pos[idx[o+1]*3]+pos[idx[o+2]*3])/3-pos[v*3],cy=(pos[idx[o]*3+1]+pos[idx[o+1]*3+1]+pos[idx[o+2]*3+1])/3-pos[v*3+1],cz=(pos[idx[o]*3+2]+pos[idx[o+1]*3+2]+pos[idx[o+2]*3+2])/3-pos[v*3+2],q=hypot(cx,cy,cz)||1,s=min(.0075,q*.5)/q,g=grad(node,pos[v*3]+cx*s,pos[v*3+1]+cy*s,pos[v*3+2]+cz*s,.0006);if(g[0]*a+g[1]*b+g[2]*c>.93){x=g[0];y=g[1];z=g[2]}}
  const key=v*2097152+(((x*63+64)|0)<<14|((y*63+64)|0)<<7|((z*63+64)|0));let q=seen.get(key);if(q===undefined){q=P.length/3;P.push(pos[v*3],pos[v*3+1],pos[v*3+2]);N.push(x,y,z);seen.set(key,q)}I[f*3+k]=q
 }
 return {pos:Float32Array.from(P),nor:Float32Array.from(N),idx:I}
}
// h: cell size, err: allowed deviation, limit: optional edge length function for crumple zones.
export const FAST=!!process.env.FAST
export function solid(node,h,{err=h*.09,limit=null,soft=38,cull=null,box=null,base=null}={}){
 if(FAST){h*=1.6;err*=2.5}
 let m=contour(node,h,{cull,box});m=simplify(m,err);if(limit)m=refine(m,limit,node);return shade(m,soft,node,base)
}
// --- direct parts -------------------------------------------------------------------------------
class Build{constructor(){this.p=[];this.n=[];this.i=[];this.u=[]}
 v(p,n,u=null){this.p.push(...p);this.n.push(...n);if(u)this.u.push(...u);return this.p.length/3-1}
 quad(a,b,c,d){this.i.push(a,b,c,a,c,d)}
 done(){const m={pos:Float32Array.from(this.p),nor:Float32Array.from(this.n),idx:Uint32Array.from(this.i)};if(this.u.length)m.uv=Float32Array.from(this.u);return m}}
// Profile points [along, radius]; edges sharper than 40 degrees get split normals.
export function revolve(prof,seg=48,axis='x',c=[0,0,0],{a0=0,a1=2*PI,split=.76}={}){
 const b=new Build(),n=prof.length,N=[];for(let i=1;i<n;i++){const dx=prof[i][0]-prof[i-1][0],dr=prof[i][1]-prof[i-1][1],l=hypot(dx,dr)||1;N.push([-dr/l,dx/l])}
 const P=(t,x,r)=>axis==='x'?[x+c[0],r*cos(t)+c[1],r*sin(t)+c[2]]:axis==='y'?[r*sin(t)+c[0],x+c[1],r*cos(t)+c[2]]:[r*cos(t)+c[0],r*sin(t)+c[1],x+c[2]]
 const W=(t,x,r)=>axis==='x'?[x,r*cos(t),r*sin(t)]:axis==='y'?[r*sin(t),x,r*cos(t)]:[r*cos(t),r*sin(t),x]
 const nAt=(i,k)=>{const o=N[i],q=N[i+k];if(!q||o[0]*q[0]+o[1]*q[1]<split)return o;const x=o[0]+q[0],r=o[1]+q[1],l=hypot(x,r)||1;return [x/l,r/l]}
 for(let i=0;i<n-1;i++){if(hypot(prof[i][0]-prof[i+1][0],prof[i][1]-prof[i+1][1])<1e-6)continue;const na=nAt(i,-1),nb=nAt(i,1),base=b.p.length/3
  for(let s=0;s<=seg;s++){const t=a0+(a1-a0)*s/seg;b.v(P(t,prof[i][0],prof[i][1]),W(t,na[0],na[1]));b.v(P(t,prof[i+1][0],prof[i+1][1]),W(t,nb[0],nb[1]))}
  for(let s=0;s<seg;s++){const q=base+s*2;b.quad(q,q+2,q+3,q+1)}}
 return b.done()
}
// Splits faces by a test on their centre.
export function part(m,test){const a=[],b=[];for(let i=0;i<m.idx.length;i+=3){const [x,y,z]=[m.idx[i]*3,m.idx[i+1]*3,m.idx[i+2]*3];(test((m.pos[x]+m.pos[y]+m.pos[z])/3,(m.pos[x+1]+m.pos[y+1]+m.pos[z+1])/3,(m.pos[x+2]+m.pos[y+2]+m.pos[z+2])/3)?a:b).push(m.idx[i],m.idx[i+1],m.idx[i+2])}return [a,b].map(l=>strip({pos:m.pos,nor:m.nor,idx:Uint32Array.from(l)}))}
// Clean cut along the zero line of a function: returns the parts below and above it.
export function carve(m,f){
 const P=Array.from(m.pos),N=Array.from(m.nor),V=[];for(let i=0;i<P.length;i+=3)V.push(f(P[i],P[i+1],P[i+2]));const lo=[],hi=[],mid=new Map(),cut=(a,b)=>{const k=a<b?a*4194304+b:b*4194304+a;let v=mid.get(k);if(v!==undefined)return v;let s=0,t=1;const at=q=>f(P[a*3]+(P[b*3]-P[a*3])*q,P[a*3+1]+(P[b*3+1]-P[a*3+1])*q,P[a*3+2]+(P[b*3+2]-P[a*3+2])*q),up=V[a]>0;for(let i=0;i<14;i++){const q=(s+t)/2;if(at(q)>0===up)s=q;else t=q}const q=(s+t)/2;v=P.length/3;for(let j=0;j<3;j++)P.push(P[a*3+j]+(P[b*3+j]-P[a*3+j])*q);const n=norm([0,1,2].map(j=>N[a*3+j]+(N[b*3+j]-N[a*3+j])*q));N.push(...n);V.push(0);mid.set(k,v);return v}
 for(let i=0;i<m.idx.length;i+=3){const t=[m.idx[i],m.idx[i+1],m.idx[i+2]],u=t.map(v=>V[v]>0),n=u[0]+u[1]+u[2];if(n===0)lo.push(...t);else if(n===3)hi.push(...t);else{let k=n===1?u.indexOf(true):u.indexOf(false);const a=t[k],b=t[(k+1)%3],c=t[(k+2)%3],x=cut(a,b),y=cut(a,c),one=n===1?hi:lo,two=n===1?lo:hi;one.push(a,x,y);two.push(x,b,c,x,c,y)}}
 const o={pos:Float32Array.from(P),nor:Float32Array.from(N)};return [lo,hi].map(l=>strip({...o,idx:Uint32Array.from(l)}))
}
export function flip(m){const i=m.idx.slice();for(let k=0;k<i.length;k+=3){const t=i[k];i[k]=i[k+1];i[k+1]=t}return {...m,idx:i,nor:m.nor.map(v=>-v)}}
export function pipe(pts,r,sides=8,{closed=false,caps=true,squash=1}={}){
 const b=new Build(),n=pts.length,R=typeof r==='function'?r:()=>r;let up=[0,1,0]
 const T=pts.map((p,i)=>norm(sub(pts[closed?(i+1)%n:min(i+1,n-1)],pts[closed?(i+n-1)%n:max(i-1,0)])));if(abs(T[0][1])>.9)up=[1,0,0]
 let s=norm(cross(T[0],up));const rings=[]
 for(let i=0;i<n;i++){const t=T[i];s=norm(sub(s,t.map(v=>v*dot(s,t))));const w=cross(t,s),q=R(i/(n-1)),ring=[];for(let k=0;k<=sides;k++){const a=k/sides*2*PI,d=[0,1,2].map(j=>s[j]*cos(a)+w[j]*sin(a)*squash);ring.push(b.v([0,1,2].map(j=>pts[i][j]+d[j]*q),norm(d)))}rings.push(ring)}
 for(let i=1;i<n+(closed?1:0);i++){const A=rings[i-1],B=rings[i%n];for(let k=0;k<sides;k++)b.quad(A[k],A[k+1],B[k+1],B[k])}
 if(caps&&!closed)for(const e of [0,n-1]){const d=T[e].map(v=>e?v:-v),c=b.v(pts[e],d),ring=rings[e].map(v=>b.v([b.p[v*3],b.p[v*3+1],b.p[v*3+2]],d));for(let k=0;k<sides;k++)e?b.i.push(c,ring[k],ring[k+1]):b.i.push(c,ring[k+1],ring[k])}
 return b.done()
}
// Chamfered block: face vertices keep the face normal, so the chamfer shades like a rounded edge.
export function block(cx,cy,cz,w,h,d,c=.006,M=null){
 const b=new Build(),H=[w/2,h/2,d/2];c=min(c,H[0]*.49*2,H[1]*.98,H[2]*.98);const id={}
 for(const x of [-1,1])for(const y of [-1,1])for(const z of [-1,1])for(let a=0;a<3;a++){const s=[x,y,z],p=[0,1,2].map(i=>s[i]*(H[i]-(i===a?0:c))),n=[0,0,0];n[a]=s[a];id[[x,y,z,a]]=b.v(p,n)}
 const fq=(a,s)=>{const u=(a+1)%3,v=(a+2)%3,g=(p,q)=>{const k=[0,0,0];k[a]=s;k[u]=p;k[v]=q;return id[[...k,a]]};const q=[g(-1,-1),g(1,-1),g(1,1),g(-1,1)];s>0?b.quad(...q):b.quad(q[3],q[2],q[1],q[0])}
 for(let a=0;a<3;a++){fq(a,1);fq(a,-1)}
 const tri=(...t)=>{const P=i=>[b.p[i*3],b.p[i*3+1],b.p[i*3+2]],[p,q,r]=t.map(P),n=cross(sub(q,p),sub(r,p)),m=[0,1,2].map(j=>p[j]+q[j]+r[j]);dot(n,m)>=0?b.i.push(...t):b.i.push(t[0],t[2],t[1])}
 for(let e=0;e<3;e++){const u=(e+1)%3,v=(e+2)%3;for(const s of [-1,1])for(const t of [-1,1]){const g=(k,a)=>{const q=[0,0,0];q[e]=k;q[u]=s;q[v]=t;return id[[...q,a]]};tri(g(-1,u),g(1,u),g(1,v));tri(g(-1,u),g(1,v),g(-1,v))}}
 for(const x of [-1,1])for(const y of [-1,1])for(const z of [-1,1])tri(id[[x,y,z,0]],id[[x,y,z,1]],id[[x,y,z,2]])
 const m=b.done();return place(m,cx,cy,cz,M)
}
export function euler(rx=0,ry=0,rz=0){const a=cos(rx),b=sin(rx),c=cos(ry),d=sin(ry),e=cos(rz),f=sin(rz);return [c*e+d*f*b,d*e*b-c*f,a*d,a*f,a*e,-b,c*f*b-d*e,d*f+c*e*b,a*c]}
export function place(m,x=0,y=0,z=0,R=null,s=1){
 const p=m.pos.slice(),n=m.nor.slice(),S=typeof s==='number'?[s,s,s]:s;for(let i=0;i<p.length;i+=3){let a=p[i]*S[0],b=p[i+1]*S[1],c=p[i+2]*S[2],u=n[i]/S[0],v=n[i+1]/S[1],w=n[i+2]/S[2];if(R){[a,b,c]=[R[0]*a+R[1]*b+R[2]*c,R[3]*a+R[4]*b+R[5]*c,R[6]*a+R[7]*b+R[8]*c];[u,v,w]=[R[0]*u+R[1]*v+R[2]*w,R[3]*u+R[4]*v+R[5]*w,R[6]*u+R[7]*v+R[8]*w]}const l=hypot(u,v,w)||1;p[i]=a+x;p[i+1]=b+y;p[i+2]=c+z;n[i]=u/l;n[i+1]=v/l;n[i+2]=w/l}
 return {...m,pos:p,nor:n}
}
export function mirrored(m){
 const p=m.pos.slice(),n=m.nor.slice(),i=m.idx.slice();for(let k=0;k<p.length;k+=3){p[k]*=-1;n[k]*=-1}for(let k=0;k<i.length;k+=3){const t=i[k];i[k]=i[k+1];i[k+1]=t}
 return {...m,pos:p,nor:n,idx:i}
}
export const pair=m=>join([m,mirrored(m)])
export function join(list){
 list=list.flat(9).filter(m=>m&&m.idx.length);const p=[],n=[],i=[],u=[],any=list.some(m=>m.uv);let at=0;let np=0,ni=0;for(const m of list){np+=m.pos.length;ni+=m.idx.length}
 const P=new Float32Array(np),N=new Float32Array(np),I=new Uint32Array(ni),W=any?new Float32Array(np/3*2):null;let a=0,b=0
 for(const m of list){P.set(m.pos,a);N.set(m.nor,a);if(m.uv)W.set(m.uv,a/3*2);for(let k=0;k<m.idx.length;k++)I[b+k]=m.idx[k]+a/3;a+=m.pos.length;b+=m.idx.length}
 return {pos:P,nor:N,idx:I,...(W?{uv:W}:{})}
}
// Dark panel gap drawn along a line on the surface, with two lit shoulders.
export function seam(node,pts,w=.006,{lift=.0009,closed=false,s=0,step=.03}={}){
 const L=[];for(let i=1;i<pts.length+(closed?1:0);i++){const a=pts[i-1],b=pts[i%pts.length],n=max(1,Math.ceil(hypot(...sub(b,a))/step));for(let k=0;k<n;k++)L.push([0,1,2].map(j=>a[j]+(b[j]-a[j])*k/n))}if(!closed)L.push(pts[pts.length-1])
 const Q=L.map(p=>land(node,...p,s)),G=Q.map(p=>grad(node,...p).slice(0,3)),b=new Build(),n=Q.length
 for(let i=0;i<n;i++){const t=norm(sub(Q[closed?(i+1)%n:min(i+1,n-1)],Q[closed?(i+n-1)%n:max(0,i-1)])),x=norm(cross(t,G[i]));for(const e of [-1,1])b.v([0,1,2].map(j=>Q[i][j]+x[j]*e*w/2+G[i][j]*lift),G[i])
  if(i){const a=(i-1)*2;b.quad(a,a+1,a+3,a+2)}}
 if(closed)b.quad((n-1)*2,(n-1)*2+1,1,0)
 return b.done()
}
// Parametric sheet dropped onto a level of the solid.
export function patch(node,f,nu,nv,s=0,{uv=null,inward=false,away=[0,0,1]}={}){
 const b=new Build();for(let j=0;j<=nv;j++)for(let i=0;i<=nu;i++){const p0=f(i/nu,j/nv),p=node?land(node,...p0,s,7):p0,g=node?grad(node,...p).slice(0,3):away;b.v(p,inward?g.map(v=>-v):g,uv?[uv[0]+(uv[2]-uv[0])*i/nu,uv[1]+(uv[3]-uv[1])*j/nv]:null);if(i&&j){const a=(j-1)*(nu+1)+i-1;b.quad(a,a+1,a+nu+2,a+nu+1)}}
 // Orientation follows the normals.
 const m=b.done(),P=k=>[m.pos[k*3],m.pos[k*3+1],m.pos[k*3+2]];let sum=0;for(let k=0;k<m.idx.length;k+=3){const [x,y,z]=[m.idx[k],m.idx[k+1],m.idx[k+2]],g=cross(sub(P(y),P(x)),sub(P(z),P(x)));sum+=dot(g,[m.nor[x*3],m.nor[x*3+1],m.nor[x*3+2]])}if(sum<0)for(let k=0;k<m.idx.length;k+=3){const t=m.idx[k];m.idx[k]=m.idx[k+1];m.idx[k+1]=t}
 return m
}
// --- bounding volume hierarchy -------------------------------------------------------------------
export class Bvh{
 constructor(meshes){
  let n=0;for(const m of meshes)n+=m.idx.length/3;const T=this.t=new Float32Array(n*9);let o=0;for(const m of meshes)for(let i=0;i<m.idx.length;i++){const v=m.idx[i]*3;T[o++]=m.pos[v];T[o++]=m.pos[v+1];T[o++]=m.pos[v+2]}
  const ids=this.id=new Uint32Array(n),C=new Float32Array(n*3);for(let i=0;i<n;i++){ids[i]=i;for(let a=0;a<3;a++)C[i*3+a]=(T[i*9+a]+T[i*9+3+a]+T[i*9+6+a])/3}
  const B=this.b=new Float32Array(max(1,n)*2*6+12),N=this.n=new Int32Array(max(1,n)*4+4);let used=1
  const stack=[[0,0,n]]
  while(stack.length){
   const [q,a,b]=stack.pop();let bb=[1e9,1e9,1e9,-1e9,-1e9,-1e9],cb=[1e9,1e9,1e9,-1e9,-1e9,-1e9]
   for(let i=a;i<b;i++){const t=ids[i]*9;for(let k=0;k<9;k++){const v=T[t+k],x=k%3;if(v<bb[x])bb[x]=v;if(v>bb[x+3])bb[x+3]=v}for(let x=0;x<3;x++){const v=C[ids[i]*3+x];if(v<cb[x])cb[x]=v;if(v>cb[x+3])cb[x+3]=v}}
   B.set(bb,q*6);if(b-a<=4){N[q*2]=a;N[q*2+1]=-(b-a)-1;continue}
   const e=[cb[3]-cb[0],cb[4]-cb[1],cb[5]-cb[2]],x=e[0]>e[1]&&e[0]>e[2]?0:e[1]>e[2]?1:2;let mid=(cb[x]+cb[x+3])/2,i=a,j=b-1
   if(b-a>16){const K=12,cnt=new Int32Array(K),bx=Array.from({length:K},()=>[1e9,1e9,1e9,-1e9,-1e9,-1e9]),w=K/(e[x]||1),area=q=>{const u=max(0,q[3]-q[0]),v=max(0,q[4]-q[1]),t=max(0,q[5]-q[2]);return u*v+v*t+t*u}
    for(let k=a;k<b;k++){const t=ids[k]*9,s=min(K-1,floor((C[ids[k]*3+x]-cb[x])*w));cnt[s]++;const q=bx[s];for(let r=0;r<9;r++){const v=T[t+r],y=r%3;if(v<q[y])q[y]=v;if(v>q[y+3])q[y+3]=v}}
    let best=1e18;for(let s=1;s<K;s++){const L=[1e9,1e9,1e9,-1e9,-1e9,-1e9],R=[1e9,1e9,1e9,-1e9,-1e9,-1e9];let l=0,r=0;for(let k=0;k<K;k++){if(!cnt[k])continue;const o=k<s?L:R;k<s?l+=cnt[k]:r+=cnt[k];for(let y=0;y<3;y++){o[y]=min(o[y],bx[k][y]);o[y+3]=max(o[y+3],bx[k][y+3])}}if(!l||!r)continue;const c=l*area(L)+r*area(R);if(c<best){best=c;mid=cb[x]+s/w}}}
   while(i<=j){if(C[ids[i]*3+x]<mid)i++;else{const t=ids[i];ids[i]=ids[j];ids[j]=t;j--}}
   if(i===a||i===b){i=(a+b)>>1;if(e[x]>0){const s=ids.subarray(a,b);const arr=Array.from(s).sort((p,r)=>C[p*3+x]-C[r*3+x]);s.set(arr)}}
   const l=used;used+=2;N[q*2]=l;N[q*2+1]=1;stack.push([l,a,i],[l+1,i,b])
  }
  this.st=new Int32Array(256)
 }
 // Nearest hit distance along a ray, or far.
 cast(ox,oy,oz,dx,dy,dz,far=1e9,near=0){
  const B=this.b,N=this.n,T=this.t,I=this.id,st=this.st,ix=1/dx,iy=1/dy,iz=1/dz;let sp=0,best=far;st[sp++]=0
  while(sp){
   const q=st[--sp],o=q*6;let a=(B[o]-ox)*ix,b=(B[o+3]-ox)*ix,lo=min(a,b),hi=max(a,b);a=(B[o+1]-oy)*iy;b=(B[o+4]-oy)*iy;lo=max(lo,min(a,b));hi=min(hi,max(a,b));a=(B[o+2]-oz)*iz;b=(B[o+5]-oz)*iz;lo=max(lo,min(a,b));hi=min(hi,max(a,b));if(!(hi>=max(lo,0))||lo>best)continue
   const k=N[q*2+1];if(k>0){const l=N[q*2],a=l*6,c=a+6,da=(B[a]+B[a+3]-B[c]-B[c+3])*dx+(B[a+1]+B[a+4]-B[c+1]-B[c+4])*dy+(B[a+2]+B[a+5]-B[c+2]-B[c+5])*dz;if(da>0){st[sp++]=l;st[sp++]=l+1}else{st[sp++]=l+1;st[sp++]=l}continue}
   for(let i=N[q*2],e=i-k-1;i<e;i++){const t=I[i]*9,ax=T[t],ay=T[t+1],az=T[t+2],ex=T[t+3]-ax,ey=T[t+4]-ay,ez=T[t+5]-az,fx=T[t+6]-ax,fy=T[t+7]-ay,fz=T[t+8]-az,px=dy*fz-dz*fy,py=dz*fx-dx*fz,pz=dx*fy-dy*fx,det=ex*px+ey*py+ez*pz;if(det>-1e-14&&det<1e-14)continue;const inv=1/det,sx=ox-ax,sy=oy-ay,sz=oz-az,u=(sx*px+sy*py+sz*pz)*inv;if(u<0||u>1)continue;const qx=sy*ez-sz*ey,qy=sz*ex-sx*ez,qz=sx*ey-sy*ex,v=(dx*qx+dy*qy+dz*qz)*inv;if(v<0||u+v>1)continue;const d=(fx*qx+fy*qy+fz*qz)*inv;if(d>near&&d<best)best=d}
  }
  return best
 }
}
export const DIRS=[];for(let i=0;i<48;i++){const u=(i+.5)/48,r=sqrt(u),a=i*2.39996;DIRS.push([r*cos(a),r*sin(a),sqrt(1-u)])}
// Coarser copy for distance: keeps original vertices, so normals and occlusion stay valid.
export function reduce(m,err,weight=.02,ratio=0){
 if(!m.idx.length)return m;const [idx]=MS.simplifyWithAttributes(m.idx,m.pos,3,m.nor,3,[weight,weight,weight],null,Math.floor(m.idx.length*ratio/3)*3,err,['ErrorAbsolute','Prune']);return {...m,...strip({...m,idx})}
}
// Distant copy: seams are welded, the shape is thinned and the normals are grouped anew.
export function lod(m,err){
 const n=m.pos.length/3,map=new Map(),id=new Uint32Array(n),P=[],A=[],C=[];for(let i=0;i<n;i++){const k=Math.round(m.pos[i*3]*2e4)+','+Math.round(m.pos[i*3+1]*2e4)+','+Math.round(m.pos[i*3+2]*2e4);let v=map.get(k);if(v===undefined){map.set(k,v=P.length/3);P.push(m.pos[i*3],m.pos[i*3+1],m.pos[i*3+2]);A.push(0);C.push(0)}id[i]=v;A[v]+=m.ao?.[i]??1;C[v]++}
 const I=[];for(let i=0;i<m.idx.length;i+=3){const a=id[m.idx[i]],b=id[m.idx[i+1]],c=id[m.idx[i+2]];if(a!==b&&b!==c&&a!==c)I.push(a,b,c)}
 const pos=Float32Array.from(P),[idx]=MS.simplify(Uint32Array.from(I),pos,3,0,err,['ErrorAbsolute','Prune']);if(!idx.length)return {pos:new Float32Array(0),nor:new Float32Array(0),idx:new Uint32Array(0),ao:new Float32Array(0)}
 const s=shade(compact({pos,nor:new Float32Array(P.length),idx}),46),ao=new Float32Array(s.pos.length/3);for(let i=0;i<ao.length;i++){const v=map.get(Math.round(s.pos[i*3]*2e4)+','+Math.round(s.pos[i*3+1]*2e4)+','+Math.round(s.pos[i*3+2]*2e4));ao[i]=v===undefined?1:A[v]/C[v]}
 return {...s,ao}
}
// Removes the helper vertices of the occlusion bake where shade and shape are linear anyway.
export function tidy(m,err=.0007){
 const n=m.pos.length/3,a=new Float32Array(n*4);for(let i=0;i<n;i++){a[i*4]=m.nor[i*3];a[i*4+1]=m.nor[i*3+1];a[i*4+2]=m.nor[i*3+2];a[i*4+3]=m.ao[i]}
 const [idx]=MS.simplifyWithAttributes(m.idx,m.pos,3,a,4,[.02,.02,.02,.022],null,0,err,['ErrorAbsolute']);return idx.length?strip({...m,idx}):m
}
export function strip(m){
 const n=m.pos.length/3,map=new Int32Array(n).fill(-1);let k=0;const idx=m.idx.map(v=>map[v]<0?map[v]=k++:map[v]),out={idx};for(const [name,w] of [['pos',3],['nor',3],['uv',2],['ao',1],['open',3],['col',3]])if(m[name]){const a=new m[name].constructor(k*w);for(let i=0;i<n;i++)if(map[i]>=0)for(let j=0;j<w;j++)a[map[i]*w+j]=m[name][i*w+j];out[name]=a}
 return out
}
