// The driver's right hand on the rim, its open pose, a hooded sweater sleeve and a wrist watch.
// Local frame: rim along Y through the origin, the driver on the +Z side, palm towards +X.
import {cap,field,smooth,bell,box,cyl,S,U,D,I,IP,smin,land,grad} from './sdf.mjs'
import {solid,revolve,pipe,block,place,euler,join} from './mesh.mjs'
import {sheet} from './trailer.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt,exp}=Math,D2=PI/180
const RIM=.0172,ring=(t,r,y)=>[r*cos(t*D2),y,-r*sin(t*D2)],add=(a,b)=>a.map((v,i)=>v+b[i]),sub=(a,b)=>a.map((v,i)=>v-b[i]),len=a=>hypot(...a),nrm=a=>{const l=len(a)||1;return a.map(v=>v/l)}
// Knuckle height, tip height, girth, reach of the four fingers.
const F=[[.0405,.0300,1.04,1],[.0165,.0085,1.06,1.06],[-.0070,-.0130,1.0,1.02],[-.0290,-.0330,.88,.88]],J=[]
const W=[.030,-.100,.058]
for(const [i,[y0,y1,s,l]] of F.entries())J.push({s,a:add(ring(2+3*i,.0430,y0),[0,0,.004]),b:ring(60*l,.0325+.0015*s,y0*.45+y1*.55+.001),c:ring(112*l,.0268+.0012*s,y1),d:ring(152*l,.0256+.0006*s,y1-.0015)})
const T=[[.017,-.060,.048],[-.0055,-.021,.0405],[-.0235,.0125,.0290],[-.0282,.0375,.0165]]
function shape(){
 const nails=[],creases=[],fing=J.map(({a,b,c,d,s})=>{const n=nrm([d[0],0,d[2]]);nails.push([add(d,n.map(v=>v*.0068*s)),n,.0046*s]);creases.push(b,c);return S(.0045,cap(a,b,.0104*s,.0094*s),cap(b,c,.0094*s,.0084*s),cap(c,d,.0083*s,.0071*s))})
 const palm=S(.0145,...J.map(({a,s},i)=>{const w=add(add(W,[.004-.0035*i,.010-.001*i,-.004]),[.010*(1.5-i)*.35,0,-.010*(1.5-i)*.55]);return cap(add(a,[-.003,-.003,.003]),w,.0104*s,.0145)}),cap([.040,.012,.014],[.033,-.052,.034],.0130,.0165),cap([.036,-.022,.012],[.034,-.070,.038],.0135,.0170),cap(add(W,[-.008,.014,.003]),add(W,[-.014,-.075,.044]),.0165,.0225),cap(add(W,[.006,.014,-.005]),add(W,[.004,-.075,.030]),.0165,.0225))
 const thumb=S(.005,cap(T[0],T[1],.0158,.0126),cap(T[1],T[2],.0120,.0106),cap(T[2],T[3],.0106,.0090),cap([.030,-.058,.042],[-.002,-.030,.039],.0148,.0123)),td=nrm(sub(T[3],T[2]));let tn=[-.80,.05,.60];const q=tn[0]*td[0]+tn[1]*td[1]+tn[2]*td[2];tn=nrm(tn.map((v,i)=>v-td[i]*q));nails.push([add(add(T[3],tn.map(v=>v*.0086)),td.map(v=>v*.002)),tn,.0062]);creases.push(T[1],T[2])
 const fingers=S(.0022,...fing),flesh=S(.009,S(.0085,palm,fingers),thumb)
 const at=(x,y,z)=>{let d=flesh.at(x,y,z);if(d>.02)return d;const rim=hypot(x,z)-RIM;d=-smin(-d,rim-.0002,.0025);for(const [c,n,r] of nails){const u=x-c[0],v=y-c[1],w=z-c[2],h=abs(u*n[0]+v*n[1]+w*n[2]),k=sqrt(max(0,u*u+v*v+w*w-h*h));if(h<.012&&k<r+.003)d-=.00075*smooth(r,r-.0011,k)*exp(-((h/.004)**2))-.00055*bell(k-r-.0004,.0006)*exp(-((h/.004)**2))}
  // Skin folds over the joints, tendons on the back of the hand.
  for(const c of creases){const e=hypot(x-c[0],y-c[1],z-c[2]);if(e<.017)d+=.00042*(.5+.5*sin((x*n1+z*n2)*1500))*smooth(.016,.008,e)}
  return d},n1=.7,n2=.7
 return {node:field(at,[-.055,-.190,-.060,.080,.068,.122],1.25),nails,creases}
}
// Rigid finger links turned about axes parallel to the rim give the open pose.
function open(p){
 const turn=(q,c,a)=>{const x=q[0]-c[0],z=q[2]-c[2],k=cos(a),s=sin(a);return [c[0]+x*k+z*s,q[1],c[2]-x*s+z*k]},seg=(p,a,b)=>{const d=sub(b,a),t=min(1,max(0,((p[0]-a[0])*d[0]+(p[1]-a[1])*d[1]+(p[2]-a[2])*d[2])/(d[0]**2+d[1]**2+d[2]**2)));return [hypot(p[0]-a[0]-d[0]*t,p[1]-a[1]-d[1]*t,p[2]-a[2]-d[2]*t),t]}
 let best=1,out=[0,0,0]
 for(const {a,b,c,d} of J){const l=[[a,b],[b,c],[c,d]].map(([u,v])=>seg(p,u,v)),k=l[0][0]<l[1][0]&&l[0][0]<l[2][0]?0:l[1][0]<l[2][0]?1:2,dist=l[k][0];if(dist>=best)continue;best=dist
  const A=-.62,B=-.78,C=-.55,t0=q=>turn(q,a,A),t1=q=>t0(turn(q,b,B)),t2=q=>t1(turn(q,c,C)),T_=[t0,t1,t2],mixp=(u,v,w)=>u.map((q,i)=>q*(1-w)+v[i]*w),t=l[k][1];let q=T_[k](p);if(k===0)q=mixp(p,q,smooth(-.05,.45,t));if(k<2)q=mixp(q,T_[k+1](p),smooth(.72,1,t)*.5);if(k>0)q=mixp(T_[k-1](p),q,.5+.5*smooth(0,.28,t));out=sub(q,p)}
 const th=[[T[0],T[1]],[T[1],T[2]],[T[2],T[3]]].map(([u,v])=>seg(p,u,v)),i=th[0][0]<th[1][0]&&th[0][0]<th[2][0]?0:th[1][0]<th[2][0]?1:2;if(th[i][0]<best){const t=(i+th[i][1])/3,q=turn(p,T[0],.62);out=sub(q,p).map(v=>v*smooth(.05,.55,t));best=th[i][0]}
 // The back of the hand and the wrist stay put.
 const k=smooth(-.050,-.012,p[1]+.35*max(0,p[2]-.03)*-1)*smooth(.0245,.014,best);return out.map(v=>v*max(0,min(1,k)))
}
export function hand(m){
 const {node,nails,creases}=shape(),g=solid(node,.00125,{err:.00011,soft:70}),n=g.pos.length/3,col=new Float32Array(n*3),delta=new Float32Array(n*3),h=(x,y,z)=>{const s=sin(x*127.1+y*311.7+z*74.7)*43758.5453;return s-Math.floor(s)},vn=(x,y,z,f)=>{x*=f;y*=f;z*=f;const a=Math.floor(x),b=Math.floor(y),c=Math.floor(z),u=smooth(0,1,x-a),v=smooth(0,1,y-b),w=smooth(0,1,z-c);let o=0;for(let i=0;i<8;i++)o+=h(a+(i&1),b+(i>>1&1),c+(i>>2))*(i&1?u:1-u)*(i&2?v:1-v)*(i&4?w:1-w);return o}
 for(let i=0;i<n;i++){const p=[g.pos[i*3],g.pos[i*3+1],g.pos[i*3+2]];delta.set(open(p),i*3);let red=.32*(vn(...p,95)-.5);for(const c of creases)red+=.55*exp(-((len(sub(p,c))/.0135)**2));for(const [c] of nails)red+=.45*exp(-((len(sub(p,c))/.011)**2));red=min(1,max(0,red));let c=[.560,.355,.262].map((v,k)=>v*(1-red)+[.600,.285,.215][k]*red),k=(.90+.20*vn(...p,170))*(.95+.10*vn(...p,720));c=c.map(v=>v*k)
  for(const [q,nn,r] of nails){const u=sub(p,q),t=u[0]*nn[0]+u[1]*nn[1]+u[2]*nn[2],w=sqrt(max(0,len(u)**2-t*t)),a=smooth(r+.0001,r-.0006,w)*(abs(t)<.0045?1:0)*(g.nor[i*3]*nn[0]+g.nor[i*3+1]*nn[1]+g.nor[i*3+2]*nn[2]>.35?1:0);c=c.map((v,j)=>v*(1-a)+[.70,.50,.42][j]*a)}
  col.set(c,i*3)}
 m.parts.push({group:'hand',mat:'skin',...g,open:delta,col});m.add('dummy','plastic',pipe([[0,-.3,0],[0,.3,0]],RIM,16))
}
export function sleeve(m){
 // Unit forearm along Y from the elbow to the wrist; folds gather above a ribbed cuff.
 const R=(t,a)=>{const base=.066-.026*smooth(.05,.95,t)-.004*sin(a)*.5,cuff=smooth(.905,.925,t),f=(.0060*sin(t*31+2.2*sin(a+.6)+.8)*smooth(.30,.62,t)+.0050*sin(t*19-1.7*sin(a*2+1)+2)*smooth(.75,.2,t)+.0030*sin(t*57+3.1*sin(a-1.1))*smooth(.55,.80,t))*(1-cuff);return (base+f)*(1-cuff)+cuff*(.0375+.0045*(1-abs(2*(t-.925)/.075-1)**3)+.0011*sin(a*46))+.010*bell(t-.895,.022)}
 const f=(u,v)=>{const a=u*2*PI,t=v*1.0,r=t>.9999?R(t,a)*.86:R(t,a);return [r*cos(a),t,r*sin(a)*.94]};m.add('sleeve','hoodie',sheet((u,v)=>f(-u,v),184,74))
}
export function watch(m){
 const g='watch';m.add(g,'rubber',revolve([[-.0105,.0290],[-.0100,.0312],[.0100,.0312],[.0105,.0290]],36,'y'));m.add(g,'steelm',revolve([[.028,.0205],[.0345,.0200],[.0375,.0178],[.0380,.0160]],40,'z'));m.add(g,'gloss',revolve([[.0372,.0162],[.0374,.001]],40,'z'));m.add(g,'white',block(0,.0045,.0377,.0012,.0095,.0004,.0001),place(block(0,.0035,0,.0010,.0070,.0004,.0001),0,0,.0378,euler(0,0,-1.9)),...Array.from({length:12},(_,i)=>place(block(0,.0135,0,.0010,.0026,.0003,.0001),0,0,.0376,euler(0,0,i*PI/6))))
 for(const s of [-1,1])m.add(g,'steelm',block(s*.0125,0,.0265,.006,.021,.010,.002))
}
