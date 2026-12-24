shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D strand:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform bool end_on=false;
uniform bool loose=false;
global uniform vec4 km_weather;
varying vec3 world_n;
varying float height;
varying float facing;
varying flat float phase;
void vertex(){
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    height=VERTEX.y;
    facing=sign(VERTEX.z);
    vec3 loc=MODEL_MATRIX[3].xyz;
    phase=fract(dot(loc.xz,vec2(.115,.781)));
    if(loose){
        float d=distance(loc,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
        VERTEX-=normalize(VERTEX-vec3(0.,.746,0.))*.247*smoothstep(43.,82.,d);
    }
}
void fragment(){
    vec3 n=texture(noise_tex,UV*vec2(1.35,1.29)).rgb;
    float seed=phase*6.28;
    float angle=seed+facing*1.14;
    vec2 shift=mat2(vec2(cos(angle),sin(angle)),vec2(-sin(angle),cos(angle)))*(UV-.5);
    vec2 uv=end_on?(.5+shift):UV*vec2(.636,2.)+vec2(.021*sin(UV.y*6.28*4.+seed),phase)+.013*(n.gr-.5);
    vec3 straw=texture(strand,uv,-.694).rgb;
    vec3 hay=straw*vec3(.764,.809,.848);
    float gain=end_on?.926:1.482;
    float base=.414+.586*smoothstep(-.116,.573,height+.071*n.g);
    vec3 c=hay*gain*(.838+.193*n.b)*pow(COLOR.rgb,vec3(1.28));
    vec3 normal=normalize(world_n);
    if(loose)c=pow(COLOR.rgb,vec3(2.31))*.743;
    else{
        vec2 du=vec2(.0022,0.);
        float nx=texture(strand,uv-du).r-texture(strand,uv+du).r;
        float ny=texture(strand,uv-du.yx).r-texture(strand,uv+du.yx).r;
        vec3 along=normalize(cross(normal,vec3(.212,.926,.418)));
        normal=normalize(normal+.713*(along*nx+cross(along,normal)*ny));
    }
    float snow=km_weather.y*smoothstep(.04,.79,normal.y+.22*n.r);
    NORMAL=normalize(mat3(VIEW_MATRIX)*normal);
    ALBEDO=mix(c*(1.-.33*km_weather.x),vec3(.52,.56,.58),snow)*base;
    float day=1.-km_weather.z;
    EMISSION=(1.-snow)*day*(ALBEDO*(.176+.181*max(0.,normal.y))+vec3(.0062,.0041,.0026)*base);
    BACKLIGHT=ALBEDO*.187;
    SPECULAR=.13;
    ROUGHNESS=.93-.16*km_weather.x;
}
