// Sky, sun, cascaded shadows, precipitation and lamps of the Claude stage.
import * as T from 'three'
import {RGBELoader} from 'three/addons/loaders/RGBELoader.js'
import {pos,region,band,sm,mix,rand,clamp,tunnel,edge,bridge,viaduct} from './path.js'
import {add,shared} from './road.js'
import {setAir,air,setLamp,sideCode,cabin} from './chunks.js'
import {flora,tick} from './flora.js'
import {relief} from './relief.js'
const fs=require('fs'),{PI,sin,cos,abs,pow,exp,max,min,atan2}=Math,V=T.Vector3,C=T.Color
// file, gain, sun colour, sun power, sun azimuth from the road axis (deg), elevation override
const SKIES={
 clear:['kloofendal_43d_clear',.98,[1,.935,.82],10.6,47],cloud:['kloofendal_48d_partly_cloudy',.92,[1,.93,.815],9.8,52],
 grey:['overcast_soil',.80,[.93,.97,1],.9,40],mist:['kloofendal_misty_morning',.74,[1,.97,.92],.62,30],storm:['kloofendal_overcast',.70,[.84,.91,1],.34,30],
 sunset:['qwantani_sunset',.60,[1,.66,.34],10.0,17,9.0],dusk:['belfast_sunset',.58,[1,.62,.30],8.4,17,7.4],dawn:['qwantani_dawn',.62,[1,.76,.50],5.6,-15,10.5],night:['qwantani_night',.030,[.62,.76,1],.30,38,38]}
function choose(w,day){
 if(day===2)return 'night'
 if(w===5)return 'storm'
 if(w===2||w===4||w===6)return 'grey'
 if(w===3)return day===1?'dusk':day===3?'dawn':'mist'
 if(day===1)return w===0?'sunset':'dusk'
 if(day===3)return 'dawn'
 return w===0?'clear':'cloud'
}
function loadSkies(renderer){
 const meta=JSON.parse(fs.readFileSync('assets/claude/sky/sky.json','utf8')),out={},pm=new T.PMREMGenerator(renderer)
 for(const [k,spec] of Object.entries(SKIES)){
  const file=spec[0],m=meta[file],t=new T.TextureLoader().load('assets/claude/sky/'+file+'.jpg')
  t.colorSpace=T.NoColorSpace;t.wrapS=T.RepeatWrapping;t.wrapT=T.ClampToEdgeWrapping;t.minFilter=t.magFilter=T.LinearFilter;t.generateMipmaps=false
  const b=fs.readFileSync('assets/claude/sky/'+file+'.hdr'),h=new RGBELoader().setDataType(T.FloatType).parse(b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)),d=h.data,W=h.width,H=h.height
  // The lower hemisphere of the light probe is ground, not a mirrored sky.
  for(let y=(H*.503)|0;y<H;y++)for(let x=0;x<W;x++){const i=(y*W+x)*4;d[i]=d[i+1]=.105;d[i+2]=.072}
  const up=[0,0,0],hz=[0,0,0];let n=0,nh=0
  for(let y=0;y<H/2;y++){const e=(y+.5)/H*PI,s=sin(e)*cos(e);for(let x=0;x<W;x+=4){const i=(y*W+x)*4;for(let c=0;c<3;c++)up[c]+=min(d[i+c],4)*s;n+=s;if(y>H*.40&&y<H*.485){for(let c=0;c<3;c++)hz[c]+=min(d[i+c],2.5);nh++}}}
  const e=new T.DataTexture(d,W,H,T.RGBAFormat,T.FloatType);e.colorSpace=T.LinearSRGBColorSpace;e.mapping=T.EquirectangularReflectionMapping;e.flipY=true;e.magFilter=e.minFilter=T.LinearFilter;e.needsUpdate=true
  out[k]={map:t,env:pm.fromEquirectangular(e).texture,meta:m,up:up.map(v=>v/n),hz:hz.map(v=>v/nh),spec};e.dispose()
 }
 pm.dispose();return out
}
function particles(sky){
 // Drops and flakes are drawn after temporal filtering, which would otherwise average them away.
 const scene=new T.Scene();
 const r=rand(297),p=[],s=[],N=9000
 for(let i=0;i<N;i++){const x=r()*46-23,y=r()*25,z=r()*46-23;p.push(x,y,z,x,y,z);s.push(x,y,z)}
 const wind={value:new V()},veil={velT:{value:null},ipx:{value:new T.Vector2()}}
 const make=(p,snow)=>{
  const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3))
  const mat=new T.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{clock:shared.clockTime,amount:{value:0},flakes:{value:+snow},wind,gain:{value:1},...veil},
  vertexShader:`uniform float clock,flakes;uniform vec3 wind;varying float fade,vz;void main(){vec3 p=position;float seed=fract(sin(dot(position,vec3(3.1,7.7,5.3)))*91.7);
  float fall=mix(15.+6.*seed,1.7+1.2*seed,flakes);p.x+=clock*mix(1.6,1.1,flakes)+flakes*sin(clock*1.3+p.y+seed*9.)*.5;p.y-=clock*fall;p.z+=flakes*cos(clock+seed*20.)*.4;
  p=mod(p-cameraPosition+vec3(23.,12.5,23.),vec3(46.,25.,46.))-vec3(23.,12.5,23.);
  vec3 vel=vec3(1.6,-fall,0.)-wind;if(flakes==0.&&gl_VertexID%2==1)p+=vel*.017;
  vec4 v=viewMatrix*vec4(cameraPosition+p,1.);vz=-v.z;fade=smoothstep(.7,3.,-v.z)*(1.-smoothstep(9.,22.,length(p)))*(.4+.6*seed);
  gl_Position=projectionMatrix*v;gl_PointSize=clamp(projectionMatrix[1][1]*(13.+11.*seed)/max(-v.z,.3),1.2,17.);}`,
  fragmentShader:`uniform float amount,flakes,gain;uniform sampler2D velT;uniform vec2 ipx;varying float fade,vz;void main(){if(texture2D(velT,gl_FragCoord.xy*ipx).z<vz)discard;float a=amount*fade;if(flakes>.5)a*=1.-smoothstep(.45,1.,length(gl_PointCoord-.5)*2.);gl_FragColor=vec4(vec3(.62,.68,.74)*gain,a);}`})
  const o=snow?new T.Points(g,mat):new T.LineSegments(g,mat);o.frustumCulled=false;o.renderOrder=20;scene.add(o);return o
 }
 const rain=make(p,false),snow=make(s,true),lightning=new T.Group();sky.add(lightning)
 const mat=new T.LineBasicMaterial({color:new C(26,30,44),fog:false})
 function bolt(pt,n,len){const list=[pt];for(let i=0;i<n;i++){const next=pt.clone().add(new V((r()-.53)*len,-len*.74,(r()-.5)*len));if(n>24&&r()<.16)bolt(next,10,len*.57);list.push(next);pt=next}lightning.add(new T.Line(new T.BufferGeometry().setFromPoints(list),mat))}
 bolt(new V(120,330,-720),52,9)
 const update=(k,flash,gain)=>{
  wind.value.set(-sin(k.heading||0)*k.speed,0,-cos(k.heading||0)*k.speed)
  rain.visible=k.rain>0&&k.tunnel<.4;rain.geometry.setDrawRange(0,k.rain<.6?7000:N*2);rain.material.uniforms.amount.value=(k.inside?.09+.12*k.rain:.12+.20*k.rain)*(1-k.tunnel);rain.material.uniforms.gain.value=gain
  snow.visible=k.weather===6&&k.tunnel<.4;snow.material.uniforms.amount.value=.8;snow.material.uniforms.gain.value=gain*1.5
  lightning.visible=flash>.2;lightning.position.copy(pos(k.s));lightning.rotation.y=Math.floor(k.time/6.6)*1.7%1.1-.4
 }
 return {update,scene,veil,on:()=>rain.visible||snow.visible}
}
let halo
export function haloMap(){
 if(!halo){const g=document.createElement('canvas');g.width=g.height=128;const a=g.getContext('2d'),f=a.createRadialGradient(64,64,0,64,64,64);for(const [d,w] of [[0,1],[.05,.7],[.14,.26],[.4,.06],[1,0]])f.addColorStop(d,'rgba(255,255,255,'+w+')');a.fillStyle=f;a.fillRect(0,0,128,128);halo=new T.CanvasTexture(g)}
 return halo
}
export const CASC=[{half:17,size:2048,ahead:7,far:240,nb:.018,bias:-.00022,soft:2.6},{half:66,size:2048,ahead:44,far:420,nb:.05,bias:-.0004,soft:1.9},{half:290,size:2048,ahead:215,far:1300,nb:.22,bias:-.0009,soft:1.5}]
export function atmosphere(scene,renderer,back){
 const skies=loadSkies(renderer),suns=CASC.map((c,i)=>{
  const l=new T.DirectionalLight(0xffffff,i?0:3);l.castShadow=true;l.shadow.mapSize.set(c.size,c.size);Object.assign(l.shadow.camera,{left:-c.half,right:c.half,top:c.half,bottom:-c.half,near:1,far:c.far});l.shadow.camera.updateProjectionMatrix()
  l.shadow.normalBias=c.nb;l.shadow.bias=c.bias;l.shadow.radius=c.soft;l.shadow.autoUpdate=false;scene.add(l,l.target);return l})
 const fill=new T.HemisphereLight(0xffffff,0x888877,1.5);scene.add(fill)
 scene.fog=new T.FogExp2(0xc9d9e8,.0004)
 const u={sun:{value:new V()},sunColor:{value:new C()},skyUp:{value:new C()},sky:{value:null},gain:{value:1},spin:{value:0},cut:{value:.515},flash:{value:0},disc:{value:1},veil:{value:0},tintK:{value:1},horizon:{value:new C()},clockT:shared.clockTime}
 const dome=add(back,new T.SphereGeometry(7000,48,30),new T.ShaderMaterial({uniforms:{...u,airData:{value:air}},side:T.BackSide,depthWrite:false,
 vertexShader:'varying vec3 dir;void main(){dir=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);gl_Position.z=gl_Position.w*.999999;}',
 fragmentShader:`uniform vec3 sunColor,sun,horizon;uniform float gain,spin,flash,cut,disc,veil,clockT,tintK;uniform sampler2D sky;uniform vec4 airData[5];varying vec3 dir;
 ${sideCode}
 vec3 look(vec3 d,float sh){float el=asin(clamp(d.y,-1.,1.));vec2 p=vec2(atan(d.z,d.x)*.15915494+.5+spin,1.-(.5-el*.318309886)/cut);p.x+=sh/max(cos(el),.25);p.y=max(p.y,.034);vec3 e=pow(textureLod(sky,p,0.).rgb,vec3(2.2));return e/max(vec3(1.)-e,vec3(.004));}
 void main(){vec3 d=normalize(dir);
 // Two overlapping drift phases carry the clouds without a visible reset.
 float t=clockT*.011,a=fract(t),b=fract(t+.5),w=abs(a*2.-1.),up=smoothstep(.02,.35,d.y)*.030;
 vec3 color=mix(look(d,(a-.5)*up),look(d,(b-.5)*up),w)*gain;{float l=dot(color,vec3(.3,.6,.1));color=max(mix(vec3(l),color,tintK),0.);}
 float mu=dot(d,sun),ang=acos(clamp(mu,-1.,1.));color+=sunColor*disc*(smoothstep(.0066,.0050,ang)*52.+.00126/(.0016+ang*ang*9.)+exp(-ang*9.)*.045);
 float hz=exp(-max(d.y,0.)*mix(17.,5.,veil));vec3 glow=airData[1].rgb*(pow(max(mu,0.),5.)*.42+pow(max(mu,0.),28.)*.8)*airData[0].w;
 color=mix(color,horizon*skySide(d)+glow,clamp(hz*mix(.55,1.,veil)+veil*.62,0.,1.));color+=flash*vec3(.48,.58,.96);gl_FragColor=vec4(color,1.);}`}),false,false)
 dome.renderOrder=-100;dome.frustumCulled=false
 const range=relief(back,u),fx=particles(scene),head=[]
 for(const side of [-1,1])head.push({position:new V(),target:new V(),intensity:0})
 // Fittings travel between poles only when outside their falloff.
 const poles=Array.from({length:4},()=>{const source={position:new V(),intensity:0},ring=new T.Sprite(new T.SpriteMaterial({map:haloMap(),transparent:true,depthWrite:false,blending:T.AdditiveBlending,color:0xffe0b0,fog:false}));ring.scale.set(3.4,3.4,1);scene.add(ring);return {source,ring}})
 function illuminate(s,k){
  for(let j=0;j<poles.length;j++){
   if(k.tunnel>.35){
    // Ceiling lamps pass overhead one after another.
    const n=(Math.round((s+9)/16)+j-1)*16,{source,ring}=poles[j],q=pos(n,0,6.1),f=1-sm(26,34,abs(n-s-9));source.position.copy(q);source.intensity=34*f*sm(.35,.8,tunnel(n));source.warm=1;ring.visible=false;continue
   }
   poles[j].source.warm=0;
   const n=(Math.round((s/40-j)/4)*4+j)*40,part=region(n),{source,ring}=poles[j],on=(part===2||part===4||bridge(n)>.01||viaduct(n)>.01)?k.night*sm(78,50,abs(n-s-12)):0
   const q=pos(n,(n%80?1:-1)*(edge(n)-1.35),8.24);source.position.copy(q);source.intensity=on*(part===4?88:62);ring.visible=on>.01;ring.material.opacity=on*.8;ring.position.copy(q)
  }
 }
 const sunV=new V(),side=new V(),upv=new V(),q=new T.Quaternion(),m4=new T.Matrix4(),cc=new V(),fwd=new V()
 let previous=-1,adapt=0
 // Shadow cascades follow the view and snap to whole texels.
 // The two outer suns only cast shadows. With source and target in one point their direction is a constant and is never uploaded.
 const still_=l=>l.target.matrixWorld.copyPosition(l.matrixWorld)
 // The wide maps take the frames in which neither the mirrors nor the road reflection are drawn.
 function cascades(eye,dir,still,frame){
  fwd.set(dir.x,0,dir.z).normalize();m4.lookAt(sunV,new V(),new V(0,1,0));q.setFromRotationMatrix(m4);side.set(1,0,0).applyQuaternion(q);upv.set(0,1,0).applyQuaternion(q)
  suns.forEach((l,i)=>{
   const c=CASC[i],due=i===0||i===1&&frame%4===2||i===2&&frame%8===6||still||!l.shadow.map;l.shadow.needsUpdate=due;if(!due){if(i)still_(l);return}
   cc.copy(eye).addScaledVector(fwd,c.ahead);cc.y=eye.y-2;const tx=c.half*2/c.size,a=cc.dot(side),b=cc.dot(upv);cc.addScaledVector(side,Math.round(a/tx)*tx-a).addScaledVector(upv,Math.round(b/tx)*tx-b)
   l.target.position.copy(cc);l.position.copy(cc).addScaledVector(sunV,c.far*.55);l.target.updateMatrixWorld();l.updateMatrixWorld()
  })
 }
 const res={suns,rest:still_,u,fall:fx,cascades,look:{exposure:1,key:-1.6,auto:.42,sat:1.1,contrast:1.1,warm:[1,1,1],bloom:.05},shaft:{beam:new C(),density:.0016,g:.72,low:new V()},range,
 update(k,dt,rig){
  const {s,weather:w,time,day}=k,night=day===2,rain=w===4?.38:w===5?1:0,warm=day===1||day===3
  const name=choose(w,day),S=skies[name],[,gain,sc,power,az,elO]=S.spec
  k.night=night?1:w===5?.5:w===3?.24:warm?.22:0;k.tunnel=tunnel(s)
  // Daylight that reaches the trim through all the glass of the cab.
  cabin[0]=mix(night?.30:w===5||warm?.68:.88,.36,k.tunnel)
  const shade=k.tunnel*(1-.83*sm(76,0,s<5000?2420-s:9660-s));adapt+=(k.tunnel-adapt)*(1-exp(-dt*2.35))
  if(previous!==w){if(w===7)k.wet=.98;previous=w}
  k.rain=rain;k.wet=clamp(k.wet+dt*(rain>0?.25*rain:-.032));k.thunder=w===5?(time+.6)%6.6:-1
  const flash=w===5?exp(-k.thunder*11)+.54*exp(-abs(k.thunder-.23)*43):0
  shared.wet.value=k.wet;shared.nightVal.value=k.night;shared.clockTime.value=time;shared.snow.value=w===6?.9:0;shared.rainAmt.value=rain
  flora.clock.value=time;flora.snow.value=w===6?.85:0;flora.wet.value=k.wet;tick.value=(tick.value+1)%256
  shared.lampGlow.value=region(s)>=2?k.night*.74:0;illuminate(s,k)
  const el=(elO??S.meta.sunElev)*PI/180,A=az*PI/180;sunV.set(sin(A)*cos(el),sin(el),-cos(A)*cos(el));u.sun.value.copy(sunV)
  u.sky.value=S.map;u.gain.value=gain;u.cut.value=S.meta.cut;u.spin.value=S.meta.sunU-(atan2(sunV.z,sunV.x)/(2*PI)+.5);u.flash.value=flash*.5;u.tintK.value=w<2&&!warm&&!night?1.12:warm?.94:1;u.disc.value=w===0||w===1||w===7||night?(night?.35:1):w===3&&warm?.3:0
  scene.environment=S.env;scene.environmentRotation.y=u.spin.value*2*PI;scene.environmentIntensity=(gain+flash*.4)*(1-.93*shade)
  const soft=w===3&&warm?.22:w===7?.86:1,sun=suns[0];sun.color.setRGB(...sc,T.LinearSRGBColorSpace);sun.intensity=power*soft*(1-shade*.97)+flash*6;u.sunColor.value.copy(sun.color).multiplyScalar(power*soft+flash*6)
  const up=S.up,hz=S.hz,gb=.05*power*.1;fill.color.setRGB(...up,T.LinearSRGBColorSpace);fill.groundColor.setRGB(.34*up[0]+gb*sc[0],.33*up[1]+gb*sc[1],.27*up[2]+.7*gb*sc[2],T.LinearSRGBColorSpace);fill.intensity=gain*PI*(1-.92*shade)*(night?3.6:w<2&&!warm?.80:1)+flash*2+.07*k.tunnel
  u.skyUp.value.setRGB(up[0]*gain,up[1]*gain,up[2]*gain,T.LinearSRGBColorSpace)
  const fog=scene.fog,t=night?[.6,.75,1.15]:w===5?[.90,.98,1.10]:warm?[1.03,.99,.86]:w<2?[.86,.98,1.16]:[1,1,1];fog.density=[.00006,.00008,.00018,.0095,.0005,.00062,.0019,.00018][w]+(warm?.00005:0)
  fog.color.setRGB(hz[0]*gain*t[0],hz[1]*gain*t[1],hz[2]*gain*t[2],T.LinearSRGBColorSpace).multiplyScalar(night?.75:.96)
  u.horizon.value.copy(fog.color);fog.color.multiplyScalar(1-.93*shade);if(flash)fog.color.addScalar(flash*.16);u.veil.value=[0,.0,.05,1,.20,.16,.5,.03][w]
  // Low mist pools in the valley at dawn; wet weather lowers the cloud base onto the slopes.
  const y0=pos(s).y,town=region(s)===3?1:0,low=[.00004,.00005,.00018,.004,.0005,.0007,.0012,.00045][w]+(warm?.00016+.0002*town:0);setAir(2,y0-6,[.05,.05,.04,.02,.025,.022,.02,.045][w],low,time)
  setAir(3,y0+[1e5,1e5,620,120,430,400,340,560][w],[1,1,120,60,95,80,110,110][w],[0,0,.6,1,.85,.88,.95,.4][w],air[15])
  const lobe=power*soft*(1-shade)*(w>=2&&w<=6&&!warm?.35:1);setAir(0,sunV.x,sunV.y,sunV.z,1);setAir(1,sc[0]*lobe*.040,sc[1]*lobe*.036,sc[2]*lobe*.031,w===1?.9:w===7?.8:w===0&&!warm?.35:warm&&w<2?.5:0);setAir(4,{clear:.20,cloud:.24,grey:.14,mist:.10,storm:.18,sunset:.38,dusk:.42,dawn:.30,night:.15}[name]??.15,0,0,k.wet)
  res.shaft.beam.setRGB(...sc,T.LinearSRGBColorSpace).multiplyScalar(power*soft*(1-shade)*(night?.4:1));res.shaft.density=fog.density*.9+(warm?.00017:.00004);res.shaft.low.set(y0-6,.05,low*.9)
  const reg=region(s);flora.tint.value.set([.94,.90,.98,1.03,1][reg],[1.0,.96,1.0,.99,1][reg],[.94,1.02,.92,.88,1][reg])
  const L=res.look;L.exposure=night?2.15:w===5?.86:w===3?.92:warm?1.10:.94;L.auto=night?.12:.42+.2*adapt;L.key=Math.log(night?.09:w===5?.235:w===3?.27:warm?.25:.255);L.sat=[1.06,1.05,1.0,.95,.98,.97,.96,1.05][w]*(warm?1.05:1);L.contrast=[1.24,1.24,1.20,1.10,1.22,1.24,1.15,1.24][w];L.warm=night?[.93,.98,1.12]:warm?[1.03,1,.965]:[1.015,1,.985];L.bloom=night?.10:warm?.075:w===3?.09:.045
  L.lo=night?.010:warm?.034:[.026,.024,.040,.020,.045,.045,.028,.044][w];L.hi=night?.97:warm?.96:[.865,.865,.82,.92,.81,.785,.90,.87][w];L.lo=mix(L.lo,.015,adapt);L.hi=mix(L.hi,.95,adapt)
  // One of three baked sun positions gives the relief its cast shadows.
  const low_=warm&&w!==2&&w<4,pick=w===2||w>=4&&w<7||w===3&&!warm?[0,0,0,0]:day===3?[0,0,1,1]:low_?[0,1,0,1]:[1,0,0,1]
  range.update(s,fog.color,fog.density,{pick});dome.position.copy(pos(s))
  fx.update(k,flash,(up[1]*gain+.02)*(night?1.6:1.05)+flash)
  const active=k.lights||k.tunnel>.01||night;rig.tractor.updateMatrixWorld()
  for(let j=0;j<2;j++){const l=head[j],sd=j?1:-1;l.position.copy(rig.tractor.localToWorld(new V(sd*.82,.91,-1.69)));l.target.copy(rig.tractor.localToWorld(new V(sd*2.1,-1.1,-34)));l.intensity=active?(k.lights?330:210)*(night?1:.8):0
   const f=l.target.clone().sub(l.position).normalize();setLamp(j,l.intensity>0?l.position:null,150,l.intensity,l.intensity*.855,l.intensity*.665,1.22,f.x,f.y,f.z,cos(.42),cos(.42*(1-.72)))
  }
  for(let j=0;j<poles.length;j++){const q=poles[j].source,v=q.intensity;setLamp(2+j,v>.02?q.position:null,q.warm?26:38,v,v*(q.warm?.66:.74),v*(q.warm?.36:.45),1.7)}
  // Two patrol cars at the crash site throw real blue light across the road.
  for(let j=0;j<2;j++){const on=abs(s-14800)<260&&!k.test&&sin(time*23+j*PI)>.03,v=k.night>.5?190:5;setLamp(6+j,on?pos(j?14822:14773,j?7.2:6.9,2.1):null,46,v*.012,v*.13,v,1.75)}
 }}
 return res
}
