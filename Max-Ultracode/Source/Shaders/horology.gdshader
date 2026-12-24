shader_type spatial;
uniform sampler2D scale_sheet : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform vec2 lighting=vec2(1.,.0);
uniform bool index_hand;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
void fragment(){
    vec3 plate=index_hand?pow(COLOR.rgb,vec3(2.2)):texture(scale_sheet,UV).rgb;
    float night=max(km_motion.z,km_weather.z);
    float dimmer=mix(.925,.58,night);
    float glow=lighting.x*(dimmer+.162*lighting.y);
    float maximum=max(plate.r,max(plate.b,plate.g));
    float phosphor=smoothstep(.011,.248,maximum);
    vec3 pigment=plate*mix(.737,.355,phosphor);
    ALBEDO=pigment*.731;
    ROUGHNESS=index_hand?.321:.609;
    SPECULAR=.128;
    EMISSION=plate*glow*mix(.423,1.12,phosphor);
    AO=.441;
}
