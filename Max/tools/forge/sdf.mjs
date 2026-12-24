// Solid modelling kit: signed distance nodes with region pruning, rounded booleans and a
// dual contouring mesher that keeps crisp edges. Units are metres, -Z is the front of a vehicle.
const {abs,min,max,sqrt,hypot,cos,sin,PI,sign,floor,pow}=Math
const BIG=1e6
export const vec=(x,y,z)=>[x,y,z]
const inBox=(b,x,y,z)=>{const a=max(b[0]-x,x-b[3],0),c=max(b[1]-y,y-b[4],0),d=max(b[2]-z,z-b[5],0);return sqrt(a*a+c*c+d*d)}
export const joinBox=l=>{const o=[BIG,BIG,BIG,-BIG,-BIG,-BIG];for(const {box:b} of l)for(let i=0;i<3;i++){o[i]=min(o[i],b[i]);o[i+3]=max(o[i+3],b[i+3])}return o}
export const growBox=(b,r)=>[b[0]-r,b[1]-r,b[2]-r,b[3]+r,b[4]+r,b[5]+r]
// Superelliptic fillet of two crossing faces: p above 2 starts with zero curvature like a pressed panel.
export function rmax(a,b,r,p=2){const u=r+a,v=r+b;if(u<=0||v<=0)return max(a,b);return (p===2?sqrt(u*u+v*v):pow(pow(u,p)+pow(v,p),1/p))-r}
export function smin(a,b,k){const h=k-abs(a-b);return h>0?min(a,b)-h*h/(4*k):min(a,b)}
class Node{
 // Prune keeps only the parts that can matter inside a ball; meshing then costs a few primitives per cell.
 prune(){return this}
 shift(x,y,z){return move(this,x,y,z)}
}
class Leaf extends Node{constructor(at,box,lip=1){super();this.at=at;this.box=box;this.lip=lip}}
export const field=(at,box,lip=1)=>new Leaf(at,box,lip)
class Union extends Node{
 constructor(kids,k,quick){super();this.kids=kids;this.k=k;if(!quick){this.box=growBox(joinBox(kids),k*.3);}this.lip=max(...kids.map(q=>q.lip))}
 at(x,y,z){const a=this.kids,k=this.k;let d=a[0].at(x,y,z);if(k>0)for(let i=1;i<a.length;i++)d=smin(d,a[i].at(x,y,z),k);else for(let i=1;i<a.length;i++){const e=a[i].at(x,y,z);if(e<d)d=e}return d}
 prune(x,y,z,r){
  const a=this.kids,ds=[];let m=BIG
  for(const q of a){if(q.box&&inBox(q.box,x,y,z)-r>m+this.k){ds.push(BIG);continue}const d=q.at(x,y,z),s=r*q.lip;ds.push(d-s);if(d+s<m)m=d+s}
  const keep=[];for(let i=0;i<a.length;i++)if(ds[i]<=m+this.k)keep.push(a[i].prune(x,y,z,r))
  return keep.length===1?keep[0]:new Union(keep,this.k,true)
 }
}
class Inter extends Node{
 constructor(kids,r,p,quick){super();this.kids=kids;this.r=r;this.p=p;if(!quick){this.box=[0,1,2].map(i=>max(...kids.map(q=>q.box[i]))).concat([3,4,5].map(i=>min(...kids.map(q=>q.box[i]))));}this.lip=max(...kids.map(q=>q.lip))*(r&&!quick?1.05:1)}
 at(x,y,z){const a=this.kids,r=this.r;let d=a[0].at(x,y,z);for(let i=1;i<a.length;i++)d=r?rmax(d,a[i].at(x,y,z),r,this.p):max(d,a[i].at(x,y,z));return d}
 prune(x,y,z,r){
  const a=this.kids,ds=[];let m=-BIG
  for(const q of a){const d=q.at(x,y,z),s=r*q.lip;ds.push(d+s);if(d-s>m)m=d-s}
  const keep=[];for(let i=0;i<a.length;i++)if(ds[i]>=m-this.r*1.5)keep.push(a[i].prune(x,y,z,r))
  return keep.length===1?keep[0]:new Inter(keep,this.r,this.p,true)
 }
}
class Diff extends Node{
 constructor(a,cuts,r,quick){super();this.a=a;this.cuts=cuts;this.r=r;this.box=a.box;this.lip=max(a.lip,...cuts.map(q=>q.lip))*(r&&!quick?1.05:1)}
 at(x,y,z){let d=this.a.at(x,y,z);const c=this.cuts,r=this.r;for(let i=0;i<c.length;i++){const e=-c[i].at(x,y,z);d=r?rmax(d,e,r):e>d?e:d}return d}
 prune(x,y,z,r){
  const d=this.a.at(x,y,z)-r*this.a.lip,keep=[];for(const c of this.cuts){if(c.box&&inBox(c.box,x,y,z)-r>this.r*1.5&&-inBox(c.box,x,y,z)+r<d-this.r*1.5)continue;if(-c.at(x,y,z)+r*c.lip>=d-this.r*1.5)keep.push(c.prune(x,y,z,r))}
  const a=this.a.prune(x,y,z,r);return keep.length?new Diff(a,keep,this.r,true):a
 }
}
class Moved extends Node{
 // Rigid placement; m is the inverse rotation, t the position.
 constructor(q,m,t,quick){super();this.q=q;this.m=m;this.t=t;this.lip=q.lip;if(!quick){const b=q.box,o=[BIG,BIG,BIG,-BIG,-BIG,-BIG];for(let i=0;i<8;i++){const x=b[i&1?3:0],y=b[i&2?4:1],z=b[i&4?5:2];const w=[m[0]*x+m[3]*y+m[6]*z+t[0],m[1]*x+m[4]*y+m[7]*z+t[1],m[2]*x+m[5]*y+m[8]*z+t[2]];for(let j=0;j<3;j++){o[j]=min(o[j],w[j]);o[j+3]=max(o[j+3],w[j])}}this.box=o}}
 at(x,y,z){const m=this.m,t=this.t;x-=t[0];y-=t[1];z-=t[2];return this.q.at(m[0]*x+m[1]*y+m[2]*z,m[3]*x+m[4]*y+m[5]*z,m[6]*x+m[7]*y+m[8]*z)}
 prune(x,y,z,r){const m=this.m,t=this.t,a=x-t[0],b=y-t[1],c=z-t[2];return new Moved(this.q.prune(m[0]*a+m[1]*b+m[2]*c,m[3]*a+m[4]*b+m[5]*c,m[6]*a+m[7]*b+m[8]*c,r),m,t,true)}
}
class Mirror extends Node{
 constructor(q,quick){super();this.q=q;this.lip=q.lip;if(!quick){const b=q.box;this.box=[-b[3],b[1],b[2],b[3],b[4],b[5]]}}
 at(x,y,z){return this.q.at(x<0?-x:x,y,z)}
 prune(x,y,z,r){return new Mirror(this.q.prune(abs(x),y,z,r),true)}
}
class Offset extends Node{
 constructor(q,d,shell,quick){super();this.q=q;this.d=d;this.shell=shell;this.lip=q.lip;if(!quick)this.box=growBox(q.box,max(0,d))}
 at(x,y,z){const v=this.q.at(x,y,z);return this.shell?abs(v)-this.d:v-this.d}
 prune(x,y,z,r){return new Offset(this.q.prune(x,y,z,r),this.d,this.shell,true)}
}
const flat=l=>l.flat(9).filter(Boolean)
export const U=(...l)=>{l=flat(l);return l.length===1?l[0]:new Union(l,0)}
export const S=(k,...l)=>new Union(flat(l),k)
export const I=(r,...l)=>new Inter(flat(l),r,2)
export const IP=(r,p,...l)=>new Inter(flat(l),r,p)
export const D=(a,r,...c)=>new Diff(a,flat(c),r)
export const both=q=>new Mirror(q)
export const off=(q,d)=>new Offset(q,d,false)
export const shell=(q,d)=>new Offset(q,d,true)
export function rotM(rx=0,ry=0,rz=0){
 // Same order as Three.js 'YXZ'; the rows are the inverse.
 const a=cos(rx),b=sin(rx),c=cos(ry),d=sin(ry),e=cos(rz),f=sin(rz)
 const m=[c*e+d*f*b,e*d*b-c*f,a*d, a*f,a*e,-b, c*b*f-e*d,d*f+c*e*b,a*c]
 return [m[0],m[3],m[6],m[1],m[4],m[7],m[2],m[5],m[8]]
}
export const move=(q,x=0,y=0,z=0,rx=0,ry=0,rz=0)=>new Moved(q,rotM(rx,ry,rz),[x,y,z])
// --- primitives ---------------------------------------------------------------------------
export function box(cx,cy,cz,w,h,d,r=.004){
 const a=w/2-r,b=h/2-r,c=d/2-r
 return field((x,y,z)=>{const u=abs(x-cx)-a,v=abs(y-cy)-b,s=abs(z-cz)-c,m=max(u,v,s);if(m<=0)return m-r;const p=u>0?u:0,q=v>0?v:0,t=s>0?s:0;return sqrt(p*p+q*q+t*t)-r},[cx-w/2,cy-h/2,cz-d/2,cx+w/2,cy+h/2,cz+d/2])
}
export function rbox(cx,cy,cz,w,h,d,r,rx,ry,rz){return move(box(0,0,0,w,h,d,r),cx,cy,cz,rx,ry,rz)}
export const ball=(cx,cy,cz,r)=>field((x,y,z)=>sqrt((x-cx)**2+(y-cy)**2+(z-cz)**2)-r,[cx-r,cy-r,cz-r,cx+r,cy+r,cz+r])
export function ell(cx,cy,cz,a,b,c){const m=min(a,b,c);return field((x,y,z)=>{const u=(x-cx)/a,v=(y-cy)/b,w=(z-cz)/c,k=sqrt(u*u+v*v+w*w);if(k<1e-6)return -m;const g=sqrt((u/a)**2+(v/b)**2+(w/c)**2);return k*(k-1)/g},[cx-a,cy-b,cz-c,cx+a,cy+b,cz+c],1.3)}
export function cap(a,b,r,r2=r){
 const dx=b[0]-a[0],dy=b[1]-a[1],dz=b[2]-a[2],l=dx*dx+dy*dy+dz*dz,m=max(r,r2)
 return field((x,y,z)=>{const u=x-a[0],v=y-a[1],w=z-a[2],t=min(1,max(0,(u*dx+v*dy+w*dz)/l));return sqrt((u-dx*t)**2+(v-dy*t)**2+(w-dz*t)**2)-(r+(r2-r)*t)},[min(a[0],b[0])-m,min(a[1],b[1])-m,min(a[2],b[2])-m,max(a[0],b[0])+m,max(a[1],b[1])+m,max(a[2],b[2])+m],1.1)
}
export function cyl(a,b,r,e=.003){
 // Capped cylinder with a rounded rim.
 const dx=b[0]-a[0],dy=b[1]-a[1],dz=b[2]-a[2],l=hypot(dx,dy,dz),nx=dx/l,ny=dy/l,nz=dz/l,h=l/2-e,R=r-e,cx=(a[0]+b[0])/2,cy=(a[1]+b[1])/2,cz=(a[2]+b[2])/2
 const ex=r*sqrt(max(0,1-nx*nx)),ey=r*sqrt(max(0,1-ny*ny)),ez=r*sqrt(max(0,1-nz*nz))
 return field((x,y,z)=>{const u=x-cx,v=y-cy,w=z-cz,t=u*nx+v*ny+w*nz,q=sqrt(max(0,u*u+v*v+w*w-t*t))-R,s=abs(t)-h,m=max(q,s);if(m<=0)return m-e;const p=q>0?q:0,o=s>0?s:0;return sqrt(p*p+o*o)-e},[min(a[0],b[0])-ex,min(a[1],b[1])-ey,min(a[2],b[2])-ez,max(a[0],b[0])+ex,max(a[1],b[1])+ey,max(a[2],b[2])+ez])
}
export const tube=(pts,r,k=0)=>{const l=[];for(let i=1;i<pts.length;i++)l.push(cap(pts[i-1],pts[i],r));return k?S(k,l):U(l)}
export function torus(cx,cy,cz,R,r,axis='z',flatten=1){
 const b=axis==='z'?[R+r,R+r,r]:axis==='x'?[r,R+r,R+r]:[R+r,r,R+r]
 return field((x,y,z)=>{x-=cx;y-=cy;z-=cz;let q,w;if(axis==='z'){q=sqrt(x*x+y*y);w=z}else if(axis==='x'){q=sqrt(y*y+z*z);w=x}else{q=sqrt(x*x+z*z);w=y}return sqrt((q-R)**2+(w*flatten)**2)-r},[cx-b[0],cy-b[1],cz-b[2],cx+b[0],cy+b[1],cz+b[2]])
}
export function halfspace(nx,ny,nz,d,box){return field((x,y,z)=>nx*x+ny*y+nz*z-d,box)}
// --- plane figures --------------------------------------------------------------------------
export function polyDist(P){
 const n=P.length,X=Float64Array.from(P,p=>p[0]),Y=Float64Array.from(P,p=>p[1])
 return (x,y)=>{let d=(x-X[0])**2+(y-Y[0])**2,s=1;for(let i=0,j=n-1;i<n;j=i++){const ex=X[j]-X[i],ey=Y[j]-Y[i],wx=x-X[i],wy=y-Y[i],t=min(1,max(0,(wx*ex+wy*ey)/(ex*ex+ey*ey))),bx=wx-ex*t,by=wy-ey*t,q=bx*bx+by*by;if(q<d)d=q;const a=y>=Y[i],b=y<Y[j],c=ex*wy>ey*wx;if(a&&b&&c||!a&&!b&&!c)s=-s}return s*sqrt(d)}
}
// Corner list [x, y, radius] to a polygon with true arcs.
export function round(pts,seg=6,r0=0){
 const out=[],n=pts.length
 for(let i=0;i<n;i++){
  const p=pts[i],a=pts[(i+n-1)%n],b=pts[(i+1)%n],r=p[2]??r0
  if(!r){out.push([p[0],p[1]]);continue}
  let ux=a[0]-p[0],uy=a[1]-p[1],vx=b[0]-p[0],vy=b[1]-p[1];const lu=hypot(ux,uy),lv=hypot(vx,vy);ux/=lu;uy/=lu;vx/=lv;vy/=lv
  const half=Math.acos(max(-1,min(1,ux*vx+uy*vy)))/2;if(half>PI/2-.02){out.push([p[0],p[1]]);continue}
  const t=min(r/Math.tan(half),lu*.49,lv*.49),R=t*Math.tan(half),mx=ux+vx,my=uy+vy,ml=hypot(mx,my),c=R/sin(half),cx=p[0]+mx/ml*c,cy=p[1]+my/ml*c
  const A=Math.atan2(p[1]+uy*t-cy,p[0]+ux*t-cx);let B=Math.atan2(p[1]+vy*t-cy,p[0]+vx*t-cx),dA=B-A;while(dA>PI)dA-=2*PI;while(dA<-PI)dA+=2*PI
  for(let k=0;k<=seg;k++){const g=A+dA*k/seg;out.push([cx+cos(g)*R,cy+sin(g)*R])}
 }
 return out
}
const polyBox=P=>{let a=BIG,b=BIG,c=-BIG,d=-BIG;for(const [x,y] of P){a=min(a,x);b=min(b,y);c=max(c,x);d=max(d,y)}return [a,b,c,d]}
// Extrusion of a polygon along an axis. Figures are given as x: (z,y), y: (x,z), z: (x,y).
export function prism(axis,P,lo,hi,r=.003,p=2){
 const f=polyDist(P),q=polyBox(P),m=(lo+hi)/2,h=(hi-lo)/2
 const at=axis==='x'?(x,y,z)=>rmax(f(z,y),abs(x-m)-h,r,p):axis==='y'?(x,y,z)=>rmax(f(x,z),abs(y-m)-h,r,p):(x,y,z)=>rmax(f(x,y),abs(z-m)-h,r,p)
 return field(at,axis==='x'?[lo,q[1],q[0],hi,q[3],q[2]]:axis==='y'?[q[0],lo,q[1],q[2],hi,q[3]]:[q[0],q[1],lo,q[2],q[3],hi],1.05)
}
// A figure drawn on a curved surface: s0 and s1 are depths relative to it, negative inside.
export function layer(base,axis,P,s0,s1,r=.003,range=null){
 const f=polyDist(P),q=polyBox(P),b=base.box,m=(s0+s1)/2,h=(s1-s0)/2
 const at=axis==='x'?(x,y,z)=>{const g=f(z,y);return g>.2?g:rmax(g,abs(base.at(x,y,z)-m)-h,r)}:axis==='y'?(x,y,z)=>{const g=f(x,z);return g>.2?g:rmax(g,abs(base.at(x,y,z)-m)-h,r)}:(x,y,z)=>{const g=f(x,y);return g>.2?g:rmax(g,abs(base.at(x,y,z)-m)-h,r)}
 const R=range??(axis==='x'?[0,b[3]+1]:axis==='y'?[(b[1]+b[4])/2,b[4]+1]:[b[2]-1,(b[2]+b[5])/2])
 return field((x,y,z)=>{const w=axis==='x'?x:axis==='y'?y:z,o=max(R[0]-w,w-R[1]);return o>0?max(o,at(x,y,z)):at(x,y,z)},axis==='x'?[max(R[0],b[0]-.1),q[1],q[0],min(R[1],b[3]+.1),q[3],q[2]]:axis==='y'?[q[0],max(R[0],b[1]-.1),q[1],q[2],min(R[1],b[4]+.1),q[3]]:[q[0],q[1],max(R[0],b[2]-.1),q[2],q[3],min(R[1],b[5]+.1)],base.lip*1.15)
}
// Solid of revolution, profile [along, radius].
export function lathe(P,axis,cx=0,cy=0,cz=0){
 const f=polyDist(P),q=polyBox(P),R=q[3]
 const at=axis==='x'?(x,y,z)=>f(x-cx,sqrt((y-cy)**2+(z-cz)**2)):axis==='y'?(x,y,z)=>f(y-cy,sqrt((x-cx)**2+(z-cz)**2)):(x,y,z)=>f(z-cz,sqrt((x-cx)**2+(y-cy)**2))
 return field(at,axis==='x'?[cx+q[0],cy-R,cz-R,cx+q[2],cy+R,cz+R]:axis==='y'?[cx-R,cy+q[0],cz-R,cx+R,cy+q[2],cz+R]:[cx-R,cy-R,cz+q[0],cx+R,cy+R,cz+q[2]])
}
// C2 cubic through knots, linear outside.
export function spline(K){
 const n=K.length,X=K.map(k=>k[0]),Y=K.map(k=>k[1]),a=Array(n).fill(0),b=Array(n).fill(1),c=Array(n).fill(0),d=Array(n).fill(0)
 for(let i=1;i<n-1;i++){a[i]=X[i]-X[i-1];b[i]=2*(X[i+1]-X[i-1]);c[i]=X[i+1]-X[i];d[i]=6*((Y[i+1]-Y[i])/(X[i+1]-X[i])-(Y[i]-Y[i-1])/(X[i]-X[i-1]))}
 for(let i=1;i<n;i++){const w=a[i]/b[i-1];b[i]-=w*c[i-1];d[i]-=w*d[i-1]}
 const M=Array(n).fill(0);for(let i=n-1;i>=0;i--)M[i]=(d[i]-(i<n-1?c[i]*M[i+1]:0))/b[i]
 const slope=(i,x)=>{const h=X[i+1]-X[i];return (Y[i+1]-Y[i])/h-h*(2*M[i]+M[i+1])/6+M[i]*(x-X[i])+(M[i+1]-M[i])/(2*h)*(x-X[i])**2}
 const s0=slope(0,X[0]),s1=slope(n-2,X[n-1])
 return x=>{if(x<=X[0])return Y[0]+(x-X[0])*s0;if(x>=X[n-1])return Y[n-1]+(x-X[n-1])*s1;let i=0;while(x>X[i+1])i++;const h=X[i+1]-X[i],u=(X[i+1]-x)/h,v=(x-X[i])/h;return u*Y[i]+v*Y[i+1]+((u*u*u-u)*M[i]+(v*v*v-v)*M[i+1])*h*h/6}
}
// Height field turned into a distance: divided by the local slope.
export function graph(f){return x=>{const v=f(x),s=(f(x+.004)-f(x-.004))*125;return [v,1/sqrt(1+s*s)]}}
export const smooth=(a,b,x)=>{const t=min(1,max(0,(x-a)/(b-a)));return t*t*(3-2*t)}
export const bell=(x,w)=>Math.exp(-x*x/(w*w))
export function curve(pts,n=8,closed=false){
 // Catmull-Rom samples through 3D points.
 const out=[],m=pts.length,g=i=>closed?pts[(i+m)%m]:pts[max(0,min(m-1,i))]
 for(let i=0;i<(closed?m:m-1);i++)for(let k=0;k<n;k++){const t=k/n,a=g(i-1),b=g(i),c=g(i+1),d=g(i+2);out.push(b.map((_,j)=>.5*(2*b[j]+(c[j]-a[j])*t+(2*a[j]-5*b[j]+4*c[j]-d[j])*t*t+(3*b[j]-a[j]-3*c[j]+d[j])*t*t*t)))}
 out.push(closed?out[0]:pts[m-1]);return out
}
export function grad(q,x,y,z,e=.0008){let a=q.at(x+e,y,z)-q.at(x-e,y,z),b=q.at(x,y+e,z)-q.at(x,y-e,z),c=q.at(x,y,z+e)-q.at(x,y,z-e);const l=hypot(a,b,c)||1;return [a/l,b/l,c/l,l/(2*e)]}
export function land(q,x,y,z,s=0,n=5){for(let i=0;i<n;i++){const g=grad(q,x,y,z),d=(q.at(x,y,z)-s)/max(.3,g[3]);x-=g[0]*d;y-=g[1]*d;z-=g[2]*d}return [x,y,z]}
// --- dual contouring --------------------------------------------------------------------------
export function contour(root,h,{box:B=null,cull=null}={}){
 const b=growBox(B??root.box,h*2),N0=8,span=max(b[3]-b[0],b[4]-b[1],b[5]-b[2]);let size=N0;while(size*h<span)size*=2
 const ox=b[0],oy=b[1],oz=b[2],pos=[],nor=[],tri=[];let cap=1<<16,keys=new Float64Array(cap).fill(-1),vals=new Int32Array(cap),used=0
 const slot=k=>{let i=(Math.imul((k%131072)|0,73856093)^Math.imul(floor(k/131072)%131072|0,19349663)^Math.imul(floor(k/17179869184)|0,83492791))&(cap-1);while(keys[i]!==-1&&keys[i]!==k)i=(i+1)&(cap-1);return i}
 const put=(k,v)=>{if(used*2>cap){const K=keys,V=vals;cap*=2;keys=new Float64Array(cap).fill(-1);vals=new Int32Array(cap);for(let i=0;i<K.length;i++)if(K[i]!==-1){const s=slot(K[i]);keys[s]=K[i];vals[s]=V[i]}}const s=slot(k);if(keys[s]===-1)used++;keys[s]=k;vals[s]=v}
 const n=N0+2,F=new Float64Array(n*n*n),id=(i,j,k)=>(i+1)*n*n+(j+1)*n+(k+1),EX=new Int32Array(3*n*n*n),stamp=new Int32Array(3*n*n*n);let tick=0,H=[]
 const D3=[[1,0,0],[0,1,0],[0,0,1]]
 function block(q,I,J,K){
  for(let i=-1;i<=N0;i++)for(let j=-1;j<=N0;j++)for(let k=-1;k<=N0;k++)F[id(i,j,k)]=q.at(ox+(I+i)*h,oy+(J+j)*h,oz+(K+k)*h)
  tick++;H=[]
  const cross=(i,j,k,a)=>{
   const e=id(i,j,k)*3+a;if(stamp[e]===tick)return EX[e];stamp[e]=tick
   const d=D3[a],f0=F[id(i,j,k)],f1=F[id(i+d[0],j+d[1],k+d[2])];if((f0<0)===(f1<0))return EX[e]=-1
   const X=ox+(I+i)*h,Y=oy+(J+j)*h,Z=oz+(K+k)*h;let lo=0,hi=1,a0=f0,a1=f1,t=f0/(f0-f1)
   for(let s=0;s<3;s++){const v=q.at(X+d[0]*t*h,Y+d[1]*t*h,Z+d[2]*t*h);if((v<0)===(a0<0)){lo=t;a0=v}else{hi=t;a1=v}if(abs(v)<h*2e-4)break;t=lo+(hi-lo)*a0/(a0-a1)}
   const x=X+d[0]*t*h,y=Y+d[1]*t*h,z=Z+d[2]*t*h,g=grad(q,x,y,z,h*.05);H.push([x,y,z,g[0],g[1],g[2]]);return EX[e]=H.length-1
  }
  const vert=(i,j,k)=>{
   const key=(I+i+4)+(J+j+4)*131072+(K+k+4)*17179869184,s=slot(key);if(keys[s]!==-1)return vals[s]
   let mx=0,my=0,mz=0,c=0,nx=0,ny=0,nz=0;const L=[]
   for(let a=0;a<3;a++)for(let u=0;u<2;u++)for(let v=0;v<2;v++){const e=a===0?cross(i,j+u,k+v,0):a===1?cross(i+u,j,k+v,1):cross(i+u,j+v,k,2);if(e<0)continue;const p=H[e];L.push(p);mx+=p[0];my+=p[1];mz+=p[2];nx+=p[3];ny+=p[4];nz+=p[5];c++}
   if(!c)return -1;mx/=c;my/=c;mz/=c
   // Minimise distances to the tangent planes, pulled weakly towards the mean crossing.
   const w=.06*c;let a=w,b=0,d=0,e=w,f=0,g=w,r0=0,r1=0,r2=0
   for(const p of L){const s=p[3]*(p[0]-mx)+p[4]*(p[1]-my)+p[5]*(p[2]-mz);a+=p[3]*p[3];b+=p[3]*p[4];d+=p[3]*p[5];e+=p[4]*p[4];f+=p[4]*p[5];g+=p[5]*p[5];r0+=p[3]*s;r1+=p[4]*s;r2+=p[5]*s}
   const c0=e*g-f*f,c1=d*f-b*g,c2=b*f-d*e,det=a*c0+b*c1+d*c2;let x=mx+(c0*r0+c1*r1+c2*r2)/det,y=my+(c1*r0+(a*g-d*d)*r1+(b*d-a*f)*r2)/det,z=mz+(c2*r0+(b*d-a*f)*r1+(a*e-b*b)*r2)/det
   const X=ox+(I+i)*h,Y=oy+(J+j)*h,Z=oz+(K+k)*h,m=h*.05;x=min(X+h+m,max(X-m,x));y=min(Y+h+m,max(Y-m,y));z=min(Z+h+m,max(Z-m,z))
   const l=hypot(nx,ny,nz)||1,v=pos.length/3;pos.push(x,y,z);nor.push(nx/l,ny/l,nz/l);put(key,v);return v
  }
  for(let i=0;i<N0;i++)for(let j=0;j<N0;j++)for(let k=0;k<N0;k++){
   const f0=F[id(i,j,k)]<0
   for(let a=0;a<3;a++){
    const d=D3[a];if(f0===(F[id(i+d[0],j+d[1],k+d[2])]<0))continue
    const q0=vert(i,j,k),q1=a===0?vert(i,j-1,k):a===1?vert(i,j,k-1):vert(i-1,j,k),q2=a===0?vert(i,j-1,k-1):a===1?vert(i-1,j,k-1):vert(i-1,j-1,k),q3=a===0?vert(i,j,k-1):a===1?vert(i-1,j,k):vert(i,j-1,k)
    if(q0<0||q1<0||q2<0||q3<0)continue
    const A=f0?[q0,q1,q2,q3]:[q0,q3,q2,q1],P=i=>[pos[i*3],pos[i*3+1],pos[i*3+2]],dd=(s,t)=>{const u=P(s),v=P(t);return (u[0]-v[0])**2+(u[1]-v[1])**2+(u[2]-v[2])**2}
    if(dd(A[0],A[2])<=dd(A[1],A[3]))tri.push(A[0],A[1],A[2],A[0],A[2],A[3]);else tri.push(A[1],A[2],A[3],A[1],A[3],A[0])
   }}
 }
 const walk=(q,I,J,K,s)=>{
  const c=s*h/2,x=ox+I*h+c,y=oy+J*h+c,z=oz+K*h+c,r=c*1.7321+h*2.2
  if(x-c>b[3]||y-c>b[4]||z-c>b[5])return
  if(cull&&cull(x,y,z,r))return
  const p=q.prune(x,y,z,r);if(abs(p.at(x,y,z))>r*max(1.02,p.lip))return
  if(s===N0){block(p,I,J,K);return}
  const t=s/2;for(let i=0;i<8;i++)walk(p,I+(i&1?t:0),J+(i&2?t:0),K+(i&4?t:0),t)
 }
 walk(root,0,0,0,size)
 return {pos:Float32Array.from(pos),nor:Float32Array.from(nor),idx:Uint32Array.from(tri)}
}
