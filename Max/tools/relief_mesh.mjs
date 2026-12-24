// Треугольники рельефа: сетка 20 м упрощается кольцами, допуск растёт с удалением от дороги.
// node tools/relief_mesh.mjs [alps fjord hills] -> src/assets/claude/relief.bin, relief.json
import fs from 'node:fs'
import path from 'node:path'
import {fileURLToPath,pathToFileURL} from 'node:url'
const ROOT=path.dirname(path.dirname(fileURLToPath(import.meta.url))),TMP=ROOT+'/tmp/claude/relief/',OUT=ROOT+'/src/assets/claude/'
const {MeshoptSimplifier:MS,MeshoptEncoder:ME}=await import(pathToFileURL(ROOT+'/tmp/claude/js/node_modules/meshoptimizer/index.js'));await MS.ready;await ME.ready
const names=['alps','fjord','hills'],only=process.argv.slice(2),meta={},bufs=[];let at=0
const put=a=>{const b=Buffer.from(a.buffer,a.byteOffset,a.byteLength),o=at;bufs.push(b);at+=b.length;const r=(4-at%4)%4;if(r){bufs.push(Buffer.alloc(r));at+=r}return o}
for(const name of names){
 const cache=TMP+name+'.mesh';if(only.length&&!only.includes(name)&&fs.existsSync(cache+'.json')){const m=JSON.parse(fs.readFileSync(cache+'.json')),b=fs.readFileSync(cache);m.tiles.forEach(t=>{for(const k of ['pos','idx'])t[k]+=at});m.strip.at+=at;meta[name]=m;bufs.push(b);at+=b.length;continue}
 const m=JSON.parse(fs.readFileSync(TMP+name+'.json')),raw=fs.readFileSync(TMP+name+'.raw'),H=new Float32Array(raw.buffer,raw.byteOffset,raw.byteLength/4),f=m.n/2048*2,n=m.n/f|0,cell=m.cell*f,t0=performance.now()
 // Cell centres of every second sample; hills keep twice the step, their slopes are soft.
 const N=n,P=new Float32Array(N*N*3);for(let j=0;j<N;j++)for(let i=0;i<N;i++){const o=(j*N+i)*3,jj=Math.min(m.n-1,j*f+(f>>1)),ii=Math.min(m.n-1,i*f+(f>>1));P[o]=(ii+.5)*m.cell-m.half;P[o+1]=H[jj*m.n+ii];P[o+2]=-((jj+.5)*m.cell-m.half+m.mid)}
 const [lo,hi]=m.span,ring=(x,s)=>{const d=Math.hypot(Math.max(0,Math.abs(x)-0),Math.max(0,lo-s,s-hi));return d<2300?0:d<4700?1:d<9400?2:3},E=name==='hills'?[.8,1.8,3.2,6]:[.6,1.5,3,6.5],sets=E.map(()=>[])
 for(let j=0;j<N-1;j++)for(let i=0;i<N-1;i++){const a=j*N+i,b=a+1,c=a+N,d=c+1,x=P[a*3]+cell/2,s=-P[a*3+2]+cell/2;
  if(Math.max(P[a*3+1],P[b*3+1],P[c*3+1],P[d*3+1])<-44)continue
  const l=sets[ring(x,s)];if(Math.abs(P[a*3+1]-P[d*3+1])<Math.abs(P[b*3+1]-P[c*3+1]))l.push(a,b,d,a,d,c);else l.push(a,b,c,b,d,c)}
 const all=[];for(const [k,l] of sets.entries()){const src=Uint32Array.from(l);sets[k]=null;const [idx,err]=MS.simplify(src,P,3,0,E[k],['ErrorAbsolute','LockBorder','Sparse']);console.log(name,'кольцо',k,src.length/3|0,'->',idx.length/3|0,'ошибка',err.toFixed(2),((performance.now()-t0)/1000).toFixed(0)+'c');all.push(idx)}
 // Sixteen tiles for view culling, each with its own compact vertex list.
 const T=4,tiles=[...Array(T*T)].map(()=>[]),q=v=>Math.max(0,Math.min(T-1,Math.floor((v+m.half)/(2*m.half)*T)))
 for(const idx of all)for(let i=0;i<idx.length;i+=3){const a=idx[i]*3,b=idx[i+1]*3,c=idx[i+2]*3;tiles[q((-(P[a+2]+P[b+2]+P[c+2])/3-m.mid))*T+q((P[a]+P[b]+P[c])/3)].push(idx[i],idx[i+1],idx[i+2])}
 const mark=at,list=[];let tris=0,verts=0
 for(const l of tiles){if(!l.length)continue;let idx=Uint32Array.from(l);const [remap,count]=ME.reorderMesh(idx,true,true),pos=new Float32Array(count*3);for(let v=0;v<remap.length;v++)if(remap[v]!==0xffffffff)for(let k=0;k<3;k++)pos[remap[v]*3+k]=P[v*3+k];tris+=idx.length/3;verts+=count;list.push({pos:put(pos),n:count,idx:put(idx),count:idx.length})}
 const s=fs.readFileSync(TMP+name+'_strip.bin'),strip={at:put(new Uint8Array(s)),x0:-1040,s0:lo-400,step:40,cols:53,rows:s.length/2/53};meta[name]={mid:m.mid,half:m.half,span:m.span,tiles:list,strip}
 const own={...meta[name],tiles:list.map(t=>({...t,pos:t.pos-mark,idx:t.idx-mark})),strip:{...strip,at:strip.at-mark}};fs.writeFileSync(cache,Buffer.concat(bufs).subarray(mark));fs.writeFileSync(cache+'.json',JSON.stringify(own));console.log(name,'всего',tris,'треугольников',verts,'вершин',((performance.now()-t0)/1000).toFixed(0)+'c')
}
fs.writeFileSync(OUT+'relief.bin',Buffer.concat(bufs));fs.writeFileSync(OUT+'relief.json',JSON.stringify(meta));console.log((at/1e6).toFixed(1),'МБ')
