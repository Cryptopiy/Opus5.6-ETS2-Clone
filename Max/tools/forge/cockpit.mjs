// Driver's cab from the inside. The lining is cut from the same shell as the outside, so pillars,
// glass and doors match. Every cab has its own fascia, trims, instruments and steering wheel.
import {box,rbox,ell,cap,cyl,torus,prism,layer,field,round,smooth,bell,curve,U,S,I,IP,D,both,off,move,rmax,land,contour} from './sdf.mjs'
import {carve,refine,reduce,shade,solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
import {P,lerp,shells,inset} from './base.mjs'
import {sheet} from './trailer.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt,floor}=Math
export const X0=-.58
// Tight on shape, easy on shading: straight silhouettes near the eye without a mountain of triangles.
const trueSolid=(node,h,err,soft)=>shade(reduce(contour(node,h),err,.0062),soft,node)
// Where the game puts screens, the wheel and the eye. Angles are yaw and pitch of the face.
export const COCKPIT=[
 {hub:[X0,2.250,-.800],tilt:-.52,R:.228,cluster:{o:[X0,2.312,-.985],yaw:0,pitch:-.30,w:.455,h:.150},stack:{o:[-.040,2.150,-.872],yaw:-.40,pitch:-.20},nav:{x:0,y:.092,w:.262,h:.160},eye:[X0,2.665,-.165]},
 {hub:[X0,2.245,-.795],tilt:-.50,R:.230,cluster:{o:[X0,2.312,-.985],yaw:0,pitch:-.30,w:.455,h:.150},stack:{o:[-.040,2.150,-.872],yaw:-.38,pitch:-.20},nav:{x:0,y:.092,w:.262,h:.160},eye:[X0,2.665,-.165]},
 {hub:[X0,2.235,-.795],tilt:-.50,R:.224,cluster:{o:[X0,2.306,-1.000],yaw:0,pitch:-.26,w:.520,h:.158},stack:{o:[-.020,2.160,-.876],yaw:-.42,pitch:-.18},nav:{x:0,y:.100,w:.330,h:.206},eye:[X0,2.665,-.165]}]
// The flat stand-in of the windscreen used by rain, dust and wiper logic.
const onto=(q,x,y,s)=>{let z=-1.35;for(let i=0;i<14;i++){const v=q.at(x,y,z)-s,g=(q.at(x,y,z+.002)-q.at(x,y,z-.002))/.004;z-=Math.max(-.12,Math.min(.12,v/(Math.abs(g)<.2?.2*Math.sign(g||-1):g)))}return [x,y,z]}
for(const [k,c] of COCKPIT.entries()){
 const {q,outer}=shells(k),y0=min(...q.ws.map(p=>p[1])),y1=max(...q.ws.map(p=>p[1])),a=onto(outer,0,y0,-.016),b=onto(outer,0,y1,-.016),t=Math.atan2(b[2]-a[2],y1-y0),o=[0,(y0+y1)/2,(a[2]+b[2])/2+.012],N=[0,-Math.sin(t),Math.cos(t)],Y=[0,Math.cos(t),Math.sin(t)],e=c.eye,dot=(p,q)=>p[0]*q[0]+p[1]*q[1]+p[2]*q[2]
 // The opening as the driver sees it, projected onto that plane: the glass wraps back at both ends.
 const ring=q.ws,poly=[];for(let i=0;i<ring.length;i++){const p=ring[i],r=ring[(i+1)%ring.length],n=max(1,Math.round(hypot(r[0]-p[0],r[1]-p[1])/.06));for(let j=0;j<n;j++){const s=onto(outer,p[0]+(r[0]-p[0])*j/n,p[1]+(r[1]-p[1])*j/n,-.010),d=s.map((v,m)=>v-e[m]),f=dot(o.map((v,m)=>v-e[m]),N)/dot(d,N),h=e.map((v,m)=>v+d[m]*f-o[m]);poly.push([+h[0].toFixed(4),+dot(h,Y).toFixed(4)])}}
 c.glass={o,tilt:-t,w:max(...poly.map(p=>Math.abs(p[0])))+.05,h:max(...poly.map(p=>Math.abs(p[1])))+.04,poly,half:hypot(y1-y0,b[2]-a[2])/2+.02}}
const LOOK=[{pad:'soft',fas:'hard',low:'hard',door:'hard',trim:'satin',pil:'pillar',head:'headg',hide:'leather',st:'stitch',ring:'chrome'},{pad:'softb',fas:'softb',low:'beigei',door:'beigei',trim:'woodi',pil:'pillarb',head:'head',hide:'leatherb',st:'stitchb',ring:'brass'},{pad:'softg',fas:'hardg',low:'softg',door:'hardg',trim:'gloss',pil:'pillar',head:'headg',hide:'leather',st:'stitch',ring:'satin'}]
const frame=(o,ry=0,rx=0)=>{const R=euler(rx,ry,0);return {o,ry,rx,put:(...m)=>place(join(m),o[0],o[1],o[2],R),at:(a,b,c)=>[R[0]*a+R[1]*b+R[2]*c+o[0],R[3]*a+R[4]*b+R[5]*c+o[1],R[6]*a+R[7]*b+R[8]*c+o[2]],solid:q=>move(q,o[0],o[1],o[2],rx,ry,0)}}
const clusterF=k=>{const c=COCKPIT[k].cluster;return frame(c.o,c.yaw,c.pitch)},stackF=k=>{const c=COCKPIT[k].stack;return frame(c.o,c.yaw,c.pitch)}
// Pictogram cells start at 100: sixteen per row in their own atlas.
const icon=(id,x,y,z,w,h=w)=>patch(null,(u,v)=>[x+w*(u-.5),y+h*(v-.5),z],1,1,0,{uv:[100+id+.002,0,100+id+.998,1]})
export const ICON=['hazard','light','fog','rearfog','beacon','fan','defrost','snow','auto','recirc','seat','lock','up','down','mirror','phone','volup','voldn','next','prev','home','map','music','menu','plus','minus','set','res','dist','horn','lane','diff','asr','kneel','blind','lamp','tacho','retard','manual','drive','ok','back','ac','max','rear','temp','bell','wifi','star','bed','steer','eco']
const I_=n=>{const i=ICON.indexOf(n);if(i<0)throw Error('нет пиктограммы '+n);return i}
export function lining(m,k){
 const g='static',L=LOOK[k],{q,outer}=shells(k),ws=q.ws,sw=q.sw,skin=off(outer,-.050),core=off(outer,-.100)
 const cut=[prism('z',inset(ws,-.004),-2,-.6,.02),both(prism('x',inset(sw,-.004),.5,2,.02))]
 // Only what the driver sees keeps the tight tolerance; the bunk wall and the roof behind stay coarse.
 const node=D(skin,.022,core,...cut),[near,behind]=carve(contour(node,.0115),(x,y,z)=>max(z-.55,y-3.50))
 const body=join([shade(refine(reduce(near,.00052,.016),()=>.030),50,node),shade(refine(reduce(behind,.0012,.022),()=>.30),50,node)])
 const top=max(...ws.map(p=>p[1])),fine=body,[rest,roof]=carve(fine,(x,y,z)=>y-(top+.045+.07*smooth(-1.0,-.4,z))),[low,pillars]=carve(rest,(x,y,z)=>y-2.035)
 m.add(g,L.head,roof);m.add(g,L.pil,pillars);m.add(g,L.door,low);m.log('lining')
 // Overhead shelf with lids, tachograph, reading lamps.
 const sh=I(.02,off(outer,-.062),IP(.05,2.3,box(0,3.26,-1.02,2.6,.36,.62,.004),field((x,y,z)=>-(y-3.075-.10*smooth(-.78,-1.20,z)*0-.055*((z+.72)/.5)**2),[-1.3,2.9,-1.5,1.3,3.6,-.6])))
 m.add(g,L.pil,trueSolid(sh,.0105,.00040,46));for(const x of [-.72,-.24,.24,.72])m.add(g,'gap',seam(sh,[[x,3.40,-.70],[x,3.10,-.70],[x,3.06,-.80],[x,3.05,-1.1]],.005))
 m.add(g,'gloss',block(-.02,3.185,-.704,.34,.062,.012,.004));m.add(g,'lcd',block(-.08,3.188,-.6975,.10,.022,.002,.0005));m.add(g,'key',...[.05,.085,.12].map(x=>block(x,3.186,-.697,.024,.024,.006,.003)))
 m.add(g,'white',pair(block(.50,3.072,-.83,.10,.006,.06,.002)))
 // Roller blind with brackets, headliner grab handles.
 const by=max(...ws.map(p=>p[1]))-.006,bz=land(outer,0,by,-1.3,-.075)[2];
 // Grab handle on the driver's pillar and its twin.
 const h=pipe(curve([[1.085,2.150,-1.085],[1.045,2.170,-1.035],[1.020,2.230,-1.005],[1.012,2.360,-1.000],[1.020,2.480,-1.015],[1.050,2.530,-1.055],[1.080,2.545,-1.105]],6),t=>.0135+.002*sin(t*PI),12);m.add(g,'plastic',h,mirrored(h))
 // Doors: sill, armrest, switch panel, pull, speaker, pocket.
 const x0=1.150,door=S(.035,I(.02,skin,box(1.16,1.78,-.38,.14,.56,1.46,.03)),IP(.04,2.3,box(1.075,2.005,-.52,.19,.095,.86,.012),field((x,y,z)=>y-2.043-.018*bell(z+.62,.28),[.9,1.9,-1.1,1.3,2.2,.2])))
 m.add(g,L.door,pair(solid(D(door,.008,box(1.02,1.80,-.36,.12,.20,.62,.05),box(1.04,2.03,-.20,.075,.05,.17,.02)),.0085,{err:.0007})));const swp=S(.02,box(1.070,2.046,-.62,.105,.022,.30,.010));m.add(g,'gloss',pair(solid(swp,.005)))
 const keyTop=(x,z,id,w=.036,d=.044)=>[block(x,2.0605,z,w,.012,d,.003),id];for(const s of [-1,1])for(const [i,n] of ['up','down','lock','mirror'].entries()){const x=s*(1.050+(i%2)*.044),z=-.70+(i>>1)*.052;m.add(g,'key',block(x,2.060,z,.038,.012,.046,.0035));m.add(g,'white',patch(null,(u,v)=>[x+.020*(u-.5),2.0665,z-.022*(v-.5)],1,1,0,{uv:[100+I_(n)+.002,0,100+I_(n)+.998,1],away:[0,1,0]}))}
 m.add(g,'key',pair(revolve([[2.056,.024],[2.072,.023],[2.076,.018],[2.076,.001]],24,'y',[1.072,0,-.545])));m.add(g,L.ring,pair(revolve([[2.056,.027],[2.060,.027],[2.060,.024]],24,'y',[1.072,0,-.545])))
 m.add(g,k===1?'woodi':k===2?'ambient':'satin',pair(block(1.0795,1.975,-.45,.008,k===2?.006:.026,.72,.0025)));m.add(g,'steelm',pair(pipe(curve([[1.085,1.93,-.02],[1.060,1.935,-.06],[1.055,1.94,-.14],[1.082,1.945,-.19]],5),.010,8)))
 m.add(g,'fin',pair(revolve([[1.092,.090],[1.086,.088],[1.082,.075],[1.086,.001]],30,'x',[0,1.70,.10])))
}
const across=(a,b,n)=>Array.from({length:n},(_,i)=>lerp(a,b,i/(n-1)))
function vent(F,cuts,m,L,x,y,w,h,z=0,k=0){
 // Recess in the dash, frame, slats, thumb wheel.
 const g='static';if(k===1){const r=min(w,h)/2;cuts.push(F.solid(cyl([x,y,z-.05],[x,y,z+.05],r,.003)));m.add(g,L.ring,F.put(revolve([[z+.001,r+.006],[z+.007,r+.004],[z+.007,r-.002],[z-.002,r-.004]],36,'z',[x,y,0])));for(let i=-3;i<=3;i++)m.add(g,'fin',F.put(place(block(0,0,0,2*sqrt(max(.0001,r*r-(i*r*.27)**2))-.006,.004,.020,.0015),x,y+i*r*.27,z-.012,euler(-.5,0,0))));m.add(g,'key',F.put(revolve([[z+.004,.001],[z+.003,.010],[z-.01,.012]].reverse(),16,'z',[x,y,0])));m.add(g,'fin',F.put(block(x,y,z-.045,2*r,2*r,.004,.001)));return}
 cuts.push(F.solid(box(x,y,z-.02,w,h,.09,.010)));const f=.007;m.add(g,k===2?'gloss':L.ring,F.put(solid(D(box(x,y,z+.001,w+.012,h+.012,.012,.0035),.002,box(x,y,z,w-.001,h-.001,.05,.008)),.0032,{err:.0004})))
 const n=max(3,Math.round(h/.0165));for(let i=0;i<n;i++)m.add(g,'fin',F.put(place(block(0,0,0,w-.004,.0032,.020,.0012),x,y+h*((i+.5)/n-.5),z-.014,euler(-.42,0,0))));m.add(g,'fin',F.put(block(x,y,z-.050,w,h,.004,.001)),F.put(...across(-.30,.30,3).map(t=>block(x+t*w,y,z-.030,.003,h-.004,.016,.001))));m.add(g,'key',F.put(block(x,y,z-.001,w*.30,.011,.012,.003)));m.add(g,k===2?'ambient':'steelm',F.put(block(x,y,z+.0055,w*.20,.0025,.001,.0004)))
}
export function dash(m,k){
 const g='static',L=LOOK[k],C=clusterF(k),K=stackF(k),spec=COCKPIT[k],{outer}=shells(k),cuts=[],room=off(outer,-.064)
 // Pad across the cab: profile in the side view, swept with a gentle crown.
 const pf=P([-1.55,2.20,.01],[-1.40,2.305,.05],[-1.12,2.345,.10],[-.975,2.318,.055],[-.945,2.235,.03],[-.965,2.055,.04],[-1.04,1.95,.06],[-1.06,1.50,.02],[-1.55,1.50,.01]),pad=prism('x',pf,-1.3,1.3,.004)
 const hw=spec.cluster.w/2,hh=spec.cluster.h/2,hood=k===2?IP(.03,2.4,box(0,.012,-.13,hw*2+.13,hh*2+.075,.30,.012),field((x,y,z)=>y-hh-.040+.10*x*x,[-1,-.3,-.4,1,.3,.3])):IP(.055,2.4,box(0,.006,-.13,hw*2+.16,hh*2+.13,.32,.012),field((x,y,z)=>y-hh-.050+.55*abs(x)**2.4+.03*z,[-1,-.4,-.5,1,.4,.3]))
 const lip=k===2?box(0,hh+.030,.030,hw*2+.10,.016,.11,.007):field((x,y,z)=>{const top=hh+.050-.55*abs(x)**2.4-.03*z;return max(abs(y-top+.011)-.011,abs(x)-hw-.066,abs(z-.02)-.052)},[-hw-.08,0,-.05,hw+.08,hh+.08,.09],1.2)
 const stack=IP(.035,2.4,box(0,-.045,-.16,.475,.60,.34,.010),field((x,y,z)=>z-.004+.10*max(0,-y-.17),[-.4,-.5,-.5,.4,.4,.2]))
 const eyeCut=C.solid(k===2?box(0,.0,.10,hw*2+.02,hh*2+.014,.26,.012):IP(.05,2.2,box(0,0,.10,hw*2+.045,hh*2+.030,.26,.006),field((x,y,z)=>y-hh-.018+.40*abs(x)**2.4,[-1,-.4,-.3,1,.4,.4])))
 cuts.push(eyeCut)
 // Vents beside the instruments, on the console and in front of the passenger.
 const PF=frame([0,2.168,-.944],0,.055);if(k!==2){vent(PF,cuts,m,L,-1.005,.030,.105,.120,0,k);vent(PF,cuts,m,L,.445,.020,.150,.080,0,k);vent(PF,cuts,m,L,1.010,.020,.130,.080,0,k);vent(K,cuts,m,L,.196,.075,.062,.180,.004,0)}else{vent(PF,cuts,m,L,-1.010,.048,.130,.044,0,2);vent(PF,cuts,m,L,.70,.052,.62,.036,0,2);vent(K,cuts,m,L,0,-.040,.30,.034,.004,2)}
 cuts.push(box(0,1.62,-.86,.0001,.0001,.0001));const tray=box(.62,2.352,-1.17,.88,.055,.22,.03);cuts.push(tray)
 const whole=I(.012,room,D(S(.026,S(.045,pad,C.solid(hood)),K.solid(stack)),.006,...cuts)),shape=trueSolid(whole,.0076,.00034,48),sk=K.solid(stack),[front,rest]=carve(refine(shape,()=>.026),(x,y,z)=>max(sk.at(x,y,z)-.004,-1.03-z)),[low,top]=carve(rest,(x,y,z)=>y-2.062);m.add(g,L.pad,top);m.add(g,L.low,low);m.add(g,L.fas,front);m.add(g,L.pad,trueSolid(C.solid(lip),.0050,.00025,46));m.log('dash')
 // Trim band, glovebox and airbag seams in front of the passenger.
 const face=I(.01,room,pad);const tb=(z0,y,h,a,b,mat,s0,s1)=>m.add(g,mat,solid(I(.003,layer(pad,'z',P([a,y-h/2,.004],[b,y-h/2,.004],[b,y+h/2,.004],[a,y+h/2,.004]),s0,s1,.002,[-1.05,-.8]),room),.004,{err:.0004}))
 if(k===0)tb(0,2.112,.030,.285,1.17,'satin',-.006,.0035);if(k===1){tb(0,2.085,.062,.285,1.17,'woodi',-.006,.0045);tb(0,2.121,.006,.285,1.17,'brass',-.004,.006)}if(k===2){tb(0,2.150,.056,.33,1.17,'gloss',-.006,.004);tb(0,2.114,.005,.33,1.17,'ambient',-.004,.0045);tb(0,2.114,.005,-1.17,-.87,'ambient',-.004,.0045)}
 m.add(g,'gap',seam(pad,[[.31,2.05,-.9],[1.10,2.05,-.9]],.004),seam(pad,P([.33,1.78,.03],[1.08,1.78,.03],[1.08,2.015,.03],[.33,2.015,.03]).map(([x,y])=>[x,y,-.9]),.005,{closed:true}),seam(pad,P([.36,-1.28,.03],[.98,-1.28,.03],[.98,-1.03,.03],[.36,-1.03,.03]).map(([x,z])=>[x,2.5,z]),.004,{closed:true}));m.add(g,'steelm',block(.70,1.985,-.955,.12,.014,.010,.003))
 // Column shroud and stalks on the wheel axis.
 const H=frame(spec.hub,0,spec.tilt);m.add(g,'hard',solid(I(.02,H.solid(IP(.035,2.4,box(0,-.020,-.185,.130,.135,.27,.006),field((x,y,z)=>y-.052+.12*max(0,-z-.12),[-.1,-.2,-.4,.1,.1,0]))),room),.006));m.add(g,'key',H.put(revolve([[-.045,.046],[-.032,.046],[-.030,.040]],28,'z')))
 for(const s of [-1,1]){m.add(g,'plastic',H.put(pipe([[s*.055,.018,-.075],[s*.11,.022,-.066],[s*.165,.020,-.050]],t=>.0085-.0015*t,10)),H.put(pipe([[s*.160,.020,-.0515],[s*.185,.020,-.045],[s*.225,.017,-.036]],t=>.0125+.0015*sin(t*PI),12)));m.add(g,'white',H.put(icon(I_(s<0?'light':'retard'),s*.192,.0195,-.0275,.016)),H.put(icon(I_(s<0?'steer':'manual'),s*.212,.0185,-.0215,.013)))}
 // Tunnel between the seats: cup holders, tray, gear selector.
 const tun=S(.04,box(.02,1.66,-.32,.56,.36,1.26,.05),box(.02,1.80,-.62,.40,.10,.50,.05));m.add(g,L.low==='beigei'?'softb':'hard',solid(D(tun,.008,cyl([.13,1.80,-.55],[.13,1.95,-.55],.042,.003),cyl([.13,1.80,-.44],[.13,1.95,-.44],.042,.003),box(-.07,1.87,-.50,.17,.08,.27,.02)),.010,{err:.001}));m.add(g,'hard',block(0,1.47,-.2,2.2,.02,2.0,.004))
 // Tray mat, light switch.
 m.add(g,'rubber',block(.62,2.3265,-1.17,.80,.004,.17,.001));if(k!==2){const S0=frame([-.880,2.205,-.9385],0,.055);m.add(g,'key',S0.put(revolve([[.018,.001],[.018,.016],[.012,.019],[0,.020]].reverse(),24,'z')),S0.put(block(0,0,.018,.006,.034,.010,.002)));m.add(g,L.ring,S0.put(revolve([[0,.025],[.003,.025],[.003,.020]],24,'z')))}
}
export function controls(m,k){
 const g='static',L=LOOK[k],C=clusterF(k),K=stackF(k),spec=COCKPIT[k],{w,h}=spec.cluster,n=spec.nav
 const key=(F,x,y,z,kw,kh,ic,o={})=>{m.add(g,o.mat??'key',F.put(block(x,y,z+.004,kw,kh,.012,.0028)));if(ic)m.add(g,'white',F.put(icon(I_(ic),x,y+(o.led?.002:0),z+.0104,min(kw,kh)*.74)));if(o.led)m.add(g,o.led,F.put(block(x,y-kh*.36,z+.0103,kw*.34,.0022,.0006,.0002)))}
 // Instruments: back plate, bezels, reset stalks.
 const cz=-.030;m.add(g,'gloss',C.put(block(0,0,cz-.006,w+.040,h+.030,.008,.002)))
 if(k!==2)for(const s of [-1,1]){const x=s*w*.302,r=h*.468;m.add(g,L.ring,C.put(revolve([[cz-.001,r+.006],[cz+.007,r+.004],[cz+.007,r+.0005],[cz+.0005,r-.0015]],56,'z',[x,0,0])));m.add(g,'key',C.put(revolve([[cz+.020,.001],[cz+.020,.0035],[cz,.004]].reverse(),10,'z',[x,-h*.60,0])))}
 else m.add(g,'satin',C.put(block(0,-h/2-.006,cz+.002,w+.02,.004,.008,.001)))
 // Console: screen bezel, side keys, knobs, rockers, climate, tachograph slot.
 const z=.004,bw=n.w+(k===2?.024:.074),bh=n.h+.030;m.add(g,'gloss',K.put(solid(D(box(n.x,n.y,z+(k===2?.016:.003),bw,bh,k===2?.020:.014,.006),.002,box(n.x,n.y,z+(k===2?.030:.014),n.w+.001,n.h+.001,.012,.002)),.0034,{err:.0004})));if(k===2)m.add(g,'satin',K.put(block(n.x,n.y-bh/2-.001,z+.016,bw-.02,.003,.018,.001)))
 if(k!==2){for(const s of [-1,1])for(let i=0;i<5;i++)key(K,s*(n.w/2+.019),n.y+.062-i*.0275,z+.0065,.026,.021,[['home','map','phone','music','menu'],['volup','voldn','next','prev','star']][s<0?0:1][i]);for(const s of [-1,1]){m.add(g,'key',K.put(revolve([[z+.028,.001],[z+.028,.0115],[z+.022,.0140],[z+.006,.0145]].reverse(),24,'z',[s*(n.w/2+.019),n.y-.078,0])));m.add(g,L.ring,K.put(revolve([[z+.009,.0165],[z+.012,.0165],[z+.012,.0145]],24,'z',[s*(n.w/2+.019),n.y-.078,0])))}}
 const yr=n.y+bh/2+.026,row=['lane','asr','hazard','diff','beacon','fog'];row.forEach((q,i)=>key(K,(i-2.5)*.0405-(k===2?0:.018),yr,z,.0365,.030,q,{mat:q==='hazard'?'red':'key',led:q==='hazard'?null:i%2?'lcd':'ambient'}))
 const yc=k===2?-.100:-.052,ks=k===2?.108:.098;m.add(g,'gloss',K.put(block(-.012,yc,z+.002,.315,.056,.010,.003)));m.add(g,'lcd',K.put(block(-.012,yc+.006,z+.0072,.070,.020,.0006,.0002)))
 for(const s of [-1,1]){const x=-.012+s*ks;m.add(g,'key',K.put(revolve([[z+.030,.001],[z+.030,.0180],[z+.024,.0212],[z+.006,.0220]].reverse(),32,'z',[x,yc,0])));m.add(g,L.ring,K.put(revolve([[z+.006,.0250],[z+.010,.0250],[z+.010,.0222]],32,'z',[x,yc,0])));m.add(g,'white',K.put(block(x,yc+.012,z+.0305,.0022,.010,.0006,.0002)),K.put(icon(I_(s<0?'fan':'temp'),x+s*.034,yc,z+.0076,.014)))}
 ;['defrost','ac','auto','recirc','max','seat','bed','rear'].forEach((q,i)=>key(K,-.012+(i-3.5)*.0370,yc-.046,z,.0335,.024,q,{led:i%3?null:'ambient'}))
 const yt=yc-.096;m.add(g,'gloss',K.put(block(-.012,yt,z+.002,.190,.050,.010,.003)));m.add(g,'gap',K.put(block(-.030,yt-.010,z+.0072,.115,.0035,.001,.0003)));m.add(g,'lcd',K.put(block(-.045,yt+.010,z+.0072,.074,.015,.0006,.0002)));for(const i of [0,1,2])m.add(g,'key',K.put(block(.032+i*.020,yt+.010,z+.008,.015,.014,.006,.002)))
 ;['kneel','blind','lamp','eco'].forEach((q,i)=>key(K,-.012+(i<2?i*.034-.146:(i-2)*.034+.112),yt,z,.0305,.040,q));m.add(g,'gap',K.put(block(-.012,yt-.064,z-.004,.30,.050,.018,.004)))
 // Parking brake lever with a yellow band.
 m.add(g,'gloss',K.put(block(.196,-.085,z+.002,.052,.110,.010,.004)));m.add(g,'plastic',K.put(pipe([[.196,-.110,z],[.196,-.098,z+.040],[.196,-.070,z+.062]],t=>.007+.003*t,10)));m.add(g,'red',K.put(solid(ell(.196,-.062,z+.066,.014,.017,.013),.004)))
 // Instrument lamps by the driver's knee.
 const PF=frame([0,2.090,-.957],0,.085);if(k!==2)['light','fog','rearfog','lamp'].forEach((q,i)=>key(PF,-1.042+i*.034,-.004,0,.0305,.026,q))
}
export function wheel(m,k){
 // Rim plane is XY, +Z looks at the driver. The hub sits at the origin.
 const g='wheel',L=LOOK[k],{R}=COCKPIT[k],flat=k===2,N=112
 const path=Array.from({length:N},(_,i)=>{const a=i/N*2*PI,s=sin(a),c=cos(a),f=flat?1-.085*smooth(-.62,-.93,s):1;return [c*R,s*R*f,0]}),grip=t=>{const a=t*2*PI,w=x=>{let d=abs(((a-x+3*PI)%(2*PI))-PI);return bell(d,.16)};return .0162+.0024*(w(.62)+w(PI-.62))+.0010*(w(0)+w(PI))}
 m.add(g,L.hide,pipe(path,t=>grip(t*(N-1)/N),18,{closed:true}))
 for(const a of [.86,PI-.86,-.30,PI+.30])m.add(g,'gap',torusCut(R,a,flat))
 const st=[];for(let i=0;i<210;i++){const a=(i+.5)/210*2*PI,f=flat?1-.085*smooth(-.62,-.93,sin(a)):1,r=R-.0118;st.push(place(block(0,0,0,.0013,.0046,.0013,.0004),cos(a)*r,sin(a)*r*f,.0118,euler(0,0,a+.32)))}m.add(g,L.st,st)
 // Spokes: two broad ones with keypads, two slim ones below.
 const slab=(x0,y0,x1,y1,w0,w1,z0,z1,t)=>{const l=hypot(x1-x0,y1-y0),nx=(x1-x0)/l,ny=(y1-y0)/l;return field((x,y,z)=>{const u=(x-x0)*nx+(y-y0)*ny,v=(y-y0)*nx-(x-x0)*ny,q=u/l,w=lerp(w0,w1,smooth(0,1,q)),zc=lerp(z0,z1,q);return rmax(rmax(abs(v)-w,abs(z-zc)-t,.007),max(-u,u-l),.004)},[min(x0,x1)-w0-.02,min(y0,y1)-w0-.02,min(z0,z1)-t,max(x0,x1)+w0+.02,max(y0,y1)+w0+.02,max(z0,z1)+t],1.1)}
 const hp=k===0?P([-.092,.060,.030],[.092,.060,.030],[.064,-.108,.030],[-.064,-.108,.030]):k===1?P([-.088,.066,.055],[.088,.066,.055],[.080,-.092,.050],[-.080,-.092,.050]):P([-.078,.048,.026],[.078,.048,.026],[.060,-.078,.026],[-.060,-.078,.026])
 const arms=both(U(slab(.055,.004,R-.004,-.012,.036,.026,.006,0,.0105),k===2?slab(.0,-.060,.0,-R*.90,.030,.034,.006,0,.010):slab(.035,-.070,R*.62,-R*.782,.021,.017,.006,0,.0095)))
 m.add(g,k===1?'softb':'hard',solid(S(.012,arms,prism('z',inset(hp,-.004),-.030,.014,.010)),.0036,{err:.0004}))
 const dome=IP(.013,2.4,prism('z',hp,-.02,.075,.002),field((x,y,z)=>z-.048+1.15*x*x+.95*(y+.018)**2,[-.12,-.13,-.03,.12,.1,.08]));m.add(g,k===1?'leatherb':'leather',solid(dome,.0032,{err:.0003}))
 const strip=pts=>pipe(curve(pts,8),.0030,8,{squash:.8});if(k===0)m.add(g,'satin',pair(join([solid(slab(.093,.052,.066,-.100,.0048,.0048,.022,.020,.012),.0025),solid(slab(.060,-.098,R*.60,-R*.765,.0052,.0046,.018,.006,.011),.0025)])));if(k===1)m.add(g,'brass',pipe(inset(hp,-.004).map(([x,y])=>[x,y,.026]),.0026,6,{closed:true}));if(k===2)m.add(g,'satin',pair(solid(slab(.081,.040,.062,-.074,.0032,.0032,.022,.020,.010),.0024)),block(0,-.150,.014,.052,.030,.004,.002))
 for(const s of [-1,1]){const x=s*(k===2?.128:.136),y=-.002;m.add(g,'gloss',solid(rbox(x,y,.0155,.078,.056,.012,.007,0,s*.05,0),.0032,{err:.0004}));const K=[['prev','volup','next','minus','voldn','plus'],['res','up','dist','back','down','ok']][s<0?0:1];K.forEach((q,i)=>{const a=x+(i%3-1)*.0238,b=y+(i<3?.0125:-.0125);m.add(g,'key',block(a,b,.0225,.0222,.0232,.007,.0022));m.add(g,'white',icon(I_(q),a,b,.0264,.0150))})}
 // Maker's name and the airbag mark on the pad.
 const at=(x,y)=>.0486-1.15*x*x-.95*(y+.018)**2;m.add(g,'white',patch(null,(u,v)=>{const x=.094*(u-.5),y=-.004+.0235*(v-.5);return [x,y,at(x,y)]},8,2,0,{uv:[200+k+.002,0,200+k+.998,1]}),patch(null,(u,v)=>{const x=.040*(u-.5),y=-.066+.010*(v-.5);return [x,y,at(x,y)]},3,1,0,{uv:[203.002,0,203.998,1]}));void strip
}
function torusCut(R,a,flat){const f=flat?1-.085*smooth(-.62,-.93,sin(a)):1,p=[];for(let i=0;i<=16;i++){const b=i/16*2*PI,r=.0184;p.push([cos(a)*(R+r*cos(b)),sin(a)*(R+r*cos(b))*f,r*sin(b)])}return pipe(p,.0009,5,{closed:true})}
export function extras(m,k){
 const g='extras',K=stackF(k),B=frame([.150,2.392,-1.115],-.42,-.10)
 // CB radio with a coiled lead, mounted on the pad.
 m.add(g,'plastic',B.put(solid(D(box(0,0,-.06,.182,.054,.165,.006),.002,box(0,0,.026,.170,.044,.012,.003)),.0042)),B.put(block(0,-.034,-.06,.15,.016,.10,.003)));m.add(g,'lcd',B.put(block(-.010,.006,.0208,.074,.019,.001,.0003)));m.add(g,'gloss',B.put(block(-.010,.006,.0200,.084,.027,.001,.0003)));for(const x of [-.070,.056,.078]){m.add(g,'key',B.put(revolve([[.040,.001],[.040,.0065],[.034,.0085],[.020,.0090]].reverse(),20,'z',[x,x>.07?-.008:.004,0])));m.add(g,'steelm',B.put(block(x,(x>.07?-.008:.004)+.004,.0405,.0012,.006,.0006,.0002)))}m.add(g,'key',...[-.040,-.020,0,.020].map(x=>B.put(block(x,-.0145,.023,.013,.008,.006,.002))))
 const cord=[];for(let j=0;j<=300;j++){const f=j/300,a=f*2*PI*26;cord.push([-.085+f*.02+.0062*cos(a),-.012-.115*sin(f*PI)*.55-.10*f,.030+.075*sin(f*PI)+.0062*sin(a)])}m.add(g,'rubber',B.put(pipe(cord,.0018,5)))
 // Sensor pod behind the glass, phone in its cradle, papers, sunglasses, badge.
 {const pod=solid(move(IP(.017,2.6,box(0,0,0,.088,.118,.034,.016),field((x,y,z)=>-z-.011-.55*x*x*3-.35*y*y*2,[-.05,-.07,-.03,.05,.07,.03])),.02,2.412,-1.262,-.22,0,0),.0042,{err:.0004});m.add(g,'plastic',pod,solid(S(.010,box(.02,2.340,-1.262,.052,.012,.058,.005),cap([.02,2.342,-1.262],[.02,2.375,-1.258],.011)),.004));m.add(g,'gloss',solid(move(box(0,.004,.0165,.066,.088,.0030,.0014),.02,2.412,-1.262,-.22,0,0),.0034));m.add(g,'lcd',place(block(0,-.046,.0186,.010,.0035,.0012,.0005),.02,2.412,-1.262,euler(-.22,0,0)))}
 // Foot of the cradle on the lip of the pad, between the instruments and the console.
 m.add(g,'plastic',solid(rbox(-.244,2.331,-1.000,.082,.017,.088,.007,.30,0,0),.0045,{err:.0004}));
 const F=frame([-.235,2.425,-1.035],.16,-.16);m.add(g,'plastic',F.put(block(0,-.030,-.016,.050,.060,.022,.006)),F.put(pair(block(.040,-.012,-.001,.010,.052,.020,.003))),F.put(pipe([[0,-.05,-.02],[0,-.090,-.035]],.010,8)));m.add(g,'gloss',F.put(solid(box(0,0,0,.074,.152,.0085,.004),.0036)));m.add(g,'satin',F.put(solid(D(box(0,0,-.0005,.0765,.1545,.0080,.0038),0,box(0,0,0,.0745,.1525,.03,.004)),.0024)))
 const T=(x,y,z,w,h,d,ry,mat,c=.002)=>m.add(g,mat,place(block(0,0,0,w,h,d,c),x,y,z,euler(0,ry,0)));T(.72,2.3345,-1.165,.225,.010,.165,.12,'blue',.003);T(.72,2.3415,-1.165,.210,.005,.150,.12,'paper',.001);m.add(g,'white',place(patch(null,(u,v)=>[.200*(u-.5),0,-.140*(v-.5)],1,1,0,{uv:[204.002,0,204.998,1],away:[0,1,0]}),.72,2.3446,-1.165,euler(0,.12,0)));T(.72,2.3465,-1.236,.060,.006,.016,.12,'steelm');T(.690,2.3475,-1.110,.140,.0075,.0075,.55,'blue',.003)
 const G=frame([.935,2.352,-1.13],-.45,-.10);for(const s of [-1,1]){m.add(g,'gloss',G.put(solid(ell(s*.033,0,0,.0275,.0205,.0035),.0032)));m.add(g,'brass',G.put(pipe(Array.from({length:22},(_,i)=>{const a=i/21*2*PI;return [s*.033+.028*cos(a),.021*sin(a),.0008]}),.0013,5)),G.put(pipe([[s*.060,.008,0],[s*.062,.006,-.030],[s*.020,-.004,-.055]],.0014,5)))}m.add(g,'brass',G.put(pipe([[-.007,.004,.001],[0,.008,.002],[.007,.004,.001]],.0014,5)))
 // Coffee in the tunnel holder.
 m.add(g,k===2?'steelm':'paper',revolve([[1.845,.030],[1.965,.0385]],32,'y',[.13,0,-.55]));m.add(g,'leatherb',revolve([[1.875,.0335],[1.925,.0370]],32,'y',[.13,0,-.55]));m.add(g,'plastic',revolve([[1.963,.0405],[1.972,.0405],[1.976,.034],[1.978,.030],[1.974,.028],[1.974,.001]],32,'y',[.13,0,-.55]))
}
export function furniture(m,k){
 const g='static',L=LOOK[k],{outer}=shells(k),seat=(x,z)=>S(.045,rbox(x,1.76,z,.52,.15,.52,.055,.05),cap([x-.23,1.80,z-.24],[x-.23,1.80,z+.22],.045),cap([x+.23,1.80,z-.24],[x+.23,1.80,z+.22],.045),rbox(x,2.16,z+.25,.50,.74,.13,.055,-.15),rbox(x,2.62,z+.33,.29,.20,.10,.045,-.10))
 m.add(g,'cloth2',solid(seat(.58,.05),.012,{err:.0012}),solid(I(.04,off(outer,-.070),U(box(0,1.86,.86,2.6,.24,.56,.05),box(0,2.55,1.02,2.6,1.2,.05,.02))),.020,{err:.002}));m.add(g,'gap',pair(pipe([[.41,1.835,-.18],[.41,1.838,.24]],.0025,4)))
 // Belt and its buckle beside the driver, trouser legs under the wheel.
 const p=X0,leg=s=>S(.05,cap([p+s*.105,1.86,.02],[p+s*.165,1.925,-.46],.092,.074),cap([p+s*.165,1.925,-.46],[p+s*.170,1.55,-.78],.068,.052));m.add(g,'hoodie',solid(U(leg(-1),leg(1)),.010,{err:.001}));m.add(g,'rubber',solid(U(ell(p-.170,1.505,-.86,.050,.045,.14),ell(p+.170,1.505,-.86,.050,.045,.14)),.010))
 // Pedals.
 for(const [x,w] of [[p+.10,.055],[p-.04,.075]])m.add(g,'rubber',place(block(0,0,0,w,.012,.12,.004),x,1.60,-1.02,euler(-.9,0,0)))
}
