shader_type spatial;
// Every button has an ink layer and an independent LED aperture.
uniform sampler2D atlas : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec4 bus_a=vec4(0.);
uniform vec4 bus_b=vec4(0.);
global uniform vec4 km_weather;
global uniform vec4 km_motion;
void fragment(){
    vec4 ink=texture(atlas,UV);
    vec3 tint=pow(COLOR.rgb,vec3(2.2));
    float led=floor(UV2.x+.5);
    float current=led<.5?bus_a.x:led<4.5?bus_a[clamp(int(led)-1,0,3)]:bus_b[clamp(int(led)-5,0,3)];
    float dimmer=max(km_motion.z,km_weather.z);
    float luminous=led>.5?mix(1.09,2.4,dimmer):mix(.23,1.02,dimmer);
    ALBEDO=tint*(led>.5?.116:.71);
    EMISSION=tint*current*luminous;
    ALPHA=UV2.y>.5?1.:ink.a;
    ALPHA_SCISSOR_THRESHOLD=.23;
    METALLIC=.146;
    ROUGHNESS=.401;
}
