shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D freckle:repeat_enable,filter_linear_mipmap;
uniform sampler2D water:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D zinc:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D oxide:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform int kind;
varying vec3 world;
varying vec3 LN;
varying vec3 LP;
varying flat vec2 offset;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    LP=VERTEX;
    LN=NORMAL;
    offset=fract(MODEL_MATRIX[3].xz*vec2(.673,.386));
}
void fragment(){
    vec3 n=abs(LN);
    vec2 p=kind==0?UV:(n.y>.717?LP.xz:n.x>n.z?LP.zy:LP.xy)+offset;
    vec3 dirt=texture(freckle,p*1.713).rgb;
    vec3 stain=texture(freckle,p*vec2(4.271,.754)).rgb;
    vec3 grains=texture(zinc,p*2.35).rgb;
    vec3 rust=texture(oxide,p*1.86).rgb;
    vec3 drops=texture(water,p*1.43).rgb;
    float rain=clamp(.17*km_weather.x+km_weather.w*1.36,.0,1.);
    float wet=km_weather.x;
    float up=dot(NORMAL,VIEW_MATRIX[1].xyz);
    float frost=km_weather.y*smoothstep(.363,.917,up+.26*(dirt.g-.529));
    vec3 coat=pow(COLOR.rgb,vec3(2.2));
    float patch=smoothstep(.601,.941,.391*dirt.r+.747*stain.g+.143*dirt.g);
    float shade=1.;
    float rough=.48;
    float alloy=.0;
    vec2 cut=(dirt.rg-.49)*.045;
    if(kind==0){
        // Helical ribs on the extruded cover. Integrate their contrast to
        // zero below a two-pixel pitch instead of introducing stair-steps.
        float q=UV.y*16.36-UV.x*2.720602;
        float ridge=fract(q)-.5;
        float scale=1.-smoothstep(.19,.62,fwidth(q));
        float bend=ridge*12.*exp(-ridge*ridge*37.);
        float lap=1.-smoothstep(.017,.162,abs(ridge));
        shade=1.-scale*(.29*lap+.126*bend)-.246*patch;
        cut+=vec2(.051,-.346)*bend*scale;
        float grime=1.-smoothstep(.46,2.77,UV.y);
        shade*=.893+.157*stain.g-.247*grime;
        rough=.497+.05*dirt.r;
    }else if(kind==1){
        float h=LP.y;
        float foot=1.-smoothstep(.04,.31,h);
        float weld=1.-smoothstep(.0,.084,abs(h-.233));
        float ferric=clamp((.192+.62*foot+.415*weld)*patch+.119*foot,0.,1.);
        coat*=clamp(.39+2.06*grains,.56,1.12);
        coat=mix(coat,rust*vec3(.984,.707,.416),ferric);
        shade=.94-.226*foot-.183*weld+.147*(dirt.r-.54);
        cut+=(grains.rg-.34)*.144;
        alloy=.642-.527*ferric;
        rough=.429+.217*ferric;
    }else{
        shade=.78+.231*dirt.r-.29*patch;
        rough=.56;
    }
    ALBEDO=mix(coat*shade*(1.-.142*wet-.231*drops.b*rain),vec3(.621,.66,.76),frost);
    METALLIC=alloy*(1.-frost);
    SPECULAR=.43;
    ROUGHNESS=clamp(rough-.09*wet-.17*drops.b*rain+.201*frost,.132,.93);
    NORMAL_MAP=vec3(.5+cut+.759*rain*(drops.rg-.5),1.);
    CLEARCOAT=.082+.342*wet;
    CLEARCOAT_ROUGHNESS=.154;
    AO=.39+.61*shade;
}
