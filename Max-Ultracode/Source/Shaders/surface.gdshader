shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D paint : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bump : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 levels=vec3(1.);
global uniform vec4 km_weather;
uniform int wash=0;
varying float level;
varying float up;
void vertex(){
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
    level=(MODEL_MATRIX*vec4(VERTEX,1.)).y;
}
void fragment(){
    // Geometry below the water line must not intercept the mirrored view.
    if(CAMERA_POSITION_WORLD.y<-.12 && level<.022){discard;}
    vec3 col=texture(paint,UV).rgb;
    vec3 nr=texture(bump,UV).rgb;
    float rain=km_weather.x*clamp(up+.25,.13,1.);
    float frost=smoothstep(.35,.91,up)*km_weather.y;
    ALBEDO=mix(col*pow(COLOR.rgb,vec3(2.2))*levels.x*(1.-.24*rain),vec3(.69,.73,.77)*(.67+.33*nr.b),frost);
    NORMAL_MAP=vec3(nr.rg,1.);
    NORMAL_MAP_DEPTH=levels.y;
    ROUGHNESS=clamp(nr.b*levels.z*(1.-.59*rain)+.08+frost*.2,.21,.97);
    SPECULAR=.33+.2*rain;
    if(wash==3){
        EMISSION=(ALBEDO+.052)*(.084-.074*km_weather.z)*vec3(.94,.97,1.);
    }else if(wash>0){
        // Ground, footway and crossbeam uplights. World metres keep the cones
        // continuous across the separate formwork sections of each pylon.
        float high=wash==1?51.6:29.9;
        float foot=wash==1?4.8:1.9;
        float a=max(level-foot,0.);
        float b=max(level-high,0.);
        float c=abs(level-high-(wash==1?92.:71.));
        float low=1.48*exp(-a*.079)*smoothstep(-2.,1.4,level);
        float band=exp(-abs(level-high+.7)*.208)*.23;
        float middle=1.09*exp(-b*.052)*smoothstep(high-2.5,high+3.,level);
        float crown=.213*exp(-c*.103);
        float lit=smoothstep(.22,.92,km_weather.z+.158*km_weather.w);
        vec3 ln=mat3(INV_VIEW_MATRIX)*NORMAL;
        float gain=.43+.63*abs(ln.x*.887-ln.z*.461);
        EMISSION=ALBEDO*(low+band+middle+crown)*vec3(1.,.51,.196)*gain*lit*(.73+.27*nr.b);
    }
}
