shader_type spatial;
// Световозвращающие щиты, табло 60..120 светятся сами
uniform sampler2D face:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D stain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float lit;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
 vec3 c=texture(face,UV).rgb;
 float m=texture(stain,p.xy*.21).g,s=texture(stain,vec2(p.x*.9,p.y*.07)).g;
 float led=step(.5625,UV.x)*step(UV.x,.8125)*step(.75,UV.y)*step(UV.y,.875);
 ALBEDO=mix(c*(.80+.24*m)*(.84+.2*s),c*.12+.006,led);
 EMISSION=c*led*mix(3.6,1.5,lit);
 ROUGHNESS=mix(.42,.25,wet);SPECULAR=.5;
}
void light(){
 float nl=clamp(dot(NORMAL,LIGHT),0.,1.);
 float back=pow(clamp(dot(LIGHT,VIEW),0.,1.),220.)*step(.02,nl);
 DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*(nl/PI+back*2.6*(LIGHT_IS_DIRECTIONAL?0.:1.));
 vec3 h=normalize(LIGHT+VIEW);SPECULAR_LIGHT+=LIGHT_COLOR*ATTENUATION*pow(clamp(dot(NORMAL,h),0.,1.),38.)*nl*.16*SPECULAR_AMOUNT;
}
