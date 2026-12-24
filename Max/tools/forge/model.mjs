// A model is a set of groups; every group collects meshes by material and leaves as packed buffers.
import fs from 'node:fs'
import {PAL} from './palette.mjs'
import {join,strip,refine,tidy,ROOT} from './mesh.mjs'
import {Rays} from './rays.mjs'
import {peek} from './peek.mjs'
// A vertex buried under a neighbouring part must not shade the whole panel around it.
function ease(m,ao){const n=ao.length,s=new Float32Array(n),c=new Uint16Array(n);for(let i=0;i<m.idx.length;i+=3)for(let k=0;k<3;k++){const a=m.idx[i+k],b=m.idx[i+(k+1)%3];s[a]+=ao[b];s[b]+=ao[a];c[a]++;c[b]++}return ao.map((v,i)=>c[i]?Math.max(v,s[i]/c[i]*.62):v)}
export class Model{
 constructor(name){this.name=name;this.parts=[];this.t=performance.now()}
 add(group,mat,...m){if(!PAL[mat])throw Error('нет материала '+mat);const g=join(m);if(g.idx.length)this.parts.push({group,mat,...g});return g}
 count(g){return this.parts.filter(p=>!g||p.group===g).reduce((a,p)=>a+p.idx.length/3,0)}
 log(s){console.log(this.name,s,(this.count()/1000).toFixed(1)+'k tris',((performance.now()-this.t)/1000).toFixed(1)+'s')}
 // Groups listed in alone are occluded only by themselves: they move apart from the rest.
 async bake({reach=.7,ground=0,alone=[],keep=[],power=1,hide=true,cells=.36,neat=()=>true}={}){
  const solid=p=>!PAL[p.mat].alpha,wall=p=>solid(p)&&!p.uv,all=new Rays(this.parts.filter(p=>wall(p)&&!alone.includes(p.group))),own={},out=[]
  // Large flat faces get extra vertices, otherwise corner darkness washes over the whole panel.
  for(const s of this.parts){
   const p=solid(s)&&!s.uv&&cells?{...s,...refine(s,()=>cells,null,6)}:s,by=alone.includes(p.group);if(!solid(p)){out.push({...p,ao:new Float32Array(p.pos.length/3).fill(1)});continue}
   const rays=by?own[p.group]??=new Rays(this.parts.filter(q=>q.group===p.group&&wall(q))):all;let q=p
   if(hide&&!keep.includes(p.mat)&&!p.uv){const o=await rays.open(p),l=[];for(let f=0;f<o.length;f++)if(o[f])l.push(p.idx[f*3],p.idx[f*3+1],p.idx[f*3+2]);q={...p,...strip({pos:p.pos,nor:p.nor,idx:Uint32Array.from(l)})}}
   if(q.idx.length)out.push({...q,ao:ease(q,Float32Array.from(await rays.ao(q,{reach,power,ground:by?null:ground})))})
  }
  this.parts=out.map(p=>solid(p)&&!p.uv&&neat(p.group)?{...p,...tidy(p)}:p);this.log('baked');return this
 }
 async preview(file,views,o={}){await peek(this.parts.filter(p=>!o.skip?.includes(p.group)).map(p=>({...p,...PAL[p.mat],...(PAL[p.mat].paint&&o.paint?{c:o.paint}:{})})),views,file,o);return this}
}
export const MATS=Object.keys(PAL)
export function pack(models,file,extra={}){
 const head={mats:MATS,pal:PAL,...extra,models:{}},chunks=[];let at=0
 const push=a=>{const b=Buffer.from(a.buffer,a.byteOffset,a.byteLength),o=at;chunks.push(b);at+=b.length;const pad=(4-at%4)%4;if(pad){chunks.push(Buffer.alloc(pad));at+=pad}return [o,a.length]}
 for(const m of models){const out=head.models[m.name]={};for(const g of [...new Set(m.parts.map(p=>p.group))]){
  const layers={};for(const p of m.parts.filter(p=>p.group===g)){const k=p.uv?'decal':PAL[p.mat].alpha?p.mat:'solid';(layers[k]??=[]).push(p)}
  out[g]={};for(const [k,list] of Object.entries(layers)){
   const j=join(list),n=j.pos.length/3,nor=new Int8Array(n*4),mat=new Uint8Array(n);let o=0
   for(const p of list){const c=p.pos.length/3;mat.fill(MATS.indexOf(p.mat),o,o+c);for(let i=0;i<c;i++){for(let a=0;a<3;a++)nor[(o+i)*4+a]=Math.round(p.nor[i*3+a]*127);nor[(o+i)*4+3]=Math.round((p.ao?.[i]??1)*127)}o+=c}
   const wide=n>=65536;out[g][k]={pos:push(j.pos),nor:push(nor),mat:push(mat),idx:push(wide?j.idx:Uint16Array.from(j.idx)),wide,...(j.uv?{uv:push(j.uv)}:{}),...(list.length===1&&list[0].open?{open:push(list[0].open),col:push(list[0].col)}:{})}
  }}}
 fs.writeFileSync(ROOT+'/src/assets/claude/'+file+'.bin',Buffer.concat(chunks));fs.writeFileSync(ROOT+'/src/assets/claude/'+file+'.json',JSON.stringify(head));console.log(file,(at/1e6).toFixed(1)+' MB')
}
