shader_type spatial;
render_mode cull_disabled,blend_mix,depth_draw_never;
uniform sampler2D dust:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
void fragment(){
    vec3 n=FRONT_FACING?NORMAL:-NORMAL;
    vec3 r=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,n);
    float d=1.-clamp(dot(VIEW,n),.0,1.);
    vec3 grain=texture(dust,UV).rgb;
    float day=1.-max(km_motion.z,km_weather.z);
    float height=smoothstep(.35,.8,UV.y);
    float rim=pow(d,3.);
    vec3 rgb=pow(COLOR.rgb,vec3(2.2));
    ALBEDO=rgb*(.149+.273*height+.049*grain.r);
    ROUGHNESS=.207+.073*grain.b;
    SPECULAR=.238;
    METALLIC=.28;
    float horizon=smoothstep(.075,.111,r.y)*(1.-smoothstep(.341,.412,r.y));
    float spec=pow(max(0.,dot(km_sun.xyz,r)),113.)*km_sun.w*.36;
    float line=smoothstep(.661,.697,fract(.79*r.x+.36*r.y))*(1.-smoothstep(.73,.766,fract(.79*r.x+.36*r.y)));
    EMISSION=day*(rgb*.078+vec3(.07,.09,.156)*(.43*horizon+.42*line+rim)+vec3(1.,.823,.59)*spec);
    ALPHA=.87-.23*height+.05*rim;
}
