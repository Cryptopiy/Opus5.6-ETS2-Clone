shader_type spatial;
global uniform float zero_z;
uniform sampler2D albedo:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bumps:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D moss:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D mask:repeat_enable,filter_linear_mipmap;
uniform vec3 tint:source_color=vec3(1.);
uniform float grey=.8;
uniform float gain=1.;
uniform float green=.5;
uniform float snow=0.;
uniform float water=0.;
varying vec3 wp;
varying vec3 wn;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;wp.z-=zero_z;wn=MODEL_NORMAL_MATRIX*NORMAL;}
void fragment(){
 vec3 t=texture(albedo,UV).rgb;
 float l=dot(t,vec3(.3,.55,.15));
 float m=texture(mask,wp.xz*.09+wp.y*.05).r,s=texture(mask,vec2(wp.x+wp.z,wp.y*.16)*.21).r;
 vec3 c=mix(t,vec3(l),grey)*tint*gain*mix(.72,1.18,m)*mix(.8,1.1,s);
 float up=normalize(wn).y;
 float g=green*smoothstep(.42,.8,up+(m-.5)*.8+(l-.3)*.3);
 c=mix(c,texture(moss,wp.xz*.4).rgb*vec3(.6,.68,.4),g);
 float wetness=water*(.55+.45*smoothstep(.35,.6,s));
 c*=1.-.5*wetness;
 c=mix(c,vec3(.88,.91,.95),snow*smoothstep(.35,.75,up+(m-.5)*.4));
 ALBEDO=c;NORMAL_MAP=texture(bumps,UV).xyz;NORMAL_MAP_DEPTH=1.35;
 ROUGHNESS=mix(.92,.34,wetness*(1.-g));SPECULAR=.35;
}
