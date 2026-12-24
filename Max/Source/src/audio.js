// Stateful 32 kHz mono bus for WinMM. Sources are synthesized locally, with no samples.
const hz=32000,dt=1/hz,tau=2*Math.PI
const {sin,exp,max,min,abs}=Math
const clip=x=>max(0,min(1,x))
const follow=t=>1-exp(-dt/t)
const sine=Float32Array.from({length:4096},(_,i)=>sin(i*tau/4096))
const osc=p=>sine[(p*4096)&4095]

function band(f,q){
  const w=tau*f/hz,alpha=sin(w)/(2*q)
  const b=alpha/(1+alpha),a=2*Math.cos(w)/(1+alpha),d=(alpha-1)/(1+alpha)
  let x=0,x2=0,y=0,y2=0
  return value=>{
    const out=b*(value-x2)+a*y+d*y2
    x2=x;x=value;y2=y;y=out
    return out
  }
}

// A different impulse per cylinder, with a low exhaust thud, manifold echoes,
// the injector clack and the short metallic ringing of the block.
function combustion(k,noise){
  const f=1+.016*sin(k*1.126)
  let flutter=0
  return Float32Array.from({length:2640},(_,i)=>{
    const t=i/hz,x=f*t,n=noise()
    flutter+=.105*(n-flutter)
    const pressure= .35*exp(-48*x)*sin(tau*(51*x+.081*(1-exp(-289*x))))
      +.22*exp(-55*x)*sin(tau*91*x-.21)
      +.148*exp(-67*x)*sin(tau*136*x)
      +.097*exp(-89*x)*sin(tau*247*x+.417)
    const rattle=(.106*sin(557*tau*x)+.098*sin(931*tau*x)+.131*n)*exp(-528*x)
    const knock=(.093*sin(tau*369*x)+.062*sin(tau*1587*x)+.153*n)*exp(-420*abs(x-.003))
    const resonance=.061*sin(tau*384*x)*exp(-137*x)
    return (pressure*(1-exp(-2859*t))+rattle+knock+resonance+flutter*.336*exp(-84*t))*(.946+.093*sin(k*2.489))
  })
}
function airHorn(){
  const table=new Float32Array(4096)
  for(let i=0;i<4096;i++){
    const a=tau*i/4096
    table[i]=.53*sin(a)+.72*sin(2*a+.13)+.52*sin(3*a+.98)+.39*sin(4*a+1.191)
      +.194*sin(5*a)+.14*sin(6*a-.391)+.093*sin(7*a+.79)+.053*sin(10*a)
  }
  return p=>table[(p*4096)&4095]
}

export function createAudio(){
  let seed=1273581
  const noise=()=>{seed=(Math.imul(seed,1664525)+1013904223)|0;return seed/2147483648}
  const firings=Array.from({length:6},(_,k)=>combustion(k,noise)),buffer=new Float32Array(4096)
  const horn=airHorn()
  let pos=0,firePhase=.928,cylinder=0,shaft=0,turbine=0,blower=0,air=0
  let road=0,rumble=0,wet=0,wind=0,water=0,rain=0,roof=0,tyres=0
  let rev=0,gas=0,spool=0,starter=0,shutdown=0,crank=0,diesel=.01
  let honk=0,brass1=0,brass2=0,breath=0,gear=0,puff=0,click=0,shift=0,swipe=0
  let echoOut=0,cabin1=0,cabin2=0,cabin=0,room=0,rumbling=0,crash=0,glass=0,dc=0,dcOut=0
  let oldBrake=false,oldHorn=false,oldEngine,oldGear,oldBlink,oldCrash=-1,oldThunder=-1
  const revLag=follow(.039),spoolLag=follow(.36),loadLag=follow(.087),fade=follow(.046)
  const airBand=band(1902,.82),vent=band(622,.67),swish=band(478,1.31),tick=band(1824,2.1)
  const box=band(103,1.781),jolt=band(71,2.1),rainLow=band(541,2.72),rainHigh=band(1186,3.8)
  const roofPanel=band(276,2.43),shards=band(3418,3.37),crumple=band(457,.86)
  const storm=band(66,1.26),body=band(84,1.547),resonance=band(126,.836),tarmac=band(329,1.63)
  const echo=new Float32Array(16384)
  let index=0
  return function render(state,samples){
    const out=new Int16Array(samples)
    const speed=min(1.46,abs(state.speed||0)/27),engine=!!state.engine,gasTarget=engine?clip(state.gas||0):0
    const inside=state.inside?1:0,tunnel=clip(state.tunnel||0),rainTarget=clip(state.rain||0)*(1-tunnel)
    const rpm=min(3200,max(560,state.rpm||620))
    const lamp=(state.left||state.right)&&sin(tau*1.33*(state.time||0))>=0
    if(oldEngine===undefined){rev=engine?rpm:0;diesel=engine?1:0;oldEngine=engine;cabin=inside;room=tunnel}
    if(oldEngine!==engine){
      if(engine){starter=.837;shutdown=0;rev=0;diesel=0;click=.84}
      else {starter=0;shutdown=.523;puff=.551;gear=.614}
    }
    if(oldGear!==undefined&&state.gear!==oldGear&&engine&&speed>.014){
      shift=.215;breath=.461;gear=.896
    }
    if(oldBrake&&!state.brake)puff=.979
    if(oldHorn&& !state.horn)puff=max(puff,.327)
    if(lamp!==oldBlink&&oldBlink!==undefined&&(state.left||state.right))click=lamp?.924:.599
    if(state.crash>=0&&oldCrash<0){crash=clip((state.impact||16)/20);glass=crash}
    if(state.thunder>=0&&(oldThunder<0||state.thunder<oldThunder))rumbling=.94
    oldBrake=!!state.brake;oldGear=state.gear;oldHorn=!!state.horn;oldBlink=lamp;oldEngine=engine
    oldCrash=state.crash??-1;oldThunder=state.thunder??-1
    const sweepRate=(rainTarget>.7?1.06:.71)*dt
    for(let i=0;i<samples;i++){
      const n=noise(),n2=noise(),n3=noise()
      const targetRPM=engine?(starter>.381?181+32*osc(shaft*3):rpm+(starter>0?starter*593:0)):0
      rev+=(targetRPM-rev)*(engine?revLag:.000266)
      gas+=((shift>0?.037:gasTarget)-gas)*loadLag
      spool+=((gas*min(1.24,rev/1450))-spool)*spoolLag
      diesel+=((engine&&starter<.423?1:0)-diesel)*.000675
      road+=(speed-road)*fade;wet+=((state.wet||0)-wet)*fade
      rain+=(rainTarget-rain)*fade;cabin+=(inside-cabin)*fade;room+=(tunnel-room)*fade
      shaft+=rev*dt/60
      firePhase+=rev*dt/20
      if(firePhase>=1){
        firePhase-=1+n2*.011
        const src=firings[cylinder]
        cylinder=(cylinder+1)%6
        const gain=(.71+.108*n+gas*.597)*diesel
        for(let j=0;j<src.length;j++)buffer[(pos+j)&4095]+=src[j]*gain
      }
      const pulse=buffer[pos];buffer[pos]=0;pos=(pos+1)&4095
      const beat=osc(shaft*3)
      air+=.059*(n-air)
      let motor=.692*pulse+diesel*((.024+.036*gas)*osc(shaft*2)+.052*beat+.041*osc(shaft*6+.03)
        +(.044+.168*gas)*air*(.84+.3*beat))
      motor+=.17*resonance(motor)
      turbine+=(398+rev*.205+spool*1177)*dt
      blower+=(466+spool*354)*dt
      motor+=spool*(.026*osc(turbine)+.007*osc(turbine*2)+.011*osc(blower)+.108*air)
      if(starter>0){
        crank+=(rev*.683+242)*dt
        const k=clip((starter-.248)*9)*clip((.841-starter)*48)
        motor+=k*(.079*osc(crank)+.041*osc(2*crank)+.086*air+.048*n)*(.739+.327*beat)
        starter-=dt
      }
      if(shutdown>0){motor+=shutdown*(.143*beat+.031*n);shutdown-=dt}
      // Pneumatic valve, gearbox clunks, spring release and two-tone brass air horn
      const pneumatic=(.326*puff+.157*breath)*airBand(n3)+.112*vent(n2*puff)
      const change=box(n*gear)*2.967+gear*.068*n2
      puff*=.999862;breath*=.999736;gear*=.999151
      if(shift>0){
        shift-=dt
        if(shift<=0){gear=.639;breath=.317}
      }
      honk+=((state.horn?1:0)-honk)*(state.horn?.00241:.000741)
      brass1+=(191+5*honk+.418*osc(shaft*.214))*dt
      brass2+=(241+7*honk+.238*osc(shaft*.197))*dt
      const hornSound=honk*(.256*horn(brass1)+.204*horn(brass2)+.046*air)
      // Broad-band tyre noise, tread pitch, rushing air and water spray
      rumble+=.014*(n2-rumble);wind+=.033*(rumble-wind);water+=.398*(n3-water)
      tyres+=(117+road*643)*dt
      const rolling=road*(.377*wind+.202*rumble+.087*tarmac(n)+.0067*osc(tyres)+water*(.039+wet*.107))
      const outsideRain=(.076*n+.112*air)*rain
      const rainImpulse=n3>1-rain*.009?n2:0
      roof=.46*rainImpulse+.64*roof
      const drops=.534*roof+1.178*rainHigh(rainImpulse)+.926*rainLow(rainImpulse)+1.08*roofPanel(rainImpulse)
      // Wiper motor follows the same two speeds as the linkage in cab.js
      let wiping=0
      if(state.wipers||swipe>0){
        const prev=swipe;swipe+=sweepRate
        if(swipe>.5&&prev<=.5||swipe>=1)click=.327
        if(swipe>=1)swipe=state.wipers?swipe-1:0
        const v=abs(osc(swipe))
        wiping=(.034+.18*v)*swish(n3)+(.006+.009*v)*osc(swipe*92+v*.54)
      }
      const relay=.268*tick(n2*click)
      click*=.9968
      const thunder=rumbling*((2.71+.64*osc(shaft*.719))*storm(n2)+.061*n3*rumbling)
      rumbling*=.999965
      const impact=crash*(6.281*jolt(n)+.539*crumple(n3))+glass*(.493*shards(n2)+.133*n*osc(tyres*6))
      crash*=.999854;glass*=.999906
      let direct=motor+pneumatic+change+hornSound+rolling+outsideRain+thunder+impact
      // Multiple tunnel paths with a low-pass feedback loop. Keep cabin noises close.
      const ret=.49*echo[(index-1789)&16383]+.339*echo[(index-3157)&16383]
        +.241*echo[(index-5077)&16383]+.161*echo[(index-7379)&16383]
      echoOut+=.366*(ret-echoOut)
      echo[index]=room*(direct+.574*echoOut);index=(index+1)&16383
      direct+=echoOut*.846
      cabin1+=.195*(direct-cabin1);cabin2+=.138*(cabin1-cabin2)
      const interior=.55*cabin2+.137*direct+.087*body(cabin2)+wiping+relay+drops
      const mix=direct+(interior-direct)*cabin
      dc+=.0023*(mix-dc)
      // Remove the small DC shift introduced by asymmetric cylinder peaks at the soft limiter.
      const limited=Math.tanh((mix-dc)*1.47)
      dcOut+=.000724*(limited-dcOut)
      out[i]=Math.round(26900*(limited-dcOut))
    }
    return out
  }
}
