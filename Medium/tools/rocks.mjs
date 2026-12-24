// Сканы скал Poly Haven (CC0) -> два LOD в rocks.bin/json
import fs from 'node:fs'
import {MeshoptSimplifier as Z} from '../Work/npm/node_modules/meshoptimizer/index.js'
await Z.ready
const list=[['rock_face_01',9000,1400],['rock_face_02',9000,1400],['mountainside',26000,3200],['namaqualand_cliff_02',26000,3200],['rock_moss_set_01',2600,300],['rock_moss_set_02',2200,260],['boulder_01',4000,400],['concrete_road_barrier_02',1600,160]]
const out=[],bufs=[];let off=0
const add=a=>{let b=Buffer.from(a.buffer,a.byteOffset,a.byteLength),o=off;bufs.push(b);off+=b.length;let p=(4-off%4)%4;if(p){bufs.push(Buffer.alloc(p));off+=p}return [o,a.length]}
for(const [id,...targets] of list){
 const d=`Work/dl/${id}/`,g=JSON.parse(fs.readFileSync(d+id+'.gltf')),bin=g.buffers.map(b=>fs.readFileSync(d+b.uri))
 const acc=k=>{let a=g.accessors[k],v=g.bufferViews[a.bufferView],n={SCALAR:1,VEC2:2,VEC3:3,VEC4:4}[a.type],C={5126:Float32Array,5125:Uint32Array,5123:Uint16Array}[a.componentType],o=(v.byteOffset||0)+(a.byteOffset||0),b=bin[v.buffer];return new C(b.buffer.slice(b.byteOffset+o,b.byteOffset+o+a.count*n*C.BYTES_PER_ELEMENT))}
 g.nodes.filter(n=>n.mesh!==undefined).forEach((n,ni)=>{
  const p=g.meshes[n.mesh].primitives[0],P=acc(p.attributes.POSITION),N=acc(p.attributes.NORMAL),U=acc(p.attributes.TEXCOORD_0),I=new Uint32Array(acc(p.indices))
  const q=n.rotation||[0,0,0,1],s=n.scale||[1,1,1]
  const rot=(x,y,z)=>{let [a,b,c,w]=q,tx=2*(b*z-c*y),ty=2*(c*x-a*z),tz=2*(a*y-b*x);return [x+w*tx+b*tz-c*ty,y+w*ty+c*tx-a*tz,z+w*tz+a*ty-b*tx]}
  for(let i=0;i<P.length;i+=3){let r=rot(P[i]*s[0],P[i+1]*s[1],P[i+2]*s[2]);P[i]=r[0];P[i+1]=r[1];P[i+2]=r[2];r=rot(N[i],N[i+1],N[i+2]);N[i]=r[0];N[i+1]=r[1];N[i+2]=r[2]}
  const e={id,name:id+(ni||''),lod:[],img:g.images.map(i=>i.uri)};let lo=[1e9,1e9,1e9],hi=[-1e9,-1e9,-1e9];for(let i=0;i<P.length;i++){lo[i%3]=Math.min(lo[i%3],P[i]);hi[i%3]=Math.max(hi[i%3],P[i])}e.lo=lo;e.hi=hi
  for(const t of targets){
   let A=new Float32Array(P.length/3*5);for(let i=0;i<P.length/3;i++){A[i*5]=N[i*3];A[i*5+1]=N[i*3+1];A[i*5+2]=N[i*3+2];A[i*5+3]=U[i*2];A[i*5+4]=U[i*2+1]}
   let [ix,err]=Z.simplifyWithAttributes(I,P,3,A,5,[.3,.3,.3,1,1],null,Math.min(I.length,t*3),.2,['LockBorder'].slice(1))
   if(ix.length>t*3*1.6)[ix,err]=Z.simplifySloppy(I,P,3,null,t*3,.2)
   let map=new Map(),np=[],nn=[],nu=[],ni2=new Uint32Array(ix.length)
   ix.forEach((v,j)=>{if(!map.has(v)){map.set(v,map.size);np.push(P[v*3],P[v*3+1],P[v*3+2]);nn.push(N[v*3],N[v*3+1],N[v*3+2]);nu.push(U[v*2],U[v*2+1])}ni2[j]=map.get(v)})
   e.lod.push({pos:add(new Float32Array(np)),nor:add(new Float32Array(nn)),uv:add(new Float32Array(nu)),ix:add(ni2)});console.log(e.name,t,ix.length/3,err.toFixed(4))
  }
  out.push(e)
 })
}
fs.writeFileSync('SrcClaude/assets/rocks.bin',Buffer.concat(bufs));fs.writeFileSync('SrcClaude/assets/rocks.json',JSON.stringify(out));console.log(off/1e6,'MB')
