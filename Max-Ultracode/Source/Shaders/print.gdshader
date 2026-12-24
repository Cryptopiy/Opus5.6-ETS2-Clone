shader_type spatial;
uniform sampler2D ink : source_color, filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D dust : filter_linear_mipmap,repeat_enable;
uniform float metal=0.;
global uniform vec4 km_weather;
void fragment(){
    vec4 print=texture(ink,UV);
    vec3 grain=texture(dust,UV*9.).rgb;
    float grime=clamp(grain.r+grain.b*.27-.35,0.,.8);
    ALBEDO=mix(pow(COLOR.rgb,vec3(2.2))*print.rgb,vec3(.075,.051,.035),grime*.36);
    ALPHA=print.a;
    ALPHA_SCISSOR_THRESHOLD=.43;
    ROUGHNESS=.45+.21*grime-.16*metal;
    METALLIC=metal;
    SPECULAR=.4;
    EMISSION=ALBEDO*(1.-metal)*km_weather.z*.14;
}
