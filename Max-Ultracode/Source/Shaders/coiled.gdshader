shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D dust: filter_linear_mipmap,repeat_enable;
uniform mat4 load_to_cab;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
varying vec3 loc;

// Section of a U with a straight lead and a filleted bottom. Measure travel along
// these pieces, keeping the pitch even when the headboard is close to the cab.
vec3 line_at(float s,vec3 p,vec3 q,float id,float sag,float radius,vec3 v,out vec3 roll){
    float t=clamp((s-.067)/.866,.0,1.);
    vec3 inboard=load_to_cab[2].xyz;
    vec3 tangent0=vec3(.0,.0,1.);
    vec3 start=p+tangent0*.041+v*.046;
    vec3 end=q-.041*inboard+v*.046;
    vec3 base=end-start;
    float half_width=max(length(base)*.5,.018);
    vec3 run=normalize(base+vec3(.0,.0,.0001));
    float arc=min(half_width,sag);
    float drop=sag-arc;
    float cross_len=half_width-arc;
    float half_run=arc*PI*.5+drop+cross_len;
    float travel=2.*min(t,1.-t)*half_run;
    float angle=clamp((travel-drop)/arc,0.,PI*.5);
    float x=arc*(1.-cos(angle))+max(.0,travel-drop-arc*PI*.5);
    float y=min(travel,drop)+arc*sin(angle);
    float approach=t<.5?1.:-1.;
    vec3 center=mix(start,end,t<.5?.5*x/half_width:1.-.5*x/half_width)+y*v;
    vec3 tangent=normalize(run*sin(angle)+approach*v*cos(angle));
    vec3 guide=normalize(cross(run,v)+vec3(.00001,.0,.0));
    vec3 across=normalize(cross(guide,tangent));
    float phase=TAU*t*10.+.5*PI+1.317*id*sin(PI*t);
    float section=smoothstep(.018,.135,min(t,1.-t));
    vec3 twist=across*cos(phase)+guide*sin(phase);
    center+=min(radius,arc*.479)*section*twist;
    float a=clamp(min(s,1.-s)/.067,0.,1.);
    if(s<.067)center=p+tangent0*(.041*(2.-a)*a)+v*(.046*a*a);
    if(s>.933)center=q-inboard*(.041*(2.-a)*a)+v*(.046*a*a);
    roll=twist;
    return center;
}
void vertex(){
    vec3 p=VERTEX;
    float id=p.x/.224+1.;
    vec3 q=(load_to_cab*vec4(p.x,UV2.x,UV2.y,1.)).xyz;
    float space=length(q-p);
    float slack=.396-.043*id+.086*max(.0,.51-space);
    float sag=clamp(slack-.143*(space-.52),.145,.53);
    vec3 slope=normalize(vec3(.032*sin(km_motion.x*3.41+id*.47),-1.,.017*cos(km_motion.x*2.35+id)));
    float radius=clamp(space*.161,.036,.056);
    float s=UV.x;
    vec3 guide;
    vec3 unused;
    vec3 core=line_at(s,p,q,id,sag,radius,slope,guide);
    vec3 ahead=line_at(min(1.,s+.00068),p,q,id,sag,radius,slope,unused);
    vec3 behind=line_at(max(.0,s-.00068),p,q,id,sag,radius,slope,unused);
    vec3 t=normalize(ahead-behind+vec3(0.,0.,.0000003));
    vec3 u=normalize(cross(t,guide));
    vec3 w=cross(t,u);
    NORMAL=cos(UV.y)*u+sin(UV.y)*w;
    VERTEX=core+NORMAL*(id>1.5?.0125:.0108);
    loc=VERTEX;
}
void fragment(){
    vec3 n=texture(dust,loc.xy*vec2(4.,2.)+loc.z*3.13).rgb;
    float mud=smoothstep(.564,.972,n.g+.18*n.r);
    ALBEDO=mix(pow(COLOR.rgb,vec3(2.2)),vec3(.172,.127,.084),mud*.286);
    ROUGHNESS=.354+.2*mud+.088*n.g-.116*km_weather.w;
    SPECULAR=.416;
    CLEARCOAT=.193+.23*km_weather.w;
    CLEARCOAT_ROUGHNESS=.28;
    AO=.649;
}
