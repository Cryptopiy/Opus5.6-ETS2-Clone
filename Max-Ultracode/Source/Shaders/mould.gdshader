shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D clay:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D gravel_nr:repeat_enable,filter_linear_mipmap;
uniform sampler2D loam_tex:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D straw_tex:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
#include "plough.gdshaderinc"
#include "floorlight.gdshaderinc"
varying vec3 wp;
varying float facing;
void vertex(){
    wp=VERTEX;
    float d=distance(wp,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    VERTEX.y-=(UV2.x+.092)*smoothstep(97.,207.,d);
    facing=COLOR.r;
}
void fragment(){
    vec3 rough;
    vec3 tiny=texture(noise_tex,wp.xz/5.2).rgb;
    float dull=texture(noise_tex,wp.xz/174.).r;
    float pond;
    vec3 c=turned(UV,tiny,vec3(.126,.067,.039),dull,length(VERTEX),rough,pond);
    vec3 n=mat3(INV_VIEW_MATRIX)*NORMAL;
    vec3 p=wp*.519;
    vec3 w=pow(abs(n),vec3(3.41));
    w/=max(.001,dot(w,vec3(1.)));
    vec3 soil=texture(clay,p.zy,-.42).rgb*w.x+
              texture(clay,p.xz,-.42).rgb*w.y+
              texture(clay,p.xy,-.42).rgb*w.z;
    float blend=1.-smoothstep(27.,149.,length(VERTEX));
    float brightness=clamp(dot(c,vec3(6.7,6.1,2.9)),.435,1.51);
    float rut=abs(abs(UV.y-harrow(UV.x))-1.026);
    float tire=(1.-smoothstep(.173,.281,rut))*(1.-smoothstep(41.,118.,length(VERTEX)));
    c=mix(c,soil*(.587+.442*brightness)*vec3(.959,1.026,1.091),blend*(.801-.58*tire)*(1.-pond*.96));
    float dry=1.-.36*km_weather.x;
    float snow=km_weather.y*smoothstep(-.074,.12,UV2.x+.036*(tiny.r-.5));
    vec3 dusty=c*(.332+.754*facing)*dry;
    dusty*=1.-grove_light(wp.xz)*vec3(.473,.437,.347);
    ALBEDO=mix(dusty,vec3(.53,.58,.621)*(.639+.537*facing),snow);
    float sparkle=pond*(1.-snow);
    ROUGHNESS=clamp(.827+.071*tiny.g-.24*km_weather.x-.468*sparkle,.124,1.);
    SPECULAR=.158+.246*km_weather.x+.34*sparkle;
    vec3 clod=mix(n,vec3(0.,1.,0.),sparkle*.938);
    vec3 lumpy=normalize(clod+vec3(rough.r-.5,.023*(tiny.b-.5),rough.g-.5)*(1.32-.59*sparkle));
    NORMAL=normalize(mat3(VIEW_MATRIX)*lumpy);
    AO=.39+.61*facing;
    AO_LIGHT_AFFECT=.38;
}
