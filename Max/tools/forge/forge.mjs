// node tools/forge/forge.mjs <model ...|all> [--view=file.jpg] [--pack] [--force]
// Every model is a list of section functions; sections run in parallel workers and are cached by source.
import fs from 'node:fs'
import os from 'node:os'
import crypto from 'node:crypto'
import {Worker,isMainThread,parentPort,workerData} from 'node:worker_threads'
import {fileURLToPath} from 'node:url'
import {Model,pack} from './model.mjs'
import {ROOT,FAST,place,mirrored,lod} from './mesh.mjs'
import {dismiss} from './rays.mjs'
import {MODELS,TRAFFIC} from './catalog.mjs'
const HERE=ROOT+'/tools/forge/',CACHE=ROOT+'/tmp/claude/forge/'
if(!isMainThread&&workerData?.section){
 const [file,fn,...args]=workerData.section,m=new Model(fn);(await import('./'+file))[fn](m,...args)
 parentPort.postMessage(m.parts)
}else if(isMainThread){
 os.setPriority(0);fs.mkdirSync(CACHE,{recursive:true})
 const src=f=>fs.readFileSync(HERE+f,'utf8'),hash=(...s)=>crypto.createHash('md5').update(s.join('|')).digest('hex').slice(0,16)
 const deps=f=>{const seen=new Set(),go=n=>{if(seen.has(n))return;seen.add(n);for(const [,q] of src(n).matchAll(/from '\.\/([\w.]+)'/g))if(!['model.mjs','palette.mjs','rays.mjs','peek.mjs'].includes(q))go(q)};go(f);return [...seen].sort().map(src).join('')}
 const save=(k,parts)=>{const head=[],bufs=[];let at=0;for(const p of parts){const h={};for(const [n,v] of Object.entries(p))if(ArrayBuffer.isView(v)){h[n]=[v.constructor.name,at,v.length];const b=Buffer.from(v.buffer,v.byteOffset,v.byteLength);bufs.push(b,Buffer.alloc((8-b.length%8)%8));at+=Math.ceil(b.length/8)*8}else h[n]=v;head.push(h)}const j=Buffer.from(JSON.stringify(head));const n=Buffer.alloc(8);n.writeUInt32LE(j.length);fs.writeFileSync(CACHE+k,Buffer.concat([n,j,Buffer.alloc((8-j.length%8)%8),...bufs]))}
 const load=k=>{if(!fs.existsSync(CACHE+k))return null;const b=fs.readFileSync(CACHE+k),n=b.readUInt32LE(0),base=8+Math.ceil(n/8)*8,buf=b.buffer.slice(b.byteOffset,b.byteOffset+b.length);return JSON.parse(b.subarray(8,8+n)).map(h=>{const p={};for(const [a,v] of Object.entries(h))p[a]=Array.isArray(v)&&/Array$/.test(v[0])?new globalThis[v[0]](buf,base+v[1],v[2]):v;return p})}
 const args=process.argv.slice(2),opt=n=>args.find(a=>a.startsWith('--'+n+'='))?.slice(n.length+3),want=args.filter(a=>!a.startsWith('--')),names=want.includes('all')?Object.keys(MODELS):want,force=args.includes('--force')
 let free=+(opt('jobs')??4);const line=[],slot=()=>free>0?(free--,Promise.resolve()):new Promise(r=>line.push(r)),done=()=>{line.length?line.shift()():free++}
 const section=async(name,s)=>{const k=hash(FAST,deps(s[0]),JSON.stringify(s));let p=!force&&load(k);if(!p){await slot();const t=performance.now();p=await new Promise((ok,no)=>{const w=new Worker(fileURLToPath(import.meta.url),{workerData:{section:s}});w.once('message',v=>{ok(v);w.terminate()});w.once('error',no)}).finally(done);save(k,p);console.log(name,s[1],p.reduce((a,q)=>a+q.idx.length/3,0)|0,((performance.now()-t)/1000).toFixed(1)+'s')}return [k,p]}
 const built={}
 const parts=await Promise.all(names.map(async n=>[n,await Promise.all(MODELS[n].sections.map(s=>section(n,s)))]))
 for(const [n,list] of parts){
  const spec=MODELS[n],m=new Model(n),key=hash('b3',list.map(l=>l[0]).join(),JSON.stringify(spec.bake??{})+(spec.bake?.neat??''),spec.after?.toString(),deps('mesh.mjs'),src('rays.mjs'),src('model.mjs').slice(0,3500));m.parts=(!force&&load(key))||[]
  if(!m.parts.length){m.parts=list.flatMap(l=>l[1]);if(!args.includes('--raw')){await m.bake(spec.bake);spec.after?.(m);save(key,m.parts)}}
  built[n]=m;const by={};for(const p of m.parts)by[p.group]=(by[p.group]||0)+p.idx.length/3;console.log(n,(m.count()/1000).toFixed(1)+'k',Object.entries(by).map(([a,b])=>a+' '+(b/1000).toFixed(1)).join(', '))
 }
 const view=opt('view');if(view){
  const {scene}=await import('./catalog.mjs'),unused=0
  for(const n of names){const v=MODELS[n].view;if(!v)continue;const m=new Model(n);m.parts=[...built[n].parts]
   const wheels=built[v.wheel??'wheels'];if(wheels&&v.axles)for(const [g,x,z,r] of v.axles)for(const s of [-1,1])for(const p of wheels.parts.filter(p=>p.group===g))m.parts.push({...p,group:'w',...place(s<0?mirrored(p):p,s*x,r??.522,z,null,v.wheel==='alloy'?(r/.32):1)})
   if(v.wheelAt!==undefined){const {COCKPIT}=await import('./cockpit.mjs'),{euler}=await import('./mesh.mjs'),c=COCKPIT[v.wheelAt];m.parts=m.parts.map(p=>p.group==='wheel'?{...p,...place(p,...c.hub,euler(c.tilt,0,0))}:p)}
   const cams=opt('cam')?v.cams.filter((c,i)=>opt('cam').split(',').includes(''+i)):v.cams
   await m.preview(view.replace('.jpg','-'+n+'.jpg'),cams,{w:v.w??950,h:v.h??620,cols:v.cols??2,ss:FAST?1:2,paint:v.paint,skip:v.skip});m.log('preview')}
 }
 if(args.includes('--pack')){
  // Player vehicles keep every group; traffic gets one near and one far mesh per vehicle.
  const g={};for(const n of names)if(MODELS[n].file&&MODELS[n].file!=='cars')(g[MODELS[n].file]??=[]).push(built[n])
  const size=p=>{const a=[1e9,1e9,1e9,-1e9,-1e9,-1e9];for(let i=0;i<p.pos.length;i++){const k=i%3;a[k]=Math.min(a[k],p.pos[i]);a[k+3]=Math.max(a[k+3],p.pos[i])}return Math.hypot(a[3]-a[0],a[4]-a[1],a[5]-a[2])}
  for(const [n,t] of Object.entries(TRAFFIC)){const src=built[t.of??n];if(!src)continue;const m=new Model(n)
   for(const p of src.parts){if(t.skip?.includes(p.group))continue
    if(p.mat==='glass'){m.parts.push({...p,group:'glass'},{...p,mat:'gloss',group:'far'});continue}if(p.mat==='lens')continue
    if(p.uv){m.parts.push({...p,group:'near'});if(size(p)>1)m.parts.push({...p,group:'far'});continue}
    m.parts.push({...p,...lod(p,t.near??.0022),group:'near'});if(p.group!=='cabin'&&p.group!=='inside'&&p.mat!=='gap'){const small=size(p)<(t.far?.35:.16);if(!small||p.mat==='stop'||p.mat==='led'||p.mat==='drl'){const q=lod(p,t.far??.016),big=['paint','panel','tarp','marine','tank','white','wine'].includes(p.mat)?.84:.5;if(q.ao)q.ao=Float32Array.from(q.ao,v=>Math.max(v,big));m.parts.push({...p,...q,group:'far'})}}}
   m.parts=m.parts.filter(p=>p.idx.length);console.log('traffic',n,'near',(m.count('near')/1000).toFixed(1)+'k','far',(m.count('far')/1000).toFixed(1)+'k');(g.traffic??=[]).push(m)}
  for(const w of ['alloy','wheels'])if(built[w]){const m=new Model(w);for(const p of built[w].parts){m.parts.push({...p,...lod(p,w==='alloy'?.0016:.004),group:p.group+'N'});if(p.mat!=='chrome'&&p.mat!=='plastic')m.parts.push({...p,...lod(p,w==='alloy'?.012:.022),group:p.group+'F'})}m.parts=m.parts.filter(p=>p.idx.length);console.log('traffic',w,m.count()|0);(g.traffic??=[]).push(m)}
  const {blocks}=await import('./trailer.mjs');for(const [f,l] of Object.entries(g))pack(l,f,f==='forge'?{blocks:blocks()}:f==='cockpit'?{cockpit:(await import('./cockpit.mjs')).COCKPIT,icons:(await import('./cockpit.mjs')).ICON}:{})
 }
 dismiss()
}
