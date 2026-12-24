uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D dirt_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D roll : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D film : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grime : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D spray : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float airflow = .0;
#include "res://Shaders/rearpass.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
varying vec3 p;
varying vec3 front;
varying vec3 down;
#ifdef WRECK
varying float fray;
#endif
void vertex(){
#ifdef WRECK
    p=CUSTOM0.xyz;fray=CUSTOM0.w;
#else
    p=VERTEX;
    float t=km_motion.x;
    float y=UV2.y;
    float edge=smoothstep(.0,.017,min(UV2.x,1.-UV2.x));
    float flex=.0014*km_motion.y+.011*airflow;
    float force=smoothstep(.145,.327,y)*(1.-smoothstep(.72,.97,y))*flex*edge;
    float phi=p.z*4.143+p.x*2.7-p.y*.881-t*6.28;
    float ripple=p.z*8.724-p.y*4.383-t*11.87;
    VERTEX.x+=force*sign(p.x)*(.75*sin(phi)+.3*sin(ripple));
    NORMAL=normalize(NORMAL+force*vec3(.0,sin(ripple),-2.67*cos(phi)-2.36*cos(ripple)));
#endif
    front=mat3(MODELVIEW_MATRIX)*vec3(.0,.0,1.);
    down=mat3(MODELVIEW_MATRIX)*vec3(.0,-1.,.0);
}
float ridge(float x,float width){
    float limit=max(.0004,.73*fwidth(x));
    return 1.-smoothstep(max(.0,width-limit),width+limit,abs(x));
}
void fragment(){
    vec2 uv=UV*vec2(1.,-1.);
    vec3 wide=texture(noise_tex,uv*vec2(.237,.38)).rgb;
    float run=texture(noise_tex,uv*vec2(1.7,.26)).g;
    vec3 grain=texture(noise_tex,uv*3.217).rgb;
    vec3 drops=texture(film,uv*.941).rgb;
    vec3 mud=texture(dirt_tex,uv*.46).rgb;
    vec3 vinyl=texture(roll,uv*.62+vec2(.574,.433)).rgb;
    vec3 salts=texture(grime,uv*vec2(1.48,.65)).rgb;
    float slip=texture(spray,vec2(p.z*.92,clamp(.801-.802*(p.y-1.29),.002,.993))).r;
    float edge=1.-smoothstep(1.301,2.067,p.y+(run-.55)*.34+wide.z*.06);
    float hem=UV.y-1.39;
    float weld=abs(fract((uv.x-.14)*.72)-.5);
    float seam=ridge(weld,.009);
    float track=ridge(hem,.009);
    float stitch=ridge(abs(hem)-.009,.0012);
    float dashed=smoothstep(.043,.59,.56+.52*sin(uv.x*613.));
    float wet=km_weather.x;
    float rain=km_weather.w;
    float bead=rain*smoothstep(.19,.57,drops.b);
    float salt=smoothstep(.15,.83,slip+salts.r*.071);
    float grimeY=smoothstep(.58,.982,salts.r+.268*grain.g);
    float dirt=clamp(.069*wide.x+.089*run+edge*(.126+.154*(grain.g+grain.z-1.)+.169*run)
        +.091*smoothstep(.72,.86,run)+.137*grimeY+.82*salt,0.,.907);
    vec3 rgb=pow(COLOR.rgb,vec3(2.2));
    vec3 base=rgb*clamp(vinyl*vec3(2.068,2.331,2.622),vec3(.522),vec3(1.16));
    float streak=smoothstep(.27,.75,run);
    base*=1.-seam*.069-.165*track+.256*stitch*dashed;
    float burn=1.-smoothstep(1.306,1.33,p.y);
    AO=COLOR.a;
    AO_LIGHT_AFFECT=.15;
    ALBEDO=mix(base,mud*.46+vec3(.054,.048,.042),dirt)*(.678+.184*grain.g+.113*streak);
    ALBEDO*=.689+.302*AO-.101*burn;
    ROUGHNESS=.421+.176*dirt+.087*grain.r-.141*wet-.193*bead;
    // Reflective segments follow the actual folds including wind deformation.
    float spacing=fract(UV2.x*36.);
    float endgap=smoothstep(.018,.074,spacing)*(1.-smoothstep(.926,.982,spacing));
    float pixel=max(.0004,.586*fwidth(p.y));
    float decal=endgap*(1.-smoothstep(max(.001,.022-pixel),.026+pixel,abs(p.y-1.777)));
    if(decal>.002){
        vec3 wo=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
        float back=escort(wo,mat3(INV_VIEW_MATRIX)*NORMAL,mat3(INV_VIEW_MATRIX)*VIEW);
        vec3 tape=vec3(.633,.662,.669)*(1.-dirt*.817)*(.813+.337*grain.g);
        ALBEDO=mix(ALBEDO,tape,decal);
        EMISSION=tape*decal*(.015+.017*km_weather.z+back*(.401+km_weather.z*.793));
        ROUGHNESS=mix(ROUGHNESS,.346-.097*wet,decal);
    }
    SPECULAR=.403;
    float cut=1.-smoothstep(.003,.011,max(fwidth(p.y),fwidth(p.z)));
    vec2 slopes=.046*(grain.rg-.5)+.095*(salts.rg-.5)+.86*(drops.rg-.5)*rain;
    slopes+=cut*vec2(.024*sin(p.z*3927.),.023*sin(p.y*4962.)+.421*stitch*sign(hem)*dashed);
    NORMAL=normalize(NORMAL+front*slopes.x+down*slopes.y);
#ifdef WRECK
    // The back of the sheet is bare polyester weave, the torn rim shows its white threads.
    float net_y=.5+.5*sin(p.y*2300.),net_z=.5+.5*sin(p.z*2300.);
    if(!FRONT_FACING){
        ALBEDO=mix(ALBEDO*1.05,vec3(.46,.46,.45)*(.8+.2*grain.g),.75);ROUGHNESS=.72;EMISSION=vec3(0.);
    }
    float thread=smoothstep(.55,1.,fray+.35*(texture(noise_tex,p.zy*vec2(31.,33.)).g-.5));
    ALBEDO=mix(ALBEDO,vec3(.62,.61,.58)*(.72+.28*max(net_y,net_z)),thread);
    ROUGHNESS=mix(ROUGHNESS,.9,thread);
    if(fray>.86+.2*texture(noise_tex,p.zy*vec2(47.,51.)).r)discard;
    BACKLIGHT=vec3(.16,.16,.155);
#endif
}
