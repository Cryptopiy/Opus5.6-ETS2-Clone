shader_type spatial;
render_mode cull_disabled,diffuse_burley;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
uniform sampler2D weft:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D print:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform vec3 base:source_color=vec3(.78,.75,.68);
uniform vec3 ink:source_color=vec3(.09,.15,.18);
uniform bool roof=false;
uniform float water=0.;
uniform float torn=0.;
varying vec3 lp;
void vertex(){lp=VERTEX;}
void fragment(){
 float hem=0.;
 if(torn>0.&&!roof){
  // the sheet splits along the straps: long lens shaped openings with ragged hems
  float z=lp.z+1.5,pn=floor(z/.94),r=fract(sin(pn*91.7+sign(lp.x)*13.1)*4375.5);
  float near=1.-smoothstep(1.5,2.5+torn*8.,z);
  float open=clamp(torn*near*1.35-r*.75,0.,1.);
  float y0=mix(1.45,1.9,r),y1=mix(3.2,3.75,fract(r*7.3)),v=clamp((lp.y-y0)/(y1-y0),0.,1.);
  float rag=(texture(dirt,vec2(lp.y*.9,pn*.37)).r-.5)*.34+(texture(dirt,vec2(lp.y*4.1,pn*.71)).r-.5)*.12;
  float w=open*.42*pow(max(0.,sin(3.1416*v)),.55);
  float e=abs(fract(z/.94)*.94-.47-rag)-w;
  if(w>.01&&e<0.)discard;
  hem=open*(1.-smoothstep(0.,.07,e));
 }
 vec2 u=roof?lp.xz*.3:vec2(UV.x*13.4,1.-UV.y);
 float g=texture(dirt,u*vec2(.21,.55)).r,run=texture(dirt,vec2(u.x*1.3,u.y*.09)).r,f=texture(dirt,u*vec2(1.1,3.1)).r;
 vec3 c=base*mix(.92,1.03,g);
 if(!roof){
  vec4 t=texture(print,vec2(1.-UV.x,UV.y));
  c=mix(c,ink*mix(.9,1.25,f),t.a);
  float v=1.-UV.y;
  c=mix(c,vec3(.17,.145,.115),clamp(smoothstep(.36,.0,v+(g-.5)*.35)*.62+.26*smoothstep(.55,.8,run)*(1.-v*.5),0.,.8));
  c*=mix(1.,.86,1.-smoothstep(.0,.006,abs(fract(UV.x*8.)-.5)-.494));
  c*=mix(.8,1.,smoothstep(.0,.035,v));
 }else c=mix(c,vec3(.2,.18,.15),.35*g);
 vec2 e=(roof?lp.xz:vec2(lp.z,lp.y))*260.;
 NORMAL_MAP=vec3(.5+.03*sin(e.x),.5+.03*sin(e.y),1.);
 c=mix(c,vec3(.33,.31,.28),hem*.7);
 ALBEDO=c;ROUGHNESS=mix(.52,.30,water)+.12*(f-.5);SPECULAR=.45;
}
