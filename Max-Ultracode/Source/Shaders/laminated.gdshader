shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_never, cull_back;
uniform sampler2D screen : hint_screen_texture,filter_linear,repeat_disable;
uniform sampler2D patina : repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D dust : repeat_enable,filter_linear_mipmap;
uniform sampler2D interior : source_color,repeat_disable,filter_linear;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
global uniform vec4 km_sun;
uniform vec3 virtual_eye;
uniform mat3 ref_axes;
uniform float gain=1.;
uniform vec2 metres;
uniform float speed=0.;
uniform vec4 wear=vec4(0.);
uniform float wet_clock=0.;
uniform float damage=0.;
varying vec3 local;
void vertex(){local=VERTEX;}
#include "res://Shaders/waterfilm.gdshaderinc"
uniform vec3 pivot_l;
uniform vec3 pivot_r;
uniform mat3 to_sheet;
uniform vec3 viewpoint;
uniform vec4 delivery;

// Each pivot is defined by the rigid mesh, not a U coordinate on the tapered
// glass. Intersect the driver's sight ray with the plane of the rubber lip.
vec4 wipe_age(vec3 pivot){
    vec3 e=to_sheet*(viewpoint-pivot);
    vec3 p=to_sheet*(local-pivot);
    vec2 d=mix(e.xy,p.xy,(e.z-.063)/max(.01,e.z-p.z));
    float r=length(d);
    float phi=atan(d.y,-d.x)-asin(clamp((.046-.005*r)/max(.03,r),0.,.998));
    float lane=smoothstep(.058,.071,r)*(1.-smoothstep(.998,1.006,r));
    float mask=lane*smoothstep(.037,.053,phi)*(1.-smoothstep(1.548,1.562,phi));
    float first=acos(1.-2.*clamp((phi-.049)/1.505,0.,1.))/TAU;
    float age=min(fract(wear.y-first),fract(wear.y+first))/max(.48,delivery.y)+wear.z;
    float turn=wear.y<.5?1.:-1.;
    float gap=(phi-wear.w)*r*turn;
    // The thin irregular edge follows the leading side and changes side at reversal.
    vec3 n=texture(dust,vec2(r*2.7,.06*wet_clock+phi*.31)).rgb;
    float speed_term=abs(sin(wear.y*TAU));
    float wave=.0064+.014*n.r*n.r+.0015*speed_term;
    float channel=(gap-wave)/(.0021+.0041*n.g);
    float ridge=lane*(1.-smoothstep(.18,1.,abs(channel)))*speed_term*delivery.y;
    ridge*=.44+.56*smoothstep(.35,.598,n.g);
    return vec4(mask,mix(4.,age,mask),r,ridge);
}
void fragment(){
    vec2 uv=UV;
    vec3 dusts=texture(dust,uv*vec2(1.43,.843)).rgb;
    vec3 marks=texture(patina,uv).rgb;
    float rain=wear.x;
    vec4 left=wipe_age(pivot_l);
    vec4 right=wipe_age(pivot_r);
    vec4 aperture=left.y<right.y?left:right;
    float mask=max(left.x,right.x);
    float until=aperture.y;
    float radius=aperture.z;
    // Water can refill a swept sector only while rain is actually arriving.
    // Previously washed areas remain clearer in a tunnel and after a shower.
    float refill=(.79+.427*speed)*smoothstep(.025,.691,until)*delivery.x;
    float activity=mix(rain,min(rain,.044*rain+refill),mask);
    float edge=max(1.-smoothstep(0.,.04,min(uv.x,1.-uv.x)),1.-smoothstep(0.,.088,min(uv.y,1.-uv.y)));
    vec2 coord=vec2(local.x,-local.y);
    float fine=texture(dust,vec2(radius*.933,.04*uv.y)).b;
    float track=.5+.5*sin(radius*1987.+1.9*fine);
    track*=1.-smoothstep(1.1,4.7,fwidth(radius)*1987.);
    float swept=exp(-until*3.47)*mask;
    float sheen=(.63+.21*fine+.23*track)*swept*rain;
    float arc=marks.g*(.24+.92*sheen)+mask*(.026+.089*fine+.087*track);
    float edgeLine=rain*(right.w+left.w);
    vec4 drop=vec4(0.);
    if(rain>.003){
        drop=condensation(coord+vec2(.129,.021),activity,wet_clock,52.,0.,0.);
        drop+=condensation(coord+vec2(.019,.094),activity,wet_clock,94.,0.,-.16)*.80;
        drop+=condensation(coord,activity*.858,wet_clock,33.,1.,-.172)*1.12;
        drop+=condensation(coord-vec2(.617,.127),activity,wet_clock,154.,1.,.139)*.481;
    }
    drop.xy+=vec2(.276,-.321)*edgeLine;
    drop.z+=.635*edgeLine;
    drop.w+=edgeLine*(.035+.492*pow(dusts.g,2.));
    vec3 beam=km_sun.xyz;
    vec3 sight=normalize((INV_VIEW_MATRIX*vec4(-VIEW,0.)).xyz);
    float glare=pow(max(0.,dot(beam,sight)),7.)*km_sun.w*.26;
    float crack=marks.b*smoothstep(.022,.29,damage);
    vec2 shift=drop.xy*vec2(.0127,.0226);
    shift+=(dusts.gb-.5)*.022*crack+(dusts.rg-.5)*(.00024+.001*sheen);
    vec3 view=texture(screen,clamp(SCREEN_UV+shift,vec2(.0001),vec2(.9999))).rgb;
    float spray=smoothstep(.771,.95,dusts.g)*(.013+.32*edge);
    float tint=1.-smoothstep(.062,.065,uv.y);
    float dots=1.-smoothstep(.34,.48,length(fract(uv*vec2(527.,251.))-.5));
    float band=mix(.38,1.,smoothstep(.035,.136,uv.y));
    view*=mix(vec3(.943,.975,.967),vec3(.185,.326,.383),tint*.811);
    view*=1.-dots*.612*(1.-band);
    // A real low resolution render of the dash, seen through the mirrored eye.
    vec3 refv=transpose(ref_axes)*(local-virtual_eye);
    vec2 uv2=.5+vec2(.4,-.8)*refv.xy/max(-refv.z,.001);
    vec4 mirror=texture(interior,uv2);
    view+=mirror.rgb*mirror.a*gain*(.072+.081*(1.-dot(VIEW,NORMAL)))*smoothstep(.01,.21,uv2.y);
    float stain=min(.71,marks.r*.74+spray+.071*arc);
    view=mix(view,vec3(.18,.144,.085)*(.11+.68*km_sun.w),stain);
    view+=vec3(.94,.784,.57)*glare*(.22*arc+spray+.17*pow(dusts.r,4.)+marks.r);
    float lit=(1.-km_weather.z*.921)*(1.-.762*delivery.z);
    view+=vec3(.73,.82,.96)*(lit+.81*km_motion.w)*(.018*sheen+.003*rain*track);
    view=glasswater(view,drop,lit,km_motion.w,glare);
    view=mix(view,vec3(.86,.91,.94)*(.61+km_sun.w*.34),crack*.96);
    ALBEDO=max(view,vec3(0.));
    ALPHA=.9995;
}
