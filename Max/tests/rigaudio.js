import {createAudio} from '../src/audio.js'
import {state as k,config as c,motion,keys,reset} from '../src/drive.js'
import {tunnel} from '../src/path.js'
import fs from 'node:fs'

const SR=32000,N=640,dt=N/SR
const traffic={reset(){},obstacle(){return null}}
const sampleRoutes=[],statistics={}
const db=n=>n?Math.round(10*Math.log10(n)*10)/10:-Infinity
function stats(name,data){
 let e=0,avg=0,mx=0,hot=0,dh=0,prev=data[0],maxStep=0,maxBlockStep=0
 for(let i=0;i<data.length;i++){
   const x=data[i]/32768,d=(data[i]-prev)/32768
   avg+=x;e+=x*x;dh+=d*d
   mx=Math.max(mx,Math.abs(x));maxStep=Math.max(maxStep,Math.abs(d))
   if(i%N===0)maxBlockStep=Math.max(maxBlockStep,Math.abs(d))
   if(Math.abs(x)>=.95)hot++
   prev=data[i]
 }
 const row={
   dur:+(data.length/SR).toFixed(2),rmsdB:db(e/data.length),peakdb:db(mx*mx),avg:+(avg/data.length).toFixed(4),
   highdB:db(dh/data.length),maxStep:+maxStep.toFixed(3),boundary:+maxBlockStep.toFixed(3),percent95:+(hot*100/data.length).toFixed(3)
 }
 statistics[name]=row
 if(!Number.isFinite(mx)||mx>.9999)throw new Error('Invalid peak '+name)
}
function render(fn,name,seconds,script,persist=false){
 let frames=Math.round(seconds/dt),target=new Int16Array(frames*N)
 for(let i=0;i<frames;i++){
   const state=script(i*dt,i)
   let b=fn(state,N)
   if(!(b instanceof Int16Array)||b.length!==N)throw Error('Incorrect output')
   target.set(b,i*N)
 }
 stats(name,target)
 if(persist)sampleRoutes.push(Buffer.from(target.buffer))
 return target
}

const start=performance.now()
const idle={engine:true,inside:false,time:0,speed:0,rpm:655,gas:0,gear:0,thunder:-1,crash:-1}
let fn=createAudio()
render(fn,'off',.4,()=>({...idle,engine:false}),true)
render(fn,'starter',1,t=>({...idle,time:t}),true)
render(fn,'idle',1.8,t=>({...idle,time:t+1}),true)
const driveFrames=[]
Object.assign(c,{place:5,pilot:true})
reset(traffic,1870)
for(let i=0;i<44*50;i++){
  motion(traffic,dt)
  k.time+=dt;k.tunnel=tunnel(k.s);k.thunder=-1
  driveFrames.push({...k})
}
console.log('Real route',driveFrames[0].s,driveFrames.at(-1).s,'gear range',Math.min(...driveFrames.map(s=>s.gear)),Math.max(...driveFrames.map(s=>s.gear)),'max rpm',Math.max(...driveFrames.map(s=>s.rpm)))
for(const inside of [false,true]){
 const name=inside?'cab':'outside',fx=createAudio()
 const route=render(fx,name,44,(t,i)=>({...driveFrames[i],inside}),!inside)
 for(const [label,start,end] of [['open',2010,2050],['tunnel',2210,2250],['exit',2450,2490]]){
   const f1=driveFrames.findIndex(v=>v.s>=start),f2=driveFrames.findIndex(v=>v.s>=end)
   if(f1>=0&&f2>f1)stats(name+'-'+label,route.slice(f1*N,f2*N))
 }
}
for(const inside of [true,false]){
 const f1=driveFrames.findIndex(v=>v.s>=2210),f2=driveFrames.findIndex(v=>v.s>=2250)
 const fx=createAudio(),without=render(fx,inside?'cab-dry':'outside-dry',44,(t,i)=>({...driveFrames[i],inside,tunnel:0}))
 stats(inside?'cab-dry-2210':'outside-dry-2210',without.slice(f1*N,f2*N))
}
const cruise={...idle,gear:9,speed:23,rpm:1500,gas:.61}
const shots=[
 ['shift',1.3,t=>({...cruise,gear:t<.27?8:9,rpm:t<.27?1840:1360})],
 ['braking',.66,t=>({...idle,brake:true})],
 ['brake-release',.88,t=>({...idle,brake:false})],
 ['wiper',2.2,t=>({...idle,inside:true,wipers:true})],
 ['heavy-rain',2.1,t=>({...cruise,inside:true,wipers:true,rain:1,wet:1})],
 ['horn',1.8,t=>({...cruise,horn:t<1.6})],
 ['storm-horn-tunnel',2.4,t=>({...cruise,horn:true,tunnel:1,wet:1,gas:1,rpm:2176,thunder:t})],
 ['impact',2.5,t=>({...idle,engine:false,inside:false,crash:t,impact:30,brake:true})],
 ['start-cab',1.2,t=>({...idle,inside:true})],
 ['shutdown',2.4,t=>({...idle,inside:true,engine:false})],
 ['silence',1.4,t=>({...idle,engine:false})],
]
for(let [n,secs,props] of shots)render(fn,n,secs,t=>({...props(t),time:t}),true)
console.table(statistics)
console.log('Render duration, ms',Math.round(performance.now()-start))
fs.writeFileSync('tmp/rigsound.json',JSON.stringify(statistics,null,2))
const data=Buffer.concat(sampleRoutes),h=Buffer.alloc(44)
h.write('RIFF',0);h.writeUInt32LE(36+data.length,4)
h.write('WAVEfmt ',8);h.writeUInt32LE(16,16);h.writeUInt16LE(1,20);h.writeUInt16LE(1,22)
h.writeUInt32LE(32000,24);h.writeUInt32LE(64000,28);h.writeUInt16LE(2,32);h.writeUInt16LE(16,34)
h.write('data',36);h.writeUInt32LE(data.length,40)
fs.writeFileSync('tmp/rigroute.wav',Buffer.concat([h,data]))

