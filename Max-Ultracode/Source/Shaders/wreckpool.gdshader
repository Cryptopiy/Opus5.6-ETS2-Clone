shader_type spatial;
render_mode depth_draw_never,shadows_disabled,blend_mix;
uniform sampler2D field : filter_linear_mipmap,repeat_enable;
uniform float spread=0.;
uniform float oily=0.;
global uniform vec4 km_weather;
void fragment(){
    vec2 p=(UV-.5)*2.;
    vec3 wide=texture(field,UV*.83+.13).rgb,mid=texture(field,UV*2.7+.31).rgb,fine=texture(field,UV*8.3+.4).rgb;
    float n=.50*wide.g+.32*mid.r+.18*mid.b,d=length(p*vec2(1.,.84));
    // Single splashes first, they run together along the hollows of the asphalt.
    float h=.02+.80*spread-d*.95+(n-.5)*(1.25+.25*spread)+(fine.g-.5)*.26+(fine.r-.5)*.12;
    float a=smoothstep(0.,.030,h),damp=smoothstep(-.10,.0,h)*(1.-a);
    float fade=smoothstep(1.,.86,max(abs(p.x),abs(p.y)));
    if((a+damp)*fade<.01)discard;
    float deep=smoothstep(.0,.30,h);
    ALBEDO=mix(vec3(.050,.082,.062),vec3(.020,.030,.025),deep)*(.8+.4*fine.b);
    ROUGHNESS=mix(.55,mix(.16,.05,deep),a);
    SPECULAR=.6;
    ALPHA=(a*mix(.46,.66,deep)+damp*.30)*fade;
    if(oily>.5){
        // A film of fuel plays in colours on a wet road, on a dry one the asphalt only turns dark.
        float t=n*7.+d*5.;vec3 film=.5+.5*cos(6.283*(vec3(.0,.33,.67)+t));
        float thin=1.-smoothstep(.02,.26,h);
        ALBEDO=mix(vec3(.021,.019,.013),film*.16,thin*(.25+.75*km_weather.x));
        ROUGHNESS=mix(.5,.05,a);SPECULAR=.7;ALPHA=(a*mix(.82,.42,thin)+damp*.25)*fade;
    }
    NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*vec3((mid.r-.5)*.06*a,0.,(mid.g-.5)*.06*a));
}
