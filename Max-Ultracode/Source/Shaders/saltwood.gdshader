shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D paint:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D wear:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_weather;
varying vec3 world;
varying vec3 n;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    n=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 tr=texture(paint,UV.yx*vec2(.79,.481)).rgb;
    vec3 stain=texture(wear,UV.yx*vec2(.765,.321)).rgb;
    vec3 scratches=texture(noise_tex,UV*vec2(4.79,.46)).rgb;
    vec3 tuft=texture(noise_tex,world.xz*.87+world.y*.731).rgb;
    vec3 growth=texture(noise_tex,world.xz*.33+world.y*.566).rgb;
    float base=world.y+.173*(tuft.g-.5)+.182*(growth.b-.61);
    float wet=max(km_weather.x,1.-smoothstep(.162,.843,base));
    float lichen=1.-smoothstep(.067,.369,abs(base-.263+.138*(scratches.g-.5)));
    float moss=smoothstep(.417,.638,.52*growth.b+.34*tuft.g+.31*scratches.r);
    vec3 tone=pow(max(COLOR.rgb,vec3(0)),vec3(2.15));
    vec3 grey=vec3(.383,.346,.303)*(.541+1.79*tr.r)*(.531+.67*stain.g)*(.768+.434*scratches.g);
    grey*=1.254*tone;
    vec3 algae=mix(vec3(.092,.091,.032),vec3(.234,.187,.041),tuft.g);
    vec3 timber=mix(grey,algae,lichen*moss*.927);
    vec3 soaking=vec3(.044,.045,.032)*(.557+growth.g+.417*scratches.r);
    float dark=1.-smoothstep(.068,.527,base);
    timber=mix(timber,soaking,dark*(1.-lichen*moss*.823));
    vec3 up=normalize(n);
    float snow=km_weather.y*smoothstep(.327,.858,up.y+.17*tuft.r);
    ALBEDO=mix(timber*(1.-wet*.273),vec3(.79,.84,.86),snow);
    SPECULAR=.352+.094*wet;
    ROUGHNESS=clamp(.719+.15*tuft.r-.342*wet+.25*snow,.287,.977);
    float relief=dot(tr,vec3(.167,.333,.091))+.34*stain.r+.284*scratches.b;
    vec3 normal=normalize(NORMAL);
    vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
    vec3 a=cross(dy,normal),b=cross(normal,dx);
    float p=dot(dx,a);
    float gain=.00269*sign(p)/max(.000001,abs(p));
    vec3 bump=(a*dFdx(relief)+b*dFdy(relief))*gain;
    NORMAL=normalize(normal-bump*min(1.,.624/max(length(bump),.001)));
    EMISSION=ALBEDO*(1.-km_weather.z)*.077;
}
