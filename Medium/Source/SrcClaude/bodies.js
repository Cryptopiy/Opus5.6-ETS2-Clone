// Кисти и люди: подготовленные сетки, раскраска по классам, скелет и походка
import {T,V,A,mat,tex,sin,cos,max,min,abs,pi,mix,clamp} from './core.js'
const bin=await(await fetch(A+'bodies.bin')).arrayBuffer(),J=await(await fetch(A+'bodies.json')).json()
const geo=(n,pal)=>{let e=J[n],g=new T.BufferGeometry(),f=(k,s)=>new T.BufferAttribute(new Float32Array(bin,...e[k]),s);g.setAttribute('position',f('pos',3));g.setAttribute('normal',f('nor',3));g.setIndex(new T.BufferAttribute(new Uint32Array(bin,...e.ix),1))
 let c=new Float32Array(bin,...e.col),m=c.length/4,C=new Float32Array(m*3),U=new Float32Array(m*2),p=g.attributes.position;for(let i=0;i<m;i++){let q=pal?pal[c[i*4+3]]:[1,1,1];for(let k=0;k<3;k++)C[i*3+k]=c[i*4+k]*q[k];U[i*2]=(p.getX(i)+p.getZ(i))*(pal?3:26);U[i*2+1]=p.getY(i)*(pal?3:26)}
 g.setAttribute('color',new T.BufferAttribute(C,3));g.setAttribute('uv',new T.BufferAttribute(U,2));if(e.si){g.setAttribute('skinIndex',new T.BufferAttribute(new Uint16Array(bin,...e.si),4));g.setAttribute('skinWeight',f('sw',4))}return g}
const skinN=tex('fabric_leather_02_nor.webp',1,1,false)
export const skinMat=new T.MeshPhysicalMaterial({vertexColors:true,roughness:.52,normalMap:skinN,normalScale:new T.Vector2(.16,.16),sheen:.35,sheenRoughness:.5,sheenColor:new T.Color(.5,.22,.14)})
let hg;export const handGeo=()=>hg??=geo('hand')
const cloth=new T.MeshStandardMaterial({vertexColors:true,roughness:.88,normalMap:skinN,normalScale:new T.Vector2(.35,.35)})
const skins=[[.58,.36,.26],[.66,.43,.32],[.40,.235,.155]],coats=[[.055,.07,.10],[.16,.045,.035],[.10,.11,.055],[.23,.18,.11],[.03,.03,.035],[.12,.15,.18]],trs=[[.030,.036,.055],[.05,.045,.04],[.022,.022,.025]],hairs=[[.03,.018,.010],[.10,.055,.025],[.012,.010,.010],[.22,.20,.18]]
const pg=new Map(),kinds=['man','coat','woman']
export function human(seed,worker=false){let r=i=>{let x=Math.sin(seed*12.9+i*78.2)*43758.5;return x-Math.floor(x)},name=worker?'worker':kinds[Math.floor(r(0)*3)],v=worker?Math.floor(r(1)*2):Math.floor(r(1)*4),key=name+v
 if(!pg.has(key)){let s=skins[(v+1)%3],c=worker?[.62,.60,.03]:coats[(v*2+kinds.indexOf(name))%6];pg.set(key,geo(name,[trs[v%3],[.02,.018,.016],c,s,worker?(v?[.75,.72,.68]:[.70,.45,.03]):hairs[v],s]))}
 let e=J[name],bones=e.bones.map(b=>{let o=new T.Bone();o.name=b.n;return o});e.bones.forEach((b,i)=>{let a=V(...b.a);if(b.p>=0){a.sub(V(...e.bones[b.p].a));bones[b.p].add(bones[i])}bones[i].position.copy(a)})
 let m=new T.SkinnedMesh(pg.get(key),cloth);m.add(bones[0]);m.updateMatrixWorld(true);m.bind(new T.Skeleton(bones));m.castShadow=m.receiveShadow=true;m.boundingSphere=new T.Sphere(V(0,.95,0),1.4);let B={};for(let b of bones)B[b.name]=b;m.userData.B=B
 return {m,B,base:e.bones[0].a[1],walk(w,k=1){ // w — фаза шага
  for(let [s,o] of [[1,0],[-1,pi]]){let a=w+o,c=sin(a);B['leg'+s].rotation.x=k*(c*.44+.04);B['shin'+s].rotation.x=-k*max(0,.12+sin(a-1.15)*.62);B['foot'+s].rotation.x=k*(c<0?-.10+max(0,sin(a-2.4))*.45:-.12*c);B['arm'+s].rotation.set(-k*c*.36,0,s*-.03);B['fore'+s].rotation.x=k*(.20+max(0,-c)*.30)}
  B.hips.position.y=e.bones[0].a[1]-.012*k+abs(cos(w))*.022*k;B.hips.rotation.set(0,k*sin(w)*.07,k*cos(w)*.022);B.chest.rotation.set(-.035*k,-k*sin(w)*.13,-k*cos(w)*.02);B.head.rotation.set(.03,k*sin(w)*.06,0)},
  stand(t){let a=sin(t*.7+seed),b=sin(t*.31+seed*2);B.chest.rotation.set(.02,a*.06,b*.02);B.head.rotation.set(.05*b,a*.35,0);B.hips.rotation.z=b*.025;for(let s of [1,-1]){B['arm'+s].rotation.set(.06,0,s*.02);B['fore'+s].rotation.x=.18}},
  sit(){B.hips.rotation.x=.10;for(let s of [1,-1]){B['leg'+s].rotation.x=1.42;B['shin'+s].rotation.x=-1.15;B['arm'+s].rotation.set(.75,0,s*-.05);B['fore'+s].rotation.set(.85,0,s*-.18)}}}}
// неподвижный водитель для салона, видимого снаружи
const sg=new Map();export function sitter(seed){let k=((seed%6)+6)%6;if(!sg.has(k)){let h=human(k*7+1);h.sit();h.m.updateMatrixWorld(true);h.m.skeleton.update();let g=h.m.geometry.clone(),p=g.attributes.position,v=V();for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i);h.m.applyBoneTransform(i,v);p.setXYZ(i,v.x,v.y-h.base,v.z)}g.computeVertexNormals();g.deleteAttribute('skinIndex');g.deleteAttribute('skinWeight');sg.set(k,g)}let o=new T.Mesh(sg.get(k),cloth);o.castShadow=false;o.receiveShadow=true;o.userData.keep=1;return o}
