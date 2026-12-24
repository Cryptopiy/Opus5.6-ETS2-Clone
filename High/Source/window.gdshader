shader_type spatial;
render_mode unshaded,depth_draw_always;
uniform sampler2D horizon:filter_linear_mipmap,repeat_enable;
uniform float light;
uniform float turn=0.;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
uniform bool cut=false;
uniform vec4 screen;
uniform vec4 light_a;
uniform vec4 light_b;
uniform float dark=.62;
uniform float cracked=0.;
uniform vec2 hit=vec2(0.,2.4);
float quad(vec2 p,vec2 a,vec2 b,vec2 c,vec2 d,float r){
 vec2 v[4]={a,b,c,d};float s=1e9;float w=1.;
 for(int i=0,j=3;i<4;j=i,i++){
  vec2 e=v[j]-v[i],q=p-v[i];vec2 h=q-e*clamp(dot(q,e)/dot(e,e),0.,1.);s=min(s,dot(h,h));
  bvec3 k=bvec3(p.y>=v[i].y,p.y<v[j].y,e.x*q.y>e.y*q.x);if(all(k)||all(not(k)))w*=-1.;
 }
 return w*sqrt(s)-r;
}
float rnd(vec2 p){return fract(sin(dot(p,vec2(12.99,78.23)))*43758.5453);}
void fragment(){
 vec2 u=cut?vec2(UV.x,1.-UV.y):UV;
 float d=-1.;
 if(cut){
  float r=light_b.y;
  d=UV2.x>.5?quad(u,vec2(-screen.z+r,screen.x+r),vec2(-screen.w+r,screen.y-r),vec2(screen.w-r,screen.y-r),vec2(screen.z-r,screen.x+r),r)
   :quad(u,vec2(light_a.w+r,light_a.y+r),vec2(light_b.x+r,light_a.z-r),vec2(light_a.x-r,light_a.z-r),vec2(light_a.x-r,light_a.y+r),r);
 }
 float g=texture(dirt,u*vec2(.9,.7)).r;
 float frit=smoothstep(-.052,-.030,d);
 float film=.03*g;
 vec3 n=normalize(NORMAL);
 vec3 ref=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,n);
 vec2 sky=vec2(atan(ref.x,-ref.z)/6.283+turn,acos(clamp(ref.y,-1.,1.))/3.14159);
 float f=.045+.955*pow(1.-clamp(dot(n,VIEW),0.,1.),5.);
 vec3 r=light*min(textureLod(horizon,sky,2.5).rgb,vec3(4.))*step(0.,ref.y+.02);
 r=mix(vec3(.05,.055,.045)*light,r,smoothstep(-.06,.08,ref.y));
 float web=0.;
 if(cracked>0.){
  vec2 q=u-hit;float rad=length(q),an=atan(q.y,q.x);
  float ray=abs(fract(an*3.5+rnd(vec2(floor(an*3.5),1.))*.5+.05*sin(rad*31.))-.5);
  float ring=abs(fract(rad*(9.-rad*3.)+.12*sin(an*7.))-.5);
  web=max(1.-smoothstep(.0,.030/(.25+rad),ray),(1.-smoothstep(.0,.045,ring))*step(.35,rnd(vec2(floor(an*3.5),floor(rad*9.)))));
  web*=1.-smoothstep(cracked*1.1,cracked*1.5+.05,rad);
  // loose cells drop out of the laminate
  if(cracked>.7&&d<-.05&&rnd(vec2(floor(an*3.5)+3.,floor(rad*(9.-rad*3.))))<(cracked-.6)*.75*(1.-smoothstep(.4,1.5,rad)))discard;
 }
 vec3 base=mix(vec3(.004,.006,.007)+vec3(.10,.092,.08)*film,vec3(.62,.67,.69),web*.8)*light*.8;
 ALPHA=clamp(max(mix(dark,1.,frit),max(web,f))+film,0.,1.);
 ALBEDO=(base*(1.-f)+r*f*(1.-frit*.5))/max(ALPHA,.05);
}
