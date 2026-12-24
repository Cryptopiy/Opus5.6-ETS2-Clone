shader_type spatial;
render_mode cull_disabled,depth_prepass_alpha;
uniform sampler2D dust : filter_linear_mipmap,repeat_enable;
uniform sampler2D beads : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D safety : filter_linear_mipmap,repeat_disable;
uniform vec4 wear=vec4(.0,.0,4.,.049);
global uniform vec4 km_weather;
global uniform vec4 km_motion;
uniform float damage=0.;
uniform sampler2D reflected : filter_linear,repeat_disable;
uniform mat3 ref_axis;
uniform vec2 ref_extent;
uniform float glint=0.;
uniform sampler2D side_image : filter_linear,repeat_disable;
uniform mat3 side_axis;
uniform vec2 side_extent;
uniform float side_gain=0.;
varying vec3 pos;
varying float front;
varying vec3 dx;
varying vec3 dy;
void vertex(){
    pos=VERTEX;
    front=step(.49,-NORMAL.z);
    dx=mat3(MODELVIEW_MATRIX)*vec3(front,.0,1.-front);
    dy=mat3(MODELVIEW_MATRIX)*vec3(.0,1.,.0);
}
// Both inside and outside glass use the last crossing angle of the real blades.
vec2 swept(vec2 uv){
    float hinge=uv.x<.456?.448:.934;
    vec2 pivot=(uv-vec2(hinge,.006))*vec2(2.26,1.097);
    float radius=length(pivot);
    float phi=atan(pivot.y,-pivot.x)-(.046-.005*radius)/max(.05,radius);
    float mask=smoothstep(.056,.068,radius)*(1.-smoothstep(1.000,1.009,radius));
    mask*=smoothstep(.035,.056,phi)*(1.-smoothstep(1.531,1.56,phi));
    float aim=clamp((phi-.049)/1.505,0.,1.);
    float first=acos(1.-2.*aim)/TAU;
    float age=min(fract(wear.y-first),fract(wear.y+first))+wear.z;
    float water=mix(1.,.089+.911*smoothstep(.02,1.52,age),mask);
    float arc=sin(radius*1184.)*(1.-smoothstep(.85,3.8,fwidth(radius)*1184.));
    return vec2(water,mask*(.55+.45*arc));
}
void fragment(){
    vec2 uv=vec2(pos.x+pos.z*.111,-pos.y);
    if(front<.5)uv.x=pos.z;
    vec3 n=texture(dust,uv*1.9).rgb;
    float rain=max(wear.x,km_weather.w*.357);
    vec2 w=front>.5?swept(UV):vec2(1.,0.);
    vec3 water=texture(beads,uv*1.285).rgb;
    vec3 drops=texture(beads,uv*.8+vec2(.03*sin(km_motion.x*.81),-.09*km_motion.x)).rgb;
    float bug=smoothstep(.746,.842,n.b+.095*(n.g-.5))*smoothstep(.41,.69,n.r)*(1.-.81*w.y);
    vec3 stain=mix(vec3(.015,.033,.036),vec3(.26,.205,.135),bug);
    vec2 st=vec2(1.-UV.x,UV.y);
    vec3 marks=texture(safety,st).rgb;
    float split=smoothstep(.04,.31,damage)*max(marks.b,texture(safety,vec2(UV.x,1.-UV.y)).b*.81);
    float lens=rain*w.x*(water.b+.54*drops.b);
    vec2 delta=(water.rg-.5+.45*(drops.rg-.5))*w.x*rain;
    float extra=front*marks.g*.073;
    float fresnel=pow(1.-clamp(abs(dot(NORMAL,VIEW)),.0,1.),3.);
    ALBEDO=mix(stain,vec3(.69,.75,.80),split);
    ROUGHNESS=clamp(.104+.021*n.g+.48*bug+.058*rain+.473*split-.064*lens,.051,.907);
    SPECULAR=.438;
    METALLIC=.075;
    NORMAL=normalize(NORMAL+.009*(n-.5)*rain+dx*delta.x-dy*delta.y);
    float alpha=.381+.053*front+.24*fresnel+.196*bug+.44*split+extra+.324*lens+.035*rain*(1.-w.y);
    float dusk=smoothstep(.467,.98,km_weather.z);
    float dim=min(1.,dusk+.81*km_motion.z);
    float shimmer=1.+dim*3.48;
    vec3 surface_reflection=vec3(.0);
    if(front>.48&&glint>0.){
        vec3 ray=transpose(ref_axis)*mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
        vec2 sample_uv=.5+ref_extent*ray.xy/max(.01,-ray.z);
        vec2 att=smoothstep(vec2(0.),vec2(.115),.5-abs(sample_uv-.5));
        float amount=att.x*att.y*step(.01,-ray.z)*glint*(1.-.94*split);
        vec3 colour=texture(reflected,sample_uv).rgb;
        colour*=1./(1.+.416*max(.0,dot(colour,vec3(.3,.6,.1))-.78));
        float luma=dot(colour,vec3(.299,.587,.114));
        float boost=mix(shimmer,1.+dim*.41,smoothstep(.031,.511,luma));
        surface_reflection=boost*colour*vec3(.271,.309,.321)*amount*mix(.575,1.45,fresnel)*(1.-.26*rain);
        alpha+=amount*(.059+.093*fresnel+.054*rain);
    }
    if(front<.5&&side_gain*pos.x>0.){
        vec3 ray=transpose(side_axis)*mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
        vec2 sample_uv=.5+side_extent*ray.xy/max(.01,-ray.z);
        vec2 att=smoothstep(vec2(0.),vec2(.169),.5-abs(sample_uv-.5));
        float amount=att.x*att.y*step(.01,-ray.z)*abs(side_gain)*(1.-.91*split);
        vec3 colour=texture(side_image,sample_uv).rgb;
        colour*=1./(1.+.624*max(.0,dot(colour,vec3(.3,.6,.1))-.61));
        float luma=dot(colour,vec3(.299,.587,.114));
        float boost=mix(shimmer,1.+dim*.36,smoothstep(.025,.43,luma));
        surface_reflection=boost*colour*vec3(.243,.295,.316)*amount*mix(.526,1.31,fresnel)*(1.-.26*rain);
        alpha+=amount*(.044+.099*fresnel+.037*rain);
    }
    // Residual blue scattering in the laminate and dashboard luminance.
    vec3 diffuse=vec3(.00116,.00211,.00376)*dusk*(1.-km_motion.z);
    diffuse*=.437+.573*UV.y+.534*fresnel+.317*lens;
    EMISSION=surface_reflection+diffuse*(1.-.78*split);
    ALPHA=clamp(alpha-.037*dim,.229,.951);
}
