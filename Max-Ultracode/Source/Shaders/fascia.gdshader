shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D ink : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D slurry : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D dirt : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D drops : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wear : filter_linear_mipmap_anisotropic,repeat_enable;
uniform bool stencil=false;
#include "res://Shaders/rearpass.gdshaderinc"
global uniform vec4 km_motion;
global uniform vec4 km_weather;
varying vec3 loc;
varying vec3 vx;
varying vec3 vy;
void vertex(){
    loc=VERTEX;
    vx=mat3(MODELVIEW_MATRIX)*normalize(cross(abs(NORMAL.y)<.953?vec3(.0,1.,.0):vec3(.0,.0,1.),NORMAL));
    vy=mat3(MODELVIEW_MATRIX)*vec3(.0,1.,.0);
}
void fragment(){
    vec2 h=vec2(loc.x+loc.z*.693,-loc.y);
    vec3 abrasion=texture(wear,h*vec2(1.079,.821)).rgb;
    vec3 film=texture(drops,h*1.35).rgb;
    vec3 wide=texture(dirt,h*vec2(2.33,.508)).rgb;
    vec3 drift=texture(dirt,h*vec2(4.26,.381)).rgb;
    vec3 fine=texture(dirt,h*7.31).rgb;
    float apparent=1.-smoothstep(.68,1.35,max(fwidth(h.x),fwidth(h.y))*137.);
    float salt=texture(slurry,vec2(loc.x*.711+loc.z*.0933+.552,clamp(.897-(loc.y-1.36)*.318,.002,.999))).r;
    float grit=texture(slurry,vec2(-h.x*1.074+.341,clamp(.791-(loc.y-1.32)*.292,.002,.999))).r;
    float spray=clamp(sqrt(salt)*.83+grit*.941,0.,.99);
    float trails=smoothstep(.454,.812,.604*abrasion.g+.216*drift.r+.156*wide.b+.129*fine.g);
    float freckles=smoothstep(.709,.856,fine.b+.26*(wide.g-.42)+.132*abrasion.r);
    float row=1.-smoothstep(1.163,2.657,loc.y+.33*(wide.r-.52));
    float rain=km_weather.w;
    float bead=film.b*rain;
    float damp=km_weather.x;
    float grime=.078+.145*trails+.082*drift.g+.279*row*wide.g+.296*freckles;
    float cut=smoothstep(.516,.716,abrasion.b+.216*(fine.b-.27)+.102*drift.g);
    vec3 color=pow(COLOR.rgb,vec3(2.2));
    float paper=stencil?1.:0.;
    if(stencil){
        vec4 paint=texture(ink,UV);
        color*=paint.rgb;
        ALPHA=paint.a*(1.-cut*freckles);
        ALPHA_SCISSOR_THRESHOLD=.361;
    }
    vec3 silt=vec3(.139,.084,.043)*(.316+.53*fine.b+.496*wide.g);
    color=mix(color,silt,clamp(grime*(1.-.33*damp),0.,.76));
    color=mix(color,silt*.65,spray);
    color=mix(color,vec3(.529,.511,.454),cut*(.31+.25*paper));
    color*=.893+.132*fine.g;
    bool tape=COLOR.r>.355&&COLOR.r>COLOR.g*1.23;
    float cell=fract(h.x*154.-float(mod(floor(h.y*173.),2.))*.5);
    float facet=abs(cell-.5)+abs(fract(h.y*173.)-.5);
    float spot=pow(max(.0,dot(NORMAL,VIEW)),17.)*.35;
    ALBEDO=color*(.72+.28*COLOR.a);
    if(tape){
        ALBEDO*=1.+apparent*(.42-facet)*.334;
        vec3 p=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
        float back=escort(p,mat3(INV_VIEW_MATRIX)*NORMAL,mat3(INV_VIEW_MATRIX)*VIEW);
        float dark=max(km_weather.z,km_motion.z);
        float gain=back*(.249+1.94*dark);
        EMISSION=color*(gain*(1.-grime*.265)+(.031+spot*.139)*dark);
    }
    AO=COLOR.a;
    AO_LIGHT_AFFECT=.143;
    SPECULAR=.411+.054*bead;
    METALLIC=.193*(1.-grime+cut*.4)*(1.-paper*.79);
    ROUGHNESS=clamp(.428+.252*grime+.295*spray-.186*damp-.268*bead+.067*(fine.r-.5),.107,.883);
    vec2 bump=.044*(fine.rg-.5)+.1*(abrasion.rg-.5)+.718*rain*(film.rg-.5);
    bump+=apparent*.088*vec2(sin(h.x*2367.),cos(h.y*2099.))*(spray+(tape?1.:0.));
    NORMAL=normalize(NORMAL+vx*bump.x+vy*bump.y);
}
