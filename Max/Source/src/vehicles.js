// Forged vehicles: packed meshes from tools/forge, one lacquer shader with grime and lamp circuits,
// glass that adds reflections over the view, and the lettering atlas.
import * as T from 'three'
const fs=require('fs'),{min,max,sqrt,floor,sin,cos,PI,abs}=Math
const files={}
function pack(n){
 if(files[n])return files[n]
 const head=JSON.parse(fs.readFileSync('assets/claude/'+n+'.json','utf8')),b=fs.readFileSync('assets/claude/'+n+'.bin')
 return files[n]={...head,buf:b.buffer.slice(b.byteOffset,b.byteOffset+b.length)}
}
export const extra=(n,k)=>pack(n)[k]
export const groups=(n,model)=>Object.keys(pack(n).models[model])
// --- lettering ------------------------------------------------------------------------------
// Cells of the atlas. Numbers come from ART in tools/forge/base.mjs; letters pick a variant.
const CELL={0:[[0,0,700,118],[704,0,700,106],[1408,0,640,106]],1:[[0,122,300,92],[304,122,300,92],[608,122,300,92]],16:[[912,122,560,168]],
 2:[[0,300,520,112],[524,300,520,112],[1048,300,520,112]],3:[[0,300,520,112],[524,300,520,112],[1048,300,520,112]],4:[[0,416,520,112]],5:[[0,532,1500,324],[0,860,1500,324],[0,1188,1500,280]],
 6:[[0,1472,620,280]],7:[[624,1472,560,360]],8:[[1188,1472,260,260]],9:[[1188,1736,300,300]],15:[[1492,1736,300,300]],10:[[0,1756,280,280]],11:[[284,1756,280,280]],12:[[624,1836,200,200]],14:[[828,1836,280,200]],18:[[1524,300,520,112]]}
export const PLATES=10,PLATE_STEP=116
let atlas
function art(){
 if(atlas)return atlas
 const c=document.createElement('canvas');c.width=c.height=2048;const g=c.getContext('2d')
 const at=([x,y,w,h],f)=>{g.save();g.beginPath();g.rect(x,y,w,h);g.clip();g.translate(x,y);f(w,h);g.restore()}
 const word=(t,x,y,size,color,font='Arial',weight='bold',align='center',space=0)=>{g.font=`${weight} ${size}px ${font}`;g.fillStyle=color;g.textBaseline='middle';g.textAlign=align
  if(!space){g.fillText(t,x,y);return}let w=0;for(const q of t)w+=g.measureText(q).width+space;w-=space;g.textAlign='left';let p=align==='center'?x-w/2:x;for(const q of t){g.fillText(q,p,y);p+=g.measureText(q).width+space}}
 const metal=(h,a='#f4f6f8',b='#8d949c')=>{const s=g.createLinearGradient(0,h*.12,0,h*.9);s.addColorStop(0,a);s.addColorStop(.48,'#cfd4d8');s.addColorStop(.52,b);s.addColorStop(1,'#dfe3e6');return s}
 at(CELL[0][0],(w,h)=>word('SERN',w/2,h*.54,112,metal(h),'"Arial Black",Arial','900','center',34))
 at(CELL[0][1],(w,h)=>word('VARDE',w/2,h*.54,88,'#14171a','Georgia','bold','center',26))
 at(CELL[0][2],(w,h)=>word('ELAN',w/2,h*.54,92,metal(h),'"Segoe UI"','600','center',48))
 for(const [i,t] of ['540  S','610  V','480 e'].entries())at(CELL[1][i],(w,h)=>word(t,w/2,h*.54,66,i===1?'#eceae4':'#e8ebee','"Segoe UI"','italic 700'))
 const plate=(r,t,l='N')=>at(r,(w,h)=>{g.fillStyle='#0b0c0d';g.fillRect(0,0,w,h);g.fillStyle='#e9e8e1';g.beginPath();g.roundRect(4,4,w-8,h-8,9);g.fill();g.fillStyle='#17409a';g.fillRect(6,6,46,h-12);word(l,29,h*.74,27,'#f3f3ee','Bahnschrift','700');g.fillStyle='#e9c22e';for(let j=0;j<12;j++)g.fillRect(27+13*sin(j*PI/6),36+13*cos(j*PI/6),4,4);word(t,w*.545,h*.545,80,'#15171a','Bahnschrift','600')})
 ;['MS 92 KM','TR 38 LZ','DV 81 EN'].forEach((t,i)=>plate(CELL[2][i],t));plate(CELL[4][0],'BA 67 MV')
 const L='ABCDEFHKLMNPRSTVXZ';for(let i=0;i<PLATES;i++)plate([1524,300+i*PLATE_STEP,520,112],L[i*7%18]+L[i*11%18]+' '+(1000+(i*7919)%8999)+' '+L[(i*5+3)%18],'NDFABICSKP'[i])
 at(CELL[5][0],(w,h)=>{word('KARVE',w*.40,h*.40,196,'#1d3f57','"Arial Black",Arial','italic 900','center',10);word('NORTH FREIGHT  ·  LOGISTIK',w*.41,h*.80,58,'#51636d','"Segoe UI"','600','center',7);g.fillStyle='#b4502c';g.beginPath();g.moveTo(w*.80,h*.12);g.lineTo(w*.93,h*.12);g.lineTo(w*.86,h*.86);g.lineTo(w*.73,h*.86);g.fill();g.fillStyle='#1d3f57';g.beginPath();g.moveTo(w*.90,h*.12);g.lineTo(w*.985,h*.12);g.lineTo(w*.915,h*.86);g.lineTo(w*.83,h*.86);g.fill()})
 at(CELL[5][1],(w,h)=>{word('KARVE',w*.5,h*.42,222,'#dfe3e2','Arial','bold','center',52);word('MARINE  CONTAINER  LINE',w*.5,h*.84,46,'#c3cacc','"Segoe UI"','600','center',14)})
 at(CELL[5][2],(w,h)=>{word('KARVE',w*.5,h*.42,176,'#274b61','"Arial Black",Arial','italic 900','center',24);word('B U L K   ·   F O O D   &   F U E L',w*.5,h*.82,44,'#4b5c66','"Segoe UI"','600')})
 at(CELL[16][0],(w,h)=>{word('KARVE',w*.5,h*.42,104,'#24475e','"Arial Black",Arial','italic 900','center',6);word('north freight',w*.5,h*.83,38,'#5b6870','"Segoe UI"','600')})
 at(CELL[6][0],(w,h)=>{word('KRVU  427351 6',w*.5,h*.30,74,'#e4e6e3','Bahnschrift','600');word('45G1',w*.5,h*.72,74,'#e4e6e3','Bahnschrift','600')})
 at(CELL[7][0],(w,h)=>['MAX. GR.   32 500 KG','                 71 650 LB','TARE        3 700 KG','                   8 160 LB','NET        28 800 KG','CU. CAP.   76.4 CU.M'].forEach((t,i)=>word(t,12,34+i*58,44,'#dfe2df','Bahnschrift','400','left')))
 at(CELL[8][0],(w,h)=>{g.fillStyle='#d9a41a';g.fillRect(0,0,w,h);g.strokeStyle='#17181a';g.lineWidth=8;g.strokeRect(8,8,w-16,h-16);word('9′6″',w/2,h*.40,92,'#17181a','Bahnschrift','700');word('2.9 M  HIGH',w/2,h*.75,38,'#17181a','Bahnschrift','600')})
 at(CELL[9][0],(w,h)=>{g.fillStyle='#d2401a';g.fillRect(0,0,w,h);g.strokeStyle='#f4efe8';g.lineWidth=6;g.strokeRect(14,14,w-28,h-28);g.translate(w/2,h/2);g.rotate(-PI/4);g.fillStyle='#f4efe8';g.beginPath();g.moveTo(-8,-120);g.bezierCurveTo(60,-70,10,-50,52,-52);g.bezierCurveTo(86,10,30,44,0,44);g.bezierCurveTo(-56,40,-70,-8,-40,-56);g.bezierCurveTo(-24,-34,-20,-50,-8,-120);g.fill();g.fillRect(-60,54,120,8);word('3',0,96,58,'#f4efe8')})
 at(CELL[15][0],(w,h)=>{g.fillStyle='#ecebe4';g.fillRect(0,0,w,h);g.strokeStyle='#17181a';g.lineWidth=7;g.strokeRect(12,12,w-24,h-24);word('EURO',w/2,h*.38,70,'#1d6b3a','Bahnschrift','700');word('VI',w/2,h*.66,84,'#1d6b3a','Bahnschrift','700')})
 for(let i=0;i<2;i++)at(CELL[10+i][0],(w,h)=>{g.fillStyle='#e6e4dc';g.fillRect(0,0,w,h);g.translate(w/2,h/2);g.rotate(i?-PI/4:PI/4);g.fillStyle='#b01d17';for(let j=-3;j<=3;j++)g.fillRect(-250,j*92-22,500,46)})
 at(CELL[12][0],(w,h)=>{g.beginPath();g.arc(w/2,h/2,97,0,7);g.fillStyle='#121314';g.fill();g.beginPath();g.arc(w/2,h/2,88,0,7);g.fillStyle='#eceae3';g.fill();word('80',w/2,h*.54,112,'#121314','Bahnschrift','700')})
 at(CELL[14][0],(w,h)=>{g.fillStyle='#1d5f9e';g.fillRect(0,0,w,h);g.strokeStyle='#eef0ee';g.lineWidth=6;g.strokeRect(8,8,w-16,h-16);word('TIR',w/2,h*.54,130,'#f2f3f0','Arial','bold')})
 const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;return atlas=t
}
// Tileable soil noise: r broad blotches, g vertical streaks, b grain, a scratches.
let soil
export function grainMap(){
 if(soil)return soil
 const N=512,d=new Uint8Array(N*N*4),h=(x,y,n,s)=>{x=(x%n+n)%n;y=(y%n+n)%n;let v=Math.imul(x*374761+y*668265+s*9176,1274126177);v^=v>>>15;v=Math.imul(v,0x7feb352d);return ((v^v>>>14)>>>0)/4294967296}
 const vn=(x,y,n,s,m=n)=>{const a=floor(x),b=floor(y);let u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);const g=(i,j)=>{const X=(i%n+n)%n,Y=(j%m+m)%m;return h(X,Y,4096,s)};return (g(a,b)*(1-u)+g(a+1,b)*u)*(1-v)+(g(a,b+1)*(1-u)+g(a+1,b+1)*u)*v}
 for(let y=0;y<N;y++)for(let x=0;x<N;x++){const u=x/N,v=y/N,i=(y*N+x)*4
  d[i]=255*(vn(u*5,v*5,5,1)*.45+vn(u*13,v*13,13,2)*.28+vn(u*37,v*37,37,3)*.17+vn(u*97,v*97,97,4)*.10)
  d[i+1]=255*(vn(u*47,v*3,47,5,3)*.55+vn(u*121,v*7,121,6,7)*.45);d[i+2]=255*h(x,y,N,7);d[i+3]=255*max(0,1-abs(vn(u*9+v*3,v*61,9,8,61)-.5)*26)}
 const t=new T.DataTexture(d,N,N);t.wrapS=t.wrapT=T.RepeatWrapping;t.generateMipmaps=true;t.magFilter=T.LinearFilter;t.minFilter=T.LinearMipmapLinearFilter;t.anisotropy=4;t.needsUpdate=true;return soil=t
}
let cracked
function crackMap(){
 if(cracked)return cracked
 const c=document.createElement('canvas');c.width=1024;c.height=512;const g=c.getContext('2d');let s=7731;const r=()=>((s=Math.imul(s,48271)>>>0)/4294967296);g.fillStyle='#000';g.fillRect(0,0,1024,512)
 for(const [x0,y0,R] of [[300,270,430],[760,180,330],[610,400,260]]){const rays=[];for(let j=0;j<30;j++){let a=(j+r())/30*PI*2,x=x0,y=y0;const p=[[x,y]];for(let k=0;k<16;k++){a+=(r()-.5)*.42;const l=R/16*(.4+.09*k)*(.6+r()*.8);x+=cos(a)*l;y+=sin(a)*l;p.push([x,y])}rays.push(p);g.strokeStyle=`rgba(255,255,255,${.55+.4*r()})`;g.lineWidth=.8+1.6*r();g.beginPath();p.forEach(q=>g.lineTo(...q));g.stroke()}
  for(let j=0;j<30;j++)for(let k=1;k<13;k++)if(r()<.55-.02*k){g.strokeStyle='rgba(255,255,255,.6)';g.lineWidth=.9;g.beginPath();g.moveTo(...rays[j][k]);g.lineTo(...rays[(j+1)%30][k+(r()<.3?1:0)]);g.stroke()}
  const f=g.createRadialGradient(x0,y0,0,x0,y0,60);f.addColorStop(0,'rgba(255,255,255,.85)');f.addColorStop(1,'rgba(255,255,255,0)');g.fillStyle=f;g.fillRect(x0-60,y0-60,120,120)}
 const t=new T.CanvasTexture(c);t.anisotropy=4;return cracked=t
}
// --- geometry -----------------------------------------------------------------------------------
const SOIL=new Set(['tarp','tarpw','panel','marine','tank','wine','blue','plank','wood','block0','block1','brick0','brick1','canvas','white'])
// list: [[file, model, group, {part, dim, swap, variant}]], kind: solid, glass, lens, decal.
export function geometry(list,kinds){
 const src=[];let n=0,m=0,uv=false,own=null
 for(const [f,model,group,o={}] of list){const P=pack(f),g=P.models[model]?.[group];if(!g)continue;for(const k of kinds)if(g[k]){const l=g[k];src.push([P,l,o,k]);n+=l.pos[1]/3;m+=l.idx[1];uv||=!!l.uv}}
 if(!n)return null
 const pos=new Float32Array(n*3),nor=new Int8Array(n*4),tint=new Uint8Array(n*4),data=new Uint8Array(n*4),idx=n<65536?new Uint16Array(m):new Uint32Array(m),st=uv?new Float32Array(n*2):null;let a=0,b=0
 for(const [P,l,o,k] of src){
  const c=l.pos[1]/3,q=new Float32Array(P.buf,...l.pos),r=new Int8Array(P.buf,...l.nor),w=new Uint8Array(P.buf,...l.mat),i=l.wide?new Uint32Array(P.buf,...l.idx):new Uint16Array(P.buf,...l.idx);pos.set(q,a*3);nor.set(r,a*4)
  const look=P.mats.map(name=>{const s=o.swap?.[name]??P.pal[name],soilBit=SOIL.has(name)&&o.cargo;return [...s.c.map(v=>min(255,sqrt(v*(o.shade??1))*255)),0,s.r*255,s.m*255,s.id??0,(s.paint?1:0)|(s.coat?2:0)|((o.room?s.tx??0:o.part??0)<<3)|(soilBit?128:0)]})
  for(let j=0;j<c;j++){const s=look[w[j]],t=(a+j)*4;tint[t]=s[0];tint[t+1]=s[1];tint[t+2]=s[2];tint[t+3]=max(0,r[j*4+3])*2*(o.dim??1);data[t]=s[4];data[t+1]=s[5];data[t+2]=s[6];data[t+3]=s[7]}
  if(st&&l.uv){const u=new Float32Array(P.buf,...l.uv);for(let j=0;j<c;j++){const id=floor(u[j*2]),v=CELL[id]??CELL[16],R=id>=200?ROOM[id-200]:id>=100?[(id-100)%16*64,((id-100)>>4)*64,64,64]:v[min(v.length-1,o.variant??0)],S=id>=100?1024:2048,e=(a+j)*2;st[e]=(R[0]+(u[j*2]-id)*R[2])/S;st[e+1]=1-(R[1]+(1-u[j*2+1])*R[3])/S;if(id===18)data[(a+j)*4+3]|=4}}
  for(let j=0;j<i.length;j++)idx[b+j]=i[j]+a;a+=c;b+=i.length
 }
 if(src.some(q=>q[1].open)){own=new Float32Array(n*3);let at=0;for(const [P,l] of src){const c=l.pos[1]/3;if(l.open){own.set(new Float32Array(P.buf,...l.open),at*3);const q=new Float32Array(P.buf,...l.col);for(let j=0;j<c;j++)for(let k=0;k<3;k++)tint[(at+j)*4+k]=min(255,sqrt(q[j*3+k])*255)}at+=c}}
 const g=new T.BufferGeometry();if(own)g.setAttribute('open',new T.BufferAttribute(own,3));g.setAttribute('position',new T.BufferAttribute(pos,3));g.setAttribute('normal',new T.BufferAttribute(nor,4,true));g.setAttribute('tint',new T.BufferAttribute(tint,4,true));g.setAttribute('data',new T.BufferAttribute(data,4,true));if(st)g.setAttribute('uv',new T.BufferAttribute(st,2));g.setIndex(new T.BufferAttribute(idx,1));g.computeBoundingSphere();return g
}
// Middle of a group, the pivot of a part that breaks away.
export function centre(f,model,group){const P=pack(f),l=P.models[model]?.[group]?.solid;if(!l)return null;const q=new Float32Array(P.buf,...l.pos),b=new T.Box3(),v=new T.Vector3();for(let i=0;i<q.length;i+=9)b.expandByPoint(v.set(q[i],q[i+1],q[i+2]));return {c:b.getCenter(new T.Vector3()),r:b.getSize(new T.Vector3())}}
// --- shaders ----------------------------------------------------------------------------------------
export const PARTS=14
const VP=`attribute vec4 tint,data;varying vec4 vTint;flat varying vec4 vData;varying vec3 vLoc,vLocN;
#ifdef FLEET
attribute vec4 iPaint,iLamp,iCrash;flat varying vec4 vPaint,vLamp;varying float vBent;
#endif
#ifdef PIECES
uniform mat4 partM[${PARTS}];
#endif
`
const VN=`#include <beginnormal_vertex>
#ifdef PIECES
objectNormal=mat3(partM[int(data.w*255.+.5)>>3&15])*objectNormal;
#endif`
const VB=`#include <begin_vertex>
vTint=tint;vData=data;vLoc=position;vLocN=normal.xyz;
#ifdef PIECES
transformed=(partM[int(data.w*255.+.5)>>3&15]*vec4(transformed,1.)).xyz;
#endif
#ifdef FLEET
vPaint=iPaint;vLamp=iLamp;vBent=0.;
for(int e=0;e<2;e++){float c0=e==0?iCrash.x:iCrash.y;if(c0<.01)continue;float sg=e==0?1.:-1.,L=iCrash.w,z0=transformed.z*sg+L,cd=c0*clamp(1.+.7*transformed.x*iCrash.z,.25,1.7)*mix(1.,.55,smoothstep(.75,1.5,transformed.y)),D=cd*1.9+.22;
 if(z0<D){float q=clamp(z0/D,0.,1.),am=min(cd,.8)*.16*(1.-q*q);vec3 o=transformed;transformed.z=sg*(-L+cd+(D-cd)*pow(q,1.25)+min(z0,0.)*.5+am*.8*sin(o.x*11.+o.y*9.));transformed.x+=am*sin(o.y*13.+o.z*17.);transformed.y+=am*.9*sin(o.x*9.7+o.z*14.)+cd*.10*sin(q*3.1416)*step(.6,o.y);vBent=max(vBent,clamp(cd*2.4*(1.-q),0.,1.));}}
#endif`
const FP=`varying vec4 vTint;flat varying vec4 vData;varying vec3 vLoc,vLocN;uniform sampler2D grain;uniform vec4 mood;
#ifdef FLEET
flat varying vec4 vPaint,vLamp;varying float vBent;
#else
uniform vec3 lacquer;uniform float power[12];uniform mat3 normalMatrix;
#endif
float dirt,coatK,ribs=0.;
`
// mood: x wetness, y soil amount, z snow, w night
function dress(m,{pieces,fleet,uniforms},key,extraF={}){
 m.defines={...m.defines,...(pieces?{PIECES:1,CRUSH:1}:{}),...(fleet?{FLEET:1}:{})}
 m.onBeforeCompile=s=>{Object.assign(s.uniforms,uniforms);s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\n'+VP).replace('#include <beginnormal_vertex>',VN).replace('#include <begin_vertex>',VB)
  s.fragmentShader=s.fragmentShader.replace('#include <common>','#include <common>\n'+FP);for(const [a,b] of Object.entries(extraF)){if(!s.fragmentShader.includes(a))throw Error('shader '+a);s.fragmentShader=s.fragmentShader.replace(a,b)}}
 m.customProgramCacheKey=()=>'forge6'+key+!!pieces+!!fleet;return m
}
const BODY={
 '#include <map_fragment>':`
 vec3 base=vTint.rgb*vTint.rgb;int bits=int(vData.w*255.+.5);bool cargo=(bits&128)!=0;coatK=(bits&2)!=0?1.:0.;
 vec3 an=abs(vLocN);vec2 gq=an.x>.62?vLoc.zy:an.z>.62?vLoc.xy:vLoc.xz;vec4 g0=texture2D(grain,gq*vec2(.17,.17)+.31),g1=texture2D(grain,gq*vec2(.83,.83)),g2=texture2D(grain,gq*vec2(.31,.21));
 float upr=1.-an.y;
 #ifdef FLEET
 if((bits&1)!=0)base=vPaint.rgb;float soilK=mood.y*vPaint.a;
 #else
 if((bits&1)!=0)base=lacquer;float soilK=mood.y;
 #endif
 base*=.97+.06*texture2D(grain,gq*3.7).b;
 float low=smoothstep(1.55,.22,vLoc.y),cave=1.-vTint.a;
 dirt=low*low*(.16+.62*g0.r)+low*.18*g1.r+cave*cave*.42*g1.r;
 dirt+=upr*smoothstep(.50,.92,g2.g)*(cargo?.20:.07)*(.4+g0.r);
 if(cargo){dirt+=smoothstep(.52,.80,g0.r)*.16;if(vData.y>.10&&vData.y<.2){float rs=smoothstep(.66,.74,g1.r*.55+g0.r*.35+cave*.22);base=mix(base,vec3(.115,.045,.018)*(.6+.8*g1.r),rs*.9);coatK=0.;base*=.86+.28*g0.r;base=mix(base,base*1.6+.02,g1.a*.25);}}
 dirt=clamp(dirt*soilK,0.,.86);
 if(vData.z>.001)dirt*=.35;
 vec3 mudC=mix(vec3(.150,.128,.100),vec3(.050,.041,.033),mood.x);
 diffuseColor.rgb=mix(base,mudC*(.75+.5*g1.r),dirt);
 float snowT=mood.z*smoothstep(.35,.85,vLocN.y)*(.6+.6*g0.r);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.82,.86,.90),clamp(snowT,0.,1.));dirt=max(dirt,clamp(snowT,0.,.9));
 if(vData.x>.6)diffuseColor.rgb*=1.-.28*mood.x*(1.-coatK);`,
 '#include <roughnessmap_fragment>':'float roughnessFactor=mix(mix(vData.x,vData.x*.62,mood.x*(1.-coatK)),.88-.42*mood.x,dirt)+(g1.b-.5)*.03;roughnessFactor=clamp(roughnessFactor,.04,1.);',
 '#include <metalnessmap_fragment>':'float metalnessFactor=vData.y*(1.-dirt);',
 '#include <emissivemap_fragment>':`int lampId=int(vData.z*255.+.5);
 #ifdef FLEET
 float lp=lampId==0?0.:lampId==1?vLamp.x*9.+.10:lampId==2?vLamp.x*.55+vLamp.y*3.6+.02:lampId==3?vLamp.x*.9:lampId==4?vLamp.z*4.:lampId==5?vLamp.w*4.:lampId==7?1.5+vLamp.x*1.2:lampId==8?0.:0.;
 #else
 float lp=power[lampId];
 #endif
 totalEmissiveRadiance+=vTint.rgb*vTint.rgb*lp*(1.-dirt*.5);`,
 '#include <lights_physical_fragment>':`#include <lights_physical_fragment>
 material.clearcoat*=coatK*(1.-dirt*.92);material.clearcoatRoughness=clamp(material.clearcoatRoughness+dirt*.35,.0525,1.);`,
 '#include <lights_fragment_end>':`#include <lights_fragment_end>
 {float oc=mix(vTint.a,max(vTint.a,.90),ribs),nv=clamp(dot(geometryNormal,geometryViewDir),0.,1.),so=clamp(pow(nv+oc,exp2(-16.*material.roughness-1.))-1.+oc,0.,1.);reflectedLight.indirectDiffuse*=oc;reflectedLight.indirectSpecular*=so;reflectedLight.directDiffuse*=mix(1.,oc,.30);
 #ifdef USE_CLEARCOAT
 clearcoatSpecularIndirect*=clamp(oc*1.35-.12,0.,1.);
 #endif
 }`
}
const FACET={'#include <normal_fragment_maps>':`#include <normal_fragment_maps>
#ifndef FLEET
if((int(vData.w*255.+.5)&128)!=0&&vData.y>.12&&vData.y<.18){float rk=smoothstep(.030,.085,fwidth(vLoc.z)+fwidth(vLoc.x)*step(.5,abs(vLocN.z)));vec3 flatN=vLocN.y>.55?vec3(0.,1.,0.):abs(vLocN.x)>.45?vec3(sign(vLocN.x),0.,0.):vLocN;normal=normalize(mix(normal,normalMatrix*flatN,rk));ribs=rk;}
#endif
#ifdef FLEET
if(vBent>.02){vec3 fn=normalize(cross(dFdx(vViewPosition),dFdy(vViewPosition)));if(dot(fn,vViewPosition)<0.)fn=-fn;normal=normalize(mix(normal,fn,vBent*.85));}
#endif`,'#include <clearcoat_normal_fragment_maps>':'#ifdef USE_CLEARCOAT\nclearcoatNormal=normal;\n#endif'}
export const mood={value:new T.Vector4(0,1,0,0)}
// One lacquer for everything: body panels, plastics, metals, lamps.
export function lacquer(o){
 const u={grain:{value:grainMap()},mood,...(o.fleet?{}:{lacquer:{value:new T.Color()},power:{value:new Float32Array(12)}}),...(o.pieces?{partM:{value:Array.from({length:PARTS},()=>new T.Matrix4())}}:{})}
 const m=new T.MeshPhysicalMaterial({clearcoat:1,clearcoatRoughness:.055,envMapIntensity:1});dress(m,{...o,uniforms:u},'body',{...BODY,...FACET});m.shadowSide=T.DoubleSide;m.userData.u=u;return m
}
// Reflections are added, the view behind is only tinted: premultiplied blending.
export function pane(o,share={}){
 const u={grain:{value:grainMap()},mood,cracks:{value:crackMap()},broken:{value:0},...(o.fleet?{}:{lacquer:{value:new T.Color()},power:{value:new Float32Array(12)}}),...share}
 const m=new T.MeshStandardMaterial({color:0x05080a,roughness:.04,metalness:0,transparent:true,depthWrite:false,envMapIntensity:1});m.blending=T.CustomBlending;m.blendSrc=T.OneFactor;m.blendDst=T.OneMinusSrcAlphaFactor;m.blendSrcAlpha=T.ZeroFactor;m.blendDstAlpha=T.OneFactor;m.premultipliedAlpha=true
 dress(m,{...o,uniforms:u},'pane'+(o.lens?1:0),{...FACET,'#include <common>':'#include <common>\nuniform sampler2D cracks;uniform float broken;',
  '#include <roughnessmap_fragment>':'dirt=0.;coatK=0.;float roughnessFactor=.035+.12*texture2D(grain,vLoc.zy*.6).r*mood.y;',
  '#include <opaque_fragment>':`float gv=clamp(dot(normal,normalize(vViewPosition)),0.,1.),fr=.045+.955*pow(1.-gv,5.),film=${o.lens?'.05':'.40+.05*mood.y'};
  // A lamp or the sun in the glass is a small bright point: the wide skirt of the highlight is pressed down.
  vec3 mirrorL=reflectedLight.indirectSpecular+reflectedLight.directSpecular*14./(reflectedLight.directSpecular+900.);vec3 smear=reflectedLight.directDiffuse+reflectedLight.indirectDiffuse;float a=clamp(film+fr*.9,0.,1.);vec3 lit=min(mirrorL,vec3(60.))+smear*film;
  ${o.lens?'':`if(broken>.01&&vLoc.z<-.9){float ck=texture2D(cracks,vec2(vLoc.x*.42+.5,(vLoc.y-1.95)*.98)).r*smoothstep(.0,.35,broken);lit+=ck*(.25+1.2*(reflectedLight.indirectDiffuse/max(diffuseColor.rgb,vec3(.004))*.02));a=clamp(a+ck*.6+broken*.10,0.,1.);}`}
  gl_FragColor=vec4(lit,a);`,
  '#include <fog_fragment>':`#ifdef USE_FOG
  #ifdef FOG_EXP2
  {vec4 airL=airLight(vFogRay,cameraPosition,fogColor,fogDensity);gl_FragColor.rgb=gl_FragColor.rgb*airL.a+airL.rgb*gl_FragColor.a;}
  #endif
  #endif`,'#include <premultiplied_alpha_fragment>':''})
 m.userData.u=u;return m
}
export function lettering(o,share={}){
 const u={grain:{value:grainMap()},mood,...(o.fleet?{}:{lacquer:{value:new T.Color()},power:{value:new Float32Array(12)}}),...share}
 const m=new T.MeshStandardMaterial({map:art(),transparent:true,depthWrite:false,roughness:.42,metalness:.05,polygonOffset:true,polygonOffsetFactor:-2,polygonOffsetUnits:-4})
 dress(m,{...o,uniforms:u},'letters',{'#include <map_fragment>':'#include <map_fragment>\nfloat dk=texture2D(grain,vLoc.zy*vec2(.31,.21)+vLoc.x).g;dirt=clamp(smoothstep(1.5,.2,vLoc.y)*.30*mood.y+dk*.08,0.,.6);diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.12,.10,.08),dirt);coatK=0.;'})
 // Every car shows its own registration: the atlas holds a column of plates.
 if(o.fleet){const c=m.onBeforeCompile;m.onBeforeCompile=s=>{c(s);s.vertexShader=s.vertexShader.replace('#include <uv_vertex>',`#include <uv_vertex>\nif((int(data.w*255.+.5)&4)!=0)vMapUv.y-=floor(fract(iPaint.r*7.31+iPaint.g*3.77+iLamp.x*0.+instanceMatrix[3].x*0.+iCrash.w*.137+iPaint.a*13.7)*${PLATES}.)*${(PLATE_STEP/2048).toFixed(6)};`)}}
 return m
}

// --- interior --------------------------------------------------------------------------------------
const ROOM=[[0,256,512,128],[512,256,512,128],[0,384,512,128],[512,384,256,64],[0,512,400,280]]
let roomArt
export function roomAtlas(){
 if(roomArt)return roomArt
 const c=document.createElement('canvas');c.width=c.height=1024;const g=c.getContext('2d'),names=extra('cockpit','icons');g.lineCap=g.lineJoin='round'
 const W='#e9edf0',line=(...p)=>{g.beginPath();for(let i=0;i<p.length;i+=2)g.lineTo(p[i],p[i+1]);g.stroke()},text=(t,s=24,y=33,f='600')=>{g.font=f+' '+s+'px "Segoe UI",Arial';g.textAlign='center';g.textBaseline='middle';g.fillText(t,32,y)},circ=(x,y,r,a=0,b=7)=>{g.beginPath();g.arc(x,y,r,a,b);g.stroke()},poly=(...p)=>{g.beginPath();for(let i=0;i<p.length;i+=2)g.lineTo(p[i],p[i+1]);g.closePath()}
 const beam=(d,s=1)=>{g.beginPath();g.arc(30,32,13,PI/2,PI*1.5);g.closePath();s>0?g.stroke():g.fill();for(let i=0;i<4;i++)line(36,21+i*7.5,52,21+i*7.5+d)}
 const D={hazard(){poly(32,12,54,50,10,50);g.stroke();poly(32,25,43,44,21,44);g.stroke()},light(){beam(4)},fog(){beam(4);g.beginPath();g.moveTo(45,16);g.quadraticCurveTo(39,25,45,33);g.quadraticCurveTo(51,41,45,50);g.stroke()},rearfog(){beam(0);line(46,16,46,50)},beacon(){g.beginPath();g.arc(32,40,11,PI,0);g.lineTo(43,50);g.lineTo(21,50);g.closePath();g.fill();for(const a of [-2.6,-2.1,-1.57,-1.04,-.54])line(32+cos(a)*17,40+sin(a)*17,32+cos(a)*24,40+sin(a)*24)},fan(){for(let i=0;i<3;i++){g.save();g.translate(32,32);g.rotate(i*2.094);g.beginPath();g.ellipse(0,-11,6.5,10,.5,0,7);g.fill();g.restore()}},defrost(){poly(10,42,18,18,46,18,54,42);g.stroke();for(const x of [24,32,40]){g.beginPath();g.moveTo(x,52);g.quadraticCurveTo(x-5,46,x,40);g.quadraticCurveTo(x+5,34,x,27);g.stroke()}},snow(){for(let i=0;i<3;i++){const a=i*PI/3;line(32-cos(a)*19,32-sin(a)*19,32+cos(a)*19,32+sin(a)*19)}},auto(){text('AUTO',20)},recirc(){g.beginPath();g.arc(32,32,15,.6,5.4);g.stroke();poly(40,14,52,20,41,27);g.fill()},seat(){line(22,14,26,38,44,38);line(26,44,46,44);for(const x of [34,41,48])line(x,16,x,30)},lock(){g.fillRect(19,30,26,20);circ(32,28,9,PI,0)},up(){poly(32,17,48,43,16,43);g.fill()},down(){poly(32,47,48,21,16,21);g.fill()},mirror(){g.beginPath();g.roundRect(18,14,24,36,8);g.stroke();line(42,32,52,32)},phone(){g.beginPath();g.moveTo(17,20);g.quadraticCurveTo(17,47,45,48);g.lineWidth=9;g.stroke();g.lineWidth=4},volup(){poly(12,26,20,26,30,16,30,48,20,38,12,38);g.fill();line(38,32,54,32);line(46,24,46,40)},voldn(){poly(12,26,20,26,30,16,30,48,20,38,12,38);g.fill();line(38,32,54,32)},next(){poly(14,18,34,32,14,46);g.fill();poly(32,18,50,32,32,46);g.fill();g.fillRect(49,18,4,28)},prev(){poly(50,18,30,32,50,46);g.fill();poly(32,18,14,32,32,46);g.fill();g.fillRect(11,18,4,28)},home(){poly(12,33,32,15,52,33);g.fill();g.fillRect(19,32,26,17)},map(){poly(14,20,26,15,38,20,50,15,50,44,38,49,26,44,14,49);g.stroke();line(26,15,26,44);line(38,20,38,49)},music(){circ(22,44,5);circ(43,40,5);line(27,44,27,18,48,14,48,40)},menu(){for(const y of [20,32,44])line(15,y,49,y)},plus(){line(16,32,48,32);line(32,16,32,48)},minus(){line(16,32,48,32)},set(){text('SET',23)},res(){text('RES',23)},dist(){poly(10,42,16,30,28,30,34,42);g.stroke();for(const x of [40,47,54])line(x,28,x,44)},horn(){poly(12,28,24,28,46,16,46,48,24,36,12,36);g.fill()},lane(){line(18,50,26,14);line(46,50,38,14);line(32,20,32,26);line(32,34,32,42)},diff(){circ(32,32,8);line(12,18,12,46);line(52,18,52,46);line(12,32,24,32);line(40,32,52,32)},asr(){text('ASR',21)},kneel(){g.strokeRect(14,14,36,20);line(32,40,32,54);line(25,48,32,54,39,48)},blind(){g.fillRect(14,14,36,6);for(const y of [26,33,40])line(16,y,48,y);line(32,40,32,52)},lamp(){circ(32,27,10);line(27,42,37,42);line(28,48,36,48)},tacho(){circ(32,32,18);line(32,32,32,20);line(32,32,42,36)},retard(){circ(32,32,11);g.beginPath();g.arc(32,32,19,-.8,.8);g.stroke();g.beginPath();g.arc(32,32,19,PI-.8,PI+.8);g.stroke()},manual(){text('M',34)},drive(){text('D',34)},ok(){text('OK',26)},back(){line(48,32,16,32);line(27,20,15,32,27,44)},ac(){text('A/C',24)},max(){text('MAX',21)},rear(){g.strokeRect(12,18,40,26);for(const x of [22,32,42])line(x,24,x,38)},temp(){line(32,14,32,38);circ(32,45,6);line(38,18,43,18);line(38,26,43,26)},bell(){g.beginPath();g.arc(32,30,12,PI,0);g.lineTo(48,44);g.lineTo(16,44);g.closePath();g.fill();circ(32,49,3)},wifi(){for(const r of [8,16,24]){g.beginPath();g.arc(32,48,r,-2.3,-.84);g.stroke()}},star(){g.beginPath();for(let i=0;i<10;i++){const a=-PI/2+i*PI/5,r=i%2?8:19;g.lineTo(32+cos(a)*r,33+sin(a)*r)}g.closePath();g.fill()},bed(){line(10,20,10,48);line(10,40,54,40,54,48);g.fillRect(16,28,14,8);line(32,32,54,34,54,40)},steer(){circ(32,32,19);circ(32,32,6);line(13,32,26,32);line(38,32,51,32);line(32,38,32,51)},eco(){text('ECO',22)}}
 names.forEach((n,i)=>{g.save();g.beginPath();g.rect(i%16*64,(i>>4)*64,64,64);g.clip();g.translate(i%16*64,(i>>4)*64);g.strokeStyle=g.fillStyle=n==='hazard'?'#fff':W;g.lineWidth=4;D[n]?.();g.restore()})
 const word=(t,[x,y,w,h],font,color,gap)=>{g.font=font;g.fillStyle=color;g.textBaseline='middle';g.textAlign='left';let s=0;for(const q of t)s+=g.measureText(q).width+gap;let p=x+(w-s+gap)/2;for(const q of t){g.fillText(q,p,y+h*.54);p+=g.measureText(q).width+gap}}
 word('SERN',ROOM[0],'900 92px "Arial Black",Arial','#c9ced2',26);word('VARDE',ROOM[1],'bold 84px Georgia','#d8b476',18);word('ELAN',ROOM[2],'600 88px "Segoe UI"','#cfd8dc',40);word('AIRBAG',ROOM[3],'600 40px "Segoe UI"','#8f9294',5)
 {const [x,y,w,h]=ROOM[4];g.fillStyle='#e9e7df';g.fillRect(x,y,w,h);g.fillStyle='#2b3b4a';g.font='700 26px "Segoe UI"';g.textAlign='left';g.fillText('CMR',x+18,y+26);g.font='500 15px "Segoe UI"';g.fillText('International consignment note',x+90,y+26);g.strokeStyle='#8d959b';g.lineWidth=1;for(let i=0;i<9;i++){g.strokeRect(x+14,y+48+i*24,w-28,24);g.fillRect(x+22,y+58+i*24,60+(i*47)%120,4);g.fillRect(x+210,y+58+i*24,40+(i*71)%110,4)}g.strokeStyle='#2d4c9a';g.lineWidth=3;g.beginPath();g.arc(x+318,y+222,30,0,7);g.stroke()}
 const t=new T.CanvasTexture(c);t.colorSpace=T.SRGBColorSpace;t.anisotropy=8;return roomArt=t
}
// Moulded plastic, leather, cloth and veneer share one shader; the class travels in the vertex data.
export function trim(o,maps){
 const u={grain:{value:grainMap()},mood,lacquer:{value:new T.Color()},power:{value:new Float32Array(12)},hideT:{value:maps.hide},hideN:{value:maps.hideN},clothN:{value:maps.clothN},veneer:{value:maps.veneer},...(o.hand?{grip:{value:0},bend:{value:new T.Matrix3()},wrist:{value:new T.Vector3()},fore:{value:new T.Vector3(0,-1,0)}}:{})}
 const m=new T.MeshPhysicalMaterial({clearcoat:1,clearcoatRoughness:.08,envMapIntensity:.55});m.defines={...m.defines,INTERIOR:1,CRUSH:1}
 dress(m,{uniforms:u},'trim'+(o.hand?1:0),{'#include <common>':'#include <common>\nuniform sampler2D hideT,hideN,clothN,veneer;vec2 tuv;float tst,tsc;',
  '#include <map_fragment>':`vec3 base=vTint.rgb*vTint.rgb;int bits=int(vData.w*255.+.5),tx=bits>>3&15;coatK=(bits&2)!=0?1.:0.;dirt=0.;
  vec3 an=abs(vLocN);tuv=an.x>max(an.y,an.z)?vLoc.zy:an.y>an.z?vLoc.xz:vLoc.xy;tst=0.;tsc=1.;
  if(tx==1){tsc=43.;tst=.20;}else if(tx==2){tsc=21.;tst=1.05;base*=.55+.95*texture2D(hideT,tuv*tsc).g/.30;}else if(tx==3){tsc=11.;tst=.9;base*=.82+.36*texture2D(clothN,tuv*tsc).b;}
  else if(tx==4){vec3 vn=texture2D(veneer,vLoc.xy*vec2(.55,2.6)+vLoc.z).rgb;base*=.35+2.1*dot(vn,vec3(.5,.4,.1))/.22*.5;base*=.8+.4*texture2D(grain,vLoc.xy*vec2(.2,6.)).g;}
  float wear=texture2D(grain,tuv*1.3).r*texture2D(grain,tuv*4.1+.3).r;base=mix(base,base*1.25+vec3(.0025),smoothstep(.22,.42,wear)*.6);
  ${o.hand?'base=mix(vec3(dot(base,vec3(.3,.6,.1))),base,.64)*(.70+.10*texture2D(grain,vLoc.xy*9.).b);':''}
  // Fine dust settles on what faces up.
  base+=vec3(.010,.0092,.008)*smoothstep(.75,1.,vLocN.y)*(.4+.9*texture2D(grain,tuv*2.7).r)*float(tx==1);diffuseColor.rgb=base;`,
  '#include <roughnessmap_fragment>':'float roughnessFactor=vData.x;if(tx==2)roughnessFactor*=.72+.55*texture2D(hideN,tuv*tsc).b;else if(tx==1)roughnessFactor*=.9+.2*wear;',
  '#include <metalnessmap_fragment>':'float metalnessFactor=vData.y;',
  '#include <normal_fragment_maps>':`#include <normal_fragment_maps>
  if(tst>0.){float far=1.-smoothstep(.9,2.6,length(vViewPosition));vec3 q0=dFdx(-vViewPosition),q1=dFdy(-vViewPosition);vec2 t0=dFdx(tuv),t1=dFdy(tuv);vec3 c1=cross(q1,normal),c0=cross(normal,q0),px=c1*t0.x+c0*t1.x,py=c1*t0.y+c0*t1.y;float dt=max(dot(px,px),dot(py,py));dt=dt==0.?0.:inversesqrt(dt);vec2 g=((tx==3?texture2D(clothN,tuv*tsc):texture2D(hideN,tuv*tsc)).rg*2.-1.)*tst*far;normal=normalize(normal+(px*g.x+py*g.y)*dt);}`,
  '#include <clearcoat_normal_fragment_maps>':'',
  '#include <emissivemap_fragment>':'int lampId=int(vData.z*255.+.5);totalEmissiveRadiance+=vTint.rgb*vTint.rgb*(lampId==9?power[9]:0.);',
  '#include <lights_physical_fragment>':'#include <lights_physical_fragment>\nmaterial.clearcoat*=coatK;',
  '#include <lights_fragment_end>':`#include <lights_fragment_end>
  {float oc=mix(vTint.a,max(vTint.a,.62),smoothstep(-.1,.8,-vLocN.y)*smoothstep(2.45,2.80,vLoc.y));reflectedLight.indirectDiffuse*=.20+.80*oc;reflectedLight.indirectSpecular*=clamp(oc*1.2-.1,0.,1.);reflectedLight.directSpecular*=.38;
  #ifdef USE_CLEARCOAT
  clearcoatSpecularIndirect*=clamp(oc*1.2-.1,0.,1.);
  #endif
  ${o.hand?`#if NUM_DIR_LIGHTS>0
  {float nl=dot(geometryNormal,directionalLights[0].direction);reflectedLight.directDiffuse+=directionalLights[0].color*sunVisible*base*vec3(.62,.24,.13)*smoothstep(-.35,.25,nl)*(1.-smoothstep(.1,.7,nl))*.3183*.24;}
  #endif`:''}
  }`})
 if(o.hand){const c=m.onBeforeCompile;m.onBeforeCompile=s=>{c(s);s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\nattribute vec3 open;uniform float grip;uniform mat3 bend;uniform vec3 wrist,fore;').replace('#include <beginnormal_vertex>','#include <beginnormal_vertex>\nfloat wj=smoothstep(-.030,.032,dot(position-wrist,fore));objectNormal=normalize(mix(objectNormal,bend*objectNormal,wj));').replace('#include <begin_vertex>','#include <begin_vertex>\ntransformed+=open*grip;transformed=mix(transformed,wrist+bend*(transformed-wrist),wj);')}}
 m.userData.u=u;return m
}
