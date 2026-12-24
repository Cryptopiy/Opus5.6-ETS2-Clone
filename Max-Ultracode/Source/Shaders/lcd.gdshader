shader_type spatial;
uniform sampler2D speck:repeat_enable,filter_linear_mipmap;
uniform sampler2D image:source_color,repeat_disable,filter_linear;
uniform float ignition=1.;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
void fragment(){
    vec3 rgb=texture(image,UV).rgb;
    float night=max(km_motion.z,km_weather.z);
    ALBEDO=vec3(.002,.003,.004);
    float angle=clamp(dot(NORMAL,VIEW),0.,1.);
    float backlight=ignition*mix(1.46,.78,night)*mix(.69,1.,angle);
    EMISSION=(rgb+vec3(.00075,.00116,.002))*backlight;
    vec2 l=vec2(UV.x*1280.,UV.y*1024.);
    vec3 n=texture(speck,l*.0024).rgb;
    float map=step(496.,l.y)*(1.-step(700.,l.x));
    float smear=texture(speck,l*vec2(.00067,.0021)+.321).b;
    float hue=smoothstep(.43,.88,smear);
    float dust=smoothstep(.86,.95,n.r+.064*hue);
    vec3 ray=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
    float shine=smoothstep(.561,.641,ray.y)*(1.-smoothstep(.796,.819,ray.y));
    vec3 glass=vec3(.013,.019,.027)*(hue*.53+shine*(.5+.62*n.b));
    EMISSION+=(glass*map+vec3(.086,.08,.064)*dust)*(1.-night)*ignition;
    ROUGHNESS=.286+.097*smear;
    METALLIC=.072;
    SPECULAR=.125;
}
