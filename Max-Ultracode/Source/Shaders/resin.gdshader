shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
#include "res://Shaders/returnwet.gdshaderinc"
uniform sampler2D concrete : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D dings : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D patch : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 local;
void vertex(){local=VERTEX;}
void fragment(){
    vec2 p=local.xz;
    vec3 base=texture(concrete,p*.219).rgb;
    vec3 n=texture(dings,p*.219).rgb;
    vec3 d=texture(patch,p*.212).rgb;
    vec3 fleck=texture(noise_tex,p*vec2(.73,.48)).rgb;
    vec3 soft=texture(noise_tex,p*vec2(.082,.091)).rgb;
    vec3 tire=texture(noise_tex,p*vec2(.92,.045)).rgb;
    vec2 joint=abs(fract(p*vec2(.1666667,.19)+.5)-.5);
    float seam=(1.-smoothstep(.0008,.0023,min(joint.x,joint.y)));
    float x=abs(mod(p.x+6.,12.)-6.);
    float y=abs(mod(p.y+14.,35.)-17.);
    float wear=smoothstep(.22,.74,d.g+fleck.g*.64+soft.r*.3);
    float stain=smoothstep(.43,.64,soft.g*.8+d.r*.23+fleck.g*.24);
    float track=(1.-smoothstep(.06,.388,abs(x-1.)))*(.42+.36*tire.b+.22*soft.b);
    float lane=(1.-smoothstep(.074,.082,abs(x-2.201)+.029*max(0.,fleck.r-.63)))*smoothstep(17.,15.,y);
    float edge=(1.-smoothstep(.064,.071,abs(y-15.31)))*smoothstep(2.26,2.,x);
    float stripe=max(edge,lane)*clamp(wear*(1.34-fleck.b*.43),.16,1.);
    vec3 grey=mix(base,vec3(.106,.093,.083),.705)*(.87+.22*fleck.g+.14*tire.b);
    grey*=1.-stain*.29-.32*track;
    ALBEDO=mix(grey,vec3(.85,.44,.037)*(.71+.53*soft.r),stripe)*(1.-seam*.67);
    float finish=smoothstep(.18,.67,soft.r*.68+.41*fleck.g);
    ROUGHNESS=clamp(.31+.18*n.b+.147*stripe+.118*stain-.18*finish,.113,.72);
    SPECULAR=.41;
    NORMAL_MAP=vec3(n.xy,1.);
    NORMAL_MAP_DEPTH=.216+.27*seam;
    vec3 shine=vec3(0.);
    vec3 world=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec4 dome;
    film(world,CAMERA_POSITION_WORLD,.789,finish*.57,abs(dot(VIEW,NORMAL)),mix(fleck.rg,n.rg,.38),.62,.18*stain,ALBEDO,shine,NORMAL_MAP,dome);
    RADIANCE=dome;
    float patch_occlusion=tyre_shadow(world);
    shine*=1.-patch_occlusion;
    ALBEDO*=1.-patch_occlusion*.637;
    SPECULAR*=1.-patch_occlusion;
    ROUGHNESS=mix(ROUGHNESS,.695,patch_occlusion);
    AO=1.-patch_occlusion;
    EMISSION=shine*.71;
}
