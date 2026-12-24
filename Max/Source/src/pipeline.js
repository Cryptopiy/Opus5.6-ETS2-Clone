// Frame pipeline: HDR scene -> velocity and depth -> ambient occlusion and light shafts ->
// temporal antialiasing with upscaling -> lens rain -> motion blur -> bloom -> exposure -> film curve.
import * as T from 'three'
import {air,setClock,fogCode} from './chunks.js'
const M=T.Matrix4,V=T.Vector3
const vert='varying vec2 st;void main(){st=uv;gl_Position=vec4(position.xy,0.,1.);}'
const halton=(i,b)=>{let f=1,r=0;while(i){f/=b;r+=f*(i%b);i=Math.floor(i/b)}return r}
export function createPipeline(renderer,W,H,quality){
 const RW=Math.round(W*quality.scale),RH=Math.round(H*quality.scale)
 const half=T.HalfFloatType,rt=(w,h,o={})=>new T.WebGLRenderTarget(w,h,{type:half,depthBuffer:false,generateMipmaps:false,...o})
 const depth=new T.DepthTexture(RW,RH,T.UnsignedIntType)
 const scene=rt(RW,RH,{depthBuffer:true,depthTexture:depth,samples:quality.msaa})
 const backDepth=new T.DepthTexture(RW,RH,T.UnsignedIntType),backdrop=rt(RW,RH,{depthBuffer:true,depthTexture:backDepth})
 // Full precision: half floats step by a millimetre at arm's length, and occlusion turned those steps into stripes on the trim.
 const vel=rt(RW,RH,{type:T.FloatType,minFilter:T.NearestFilter,magFilter:T.NearestFilter})
 const HW=RW>>1,HH=RH>>1,ao=rt(HW,HH),vol=rt(HW,HH),soft=rt(HW,HH),lit=rt(RW,RH)
 const hist=[rt(W,H),rt(W,H)],sharp=rt(W,H),blur=rt(W,H),veil=rt(W,H)
 const mips=[];for(let w=W>>1,h=H>>1,i=0;i<6;i++,w>>=1,h>>=1)mips.push(rt(w,h))
 const ups=mips.slice(0,-1).map(m=>rt(m.width,m.height))
 const meter=[rt(1,1),rt(1,1)],shot=new T.WebGLRenderTarget(W,H,{depthBuffer:false})
 const geo=new T.BufferGeometry()
 geo.setAttribute('position',new T.Float32BufferAttribute([-1,-1,0,3,-1,0,-1,3,0],3));geo.setAttribute('uv',new T.Float32BufferAttribute([0,0,2,0,0,2],2))
 const cam=new T.OrthographicCamera(-1,1,1,-1,0,1),stage=new T.Scene(),tri=new T.Mesh(geo);tri.frustumCulled=false;stage.add(tri)
 const make=(fs,u={},o={})=>new T.ShaderMaterial({uniforms:u,vertexShader:vert,fragmentShader:'varying vec2 st;\n'+fs,depthTest:false,depthWrite:false,blending:T.NoBlending,...o})
 function run(m,target){tri.material=m;renderer.setRenderTarget(target);const c=renderer.autoClear;renderer.autoClear=false;renderer.render(stage,cam);renderer.autoClear=c}
 const val=v=>({value:v}),tex=t=>({value:t.texture??t})
 const frameU=val(0),px=val(new T.Vector2(1/RW,1/RH)),tan=val(new T.Vector2())
 const body={inv:val([new M(),new M(),new M()]),prev:val([new M(),new M(),new M()]),lo:val([new V(),new V(),new V()]),hi:val([new V(),new V(),new V()])}
 const invVP=val(new M()),prevVP=val(new M()),clip=val(new T.Vector2(.1,8000))
 const mVel=make(`uniform sampler2D depthT;uniform mat4 invVP,prevVP,inv[3],prev[3];uniform vec3 lo[3],hi[3];uniform vec2 clip;
 void main(){
 float d=texture2D(depthT,st).r;vec4 w=invVP*vec4(st*2.-1.,d*2.-1.,1.);vec4 q=vec4(w.xyz/w.w,1.);float kind=0.;
 for(int i=0;i<3;i++){vec3 l=(inv[i]*q).xyz;if(all(greaterThan(l,lo[i]))&&all(lessThan(l,hi[i]))){q=prev[i]*vec4(l,1.);kind=i==0&&abs(l.x)<1.30&&l.z<1.4&&l.y>1.2?(abs(l.x+.58)<.30&&abs(l.y-2.31)<.12&&l.z<-.86||abs(l.x+.02)<.24&&abs(l.y-2.25)<.16&&l.z<-.70?3.:2.):1.;break;}}
 vec4 c=prevVP*q;float z=clip.x*clip.y/(clip.y-d*(clip.y-clip.x));
 gl_FragColor=vec4(clamp(st-(c.xy/c.w*.5+.5),-1.,1.),min(z,60000.),kind);}`,
 {depthT:val(depth),invVP,prevVP,inv:body.inv,prev:body.prev,lo:body.lo,hi:body.hi,clip})
 const noise=`uniform float frame;float ign(vec2 p){p+=5.588238*mod(frame,64.);return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));}`
 const mAO=make(`uniform sampler2D vel;uniform vec2 tanH,px;${noise}
 // Every read lands on a texel centre: on the border between two texels rounding picks either one and draws stripes.
 vec3 at(vec2 u){u=(floor(u/px)+.5)*px;float z=texture2D(vel,u).z;return vec3((u*2.-1.)*tanH*z,-z);}
 float arc(float h,float n){return .25*(-cos(2.*h-n)+cos(n)+2.*h*sin(n));}
 void main(){
 vec2 s0=(floor(gl_FragCoord.xy)*2.+.5)*px;vec3 P=at(s0);float z=-P.z;if(z>420.){gl_FragColor=vec4(1.);return;}
 vec3 l=P-at(s0-vec2(px.x,0.)),r=at(s0+vec2(px.x,0.))-P,b=P-at(s0-vec2(0.,px.y)),t=at(s0+vec2(0.,px.y))-P;
 vec3 N=normalize(cross(abs(l.z)<abs(r.z)?l:r,abs(b.z)<abs(t.z)?b:t)),E=normalize(-P);
 float R=clamp(z*.24,.17,2.6),span=min(R/(2.*tanH.y*z),.16),vis=0.;
 float n0=ign(gl_FragCoord.xy),n1=ign(gl_FragCoord.yx+37.);
 for(int i=0;i<2;i++){
 float phi=(float(i)+n0)*1.5707963;vec2 om=vec2(cos(phi),sin(phi));vec2 step2=om*vec2(tanH.y/tanH.x,1.)*span;
 vec3 D=vec3(om,0.),oD=D-dot(D,E)*E,ax=cross(D,E);vec3 pN=N-ax*dot(N,ax)/max(dot(ax,ax),1e-4);float ln=length(pN);
 float n=sign(dot(oD,pN))*acos(clamp(dot(pN,E)/max(ln,1e-4),0.,1.));
 float h0=-1.,h1=-1.;
 for(int j=0;j<4;j++){
 float f=(float(j)+n1)/4.;f=f*f+.012;
 vec3 a=at(s0-step2*f)-P,c=at(s0+step2*f)-P;float la=length(a),lc=length(c);
 h0=max(h0,mix(-1.,dot(a/la,E),clamp(1.7-la/R*1.7,0.,1.)));h1=max(h1,mix(-1.,dot(c/lc,E),clamp(1.7-lc/R*1.7,0.,1.)));}
 float u0=n+max(-acos(h0)-n,-1.5707963),u1=n+min(acos(h1)-n,1.5707963);
 vis+=ln*(arc(u0,n)+arc(u1,n));}
 gl_FragColor=vec4(clamp(vis*.5,0.,1.));}`,{vel:tex(vel),tanH:tan,px,frame:frameU})
 // Light shafts: march the view ray through the two outer sun cascades.
 const shaft={map1:val(null),map2:val(null),matA:val(new M()),matB:val(new M()),beam:val(new V()),phase:val(new T.Vector2(.72,.002)),viewRot:val(new M()),eye:val(new V()),low:val(new T.Vector3())}
 const mVol=make(`uniform sampler2D vel,map1,map2;uniform mat4 matA,matB,viewRot;uniform vec2 tanH,phase;uniform vec3 beam,eye,low;uniform vec4 airData[5];${noise}
 #include <packing>
 float open(vec3 p){
 vec3 c=(matA*vec4(p,1.)).xyz;if(max(abs(c.x-.5),abs(c.y-.5))<.49)return step(c.z-.0009,unpackRGBAToDepth(texture2D(map1,c.xy)));
 c=(matB*vec4(p,1.)).xyz;if(max(abs(c.x-.5),abs(c.y-.5))<.49)return step(c.z-.0014,unpackRGBAToDepth(texture2D(map2,c.xy)));
 return 1.;}
 void main(){
 vec3 ray=(viewRot*vec4((st*2.-1.)*tanH,-1.,0.)).xyz;float z=texelFetch(vel,ivec2(gl_FragCoord.xy)*2,0).z,len=length(ray);vec3 dir=ray/len;
 float far=min(z*len,460.),sum=0.,n=ign(gl_FragCoord.xy),mu=dot(dir,airData[0].xyz),g=phase.x;
 float hg=(1.-g*g)/pow(1.+g*g-2.*g*mu,1.5)*.0796+.045;
 for(int i=0;i<18;i++){
 float a=(float(i)+n)/18.,t=far*a*a,dt=far*2.*a/18.;vec3 p=dir*t;
 float dens=phase.y+low.z*exp(-clamp((eye.y+p.y-low.x)*low.y,-3.,30.));
 sum+=open(p)*dens*exp(-dens*t)*dt;}
 gl_FragColor=vec4(beam*sum*hg,1.);}`,{vel:tex(vel),tanH:tan,frame:frameU,airData:val(air),...shaft})
 // Occlusion and shafts are drawn with few rays and a noise pattern; three by three neighbours of the same surface even it out.
 const mSoft=make(`uniform sampler2D vel,ao,vol;
 void main(){
 ivec2 p=ivec2(gl_FragCoord.xy),m=textureSize(ao,0)-1;float z=texelFetch(vel,p*2,0).z,t=0.;vec4 s=vec4(0.);
 for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){ivec2 q=clamp(p+ivec2(x,y),ivec2(0),m);float w=1./(.010+abs(texelFetch(vel,q*2,0).z-z)/max(z,.1));s+=vec4(texelFetch(vol,q,0).rgb,texelFetch(ao,q,0).r)*w;t+=w;}
 gl_FragColor=s/t;}`,{vel:tex(vel),ao:tex(ao),vol:tex(vol)})
 const mLit=make(`uniform sampler2D scene,vel,soft;uniform vec2 hpx;uniform float strength;
 void main(){
 vec3 c=max(texture2D(scene,st).rgb,vec3(0.));float z=texture2D(vel,st).z,sum=0.,tot=0.;vec3 v=vec3(0.);
 vec2 f=st/hpx-.5,b=(floor(f)+.5)*hpx;f=fract(f);
 for(int i=0;i<4;i++){vec2 o=vec2(i&1,i>>1);vec2 u=b+o*hpx;float w=((o.x>.5?f.x:1.-f.x)*(o.y>.5?f.y:1.-f.y)+.02)/(.0006+abs(texture2D(vel,u-.25*hpx).z-z)/max(z,.1));
 vec4 q=texture2D(soft,u);sum+=q.a*w;v+=q.rgb*w;tot+=w;}
 float a=mix(1.,sum/tot,strength*exp(-z*.0065)),lum=dot(c,vec3(.3,.6,.1));
 a=mix(a,1.,smoothstep(.75,3.2,lum)*.8);
 vec3 tint=clamp(c/max(lum,.01),0.,1.6);
 c*=a*(1.+.24*(1.-a)*tint);
 gl_FragColor=vec4(c+v/tot,1.);}`,{scene:tex(scene),vel:tex(vel),soft:tex(soft),hpx:val(new T.Vector2(1/HW,1/HH)),strength:val(.92)})
 const jitter=val(new T.Vector2()),reset=val(1)
 const hold=val(0),swap=val(0),mTAA=make(`uniform sampler2D cur,vel,hist;uniform vec2 px,jit,opx;uniform float reset,hold,swap;
 vec3 tone(vec3 c){return c/(1.+max(c.r,max(c.g,c.b)));}vec3 untone(vec3 c){return c/max(1.-max(c.r,max(c.g,c.b)),.0006);}
 vec3 yc(vec3 c){return vec3(dot(c,vec3(.25,.5,.25)),dot(c,vec3(.5,0.,-.5)),dot(c,vec3(-.25,.5,-.25)));}
 vec3 rgb(vec3 c){float t=c.x-c.z;return vec3(t+c.y,c.x+c.z,t-c.y);}
 vec3 catmull(vec2 uv){vec2 s=1./opx,p=uv*s,c=floor(p-.5)+.5,f=p-c;vec2 w0=f*(-.5+f*(1.-.5*f)),w1=1.+f*f*(-2.5+1.5*f),w2=f*(.5+f*(2.-1.5*f)),w3=f*f*(-.5+.5*f),w12=w1+w2;
 vec2 a=(c-1.)*opx,b=(c+w2/w12)*opx,d=(c+2.)*opx;
 vec4 r=vec4(texture2D(hist,vec2(b.x,a.y)).rgb,1.)*w12.x*w0.y+vec4(texture2D(hist,vec2(a.x,b.y)).rgb,1.)*w0.x*w12.y+vec4(texture2D(hist,b).rgb,1.)*w12.x*w12.y+vec4(texture2D(hist,vec2(d.x,b.y)).rgb,1.)*w3.x*w12.y+vec4(texture2D(hist,vec2(b.x,d.y)).rgb,1.)*w12.x*w3.y;
 return max(r.rgb/r.a,vec3(0.));}
 void main(){
 vec2 g=st/px+jit,ic=floor(g),near=(ic+.5)*px;
 vec3 m1=vec3(0.),m2=vec3(0.),acc=vec3(0.),mn=vec3(9.),mx=vec3(-9.);float wt=0.,zb=1e9,best=0.;vec2 vb=vec2(0.);
 for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec2 o=vec2(x,y),u=near+o*px;vec3 c=yc(tone(texture2D(cur,u).rgb));vec4 v=texture2D(vel,u);
 if(v.z<zb){zb=v.z;vb=v.xy;}
 vec2 d=ic+.5+o-g;float w=exp(-2.4*dot(d,d));acc+=c*w;wt+=w;best=max(best,w);m1+=c;m2+=c*c;mn=min(mn,c);mx=max(mx,c);}
 acc/=wt;m1/=9.;vec3 sd=sqrt(max(m2/9.-m1*m1,vec3(0.)));
 vec2 q=st-vb;float speed=length(vb/opx);
 vec3 h=yc(tone(catmull(q)));
 float gam=mix(1.55,.95,smoothstep(1.,24.,speed));
 vec3 lo=max(m1-sd*gam,mn),hi=min(m1+sd*gam,mx),ctr=.5*(lo+hi),ext=.5*(hi-lo)+1e-4,dl=h-ctr,ts=abs(dl/ext);float mt=max(ts.x,max(ts.y,ts.z));
 vec3 raw=speed<.6?yc(tone(texelFetch(hist,ivec2(gl_FragCoord.xy),0).rgb)):h;if(mt>1.)h=ctr+dl/mt;
 // The shadow of a passing pole lies on the trim for a single frame. Fixed parts of the cab keep their
 // past light for a few frames, as the exposure of a camera would; moving parts change depth and are left alone.
 float kind=texture2D(vel,near).w;
 if(hold>.5&&abs(kind-2.)<.5){float zo=texture2D(hist,st).a;h=mix(h,raw,.74*(1.-smoothstep(.004,.02,abs(zo-zb)/max(zb,.05))));}
 float a=mix(.065,.14,smoothstep(.4,18.,speed));a*=mix(.55,1.,clamp(best,0.,1.));
 // New digits on a display replace the old ones at once.
 if(kind>2.5)a=mix(a,.72,swap*smoothstep(.02,.09,abs(acc.x-h.x)));
 if(any(lessThan(q,vec2(0.)))||any(greaterThan(q,vec2(1.)))||reset>.5)a=1.;
 gl_FragColor=vec4(untone(rgb(mix(h,acc,a))),min(zb,60000.));}`,{cur:tex(lit),vel:tex(vel),hist:val(null),px,opx:val(new T.Vector2(1/W,1/H)),jit:jitter,reset,hold,swap})
 const shutter=val(.5)
 const mBlur=make(`uniform sampler2D cur,vel;uniform vec2 opx;uniform float shutter;${noise}
 void main(){
 vec4 v=texture2D(vel,st);vec2 m=v.xy*shutter;float l=length(m/opx);vec3 c=texture2D(cur,st).rgb;
 if(l<.7){gl_FragColor=vec4(c,1.);return;}
 m*=min(1.,72./l);float n=ign(gl_FragCoord.xy)-.5,tot=1.;
 for(int i=0;i<10;i++){float f=(float(i)+n+.5)/10.-.5;vec2 u=st+m*f;vec4 s=texture2D(vel,u);
 float w=step(0.,u.x)*step(u.x,1.)*step(0.,u.y)*step(u.y,1.)*(s.w>.5&&v.w<.5?0.:1.)*(s.z<v.z*.93?clamp(length(s.xy)/max(length(v.xy),1e-5),0.,1.):1.);
 c+=texture2D(cur,u).rgb*w;tot+=w;}
 gl_FragColor=vec4(c/tot,1.);}`,{cur:val(null),vel:tex(vel),opx:mTAA.uniforms.opx,shutter,frame:frameU})
 const mDown=make(`uniform sampler2D src;uniform vec2 spx;uniform float first;
 vec3 g(float x,float y){vec3 c=min(texture2D(src,st+vec2(x,y)*spx).rgb,vec3(90.));return first>.5?c/(1.+.35*max(c.r,max(c.g,c.b))):c;}
 void main(){vec3 c=g(0.,0.)*.125+(g(-2.,-2.)+g(2.,-2.)+g(-2.,2.)+g(2.,2.))*.03125+(g(0.,-2.)+g(-2.,0.)+g(2.,0.)+g(0.,2.))*.0625+(g(-1.,-1.)+g(1.,-1.)+g(-1.,1.)+g(1.,1.))*.125;
 gl_FragColor=vec4(first>.5?c/max(1.-.35*max(c.r,max(c.g,c.b)),.03):c,1.);}`,{src:val(null),spx:val(new T.Vector2()),first:val(0)})
 const mUp=make(`uniform sampler2D src,low;uniform vec2 spx;uniform float k;
 void main(){vec3 c=vec3(0.);for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)c+=texture2D(low,st+vec2(x,y)*spx).rgb*(x==0?2.:1.)*(y==0?2.:1.)/16.;
 gl_FragColor=vec4(texture2D(src,st).rgb+c*k,1.);}`,{src:val(null),low:val(null),spx:val(new T.Vector2()),k:val(.86)})
 const rate=val(1)
 const mMeter=make(`uniform sampler2D src,last;uniform float rate;
 void main(){float s=0.,w=0.;for(int y=0;y<9;y++)for(int x=0;x<15;x++){vec2 u=(vec2(x,y)+.5)/vec2(15.,9.);float k=exp(-3.2*dot(u-vec2(.5,.57),u-vec2(.5,.57)));
 s+=k*log(clamp(dot(texture2D(src,u).rgb,vec3(.21,.72,.07)),.0025,24.));w+=k;}
 gl_FragColor=vec4(mix(texture2D(last,vec2(.5)).r,s/w,rate));}`,{src:val(null),last:val(null),rate})
 const look={exposure:val(1),auto:val(.42),key:val(Math.log(.2)),bloom:val(.05),sat:val(1.1),contrast:val(1.12),warm:val(new V(1,1,1)),grain:val(.012),fade:val(1),vig:val(.34),curve:val(.36),levels:val(new T.Vector2(0,1)),hold,swap}
 const mFilm=make(`uniform sampler2D cur,glow,meter;uniform vec2 opx;uniform vec3 warm;uniform float exposure,auto_,key,bloom,sat,contrast,grain,fade,vig,curve;uniform vec2 levels;${noise}
 #include <tonemapping_pars_fragment>
 vec3 film(vec3 c){
 const mat3 a=mat3(.856627153315983,.137318972929847,.11189821299995,.0951212405381588,.761241990602591,.0767994186031903,.0482516061458583,.101439036467562,.811302368396859);
 const mat3 b=mat3(1.1271005818144368,-.1413297634984383,-.14132976349843826,-.11060664309660323,1.157823702216272,-.11060664309660294,-.016493938717834573,-.016493938717834257,1.2519364065950405);
 c=LINEAR_SRGB_TO_LINEAR_REC2020*c;c=a*c;c=max(c,1e-10);c=clamp((log2(c)+12.47393)/(4.026069+12.47393),0.,1.);
 vec3 x=c,x2=x*x,x4=x2*x2;c=15.5*x4*x2-40.14*x4*x+31.96*x4-6.868*x2*x+.4298*x2+.1191*x-.00232;
 c=max(c,0.);float l=dot(c,vec3(.2126,.7152,.0722));c=pow(c,vec3(contrast))*mix(1.,1.045,contrast-1.);l=dot(c,vec3(.2126,.7152,.0722));c=max(l+(c-l)*sat,0.);
 c=b*c;c=pow(max(vec3(0.),c),vec3(2.2));return clamp(LINEAR_REC2020_TO_LINEAR_SRGB*c,0.,1.);}
 void main(){
 vec3 c=texture2D(cur,st).rgb;
 vec3 n=texture2D(cur,st+vec2(0.,opx.y)).rgb,s=texture2D(cur,st-vec2(0.,opx.y)).rgb,e=texture2D(cur,st+vec2(opx.x,0.)).rgb,w=texture2D(cur,st-vec2(opx.x,0.)).rgb;
 vec3 lo=min(c,min(min(n,s),min(e,w))),hi=max(c,max(max(n,s),max(e,w)));
 vec3 amp=sqrt(clamp(min(lo/(hi+.02),1.),0.,1.));float k=-.13*min(amp.r,min(amp.g,amp.b));c=max((c+(n+s+e+w)*k)/(1.+4.*k),lo*.7);
 c+=texture2D(glow,st).rgb*bloom;
 float ev=exp((key-texture2D(meter,vec2(.5)).r)*auto_);c*=exposure*clamp(ev,.42,3.4)*warm;
 vec2 p=st-.5;c*=1.-vig*dot(p,p)*1.6;
 c=film(c)*fade;
 float g=ign(gl_FragCoord.xy)-.5;c=pow(c,vec3(1./2.2));c=mix(c,c*c*(3.-2.*c),curve);
 // Print levels: deep blacks and paper white with a soft shoulder, as in the reference photographs.
 c=max((c-levels.x)/(levels.y-levels.x),0.);c=mix(c,.80+.20*(1.-exp(-(c-.80)/.20)),step(.80,c));c+=g*grain*(1.-c*.6);
 gl_FragColor=vec4(c,1.);}`.replace(/auto_/g,'autoK'),{cur:val(null),glow:val(null),meter:val(null),opx:mTAA.uniforms.opx,frame:frameU,toneMappingExposure:val(1),autoK:look.auto,exposure:look.exposure,key:look.key,bloom:look.bloom,sat:look.sat,contrast:look.contrast,warm:look.warm,grain:look.grain,fade:look.fade,vig:look.vig,curve:look.curve,levels:look.levels})
 const mShow=make('uniform sampler2D src;void main(){vec4 c=texture2D(src,st);gl_FragColor=vec4(c.rgb,1.);}',{src:val(null)})
 let frame=0,fresh=true,flip=0,last={vp:new M(),eye:new V(),bodies:[]},tmp=new M(),shift=new M(),view=new M()
 const prevProj=new M()
 // keep: an off-centre projection prepared by the caller survives the jitter.
 function jitterCamera(camera,keep=false){
 frame++;frameU.value=frame%1024;setClock(frame%256)
 const n=(frame%16)+1,jx=halton(n,2)-.5,jy=halton(n,3)-.5
 if(!keep)camera.updateProjectionMatrix();prevProj.copy(camera.projectionMatrix)
 jitter.value.set(jx,jy)
 camera.projectionMatrix.elements[8]+=2*jx/RW*-1;camera.projectionMatrix.elements[9]+=2*jy/RH*-1
 camera.projectionMatrixInverse.copy(camera.projectionMatrix).invert()
 }
 // Instanced cars and wheels write their own screen velocity over the static one.
 const mMove=new T.ShaderMaterial({uniforms:{depthT:val(depth),clip,curM:val(new M()),prevM:val(new M())},depthTest:false,depthWrite:false,blending:T.NoBlending,
 vertexShader:'attribute mat4 prevMatrix;uniform mat4 curM,prevM;varying vec4 a,b;varying float vz;void main(){vec4 p=vec4(position,1.),w=instanceMatrix*p,mv=modelViewMatrix*w;a=curM*w;b=prevM*(prevMatrix*p);vz=-mv.z;gl_Position=projectionMatrix*mv;}',
 fragmentShader:'uniform sampler2D depthT;uniform vec2 clip;varying vec4 a,b;varying float vz;void main(){float d=texelFetch(depthT,ivec2(gl_FragCoord.xy),0).r,z=clip.x*clip.y/(clip.y-d*(clip.y-clip.x));if(abs(z-vz)>.02+.003*vz)discard;gl_FragColor=vec4(clamp((a.xy/a.w-b.xy/b.w)*.5,-1.,1.),z,1.);}'})
 const mvScene=new T.Scene();mvScene.matrixWorldAutoUpdate=false
 function moving(list,camera,vp){
  if(!list?.length)return;const rel=(m,e)=>{shift.copy(m);shift.elements[12]-=e.x;shift.elements[13]-=e.y;shift.elements[14]-=e.z;return shift},old=list.map(o=>o.material),calls=list.map(o=>o.onBeforeRender)
  for(const o of list){o.material=mMove;o.onBeforeRender=()=>{mMove.uniforms.curM.value.multiplyMatrices(vp,rel(o.matrixWorld,camera.position));mMove.uniforms.prevM.value.multiplyMatrices(last.vp,rel(o.userData.prevWorld??o.matrixWorld,last.eye));mMove.uniformsNeedUpdate=true}}
  mvScene.children=list;const c=renderer.autoClear;renderer.autoClear=false;renderer.setRenderTarget(vel);const auto=camera.matrixWorldAutoUpdate;camera.matrixWorldAutoUpdate=false;renderer.render(mvScene,camera);camera.matrixWorldAutoUpdate=auto;renderer.autoClear=c;mvScene.children=[]
  list.forEach((o,i)=>{o.material=old[i];o.onBeforeRender=calls[i];if(o.userData.follow)(o.userData.prevWorld??=new M()).copy(o.matrixWorld)})
 }
 // bodies: [{matrix,lo,hi}] rigid vehicles whose pixels follow their own transform.
 function resolve(camera,bodies,{dt=1/60,shafts=null,lens=null,fall=null,movers=null}={}){
 const eye=camera.position
 view.copy(camera.matrixWorld).setPosition(0,0,0);shaft.viewRot.value.copy(view)
 tmp.copy(view).invert().premultiply(prevProj);invVP.value.copy(tmp).invert()
 prevVP.value.copy(last.vp).multiply(shift.makeTranslation(eye.x-last.eye.x,eye.y-last.eye.y,eye.z-last.eye.z))
 bodies.forEach((b,i)=>{
 const rel=tmp.clone().copy(b.matrix);rel.elements[12]-=eye.x;rel.elements[13]-=eye.y;rel.elements[14]-=eye.z
 body.inv.value[i].copy(rel).invert()
 const old=last.bodies[i]??b.matrix,p=body.prev.value[i].copy(old);p.elements[12]-=eye.x;p.elements[13]-=eye.y;p.elements[14]-=eye.z
 body.lo.value[i].copy(b.lo);body.hi.value[i].copy(b.hi)
 })
 for(let i=bodies.length;i<3;i++){body.lo.value[i].set(1,1,1);body.hi.value[i].set(0,0,0)}
 tan.value.set(1/prevProj.elements[0],1/prevProj.elements[5]);clip.value.set(camera.near,camera.far);px.value.set(1/RW,1/RH)
 run(mVel,vel);if(!fresh)moving(movers,camera,tmp.clone());else if(movers)for(const o of movers)if(o.userData.follow)(o.userData.prevWorld??=new M()).copy(o.matrixWorld);run(mAO,ao)
 if(shafts){
 shaft.map1.value=shafts.maps[0];shaft.map2.value=shafts.maps[1]
 for(let i of [0,1])shaft[i?'matB':'matA'].value.copy(shafts.mats[i]).multiply(shift.makeTranslation(eye.x,eye.y,eye.z))
 shaft.beam.value.copy(shafts.beam);shaft.phase.value.set(shafts.g,shafts.density);shaft.low.value.copy(shafts.low);shaft.eye.value.copy(eye)
 run(mVol,vol)
 }else{renderer.setRenderTarget(vol);renderer.clear()}
 run(mSoft,soft);run(mLit,lit)
 if(api.debug){mShow.uniforms.src.value=api.debug;run(mShow,lit)}
 const out=hist[flip],old=hist[1-flip];mTAA.uniforms.hist.value=old.texture;reset.value=+fresh;run(mTAA,out);flip=1-flip
 let img=out
 if(fall){
 mShow.uniforms.src.value=img.texture;run(mShow,veil);fall.veil.velT.value=vel.texture;fall.veil.ipx.value.set(1/W,1/H)
 const c=renderer.autoClear;renderer.autoClear=false;renderer.setRenderTarget(veil);renderer.render(fall.scene,camera);renderer.autoClear=c;img=veil
 }
 if(lens){lens.uniforms.cur.value=img.texture;run(lens,sharp);img=sharp}
 // A fixed 1/110 s shutter keeps slow motion crisp and normal speed naturally soft.
 shutter.value=fresh?0:Math.min(1,quality.shutter/Math.max(dt,.004))
 if(shutter.value>.02){mBlur.uniforms.cur.value=img.texture;run(mBlur,blur);img=blur}
 let src=img
 mips.forEach((m,i)=>{mDown.uniforms.src.value=src.texture;mDown.uniforms.spx.value.set(1/src.width,1/src.height);mDown.uniforms.first.value=+(i===0);run(mDown,m);src=m})
 let low=mips.at(-1)
 for(let i=ups.length-1;i>=0;i--){mUp.uniforms.src.value=mips[i].texture;mUp.uniforms.low.value=low.texture;mUp.uniforms.spx.value.set(1/low.width,1/low.height);run(mUp,ups[i]);low=ups[i]}
 mMeter.uniforms.src.value=mips[3].texture;mMeter.uniforms.last.value=meter[1].texture;rate.value=fresh?1:1-Math.exp(-dt*1.7);run(mMeter,meter[0]);meter.reverse()
 mFilm.uniforms.cur.value=img.texture;mFilm.uniforms.glow.value=low.texture;mFilm.uniforms.meter.value=meter[1].texture
 last.vp.multiplyMatrices(prevProj,tmp.copy(view).invert());last.eye.copy(eye);last.bodies=bodies.map(b=>b.matrix.clone());fresh=false
 }
 // Final pass: letterboxed into the window, or into an 8-bit target for captures.
 function finish(target,rect,overlay){
 renderer.setRenderTarget(target)
 if(!target){renderer.setViewport(0,0,rect[2],rect[3]);renderer.setScissorTest(false);renderer.clear();renderer.setViewport(...rect.slice(4))}
 const c=renderer.autoClear;renderer.autoClear=false;tri.material=mFilm;renderer.render(stage,cam)
 if(overlay)renderer.render(overlay,cam)
 renderer.autoClear=c
 if(!target)renderer.setViewport(0,0,W,H)
 }
 const api={backdrop,scene,shot,look,jitterCamera,resolve,finish,cut(){fresh=true},depth,vel,size:[RW,RH],output:()=>hist[1-flip],debug:null}
 return api
}
