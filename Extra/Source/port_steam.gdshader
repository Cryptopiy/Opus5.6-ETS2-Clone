shader_type spatial;
render_mode depth_draw_never,cull_disabled,shadows_disabled,specular_disabled;
#include "res://tint.gdshaderinc"
// Пар над трубами: высокий плоский клуб, повёрнутый к камере вокруг вертикали. UV.y=0 у устья трубы
uniform float clock;
varying float seed;
void vertex(){
 vec3 c=(MODEL_MATRIX*vec4(0.,0.,0.,1.)).xyz;vec3 d=normalize(vec3(CAMERA_POSITION_WORLD.x-c.x,0.,CAMERA_POSITION_WORLD.z-c.z));
 vec3 r=vec3(d.z,0.,-d.x);
 VERTEX=(inverse(MODEL_MATRIX)*vec4(c+r*VERTEX.x+vec3(0.,VERTEX.y,0.),1.)).xyz;
 NORMAL=vec3(0.,1.,0.);seed=COLOR.r*17.;
}
void fragment(){
 float t=clock*.05+seed;float y=UV.y;
 float bend=(tn(vec2(y*1.7-t*1.1,seed))-.5)*.34*y+.30*y*y;
 float x=(UV.x-.5-bend)*2.;float w=.10+.62*pow(y,.72);
 float n=tn(vec2(x*3.1+seed,y*5.-t*3.))*.55+tn(vec2(x*7.3,y*12.-t*6.))*.30+tn(vec2(x*16.,y*27.-t*11.))*.15;
 float body=1.-smoothstep(.25,1.,abs(x)/w+(n-.5)*1.1);
 float a=body*smoothstep(.0,.03,y)*(1.-smoothstep(.45,1.,y))*(.35+.65*n);
 ALPHA=clamp(a*.62,0.,.75);ALBEDO=vec3(.66,.68,.70)*(.72+.4*n);ROUGHNESS=1.;
}
