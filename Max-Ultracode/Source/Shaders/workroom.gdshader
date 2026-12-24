shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
varying vec3 world;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec2 p=vec2(dot(world.xz,vec2(.47,.714)),-world.y);
    float n=texture(noise_tex,p*vec2(.45,.68)).g;
    // Red channel 1 marks a light source, upper levels indicate a skylight.
    float lit=smoothstep(.13,.74,km_weather.z+.31*km_weather.x);
    vec3 ivory=vec3(1.,.809,.593);
    vec3 tint=mix(vec3(.473,.62,.739),vec3(.856,.474,.196),lit);
    float s=.74+.462*n;
    // Variation in reflected light across purlins and roof sections.
    float falloff=abs(cos(.482*world.x-.742*world.z)*sin(.517*world.x+.371*world.z));
    float cover=.207+.693*falloff+.144*n;
    vec3 surface=pow(COLOR.rgb,vec3(2.2));
    ALBEDO=surface*.26;
    SPECULAR=.32;
    ROUGHNESS=.756;
    if(COLOR.r>.962){
        EMISSION=mix(2.674,6.12,lit)*mix(1.,.576,km_weather.w)*surface*ivory;
    }else if(COLOR.b>.93){
        EMISSION=mix(vec3(.61,.721,.837),vec3(.084,.102,.136),lit)*s;
    }else{
        EMISSION=surface*tint*mix(.269,.314,lit)*s*cover;
    }
}
