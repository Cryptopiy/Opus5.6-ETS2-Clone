shader_type spatial;
render_mode blend_mix,cull_disabled,depth_draw_never,shadows_disabled,diffuse_lambert_wrap;
#include "res://tr_base.gdshaderinc"
#include "res://wreck_web.gdshaderinc"
// Лобовое стекло изнутри после удара: паутина, побелевшие места, дыры. Само стекло прозрачное
void vertex(){
 // салон мнётся слабее наружной кабины, стекло изнутри держится за его проём
 pp=VERTEX;on=NORMAL;hurt=0.;
 if(dent_n>0)VERTEX=mix(VERTEX,dent(VERTEX),.62)+web_sag(pp)*.6;
}
void fragment(){
 vec4 w=web_at(pp,smoothstep(.8,3.,length(VERTEX)));
 float s=dm(2,3).z;
 if(s<=0.||w.y>.5)discard;
 // грань трещины то светлая, то тёмная в зависимости от наклона осколка
 float h=d_h(vec2(w.w*91.,3.));
 float t=texture(web,web_uv(pp)+vec2(.0010,.0006)).r;
 float bright=mix(.25,1.,step(.35,h));
 ALBEDO=mix(vec3(.10,.12,.12),vec3(.74,.80,.80),bright)*mix(1.,.8,w.z);
 ALPHA=clamp(w.x*.80+t*.18*step(.01,w.x+s-.5)+w.z*.50+.035*h*s,0.,.94);
 ROUGHNESS=.35;SPECULAR=.6;
 NORMAL=normalize(NORMAL+(vec3(d_h(vec2(w.w*31.,1.)),d_h(vec2(w.w*57.,2.)),.5)-.5)*.3);
 EMISSION=vec3(.0);
}
