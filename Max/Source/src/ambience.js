// Stereo bed around the synthesised truck: neighbours passing with pan and Doppler, air, tyres,
// wet hiss and a diffuse tunnel tail. 48 kHz, blocks of 960 frames.
const {sin,cos,exp,abs,min,max,PI,tanh}=Math,RATE=48000
export function createAmbience(voice){
 let seed=90210;const noise=()=>{seed=(Math.imul(seed,1664525)+1013904223)|0;return seed/2147483648}
 let thudT=-1,crunch=0,boom=0,clank=0,tail=0,lo=[0,0],mid=[0,0],hiss=[0,0],wind=[0,0],gust=0,clock=0,wide=new Float32Array(64),wi=0,cabin=1
 const cars=Array.from({length:4},()=>({id:-1,gain:0,pan:0,pitch:1,phase:0,a:0,b:0,c:0,heavy:0}))
 // Eight mutually prime delays, cross fed between the ears.
 const lines=[1447,1933,2281,2719,3109,3571,4057,4513].map(n=>({b:new Float32Array(n),i:0,d:0}));let wetT=0
 return (k,heard=[])=>{
  const m=voice(k,640),out=new Int16Array(1920),v=abs(k.speed||0),inside=k.inside?1:0,tun=k.tunnel||0,wet=k.wet||0
  // Keep a slot for each neighbour while it is audible.
  for(const c of cars)c.goal=0
  for(const h of heard.slice(0,4)){
   let c=cars.find(c=>c.id===h.id)??cars.find(c=>c.goal===0&&c.gain<.004)??null;if(!c)continue
   if(c.id!==h.id){c.id=h.id;c.gain=0}
   const dist=Math.hypot(h.d,h.x),rel=h.rel*h.d/max(dist,1);c.goal=min(1,(h.heavy?46:22)/(dist*dist*.55+26))*min(1.2,.25+h.speed/18);c.panGoal=max(-1,min(1,h.x/max(dist,2.5)*1.15));c.pitchGoal=343/(343+max(-70,min(70,rel)));c.heavy=h.heavy
  }
  if(k.thud&&k.thud.t!==thudT){thudT=k.thud.t;crunch=k.thud.power;boom=k.thud.power;clank=0}
  const wl=.010+v*.00086,open=inside?.36:1
  for(let i=0;i<960;i++){
   const x=i*2/3,j=x|0,p=j?m[j-1]:tail,core=(p+(m[j]-p)*(x-j))/32768
   cabin+=(open-cabin)*.0004;gust+=((.75+.25*sin(clock*.7)+.2*sin(clock*1.9))-gust)*.0002;clock+=1/RATE
   const n0=noise(),n1=noise(),air=v*v*.000125*gust
   wind[0]+=(n0-wind[0])*(.018+wl);wind[1]+=(n1-wind[1])*(.018+wl)
   lo[0]+=(wind[0]-lo[0])*.05;lo[1]+=(wind[1]-lo[1])*.05
   hiss[0]+=(n0-hiss[0])*.42;hiss[1]+=(n1-hiss[1])*.42
   const roll=v*.0042*(1+wet*.5)
   let L=(wind[0]*air*2.1+lo[0]*roll*3.4+(n0-hiss[0])*wet*v*.0011)*cabin,R=(wind[1]*air*2.1+lo[1]*roll*3.4+(n1-hiss[1])*wet*v*.0011)*cabin
   for(const c of cars){
    if(c.gain<.0006&&!c.goal)continue
    c.gain+=(c.goal-c.gain)*.00035;c.pan+=((c.panGoal??0)-c.pan)*.0005;c.pitch+=((c.pitchGoal??1)-c.pitch)*.0006
    c.phase+=(c.heavy?47:78)*c.pitch/RATE;const q=c.phase%1
    c.a+=(noise()-c.a)*.10*c.pitch;c.b+=(c.a-c.b)*.03;c.c+=(noise()-c.c)*.5
    const s=((c.a-c.b)*(1.25+wet*.9)+(c.c*.14)*wet+(q<.5?q*4-1:3-q*4)*(c.heavy?.16:.05)+sin(c.phase*PI*4)*(c.heavy?.12:.03))*c.gain*cabin
    const e=(c.pan+1)*PI/4;L+=s*cos(e)*1.2;R+=s*sin(e)*1.2
   }
   if(crunch>.0008){crunch*=.99988;boom*=.99972;clank+=1/RATE;const t=clank,s=((n0-hiss[0])*.55*(.5+.5*sin(t*2300+sin(t*410)*4))+wind[0]*2.6+(sin(t*1870)*.10+sin(t*2711)*.07+sin(t*4310)*.05)*exp(-t*9))*crunch*crunch*1.5+sin(t*2*PI*(46-t*14))*boom*.8;L+=s;R+=s*.93}
   wide[wi]=core;const late=wide[(wi+31)&63];wi=(wi+1)&63
   L+=core*.92+late*.10;R+=core*.92-late*.10
   wetT+=(tun*(inside?.45:1)-wetT)*.00006
   if(wetT>.003){let a=0,b=0;const mono=(L+R)*.5;lines.forEach((l,q)=>{const y=l.b[l.i];l.d+=(y-l.d)*.38;if(q&1)a+=y;else b+=y;l.b[l.i]=mono*.42+l.d*.80;l.i=(l.i+1)%l.b.length});L+=a*.17*wetT;R+=b*.17*wetT}
   out[i*2]=tanh(L*1.02)*30500;out[i*2+1]=tanh(R*1.02)*30500
  }
  tail=m[639];return out
 }
}
