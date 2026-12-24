shader_type spatial;
render_mode cull_disabled,depth_draw_never,shadows_disabled;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D wave_tex:repeat_enable,filter_linear_mipmap;
uniform float limit=320.;
varying vec3 world;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec2 p=world.xz;
    float t=km_motion.x;
    float wind=km_motion.y;
    float broad=textureLod(wave_tex,p/236.+vec2(.007,-.002)*t,1.).b;
    float chop_t=textureLod(wave_tex,p/48.+vec2(-.016,.005)*t,1.).b;
    VERTEX.y+=.065+(.55+.58*wind)*((broad-.5)*.51+(chop_t-.5)*.265);
}
void fragment(){
    vec2 p=world.xz;
    float t=km_motion.x;
    float d=distance(world,CAMERA_POSITION_WORLD);
    float v=UV.y;
    vec3 n=texture(noise_tex,p/12.+vec2(t*.026,.0)).rgb;
    float n2=texture(noise_tex,p*.86+vec2(-t*.018,t*.068)).r;
    float surf=sin(v*37.+t*2.7+n.r*4.);
    float f=smoothstep(.71,.95,n.g*.68+n2*.55+surf*.16);
    float near=1.-smoothstep(.17,.70,v+.16*(n.b-.5));
    ALBEDO=mix(vec3(.021,.20,.21),vec3(.69,.77,.71),f);
    ALPHA=(.12+.83*f)*near*smoothstep(.0,.13,v)*(1.-smoothstep(limit*.418,limit,d));
    ROUGHNESS=.53;
}
