// Static details of all loaded sections share instanced draws. Things with a light copy have a near and
// a far set; everything else keeps one set with the nearest sections first, so that mirrors and shadow
// maps draw only its beginning. Sections only hand over their matrices; sets are refreshed a few per frame.
import * as T from 'three'
// Sets that share a geometry would rebuild one common vertex array at every draw. Each gets its own over the same buffers.
const own=g=>{const o=new T.BufferGeometry();for(const n in g.attributes)o.setAttribute(n,g.attributes[n]);o.setIndex(g.index);o.boundingSphere=g.boundingSphere;return o}
export class Pools{
 constructor(scene){this.near=new T.Group();this.far=new T.Group();scene.add(this.near,this.far);this.all=new Map();this.queue=[];this.blocks=[]}
 static take(items,o,tag){
  const key=o.geometry.uuid+o.material.uuid+(o.castShadow?1:0),u=o.userData,e={geo:o.geometry,low:u.lods?.[1]??null,mat:o.material,n:o.count,m:o.instanceMatrix.array,c:o.instanceColor?.array??null,cast:o.castShadow,reach:u.reach??9,fine:!!u.fine,tag}
  if(!items.has(key))items.set(key,[]);items.get(key).push(e);o.removeFromParent()
 }
 shift(blocks,now){
  this.blocks=[...blocks].sort((a,b)=>Math.abs(a.n)-Math.abs(b.n));const keys=new Set(this.all.keys());for(const b of this.blocks)for(const k of b.items.keys())keys.add(k)
  this.queue=[...keys];if(now)this.step(Infinity)
 }
 step(k){while(k-->0&&this.queue.length)this.one(this.queue.shift())}
 one(key){
  let p=this.all.get(key);if(!p)this.all.set(key,p={near:null,far:null})
  const N=[],F=[];let sample=null
  for(const b of this.blocks)for(const e of b.items.get(key)??[]){
   sample??=e;if(b.n>=-1&&b.n<=1)N.push([b,e]);else if(!(e.fine&&(b.n>3||b.n<-2)||e.tag==='mid'&&b.n>4||e.reach<9&&Math.abs(b.n)>e.reach))F.push([b,e])
  }
  if(sample?.low){this.fill(p,'near',N,N,sample.geo);this.fill(p,'far',F,[],sample.low)}else this.fill(p,'near',N.concat(F),N,sample?.geo)
 }
 fill(p,tier,list,close,geo){
  const n=list.reduce((a,q)=>a+q[1].n,0);let o=p[tier];if(!n){if(o){o.count=0;o.userData.live=false}return}
  const f=list[0][1]
  if(!o||o.userData.cap<n){
   if(o){this[tier].remove(o);o.dispose()}
   const cap=Math.ceil(n*1.4)+16;o=p[tier]=new T.InstancedMesh((p.geo??={})[tier]??=own(geo),f.mat,cap);if(f.c)o.instanceColor=new T.InstancedBufferAttribute(new Float32Array(cap*3),3)
   o.frustumCulled=false;o.matrixAutoUpdate=false;o.castShadow=f.cast;o.receiveShadow=true;if(f.mat.userData.depth)o.customDepthMaterial=f.mat.userData.depth;o.userData={cap,tag:f.tag,fine:f.fine,skip:!!f.mat.userData.skipReflection};this[tier].add(o)
  }
  const M=o.instanceMatrix.array;let at=0
  for(const [b,e] of list){
   M.set(e.m.length===e.n*16?e.m:e.m.subarray(0,e.n*16),at*16);const dz=b.root.position.z;if(dz)for(let i=0;i<e.n;i++)M[(at+i)*16+14]+=dz
   if(e.c&&o.instanceColor)o.instanceColor.array.set(e.c.length===e.n*3?e.c:e.c.subarray(0,e.n*3),at*3);at+=e.n
  }
  o.userData.all=n;o.userData.first=tier==='far'?0:close.reduce((a,q)=>a+q[1].n,0);o.count=n;o.userData.live=true
  for(const [a,s] of [[o.instanceMatrix,16],[o.instanceColor,3]])if(a){a.clearUpdateRanges();a.addUpdateRange(0,n*s);a.needsUpdate=true}
 }
 stage(mode){
  const all=mode==='main'||mode==='c2';this.far.visible=all
  for(const g of all?[this.near,this.far]:[this.near])for(const o of g.children){
   const u=o.userData;o.count=all&&u.tag!=='small'?u.all:u.first;o.visible=u.live&&o.count>0&&(mode==='main'?!(u.tag==='small'&&g===this.far):(mode==='c0'?true:mode==='c1'?u.tag!=='small':mode==='c2'?u.tag==='land'&&!u.fine:u.tag!=='small'&&!(mode==='reflect'&&u.skip)))
  }
 }
}
