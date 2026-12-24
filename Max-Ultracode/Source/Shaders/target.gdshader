shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D col_tex : source_color,filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bump : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D label : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D grit : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
uniform float pressure;
uniform vec2 metres=vec2(4.793,3.176);
uniform float marked=1.;
uniform vec4 hits[20];
uniform vec4 rub=vec4(0.);
uniform vec3 coat : source_color=vec3(.5);
// Broken surface: xy slope, z depth of the bowl, w dust and paint around it.
vec4 broken(vec2 p,vec3 g,vec3 f){
    vec4 o=vec4(0.);
    for(int i=0;i<20;i++){
        vec4 h=hits[i];
        if(h.z<=0.)continue;
        vec2 d=p-h.xy;
        float l=length(d);
        if(l>h.z*3.2)continue;
        float r=h.z*(.62+.95*(g.g-.32)+.34*(f.r-.5));
        float bowl=smoothstep(r,r*.52,l);
        if(bowl>o.z){o.z=bowl;o.xy=d/max(l,.01)*smoothstep(0.,.35,bowl)*smoothstep(1.,.55,bowl);}
        o.w=max(o.w,smoothstep(h.z*3.,h.z*.5,l)*(.3+.7*h.w));
    }
    return o;
}
void fragment(){
    vec2 uv=UV*vec2(1.27,.85)*metres/vec2(4.793,3.176);
    vec2 at=vec2(UV.x-.5,.5-UV.y)*metres;
    vec3 n=texture(bump,uv).rgb;
    vec4 mark=texture(label,UV);
    vec3 dust=texture(grit,uv*2.9).rgb;
    vec3 body=texture(col_tex,uv).rgb*vec3(1.24,1.26,1.23);
    float wear=clamp(.24*(1.-n.z)+smoothstep(.76,.91,dust.b),0.,1.);
    float panel=abs(fract(UV.x*4.+.5)-.5);
    float seam=1.-smoothstep(.0008,.006,panel);
    vec3 surface=mix(body,mark.rgb*(.96+.34*(dust.r-.5)),mark.a*(1.-wear)*marked);
    float muck=smoothstep(.71,.99,UV.y+.052*(dust.b-.5));
    vec3 g=texture(grit,at*.23).rgb,f=texture(grit,at*1.37).rgb,s=texture(grit,at*5.3).rgb;
    vec4 b=broken(at,g,f);
    float streak=texture(grit,vec2(at.x*.05,at.y*2.3)).r;
    float along=step(.001,abs(rub.y-rub.x))*smoothstep(rub.x-.25,rub.x+.3,at.x)*smoothstep(rub.y+.25,rub.y-.3,at.x)
        *smoothstep(rub.z-.12,rub.z+.05,at.y)*smoothstep(rub.w+.14,rub.w-.04,at.y)*smoothstep(.42,.6,streak+.12*(f.g-.5));
    float cracks=smoothstep(.02,.004,abs(g.r-.5+.1*(f.g-.5)))*b.w*(1.-b.z);
    surface*=1.-.19*seam-.25*muck;
    float smear=b.w*(1.-b.z)*smoothstep(.45,.72,streak*.6+f.b*.5);
    surface=mix(surface,coat*.7,smear*.55);
    surface=mix(surface,vec3(.03),smoothstep(.55,.8,f.r+.3*(g.b-.5))*b.w*.6);
    surface=mix(surface,mix(coat*.75,vec3(.05),step(.5,f.g)),along*.62);
    surface*=1.-.75*cracks;
    vec3 stone=mix(vec3(.17,.16,.145),vec3(.31,.295,.27),smoothstep(.35,.65,s.g))*(.62+.6*s.r);
    stone=mix(stone,vec3(.16,.15,.145),smoothstep(.62,.72,s.b)*.6);
    ALBEDO=mix(surface,stone,smoothstep(.03,.16,b.z));
    vec2 chipped=vec2(b.x,b.y)*.42+(s.rg-.5)*.55*smoothstep(.05,.3,b.z);
    AO=1.-.45*smoothstep(.2,1.,b.z);
    NORMAL_MAP=vec3(clamp(n.xy+chipped,vec2(0.),vec2(1.)),1.);
    NORMAL_MAP_DEPTH=1.;
    ROUGHNESS=clamp(n.z*(1.-.13*km_weather.x)+.05-.19*mark.a*marked+.3*b.z,.37,.98);
    SPECULAR=.31;
    // Rain soaks the concrete from the rim down in tongues and shines on it. Paint only gets a film.
    float snow=km_weather.y,wet=km_weather.x*(1.-snow);
    if(wet>.01){
        float run=.55*texture(grit,vec2(at.x*.71,at.y*.043+.3)).g+.45*texture(grit,vec2(at.x*2.9,at.y*.12)).r;
        float soak=smoothstep(.36,.62,run+.62*wet-.18+.09*at.y)*smoothstep(0.,.35,wet);
        float film=soak*(.62+.38*smoothstep(.4,.7,f.g));
        ALBEDO*=mix(1.,.47,film*(1.-.55*mark.a*marked));
        ROUGHNESS=mix(ROUGHNESS,.17+.21*n.z+.2*b.z,film*.86);SPECULAR=mix(.31,.5,film);
        NORMAL_MAP_DEPTH=mix(1.,.62,film);
    }
    if(snow>.01){
        // Blown snow holds on the rim and in the pores, not where the lorry has scraped.
        float cling=smoothstep(.12,.0,.5*metres.y-at.y-.10*g.g)+.55*smoothstep(.60,.78,.6*f.g+.4*s.r+.12*at.y/metres.y);
        cling*=snow*(1.-smoothstep(.0,.3,b.w));
        ALBEDO=mix(ALBEDO,vec3(.70,.74,.79),clamp(cling,0.,.95));ROUGHNESS=mix(ROUGHNESS,.86,clamp(cling,0.,1.));
    }
}
