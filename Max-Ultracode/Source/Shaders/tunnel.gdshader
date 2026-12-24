shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D paint : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bump : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D ageing : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform bool roof=false;
global uniform vec4 km_motion;
varying vec3 world;
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
float seam(float x,float w,float pixel){
    return 1.-smoothstep(w-.6*pixel,w+.6*pixel,abs(x));
}
void fragment(){
    vec3 surface=texture(paint,UV).rgb;
    vec3 nr=texture(bump,UV).rgb;
    float along=UV.x*(roof?4.:3.1847134);
    float h=roof?3.1+(1.-abs(UV.y/2.38-1.))*7.39:3.1-UV.y*3.17;
    vec2 p=vec2(along,h);
    float vx=clamp(fwidth(p.x),.003,.39);
    float vy=clamp(fwidth(p.y),.002,.19);
    vec3 pores=texture(noise_tex,p*vec2(.583,.631)).rgb;
    vec3 wash=texture(noise_tex,p*vec2(.13,.21)).rgb;
    vec3 runoff=texture(noise_tex,p*vec2(.277,.036)+.006*pores.rg).rgb;
    vec3 flow=texture(noise_tex,p*vec2(.877,.0147)+.042*runoff.rg).rgb;
    vec3 salts=texture(ageing,p*vec2(.247,.17)+.019*wash.rg).rgb;
    float line=mod(along+2.,4.)-2.;
    float vertical=seam(line,.016,vx)*(1.-smoothstep(.085,.29,vx));
    float horizontal=seam(mod(h+.622,1.24)-.62,.0087,vy)*(1.-smoothstep(.045,.15,vy));
    float rivet=length(vec2(abs(line)-.073,mod(h+.81,.962)-.481));
    float anchor=seam(rivet,.019,.5*(vx+vy))*(1.-smoothstep(.013,.099,vx));
    float joint=max(max(vertical,.64*horizontal),anchor);
    float wet=smoothstep(.525,.737,.247*flow.r+.41*runoff.g+.261*runoff.r+.14*pores.b-.028*h);
    wet=max(wet,.84*smoothstep(.39,.818,flow.r+.27*wash.r)*(1.-smoothstep(.0,.262,abs(line))));
    float stain=.093+.56*wet+.51*(1.-smoothstep(.09,.86+wash.g*.76,h));
    stain+=smoothstep(.51,.91,pores.r*.124+wash.g*.646+nr.r*.36)*.296;
    stain=clamp(stain,0.,.92);
    vec3 base=surface*pow(COLOR.rgb,vec3(2.2));
    vec3 patina=mix(vec3(.156,.152,.106),vec3(.511,.354,.232),salts.r*1.6);
    vec3 result=mix(base,base*patina,stain);
    result*=1.-joint*.65;
    result*=.78+.38*wash.r;
    result+=.033*pow(max(0.,salts.g),1.37)*smoothstep(.51,.768,runoff.r)*wash.g;
    float cavity=.43+.57*smoothstep(.16,1.27,h);
    ALBEDO=result*(roof?1.12:.886);
    ROUGHNESS=clamp(.24+.54*nr.b+.19*pores.g-.394*wet,.149,.956);
    SPECULAR=.245+.41*wet;
    NORMAL_MAP=vec3(nr.rg,1.);
    NORMAL_MAP_DEPTH=.61+.13*joint;
    AO=cavity*(roof?.61:.82)*(1.-.33*joint);
    AO_LIGHT_AFFECT=.117;
}
