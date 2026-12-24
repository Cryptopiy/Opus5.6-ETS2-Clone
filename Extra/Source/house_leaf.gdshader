shader_type spatial;
render_mode cull_disabled,diffuse_lambert_wrap,alpha_to_coverage;
// Плющ, герань, садовые кусты. COLOR.r затенение, COLOR.g ветер, COLOR.b оттенок
#include "res://house_common.gdshaderinc"
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D nrm:filter_linear_mipmap_anisotropic;
uniform float wet;
uniform float snow;
uniform float wind=1.;
varying float up;
void vertex(){
 vec3 w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 float t=TIME;
 VERTEX+=NORMAL*COLOR.g*wind*(.018*sin(t*1.9+w.x*1.7+w.y*1.1)+.009*sin(t*6.1+w.z*5.+w.y*4.));
 up=clamp(NORMAL.y,0.,1.);
}
void fragment(){
 vec4 t=texture(atlas,UV);
 vec2 q=UV*2048.;
 float lod=max(0.,.5*log2(max(dot(dFdx(q),dFdx(q)),dot(dFdy(q),dFdy(q)))));
 float a=t.a*(1.+lod*.24);
 ALPHA=clamp((a-.45)/max(fwidth(a),.0001)+.5,0.,1.);
 if(ALPHA<.06)discard;
 ALPHA_SCISSOR_THRESHOLD=.0;
 float petal=smoothstep(1.5,2.2,t.r/(t.g+.01));
 float pl=t.r;
 vec3 tint=mix(vec3(.36,.012,.012),mix(vec3(.42,.09,.15),vec3(.56,.52,.49),smoothstep(.72,.80,COLOR.b)),smoothstep(.46,.54,COLOR.b));
 vec3 c=mix(t.rgb*mix(vec3(.82,.95,.95),vec3(1.22,1.06,.78),COLOR.b),tint*(.25+1.1*pl)*.7,petal)*mix(.35,1.,COLOR.r)*1.55;
 float cover=snow*smoothstep(.10,.5,up+lum(t.rgb)*1.2-.1);
 c=mix(c*(1.-wet*.25),vec3(.80,.85,.92),cover*.9);
 ALBEDO=c;
 BACKLIGHT=c*vec3(.35,.42,.18);
 vec3 n=NORMAL;
 if(!FRONT_FACING)n=-n;
 vec2 m=texture(nrm,UV).rg*2.-1.;
 NORMAL=normalize(n*.8+vec3(m.x,m.y,.1)*1.15);
 ROUGHNESS=mix(.68,.52,wet);
 SPECULAR=.16;
 AO=mix(.5,1.,COLOR.r);
 AO_LIGHT_AFFECT=.25;
}
