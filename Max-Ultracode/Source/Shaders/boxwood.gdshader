shader_type spatial;
// Clipped foliage. A drawn mat of small leaves, about two centimetres each.
global uniform vec4 km_weather;
uniform sampler2D crown:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
varying vec3 site;
varying vec3 world_n;
void vertex(){
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment(){
    vec2 p=UV*1.32;
    vec3 leaf=texture(crown,p,-.4).rgb;
    float h=dot(leaf,vec3(.3,.6,.1));
    float hx=dot(texture(crown,p+vec2(.0022,0.),-.2).rgb,vec3(.3,.6,.1))-h;
    float hy=dot(texture(crown,p+vec2(0.,.0022),-.2).rgb,vec3(.3,.6,.1))-h;
    vec3 n=texture(noise_tex,site.xz*.23+site.y*.31).rgb;
    vec3 c=leaf*mix(vec3(.86,.93,.82),vec3(1.22,1.10,.92),n.r)*(.70+.62*n.g)*pow(COLOR.rgb,vec3(1.1))*1.15;
    // Young tips on the crown, shade and dust near the foot.
    c*=mix(.72,1.12,smoothstep(-.3,.9,world_n.y));
    float snow=km_weather.y*smoothstep(.05,.6,world_n.y+(h-.08)*2.);
    ALBEDO=mix(c*(1.-.23*km_weather.x),vec3(.62,.67,.77),snow*.9);
    BACKLIGHT=c*.22;
    SPECULAR=.22;
    ROUGHNESS=.74-.2*km_weather.x;
    vec3 t=normalize(dFdx(VERTEX)),b=normalize(dFdy(VERTEX));
    NORMAL=normalize(NORMAL-.6*(n.b-.5)*(t+b)-3.*(hx*t+hy*b));
    AO=mix(.45,1.,smoothstep(.01,.10,h));
    AO_LIGHT_AFFECT=.35;
}
