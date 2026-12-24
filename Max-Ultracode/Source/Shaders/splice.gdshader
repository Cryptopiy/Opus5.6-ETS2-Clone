shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform sampler2D seal:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D oxide:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grain_tex:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D track_tex:filter_linear_mipmap_anisotropic,repeat_enable;
void fragment(){
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    float wet=km_weather.x;
    vec2 p=UV+vec2(UV2.y,.317*UV2.y);
    vec3 mark=texture(track_tex,p*vec2(1.913,.816)).rgb;
    vec3 scale=texture(oxide,p*vec2(.879,.419)).rgb;
    vec3 fine=texture(noise_tex,p*14.113).rgb;
    vec3 grain=texture(grain_tex,p*3.13).rgb;
    float silk=texture(noise_tex,p*vec2(4.711,.848)).g;
    float pit=texture(seal,p*.813).g;
    float line=smoothstep(.193,.218,abs(UV.y))*(1.-smoothstep(.218,.23,abs(UV.y)));
    float wear=smoothstep(.53,.731,.521*fine.r+.214*mark.b+.433*silk);
    float rust=clamp(smoothstep(.098,.268,scale.r+mark.b*.184+fine.r*.131-.068*silk)+.442*wear+.314*line,0.,1.);
    float grit=dot(grain,vec3(.31,.53,.16));
    float gloss=.038;
    float rough=.64;
    float metal=.04;
    float relief=0.;
    int key=int(round(UV2.x));
    if(key==1){
        float crumble=smoothstep(.042,.174,grit)*(.21+.841*pit);
        base=base*(.166+.11*fine.g)+grain*.528*crumble;
        float aggregate=smoothstep(.561,.774,fine.b+.177*pit+.083*mark.b);
        base*=.62+silk*.51+mark.b*.717;
        base+=vec3(.071,.064,.053)*aggregate*(.481+.47*silk)+vec3(.108,.105,.093)*grit;
        float edge=smoothstep(.279,.319,abs(UV.y)+.02*pit+.013*fine.r);
        base=mix(base,texture(grain_tex,p*.576).rgb*.627,edge);
        base=mix(base,vec3(.144,.102,.056)*(.5+fine.g),.798*wear);
        rough=.657+.13*pit;
        relief=.811*grit+.107*fine.r;
    }else if(key==0){
        base*=.68+.46*fine.r;
        rough=.683;
    }else{
        float polished=clamp((.81*silk+.31*fine.r+.336*mark.g-.416)*1.61,0.,1.);
        float old=smoothstep(.21,.6,mark.b+.291*fine.r);
        vec3 steel=base*vec3(.606,.551,.477)*(.707+.492*polished);
        steel*=.76+.216*fine.b+.178*mark.g+.17*old;
        float burnish=key==3?.16:key==4?.018:.051;
        vec3 copper=vec3(.229,.116,.059)*(.481+fine.r+grit*.931);
        base=mix(steel,copper,rust*(key==4?.124:.931));
        metal=.656-.437*rust;
        rough=clamp(.529+.262*rust+.196*mark.r-.093*polished-burnish,.293,.861);
        gloss=key==4?.016:.068;
        relief=.0086*fine.g+.028*rust;
    }
    vec2 h=vec2(dFdx(relief),dFdy(relief));
    float d=1.-smoothstep(2.,21.,length(VERTEX));
    NORMAL=normalize(NORMAL+vec3(h.x,-h.y,0.)*d*(key==1?2.36:1.381));
    ALBEDO=base*(1.-wet*(key==1?.447:.161));
    METALLIC=metal;
    ROUGHNESS=rough*(1.-wet*.44);
    CLEARCOAT=gloss+wet*.317;
    CLEARCOAT_ROUGHNESS=.24-.121*wet;
    AO=key==4?.303:key==0?.51:.928;
}
