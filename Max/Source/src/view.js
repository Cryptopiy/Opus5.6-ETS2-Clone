import * as T from 'three'
import './chunks.js'
import {createPipeline} from './pipeline.js'
import {pos,yaw,pitch,height,edge,api,clamp,route,region,tunnel,sm,WALLS,SCREENS} from './path.js'
import {config as c,state as k,options,pose,keys} from './drive.js'
import {atmosphere,CASC} from './weather.js'
import {detail} from './flora.js'
import {landscape} from './nature.js'
import {shared} from './road.js'
import {createCab} from './cab.js'
import {createRig} from './rig.js'
import {createTraffic} from './traffic.js'
import {createShop} from './shop.js'
import {createUI} from './ui.js'
import {createSkyLife} from './skyLife.js'
import {createPeople} from './people.js'
import {createBarrier} from './barrier.js'
import {body} from './crash.js'
import {createGlass} from './glass.js'
const V=T.Vector3,M4=T.Matrix4,{abs,sin,cos,PI}=Math
export function createView(device,w,h,quality){
 const renderer=device.renderer,scene=new T.Scene(),back=new T.Scene(),camera=new T.PerspectiveCamera(54,w/h,.05,60000)
 renderer.toneMapping=T.NoToneMapping;renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFShadowMap;renderer.shadowMap.autoUpdate=false;renderer.info.autoReset=false
 detail.lod=quality.lod??1;detail.grass.value=quality.grass??1;for(const c of CASC)c.size=quality.shadow??2048
 const pipe=createPipeline(renderer,w,h,quality),pane=createGlass()
 let weather=atmosphere(scene,renderer,back),world=landscape(scene,renderer,weather.range.water),traffic=createTraffic(api),life=createSkyLife(),people=createPeople(),wall=createBarrier()
 scene.add(traffic.root,life.root,people.root,wall.root);traffic.root.traverse(o=>{if(o.material&&!o.material.transparent&&!o.renderOrder)o.renderOrder=-100})
 const rt=(w,h,o={})=>new T.WebGLRenderTarget(w,h,{type:T.HalfFloatType,...o})
 const mirrors=[0,1].map(()=>rt(quality.mirror,Math.round(quality.mirror/.56),{samples:quality.ms??4,...(quality.mm===0?{}:{generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter,anisotropy:4})})),rear=new T.PerspectiveCamera(56,.56,.085,60000)
 const reflection=rt(Math.round(w*quality.reflect),Math.round(h*quality.reflect),{generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter}),mirror=new T.PerspectiveCamera()
 shared.reflection.value=reflection.texture
 // Sky, relief and open water come first. The picture then keeps their colour and true distance.
 const range=weather.range,distant=new T.PerspectiveCamera(),lake=rt(Math.round(w*.5),Math.round(h*.5),{generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter}),lakeCam=new T.PerspectiveCamera(),bp=new M4()
 range.W.mir.value=lake.texture
 const screenG=new T.BufferGeometry();screenG.setAttribute('position',new T.Float32BufferAttribute([-1,-1,0,3,-1,0,-1,3,0],3))
 const sheet=new T.Mesh(screenG,new T.ShaderMaterial({depthFunc:T.AlwaysDepth,uniforms:{img:{value:pipe.backdrop.texture},dep:{value:pipe.backdrop.depthTexture},near:{value:new T.Vector2()},far:{value:new T.Vector2()}},vertexShader:'void main(){gl_Position=vec4(position.xy,0.,1.);}',
  fragmentShader:'uniform sampler2D img,dep;uniform vec2 near,far;void main(){ivec2 p=ivec2(gl_FragCoord.xy);float d=texelFetch(dep,p,0).r;gl_FragColor=vec4(texelFetch(img,p,0).rgb,1.);if(d>=1.)gl_FragDepth=1.;else{float z=far.x*far.y/(far.y-d*(far.y-far.x));gl_FragDepth=clamp(near.y*(z-near.x)/(z*(near.y-near.x)),0.,1.);}}'}))
 sheet.frustumCulled=false;sheet.renderOrder=-200;sheet.visible=false;scene.add(sheet)
 scene.matrixWorldAutoUpdate=back.matrixWorldAutoUpdate=false
 function remote(cam,target){
  distant.copy(cam);distant.near=300;distant.far=60000;distant.updateProjectionMatrix();for(const i of [0,4,5,8,9])distant.projectionMatrix.elements[i]=cam.projectionMatrix.elements[i];distant.projectionMatrixInverse.copy(distant.projectionMatrix).invert();distant.updateMatrixWorld()
  renderer.setRenderTarget(target);renderer.render(back,distant)
 }
 // Passes without a depth reader draw the backdrop straight into their own target.
 function whole(cam,target){remote(cam,target);renderer.clearDepth();renderer.autoClear=false;renderer.render(scene,cam);renderer.autoClear=true}
 function lakes(){
  const y=range.level(k.s);range.W.mirOn.value=0;if(y===null)return
  const p=camera.position,dir=camera.getWorldDirection(new V());lakeCam.copy(camera);lakeCam.position.set(p.x,2*y-p.y,p.z);lakeCam.up.set(0,1,0).applyQuaternion(camera.quaternion);lakeCam.up.y*=-1;lakeCam.lookAt(lakeCam.position.clone().add(new V(dir.x,-dir.y,dir.z)));lakeCam.updateMatrixWorld()
  range.ocean.visible=false;remote(lakeCam,lake);range.ocean.visible=true;range.W.mirVP.value.multiplyMatrices(bp.copy(lakeCam.projectionMatrix),lakeCam.matrixWorldInverse);range.W.mirOn.value=1
 }
 const screen=new T.Scene()
 const ui=createUI(options)
 const quad=new T.PlaneGeometry(2,2)
 let hud=new T.Mesh(quad,new T.MeshBasicMaterial({map:ui.texture,transparent:true,toneMapped:false,depthTest:false,depthWrite:false}))
 screen.add(hud)
 let folk=false,current='main',shop=null,rig,cab,angle=0,elev=0,zoom=1,want=1,station,free,anim=0,frames=0,mirrorsReady=false
 // --trace: timer queries around every pass, so that its share of the processor and of the graphics card can be read from the log.
 const gx=renderer.getContext(),trace=quality.trace&&gx.getExtension('EXT_disjoint_timer_query_webgl2')?{cpu:{},gpu:{},n:0,last:0,q:null,wait:[]}:null
 function wait(n){
 if(!trace)return;const t=performance.now();if(trace.q){gx.endQuery(0x88BF);if(n)trace.wait.push([n,trace.q]);if(n)trace.cpu[n]=(trace.cpu[n]||0)+t-trace.last}
 trace.q=gx.createQuery();gx.beginQuery(0x88BF,trace.q);trace.last=t
 }
 function tell(){
 if(!trace)return {};while(trace.wait.length&&gx.getQueryParameter(trace.wait[0][1],gx.QUERY_RESULT_AVAILABLE)){const [n,q]=trace.wait.shift();trace.gpu[n]=(trace.gpu[n]||0)+gx.getQueryParameter(q,gx.QUERY_RESULT)/1e6;gx.deleteQuery(q)}
 const f=o=>Object.fromEntries(Object.entries(o).map(([a,b])=>[a,+(b/trace.n).toFixed(2)]));return {cpu:f(trace.cpu),gpu:f(trace.gpu)}
 }
 // --draws: calls and processor time of every pass by kind of object.
 const draws=quality.draws?{}:null;let passName='main'
 if(draws){const direct=renderer.renderBufferDirect;renderer.renderBufferDirect=(cam,sc,g,m,o,gr)=>{
  let tag=o.userData.dtag;if(!tag){let p=o,path='';while(p){path=p===cab.root?'cab':p===rig.tractor?'tractor':p===rig.trailer?'trailer':p===traffic.root?'traffic':p===life.root?'life':p===people.root?'people':p===world.trees.near?'near trees':p===world.pools.near?'pool near':p===world.pools.far?'pool far':/^Nordspur \//.test(p.name)?'land':'';if(path)break;p=p.parent}
   if(!path)for(const b of world.blocks())if(b.root===o.parent||b.root===o.parent?.parent)path=b.asphalt.includes(o)?'asphalt':b.mid.includes(o)?'mid':b.lawn===o.parent?'lawn':b.small.includes(o)?'small':'ground';tag=o.userData.dtag=(path||'other')+(/^pool|ground|mid/.test(path)?' '+(o.userData.tag??'')+' '+(m.map?.image?.src??m.customProgramCacheKey?.()??'').toString().replace(/^.*\/|\n|\s+/g,'').slice(0,16):'')}
  const t=performance.now();direct(cam,sc,g,m,o,gr);const e=(draws[passName]??={})[tag]??=[0,0];e[0]++;e[1]+=performance.now()-t}}
 // One shadow pass per cascade, each with its own cast.
 const sm=renderer.shadowMap,drawShadows=sm.render,shadowCalls=[0,0,0]
 sm.render=(lights,sc,cam)=>{
 if(!sm.needsUpdate||!lights.length)return
 if(sc!==scene){drawShadows(lights,sc,cam);return}
 const cars=traffic.root.visible,rigs=[rig.tractor.visible,rig.trailer.visible];rig.tractor.visible=rig.trailer.visible=true
 weather.suns.forEach((l,i)=>{
 if(!l.shadow.needsUpdate&&l.shadow.map)return
 world.stage('c'+i,k.s);traffic.root.visible=cars&&i<2;traffic.stage('shadow');rig.tractor.visible=rig.trailer.visible=i<2;people.root.visible=folk&&i===0
 sm.needsUpdate=true;const c0=renderer.info.render.calls,pn=passName;passName='shadow'+i;wait('misc');drawShadows([l],sc,cam);if(i)weather.rest(l);wait('shadow'+i);passName=pn;shadowCalls[i]=renderer.info.render.calls-c0
 traffic.root.visible=cars
 });[rig.tractor.visible,rig.trailer.visible]=rigs;people.root.visible=folk
 sm.needsUpdate=false;world.stage(current,k.s);traffic.stage(current)
 }
 function rebuild(){
 if(rig){rig.dispose();cab.dispose()}
 let config={...c,paint:options.paint[c.paint]}
 rig=createRig(config);cab=createCab(config,mirrors[0].texture,mirrors[1].texture)
 for(const [root,order] of [[cab.root,-120],[rig.tractor,-110],[rig.trailer,-110]])root.traverse(o=>{if(o.material&&!o.material.transparent)o.renderOrder=order})
 scene.add(rig.tractor,rig.trailer,cab.root);mirrorsReady=false
 }
 rebuild()
 function resetCam(){
 angle=0;elev=0;zoom=want=1;station=null;free=null;mirrorsReady=false;jumped=true;pipe.cut();world.refresh()
 }
 let freeSpeed=11,jumped=true
 function turn(dx,dy){angle-=dx*.004*zoom;elev=clamp(elev-dy*.0035*zoom,-1.34,1.34)}
 function wheel(delta){
 if(c.camera===7&&!k.menu&&!keys.has(17))freeSpeed=clamp(freeSpeed*Math.exp(delta*.16),.6,100)
 else want=clamp(want*Math.exp(-delta*.12),.3,1.42)
 }
 const local=(x,y,z)=>rig.tractor.localToWorld(new V(x,y,z))
 // Outside cameras stay on the road side of cuttings and screens and above the ground.
 function confine(p){
 const s=-p.z,b=pos(s),a=yaw(s),x=(p.x-b.x)*cos(a)-(p.z-b.z)*sin(a),side=x<0?-1:1,u=((s%30000)+30000)%30000;let lim=1e3
 for(const w of WALLS)if(w[2]===side&&u>w[0]-6&&u<w[1]+6)lim=Math.min(lim,edge(u)+w[3]-1.4)
 for(const w of SCREENS)if(w[2]===side&&u>w[0]-6&&u<w[1]+6)lim=Math.min(lim,edge(u)+2.6)
 if(tunnel(u)>.02)lim=Math.min(lim,3.9);const over=abs(x)-lim;if(over>0){p.x-=side*over*cos(a);p.z+=side*over*sin(a)}
 const y=height(s)+api.ground(u,side*Math.min(abs(x),lim))+1.1;if(p.y<y)p.y=y
 }
 function updateCam(cam,dt){
 let target,pt,fov=44,a=angle
 zoom+=(want-zoom)*(1-Math.exp(-dt*12))
 rig.tractor.updateMatrixWorld()
 let t=k.time,v=k.speed,s=k.s
 
 if(cam===0&&!c.look){
 if(k.jolt>.002)k.jolt*=Math.exp(-dt*5);else k.jolt=0
 let wobble=(k.jolt||0)*.05*sin(anim*61)+(c.shake?(sin(t*39)*.00072+sin(s*.64)*.00031*v+sin(s*.21)*.00022*v):0)
 let lean=keys.has(88)
 let e=cab.eye
 pt=local(lean?-1.652:e.x,e.y+wobble,e.z+(c.shake?clamp(k.accel*.009,-.045,.04):0)+Math.min(.42,(k.crush||0)*.42))
 camera.position.copy(pt)
 camera.quaternion.copy(rig.tractor.quaternion)
 camera.rotateY(lean?2.708+angle:angle);camera.rotateX(cab.pitch+elev+wobble*.64+(c.shake?k.accel*.003:0));camera.rotateZ(c.shake?k.tilt:0)
 fov=cab.fov
 }else if(c.look){
 // Test shots: camera and target in road coordinates, metres ahead, across and up.
 const [a,b,h,a2,b2,h2,f]=c.look;camera.position.copy(pos(s+a,b,h));camera.lookAt(pos(s+a2,b2,h2));fov=f||40
 }else if(cam===7){
 if(!free){
 free=local(-5,5,14);angle=yaw(s);elev=-.2
 }
 camera.rotation.set(elev,angle,0,'YXZ')
 let vel=dt*freeSpeed*(keys.has(16)?3:1)
 let move=new V(+keys.has(68)-keys.has(65),0,+keys.has(83)-keys.has(87)).applyQuaternion(camera.quaternion)
 move.y+=+keys.has(69)-keys.has(81)
 free.addScaledVector(move,vel)
 camera.position.copy(free);fov=56
 }else{
 if(cam===1){
 let wallProximity=Math.max(...[-47,-33,-19,-5,9,23].map(d=>tunnel(s+d)))
 let lateral=-4.25+wallProximity*2.53
 pt=local(lateral,5.41-wallProximity*1.11,26);target=local(.45,2.07,6.83);fov=42
 }else if(cam===2){
 pt=k.test?local(-6.43,2.41,1.16):local(-5.16+2.76*Math.max(tunnel(s+20),k.tunnel,tunnel(s-14)),2.79,-10.51);target=local(.2,1.95,k.test?.92:2.1);fov=k.test?49:35
 }else if(cam===3){
 pt=local(-1.54,.72,1.75);target=local(-1.15,.49,-.29);fov=68
 }else if(cam===4){
 pt=local(-.38,4.24,1.24);target=local(0,2.58,-16);fov=58
 }else if(cam===5){
 if(!station)station=k.test?pos(15724.65,13.82,2.1):pos(s+42,edge(s+42)+.47,1.9)
 pt=station;target=local(0,1.63,k.test?2.45:3.8);fov=k.test?49:33
 }else{
 let phi=(cam===8?-.345+sin(anim*.16)*.073:anim*.23)
 let radius=cam===8?18.5:15.7
 pt=local(sin(phi)*radius,cam===8?3.48:4.7+1.66*sin(phi),6.12-cos(phi)*radius);target=local(0,1.66,cam===8?2.64:5.5);fov=cam===8?35:44
 }
 if(cam!==3&&cam!==4&&!k.test)confine(pt)
 camera.position.copy(pt);camera.lookAt(target)
 if(cam===8){camera.rotateY(.206);camera.rotateY(a);camera.rotateX(elev)}
 else{camera.rotateY(a);camera.rotateX(elev)}
 }
 camera.fov=clamp(fov*zoom,12,100);camera.near=cam===0?.09:.18;camera.updateProjectionMatrix();camera.updateMatrixWorld()
 }
 const TR={lo:new V(-1.75,.05,-2.35),hi:new V(1.75,4.5,6.3)},TL={lo:new V(-1.75,.05,-3.4),hi:new V(1.75,4.6,13)},dirV=new V()
 let hudTick=0,hudState=''
 function finish(real,bodies,shafts){
 const L=weather.look,k2=pipe.look
 for(const n of ['exposure','key','auto','sat','contrast','bloom'])k2[n].value=L[n]
 k2.warm.value.set(...L.warm);k2.levels.value.set(L.lo*(k.inside?.6:1),L.hi);k2.hold.value=+(k.inside&&k.crash<0&&!k.menu);k2.swap.value=+(k.flip>0)
 pipe.resolve(camera,bodies,{dt:Math.max(real,1/240),shafts,lens:k.inside&&cab.root.visible?pane.material:null,fall:weather.fall.on()?weather.fall:null,movers:[...(traffic.root.visible?traffic.movers():[]),...(rig.tractor.visible?rig.wheels:[])]})
 }
 function present(target,rect){pipe.finish(target,rect,hud.visible?screen:null)}
 function render(dt,real=dt){
 renderer.info.reset();const tally={},mark=n=>{wait(n);const c=renderer.info.render.calls;tally[n]=(tally[n]||0)+c-(mark.last||0);mark.last=c}
 if(trace)trace.n++;wait('gap')
 let cam=k.menu?8:c.camera
 if(station&&Math.abs(k.s+station.z)>15000)station.z-=Math.sign(k.s+station.z)*30000
 if(free&&Math.abs(k.s+free.z)>15000)free.z-=Math.sign(k.s+free.z)*30000
 k.inside=cam===0;anim+=real;frames++
 // The interface is redrawn at 20 Hz, instantly when its state changes.
 hud.visible=!!(k.menu||!k.hidden)
 const st=k.menu+'|'+k.message+'|'+k.hidden;if(hud.visible&&(st!==hudState||k.menu||++hudTick%3===0)){ui.draw(k,c);hudState=st}
 if(k.menu===2){
 if(!shop)shop=createShop(scene.environment)
 zoom+=(want-zoom)*(1-Math.exp(-real*12))
 shop.place(rig,angle,elev,zoom,anim)
 renderer.shadowMap.needsUpdate=true
 pipe.jitterCamera(shop.camera,true)
 renderer.setRenderTarget(pipe.scene);renderer.render(shop.scene,shop.camera)
 Object.assign(weather.look,{exposure:1,auto:.25,key:Math.log(.16),sat:1.06,contrast:1.12,warm:[1,1,1],bloom:.07,lo:.02,hi:.95})
 const L=weather.look;for(const n of ['exposure','key','auto','sat','contrast','bloom'])pipe.look[n].value=L[n];pipe.look.warm.value.set(1,1,1);pipe.look.levels.value.set(.02,.95)
 pipe.debug=k.probe===3?pipe.scene.texture:null
 pipe.resolve(shop.camera,[],{dt:Math.max(real,1/240)})
 return {err:renderer.getContext().getError()}
 }
 if(rig.tractor.parent!==scene)scene.add(rig.tractor,rig.trailer)
 wait('misc');world.update(k,dt);wait('world')
 pose(rig,cab,dt)
 weather.update(k,dt,rig);wall.update(k,rig.lacquer,k.night||0)
 traffic.update(k,dt,world.blocks());traffic.root.visible=!k.menu&&!k.test;life.update(k,dt);people.update(world.blocks(),k)
 wait('state');updateCam(cam,real);world.plant(camera.position,camera);wait('plant')
 scene.updateMatrixWorld();back.updateMatrixWorld()
 cab.root.visible=false;rig.tractor.visible=true
 weather.cascades(camera.position,camera.getWorldDirection(dirV),frames<4||Math.abs(k.speed)<.05&&frames%7===0,frames)
 renderer.shadowMap.needsUpdate=true
 shared.mirrorOn.value=0;folk=people.root.visible
 if(k.inside){
 passName='mirror';range.W.mirOn.value=0;world.stage(current='mirror',k.s);traffic.stage('mirror');life.root.visible=people.root.visible=rig.tractor.visible=false
 for(let j=0;j<2;j++){
 // Each glass is redrawn every other frame; the far one only when it is in view.
 if(mirrorsReady&&frames%4!==j*2||mirrorsReady&&j===1&&angle>-.38&&angle<3&&zoom<1.09)continue
 let side=j?1:-1
 rear.position.copy(local(1.53*side,2.50,-1.10));rear.lookAt(local(side*2.35,1.62,8))
 whole(rear,mirrors[j])
 }
 mirrorsReady=true;world.stage(current='main',k.s);traffic.stage('main');life.root.visible=rig.tractor.visible=true;people.root.visible=folk;mark('mirror');passName='main'
 }
 const beat=frames%4,fresh_=frames<6||jumped;jumped=false
 if(k.wet>.01){if(fresh_||beat&1){
 const p=camera.position,ref=k.inside?k.s+14:k.s,base=pos(ref),n=new V(0,1,0).applyAxisAngle(new V(1,0,0),pitch(ref)).applyAxisAngle(new V(0,1,0),yaw(ref))
 mirror.copy(camera);mirror.near=.3;mirror.updateProjectionMatrix();mirror.position.copy(p).addScaledVector(n,-2*p.clone().sub(base).dot(n))
 mirror.up.set(0,1,0).applyQuaternion(camera.quaternion).reflect(n)
 mirror.lookAt(mirror.position.clone().add(camera.getWorldDirection(new V()).reflect(n)));mirror.updateMatrixWorld()
 shared.projectionR.value.multiplyMatrices(mirror.projectionMatrix,mirror.matrixWorldInverse)
 passName='reflect';world.stage(current='reflect',k.s);traffic.stage('mirror');world.roads(false);people.root.visible=life.root.visible=false;if(k.inside)rig.tractor.visible=rig.trailer.visible=false;whole(mirror,reflection);people.root.visible=folk;life.root.visible=true;rig.tractor.visible=rig.trailer.visible=true;passName='main';world.roads(true);world.stage(current='main',k.s);traffic.stage('main')}
 shared.mirrorOn.value=1;mark('reflect')
 }
 cab.root.visible=k.inside&&!keys.has(88);rig.tractor.visible=!k.inside||keys.has(88)
 // The semitrailer stands behind the driver: it is drawn only when the driver looks back or leans out.
 rig.trailer.visible=!k.inside||keys.has(88)||Math.abs(angle)>1.0
 pipe.debug=k.probe===2?mirrors[0].texture:null
 if(k.probe===true){rear.position.copy(local(-1.511,2.65,-.65));rear.lookAt(local(-2.065,1.967,6.1));camera.position.copy(rear.position);camera.quaternion.copy(rear.quaternion);camera.fov=41;camera.updateProjectionMatrix();camera.updateMatrixWorld();cab.root.visible=false;rig.tractor.visible=true}
 if(fresh_||!(beat&1))lakes();else range.W.mirOn.value=range.level(k.s)===null?0:1;mark('lake');pipe.jitterCamera(camera)
 range.common.road.value.set(Math.floor(k.s/200)*200,24);remote(camera,pipe.backdrop);range.common.road.value.y=0;mark('far');sheet.material.uniforms.near.value.set(camera.near,camera.far);sheet.material.uniforms.far.value.set(distant.near,distant.far);sheet.visible=true
 if(trace&&c.hide!==undefined){const h=c.hide.split(' ').filter(Boolean);scene.traverse(o=>{if(!o.material)return;const key=o.material.customProgramCacheKey?.()??'',tag=cab.root===o||o.parent&&(()=>{let p=o;while(p){if(p===cab.root)return 'CAB';if(p===rig.tractor||p===rig.trailer)return 'RIG';if(p===traffic.root)return 'CARS';p=p.parent}return key})();if(h.some(q=>String(tag).startsWith(q)||String(tag).startsWith('function')&&q==='PLAIN'))o.layers.disable(0);else o.layers.enable(0)})}
 renderer.setRenderTarget(pipe.scene);renderer.render(scene,camera);sheet.visible=false;range.W.mirOn.value=0;mark('main')
 rig.trailer.visible=true;rig.trailer.updateMatrixWorld()
 const hub=k.inside?cab.wheel.getWorldPosition(new V()):null
 camera.updateProjectionMatrix()
 const suns=weather.suns,sh=weather.shaft
 if(k.inside)pane.update(k,cab,camera,pipe,weather)
 finish(real,[{matrix:rig.tractor.matrixWorld,...TR},{matrix:rig.trailer.matrixWorld,...TL}],{maps:[suns[1].shadow.map.texture,suns[2].shadow.map.texture],mats:[suns[1].shadow.matrix,suns[2].shadow.matrix],beam:new V(sh.beam.r,sh.beam.g,sh.beam.b),g:sh.g,density:sh.density,low:sh.low})
 wait('post');let {calls,triangles}=renderer.info.render
 return {...tell(),calls,triangles,tally,shadowCalls,err:renderer.getContext().getError(),hub:hub?hub.project(camera).x:undefined}
 }
 function census(){
 const f=new T.Frustum().setFromProjectionMatrix(new T.Matrix4().multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse)),n={}
 const walk=(o,tag)=>{if(!o.visible)return;tag=o===cab.root?'cab':o===rig.tractor?'tractor':o===rig.trailer?'trailer':o===traffic.root?'traffic':o===life.root?'life':/^Nordspur/.test(o.name)?'land':o.userData.tag??tag
 if((o.isMesh||o.isPoints||o.isLine||o.isSprite)&&(!o.frustumCulled||f.intersectsObject(o))&&(o.count===undefined||o.count>0)){n[tag]=(n[tag]||0)+1}
 for(const q of o.children)walk(q,tag)}
 world.pools.near.userData.tag='near pool';world.pools.far.userData.tag='far pool'
 for(const b of world.blocks())for(const o of b.root.children)o.userData.tag=b.mid.includes(o)?'mid':b.small.includes(o)?'small':b.asphalt.includes(o)?'asphalt':o===b.land.root?'land':'ground'
 world.trees.near.userData.tag='near trees';walk(scene,'other');return n}
 return {census,draws,trace,world,traffic,ui,rebuild,resetCam,turn,wheel,render,present,camera,pipe,shot:pipe.shot}

}
