shader_type spatial;
render_mode depth_draw_never,cull_disabled,shadows_disabled,blend_mix;
uniform sampler2D field : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
void fragment(){
    float edge=smoothstep(0.,.14,UV.x)*smoothstep(1.,.86,UV.x);
    float ribs=.72+.28*smoothstep(.2,.45,abs(fract(UV.x*4.)-.5));
    vec3 n=texture(field,UV*vec2(.31,.22)).rgb;
    float fine=texture(field,UV*vec2(2.7,1.9)).b;
    ALBEDO=vec3(.012,.012,.013);
    ROUGHNESS=.74;
    SPECULAR=.3;
    ALPHA=edge*ribs*COLOR.a*(.35+.5*n.g)*(.6+.5*fine)*.95;
    // Water hides the rubber, snow is pressed down to the dark road.
    ALPHA*=1.-.6*km_weather.x*(1.-km_weather.y);
    ALBEDO=mix(ALBEDO,vec3(.05,.052,.056),km_weather.y);
    ALPHA=mix(ALPHA,edge*COLOR.a*(.55+.35*n.g),km_weather.y);
}
