// Nordspur — road architecture. All local coordinates in metres, +Z is the front of a facade.
import * as T from 'three'
import {tex,shared} from './road.js'
import {cropland,fieldKind} from './path.js'
import {pic,leafMaterial,panel,KINDS,SPRUCE,OAK,MAPLE,BIRCH,BUSH} from './flora.js'
const SCANS={"brick": ["brick", [4.01, 6.27, 7.53]], "shingle": ["roofgrey", [3.78, 3.66, 3.65]], "stone": ["masonry", [3.22, 3.68, 4.18]], "plaster": ["plaster", [2.63, 2.88, 3.49]], "concrete": ["concrete", [2.01, 2.25, 3.16]], "timber": ["planks", [3.54, 4.11, 5.01]]}
const pi=Math.PI, tau=pi*2, sin=Math.sin, cos=Math.cos, V=T.Vector3, sides=[-1,1]
const geom={}, mats={}
// Snow lies on roofs, copings, sills and pavements.
function snowy(shader){
  shader.uniforms.snowS=shared.snow
  shader.fragmentShader=shader.fragmentShader.replace('#include <common>','#include <common>\nuniform float snowS;').replace('#include <lights_physical_fragment>',`if(snowS>.01){float lie=snowS*smoothstep(.40,.68,inverseTransformDirection(normal,viewMatrix).y);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.80,.84,.89),lie);roughnessFactor=mix(roughnessFactor,.9,lie);metalnessFactor*=1.-lie;}
#include <lights_physical_fragment>`)
}
function setup(){
  if(geom.box) return
  geom.box=new T.BoxGeometry()
  geom.pole=new T.CylinderGeometry(.5,.5,1,12)
  geom.mast=new T.CylinderGeometry(.24,.5,1,16)
  geom.spire=new T.ConeGeometry(.5,1,8)
  geom.ball=new T.IcosahedronGeometry(.5,0)
  geom.orb=new T.SphereGeometry(.5,10,7)
  const g=geom.gable=geom.box.clone(),p=g.attributes.position
  for(let i=0;i<p.count;i++) if(p.getY(i)>0) p.setZ(i,0)
  g.computeVertexNormals()
  const b=geom.blade=geom.box.clone(),q=b.attributes.position
  for(let i=0;i<q.count;i++) if(q.getY(i)>0) {q.setX(i,q.getX(i)*.08+.22);q.setZ(i,q.getZ(i)*.1)}
  b.computeVertexNormals()
  const loader=new T.TextureLoader()
  mats.leaves=leafMaterial({wind:.0,trans:.6})
  for(const c of ['ivy','hedge','boxhedge','beech'])geom[c]=panel(c)
  for(const c of ['geranium','petunia'])geom[c]=panel(c,1,.42,2)
  for(let [key,size] of Object.entries({brick:1.12,shingle:3.35,stone:3.15,paver:3.3,plaster:4,concrete:5,timber:3,siding:4,steel:4,glass:0,straw:2})){
    const scan=SCANS[key];let map=scan?pic(scan[0]):loader.load('./assets/land-'+key+'.jpg')
    map.colorSpace=T.SRGBColorSpace
    map.wrapS=map.wrapT=T.RepeatWrapping
    map.anisotropy=4
    let shiny=['steel','siding'].includes(key)
    let m=mats[key]=new T.MeshStandardMaterial({map,roughness:shiny?.53:key=='glass'?.21:.87,metalness:shiny?.23:.01})
    if(scan){m.normalMap=pic(scan[0]+'_n',false);m.normalScale.set(1.15,1.15);m.color.setRGB(...scan[1],T.LinearSRGBColorSpace);m.defines={...m.defines,PACKED_ROUGH:1};m.roughness=1}
    if(size){
      if(!scan){m.bumpMap=map;m.bumpScale=.009}
      // Match the physical texel size on both end walls, side faces and roof slopes.
      m.onBeforeCompile=shader=>{
        shader.vertexShader=shader.vertexShader.replace('#include <uv_vertex>',`
          #include <uv_vertex>
          vec3 d=vec3(length(instanceMatrix[0].xyz),length(instanceMatrix[1].xyz),length(instanceMatrix[2].xyz));
          vec3 face=abs(normal);
          vMapUv *= (face.x>.75?d.zy:face.y>.75?d.xz:d.xy)/${size.toFixed(3)};
          #ifdef USE_BUMPMAP
          vBumpMapUv = vMapUv;
          #endif
          #ifdef USE_NORMALMAP
          vNormalMapUv = vMapUv;
          #endif
        `)
        snowy(shader)
      }
      m.customProgramCacheKey=()=>key+'-s'
    }
  }
  mats.plain=new T.MeshStandardMaterial({roughness:.72});mats.plain.onBeforeCompile=snowy;mats.plain.customProgramCacheKey=()=>'plain-s'
  mats.lit=mats.glass.clone()
  mats.lamp=new T.MeshStandardMaterial()
  mats.beacon=new T.MeshStandardMaterial({color:0xf12b11,emissive:0xff2e0c,emissiveIntensity:2})
}
function rng(seed){
  let x=seed+437
  return ()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296}
}
const pos=new V(),scale=new V(),up=new V(0,1,0),dir=new V(),quat=new T.Quaternion(),euler=new T.Euler(),mx=new T.Matrix4(),col=new T.Color()
// Loads that move with a crane stay outside the shared pools. Each mesh borrows its own geometry over the common
// buffers and hands it back with the section, otherwise one vertex array would be rebuilt at every draw.
const spare={}
const borrow=kind=>{const l=spare[kind]??=[];if(l.length)return l.pop();const g=geom[kind],o=new T.BufferGeometry();for(const n in g.attributes)o.setAttribute(n,g.attributes[n]);o.setIndex(g.index);if(!g.boundingSphere)g.computeBoundingSphere();o.boundingSphere=g.boundingSphere;return o}
export const giveBack=o=>{if(o.userData.loan){spare[o.userData.loan].push(o.geometry);o.userData.loan=null}}
class Batch{
  constructor(parent){
    this.buf={};this.trees=[];this.parked=[]
    this.f=new T.Matrix4()
    this.root=new T.Group()
    parent.add(this.root)
  }
  plant(x,y,z,w,h,k,ang){
    const p=this.world(x,y,z),wide=w/h/KINDS[k].w
    this.trees.push(p.x,p.y,p.z,h,k,ang,Math.min(1.35,Math.max(.75,wide)),.84+.28*Math.abs(sin(ang*5.1)))
  }
  frame(p,yaw=0){this.f.makeRotationY(yaw).setPosition(p)}
  identity(){this.f.identity()}
  world(x,y,z){return new V(x,y,z).applyMatrix4(this.f)}
  add(c,m,kind){
    const id=kind+'_'+m,a=this.buf[id]??={m,kind,x:[],c:[],n:0}
    mx.compose(pos,quat,scale).premultiply(this.f).toArray(a.x,a.n*16)
    col.setHex(c).toArray(a.c,a.n*3)
    return a.n++
  }
  box(x,y,z,w,h,d,c,m='plain',rx=0,ry=0,rz=0,kind='box'){
    pos.set(x,y,z);scale.set(w,h,d)
    if(rx||ry||rz) quat.setFromEuler(euler.set(rx,ry,rz,'YXZ'))
    else quat.identity()
    return this.add(c,m,kind)
  }
  pole(x,y,z,w,h,c,m='plain',rx=0,rz=0,kind='pole'){
    return this.box(x,y,z,w,h,w,c,m,rx,0,rz,kind)
  }
  rod(a,b,w,c,m='plain',d=w,kind='box'){
    pos.lerpVectors(a,b,.5);dir.subVectors(b,a)
    scale.set(w,dir.length()+.002,d)
    quat.setFromUnitVectors(up,dir.normalize())
    this.add(c,m,kind)
  }
  line(x,y,z,X,Y,Z,w,c,m='plain',d=w){
    this.rod(new V(x,y,z),new V(X,Y,Z),w,c,m,d)
  }
  build(loan=false){this.loan=loan;const it=this.steps();let r;do{r=it.next()}while(!r.done);return r.value}
  *steps(){
    let k=0
    for(let {kind,m,n,x,c} of Object.values(this.buf)){
      if(++k%5===0)yield
      const mesh=new T.InstancedMesh(this.loan?borrow(kind):geom[kind],mats[m],n);if(this.loan)mesh.userData.loan=kind;if(m==='leaves')mesh.customDepthMaterial=mats.leaves.userData.depth
      mesh.instanceMatrix.array.set(x)
      mesh.instanceColor=new T.InstancedBufferAttribute(new Float32Array(c),3)
      mesh.castShadow=m!='lamp'&&m!='glass'&&m!='lit'
      mesh.receiveShadow=true;mesh.userData.fine=['plain','glass','lit','lamp','straw','paver','beacon'].includes(m)
      this.root.add(mesh)
    }
    this.buf=null
    return this.root
  }
}
function lamp(b,x,y,z,side,h){
  b.pole(x,y+h/2-.15,z,.14,h+.5,0x76828a)
  b.pole(x,y+.52,z,.23,1.3,0x69757a)
  b.line(x,y+h-.7,z,x+side*1.1,y+h,z,.105,0x78838b)
  b.box(x+side*1.45,y+h,z,.98,.15,.36,0x46525c)
  b.box(x+side*1.53,y+h-.09,z,.77,.055,.28,0xffefc6,'lamp')
}
function roof(b,W,D,H,rise,wall,m,tile,eaves=.52,mat='shingle'){
  b.box(0,H+rise/2,0,W,rise,D,wall,m,0,0,0,'gable')
  let angle=Math.atan2(rise,D/2),z=(D/2+eaves)/2,r=z/Math.cos(angle),w=W+eaves*2
  for(let a of sides){
    const y=H+rise-z*Math.tan(angle)
    b.box(0,y,z*a,w,.2,2*r+.12,tile,mat,angle*a)
    b.box(0,H-eaves*Math.tan(angle)-.115,2*z*a,w,.16,.13,0x473d35)
    for(let s of sides)b.box(s*(w/2-.01),y,z*a,.13,.245,2*r+.1,0x56493f,'plain',a*angle)
  }
  b.box(0,H+rise+.09,0,w+.06,.17,.23,tile)
}
function pane(b,x,y,z,w,h,trim,rand,shutters=0){
  const outer=rand()<.31?'lit':'glass'
  b.box(x,y,z,w+.22,h+.22,.15,0x594a40)
  b.box(x,y,z+.08,w+.1,h+.1,.11,trim)
  b.box(x,y,z+.12,w-.03,h-.03,.09,0xaaaeb5,outer)
  b.box(x,y,z+.176,.048,h,.045,trim)
  b.box(x,y+.165*h,z+.175,w,.048,.045,trim)
  b.box(x,y-h/2-.105,z+.11,w+.37,.115,.39,0xb6ab99,'stone')
  if(shutters) for(let d of sides){
    b.box(x+d*(w*.73+.12),y,z+.135,w*.42,h+.1,.15,shutters,'timber')
    for(let k of sides)b.box(x+d*(w*.73+.12),y+k*h*.34,z+.23,w*.415,.072,.054,shutters)
  }
}
// Garden greenery joins the shared forest: grown trees near the road, impostors farther away.
function bush(b,x,y,z,w,h,ang=0,kind='crown',c=0xefefd9){
  const q=Math.abs(ang*7|0);b.plant(x,y,z,w,h,h<3.4?BUSH[q%2]:kind==='pine'?SPRUCE[q%3]:kind==='birch'?BIRCH:q%2?OAK:MAPLE,ang)
}
// Window box: timber trough, a leaning and an upright strip of geraniums, trailing over the front.
function flowers(b,x,y,z,w,r){
  b.box(x,y,z,w,.17,.20,0x6d4a33,'timber')
  const kind=r()<.68?'geranium':'petunia',n=Math.max(1,Math.round(w/1.05)),d=w/n
  for(let i=0;i<n;i++){const u=x-w/2+(i+.5)*d,k=d*1.04;b.box(u,y+.10,z+.075,k,.92+.2*r(),1,0xffffff,'leaves',.22,r()<.5?pi:0,0,kind);b.box(u+.03,y+.13,z-.02,k,.86+.2*r(),1,0xe8efe2,'leaves',-.12,r()<.5?0:pi,0,kind)}
}
function house(b,s,side,api,r,smoke,chalet=false){
  const detail=rng(Math.floor(s*304+side*123))
  let W=chalet?9+r()*4:7.6+r()*4.1, D=7+r()*2,H=chalet?6.33+detail()*.85:r()<.69?5.84+detail():3.39+detail()*.62
  let rise=D*(chalet?.25:.34+r()*.17),x=side*((chalet?11:7.7)+D/2+r()*(chalet?4:3.4)), f=D/2
  let h=api.ground(s,x)+.09
  let yaw=api.yaw(s)-side*pi/2+(detail()-.5)*(chalet?.44:.125)
  if(detail()<(chalet?.37:.217)&&Math.abs(x)>13.15)yaw+=pi*.5*side
  b.frame(api.pos(s,x,h),yaw)
  // Cottages of rubble stone and weathered brick, a few rendered in lime wash.
  const pick=r(),kind=chalet?0:r(),m=chalet?'timber':kind<.44?'stone':kind<.84?'brick':'plaster'
  const wall=chalet?[0x886141,0x684d34,0x80563c,0x9d7958][detail()*4|0]:(m==='stone'?[0xdcc8a6,0xc9b89b,0xbcb09c,0xd2ba94]:m==='brick'?[0xa9735c,0x9d6852,0xb58166,0x93624f]:[0xe4dac6,0xd8c9ae,0xe0d4c0,0xcbbda0])[pick*4|0]
  let tile=chalet?[0x554842,0x68585a,0x735447][detail()*3|0]:[0x904933,0x71605b,0x6f4940,0x524e4b,0x845341][r()*5|0]
  const trim=chalet?0xc1976a:0xe9e0ca,shut=chalet?0x724123:r()<.36?[0x455754,0x684431,0x716550][r()*3|0]:0
  b.box(0,H/2-.34,0,W,H+.68,D,wall,m)
  if(chalet)b.box(0,1.5,0,W+.125,3.32,D+.125,0xeee7d9,'plaster')
  b.box(0,-.34,0,W+.19,1.47,D+.19,0x908679,'stone')
  b.box(0,.39,0,W+.27,.13,D+.26,0x8c8275)
  roof(b,W,D,H,rise,wall,m,tile,chalet?1.18:.45)
  const gothic=detail()<.43
  if(!chalet&&gothic){
    for(let a of sides){
      b.box(a*(W/2-.186),H*.5,f+.051,.381,H,.21,trim,'stone')
      for(let j=0;j<H;j+=.443)b.box(a*(W/2-.14),j+.19,f+.093,j%.886<.44?.58:.427,.392,.261,0xb7a58d,'stone')
    }
    b.box(0,H-.38,0,W+.3,.143,D+.31,0xb89c7c,'stone')
  }
  if(!chalet&&detail()<.47){
    let xg=W/2+.12
    for(let a of sides)bush(b,xg,-.35,a*(D/2-.56),2.29,H*.35+1.29,detail()*pi,'crown',0xd3e5a3)
  }
  // Ivy climbs one corner of the older cottages and thins out towards its edge.
  if(!chalet&&detail()<.38){
    const k=detail()<.5?1:-1
    for(let j=0;j<34;j++){
      const v=.35+detail()*(H-.7),w=(1.12-v/H*.72)*3.1,q=detail(),z=f+.10+detail()*.08,c=[0xffffff,0xdfe8d8,0xf2f0e0][j%3]
      if(j%3)b.box(k*(W/2-.10-q*q*w),v,z,1,1,1,c,'leaves',0,0,detail()*tau,'ivy')
      else{b.frame(api.pos(s,x,h),yaw+k*pi/2);b.box(-k*(D/2-.10-q*q*w*.7),v,W/2+.10+detail()*.08,1,1,1,c,'leaves',0,0,detail()*tau,'ivy');b.frame(api.pos(s,x,h),yaw)}
    }
  }
  b.box(0,-.045,f+1.926,1.869,.171,3.456,0xb7af9a,'paver')
  const wood=[0x554032,0x3e4740,0x5c3025,0x464548][r()*4|0]
  b.box(0,1.4,f+.12,1.66,2.52,.25,0x59493a)
  b.box(0,1.4,f+.19,1.41,2.39,.2,wood,'timber')
  b.box(0,2.02,f+.3,1,.62,.045,0x83909c,'glass')
  b.box(.49,1.18,f+.36,.18,.045,.095,0xc7ab75)
  b.box(0,.02,f+.49,1.83,.5,1,0xa49d90,'stone')
  b.box(0,-.06,f+1.1,2.08,.38,.48,0xb0a497,'stone')
  if(!chalet&&r()<.62){
    b.box(0,2.87,f+.45,2.3,.16,1.15,tile,'shingle',.285)
    for(let a of sides)b.line(.79*a,2.05,f+.12,.79*a,2.73,f+.85,.08,wood)
  }
  for(let j=0;j<(H>4?2:1);j++){
    for(let i=-1;i<=1;i++){
      if(i===0&&j===0)continue
      const u=i*W*.321,y=1.77+j*2.88
      pane(b,u,y,f+.08,1.15,1.55,trim,r,shut)
      if(!chalet&&r()<.3) flowers(b,u,y-.73,f+.43,1.36,r)
    }
  }
  for(let a of sides){
    let u=a*(W/2-.04)
    b.box(u,H*.5,f+.198,.132,H-.1,.132,0x514b44)
    b.line(u,H-.16,f+.185,u,H-.16,f+.61,.133,0x514b44)
    if(chalet)for(let k=0;k<4;k++)b.box(u,3.45+k*.72,0,.4,.19,D+.61,0x78523b,'timber')
    b.frame(api.pos(s,x,h),yaw+a*pi/2)
    for(let j=0;j<(H>4?2:1);j++)for(let k of sides)pane(b,k*D*.232,1.8+j*2.87,W/2+.065,1.02,1.49,trim,r,gothic?shut:0)
    pane(b,0,H+rise*.33,W/2,.83,Math.min(1.38,rise*.52),trim,r)
    b.frame(api.pos(s,x,h),yaw)
  }
  if(chalet){
    b.box(0,3.05,f+.6,W+.5,.25,1.55,0x644026,'timber')
    b.box(0,4.12,f+1.29,W+.5,.12,.19,0x553522)
    for(let u=-W/2;u<W/2;u+=.22)b.box(u,3.6,f+1.28,.157,1.07,.1,0x7d4e32,'timber')
    for(let u=-W/2;u<=W/2+.01;u+=W/6){
      b.line(u,2.22,f+.09,u,3.09,f+1.26,.15,0x704024)
      b.box(u,4.61,f+1.25,.148,3.04,.158,0x704024)
    }
    for(let i=-1;i<=1;i++)flowers(b,i*W*.305,4,f+1.43,W*.21,r)
    for(let k=0;k<11;k++)b.box(W*(k/11-.45),H-.442,f+.509,.178,.174,1.36,0x563323,'timber',Math.atan2(rise,D/2))
    if(detail()<.49)for(let a of sides){
      const zz=W/2+.415
      b.box(a*zz,3.057,0,.972,.226,D-.478,0x643a23,'timber')
      b.box(a*(zz+.372),4.082,0,.11,.112,D-.477,0x553522)
      for(let j=-(D-.582)/2;j<=(D-.54)/2;j+=.218)b.box(a*(zz+.391),3.676,j,.113,.932,.146,0x79502e,'timber')
    }
  }else if(H>4)b.box(0,3.22,0,W+.1,.15,D+.095,0x9e775b,'brick')
  for(let a of sides) {
    if(a>0&&r()<.55)continue
    let u=a*W*.35,q=H+rise
    b.box(u,q-.58,-.34,.83,2.61,.71,0xab6950,'brick')
    b.box(u,q+.71,-.34,.96,.125,.86,0x55463c)
    for(let k of sides) b.pole(u+k*.22,q+.968,-.34,.245,.47,0x704635)
    if(r()<.52)smoke.push(b.world(u,q+1.21,-.34))
  }
  if(r()<.44){
    b.box(0,H+rise+.68,-.46,.043,2.32,.043,0x57524b)
    b.box(0,H+rise+1.69,-.46,1.72,.035,.038,0x57524b)
    for(let a=-3;a<=3;a++)b.box(a*.235,H+rise+1.69,-.46,.029,.03,.69,0x57524b)
  }
}

function church(b,s,api){
  b.frame(api.pos(s,16,0),api.yaw(s))
  let stone=0xd6c6ab,trim=0xa59376,roofc=0x485561
  b.box(0,4.7,0,10,10.6,22,stone,'stone')
  b.box(0,.35,0,10.9,1.3,22.7,0x928571,'stone')
  b.frame(api.pos(s,16,0),api.yaw(s)+pi/2)
  roof(b,22,10,10,5.4,stone,'stone',roofc)
  for(let a of sides){
    b.frame(api.pos(s,16,0),api.yaw(s)+a*pi/2)
    for(let i=-3;i<=3;i++){
      let x=i*3.47
      b.box(x,3.8,5.33,.79,8.35,.76,trim,'stone')
      b.box(x,7.99,5.33,.88,.22,.93,roofc,'plain',.32)
      b.box(x,1,5.33,1.06,2.38,1.26,trim,'stone')
      if(i<3){
        b.box(x+1.72,5.4,5.04,1.76,4.4,.17,0x423e39)
        b.box(x+1.72,5.4,5.15,1.39,4.19,.12,0x51677b,'lit')
        b.box(x+1.72,5.4,5.25,.134,4.19,.24,trim)
        for(let k of sides)b.line(x+1.72+.79*k,7.38,5.2,x+1.72,8.34,5.2,.27,trim)
        b.box(x+1.72,3.24,5.21,2.17,.23,.47,trim)
      }
    }
  }
  b.frame(api.pos(s-11.65,16,0),api.yaw(s))
  b.box(0,9.98,0,5.88,20.84,5.88,stone,'stone')
  b.box(0,2.4,3.01,2.5,4.89,.32,0x684d3c,'timber')
  b.box(0,4.84,3.01,2.47,.34,2.47,0x694835,'plain',pi/2,0,0,'pole')
  b.box(0,2.52,3.22,.079,5.13,.13,0x2d2726)
  for(let y of [1,8,14,20])b.box(0,y,0,6.42,.39,6.42,trim,'stone')
  for(let k=0;k<4;k++){
    b.frame(api.pos(s-11.65,16,0),api.yaw(s)+k*pi/2)
    for(let a of sides){
      b.box(a*.85,17.29,3.05,1.07,3.33,.24,0x282620)
      for(let j=0;j<9;j++)b.box(a*.85,15.77+j*.36,3.19,1.03,.095,.15,0x584737,'plain',.34)
      b.box(a*2.7,10,2.96,.5,20.3,.42,trim,'stone')
      b.pole(a*2.8,22.1,2.8,1.14,4.39,roofc,'plain',0,0,'spire')
    }
    b.pole(0,11,3.02,3.25,.29,0x3c3934,'plain',pi*.5)
    b.pole(0,11,3.19,2.85,.13,0xf5ebd6,'plain',pi*.5)
    for(let t=0;t<12;t++)b.box(1.235*sin(t*pi/6),11+1.235*cos(t*pi/6),3.29,.1,.23,.088,0x504537,'plain',0,0,-t*pi/6)
    b.line(0,11,3.31,.53,11.67,3.31,.085,0x24211f)
    b.line(0,11,3.31,-.85,11.85,3.31,.085,0x24211f)
  }
  b.pole(0,21.08,0,8.52,2.16,roofc,'plain',0,0,'mast')
  b.pole(0,27.56,0,5.39,12.24,roofc,'plain',0,0,'spire')
  b.box(0,34.07,0,.136,2.61,.14,0x715b37)
  b.box(0,34.55,0,1.46,.136,.14,0x715b37)
  b.frame(api.pos(s,16,0),api.yaw(s))
  b.box(0,.019,17.1,3.244,.086,4.887,0xb5ad9b,'paver')
  b.box(-4.875,.024,17.1,9.814,.083,2.938,0xb5ad9b,'paver')
  for(let j=-6;j<=6;j++){
    if(j===4)continue
    b.box(-9.45,.33,j*4,.42,1.212,4.021,0xb4a795,'stone')
    b.box(-9.45,.99,j*4,.545,.149,4.023,0xc0ad98,'stone')
    b.box(-9.45,.49,j*4+1.94,.628,1.876,.591,0xa39482,'stone')
    b.box(-9.45,1.421,j*4+1.94,.712,.196,.717,0xb7a58d,'stone')
    bush(b,-8.32,-.21,j*4,2.846,2+.53*sin(j*12.89),j)
  }
  for(let j of [-23,-14,22])bush(b,-5.7,-.15,j,6.41,12.23,j,'birch')
}
function yard(b,s,side,api,r){
  const detail=rng(Math.floor(s*112+side*56))
  const x=6.14*side
  b.frame(api.pos(s,x,0),api.yaw(s)-side*pi/2)
  for(let a of sides){
    const u=a*5.45
    b.box(u,.085,0,8.72,.59,.395,0x95846e,'stone')
    b.box(u,.391,0,8.72,.113,.43,0xc0ad94,'stone')
    for(let k=0;k<3;k++){
      let t=a*(1.12+k*4.29)
      b.box(t,.53,0,.43,1.58,.48,0xb6a48a,'stone')
      b.box(t,1.317,0,.57,.142,.55,0x9d8b72)
      b.box(t,1.43,0,.44,.11,.44,0x9d8b72)
    }
    let iron=r()<.66
    for(let h of [.59,1.05])b.box(u,h,0,8.68,.06,.065,0x302d28)
    for(let j=0;j<29;j++)b.box(a*(1.35+j*.288),.79,0,iron?.041:.159,.87,.056,iron?0x2b2c28:0x826550)
    if(detail()<.34){
      // Clipped hedge behind the wall.
      const h=1.35+detail()*.35;b.box(u,h/2-.1,-.62,8.5,h,.55,0x1c2614)
      for(let j=0;j<8;j++){const q=u-3.72+j*1.063,c=j%2?0xffffff:0xe9efe0;b.box(q,h*.46,-.31,1,h*.86,1,c,'leaves',-.03,0,0,'hedge');b.box(q,h*.46,-.93,1,h*.86,1,c,'leaves',.03,pi,0,'hedge');b.box(q,h-.13,-.62,1,.66,1,c,'leaves',-pi/2,0,0,'hedge')}
      for(const e of sides)b.box(u+e*4.25,h*.46,-.62,.62,h*.86,1,0xf4f4ea,'leaves',0,e*pi/2,0,'hedge')
    }else if(r()<.76){
      for(let j=0;j<5;j++)bush(b,u-2+j,-.28,-.89,2.1,1.84+r()*.76,r()*pi,'crown',0xc6d397)
      flowers(b,u,.469,.04,1.75,r)
    }
  }
  if(detail()<.68){
    let tx=7.68*side,ty=6+detail()*6
    bush(b,tx,-.16,-3.3,ty*(.6+.34*detail()),ty,detail()*pi,detail()<.68?'crown':'birch')
    b.pole(tx,1.83,-3.3,.321,4.157,0x665341,'timber',0,0,'mast')
  }
  if(detail()<.5)for(let k=0;k<13;k++)bush(b,1.63+detail()*6,-.21,.143,.48+detail()*.61,.618+detail()*.55,detail()*pi)
  b.box(-1.1,.94,.33,.417,.5,.18,r()<.43?0x316565:0x852f27,'steel')
  b.box(-1.1,1.185,.345,.48,.083,.29,0x514f47,'plain',.226)
  b.box(-1.1,1.079,.436,.307,.041,.045,0x241d19)
  b.box(-1.1,.891,.44,.211,.085,.032,0xf0ebcc)
}
function walks(b,start,side,api){
  for(let s=start;s<start+200;s+=4){
    let h=api.pos(s+4).y-api.pos(s).y
    b.frame(api.pos(s+2,side*4.977,0),api.yaw(s+2))
    let length=api.pos(s+4,side*4.977).distanceTo(api.pos(s,side*4.977))
    b.box(0,-.08,0,2.15,.42,length+.018,0xa6988d,'paver',h/length)
    for(let a of sides)b.box(-side*1.127,-.035+a*h/4,-a*length/4,.22,.34,length/2-.008,0xbeb9af,'concrete',h/length)
  }
}
function wires(b,start,api){
  const offset=5.81
  for(let s=start;s<start+200;s+=40){
    let h=api.ground(s,offset)
    b.frame(api.pos(s,offset,h),api.yaw(s))
    b.pole(0,4.16,0,.249,9.54,0x72583e,'plain',0,0,'mast')
    b.box(0,8.34,0,2.45,.142,.138,0x4e4130)
    b.line(-.85,8.36,0,0,7.47,0,.094,0x574935)
    b.line(.85,8.36,0,0,7.47,0,.094,0x574935)
    for(let a of [-1,0,1]){
      const hh=8.61+(!a?.51:0)
      b.pole(a,hh-.075,0,.137,.317,0x494941)
      b.identity()
      if(s<23760)for(let k=0;k<8;k++){
        let at=j=>api.pos(s+5*j,offset+a,hh+h+(api.ground(s+40,offset)-h)*j/8-.94*sin(j*pi/8))
        b.rod(at(k),at(k+1),.031,0x4a4641)
      }
      b.frame(api.pos(s,offset,h),api.yaw(s))
    }
    if(s%80===0)lamp(b,-.29,0,0,-1,6.3)
  }
}
// Who stands or walks where; src/people.js turns the list into moving figures.
function crowd(start,api,r){
  const l=[],put=(type,s,x,o={})=>l.push({type,s,x,seed:start+l.length*17.3,...o}),who=()=>r()<.52?'man':'woman'
  if(start>=19000&&start<20200||start>=22000&&start<22600){
    for(let j=0;j<7;j++)put(who(),start+6+j*26+r()*12,(j%2?1:-1)*(4.75+r()*.72),{walk:16+r()*34})
    for(let j=0;j<2;j++){const s=start+30+j*90+r()*40,x=(r()<.5?1:-1)*(5.15+r()*.3),a=r()*6;put(who(),s,x,{face:a,talk:1,hold:r()<.4?1:0});put(who(),s+.86*cos(a),x-.86*sin(a),{face:a+pi,talk:1})}
  }else if(start>=400&&start<1000||start>=4200&&start<5600){
    for(let j=0;j<2;j++){const s=start+20+j*90+r()*50,a=r()<.5?1:-1,x=a*(api.edge(s)+4.4+r()*2.5);put(who(),s,x,{y:api.ground(s,x),face:a*pi/2+(r()-.5),hold:r()<.5?2:0})}
    if(start<700){const s=start+120,x=api.edge(s)+3.6;put('man',s,x,{y:api.ground(s,x),walk:30})}
  }else if(start>=24000){
    for(let j=0;j<5;j++){const s=start+12+j*38+r()*20,a=j%2?1:-1,x=a*(a>0?10.6+r()*1.8:12+r()*8);put('worker',s,x,j%3===1?{y:0,face:r()*6,talk:1,hold:1}:{y:0,walk:12+r()*20});if(j%3===1)put('worker',s+.9,x+.35,{y:0,face:pi+r(),talk:1})}
  }else if(start===14600){put('officer',14762,7.6,{y:0,face:.2,hold:2});put('officer',14781,8.7,{y:0,face:2.4,talk:1})
  }else if(start===14800){put('man',14803.6,9.15,{y:0,face:1.9,talk:1,hold:1});put('woman',14804.6,9.35,{y:0,face:-1.0,talk:1});put('officer',14804.2,8.45,{y:0,face:-2.0,talk:1,hold:2})
  }else if(start===15400||start===15600)put('worker',start+110,13.2,{y:0,face:-pi/2,hold:1})
  return l
}
function chimneySmoke(root,points,anim){
  if(!points.length)return
  let g=new T.BufferGeometry(),a=[],k=[]
  for(let p of points)for(let j=0;j<12;j++){a.push(p.x,p.y,p.z);k.push(j/12+p.x*.537)}
  g.setAttribute('position',new T.Float32BufferAttribute(a,3))
  g.setAttribute('phase',new T.Float32BufferAttribute(k,1))
  let m=new T.ShaderMaterial({transparent:true,depthWrite:false,uniforms:{t:{value:0},night:{value:0}},vertexShader:`
    uniform float t; attribute float phase; varying float h;
    void main(){
      h=fract(phase+t*.112);
      vec3 p=position+vec3(3.35*h*h+.28*h*sin(phase*6.28+t),h*6.8,.31*h*sin(phase*56.1+t*.3));
      vec4 mv=modelViewMatrix*vec4(p,1.);
      gl_Position=projectionMatrix*mv;
      gl_PointSize=clamp(530.*(.45+3.*h)*projectionMatrix[1][1]/max(.1,-mv.z),1.,220.);
    }`,fragmentShader:`
    varying float h;uniform float night;
    void main(){
      float a=1.-smoothstep(.0,.5,length(gl_PointCoord-.5));
      gl_FragColor=vec4(vec3(.48-night*.445),a*(1.-h)*.189);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
    }`})
  let p=new T.Points(g,m);root.add(p)
  anim.push((t,night)=>{m.uniforms.t.value=t;m.uniforms.night.value=night})
}
function pastures(b,start,api,r){
  for(let a of sides){
    for(let s=start;s<start+200;s+=5){
      let x=7.8*a,y=api.ground(s,x),Y=api.ground(s+5,x)
      b.frame(api.pos(s,x,y),api.yaw(s))
      b.box(0,.427,0,.14,1.435,.134,0x775f42)
      b.identity()
      for(let h of [.462,.918])b.rod(api.pos(s,x,y+h),api.pos(s+5,x,Y+h),.081,0x806848)
    }
    if(start>=18000)bales(b,start,a,api,r)
  }
}

// Round bales stand only on stubble, in loose lines along the swaths.
function bales(b,start,a,api,r){
  for(let j=0;j<44;j++){
    const s=start+r()*200,x=a*(34+r()*150);if(cropland(s,x)<.7)continue
    const p=api.pos(s,x,api.ground(s,x)),f=Math.min(1,Math.max(0,(Math.abs(x)-75)/145)),q=api.pos(s);p.x+=(q.x+x-p.x)*f*f*(3-2*f);p.z+=(-s-p.z)*f*f*(3-2*f)
    if(fieldKind(p.x,p.z)>=.30||r()<.35)continue
    b.frame(p,1.29+(r()-.5)*.5)
    b.pole(0,.68,0,1.44,1.22,0xb9a469,'straw',pi/2)
    for(let k of sides)b.pole(0,.68,k*.613,1.18,.03,0xc7ad70,'straw',pi/2)
  }
}
function fjordBridge(b,start,api){
  b.frame(api.pos(start),api.yaw(start))
  if(start===7200||start===7600){
    for(let a of sides){
      b.rod(new V(a*7.42,-11,0),new V(a*3.13,71,0),2.52,0xc3bfb9,'concrete',4.34)
      b.rod(new V(a*7.42,-11,1.98),new V(a*3.13,71,1.98),.61,0xd3cfc6,'concrete',.74)
      b.pole(a*3.13,71.224,0,.38,.45,0xdc2a1c,'beacon')
      b.pole(a*6.86,-10.6,0,6.12,5.1,0x97928f,'concrete')
      for(let d of sides)for(let k=0;k<15;k++){
        let y=25+k*3.02, x=6.84-y*.052, z=20+k*12
        b.line(a*x,y,d*1.78,a*5.33,.26,d*z,.203,0xe3e2dd)
        b.box(a*5.32,.42,d*z,.66,.97,2.1,0xc3beb7,'concrete',-d*.29)
      }
    }
    b.box(0,59,0,8.39,4.81,3.83,0xc7c5be,'concrete')
    b.box(0,-2.16,0,16.76,3.44,6.83,0xa7a19a,'concrete')
  }
  for(let a of sides)b.box(5.36*a,-.49,-100,1.62,1.12,200,0xbbb9b6,'concrete')

}
function turbine(b,s,x,api,root,anim,r){
  const h=api.ground(s,x),yaw=api.yaw(s)+.8
  let p=api.pos(s,x,h)
  b.frame(p,yaw)
  const white=0xe6e5df,H=68+r()*23
  b.pole(0,H/2-2,0,5.14,H+5,white,'plain',0,0,'mast')
  b.pole(0,2.2,0,5.61,5,0xa8b4a0)
  b.box(0,H,-1.34,3.99,4.013,9.33,white)
  b.box(0,H,-4.64,4,4.07,1.71,0xbb3423)
  b.pole(0,H+2.32,-3.18,.49,.59,0xf45632,'beacon')
  let rotor=new Batch(root)
  rotor.root.position.copy(b.world(0,H,4.23))
  rotor.root.rotation.order='YXZ'
  rotor.root.rotation.y=yaw
  rotor.box(0,0,0,4.55,4.55,6.99,white,'plain',0,0,0,'orb')
  for(let j=0;j<3;j++){
    const a=j*tau/3
    rotor.box(-18.9*sin(a),18.9*cos(a),0,3.19,36,.91,white,'plain',0,0,a,'blade')
    rotor.box(-32.8*sin(a)+.575*cos(a),32.8*cos(a)+.575*sin(a),0,.86,2.26,.261,0xb83722,'plain',0,0,a)
  }
  const rotorObj=rotor.build(),phase=r()*tau
  anim.push(t=>{rotorObj.rotation.z=phase-t*(.65+phase*.034)})
}
function train(b,s,api,root,anim){
  b.frame(api.pos(s),api.yaw(s))
  b.box(0,7,0,900,1.38,7.6,0xbdbaae,'concrete')
  b.box(0,7.75,0,900,.3,7.89,0x74746b)
  for(let a of sides){
    b.box(0,7.884,a*3.79,895,.76,.35,0xccc6be,'concrete')
    b.box(0,9.16,a*3.79,895,.071,.071,0x415157)
    b.box(0,8.64,a*3.79,895,.05,.05,0x49565b)
    b.box(0,8.046,a*.734,900,.23,.134,0x494844)
    for(let j=0;j<10;j++){
      let x=a*(17+30*j)
      b.box(x,.01,0,2.21,12.79,5.89,0xb6b0a7,'concrete')
      b.box(x,5.764,0,4.54,.9,6.61,0x8c8984,'concrete')
      b.box(x,11.25,-2.41,.2,7.24,.224,0x636866)
      b.box(x,14.48,-1.44,.15,.143,3.78,0x656764)
      b.line(x,13.43,-2.49,x,14.53,-.71,.105,0x5c6366)
    }
    for(let j=0;j<83;j++)b.box(a*(j+.5)*3,8.733,3.79,.084,.952,.082,0x415157)
  }
  b.box(0,13.69,0,700,.078,.078,0x4e5150)
  b.box(0,14.46,0,700,.078,.078,0x4e5150)
  for(let x=-260;x<=260;x+=6)b.box(x,14.04,0,.033,.79,.033,0x3e4141)
  let t=new Batch(root)
  for(let i=0;i<6;i++){
    let x=i*21-52.5
    t.box(x,.38,0,19.5,.87,2.46,0x292a2a)
    t.box(x,2.007,0,20.56,2.943,3.04,0xdddcd6)
    t.box(x,3.53,0,20.24,.29,2.68,0xadafad)
    t.box(x,2.418,0,20.62,1.126,3.11,0x1e2b33)
    t.box(x,1.405,0,20.55,.258,3.126,0xbd332b)
    t.box(x,3.81,0,12.7,.34,1.82,0x777e81)
    for(let k=-4;k<=4;k++)t.box(x+k*2.08,2.405,0,.31,1.1,3.164,0x505c66)
    for(let d of sides){
      t.box(x+8.87*d,1.96,0,1.281,2.74,3.184,0xb8bbba)
      t.box(x+8.87*d,2.361,0,.75,1.08,3.215,0x293339)
    }
    if(i>0)t.box(x-10.49,1.89,0,.5,2.61,2.58,0x393e3b)
  }
  for(let a of sides){
    t.box(63.48*a,1.84,0,7.64,2.995,3,0xdad7cf,'plain',0,0,-a*.248,'orb')
    t.box(64.33*a,2.52,0,3.98,.86,2.91,0x2d3a40,'plain',0,0,-a*.33)
    t.line(45*a,3.72,0,47*a,4.69,0,.13,0x313331)
    t.line(47*a,4.69,0,45*a,5.55,0,.13,0x313331)
    t.box(45*a,5.55,0,.18,.11,2,0x353934)
  }
  let car=t.build()
  car.rotation.y=api.yaw(s)
  anim.push(time=>car.position.copy(api.pos(s,(time*35+250)%674-337,8.1)))
}
function interchange(b,s,api){
  b.frame(api.pos(s),api.yaw(s))
  // Continuous loop ramp and a shallow diagonal overpass.
  const path=t=>{let a=t*pi*1.67-.64;return new V(102-71*cos(a),.28+t*9.31,71*sin(a)-22)}
  for(let i=0;i<60;i++){
    const a=path(i/60),z=path((i+1)/60)
    let w=a.distanceTo(z),u=a.lerp(z,.5),ang=(i+.5)/60*pi*1.67-.64
    b.box(u.x,u.y,u.z,8.074,1.35,w+.428,0xb9b5b0,'concrete',-.026,ang)
    for(let k of sides)b.box(u.x+k*3.87*cos(ang),u.y+.998,u.z-k*3.87*sin(ang),.338,.82,w+.529,0xbdb9b2,'concrete',-.026,ang)
    if(i%4===0){
      b.box(u.x,u.y-6.57,u.z,2.82,12.82,1.94,0xaaa69c,'concrete',0,ang)
      b.box(u.x,u.y-1.11,u.z,6.26,1.05,2.57,0xaaa698,'concrete',0,ang)
      lamp(b,u.x+3.46*cos(ang),u.y+.7,u.z-3.46*sin(ang),-1,8.53)
    }
  }
  b.frame(api.pos(s),api.yaw(s)+.27)
  b.box(0,8.01,0,444,1.66,16.344,0xb9b5ab,'concrete')
  b.box(0,8.93,0,444,.254,16.54,0x454441)
  for(let a of sides){
    b.box(0,9.37,a*8.15,444,.841,.323,0xaba9a4,'concrete')
    b.box(0,10.05,a*8.15,444,.128,.115,0x6a6d6b)
    for(let i=0;i<7;i++){
      const x=a*(18+27*i)
      b.box(x,1.36,0,2.88,11.7,7.9,0xb2aca5,'concrete')
      b.box(x,6.46,0,4.55,1.38,14.6,0xaba69e,'concrete')
      lamp(b,x,9,7.57,-1,8.47)
    }
    for(let i=-54;i<=54;i++)b.box(i*3.5,9.865,a*8.15,.106,.64,.117,0x686f6f)
  }
}

const containerColors=[0x944033,0x446876,0x325574,0x535f68,0x286663,0xa34b35,0x8c4a36,0x25566e,0xb47d39,0x5f7877,0xb2b4a9]
function cargo(b,x,y,z,c,L=12.18,detail=1){
  const half=L/2,d=1.227
  b.box(x,y+1.273,z,L,2.526,d*2,c,'siding')
  if(!detail)return
  for(let a of sides){
    b.box(x,y+.074,z+a*d,L,.148,.108,c)
    b.box(x,y+2.493,z+a*d,L,.148,.108,c)
    if(detail>1 || a===1) {
      b.box(x+half-1.11,y+2.03,z+a*(d+.048),1.81,.53,.058,0xf1edcd,'serial')
      b.box(x-half+.46,y+1.735,z+a*(d+.051),.255,.25,.058,0xeab153,'plain',0,0,.785)
    }
    for(let k of sides)b.box(x+half*a,y+1.298,z+k*d,.135,2.594,.136,c)
    if(detail>1){
      b.box(x+(half+.056)*a,y+1.277,z,.07,2.42,.071,0x2d3030)
      for(let k of [-.9,-.252,.252,.9]){
        b.box(x+(half+.1)*a,y+1.267,z+k,.074,2.29,.069,0x9a9c92)
        b.box(x+(half+.15)*a,y+.58,z+k,.059,.082,.296,0xbac0b9)
      }
    }
  }
}
function warehouse(b,s,x,api,r){
  const w=48+r()*24,d=31+r()*12,h=9+r()*3,f=d*.5
  const wall=r()<.5?0xadb4b5:0xb5b6b5,tint=r()<.5?0x455b67:0x496580
  b.frame(api.pos(s,x,0),api.yaw(s)+pi/2)
  b.box(0,h/2-.133,0,w,h+.263,d,wall,'siding')
  b.box(0,2.893,0,w+.3,6.061,d+.286,0x9d9b8e,'concrete')
  b.box(0,5.829,0,w+.394,1.66,d+.392,tint,'siding')
  b.box(0,.468,0,w+.479,1.024,d+.439,0x74716a,'concrete')
  roof(b,w,d,h,4.27,wall,'siding',0x828d97,.76,'steel')
  for(let a of sides){
    for(let k=0;k<8;k++)b.box(a*(w/2+.21),7.92,(k-3.5)*d*.113,.15,1.32,d*.093,0x6a8292,r()<.25?'lit':'glass')
    for(let k of sides)b.pole(a*(w/2+.33),h/2-.09,(d/2+.26)*k,.201,h+.29,0x767a7c)
  }
  let doors=Math.floor(w/9)
  for(let i=0;i<doors;i++){
    const u=(i-(doors-1)*.5)*8.56
    b.box(u,2.421,f+.26,5.226,4.842,.364,0x31373a)
    b.box(u,2.371,f+.36,4.937,4.742,.272,0x979e9f,'steel')
    for(let j=0;j<12;j++)b.box(u,j*.386+.285,f+.51,4.94,.054,.041,0x596066)
    for(let j=-1;j<2;j++)b.box(u+j*1.41,1.693,f+.565,1.152,.49,.088,0x314346)
    b.box(u,4.99,f+.898,5.88,.18,2.004,0x434b51,'plain',.104)
    b.box(u,4.792,f+.82,1.73,.085,.15,0xfef5de,'lamp')
    for(let a of sides){
      b.pole(u+2.849*a,.581,f+1.273,.265,1.312,0xe1ae3b)
      b.pole(u+2.849*a,.912,f+1.273,.271,.194,0x292d30)
      b.line(u+a*2.7,4.91,f+1.69,u+a*2.7,4.013,f+.29,.084,0x494e4e)
      b.box(u+3.26*a,2.553,f+.316,.19,5.124,.197,0xbbbbb8)
    }
    for(let j=-1;j<2;j++)b.box(u+j*2.385,h-1.26,f+.1,2.041,1.2,.19,0x7d8d94,r()<.3?'lit':'glass')
  }
  // Lorries backed up to the docks, as long as the apron allows; src/traffic.js draws them.
  const q=rng(Math.round(s)*7+3),room=-8.4-(x+f+1.5)
  for(let i=0;i<doors;i++)if(q()<.60){const kind=room>17.3?'artic':room>10.4?'rigid':room>6.6?'van':'';if(kind)b.parked.push({s:s+(i-(doors-1)*.5)*8.56,x:x+f+1.5,kind,pick:q()})}
}
function crane(b,s,api,root,anim,r){
  b.frame(api.pos(s,0),api.yaw(s))
  let blue=[0x416376,0x536d78,0x3c617b][r()*3|0],yellow=0xe0a941
  for(let k of sides){
    const z=k*7.96
    for(let i of sides){
      const x=27.47+i*12.69
      b.box(x,1.69,z,3.09,1.885,9.25,blue,'steel')
      for(let j=-1.5;j<=1.5;j++){
        b.pole(x,.894,z+j*2.062,1.685,3.275,0x343737,'plain',0,pi/2)
        b.pole(x,.894,z+j*2.062,1.016,3.349,0x836937,'plain',0,pi/2)
        b.pole(x,.894,z+j*2.062,.528,3.384,0x514b42,'plain',0,pi/2)
      }
      b.line(x,2.28,z,x-i*4.85,29.03,z,2.197,blue,'steel',2.24)
      b.line(x,2.16,z,x-i*16.8,29.35,z,.622,blue,'steel')
      b.box(x,2.927,z,4.326,.322,8.52,yellow,'steel')
      // Steel service ladder and upper platforms.
      for(let q of sides)b.line(x-.04+q*.5,2.93,z+1.4,x-i*4.85+q*.5,29.73,z+1.4,.103,yellow)
      for(let j=0;j<42;j++)b.box(x-i*4.85*j/42,2.99+j*.632,z+1.4,1.025,.074,.084,yellow)
    }
    b.box(44.6,29.45,z,80.26,2.136,1.58,blue,'steel')
    b.box(44.6,30.612,z+k*.57,80.61,.14,1.735,0x6a706d)
    b.box(44.6,31.72,z+k*1.35,80.74,.092,.102,yellow)
    for(let j=0;j<33;j++)b.box(4.5+j*2.481,31.17,z+k*1.35,.105,1.13,.098,yellow)
    b.line(36.44,30.26,z,36.44,50.34,z,1.474,blue,'steel')
    b.line(20.37,30.26,z,36.44,49.12,z,1.021,blue,'steel')
    b.box(36.42,50.65,z,3.88,1.561,2.154,blue)
    b.pole(36.42,51.58,z,.463,.38,0xe6391b,'beacon')
    for(let x of [4.91,54,67,82])b.line(36.46,50.66,z,x,30.61,z,.134,0x393e42)
  }
  for(let x of [5.26,18.48,35.42,83.146])b.box(x,29.48,0,1.54,1.76,16.148,blue,'steel')
  b.box(36.454,49.11,0,1.35,1.21,17.42,blue,'steel')
  b.box(18.47,33.119,0,9.75,4.99,13.235,0xb9bcb7,'siding')
  b.box(18.47,35.645,0,10.01,.26,13.56,blue,'steel')
  b.box(36.12,26.61,8.85,4.09,4.213,3.3,0xe5e4d7)
  b.box(36.12,26.82,8.85,4.15,2.496,3.42,0x354753)
  let hoist=new Batch(root),spreader=new Batch(root)
  hoist.box(0,0,0,4.99,1.97,16.49,yellow,'steel')
  for(let a of sides)for(let k of sides)hoist.box(1.121*a,-.495,5.377*k,.079,1,.079,0x242a2d)
  // Suspend the load on four reeving lines, with carriage height independent of cable length.
  const cables=hoist.build(true);cables.userData.moving=true
  cables.rotation.y=api.yaw(s)
  spreader.box(0,2.915,0,12.41,.626,2.559,yellow,'steel')
  cargo(spreader,0,0,0,containerColors[r()*containerColors.length|0],12.18,2)
  const load=spreader.build(true);load.userData.moving=true
  load.rotation.y=api.yaw(s)+pi/2
  const phase=r()*tau
  anim.push(t=>{
    let x=43+18.63*sin(.137*t+phase),h=10.4+10.82*cos(.137*t+phase)**2
    cables.position.copy(api.pos(s,x,29.59))
    const cableMesh=cables.children.find(ch=>ch.count===4);if(cableMesh.instanceMatrix.usage!==T.DynamicDrawUsage)cableMesh.instanceMatrix=cableMesh.instanceMatrix.clone().setUsage(T.DynamicDrawUsage)
    for(let i=0;i<4;i++){
      cableMesh.getMatrixAt(i,mx)
      mx.elements[5]=26.88-h
      mx.elements[13]=-.5*(26.88-h)
      cableMesh.setMatrixAt(i,mx)
    }
    cableMesh.instanceMatrix.needsUpdate=true
    cableMesh.frustumCulled=false
    load.position.copy(api.pos(s,x,h))
  })
}
function freighter(s,api,root,anim,r){
  let b=new Batch(root),blue=0x20323d
  b.box(0,4.22,0,120,7.351,19.732,blue,'steel')
  b.box(0,.15,0,119.78,2.66,19.35,0x763926,'steel')
  for(let a of sides){
    const u=a*60
    b.box(u+a*6,4.2,0,8.21,12,19.74,blue,'steel',0,0,-a*pi/2,'gable')
    b.box(u+a*6,.15,0,2.25,12,19.31,0x73352a,'steel',0,0,-a*pi/2,'gable')
    for(let j=-8;j<=8;j++)b.box(j*6.96,6.488,a*9.917,.663,.593,.069,0x10191f)
    b.box(0,7.985,9.67*a,120,.094,.123,0xbfc4c1)
  }
  b.box(-47.5,14.6,0,12.992,14.28,17.239,0xd3cfc5)
  b.box(-47.5,21.32,0,13.551,3.238,20.7,0xe1dfd5)
  b.box(-47.5,21.77,0,13.786,1.286,20.838,0x2a3943)
  for(let j=-3;j<=3;j++)for(let a of sides)for(let k=0;k<4;k++)b.box(-47.5+j*1.558,10.322+2.786*k,8.659*a,.767,.857,.098,0x2e4149)
  b.box(-56.53,17.68,0,4.4,19.51,7.23,0x323234)
  b.box(-56.53,23.12,0,4.625,4.1,7.476,0xb64527)
  b.pole(-47.6,26.15,0,.442,10.17,0xd4d4cc)
  b.box(-47.6,28.75,0,.219,.292,6.47,0xd5d3c9)
  b.pole(-47.6,31.44,0,.488,.39,0xff4821,'beacon')
  for(let j=0;j<8;j++){
    let n=2+(r()*3|0)
    for(let i=0;i<n;i++)for(let k=-3;k<=3;k++)cargo(b,-34.06+j*12.54,7.991+i*2.662,k*2.683,containerColors[r()*11|0],12.15,0)
  }
  const boat=b.build(),phase=r()*tau
  anim.push(t=>{
    let p=s+146*sin(t*.022+phase*.14)
    boat.position.copy(api.pos(p,133,-3.69+.22*sin(t*.71)))
    boat.rotation.order='YXZ'
    boat.rotation.y=api.yaw(p)+pi/2
    boat.rotation.x=.014*sin(t*.5+phase)
  })
}

function port(b,start,api,root,anim,r){
  if(!mats.serial){
    const c=document.createElement('canvas'),ctx=c.getContext('2d')
    c.width=512;c.height=144
    ctx.fillStyle='#ded9cc';ctx.fillRect(0,0,512,144)
    ctx.fillStyle='#334857';ctx.font='bold 78px Arial';ctx.fillText('NORDLINK',20,85)
    ctx.font='bold 36px monospace';ctx.fillText('NLKU 731 042   45G1',21,129)
    const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace
    mats.serial=new T.MeshStandardMaterial({map,roughness:.65})
  }
  for(let j=0;j<2;j++){
    const s=start+50+j*100
    let gantry=(start/200+j)%3===0 || s===25050 || s===25250
    if(gantry)crane(b,s,api,root,anim,r)
    let wh=r()<.67||s===25050||s===25150
    if(wh)warehouse(b,s,-37-r()*11,api,r)
    b.frame(api.pos(s),api.yaw(s))
    for(let a of sides){
      for(let k=0;k<6;k++){
        if(a>0&&gantry&&(k===2||k===3))continue
        if(a<0&&wh&&k>0&&k<5)continue
        if(r()<.132)continue
        let z=(k-2.5)*15+2*r(),rows=1+(r()*3|0)
        for(let l=0;l<rows;l++){
          let x=(a>0?13.35:12.48)+l*2.83
          if(a>0&&x>14.09)x+=4
          let n=1+(r()*4|0)
          b.frame(api.pos(s-z,a*x),api.yaw(s-z)-a*pi/2)
          for(let h=0;h<n;h++)cargo(b,0,h*2.622,0,containerColors[r()*11|0],12.09,l===0?2:1)
        }
      }
    }
    b.frame(api.pos(s),api.yaw(s))
    b.box(44.932,-2.564,0,1.121,5.25,100.45,0x95948c,'concrete')
    for(let k=0;k<8;k++){
      let z=k*12.5-44.11
      b.box(45.644,-1.525,z,.63,2.4,.986,0x2d3031)
      b.pole(43.932,.431,z,.69,.897,0xd39825)
      b.pole(43.932,.894,z,.994,.214,0xcca238)
    }
    for(let x of [14.78,40.16]){
      b.box(x,.056,0,.309,.139,100.056,0x52514e,'steel')
      b.box(x,.132,0,.107,.079,100.07,0x868379)
    }
    for(let a of sides){
      lamp(b,a*8.01,0,-36.74,-a,12.41)
      for(let k=0;k<7;k++){
        const z=8*k-24
        b.box(a*7.61,-.028,z,2.741,.058,.149,0xb4aa88,'steel')
        b.box(a*9.044,-.026,z,.139,.058,3.204,0xc6b579,'steel')
      }
      for(let k=0;k<10;k++){
        if(k===2||k===3)continue
        const z=5*k-23.4,x=a*6.124
        b.box(x,.065,z,.476,.207,4.963,k%2?0xa9a59b:0xc8962f,'concrete')
        b.pole(x,.816,z,.15,1.612,0xe6a13d)
        b.pole(x,1.316,z,.159,.246,0x333333)
        b.box(x,1.132,z,.071,.074,5.03,0xb6b8b2)
      }
    }
  }
  if(start%1000===0)freighter(start+133,api,root,anim,r)
}
function backlots(b,start,a,api){
  const r=rng(start*5+a*15823)
  for(let k=0;k<14;k++){
    let s=start+4+r()*193,x=a*(23+r()*9),y=api.ground(s,x)
    b.frame(api.pos(s,x,y),api.yaw(s))
    let h=7+r()*8
    bush(b,0,-.24,0,h*(.65+r()*.33),h,r()*tau,r()<.75?'crown':'birch')
  }
  for(let k=0;k<4;k++){
    let s=start+15+50*k+r()*9,x=a*(26+r()*3.5),y=api.ground(s,x)
    b.frame(api.pos(s,x,y),api.yaw(s)+r()*.32)
    const w=4.88+r()*3.26,d=6.131+r()*3.73,h=3.12+r()*.731
    b.box(0,h*.5-.25,0,w,h+.5,d,0x8c6c56,'timber')
    roof(b,w,d,h,1.86,0x84634f,'timber',0x604e40)
    b.box(0,1.38,d*.5+.068,3.75,2.765,.19,0x5b483a,'timber')
  }
}
function gardenGap(b,s,a,api){
  const r=rng(s*56+a)
  b.frame(api.pos(s,6.32*a),api.yaw(s)-a*pi/2)
  for(let k=-4;k<=4;k++){
    bush(b,k*2.05,-.27,-1.47,3.677,2.22+r()*1.151,r()*tau)
    b.box(k*2.05,.408,0,2.077,1.214,.38,0x9f907c,'stone')
    b.box(k*2.05,1.034,0,2.084,.111,.464,0xb0a08a)
  }
  for(let j=0;j<3;j++)bush(b,r()*11-5,-.35,-4-r()*6,5.1+r()*4,7.56+r()*5,r()*tau,r()<.5?'birch':'crown')
}
export function* makeLand(start,api){
  setup()
  const root=new T.Group(),b=new Batch(root),anim=[],smoke=[],r=rng(start)
  root.name='Nordspur / '+start
  if(start>=400&&start<1000||start>=4200&&start<5600){
    pastures(b,start,api,r)
    for(let s=start+20;s<start+200;s+=42)for(let a of sides){
      if(s>900&&s<4200||s>5500||r()<.32&&s!==546)continue
      yield;house(b,s+r()*15-4,a,api,r,smoke,true)
      const trees=rng(s*882+a*193)
      for(let j=0;j<4;j++){
        const d=9.9+trees()*12,at=s+21+trees()*6,ht=6+trees()*10
        b.frame(api.pos(at,d*a,api.ground(at,d*a)),api.yaw(at))
        bush(b,0,-.7,0,ht*.72,ht,trees()*tau,trees()<.74?'pine':'birch')
      }
    }
  } else if(start>=7000&&start<7800){
    fjordBridge(b,start,api)
  } else if(start>=12200&&start<17800){
    for(let a of sides){
      let s=start+38+r()*92
      if((start<13200||start>13400)&&(start<16000||start>16200)&&(r()<.54||start===13000))turbine(b,s,a*(128+r()*155),api,root,anim,r)
    }
    for(let a of sides)if(start<16000||start>16400)bales(b,start,a,api,r)
    if(start===13400)train(b,start,api,root,anim)
    if(start===16200)interchange(b,start,api)
    if(start===15000)train(b,start,api,root,anim)
  } else if(start>=18200&&start<23800){
    const town=start>=19000&&start<20200||start>=22000&&start<22600
    wires(b,start,api)
    if(town){
      for(let a of sides){
        walks(b,start,a,api)
        backlots(b,start,a,api)
        for(let s=start+10;s<start+200;s+=20){
          const inChurch=a>0&&(Math.abs(s-19250)<=20||Math.abs(s-22330)<=20)
          if(inChurch){
            if(s===19250||s===22330){yield;church(b,s,api)}
          }else if(r()<.81||s>=19100&&s<=19190){
            yield;house(b,s+1.6*Math.cos(s*9.237+a),a,api,r,smoke)
            yard(b,s,a,api,r)
          }else gardenGap(b,s,a,api)
        }
      }
    }else pastures(b,start,api,r)
  } else if(start===24000||start===29800){
    // Fenced marshalling yard at each end of the waterfront.
    warehouse(b,start+98,-48,api,r)
    for(let d of sides){
      for(let j=0;j<25;j++){
        let s=start+4+j*8
        b.frame(api.pos(s,d*11.3),api.yaw(s))
        b.box(0,.35,0,.49,.79,7.99,0x93928d,'concrete')
        b.box(0,1.35,3.98,.11,2.7,.11,0x525e5f)
        for(let l=0;l<=7;l++)b.box(0,.79+.254*l,0,.042,.024,8.05,0x737973)
        if(j%2===0)b.box(0,1.59,3.98,.18,.72,.126,0xebbf55,'lamp')
      }
      for(let j=0;j<11;j++){
        if(r()<.3)continue
        b.frame(api.pos(start+22+j*15,d*(14+r()*3)),api.yaw(start)+pi*.5)
        for(let n=0;n<1+(j%3);n++)cargo(b,0,2.6*n,0,containerColors[r()*11|0],12.12,1)
      }
    }
  } else if(start>=24200&&start<29800) port(b,start,api,root,anim,r)
  yield;chimneySmoke(root,smoke,anim)
  yield* b.steps()
  return {root,still:b.root,trees:b.trees,parked:b.parked,people:crowd(start,api,rng(start+7)),update(state,dt){
    const night=state.night||0,t=state.time||0
    mats.lit.emissive.setHex(0xffbf75).multiplyScalar(night*1.52)
    mats.lamp.emissive.setHex(0xffe6bd).multiplyScalar(night*4.74)
    for(let fn of anim)fn(t,night)
  },dispose(){
    root.removeFromParent()
    root.traverse(o=>{
      if(o.isInstancedMesh){giveBack(o);o.dispose()}
      if(o.isPoints){o.geometry.dispose();o.material.dispose()}
    })
  }}
}
