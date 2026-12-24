shader_type spatial;
render_mode specular_schlick_ggx;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform sampler2D film:filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
#include "res://Shaders/fleetdent.gdshaderinc"
void vertex(){
    lost=hurting(VERTEX);
    if(lost>0.){vec3 n=normalize(NORMAL),q=pressed(VERTEX,n,false);NORMAL=leaning(VERTEX,n,.03,false);VERTEX=q;}
}
void fragment(){
    vec3 n=texture(noise_tex,UV*1.78).rgb;
    float fres=pow(1.-max(0.,dot(NORMAL,VIEW)),3.);
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    vec3 drop=texture(film,UV*vec2(2.117,1.074)).rgb;
    float rain=km_weather.w;
    float bead=rain*smoothstep(.126,.68,drop.b);
    ALBEDO=base*(.76+.18*n.b)+(.031*bead)*vec3(.87,.916,1.);
    ALPHA=clamp(.427+fres*.462+.073*n.g+bead*.114,.43,.941);
    NORMAL=normalize(NORMAL+vec3((drop.xy-.5)*bead*.347,0.));
    ROUGHNESS=.066+.052*n.r+.021*bead;
    METALLIC=.275;
    SPECULAR=.65;
    CLEARCOAT=.82;
    CLEARCOAT_ROUGHNESS=.117;
    if(lost>.01){
        // Tempered glass goes to crumbs, only a rim of it stays in the rubber.
        float grain=texture(noise_tex,UV*9.3).g,hole=smoothstep(.16,.24,lost+.2*(n.g-.5));
        if(hole>.35+.5*grain)discard;
        float web=smoothstep(.02,.15,lost);
        ALBEDO=mix(ALBEDO,vec3(.55,.6,.58),web*(.3+.5*grain));ALPHA=mix(ALPHA,.93,web);ROUGHNESS=mix(ROUGHNESS,.5,web);
    }
}
