shader_type spatial;
render_mode unshaded,skip_vertex_transform,blend_add,depth_draw_never,depth_test_disabled,cull_disabled,shadows_disabled,fog_disabled;
#include "res://Shaders/waterlight.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
uniform sampler2D distance_buffer:hint_depth_texture,filter_nearest,repeat_disable;
uniform sampler2D fine:filter_linear_mipmap,repeat_enable;
varying flat vec3 source;
varying flat vec3 luminous;
varying flat float radius;
varying flat float height;

void vertex(){
    int n=clamp(INSTANCE_ID,0,13);
    source=pools[n].xyz-CAMERA_POSITION_WORLD;
    luminous=bulbs[n].rgb;
    float reach=inversesqrt(max(.0001,pools[n].w));
    bool down=bulbs[n].w<-.5;
    bool beacon=bulbs[n].w==.0&&bulbs[n].b>1.3;
    height=down?clamp(reach*.49,3.8,16.):.0;
    radius=down?height*.572:2.86;
    vec3 ctr=source-vec3(.0,height*.442,.0);
    vec3 p=mat3(VIEW_MATRIX)*ctr;
    float sphere=max(radius,.6*height);
    vec4 projected=PROJECTION_MATRIX*vec4(p,1.);
    vec2 side=2.*UV-1.;
    vec2 scale=abs(vec2(PROJECTION_MATRIX[0][0],PROJECTION_MATRIX[1][1]));
    vec2 clip=side;
    if(-p.z>sphere*1.216){
        vec2 st=projected.xy/projected.w;
        vec2 size=sphere*(scale+abs(st))/(-p.z-sphere);
        clip=clamp(st+side*size,vec2(-1.),vec2(1.));
    }
    if(!down&&!beacon||p.z>sphere||length(luminous)<.077)clip=vec2(3.);
    POSITION=vec4(clip,.5,1.);
}
// Integrate around the closest approach to each luminaire. The opaque depth
// clips the two ends of the chord independently when a vehicle passes through.
void fragment(){
    vec2 xy=2.*SCREEN_UV-1.;
    float depth=textureLod(distance_buffer,SCREEN_UV,.0).r;
    vec4 pos=INV_PROJECTION_MATRIX*vec4(xy,depth,1.);
    vec3 ray=mat3(INV_VIEW_MATRIX)*normalize(pos.xyz);
    float scene_depth=length(pos.xyz)/max(.00001,pos.w);
    vec3 centre=source-vec3(.0,height*.442,.0);
    float along=dot(ray,centre);
    float r=max(radius,.605*height);
    float delta=along*along+r*r-dot(centre,centre);
    if(delta<.0)discard;
    float half_chord=sqrt(delta);
    float from=max(.16,along-half_chord);
    float to=min(scene_depth,along+half_chord);
    if(to<from)discard;
    float width=to-from;
    float d=clamp(dot(source,ray),from,to);
    vec3 dx=ray*d-source;
    float d2=dot(dx,dx);
    float a=inversesqrt(.589+d2);
    float arc=atan((to-d)*a)-atan((from-d)*a);
    float power=a*arc;
    float falloff=smoothstep(.03,1.,half_chord/r);
    float t=.5*(from+to);
    float wet=km_weather.w;
    float forward=clamp(dot(ray,normalize(source)),.0,1.);
    vec3 sample_pos=CAMERA_POSITION_WORLD+ray*mix(t,d,.624);
    vec2 cell=sample_pos.xz+sample_pos.y*vec2(.623,-.212);
    vec3 noise=texture(fine,cell*.21+vec2(-.327,.271)*km_motion.x).rgb;
    float billow=.593+.46*noise.x+.348*noise.g;
    if(height>.0){
        float below=source.y-ray.y*t;
        float gate=smoothstep(-.86,.52,below)*(1.-smoothstep(.496,1.08,below/height));
        float radial=length(source.xz-ray.xz*t);
        gate*=1.-smoothstep(.26,1.096,radial/(.981+max(.0,below)*1.336));
        power*=gate*(.0038+.0049*pow(forward,19.));
    }else{
        power*=.0125;
    }
    ALBEDO=luminous*power*billow*falloff*wet*(.172+.828*wet);
    ALPHA=1.;
}
