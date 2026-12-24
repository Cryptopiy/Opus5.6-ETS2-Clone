// Shapes shared by the tractor sections: profiles of three makes, layered cut-outs, lamp units, lettering cells.
import {box,rbox,ball,ell,cap,cyl,tube,torus,prism,layer,lathe,field,spline,round,smooth,bell,curve,polyDist,graph,U,S,I,IP,D,both,off,shell,move,rmax,land} from './sdf.mjs'
import {solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt}=Math
export const P=(...p)=>round(p,6)
export const lerp=(a,b,t)=>a+(b-a)*t
export const SPEC=[
 {name:'sern',
  F:[[.95,1.40],[1.2,1.425],[1.6,1.437],[2,1.425],[2.4,1.375],[2.8,1.305],[3.05,1.25],[3.3,1.17]],W:[[.95,1.2],[1.1,1.236],[1.5,1.248],[2,1.245],[2.5,1.226],[3,1.195],[3.4,1.155],[3.8,1.10]],
  R:[[-1.32,3.06],[-1.2,3.24],[-1.08,3.44],[-.92,3.63],[-.66,3.77],[-.25,3.85],[.3,3.89],[1.15,3.88]],bow:.062,corner:.25,ws:P([-1.085,2.04,.1],[1.085,2.04,.1],[1.005,3.01,.12],[-1.005,3.01,.12]),
  sw:P([-1.02,2.14,.06],[-.935,2.97,.09],[.02,3.0,.08],[.05,2.03,.07],[-.52,2.03,.2]),
  Fb:[[.2,1.35],[.3,1.42],[.45,1.462],[.7,1.482],[.9,1.476],[1.05,1.45]]},
 {name:'varde',
  F:[[.95,1.395],[1.2,1.43],[1.6,1.455],[2,1.445],[2.4,1.36],[2.8,1.26],[3,1.20],[3.2,1.12]],W:[[.95,1.21],[1.1,1.24],[1.5,1.25],[2,1.246],[2.5,1.222],[3,1.18],[3.4,1.12],[3.8,1.05]],
  R:[[-1.32,3.00],[-1.2,3.15],[-1.05,3.29],[-.85,3.42],[-.5,3.53],[0,3.60],[.5,3.62],[1.15,3.61]],bow:.085,corner:.33,ws:P([-1.095,2.0,.12],[1.095,2.0,.12],[.985,2.97,.16],[-.985,2.97,.16]),
  sw:P([-1.03,2.08,.05],[-.905,2.93,.12],[.04,2.96,.1],[.07,1.98,.09],[-.44,1.98,.25]),
  Fb:[[.2,1.36],[.3,1.44],[.45,1.475],[.7,1.49],[.9,1.484],[1.05,1.46]]},
 {name:'elan',
  F:[[.95,1.43],[1.2,1.47],[1.6,1.485],[1.9,1.47],[2.3,1.40],[2.7,1.30],[3,1.215],[3.3,1.11]],W:[[.95,1.2],[1.1,1.238],[1.5,1.25],[2,1.248],[2.5,1.232],[3,1.205],[3.4,1.17],[3.8,1.125]],
  R:[[-1.36,3.05],[-1.22,3.24],[-1.06,3.43],[-.85,3.63],[-.5,3.80],[-.05,3.91],[.5,3.96],[1.15,3.96]],bow:.095,corner:.36,ws:P([-1.12,1.93,.14],[1.12,1.93,.14],[1.02,3.02,.16],[-1.02,3.02,.16]),
  sw:P([-1.05,1.98,.05],[-.925,2.98,.12],[.06,3.01,.1],[.09,1.92,.1],[-.5,1.92,.28]),
  Fb:[[.2,1.40],[.3,1.47],[.45,1.505],[.7,1.52],[.9,1.51],[1.05,1.485]]}
]
export function shells(k){
 const q=SPEC[k],F=spline(q.F),W=spline(q.W),R=spline(q.R),Fb=spline(q.Fb),gF=graph(F),gW=graph(W),gR=graph(R),gB=graph(Fb),box0=[-1.32,.9,-1.62,1.32,4,1.35]
 const side=field((x,y,z)=>{const [w,n]=gW(y);return (abs(x)-w+.035*smooth(-.5,-1.45,z))*n},box0),front=field((x,y,z)=>{const [w,n]=gF(y);return (-z-w+q.bow*x*x)*n},box0),roof=field((x,y,z)=>{const [w,n]=gR(z);return (y-w+.055*x*x)*n},box0,1.3),back=field((x,y,z)=>{const u=abs(((x+.145+1.45)%.29)-.145);return max(z-1.128-.016*smooth(.080,.050,u)*smooth(1.30,1.36,y)*smooth(q.R.at(-1)[1]-.42,q.R.at(-1)[1]-.50,y)*smooth(1.10,1.02,abs(x)),1-y)},box0,1.25)
 const outer=I(.035,IP(.13,2.4,IP(q.corner,2.4,side,front),roof),back)
 const bb=[-1.32,.16,-1.65,1.32,1.06,-.66],bs=field((x,y,z)=>abs(x)-1.25+.05*smooth(.45,.2,y)+.03*smooth(-1,-1.5,z),bb),bf=field((x,y,z)=>{const [w,n]=gB(y);return (-z-w+q.bow*x*x)*n},bb),bc=field((x,y,z)=>max(y-1.028,.24-y,z+.70),bb)
 return {q,F,W,R,Fb,side,front,roof,outer,bump:I(.03,IP(q.corner-.02,2.4,bs,bf),bc),bumpFree:IP(q.corner-.02,2.4,bs,bf)}
}
export const fl=(b,p,a,c,r=.004)=>layer(b,'z',p,a,c,r,[-2,-.45]),sl=(b,p,a,c,r=.004)=>layer(b,'x',p,a,c,r,[.5,2])
// Shrunken copy of a figure, scaled about the middle of its extent.
export const inset=(p,d)=>{let x0=1e9,x1=-1e9,y0=1e9,y1=-1e9;for(const [x,y] of p){x0=min(x0,x);x1=max(x1,x);y0=min(y0,y);y1=max(y1,y)}const a=1-2*d/(x1-x0),b=1-2*d/(y1-y0);return p.map(([x,y])=>[(x-(x0+x1)/2)*a+(x0+x1)/2,(y-(y0+y1)/2)*b+(y0+y1)/2])}
// Ring between a figure and its inner copy, sunk between two depths.
export const ringOf=(b,ax,poly,inner,a,c,r=.003)=>D(ax==='z'?fl(b,poly,a,c,r):sl(b,poly,a,c,r),r,ax==='z'?prism('z',inner,-3,0):prism('x',inner,0,3))
const cache=new Map()
export const polyF=p=>{let f=cache.get(p);if(!f)cache.set(p,f=polyDist(p));return f}
const LB=z=>[.4,.45,-1.7,1.35,1.2,z]
export function lampUnit(m,g,base,poly,o){
 // Housing behind the opening, reflectors, light guide, indicator.
 const {bowls=[],guide,turn,zlim=-1.12,deep=-.13}=o
 const body=I(.004,prism('z',poly,-2,zlim),field((x,y,z)=>{const s=base.at(x,y,z);return max(s+.004,deep-s)},LB(zlim)))
 const hollow=I(.01,prism('z',inset(poly,.010),-2,zlim-.012),field((x,y,z)=>deep+.05-base.at(x,y,z),LB(zlim-.012)))
 m.add(g,'gloss',solid(D(body,.004,hollow,bowls.map(([x,y,r])=>cyl([x,y,-1.8],[x,y,-1.2],r*1.05,.002))),.0055))
 for(const [x,y,r] of bowls){
  const z=land(base,x,y,-1.5,-.040)[2]
  m.add(g,'chrome',revolve([[z-.006,r*1.12],[z-.012,r*1.03],[z-.004,r*.94]].reverse(),28,'z',[x,y,0]))
  m.add(g,'bowl',revolve([[z,r*.97],[z+.02,r*.86],[z+.042,r*.55],[z+.05,r*.001]].reverse(),28,'z',[x,y,0]))
  m.add(g,'led',revolve([[z-.002,.0005],[z+.004,r*.34],[z+.020,r*.50],[z+.044,r*.56]],24,'z',[x,y,0]))
 }
 if(guide)for(const [pts,r] of guide){const c=curve(pts.map(([x,y])=>land(base,x,y,-1.5,-.018)),6);m.add(g,'drl',pipe(c,r,8))}
 if(turn)m.add(g,'turnr',...turn.map(pp=>solid(I(.004,prism('z',pp,-2,zlim),field((x,y,z)=>{const q=base.at(x,y,z);return max(q+.020,-.05-q)},LB(zlim))),.005)))
}
// Lens sheet that starts on the nose and wraps round the corner. y0 and y1 follow the opening.
export const wrapLens=(base,x0,y0,y1,zl)=>patch(base,(u,v)=>{const a=u<.6?lerp(x0,1.0,u/.6):lerp(1.0,1.45,(u-.6)/.4),z=u<.6?-1.66:lerp(-1.66,zl,(u-.6)/.4);return [a,lerp(y0,y1,v),z]},20,6,-.003)
// Lettering cells: the integer part of u names the cell of the atlas drawn by the game.
export const cell=(i,a=0,b=1)=>[i+.002+.996*a,0,i+.002+.996*b,1]
export const ART={make:0,series:1,plateF:2,plateR:3,plateT:4,company:5,unit:6,data:7,caution:8,fire:9,warnL:10,warnR:11,speed:12,wall:13,tir:14,eco:15,brand:16,type:17}
export const onFront=(m,g,b,id,cx,cy,w,h,s=.002)=>m.add(g,'white',patch(b,(u,v)=>[cx+w*(.5-u),cy+h*(v-.5),-1.6],14,2,s,{uv:cell(id)}))
