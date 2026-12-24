shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D skin:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D dust:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D wet_tex:repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 rest;
varying vec3 long_axis;
varying float up;
void vertex(){
    rest=VERTEX;
    long_axis=(MODELVIEW_MATRIX*vec4(.0,.0,1.,.0)).xyz;
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec2 polar=vec2(rest.x,rest.y-2.067);
    float a=atan(polar.x,polar.y)/6.28318530718;
    vec2 coord=vec2(rest.z,10.73*a);
    float dist=rest.z/.0926;
    float seam=fract(dist-a)*2.-1.;
    float shade=1.-smoothstep(.078,.638,fwidth(dist));
    float form=sqrt(max(.0,1.-seam*seam));
    vec3 grain=texture(dust,coord*vec2(.989,.19)).rgb;
    vec3 wear=texture(skin,coord*vec2(.551,.973)).rgb;
    vec3 bead=texture(wet_tex,coord*2.7).rgb;
    float water=km_weather.x;
    float c=clamp(.719+.432*(grain.b-.5)+.233*wear.r,.41,1.08);
    float factor=mix(.822,.391+.647*form,shade);
    vec3 rubber=pow(COLOR.rgb,vec3(2.2))*c*factor;
    float edge=1.-smoothstep(1.056,1.371,abs(rest.z));
    float snow=km_weather.y*smoothstep(.15,.83,up+(grain.g-.44)*.89);
    ALBEDO=mix(rubber*(.67+.329*edge)*(.965-.229*water),vec3(.541,.589,.623),snow);
    SPECULAR=.461;
    METALLIC=.051;
    ROUGHNESS=clamp(.452+.229*grain.g-.158*water+.256*snow-.167*bead.b*km_weather.w,.19,.91);
    NORMAL=normalize(NORMAL*mix(1.,.26+.85*form,shade)+normalize(long_axis)*(seam+.044*(grain.b-.5))*shade+vec3((wear.rg-.5)*.084+(bead.rg-.5)*bead.b*water*.407,0.));
    AO=.941*factor*(.637+.361*edge);
}
