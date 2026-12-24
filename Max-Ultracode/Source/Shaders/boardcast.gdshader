shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D concrete : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D smoothcast : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D concrete_nr : filter_linear_mipmap,repeat_enable;
uniform sampler2D stain : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
varying vec3 wp;
varying vec3 wn;
void vertex(){ wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; wn=MODEL_NORMAL_MATRIX*NORMAL; }
void fragment(){
    vec3 n=normalize(wn);
    float h=wp.y;
    vec2 q=vec2(dot(wp.xz,vec2(.82,-.63)), -h);
    if(abs(n.x)>abs(n.z))q=vec2(dot(wp.xz,vec2(.54,.87)),-h);
    if(abs(n.y)>.82)q=wp.xz;
    float low=texture(noise_tex,wp.xz*.019-.027*h).r;
    float lifting=abs(fract(h*.247)-.5);
    float seam=1.-smoothstep(.001,.008+fwidth(h)*.41,lifting);
    float broad=texture(noise_tex,q*vec2(.044,.018)).r;
    float inside=texture(noise_tex,q*vec2(.085,.012)).g;
    float line=texture(noise_tex,q*vec2(.29,.017)).g;
    float feed=smoothstep(.33,.86,.54*inside+.37*line+.22*low);
    vec3 slab=texture(smoothcast,q/vec2(4.,4.05)).rgb;
    vec3 worn=texture(concrete,q/vec2(5.,4.05)).rgb;
    vec3 patina=texture(stain,q*.125).rgb;
    vec3 col=mix(slab,worn,.48)*pow(COLOR.rgb,vec3(2.2));
    col=mix(col,patina*.63,feed*.38);
    col*=(.73+.39*broad+.26*inside-.13*seam-.25*feed-.08*line)*mix(.49,1.,smoothstep(-1.,.04,n.y));
    float snow=km_weather.y*smoothstep(.46,1.,n.y+.2*(inside-.49));
    vec3 nr=texture(concrete_nr,q*.16).rgb;
    vec3 t=abs(n.x)>.7?vec3(0.,0.,1.):vec3(1.,0.,0.);
    NORMAL=normalize(NORMAL+.65*mat3(VIEW_MATRIX)*((nr.r-.5)*t+(nr.g-.5)*cross(n,t)));
    ALBEDO=mix(col*(1.-km_weather.x*.31),vec3(.62,.67,.72),snow);
    SPECULAR=.24+.17*km_weather.x;
    ROUGHNESS=.86+.06*low-.33*km_weather.x;
}
