shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D shingle:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D water:repeat_enable,filter_linear_mipmap;
uniform sampler2D slope:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D freckle:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_weather;
varying vec3 wp;
void vertex(){
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 chips=texture(shingle,wp.xz*1.193).rgb;
    vec3 noise=texture(freckle,wp.xz*.48).rgb;
    vec3 debris=texture(shingle,wp.zx*1.78).rgb;
    vec2 imprint=texture(slope,wp.xz*1.97).rg-.5;
    float weather=km_weather.x;
    float frost=km_weather.y;
    float z=clamp(UV2.x+.258*(noise.r-.5),0.,1.);
    vec3 dust=texture(water,wp.xz*1.279).rgb;
    vec3 tint=pow(COLOR.rgb,vec3(2.2));
    vec3 soil=mix(mix(chips,debris,.147*noise.x),tint,.175);
    float age=.71+.58*noise.g-.387*weather;
    ALBEDO=mix(soil*(.56+.357*z)*age,vec3(.612,.675,.73),frost);
    ROUGHNESS=.928-.348*weather-.137*km_weather.w*dust.b;
    SPECULAR=.095+.163*weather;
    vec2 ridge=imprint*.761+.18*(chips.rg-.185)+.431*km_weather.w*(dust.rg-.5);
    NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(ridge.x,0.,ridge.y));
    ALBEDO*=.772+.266*smoothstep(.011,.231,abs(dot(NORMAL,VIEW)));
    AO=.51+.364*z;
}
