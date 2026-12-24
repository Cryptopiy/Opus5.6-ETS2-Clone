shader_type spatial;
render_mode cull_disabled,diffuse_lambert,specular_disabled;
#include "res://Shaders/coastlight.gdshaderinc"
uniform sampler2D crown:source_color,filter_linear_mipmap,repeat_disable;
varying vec3 world;
varying vec2 tile;
void vertex(){
    world=VERTEX;
    tile=cliffUV(world);
    vec3 n=vec3(UV2.y,.27+UV2.x,.41);
    NORMAL=normalize(n);
}
void fragment(){
    vec4 leaf=texture(crown,UV);
    ALPHA=leaf.a;
    ALPHA_SCISSOR_THRESHOLD=.42;
    vec3 tint=leaf.rgb*pow(COLOR.rgb,vec3(1.48))*vec3(.83,.97,.86);
    float grey=dot(tint,vec3(.29,.55,.16));
    float glade=smoothstep(.49,.69,sin(world.x*.019+world.z*.009)*.22+cos(world.z*.015-world.x*.0022)*.24+.47);
    tint=mix(tint,grey*vec3(.82,.94,1.11),.31);
    tint*=1.+glade*vec3(.81,.539,.098);
    tint+=vec3(.004,.006,.003)*UV2.x;
    float v=.17+1.12*smoothstep(.04,.881,UV2.x);
    float snow=km_weather.y*smoothstep(.02,.24,grey);
    ALBEDO=mix(tint,vec3(.49,.54,.59),snow)*v*(1.-.29*km_weather.x);
    AO=.4+.6*lightMask(tile);
    AO_LIGHT_AFFECT=.87;
    NORMAL=normalize(mat3(VIEW_MATRIX)*vec3(UV2.y*.45,.68,.26*UV2.x+.43));
    BACKLIGHT=tint*.23*smoothstep(.04,.66,UV2.x);
    EMISSION=tint*km_sun.w*(.079+.176*glade)*UV2.x;
    ROUGHNESS=.94;
}
