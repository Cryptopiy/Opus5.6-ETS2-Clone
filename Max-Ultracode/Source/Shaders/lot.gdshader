shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D base_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bump : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grit : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D patch : filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 local;
void vertex(){local=VERTEX;}
void fragment(){
    vec2 uv=local.xz;
    float d=abs(uv.x);
    vec3 surface=texture(base_tex,uv*.213).rgb;
    vec3 n=texture(bump,uv*.213).rgb;
    vec3 debris=texture(grit,uv*.748).rgb;
    vec3 wear=texture(patch,uv*.061).rgb;
    vec3 soil=texture(noise_tex,uv*vec2(.31,.082)).rgb;
    float lane=1.-smoothstep(.066,.071,abs(d-1.855));
    lane*=step(.001,fract(uv.y*.1+.23));
    lane*=1.-smoothstep(.52,.9,soil.b+debris.r*.2);
    float edge=(1.-smoothstep(0.,.35,abs(d-1.)));
    float stone=smoothstep(4.2,5.15,uv.x+soil.r*.19);
    vec3 road=surface*.526+debris*.14;
    road*=.64+soil.g*.61+soil.b*.22;
    road*=1.-edge*.21-wear.r*.32-wear.g*.39;
    ALBEDO=mix(mix(road,debris,stone),vec3(.64,.62,.56),lane*.72);
    NORMAL_MAP=vec3(n.xy,1.);
    NORMAL_MAP_DEPTH=1.28;
    float damp=smoothstep(.05,.81,soil.r*.54+wear.b*.78+wear.g*.2);
    ROUGHNESS=clamp(.24+n.b*.41+.14*debris.r-.22*damp+lane*.13,.19,.95);
    SPECULAR=.43;
}
