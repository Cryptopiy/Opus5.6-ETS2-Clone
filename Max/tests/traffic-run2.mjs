import {api} from '../src/path.js'
import {createTraffic} from '../src/traffic.js'
import {config,state,reset,motion} from '../src/drive.js'
import * as T from 'three'
const traffic=createTraffic(api)
for(let start of [0,13000,14630,17860])for(let density of [1,2,3]){
  Object.assign(config,{pilot:true,place:0,density})
  reset(traffic,start)
  let t=performance.now(),dt=.1,travel=0,minGap=Infinity,minSpeed=50,last=0,stuck=0,maxCars=0,acc=false,worst=0
  let near=[],v=new T.Vector3(),m=new T.Matrix4(),sizes=[2.17,2.4,2.445,2.94,4.76,8.29]
  for(let i=0;i<24000;i++){
    state.time+=dt
    motion(traffic,dt);traffic.update(state,dt)
    let o=traffic.obstacle(state)
    if(o&&o.gap<minGap){worst=state.s;minGap=o.gap}
    let cnt=0
    const pos=api.pos(state.s,state.x),fwd=api.yaw(state.s)
    for(let k=0;k<6;k++){
      const b=traffic.root.children[k];cnt+=b.count
      for(let j=0;j<b.count;j++){
        b.getMatrixAt(j,m);v.setFromMatrixPosition(m).sub(pos)
        if(m.elements[10]<0||Math.abs(v.z)>26)continue
        let dx=Math.abs(v.x*Math.cos(fwd)-v.z*Math.sin(fwd)),ds=-v.x*Math.sin(fwd)-v.z*Math.cos(fwd)
        if(ds<1.6+sizes[k]&&ds>-15.4-sizes[k]&&dx<(k>=4?2.45:2.13)){
          if(!near.length||Math.abs(near.at(-1)[0]-state.s)>45)near.push([Math.round(state.s),k,dx.toFixed(1),ds.toFixed(1)])
        }
      }
    }
    maxCars=Math.max(maxCars,cnt)
    if(i>150&&state.speed<minSpeed)minSpeed=state.speed
    if(i>150&&state.speed<.5)stuck++
    if(!isFinite(state.s)) throw new Error('route NaN')
    if(state.s<last&&last>29000){travel=30000+state.s;break}
    if(start===13000&&state.s>18300||start===14630&&state.s>15100||start===17860&&state.s>18300)break
    last=travel=state.s
    if(stuck>100){console.log('STUCK',state.s,traffic.obstacle(state));break}
  }
  console.log({density,start,travel,minSpeed,minGap,worst,maxCars,stuck,near})
}
