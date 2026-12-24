shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D flecks:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
varying vec3 world_p;
void vertex(){
    world_p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float t=km_motion.x;
    float wind=km_motion.y;
    float arm=UV2.x;
    float phase=world_p.z*.087+world_p.x*.19+t*1.74;
    VERTEX.xz+=wind*arm*vec2(sin(phase)*.021,sin(phase*.731+t*.451)*.019);
}
void fragment(){
    vec3 profile=pow(COLOR.rgb,vec3(2.16));
    float a=UV.x*6.28318;
    float p=UV.y;
    vec2 sample_st=vec2(sin(a),cos(a))*.321+UV2.yy*vec2(4.22,5.113);
    vec3 tone=texture(flecks,sample_st+vec2(.093,.024)*p).rgb;
    vec3 mote=texture(flecks,sample_st+vec2(.21,-.34)*p).rgb;
    vec3 point=texture(flecks,world_p.xz*.61+world_p.y*.861).rgb;
    float cheek=smoothstep(.22,.91,.39*tone.g+.51*tone.b+.36*p+.29*cos(a+5.23*UV2.y));
    float stripe=.11*smoothstep(.47,.89,.53*tone.r+.78*mote.g);
    float cavity=1.-smoothstep(.017,.168,min(p,1.-p));
    float bloom=smoothstep(.722,.93,point.r)*smoothstep(.22,.75,p);
    float season=UV2.y;
    vec3 stalk=vec3(.162,.143,.024);
    vec3 rim=mix(profile*.91,vec3(.421,.154,.027),.16+.39*cheek);
    vec3 skin=mix(profile,rim,clamp(.19+.683*cheek+.37*tone.r,0.,1.));
    skin+=vec3(.77,.58,.103)*(stripe+.172*bloom);
    skin=mix(skin,stalk,cavity);
    skin*=.741+.31*tone.g+.118*mote.r;
    ALBEDO=skin*(1.-.215*km_weather.x);
    SPECULAR=.31;
    ROUGHNESS=.284+.46*cavity+.257*mote.r-.113*km_weather.x;
    BACKLIGHT=skin*.271;
    AO=.534+.417*min(1.,p*1.671);
}
