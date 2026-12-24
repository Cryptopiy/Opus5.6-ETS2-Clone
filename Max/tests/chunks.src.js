// Построение всех 150 секций без окна: ошибки, время шагов генератора, число объектов.
// Собирается и запускается tools/chunks.sh из папки Claude/engine.
import '../src/chunks.js'
import '../src/native.js'
import '../src/crash.js'
import * as T from 'three'
import {landscape} from '../src/nature.js'
import {ground,pos} from '../src/path.js'
const only=process.argv[2]?.split(',').map(Number),scene=new T.Scene(),water=new T.MeshBasicMaterial();let t0=performance.now()
const world=landscape(scene,null,water);console.log('init',(performance.now()-t0).toFixed(0)+'ms')
const big=[],sums=[];for(let id=0;id<30000;id+=200){if(only&&!only.includes(id))continue
 const it=world.make(id);let q,n=0,sum=0,worst=0,at=0;t0=performance.now();do{const a=performance.now();q=it.next();const d=performance.now()-a;sum+=d;if(d>worst){worst=d;at=n}n++;if(d>6)big.push([id,n,+d.toFixed(1)])}while(!q.done)
 const b=q.value;let tris=0,bad=0;b.root.traverse(o=>{const g=o.geometry;if(!g)return;const p=g.attributes.position;for(let i=0;i<p.count;i+=Math.max(1,p.count>>9))if(!Number.isFinite(p.getX(i)+p.getY(i)+p.getZ(i))){bad++;break}tris+=(g.index?g.index.count:p.count)/3*(o.count??g.instanceCount??1)})
 sums.push([id,sum,n,worst,at]);if(bad)console.log('NaN',id,bad);if(id%1000===0||only)console.log(id,'сумма',sum.toFixed(0)+'мс','шагов',n,'худший',worst.toFixed(1),'на шаге',at,'трава',b.lawn.children.reduce((a,o)=>a+o.geometry.instanceCount,0),'деревья',b.forest.length/8,'треуг.',(tris/1e6).toFixed(2)+'M');b.dispose()}
sums.sort((a,b)=>b[1]-a[1]);console.log('самые долгие',JSON.stringify(sums.slice(0,6).map(a=>a.map(v=>+v.toFixed(1)))));big.sort((a,b)=>b[2]-a[2]);console.log('крупные шаги',big.length,JSON.stringify(big.slice(0,24)))
