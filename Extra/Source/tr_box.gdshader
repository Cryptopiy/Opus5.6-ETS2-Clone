shader_type spatial;
render_mode cull_disabled;
#include "res://tr_base.gdshaderinc"
// Контейнер: порошковая краска, ржавчина от кромок и царапин. COLOR.a>.5 несёт рисунок борта (UV 0..1)
uniform sampler2D art:filter_linear_mipmap_anisotropic;
uniform vec3 ink:source_color=vec3(.86,.88,.88);
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec3 a=gr(pp,on,.33),b=gr(pp,on,1.5),e=gr(pp,on,.09);
 vec3 st=streak(pp,on);
 float logo=COLOR.a>.5?smoothstep(.35,.65,texture(art,UV).b):0.;
 logo*=1.-.55*smoothstep(.62,.82,b.r*.6+b.g*.5+a.r*.2);
 c*=.80+.42*e.r;
 c=mix(c,c*1.35+.012,smoothstep(.55,.9,a.r)*.45);
 c=mix(c,ink*(.75+.3*a.r),logo*.92);
 float lowq=1.-smoothstep(1.2,1.75,pp.y),topq=smoothstep(3.7,4.05,pp.y);
 float r=a.r*.42+b.r*.34+e.b*.18+.16*max(lowq,topq*.8);
 r+=(texture(grime,vec2(pp.z+pp.x,pp.y)*3.7).r-.5)*.16;
 float rust=smoothstep(.72,.80,r);
 float weep=smoothstep(.60,.95,st.b)*smoothstep(.45,.68,a.r)*.55;
 float scr=smoothstep(.80,.93,texture(grime,vec2(pp.y*1.9,(pp.z+pp.x)*.23)).b)*.7*smoothstep(.5,.8,b.r)*smoothstep(.4,.7,a.r);
 vec3 ox=mix(vec3(.060,.022,.011),vec3(.155,.062,.026),b.r);
 c=mix(c,ox,clamp(rust+weep*.5,0.,1.)*.9);
 c=mix(c,vec3(.20,.17,.15),scr*.35*(1.-rust));
 vec3 fl=chips(mark,a,b,pp,on);
 c*=1.-.5*fl.z;
 c=mix(c,vec3(.20,.17,.15),fl.x*.9);c=mix(c,vec3(.42),fl.y);
 if(!FRONT_FACING)c=vec3(.10,.085,.07)*(.6+.6*a.r);
 float film=road(pp,on,a)*.4;
 float d=clamp((film+smoothstep(.55,.95,st.b)*.20+lowq*.2*a.r+.05)*grime_gain,0.,.7);
 float white=frost(on,a,b);
 ALBEDO=mix(mix(c,vec3(.135,.115,.092)*mix(1.,.5,wet),d*.75),vec3(.78),white);
 d=max(d,white);
 METALLIC=0.;
 SPECULAR=.30;
 ROUGHNESS=mix(mix(.44+.14*a.r,.90,clamp(rust+d,0.,1.)),.16+.12*a.r,wet*.85*(1.-rust*.6));
 float near=1.-smoothstep(3.,16.,length(VERTEX));
 float h=a.r*.004+rust*.0009+texture(grime,vec2(pp.z,pp.y)*.62).r*.010*abs(on.x);
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,h),near));
}
