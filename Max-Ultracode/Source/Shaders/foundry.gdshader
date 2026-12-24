shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D finish:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D stain:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D grime:repeat_enable,filter_linear_mipmap;
uniform sampler2D bead:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D grit:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D clay:repeat_enable,filter_linear_mipmap_anisotropic;
uniform bool rubber=false;
varying vec3 rest;
varying vec3 axis;
varying float up;
vec3 patina(vec2 uv,vec2 origin){
    vec2 p=abs(fract(.5*uv+.231)*2.-1.);
    float lod=clamp(log2(max(.3,610.*length(fwidth(uv)))),0.,7.);
    float edge=.005+.017*smoothstep(3.,7.,lod);
    return textureLod(finish,origin+.5*mix(vec2(edge),vec2(1.-edge),p),lod).rgb;
}
void vertex(){
    rest=VERTEX;
    axis=NORMAL;
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec3 n=abs(axis);
    vec2 uv=n.y>.674?rest.xz:(n.z>n.x?vec2(rest.x,-rest.y):vec2(rest.z,-rest.y));
    vec3 noise=texture(grime,uv*.714).rgb;
    vec3 long_wave=texture(grime,uv*.194).rgb;
    vec3 oxide=texture(stain,uv*1.527).rgb;
    vec3 surface=texture(grit,uv*1.138).rgb;
    vec3 rain=texture(bead,uv*2.114).rgb;
    vec3 stripe=texture(grime,uv*vec2(3.401,.494)).rgb;
    vec2 warp=.074*(noise.rg-.5)+.252*(long_wave.gb-.5);
    float ochre=step(.207,COLOR.r-COLOR.b);
    float orange=step(.478,COLOR.r-COLOR.g);
    vec3 paint=patina(uv*.634+warp,vec2(.5*orange,.5*(1.-ochre)));
    vec3 param=pow(COLOR.rgb,vec3(2.2));
    vec2 bound=abs(2.*UV-1.);
    float margin=1.-clamp(max(bound.x,bound.y),0.,1.);
    float lip=(1.-smoothstep(.0,.121,margin))*(1.-smoothstep(1.0,1.3,max(bound.x,bound.y)));
    float broad=clamp(1.-smoothstep(.17,1.22,fwidth(UV.x)+fwidth(UV.y)),.11,1.);
    float edge=lip*broad;
    float scuff=smoothstep(.562,.721,(.743*noise.r+.243*surface.b+.313*edge+.188*(stripe.b-.5)));
    float rust=clamp((1.-smoothstep(.046,.51,paint.r))*.671*ochre+.66*scuff,.0,1.);
    float vertical=smoothstep(.364,.742,stripe.g*.817+.164*long_wave.r);
    float waste=1.-smoothstep(.237,1.82+long_wave.r,rest.y+vertical*.333);
    float body=smoothstep(.666,.962,long_wave.g+surface.r*.213);
    vec3 clean=mix(param*.72+paint*.381,paint*clamp(.47+param.r*.67,.713,1.16),.596*ochre);
    float chipped=clamp(scuff*.892+rust*.517+.076*body,.0,1.);
    vec3 raw=mix(vec3(.061,.067,.072),oxide*vec3(.923,.621,.431),.67*body+.274*vertical);
    vec3 color=mix(clean,raw,chipped)*(.796+.381*noise.g-.248*vertical);
    color=mix(color,vec3(.096,.074,.048)*(.563+.743*surface.r),waste*(.344+.33*vertical));
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.164,.831,up+.261*(noise.r-.567));
    ALBEDO=mix(color*(1.-.172*wet),vec3(.663,.69,.718),snow);
    float bead_drop=rain.b*km_weather.w;
    SPECULAR=.419+.066*wet;
    METALLIC=clamp(.212+(.241-.186*rust)*(1.-ochre)+.241*scuff,.03,.69)*(1.-snow);
    ROUGHNESS=clamp(.413+.22*rust+.167*noise.r-.128*wet-.179*bead_drop+.237*snow,.147,.91);
    NORMAL=normalize(NORMAL+vec3((surface.rg-.5)*(.104+.117*chipped)+(rain.rg-.5)*bead_drop*.441,.0));
    AO=.941-.124*waste-.14*body;
    if(rubber){
        vec2 point=vec2(dot(rest.xz,vec2(.831,.642)),-rest.y);
        float mask=texture(clay,(point+vec2(.193,.297))*vec2(.526,.746)).r;
        vec2 trail=vec2(dot(rest.xz,vec2(-.631,.932)),rest.y);
        float splash=texture(clay,(trail+vec2(.307,.079))*vec2(-.893,.531)).r;
        float spread=clamp(sqrt(max(.0,mask+splash*.626))*.976+.24*scuff+.203*waste,0.,.97);
        vec3 mud=mix(vec3(.107,.076,.047),vec3(.269,.194,.113),surface.r);
        ALBEDO=mix(param*(.7+.51*noise.g),mud,spread)*(.923-.272*wet);
        ALBEDO=mix(ALBEDO,vec3(.66,.69,.721),snow);
        ROUGHNESS=clamp(.689+.173*noise.b-.217*wet-.163*bead_drop,.171,.949);
        METALLIC=.028;
    }
}
