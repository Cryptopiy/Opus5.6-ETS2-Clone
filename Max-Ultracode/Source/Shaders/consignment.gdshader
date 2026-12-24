shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D packing:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D patina:repeat_enable,filter_linear_mipmap;
uniform int item=0;
varying vec3 object_pos;
varying vec3 world_pos;
varying vec3 outward;
void vertex(){
    object_pos=VERTEX;
    world_pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    outward=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 n=normalize(outward);
    vec3 tint=pow(COLOR.rgb,vec3(2.2));
    vec3 mottle=texture(patina,(world_pos.xz+world_pos.y*vec2(.51,-.82))*.73).rgb;
    float rain=km_weather.x;
    vec2 print_uv=(clamp(UV,vec2(.011),vec2(.989))+vec2(float(item%2),float(item/2)))*.5;
    vec3 sample_rgb=texture(packing,print_uv).rgb;
    float height=dot(sample_rgb,vec3(.27,.58,.15));
    float wh=abs(n.y);
    float base=1.-smoothstep(.0,.44,object_pos.y-.11);
    if(item==0){
        float film=smoothstep(.15,.55,height);
        sample_rgb=mix(sample_rgb,vec3(.56,.415,.264)*(.68+mottle.r*.43),smoothstep(.55,.95,wh)*.81);
        ALBEDO=sample_rgb*tint*(1.008+.24*mottle.b-.221*base);
        ROUGHNESS=clamp(.377-.17*film+.078*mottle.r-rain*.08,.14,.56);
        CLEARCOAT=.631;
        CLEARCOAT_ROUGHNESS=.29;
        SPECULAR=.41+film*.24;
        AO=.99-.39*base;
    }else if(item==1){
        ALBEDO=sample_rgb*tint*(.95+.33*mottle.g-.176*base);
        AO=.96-.25*base;
        ROUGHNESS=.79-.29*rain;
        SPECULAR=.36;
    }else{
        float yellow=step(height,sample_rgb.r-.041);
        ALBEDO=sample_rgb*(.83+.14*mottle.b)*tint;
        METALLIC=.46-.26*yellow;
        SPECULAR=.46-.08*yellow;
        ROUGHNESS=.58+.23*mottle.g-.22*rain;
    }
    // The change in packing film and fabric modulates the highlight lobes.
    vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
    vec3 a=cross(dy,NORMAL),b=cross(NORMAL,dx);
    float det=dot(dx,a);
    float intensity=item==0?.00187:item==1?.0051:.0027;
    vec3 gradient=(dFdx(height)*a+dFdy(height)*b)*sign(det)*intensity;
    NORMAL=normalize(NORMAL-gradient/max(.000001,abs(det)));
}
