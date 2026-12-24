shader_type spatial;
render_mode cull_disabled, unshaded, blend_mix, depth_draw_never;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D noise_tex : repeat_enable,filter_linear_mipmap;
varying float visible_flow;
varying float reach;
void vertex(){
    // Shallow residual drainage at dawn. The thin outer threads appear
    // progressively as water saturates the rock during a downpour.
    float feed=km_weather.w*.64+km_weather.x*.64;
    float current=smoothstep(.153,.967,feed);
    current*=1.-.86*km_weather.y;
    float d=distance(CAMERA_POSITION_WORLD,VERTEX);
    visible_flow=current*(1.-smoothstep(74.,151.,d));
    reach=clamp(1.7/(d*.023+.69),.49,1.);
    float t=km_motion.x;
    float travel=t*3.23-UV.y*2.7;
    vec2 wave=vec2(sin(travel+UV2.x),cos(travel*.69-UV2.x));
    VERTEX.xz+=wave*UV.y*(.0047+.0078*km_motion.y);
    if(visible_flow<.005)VERTEX=vec3(.0);
}
void fragment(){
    float t=km_motion.x;
    float u=UV.x;
    float v=UV.y;
    float key=UV2.x;
    float slip=UV2.y;
    float rate=3.82+sin(key*1.67)*.741;
    vec2 uv=vec2(key+.381*u,slip-t*.92);
    vec3 n=texture(noise_tex,uv*.743).rgb;
    float cut=texture(noise_tex,vec2(key,slip*2.41-t*rate)).g;
    float edge=abs(u-.5)*2.;
    float light=smoothstep(.17,.91,cut*.64+.47*n.g);
    float brush=1.-smoothstep(.29,.991,edge);
    float mask=smoothstep(.001,.15,v)*(1.-smoothstep(.734+.133*cos(key),1.,v));
    float flow=smoothstep(.485,.791,cut*.743+.413*n.r+.288*visible_flow);
    float flash=km_motion.w*.4;
    vec3 colour=mix(vec3(.29,.412,.523),vec3(.857,.921,.983),light);
    ALBEDO=colour*(.467+.61*km_sun.w+.11*light)*(1.-.961*km_weather.z)+vec3(flash);
    ALPHA=mask*reach*brush*visible_flow*(.09+.247*light)*flow*COLOR.r;
}
