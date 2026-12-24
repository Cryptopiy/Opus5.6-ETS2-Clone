shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_weather;
uniform sampler2D gravel : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D wrack : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex : repeat_enable, filter_linear_mipmap;
#include "returnwet.gdshaderinc"
varying vec3 world_pos;
varying vec3 slope;
void vertex(){
    world_pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    slope=MODEL_NORMAL_MATRIX*NORMAL;
    VERTEX.y-=(1.-smoothstep(.087,.656,km_weather.x))*.123;
}
void fragment(){
    vec2 p=world_pos.xz;
    float dist=length(VERTEX);
    if(km_weather.x<.186||dist>133.)discard;
    vec3 n=texture(noise_tex,p*.814).rgb;
    float lane=abs(UV.y+.236*(n.g-.536)+.119*sin(UV.x*2.941));
    float stone=texture(gravel,p*1.173).g;
    float leaves=texture(wrack,p*.67).r;
    float score=COLOR.g*km_weather.x;
    float seam=n.r*.311+(n.b-.413)*.35+.24*COLOR.r+.299*(.35-stone);
    float edge=clamp(.781*score-.243+seam-.131*leaves,.04,.829);
    float limit=edge-lane;
    limit-=.61*(1.-smoothstep(.036,.491,UV2.x));
    limit-=.81*smoothstep(69.,131.,dist);
    float steep=smoothstep(.52,.96,slope.y);
    limit+=min(UV2.y*2.4,.165)-.273*(1.-steep);
    if(limit<0.||score<.139)discard;
    float pond=smoothstep(.011,.231,limit)*smoothstep(.124,.64,score+.18*seam);
    float wet=km_weather.x;
    vec3 s=texture(wrack,p*.648).rgb;
    vec3 mud=mix(s*vec3(.886,.826,.711),texture(gravel,p*.696).rgb*.459,.356+.413*n.b);
    vec3 albedo=mix(mud,vec3(.037,.029,.018)*(.617+.81*n.g),pond);
    vec3 sparkle=vec3(0.);
    vec3 up=normalize(mix(slope,vec3(0.,1.,0.),.816*pond));
    vec3 perturb=vec3((n.rg-.5)*(.61-.556*pond),0.);
    float incidence=max(.001,dot(normalize(CAMERA_POSITION_WORLD-world_pos),up));
    vec4 dome;
    film(world_pos,CAMERA_POSITION_WORLD,wet,pond,incidence,n.rg,pond*.464+.28,.5*(1.-pond),albedo,sparkle,perturb,dome);
    RADIANCE=dome;
    vec3 normal=normalize(up+vec3(perturb.x,0.,perturb.y)*.782);
    NORMAL=mat3(VIEW_MATRIX)*normal;
    ALBEDO=max(albedo*.719,vec3(.003));
    SPECULAR=.52+.21*pond;
    ROUGHNESS=clamp(.43-.356*pond-.08*wet+.17*n.g,.063,.76);
    EMISSION=sparkle*(.719+.28*pond);
}
