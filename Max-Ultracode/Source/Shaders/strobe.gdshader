shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
uniform float run=0.;
uniform sampler2D flecks:filter_linear_mipmap,repeat_enable;
varying vec3 loc;
varying vec3 n;
void vertex(){loc=VERTEX;n=NORMAL;}
void fragment(){
    vec3 dir=transpose(mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX))*VIEW;
    float phase=13.8*km_motion.x+4.43*sign(loc.x);
    vec3 axis=vec3(sin(phase),.0,cos(phase));
    float cone=clamp(dot(axis,dir),.0,1.);
    float shell=dot(n,axis);
    float sweep=pow(cone,11.)*smoothstep(.0,.94,shell);
    vec2 side=loc.xz+loc.y*vec2(.884,.67);
    float ringCoord=loc.y*992.;
    float rib=sin(ringCoord)*(1.-smoothstep(.72,4.,fwidth(ringCoord)));
    float facet=sin(TAU*UV.x*48.)*(1.-smoothstep(.14,.41,fwidth(UV.x)*48.));
    float film=texture(flecks,side*3.1).b;
    ALBEDO=mix(vec3(.384,.074,.006),vec3(.946,.287,.022),.68+.058*rib+.081*facet);
    float energy=(.033+.265*max(.0,shell)+.44*pow(cone,5.)+sweep*8.15)*run;
    EMISSION=energy*vec3(1.,.419,.045)*(.957+.074*rib+.067*facet);
    ROUGHNESS=.117+.042*film;
    METALLIC=.3;
    CLEARCOAT=.65;
    CLEARCOAT_ROUGHNESS=.084;
    vec3 top=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*vec3(.0,1.,.0);
    NORMAL=normalize(NORMAL+.087*rib*top+.052*facet*cross(top,NORMAL));
    ALPHA=.62+.139*run+.123*film;
}
