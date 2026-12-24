// The swerves follow the coordinates of the cultivated ribbons in Mouldboard.
// UV in horizontal metres, first axis along the road, second out into the field.
float headland(float x){
    return 12.52+1.482*sin(.0234*x)+.479*sin(.048*x+.4)+.113*sin(.113*x);
}
float harrow(float x){
    return 11.315+1.42*sin(x*.0234)+.198*sin(x*.115)+.063*sin(.337*x);
}
float sward(float x){
    return 1.24*sin(.0254*x)+.39*sin(.0425*x+.831)+.085*sin(.099*x);
}
// Packed wheel stripes, coarse offset ploughed rows, organic litter and moist ruts.
vec3 turned(vec2 t,vec3 tiny,vec3 field,float dusk,float dist, inout vec3 detail, out float pond){
    float x=t.x;
    float offset=t.y-headland(x);
    float path=abs(t.y-harrow(x));
    float bed=smoothstep(.71,2.14,offset+.38*(tiny.r-.5));
    float w=offset+.087*(tiny.r-.5)+.063*sin(5.67*t.y+sin(.62*x));
    float cycle=6.2831853*w/.469;
    float wave=.5-.5*cos(cycle);
    vec2 uv=vec2(w/4.69,x/3.47)+.023*(tiny.gb-.5);
    float facing=1.-smoothstep(.064,.561,fwidth(w));
    float ridge=mix(.568,pow(max(.001,wave),.714),facing);
    float grain=texture(noise_tex,vec2(w,x)/.871).b;
    vec3 loam=texture(loam_tex,uv,-.541).rgb;
    float edge=abs(path-1.026)+.032*(grain-.52);
    float tire=(1.-smoothstep(.192,.334,edge))*(1.-smoothstep(54.,149.,dist));
    float herring=abs(fract(x*3.79+abs(path-1.019)*.917)-.5);
    float grooves=tire*(1.-smoothstep(.083,.235,herring))*(1.-smoothstep(7.,46.,dist));
    float stamp=1.-.314*tire-.412*grooves;
    float light=mix(.912+.186*tiny.r,.43+.784*ridge,bed);
    float bulk=.417+.343*grain+.376*tiny.b+.14*tiny.r;
    vec3 soil=(loam*vec3(.978,1.04,1.084)+field*vec3(.126,.15,.167)+vec3(.004,.006,.003));
    soil*=bulk*light*stamp*(.912+.192*dusk);
    float wet=km_weather.x;
    pond=wet*wet*(1.-smoothstep(.406,.659,tiny.g*.619+tiny.r*.217+.19*grain))*
        clamp(tire*(.93+.47*grooves)+bed*.47*(1.-ridge),0.,1.);
    soil=mix(soil,vec3(.112,.111,.098)*(.53+.63*tiny.r),pond);
    float straw=texture(straw_tex,vec2(x*.35,w*.32)).r;
    soil+=vec3(.107,.081,.039)*(1.-wet*.73)*smoothstep(.325,.664,straw)*(.34+.541*grain);
    vec3 g=texture(gravel_nr,vec2(w,x)*.778).rgb;
    detail=mix(g,vec3(.5,.5,.5),.79*pond);
    return soil;
}
