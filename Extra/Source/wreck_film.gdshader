shader_type spatial;
render_mode blend_mix,cull_disabled,depth_draw_never,shadows_disabled;
#include "res://tr_base.gdshaderinc"
// Стрейч-плёнка на паллетах: складки, полосы намотки, блики
void vertex(){BEND}
void fragment(){
 vec3 n=NORMAL;
 float along=abs(on.x)>.6?pp.z:pp.x;
 vec2 u=vec2(along,pp.y);
 float w=texture(grime,vec2(u.y*2.3+u.x*.5,u.x*.35)).b*.6+texture(grime,vec2(u.y*6.+u.x*2.,u.x*.9)).b*.4;
 float band=abs(fract(u.y*3.4+u.x*.09)-.5)*2.;
 float h=w*.012+smoothstep(.75,1.,band)*.0025;
 n=bump(n,VERTEX,h);
 float f=pow(1.-clamp(dot(n,VIEW),0.,1.),3.);
 float hole=smoothstep(.70,.78,texture(grime,u*.55+.2).g);
 ALBEDO=vec3(.66,.70,.72);
 ALPHA=clamp(.055+.26*smoothstep(.55,.85,w)+.30*f+.08*band,0.,.75)*(1.-hole);
 ROUGHNESS=.16;SPECULAR=.65;
 NORMAL=n;
}
