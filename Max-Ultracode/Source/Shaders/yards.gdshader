shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D steel : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D spray : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D drips : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D streak : filter_linear_mipmap_anisotropic,repeat_enable;
uniform bool zinc=false;
global uniform vec4 km_weather;
varying vec3 p;
varying vec3 front;
varying vec3 roll;
varying vec3 n;
void vertex(){
    p=VERTEX;
    n=NORMAL;
    vec3 other=abs(n.y)<.9?vec3(.0,1.,.0):vec3(.0,.0,1.);
    vec3 u=normalize(cross(other,n));
    front=mat3(MODELVIEW_MATRIX)*u;
    roll=mat3(MODELVIEW_MATRIX)*cross(n,u);
}
vec3 triplanar(sampler2D tex,vec3 uv,vec3 w){
    return w.x*texture(tex,uv.zy).rgb+w.y*texture(tex,uv.xz).rgb+w.z*texture(tex,uv.xy).rgb;
}
void fragment(){
    vec3 w=pow(abs(n),vec3(3.));
    w/=max(.001,w.x+w.y+w.z);
    vec3 c=p*vec3(1.,-1.,1.);
    vec3 scale=triplanar(noise_tex,c*vec3(1.34,.957,1.176),w);
    vec3 grit=triplanar(noise_tex,c*14.564,w);
    vec3 drag=triplanar(streak,c*vec3(1.661,1.438,1.867),w);
    vec3 a=triplanar(steel,c*1.619+.134*scale,w);
    vec3 b=triplanar(steel,c*vec3(-2.141,2.127,2.61)+.67,w);
    vec3 chip=mix(a,b,smoothstep(.312,.611,scale.y));
    vec3 water=triplanar(drips,c*1.317,w);
    vec2 h=vec2(dot(p.zx,w.xz)+w.y*p.x,clamp(.847-.721*(p.y-.373),.003,.995));
    float salt=sqrt(texture(spray,h).r);
    float crevice=.86*(1.-COLOR.a);
    float plane=max(w.x,max(w.y,w.z));
    float corner=smoothstep(.036,.391,1.-plane);
    float oxidation=smoothstep(-.012,.052,chip.r-chip.b);
    float scraped=smoothstep(.058,.093,chip.r);
    float worn=smoothstep(.281,.823,drag.b+.238*corner+.129*grit.b);
    float dirt=clamp(salt+.232*crevice+.137*drag.g+.183*(1.-smoothstep(.451,1.38,p.y+scale.g*.465)),.0,.925);
    float brown=smoothstep(.635,.87,.418*scale.g+.584*grit.y+.246*crevice+.349*corner);
    float shiny=clamp(worn+.392*corner+.251*grit.b,.0,.856);
    float marks=clamp(.839*oxidation+.851*brown,0.,.912);
    vec3 rust=mix(vec3(.061,.024,.009),vec3(.39,.187,.052),.457*scale.x+.623*grit.x);
    vec3 hue=pow(COLOR.rgb,vec3(2.2));
    vec3 raw=vec3(.383,.366,.332)*(.452+.77*grit.r+.26*scale.g);
    vec3 base;
    if(zinc){
        base=mix(hue*(.64+.516*scale.r+.301*grit.g),raw,.126*scale.b+worn*.487+.254*scraped);
        base=mix(base,rust,min(.933,.853*marks+.149*drag.r));
        base*=.709+.532*grit.g;
    }else{
        base=mix(hue,chip,.613+.364*scraped);
        base=mix(base,raw,shiny*.634);
        base=mix(base,rust,marks*.729);
        base*=.689+.436*scale.g+.294*grit.g;
    }
    float wet=km_weather.x;
    float rain=km_weather.w;
    base=mix(base,vec3(.158,.109,.063)*(.521+.532*scale.r+.461*grit.b),dirt)*(1.-wet*.187);
    float snow=km_weather.y*smoothstep(.614,1.022,n.y+.197*(scale.b-.491));
    float gloss=(zinc?.58:.317)+.173*shiny;
    ALBEDO=mix(base,vec3(.55,.593,.626),snow)*(.633+.367*COLOR.a);
    AO=COLOR.a; AO_LIGHT_AFFECT=.197;
    SPECULAR=.411+.23*rain*water.b;
    METALLIC=gloss*(1.-.847*marks)*(1.-.759*dirt)*(1.-snow);
    float rough=(zinc?.358:.421)+.271*marks+.267*dirt+.134*(grit.b-.51)-.196*wet-.231*rain*water.b;
    ROUGHNESS=mix(clamp(rough,.116,.92),.811,snow);
    vec2 grain=(grit.xy-.5)*(.113+.207*marks)+.024*(scale.rg-.5)+.447*(chip.xy-.108)+.061*drag.rg;
    grain+=rain*(water.xy-.5);
    NORMAL=normalize(NORMAL+front*grain.x+roll*grain.y);
}
