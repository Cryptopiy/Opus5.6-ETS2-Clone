shader_type spatial;
render_mode diffuse_burley;
uniform vec3 base:source_color=vec3(.1);
uniform float rough=.6;
uniform float metal=0.;
uniform float grain=6.;
uniform float depth=.5;
uniform float glow=0.;
uniform float dust=.12;
uniform float skin=0.;
uniform sampler2D bumps:hint_normal,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
varying vec3 p;
varying vec3 n0;
void vertex(){p=VERTEX;n0=NORMAL;}
void fragment(){
 vec3 a=abs(normalize(n0));
 vec2 u=a.y>max(a.x,a.z)?p.xz:(a.x>a.z?p.zy:p.xy);
 vec3 n=texture(bumps,u*grain).xyz*2.-1.;
 vec3 t=a.y>max(a.x,a.z)?vec3(n.x,0.,n.y):(a.x>a.z?vec3(0.,n.y,n.x):vec3(n.x,n.y,0.));
 NORMAL=normalize(NORMAL+(VIEW_MATRIX*MODEL_MATRIX*vec4(t*depth*.55,0.)).xyz);
 float g=texture(dirt,u*vec2(1.3,.25)).r,h=texture(dirt,u*vec2(7.,1.4)).r;
 float o=COLOR.r;
 vec3 c=base*mix(.985,1.015,g);
 float d=dust*.55*clamp(n0.y,0.,1.)*(.35+.65*smoothstep(.2,.9,g*.6+h*.5));
 c=mix(c,vec3(.30,.27,.23),d);
 if(skin>0.){c*=mix(vec3(1.,.93,.90),vec3(1.02),h);c=mix(c,c*vec3(1.06,.88,.84),smoothstep(.5,.8,g));BACKLIGHT=vec3(.10,.035,.02);o=.8;}
 ALBEDO=c*mix(.55,1.,o);
 AO=mix(.10,1.,o*o);AO_LIGHT_AFFECT=.12;
 ROUGHNESS=clamp(rough+d*.6+(h-.5)*.10,.05,1.);METALLIC=metal*(1.-d);SPECULAR=.40;
 EMISSION=base*glow;
}
