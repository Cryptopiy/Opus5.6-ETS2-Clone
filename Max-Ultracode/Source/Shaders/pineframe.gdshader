shader_type spatial;
render_mode diffuse_burley;
global uniform vec4 km_weather;
uniform sampler2D wood:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D dust:repeat_enable,filter_linear_mipmap;
varying vec3 pos;
varying float up;
void vertex(){
    pos=VERTEX;
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec3 c=pow(COLOR.rgb,vec3(2.2));
    vec2 p=pos.xz*.87+pos.y*vec2(.281,.71);
    vec3 wash=texture(dust,p*3.1).rgb;
    float wet=km_weather.x;
    vec2 slide=UV;
    vec3 ash=texture(wood,slide,-.391).rgb;
    float d=abs(ash.r-ash.b);
    float bare=smoothstep(.58,.737,.532*wash.g+.277*wash.r+.353*ash.g+.286*d);
    vec3 faded=mix(c*(.746+.274*wash.b+.119*ash.r),ash*vec3(.56,.523,.442),bare);
    float snow=km_weather.y*smoothstep(.23,.832,up);
    ALBEDO=mix(faded*(1.-.142*wet),vec3(.63,.664,.701),snow);
    NORMAL_MAP=vec3(.43+.159*wash.g,.39+.196*wash.r,1.);
    NORMAL_MAP_DEPTH=.318+.519*bare+.198*wet;
    ROUGHNESS=.718+.211*bare-.331*wet;
    SPECULAR=.21;
}
