shader_type spatial;
render_mode blend_add, depth_draw_never, cull_back;
uniform sampler2D speck : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
void fragment(){
    float day=1.-max(km_motion.z,km_weather.z);
    vec2 pos=UV-.5;
    float edge=smoothstep(.362,.517,length(pos));
    vec3 n=texture(speck,UV*.82).rgb;
    vec3 r=reflect(-VIEW,NORMAL);
    float angle=clamp(dot(NORMAL,VIEW),0.,1.);
    float streak=smoothstep(.177,.215,r.y)*(1.-smoothstep(.248,.279,r.y));
    vec3 light=vec3(.037,.053,.079)*(edge+.23+streak*.56);
    ALBEDO=vec3(.0);
    ROUGHNESS=.219+.174*n.r;
    SPECULAR=.196;
    METALLIC=.0;
    EMISSION=light*(.74+.37*n.b)*(.18+.82*day);
    ALPHA=.081+.17*edge+.211*(1.-angle);
}
