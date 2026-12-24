import {createCanvas} from '@napi-rs/canvas'
import {createRig} from '../src/rig.js'
globalThis.document={createElement:()=>createCanvas(1,1)}
for(let i=0;i<4;i++){
 let start=performance.now()
 let rig=createRig({truck:i%3,trailer:i,paint:'#0b5660',rims:0,lamps:true,bar:true,beacon:true})
 for(let j=0;j<20;j++)rig.update({s:0,time:j/10,speed:5,steer:.6,impact:21,crash:j/10},.1)
 let total=0,ms=0
 for(const g of [rig.tractor,rig.trailer])g.traverse(m=>{
  if(!m.geometry)return
  m.geometry.computeBoundingSphere()
  if(!isFinite(m.geometry.boundingSphere.radius))throw Error('NaN mesh')
  ms++;total+=(m.count||1)*m.geometry.index.count/3
 })
 console.log(i,'duration',Math.round(performance.now()-start),ms,total);rig.dispose()
}
