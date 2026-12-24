shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled;
global uniform vec4 km_sun;
uniform vec4 atmosphere;
void fragment(){
    vec3 n=mat3(INV_VIEW_MATRIX)*(FRONT_FACING?NORMAL:-NORMAL);
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    float bounce=mix(.17,.55,.5+.5*n.y);
    float diffuse=max(0.,dot(n,km_sun.xyz));
    vec3 c=base*(vec3(.76,.81,.94)*bounce+diffuse*1.67*mix(vec3(1.,.98,.92),vec3(1.,.61,.32),atmosphere.y));
    float haze=.61*smoothstep(230.,9468.,length(VERTEX));
    ALBEDO=mix(c,vec3(.43,.62,.86),haze)*(1.-.978*atmosphere.z);
}
