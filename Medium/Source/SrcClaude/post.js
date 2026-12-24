// HDR-буфер 4x MSAA, затенение углов, свечение, лучи, смаз, адаптация глаза, тональная кривая
import {T,R,S,cam,sin,cos,pi,mix,clamp,gSun} from './core.js'
const hf=T.HalfFloatType,rt=(w,h,o={})=>new T.WebGLRenderTarget(w,h,{type:hf,depthBuffer:false,...o})
const quad=new T.Mesh(new T.PlaneGeometry(2,2)),qs=new T.Scene(),qc=new T.OrthographicCamera(-1,1,1,-1,0,1);quad.frustumCulled=false;qs.add(quad)
const vs='varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}'
const pass=(f,u)=>new T.ShaderMaterial({vertexShader:vs,fragmentShader:'varying vec2 v;\n'+f,uniforms:u,depthTest:false,depthWrite:false})
export const draw=(m,t)=>{quad.material=m;R.setRenderTarget(t);R.render(qs,qc)}
export let hdr,W=0,H=0;let ao,ao2,bl=[],lumRT=rt(16,9,{type:T.UnsignedByteType}),ray
export const quality={scale:1,msaa:4,ao:true,blur:true}
export function resize(w,h){w=Math.round(w*quality.scale);h=Math.round(h*quality.scale);if(w==W&&h==H&&hdr.samples==quality.msaa)return;W=w;H=h;for(let r of [hdr,ao,ao2,ray,...bl])r?.dispose()
 let d=new T.DepthTexture(w,h,T.UnsignedIntType);hdr=rt(w,h,{depthBuffer:true,depthTexture:d,samples:quality.msaa})
 ao=rt(w>>1,h>>1,{type:T.UnsignedByteType});ao2=rt(w>>1,h>>1,{type:T.UnsignedByteType});ray=rt(w>>2,h>>2);bl=[];for(let i=1;i<=6;i++)bl.push(rt(Math.max(2,w>>i),Math.max(2,h>>i)))}
const lin=`uniform sampler2D dep;uniform vec2 nf;float lin(vec2 p){float z=textureLod(dep,p,0.).r*2.-1.;return 2.*nf.x*nf.y/(nf.y+nf.x-z*(nf.y-nf.x));}`
const uD={value:null},uNF={value:new T.Vector2()},uP={value:new T.Vector2()},uPx={value:new T.Vector2()}
const mAO=pass(lin+`uniform vec2 pr,px;uniform float fr;
vec3 P(vec2 p){float z=lin(p);return vec3((p*2.-1.)*pr*z,-z);}
void main(){vec3 p=P(v);if(-p.z>380.){gl_FragColor=vec4(1.);return;}
 vec3 r=P(v+vec2(px.x,0.))-p,l=p-P(v-vec2(px.x,0.)),u=P(v+vec2(0.,px.y))-p,d=p-P(v-vec2(0.,px.y));
 vec3 n=normalize(cross(abs(r.z)<abs(l.z)?r:l,abs(u.z)<abs(d.z)?u:d));
 float a=6.2831*fract(52.9829*fract(dot(gl_FragCoord.xy,vec2(.06711,.00584)))),R=clamp(-p.z*.05,.12,2.2),o=0.;
 for(int i=0;i<12;i++){float f=(float(i)+.5)/12.,g=a+float(i)*2.399;vec2 q=v+vec2(cos(g),sin(g))*sqrt(f)*R/(-p.z)/pr*.5;vec3 e=P(q)-p;float l2=dot(e,e);
  o+=max(dot(n,e)-.012*-p.z*.12-.004,0.)/(l2+.0008+R*R*.02)*sqrt(l2)*smoothstep(R*R*1.6,0.,l2);}
 float k=clamp(1.-o/12.*2.3,0.,1.);gl_FragColor=vec4(k,clamp(-p.z/400.,0.,1.),0.,1.);}`,{dep:uD,nf:uNF,pr:uP,px:uPx,fr:{value:0}})
const mBl=pass(`uniform sampler2D t;uniform vec2 d;void main(){vec2 c=texture2D(t,v).rg;float s=c.r,w=1.;for(int i=-3;i<=3;i++){if(i==0)continue;vec2 q=texture2D(t,v+d*float(i)).rg;float k=exp(-abs(q.g-c.g)*400./(1.+c.g*60.));s+=q.r*k;w+=k;}gl_FragColor=vec4(s/w,c.g,0.,1.);}`,{t:{value:null},d:{value:new T.Vector2()}})
const mDn=pass(`uniform sampler2D t;uniform vec2 px;uniform float first;vec3 g(vec2 o){vec3 c=texture2D(t,v+o*px).rgb;if(!(c.r+c.g+c.b<1e4))c=vec3(0.);c=clamp(c,0.,60.);if(first>.5)c/=1.+max(c.r,max(c.g,c.b))*.12;return c;}
void main(){vec3 c=g(vec2(0.))*.25+(g(vec2(-1.,-1.))+g(vec2(1.,-1.))+g(vec2(-1.,1.))+g(vec2(1.)))*.125+(g(vec2(-2.,0.))+g(vec2(2.,0.))+g(vec2(0.,2.))+g(vec2(0.,-2.)))*.0625;gl_FragColor=vec4(c,1.);}`,{t:{value:null},px:{value:new T.Vector2()},first:{value:0}})
const mUp=pass(`uniform sampler2D t;uniform vec2 px;uniform float k;void main(){vec3 c=texture2D(t,v).rgb*4.;for(int i=0;i<4;i++){vec2 o=vec2(i<2?-1.:1.,i%2==0?-1.:1.)*px;c+=texture2D(t,v+o).rgb*2.+texture2D(t,v+vec2(o.x,0.)*(i%2==0?1.:0.)+vec2(0.,o.y)*(i%2==0?0.:1.)).rgb;}gl_FragColor=vec4(c/16.*k,1.);}`,{t:{value:null},px:{value:new T.Vector2()},k:{value:1}});mUp.blending=T.AdditiveBlending;mUp.transparent=true
const mLum=pass(`uniform sampler2D t;void main(){float s=0.;for(int i=0;i<16;i++){vec2 o=(vec2(float(i%4),float(i/4))-1.5)/4./vec2(16.,9.);s+=log2(max(dot(texture2D(t,v+o).rgb,vec3(.2126,.7152,.0722)),1e-5));}gl_FragColor=vec4(clamp((s/16.+14.)/22.,0.,1.),0.,0.,1.);}`,{t:{value:null}})
const mRay=pass(lin+`uniform sampler2D t;uniform vec2 sp;void main(){vec2 d=(sp-v)/40.;vec3 q3=fract(vec3(gl_FragCoord.xyx)*.1031);q3+=dot(q3,q3.yzx+33.33);vec2 p=v+d*fract((q3.x+q3.y)*q3.z);vec3 c=vec3(0.);float w=1.;for(int i=0;i<40;i++){vec2 q=clamp(p,.001,.999);c+=min(textureLod(t,q,0.).rgb,vec3(14.))*step(3000.,lin(q))*w;w*=.961;p+=d;}gl_FragColor=vec4(c/40.,1.);}`,{dep:uD,nf:uNF,t:{value:null},sp:{value:new T.Vector2()}})
const uC={t:{value:null},ao:{value:null},b:{value:null},ray:{value:null},rk:{value:0},ex:{value:1},time:{value:0},vig:{value:1},sat:{value:1.22},dep:uD,nf:uNF,pr:uP,prev:{value:new T.Matrix4()},cur:{value:new T.Matrix4()},mb:{value:0},boxA:{value:new T.Matrix4()},boxB:{value:new T.Matrix4()},px:uPx,cab:{value:0},fl:{value:0}}
const mOut=pass(lin+`uniform sampler2D t,ao,b,ray;uniform float rk,ex,time,vig,sat,mb,cab,fl;uniform vec2 pr,px;uniform mat4 prev,cur,boxA,boxB;
vec3 agx(vec3 c){const mat3 A=mat3(.856627153315983,.137318972929847,.11189821299995,.0951212405381588,.761241990602591,.0767994186031903,.0482516061458583,.101439036467562,.811302368396859);
 const mat3 B=mat3(1.1271005818144368,-.1413297634984383,-.14132976349843826,-.11060664309660323,1.157823702216272,-.11060664309660294,-.016493938717834573,-.016493938717834257,1.2519364065950405);
 c=clamp((log2(max(A*c,1e-10))+12.47393)/16.5,0.,1.);vec3 x2=c*c,x4=x2*x2;c=15.5*x4*x2-40.14*x4*c+31.96*x4-6.868*x2*c+.4298*x2+.1191*c-.00232;
 float l=dot(c,vec3(.2126,.7152,.0722));c=pow(max(c,0.),vec3(1.42))*1.13;c=l+(c-l)*sat;return max(B*c,0.);}
float hh(vec2 p){return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));}
bool inb(mat4 m,vec4 w){vec3 q=abs((m*w).xyz);return max(q.x,max(q.y,q.z))<1.;}
void main(){vec3 c;float z=lin(v);vec2 uvv=v;
 if(mb>0.&&!(cab>.5&&z<2.6)){vec4 vp=vec4((v*2.-1.)*pr*z,-z,1.),w=cur*vp;
  if(inb(boxA,w)||inb(boxB,w))c=texture2D(t,v).rgb;else{vec4 q=prev*w;vec2 d=(q.xy/q.w*.5+.5-v)*mb;float l=length(d);d*=min(1.,.045/max(l,1e-5));float j=hh(gl_FragCoord.xy)-.5;c=vec3(0.);float n=0.;
   for(int i=0;i<9;i++){vec2 p=v+d*((float(i)+j)/8.-.5);if(cab>.5&&i!=4&&lin(p)<2.6)continue;c+=textureLod(t,p,0.).rgb;n+=1.;}c=n>0.?c/n:texture2D(t,v).rgb;}
 }else c=texture2D(t,v).rgb;
 vec3 s=(texture2D(t,v+vec2(px.x,0.)).rgb+texture2D(t,v-vec2(px.x,0.)).rgb+texture2D(t,v+vec2(0.,px.y)).rgb+texture2D(t,v-vec2(0.,px.y)).rgb)*.25;vec3 c0=texture2D(t,v).rgb;c+=clamp((c0-s)*.35,-c0*.25,c0*.35);
 c*=mix(1.,texture2D(ao,v).r,.85);
 c=mix(c,texture2D(b,v).rgb,.035);if(rk>0.){vec3 rr=vec3(0.);for(int i=0;i<16;i++)rr+=texture2D(ray,v+(vec2(float(i%4),float(i/4))*2.-3.)*px*4.).rgb;c+=rr*rk/16.;}
 c*=ex;vec2 q=v-.5;c*=1.-vig*dot(q,q)*.55;c=agx(c);
 vec3 q3=fract(vec3(gl_FragCoord.xyx+fract(time*7.13)*vec3(173.,311.,97.))*.1031);q3+=dot(q3,q3.yzx+33.33);float g=fract((q3.x+q3.y)*q3.z)-.5;c+=g*.013*(1.-.6*dot(c,vec3(.333)));gl_FragColor=vec4(clamp(c,0.,1.),1.);}`,uC)
let ex=1,want=1,busy=false,fc=0,lb=new Uint8Array(16*9*4),prevVP=new T.Matrix4(),first=true
export const eye={get v(){return ex},snap(){first=true},comp:.0}
export function present(dt,o){ // o:{cab,boxA,boxB,blur,night}
 uD.value=hdr.depthTexture;uNF.value.set(cam.near,cam.far);uP.value.set(1/cam.projectionMatrix.elements[0],1/cam.projectionMatrix.elements[5]);uPx.value.set(1/W,1/H)
 if(quality.ao){draw(mAO,ao);mBl.uniforms.t.value=ao.texture;mBl.uniforms.d.value.set(2/W,0);draw(mBl,ao2);mBl.uniforms.t.value=ao2.texture;mBl.uniforms.d.value.set(0,2/H);draw(mBl,ao)}
 let src=hdr;for(let i=0;i<6;i++){mDn.uniforms.t.value=src.texture;mDn.uniforms.px.value.set(1/src.width,1/src.height);mDn.uniforms.first.value=i?0:1;draw(mDn,bl[i]);src=bl[i]}
 if(!busy&&(fc++%4==0||first)){mLum.uniforms.t.value=bl[3].texture;draw(mLum,lumRT);let use=()=>{let s=0,w=0;for(let y=0;y<9;y++)for(let x=0;x<16;x++){let k=(o.cab?(y>3&&y<8&&x>3?1:.05):(1-Math.abs(y-4.2)/9));s+=(lb[(y*16+x)*4]/255*22-14)*k;w+=k}let l=2**(s/w);want=clamp(.18/l*(.62+.38*clamp(Math.log2(l)/6+1)),.12,o.max||14)*2**eye.comp}
  if(first){let G=R.getContext();G.bindBuffer(G.PIXEL_PACK_BUFFER,null);R.readRenderTargetPixels(lumRT,0,0,16,9,lb);use();ex=want;first=false}else{busy=true;R.readRenderTargetPixelsAsync(lumRT,0,0,16,9,lb).then(()=>{use();busy=false})}}
 ex*=Math.exp((Math.log(want)-Math.log(ex))*(1-Math.exp(-dt*(want<ex?2.6:1.15))))
 for(let i=5;i>0;i--){mUp.uniforms.t.value=bl[i].texture;mUp.uniforms.px.value.set(1/bl[i].width,1/bl[i].height);mUp.uniforms.k.value=.85;R.autoClear=false;draw(mUp,bl[i-1])}
 let sp=new T.Vector3(gSun.x,gSun.y,gSun.z).multiplyScalar(1000).add(cam.position).project(cam),vis=o.rays&&sp.z<1&&Math.abs(sp.x)<1.6&&Math.abs(sp.y)<1.6
 if(vis){mRay.uniforms.t.value=bl[0].texture;mRay.uniforms.sp.value.set(sp.x*.5+.5,sp.y*.5+.5);draw(mRay,ray)}
 uC.rk.value=vis?.16*o.rays*clamp(1.7-Math.max(Math.abs(sp.x),Math.abs(sp.y))):0;uC.ray.value=ray.texture
 uC.t.value=hdr.texture;uC.ao.value=quality.ao?ao.texture:null;uC.b.value=bl[0].texture;uC.ex.value=ex;uC.time.value+=dt;uC.cab.value=o.cab?1:0
 let vp=new T.Matrix4().multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse);uC.cur.value.copy(cam.matrixWorld);uC.prev.value.copy(prevVP);uC.mb.value=o.blur&&quality.blur?o.blur:0;prevVP.copy(vp);uC.boxA.value.copy(o.boxA);uC.boxB.value.copy(o.boxB)
 draw(mOut,o.target||null);R.autoClear=true
}
export const cut=()=>{prevVP.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse)}
