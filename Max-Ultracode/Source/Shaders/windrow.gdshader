shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D stalks : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
uniform sampler2D cut_grass : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D stubble : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
#include "floorlight.gdshaderinc"
varying vec2 world_xz;
uniform bool loose=false;
uniform bool heap=false;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
varying vec3 world_n;
varying float cover;
void vertex(){
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    vec3 loc=heap?(MODEL_MATRIX*vec4(VERTEX,1.)).xyz:MODEL_MATRIX[3].xyz;
    world_xz=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
    float d=distance(loc,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float wave=.31+km_motion.y;
    float phase=loc.x*.709+loc.z*.738+km_motion.x*2.7;
    vec2 force=.00832*wave*vec2(sin(phase+.814*VERTEX.z),.76*cos(phase*1.63+VERTEX.x));
    if(heap){
        VERTEX.y-=smoothstep(141.,231.,d)*max(.0,UV2.x+.152);
        cover=.416+.657*UV2.y;
    }else if(loose){
        float sink=smoothstep(42.,86.,d);
        VERTEX.xz+=force*clamp(VERTEX.y+.1,0.,1.);
        cover=.58+.39*smoothstep(-.06,.19,VERTEX.y);
        VERTEX.y-=sink*.512;
        VERTEX*=1.-step(.999,sink);
    }else{
        float sink=smoothstep(52.,102.,d);
        cover=UV2.x;
        VERTEX.xz+=force*UV2.y;
        VERTEX.y-=sink*.507;
        VERTEX*=1.-step(.999,sink);
    }
}
void fragment(){
    vec3 n=normalize(world_n);
    vec3 base=pow(COLOR.rgb,vec3(1.794));
    float opacity=1.;
    float cover_adjust=.0;
    if(heap){
        vec3 straw=texture(cut_grass,UV,-.811).rgb;
        base*=straw*vec3(.917,1.037,1.26);
        n=normalize(n+vec3(.385,-.17,-.87)*(straw.r-.317));
    }else if(!loose){
        bool fine=UV.x>1.;
        vec4 blades=fine?texture(stubble,UV-vec2(1.,0.),-.684):texture(stalks,UV,-.371);
        opacity=blades.a;
        float lum=dot(blades.rgb,vec3(.311,.545,.144));
        base*=fine?blades.rgb*vec3(.813,.827,.871):mix(blades.rgb,vec3(lum)*vec3(1.228,1.,.616),.377);
        cover_adjust=fine?.231:.146;
    }else{
        base*=vec3(.939,.926,.919);
    }
    float snow=km_weather.y*smoothstep(-.163,.742,n.y);
    float alpha=clamp(cover,0.,1.);
    ALPHA=opacity;
    ALPHA_SCISSOR_THRESHOLD=.375;
    NORMAL=normalize(mat3(VIEW_MATRIX)*n);
    float flood=grove_light(world_xz);
    ALBEDO=mix(base*(1.-.33*km_weather.x),vec3(.487,.523,.544),snow)*(cover+cover_adjust*(1.-cover));
    ALBEDO*=1.-flood*vec3(.527,.486,.394);
    EMISSION=ALBEDO*(1.-km_weather.z)*.088;
    BACKLIGHT=ALBEDO*(heap?.05:.293);
    SPECULAR=.118;
    ROUGHNESS=.904-.143*km_weather.x;
    AO=.483+.517*alpha;
    AO_LIGHT_AFFECT=.53;
}
