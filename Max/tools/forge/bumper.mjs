// Front crash module: bumper, lamps, steps, bull bar.
import {box,rbox,ball,ell,cap,cyl,tube,torus,prism,layer,lathe,field,spline,round,smooth,bell,curve,polyDist,graph,U,S,I,IP,D,both,off,shell,move,rmax,land} from './sdf.mjs'
import {solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
import {P,lerp,SPEC,shells,fl,sl,inset,ringOf,polyF,lampUnit,wrapLens,cell,ART,onFront} from './base.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt}=Math
function fog(m,b,x,y){const z=land(b,x,y,-1.5,0)[2];m.add('bumper','plastic',pair(revolve([[z+.05,.052],[z+.004,.058],[z-.006,.071],[z+.004,.076]],28,'z',[x,y,0])));m.add('bumper','bowl',pair(revolve([[z+.048,.001],[z+.045,.035],[z+.018,.056]],24,'z',[x,y,0])));m.add('bumper','led',pair(revolve([[z+.008,.0005],[z+.010,.03],[z+.016,.055]],24,'z',[x,y,0])))}
export function bumper(m,k,S0=shells(k)){
 const {bump,bumpFree}=S0,inner=off(bump,-.045),cuts=[],g='bumper',step=y=>box(1.2,y,-.975,.34,.165,.36,.02)
 const line=(...p)=>pair(seam(bumpFree,p,.006))
 if(k===0){
  const hl=P([.655,.745,.03],[1.31,.79,.02],[1.31,1.0,.02],[.735,.968,.05]);cuts.push(both(prism('z',hl,-2,-1.13)))
  lampUnit(m,'lightR',bump,hl,{zlim:-1.13,bowls:[[.835,.868,.060],[.985,.876,.060]],guide:[[[[.715,.790],[.85,.785],[1.0,.796],[1.10,.808],[1.165,.822]],.010]],turn:[P([1.075,.835,.012],[1.31,.845,.01],[1.31,.965,.01],[1.075,.945,.012])]})
  m.add('lightR','lens',wrapLens(bump,.64,.735,1.005,-1.10))
  const mid=P([-.565,.675,.03],[.565,.675,.03],[.62,.985,.03],[-.62,.985,.03]),low=P([-.66,.335,.05],[.66,.335,.05],[.60,.60,.05],[-.60,.60,.05]);cuts.push(fl(bump,mid,-.2,.1),fl(bump,low,-.2,.1))
  const slat=(y,h,poly)=>{const e=prism('z',inset(poly,.008),-2,-.8);return field((x,Y,z)=>{const g=abs(Y-y)-h;if(g>.1)return g;const s=bump.at(x,Y,z)-.008+.20*(y+h-Y);return rmax(rmax(g,max(s,-.05-s),.010),e.at(x,Y,z),.005)},[-.7,y-h,-1.56,.7,y+h,-1.3],1.1)}
  m.add(g,'graphite',solid(U(slat(.912,.050,mid),slat(.755,.050,mid)),.006,{err:.0006,limit:()=>.09}))
  m.add(g,'satin',...[.912,.755].map(y=>patch(bump,(u,v)=>[lerp(-.565,.565,u),y+.026+.014*v,-1.6],16,1,.0065)))
  m.add(g,'plastic',solid(U(slat(.560,.018,low),slat(.385,.018,low)),.006),solid(fl(bump,P([-.68,.32,.01],[.68,.32,.01],[.68,1.0,.01],[-.68,1.0,.01]),-.125,-.070,.003),.016))
  cuts.push(both(cyl([.935,.455,-1.8],[.935,.455,-1.2],.070)));fog(m,bump,.935,.455)
  m.add(g,'gap',line([1.3,.655,-.9],[1.3,.655,-1.25],[1.0,.655,-1.55],[.60,.645,-1.6]))
 }else if(k===1){
  // Tall lamp with a chevron light guide.
  const hl=P([.735,.66,.05],[1.31,.72,.03],[1.31,1.0,.02],[.82,1.0,.04]);cuts.push(both(prism('z',hl,-2,-1.12)))
  lampUnit(m,'lightR',bump,hl,{zlim:-1.12,bowls:[[.915,.90,.052],[.915,.765,.052]],guide:[[[[1.165,.955],[1.09,.90],[1.02,.832],[1.09,.768],[1.165,.735]],.011]],turn:[P([1.10,.80,.02],[1.31,.75,.01],[1.31,.93,.01],[1.10,.865,.02])]})
  m.add('lightR','lens',wrapLens(bump,.72,.65,1.01,-1.09))
  const mid=P([-.60,.73,.05],[.60,.73,.05],[.68,.99,.03],[-.68,.99,.03]),low=P([-.74,.34,.06],[.74,.34,.06],[.66,.60,.06],[-.66,.60,.06]);cuts.push(fl(bump,mid,-.2,.1),fl(bump,low,-.2,.1))
  m.add(g,'gloss',...[0,1,2].map(i=>patch(bump,(u,v)=>[lerp(-.62,.62,u),.775+i*.072+.028*v,-1.6],16,1,-.020)),...Array.from({length:13},(_,i)=>patch(bump,(u,v)=>[(i-6)*.098+.012*u,lerp(.735,.985,v),-1.6],1,3,-.028)),...[0,1,2].map(i=>patch(bump,(u,v)=>[lerp(-.70,.70,u),.385+i*.075+.024*v,-1.6],16,1,-.022)))
  m.add(g,'plastic',solid(fl(bump,P([-.78,.32,.01],[.78,.32,.01],[.78,1.0,.01],[-.78,1.0,.01]),-.125,-.070,.003),.016))
  cuts.push(both(cyl([1.0,.465,-1.8],[1.0,.465,-1.2],.066)));fog(m,bump,1.0,.465)
  m.add(g,'gap',line([1.3,.62,-.9],[1.3,.62,-1.25],[1.0,.62,-1.55],[.70,.64,-1.6]))
 }else{
  // Slim split lamp: a light blade above, matrix units below.
  const hl=P([.60,.885,.02],[1.31,.90,.02],[1.31,1.0,.02],[.66,.99,.03]),h2=P([.80,.60,.03],[1.24,.63,.03],[1.24,.80,.03],[.76,.77,.03]);cuts.push(both(prism('z',hl,-2,-1.12)),both(prism('z',h2,-2,-1.22)))
  lampUnit(m,'lightR',bump,hl,{zlim:-1.12,deep:-.09,guide:[[[[.66,.945],[.85,.952],[1.05,.962],[1.17,.97]],.013]],turn:[P([.70,.900,.004],[1.31,.910,.004],[1.31,.926,.004],[.70,.918,.004])]})
  lampUnit(m,'lightR',bump,h2,{zlim:-1.22,bowls:[[.875,.692,.045],[.99,.702,.045],[1.10,.712,.040]]})
  m.add('lightR','lens',wrapLens(bump,.58,.875,1.01,-1.09),patch(bump,(u,v)=>[lerp(.75,1.26,u),lerp(.59,.81,v),-1.62+.30*u*u],12,4,-.003))
  const mid=P([-.60,.62,.05],[.60,.62,.05],[.52,.84,.05],[-.52,.84,.05]),low=P([-.92,.33,.05],[.92,.33,.05],[.80,.50,.05],[-.80,.50,.05]);cuts.push(fl(bump,mid,-.2,.1),fl(bump,low,-.2,.1))
  const bar=(y,w,q)=>solid(I(.003,fl(bump,P([-w,y,.003],[w,y,.003],[w,y+.035,.003],[-w,y+.035,.003]),-.045,-.006,.008),prism('z',inset(q,.01),-2,-.8)),.006);m.add(g,'graphite',bar(.675,.9,mid),bar(.75,.9,mid),bar(.395,1.1,low))
  m.add(g,'plastic',solid(fl(bump,P([-.95,.31,.01],[.95,.31,.01],[.95,.86,.01],[-.95,.86,.01]),-.125,-.070,.003),.016))
  m.add(g,'gap',line([1.3,.855,-.9],[1.3,.855,-1.25],[1.0,.855,-1.55],[.55,.86,-1.6]))
 }
 for(const p of m.parts.filter(p=>p.group==='lightR'))m.add('lightL',p.mat==='turnr'?'turnl':p.mat,mirrored(p))
 cuts.push(both(step(.475)),both(step(.755)))
 m.add(g,'paint',solid(D(bump,.006,inner,...cuts),.0085,{err:.0008,limit:(x,y,z)=>z<-1.05?.08:.14,base:bump}))
 onFront(m,g,bump,ART.plateF,0,[.475,.475,.555][k],.52,.112,.012);m.add(g,'plastic',solid(fl(bump,P([-.27,[.475,.475,.555][k]-.064,.01],[.27,[.475,.475,.555][k]-.064,.01],[.27,[.475,.475,.555][k]+.064,.01],[-.27,[.475,.475,.555][k]+.064,.01]),-.03,.0095,.003),.007))
 // Black chin, towing covers, steps.
 const chin=I(.012,off(bumpFree,.006),field((x,y,z)=>max(y-.325,.205-y,z+.72),[-1.3,.2,-1.6,1.3,.33,-.7]))
 m.add(g,'plastic',solid(D(chin,.004,off(bumpFree,-.05)),.0085,{err:.0008,limit:()=>.12}),pair(solid(D(I(.004,box(1.165,.615,-.975,.16,.52,.42,.012),field((x,y,z)=>bumpFree.at(x,y,z)+.006,[.9,.3,-1.3,1.3,.95,-.7])),.004,step(.475),step(.755)),.009)))
 for(const y of [.398,.678])m.add(g,'alu',pair(block(1.150,y,-.975,.155,.012,.33,.004)),pair(join(Array.from({length:6},(_,i)=>block(1.150,y+.008,-1.10+i*.05,.14,.007,.014,.003)))))
 m.add(g,'plastic',pair(solid(fl(bump,P([.35,.625,.015],[.45,.625,.015],[.45,.66,.012],[.35,.66,.012]),-.01,.003,.003),.006)))
 // Bull bar.
 const B=[[.63,.27,-1.44],[.66,.30,-1.60],[.70,.55,-1.64],[.70,.98,-1.63],[.62,1.10,-1.62]]
 m.add('bar','chrome',pipe(curve([...B.map(([x,y,z])=>[-x,y,z]),[-.4,1.125,-1.63],[.4,1.125,-1.63],...B.slice().reverse()],8),.030,14),pipe([[-.70,.72,-1.64],[.70,.72,-1.64]],.020,12),pair(pipe([[.70,.60,-1.64],[.72,.60,-1.45]],.018,10)))
}
