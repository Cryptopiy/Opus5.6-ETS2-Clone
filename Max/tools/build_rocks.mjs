// Упрощение CC0-сеток камней и растений: src/assets/claude/meshes.bin + meshes.json
import fs from 'node:fs';import path from 'node:path';import {fileURLToPath,pathToFileURL} from 'node:url'
const R=path.dirname(path.dirname(fileURLToPath(import.meta.url))),{MeshoptSimplifier:S}=await import(pathToFileURL(R+'/tmp/claude/js/node_modules/meshoptimizer/meshopt_simplifier.js'))
await S.ready
const E=R+'/tmp/claude/mesh/',list=JSON.parse(fs.readFileSync(E+'index.json')),out=[],parts=[];let at=0
const f32=f=>{let b=fs.readFileSync(E+f);return new Float32Array(b.buffer.slice(b.byteOffset,b.byteOffset+b.length))}
const goal={rock_moss_set_01:[620,120],rock_moss_set_02:[500,70],boulder_01:[900,160],rock_face_01:[1900,380],rock_face_02:[1700,320],mountainside:[6000,1200],coastal_cliff_01:[15000,3200],fern_02:[800,190],shrub_02:[2600,560],shrub_03:[700,180],nettle_plant:[900,200],weed_plant_02:[700,170]}
function push(a){let b=Buffer.from(a.buffer,a.byteOffset,a.byteLength);parts.push(b);let r=[at,a.length];at+=b.length;return r}
for(let d of list){
 const pos=f32(d.file+'.pos'),nor=f32(d.file+'.nor'),uv=f32(d.file+'.uv');let ib=fs.readFileSync(E+d.file+'.idx'),idx=new Uint32Array(ib.buffer.slice(ib.byteOffset,ib.byteOffset+ib.length))
 const plant=/fern|shrub|nettle|weed/.test(d.model),n=pos.length/3,at2=new Float32Array(n*5)
 for(let i=0;i<n;i++){at2.set([nor[i*3],nor[i*3+1],nor[i*3+2],uv[i*2],uv[i*2+1]],i*5)}
 const lods=goal[d.model].map(t=>{
  const target=Math.min(idx.length,t*3)
  let [q,err]=S.simplifyWithAttributes(idx,pos,3,at2,5,[.35,.35,.35,plant?1:2,plant?1:2],null,target,1,[])
  if(q.length>target*1.5&&S.simplifySloppy)[q,err]=S.simplifySloppy(idx,pos,3,null,target,1)
  const map=new Map(),p=[],m=[],u=[],ii=new Uint32Array(q.length)
  q.forEach((v,i)=>{if(!map.has(v)){map.set(v,p.length/3);p.push(pos[v*3],pos[v*3+1],pos[v*3+2]);m.push(nor[v*3],nor[v*3+1],nor[v*3+2]);u.push(uv[v*2],uv[v*2+1])}ii[i]=map.get(v)})
  return {pos:push(new Float32Array(p)),nor:push(new Int8Array(m.map(x=>Math.round(x*127)).concat(Array((4-m.length%4)%4).fill(0)))),uv:push(new Float32Array(u)),idx:push(ii),tris:q.length/3,err:+err.toFixed(4)}})
 out.push({name:d.file,model:d.model,lo:d.lo,hi:d.hi,lods});console.log(d.file,d.tris,'->',lods.map(l=>l.tris+' e'+l.err).join(', '))
}
fs.writeFileSync(R+'/src/assets/claude/meshes.bin',Buffer.concat(parts));fs.writeFileSync(R+'/src/assets/claude/meshes.json',JSON.stringify(out));console.log('MB',at/1e6)
