shader_type spatial;
render_mode cull_disabled;
#include "res://tint.gdshaderinc"
uniform sampler2D stain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
// UV.x вдоль дороги в метрах, UV.y поперёк профиля; COLOR.rgb оттенок, COLOR.a доля ржавчины
void fragment(){
 float a=texture(stain,UV*vec2(.21,1.1)).r,b=texture(stain,UV*vec2(.93,2.7)).g,c=texture(stain,vec2(UV.x*1.7,UV.y*.35)).r;
 float sp=tn(UV*vec2(.35,2.));
 vec3 zinc=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2))*(.70+.62*a+.18*(b-.4));
 float grime=smoothstep(.34,.72,c*.55+sp*.5)*.55;
 zinc=mix(zinc,vec3(.105,.095,.080),grime);
 float j=abs(fract(UV.x/4.+.5)-.5)*4.;
 float rust=smoothstep(.50,.78,b*.55+a*.35+sp*.22+.22*(1.-smoothstep(.0,.20,j)))*COLOR.a;
 vec3 col=mix(zinc,vec3(.19,.085,.040)*(.5+b),rust*.85);
 float lap=1.-smoothstep(.003,.012,abs(j-.16));
 ALBEDO=col*(1.-.6*lap)*(1.-wet*.25);
 METALLIC=.38*(1.-rust)*(1.-grime*.6);
 ROUGHNESS=mix(mix(.50,.72,a),.92,max(rust,grime*.6))*(1.-wet*.45);
 SPECULAR=.5;
}
