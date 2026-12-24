// Рельеф, материалы земли и дороги, дальние горы, вода
import {T,S,tex,pbr,V,point,road,edge,multi,zone,bridge,tunnels,noise,fbm,smooth,mix,clamp,sin,cos,abs,min,max,floor,rand} from './core.js'
const t=(n,s=true)=>tex(n,1,1,s)
export const noiseTex=(()=>{ // тайлящийся шум, 4 независимых канала
 let n=256,d=new Uint8Array(n*n*4)
 for(let c=0;c<4;c++){let g=(x,y,p)=>{let i=floor(x),j=floor(y),a=smooth(x-i),b=smooth(y-j),k=(u,v)=>rand((u%p+p)%p+((v%p+p)%p)*57.3+c*911+p*3.1);return mix(mix(k(i,j),k(i+1,j),a),mix(k(i,j+1),k(i+1,j+1),a),b)}
  for(let y=0;y<n;y++)for(let x=0;x<n;x++){let s=0,a=.5,p=[4,8,16,3][c];for(let o=0;o<5;o++){s+=a*g(x/n*p,y/n*p,p);p*=2;a*=.5}d[(y*n+x)*4+c]=clamp(s/.97)*255}}
 let m=new T.DataTexture(d,n,n);m.wrapS=m.wrapT=T.RepeatWrapping;m.magFilter=T.LinearFilter;m.minFilter=T.LinearMipmapLinearFilter;m.generateMipmaps=true;m.anisotropy=4;m.needsUpdate=true;return m})()
// ---- высота земли относительно дороги
export const cutMask=q=>{let z=zone(q);if(z>1||bridge(q))return 0;let c=smooth((noise(q/95+3,z*7)-.44)/.16);for(let [a,b] of tunnels)c=max(c,smooth(1-max(a-q,q-b)/110));return c}
export function land(q,u){
 let a=abs(u)-edge(q),z=zone(q)
 if(bridge(q)){let w=smooth(min(q-(z?7000:800),(z?7800:1400)-q)/55),sea=z&&u>0
  return mix(sea?-min(25,max(.05,a*.52)):-.08+max(a-3,0)*(u<0?.5:.16),-36+max(a-48,0)*(u<0?.34:.2)+(fbm(q/60,u/50)-.5)*16,w)-smooth((a-150)/170)*150}
 if(z==4)return u>57?-7:-.09
 let tn=0,tl=14+clamp((a-7)*3.4,0,75);for(let [s,e] of tunnels)tn=max(tn,smooth((min(q-s,e-q)+tl)/(tl+2)))
 if(z==1&&u>0&&tn<.004)return a<1.7?-.08:-.08-min(25,(a-1.7)*.62*(.8+.5*noise(q/7,u/5)))
 if(a<1.8||z==3&&a<20)return -.08
 let n=fbm(q/46+9,u/38+z*31,4)-.5,m=fbm(q/9,u/8,3)-.5,h
 if(z<2){
  let c=u<0?cutMask(q):z?1:cutMask(q)*smooth((noise(q/140,55)-.6)/.1),ch=(7+7*noise(q/40,2))*c
  let sl=u<0?.44:.10+.2*noise(q/300,8),f=smooth((a-2.6)/16)
  h=-.1-(1-c)*.55*smooth((a-1.8)/1.6)*(1-smooth((a-5)/3))+ch*(.52*smooth((a-5.6-m*1.6)/1.7)+.48*smooth((a-8.1-m*2.2-1.4*noise(q/13,9))/1.9))+(a-3)*sl*f*(1+n*1.1)+m*2.2*f+n*9*smooth((a-9)/40)
  if(z==1&&u>0)h=a<1.7?-.08:-.08-min(25,(a-1.7)*.62*(.8+.5*noise(q/7,u/5)))
  if(tn)h=max(h,mix(h,min(13+10*noise(u/27,q/53)-max(0,a-12)*(u>0?.42:-.1)+(fbm(q/17,u/15,3)-.5)*9*smooth((a-9)/10),10.2+max(0,a-4.5)*.75),tn))
 }else h=-.09-.5*smooth((a-1.8)/2)*(1-smooth((a-5)/4))+(a-3)*.03*(1+n*2)+n*(z==2?7:3.4)*smooth((a-8)/50)+m*.35*smooth((a-6)/10)
 return h-smooth((a-215)/130)*(z<2?150:14)
}
// ---- материал земли
const TX={grass:t('leafy_grass_diff.webp'),forest:t('forest_ground_04_diff.webp'),gravel:t('gravel_floor_diff.webp'),rock:t('rock_face_03_diff.webp'),rockN:t('rock_face_03_nor.webp',false),snow:t('snow_02_diff.webp')}
const splatPars=`uniform sampler2D tGrass,tForest,tGravel,tRock,tRockN,tNoise,tSnow;
vec3 triC(sampler2D m,vec3 p,vec3 w){return texture2D(m,p.zy).rgb*w.x+texture2D(m,p.xz).rgb*w.y+texture2D(m,p.xy).rgb*w.z;}
vec3 triN(sampler2D m,vec3 p,vec3 w,vec3 n,float k){vec3 a=texture2D(m,p.zy).xyz*2.-1.,b=texture2D(m,p.xz).xyz*2.-1.,c=texture2D(m,p.xy).xyz*2.-1.;
 return normalize(vec3(0.,a.y,a.x)*w.x*k+vec3(b.x,0.,b.y)*w.y*k+vec3(c.x,c.y,0.)*w.z*k+n);}
`
export const groundMat=new T.MeshStandardMaterial({roughness:1,side:T.DoubleSide})
groundMat.onBeforeCompile=f=>{
 Object.assign(f.uniforms,{tGrass:{value:TX.grass},tForest:{value:TX.forest},tGravel:{value:TX.gravel},tRock:{value:TX.rock},tRockN:{value:TX.rockN},tNoise:{value:noiseTex},tSnow:{value:TX.snow}})
 f.vertexShader='attribute vec4 sp;varying vec4 vSp;varying vec3 vW,vN2;\n'+f.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nvSp=sp;vW=(modelMatrix*vec4(position,1.)).xyz;vN2=normalize(mat3(modelMatrix)*normal);')
 f.fragmentShader='varying vec4 vSp;varying vec3 vW,vN2;\n'+splatPars+f.fragmentShader.replace('#include <map_fragment>',`
 vec3 gn=normalize(vN2);if(gn.y<0.)gn=-gn;float dist=length(vViewPosition);vec2 P=vW.xz;
 vec4 n1=texture2D(tNoise,P*.0031),n2=texture2D(tNoise,P*.021+.3),n3=texture2D(tNoise,P*.17);
 float fd=smoothstep(350.,1500.,dist);n2=mix(n2,texture2D(tNoise,P*.0017+.7),fd);n3=mix(n3,texture2D(tNoise,P*.0093),fd);
 vec3 w=pow(abs(gn),vec3(5.));w/=w.x+w.y+w.z;
 vec3 roN=triC(tRock,vW*.085,w)*.62+triC(tRock,vW*.021+.37,w)*.55,roF=triC(tRock,vW*.0041+.2,w)*.7+triC(tRock,vW*.00113+.1,w)*.5,roD=triC(tRock,vW*.27+.11,w),ro=mix(roN*(.45+.62*clamp(dot(roD,vec3(.333))/.11,.25,2.)),roF,fd);ro=mix(ro,ro*vec3(.93,.98,1.04),n1.g)*(.62+.75*n1.r)*(.75+.5*n2.b);float strata=texture2D(tNoise,vec2(vW.y*.045+n1.r*.6,n2.r*.12)).r;ro*=(.7+.6*strata)*mix(vec3(.66,.62,.58),vec3(.86,.90,1.),fd);ro=mix(vec3(dot(ro,vec3(.33))),ro,.35)*vec3(.90,.95,1.0);
 vec3 gr=texture2D(tGrass,P*.31).rgb*.55+texture2D(tGrass,P*.057+.2).rgb*.5;gr=mix(vec3(dot(gr,vec3(.3,.6,.1))),gr,.45);gr*=mix(vec3(.62,.86,.34),vec3(.86,.93,.43),smoothstep(.42,.8,n1.b+n2.a*.35-.12))*(.62+.62*n2.r)*(.8+.4*n3.g);
 vec3 fo=texture2D(tForest,P*.24).rgb*.85*(.55+.7*n2.g);vec3 gv=texture2D(tGravel,P*.42).rgb*(.55+.6*n2.r);
 vec3 can=mix(vec3(.018,.034,.014),vec3(.045,.062,.02),n2.r*n1.b*1.6)*(.15+1.75*texture2D(tNoise,vec2(P.x*.09,P.y*.09+vW.y*.05)).g*(.55+.9*texture2D(tNoise,P*.013).b))*mix(1.,smoothstep(.30,.68,texture2D(tNoise,vec2(P.x*.0125,P.y*.0125+vW.y*.006)).g)*1.6+.25,smoothstep(500.,1200.,dist));
 float far=smoothstep(170.,420.,dist);fo=mix(fo,can,far);gr=mix(gr,gr*.85,far);
 float fw=clamp(vSp.x+(n2.b-.5)*.9*step(.01,vSp.x),0.,1.);vec3 c=mix(gr,fo,smoothstep(.25,.75,fw));
 c=mix(c,vec3(.36,.265,.10)*(.7+.6*n2.r)*(.75+.5*texture2D(tNoise,vec2(P.x*1.3,P.y*.05)).r),clamp(vSp.z,0.,1.));
 float gw=smoothstep(.3,.7,vSp.y+(n3.r-.5)*.75);c=mix(c,gv,gw);
 float rk=smoothstep(.80,.66,gn.y+(n2.r-.5)*.3+(n3.b-.5)*.12);rk=max(rk*(1.-gw)*(1.-vSp.x*far*.85),smoothstep(.35,.65,vSp.w+(n2.g-.5)*.6));
 float moss=smoothstep(.55,.85,gn.y+(n3.r-.5)*.5)*smoothstep(.35,.65,n2.a);c=mix(c,mix(ro,gr*.8,moss*.65),rk);
 float hs=vW.y+(n1.r-.5)*190.+(n2.r-.5)*60.,sn=smoothstep(330.,400.,hs)*smoothstep(.60,.80,gn.y+(n2.g-.5)*.42+smoothstep(420.,800.,vW.y)*.12);sn*=1.-.75*smoothstep(.45,.72,texture2D(tNoise,vec2(P.x*.004+P.y*.004,vW.y*.011)).r)*smoothstep(.86,.62,gn.y);
 sn=max(sn,gMisc.x*smoothstep(.35,.7,gn.y+(n3.r-.5)*.4)*smoothstep(0.,.35,gMisc.x+n2.r-.45));
 vec3 sc=mix(vec3(.74,.79,.86),texture2D(tSnow,P*.2).rgb*1.05,.5*smoothstep(400.,60.,dist));c=mix(c,sc,sn);
 c*=1.-gSun.w*.38*(1.-sn);diffuseColor.rgb=c;`)
 .replace('#include <roughnessmap_fragment>','float roughnessFactor=mix(mix(.96,.80,rk),.62,sn);roughnessFactor*=1.-gSun.w*.42*(rk+gw*.6);')
 .replace('#include <normal_fragment_maps>','vec3 wn=triN(tRockN,vW*.085,w,gn,rk*(1.-sn*.7)*2.1);wn=mix(wn,triN(tRockN,vW*.27+.11,w,wn,1.1),rk*(1.-fd)*.6);wn=mix(wn,triN(tRockN,vW*mix(.021,.0041,fd)+.37,w,gn,1.5+fd),max(rk*.5,sn*fd*.38));normal=normalize((viewMatrix*vec4(wn,0.)).xyz);')
}
function mesh(P,N,U,SP,I,m){let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(P,3));if(U)g.setAttribute('uv',new T.Float32BufferAttribute(U,2));if(SP)g.setAttribute('sp',new T.Float32BufferAttribute(SP,4));g.setIndex(I);if(N)g.setAttribute('normal',new T.Float32BufferAttribute(N,3));else g.computeVertexNormals();let o=new T.Mesh(g,m);o.receiveShadow=true;o.userData.own=true;return o}
const grid=(I,n,w)=>{let m=n-w;I.push(m-1,m,n,m-1,n,n-1)}
const cols=[0,.5,1,1.7,2.4,3.1,3.8,4.6,5.5,6.6,8,9.6,11.5,14,17,20,24,28,33,39,46,54,64,76,90,106,124,144,166,190,216,245,280,320,355]
export const forestMask=(q,u)=>{let z=zone(q),a=abs(u)-edge(q)
 if(z==0)return smooth((a-(u<0?6:9))/9)*smooth((fbm(q/130+4,u/110+2,3)-(u<0?.27:.35+.1*smooth((60-a)/50)))/.10)
 if(z==1)return u>0?0:smooth((a-5)/9)*smooth((fbm(q/120,u/90,3)-.33)/.1)
 if(z==2)return smooth((a-30)/18)*smooth((fbm(q/260,u/190+7,3)-.50)/.05)
 return z==3?smooth((a-46)/20)*smooth((fbm(q/170,u/120+3,3)-.55)/.05):0}
export const fieldMask=(q,u)=>{let z=zone(q),a=abs(u);return z<2||z>3?0:smooth((a-(z==3?34:30))/4)*(noise(floor(q/170)+.5,floor(a/115)*7+(u<0?90:3))>.52?1:0)*(1-forestMask(q,u))}
export function*strips(q){
 let step=4,len=200,z=zone(q)
 for(let k of [-1,1]){
  let P=[],Sx=[],N=[],I=[],w=cols.length;if(z==4&&k==1)continue
  for(let j=0;j<=len/step;j++){let a=q+j*step;for(let i=0;i<w;i++){let u=k*(edge(a)+cols[i]),h=land(a,u),p=point(a,u,h);P.push(p.x,p.y,p.z)
   let e=max(.7,cols[i]*.04),dx=(land(a,u+e)-land(a,u-e))/(2*e),dq=(land(a+e,u)-land(a-e,u))/(2*e),nn=V(-dx,1,dq).normalize();N.push(nn.x,nn.y,nn.z)
   let gv=z==4?1:(1-smooth((cols[i]-1.1)/1.2))*(z==3?.8:1)
   Sx.push(forestMask(a,u),gv,fieldMask(a,u),z<2&&k<0?cutMask(a)*smooth((cols[i]-3)/2)*(1-smooth((cols[i]-9)/4))*.75:z==1&&k>0?smooth((cols[i]-3)/2.5)*(.62+.38*noise(a/9,cols[i]/5)):0)
   if(j&&i){let n=P.length/3-1,m=n-w;k>0?I.push(m-1,m,n,m-1,n,n-1):I.push(m,m-1,n,n,m-1,n-1)}}
   if(j%10==9)yield}
  yield mesh(P,tunnels.some(([a,b])=>q+200>=a-60&&q<=b+60)?null:N,null,Sx,I,groundMat)}
}
export function under(q){ // дно под мостом и земля под полотном в тоннеле
 let P=[],Sx=[],I=[];for(let j=0;j<=50;j++)for(let i=0;i<=6;i++){let a=q+j*4,u=(i/3-1)*(edge(a)+.4),p=point(a,u,min(-.3,bridge(a)?land(a,u<0?-edge(a)-.4:edge(a)+.4):-.3));P.push(p.x,p.y,p.z);Sx.push(0,.4,0,.3);if(j&&i)grid(I,P.length/3-1,7)}
 return mesh(P,null,null,Sx,I,groundMat)}
export function roof(q){let P=[],Sx=[],I=[],W=[-34,-26,-19,-13,-8.6,-5,0,5,8.6,13,19,26,34],[s,b]=tunnels.find(([s,b])=>q>=s&&q<b)
 for(let j=0;j<=50;j++)for(let i=0;i<13;i++){let a=q+j*4,u=W[i],h=max(land(a,u),min(9.6+fbm(a/22,u/18)*7*smooth(min(a-s,b-a)/20),10.4+abs(u)*.35))-(abs(u)>30?3:0),p=point(a,u,h);P.push(p.x,p.y,p.z);Sx.push(.9*smooth(noise(a/14,u/10)*2-.4),0,0,.25);if(j&&i)grid(I,P.length/3-1,13)}
 return mesh(P,null,null,Sx,I,groundMat)}
// ---- дорожное полотно: разметка, колеи, трещины, заплатки и лужи считаются в шейдере
export const wet={value:0},reflT={value:null},reflM={value:new T.Matrix4()},plane4={value:new T.Vector4(0,1,0,0)},reflOn={value:0}
export const roadMat=pbr('asphalt_02',{normalScale:new T.Vector2(.9,.9)})
const crackT=t('road_damaged_clean_diff.webp'),crackN=t('road_damaged_clean_nor.webp',false)
roadMat.onBeforeCompile=f=>{
 Object.assign(f.uniforms,{tNoise:{value:noiseTex},tCr:{value:crackT},tCrN:{value:crackN},wet,reflT,reflM,plane4,reflOn})
 f.vertexShader='attribute vec3 aux;varying vec3 vA;varying vec2 vR;varying vec3 vW;uniform mat4 reflM;uniform vec4 plane4;varying vec4 vRf;\n'+f.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nvA=aux;vR=uv;vW=(modelMatrix*vec4(position,1.)).xyz;vec3 pp=vW-plane4.xyz*(dot(plane4.xyz,vW)-plane4.w);vRf=reflM*vec4(pp,1.);')
 f.fragmentShader='varying vec3 vA;varying vec2 vR;varying vec3 vW;varying vec4 vRf;uniform sampler2D tNoise,tCr,tCrN,reflT;uniform float wet,reflOn;\n'+f.fragmentShader.replace('#include <map_fragment>',`
 vec2 r=vR;float ed=vA.x,mu=vA.y,zn=vA.z;vec4 a1=texture2D(tNoise,r*vec2(.013,.0061)),a2=texture2D(tNoise,r*vec2(.09,.017)),a3=texture2D(tNoise,r*.31),a4=texture2D(tNoise,r*1.9);
 vec3 c=texture2D(map,r*.36).rgb*.6+texture2D(map,r*.117+.3).rgb*.45;c=mix(vec3(dot(c,vec3(.333))),c,.55)*vec3(1.0,.985,.965);
 float ln=mu>.5?min(abs(abs(r.x)-2.35),abs(abs(r.x)-6.3)):abs(abs(r.x)-1.98);
 float wt=exp(-pow((abs(ln-.92))/.34,2.)),oil=exp(-ln*ln/.12);
 c*=.80+.42*a1.r+.16*(a2.g-.5);c*=1.-.17*wt*(.6+.8*a2.b);c*=1.-.15*oil*(.4+a2.r);
 // швы укладки и заплатки
 float cell=floor(r.y/23.),h1=hash12(vec2(cell,3.+floor(zn))),h2=hash12(vec2(cell,9.)),h3=hash12(vec2(cell,21.));
 vec2 pc=vec2((h1-.5)*ed*1.3,(cell+.3+.4*h2)*23.),ps=vec2(.55+h3*1.25,1.2+h1*5.);vec2 pd=abs(r-pc)-ps;float pe=max(pd.x,pd.y)+(a4.r-.5)*.05,patchA=(1.-smoothstep(0.,.03,pe))*step(.45,h3),rim=exp(-pow(pe/.045,2.))*step(.45,h3);
 c=mix(c,c*(h2>.5?.62:1.22)*vec3(.98,1.,1.03),patchA*.8);
 float sl=(abs(r.x+(a2.r-.5)*.5-(h1-.5)*3.)<.028&&a1.g>.52)?1.:0.;float tar=max(sl,rim*.85);
 vec3 cr=texture2D(tCr,r*.165).rgb;float cm=smoothstep(.50,.66,a1.b+a2.a*.22-.05),ck=clamp((.34-dot(cr,vec3(.333)))*4.2,0.,1.)*cm;
 c=mix(c,c*.34,ck);c=mix(c,vec3(.018),tar*.72);
 float ew=smoothstep(.75,.0,ed-abs(r.x)+(a3.g-.5)*.5);c=mix(c,c*vec3(1.12,1.02,.84)*.95,ew*.6);
 // разметка
 float fx=fwidth(r.x)*.75+.004,fy=fwidth(r.y)*.75+.01,p=0.;
 #define BAND(x,w) (1.-smoothstep(w-fx,w+fx,abs(x)))
 p=BAND(abs(r.x)-(ed-.45),.075);float dy=mod(r.y,mu>.5?18.:12.),dl=mu>.5?6.:4.;float ds=smoothstep(-fy,fy,dy)*(1.-smoothstep(dl-fy,dl+fy,dy));
 if(mu<.5)p=max(p,BAND(r.x,.065)*ds);else p=max(p,BAND(abs(r.x)-4.3,.07)*ds);
 float wr=smoothstep(.20,.52,a3.r*.55+a4.g*.55+(1.-wt)*.12-ck*.35-a1.a*.10);vec3 pcol=zn>.5&&zn<1.5&&abs(r.x)<1.?vec3(.62,.40,.07):vec3(.66,.655,.62);p*=wr*.93;c=mix(c,pcol*(.8+.3*a2.r),p);
 // вода и снег
 float rut=wt*.55+oil*-.1+(a1.g-.5)*1.1+(a2.a-.5)*.8+ew*.35;float pud=smoothstep(1.02,1.30,wet*1.18+rut*.62)*step(.01,wet);float damp=clamp(wet*1.7+(a2.g-.5)*.5*step(.01,wet),0.,1.);
 c*=mix(1.,.50,damp);float snw=gMisc.x*smoothstep(.1,.6,gMisc.x+a2.r-.35-wt*.85+ew*.5);c=mix(c,vec3(.72,.76,.82),snw*.9);diffuseColor.rgb=c;`)
 .replace('#include <roughnessmap_fragment>','float roughnessFactor=mix(.80+.16*a3.b,.55,p)-.10*wt;roughnessFactor=mix(roughnessFactor,.30,tar*.6);roughnessFactor=mix(roughnessFactor,.34,damp*.85);roughnessFactor=mix(roughnessFactor,.045,pud);')
 .replace('#include <normal_fragment_maps>',`vec3 nn=texture2D(normalMap,r*.36).xyz*2.-1.;vec3 nc=texture2D(tCrN,r*.165).xyz*2.-1.;nn.xy=nn.xy*.85+nc.xy*cm*1.1;nn.xy*=1.-p*.5;nn.xy*=mix(1.,.05,pud);nn.xy*=1.-damp*.35;
 vec3 gN=normalize(inverseTransformDirection(normal,viewMatrix)),tB=normalize(cross(vec3(1.,0.,0.),gN)),tT=cross(gN,tB);normal=normalize((viewMatrix*vec4(gN+tT*nn.x-tB*nn.y,0.)).xyz);`)
 .replace('#include <opaque_fragment>',`
 if(reflOn>.5&&damp>.02){vec2 q=vRf.xy/vRf.w*.5+.5;vec3 wn=(vec4(normal,0.)*viewMatrix).xyz;q+=wn.xz*vec2(.35,.22)*(1.-pud*.5);float fr=pow(1.-max(dot(normalize(vViewPosition),normal),0.),4.);
  float lod=mix(4.2,.6,pud)+(1.-fr)*.6;vec3 rf=vec3(0.);for(int i=-2;i<=2;i++)rf+=textureLod(reflT,clamp(q+vec2(0.,float(i)*.016*(1.4-pud)),.002,.998),lod).rgb;rf*=.2;
  float k=(.025+.95*fr)*mix(.62,1.,pud)*damp;outgoingLight=reflectedLight.directDiffuse+reflectedLight.indirectDiffuse+reflectedLight.directSpecular+mix(reflectedLight.indirectSpecular*.35,rf,k);}
 #include <opaque_fragment>`)
}
export function roadStrip(q){let P=[],U=[],X=[],I=[],n=11
 for(let j=0;j<=100;j++){let a=q+j*2,e=edge(a);for(let i=0;i<n;i++){let u=(i/(n-1)*2-1)*(e+.12),p=point(a,u,abs(u)>e?-.05:0);P.push(p.x,p.y,p.z);U.push(u,a%6000||(j?6000:0));X.push(e,multi(a),zone(q));if(i&&j)grid(I,P.length/3-1,n)}}
 let o=mesh(P,null,U,null,I,roadMat);o.geometry.setAttribute('aux',new T.Float32BufferAttribute(X,3));o.userData.road=true;return o}
// ---- дальние горы
export const hooks={}
let mounts=[]
// настоящий рельеф: Бернские Альпы и Гейрангер
const dem=async n=>{let b=await createImageBitmap(await(await fetch('assets/dem_'+n+'.png')).blob(),{colorSpaceConversion:'none',premultiplyAlpha:'none'}),c=new OffscreenCanvas(b.width,b.height),g=c.getContext('2d',{willReadFrequently:true});g.drawImage(b,0,0);let d=g.getImageData(0,0,b.width,b.height).data,w=b.width,h=b.height,f=new Float32Array(w*h);for(let i=0;i<w*h;i++)f[i]=(d[i*4]*256+d[i*4+1])/10-100
 let at=(x,y)=>{x=abs(x)%(2*w-2);y=abs(y)%(2*h-2);if(x>w-1)x=2*w-2-x;if(y>h-1)y=2*h-2-y;let i=min(w-2,floor(x)),j=min(h-2,floor(y)),a=x-i,b=y-j,k=j*w+i;return (f[k]*(1-a)+f[k+1]*a)*(1-b)+(f[k+w]*(1-a)+f[k+w+1]*a)*b};return {at,w,h}}
const [ALP,FJO]=await Promise.all([dem('alps'),dem('fjord')])
const ridge=(x,y,n=6)=>{let f=0,a=.5,w=1;for(let i=0;i<n;i++){let r=1-abs(noise(x,y)*2-1);r=r*r*w;f+=r*a;w=clamp(r*1.7);x=x*2.07+31.7;y=y*2.03+11.3;a*=.52}return f}
export function height(X,Q){
 let u=X-road(clamp(Q,0,30000)),a=abs(u),alp=1-smooth((Q-6200)/1800),fj=smooth((Q-5600)/900)*(1-smooth((Q-11300)/1200)),low=smooth((Q-11300)/1200),coast=u>0
 let wx=X+110*noise(X/300,Q/300),wq=Q+110*noise(X/310+50,Q/290),ra=clamp((ALP.at(180+X/9.5,260+Q/9.5)-700)/3300),rf=clamp((FJO.at(300+X/10.5,200+Q/10.5)-60)/1650),hill=fbm(X/420,Q/420,4)
 let h=alp*(1250*ra*smooth((a-260)/1500)+150*hill*smooth((a-120)/300)+(u<0?40:0)*smooth((a-110)/160))
 h+=fj*(coast?(780*rf+60*hill)*smooth((a-600)/900)-46*(1-smooth((a-560)/520)):(860*rf+60)*smooth((a-120)/620)+70*hill*smooth((a-100)/250))
 h+=low*(38*hill*smooth((a-260)/900)+60*smooth((a-1100)/1900)*hill)*(Q>23600?.25:1)
 {let g=alp*smooth((a-420)/900)*110+fj*smooth((a-(coast?800:240))/700)*90;if(g>1)h+=g*(ridge(X/330+7,Q/330,4)-.38)}
 return h-10
}
function*mountain(start){
 let nx=280,ny=184,P=[],Sx=[],I=[],d=24
 for(let j=0;j<=ny;j++){let Q=start+j*d,c=road(clamp(Q,0,30000));for(let i=0;i<=nx;i++){let f=i/nx*2-1,X=c+Math.sign(f)*(abs(f)**1.35)*4200,y=height(X,Q);P.push(X,y,-Q)
  Sx.push(Q<12500?smooth((430+90*noise(X/170,Q/170)-y)/90)*smooth((noise(X/210+9,Q/210)-.06)/.12):smooth((noise(X/300,Q/300)-.5)/.06),0,Q>12500&&noise(floor(X/210)+.5,floor(Q/260)+.5)>.58?.8:0,0)
  if(i&&j)grid(I,P.length/3-1,nx+1)}if(j%4==3)yield}
 let o=mesh(P,null,null,Sx,I,groundMat);S.add(o);mounts.push({start,o});if(hooks.forest)yield*hooks.forest(start,o)
}
let gen=null
export function streamMountains(s,all){let u=4400*floor(s/4400)
 for(let m of mounts.slice())if(m.start<u-4400||m.start>u+8800){S.remove(m.o);m.o.geometry.dispose();for(let c of m.o.children){c.geometry.dispose();c.dispose()}mounts.splice(mounts.indexOf(m),1)}
 if(gen){let e=performance.now();while(!gen.next().done)if(!all&&performance.now()-e>1.2)return;gen=null}
 for(let a of [u,u+4400,u-4400,u+8800])if(!mounts.some(m=>m.start==a)){gen=mountain(a);if(!all)return;for(let _ of gen);gen=null}
}
// снежный массив в конце долины держится в 4–6 км впереди
export const massif=(()=>{let P=[],Sx=[],I=[],nx=420,ny=104
 for(let j=0;j<=ny;j++)for(let i=0;i<=nx;i++){let a=(i/nx-.5)*2.5,rr=2900+j*46,x=sin(a)*rr,z=-cos(a)*rr,k=smooth(j/16),h=k*(ALP.at(880-x/8.1,40-z/8.1)-1150)*.60;h+=smooth((h-60)/420)*(ridge(x/760+3,z/760,5)-.4)*300
  P.push(x,h-40,z);Sx.push(smooth((430-h)/120),0,0,0);if(i&&j)grid(I,P.length/3-1,nx+1)}
 let o=mesh(P,null,null,Sx,I,groundMat);o.frustumCulled=false;o.receiveShadow=false;S.add(o);return o})()
// ---- вода
export const water=new T.MeshStandardMaterial({color:0x0c1c22,roughness:.07,metalness:0})
water.onBeforeCompile=f=>{f.uniforms.tNoise={value:noiseTex};f.vertexShader='varying vec3 vW;\n'+f.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nvW=(modelMatrix*vec4(position,1.)).xyz;')
 f.fragmentShader='varying vec3 vW;uniform sampler2D tNoise;\n#define HT(q) (texture2D(tNoise,(q)*.012+gMisc.y*vec2(.004,.0025)).r*2.2+texture2D(tNoise,(q)*vec2(.045,.06)-gMisc.y*vec2(.006,.011)).g*.62+texture2D(tNoise,(q)*vec2(.21,.17)+gMisc.y*vec2(.02,-.012)).b*.14)\n'+f.fragmentShader.replace('#include <map_fragment>','diffuseColor.rgb=mix(diffuseColor.rgb,vec3(.03,.075,.075),smoothstep(.45,.8,texture2D(tNoise,vW.xz*.0017+gMisc.y*.0006).g)*.7);')
 .replace('#include <normal_fragment_maps>',`float dd=length(vViewPosition);vec2 p=vW.xz;float h0=HT(p),h1=HT(p+vec2(.6,0.)),h2=HT(p+vec2(0.,.6)),k=.55/(1.+dd*.0018)*(1.+gMisc.z);normal=normalize((viewMatrix*vec4(normalize(vec3((h0-h1)*k,1.,(h0-h2)*k)),0.)).xyz);`)
 .replace('#include <roughnessmap_fragment>','float roughnessFactor=roughness+.10*smoothstep(60.,900.,length(vViewPosition));')}
