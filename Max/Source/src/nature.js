// Terrain, forest, meadow, cliffs and water of the Claude stage. The road profile stays in path.js.
import * as T from 'three'
import {pos,yaw,edge,region,tunnel,viaduct,bridge,settlement,chalets,ground,rand,sm,band,mix,clamp,noise,api,WALLS,wallTop,SCREENS,cropland,fieldKind} from './path.js'
import {geometry,add,patch,shared,road,apron} from './road.js'
import {makeLand,giveBack} from './land.js'
import {Pools} from './pools.js'
import {pic,flora,detail,forestry,meadow,scanned,SPRUCE,PINE,OAK,MAPLE,BIRCH,BUSH,REACH} from './flora.js'
const {abs,cos,sin,pow,PI,max,min,floor}=Math,V=T.Vector3
let terrain,cliffM,sea,rockM={}
// Explicit mip levels allow real branches: axes and layers that do not show are never sampled.
const ROCK=`
 float lodB;void lodBase(vec3 w){lodB=log2(max(length(dFdx(w)),length(dFdy(w)))*2048.+1e-6)-.6;}
 vec3 triR(sampler2D t,vec3 p,float s,vec3 b){float l=max(0.,lodB+log2(s));vec3 c=vec3(0.);p*=s;if(b.x>.03)c+=textureLod(t,p.zy,l).rgb*b.x;if(b.y>.03)c+=textureLod(t,p.xz,l).rgb*b.y;if(b.z>.03)c+=textureLod(t,p.xy,l).rgb*b.z;return c;}
 vec3 triN(sampler2D t,vec3 p,float s,vec3 b){float l=max(0.,lodB+log2(s));vec3 c=vec3(0.),q;p*=s;
 if(b.x>.03){q=textureLod(t,p.zy,l).rgb*2.-1.;c+=vec3(0.,q.y,q.x)*b.x;}if(b.y>.03){q=textureLod(t,p.xz,l).rgb*2.-1.;c+=vec3(q.x,0.,q.y)*b.y;}if(b.z>.03){q=textureLod(t,p.xy,l).rgb*2.-1.;c+=vec3(q.x,q.y,0.)*b.z;}return c;}`
const DECL=`varying vec3 wP;uniform sampler2D grassT,grassN,sparseT,forestT,cliffT,cliffN,cragT,gravelT,gravelN,concreteT;uniform vec3 lawnTint;uniform float snow,wet,clockTime;
 float hsh(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
 float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hsh(i),hsh(i+vec2(1,0)),f.x),mix(hsh(i+vec2(0,1)),hsh(i+vec2(1,1)),f.x),f.y);}
 float fbm(vec2 p){return vn(p)*.5+vn(p*2.13+7.)*.27+vn(p*4.7+3.)*.15+vn(p*9.6)*.08;}`+ROCK+`
 vec3 tone(vec3 c,vec3 avg,vec3 want){return want*mix(vec3(dot(c,vec3(.3,.6,.1))/dot(avg,vec3(.3,.6,.1))),c/avg,.38);}
 vec3 lawnTone(vec3 a,vec3 b,vec3 c,float dist,float n1,float n2,float n3){
 vec3 ga=tone(a,vec3(.251,.185,.081),vec3(.064,.082,.029)),gb=tone(b,vec3(.251,.185,.081),vec3(.068,.084,.030)),sp=tone(c,vec3(.069,.039,.005),vec3(.092,.084,.046));
 vec3 lawn=mix(mix(ga,gb,smoothstep(14.,70.,dist)*.75+.12),sp,smoothstep(.54,.82,n2+n3*.14)*.6);
 return lawn*lawnTint*mix(vec3(.94,1.01,.94),vec3(1.16,1.05,.95),smoothstep(.3,.74,n1))*(.76+.48*n2);}`
const VS={'#include <common>':'#include <common>\nvarying vec3 wP;','#include <begin_vertex>':'#include <begin_vertex>\nwP=(modelMatrix*vec4(position,1.)).xyz;'}
export const groundUniforms={}
function stoneColor(moss,turf){return `
 vec3 b=pow(abs(wn),vec3(5.));b/=b.x+b.y+b.z;vec3 bs=vec3(b.x,0.,b.z);
 vec3 q=wP+vec3(vn(wP.zy*.21),vn(wP.xz*.17),vn(wP.xy*.19))*1.3;
 // Beds run level across a face; seen from above the rock is broken slabs without a direction.
 r1=triR(cliffT,q,.092,bs);if(b.y>.03)r1+=textureLod(cragT,q.xz*.13,max(0.,lodB-2.94)).rgb*vec3(.95,.8,.6)*b.y;{float fd=smoothstep(50.,380.,length(vViewPosition));if(fd>.01)r1=mix(r1,triR(cragT,q.zyx+5.,.0091,b.zyx)*vec3(.95,.8,.6),fd*.8);}vec3 r2=triR(cragT,q+11.,.031,b);
 nn=triN(cliffN,q,.092,bs)*1.15+triN(cliffN,q+20.,.0235,bs)*.95;if(b.y>.03){vec2 gv=textureLod(gravelN,q.xz*.17,max(0.,lodB-3.56)).rg*2.-1.;nn+=vec3(gv.x,0.,gv.y)*b.y*1.4;}
 float mac=fbm(vec2(wP.x+wP.z,wP.y*1.9)*.037),streak=vn(vec2((wP.x+wP.z)*.55,wP.y*.045));
 r1=mix(vec3(dot(r1,vec3(.36,.42,.22))),r1,.13)*vec3(1.12,1.16,1.24);r2=mix(vec3(dot(r2,vec3(.33))),r2,.4);
 stone=r1*(.55+dot(r2,vec3(.72)))*mix(vec3(.80,.83,.88),vec3(1.12,1.04,.92),mac)*(.7+.42*smoothstep(.2,.75,streak));
 float mossy=smoothstep(.50,.84,wn.y+dot(r1,vec3(.5))*.7-.2+(mac-.5)*.6)*${moss}*(1.-smoothstep(.70,.95,vColor.r)*BARE);
 vec3 mossC=${turf};
 stone=mix(stone,mossC,mossy);nn*=1.-mossy*.6;`}
function init(){
 if(terrain)return
 Object.assign(groundUniforms,{...shared,grassT:{value:pic('grass')},grassN:{value:pic('grass_n',false)},sparseT:{value:pic('sparse')},forestT:{value:pic('forest')},cliffT:{value:pic('cliff')},cliffN:{value:pic('cliff_n',false)},cragT:{value:pic('crag')},gravelT:{value:pic('gravel')},gravelN:{value:pic('gravel_n',false)},lawnTint:flora.tint,concreteT:{value:pic('asphalt')},waterN:{value:pic('water_n',false)}})
 const uniforms=groundUniforms
 // vertex colour: r rock bias, g forest floor, b crop field (0..0.7) or paved yard (1)
 terrain=patch(new T.MeshLambertMaterial({vertexColors:true}),'land12',uniforms,VS,{
 '#include <common>':'#include <common>\n#define BARE 1.\n'+DECL,
 '#include <map_fragment>':'','#include <color_fragment>':'',
 '#include <normal_fragment_begin>':`#include <normal_fragment_begin>
 vec3 wn=inverseTransformDirection(normal,viewMatrix);float dist=length(vViewPosition);vec2 p=wP.xz;
 vec2 pn=p+wP.y*vec2(.55,.38);float n1=fbm(pn*.011),n2=fbm(pn*.057+9.),n3=vn(pn*.41);lodBase(wP);
 vec3 stone=vec3(.12),nn=vec3(0.),r1=vec3(.2);
 if(1.-wn.y+vColor.r*.36+(n2-.5)*.2>.19){${stoneColor('.95','tone(textureLod(grassT,wP.xz*.31,max(0.,lodB-1.7)).rgb,vec3(.251,.185,.081),vec3(.070,.088,.030))*lawnTint*(.7+.6*mac)')}
  // The shore between the boulders: rubble, dark and slimy at the waterline.
  float sh=smoothstep(.76,.98,vColor.r);if(sh>.01){lodB-=1.;vec3 g1=triR(gravelT,wP,.185,b),g2=triR(gravelT,wP.zyx+7.,.43,b.zyx);vec3 g=g1*(.42+dot(g2,vec3(1.9)));
   g=mix(vec3(dot(g,vec3(.34,.42,.24))),g,.38)*vec3(.92,.93,.94)*(.72+.5*n2)*mix(1.,.72,smoothstep(50.,240.,length(vViewPosition)));vec2 gv=textureLod(gravelN,wP.xz*.185,max(0.,lodB-2.43)).rg*2.-1.;lodB+=1.;
   g*=mix(vec3(1.),vec3(.34,.38,.30),smoothstep(-8.5,-9.6,wP.y+(n3-.5)*.7));stone=mix(stone,g,sh);nn=mix(nn,vec3(gv.x,0.,gv.y)*1.2,sh);}}
 vec3 gRaw=texture2D(grassT,p*.24).rgb,gFar=texture2D(grassT,mat2(.8,.6,-.6,.8)*p*.067).rgb,sRaw=texture2D(sparseT,p*.19).rgb;if(wn.y<.84){vec3 gb3=pow(abs(wn),vec3(4.));gb3/=gb3.x+gb3.y+gb3.z;float ts_=smoothstep(.84,.72,wn.y);gRaw=mix(gRaw,triR(grassT,wP,.24,gb3),ts_);gFar=mix(gFar,triR(grassT,wP,.067,gb3),ts_);sRaw=mix(sRaw,triR(sparseT,wP,.19,gb3),ts_);}
 vec3 ga=tone(gRaw,vec3(.251,.185,.081),vec3(.064,.082,.029)),lawn=lawnTone(gRaw,gFar,sRaw,dist,n1,n2,n3);
 vec3 fRaw=texture2D(forestT,p*.21).rgb;if(wn.y<.84){vec3 fb=pow(abs(wn),vec3(4.));fb/=fb.x+fb.y+fb.z;fRaw=mix(fRaw,triR(forestT,wP,.21,fb),smoothstep(.84,.72,wn.y));}
 vec3 fl=mix(tone(fRaw,vec3(.171,.145,.071),vec3(.058,.049,.029)),ga*.6,smoothstep(.45,.75,n2))*(.75+.5*n1);
 vec3 col=mix(lawn,fl,clamp(vColor.g*1.35-.12+n3*.15,0.,1.));
 vec3 gn=texture2D(grassN,p*.24).rgb*2.-1.;vec3 nn2=vec3(gn.x,0.,-gn.y)*.75*(1.-smoothstep(20.,120.,dist));
 if(vColor.b>.02&&vColor.b<.72){float a=smoothstep(.1,.5,vColor.b);float along=p.x*.96+p.y*.28;uint fh=uint(int(floor(p.x*.0052)))*374761393u+uint(int(floor(p.y*.0068)))*668265263u;fh=(fh^(fh>>13))*1274126177u;fh^=fh>>16;float fv=float(fh>>8)/16777216.;
  float rows=.5+.5*sin(along*2.6);rows=mix(rows,.5,smoothstep(.25,1.,fwidth(along)*2.6));
  vec3 crop=fv<.30?mix(vec3(.215,.180,.088),vec3(.330,.275,.135),n3*.5+rows*.3+.2*n2):fv<.36?mix(vec3(.10,.078,.054),vec3(.155,.122,.084),rows):lawn*mix(vec3(.86,1.10,.66),vec3(1.16,1.12,.74),smoothstep(.36,1.,fv))*(.84+.24*rows);
  col=mix(col,crop*(.72+.5*dot(ga,vec3(1.4))),a);}
 float slope=1.-wn.y,rw=smoothstep(.30,.46,slope+vColor.r*.36+(dot(r1,vec3(.6))-.2)*.22+(n2-.5)*.2);
 col=mix(col,stone,rw);vec3 bump=mix(nn2,nn,rw);
 if(vColor.b>.72){vec3 y1=texture2D(concreteT,p*.21).rgb,y2=texture2D(concreteT,mat2(.7,.71,-.71,.7)*p*.033).rgb;float seam=min(abs(fract(p.x/7.5)-.5),abs(fract(p.y/7.5)-.5));
  col=y1*(.65+y2*2.1)*vec3(1.02,1.,.96)*(.72+.45*n2);col*=mix(1.,.62,smoothstep(.012,.003,seam)*step(dist,120.));float oil=smoothstep(.66,.8,fbm(p*.16+3.));col*=1.-.42*oil;bump*=.2;}
 col=mix(col,vec3(.80,.84,.89)*(.86+.2*n2),snow*smoothstep(.2,.62,wn.y-rw*.32+n3*.16));
 col*=1.-wet*.34;diffuseColor.rgb=col;
 normal=normalize(normal+(viewMatrix*vec4(bump,0.)).xyz);`})
 cliffM=patch(new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide,roughness:.92}),'cliff10',uniforms,VS,{
 '#include <common>':'#include <common>\n#define BARE 0.\n'+DECL,'#include <map_fragment>':'','#include <color_fragment>':'',
 '#include <roughnessmap_fragment>':'float roughnessFactor=mix(.93,.48,wet);',
 '#include <normal_fragment_begin>':`#include <normal_fragment_begin>
 vec3 wn=inverseTransformDirection(normal,viewMatrix);lodBase(wP);vec3 stone,nn,r1;${stoneColor('.95','vec3(0.);if(mossy>.01){vec2 pn=wP.xz+wP.y*vec2(.55,.38);mossC=lawnTone(triR(grassT,wP,.24,b),triR(grassT,wP,.067,b),triR(sparseT,wP,.19,b),length(vViewPosition),fbm(pn*.011),fbm(pn*.057+9.),vn(pn*.41));}')}
 stone=mix(stone,vec3(.82,.86,.9),snow*smoothstep(.35,.7,wn.y));diffuseColor.rgb=stone*vColor*(1.-.42*wet);normal=normalize(normal+(viewMatrix*vec4(nn,0.)).xyz);`})
 terrain.defines={...terrain.defines,GRAZE:1};cliffM.defines={...cliffM.defines,GRAZE:1}
 for(const m of ['rock_moss_set_01','rock_moss_set_02','rock_face_01','rock_face_02']){
  rockM[m]=patch(new T.MeshStandardMaterial({map:pic('r_'+m),side:T.DoubleSide,roughness:.9,color:0xf2f2f2}),'scan11',{...uniforms,nrT:{value:pic('r_'+m+'_n',false)}},{
  '#include <common>':'#include <common>\nvarying vec3 wP;','#include <begin_vertex>':`#include <begin_vertex>
  #ifdef USE_INSTANCING
  wP=(modelMatrix*instanceMatrix*vec4(position,1.)).xyz;
  #else
  wP=(modelMatrix*vec4(position,1.)).xyz;
  #endif`},{
  '#include <common>':'#include <common>\nuniform sampler2D nrT;'+DECL,
  '#include <roughnessmap_fragment>':'vec3 nr=texture2D(nrT,vMapUv).rgb;float roughnessFactor=mix(max(nr.b,.55),.34+.3*nr.b,wet);',
  '#include <normal_fragment_begin>':`#include <normal_fragment_begin>
  normal*=faceDirection;{vec3 q0=dFdx(-vViewPosition),q1=dFdy(-vViewPosition);vec2 t0=dFdx(vMapUv),t1=dFdy(vMapUv);vec3 c1=cross(q1,normal),c0=cross(normal,q0);vec3 tx=c1*t0.x+c0*t1.x,ty=c1*t0.y+c0*t1.y;float dt=max(dot(tx,tx),dot(ty,ty));dt=dt==0.?0.:inversesqrt(dt);
  normal=normalize(normal*(1.)+(tx*(nr.r*2.-1.)+ty*(nr.g*2.-1.))*dt*1.1);}
  vec3 wn=inverseTransformDirection(normal,viewMatrix);
  diffuseColor.rgb=mix(vec3(dot(diffuseColor.rgb,vec3(.36,.42,.22))),diffuseColor.rgb,.42)*vec3(1.12,1.14,1.17);
  diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.82,.86,.9),snow*smoothstep(.4,.75,wn.y));diffuseColor.rgb*=(1.-.4*wet)*mix(1.,.5,smoothstep(-8.6,-9.5,wP.y));`})
 }
}
// Terrain point with the outer slopes straightened so that bends never fold them.
function place(s,x,out){
 const y=ground(s,x),p=pos(s,x,y),d=abs(x)
 if(d>75){const f=sm(75,220,d);p.x=mix(p.x,pos(s).x+x,f);p.z=mix(p.z,-s,f)}
 if(region(s)===1&&x>62)p.y=min(p.y,pos(s).y-16*sm(0,184,min(s-6000,12000-s)))
 if(region(s)===4&&d<118&&x<=45)p.y=-.054
 return p
}
const cutFree=(s,m,d)=>!(bridge(s)||bridge(s+7)||bridge(s-7)||viaduct(s)&&d<13)
function instanced(root,geo,mat,items,cast=true,low=null,reach=9){
 if(!items.length)return
 const o=new T.InstancedMesh(geo,mat,items.length);o.userData.lods=low?[geo,low]:null;o.userData.reach=reach;o.userData.cast=cast;items.forEach((m,i)=>o.setMatrixAt(i,m));o.castShadow=cast;o.receiveShadow=true;root.add(o);return o
}
const LOD=new T.Vector4(),LODV=new T.Vector4(),M=new T.Matrix4(),Q=new T.Quaternion(),E=new T.Euler(),S3=new V()
const tr=(p,rx,ry,rz,sx,sy=sx,sz=sx)=>M.compose(p,Q.setFromEuler(E.set(rx,ry,rz,'YXZ')),S3.set(sx,sy,sz)).clone()
// Stones whose light mesh keeps its texture straight.
const RIP=[0,2,3,4,5]
// A scanned stone rests on the slope with its scanned side up: they are open underneath.
const UP=new V(0,1,0),NRM=new V(),Q2=new T.Quaternion(),P3=new V()
function lie(p,lift,grade,road,spin,loose,r,size){
 NRM.set(-grade*cos(road),1,grade*sin(road)).normalize();Q.setFromUnitVectors(UP,NRM);Q2.setFromEuler(E.set((r()-.5)*loose,spin,(r()-.5)*loose,'YXZ'));Q.multiply(Q2)
 return M.compose(P3.copy(p).addScaledVector(NRM,lift),Q,S3.set(size*(.86+.3*r()),size*(.80+.42*r()),size*(.86+.3*r()))).clone()
}
// Bedded and jointed rock: layers of uneven thickness, broken into blocks, each set back or forward.
function bedded(s,y,z,k=1){
 const u=y/k+.17*s/k+.9*vnoise(s*.045/k,y*.06/k+z)+.35*vnoise(s*.21/k,y*.3/k+z),t=u*.92+.55*sin(u*1.7+z),l=floor(t),f=t-l,h=hh(l,z*31|0)
 const w=(1.5+2.6*hh(l+7,z*17|0))*k,q=s/w+h*9+.25*vnoise(s*.8/k,l*3.1),c=floor(q),g=q-c,b=hh(c*3+l,l*7+(z*13|0)),b2=hh(c+l*5,l+91)
 const ledge=sm(0,.16,f)*sm(1,.80,f),joint=sm(0,.07,g)*sm(1,.93,g),out=(h-.45)*.75+(b-.5)*.62+(b2-.5)*(g-.5)*.55
 const n=(vnoise(s*1.3/k,y*1.6/k)-.5)*.26+(vnoise(s*3.3/k+5,y*3.7/k)-.5)*.11
 return [(out*(.35+.65*ledge)-.20*(1-ledge)-.24*(1-joint)*ledge+n)*k,(.45+.55*ledge)*(.55+.45*joint)*(.74+.42*(out*.6+.5))]
}
// Road cutting: the face follows the bend, leans back, sinks into the slope at both ends and carries turf on top.
function* cutting(w,a,b,step){
 const [w0,w1,side,off,hs]=w,p=[],ix=[],cc=[],ns=Math.max(2,Math.round((b-a)/step)),rows=Math.round(15*hs/step),z=(w0%97)/9.7
 for(let i=0;i<=ns;i++){
  if(i%(step<1?16:60)===15)yield
  const s=a+(b-a)*i/ns,H=wallTop(w,s),e=edge(s);let base=null
  for(let j=0;j<=rows+3;j++){
   const f=min(1,j/rows),y=-1.1+f*(H+1.1),[d,c]=bedded(s,y,z),lean=y*.20+1.1*sm(.35,.62,f)*sm(6,10,H),round_=2.0*pow(max(0,f-.80)/.20,2);let x=e+off+lean-d*(1-.45*sm(.86,1,f))+round_,h=y-.55*pow(max(0,f-.82)/.18,2)+.22*sin(s*.37)*sm(.8,1,f)
   if(j>rows){const k=j-rows;x+=[0,1.6,4.2,8][k];h=ground(s,side*x)+[0,.12,.02,-.7][k]+.0}
   const q=pos(s,side*x,h);p.push(q.x,q.y,q.z);const g=j>rows?.95:c;cc.push(g,g,g)
   if(i&&j){const n=p.length/3-1,k=n-rows-4;if(side>0)ix.push(k-1,k,n,k-1,n,n-1);else ix.push(k,k-1,n,n,k-1,n-1)}
  }
 }
 yield;return geometry(p,ix,null,cc)
}
// Grass, bushes and young trees hold on to the ledges and to the turf above a cutting.
function* ledges(g,rows,start,turf,forest,m,r){
 const P=g.attributes.position.array,N=g.attributes.normal.array,K=rows+4,cols=P.length/3/K
 for(let i=0;i<cols-1;i++){
  if(i%40===39)yield
  for(let j=1;j<K-2;j++){
   const n=i*K+j,ny=N[n*3+1];if(ny<.52)continue
   const A=n*3,B=A+3,C=A+K*3,D=C+3,top=j>=rows-5,area=Math.hypot(P[B]-P[A],P[B+1]-P[A+1],P[B+2]-P[A+2])*Math.hypot(P[C]-P[A],P[C+1]-P[A+1],P[C+2]-P[A+2])
   let k=area*(top?8.5*sm(.50,.66,ny):10*sm(.60,.82,ny));k=floor(k)+(r()<k%1)
   for(;k>0;k--){
    const u=r(),v=r(),a=(1-u)*(1-v),b=u*(1-v),c=(1-u)*v,d=u*v,x=P[A]*a+P[B]*b+P[C]*c+P[D]*d,y=P[A+1]*a+P[B+1]*b+P[C+1]*c+P[D+1]*d,z=P[A+2]*a+P[B+2]*b+P[C+2]*c+P[D+2]*d
    const w=vnoise(x*.085,z*.085),near=r(),q=r(),tall=.35+.65*vnoise(x*.31+7,z*.31),bloom=sm(.52,.80,vnoise(x*.055+31,z*.055));if(!top&&w<.30)continue
    turf[clamp(floor((-z-start)/50),0,3)].push(x,y-.04,z,r()*6.283,(.62+.30*r())*(1+.55*near),(top?.36:.27)*(.62+.85*tall)*(.78+.5*r()),(q<.05?2:q<.07+.12*bloom?3:q<.46?0:1)+min(.98,.12+.45*w+.35*r()),REACH[0]+12+(REACH[1]-REACH[0]-12)*pow(near,1.2))
   }
   const s=r();if(j>rows?j===rows+1&&s<.050:!top&&ny>.72&&s<.0085){const q=r(),h=j>rows?(q<.22?2.6+3.2*r():.7+1.3*r()):.35+.65*r();forest.push(P[A],P[A+1]-.10-.05*h,P[A+2],h,j>rows&&q<.22?(m===0?SPRUCE[(r()*3)|0]:BIRCH):BUSH[r()<.6?0:1],r()*6.283,.85+r()*.45,.80+r()*.36)}
  }
 }
}
// Tufts sit on the triangles of the terrain grid: short by the rail, taller and mixed behind it.
function* sward(turf,start,m,side,P,CC,r,wall){
 if(m===4)return
 const K=DIST.length,shore=m===1&&side===1,mask=[];
 for(let i=0;i<=50;i++){const s=start+4*i,e=edge(s),wl=wall(s,side);mask.push(!cutFree(s,m,e+2)||tunnel(s)>.12?0:shore?3.6:viaduct(s)>.2?0:settlement(s)?-1:wl?wl[3]+1.4:60)}
 for(let i=0;i<50;i++){
  if(i%5===4)yield
  const M0=mask[i],M1=mask[i+1];if(!M0||!M1)continue
  const out=turf[min(3,floor(i/12.5))]
  for(let j=0;j<K-1&&DIST[j]<46;j++){
   const w0=DIST[j],w1=DIST[j+1];if(M0>0&&w0>min(M0,M1))break
   const A=(i*K+j)*3,B=A+3,C=A+K*3,D=C+3,crop=(CC[A+2]+CC[B+2]+CC[C+2]+CC[D+2])/2.8,kind=crop>.45?fieldKind((P[A]+P[D])/2,(P[A+2]+P[D+2])/2):1
   const wm=(w0+w1)/2,dens=crop>.45?(kind<.30?2.6:kind<.36?0:2.2):(wm<3?25:wm<8?16:wm<18?7:1.6)*(m===1?.85:1)*(M0<0?wm<2.7?0:.55:1);let n=dens*4*(w1-w0);n=floor(n)+(r()<n%1)
   for(let k=0;k<n;k++){
    const u=r(),v=r(),w=w0+(w1-w0)*u;if(w<.40)continue
    let x,y,z
    if(u>v){x=P[A]+u*(P[B]-P[A])+v*(P[D]-P[B]);y=P[A+1]+u*(P[B+1]-P[A+1])+v*(P[D+1]-P[B+1]);z=P[A+2]+u*(P[B+2]-P[A+2])+v*(P[D+2]-P[B+2])}
    else{x=P[A]+v*(P[C]-P[A])+u*(P[D]-P[C]);y=P[A+1]+v*(P[C+1]-P[A+1])+u*(P[D+1]-P[C+1]);z=P[A+2]+v*(P[C+2]-P[A+2])+u*(P[D+2]-P[C+2])}
    if(crop>.45){const near=r();out.push(x,y-.03,z,r()*6.283,.62+.3*r(),kind<.30?.13+.07*r():.26+.10*r(),(kind<.30?2:0)+min(.98,.3+.4*r()),REACH[0]+(REACH[1]-REACH[0])*pow(near,1.1));continue}
    const g=vnoise(x*.085,z*.085),g2=vnoise(x*.31+7,z*.31),tall=M0<0?.30*g2:clamp((w-.6)/2.4)*(.55+.75*g2),q=r(),near=r(),bloom=sm(.52,.80,vnoise(x*.055+31,z*.055)),cell=tall<.34?(q<1-.02-.13*bloom?0:3):g>.74&&q<.26?2:q<.03?2:q<.055+.17*bloom?3:q<.44?0:1
    out.push(x,y-.03,z,r()*6.283,(.60+.28*r())*(1+.55*near),.35*(.62+.85*tall)*(.78+.5*r()),cell+min(.98,.12+.45*g+.35*r()),REACH[0]+(REACH[1]-REACH[0])*pow(near,1.45))
   }
  }
 }
}
const DIST=[-.25,.35,1.3,2.4,3.6,5,6.6,8.4,10.4,12.6,15,18,21.5,25,29,33,37,40.5,46,53,61,70,80,92,106,122,140,160,184,212,246,288,340,405,490,600,740]
function* grow(root,start,trees,extra=[]){
 const m=region(start),r=rand(start*957+51),scan=scanned(),wall=(s,side)=>WALLS.find(w=>w[2]===side&&s>w[0]-4&&s<w[1]+4)
 const forest=[...extra],turf=[...Array(4)].map(()=>[]),stones=[...Array(6)].map(()=>[]),rip=[...Array(6)].map(()=>[]),peb=[...Array(7)].map(()=>[]),faces=[[],[]]
 const treeAt=(s,x,h,kind,w=1,t=1)=>{const p=place(s,x);if(viaduct(s)&&abs(x)<34){const room=pos(s).y-p.y-2;if(room<4)return p;h=min(h,room*.86)}forest.push(p.x,p.y-.03*h*.4-.15,p.z,h,kind,r()*6.283,w,t);return p}
 const p=[],uv=[],ix=[],cc=[]
 for(let side of [-1,1]){
  yield
  const K=DIST.length
  for(let i=0;i<=50;i++){
   const s=start+4*i
   if(i%13===12)yield
   for(let j=0;j<K;j++){
    const x=side*(edge(s)+DIST[j]),pt=place(s,x);p.push(pt.x,pt.y,pt.z);uv.push(0,0)
    const d=abs(x),crag=(m===0?.10:0)+(m===1?side<0?.42:1.25*sm(edge(s)+1.7,edge(s)+3.4,d):0)+noise(x/26,s/34)*.25
    const wood=m<2?sm(9,26,d)*(m===0?clamp(noise(s/49,x/40)*1.4+.95):.9)*(chalets(s)?sm(30,70,d):1):m===2?sm(26,50,d)*clamp(noise(s/49,x/40)*3-.2):0
    const crop=m===4&&d<119?1:cropland(s,x)*.7
    cc.push(clamp(crag,0,1),clamp(wood),crop)
    if(i&&j){const n=p.length/3-1,k=n-K;if(side>0)ix.push(k-1,k,n,k-1,n,n-1);else ix.push(k,k-1,n,n,k-1,n-1)}
   }}
  if(side>0)add(root,geometry(p,ix,uv,cc),terrain,true)
  if(side>0&&(viaduct(start)>0||viaduct(start+200)>0||viaduct(start+100)>0||start===6800||start===7800)){
   // Valley floor below the deck, and the banks under both ends of the bridge.
   const p=[],ix=[],uv=[],cc=[],n=5;for(let i=0;i<=50;i++){const s=start+4*i,w=edge(s)+.3;for(let j=0;j<n;j++){const x=mix(-w,w,j/(n-1)),q=pos(s,x,min(ground(s,Math.sign(x||1)*w),-.6));p.push(q.x,q.y,q.z);uv.push(0,0);cc.push(.2,.35,.01);if(i&&j){const c=i*n+j,k=c-n;ix.push(k-1,k,c,k-1,c,c-1)}}}
   add(root,geometry(p,ix,uv,cc),terrain,false)
  }
  yield
  // --- scanned rock walls and faces
  for(const w of WALLS)if(w[2]===side){
   const a=max(start,w[0]),b=min(start+200,w[1]);if(b-a<4)continue
   const g0=yield* cutting(w,a,b,.42);yield;yield* ledges(g0,Math.round(15*w[4]/.42),start,turf,forest,m,r);yield;const g1=yield* cutting(w,a,b,1.5),o=add(root,g0,cliffM);o.userData.lods=[g0,g1];o.userData.cast=true;yield
   for(let j=0;j<70;j++){const s=a+(b-a)*r(),d=edge(s)+w[3]-.2-1.9*r()*r(),c=.12+pow(r(),3)*.85;if(d<edge(s)+1.5)continue;(c>.42?stones:peb)[(r()*(c>.42?6:7))|0].push(tr(place(s,side*d).add(new V(0,.02,0)),r()*3,r()*6.28,r()*3,c*(c>.42?.8:1.6)))}
  }
  if(m===0&&!wall(start+100,side))for(let j=0;j<5;j++){
   const s=start+r()*200,d=edge(s)+10+r()*42;if(!cutFree(s,m,d)||chalets(s)||settlement(s)||tunnel(s))continue
   const k=r()<.5?0:1,c=1.3+r()*2.1,q=place(s,side*d);faces[k].push(tr(q.add(new V(0,-.5*c,0)),0,yaw(s)-side*PI/2+(r()-.5)*.5,0,c,c*(.8+r()*.5),c))
  }
  // --- shore riprap
  if(m===1&&side===1)for(let j=0;j<1250;j++){
   const s=start+200*r(),d=edge(s)+2.7+13.5*pow(r(),1.15),big=j%16===0,c=big?.8+r()*.9:.34+pow(r(),2)*.72;if(!cutFree(s,m,d)||tunnel(s))continue
   const q=place(s,d),t=clamp((d-edge(s))/25),huge=j%48===0,near=d<edge(s)+5.2;(big||near?stones[(r()*6)|0]:rip[RIP[(r()*5)|0]]).push(lie(q,(huge?-.10:.04)*c,-4.44*t*(1-t),yaw(s),r()*6.283,huge?.5:.8,r,c*(big?huge?1.25:.8:.72)))
  }
  yield
  // --- forest
  const shore=m===1&&side===1,plan=shore||m===4&&side>0?[]:m===0?[[150,4.6,17,.5],[330,15,66,.75],[430,60,185,.94],[640,180,700,1]]:m===1?[[130,5.2,17,.3],[300,14,60,.92],[390,55,180,.98],[480,175,700,1]]:m===2?[[80,18,60,.8],[230,55,190,.7],[380,180,700,.6]]:m===3?[[46,9,34,.6],[150,32,170,.55],[330,165,700,.5]]:[[70,150,700,.6]]
  for(const [count,a,b,dens] of plan){
   yield
   for(let j=0;j<count;j++){
    const s=start+200*r(),d=edge(s)+a+(b-a)*pow(r(),1.12),x=side*d,g=noise(s/49,x/40),g2=noise(s/170+5,x/150)
    if(!cutFree(s,m,d)||tunnel(s)>.02&&d<46||chalets(s)&&d<30&&r()<.9||chalets(s)&&d<120&&r()<.55||settlement(s)&&d<40||abs(s-13400)<24||abs(s-16200)<142&&d<125)continue
    if(wall(s,side)&&d<edge(s)+wall(s,side)[3]+6.5)continue
    if(m<2?g<-.42-dens*.35&&d<230||d<18&&g<.02:g<.12-dens*.18+(m===3?.14:0))continue
    if(m===2&&d<edge(s)+(SCREENS.some(c=>c[2]===side&&s>c[0]-8&&s<c[1]+8)?6.5:17)||m===4&&d<130)continue
    if(m===3&&d>45&&noise(s*.0052,side*3.21+x*.004)>-.12&&r()<.93)continue
    if(d>150&&abs(ground(s,x+side*14)-ground(s,x-side*14))/28>1.05)continue
    const far=sm(60,240,d),conif=m===0?r()<.93-.2*sm(26,8,d):m===1?r()<.70:m===2?r()<.45+.3*g2:r()<.12
    const edgeOf=sm(edge(s)+3,edge(s)+26,d),y=r(),q=r()
    if(conif&&(m===1&&q<.40||m===2&&q<.45||m===4)){treeAt(s,x,(10+7*y)*(.72+.28*edgeOf)*(1+.12*far),PINE,.95+r()*.3,.82+.34*r())}
    else if(conif){treeAt(s,x,(m===0?19:17)*(.50+y*.66+(r()<.12?-.30:0))*(.66+.34*edgeOf)*(1+.18*far),SPRUCE[(r()*3)|0],.95+r()*.3,(.80+.36*r())*(1+.06*far))}
    else{const k=m===0?(q<.5?BIRCH:MAPLE):m===1?(q<.75?BIRCH:MAPLE):m===2?(q<.38?OAK:q<.72?MAPLE:BIRCH):q<.5?OAK:q<.8?MAPLE:BIRCH;treeAt(s,x,(k===OAK?9.5:k===MAPLE?10.5:10)*(.62+.62*y)*(.70+.30*edgeOf)*(1+.15*far),k,.92+r()*.28,.80+.36*r())}
   }}
  yield
  // --- bushes and hedges at the forest edge and behind the guard rail
  const nb=m===0?88:m===1?(shore?30:96):m===2?150:m===3?92:0
  for(let j=0;j<nb;j++){
   const s=start+200*r(),d=edge(s)+(shore?2.6+r()*3:m===2?(SCREENS.some(c=>c[2]===side&&s>c[0]&&s<c[1])?4.6+r()*7:6.5+r()*20):3.6+pow(r(),1.6)*22);if(!cutFree(s,m,d)||tunnel(s)>.1||settlement(s)&&d<30||chalets(s)&&d<26&&r()<.7||noise(s/23,side*d/19)<-.05)continue
   const k=r()<.55?0:1,h=(shore?.75:k?1.35:1.9)*(.55+r()*1.0)*(.7+.3*sm(2,7,d-edge(s)));treeAt(s,side*d,h,BUSH[k],.85+r()*.45,.80+r()*.36)
  }
  // --- boulders and stones in the verge
  if(m<2&&!shore)for(let j=0;j<46;j++){
   const s=start+200*r(),d=edge(s)+2.2+pow(r(),1.7)*26,c=.25+pow(r(),3)*1.25;if(!cutFree(s,m,d)||tunnel(s)>.1||chalets(s)||settlement(s))continue
   stones[(r()*6)|0].push(tr(place(s,side*d).add(new V(0,-.05*c,0)),r()*.3,r()*6.28,r()*.3,c*.75))
  }
  for(let j=0;j<120;j++){const s=start+200*r(),d=edge(s)+.5+pow(r(),2)*4,c=.03+.11*r()*r();if(!cutFree(s,m,d)||tunnel(s)>.1||settlement(s))continue;peb[(r()*7)|0].push(tr(place(s,side*d),r()*3,r()*6,r()*3,c*1.2))}
  yield
  yield
  yield* sward(turf,start,m,side,p.slice(side<0?0:51*DIST.length*3,(side<0?1:2)*51*DIST.length*3),cc.slice(side<0?0:51*DIST.length*3,(side<0?1:2)*51*DIST.length*3),r,wall)
 }
 yield
 const f=new Float32Array(forest);if(f.length){root.add(trees.field(f));yield;trees.bank(f)}
 const lawn=new T.Group();lawn.userData.sward=true;root.add(lawn)
 for(const l of turf){if(l.length){const o=meadow(l,l.length/8);lawn.add(o)}yield}
 yield
 for(const l of [stones,rip,peb])while(l.length>3){const a=l.pop();for(const m of a)l[l.length%3].push(m)}
 stones.forEach((a,i)=>instanced(root,scan.rock_moss_set_01[i].lods[0],rockM.rock_moss_set_01,a,true,scan.rock_moss_set_01[i].lods[1],5))
 rip.forEach((a,i)=>instanced(root,scan.rock_moss_set_01[i].lods[1],rockM.rock_moss_set_01,a,true,null,4))
 peb.forEach((a,i)=>instanced(root,scan.rock_moss_set_02[i].lods[1],rockM.rock_moss_set_02,a,false,null,0))
 instanced(root,scan.rock_face_01[0].lods[0],rockM.rock_face_01,faces[0],true,scan.rock_face_01[0].lods[1]);instanced(root,scan.rock_face_02[0].lods[0],rockM.rock_face_02,faces[1],true,scan.rock_face_02[0].lods[1])
 if(m===1||m===4){
  const p=[],ix=[],uv=[],X=m===1?(start>6790&&start<7990?[-700,-330,-160,8,60,200,460]:[-200,8,60,200,460]):[41,120,300,520]
  for(let i=0;i<=10;i++){const s=start+i*20;for(const x of X){const pt=pos(s,min(abs(x),60)*Math.sign(x),0);pt.y=m===1?-10:-3;if(abs(x)>60){pt.x=mix(pos(s,60*Math.sign(x)).x,x,sm(60,600,abs(x)));pt.z=-s}p.push(pt.x,pt.y,pt.z);uv.push(0,0)}
   if(i)for(let j=1;j<X.length;j++){const n=i*X.length+j,k=n-X.length;ix.push(k-1,k,n,k-1,n,n-1)}}
  const o=add(root,geometry(p,ix,uv),sea,false);o.userData.water=true
 }
 return f
}
function hh(i,j){let n=Math.imul(i,374761393)+Math.imul(j,668265263)|0;n=Math.imul(n^(n>>>13),1274126177);return ((n^(n>>>16))>>>0)/4294967296}
function vnoise(x,z){const a=floor(x),b=floor(z),u=sm(0,1,x-a),v=sm(0,1,z-b);return mix(mix(hh(a,b),hh(a+1,b),u),mix(hh(a,b+1),hh(a+1,b+1),u),v)}
const fb=(x,z)=>vnoise(x,z)*.52+vnoise(x*2.1+3,z*2.1)*.28+vnoise(x*4.3,z*4.3+5)*.14+vnoise(x*9.1,z*9.1)*.06
// Rock mass around each tunnel: ridged relief along the surface normal, soil on top.
function* tunnelHill(root,start,forest){
 for(const [a,b] of [[2060,2420],[9280,9660]]){
  if(b<=start||a>=start+200)continue
  const p=[],uv=[],ix=[],cc=[],N=84
  const surf=(s,j)=>{
   const t=j/N*PI,dist=min(s-a,b-s),rise=sm(0,46,dist),a1=noise(s*.044,j*.048),a2=noise(s*.114,j*.13)
   let R=28+17*rise+10*a1+4*a2,x=-R*cos(t),h=-17+(36+rise*19+5*a1+3*a2)*sin(t)
   const [bd,bc]=bedded(s+j*.9,h,a*.001,2.6),k=fb(s*.17+j*.21,h*.16);const q=(k-.5)*3.0+bd*.85;x-=cos(t)*q;h+=sin(t)*q;const shade_=bc
   if(abs(x)<9)h=max(h,9.2+rise*6+k*1.4);return [x,h,(.50+.30*k)+.42*shade_]
  }
  const vtx=(s,x,h,c,j,i,n)=>{const k=p.length/3,q=pos(s,x,h);p.push(q.x,q.y,q.z);uv.push(0,0);cc.push(c,c,c);if(j&&i)ix.push(k-n-2,k-n-1,k,k-n-2,k,k-1)}
  for(let s=max(start,a),i=0;s<=min(start+200,b);s+=1.6,i++){if(i%24===23)yield;for(let j=0;j<=N;j++){const [x,h,c]=surf(s,j);vtx(s,x,h,c,j,i,N)}}
  {const q=rand(start+771);for(let k=0;k<150;k++){const s=max(start,a+3)+q()*(min(start+200,b-3)-max(start,a+3)),j=N*(.10+.80*q()),[x,h]=surf(s,j),[x2,h2]=surf(s,j+1);if(abs(h2-h)/max(.2,abs(x2-x))>.85||s-a<4||b-s<4)continue;const p=pos(s,x,h-.4),near=min(1,min(s-a,b-s)/26);forest.push(p.x,p.y,p.z,(5+9*q())*(.55+.45*near),q()<.82?SPRUCE[(q()*3)|0]:BIRCH,q()*6.283,.95+q()*.3,.82+.34*q())}}
  for(const end of [a,b])if(end>=start&&end<=start+200){
   yield
   for(let i=0;i<=22;i++)for(let j=0;j<=N;j++){
    const f=i/22,t=clamp((j/N*40-6)/28)*PI,[x,h,c]=surf(end,j),sd=max(0,abs(j/N*40-20)-14),xx=mix(-5.64*cos(t),x,f),hb=mix(2.7+4.96*sin(t)-sd*3.25,h,f)
    const k=fb(xx*.23+9,hb*.23),along=(end===a?1:-1)*(.2*(1-f)+(3.4*(k-.62)-.7)*sin(f*PI))
    vtx(end+along,xx,hb,c*(.8+.4*k),j,i,N)
   }}
  add(root,geometry(p,ix,uv,cc),cliffM)
 }
}
export function landscape(scene,renderer,water){
 LOD.set(31,41,80,98).multiplyScalar(detail.lod);LODV.copy(LOD);flora.lod.value.copy(LOD);init();sea=water;const trees=forestry(renderer),pools=new Pools(scene);scene.add(trees.near)
 let chunks=new Map(),pending=null
 function* make(start){
  const root=new T.Group(),land=yield* makeLand(start,api)
  yield
  let asphalt=[];road(root,start,asphalt);if(start>=24000)apron(root,start,asphalt);const mid=root.children.filter(o=>!asphalt.includes(o));yield;const more=[];yield* tunnelHill(root,start,more);const forest=yield* grow(root,start,trees,land.trees.concat(more))
  root.traverse(o=>{if(o.material?.userData.skipReflection)asphalt.push(o)});root.add(land.root)
  // Geometry is kept relative to the section start, which keeps vertices steady far from the origin.
  root.updateMatrixWorld(true)
  yield
  // Static instanced parts leave the section and join the shared pools.
  const items=new Map();for(const o of [...land.still.children])if(o.isInstancedMesh)Pools.take(items,o,'land')
  for(const o of [...mid])if(o.isInstancedMesh){Pools.take(items,o,'mid');mid.splice(mid.indexOf(o),1)}
  for(const o of [...root.children])if(o.isInstancedMesh)Pools.take(items,o,o.userData.reach!==undefined?'small':'mid')
  yield
  const detail=[],small=[];root.traverse(o=>{if(o.userData.lods||o.userData.reach!==undefined)detail.push(o);if(o.userData.reach!==undefined&&o.userData.reach<9)small.push(o)})
  for(const o of root.children)if(o!==land.root){o.updateMatrix();o.matrixAutoUpdate=false}
  const fine=[],moving=land.root.children.filter(o=>o.userData.moving);land.root.traverse(o=>{if(o.userData.fine)fine.push(o)})
  const lawn=root.children.find(o=>o.userData.sward);
  return {root,land,asphalt,forest,start,mid,small,fine,moving,items,lawn,ring(n){const f=n>=-1&&n<=1?0:1,d=n<0?-n-1:n-1;for(const o of detail){const u=o.userData;if(u.lods)o.geometry=u.lods[f];if(u.reach!==undefined&&u.reach<9)o.visible=u.on=d<=u.reach-1||n>=-1&&n<=1;if(u.cast)o.castShadow=n>=-2&&n<=2}},dispose(){for(const o of detail)if(o.userData.lods&&!o.isInstancedMesh)for(const g of o.userData.lods)g.dispose();land.dispose();root.removeFromParent();root.traverse(o=>{if(o.isInstancedMesh){giveBack(o);o.dispose()}else o.geometry?.dispose()})}}
 }
 const eyeMoved=new V(1e9,0,0),seen={x:0,z:0,c:-1,k:0},aim=new V(),pace={cost:500,steps:120}
 return {trees,pools,make,blocks:()=>chunks.values(),update(state,dt){
  const now=floor(state.s/200)*200,active=new Set();let moved=false,jump=false
  for(let n=-3;n<=7;n++){
   const s=now+n*200,id=(s+30000)%30000;active.add(id)
   if(!chunks.has(id)){
    let block
    if(pending?.id===id){while(!pending.done)Object.assign(pending,pending.task.next());block=pending.value;pending=null}
    else{const task=make(id);let q;do{q=task.next()}while(!q.done);block=q.value}
    chunks.set(id,block);scene.add(block.root);moved=true
   }
   const block=chunks.get(id);if(block.root.position.z!==id-s){if(block.n!==undefined)jump=true;block.root.position.z=id-s}if(block.n!==n){if(block.n!==undefined&&Math.abs(block.n-n)>1)jump=true;block.n=n;block.ring(n);moved=true}block.land.update(state,dt)
  }
  for(const [k,v] of chunks)if(!active.has(k)){v.dispose();chunks.delete(k)}
  if(moved){const fresh=[...chunks.values()].filter(b=>!b.seen).length;pools.shift(chunks.values(),jump||fresh>2);for(const b of chunks.values())b.seen=true}pools.ready=true;pools.step(6)
  if(abs(state.speed)>.2){
   const ahead=state.speed>0,id=(now+(ahead?1600:-800)+30000)%30000
   if(pending?.id!==id)pending={id,task:make(id),n:0,ms:0}
   if(!pending.done){
    // The work is spread evenly over the metres left before the section is needed.
    const left=max(4,ahead?200-(state.s-now):state.s-now),frames=max(1,left/max(1,abs(state.speed))/max(dt||1/60,1/240)),share=max(.1,1-pending.n/pace.steps),budget=min(5,max(.3,pace.cost*share/frames*1.6)),t=performance.now()
    do{Object.assign(pending,pending.task.next());pending.n++}while(!pending.done&&performance.now()-t<budget)
    pending.ms+=performance.now()-t;if(pending.done){pace.cost=mix(pace.cost,pending.ms,.5);pace.steps=mix(pace.steps,pending.n,.5)}
   }
  }
 },plant(eye,cam){
  flora.eye.value.copy(eye);for(const b of chunks.values())if(b.n>=-1&&b.n<=1)for(const o of b.lawn.children)o.userData.trim(eye,b.root.position.z)
  // A long lens brings trees closer, so their full crowns reach further. Trees behind the camera are left to the shadow pass.
  cam.getWorldDirection(aim);const tall=Math.tan(cam.fov*PI/360),k=min(1.45,max(1,pow(.532/tall,.6))),flat=Math.hypot(aim.x,aim.z),c=abs(aim.y)>.75?-1:Math.cos(min(PI,Math.atan(tall*cam.aspect/max(.3,flat))+.26));aim.x/=flat||1;aim.z/=flat||1
  if(eyeMoved.distanceToSquared(eye)>7.5||aim.x*seen.x+aim.z*seen.z<.985||abs(k-seen.k)>.03||c<seen.c-.02){eyeMoved.copy(eye);Object.assign(seen,{x:aim.x,z:aim.z,c,k});LODV.copy(LOD).multiplyScalar(k);trees.update([...chunks.values()].filter(b=>abs(-b.start+b.root.position.z-100-eye.z)<300).map(b=>({data:b.forest,dz:b.root.position.z})),eye,LODV,c>-1?seen:null)}
 },
 // Every pass draws only what it can show: near shadows, far shadows, mirrors, road reflection, picture.
 stage(mode,s){
  const f=s-floor(s/200)*200
  for(const b of chunks.values()){
   const n=b.n;let on=true,small=true,mid=true
   if(mode==='c0'){on=n===0||n===-1&&f<45||n===1&&f>150}
   else if(mode==='c1'){on=n===0||n===-1&&f<60||n===1&&f>60;small=false}
   else if(mode==='c2'){on=n>=-1&&n<=3;small=mid=false}
   else if(mode==='mirror'){on=n>=-2&&n<=0;small=false;mid=n>=-1}
   else if(mode==='reflect'){on=n>=-1&&n<=2;small=false}
   b.root.visible=on;b.lawn.visible=mode==='main'&&n>=-1&&n<=1;for(const o of b.small)o.visible=small&&o.userData.on!==false;for(const o of b.mid)o.visible=mid&&n<5;for(const o of b.fine)o.visible=n<4&&n>-3&&mode!=='c2';if(b.moving.length){const live=(mode==='reflect'?n===0:n<=2&&n>=-1)&&mode!=='c2';for(const o of b.moving)o.visible=live}
  }
  const flat=mode==='mirror'||mode==='reflect';trees.near.visible=!flat&&mode!=='c2';if(flat)flora.lod.value.set(0,0,-1,0);else flora.lod.value.copy(LODV);if(mode==='c1'||mode==='c0'){flora.lod.value.x=-2;flora.lod.value.y=-1}trees.stage(mode);pools.stage(mode)
 },refresh(){eyeMoved.set(1e9,0,0)},roads(on){for(const b of chunks.values())for(const o of b.asphalt)o.visible=on},
 far(on,s){for(const [start,b] of chunks)b.root.visible=on||abs(start-b.root.position.z+100-s)<330}}
}
