// Steer, drive and trailer wheels: turned tyres with cut grooves, pierced rims, studs.
import {box,rbox,ball,ell,cap,cyl,tube,torus,prism,layer,lathe,field,spline,round,smooth,bell,curve,polyDist,graph,U,S,I,IP,D,both,off,shell,move,rmax,land} from './sdf.mjs'
import {solid,patch,pair,mirrored,seam,revolve,pipe,block,place,euler,join} from './mesh.mjs'
const {abs,max,min,hypot,cos,sin,PI,sqrt}=Math
export function wheels(m){
 // Tyre profile with a rounded shoulder; grooves and lugs are real geometry.
 const R=.522
 const tread=(g,w,n)=>{const h=w/2,pr=[[-h*.80,.293],[-h*.98,.330],[-h*1.02,.40],[-h*.985,.455],[-h*.92,.492],[-h*.86,R-.012],[-h*.80,R-.004]];for(const u of n===4?[-.60,-.2,.2,.6]:[-.5,0,.5]){const c=u*h*.92;pr.push([c-.007,R],[c-.005,R-.014],[c+.005,R-.014],[c+.007,R])}pr.push([h*.80,R-.004],[h*.86,R-.012],[h*.92,.492],[h*.985,.455],[h*1.02,.40],[h*.98,.330],[h*.80,.293]);m.add(g,'tyre',revolve(pr,72,'x'))
  const lug=[];for(let i=0;i<64;i++){const a=i/64*2*PI;for(const s of [-1,1])lug.push(place(block(0,0,0,.040,.0085,.016,.002),s*h*.895,cos(a)*(R-.0115),sin(a)*(R-.0115),euler(a,0,0)))}m.add(g,'tyre',lug)}
 const bolts=(g,x,r,n,q=.016)=>{const l=[];for(let i=0;i<n;i++){const a=i/n*2*PI;l.push(revolve([[x,q],[x+.022,q],[x+.026,q*.7],[x+.040,q*.62],[x+.042,.001]],6,'x',[0,cos(a)*r,sin(a)*r]))}m.add(g,'chrome',l)}
 const disc=(g,mat,pr,holes,r,hr)=>{const l=lathe(pr,'x'),c=[];for(let i=0;i<holes;i++){const a=(i+.5)/holes*2*PI;c.push(cyl([-.3,cos(a)*r,sin(a)*r],[.3,cos(a)*r,sin(a)*r],hr,.002))}m.add(g,mat,solid(D(l,.004,c),.0062,{err:.0007}))}
 const flange=(g,mat,x)=>m.add(g,mat,revolve([[x-.20,.262],[x-.06,.258],[x-.035,.262],[x-.012,.274],[x+.006,.288],[x+.011,.300],[x+.006,.306],[x-.002,.300]].reverse(),56,'x'))
 tread('wheelF',.300,4);flange('wheelF','rim',.135)
 disc('wheelF','rim',[[.020,.262],[.060,.262],[.100,.235],[.118,.200],[.122,.175],[.122,.10],[.110,.10],[.110,.17],[.106,.194],[.090,.226],[.052,.250],[.020,.250]],10,.212,.027)
 m.add('wheelF','hub',revolve([[.115,.135],[.150,.120],[.196,.100],[.214,.086],[.220,.06],[.220,.001]],36,'x'));bolts('wheelF',.120,.1675,10);m.add('wheelF','brake',revolve([[-.12,.25],[-.05,.25],[-.05,.10]],32,'x'))
 tread('wheelR',.285,3);m.add('wheelR','tyre',m.parts.filter(q=>q.group==='wheelR'&&q.mat==='tyre').map(q=>place(q,-.325)));flange('wheelR','rim',.128)
 disc('wheelR','rim',[[-.150,.262],[-.110,.262],[-.085,.238],[-.076,.205],[-.076,.10],[-.088,.10],[-.088,.198],[-.098,.228],[-.120,.250],[-.150,.250]],10,.222,.026)
 m.add('wheelR','rim',revolve([[-.150,.258],[.120,.262]].reverse(),48,'x'));m.add('wheelR','hub',revolve([[-.080,.140],[.030,.128],[.058,.118],[.066,.098],[.066,.001]],36,'x'));bolts('wheelR',-.078,.1675,10)
 tread('wheelT',.385,4);flange('wheelT','rim',.178)
 disc('wheelT','rim',[[-.020,.262],[.020,.262],[.046,.236],[.055,.204],[.055,.10],[.043,.10],[.043,.196],[.034,.226],[.012,.250],[-.020,.250]],10,.220,.026)
 m.add('wheelT','rim',revolve([[-.02,.258],[.170,.262]].reverse(),48,'x'));m.add('wheelT','hub',revolve([[.050,.118],[.110,.105],[.135,.090],[.142,.06],[.142,.001]],32,'x'));bolts('wheelT',.053,.1675,10);m.add('wheelT','brake',revolve([[-.17,.25],[-.06,.25],[-.06,.10]],32,'x'))
}
