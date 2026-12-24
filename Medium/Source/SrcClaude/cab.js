// Салон: панель по сечениям, руль, приборы, руки (сглаженное поле расстояний), стекло с каплями и дворниками, зеркала
import {T,R,V,mat,M,pbr,tex,basic,glow,group,obj,box,cyl,orb,link,tube,panel,label,canvas,steel,chrome,black,rubber,clamp,mix,smooth,rand,noise,sin,cos,abs,min,max,sqrt,pi,floor,hypot,mergeGroup,plane,gSun} from './core.js'
import {noiseTex} from './terrain.js'
import {handGeo,skinMat} from './bodies.js'
export const driver=-.61,eye=[driver,2.64,.32],hubPos=[driver,2.262,-.255]
const nl=(c,r,s=5,k=.5)=>{let m=new T.MeshStandardMaterial({color:c,roughness:r,normalMap:tex('fabric_leather_02_nor.webp',s,s,false),normalScale:new T.Vector2(k,k)});return m}
const std=(P,U,I)=>{let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));g.setAttribute('uv',new T.Float32BufferAttribute(U,2));g.setIndex(I);g.computeVertexNormals();return g}
// ---- руки: гладкое объединение капсул, сетка методом surface nets
function net(f,lo,hi,n){let P=[],I=[],id=new Map(),d=[0,1,2].map(i=>(hi[i]-lo[i])/n),F=new Float32Array((n+1)**3),ix=(i,j,k)=>i+(n+1)*(j+(n+1)*k)
 for(let k=0;k<=n;k++)for(let j=0;j<=n;j++)for(let i=0;i<=n;i++)F[ix(i,j,k)]=f(lo[0]+i*d[0],lo[1]+j*d[1],lo[2]+k*d[2])
 let vert=(i,j,k)=>{let key=ix(i,j,k);if(id.has(key))return id.get(key);let c=0,s=[0,0,0];for(let a=0;a<3;a++)for(let u=0;u<2;u++)for(let v=0;v<2;v++){let p=[0,0,0],b=(a+1)%3,e=(a+2)%3;p[b]=u;p[e]=v;let q=p.slice();q[a]=1;let A=F[ix(i+p[0],j+p[1],k+p[2])],B=F[ix(i+q[0],j+q[1],k+q[2])];if(A<0!=B<0){let t=A/(A-B);for(let m=0;m<3;m++)s[m]+=p[m]+(q[m]-p[m])*t;c++}}
  if(!c)return -1;id.set(key,P.length/3);P.push(lo[0]+(i+s[0]/c)*d[0],lo[1]+(j+s[1]/c)*d[1],lo[2]+(k+s[2]/c)*d[2]);return P.length/3-1}
 for(let k=1;k<n;k++)for(let j=1;j<n;j++)for(let i=1;i<n;i++){let a=F[ix(i,j,k)]<0
  for(let [o,u,v] of [[[1,0,0],[0,1,0],[0,0,1]],[[0,1,0],[0,0,1],[1,0,0]],[[0,0,1],[1,0,0],[0,1,0]]]){let b=F[ix(i+o[0],j+o[1],k+o[2])]<0;if(a==b)continue;let q=[[0,0],[1,0],[1,1],[0,1]].map(([m,w])=>vert(i-m*u[0]-w*v[0],j-m*u[1]-w*v[1],k-m*u[2]-w*v[2]));if(q.includes(-1))continue;a?I.push(q[0],q[2],q[1],q[0],q[3],q[2]):I.push(q[0],q[1],q[2],q[0],q[2],q[3])}}
 let U=[];for(let i=0;i<P.length;i+=3)U.push(P[i]*6+P[i+2]*4,P[i+1]*6);return std(P,U,I)}
const cap=(p,a,b,ra,rb)=>{let x=p[0]-a[0],y=p[1]-a[1],z=p[2]-a[2],u=b[0]-a[0],v=b[1]-a[1],w=b[2]-a[2],t=clamp((x*u+y*v+z*w)/(u*u+v*v+w*w));return hypot(x-u*t,y-v*t,z-w*t)-mix(ra,rb,t)}
const cluster=canvas(1024,352),gps=canvas(512,320),radio=canvas(256,64);for(let m of [cluster,gps,radio]){m.generateMipmaps=false;m.minFilter=T.LinearFilter;m.anisotropy=4}
const cluM=basic(0xffffff,cluster),gpsM=basic(0xffffff,gps),radM=basic(0xffffff,radio)
const tones=['#f2b56c','#e3edf3','#55dbd7']
export const mirrors=[0,1,2,3].map(i=>new T.WebGLRenderTarget(i<2?416:256,i<2?832:224,{type:T.HalfFloatType,samples:2,generateMipmaps:false})),mirCams=[54,54,88,88].map((f,i)=>new T.PerspectiveCamera(i<2?40:74,i<2?.5:1.143,.15,1400))
const mirM=mirrors.map(r=>new T.ShaderMaterial({uniforms:{t:{value:r.texture},k:{value:.86}},vertexShader:'varying vec2 v;void main(){v=vec2(1.-uv.x,uv.y);gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',fragmentShader:'uniform sampler2D t;uniform float k;varying vec2 v;void main(){vec2 e=min(v,1.-v);gl_FragColor=vec4(texture2D(t,v).rgb*k*(.55+.45*smoothstep(0.,.03,min(e.x,e.y))),1.);}'}))
// ---- лобовое стекло
export const sceneCopy=new T.WebGLRenderTarget(4,4,{type:T.HalfFloatType,depthBuffer:false,generateMipmaps:true,minFilter:T.LinearMipmapLinearFilter})
export const GU={t:{value:sceneCopy.texture},n:{value:noiseTex},time:{value:0},rain:{value:0},amt:{value:0},w:{value:3},wip:{value:1},snow:{value:0},crack:{value:0},cp:{value:new T.Vector2(.5,.45)},res:{value:new T.Vector2()},sun:{value:0},gSun:{value:gSun},dark:{value:1}}
const glassM=new T.ShaderMaterial({uniforms:GU,transparent:true,depthWrite:false,side:T.DoubleSide,vertexShader:'varying vec2 v;varying vec3 vw;void main(){v=uv;vw=(modelMatrix*vec4(position,1.)).xyz-cameraPosition;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:`uniform sampler2D t,n;uniform float time,rain,amt,w,wip,snow,crack,sun,dark;uniform vec2 cp,res;uniform vec4 gSun;varying vec2 v;varying vec3 vw;
 float h1(vec2 p){vec3 q=fract(vec3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}
 vec2 drops(vec2 p,float sc,float dens,out float m,float slide){p.x*=2.12;vec2 g=p*sc;float col=floor(g.x);g.y+=slide*time*(.6+h1(vec2(col,7.)))*step(.7,h1(vec2(col,3.)));vec2 id=floor(g),f=fract(g)-.5;float r=h1(id),q=h1(id+17.3);vec2 o=(vec2(h1(id+3.1),h1(id+9.7))-.5)*.62;vec2 d=f-o;float R=.10+.24*q*q;float s=step(r,dens);float l=length(d*vec2(1.,.82))/R;m=s*(1.-smoothstep(.82,1.,l));return d/R*m;}
 void main(){vec2 uvs=gl_FragCoord.xy/res;float asp=2.12;
 // возраст последнего прохода щётки в точке стекла
 float per=6.28318/w,age=20.;vec2 pp=vec2(v.x*asp,v.y);
 for(int i=0;i<2;i++){vec2 b=vec2((i==0?.235:.70)*asp,-.045);vec2 d=pp-b;float L=length(d),an=atan(d.y,d.x);float th=clamp((an-.06)/1.32,0.,1.);if(L>.16&&L<1.02&&an>.02&&an<1.42){float t1=acos(1.-2.*th)/w;float a=min(mod(time-t1,per),mod(time+t1,per));age=min(age,a);}}
 float grow=wip>.5?mix(.02,1.,smoothstep(0.,2.2*mix(2.2,1.,rain),age)):1.;float dn=amt*grow;
 float m1,m2,m3;vec2 o1=drops(v,30.,dn*.62,m1,0.),o2=drops(v+.37,62.,dn*.72,m2,0.),o3=drops(v+.71,17.,dn*dn*.34,m3,.9*rain);
 vec2 off=o1+o2*.8+o3;float m=max(m1,max(m2,m3));
 vec3 col=vec3(0.);float a=0.;
 if(m>.01){vec2 q=clamp(uvs-off*vec2(.055,.10)*(m3>.3?1.3:.8),.002,.998);col=textureLod(t,q,2.4).rgb*(.72+.42*clamp(-off.y,-.8,1.))*1.05;a=m*.93;}
 float film=amt*(1.-smoothstep(0.,.5,age))*step(age,10.);if(film>.01&&a<.5){float st=texture2D(n,vec2(length(pp-vec2(.235*asp,-.045))*3.,atan(pp.y,pp.x-.5)*.5)).b;vec2 q=uvs+(st-.5)*.012*film;col=mix(textureLod(t,q,1.8).rgb,col,a);a=max(a,film*.55*st);}
 if(snow>.01){float s1,s2;drops(v+.13,38.,snow*.30*grow,s1,0.);drops(v+.61,64.,snow*.34*grow,s2,.05);float k=max(s1,s2)*(.45+.55*texture2D(n,v*vec2(31.,15.)).b);col=mix(col,vec3(.80,.85,.90)*dark,k);a=max(a,k*.75);}
 // пыль, разводы и ореол солнца на стекле
 float du=texture2D(n,v*vec2(3.1,1.7)).r*texture2D(n,v*vec2(9.,5.)).g;float g=max(dot(normalize(vw),gSun.xyz),0.);float arc=smoothstep(.25,.8,texture2D(n,vec2(length(pp-vec2(.235*asp,-.045))*5.3,.37)).r)*.55+.45;float edge=smoothstep(.16,.0,min(min(v.x,1.-v.x),min(v.y,1.-v.y)*.7));
 float hz=(du*.05+edge*.045)*(.25+sun*(pow(g,5.)*1.9+pow(g,60.)*5.*arc));vec3 hc=mix(vec3(.7,.75,.8),vec3(1.,.82,.6),clamp(sun*.6,0.,1.))*dark;
 for(int i=0;i<7;i++){vec2 bp=vec2(h1(vec2(float(i),2.)),h1(vec2(float(i),5.)));float bl=length((v-bp)*vec2(asp,1.)*vec2(1.,.75+.5*bp.x));if(bl<.0042){hc=vec3(.12,.10,.05)*dark;hz=.55;}}
 if(crack>.001){vec2 d=(v-cp)*vec2(asp,1.);float L=length(d),an=atan(d.y,d.x),k=0.;float s=floor((an+3.1416)*4.4),jit=(texture2D(n,vec2(L*1.6,s*.13)).r-.5)*.5;float ray=abs(fract((an+3.1416)*4.4+jit)-.5);k=max(k,(1.-smoothstep(0.,.018/max(L,.05)*.5,ray))*step(L,crack*(.5+.7*h1(vec2(s,1.)))));float rg=abs(fract(L*15.+jit*1.5+h1(vec2(s,4.))*.4)-.5);k=max(k,(1.-smoothstep(0.,.05,rg))*step(L,crack*.42)*step(.35,h1(vec2(s,floor(L*15.)))));float web=1.-smoothstep(0.,crack*.16+.001,L);col=mix(col,vec3(.85,.93,.97)*dark,k);a=max(a,k*.85);col=mix(col,vec3(.75,.8,.82)*dark,web*.7);a=max(a,web*.7);}
 vec3 c=mix(hc,col,a/max(a+hz,1e-4));gl_FragColor=vec4(c,clamp(a+hz*(1.-a),0.,1.));}`})
export function makeCab(cab,o){ // o:{v,stuff}
 let v=o.v,r={wipers:[]},acc=tones[v],aM=glow(acc,1),pad=nl([0x3a3632,0x3d4043,0x2a2f34][v],.72,6,.55),soft=nl([0x55524e,0x6c6e70,0x363d42][v],.80,6,.6),hard=nl(0x24272a,.55,14,.25),trim=v==0?pbr('weathered_planks',{color:0x7a4a2a,roughness:.55},1.2,.4):v==1?mat(0xa9adb0,.34,.85):mat(0x0b0d0f,.12,.3),leather=nl(0x262422,.58,7,.8),gloss=mat(0x08090a,.16),cloth=nl(0x8d877c,.95,9,.7)
 r.accent=aM;let u=driver
 // панель: верхняя полка, козырёк приборов, лицевая часть, центральная консоль развёрнута к водителю
 let nx=120,prof=[[0,0],[.10,0],[.24,0],[.36,1],[.44,1],[.47,1],[.50,1],[.54,1],[.66,1],[.80,1],[1,1]],P=[],U=[],I=[]
 let con=x=>smooth((x+.31)/.10)*(1-smooth((x-.40)/.14)),hood=x=>smooth((x-u+.34)/.07)*(1-smooth((x-u-.27)/.07))
 let S=x=>{let c=con(x),h=hood(x),t=(x-.05)*.34*c,d=-.70+.13*c+.02*h-t*.55+.05*smooth((abs(x)-1)/.2),y=2.215+.022*c+.066*h-(v==1?.012:0)+.05*smooth((abs(x)-.98)/.2)
  return [[2.06,-1.30],[2.13,-1.20],[2.17,-1.02],[y-.012,d-.12],[y,d-.045],[y-.006,d-.012],[y-.026,d+.004],[y-.050,d-.004-.06*h],[y-.16,d-.012-.045*h+.03*(1-c)],[y-.34,d+.02+.06*(1-c)],[1.45,d+.11]]}
 for(let i=0;i<=nx;i++){let x=-1.24+i/nx*2.48,s=S(x);s.forEach(([y,z],j)=>{P.push(x,y,z);U.push(x*2,(y-z)*2);if(i&&j){let n=P.length/3-1,m=n-s.length;I.push(m-1,n-1,n,m-1,n,m)}})}
 let dash=obj(cab,std(P,U,I),pad);pad.side=T.DoubleSide
 // приборный щиток
 let d=group(cab,u,2.172,-.735);d.rotation.x=-.24;box(d,gloss,0,0,.0,.52,.178,.03,.03,4);panel(d,cluM,0,.002,.018,.492,.156);for(let k of [-1,1]){let g=obj(d,new T.TorusGeometry(.072,.004,8,48),v==2?aM:chrome,k*.158,.002,.02);g.visible=v!=2}
 for(let k of [-1,1])for(let i=0;i<4;i++){box(cab,hard,u+k*.315,2.215-i*.034,-.690,.055,.027,.03,.006,3);box(cab,aM,u+k*.315,2.219-i*.034,-.674,.014,.0025,.002)}
 // дефлекторы
 const vent=(x,y,z,ry,w=.17,h=.10)=>{let g=group(cab,x,y,z);g.rotation.set(-.16,ry,0,'YXZ');box(g,trim,0,0,-.012,w+.022,h+.022,.03,.014,3);box(g,black,0,0,-.004,w,h,.03,.01);for(let i=0;i<5;i++){let s=box(g,hard,0,-h/2+(i+.5)*h/5,.012,w-.012,.005,.028);s.rotation.x=.45}box(g,chrome,.02,0,.024,.012,.03,.008,.003);return g}
 vent(-1.085,2.10,-.655,.34,.15,.12);vent(.50,2.105,-.635,-.10);vent(.98,2.13,-.665,-.05,.22,.08);box(cab,trim,.82,2.03,-.672,.66,.022,.02,.006);box(cab,trim,.82,1.90,-.64,.70,.10,.02,.008);box(cab,chrome,.82,1.945,-.625,.12,.018,.02,.006)
 // центральный модуль: навигатор, кнопки, климат
 let g=group(cab,.045,2.105,-.475);g.rotation.set(-.17,-.33,0,'YXZ');box(g,gloss,0,.035,-.012,.43,.232,.05,.016,4);box(g,trim,0,.035,-.02,.452,.254,.045,.02,4);panel(g,gpsM,-.0,.040,.0145,.30,.188)
 for(let k of [-1,1])for(let i=0;i<5;i++){box(g,hard,k*.182,.115-i*.036,.012,.038,.026,.014,.004,3);box(g,aM,k*.182,.115-i*.036,.0195,.014,.003,.001)}for(let k of [-1,1]){cyl(g,chrome,k*.182,-.062,.02,.017,.03).rotation.x=pi/2;cyl(g,hard,k*.182,-.062,.036,.014,.008).rotation.x=pi/2}
 let cl=group(g,0,-.170,0);box(cl,hard,0,0,-.005,.43,.128,.04,.012,3);panel(cl,radM,0,.035,.0165,.17,.040);for(let i of [-1,0,1]){cyl(cl,trim,i*.135,-.02,.018,.026,.022).rotation.x=pi/2;cyl(cl,hard,i*.135,-.02,.034,.022,.012).rotation.x=pi/2;box(cl,aM,i*.135,-.006,.041,.003,.010,.002)}for(let i=0;i<4;i++)box(cl,mat(i==1?0x8c1a12:0x1c1e20,.5),-.0675+i*.045,-.047,.016,.036,.02,.014,.004,3)
 box(cab,hard,0,1.38,.1,2.44,.06,2.2);box(cab,nl(0x1c1c1c,.95,8,1),0,1.42,.0,2.2,.02,1.9);for(let k of [-1,1])box(cab,pad,k*1.19,1.58,.1,.05,.44,2.2);
 // подстаканник и рычаги
 let sh=group(cab,.02,1.83,-.36);box(sh,soft,0,0,0,.42,.12,.42,.04,4);cyl(sh,black,.10,.055,.02,.045,.02);cyl(sh,black,-.02,.055,.02,.045,.02);link(sh,chrome,[-.12,.05,-.02],[-.11,.20,.0],.009);orb(sh,leather,-.11,.225,.0,.026,.034,.026)
 // двери, стойки, потолок
 for(let k of [-1,1]){let P=[],U=[],I=[],pf=[[1.40,1.16],[1.75,1.15],[1.90,1.10],[1.99,1.12],[2.055,1.185],[2.06,1.235]];for(let i=0;i<=24;i++){let z=-1.0+i/24*2.2;pf.forEach(([y,x],j)=>{P.push(k*(x-.02*sin(i/24*pi)*(j==2)),y-(z<-.3?(-.3-z)*.02:0),z);U.push(z*2,y*2);if(i&&j){let n=P.length/3-1,m=n-pf.length;k>0?I.push(m-1,n-1,n,m-1,n,m):I.push(m-1,n,n-1,m-1,m,n)}})}let o=obj(cab,std(P,U,I),pad)
  box(cab,trim,k*1.092,1.92,-.25,.02,.05,.9,.01);box(cab,hard,k*1.075,2.0,-.38,.08,.03,.30,.01,3);for(let i=0;i<3;i++)box(cab,black,k*1.065,2.018,-.47+i*.07,.035,.012,.045,.005,3);link(cab,chrome,[k*1.09,2.03,.08],[k*1.09,2.03,.24],.009)
  let ap=[];for(let i=0;i<=8;i++){let t=i/8;ap.push([k*mix(1.165,1.105,t),mix(2.03,3.10,t),mix(-1.10,-.80,t)+.0])}{let P=[],U=[],I=[];ap.forEach((p,i)=>{for(let [x,z] of [[-.030,.055],[.045,.050],[.055,-.02],[.035,-.075],[-.035,-.06],[-.030,.055]]){P.push(p[0]+k*x,p[1],p[2]+z);U.push(x*4+z*4,p[1]*2)}if(i)for(let j=1;j<6;j++){let n=i*6+j,m=n-6;I.push(m-1,m,n,m-1,n,n-1)}});let g=std(P,U,I).toNonIndexed();g.computeVertexNormals();obj(cab,g,soft);soft.side=T.DoubleSide}link(cab,black,[k*1.115,2.20,-.955],[k*1.085,2.62,-.835],.014);for(let y of [0,1])orb(cab,black,k*mix(1.13,1.095,y),mix(2.20,2.62,y),mix(-.975,-.855,y),.02)
  box(cab,soft,k*1.17,2.55,.46,.12,1.15,.13,.04,4);box(cab,soft,k*1.17,3.05,-.18,.13,.14,1.4,.05,4);link(cab,hard,[k*1.10,2.95,.40],[k*1.08,2.15,.43],.018)
  // корпус бокового зеркала
  let m=group(cab,k*1.50,2.47,-.98);m.rotation.y=k*-.36;box(m,black,0,.02,-.045,.285,.93,.13,.06,5);box(m,hard,0,.02,.012,.272,.915,.03,.014,3);panel(m,mirM[k<0?0:1],0,.145,.0285,.238,.60).castShadow=false;panel(m,mirM[k<0?2:3],0,-.315,.0285,.238,.225).castShadow=false;link(cab,black,[k*1.20,2.90,-.92],[k*1.46,2.86,-.99],.022);link(cab,black,[k*1.20,2.12,-1.0],[k*1.46,2.10,-1.0],.022)}
 box(cab,cloth,0,3.18,.02,2.3,.06,1.9,.03);let hd=box(cab,soft,0,3.115,-.72,2.26,.17,.42,.06,5);box(cab,black,0,3.075,-.96,2.2,.045,.07,.02);box(cab,hard,0,3.095,-.50,.50,.05,.20,.02,4);for(let k of [-1,1]){let l=box(cab,glow(0xfff0d8,.8),k*.16,3.068,-.50,.09,.008,.05,.003);l.userData.keep=1}box(cab,radM,0,3.068,-.44,.14,.008,.03)
 for(let k of [-1,1]){let s=box(cab,cloth,k*.55,3.035,-.80,.82,.018,.17,.008);s.rotation.x=.12;box(cab,hard,k*.55,3.03,-.885,.80,.012,.02,.005)}if(v==2)box(cab,aM,0,3.040,-.506,2.05,.005,.006);if(v==2)for(let k of [-1,1])box(cab,aM,k*1.10,1.955,-.25,.006,.006,.9)
 box(cab,cloth,0,2.4,1.12,2.4,1.7,.08);for(let k of [-1,1]){box(cab,cloth,k*.61,1.75,.42,.56,.16,.56,.07,4);box(cab,cloth,k*.61,2.18,.72,.54,.84,.15,.07,4);box(cab,leather,k*.61,2.70,.75,.30,.20,.11,.05,4)}
 // стекло
 {let P=[],U=[],I=[],a=24,b=10;for(let j=0;j<=b;j++)for(let i=0;i<=a;i++){let x=(i/a*2-1),y=j/b,w=mix(1.13,1.08,y);P.push(x*w,mix(2.055,3.05,y),mix(-1.27,-.985,y)+.11*x*x);U.push(i/a,y);if(i&&j){let n=P.length/3-1,m=n-a-1;I.push(m-1,m,n,m-1,n,n-1)}}let o=obj(cab,std(P,U,I),glassM);o.castShadow=o.receiveShadow=false;o.renderOrder=5;r.glass=o;P.length&&(o.userData.own=true)}
 for(let i=0;i<2;i++){let w=group(cab,[-.60,.45][i],2.045,-1.285+.02);w.rotation.x=-.28;link(w,black,[0,0,.01],[.50,.0,.02],.0075);link(w,black,[.02,.015,.012],[.45,.012,.02],.004);box(w,rubber,.56,0,.012,.98,.013,.018,.004);box(w,black,.56,.005,.018,.92,.008,.012,.003);orb(w,black,0,0,0,.022,.022,.03);r.wipers.push(w)}
 // мелочи на полке
 if(o.stuff){let t=group(cab,.40,2.205,-.90);t.rotation.y=.12;box(t,mat(0x20242a,.6),0,0,0,.30,.008,.22,.003);box(t,mat(0xeeece4,.9),0,.007,.008,.27,.005,.19);for(let i=0;i<9;i++)box(t,mat(0x5a6068,.9),-.02*(i%3),.0100,-.07+i*.018,.20-.02*(i%3),.0006,.003);link(t,mat(0x1a3a78,.3),[-.10,.016,.05],[.05,.016,-.02],.004)
  let sg=group(cab,.72,2.185,-.86);sg.rotation.y=-.4;for(let k of [-1,1]){let e=orb(sg,mat(0x0a0c0e,.06),k*.034,.018,0,.030,.022,.006);let f=obj(sg,new T.TorusGeometry(.029,.0022,8,28),chrome,k*.034,.018,0);f.scale.y=.76;link(sg,black,[k*.066,.024,0],[k*.062,.006,-.12],.0018)}link(sg,chrome,[-.008,.022,0],[.008,.022,0],.0018)
  let ph=group(cab,-.265,2.325,-.80);ph.rotation.set(-.22,.30,0,'YXZ');box(ph,black,0,-.075,-.01,.03,.08,.03,.008);box(ph,gloss,0,0,0,.078,.158,.010,.006,4);panel(ph,phoneM,0,0,.0056,.070,.148)
  let co=group(cab,.12,1.905,-.34);let cg=new T.CylinderGeometry(.041,.032,.125,24);obj(co,cg,mat(0xd9cbb4,.75),0,.05,0);cyl(co,mat(0x2a211a,.5),0,.116,0,.043,.014);cyl(co,mat(0x7a4a28,.9),0,.05,0,.0405,.055)
  let cb=group(cab,.16,2.262,-.80);cb.rotation.y=-.25;box(cb,mat(0x15171a,.5),0,.02,0,.19,.052,.15,.006,3);panel(cb,radM,-.02,.022,.0765,.09,.022);cyl(cb,chrome,.065,.02,.08,.010,.014).rotation.x=pi/2;let cp=[];for(let i=0;i<=60;i++){let t=i/60;cp.push([.09+.10*t+.007*cos(i*1.7),.0-.10*sin(t*pi)+.007*sin(i*1.7),.08+.06*t])}tube(cb,black,cp,.0032,200,5);for(let i=0;i<2;i++){let a=group(cab,-.12+.0*i,2.95,-.93)}
  link(cab,black,[.10,3.05,-.90],[.10,2.97,-.88],.004);box(cab,mat(0x3e7c4c,.8),.10,2.93,-.875,.045,.075,.004,.004)}
 // руль
 let pivot=group(cab,...hubPos);pivot.rotation.x=-.60;let w=r.wheel=group(pivot),RR=.236
 let rim=new T.TorusGeometry(RR,.0165,20,120);rim.attributes.uv.needsUpdate=true;for(let i=0;i<rim.attributes.uv.count;i++)rim.attributes.uv.setXY(i,rim.attributes.uv.getX(i)*1.6,rim.attributes.uv.getY(i)*.12);obj(w,rim,leather)
 for(let a of [.32,pi-.32,pi+.75,-.75]){let s=obj(w,new T.TorusGeometry(RR,.0172,16,6,.05),trim);s.rotation.z=a}
 let st=mat([0xb77a42,0xb8bcc0,0x2fa8a4][v],.8);for(let i=0;i<150;i++){let a=i*pi/75;box(w,st,(RR-.0145)*cos(a),(RR-.0145)*sin(a),.0085,.0014,.0062,.0016).rotation.z=a+.35}
 // ступица и спицы — поле расстояний
 {let sm=(a,b,k)=>{let h=clamp(.5+.5*(b-a)/k);return mix(b,a,h)-k*h*(1-h)},rb=(x,y,z,a,b,c,r)=>{let X=abs(x)-a+r,Y=abs(y)-b+r,Z=abs(z)-c+r;return hypot(max(X,0),max(Y,0),max(Z,0))+min(max(X,Y,Z),0)-r}
  let hub=net((x,y,z)=>{let tp=1+(y+.02)*1.3;return rb(x/tp,y+.004,z-.012-.10*(0-(x*x+y*y)*2.2),.082,.072,.024,.022)},[-.13,-.10,-.04],[.13,.10,.06],44);obj(w,hub,leather)
  let sp=net((x,y,z)=>{let X=abs(x),a=rb(X-.145,y-.004,z+.002,.085,.026,.011,.009),p=[X,y,z],b=cap(p,[.060,-.05,-.004],[.125,-.203,-.002],.017,.012);let c=sm(a,b,.02);return c},[-.24,-.235,-.03],[.24,.06,.03],60);obj(w,sp,v==1?trim:hard)}
 let em=group(w,0,.002,.0335);panel(em,label(['VELA','RUNA','KASK'][v],'#17181a','#aeb2b5',5),0,0,.0015,.062,.0125)
 for(let k of [-1,1])for(let i=0;i<2;i++)for(let j=0;j<2;j++){box(w,gloss,k*(.118+i*.032),.016-j*.024,.012,.028,.020,.008,.004,3);box(w,aM,k*(.118+i*.032),.016-j*.024,.0165,.008,.0022,.001)}
 for(let k of [-1,1]){let s=link(cab,hard,[u+k*.05,2.225,-.36],[u+k*.205,2.262,-.415],.0095);cyl(cab,hard,u+k*.215,2.265,-.418,.0125,.05).rotation.z=pi/2+k*.2;box(cab,trim,u+k*.232,2.269,-.422,.006,.022,.022,.004)}
 cyl(pivot,hard,0,0,-.10,.055,.17).rotation.x=pi/2
 // руки: кожа, манжета, рукав со складками, часы на левой
 let slv=nl([0x3f4030,0x2b3242,0x23282c][v],.96,5,1.0);slv.side=T.DoubleSide
 for(let k of [-1,1]){let h=group(w);h.scale.x=k;h.position.y=.030;h.rotation.z=k*.06;obj(h,handGeo(),skinMat).userData.keep=1
  let A0=[.342,-.116,.112],E0=[.395,-.385,.315],n=44,c=30,D=V(E0[0]-A0[0],E0[1]-A0[1],E0[2]-A0[2]).normalize(),X=V(1,0,0).cross(D).normalize(),Y=D.clone().cross(X),P=[],U=[],I=[]
  for(let i=-3;i<=n;i++){let t=max(0,i)/n,q=V(...A0).lerp(V(...E0),t*1.12),r0=i<0?.0285-.0015*(i+3):mix(.0325,.058,t**.8)+(i<4?.0022:0);for(let j=0;j<=c;j++){let a=j/c*2*pi,f1=noise(t*13+sin(a)*1.6+k*7,cos(a)*2.2+4)-.5,f2=1-abs(noise(t*22+a*.9+k*3,cos(a)*1.7+9)*2-1),R1=r0+(i>3?f1*.0085*(.5+t)-(f2>.72?(f2-.72)*.018:0):0),p=q.clone().addScaledVector(X,cos(a)*R1).addScaledVector(Y,sin(a)*R1);if(i<0)p.addScaledVector(D,(i+3)*.0008);P.push(p.x,p.y,p.z);U.push(j/c*.8,t*1.6);if(i>-3&&j){let e=P.length/3-1,f=e-c-1;I.push(f-1,f,e,f-1,e,e-1)}}}
  obj(h,std(P,U,I),slv);if(k<0){let q=V(...A0).addScaledVector(D,-.012),g=group(h,q.x,q.y,q.z);g.quaternion.setFromUnitVectors(V(0,1,0),D);let st1=cyl(g,rubber,0,0,0,.0290,.018);st1.scale.x=.0275;let fc=group(g,0,0,0);fc.quaternion.setFromUnitVectors(V(0,0,1),Y.clone().applyQuaternion(g.quaternion.clone().invert()));cyl(fc,steel,0,0,.0285,.0165,.007).rotation.x=pi/2;cyl(fc,black,0,0,.0325,.0145,.001).rotation.x=pi/2;box(fc,mat(0xe8e8e0),0,.004,.0334,.001,.008,.0006);box(fc,mat(0xe8e8e0),.003,0,.0334,.006,.001,.0006)}}
 mergeGroup(w,o=>o.userData.keep);let kids=[...cab.children].filter(c=>c!=pivot&&!r.wipers.includes(c)&&c!=r.glass);let body=group(cab);kids.forEach(c=>body.add(c));mergeGroup(body,o=>o.material.isShaderMaterial);r.wipers.forEach(m=>mergeGroup(m))
 cab.traverse(o=>o.layers.set(1));return r
}
const phoneM=basic(0xffffff,canvas(140,296,(c,w,h)=>{let g=c.createLinearGradient(0,0,0,h);g.addColorStop(0,'#20465e');g.addColorStop(1,'#0c1620');c.fillStyle=g;c.fillRect(0,0,w,h);c.fillStyle='#fff';c.textAlign='center';c.font='300 46px Segoe UI';c.fillText('12:43',w/2,86);c.font='14px Segoe UI';c.fillText('пн, 21 декабря',w/2,112);c.fillStyle='#ffffff26';for(let i=0;i<2;i++){c.beginPath();c.roundRect(12,150+i*54,w-24,44,9);c.fill()}c.fillStyle='#dfe8ee';c.font='11px Segoe UI';c.textAlign='left';c.fillText('Диспетчер',22,168);c.fillText('Рампа 4 свободна',22,184);c.fillText('Погода: −2…+3°',22,226)}))
export function dials(s){ // s: состояние
 let c=cluster.image.getContext('2d'),col=tones[s.v],W=1024,H=352;c.fillStyle='#07090b';c.fillRect(0,0,W,H);c.textAlign='center'
 const tx=(a,x,y,h,f=col,w='600')=>{c.fillStyle=f;c.font=w+' '+h+'px "Segoe UI"';c.fillText(a,x,y)}
 const dial=(x,val,rng,un,step,red)=>{c.save();c.translate(x,176);let g=c.createRadialGradient(0,0,20,0,0,158);g.addColorStop(0,'#14181b');g.addColorStop(1,'#090b0d');c.fillStyle=g;c.beginPath();c.arc(0,0,158,0,7);c.fill();c.strokeStyle='#5a6064';c.lineWidth=3;c.stroke()
  if(red){c.strokeStyle='#c63a20';c.lineWidth=9;c.beginPath();c.arc(0,0,141,2.36+4.71*red,2.36+4.71);c.stroke()}else{c.strokeStyle='#4c8a3a';c.lineWidth=7;c.beginPath();c.arc(0,0,141,2.36+4.71*.36,2.36+4.71*.5);c.stroke()}
  let n=rng/step;for(let j=0;j<=n*5;j++){let a=2.36+4.71*j/n/5,b=j%5==0;c.strokeStyle=b?'#f4f1ea':'#a8a6a0';c.lineWidth=b?4.5:2;c.beginPath();c.moveTo(cos(a)*(b?120:130),sin(a)*(b?120:130));c.lineTo(cos(a)*145,sin(a)*145);c.stroke();if(b)tx(Math.round(j/5*step/(rng>1000?100:1)),cos(a)*98,sin(a)*98+9,rng>1000?26:23,'#efece4')}
  tx(un,0,64,17,'#8f959a');let a=2.36+4.71*clamp(val/rng);c.rotate(a);c.shadowColor='#ff3a10';c.shadowBlur=12;c.fillStyle='#ff4a20';c.beginPath();c.moveTo(-26,-5);c.lineTo(132,-1.6);c.lineTo(132,1.6);c.lineTo(-26,5);c.fill();c.shadowBlur=0;c.fillStyle='#1a1d20';c.beginPath();c.arc(0,0,20,0,7);c.fill();c.strokeStyle='#3a3f43';c.lineWidth=2;c.stroke();c.restore()}
 if(s.v==2){for(let k of [0,1]){let x=k?842:182,f=k?clamp(s.kmh/120):clamp(s.rpm/2600);c.lineWidth=20;c.strokeStyle='#17282b';c.beginPath();c.arc(x,182,128,2.36,7.07);c.stroke();let g=c.createLinearGradient(x-120,0,x+120,0);g.addColorStop(0,'#1d8f8c');g.addColorStop(1,k||f<.8?'#7ff5f0':'#ff6a30');c.strokeStyle=g;c.beginPath();c.arc(x,182,128,2.36,2.36+4.71*max(.004,f));c.stroke();for(let j=0;j<=12;j++){let a=2.36+4.71*j/12;c.strokeStyle='#8fb5b5';c.lineWidth=j%2?2:4;c.beginPath();c.moveTo(x+cos(a)*100,182+sin(a)*100);c.lineTo(x+cos(a)*110,182+sin(a)*110);c.stroke()}tx(k?Math.round(s.kmh):Math.round(s.rpm/10)*10,x,200,k?74:54,'#f2ffff','300');tx(k?'км/ч':'об/мин',x,240,19,'#7fa3a3')}}
 else{dial(172,s.rpm,2600,'×100 об/мин',400,.84);dial(852,s.kmh,120,'км/ч',20)}
 c.fillStyle='#0d1215';c.beginPath();c.roundRect(352,54,320,246,14);c.fill();c.strokeStyle='#262e33';c.lineWidth=2;c.stroke()
 tx(Math.round(s.kmh),512,142,76,'#fbfaf5','400');tx('км/ч',512,166,16,'#8a939a');tx(s.engine?'D '+s.gear:'СТОП',512,206,28,col);c.fillStyle='#1c2428';c.fillRect(372,220,280,2);tx((s.s/1000).toFixed(1)+' км',430,250,18,'#c4cbd0','400');tx(s.temp+' °C',592,250,18,'#c4cbd0','400')
 for(let [x,f,l] of [[380,.72,'⛽'],[526,.62,'AIR']]){c.fillStyle='#222b30';c.fillRect(x+34,270,90,9);c.fillStyle=col;c.fillRect(x+34,270,90*f,9);tx(l,x+14,280,13,'#9aa3a8')}
 if(s.blink)tx(s.sig<0?'⬅':'➡',s.sig<0?384:640,104,38,'#35e05a');if(s.lights)tx('☀',404,206,20,'#4fd07a');if(s.auto)tx('AUTO',620,204,18,'#6ab8ff');if(!s.engine)tx('⚠',404,176,24,'#ff5a30');if(s.brake)tx('Ⓟ',620,176,22,'#ff4a30');cluster.needsUpdate=true
 c=gps.image.getContext('2d');W=512;H=320;let nt=s.dark;c.fillStyle=nt?'#1c2830':s.zone==4?'#cfd2cc':'#b9cf9a';c.fillRect(0,0,W,H)
 let m0=s.map;if(s.zone==1||s.zone==4){c.fillStyle=nt?'#16354c':'#8fbfdc';c.beginPath();c.moveTo(W,0);for(let i=0;i<m0.length;i++)c.lineTo(256+m0[i][0]*.62+(s.zone==4?46:22),238-m0[i][1]*.62);c.lineTo(W,H);c.fill()}
 for(let i=0;i<16;i++){let y=((i*61+s.s*.62)%420)-50,x=(rand(i+floor((i*61+s.s*.62)/420))*512);c.fillStyle=nt?'#24343a':'#9fbd80';c.beginPath();c.ellipse(x,y,46,24,i,0,7);c.fill()}
 for(let [w,f] of [[30,nt?'#0c1216':'#7b8790'],[24,nt?'#46535c':'#f7f6ef'],[11,'#d6457a']]){c.lineWidth=w;c.strokeStyle=f;c.lineJoin='round';c.beginPath();m0.forEach(([x,y],i)=>i?c.lineTo(256+x*.62,238-y*.62):c.moveTo(256+x*.62,238-y*.62));c.stroke()}
 c.save();c.translate(256,238);c.fillStyle='#fff';c.beginPath();c.moveTo(0,-26);c.lineTo(19,20);c.lineTo(0,10);c.lineTo(-19,20);c.fill();c.fillStyle='#1b62c8';c.beginPath();c.moveTo(0,-20);c.lineTo(14,14);c.lineTo(0,6);c.lineTo(-14,14);c.fill();c.restore()
 c.fillStyle=nt?'#0e3a2a':'#1c6a48';c.fillRect(0,0,W,58);c.textAlign='left';tx('↑  '+s.dest,18,39,27,'#fff');c.textAlign='right';tx(s.left,W-16,39,24,'#d6efe0');c.fillStyle='#10181ee0';c.fillRect(0,H-38,W,38);c.textAlign='left';tx('Прибытие '+s.eta,16,H-12,19,'#e8edf0','400');c.textAlign='right';tx(Math.round(s.kmh)+' км/ч',W-16,H-12,19,'#e8edf0');gps.needsUpdate=true
 c=radio.image.getContext('2d');c.fillStyle='#0a0c0e';c.fillRect(0,0,256,64);c.textAlign='left';tx('FM 98,4',12,42,30,col,'400');c.textAlign='right';tx('21,5°',246,42,30,col,'400');if(!radio.up){radio.needsUpdate=true;radio.up=1}
}
export function glowLevel(k,v){let c=new T.Color(tones[v]);for(let m of [cluM,gpsM,radM])m.color.setScalar(k);phoneM.color.setScalar(k*.7);return c.multiplyScalar(k*.9)}
