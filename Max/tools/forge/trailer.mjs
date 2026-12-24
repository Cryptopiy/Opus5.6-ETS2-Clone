// Four semitrailers. Origin: kingpin on the road plane, +Z towards the rear doors.
import {box,rbox,ball,ell,cap,cyl,torus,prism,field,round,smooth,bell,curve,U,S,I,IP,D,both,off,rmax} from './sdf.mjs'
import {solid,patch,pair,mirrored,revolve,pipe,block,place,euler,join,flip} from './mesh.mjs'
import {P,lerp,cell,ART,inset} from './base.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt,floor,exp}=Math
export const AXLES=[6.99,8.30,9.61],FRONT=-1.55,REAR=[12.05,11.25,10.92,12.05]
const across=(a,b,n)=>Array.from({length:n},(_,i)=>lerp(a,b,i/(n-1)))
// Sheet from a position function; normals come from neighbours.
export function sheet(f,nu,nv,{uv=null,back=false}={}){
 const p=[],n=[],i=[],u=[],e=1e-3;for(let b=0;b<=nv;b++)for(let a=0;a<=nu;a++){const s=a/nu,t=b/nv,q=f(s,t),x=f(s+e,t),y=f(s-e,t),z=f(s,t+e),w=f(s,t-e),A=[0,1,2].map(k=>x[k]-y[k]),B=[0,1,2].map(k=>z[k]-w[k]),N=[A[1]*B[2]-A[2]*B[1],A[2]*B[0]-A[0]*B[2],A[0]*B[1]-A[1]*B[0]],l=hypot(...N)||1;p.push(...q);n.push(...N.map(v=>v/l));if(uv)u.push(uv[0]+(uv[2]-uv[0])*s,uv[1]+(uv[3]-uv[1])*t);if(a&&b){const k=b*(nu+1)+a,c=k-nu-1;i.push(c-1,c,k,c-1,k,k-1)}}
 const m={pos:Float32Array.from(p),nor:Float32Array.from(n),idx:Uint32Array.from(i),...(uv?{uv:Float32Array.from(u)}:{})};return back?flip(m):m
}
// Folded steel wall: the profile is a list of [along, depth]; every facet is flat.
function folded(pr,at,lo,hi){
 const p=[],n=[],i=[],H=hi-lo,rows=[lo,lo+min(.05,H*.1),...across(lo+H*.18,hi-H*.18,4),hi-min(.05,H*.1),hi];for(let r=1;r<rows.length;r++)for(let k=1;k<pr.length;k++){const a=rows[r-1],b=rows[r],q=[at(pr[k-1],a),at(pr[k],a),at(pr[k],b),at(pr[k-1],b)],A=[0,1,2].map(j=>q[1][j]-q[0][j]),B=[0,1,2].map(j=>q[3][j]-q[0][j]),N=[A[1]*B[2]-A[2]*B[1],A[2]*B[0]-A[0]*B[2],A[0]*B[1]-A[1]*B[0]],l=hypot(...N),c=p.length/3;for(const v of q){p.push(...v);n.push(...N.map(v=>v/l))}i.push(c,c+1,c+2,c,c+2,c+3)}
 return {pos:Float32Array.from(p),nor:Float32Array.from(n),idx:Uint32Array.from(i)}
}
const waves=(a,b,pitch,depth)=>{const n=Math.round((b-a)/pitch),q=(b-a)/n,o=[[a,0]];for(let i=0;i<n;i++){const s=a+i*q;o.push([s+q*.25,0],[s+q*.41,depth],[s+q*.75,depth],[s+q*.91,0])}o.push([b,0]);return o}
export function frame(m,k){
 const g='frame',rear=REAR[k],mat=['frame','frame','marine','blue'][k]??'frame',low=k===3,T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c)
 const beam=(y0,y1,z0,z1,x=.50)=>pair(join([T(x-.008,x+.008,y0,y1,z0,z1,.002),T(x-.075,x+.075,y1-.014,y1,z0,z1,.003),T(x-.075,x+.075,y0,y0+.014,z0,z1,.003)]))
 // Main beams with a gooseneck.
 m.add(g,mat,beam(1.05,1.185,-1.42,2.25))
 if(low)m.add(g,mat,beam(.62,.835,2.45,6.10),beam(.86,1.185,6.0,rear-.05),pair(T(.42,.58,.62,1.185,2.22,2.50,.01)),pair(T(.42,.58,.62,1.185,5.92,6.14,.01)));else m.add(g,mat,beam(.82,1.185,2.75,rear-.05),pair(solid(prism('x',[[2.20,1.05],[2.78,.82],[2.78,1.185],[2.20,1.185]],.492,.508,.002),.02)),pair(solid(prism('x',[[2.18,1.05],[2.80,.82],[2.80,.834],[2.18,1.064]],.43,.57,.002),.01)))
 m.add(g,mat,T(-.62,.62,1.172,1.190,-1.45,1.05,.003),revolve([[1.06,.001],[1.06,.036],[1.09,.036],[1.09,.045],[1.18,.045]].reverse(),20,'y',[0,0,0]))
 for(const z of across(-1.3,rear-.25,14)){const y=low&&z>2.5&&z<5.95?.835:1.185;m.add(g,mat,T(-1.20,1.20,y-.105,y-.090,z-.03,z+.03,.002),T(-1.20,1.20,y-.10,y-.004,z-.004,z+.004,.001))}
 // Landing legs with crank and feet.
 m.add(g,'frame',pair(join([T(.80,.92,.52,1.12,2.46,2.58,.01),T(.815,.905,.20,.60,2.475,2.565,.006),T(.74,.98,.165,.195,2.38,2.66,.01),T(.835,.885,.19,.23,2.50,2.54,.004),pipe([[.80,.70,2.52],[.48,1.04,3.30]],.022,8),pipe([[.80,.92,2.52],[.55,1.06,2.52]],.03,8)])),pipe([[.92,.86,2.52],[1.10,.86,2.52],[1.10,.62,2.52],[1.17,.62,2.52]],.012,8),pipe([[-.86,.98,2.52],[.86,.98,2.52]],.018,8))
 // Tridem: tubes, hangers, bellows, chambers, dampers.
 for(const z of AXLES){m.add(g,'frame',pipe([[-.98,.522,z],[.98,.522,z]],.068,14),pair(join([solid(prism('x',[[z-.62,.86],[z-.44,.86],[z-.42,.52],[z-.54,.46],[z-.62,.58]],.44,.56,.006),.018),T(.455,.545,.545,.60,z-.52,z+.44,.01),pipe([[.60,.56,z+.10],[.60,.90,z-.30]],.026,10),pipe([[.72,.60,z-.16],[.72,.60,z-.36]],.075,14)])));m.add(g,'rubber',pair(revolve([[.60,.085],[.63,.115],[.69,.12],[.75,.12],[.80,.11],[.82,.08]],20,'y',[.50,0,z+.36])))}
 // Reservoirs, tool box, pallet rack.
 m.add(g,'frame',...[5.35,5.62].map(z=>revolve([[-.62,.001],[-.60,.07],[-.55,.115],[.55,.115],[.60,.07],[.62,.001]],22,'x',[0,.66,z])))
 if(!low){m.add(g,'plastic',solid(IP(.03,2.4,box(.90,.72,4.02,.62,.60,.95,.004),field((x,y,z)=>-1,[-9,-9,-9,9,9,9])),.016),T(1.20,1.215,.50,.94,3.60,4.44,.01));m.add(g,'steel',...[3.78,4.26].map(z=>T(1.21,1.232,.80,.90,z-.02,z+.02,.004)))}
 // Side protection: closed panels on the curtain trailer, two rails on the rest.
 const g0=low?2.95:k===0?2.86:2.95,g1=6.22
 if(k===0){m.add(g,'panel',pair(solid(IP(.02,2.4,field((x,y,z)=>max(abs(x-1.232)-.016,abs(y-.70)-.265+.0*z,abs(z-4.54)-1.66),[1.19,.40,2.85,1.27,1.0,6.24]),field((x,y,z)=>x-1.248+.006*bell(y-.70,.012)+.05*smooth(.52,.42,y),[1.19,.40,2.85,1.27,1.0,6.24])),.011)));m.add(g,'plastic',pair(T(1.205,1.235,.36,.445,2.92,6.16,.006)));m.add(g,'gap',pair(join([3.96,5.08].map(z=>T(1.2475,1.2495,.45,.955,z-.003,z+.003,.0005)))))}
 else m.add(g,'alu',pair(join([.52,.82].map(y=>T(1.215,1.24,y-.055,y+.055,g0,g1,.006)))));
 m.add(g,'frame',pair(join(across(g0+.25,g1-.25,3).map(z=>T(1.17,1.212,.44,low&&z<6?.80:1.14,z-.03,z+.03,.004)))))
 // Mudguards and flaps.
 const guard=(z,r0,a,b,x0,x1)=>pair(solid(field((x,y,Z)=>{const r=hypot(y-.522,Z-z),t=Math.atan2(Z-z,y-.522);return rmax(rmax(max(r-r0-.010,r0-r),abs(x-(x0+x1)/2)-(x1-x0)/2,.004),max(a-t,t-b)*r,.006)},[x0,.3,z-r0-.02,x1,.54+r0,z+r0+.02]),.009,{err:.001}))
 if(k===1)for(const z of AXLES)m.add(g,'plastic',guard(z,.590,-1.30,1.30,.83,1.262));else for(const [i,z] of AXLES.entries())m.add(g,'plastic',guard(z,.585,i?-.42:-1.18,i===2?1.18:.42,.84,1.255))
 m.add(g,'rubber',pair(block(1.05,.42,AXLES[2]+.70,.42,.46,.012,.004)),pair(block(1.05,.44,AXLES[0]-.68,.42,.36,.010,.004)))
 // Rear frame, lamp clusters, bumper.
 const rz=rear
 m.add(g,k===2?'marine':'frame',T(-1.26,1.26,1.03,1.20,rz-.10,rz-.005,.012));m.add(g,'plastic',T(-1.22,1.22,.655,.905,rz-.11,rz-.045,.018),pair(T(.55,.67,.45,1.05,rz-.30,rz-.12,.01)));m.add(g,'alu',T(-1.245,1.245,.415,.565,rz-.10,rz-.055,.012));m.add(g,'plastic',pair(T(1.20,1.255,.41,.57,rz-.104,rz-.050,.012)))
 const lamp=(s,x,mat,r)=>m.add(g,mat,revolve([[rz-.036,.001],[rz-.036,r*.6],[rz-.040,r*.9],[rz-.050,r]].map(([a,b])=>[a,b]).reverse(),24,'z',[s*x,.78,0]))
 for(const s of [-1,1]){m.add(g,'gloss',place(solid(box(0,0,0,.50,.165,.05,.03),.007),s*.93,.78,rz-.068));lamp(s,1.095,s>0?'turnr':'turnl',.058);lamp(s,.965,'stop',.058);lamp(s,.835,'stop',.058);m.add(g,'back',T(Math.min(s*.72,s*.775),Math.max(s*.72,s*.775),.74,.82,rz-.045,rz-.036,.004));m.add(g,'reflex',T(Math.min(s*.70,s*1.17),Math.max(s*.70,s*1.17),.700,.712,rz-.045,rz-.0355,.001))
  m.add(g,'rubber',pipe([[s*1.22,1.0,rz-.08],[s*1.29,.98,rz-.08]],.012,8));m.add(g,'plastic',rboxM(s*1.305,.98,rz-.08,.045,.085,.06));m.add(g,'stop',T(Math.min(s*1.285,s*1.325),Math.max(s*1.285,s*1.325),.945,1.015,rz-.055,rz-.047,.004));m.add(g,'marker',T(Math.min(s*1.285,s*1.325),Math.max(s*1.285,s*1.325),.945,1.015,rz-.113,rz-.105,.004))
  m.add(g,'rubber',T(Math.min(s*1.04,s*1.22),Math.max(s*1.04,s*1.22),1.055,1.175,rz-.01,rz+.05,.02))}
 m.add(g,'white',patch(null,(u,v)=>[.26*(2*u-1),.785+.112*(v-.5),rz-.0405],2,1,0,{uv:cell(ART.plateT)}));m.add(g,'plastic',pair(T(.27,.30,.74,.83,rz-.046,rz-.030,.004)))
 // Side marker lamps and reflectors.
 for(const z of across(-1.0,rear-.8,6)){const y=low&&z>2.5&&z<5.95?.80:1.115;m.add(g,'amber',pair(T(1.255,1.272,y-.02,y+.02,z-.055,z+.055,.004)))}
}
const rboxM=(x,y,z,w,h,d)=>block(x,y,z,w,h,d,.012)
export function load(m,k){return [curtain,tanker,container,deck][k](m)}
function doorSet(m,x0,x1,y0,y1,z,mat,o={}){
 // One leaf: panel, hinges, lock rods with cams and handles.
 const g='load',T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c)
 for(const s of [-1,1]){const S=(a,b,...r)=>s>0?T(a,b,...r):T(-b,-a,...r)
  m.add(g,mat,S(x0,x1,y0,y1,z-.045,z,.008));m.add(g,'rubber',S(x0-.004,x0+.018,y0,y1,z-.02,z+.004,.004))
  for(const y of across(y0+.18,y1-.18,4))m.add(g,'steel',S(x1-.17,x1+.050,y-.035,y+.035,z-.004,z+.014,.005),pipe([[s*(x1+.045),y-.055,z+.006],[s*(x1+.045),y+.055,z+.006]],.014,10))
  for(const x of o.rods){m.add(g,'steel',pipe([[s*x,y0-.055,z+.036],[s*x,y1+.055,z+.036]],.0155,10));for(const y of [y0+.10,y0+.75,(y0+y1)/2+.2,y1-.35,y1-.08])m.add(g,'steel',S(x-.032,x+.032,y-.022,y+.022,z,z+.055,.006));for(const y of [y0-.045,y1+.045])m.add(g,'steel',S(x-.045,x+.03,y-.022,y+.022,z-.03,z+.06,.006))
   const hy=y0+(o.handle??.42);m.add(g,'steel',S(x+.0,x+.40,hy-.014,hy+.014,z+.040,z+.054,.004),S(x-.028,x+.028,hy-.035,hy+.035,z+.02,z+.058,.006));m.add(g,'plastic',S(x+.30,x+.36,hy-.045,hy+.045,z,z+.060,.008))}}
}
function curtain(m){
 const g='load',T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c),z0=FRONT,z1=REAR[0]-.03,X=1.262,pitch=.561,n=Math.round((z1-z0-.3)/pitch),posts=across(z0+2.2,z1-2.2,5)
 const wrinkle=(z,y)=>{
  let d=.0;for(const p of posts)d+=.011*bell(z-p,.085);const u=((z-z0-.15)/pitch)%1,s=min(u,1-u)*pitch,low=smooth(2.05,1.36,y),top=smooth(3.55,3.88,y)
  d+=-.026*bell(s,.05)*low**1.5+.017*(1-bell(s,.16))*low;for(const h of [1.95,2.45,2.95,3.42])d+=.0060*bell(y-h,.03)
  // Creases run from every strap up and to the side.
  d+=.0062*low*sin((s*2.2-(y-1.33)*1.5)*13.)*smooth(2.35,1.45,y)
  d+=.016*sin(z*1.31+y*.7)*sin(y*1.9+z*.23)+.0085*sin(z*3.7-y*1.3)*low+.0085*sin(z*2.3+y*2.9)*sin(z*.9-y*1.7)+.0036*sin(z*11.3+sin(y*3.)*1.7)*low+.0020*sin(z*17.+1.3*sin(y*5))*top+.0016*sin(z*7.7+y*9.1)*(1-low)*.6
  return d}
 const at=(z,y,o=0)=>[X+wrinkle(z,y)+o-.010*smooth(1.42,1.33,y),y-(.006*(1-bell((((z-z0-.15)/pitch)%1-.5)*pitch,.18)))*smooth(1.5,1.3,y),z]
 m.add(g,'tarp',pair(sheet((u,v)=>at(lerp(z1,z0,u),lerp(1.325,3.905,v**1.12)),420,34)))
 // Welded joints between the lengths of cloth.
 for(let i=0;i<n;i++){const z=z0+.15+(i+.5)*(z1-z0-.3)/n;m.add(g,'tarpw',pair(sheet((u,v)=>at(z+.019*(1-2*u),lerp(1.335,3.895,v),.0016),1,30)))}
 for(const s of [-1,1])m.add(g,'white',sheet((u,v)=>{const q=at(s>0?lerp(7.9,2.6,u):lerp(2.6,7.9,u),lerp(2.18,3.32,v),.0022);return [s*q[0],q[1],q[2]]},130,18,{uv:cell(ART.company)}))
 // Straps with ratchet buckles hooked under the rail.
 for(let i=0;i<=n;i++){const z=z0+.15+i*(z1-z0-.3)/n;m.add(g,'plastic',pair(sheet((u,v)=>{const q=at(z+.024*(1-2*u),lerp(1.215,1.70,v),.0045);return q},1,7)));m.add(g,'steel',pair(join([T(1.262,1.284,1.40,1.475,z-.030,z+.030,.004),T(1.270,1.292,1.445,1.460,z-.042,z+.042,.004),T(1.245,1.275,1.198,1.222,z-.026,z+.026,.004)])));m.add(g,'plastic',pair(T(1.262,1.274,1.31,1.345,z-.034,z+.034,.004)))}
 // Aluminium rails, roof sheet, headboard.
 m.add(g,'alu',pair(T(1.19,1.268,3.90,4.0,z0,z1,.02)),pair(T(1.20,1.262,1.185,1.285,z0,z1,.010)));m.add(g,'white',sheet((u,v)=>{const x=lerp(-1.2,1.2,u),z=lerp(z0+.02,z1,v);return [x,3.992+.018*(1-(x/1.2)**2)-.006*abs(sin((z-z0)*PI/.68))*(1-(x/1.2)**4),z]},14,120,{back:true}))
 m.add(g,'plank',T(-1.2,1.2,1.19,1.225,z0,z1,.004))
 m.add(g,'panel',T(-1.20,1.20,1.20,3.95,z0-.012,z0+.03,.006));m.add(g,'alu',pair(solid(IP(.05,2.3,box(1.225,2.60,z0+.03,.085,2.82,.10,.004),field((x,y,z)=>-1,[-9,-9,-9,9,9,9])),.012)),T(-1.25,1.25,3.92,4.0,z0-.015,z0+.08,.02),...across(-.9,.9,5).map(x=>T(x-.02,x+.02,1.25,3.9,z0-.026,z0-.010,.006)))
 m.add(g,'plastic',T(-.34,.34,1.38,1.60,z0-.05,z0-.012,.012));m.add(g,'red',revolve([[z0-.10,.001],[z0-.10,.028],[z0-.05,.030]],16,'z',[.12,1.49,0]));m.add(g,'yellow',revolve([[z0-.10,.001],[z0-.10,.028],[z0-.05,.030]],16,'z',[-.12,1.49,0]))
 // Rear portal.
 const zr=z1+.03;m.add(g,'alu',pair(T(1.185,1.272,1.19,4.0,zr-.10,zr+.004,.014)),T(-1.27,1.27,3.86,4.0,zr-.10,zr+.004,.014))
 doorSet(m,.012,1.170,1.235,3.845,zr+.012,'panel',{rods:[.085],handle:.46})
 // Contour marking and plates.
 const tape=[];for(const s of [-1,1]){for(let i=0;i<9;i++)tape.push(T(Math.min(s*1.108,s*1.158),Math.max(s*1.108,s*1.158),1.29+i*.279,1.29+i*.279+.262,zr+.0115,zr+.0145,.0008));for(const y of [1.262,3.765])for(let i=0;i<4;i++){const a=.05+i*.272;tape.push(T(Math.min(s*a,s*(a+.258)),Math.max(s*a,s*(a+.258)),y,y+.05,zr+.0115,zr+.0145,.0008))}}
 m.add(g,'reflex',tape);for(const s of [-1,1]){const a=Math.min(s*.93,s*1.07),b=Math.max(s*.93,s*1.07);m.add(g,'reflex',T(a,b,1.42,1.99,zr+.012,zr+.018,.002));m.add(g,'reflexy',T(a+.022,b-.022,1.445,1.965,zr+.0165,zr+.0195,.001))}
 m.add(g,'white',patch(null,(u,v)=>[-.62+.24*(u-.5),1.62+.24*(v-.5),zr+.0135],1,1,0,{uv:cell(ART.speed)}),patch(null,(u,v)=>[.55+.20*(u-.5),1.60+.24*(v-.5),zr+.0135],1,1,0,{uv:cell(ART.eco)}),patch(null,(u,v)=>[-.60+.62*(u-.5),3.30+.22*(v-.5),zr+.0135],1,1,0,{uv:cell(ART.brand)}))
 m.add(g,'stop',pair(T(.92,1.06,3.905,3.935,zr+.004,zr+.016,.004)),T(-.07,.07,3.905,3.935,zr+.004,zr+.016,.004))
}
function tanker(m){
 const g='load',T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c),cy=2.40,ry=1.075,rx=1.225,z0=-1.34,z1=10.95,oval=q=>place(q,0,cy,0,null,[rx/ry,1,1])
 const prof=[[z0-.285,.001],[z0-.28,.20],[z0-.262,.45],[z0-.215,.72],[z0-.15,.90],[z0-.07,1.02],[z0,ry-.012],[z0+.006,ry+.012],[z0+.05,ry+.012],[z0+.056,ry]];const seams=across(z0+1.5,z1-1.5,7);for(const s of seams)prof.push([s-.045,ry],[s-.042,ry+.007],[s+.042,ry+.007],[s+.045,ry]);prof.push([z1-.056,ry],[z1-.05,ry+.012],[z1-.006,ry+.012],[z1,ry-.012],[z1+.05,1.02],[z1+.10,.90],[z1+.145,.72],[z1+.175,.45],[z1+.188,.20],[z1+.192,.001])
 m.add(g,'tank',oval(revolve(prof,96,'z')))
 // Cradles, side tubes, hose pipe.
 for(const z of [-.7,1.4,3.4,5.4,7.6,10.2])m.add(g,'frame',solid(D(prism('z',P([-.66,1.18,.02],[.66,1.18,.02],[1.02,1.72,.06],[-1.02,1.72,.06]),z-.055,z+.055,.004),.004,field((x,y,Z)=>hypot(x*ry/rx,y-cy)-ry,[-2,0,z-1,2,4,z+1])),.013))
 m.add(g,'alu',pair(revolve([[.9,.001],[.9,.095],[1.0,.100],[8.9,.100],[9.0,.095],[9.0,.001]],24,'z',[1.09,1.385,0])),pair(join(across(1.6,8.4,5).map(z=>revolve([[z-.03,.105],[z+.03,.105]],24,'z',[1.09,1.385,0])))));m.add(g,'plastic',pair(revolve([[9.0,.104],[9.10,.104],[9.11,.09],[9.11,.001]],24,'z',[1.09,1.385,0])))
 // Walkway, domes, rails.
 const top=cy+ry;m.add(g,'alu',T(.10,.62,top-.004,top+.016,-.6,9.9,.004),...across(-.4,9.7,30).map(z=>T(.12,.60,top+.016,top+.024,z-.012,z+.012,.002)),pipe([[-.62,top+.055,-.8],[-.62,top+.055,10.1]],.02,8),pipe([[.66,top+.055,-.8],[.66,top+.055,10.1]],.02,8))
 for(const z of [1.0,3.7,6.4,9.0]){m.add(g,'alu',revolve([[top-.10,.27],[top+.085,.27],[top+.09,.255]],36,'y',[-.26,0,z]),revolve([[top+.085,.285],[top+.115,.285],[top+.135,.24],[top+.150,.10],[top+.152,.001]],36,'y',[-.26,0,z]));m.add(g,'steel',...Array.from({length:6},(_,i)=>{const a=i*PI/3+.3;return pipe([[-.26+.27*cos(a),top+.02,z+.27*sin(a)],[-.26+.30*cos(a),top+.165,z+.30*sin(a)]],.012,6)}),pipe([[-.42,top+.17,z],[-.10,top+.17,z]],.014,8))}
 const rail=[];for(const z of across(-.7,10.0,9))rail.push(pipe([[.66,top+.05,z],[.66,top+.36,z]],.013,6));rail.push(pipe([[.66,top+.36,-.7],[.66,top+.36,10.0]],.017,8),pipe([[.66,top+.21,-.7],[.66,top+.21,10.0]],.012,6));m.add(g,'alu',rail)
 // Rear end: ladder, cabinet, conspicuity ring, danger plates.
 const lx=-.36,L=[];for(const s of [-1,1])L.push(pipe(curve([[lx+s*.19,.98,11.20],[lx+s*.19,2.6,11.235],[lx+s*.19,top-.12,11.20],[lx+s*.19,top+.14,11.02],[lx+s*.19,top+.16,10.4]],7),.019,10));for(let i=0;i<9;i++)L.push(pipe([[lx-.19,1.12+i*.27,11.20+.03*sin(i/8*PI)],[lx+.19,1.12+i*.27,11.20+.03*sin(i/8*PI)]],.014,8));m.add(g,'alu',L)
 const ring=[];for(let i=0;i<30;i++){const a=(i+.5)/30*2*PI;ring.push(place(block(0,0,0,.05,.165,.004,.001),1.10*cos(a)*rx/ry*.955,cy+1.015*sin(a),z1+.056,euler(0,0,a)))}m.add(g,'reflex',ring)
 m.add(g,'alu',solid(IP(.03,2.4,box(.62,1.05,10.78,.95,.62,.52,.004),field((x,y,z)=>-1,[-9,-9,-9,9,9,9])),.015));m.add(g,'gap',T(.17,1.07,1.045,1.050,11.041,11.043,.0005));m.add(g,'steel',T(.56,.68,1.10,1.13,11.04,11.06,.004))
 m.add(g,'white',patch(null,(u,v)=>{const a=u-.5,b=v-.5,c=.30,x=.42,y=1.86;return [x+c*(a-b)*.7071,y+c*(a+b)*.7071,z1+.170]},1,1,0,{uv:cell(ART.fire)}),patch(null,(u,v)=>{const a=u-.5,b=v-.5,c=.26,x=.80,y=1.86;return [x+c*(a-b)*.7071,y+c*(a+b)*.7071,z1+.150]},1,1,0,{uv:cell(ART.eco)}),patch(null,(u,v)=>[.30+.40*(u-.5),1.42+.30*(v-.5),z1+.130],1,1,0,{uv:cell(ART.data)}),patch(null,(u,v)=>[-.80+.24*(u-.5),1.62+.24*(v-.5),z1+.140],1,1,0,{uv:cell(ART.speed)}),patch(null,(u,v)=>[.52+.80*(u-.5),2.62+.24*(v-.5),z1+.186],1,1,0,{uv:cell(ART.brand)}))
 m.add(g,'plastic',pair(T(.98,1.24,1.02,1.20,10.98,11.2,.02)));m.add(g,'reflex',pair(T(.80,1.24,1.215,1.36,11.195,11.205,.002)));m.add(g,'reflexy',pair(T(.84,1.20,1.24,1.335,11.203,11.209,.002)))
 for(const s of [-1,1])m.add(g,'white',sheet((u,v)=>{const a=lerp(-.36,.12,v),z=s>0?lerp(7.4,4.0,u):lerp(4.0,7.4,u);return [s*(rx+.011)*cos(a),cy+(ry+.011)*sin(a),z]},8,8,{uv:cell(ART.company)}))
}
function container(m){
 const g='load',T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c),z0=-1.42,z1=z0+12.19,y0=1.215,y1=y0+2.70,X=1.219
 // Rails, posts, castings.
 m.add(g,'marine',pair(T(X-.06,X,y0,y0+.16,z0+.1,z1-.1,.006)),pair(T(X-.06,X,y1-.075,y1-.012,z0+.1,z1-.1,.008)),pair(T(X-.10,X,y0+.1,y1-.1,z0,z0+.09,.012)),pair(T(X-.11,X,y0+.1,y1-.1,z1-.10,z1-.004,.012)),T(-X+.1,X-.1,y1-.12,y1-.012,z0,z0+.08,.01),T(-X+.1,X-.1,y1-.13,y1-.012,z1-.08,z1-.004,.01),T(-X+.1,X-.1,y0,y0+.13,z0,z0+.08,.01),T(-X+.1,X-.1,y0+.01,y0+.12,z1-.08,z1-.004,.01))
 for(const y of [y0,y1-.118])for(const z of [z0-.004,z1-.174]){const c=D(box(X-.079,y+.059,z+.089,.166,.122,.180,.008),.003,cyl([X-.2,y+.059,z+.089],[X+.1,y+.059,z+.089],.034),cyl([X-.081,y+.059,z-.1],[X-.081,y+.059,z+.3],.030),cyl([X-.081,y-.1,z+.089],[X-.081,y+.3,z+.089],.034));m.add(g,'marine',pair(solid(c,.008)))}
 // Corrugated walls and roof.
 const w=waves(z0+.09,z1-.10,.276,.036);m.add(g,'marine',pair(folded(w.map(([a,d])=>[z1+z0-.01-a,d]),([z,d],y)=>[X-.008-d,y,z],y0+.15,y1-.07)))
 const f=waves(-X+.1,X-.1,.25,.040);m.add(g,'marine',folded(f.map(([a,d])=>[-a,d]),([x,d],y)=>[x,y,z0+.012+d],y0+.12,y1-.11));const r=waves(z0+.08,z1-.08,.209,.009);m.add(g,'marine',folded(r.map(([z,d])=>[z,d]),([z,d],x)=>[x,y1-.018-d,z],-X+.05,X-.05))
 // Doors: two leaves with pressed panels.
 const zr=z1;for(const s of [-1,1])for(let i=0;i<4;i++){const a=s>0?[.09,1.06]:[-1.06,-.09],y=y0+.30+i*.585;m.add(g,'marine',solid(IP(.03,2.2,box((a[0]+a[1])/2,y+.22,zr-.012,a[1]-a[0],.44,.05,.004),field((x,Y,z)=>-1,[-9,-9,-9,9,9,9])),.014))}
 doorSet(m,.010,1.125,y0+.115,y1-.12,zr,'marine',{rods:[.23,.80],handle:.62})
 m.add(g,'rubber',T(-1.13,1.13,y0+.104,y0+.120,zr-.03,zr+.004,.003),T(-1.13,1.13,y1-.124,y1-.108,zr-.03,zr+.004,.003))
 const D2=(id,x,y,w,h,z=zr+.0165)=>m.add(g,'white',patch(null,(u,v)=>[x+w*(u-.5),y+h*(v-.5),z],1,1,0,{uv:cell(id)}))
 D2(ART.unit,.54,y1-.42,.62,.34);D2(ART.data,.54,y1-1.06,.56,.36);D2(ART.caution,.52,y0+.92,.26,.26);D2(ART.speed,-.62,y0+.42,.22,.22);D2(ART.tir,-.52,y0+1.36,.30,.24)
 for(const s of [-1,1]){m.add(g,'white',patch(null,(u,v)=>[s*(X+.002),lerp(y0+1.18,y0+2.24,v),s>0?lerp(6.9,2.0,u):lerp(2.0,6.9,u)],1,1,0,{uv:cell(ART.company),away:[s,0,0]}),patch(null,(u,v)=>[s*(X+.002),lerp(y1-.62,y1-.20,v),s>0?lerp(z1-.25,z1-1.35,u):lerp(z1-1.35,z1-.25,u)],1,1,0,{uv:cell(ART.unit),away:[s,0,0]}))}
 // Twist locks on the skeletal chassis.
 m.add(g,'frame',...[z0+.09,3.9,z1-.09].map(z=>T(-1.2,1.2,1.10,1.21,z-.07,z+.07,.01)),pair(join([z0+.09,z1-.09].map(z=>T(1.13,1.262,1.13,1.215,z-.07,z+.07,.01)))));m.add(g,'reflex',pair(join(across(-.9,10.2,12).map(z=>T(1.262,1.2655,1.145,1.195,z-.20,z+.20,.001)))))
}
export const LOOSE=[]
export function blocks(){
 // Building blocks on pallets: a fixed stack and a loose top layer that can fly off in a crash.
 const fixed=[],loose=[],W=.39,H=.19,DZ=.245,stacks=[[-.05,1.262,5,1],[1.32,1.262,4,1],[7.05,1.262,5,0],[8.42,1.262,5,0],[9.79,1.262,4,0]]
 for(const [z,y,n,clay] of stacks)for(const s of [-1,1])for(let j=0;j<n;j++)for(let a=0;a<3;a++)for(let b=0;b<5;b++){const x=s*.60+(a-1)*(W+.004),q=[x,y+.150+H*(j+.5),z+(b-2)*(DZ+.004),clay,(a*7+b*3+j*5)%4];(j===n-1&&(a+b)%2===0?loose:fixed).push(q)}
 return {fixed,loose,stacks,size:[W,H,DZ]}
}
function deck(m){
 const g='load',T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c),rear=REAR[3]
 for(const [a,b,y] of [[FRONT,2.44,1.245],[2.50,5.94,.895],[6.0,rear-.05,1.245]]){for(let i=0;i<15;i++){const x=(i-7)*.158;m.add(g,(i*5+(a>0?3:0))%4<1?'wood':'plank',T(x-.0745,x+.0745,y-.045,y+.002*((i*7)%3),a+.03,b-.03,.005))}m.add(g,'blue',pair(T(1.19,1.262,y-.135,y+.012,a,b,.010)),T(-1.262,1.262,y-.135,y+.008,a,a+.05,.008),T(-1.262,1.262,y-.135,y+.008,b-.05,b,.008));for(const z of across(a+.35,b-.35,Math.round((b-a)/1.1)))m.add(g,'steel',pair(revolveRing(1.268,y-.075,z)))}
 m.add(g,'blue',T(-1.262,1.262,.76,1.245,2.44,2.50,.008),T(-1.262,1.262,.76,1.245,5.94,6.0,.008))
 // Headboard.
 m.add(g,'blue',pair(T(1.17,1.255,1.24,2.42,FRONT,FRONT+.08,.012)),T(-1.25,1.25,2.35,2.43,FRONT,FRONT+.08,.012),T(-.04,.04,1.24,2.4,FRONT,FRONT+.07,.01));m.add(g,'plank',...Array.from({length:7},(_,i)=>T(-1.18,1.18,1.27+i*.155,1.27+i*.155+.145,FRONT+.012,FRONT+.045,.006)))
 // Pallets with blocks, straps over every stack.
 const B=blocks(),[W,H,DZ]=B.size;const names=[['wine','red'],['panel','steel']];for(const [z,y,n,clay] of B.stacks){for(const s of [-1,1]){const x=s*.60;for(const a of [-.52,0,.52])m.add(g,'wood',T(x+a-.05,x+a+.05,y+.022,y+.118,z-.60,z+.60,.006));for(const b of [-.55,-.28,0,.28,.55])m.add(g,'plank',T(x-.60,x+.60,y+.118,y+.142,z+b-.05,z+b+.05,.004));for(const b of [-.55,0,.55])m.add(g,'plank',T(x-.60,x+.60,y,y+.022,z+b-.05,z+b+.05,.004))}
  const top=y+.150+n*H+.006,e=1.205;for(const dz of [-.32,.32])m.add(g,'strap',sheet((u,v)=>{const q=[[1.262,y-.06],[e,top-.05],[e-.03,top+.004],[0,top+.010],[-e+.03,top+.004],[-e,top-.05],[-1.262,y-.06]],t=v*6,i=max(0,min(5,floor(t))),f=t-i;return [lerp(q[i][0],q[i+1][0],f),lerp(q[i][1],q[i+1][1],f),z+dz+.024*(1-2*u)]},1,18,{back:true}));m.add(g,'steel',pair(join([-.32,.32].map(dz=>T(1.248,1.285,y+.14,y+.27,z+dz-.035,z+dz+.035,.006)))))}
 for(const [x,y,z,clay,t] of B.fixed)m.add(g,clay?(t%3?'brick0':'brick1'):(t%3?'block0':'block1'),block(x,y,z,W-.006,H-.004,DZ-.006,.006))
 // Two crates under tarpaulins, timber dunnage.
 for(const [z,h,w,d,s] of [[3.35,1.62,1.95,1.42,0],[4.98,1.16,2.05,1.50,3]]){const y=.905,f=box(0,y+.10+h/2,z,w,h,d,.05),hang=field((x,Y,Z)=>{const low=smooth(y+h*.55,y+.12,Y),a=Math.atan2(Z-z,x*.8),u=max(abs(x)-w/2,abs(Z-z)-d/2);return f.at(x,Y,Z)-.022-low*.035*(.5+.5*sin(a*17+s+sin(Y*4)*.6))-.010*sin(x*6.1+Z*4.3+s)*sin(Y*5.2)-.012*bell(((x*1.0+9.3)%.62)-.31,.05)*low+.030*(bell(Z-z-.36,.022)+bell(Z-z+.36,.022))*smooth(y+.15,y+.3,Y)},[-w/2-.12,y+.06,z-d/2-.12,w/2+.12,y+h+.2,z+d/2+.12],1.7)
  m.add(g,'canvas',solid(I(.01,hang,box(0,y+.09+h,z,4,h*2-.02,4,.002)),.021,{err:.0022}));for(const a of [-.36,.36])m.add(g,'strap',sheet((u,v)=>{const q=[[w/2+.055,y+.05],[w/2+.035,y+.08+h],[0,y+.118+h],[-w/2-.035,y+.08+h],[-w/2-.055,y+.05]],t=v*4,i=max(0,min(3,floor(t))),e=t-i;return [lerp(q[i][0],q[i+1][0],e),lerp(q[i][1],q[i+1][1],e)+.004,z+a+.022*(1-2*u)]},1,16,{back:true}));for(const x of [-.7,0,.7])m.add(g,'wood',T(x-.06,x+.06,y,y+.10,z-d/2-.08,z+d/2+.08,.008))}
 for(let i=0;i<7;i++)for(let j=0;j<3;j++)m.add(g,'wood',T(-1.02+i*.295,-1.02+i*.295+.27,1.255+j*.125,1.255+j*.125+.115,10.62,11.86,.008))
 m.add(g,'strap',...[10.95,11.5].map(z=>sheet((u,v)=>{const q=[[1.262,1.17],[1.06,1.62],[0,1.642],[-1.06,1.62],[-1.262,1.17]],t=v*4,i=max(0,min(3,floor(t))),e=t-i;return [lerp(q[i][0],q[i+1][0],e),lerp(q[i][1],q[i+1][1],e),z+.024*(1-2*u)]},1,16,{back:true})))
 // Hazard boards.
 for(const s of [-1,1])m.add(g,'white',patch(null,(u,v)=>[s*1.0+.40*(u-.5),1.44+.40*(v-.5),rear+.012],1,1,0,{uv:cell(s>0?ART.warnR:ART.warnL)}));m.add(g,'plastic',pair(T(.79,1.21,1.23,1.65,rear-.012,rear+.010,.006)))
}
function revolveRing(x,y,z){const p=[];for(let i=0;i<=14;i++){const a=i/14*PI*2;p.push([x+.006,y+.035*cos(a),z+.035*sin(a)])}return pipe(p,.008,6)}
// Box body of a rigid delivery lorry on its own frame. Origin: front axle.
export function rigid(m){
 const g='body',T=(x0,x1,y0,y1,z0,z1,c=.006)=>block((x0+x1)/2,(y0+y1)/2,(z0+z1)/2,x1-x0,y1-y0,z1-z0,c),a=1.42,b=8.12,h=3.62,X=1.262
 m.add('chassis','frame',pair(T(.38,.46,.74,1.02,-.9,8.0,.01)),...across(.9,7.8,8).map(z=>T(-1.2,1.2,1.02,1.12,z-.04,z+.04,.01)),block(0,.72,-.3,.8,.6,1.6,.09),pipe([[-.62,.52,5.0],[.62,.52,5.0]],.10,14),pipe([[0,.62,1.4],[0,.58,4.8]],.045,8),pipe([[-.98,.50,0],[.98,.50,0]],.055,10))
 for(const [p,q] of [[-1.45,-.62],[-.60,.60],[.62,1.45]])m.add('chassis','plastic',pair(solid(field((x,y,z)=>{const r=hypot(y-.52,z-5),t=Math.atan2(z-5,y-.52),e=max(p-t,t-q)*r;return rmax(rmax(max(r-.622,.610-r),abs(x-.96)-.31,.005),e,.006)},[.6,.3,4.3,1.31,1.2,5.7]),.010,{err:.0014})))
 const ring=(r0,r1,x0,x1)=>field((x,y,z)=>{const r=hypot(y-.52,z);return max(r-r1,r0-r,abs(x-(x0+x1)/2)-(x1-x0)/2,.36-y)},[x0,.36,-r1,x1,.52+r1,r1]);m.add('chassis','plastic',pair(solid(ring(.672,.700,.86,1.262),.012,{err:.0015})))
 m.add('chassis','alu',pair(solid(IP(.10,2.3,box(.92,.66,2.05,.60,.60,1.30,.004),field((x,y,z)=>-1,[-9,-9,-9,9,9,9])),.018)));m.add('chassis','alu',pair(join([.52,.80].map(y=>T(1.215,1.24,y-.05,y+.05,2.95,4.15,.006)))),pair(join([.52,.80].map(y=>T(1.215,1.24,y-.05,y+.05,5.85,7.5,.006)))))
 m.add(g,'white',pair(T(X-.05,X,1.22,h-.05,a,b,.012)),T(-X+.02,X-.02,h-.05,h,a+.02,b-.02,.012),T(-X+.02,X-.02,1.15,h-.03,a,a+.05,.012));m.add(g,'alu',pair(T(X-.045,X+.006,1.12,1.24,a,b,.008)),pair(T(X-.06,X+.006,h-.06,h+.006,a,b,.014)),pair(T(X-.06,X+.006,1.15,h,a-.006,a+.06,.014)),pair(T(X-.07,X+.006,1.10,h,b-.06,b+.006,.014)),T(-X,X,h-.16,h+.006,b-.06,b+.006,.014))
 m.add(g,'panel',...across(1.24,h-.36,9).map(y=>T(-X+.07,X-.07,y,y+.232,b-.03,b-.012,.008)));m.add(g,'steel',T(-.14,.14,1.36,1.42,b-.012,b+.012,.006));m.add(g,'frame',T(-1.2,1.2,1.0,1.12,b-.1,b+.02,.012));m.add(g,'plastic',T(-1.2,1.2,.62,.84,b-.12,b-.04,.02));m.add(g,'alu',T(-1.22,1.22,.40,.52,b-.12,b-.05,.012))
 for(const s of [-1,1]){m.add(g,'stop',T(Math.min(s*.72,s*.98),Math.max(s*.72,s*.98),.68,.79,b-.045,b-.030,.008));m.add(g,s>0?'turnr':'turnl',T(Math.min(s*.99,s*1.14),Math.max(s*.99,s*1.14),.68,.79,b-.045,b-.030,.008));m.add(g,'stop',T(Math.min(s*1.0,s*1.12),Math.max(s*1.0,s*1.12),h-.10,h-.06,b+.004,b+.014,.004));m.add(g,'white',patch(null,(u,v)=>[s*(X+.0025),lerp(1.95,3.05,v),s>0?lerp(6.6,2.9,u):lerp(2.9,6.6,u)],1,1,0,{uv:cell(ART.brand),away:[s,0,0]}))}
 m.add(g,'white',patch(null,(u,v)=>[.26*(2*u-1),.73+.112*(v-.5),b-.036],2,1,0,{uv:cell(ART.plateT)}));m.add(g,'reflex',pair(T(X-.055,X-.01,1.3,h-.2,b+.006,b+.009,.001)))
}
