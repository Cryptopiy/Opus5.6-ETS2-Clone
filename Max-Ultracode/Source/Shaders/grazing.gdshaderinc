uniform sampler2D alpway : repeat_disable,filter_linear;
uniform sampler2D grazed : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
float approach(float stop,float d){
    if(abs(stop-26932.)<.6){
        float way=stop-.085*d*cos(.024*d+stop)-smoothstep(0.,51.,d)*1.32*sin(d*.111);
        return mix(stop-1.,way,smoothstep(7.,15.,d));
    }
    if(abs(stop-25198.)<.6||abs(stop-25479.)<.6||abs(stop-26667.)<.6||abs(stop-26936.)<.6){
        return stop-(1.112*sin(.129*d+stop)+.056*d*cos(.046*d+stop))*smoothstep(15.,48.,d);
    }
    if(abs(stop-25336.)<.6)return stop+.112*(d-18.)*smoothstep(21.,51.,d);
    return stop-.085*d*cos(.024*d+stop)-smoothstep(0.,51.,d)*1.32*sin(d*.111);
}
float crossing(float s,float d,vec4 survey){
    float x=abs(d-survey.x);
    float y=abs(s-approach(survey.y,d))+max(0.,(d-survey.x-1.)*.92);
    return min(x,y);
}
float hoof(float s,float d,vec4 survey,vec3 tiny,vec3 nib){
    if(s<25126.||s>25483.||d<8.||d>94.)return 0.;
    float a=abs(abs(d-survey.z)-.843);
    float b=abs(d-survey.w);
    float broken=.25*(nib.g-.53)+.61*(tiny.b-.54);
    float track=smoothstep(25129.,25148.,s)*(1.-smoothstep(25187.,25206.,s));
    track*=1.-smoothstep(.162,.62,a+broken);
    float path=smoothstep(25180.,25204.,s)*(1.-smoothstep(25459.,25483.,s));
    path*=1.-smoothstep(.167,1.14,b+broken*1.42);
    return max(track,path);
}
// A mottled short sward below the clumps of longer grass. Mark the uneven runs
// of the flail mower along contour lines, and the paths the cows graze down.
vec3 lea(vec2 survey_uv,vec2 p,vec3 fields,vec3 tiny,float visibility,vec4 survey,
         float worn,float bank,inout vec3 detail,inout float pond,out float bare){
    float s=survey_uv.x;
    float d=abs(survey_uv.y);
    float x=s-25400.;
    float close=1.-smoothstep(34.,207.,visibility);
    vec3 n=texture(noise_tex,p/18.611).rgb;
    float k=abs(1.-2.*fract(.1693*d+sin(.01951*x)*.42+.163*sin(.0423*x)+.032*tiny.r));
    float groom=smoothstep(.35,.91,k)*(1.-smoothstep(.167,.879,fwidth(k)));
    vec3 fine=texture(noise_tex,p/1.316).rgb;
    vec3 mown=texture(grazed,p*.367+.064*(tiny.rg-.5),-.662).rgb;
    vec3 strain=texture(grazed,vec2(.781*p.x-.433*p.y,.433*p.x+.781*p.y),-.463).rgb;
    vec3 pasture=mix(strain,mown,.514+.369*n.g);
    vec3 grit=texture(gravel_nr,p*.61).rgb;
    float moisture=smoothstep(.217,.947,.627*tiny.r+.16*fine.g+.342*n.g);
    vec3 mul=mix(vec3(1.37,1.09,.931),vec3(.69,.831,1.04),moisture);
    float summer=.793+.235*n.r+.235*tiny.g+.21*(fine.r-.5);
    float heather=smoothstep(27017.,27091.,s)*(1.-smoothstep(27267.,27380.,s));
    groom=mix(groom,.36+.7*(n.b-.5),heather*.816);
    float spring=clamp(.65+.38*n.b+.14*(fine.g-.51)+.253*(groom-.41),.45,1.37);
    float moss=heather*smoothstep(.317,.874,n.g*.35+tiny.r*.74+.251*(n.b-.51));
    vec3 raw=(pasture+.017)*mul*spring*summer*mix(vec3(1.),vec3(.69,.86,.852),moss);
    vec3 col=fields*clamp(vec3(.171)+raw*vec3(6.76,5.86,18.79),vec3(.275),vec3(2.16));
    col=mix(col,raw,.571*close+.114);
    vec3 dirt=texture(gravel_tex,p*.63).rgb;
    vec3 clay=(.613*dirt+.387*texture(loam_tex,p*.617).rgb)*vec3(.76,.668,.472);
    float path=hoof(s,-survey_uv.y,survey,tiny,fine)*(1.-smoothstep(85.,253.,visibility));
    float footprint=path*smoothstep(.116,.616,.64*fine.g+.57*tiny.r);
    float track=path*(.64+.333*footprint);
    col=mix(col,mix(clay,col*vec3(.916,.72,.56),.139+.369*fine.g),track);
    bare=clamp(track*(.861-.369*fine.g),0.,1.);
    float offset=crossing(s,d,survey);
    float tread=abs(offset-1.11+.081*sin(x*1.47+.897*d)+.146*(tiny.g-.48));
    float tire=(1.-smoothstep(.147,.437,tread+.416*(fine.r-.54)));
    float strip=1.-smoothstep(1.61,3.349,offset+.54*(tiny.b-.5));
    float access=1.-smoothstep(3.,11.,d);
    tire=max(tire,access*(1.-smoothstep(.2,.82,tread+.326*(fine.g-.526))));
    float travel=abs(s-approach(survey.y,d))<4.?d:x;
    float tooth=abs(fract(travel*3.411+abs(offset-1.11)*1.611+.122*fine.b)-.5);
    float print=tire*(1.-smoothstep(.059,.239,tooth))*smoothstep(.21,.661,tiny.g)*(1.-smoothstep(14.,42.,visibility));
    vec3 mid=mix(col,raw,.731);
    float veil=worn*(1.-smoothstep(3.26,4.16,offset));
    if(veil>.001){
        float fall=clamp((abs(offset)-.164)*1.286,0.,1.);
        float wheel=clamp(.223+.523*fall+.29*tire+.326*access+.52*(tiny.r-.46),0.,1.);
        vec3 track_tint=clay*(1.14+.849*fine.b+.443*tiny.r)*(1.-tire*.19-print*.447);
        col=mix(col,mix(mid,track_tint*(1.-access*.197),wheel*strip),veil);
        bare=max(bare,wheel*strip*veil);
    }
    float dew=km_weather.x;
    float wet=clamp((tire+print)*.74*veil+footprint*.629,0.,1.);
    pond=max(pond,wet*dew*dew*smoothstep(.11,.799,fine.r+.2*tiny.b));
    vec3 bump=vec3(.5)+vec3((pasture.g-.119)*.873,(strain.g-.131)*.871,.0);
    detail=mix(detail,mix(bump,grit,.372+.51*max(track,tire*worn)),bank*close);
    return col;
}
