shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform sampler2D cover : source_color,filter_linear_mipmap,repeat_disable;
// Shade between the boughs, the same map as in the nearer trees.
uniform sampler2D needles : filter_linear_mipmap,repeat_disable;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
varying vec3 world_n;
varying flat float leafy;
varying float mask;
void vertex(){
    // The survey canopy and the live road cells overlap in a 340 metre band.
    vec3 wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 eye=MAIN_CAM_INV_VIEW_MATRIX[3].xyz-wp;
    float d=length(eye);
    float open=mix(1.,smoothstep(864.,1254.,d),step(.5,abs(UV2.y)-1.));
    float high=1.-smoothstep(2500.,3160.,d);
    mask=min(high,open);
    VERTEX.y-=UV2.x*(1.-mask)*16.;
    leafy=UV2.y;
    // A crown shows the side that faces the viewer. Against the sun that side is dark,
    // like the slope behind it.
    world_n=normalize(NORMAL*.45+vec3(eye.x,0.,eye.z)*(.80/max(d,1.))+vec3(0.,.30,0.));
}
void fragment(){
    vec4 leaf=texture(cover,UV,-.92);
    ALPHA=leaf.a*min(1.,mask*1.72);
    ALPHA_SCISSOR_THRESHOLD=leafy>0.?.307:.242;
    vec3 tint=leaf.rgb*pow(COLOR.rgb,vec3(1.58))*(leafy>0.?vec3(1.16,1.24,1.45):vec3(1.15,1.12,.95));
    float grey=dot(tint,vec3(.21,.63,.16));
    float intensity=.438+.541*UV2.x;
    float snow=km_weather.y*smoothstep(.02,.24,grey);
    NORMAL=normalize(mat3(VIEW_MATRIX)*world_n);
    vec3 mixed=mix(tint,grey*vec3(.86,.95,1.),leafy>0.?.14:.29)+vec3(.002,.003,.003);
    vec4 fine=texture(needles,UV,-.92);
    mixed*=leafy>0.?.30+.88*smoothstep(.10,.74,fine.b):.46+.72*smoothstep(.12,.82,fine.b);
    ALBEDO=mix(mixed,vec3(.46,.51,.57),snow)*intensity*(1.-.33*km_weather.x);
    BACKLIGHT=mixed*.10;
    // The scattered light of the whole wood fades with the low sun.
    float day=(1.-km_weather.z)*mix(.30,1.,smoothstep(.06,.42,km_sun.y));
    EMISSION=mixed*(km_sun.w*.037*UV2.x+.152)*day;
    ROUGHNESS=.9;
    AO=.39+.56*UV2.x;
    AO_LIGHT_AFFECT=.46;
}
