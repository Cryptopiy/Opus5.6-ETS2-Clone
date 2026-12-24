// Звук без устройства вывода: двенадцать положений по 8 секунд пишутся в WAV, разбор делает tools/audio_check.py.
import {createAudio} from '../src/audio.js'
import {createAmbience} from '../src/ambience.js'
const fs=require('fs'),out=process.argv[2]
const wav=(f,a)=>{const h=Buffer.alloc(44),n=a.length*2;h.write('RIFF',0);h.writeUInt32LE(36+n,4);h.write('WAVEfmt ',8);h.writeUInt32LE(16,16);h.writeUInt16LE(1,20);h.writeUInt16LE(2,22);h.writeUInt32LE(48000,24);h.writeUInt32LE(192000,28);h.writeUInt16LE(4,32);h.writeUInt16LE(16,34);h.write('data',36);h.writeUInt32LE(n,40);fs.writeFileSync(f,Buffer.concat([h,Buffer.from(a.buffer,a.byteOffset,n)]))}
const base={speed:20,gas:.5,rpm:1250,gear:9,engine:true,inside:true,crash:-1,impact:0,thunder:-1,rain:0,wet:0,tunnel:0,brake:false,horn:false,left:false,right:false,wipers:false},none=()=>[]
const cases={
 'кабина-ход':[{},none],'снаружи-ход':[{inside:false},none],'холостой':[{speed:0,gas:0,rpm:610},none],
 'разгон':[(t)=>({speed:4+t*1.6,gas:1,rpm:900+((t*330)%900),gear:4+Math.floor(t/2.7)}),none],'торможение':[t=>({speed:Math.max(0,22-t*3.6),gas:0,rpm:Math.max(620,1300-t*110),brake:t<6.5,inside:false}),none],
 'гроза-кабина':[t=>({rain:1,wet:.95,wipers:true,thunder:(t+.6)%6.6}),none],'дождь-снаружи':[{rain:1,wet:.95,inside:false},none],'тоннель':[t=>({tunnel:Math.min(1,Math.max(0,t-1)),inside:false}),none],
 'обгон-фурой':[{inside:false,speed:18},t=>[{id:3,d:(t-4)*-9,x:-3.6,speed:27,rel:9,heavy:true}]],'сигнал':[t=>({horn:t>1&&t<4,inside:false}),none],
 'удар':[t=>t<2?{speed:16.7}:{speed:0,gas:0,engine:false,crash:t-2,impact:16.7,rpm:600},none],'запуск-и-остановка':[t=>({speed:0,gas:0,rpm:620,engine:t>1&&t<6}),none]}
for(const [name,[f,near]] of Object.entries(cases)){
 const play=createAmbience(createAudio()),n=400,a=new Int16Array(n*1920),k={...base}
 for(let i=0;i<60;i++)play({...base,...(typeof f==='function'?f(0):f),time:i*.02},near(0));for(let i=0;i<n;i++){const t=i*.02;Object.assign(k,base,typeof f==='function'?f(t):f,{time:t+2});a.set(play(k,near(t)),i*1920)}
 wav(out+'/'+name+'.wav',a)
}
