// Passenger cars and vans of the traffic. Origin: road plane under the middle of the car, front along -Z.
import {box,rbox,ell,cap,cyl,torus,prism,layer,lathe,field,spline,round,smooth,bell,curve,polyDist,graph,U,S,I,IP,D,both,off,rmax,land} from './sdf.mjs'
import {carve,solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
import {P,lerp,cell,ART,inset} from './base.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt}=Math
// roof, hood: height by z. front, rear: inset by height. ws, rw: windscreen and rear glass lines [z, y, dz/dy].
export const CARS={
 hatch:{L:2.13,W:.895,za:-1.31,zr:1.30,R:.316,roof:[[-.75,1.26],[-.42,1.40],[0,1.468],[.55,1.470],[1.1,1.428],[1.6,1.345]],hood:[[-2.13,.60],[-2.0,.725],[-1.7,.815],[-1.3,.885],[-.95,.935],[-.4,.955],[.6,.985],[1.6,1.03],[2.13,1.04]],
  front:[[.16,.12],[.30,.02],[.46,0],[.60,.015],[.72,.07],[.9,.32]],rear:[[.16,.14],[.34,.025],[.52,0],[.72,.02],[.92,.06],[1.06,.09]],ws:[-1.05,.93,1.38],rw:[1.93,1.03,-.86],c:.24,b:[.22],
  lamp:[[.50,.665,.02],[.90,.70,.02],[.93,.785,.02],[.56,.735,.03]],grille:[[-.42,.635,.02],[.42,.635,.02],[.46,.70,.02],[-.46,.70,.02]],intake:[[-.62,.23,.05],[.62,.23,.05],[.52,.42,.05],[-.52,.42,.05]],tail:[[.60,.78,.03],[1,.80,.02],[1,.98,.02],[.66,.95,.04]],plate:.62},
 estate:{L:2.39,W:.915,za:-1.44,zr:1.42,R:.33,roof:[[-.8,1.27],[-.42,1.41],[0,1.468],[.7,1.478],[1.5,1.455],[2.1,1.40]],hood:[[-2.39,.60],[-2.26,.735],[-1.9,.835],[-1.45,.905],[-1.05,.95],[-.4,.965],[.8,.995],[1.9,1.03],[2.39,1.04]],
  front:[[.16,.13],[.30,.02],[.46,0],[.62,.012],[.74,.06],[.92,.32]],rear:[[.16,.14],[.34,.025],[.52,0],[.72,.02],[.92,.05],[1.06,.08]],ws:[-1.12,.94,1.42],rw:[2.27,1.04,-.62],c:.20,b:[.22,1.16],rails:true,
  lamp:[[.46,.655,.02],[.91,.70,.02],[.94,.775,.02],[.52,.725,.03]],grille:[[-.36,.52,.03],[.36,.52,.03],[.40,.715,.03],[-.40,.715,.03]],intake:[[-.68,.24,.04],[.68,.24,.04],[.60,.38,.04],[-.60,.38,.04]],tail:[[.52,.80,.02],[1,.80,.02],[1,.95,.03],[.58,.93,.03]],plate:.60},
 sedan:{L:2.36,W:.915,za:-1.43,zr:1.40,R:.33,roof:[[-.75,1.26],[-.40,1.385],[0,1.44],[.4,1.442],[.9,1.40],[1.4,1.27]],hood:[[-2.36,.60],[-2.23,.735],[-1.85,.835],[-1.42,.905],[-1.02,.95],[-.4,.965],[.8,.995],[1.5,1.045],[2.15,1.055],[2.36,1.01]],
  front:[[.16,.13],[.30,.02],[.46,0],[.62,.012],[.74,.06],[.92,.32]],rear:[[.16,.14],[.34,.025],[.52,0],[.74,.015],[.95,.055],[1.06,.12]],ws:[-1.10,.94,1.42],rw:[1.74,1.05,-1.75],c:.22,b:[.24],
  lamp:[[.48,.66,.02],[.91,.70,.02],[.94,.77,.02],[.54,.73,.03]],grille:[[-.40,.50,.04],[.40,.50,.04],[.44,.71,.03],[-.44,.71,.03]],intake:[[-.70,.235,.04],[.70,.235,.04],[.62,.37,.04],[-.62,.37,.04]],tail:[[.56,.84,.02],[1,.82,.02],[1,.955,.03],[.60,.96,.03]],plate:.62},
 suv:{L:2.31,W:.935,za:-1.36,zr:1.34,R:.368,roof:[[-.8,1.44],[-.45,1.605],[0,1.672],[.7,1.675],[1.4,1.635],[2.0,1.55]],hood:[[-2.31,.78],[-2.19,.93],[-1.8,1.02],[-1.4,1.065],[-1.05,1.10],[-.4,1.115],[.8,1.145],[1.8,1.19],[2.31,1.20]],
  front:[[.20,.13],[.36,.02],[.55,0],[.76,.01],[.90,.05],[1.06,.30]],rear:[[.20,.14],[.40,.02],[.60,0],[.85,.015],[1.05,.05],[1.2,.09]],ws:[-1.10,1.09,1.18],rw:[2.16,1.19,-.74],c:.24,b:[.22,1.20],rails:true,clad:true,
  lamp:[[.46,.815,.02],[.92,.845,.02],[.95,.925,.02],[.52,.89,.03]],grille:[[-.42,.62,.04],[.42,.62,.04],[.45,.875,.03],[-.45,.875,.03]],intake:[[-.66,.30,.04],[.66,.30,.04],[.60,.50,.04],[-.60,.50,.04]],tail:[[.60,.90,.02],[1,.90,.02],[1,1.13,.02],[.68,1.12,.03]],plate:.72},
 mpv:{L:2.27,W:.92,za:-1.37,zr:1.38,R:.325,roof:[[-1.0,1.42],[-.6,1.63],[-.1,1.755],[.7,1.785],[1.5,1.765],[2.1,1.71]],hood:[[-2.27,.68],[-2.14,.84],[-1.8,.94],[-1.4,1.0],[-1.1,1.035],[-.4,1.045],[.8,1.06],[1.8,1.085],[2.27,1.09]],
  front:[[.18,.12],[.32,.02],[.50,0],[.68,.012],[.82,.06],[1.0,.30]],rear:[[.18,.12],[.36,.02],[.56,0],[.80,.01],[1.0,.03],[1.12,.05]],ws:[-1.30,1.03,1.22],rw:[2.20,1.10,-.26],c:.17,b:[.08,1.20],rails:true,
  lamp:[[.54,.70,.03],[.93,.75,.03],[.95,.885,.03],[.60,.825,.04]],grille:[[-.46,.66,.03],[.46,.66,.03],[.50,.80,.03],[-.50,.80,.03]],intake:[[-.60,.26,.04],[.60,.26,.04],[.54,.46,.04],[-.54,.46,.04]],tail:[[.80,.82,.02],[1,.82,.02],[1,1.35,.03],[.84,1.33,.03]],plate:.74},
 van:{L:2.96,W:1.0,za:-2.0,zr:1.66,R:.345,roof:[[-1.75,1.78],[-1.4,2.18],[-1.05,2.42],[-.6,2.56],[.2,2.60],[2.5,2.60],[2.96,2.585]],hood:[[-2.96,.80],[-2.84,.98],[-2.6,1.09],[-2.35,1.17],[-2.1,1.22],[-1.2,1.22],[1.0,1.22],[2.96,1.22]],
  front:[[.20,.12],[.36,.02],[.55,0],[.80,.012],[.95,.06],[1.14,.30]],rear:[[.20,.06],[.40,.01],[.60,0],[1.2,0],[1.4,.0]],ws:[-2.18,1.22,.86],rw:[2.955,1.2,-.012],c:0,b:[],clad:true,box:true,
  lamp:[[.58,.82,.03],[.93,.87,.03],[.95,1.06,.03],[.66,1.0,.04]],grille:[[-.52,.66,.04],[.52,.66,.04],[.56,.92,.03],[-.56,.92,.03]],intake:[[-.66,.30,.04],[.66,.30,.04],[.60,.50,.04],[-.60,.50,.04]],tail:[[.90,.95,.01],[1,.95,.01],[1,1.75,.02],[.90,1.75,.02]],plate:.80}
}
function shape(c){
 const {L,W}=c,roof=graph(spline(c.roof)),hood=graph(spline(c.hood)),F=graph(spline(c.front)),B=graph(spline(c.rear)),van=!!c.box,top=max(...c.roof.map(p=>p[1])),belt=spline(c.hood)
 const prof=spline(van?[[.15,.95],[.35,.985],[.7,1],[1.2,.995],[1.6,.985]]:[[.15,.93],[.32,.972],[.52,.995],[.68,1],[.82,.988],[.98,.955],[1.15,.91]]),Bx=[-W-.08,.12,-L-.08,W+.08,top+.08,L+.08]
 const plan=z=>1-.075*smooth(.50*L,L,-z)**1.6-(van?.01:.055)*smooth(.55*L,L,z)**1.6
 const crease=y=>.010*smooth(.705,.72,y)*smooth(.90,.74,y)
 const arch=(y,z)=>{let e=0;for(const q of [c.za,c.zr]){const r=hypot(y-c.R,z-q);e+=(c.clad?.018:.012)*bell(r-c.R-.055,.075)*smooth(c.R-.1,c.R+.05,y)}return e}
 const side=field((x,y,z)=>abs(x)-W*plan(z)*prof(y)+(van?0:crease(y))-arch(y,z),Bx,1.1),top0=field((x,y,z)=>{const [h,n]=hood(z);return (y-h+.055*(x/W)**2)*n},Bx,1.2)
 const front=field((x,y,z)=>{const [f,n]=F(y);return (-z-L+f+.115*x*x)*n},Bx,1.1),rear=field((x,y,z)=>{const [f,n]=B(y);return (z-L+f+(van?.0:.075)*x*x)*n},Bx,1.1)
 const low=IP(.075,2.2,IP(van?.07:.20,2.3,IP(.24,2.3,side,front),rear),top0),yb=c.ws[1],yt=top
 const gw=spline(van?[[1.0,.99],[1.4,.985],[1.9,.965],[2.35,.93],[2.6,.90]]:[[yb-.06,.945],[yb+.08,.905],[(yb+yt)/2,.825],[yt-.06,.735],[yt,.71]]),nf=1/hypot(1,c.ws[2]),nr=1/hypot(1,c.rw[2])
 const gs=field((x,y,z)=>(abs(x)-W*plan(z*.92)*gw(y))*.95,Bx),gr=field((x,y,z)=>{const [h,n]=roof(z);return (y-h+.045*x*x)*n},Bx,1.15),gf=field((x,y,z)=>-(z-c.ws[0]-(y-c.ws[1])*c.ws[2]-.13*x*x)*nf,Bx),gb=field((x,y,z)=>(z-c.rw[0]-(y-c.rw[1])*c.rw[2]+(van?0:.06)*x*x)*nr,Bx),fl=field((x,y,z)=>belt(z)-(van?.30:.075)-y,Bx)
 const green=I(.02,IP(van?.14:.085,2.3,IP(van?.10:.075,2.3,IP(van?.12:.07,2.3,gs,gf),gb),gr),fl),body=S(van?.05:.045,low,green)
 return {low,green,body,side,roofY:z=>roof(z)[0],belt,top}
}
export function car(m,name){
 const c=CARS[name],{L,W,R,za,zr}=c,s=shape(c),{body,low,green}=s,g='car',van=!!c.box,wx=p=>p.map(([x,y,r])=>[x*W,y,r])
 const fx=(poly,a,b,lim)=>layer(low,'z',poly,a,b,.004,[-L-.2,lim]),bx=(poly,a,b,lim)=>layer(low,'z',poly,a,b,.004,[lim,L+.2])
 // Window openings.
 const yb=c.ws[1],zw=y=>c.ws[0]+(y-yb)*c.ws[2],zb=y=>c.rw[0]+(y-c.rw[1])*c.rw[2],up=z=>s.roofY(z)-(van?.24:.105),lowline=z=>s.belt(z)+(van?.10:.030)
 const roofline=max(...c.roof.map(p=>p[1]));let yT=yb;while(yT<s.roofY(zw(yT))-.02)yT+=.005;let yR=c.rw[1];while(yR<s.roofY(zb(yR))-.02)yR+=.005
 const ws=P([-.80*W,yb+(van?.05:.030),.06],[.80*W,yb+(van?.05:.030),.06],[(van?.80:.665)*W,yT-.055,.07],[-(van?.80:.665)*W,yT-.055,.07]),rw=van?null:P([-.70*W,c.rw[1]+.035,.05],[.70*W,c.rw[1]+.035,.05],[.62*W,yR-.055,.06],[-.62*W,yR-.055,.06])
 let sw;if(van)sw=P([zw(1.30)+.20,1.36,.05],[zw(1.95)+.10,1.98,.08],[-.98,2.06,.08],[-.98,1.29,.06],[zw(1.30)+.52,1.27,.10]);else{const z0=zw(lowline(-.6))+.17,z1=zb(lowline(1.6)+.02)-(c.c+.02),t0=zw(up(zw(yT)+.15))+.13,t1=zb(up(1.4))-c.c-.10,mid=[.33,.66].map(t=>lerp(t0,t1,t));sw=P([z0,lowline(z0)+.01,.02],[t0,up(t0),.07],...mid.map(z=>[z,up(z)]),[t1,up(t1)-.01,.08],[z1,lowline(z1)+.02,.05],[lerp(z0,z1,.5),lowline(lerp(z0,z1,.5))])}
 const wells=[za,zr].map(z=>cyl([W-.40,R,z],[W+.2,R,z],R+.052,.004)),cuts=[off(body,-.058),prism('z',ws,-L-.3,.1),both(prism('x',sw,.3,W+.3)),both(U(wells))]
 if(rw)cuts.push(prism('z',rw,.2,L+.3))
 // Front lamps, grille, intake.
 const lamp=P(...wx(c.lamp)),gri=P(...wx(c.grille)),inn=P(...wx(c.intake)),lz=-L+.52
 cuts.push(both(prism('z',lamp,-L-.2,lz)),fx(gri,-.2,.1,-L+.6),fx(inn,-.2,.1,-L+.6))
 const lx=c.lamp.reduce((a,p)=>a+p[0],0)/4*W,ly=c.lamp.reduce((a,p)=>a+p[1],0)/4,r=.030
 m.add(g,'gloss',pair(solid(I(.003,prism('z',off2(lamp),-L-.2,lz+.03),field((x,y,z)=>max(low.at(x,y,z)+.030,-.09-low.at(x,y,z)),[.2,.4,-L-.1,W+.1,1.2,lz+.03])),.014)),solid(fx(off2(gri),-.12,-.055,-L+.6),.024),solid(fx(off2(inn),-.13,-.065,-L+.6),.024))
 for(const d of [-.105,.045]){const x=lx+d*(van?.6:1),q=land(low,x,ly+d*.10,-L,-.012);m.add(g,'bowl',pair(revolve([[q[2]+.024,.001],[q[2]+.018,r*.6],[q[2],r]],16,'z',[x,q[1],0])));m.add(g,'led',pair(revolve([[q[2]+.004,.001],[q[2]+.008,r*.4],[q[2]+.02,r*.55]],12,'z',[x,q[1],0])))}
 {const e=c.lamp,q=[0,1,2,3,4,5].map(i=>{const t=i/5,x=lerp(e[0][0]+.03,e[1][0]-.015,t)*W,y=lerp(e[0][1],e[1][1],t)+.016;return land(low,x,y,-L+.35*t*t*t,-.006)});m.add(g,'drl',pair(pipe(q,.0065,5)));const a=land(low,(e[2][0]-.02)*W,(e[1][1]+e[2][1])/2,-L+.36,-.008);m.add(g,'turnr',place(block(0,0,0,.02,.05,.06,.006),...a));m.add(g,'turnl',place(block(0,0,0,.02,.05,.06,.006),-a[0],a[1],a[2]))}
 const bars=(poly,n,mat,s0)=>{const y0=min(...poly.map(p=>p[1])),y1=max(...poly.map(p=>p[1])),w=max(...poly.map(p=>p[0]));for(let i=0;i<n;i++){const y=lerp(y0,y1,(i+.5)/n);m.add(g,mat,patch(low,(u,v)=>[lerp(-w,w,u)*.99,y+(v-.5)*(y1-y0)/n*.42,-L-.1],10,1,s0))}};bars(gri,van?4:5,'plastic',-.026);bars(inn,3,'plastic',-.04)
 if(!van)m.add(g,'chrome',patch(low,(u,v)=>[lerp(-.44*W,.44*W,u),c.grille[2][1]+.004+.010*v,-L-.1],12,1,.004))
 m.add(g,'chrome',patch(low,(u,v)=>[.045*(2*u-1),(c.grille[0][1]+c.grille[2][1])/2+.035*(2*v-1),-L-.1],3,3,-.008))
 // Skin above, unpainted sills and valances below.
 const yv=c.clad?.36:.235,skin=I(.002,body,field((x,y,z)=>yv-y,[-W-.1,.1,-L-.1,W+.1,3,L+.1])),lowr=I(.002,off(body,.004),field((x,y,z)=>max(y-yv+.004,.165-y),[-W-.1,.1,-L-.1,W+.1,yv+.05,L+.1])),lim=()=>.17
 {const [lining,sheet]=carve(solid(D(skin,.004,cuts),.0185,{err:.0017,limit:lim,base:body}),(x,y,z)=>body.at(x,y,z)+.040);m.add(g,'paint',sheet);m.add('cabin','trim',lining)}m.add(g,'plastic',solid(D(lowr,.004,off(body,-.058),both(U(wells)),fx(inn,-.2,.1,-L+.6)),.020,{err:.002,limit:()=>.25}))
 m.add(g,'frame',block(0,.21,0,W*1.5,.03,L*2-.62,.01));m.add(g,'plastic',pair(join([za,zr].map(z=>solid(field((x,y,Z)=>{const q=hypot(y-R,Z-z);return max(q-R-.075,R+.054-q,abs(x-W+.215)-.185,.2-y)},[W-.41,.18,z-R-.1,W,2*R+.12,z+R+.1]),.024)))))
 if(c.clad)m.add(g,'plastic',pair(join([za,zr].map(z=>solid(I(.004,layer(low,'x',P(...Array.from({length:25},(_,i)=>{const a=-1.95+i*3.9/24;return [z+sin(a)*(R+.105),R+cos(a)*(R+.105)]}),...Array.from({length:25},(_,i)=>{const a=1.95-i*3.9/24;return [z+sin(a)*(R+.050),R+cos(a)*(R+.050)]})),-.03,.007,.005,[.4,W+.2]),field((x,y,z)=>.2-y,[0,.1,-L,W+.1,2,L])),.015)))))
 // Glass, black pillars and frames.
 const gl=(f,a,b)=>patch(green,f,a,b,-.018),y0=yb-.02,y1=yT+.02;m.add('glass','glass',gl((u,v)=>[(-.86+1.72*u)*W*(van?1:lerp(1,.86,v)),lerp(y0,y1,v),zw(lerp(y0,y1,v))-.2],12,7));if(rw)m.add('glass','glass',gl((u,v)=>[(-.78+1.56*u)*W*lerp(1,.9,v),lerp(c.rw[1]-.01,yR+.01,v),zb(lerp(c.rw[1],yR,v))+.2],10,6))
 {const Z0=min(...sw.map(p=>p[0]))-.03,Z1=max(...sw.map(p=>p[0]))+.03,Y0=min(...sw.map(p=>p[1]))-.03,Y1=max(...sw.map(p=>p[1]))+.03;m.add('glass','glass',pair(gl((u,v)=>[W,lerp(Y0,Y1,v),lerp(Z0,Z1,u)],14,6)))}
 m.add(g,'gloss',pair(solid(D(layer(green,'x',sw,-.034,-.004,.003,[.3,W+.2]),.003,prism('x',inset(sw,.020),0,W+.4)),.013,{err:.0014})),solid(D(layer(green,'z',ws,-.034,-.004,.003,[-L,.2]),.003,prism('z',inset(ws,.022),-L-.4,.4)),.014,{err:.0014}));if(rw)m.add(g,'gloss',solid(D(layer(green,'z',rw,-.034,-.004,.003,[.1,L+.1]),.003,prism('z',inset(rw,.022),0,L+.4)),.014,{err:.0014}))
 for(const z of c.b)m.add(g,'gloss',pair(solid(I(.003,layer(green,'x',P([z-.045,lowline(z)-.02,.01],[z+.045,lowline(z)-.02,.01],[z+.055,up(z)+.02,.01],[z-.025,up(z)+.02,.01]),-.040,-.006,.003,[.3,W+.2])),.014)))
 // Rear lamps, plates, trim.
 const tail=P(...wx(c.tail));m.add(g,'stop',pair(solid(bx(tail,-.03,.005,van?L-.14:L-.36),.013,{err:.0014})));{const y=(c.tail[0][1]+c.tail[2][1])/2,x=(c.tail[0][0]*.55+c.tail[1][0]*.45)*W,q=x=>land(low,x,y,L,.0065);const a=q(x);m.add(g,'back',pair(patch(low,(u,v)=>[x+.05*(u-.5),y-.018+.03*v,L+.1],2,1,.0065)));m.add(g,'turnr',patch(low,(u,v)=>[x+.075+.07*(u-.5),y-.018+.03*v,L+.1],2,1,.0068));m.add(g,'turnl',patch(low,(u,v)=>[-x-.075+.07*(u-.5),y-.018+.03*v,L+.1],2,1,.0068))}
 const py=c.plate;m.add(g,'white',patch(low,(u,v)=>[.26*(1-2*u),(van?.58:.47)+.112*(v-.5),-L-.1],6,1,.010,{uv:cell(ART.plateF+16)}),patch(low,(u,v)=>[.26*(2*u-1),py+.112*(v-.5),L+.1],6,1,.004,{uv:cell(ART.plateF+16)}))
 if(!van)m.add(g,'plastic',solid(bx(P([-.62*W,.20,.03],[.62*W,.20,.03],[.55*W,.30,.03],[-.55*W,.30,.03]),-.03,.006,L-.4),.018));m.add(g,'reflex',pair(patch(low,(u,v)=>[.70*W+.13*(u-.5),(c.clad?.48:.34)+.022*(v-.5),L+.1],3,1,.004)))
 // Mirrors, handles, wipers, rails, aerial.
 const mz=zw(yb)+(van?.50:.42),mh=van?1.52:yb+.075,mg=van?[.09,.17,.085]:[.115,.070,.085];m.add(g,van?'plastic':'paint',pair(solid(ell(W+(van?.16:.085),mh,mz,...mg),.013,{err:.0014})));m.add(g,'plastic',pair(solid(cap([W*.90,mh-.06,mz+.03],[W+.05,mh-.03,mz],.022),.012)));m.add(g,'mirror',pair(place(block(0,0,0,mg[0]*1.45,mg[1]*1.4,.012,.004),W+(van?.16:.085),mh,mz+mg[2]*.82)))
 const gapline=(p,cl=false)=>pair(seam(body,p.map(([z,y])=>[W+.02,y,z]),.0075,{closed:cl,lift:.0015}))
 if(van){m.add(g,'gap',gapline([[zw(1.30)+.10,1.24],[zw(1.30)+.12,.52],[-.94,.52],[-.94,2.10]]),gapline([[-.80,.50],[-.80,2.20],[.42,2.20],[.42,.50],[-.80,.50]]),seam(body,[[0,.60,L],[0,2.40,L]],.010),pair(seam(body,[[.88,.60,L],[.88,2.42,L]],.008)));m.add(g,'plastic',pair(patch(body,(u,v)=>[W+.02,.60+.055*v,lerp(-.95,zr-.45,u)],16,1,.006)),pair(patch(body,(u,v)=>[W+.02,1.86+.02*v,lerp(-.80,2.6,u)],20,1,.005)))}
 else{const bz=c.b[0],df=zw(yb)+.20,rb=c.b[1]??zb(1.0)-c.c-.28;m.add(g,'gap',gapline([[df,lowline(df)],[df-.02,yb-.25],[df+.06,.33],[bz-.02,.30],[bz,yb-.1],[bz+.01,lowline(bz)]]),gapline([[bz-.02,.30],[min(rb,zr-.42),.31],[min(rb,zr-.30),.55],[min(rb+.05,zr-.02),2*R+.12],[min(rb+.10,zr+.12),lowline(rb)]]),pair(seam(body,[[.70*W,s.belt(-L+.25)-.02,-L+.18],[.80*W,s.belt(-1.6)-.02,(za-L)/2],[.80*W,s.belt(-1.2),zw(yb)-.12]],.007,{lift:.0015})),pair(seam(body,[[.56*W,c.tail[0][1]-.12,L],[.72*W,c.rw[1]-.02,L-.05]],.007)),seam(body,[[-.56*W,c.tail[0][1]-.12,L],[.56*W,c.tail[0][1]-.12,L]],.007));for(const z of [bz-.20,min(rb-.12,zr-.10)])m.add(g,'paint',pair(solid(layer(body,'x',P([z-.085,yb-.135,.012],[z+.085,yb-.135,.012],[z+.085,yb-.105,.012],[z-.085,yb-.105,.012]),-.01,.016,.007,[.4,W+.2]),.010)))}
 for(const d of [-1,1]){const y=yb+.03;m.add(g,'plastic',pipe([land(green,d*.30*W-.24*W,y,-L,.010),land(green,d*.30*W+.08*W,y+.035,-L,.014),land(green,d*.30*W+.42*W,y+.02,-L,.010)],.008,5))}
 if(c.rails)m.add(g,'satin',pair(pipe(curve([-.25,.2,.9,1.5,1.85].map((z,i)=>{const q=land(body,.60*W,s.roofY(z)+.05,z,i%4?.035:.004);return q}),4),.013,6)))
 if(!van)m.add(g,'paint',solid(ell(0,s.roofY(1.2)+.018,min(1.25,zb(yR)-.15),.018,.045,.075),.012));m.add(g,'steel',pipe([[-.50*W,.24,L-.12],[-.50*W,.24,L-.02]],.030,10))
 // Cabin seen through the glass, driver at the wheel.
 const sy=yb-.60,fz=zw(yb)+.95,seat=(x,z)=>S(.04,rbox(x,sy+.18,z,.46,.14,.46,.05,.08),rbox(x,sy+.50,z+.27,.44,.60,.12,.05,-.20),rbox(x,sy+.88,z+.35,.25,.16,.09,.04,-.15)),back=min(fz+.95,zr-.1)
 m.add('cabin','fabric',solid(U(seat(-.37,fz),seat(.37,fz),...(van?[]:[S(.04,rbox(0,sy+.18,back,1.15,.14,.44,.05,.05),rbox(0,sy+.50,back+.27,1.15,.60,.12,.05,-.22))])),.030,{err:.004}))
 m.add('cabin','trim',solid(I(.02,off(body,-.064),U(box(0,.30,0,W*2,.10,L*1.8,.01),IP(.05,2.3,box(0,yb-.24,zw(yb)+.12,W*2,.40,.62,.02),field((x,y,z)=>y-yb+.045+.05*max(0,z-zw(yb)-.2),[-2,.2,-L,2,2,L])),both(box(W*.92,yb-.30,.2,.10,.55,2.6,.02)),...(van?[box(0,1.4,-.90,2,2.6,.05,.01)]:[]))),.032,{err:.004}))
 const px=-.37,pz=fz;m.add('cabin','cloth',solid(S(.05,ell(px,sy+.52,pz+.13,.19,.26,.12),ell(px,sy+.74,pz+.12,.20,.09,.09),cap([px-.19,sy+.72,pz+.08],[px-.24,sy+.46,pz-.12],.05,.042),cap([px-.24,sy+.46,pz-.12],[px-.16,sy+.56,pz-.42],.042,.034),cap([px+.19,sy+.72,pz+.08],[px+.24,sy+.46,pz-.12],.05,.042),cap([px+.24,sy+.46,pz-.12],[px+.16,sy+.56,pz-.42],.042,.034)),.020,{err:.003}));m.add('cabin','skin',solid(U(ell(px,sy+.98,pz+.10,.072,.105,.088),cap([px,sy+.78,pz+.12],[px,sy+.90,pz+.11],.05)),.014,{err:.002}));m.add('cabin','hair',solid(D(ell(px,sy+1.005,pz+.115,.080,.098,.094),.004,box(px,sy+.93,pz+.02,.3,.17,.13,.02)),.014,{err:.002}))
 m.add('cabin','plastic',place(revolve([[-.012,.170],[0,.184],[.012,.170],[0,.156],[-.012,.170]],24,'z'),px,sy+.58,pz-.47,euler(-.5,0,0)))
}
const off2=p=>inset(p,-.012)
export function carWheel(m){
 // Unit radius .5 is scaled per car; five twin spokes.
 const R=.32,g='alloy';m.add(g,'tyre',revolve([[-.100,.205],[-.108,.235],[-.106,.285],[-.094,.308],[-.080,.318],[-.050,.3195],[-.047,.313],[-.041,.313],[-.038,.3195],[.038,.3195],[.041,.313],[.047,.313],[.050,.3195],[.080,.318],[.094,.308],[.106,.285],[.108,.235],[.100,.205]],40,'x'))
 const sp=[];for(let i=0;i<5;i++)for(const e of [-.13,.13]){const a=i/5*2*PI+e,b=i/5*2*PI+e*1.15;sp.push(cap([.066,cos(a)*.045,sin(a)*.045],[.080,cos(b)*.205,sin(b)*.205],.017,.013))}
 m.add(g,'rim',solid(U(S(.012,...sp,cyl([.045,0,0],[.078,0,0],.052,.008))),.0085,{err:.001}),revolve([[-.09,.202],[.075,.206],[.092,.214],[.100,.218],[.098,.208],[.080,.198],[-.09,.196]].reverse(),40,'x'));m.add(g,'brake',revolve([[-.02,.001],[.012,.001],[.012,.15]].slice(1).reverse(),28,'x'));m.add(g,'plastic',revolve([[-.09,.196],[-.03,.196],[-.03,.02]],28,'x'))
}
// Patrol livery: checkered reflective band, roof beacons.
export function livery(m,name){
 const c=CARS[name],s=shape(c),{body}=s,W=c.W,g='car';const a=c.za+c.R+.12,b=c.zr-c.R-.12,n=9,w=(b-a)/n
 for(let r=0;r<2;r++)for(let i=0;i<n;i++)m.add(g,(i+r)%2?'navy':'lime',pair(patch(body,(u,v)=>[W+.03,.50+r*.135+.130*v,a+w*(i+u)],3,2,.0035)))
 m.add(g,'navy',pair(patch(body,(u,v)=>[W+.03,.52+.20*v,-c.L+.30+(a-.55+c.L-.30)*u*.0+.18*u],3,2,.0035)))
 for(let i=0;i<8;i++)m.add(g,i%2?'navy':'lime',patch(body,(u,v)=>[(-.62+i*.155+.150*u)*W,.33+.10*v,c.L+.1],2,1,.004))
 const y=s.roofY(.18)+.075,bar=(x0,x1)=>solid(IP(.03,2.4,box((x0+x1)/2,y,.18,x1-x0,.095,.27,.004),field((x,y,z)=>-1,[-9,-9,-9,9,9,9])),.014)
 m.add(g,'bluer',bar(.20,.64));m.add(g,'bluel',bar(-.64,-.20));m.add(g,'white',bar(-.20,.20));m.add(g,'plastic',block(0,y-.055,.18,1.20,.03,.22,.008),block(.42,y-.075,.18,.06,.06,.12,.006),block(-.42,y-.075,.18,.06,.06,.12,.006))
}
