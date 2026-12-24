shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
global uniform vec3 km_lens;
uniform sampler2D flecks:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D forest:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D rough:repeat_enable,filter_linear_mipmap;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform bool cambium = false;
varying float top;
void vertex(){
    top=(MODEL_NORMAL_MATRIX*NORMAL).y;
    if(!cambium){
        float dist=length(km_lens-VERTEX);
        VERTEX.y-=UV2.y*smoothstep(42.,66.,dist);
    }
}
void fragment(){
    vec3 plate=texture(flecks,UV).rgb;
    vec3 b=texture(forest,UV*.638).rgb;
    vec3 v=texture(rough,UV*.743).rgb;
    vec3 seed=texture(noise_tex,UV*.624).rgb;
    vec3 shade=pow(COLOR.rgb,vec3(1.71));
    vec3 fibre;
    float depth;
    if(cambium){
        vec3 tip=mix(plate,plate*vec3(.83,.761,.679),.687);
        float sky=smoothstep(.22,.81,top)*smoothstep(.42,.85,seed.g+.172*seed.b);
        vec3 shell=mix(tip,b,.249+.292*seed.g);
        fibre=mix(shell,mix(plate*.926,vec3(.143,.126,.079),.249),sky);
        depth=.286+.714*smoothstep(.019,.151,plate.g+.12*seed.r);
    }else{
        float bud=smoothstep(.13,.249,plate.g);
        fibre=plate*vec3(1.116,1.052,1.116)+.093*b;
        fibre=mix(fibre,fibre*vec3(1.32,.82,.59),seed.r*.636);
        depth=clamp(.19+UV2.x*.83+.146*bud,.22,1.);
    }
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.37,.86,top+.139*(v.g-.484)+.314*(seed.g-.43));
    ALBEDO=mix(fibre*shade*(cambium?.766:1.592)*(.53+.47*depth)*(1.-wet*.217),vec3(.61,.673,.714),snow);
    NORMAL_MAP=vec3(v.rg,1.);
    NORMAL_MAP_DEPTH=cambium?.93:.732;
    SPECULAR=(cambium?.338:.271)+wet*.062;
    ROUGHNESS=clamp(.51+.39*v.b-wet*(cambium?.561:.335)-.113*(seed.g-.44),.216,.974);
    AO=depth;
    EMISSION=ALBEDO*(1.-km_weather.z)*((cambium?.08:.339)+.169*km_weather.w);
}
