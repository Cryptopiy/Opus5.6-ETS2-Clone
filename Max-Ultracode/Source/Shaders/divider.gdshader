shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D concrete : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D concrete_nr : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D spall : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stain : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
varying float up;
void vertex(){ up=(MODEL_NORMAL_MATRIX*NORMAL).y; }
void fragment(){
    vec2 p=UV*.482;
    vec3 n=texture(noise_tex,UV*vec2(.097,.213)).rgb;
    float aggregate=texture(noise_tex,UV*vec2(.67,1.)).g;
    float seep=texture(noise_tex,UV*vec2(.131,.022)).r;
    float streak=texture(noise_tex,UV*vec2(.256,.039)).g;
    vec3 ox=texture(stain,UV*vec2(.59,.3)).rgb;
    vec3 face=texture(concrete,p).rgb;
    vec3 nr=texture(concrete_nr,p).rgb;
    vec3 broken=texture(spall,UV*.76).rgb;
    float route=1.-smoothstep(.012,.065,abs(fract(UV.x/6.+.5)-.5)*6.);
    float edge=smoothstep(.86,1.,UV.y+.065*streak);
    float holes=smoothstep(.63,.91,aggregate+.26*seep);
    float wash=1.-smoothstep(.05,.35,UV.y+.161*(streak-.51)+.38*(seep-.45));
    float tracks=smoothstep(.63,.9,.61*streak+.48*seep+.15*n.b);
    vec3 base=face*pow(COLOR.rgb,vec3(2.2));
    base=mix(base,broken*.83,.24+.48*holes);
    base=mix(base,ox*.78,clamp(.19*tracks+holes*.21+wash*(.51+.7*tracks)+.16*edge,0.,.93));
    base*=.86+.25*n.r+.25*aggregate+.14*(seep-.5)-.14*wash-.21*route;
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.51,.89,up+n.g*.18);
    ALBEDO=mix(base*(1.-wet*(.21+wash*.27)),vec3(.69,.75,.81),snow);
    NORMAL_MAP=vec3(nr.rg,1.);
    NORMAL_MAP_DEPTH=.8+holes;
    SPECULAR=.24+.17*wet;
    ROUGHNESS=clamp(.92-.37*wet-.06*streak+.21*snow,.27,.96);
}
