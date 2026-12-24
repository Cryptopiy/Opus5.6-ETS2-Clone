shader_type spatial;
uniform sampler2D ink : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
void fragment(){
    vec4 print=texture(ink,UV);
    vec3 n=texture(noise_tex,UV*9.).rgb;
    ALBEDO=print.rgb*(.81+.24*n.r);
    ALPHA=print.a;
    ALPHA_SCISSOR_THRESHOLD=.42;
    ROUGHNESS=.52;
    SPECULAR=.29;
    float backlight=UV.y>.758?1.236:.17;
    EMISSION=ALBEDO*(backlight+km_weather.z*1.78);
}
