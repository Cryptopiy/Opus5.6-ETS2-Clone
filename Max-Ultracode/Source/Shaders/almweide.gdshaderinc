// The dirt runs use the same metre stations as the rails and the trough.
float hoof_track(float s,float d,bool east){
    if(east){
        float x=d-4.;
        float line=3886.62-.523*x-4.137*sin(.075*x)+.175*sin(.994*x);
        return (1.-smoothstep(.225,1.083,abs(s-line)))*(1.-smoothstep(27.,41.,d))*smoothstep(1.,3.,d);
    }
    float u=3873.-s;
    float at=6.62+.029*u+.71*sin(.171*u)+.336*sin(.377*u);
    float path=(1.-smoothstep(.237,1.18,abs(d-at)))*smoothstep(3798.,3827.,s)*(1.-smoothstep(3877.,3893.,s));
    float arc=6.47-.922*u+.29*sin(.894*u);
    float join=(1.-smoothstep(.267,1.375,abs(d-arc)))*smoothstep(3870.,3874.,s)*(1.-smoothstep(22.,30.,d));
    float mud=length(vec2(u*.247,(d-6.64)*.4));
    return max(1.-smoothstep(.572,1.104,mud),max(path*.634,.81*join));
}
void almweide(vec2 track,bool east,vec2 p,vec3 tiny,float dist,inout vec3 earth,inout vec3 rockN,inout float saturated,inout float turf){
    float s=track.x,d=track.y;
    float far=east?39.:45.;
    float edge=east?3889.:3904.;
    float bed=smoothstep(.441,2.832,d)*(1.-smoothstep(far-1.,far+8.13,d));
    bed*=smoothstep(3775.,3787.,s)*(1.-smoothstep(edge-1.,edge+7.,s));
    if(bed>.001){
        vec3 n=texture(noise_tex,p/13.64).rgb;
        vec3 fine=texture(noise_tex,p*.81).rgb;
        vec3 soil=texture(loam_tex,p*.744,-.543).rgb;
        vec3 grain=texture(gravel_nr,p*.73).rgb;
        vec3 grass=texture(grazed,p*.417+.04*(tiny.rg-.5),-.385).rgb;
        vec3 moss=texture(grazed,vec2(.707*p.x-.369*p.y,.369*p.x+.707*p.y),-.251).rgb;
        vec3 pasture=mix(grass,moss,.164+.81*smoothstep(.137,.831,fine.g));
        float close=1.-smoothstep(26.,182.,dist);
        float cut=.33*tiny.g+.45*n.g+.48*fine.b;
        float dry=smoothstep(.185,.892,.424*n.b+.353*tiny.g+.243*fine.g);
        vec3 light=mix(vec3(.683,.886,.861),vec3(1.43,1.212,.913),dry);
        vec3 raw=(pasture+.014)*light*(.42+.793*cut);
        float hoof=hoof_track(s,d,east);
        float blend=smoothstep(.21,.984,hoof+.348*(fine.g-.44)+.419*(tiny.b-.551));
        float green=close*.641+.148;
        vec3 lea=mix(earth*(.704+.664*dry+.391*(tiny.g-.48)),raw,green);
        vec3 clay=(soil*.722+texture(gravel_tex,p*.74).rgb*.278)*vec3(.644,.553,.459);
        clay*=.777+1.689*(fine.b-.448)+.614*grain.g;
        earth=mix(earth,mix(lea,clay,blend),bed);
        vec3 rough=vec3(.5)+vec3(pasture.g-.119,grass.g-.126,moss.g-.137)*.761;
        rockN=mix(rockN,mix(rough,grain,blend),bed*(.158+.737*close));
        float pond=smoothstep(.32,.68,.44*fine.g+.58*n.g);
        saturated=max(saturated,bed*blend*pond*(.14+.86*km_weather.x));
        turf=mix(turf,1.-blend,bed);
    }
}
