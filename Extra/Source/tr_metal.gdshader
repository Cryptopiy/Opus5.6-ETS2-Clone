shader_type spatial;
#include "res://tr_base.gdshaderinc"
// Алюминий и сталь. Светлые цвета металлические, тёмные крашеные. COLOR.a<1 добавляет тормозную пыль
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float lum=dot(COLOR.rgb,vec3(.33));
 float bare=smoothstep(.30,.50,lum);
 vec3 a=gr(pp,on,.43),b=gr(pp,on,2.3);
 vec3 st=streak(pp,on);
 float dirt=1.-COLOR.a;
 float d=clamp((road(pp,on,a)*.55*(1.-dirt)+dirt*(.35+.75*a.r)+smoothstep(.45,.8,b.g*(.5+a.r))*.30+smoothstep(.58,.95,st.b)*.16*(1.-dirt)+smoothstep(.6,.95,on.y)*.2*a.r)*grime_gain,0.,.92);
 vec2 fu=abs(on.x)>.6?pp.zy:(abs(on.y)>.7?pp.xz:pp.xy);
 float brush=texture(grime,fu*vec2(.7,8.)).r;
 c*=mix(1.,.80+.36*brush,bare);
 c*=.86+.26*a.r;
 vec3 fl=chips(mark,a,b,pp,on);
 c=mix(c,mix(vec3(.30,.29,.28),c*1.1,bare),fl.x*(1.-bare*.4));
 d=max(d,clamp(mark.z*.5,0.,.6)*a.r);
 vec3 mud=mix(vec3(.125,.108,.088),vec3(.058,.046,.036),dirt)*(.6+.8*a.r);
 mud*=mix(1.,.45,wet);
 ALBEDO=mix(c,mud,d);
 METALLIC=mix(.08,.88,bare)*(1.-d);
 SPECULAR=.5;
 ROUGHNESS=mix(mix(.46,.30+.16*brush,bare),.88,d)*mix(1.,.5,wet);
 float near=1.-smoothstep(1.5,6.,length(VERTEX));
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,brush*.0004*bare+b.r*.0004),near));
}
