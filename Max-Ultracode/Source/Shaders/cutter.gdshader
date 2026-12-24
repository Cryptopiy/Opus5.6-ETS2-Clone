shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
uniform sampler2D skin:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D pitted:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform int finish_type=0;
varying vec3 local;
varying vec3 up;
varying float freeboard;
void vertex(){
    local=VERTEX;
    up=NORMAL;
    freeboard=(MODEL_MATRIX*vec4(VERTEX,1.)).y;
}
void fragment(){
    vec3 n=normalize(up);
    vec3 v=pow(abs(n),vec3(3.1));
    v/=max(dot(v,vec3(1.)),.001);
    vec3 at=local*vec3(.513,-.546,.513);
    vec3 pit=texture(pitted,at.xy).rgb*v.z+texture(pitted,at.zy).rgb*v.x+texture(pitted,at.xz).rgb*v.y;
    vec3 skim=texture(noise_tex,at.xz*.87+at.y*vec2(.17,.61)).rgb;
    float patina=texture(noise_tex,vec2(at.z+at.x,at.y*.19)*3.).b;
    vec3 tint=pow(max(COLOR.rgb,vec3(0.)),vec3(2.12));
    vec3 scratch=vec3(1.);
    float plank=1.;
    if(finish_type==0){
        scratch=texture(skin,UV).rgb;
        plank=clamp(scratch.g*1.445,.117,1.08);
    }
    float rust=1.-smoothstep(.261,.621,pit.g+.14*(patina-.48)+.17*(skim.r-.5));
    float peeling=1.-smoothstep(.069,.344,scratch.g+.077*(skim.b-.5));
    vec3 base=tint*plank*(.22+pit.g*1.21)*vec3(1.13,1.08,1.034);
    vec3 metal=vec3(.327,.103,.044)*(.297+pit.r+.235*skim.r);
    vec3 wood=vec3(.326,.249,.168)*(.67+.744*skim.b);
    base=mix(base,metal,rust*.764);
    base=mix(base,wood,peeling*.84);
    if(finish_type==2)base=mix(base,metal,.29*(1.-skim.g));
    float streak=1.-smoothstep(.092,.293,freeboard+.154*(skim.r-.56)+.092*(patina-.43));
    float oil=1.-smoothstep(-.02,.16,freeboard);
    float wet=max(km_weather.x,.67*streak+.33*oil);
    float snow=km_weather.y*smoothstep(.22,.93,n.y+.21*(skim.g-.6));
    float foul=smoothstep(.277,.676,.62*skim.b+.23*patina+.41*skim.r);
    base=mix(base,vec3(.052,.073,.028)*(.379+skim.g),foul*streak*.878);
    base*=1.-streak*.39;
    base*=.721+.273*skim.g+.134*patina;
    ALBEDO=mix(base*(1.-wet*.186),vec3(.64,.77,.84),snow);
    SPECULAR=.31+wet*.157;
    ROUGHNESS=clamp(.661+.16*(skim.r-.5)+.193*rust+.056*peeling-.359*wet+.25*snow,.142,.961);
    METALLIC=finish_type==2?.59:.074;
    AO=.831+.11*plank;
    float shape=.12*patina+.43*pit.g+.32*plank;
    vec3 normal=normalize(NORMAL);
    vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
    vec3 a=cross(dy,normal),b=cross(normal,dx);
    float m=dot(dx,a);
    float gain=.00225*sign(m)/max(.000001,abs(m));
    vec3 bump=(a*dFdx(shape)+b*dFdy(shape))*gain;
    NORMAL=normalize(normal-bump*min(1.,.693/max(length(bump),.001)));
    EMISSION=ALBEDO*(1.-km_weather.z)*.081;
}
