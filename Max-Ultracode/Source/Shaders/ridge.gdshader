shader_type spatial;
render_mode cull_disabled;
uniform sampler2D alpine : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D rock_tex : source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D prism : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D survey : filter_linear_mipmap,repeat_disable;
uniform float unit=0.;
global uniform vec4 km_weather;
global uniform vec4 km_haze;
global uniform vec4 km_sun;
varying vec3 orient;
varying vec3 wp;
varying flat vec4 frame;
varying float direct;
void vertex(){
    orient=MODEL_NORMAL_MATRIX*NORMAL;
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    frame=COLOR;
}
// Shading is evaluated on the measured relief at five metre intervals,
// in between the coarser triangle vertices used for rasterisation.
float height_m(vec2 raw){return dot(raw,vec2(4662.857143,18.2142857));}
float horizon(vec2 uv,vec2 axis,float elevation,float climb,out float aspect){
    float angle=-2.5;
    float dist=9.;
    float steps=8.;
    float growth=1.255;
    float shade=0.;
    for(int k=0;k<22;k++){
        vec2 loc=uv+axis*(dist/12000.);
        float level=height_m(textureLod(survey,loc,clamp(float(k)*.273-.81,0.,4.5)).rg);
        float tilt=(level-elevation-3.)/dist;
        angle=max(tilt,angle);
        shade=max(shade,smoothstep(.04,1.71,tilt));
        dist+=steps;
        steps*=growth;
    }
    aspect=shade;
    return 1.-smoothstep(climb-.047,climb+.029,angle);
}
void fragment(){
    if(CAMERA_POSITION_WORLD.y<-.12&&wp.y<.03){ discard; }
    if((CAMERA_VISIBLE_LAYERS&524288u)!=0u&&wp.y<33.25){ discard; }
    vec2 yaw=normalize(frame.rg*2.-1.);
    mat2 bearing=mat2(vec2(yaw.x,-yaw.y),yaw.yx);
    float exaggeration=frame.a/max(frame.b,.013);
    vec4 ground=texture(survey,UV);
    vec2 hor=ground.ba*2.-1.;
    float raised=sqrt(max(.0,1.-dot(hor,hor)));
    vec2 xy=bearing*hor*exaggeration;
    vec3 n=normalize(vec3(xy.x,raised,xy.y));
    float register_map=smoothstep(.64,.997,UV2.y);
    vec3 coarse=normalize(orient);
    vec3 normal=normalize(mix(coarse,n,register_map*.961));
    NORMAL=mat3(VIEW_MATRIX)*normal;
    float z=height_m(textureLod(survey,UV,0.).rg);
    vec2 axis=transpose(bearing)*normalize(km_sun.xz);
    float climb=km_sun.y/(max(.023,length(km_sun.xz))*exaggeration);
    float occlusion=0.;
    float visibility=horizon(UV,axis,z,climb,occlusion);
    float pen=height_m(textureLod(survey,UV,4.35).rg);
    float cut=clamp((pen-z)/56.,-1.,1.);
    float hollow=clamp(.613*occlusion+.232*cut,.0,1.);
    direct=mix(1.,.049+.951*visibility,register_map);
    vec3 photo=texture(alpine,UV).rgb;
    float luminance=dot(photo,vec3(.26,.64,.10));
    vec3 chip=texture(rock_tex,(wp.xy+wp.zy*.73)/96.).rgb;
    float grey=dot(chip,vec3(.33));
    float noise=texture(noise_tex,wp.xz/580.).r;
    float fissure=texture(noise_tex,wp.xz/122.+wp.y*.002).g;
    float h=UV2.x;
    float up=clamp(normal.y,0.,1.);
    vec2 blend=normal.xz*normal.xz;
    blend=blend*blend;
    float strike=blend.x/max(.0001,dot(blend,vec2(1.)));
    float fault=wp.y+38.*noise+13.*fissure;
    vec2 coord=vec2(wp.x-.217*fault,-fault+.132*wp.z);
    vec2 cross_coord=vec2(wp.z+.27*fault,-fault+.111*wp.x);
    vec3 wall=mix(texture(prism,coord/605.).rgb,texture(prism,cross_coord/580.).rgb,strike);
    vec3 dust=texture(prism,vec2(wp.x+wp.z*.63,-fault+wp.z*.37)/231.).rgb;
    float band=dot(wall,vec3(.333));
    float rug=dot(dust,vec3(.333));
    vec3 dark=vec3(.009,.014,.025);
    vec3 rock=dark+wall*(.229+.456*rug+.32*grey);
    rock=mix(rock,rock*vec3(.96,.97,1.03),smoothstep(.0,.48,h));
    float ice=smoothstep(.146,.597,luminance+.041*up);
    // Snow sticks first to ledges, bowls and small avalanche chutes, leaving
    // exposed pillars and steep fissures readable against the light.
    // The upper half of the range is white, ribs and overhangs stay bare. Down the steep faces
    // the snow reaches in gullies that follow the fall line.
    float line=smoothstep(470.,930.,wp.y+334.*(noise-.50)+179.*(fissure-.50));
    vec2 fall=vec2(mix(wp.x,wp.z,strike),wp.y);
    float gully=texture(noise_tex,fall/vec2(131.,610.)).b*.55+texture(noise_tex,fall/vec2(47.,205.)+.37).r*.45;
    float shelf=.756*up+.392*h+.152*ice-.137*band+.063*cut+.084*(noise-.52)+.141*(fissure-.45);
    shelf+=.24*(gully-.5)-.10*smoothstep(.52,.30,up)+.09*(luminance-.33);
    float settled=smoothstep(.61,.775,shelf+.09*smoothstep(760.,1500.,wp.y));
    float film=km_weather.y*smoothstep(.13,.74,up);
    float blanket=max(settled,ice*smoothstep(.336,.735,up));
    float exposure=smoothstep(.527,.953,UV2.y+.19*up+.15*fissure-.126);
    float snow=clamp(blanket*line*exposure+.881*film,.0,1.);
    vec3 cap=vec3(.78,.83,.90)*(.50+.22*ice+.12*noise+.10*max(-cut,.0));
    vec3 fir=vec3(.019,.042,.029)*(.43+.83*noise+.48*fissure+.55*grey);
    float forest=smoothstep(.20,.56,up+.25*(noise-.52))*(1.-smoothstep(330.,690.,wp.y+fissure*150.+160.*(noise-.5)));
    vec3 moraine=mix(rock,photo*vec3(.55,.561,.61),.38*(1.-ice)*up*register_map);
    moraine=mix(moraine,fir,forest*.95);
    vec3 base=mix(moraine,cap,snow);
    if(unit>.5){
        float low=1.-smoothstep(335.,592.,wp.y+105.*(fissure-.5));
        float tree=smoothstep(.04,.44,up-.15+.37*(noise-.52)+.51*(fissure-.53));
        vec3 fresh=mix(photo,vec3(.75,.89,.87)*luminance,.41)*(.51+.74*grey+.41*noise)+vec3(.003,.004,.006);
        fresh=mix(fresh,fir*(.783+2.059*grey),low*tree*.65);
        fresh=mix(fresh,rock,.722*(1.-tree));
        float gleam=smoothstep(.26,.64,luminance+.2*(fissure-.5)+.06*up);
        float layer=smoothstep(.68,.965,h+.28*(up-.62)+.21*(noise-.51)+.14*(fissure-.5));
        float ledge=smoothstep(621.,892.,wp.y+118.*(noise-.5));
        float frost=clamp(ledge*(gleam*.957+.34*layer)+km_weather.y*.71*up,0.,1.);
        vec3 karst=mix(rock*1.04,photo*vec3(.324,.351,.41),.45*tree);
        vec3 crust=mix(karst,vec3(.76,.91,1.)*(.39+.37*gleam+.51*grey),frost);
        base=mix(fresh*vec3(.56,.64,.76),crust,smoothstep(306.,684.,wp.y+81.*fissure+km_weather.y*544.));
        base*=.59+.47*grey+.38*noise;
    }
    base=mix(base,fir,1.-smoothstep(.0,.32,UV2.y));
    float h_gain=smoothstep(312.,1113.,wp.y);
    float dry=1.-smoothstep(.00017,.00057,km_haze.w);
    ALBEDO=max(vec3(.002),base*(1.+.117*dry*h_gain)-vec3(.006,.004,.001)*dry*h_gain);
    AO=clamp(.878-.391*hollow-.096*cut,.31,1.);
    ROUGHNESS=.89;
    SPECULAR=.15;
}
void light(){
    float key=clamp(dot(NORMAL,LIGHT),0.,1.);
    DIFFUSE_LIGHT+=ALBEDO*LIGHT_COLOR*(key*direct*ATTENUATION/PI);
}
