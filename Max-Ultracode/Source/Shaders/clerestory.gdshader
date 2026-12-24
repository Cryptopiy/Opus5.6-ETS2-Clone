shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,blend_mix,depth_draw_never;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D beads:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D body:repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 world;
// The sash is open to the room behind it. Keep the low-emissivity coating largely
// transparent at night so that real fluorescent tubes move behind the jambs.
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec2 p=vec2(dot(world.xz,vec2(.73,.97)),-world.y);
    vec3 n=texture(noise_tex,p*vec2(1.43,.94)).rgb;
    vec3 v=texture(beads,p*vec2(1.81,1.93)).rgb;
    vec3 mineral=texture(body,p*.725).rgb;
    vec3 run=texture(noise_tex,p*vec2(6.6,.33)).rgb;
    float night=km_weather.z;
    float wet=km_weather.x;
    float dot_eye=clamp(dot(NORMAL,VIEW),0.,1.);
    float edge=pow(1.-dot_eye,2.7);
    vec2 clip=abs(UV-.5)*2.;
    float seal=smoothstep(.72,1.03,max(clip.x,clip.y));
    float speck=smoothstep(.618,.87,mineral.g+.391*(n.b-.5));
    float drip=.096+smoothstep(.607,.832,run.r*.67+.5*run.g)*.43;
    float stain=.421*seal*(.78+.59*(n.g-.5))+.37*speck+drip;
    vec2 wave=(mineral.rb-.5)*.094+(v.rg-.5)*v.b*wet*.523+.022*(n.rg-.5);
    float variation=.81+.35*COLOR.g+.249*(n.g-.5);
    vec3 soft=vec3(.078,.132,.147)*variation;
    ALBEDO=mix(soft,vec3(.303,.278,.219),stain*.491)*(.74+.26*COLOR.r);
    NORMAL=normalize(NORMAL+vec3(wave,0.));
    ROUGHNESS=clamp(.238+.091*(n.b-.5)+.403*stain-.104*wet,.105,.63);
    METALLIC=.283;
    SPECULAR=.748;
    float haze=smoothstep(.05,.81,night+.22*km_weather.w);
    vec2 edge_uv=abs(UV-.5)*2.;
    float fill=smoothstep(.26,.86,night+.294*km_weather.w);
    float lacquer=1.-smoothstep(.79,1.,max(edge_uv.x,edge_uv.y));
    EMISSION=mix(vec3(.028,.036,.038),vec3(.016,.017,.025),haze)*(.461+.913*stain);
    EMISSION+=vec3(.011,.005,.0015)*fill*lacquer;
    ALPHA=clamp(.49+stain*.327+edge*.368-haze*.246+.08*(COLOR.r-.55),.14,.91);
}
