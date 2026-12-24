shader_type spatial;
render_mode cull_disabled;
// Пряди: карты с прозрачностью, продольный блик двумя слоями.
#include "res://Shaders/folk.gdshaderinc"
uniform sampler2D strands:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
instance uniform vec4 tone:source_color=vec4(.2,.14,.1,1.);
varying float root;
varying float shade;
varying vec3 along;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;shade=COLOR.r*2.;root=COLOR.g;
    presence=IN_SHADOW_PASS?1.:dissolve(MODEL_MATRIX,CAMERA_POSITION_WORLD);
}
void fragment(){
    if(gone(presence,FRAGCOORD.xy,TIME))discard;
    vec4 t=texture(strands,UV);
    // Край прядей дробится шумом, TAA собирает из него мягкую границу
    float cut=IN_SHADOW_PASS?.5:.30+.38*grain(FRAGCOORD.xy+17.,TIME);
    if(t.a<cut)discard;
    float v=t.r;
    vec3 col=tone.rgb*shade*(.50+.95*v)*(.74+.34*root);
    float wet=km_weather.x*.6;
    col*=mix(.62,1.,smoothstep(0.,.45,root));                                   // у корней темнее
    ALBEDO=col*(1.-.35*wet);
    vec3 N=normalize(NORMAL);
    if(!FRONT_FACING)N=normalize(N-2.*min(0.,dot(N,VIEW))*VIEW);
    NORMAL=N;along=normalize(TANGENT);
    ROUGHNESS=mix(.72,.40,wet);SPECULAR=.14;
    AO=.52+.48*root*(.5+.5*v);AO_LIGHT_AFFECT=.35;
    BACKLIGHT=vec3(0.);
}
float lobe(vec3 t,vec3 h,float e){float d=dot(t,h);return pow(max(0.,1.-d*d),e*.5);}
void light(){
    float nl=dot(NORMAL,LIGHT);
    float d=clamp((nl+.38)/1.9,0.,1.);
    float back=pow(clamp(dot(-LIGHT,VIEW),0.,1.),5.)*.35;                                  // свет сквозь волосы
    DIFFUSE_LIGHT+=(d+back*(.4+.6*clamp(1.-abs(nl),0.,1.)))*ATTENUATION*LIGHT_COLOR/PI;
    vec3 h=normalize(LIGHT+VIEW);
    vec3 a=normalize(along+NORMAL*.10),b=normalize(along-NORMAL*.14);
    float s=clamp(nl*1.4+.3,0.,1.);
    SPECULAR_LIGHT+=(lobe(a,h,90.)*.035+lobe(b,h,22.)*.075*ALBEDO*4.)*s*ATTENUATION*LIGHT_COLOR*(1.+km_weather.x);
}
