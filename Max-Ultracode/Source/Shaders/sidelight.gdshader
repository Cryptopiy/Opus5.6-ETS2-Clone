shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_never, cull_back;
uniform sampler2D screen : hint_screen_texture,filter_linear,repeat_disable;
uniform sampler2D dust : repeat_enable,filter_linear_mipmap;
uniform sampler2D interior : source_color,repeat_disable,filter_linear;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
global uniform vec4 km_sun;
uniform vec3 virtual_eye;
uniform mat3 ref_axes;
uniform vec4 coat;
varying vec3 local;
void vertex(){local=VERTEX;}
#include "res://Shaders/waterfilm.gdshaderinc"
void fragment(){
    float side=sign(local.x);
    vec2 field=vec2(local.z*side,-local.y)+vec2(.967+side*.247,.553);
    vec3 n=texture(dust,field*.931).rgb;
    float wet=coat.x;
    float t=coat.y;
    float edge=min(min(UV.x,1.-UV.x),min(UV.y,1.-UV.y));
    float gasket=1.-smoothstep(.019,.084,edge);
    float grime=smoothstep(.709,.941,n.r+.064*n.b)*(.043+.252*gasket);
    vec4 drop=vec4(0.);
    if(wet>.003){
        drop=condensation(field,wet,t,57.,0.,0.);
        drop+=condensation(field+vec2(.312,.097),wet,t,124.,0.,.0)*.737;
        drop+=condensation(field+vec2(.117,.332),wet*.812,t,40.,1.,.408*side);
        drop+=condensation(field-vec2(.217,.068),wet*.776,t,86.,1.,.62*side)*.631;
    }
    vec2 shift=drop.xy*vec2(.016,.029);
    vec3 view=texture(screen,clamp(SCREEN_UV+shift,vec2(.0001),vec2(.9999))).rgb;
    vec3 sight=normalize((INV_VIEW_MATRIX*vec4(-VIEW,0.)).xyz);
    float light=1.-.90*km_weather.z;
    float cosview=clamp(dot(VIEW,NORMAL),.0,1.);
    float scatter=pow(1.-cosview,3.);
    view*=vec3(.937,.97,.966)*(1.-.074*scatter);
    float glint=pow(max(0.,dot(km_sun.xyz,sight)),8.)*km_sun.w*.43;
    if(side*coat.w>.01){
        vec3 ray=transpose(ref_axes)*(local-virtual_eye);
        vec2 st=.5+vec2(.39325,-.68819)*ray.xy/max(-ray.z,.001);
        vec2 mask=smoothstep(vec2(.0),vec2(.084),.5-abs(st-.5));
        vec4 reflectance=texture(interior,st);
        float signal=reflectance.a*mask.x*mask.y;
        view+=reflectance.rgb*signal*(.078+.253*scatter+.031*wet);
    }
    view=mix(view,vec3(.172,.131,.084)*(.04+.64*km_sun.w),grime);
    view+=glint*vec3(.994,.794,.532)*(grime*1.1+.2*n.b*n.b);
    ALBEDO=glasswater(view,drop,light,km_motion.w,glint);
    ALPHA=.997;
}
