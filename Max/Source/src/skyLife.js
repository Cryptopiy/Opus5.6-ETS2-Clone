import * as T from 'three'
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js'
import {rand,noise,sm,pos,region} from './path.js'

const {sin,cos,abs,PI}=Math
function flyover(root){
  const jet=new T.Group(),parts=[]
  root.add(jet)
  function add(g,color){
    const c=new T.Color(color),n=g.attributes.position.count,values=new Float32Array(n*3)
    for(let i=0;i<n;i++)c.toArray(values,3*i)
    g.setAttribute('color',new T.BufferAttribute(values,3))
    parts.push(g)
  }
  function hull(x,y,z,length,w,h,color){
    const g=new T.SphereGeometry(1,14,9).scale(length,w,h).translate(x,y,z).toNonIndexed()
    g.deleteAttribute('uv');add(g,color)
  }
  function foil(a,b,c,d,color){
    const g=new T.BufferGeometry()
    g.setAttribute('position',new T.Float32BufferAttribute([...a,...b,...c,...a,...c,...d],3))
    g.computeVertexNormals();add(g,color)
  }
  hull(0,0,0,6.6,.64,.65,0xe6e5df)
  hull(5,.19,0,.61,.36,.41,0x243849)
  foil([-6.08,0,0],[-6.74,2.4,0],[-6.08,2.4,0],[-3.4,0,0],0x773f32)
  for(const d of [-1,1]){
    foil([1.98,-.19,0],[-2.8,.24,d*6.7],[-3.36,.24,d*6.7],[-1.3,-.19,0],0xcdd4df)
    foil([-3.8,0,0],[-5.65,.18,d*2.7],[-6.18,.18,d*2.7],[-5.57,0,0],0x8c979e)
    hull(.21,-.51,2.16*d,.84,.334,.32,0xcacdd0)
    hull(.79,-.51,2.16*d,.26,.312,.31,0x3e454d)
  }
  const bodyMat=new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide,roughness:.5,transparent:true})
  bodyMat.forceSinglePass=true
  const body=new T.Mesh(mergeGeometries(parts),bodyMat)
  jet.add(body)
  for(const g of parts)g.dispose()
  const v=[],colors=[],ix=[]
  for(const side of [-1,1])for(let i=0;i<=100;i++){
    const u=i*.01,x=-4-u*420,y=-.51+.65*u*sin(u*15)+.43*u*sin(u*49)
    for(let j=0;j<=4;j++){
      const lane=j*.5-1
      v.push(x,y+lane*(.57+u*2.1),side*(2.15+.51*u))
      colors.push(1,1,1,(1-abs(lane)**1.55)*(1-u)*sm(0,.067,u)*(.87+.09*sin(2.42*i)))
      if(i&&j){
        const n=v.length/3-1
        ix.push(n-6,n-5,n-1,n-1,n-5,n)
      }
    }
  }
  const g=new T.BufferGeometry()
  g.setAttribute('position',new T.Float32BufferAttribute(v,3));g.setAttribute('color',new T.Float32BufferAttribute(colors,4));g.setIndex(ix)
  const trail=new T.MeshBasicMaterial({transparent:true,side:T.DoubleSide,vertexColors:true,depthWrite:false,toneMapped:false})
  trail.forceSinglePass=true
  jet.add(new T.Mesh(g,trail))
  // An airliner of real size fifteen hundred metres up: a small one nearby drew its trail across the mountains.
  const F=6;jet.scale.setScalar(F)
  return function(s,t,night,warm,clear){
    const lane=Math.round((s-13340)/1500),d=lane%2?-1:1
    const x=(t*41+(lane+20)%20*609+1360)%2800
    const local=(x<0?x+2800:x)-1400
    const z=13340+lane*1500
    const yaw=.219+.134*cos(lane*13)
    jet.position.set(d*local*cos(yaw)*F,1500+local*.29,-s+(s-z-local*sin(yaw))*F)
    jet.rotation.set(0,d===1?yaw:PI-yaw,.048,'YXZ')
    const visible=sm(1250,850,abs(local))*sm(739,546,abs(s-z))*sm(.6,.16,night)*clear
    jet.visible=visible>.002
    bodyMat.opacity=visible
    trail.opacity=.85*visible
    trail.color.set(warm?0xffe6c6:0xf5fbff)
  }
}
function birds(root){
  const capacity=8*12*20*3
  const g=new T.BufferGeometry(),pts=new T.BufferAttribute(new Float32Array(capacity*3),3)
  const colors=new T.BufferAttribute(new Float32Array(capacity*3),3)
  // Dynamic buffers with short updates: a static one would make the processor wait for the graphics card.
  pts.setUsage(T.DynamicDrawUsage);colors.setUsage(T.DynamicDrawUsage)
  g.setAttribute('position',pts);g.setAttribute('color',colors)
  const m=new T.MeshBasicMaterial({side:T.DoubleSide,vertexColors:true})
  const flock=new T.Mesh(g,m);flock.frustumCulled=false;root.add(flock)
  let n,x,y,z,yaw,roll,cs,sn,cr,sr,size
  function vertex(a,b,c,k){
    const h=(b*cr+c*sr)*size,w=(c*cr-b*sr)*size
    pts.setXYZ(n,x+a*cs*size+w*sn,y+h,z-a*sn*size+w*cs)
    colors.setXYZ(n++,k,k,k*.98)
  }
  return function(s,t,night){
    n=0
    const sector=Math.floor(s/240)
    for(let j=sector-2;j<=sector+3;j++){
      const rng=rand((j+125)%125*925267+82)
      const along=j*240+110+rng()*75
      const water=[1,4].includes(region(along))
      const phase=t*.17+j*1.72
      const center=pos(along)
      const base=water?26:5
      const c=water?.65:.029,alt=water?12:18
      const count=water?8:5+Math.floor(rng()*6)
      const fade=sm(502,362,abs(s-along))
      if(!fade)continue
      for(let i=0;i<count;i++){
        const a=phase+cos(j+i)*.15
        x=center.x+base+35*sin(a)+rng()*8-4
        z=-along+24*cos(a)+rng()*9-4
        y=center.y+alt+rng()*6+sin(t*.69+i)*1.6
        yaw=a;roll=.21+.13*cos(a*3+i)
        cs=cos(yaw);sn=sin(yaw);cr=cos(roll);sr=sin(roll)
        size=fade*(water?.96:.81)*(.85+rng()*.26)
        const flap=.16+.55*sin(i*3.1+t*(water?9:14))*(.16+.84*sm(-.7,.73,cos(t*1.47+j+i)))
        for(const d of [-1,1]){
          vertex(.39,0,0,c);vertex(.02,.069,.056*d,c);vertex(-.41,-.003,.097*d,c*.64)
          vertex(.39,0,0,c);vertex(.02,-.082,.054*d,c*.71);vertex(-.41,-.003,.097*d,c*.66)
          const b=.36*flap,e=.73*flap-.123,w=.77-.18*flap*flap
          vertex(.139,0,0,c);vertex(.142,b,.34*d,c);vertex(-.025,b,.36*d,c*.39)
          vertex(.139,0,0,c);vertex(-.025,b,.36*d,c*.39);vertex(-.16,0,0,c*.63)
          vertex(.142,b,.34*d,c);vertex(-.025,b,.36*d,c*.43);vertex(-.195,e,w*d,.019)
          vertex(-.025,b,.36*d,c*.4);vertex(-.18,e+.05,(w-.1)*d,.021);vertex(-.195,e,w*d,.019)
        }
      }
    }
    m.color.setScalar(1-.94*night)
    g.setDrawRange(0,n);flock.visible=n>0;for(const a of [pts,colors]){a.clearUpdateRanges();a.addUpdateRange(0,n*3);a.needsUpdate=n>0}
  }
}
export function createSkyLife(){
  const root=new T.Group(),steps=[flyover(root),birds(root)]
  return {root,update(state,dt){
    for(const fn of steps)fn(state.s,state.time,state.night||0,state.day===1||state.day===3,+(state.weather<2||state.weather===7))
  }}
}
