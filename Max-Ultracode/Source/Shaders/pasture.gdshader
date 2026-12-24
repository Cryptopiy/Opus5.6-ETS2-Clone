shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
uniform sampler2D strands:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D clump:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
#include "floorlight.gdshaderinc"
varying vec3 world_n;
varying vec2 lawn;
void vertex(){
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    vec3 loc=MODEL_MATRIX[3].xyz;
    lawn=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
    float d=distance(loc,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float phase=loc.x*.323+loc.z*.624+km_motion.x*2.7;
    vec2 force=.0182*(.37+km_motion.y)*vec2(sin(phase+.814*VERTEX.z),.76*cos(phase*1.63+VERTEX.x));
    float q=smoothstep(26.,103.,d+6.*sin(loc.x*.234+loc.z*.117));
    VERTEX.xz+=force*UV2.y;
    VERTEX.y=VERTEX.y*(1.-q)-q*.143;
    VERTEX*=1.-step(.999,q);
}
void fragment(){
    bool fine=UV.x>1.;
    vec4 tuft=fine?texture(strands,UV-vec2(1.,0.),-.684):texture(clump,UV,-.691);
    vec3 n=normalize(world_n);
    vec3 tint=pow(COLOR.rgb,vec3(1.63));
    float grey=dot(tuft.rgb,vec3(.29,.592,.118));
    vec3 blade=mix(tuft.rgb,vec3(grey),.132);
    float bright=smoothstep(.15,.43,grey);
    float yellow=step(.5,UV.x)*(1.-step(.748,UV.x));
    vec3 dark=blade*vec3(.669,.786,.491);
    blade=mix(blade,dark,.31*yellow+.59*bright);
    blade=min(blade,vec3(.218,.279,.174)+.116*blade);
    blade=mix(blade,vec3(.097,.132,.029),.204+.191*yellow);
    if(fine){
        vec3 fresh=tuft.rgb*vec3(.751,.846,.562);
        vec3 color=mix(vec3(.109,.13,.033),fresh,.682);
        blade=mix(color,vec3(.197,.177,.081),.279*bright);
    }
    vec3 c=blade*tint*(.761+.29*UV2.x)*vec3(1.019,.887,.944);
    float shade=1.-grove_light(lawn)*.533;
    float frost=km_weather.y*smoothstep(.312,.821,n.y);
    ALPHA=tuft.a;
    ALPHA_SCISSOR_THRESHOLD=fine?.341:.824;
    NORMAL=normalize(mat3(VIEW_MATRIX)*n);
    ALBEDO=mix(c*(1.-.286*km_weather.x),vec3(.54,.569,.581),frost)*shade*(.671+.387*UV2.x);
    BACKLIGHT=ALBEDO*(.142+.116*UV2.x);
    EMISSION=ALBEDO*(.104*(1.-km_weather.z));
    AO=.39+.529*UV2.x;
    AO_LIGHT_AFFECT=.357;
    SPECULAR=.087;
    ROUGHNESS=.949-.12*km_weather.x;
}
