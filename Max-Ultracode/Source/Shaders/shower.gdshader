shader_type spatial;
render_mode unshaded,skip_vertex_transform,blend_mix,depth_draw_never,cull_disabled,shadows_disabled,fog_disabled;
#include "res://Shaders/waterlight.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
uniform vec4 shower;
uniform vec4 cover;
uniform vec3 movement;
uniform vec3 lamp;
uniform vec3 forward;
varying vec4 illumination;
void vertex(){
    float t=km_motion.x;
    float rain=shower.x;
    bool snow=shower.y>.1;
    vec3 seed=COLOR.rgb;
    float choice=UV2.y;
    bool faraway=UV2.x>.5;
    float speed=mix(.77,1.25,seed.r);
    vec3 zone=faraway?vec3(82.,58.,82.):vec3(35.,23.,35.);
    vec3 wind=vec3(3.811*km_motion.y,0.,-1.42*km_motion.y);
    vec3 drop=snow ? vec3(.34,-2.14,-.217)*speed+wind*.428 :
                         vec3(.48,-(8.+7.*rain),-.275)*speed+wind;
    vec3 delta=drop*t;
    vec3 vrel=drop-movement;
    if(snow){
        float phase=(1.03+seed.r)*t+seed.g*TAU;
        float breeze=.42+.77*seed.b;
        vec3 wave=vec3(sin(phase),.084*cos(phase*1.35),.63*sin(phase*.78));
        delta+=wave*breeze;
        vrel+=vec3(cos(phase),0.,.49*cos(phase*.78))*breeze;
    }
    vec3 local=zone*(fract(VERTEX+(delta-CAMERA_POSITION_WORLD)/zone+.5)-.5);
    float d=length(local);
    float coverDist=dot(local,cover.xyz)+cover.w;
    float fade=smoothstep(.22+shower.z*1.035,1.6+shower.z*1.019,d);
    fade*=faraway?smoothstep(8.,17.,d)*(1.-smoothstep(29.,41.,d)):(1.-smoothstep(10.,17.48,d));
    fade*=1.-smoothstep(-2.,.102,coverDist);
    fade*=step(choice,snow?.58:rain);
    vec3 e=local-lamp;
    float f=dot(e,forward);
    float radial=length(e-forward*f);
    float headlight=smoothstep(.0,4.,f)*(1.-smoothstep(17.,56.,f))*
        (1.-smoothstep(.2,1.48+max(f,0.)*.29,radial));
    float evening=km_weather.z;
    float value=snow?.916:.831;
    vec3 light=vec3(.862,.917,1.)*value*(1.-.946*evening);
    float glint=.326+.537*seed.g+pow(seed.b,14.)*2.7;
    vec3 shine=vec3(.0);
    if(fade>.0&&dot(local,INV_VIEW_MATRIX[2].xyz)<.419){
        shine=catch_light(local+CAMERA_POSITION_WORLD,-local/max(.03,d));
    }
    shine+=vec3(1.,.902,.814)*headlight*(.61+1.35*evening);
    light+=shine*glint*(snow?.69:.719);
    light+=vec3(.709,.764,1.)*km_motion.w*.643;
    vec3 position=mat3(VIEW_MATRIX)*local;
    vec3 velocity=mat3(VIEW_MATRIX)*vrel;
    vec3 sight=position/max(d,.01);
    vec2 axis=(velocity-sight*dot(velocity,sight)).xy;
    float len=length(axis);
    vec2 a=len>.001?axis/len:vec2(0.,-1.);
    vec2 b=vec2(-a.y,a.x);
    float halfpx=max(.00013,.92/(VIEWPORT_SIZE.y*abs(PROJECTION_MATRIX[1][1])));
    float radius=snow?mix(.0044,.022,seed.g):mix(.0018,.0047,seed.g);
    float span=max(d*halfpx*(snow?1.77:1.191),radius);
    float opacity=clamp(radius/span,.419,1.);
    float movie=snow?.0012:.00197;
    float half_length=span+len*movie*(.56+.83*seed.b);
    float k=snow?.79:.206+.264*rain;
    if(!snow)k*=.174+.763*smoothstep(3.2,12.,d);
    k*=1.-shower.z*.348;
    illumination=vec4(light,opacity*k*fade*(.56+.74*COLOR.a));
    vec2 uv=UV*2.-1.;
    position.xy+=(a*uv.y*half_length+b*uv.x*span);
    VERTEX=fade<.0001?vec3(.0,.0,1.):position;
}
void fragment(){
    vec2 uv=UV*2.-1.;
    float profile=exp(-uv.x*uv.x*3.23-uv.y*uv.y*(shower.y>.1?2.36:1.21));
    ALBEDO=illumination.rgb;
    ALPHA=illumination.a*profile;
}
