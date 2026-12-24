shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D rust_tex : source_color,filter_linear_mipmap,repeat_enable;
uniform vec4 finish=vec4(.52,.3,.2,.1);
uniform float coat=0.;
uniform vec3 tint : source_color = vec3(1.);
uniform float cab_floor=0.0;
global uniform vec4 km_weather;
varying vec3 local;
varying vec3 axes;
void vertex(){
    local=VERTEX;
    axes=NORMAL;
}
void fragment(){
    vec3 w=pow(abs(axes),vec3(4.0));
    w/=max(dot(w,vec3(1.)),.001);
    vec2 uv=local.zy*w.x+local.xz*w.y+local.xy*w.z;
    vec3 macro=texture(noise_tex,uv*.55).rgb;
    vec3 detail=texture(noise_tex,uv*2.35).rgb;
    float wear=finish.b;
    vec3 base=pow(COLOR.rgb,vec3(2.2))*tint;
    float streak=(macro.g-.5)*.49+(detail.b-.5)*.23;
    float dirt=wear*mix(.12,1.,1.-smoothstep(-.13,1.12,local.y+cab_floor+streak));
    if(cab_floor<-.01 && cab_floor>-4.){
        float drag=texture(noise_tex,vec2(uv.x*1.72,uv.y*.174)).r;
        float throw_dust=texture(noise_tex,uv*vec2(.082,.216)).g;
        dirt*=.37+1.12*smoothstep(.35,.68,throw_dust)*drag;
        dirt+=.2*smoothstep(.63,.91,drag);
    }
    float speck=clamp((macro.g+detail.b*1.2-.84)*1.75,0.,1.);
    float mud=clamp(dirt*(.37+speck*.55+smoothstep(.76,.94,macro.r)*.6),0.,.77);
    vec3 patina=texture(rust_tex,uv*.75).rgb;
    vec3 dust=mix(vec3(.095,.076,.059),patina*.66,clamp((wear-.29)*2.,0.,1.));
    float rinse=km_weather.x*step(.28,wear);
    ALBEDO=mix(base*(1.+(macro.b+detail.g-1.)*finish.a*.74),dust,mud*(1.-.55*rinse));
    ROUGHNESS=clamp(finish.r+finish.a*(detail.g+macro.r-1.)*.43+.29*mud-.16*rinse,.08,.95);
    METALLIC=finish.g*(1.-mud*.75);
    AO=COLOR.a;
    AO_LIGHT_AFFECT=.29;
    ALBEDO*=.73+.27*AO;
    SPECULAR=.44;
    CLEARCOAT=coat;
    CLEARCOAT_ROUGHNESS=.23;
    vec3 tangent=normalize(abs(NORMAL.y)<.82?cross(NORMAL,vec3(0.,1.,0.)):cross(NORMAL,vec3(1.,0.,0.)));
    NORMAL=normalize(NORMAL+finish.a*.42*((detail.b-.5)*tangent+(detail.g-.5)*cross(NORMAL,tangent)));
}
