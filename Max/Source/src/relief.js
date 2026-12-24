// Mountains, hills and open water of the three districts. The relief comes from open elevation data and
// stands still in the world, so it moves past the truck with true parallax. Everything here is drawn
// first, into its own scene with its own depth range, and always lies behind the terrain of the road.
import * as T from 'three'
import {air,fogCode} from './chunks.js'
import {pic} from './flora.js'
import {shared} from './road.js'
import {sm,wrap} from './path.js'
const fs=require('fs'),{abs,round}=Math
const NOISE=`float hsh(vec2 p){p=fract(p*vec2(.1031,.1137));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x*7.13);}
 float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hsh(i),hsh(i+vec2(1,0)),f.x),mix(hsh(i+vec2(0,1)),hsh(i+vec2(1,1)),f.x),f.y);}
 float fbm(vec2 p){return vn(p)*.5+vn(p*2.13+7.)*.27+vn(p*4.7+3.)*.15+vn(p*9.6)*.08;}`
// Where every district is on stage. The far chain sinks or rises over a kilometre and a half of driving.
const STAGE={alps:s=>s>15000?sm(28800,30300,s):sm(-1200,300,s)*sm(6200,4900,s),fjord:s=>sm(5500,6900,s)*sm(12150,10950,s),hills:s=>s<1500?sm(600,-900,s):sm(11200,12600,s)*sm(30600,29100,s)}
const LINE={alps:[985,1310,0],fjord:[640,1075,0],hills:[9e3,9e4,1]}
export function relief(back,u){
 const meta=JSON.parse(fs.readFileSync('assets/claude/relief.json','utf8')),b=fs.readFileSync('assets/claude/relief.bin'),buf=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)
 const load=(f,srgb=false)=>{const t=new T.TextureLoader().load('assets/claude/'+f);t.colorSpace=T.NoColorSpace;t.flipY=false;t.anisotropy=8;t.generateMipmaps=true;t.minFilter=T.LinearMipmapLinearFilter;return t}
 const common={...u,airData:{value:air},fogColor:{value:new T.Color()},fogDensity:{value:0},road:{value:new T.Vector2()},pick:{value:new T.Vector4()},snow:shared.snow,wetK:shared.wet,cliffT:{value:pic('cliff')},cliffN:{value:pic('cliff_n',false)},cragT:{value:pic('crag')}}
 const vertexShader=`varying vec3 wP,ray;uniform float far;uniform vec2 road;void main(){vec3 p=position;wP=p;p.y=p.y*far-(1.-far)*90.;vec4 w=modelMatrix*vec4(p,1.);
  // Under the terrain of the loaded road sections the relief steps down, otherwise the two surfaces cut through each other.
  float a=w.z+road.x;w.y-=road.y*smoothstep(735.,640.,abs(w.x))*smoothstep(-1590.,-1450.,a)*smoothstep(590.,470.,a);ray=w.xyz-cameraPosition;gl_Position=projectionMatrix*viewMatrix*w;}`
 const fragmentShader=`varying vec3 wP,ray;uniform sampler2D nrm,shd,cliffT,cliffN,cragT;uniform vec3 sun,sunColor,skyUp,fogColor,line;uniform vec4 airData[5],pick;uniform float far,mid,span,fogDensity,snow,wetK,flash,clockT;
 ${NOISE}
 ${fogCode}
 // Conifers on a slope as the valley sees them: every row stands in front of the one above it.
 vec4 grove(vec2 q,float side){
  float R=4.3,row=floor(q.y/R);
  for(int i=3;i>=0;i--){float k=row-float(i),yb=k*R,cx=q.x/5.1+hsh(vec2(k,3.))*7.,id=floor(cx),h1=hsh(vec2(id,k)),h2=hsh(vec2(id+31.,k)),H=15.5*(.58+.62*h1),t=(q.y-yb)/H,x=(fract(cx)-.5-(h2-.5)*.30)*5.1;
   if(t<1.&&abs(x)<2.75*(1.-t)*(.85+.3*vn(vec2(q.y*1.7,id))))return vec4((.36+.80*t)*(1.+side*sign(x)*.26*smoothstep(0.,1.4,abs(x)))*(.74+.52*h2),h1,1.,t);}
  return vec4(.30,.5,0.,0.);}
 void main(){
 float d=length(ray);vec2 p=wP.xz,uv=vec2(wP.x+span,-wP.z-mid+span)/(2.*span);vec4 T0=texture2D(nrm,uv);
 vec3 n0;n0.xz=T0.rg*2.-1.;n0.y=sqrt(max(.02,1.-dot(n0.xz,n0.xz)));n0.xz*=mix(.25,1.,far);n0=normalize(n0);float ao=T0.b,y=wP.y,slope=1.-n0.y,px=d*.00085;
 float shade=mix(1.,dot(texture2D(shd,uv).rgb,pick.xyz),pick.w);
 float a=fbm(p*.0019),b=fbm(p*.0087+4.),c=fbm(p*.043),e=vn(p*.19);
 vec3 w3=pow(abs(n0),vec3(3.));w3/=w3.x+w3.y+w3.z;
 #define TRI(t,s) (texture2D(t,wP.zy*(s)).rgb*w3.x+texture2D(t,wP.xz*(s)).rgb*w3.y+texture2D(t,wP.xy*(s)).rgb*w3.z)
 vec3 r1=TRI(cliffT,.0135),r2=TRI(cragT,.0033);float rl=dot(r1,vec3(.40))+dot(r2,vec3(.40));
 vec3 g1=TRI(cliffN,.0135)*2.-1.,g2=TRI(cliffN,.0041)*2.-1.;
 float leafy=line.z,tl=line.x+(a-.5)*330.+(b-.5)*170.+(c-.5)*70.;
 // Forest climbs until it gets too steep or too high; pastures stay on the gentle ground.
 float open_=a*.60+b*.40+(c-.5)*.16+min(slope,.3)*1.35+T0.b*.0;
 float wood=smoothstep(tl+55.,tl-75.,y)*(1.-smoothstep(.385,.475,slope+(c-.5)*.14+(rl-.25)*.22))*smoothstep(mix(.505,.545,leafy),mix(.525,.56,leafy),open_);
 vec3 meadow=mix(vec3(.066,.094,.030),vec3(.112,.122,.046),smoothstep(.25,.75,b))*(.82+.36*c),alp=mix(vec3(.082,.086,.044),vec3(.128,.112,.068),b)*(.8+.4*c);
 // Mown strips and fields on the valley floor.
 {vec2 f=floor(p*vec2(.0052,.0036)+vec2(a,b)*1.6);float h=hsh(f);meadow*=mix(.80,1.22,h*smoothstep(.10,.03,slope));meadow=mix(meadow,vec3(.170,.135,.062),step(.80,hsh(f+9.))*smoothstep(.05,.02,slope)*mix(.12,.65,leafy));}
 float rocky=smoothstep(.375,.470,slope+(rl-.25)*.36+(c-.5)*.10+smoothstep(tl-60.,tl+700.,y)*.10);
 vec3 rock=mix(vec3(.105,.106,.110),vec3(.235,.225,.208),smoothstep(.12,.46,rl+(a-.5)*.25))*(.70+.62*e*.5+.40*c);
 rock=mix(rock,rock*vec3(.62,.64,.68),smoothstep(.45,.75,vn(vec2((p.x+p.y)*.021,y*.0035)))*.75);
 vec3 col=mix(meadow,alp,smoothstep(tl-260.,tl+90.,y));col=mix(col,rock,rocky);
 vec3 n=normalize(n0+((g1*.62+g2*.50)*rocky+(vec3(e,0.,c)-.5)*.16)*vec3(1.,.55,1.)*min(1.,2600./d+.45));
 float direct=1.;
 if(wood>.01){
  // Tree rows where single crowns are still readable, tone and grain farther away.
  float near_=smoothstep(3.4,1.5,px),steep=smoothstep(.030,.085,slope),bi=step(abs(n0.z)*(.8+.4*e),abs(n0.x));vec4 g=vec4(.62,b,1.,.5);
  if(near_>.01&&steep>.01){vec2 q=vec2(bi>.5?p.y:p.x,y);g=mix(g,grove(q,bi>.5?sign(sun.z):sign(sun.x)),near_*steep);}
  vec2 tp=mat2(.79,.61,-.61,.79)*(p+vec2(vn(p*.031),vn(p.yx*.033+5.))*24.)*mix(.155,.115,leafy),ti=floor(tp),tf=fract(tp)-.5,to=(vec2(hsh(ti),hsh(ti+31.))-.5)*.7;float cr=length(tf-to),flat_=1.-steep*mix(1.,.35,leafy);
  float crown=mix(1.,(1.18-.95*smoothstep(.12,.62,cr))*(1.+.55*dot(tf-to,normalize(sun.xz+1e-3)))*(.72+.55*hsh(ti+9.)),smoothstep(5.2,2.2,px)*flat_);
  vec3 fir=mix(vec3(.0135,.0245,.0125),vec3(.0245,.0400,.0170),g.y),oak=mix(vec3(.030,.050,.017),vec3(.055,.074,.026),hsh(ti+5.)*.6+b*.4);float dec=clamp(leafy*.72+smoothstep(.55,.72,b+(c-.5)*.3)*.55-smoothstep(200.,620.,y)*.6,0.,.85);
  vec3 tree=mix(fir,oak,dec)*mix(1.,g.x*1.62,near_*steep*(1.-dec*.7))*crown*(.86+.30*c+.22*(e-.5)*smoothstep(6.,2.,px));
  col=mix(col,tree,wood);n=mix(n,normalize(n0+vec3(0.,.55,0.)),wood*.75);
 }
 float sl=line.y+(a-.5)*360.+(b-.5)*220.+(c-.5)*90.,sn=smoothstep(sl-45.,sl+130.,y+n0.y*90.-60.)*smoothstep(.66,.44,slope+(rl-.25)*.75+(e-.5)*.10-(y-sl)*.00012);
 sn=max(sn*(1.-wood),snow*smoothstep(.60,.34,slope+(rl-.25)*.5)*(1.-.62*wood));
 col=mix(col,vec3(.76,.80,.86)*(.90+.14*c),sn);col*=1.-.26*wetK*(1.-sn);
 float cl=airData[1].w*cloudMask((cameraPosition+ray).xz);
 float nl=max(dot(n,sun),0.)*shade*(1.-.82*cl);nl=mix(nl,max(dot(normalize(n0+vec3(0.,.8,0.)),sun),0.)*shade*(1.-.82*cl),wood*.45);
 vec3 lit=col*(sunColor*nl*.3183+skyUp*(.62+.38*n.y)*ao+sunColor*.012*ao)+col*flash;
 vec4 L=airLight(ray,cameraPosition,fogColor,fogDensity);gl_FragColor=vec4(min(max(lit*L.a+L.rgb,vec3(0.)),vec3(60.)),1.);}`
 const sets={}
 for(const [k,m] of Object.entries(meta)){
  const g0=new T.Group();back.add(g0);const mat=new T.ShaderMaterial({vertexShader,fragmentShader,side:T.DoubleSide,uniforms:{...common,far:{value:1},mid:{value:m.mid},span:{value:m.half},line:{value:new T.Vector3(...LINE[k])},nrm:{value:load(`relief_${k}_n.jpg`)},shd:{value:load(`relief_${k}_s.jpg`)}}})
  for(const t of m.tiles){const g=new T.BufferGeometry();g.setAttribute('position',new T.BufferAttribute(new Float32Array(buf,t.pos,t.n*3),3));g.setIndex(new T.BufferAttribute(new Uint32Array(buf,t.idx,t.count),1));g.computeBoundingSphere();const o=new T.Mesh(g,mat);o.receiveShadow=o.castShadow=false;o.matrixAutoUpdate=false;g0.add(o)}
  g0.visible=false;sets[k]={group:g0,mat,mid:m.mid}
 }
 // --- water --------------------------------------------------------------------------------
 const W={mir:{value:null},mirVP:{value:new T.Matrix4()},mirOn:{value:0},waterN:{value:pic('water_n',false)},rain:shared.rainAmt}
 const water=new T.ShaderMaterial({uniforms:{...common,...W},vertexShader:'varying vec3 wP,ray;void main(){vec4 w=modelMatrix*vec4(position,1.);wP=w.xyz;ray=w.xyz-cameraPosition;gl_Position=projectionMatrix*viewMatrix*w;}',
 fragmentShader:`varying vec3 wP,ray;uniform sampler2D mir,waterN;uniform mat4 mirVP;uniform vec3 sun,sunColor,skyUp,fogColor,horizon;uniform vec4 airData[5];uniform float mirOn,fogDensity,clockT,wetK,rain,flash,disc;
 ${NOISE}
 ${fogCode}
 void main(){float d=length(ray),t=clockT;vec2 p=wP.xz,g=vec2(0.);vec3 V=-ray/d;
 #define WV(q) (texture2D(waterN,q).rg*2.-1.)
 g+=WV(p/83.+vec2(.008,.006)*t)*.30*(1.-smoothstep(900.,4200.,d)*.7);
 g+=WV(mat2(.83,.56,-.56,.83)*p/31.+vec2(-.013,.017)*t)*.42*(1.-smoothstep(300.,1900.,d)*.85);
 g+=WV(mat2(.31,-.95,.95,.31)*p/12.7+vec2(.030,-.024)*t)*.42*(1.-smoothstep(90.,620.,d));
 g+=WV(p.yx/4.6+vec2(.06,.047)*t)*.30*(1.-smoothstep(20.,150.,d));
 // Breeze moves over the surface in long patches; between them the water lies calm.
 float gust=smoothstep(.36,.66,fbm(p*.0035+vec2(.010,.006)*t)+.12*vn(p*.021)),k=(.045+.120*gust)*(1.+wetK*.55+rain*.7);
 vec3 N=normalize(vec3(-g.x*k,1.,-g.y*k));float nv=clamp(dot(N,V),.0,1.),F=.02+.98*pow(1.-nv,5.);
 vec3 up=mix(horizon,skyUp*1.05,smoothstep(.02,.55,reflect(-V,N).y)),R=up;
 if(mirOn>.5){vec4 c=mirVP*vec4(wP,1.);vec2 u0=c.xy/c.w*.5+.5,st=vec2(N.x*.75,N.z*.75+abs(N.x)*.12);float far_=smoothstep(200.,5000.,d);u0+=st*mix(.55,.10,far_);
  float lod=1.1+2.1*gust+rain*1.4;R=vec3(0.);for(int i=0;i<3;i++){vec2 q=u0+vec2(0.,(float(i)-1.)*(.006+.022*gust)*(1.-.6*far_));R+=textureLod(mir,clamp(q,.004,.996),lod).rgb*(i==1?.5:.25);}}
 vec3 deep=vec3(.0050,.0150,.0165)*(skyUp*1.8+sunColor*.10*max(sun.y,0.))+vec3(.0008,.0020,.0022)*skyUp;
 vec3 col=mix(deep,R,F);
 {vec3 H=normalize(V+sun);float nh=max(dot(N,H),0.),al=mix(.012,.050,gust)+.05*smoothstep(400.,5000.,d),D=al/(3.1416*pow(nh*nh*(al-1.)+1.,2.));col+=sunColor*disc*min(D*.25*(.02+.98*pow(1.-max(dot(V,H),0.),5.)),14.)*max(sun.y,0.)*step(0.,sun.y);}
 col+=flash*vec3(.02,.03,.05);
 vec4 L=airLight(ray,cameraPosition,fogColor,fogDensity);gl_FragColor=vec4(min(max(col*L.a+L.rgb,vec3(0.)),vec3(60.)),1.);}`})
 const ocean=new T.Mesh(new T.PlaneGeometry(60000,60000),water);ocean.rotation.x=-Math.PI/2;ocean.visible=false;ocean.renderOrder=3;ocean.frustumCulled=false;back.add(ocean)
 return {sets,water,ocean,W,common,
 // The mirrored camera looks at the relief and the sky only; the shore hides the rest.
 level:s=>{const w=wrap(s);return w>5000&&w<12800?-10:w>23000||w<900?-3:null},
 update(s,fog,density,sky){
  common.fogColor.value.copy(fog);common.fogDensity.value=density;common.pick.value.set(...sky.pick);
  for(const [k,o] of Object.entries(sets)){const f=STAGE[k](s);o.group.visible=f>.002;o.mat.uniforms.far.value=f;const z=30000*round((o.mid-s)/30000);if(o.group.position.z!==z){o.group.position.z=z;o.group.updateMatrixWorld(true)}}
  const y=this.level(s);ocean.visible=y!==null;if(y!==null)ocean.position.set(y===-3?30036:0,y,-s)
 }}
}
