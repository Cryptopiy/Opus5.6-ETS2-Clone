// Cab shell, doors, grille, visor, mirrors and what is seen through the glass.
import {box,rbox,ball,ell,cap,cyl,tube,torus,prism,layer,lathe,field,spline,round,smooth,bell,curve,polyDist,graph,U,S,I,IP,D,both,off,shell,move,rmax,land} from './sdf.mjs'
import {carve,refine,solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
import {P,lerp,SPEC,shells,fl,sl,inset,ringOf,polyF,lampUnit,wrapLens,cell,ART,onFront} from './base.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt}=Math
export const TOE=.30
const crush=(x,y,z)=>z<-.75?.085:z<-.1?.14:.32
export function cabin(m,k,S0=shells(k)){
 const {q,outer,side}=S0,ws=q.ws,sw=q.sw,arch=field((x,y,z)=>hypot(y-.52,z)-.715,[-2,0,-.8,2,1.3,.8]),inner=off(outer,-.05)
 const cuts=[prism('z',ws,-2,-.7),both(prism('x',sw,.7,2)),arch]
 const handle=P([-.10,1.615,.025],[.10,1.615,.025],[.10,1.70,.025],[-.10,1.70,.025])
 cuts.push(both(sl(outer,handle,-.034,.05,.008)))
 cuts.push(...front(m,k,S0));m.log('front')
 onFront(m,'cab',outer,ART.make,0,[1.868,1.542,1.625][k],[.62,.44,.52][k],[.105,.066,.085][k],[.002,.0135,.0005][k])
 {const [lining,sheet]=carve(solid(D(outer,.005,inner,...cuts),.0095,{err:.0008,limit:crush,base:outer}),(x,y,z)=>outer.at(x,y,z)+.036);m.add('cab','paint',sheet);m.add('inside','fabric',lining)};m.log('shell')
 const wsi=inset(ws,.03),swi=inset(sw,.026)
 m.add('cab','rubber',solid(ringOf(outer,'z',inset(ws,-.004),wsi,-.034,-.0035,.003),.0065,{err:.0008}),pair(solid(ringOf(outer,'x',inset(sw,-.004),swi,-.034,-.0035,.003),.0065,{err:.0008})))
 const wy0=min(...ws.map(p=>p[1]))-.02,wy1=max(...ws.map(p=>p[1]))+.03,sy0=min(...sw.map(p=>p[1]))-.02,sy1=max(...sw.map(p=>p[1]))+.02
 m.add('glass','glass',patch(outer,(u,v)=>[-1.12+2.24*u,lerp(wy0,wy1,v),-1.35],26,10,-.016),pair(patch(outer,(u,v)=>[1.22,lerp(sy0,sy1,v),lerp(-1.05,.10,u)],14,9,-.016)))
 // Doors, lockers and pressed lines.
 const X=1.25,line=(pts,w=.007,c=false)=>pair(seam(outer,pts.map(([z,y])=>[X,y,z]),w,{closed:c})),dt=sy1+.075
 m.add('cab','gap',line([[-1.075,dt],[.135,dt+.01],[.150,2.0],[.150,1.40],[.02,1.30],[-.30,1.262],[-.58,1.17],[-.74,1.075],[-1.10,1.075],[-1.135,1.5],[-1.125,2.05],[-1.075,dt]]),
  line(P([.30,1.42,.05],[1.02,1.42,.05],[1.02,1.93,.05],[.30,1.93,.05]),.006,true))
 m.add('cab','plastic',pair(solid(sl(outer,P([-.085,1.638,.02],[.085,1.638,.02],[.085,1.685,.02],[-.085,1.685,.02]),-.012,.006,.006),.004)),pair(solid(sl(outer,handle,-.037,-.029,.002),.005)))
 m.add('cab','chrome',pair(revolve([[1.236,.017],[1.258,.017],[1.261,.013],[1.261,.001]],16,'x',[0,1.665,.21])))
 for(const d of [-1,1])m.add('cab','white',patch(outer,(u,v)=>[d*1.25,1.80+.060*(v-.5)+.05*0,-.40-d*.20*(u-.5)+.0],8,2,.0018,{uv:cell(ART.series)}))
 // Side air deflectors close the gap to the trailer.
 const dy0=1.16,dy1=q.R.at(-1)[1]-.12,free=field((x,y,z)=>side.at(x,y,0)+.075*max(0,(z-1.1)/.6)**2,[-1.32,.9,1,1.32,4,1.8]),dp=P([1.142,dy0,.02],[1.66,dy0+.12,.12],[1.72,dy1-.30,.18],[1.40,dy1,.12],[1.142,dy1,.02])
 m.add('deflectors','paint',pair(solid(layer(free,'x',dp,-.030,-.004,.006,[.6,2]),.011,{err:.0008})))
 m.add('deflectors','rubber',pair(solid(layer(free,'x',P([1.126,dy0,.004],[1.146,dy0,.004],[1.146,dy1,.004],[1.126,dy1,.004]),-.035,-.012,.003,[.6,2]),.007)))
 m.add('deflectors','frame',pair(join([1.55,2.35,3.1].map(y=>pipe([[1.02,y,1.12],[1.17,y,1.50]],.012,6)))))
 // Rear wall: pressed ribs, handrails.
 m.add('cab','frame',block(0,1.10,1.10,2.2,.10,.12,.02),pair(pipe(curve([[.98,1.35,1.14],[1.02,1.42,1.20],[1.02,2.30,1.20],[.98,2.38,1.14]],5),.014,8)))
}
function front(m,k,S0){
 const {outer}=S0,cv=k===0?P([1.00,1.16,.02],[1.09,1.16,.03],[1.12,1.80,.03],[1.02,1.80,.03]):P([.965,1.20,.02],[1.06,1.20,.03],[1.10,1.78,.03],[1.0,1.78,.03])
 if(k<2)m.add('cab','plastic',pair(solid(fl(outer,cv,-.03,-.016,.004),.007)))
 if(k===0){
  // Stacked wing slats under a badge panel.
  const go=P([-.855,1.725,.05],[.855,1.725,.05],[.775,1.045,.06],[-.775,1.045,.06]),ys=[1.648,1.488,1.328,1.168],e=prism('z',inset(go,.012),-2,-.8)
  const slat=y=>field((x,Y,z)=>{const g=abs(Y-y)-.054;if(g>.1)return g;const s=outer.at(x,Y,z)-.010+.19*(y+.054-Y);return rmax(rmax(g,max(s,-.052-s),.011),e.at(x,Y,z),.006)},[-.9,y-.06,-1.5,.9,y+.06,-1.1],1.1)
  m.add('grille','graphite',solid(U(ys.map(slat)),.0065,{err:.0006,limit:()=>.09}))
  m.add('grille','satin',...ys.map(y=>patch(outer,(u,v)=>[lerp(-.80,.80,u)*(1-(1.725-y)*.10),y+.030+.014*v,-1.5],24,1,.0085)))
  m.add('grille','plastic',solid(fl(outer,go,-.105,-.055,.003),.016),...Array.from({length:23},(_,i)=>{const x=(i-11)*.069;return patch(outer,(u,v)=>[x+.012*(u-.5),lerp(1.06,1.71,v),-1.5],1,6,-.052)}))
  m.add('cab','gap',seam(outer,P([-.90,1.752,.05],[.90,1.752,.05],[.93,1.985,.06],[-.93,1.985,.06]).map(([x,y])=>[x,y,-1.5]),.006,{closed:true}),pair(seam(outer,[[.93,1.985,-1.5],[1.02,1.99,-1.4],[1.16,2.0,-1.25]],.006)))
  m.add('cab','satin',pair(join(Array.from({length:7},(_,i)=>patch(outer,(u,v)=>[1.015+.085*u,1.21+i*.080+.016*v,-1.4],3,1,-.010)))))
  return [fl(outer,go,-.09,.1,.006),both(fl(outer,cv,-.034,.1,.006))]
 }
 if(k===1){
  // One tall mesh grille in a satin frame, badge on a crossbar.
  const go=P([-.80,1.93,.10],[.80,1.93,.10],[.70,1.045,.05],[-.70,1.045,.05]),gi=inset(go,.05)
  m.add('grille','satin',solid(ringOf(outer,'z',go,gi,-.05,.014,.010),.006,{err:.0006,limit:()=>.10}),solid(fl(outer,P([-.76,1.50,.015],[.76,1.50,.015],[.765,1.585,.015],[-.765,1.585,.015]),-.03,.012,.010),.0065,{err:.0006}))
  m.add('grille','plastic',solid(fl(outer,go,-.105,-.055,.003),.016))
  const bars=[];for(let i=0;i<9;i++){const y=1.115+i*.092;bars.push(patch(outer,(u,v)=>[lerp(-.74,.74,u)*(1-(1.93-y)*.11),y+.026*v,-1.5],20,1,-.022))}for(let i=-6;i<=6;i++)bars.push(patch(outer,(u,v)=>[i*.112+.012*(u-.5),lerp(1.08,1.90,v),-1.5],1,8,-.030));m.add('grille','gloss',bars)
  m.add('cab','gap',pair(seam(outer,[[.86,1.98,-1.5],[.90,1.55,-1.5],[.80,1.04,-1.5]],.006)),seam(outer,[[-1.1,1.985,-1.35],[-.5,1.975,-1.5],[.5,1.975,-1.5],[1.1,1.985,-1.35]],.007))
  return [fl(outer,go,-.08,.1,.006),both(fl(outer,cv,-.034,.1,.006))]
 }
 // A closed black shield with a thin light line, air enters below.
 const go=P([-.99,1.835,.05],[.99,1.835,.05],[.88,1.42,.10],[-.88,1.42,.10]),lo=P([-.80,1.34,.05],[.80,1.34,.05],[.72,1.045,.05],[-.72,1.045,.05]),li=inset(lo,.02)
 m.add('grille','gloss',solid(fl(outer,inset(go,.004),-.03,-.002,.005),.008,{err:.0006,limit:()=>.10}))
 m.add('grille','drl',patch(outer,(u,v)=>[lerp(-.93,.93,u),1.787+.012*v-.02*(2*u-1)**2,-1.5],30,1,.0005))
 m.add('grille','satin',patch(outer,(u,v)=>[lerp(-.90,.90,u),1.452+.012*v,-1.5],24,1,.0005))
 for(let i=0;i<4;i++){const y=1.085+i*.068;m.add('grille','graphite',solid(I(.004,fl(outer,P([-.9,y-.021,.004],[.9,y-.021,.004],[.9,y+.021,.004],[-.9,y+.021,.004]),-.045,-.004,.009),prism('z',li,-2,-.8)),.0065,{err:.0006}))}
 m.add('grille','plastic',solid(fl(outer,lo,-.105,-.055,.003),.016))
 m.add('cab','gap',seam(outer,[[-1.12,1.88,-1.35],[-.5,1.875,-1.5],[.5,1.875,-1.5],[1.12,1.88,-1.35]],.007),pair(seam(outer,[[.99,1.835,-1.4],[1.0,1.40,-1.4],[.86,1.04,-1.45]],.006)))
 return [fl(outer,go,-.034,.1,.005),fl(outer,lo,-.08,.1,.006)]
}
export function trimmings(m,k,S0=shells(k)){
 const {q,outer,R}=S0
 // Sun visor over the windscreen.
 if(k!==2){const v=k===0?P([-1.10,3.03,.05],[1.10,3.03,.05],[1.06,3.24,.05],[-1.06,3.24,.05]):P([-1.08,2.99,.05],[1.08,2.99,.05],[1.03,3.14,.04],[-1.03,3.14,.04]),t=k===0?3.24:3.14,f=polyF(v)
  m.add('visor','visor',solid(field((x,y,z)=>{const s=outer.at(x,y,z)-.030-.55*max(0,t-y);return max(f(x,y),abs(s-.009)-.009,z+.95)},[-1.2,2.9,-1.75,1.2,3.3,-.9],1.3),.006,{err:.0008,limit:()=>.12}))
  m.add('visor','plastic',...[-.62,0,.62].map(x=>block(x,t-.03,-1.27,.05,.05,.13,.008)))}
 const ry=k===0?3.31:k===1?3.205:3.25
 for(const x of k===0?[.36,.92]:k===1?[.55,.98]:[.96]){m.add('cab','plastic',pair(solid(fl(outer,P([x-.075,ry-.026,.02],[x+.075,ry-.026,.02],[x+.075,ry+.026,.02],[x-.075,ry+.026,.02]),-.01,.010,.006),.005)));m.add('cab','marker',pair(patch(outer,(u,v)=>[x-.058+.116*u,ry-.015+.03*v,-1.3],6,2,.0125)))}
 // Cowl under the glass.
 const wy=min(...q.ws.map(p=>p[1]))
 m.add('cab','plastic',solid(fl(outer,P([-1.02,wy-.065,.02],[1.02,wy-.065,.02],[1.04,wy-.012,.02],[-1.04,wy-.012,.02]),-.012,.004,.004),.007,{limit:()=>.12}))
 // Mirrors: main glass over a wide-angle glass on two arms.
 const mir=(x,y,z,w,h,d)=>IP(.05,2.6,box(x,y,z,w,h,d,.008),field((X,Y,Z)=>-(Z-z)-d*.5+.42*((X-x)/w)**2*w*.4+.16*((Y-y)/h)**2*h*.25,[x-w,y-h,z-d,x+w,y+h,z+d]))
 const x=1.478,mz=-1.20,top=[x,k===1?2.585:2.62 ,mz,.262,.452,.088],low=[x,k===1?2.225:2.262,mz,.262,.232,.088],hol=c=>box(c[0],c[1],c[2]+.052,c[3]-.026,c[4]-.026,.05,.02),toe=g=>place(place(g,-x,0,-mz),x,0,mz,euler(0,-TOE,0))
 m.add('mirrorR','plastic',toe(solid(D(U(mir(...top),mir(...low)),.004,hol(top),hol(low)),.0065,{err:.0007})),pipe(curve([[1.16,2.96,-1.12],[1.30,2.99,-1.18],[1.44,2.97,-1.235],[1.475,2.90,-1.24],[1.475,2.78,-1.235]],6),.021,10,{squash:.7}),pipe(curve([[1.22,2.05,-1.18],[1.34,2.03,-1.21],[1.45,2.06,-1.235],[1.475,2.13,-1.24],[1.475,2.24,-1.235]],6),.021,10,{squash:.7}))
 for(const c of [top,low]){const w=c[3]-.03,h=c[4]-.03,g=solid(prism('z',round([[-w/2,-h/2,.03],[w/2,-h/2,.03],[w/2,h/2,.03],[-w/2,h/2,.03]],5),-.004,.004,.001),.008);m.add('mirrorR','mirror',toe(place(g,c[0],c[1],c[2]+.029)))}
 m.add('mirrorR','turnr',toe(block(x+.10,top[1]-.15,mz-.049,.04,.10,.012,.004)))
 for(const p of m.parts.filter(p=>p.group==='mirrorR'))m.add('mirrorL',p.mat==='turnr'?'turnl':p.mat,mirrored(p))
 // Kerb mirror over the passenger door and the front view mirror.
 m.add('cab','plastic',solid(U(ell(1.30,3.06,-.45,.10,.075,.14),cap([1.14,3.08,-.45],[1.28,3.08,-.45],.02)),.007),solid(U(ell(.86,3.07,-1.53,.10,.07,.055),cap([.86,3.09,-1.50],[.80,3.17,-1.18],.014)),.006))
 // Roof lamps and beacons are options of the garage.
 const zf=[-.60,-.42,-.30][k],yf=R(zf)
 m.add('lamps','alu',pipe(curve([[-.98,R(zf+.2)-.03,zf+.18],[-.96,yf+.02,zf],[-.86,yf+.055,zf-.01],[0,yf+.065,zf-.01],[.86,yf+.055,zf-.01],[.96,yf+.02,zf],[.98,R(zf+.2)-.03,zf+.18]],6),.022,10))
 for(const x of [.24,.68]){const c=[x,yf+.155,zf-.01];m.add('lamps','plastic',pair(revolve([[-.052,.098],[-.045,.106],[.02,.098],[.07,.06],[.075,.001]],30,'z',c)));m.add('lamps','bowl',pair(revolve([[.012,.001],[.012,.03],[-.01,.08],[-.040,.098]],30,'z',c)));m.add('lamps','led',pair(revolve([[-.046,.0005],[-.047,.05],[-.042,.098]],30,'z',c)));m.add('lamps','frame',pair(block(x,yf+.075,zf,.03,.07,.03,.005)))}
 const bx=.80,bz=.15,by=R(bz)-.055*bx*bx-.02;m.add('beacon','plastic',pair(revolve([[by-.02,.095],[by+.03,.092],[by+.035,.07]],28,'y',[bx,0,bz])));m.add('beacon','beacon',pair(revolve([[by+.03,.072],[by+.13,.066],[by+.150,.045],[by+.154,.001]],28,'y',[bx,0,bz])))
}
export function inside(m,k,S0=shells(k)){
 const g='inside',{outer}=S0,seat=x=>U(S(.05,rbox(x,1.72,.02,.50,.14,.50,.05,.06),rbox(x,2.12,.27,.48,.72,.13,.055,-.16),rbox(x,2.60,.36,.28,.20,.10,.045,-.12)),box(x,1.56,.05,.36,.22,.36,.03))
 m.add(g,'fabric',solid(U(seat(-.58),seat(.58)),.016,{err:.002}))
 m.add(g,'trim',solid(I(.05,off(outer,-.055),U(I(.06,box(0,1.95,-1.12,2.6,.80,.62,.02),field((x,y,z)=>y-2.33+.10*max(0,z+1.0),[-1.3,1.5,-1.5,1.3,2.5,-.7])),box(0,1.46,0,2.6,.06,2.6,.01))),.02,{err:.002}))
 m.add(g,'fabric',solid(I(.02,off(outer,-.052),U(box(0,2.6,.95,2.6,2.4,.06,.02),box(0,3.02,-.55,2.6,.05,1.2,.02),both(box(1.16,1.75,-.40,.08,.62,1.4,.03)))),.02,{err:.002}))
 m.add(g,'plastic',place(join([revolve([[-.017,.225],[0,.243],[.017,.225],[0,.207],[-.017,.225]],36,'z'),pipe([[-.21,0,0],[.21,0,0]],.02,8),pipe([[0,0,.02],[0,-.04,-.25]],.035,10)]),-.58,2.31,-.80,euler(-.60,0,0)))
 // The driver.
 const p=-.58,torso=S(.07,ell(p,2.12,.10,.205,.28,.13),ell(p,2.36,.09,.225,.11,.105),ell(p,1.86,.05,.18,.12,.17)),arm=s=>S(.04,cap([p+s*.20,2.37,.08],[p+s*.27,2.13,-.18],.058,.050),cap([p+s*.27,2.13,-.18],[p+s*.225,2.25,-.60],.047,.038)),leg=s=>S(.04,cap([p+s*.10,1.82,-.02],[p+s*.15,1.86,-.48],.085,.068),cap([p+s*.15,1.86,-.48],[p+s*.15,1.50,-.80],.062,.050))
 m.add(g,'cloth',solid(U(torso,arm(-1),arm(1),leg(-1),leg(1)),.012,{err:.0015}))
 m.add(g,'skin',solid(S(.03,ell(p,2.66,.03,.076,.108,.094),ell(p,2.60,.0,.052,.055,.06),cap([p,2.44,.08],[p,2.58,.05],.052),ell(p,2.64,-.062,.014,.026,.022)),.006,{err:.0007}),...[-1,1].map(s=>solid(ell(p+s*.222,2.285,-.64,.045,.05,.055),.01)))
 m.add(g,'hair',solid(D(ell(p,2.69,.045,.088,.098,.103),.004,box(p,2.60,-.06,.3,.17,.14,.02)),.007,{err:.0008}))
}
