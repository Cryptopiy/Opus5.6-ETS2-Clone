shader_type spatial;
uniform sampler2D atlas:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform float lamps=1.;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
void fragment(){
    vec4 ink=texture(atlas,UV);
    vec3 tint=pow(COLOR.rgb,vec3(2.2));
    ALBEDO=tint*.62;
    EMISSION=tint*(.29+max(km_motion.z,km_weather.z)*1.03)*lamps;
    ALPHA=ink.a;
    ALPHA_SCISSOR_THRESHOLD=.31;
    METALLIC=.17;
    ROUGHNESS=.43;
}
