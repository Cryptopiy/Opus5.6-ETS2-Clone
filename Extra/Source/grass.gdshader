shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap;
#include "res://tint.gdshaderinc"
uniform float snow;
uniform float wet;
uniform float wind=1.;
uniform float clock;
uniform float origin;
uniform float reach=88.;
varying vec3 tone;
varying float hgt;
varying float away;
void vertex(){
 vec3 at=MODEL_MATRIX[3].xyz;
 float dist=length(at-MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
 float k=1.-smoothstep(reach*.55,reach*(.82+.18*INSTANCE_CUSTOM.r),dist);
 hgt=COLOR.a;
 away=smoothstep(7.,34.,dist);
 vec2 g=at.xz+vec2(0.,-origin);
 vec3 v=VERTEX;
 v.xz*=mix(1.,1.55,smoothstep(20.,70.,dist));
 v.y*=k*(1.-snow*.45);
 float gust=sin(g.x*.09+g.y*.05+clock*1.1)*.5+.5;
 float b=hgt*hgt*wind*(.4+gust);
 v.x+=b*(.055*sin(clock*2.1+g.x*.9+v.z*2.)+.02*sin(clock*6.3+g.y*2.+v.x*4.));
 v.z+=b*.04*cos(clock*1.7+g.y*.8);
 if(k<=.01)v=vec3(0.,-1.,0.);
 VERTEX=v;
 vec3 wv=(MODEL_MATRIX*vec4(VERTEX.x,0.,VERTEX.z,1.)).xyz;
 vec3 base=meadow_tint(wv.xz+vec2(0.,-origin),INSTANCE_CUSTOM.g*30000.);
 base*=mix(.86,1.16,INSTANCE_CUSTOM.r)*mix(.72,1.30,UV.x);
 base=mix(base,base*vec3(1.35,1.12,.72),smoothstep(.78,.98,UV.x));
 vec3 blade=mix(base*.80,base*vec3(1.85,1.75,1.35),hgt);
 tone=mix(blade,COLOR.rgb*COLOR.rgb,step(.02,COLOR.r+COLOR.g+COLOR.b));
 NORMAL=normalize(mix(vec3(0.,1.,0.),NORMAL,.38));
}
void fragment(){
 vec3 c=mix(tone*(1.-.3*wet),vec3(.8,.85,.92),snow*smoothstep(.1,.5,hgt)*.85);
 ALBEDO=c;
 BACKLIGHT=c*vec3(.55,.6,.3)*hgt;
 if(!FRONT_FACING)NORMAL=-NORMAL;
 AO=mix(.55,1.,hgt);AO_LIGHT_AFFECT=.35;
 // вдали травинка тоньше пикселя, блик мокрого стебля мелькает искрой: гасим его с расстоянием
 ROUGHNESS=mix(mix(.62,.40,wet),.88,away);
 SPECULAR=.25*(1.-.9*away);
}
