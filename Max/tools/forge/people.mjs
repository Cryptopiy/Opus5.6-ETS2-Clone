// Townsfolk, dock hands and police officers: bodies modelled in an open stance, two bones per vertex.
// Feet on the ground at the origin, face towards -Z. Bone numbers match src/people.js.
import {cap,ell,field,smooth,bell,box,rbox,cyl,S,U,D,I,both,move,off} from './sdf.mjs'
import {solid as solid0} from './mesh.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt,exp}=Math,lerp=(a,b,t)=>a+(b-a)*t,add=(a,b)=>a.map((v,i)=>v+b[i]),sub=(a,b)=>a.map((v,i)=>v-b[i])
// Joints of a grown-up 1.78 m tall; the second set is shorter and narrower in the shoulders.
export const JOINT={
 man:{pelvis:[0,.955,.005],waist:[0,1.10,.005],neck:[0,1.485,.018],head:[0,1.665,-.004],shoulder:[.182,1.425,.018],elbow:[.268,1.160,.032],wrist:[.322,.925,-.004],hip:[.092,.915,.004],knee:[.104,.505,-.010],ankle:[.112,.088,.022],toe:[.128,.030,-.130]},
 woman:{pelvis:[0,.905,.005],waist:[0,1.045,.003],neck:[0,1.395,.016],head:[0,1.562,-.004],shoulder:[.160,1.340,.014],elbow:[.236,1.090,.026],wrist:[.286,.868,-.006],hip:[.086,.868,.004],knee:[.094,.482,-.010],ankle:[.098,.086,.020],toe:[.110,.028,-.118]}
}
const egg=(c,r)=>ell(...c,...r),mir=(p,s)=>[p[0]*s,p[1],p[2]],L=[-1,1]
function bones(J){
 const l=[[J.pelvis,J.waist,.150],[J.waist,J.neck,.165],[add(J.neck,[0,.05,-.008]),J.head,.095]]
 for(const s of L)l.push([mir(J.shoulder,s),mir(J.elbow,s),.058],[mir(J.elbow,s),add(mir(J.wrist,s),[s*.02,-.09,-.01]),.046])
 for(const s of L)l.push([mir(J.hip,s),mir(J.knee,s),.082],[mir(J.knee,s),mir(J.ankle,s),.060],[mir(J.ankle,s),mir(J.toe,s),.050])
 return l
}
const seg=(p,a,b)=>{const d=sub(b,a),t=min(1,max(0,((p[0]-a[0])*d[0]+(p[1]-a[1])*d[1]+(p[2]-a[2])*d[2])/(d[0]**2+d[1]**2+d[2]**2)));return hypot(p[0]-a[0]-d[0]*t,p[1]-a[1]-d[1]*t,p[2]-a[2]-d[2]*t)}
function skin(m,group,mat,g,B,only,paint){
 const n=g.pos.length/3,bone=new Float32Array(n*3),col=new Float32Array(n*3)
 for(let i=0;i<n;i++){const p=[g.pos[i*3],g.pos[i*3+1],g.pos[i*3+2]],q=only.filter(b=>b<3||(b<5||b>6&&b<10?p[0]<.02:p[0]>-.02)).map(b=>[b,seg(p,B[b][0],B[b][1])/B[b][2]]).sort((a,b)=>a[1]-b[1]),a=q[0],b=q[1]??q[0],w=b===a?0:.5*smooth(.55,0,b[1]-a[1])
  bone.set([a[0],b[0],w],i*3);col.set(paint(p,[g.nor[i*3],g.nor[i*3+1],g.nor[i*3+2]]),i*3)}
 m.parts.push({group,mat,...g,open:bone,col})
}
const h3=(x,y,z)=>{const s=sin(x*127.1+y*311.7+z*74.7)*43758.5453;return s-Math.floor(s)}
const vn=(p,f)=>{const [x,y,z]=p.map(v=>v*f),a=Math.floor(x),b=Math.floor(y),c=Math.floor(z),u=smooth(0,1,x-a),v=smooth(0,1,y-b),w=smooth(0,1,z-c);let o=0;for(let i=0;i<8;i++)o+=h3(a+(i&1),b+(i>>1&1),c+(i>>2))*(i&1?u:1-u)*(i&2?v:1-v)*(i&4?w:1-w);return o}
// Lofted trunk: rows of height, half width, half depth and shift, squared off a little.
const loft=(rows,e=2.35)=>{const at=y=>{let i=0;while(i<rows.length-2&&y>rows[i+1][0])i++;const a=rows[i],b=rows[i+1],t=smooth(0,1,(y-a[0])/(b[0]-a[0]));return [lerp(a[1],b[1],t),lerp(a[2],b[2],t),lerp(a[3]||0,b[3]||0,t)]},lo=rows[0][0],hi=rows.at(-1)[0],W=max(...rows.map(r=>r[1])),Z=max(...rows.map(r=>r[2]+abs(r[3]||0)))
 return field((x,y,z)=>{const [w,d,c]=at(min(hi,max(lo,y))),u=abs(x)/w,v=abs(z-c)/d,k=(u**e+v**e)**(1/e),r=(k-1)*min(w,d)*.92,h=max(lo-y,y-hi);return h>0?hypot(max(0,r),h):max(r,h)},[-W-.02,lo-.02,-Z-.02,W+.02,hi+.02,Z+.02],1.6)}
// far: a coarse copy for people beyond a few truck lengths, groups end in F.
export function person(m0,kind,far=0){
 const G=far?'F':'',m={parts:{push:o=>m0.parts.push({...o,group:o.group+G})}},hq=far?2.35:1,eq=far?5:1,solid=(q,h,o={})=>solid0(q,h*hq,{...o,err:(o.err??.001)*eq})
 const lady=kind==='woman',J=JOINT[lady?'woman':'man'],B=bones(J),k=lady?.90:1,hiv=kind==='worker'||kind==='officer',H=J.head,N=J.neck,Y=J.pelvis[1]
 const arms=[1,3,4,5,6],hem=lady?.62:kind==='man'?Y-.115:Y-.10
 // --- jacket or coat ------------------------------------------------------------------------
 const trunk=lady?[[hem,.205,.150,.012],[Y-.05,.178,.132,.006],[1.03,.140,.104,.002],[1.20,.168,.122,-.004],[1.30,.166,.108,.004],[1.375,.105,.078,.012],[1.415,.062,.060,.016]]
  :[[hem,.196,.136,.004],[Y+.03,.190,.130,.002],[1.12,.180,.124,.002],[1.30,.208,.138,.0],[1.395,.190,.112,.008],[1.462,.126,.082,.014],[1.510,.072,.068,.018]]
 const fold=(x,y,z)=>{let d=0;for(const s of L){const e=mir(J.elbow,s),q=hypot(x-e[0],(y-e[1])*.75,z-e[2]);d+=.0055*smooth(.13,.02,q)*sin((y-e[1])*118+(z-e[2])*46*s+x*30)}const w=smooth(.24,.02,abs(y-(lady?1.02:Y+.07)));d+=.0045*w*sin(y*74+sin(x*17+z*9)*2.4)*(.5+.5*sin(x*23+z*31+2));d+=.0030*sin(x*31+sin(y*13)*2)*smooth(hem+.30,hem,y);return d}
 const sleeves=U(...L.map(s=>S(.028,cap(add(mir(J.shoulder,s),[-s*.016,-.020,0]),mir(J.elbow,s),.060*k,.052*k),cap(mir(J.elbow,s),mir(J.wrist,s),.053*k,.040*k))))
 const body=S(.055,loft(trunk),sleeves),collar=field((x,y,z)=>{const q=hypot(x*.98,z-N[2]+.004),a=smooth(-.02,-.075,z-N[2]),r=lady?.062:.070,h=N[1]+.030-a*.035;return max(abs(q-r-(y-N[1])*.22)-.0085,abs(y-h+.010)-.036)},[-.12,N[1]-.06,-.12,.12,N[1]+.10,.14],1.3)
 const cloth=field((x,y,z)=>{let d=S(.012,body,collar).at(x,y,z);if(d>.03)return d;d+=fold(x,y,z);if(z<-.03&&abs(x)<.02&&y<N[1]+.02)d+=.0030*exp(-((x/.0035)**2));for(const s of L){const u=x*s-(lady?.105:.118),v=y-(lady?.92:Y+.045);if(z<0&&abs(u)<.06&&abs(v)<.05)d+=.0028*exp(-(((v-u*.45)/.0035)**2))}return d},[-.42,hem-.03,-.24,.42,N[1]+.10,.25],1.5)
 const inner=lady?loft(trunk.map(([y,w,d,c],i)=>[y+(i?0:-.02),w-.020,d-.020,c]).slice(0,3)):loft(trunk.map(([y,w,d,c],i)=>[y+(i?0:-.02),w-.020,d-.020,c]).slice(0,2))
 const top=solid(D(cloth,.003,inner,...L.map(s=>cap(add(mir(J.wrist,s),[0,.012,0]),add(mir(J.wrist,s),[s*.02,-.08,0]),.027*k,.030*k))),.0092,{err:.0010,soft:62})
 const band=(y,c,w)=>abs(y-c)<w
 skin(m,'top','cloth',top,B,[0,1,2,...arms.slice(1)],p=>{const s=.88+.24*vn(p,38);if(hiv){const y=p[1],tor=abs(p[0])<.21&&y>Y-.06,st=tor&&(band(y,1.05,.027)||band(y,1.20,.027))||tor&&y>1.2&&abs(abs(p[0])-.105)<.024,sl=!tor&&(abs(hypot(abs(p[0])-J.elbow[0],y-J.elbow[1])-.085)<.020);if(st||sl)return [.62,.63,.62].map(v=>v*s);return (kind==='worker'?[.86,.30,.030]:y>.90&&tor?[.62,.72,.035]:[.020,.028,.060]).map(v=>v*s)}return [s*.8,s*.8,s*.8]})
 // --- trousers --------------------------------------------------------------------------------
 const wide=lady?.90:1,leg=s=>S(.030,cap(add(mir(J.hip,s),[0,.02,0]),mir(J.knee,s),.090*wide,.063*wide),cap(mir(J.knee,s),add(mir(J.ankle,s),[0,.012,-.004]),.062*wide,.050*wide)),hips=egg([0,Y-.015,.008],[.168*(lady?.98:1),.105,.118])
 const jeans=field((x,y,z)=>{const s=x<0?-1:1,a=mir(J.knee,s),q=S(.022,leg(-1),leg(1)).at(x,y,z);let d=min(q,1);d=-Math.log(exp(-d*38)+exp(-hips.at(x,y,z)*38))/38;if(d>.03)return d;d+=.0050*smooth(.14,.02,abs(y-a[1]))*sin((y-a[1])*92+x*40*s+z*22)+.0065*smooth(.17,.0,y-J.ankle[1])*sin(y*128+z*30+x*18)+.0025*sin(y*37+x*60);return d},[-.24,J.ankle[1]-.05,-.17,.24,Y+.13,.18],1.5)
 const cuff=J.ankle[1]-.012,pants=solid(I(.004,jeans,box(0,(cuff+Y+.10)/2,0,.6,Y+.10-cuff,.5)),.0088,{err:.0010,soft:62})
 skin(m,'legs','cloth',pants,B,[0,7,8,9,10,11,12],p=>{const f=.80+.30*vn(p,30),w=1+.35*smooth(.14,.02,hypot(abs(p[0])-J.knee[0],(p[1]-J.knee[1])*.8,p[2]+.06))*(p[2]<0?1:0);return [f*w*.66,f*w*.66,f*w*.66]})
 // --- shoes -------------------------------------------------------------------------------------
 const shoe=s=>{const a=mir(J.ankle,s),t=mir(J.toe,s);return I(.006,S(.030,cap([a[0],.040,a[2]+.020],[t[0]*.98,.030,t[2]-.022],.0425*k,.0395*k),cap([a[0],.10,a[2]],[a[0],.055,a[2]+.004],.048*k,.050*k)),box(0,.12,0,1,.24,1))}
 skin(m,'shoes','cloth',solid(U(shoe(-1),shoe(1)),.0075,{err:.0008,soft:60}),B,[8,9,11,12],p=>p[1]<.017?(kind==='man'?[.42,.41,.38]:[.03,.03,.03]):kind==='man'?[.055,.050,.046]:lady?[.075,.040,.024]:[.030,.027,.024])
 // --- head, neck and hands -----------------------------------------------------------------------
 const q=lady?.94:1,cran=egg(add(H,[0,.022,.012]),[.0755*q,.0960*q,.0960*q]),jaw=S(.030,egg(add(H,[0,-.030,-.018]),[.0600*q,.0700*q,.0700*q]),cap(add(H,[-.030*q,-.072*q,-.030]),add(H,[.030*q,-.072*q,-.030]),.0260*q,.0260*q),cap(add(H,[0,-.084*q,-.056]),add(H,[0,-.078*q,-.044]),.0185*q,.022*q))
 const nose=S(.008,cap(add(H,[0,.004,-.084*q]),add(H,[0,-.026,-.101*q]),.0075*q,.0105*q),cap(add(H,[-.010*q,-.032,-.090*q]),add(H,[.010*q,-.032,-.090*q]),.0070*q,.0070*q)),brow=cap(add(H,[-.030*q,.022,-.078*q]),add(H,[.030*q,.022,-.078*q]),.0100*q,.0100*q),ears=U(...L.map(s=>egg(add(H,[s*.0775*q,-.006,.010]),[.0105,.0300*q,.0185*q]))),lips=egg(add(H,[0,-.0535*q,-.0815*q]),[.0225*q,.0085*q,.0105*q])
 const flesh=S(.007,S(.010,S(.018,S(.034,cran,jaw),brow),nose),ears,lips),throat=cap(add(N,[0,-.05,.010]),add(H,[0,-.070,.016]),.0580*q,.0540*q)
 const face=field((x,y,z)=>{let d=S(.024,flesh,throat).at(x,y,z);const u=x/q,v=y-H[1],w=z-H[2];for(const s of L){const e=hypot(u-s*.0305,(v-.004)*1.25,w+.088);d+=.0085*smooth(.026,.0,e)*(w<-.05?1:0)}d+=.0022*exp(-(((v+.0535*q)/.0022)**2))*(w<-.07&&abs(u)<.024?1:0);return d},[H[0]-.12,N[1]-.06,H[2]-.14,H[0]+.12,H[1]+.14,H[2]+.13],1.4)
 const palm=s=>{const w=mir(J.wrist,s),e=add(w,[s*.018,-.088,-.012]),f=(i,l)=>{const a=add(e,[s*.002,-.002,(i-1.5)*.0195*k]);return S(.004,cap(a,add(a,[-s*.004,-.036*l,-.006]),.0092*k,.0085*k),cap(add(a,[-s*.004,-.036*l,-.006]),add(a,[-s*.020,-.068*l,-.004]),.0085*k,.0070*k))};return S(.012,cap(add(w,[0,.03,0]),add(w,[s*.008,-.030,-.002]),.0265*k,.0270*k),S(.010,cap(add(w,[s*.006,-.030,-.022]),add(e,[0,0,-.022]),.0170*k,.0140*k),cap(add(w,[s*.008,-.030,.018]),add(e,[0,0,.022]),.0170*k,.0140*k)),f(0,.95),f(1,1.06),f(2,1),f(3,.82),cap(add(w,[s*.004,-.030,-.030]),add(w,[s*.004,-.078,-.050]),.0125*k,.0095*k))}
 const flush=[.56,.345,.255]
 skin(m,'skin','skin',solid(U(face,palm(-1),palm(1)),.0052,{err:.00055,soft:66}),B,[1,2,4,6],p=>{const u=p[0]/q,v=p[1]-H[1],w=p[2]-H[2],t=.93+.14*vn(p,120);let c=flush.map(x=>x*t);const to=(b,a)=>{c=c.map((x,i)=>lerp(x,b[i],a))}
  if(v>-.13){to([.60,.285,.215],.35*smooth(.030,.008,hypot(abs(u)-.040,v+.022))*(w<-.04?1:0));to([.50,.215,.185],.75*smooth(.026,.018,abs(u))*smooth(.0105,.0065,abs(v+.0535*q))*(w<-.068?1:0))
   for(const s of L){const e=hypot((u-s*.0305),(v-.0035)*1.75);if(w<-.055){to([.66,.63,.60],smooth(.0145,.0120,e));to([.045,.030,.020],smooth(.0070,.0055,hypot(u-s*.0305,v-.0035)));to([.05,.03,.02],smooth(.0040,.0022,abs(v-.0125+.0006*(abs(u-s*.0305)/.004)**2))*(abs(u-s*.0305)<.0150?1:0)*.85);to([.050,.034,.022],smooth(.0062,.0035,abs(v-.0265+.16*max(0,abs(u)-.030)))*(abs(u-s*.031)<.0190?1:0)*(lady?.75:.95))}}
   if(!lady)to([.30,.215,.180],.34*smooth(-.030,-.055,v)*(w<.02?1:0)*smooth(-.135,-.105,v))}
  return c})
 // --- hair, cap or helmet --------------------------------------------------------------------------
 const line=(x,y,z)=>{const v=y-H[1],w=z-H[2];return w<-.02?v-(.062-.35*max(0,abs(x)-.030)):v-lerp(.05,lady?-.13:-.062,smooth(-.02,.055,w))},strand=(x,y,z)=>.0011*sin((x*1.0+(z-H[2])*.45*(x<0?-1:1))*520+sin(y*31)*2.6+sin(x*90)*1.5)+.0075*(vn([x,y*.45,z],34)-.5)
 if(kind==='man'||lady){
  const shell=field((x,y,z)=>max(off(cran,lady?.017:.0125).at(x,y,z),-line(x,y,z)*.8)+strand(x,y,z),[-.12,H[1]-.16,-.13+H[2],.12,H[1]+.15,H[2]+.14],1.8),long=S(.03,egg(add(H,[0,-.030,.050]),[.080,.115,.060]),cap(add(H,[0,-.08,.066]),add(H,[0,-.185,.078]),.062,.040))
  const wig=lady?field((x,y,z)=>S(.022,shell,long).at(x,y,z)+strand(x,y,z)*.8,[-.13,H[1]-.26,H[2]-.13,.13,H[1]+.15,H[2]+.16],1.8):shell
  skin(m,'hair','hair',solid(D(wig,.004,off(cran,-.004)),.0062,{err:.0008,soft:70}),B,[2,1],p=>{const t=.60+.80*vn([p[0],p[1]*.25,p[2]],70);return [t*.62,t*.62,t*.62]})
 }else if(kind==='worker'){
  const dome=egg(add(H,[0,.036,.010]),[.110,.098,.128]),brim=I(.004,egg(add(H,[0,.042,-.020]),[.122,.020,.165]),box(0,H[1]+.044,H[2]-.02,.4,.012,.4)),hat=S(.006,I(.004,dome,box(0,H[1]+.12,H[2],.4,.158,.4)),brim)
  skin(m,'hair','hair',solid(field((x,y,z)=>hat.at(x,y,z)-.0030*(bell(x,.010)+bell(abs(x)-.034,.006))*smooth(H[1]+.07,H[1]+.10,y),[-.14,H[1]+.02,H[2]-.20,.14,H[1]+.15,H[2]+.16],1.4),.0062,{err:.0007,soft:50}),B,[2,1],()=>[.78,.76,.70])
 }else{
  const crown=S(.012,egg(add(H,[0,.086,.004]),[.112,.036,.124]),egg(add(H,[0,.058,.010]),[.090,.042,.108])),peak=I(.003,egg(add(H,[0,.040,-.062]),[.078,.030,.078]),field((x,y,z)=>abs(y-H[1]-.046+.22*(H[2]-.06-z))-.0035,[-.1,H[1]-.02,H[2]-.16,.1,H[1]+.09,H[2]-.03],1.2),box(0,H[1]+.05,H[2]-.12,.3,.2,.12))
  skin(m,'hair','hair',solid(U(crown,peak),.0060,{err:.0007,soft:50}),B,[2,1],p=>{const v=p[1]-H[1];return v>.052&&v<.068&&p[2]>H[2]-.115?[.55,.56,.56]:p[2]<H[2]-.105&&v<.055?[.012,.012,.014]:[.018,.026,.056]})
 }
}
