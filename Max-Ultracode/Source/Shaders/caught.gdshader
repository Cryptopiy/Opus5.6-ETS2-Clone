shader_type spatial;
render_mode unshaded,skip_vertex_transform,blend_add,depth_draw_never,cull_disabled,shadows_disabled,fog_disabled;
#include "res://Shaders/waterlight.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
global uniform vec4 km_lamps;
global uniform vec4 km_front;
uniform vec4 cover;
uniform vec3 movement;
uniform float cockpit;
varying vec3 glow;

void vertex(){
    // One instance per actual luminaire. Drops remain in world space with
    // stable fall speeds, crossing into and out of the lit volumes.
    int id=INSTANCE_ID;
    bool main_lamp=id==pool_count;
    int index=clamp(id,0,13);
    vec3 lamp=main_lamp?km_lamps.xyz:pools[index].xyz;
    vec3 axis=main_lamp?km_front.xyz:pool_aim[index].xyz;
    float kind=main_lamp?1.:bulbs[index].w;
    vec3 color=main_lamp?vec3(3.2,2.947,2.5)*km_lamps.w:bulbs[index].rgb;
    float radius=main_lamp?29.:inversesqrt(max(.00001,pools[index].w));
    bool down=kind<-.5;
    bool auto_beam=kind>.5;
    float spread=down?clamp(radius*.38,5.,12.):auto_beam?9.8:clamp(radius*.81,3.8,9.3);
    vec3 volume=auto_beam?vec3(19.2,6.6,19.2):down?vec3(spread*.994,spread*1.718,spread*.994):vec3(spread*1.47,spread*1.11,spread*1.47);
    vec3 centre=lamp+(auto_beam?axis*7.9:down?vec3(.0,-spread*.513,.0):vec3(.0));
    vec3 speed=vec3(3.074*km_motion.y,-13.351-.5*km_weather.w,-1.284*km_motion.y);
    speed*=.745+.57*COLOR.b;
    vec3 step_t=speed*km_motion.x;
    vec3 seed=VERTEX+(auto_beam?vec3(.377,.0,.0):down?vec3(.0,.713,.107):vec3(.0));
    vec3 delta=(fract(seed+(step_t-centre)/volume+.5)-.5);
    vec3 point=centre+volume*delta;
    vec3 to_drop=point-lamp;
    vec3 local=point-CAMERA_POSITION_WORLD;
    vec3 pos=mat3(VIEW_MATRIX)*local;
    float d=length(pos);
    float gate=1.-smoothstep(.341,.5,max(abs(delta.z),max(abs(delta.x),abs(delta.y))));
    float fog=dot(local,cover.xyz)+cover.w;
    float weather=km_weather.w;
    gate*=step(COLOR.g,weather*weather*.759+.241*weather)*(1.-smoothstep(-2.,-.092,fog));
    gate*=smoothstep(.51+cockpit*1.47,2.4+cockpit*1.37,d)*(1.-smoothstep(52.,82.,d));
    gate*=smoothstep(.2,1.3,-pos.z);
    float f=length(to_drop);
    float phase=max(.0,dot(-local,to_drop)/max(.001,f*d));
    float lobe=.459+.75*phase+1.012*pow(phase,10.);
    float gain=.0;
    if(auto_beam){
        float along=dot(to_drop,axis);
        vec3 h=to_drop-axis*along;
        h.y=(h.y+along*.066)*1.71;
        float aperture=1.338+.207*max(.0,along);
        float coverage=1.-smoothstep(.135,1.,dot(h,h)/(aperture*aperture));
        gain=coverage*smoothstep(-.141,1.73,along)*1.23/(1.+.031*f*f);
        gain*=mix(1.,.127,cockpit);
    }else if(down){
        float below=1.-smoothstep(.113,1.22,to_drop.y);
        float l=clamp(-to_drop.y/max(.01,f),.0,1.);
        float slope=1.-smoothstep(.0,.484,length(delta.xz));
        float bottom=1.-smoothstep(spread*.364,spread*1.216,-to_drop.y);
        gain=below*(.148+.742*l)/(1.+.152*f*f);
        gain*=sqrt(max(.0,slope*bottom));
    }else{
        gain=.63/(1.+f*f*.477);
    }
    vec3 vrel=mat3(VIEW_MATRIX)*(speed-movement);
    vec3 sight=pos/max(.01,d);
    vec2 shift=(vrel-sight*dot(vrel,sight)).xy;
    float speed_on_screen=length(shift);
    vec2 dir=speed_on_screen<.003?vec2(0.,1.):shift/speed_on_screen;
    vec2 crossway=vec2(-dir.y,dir.x);
    float mpp=.5*max(.00001,d*2./(VIEWPORT_SIZE.y*abs(PROJECTION_MATRIX[1][1])));
    float half_thick=max(.0013+.0017*COLOR.b,(down?1.926:1.235)*mpp);
    float half_length=half_thick+(down?.00371:auto_beam?.00204:.00181)*speed_on_screen*(.29+.776*COLOR.r);
    float attenuation=min(1.,.0138/half_thick);
    float spark=.296+.623*COLOR.a+pow(COLOR.r,10.)*.876;
    float brightness=down?.347:auto_beam?.318:.145;
    float halo=down?(.80+.49*smoothstep(-.26,.604,-to_drop.y/max(.064,f))):1.;
    glow=clamp(color*(gain*lobe*spark*gate*attenuation*brightness*halo),.0,12.);
    if(down)glow/=1.+2.83*glow;
    if(auto_beam)glow/=1.+.94*glow;
    if(!auto_beam&&!down)glow/=1.+3.*glow;
    vec2 corner=UV*2.-1.;
    pos.xy+=corner.y*dir*half_length+corner.x*crossway*half_thick;
    VERTEX=gate*gain<.00058?vec3(.0,.0,1.):pos;
}
void fragment(){
    vec2 p=UV*2.-1.;
    float profile=exp(-3.416*p.x*p.x-1.602*p.y*p.y);
    ALBEDO=any(isnan(glow))||any(isinf(glow))?vec3(.0):clamp(glow,.0,1.2);
    ALPHA=profile;
}
