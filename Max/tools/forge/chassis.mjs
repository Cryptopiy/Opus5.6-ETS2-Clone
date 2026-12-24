// Frame, axles, tanks, fairings, coupling.
import {box,rbox,ball,ell,cap,cyl,tube,torus,prism,layer,lathe,field,spline,round,smooth,bell,curve,polyDist,graph,U,S,I,IP,D,both,off,shell,move,rmax,land} from './sdf.mjs'
import {solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
import {P,lerp,SPEC,shells,fl,sl,inset,ringOf,polyF,lampUnit,wrapLens,cell,ART,onFront} from './base.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt}=Math
export function chassis(m,k){
 const g='chassis'
 for(const s of [-1,1]){const x=s*.42;m.add(g,'frame',block(x,.88,1.95,.012,.27,5.50,.003),block(x-s*.035,1.01,1.95,.08,.012,5.5,.003),block(x-s*.035,.75,1.95,.08,.012,5.5,.003))}
 for(const z of [-.75,.62,1.55,2.4,3.2,4.35])m.add(g,'frame',block(0,.88,z,.84,.18,.09,.01))
 m.add(g,'frame',block(0,.90,4.70,1.60,.20,.05,.01),block(0,.74,-.35,.78,.62,1.5,.09),block(0,.70,1.0,.56,.48,1.3,.12),block(0,.66,1.95,.40,.34,.7,.08))
 m.add(g,'plastic',block(0,.74,-1.12,1.1,.70,.10,.02))
 // Axles, springs, bellows, propeller shaft.
 m.add(g,'frame',pipe([[-.98,.50,0],[-.60,.44,0],[.60,.44,0],[.98,.50,0]],.055,10),pipe([[-.62,.52,3.8],[.62,.52,3.8]],.10,14),solid(ell(0,.53,3.8,.22,.23,.24),.02),pipe([[0,.66,1.6],[0,.60,3.6]],.045,10))
 m.add(g,'frame',pair(join([block(.56,.63,0,.09,.05,1.5,.01),block(.56,.60,3.8,.10,.06,1.1,.01),pipe([[.68,.45,.32],[.60,.86,.42]],.03,8)])))
 m.add(g,'rubber',pair(join([3.35,4.25].map(z=>revolve([[.60,.10],[.66,.12],[.72,.11],[.78,.12],[.84,.10]],18,'y',[.56,0,z])))))
 // Front wheel housings.
 const ring=(r0,r1,x0,x1,zc,y0)=>field((x,y,z)=>{const r=hypot(y-.52,z-zc);return max(r-r1,r0-r,abs(x-(x0+x1)/2)-(x1-x0)/2,y0-y)},[x0,y0,zc-r1,x1,.52+r1,zc+r1])
 m.add(g,'plastic',pair(solid(ring(.672,.700,.86,1.235,0,.42),.011,{err:.0012})),pair(solid(off(ring(.694,.738,1.219,1.264,0,.36),.004),.008,{err:.0008})))
 m.add(g,'rubber',pair(block(1.05,.40,.735,.36,.44,.014,.004)))
 // Rear mudguards in three parts.
 for(const [a,b] of [[-1.45,-.62],[-.60,.60],[.62,1.45]])m.add(g,'plastic',pair(solid(field((x,y,z)=>{const r=hypot(y-.52,z-3.8),t=Math.atan2(z-3.8,y-.52),e=max(a-t,t-b)*r;return rmax(rmax(max(r-.652,.640-r),abs(x-.96)-.335,.005),e,.006)},[.6,.3,3.1,1.31,1.2,4.5]),.009,{err:.001})))
 m.add(g,'rubber',pair(block(.96,.40,4.50,.60,.42,.012,.004)),pair(block(.96,.40,3.12,.60,.36,.012,.004)))
 // Tail lamps, plate holder.
 m.add(g,'plastic',pair(block(.86,.62,4.70,.50,.17,.07,.015)));m.add(g,'stop',pair(join([block(.72,.62,4.742,.13,.12,.02,.008),block(1.03,.62,4.742,.12,.12,.02,.008)])));m.add(g,'turnr',block(.875,.62,4.742,.12,.12,.02,.008));m.add(g,'turnl',block(-.875,.62,4.742,.12,.12,.02,.008))
 m.add(g,'plastic',block(0,.60,4.72,.56,.15,.03,.006))
 m.add(g,'white',patch(null,(u,v)=>[.26*(2*u-1),.60+.112*(v-.5),4.737],2,1,0,{uv:cell(ART.plateR)}))
 // Fifth wheel with its mount and jaws.
 const fw=D(IP(.02,2,cyl([0,1.10,3.65],[0,1.165,3.65],.46,.012),box(0,1.13,3.62,.92,.09,.86,.03)),.008,prism('y',round([[-.045,3.62],[.045,3.62],[.22,4.3],[-.22,4.3]],2),1,1.3),cyl([0,1,3.65],[0,1.3,3.65],.052))
 m.add(g,'frame',solid(fw,.011),pair(block(.44,1.06,3.62,.09,.12,.5,.02)),block(0,1.03,3.62,1.1,.03,.8,.01))
 // Catwalk, coiled lines on a stand.
 m.add(g,'alu',block(0,1.065,1.86,.98,.02,1.10,.006),...Array.from({length:15},(_,i)=>block(0,1.079,1.36+i*.072,.92,.008,.012,.003)))
 m.add(g,'frame',block(0,1.55,1.24,.62,.05,.06,.01),pair(pipe([[.28,1.07,1.24],[.28,1.55,1.24]],.018,8)))
 ;['red','yellow','plastic'].forEach((mat,i)=>{const pts=[],x=-.20+.2*i;for(let j=0;j<=150;j++){const t=j/150,a=t*2*PI*15;pts.push([x+.055*sin(a),1.54-.53*sin(t*PI)-.06*t+.055*cos(a),1.27+t*.92])}m.add(g,mat,pipe(pts,.0085,6))})
 // Flank: tanks and steps differ by make.
 const tank=(z0,z1,y0,y1,x0,x1,r=.09)=>IP(r,2.3,box((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,.004))
 if(k===1){
  m.add(g,'alu',pair(solid(tank(1.18,2.96,.33,.96,.62,1.20,.13),.014,{err:.001})));for(const z of [1.42,2.07,2.72])m.add(g,'satin',pair(solid(D(tank(z-.03,z+.03,.322,.968,.61,1.208,.03),.002,box(.91,.645,z,.56,.61,.2,.12)),.008)))
  m.add(g,'plastic',pair(join([revolve([[.93,.055],[1.0,.055],[1.005,.045],[1.005,.001]],20,'y',[1.02,0,1.62]),block(1.19,.50,1.66,.07,.03,.42,.008),block(1.19,.74,1.66,.07,.03,.42,.008)])),pair(solid(tank(.76,1.14,.36,.96,.70,1.19,.05),.012)));m.add(g,'alu',pair(join([.50,.74].map(y=>block(1.225,y+.017,1.66,.05,.006,.40,.002)))))
 }else{
  // Full side fairing with inset steps and a service flap.
  const f=field((x,y,z)=>x-1.232+.10*smooth(.55,.26,y)+(k===2?0:.012)*bell(y-.62,.02),[1,.22,.72,1.3,1.03,2.98]),poly=P([.765,1.005,.03],[2.93,1.005,.05],[2.80,.335,.06],[.80,.335,.05])
  const st=[P([1.02,.44,.02],[1.40,.44,.02],[1.40,.58,.02],[1.02,.58,.02]),P([1.02,.70,.02],[1.40,.70,.02],[1.40,.84,.02],[1.02,.84,.02])]
  m.add(g,'paint',pair(solid(D(layer(f,'x',poly,-.028,0,.006,[1,1.4]),.005,st.map(p=>prism('x',p,1,1.4))),.0105,{err:.0008,limit:()=>.30})))
  m.add(g,'plastic',pair(solid(layer(f,'x',P([.80,.245,.02],[2.79,.245,.02],[2.80,.350,.01],[.80,.350,.01]),-.024,-.006,.004,[1,1.4]),.011)),pair(join(st.map(p=>block(1.13,p[0][1]+.07,1.21,.16,.16,.40,.01)))));m.add(g,'alu',pair(join([.452,.712].map(y=>block(1.17,y,1.21,.09,.010,.36,.003)))))
  m.add(g,'gap',pair(seam(f,[[1.3,1.0,1.50],[1.3,.34,1.50]],.006)),pair(seam(f,[[1.3,1.0,2.22],[1.3,.34,2.22]],.006)),pair(seam(f,P([1.62,.60,.03],[2.10,.60,.03],[2.10,.90,.03],[1.62,.90,.03]).map(([z,y])=>[1.3,y,z]),.005,{closed:true})))
  m.add(g,'frame',pair(solid(tank(.80,2.90,.36,.97,.60,1.10,.10),.02)))
 }
 m.add(g,'amber',pair(join([block(1.236,.93,.90,.012,.035,.09,.004),block(1.236,.93,2.72,.012,.035,.09,.004)])))
}
