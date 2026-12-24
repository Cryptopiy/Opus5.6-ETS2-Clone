shader_type spatial;
#include "res://tr_base.gdshaderinc"
// Шина: COLOR.a<.5 -> UV.x доля окружности, UV.y боковина 0..1 (борт..плечо) либо 2+осевая координата протектора. Иначе простая резина
// COLOR.a .45 рулевая, .3 ведущая, .15 прицепная
uniform sampler2D decal:filter_linear_mipmap_anisotropic,repeat_enable;
instance uniform vec2 slack=vec2(0.); // просадка спущенной шины, м; текущий угол колеса
void vertex(){
 BEND
 if(slack.x>.001&&COLOR.a<.5){
  // спущенная шина: снизу плоское пятно, боковины расползаются
  float c=cos(slack.y),s=sin(slack.y);
  float r=length(VERTEX.yz);
  vec2 h=vec2(c*VERTEX.y-s*VERTEX.z,s*VERTEX.y+c*VERTEX.z);
  float lim=-(.513-slack.x);
  float k=smoothstep(lim+.16,lim-.02,h.x)*smoothstep(.29,.42,r);
  float side=1.-abs(r-.41)/.12;
  VERTEX.x+=sign(VERTEX.x+.0001)*k*max(0.,side)*slack.x*.62;
  h.x=max(h.x,mix(h.x,lim+.004*sin(h.y*23.),step(h.x,lim)));
  h.y*=1.+k*slack.x*.5;
  VERTEX.y=c*h.x+s*h.y;VERTEX.z=-s*h.x+c*h.y;
 }
}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float tyre=step(COLOR.a,.5);
 vec3 a=gr(pp,on,.5),b=gr(pp,on,2.6);
 float dist=length(VERTEX),near=1.-smoothstep(2.,9.,dist);
 float h=texture(grime,pp.zy*7.).r*.0006;
 float dust=.10+.25*a.r;
 float rough=.80;
 vec3 n=NORMAL;
 if(tyre>.5){
  float trail=step(COLOR.a,.2),drive=step(COLOR.a,.35)*(1.-trail);
  vec3 t1=texture(grime,vec2(UV.x*3.,UV.y*.35)).rgb,t2=texture(grime,vec2(UV.x*9.,UV.y*1.1)).rgb;
  if(UV.y<1.5){
   float v=UV.y;
   vec2 tu=vec2(UV.x,mix(trail>.5?.53516:.48828,trail>.5?.57911:.53223,1.-clamp((v-.30)/.42,0.,1.)));
   float txt=texture(decal,tu).a*step(.30,v)*step(v,.72);
   float rib=(smoothstep(.02,.0,abs(v-.25))+smoothstep(.016,.0,abs(v-.77))+smoothstep(.012,.0,abs(v-.14)))*.7;
   float fine=(.5+.5*sin(v*230.))*smoothstep(.78,.80,v)*(1.-smoothstep(.93,.95,v))*.35;
   h+=(txt*.0022+rib*.0017+fine*.0012);
   c*=1.+txt*.55+fine*.25;
   dust=.10+.42*smoothstep(.30,.85,t1.r)+.28*smoothstep(.55,.95,v)*t2.r+smoothstep(.55,.8,t2.g)*.3;
   dust*=1.-.35*txt;
  }else{
   float x=UV.y-2.;float m=UV.x*3.223;
   float zig=.004*sin(m*40.)*(1.-drive);
   float step_=drive>.5?.08482:.026;
   float skew=drive>.5?(.112-abs(x))*.42-.0143:x*.18+zig;
   float s=abs(fract((m+skew)/step_)-.5)*step_;
   float cutw=drive>.5?.0062:.0011;
   float cut=1.-smoothstep(cutw,cutw+.0012+fwidth(m)*.7,s);
   float fade=1.-smoothstep(.004,.02,fwidth(m));
   cut*=fade*(1.-trail*.75);
   if(drive>.5){float s2=abs(fract((m+skew)/step_*3.)-.5)*step_/3.;cut=max(cut,(1.-smoothstep(.0006,.0018+fwidth(m)*.7,s2))*fade*.7);}
   h-=cut*.006;
   c*=1.-.72*cut;
   c=mix(c,vec3(.040,.038,.036),.5);
   dust=(.05+.22*t1.r)*(1.-cut)+cut*.30;
   rough=.72;
  }
  n=normalize(mix(n,bump(n,VERTEX,h),near));
 }
 dust=clamp(dust*grime_gain,0.,.8);
 vec3 mud=vec3(.102,.092,.079)*(.6+.7*a.r);
 ALBEDO=mix(c,mud,dust*(1.-wet*.62))*mix(1.,.62,wet);
 ROUGHNESS=mix(rough,.30,wet*.85);
 SPECULAR=.36;
 NORMAL=n;
}
