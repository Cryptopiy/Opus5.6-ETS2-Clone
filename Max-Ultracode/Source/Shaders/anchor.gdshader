shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform int kind;
uniform sampler2D coating:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D oxidised:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D form:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D speck:repeat_enable,filter_linear_mipmap;
uniform sampler2D freckle:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D water:repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 point;
varying vec3 direction;
varying flat vec2 offset;
void vertex(){
    point=VERTEX;
    direction=NORMAL;
    offset=fract(MODEL_MATRIX[3].xz*vec2(.13261,.38176))*.86;
}
void fragment(){
    vec3 n=abs(direction);
    vec2 p=n.y>.66?point.xz:n.x>n.z?point.zy:point.xy;
    vec2 u=(p+offset);
    vec3 grains=texture(speck,u*1.829).rgb;
    vec3 dust=texture(freckle,u*1.62).rgb;
    vec3 stain=texture(freckle,u*vec2(.831,.273)).rgb;
    vec3 zinc=texture(coating,u*2.293).rgb;
    vec3 oxide=texture(oxidised,u*3.272).rgb;
    vec3 bead=texture(water,u*1.38).rgb;
    float rain=km_weather.w;
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.062,.697,direction.y+.184*(dust.g-.47));
    float outward=max(.0,direction.y);
    float h=point.y;
    float contact=1.-smoothstep(.059,.174,h);
    float edge=abs(abs(point.z)-.067);
    float cnr=abs(abs(point.x)-.069);
    float channel=1.-smoothstep(.0,.014,abs(point.x-.064));
    float shade=1.-smoothstep(.0,.054,min(cnr,edge));
    float weld=1.-smoothstep(.003,.051,abs(h-.058));
    float nut=length(abs(point.xz)-vec2(.077,.112));
    float flaw=smoothstep(.567,.781,stain.r*.611+grains.g*.411+dust.g*.281);
    float dark=1.-smoothstep(.022,.042+.024*flaw,nut);
    float spray=clamp(.19*contact+.58*weld+.42*shade*contact+.861*dark,0.,1.);
    float ferric=flaw*(.24+.813*spray);
    vec3 c=pow(COLOR.rgb,vec3(2.2));
    float occlusion=.986-.198*contact-.284*weld-.59*dark;
    float internal=1.-smoothstep(.056,.076,abs(point.z));
    float lip=(1.-smoothstep(.0,.062,abs(h-.759)))*internal;
    occlusion*=1.-.172*lip;
    occlusion*=1.-.451*smoothstep(.069,.07,-direction.x)*internal*channel;
    vec3 metal=c*clamp(.172+zinc*2.31,.26,1.43)*(.65+.729*dust.r+.32*(grains.b-.47));
    vec3 rust=oxide*vec3(.761,.517,.362)*(.579+.571*flaw);
    float rough=.431+.117*dust.r-.116*grains.g;
    float alloy=.57;
    vec2 imprint=vec2(.035)*(grains.rg-.5)+.163*(zinc.rg-.246);
    if(kind==1){
        vec3 stone=texture(form,u*1.74).rgb;
        float crack=1.-smoothstep(.06,.274,stone.g);
        float pits=smoothstep(.697,.891,grains.r+.17*crack);
        float moss=smoothstep(.63,.827,.62*stain.b+.414*dust.g+.323*grains.g);
        metal=stone*vec3(.517,.489,.432)*(.634+.679*dust.r)*(1.-.57*pits);
        metal=mix(metal,metal*vec3(.366,.435,.194),moss);
        occlusion=.35+.573*smoothstep(-.032,.041,h);
        float inside=max(abs(point.x)-.126,abs(point.z)-.15);
        occlusion*=.47+.53*smoothstep(.0,.028,inside);
        occlusion*=.89+.107*grains.r;
        rough=.831;
        alloy=.021;
        ferric*=.26;
        imprint+=.412*(grains.bg-.49);
    }else if(kind==2){
        float thread=smoothstep(.083,.088,h)*step(nut,.014);
        float ridge=.5+.5*cos((h+.00041*atan(point.x,point.z))*2764.);
        ferric=clamp(.25+.569*flaw+.38*(1.-smoothstep(.06,.076,h)),0.,1.);
        occlusion=(.36+.604*smoothstep(.057,.071,h))*(1.-thread*ridge*.69);
        rough=.365;
    }
    ALBEDO=mix(mix(metal,rust,ferric)*occlusion,vec3(.59,.612,.677),snow);
    METALLIC=alloy*(1.-.93*ferric)*(1.-snow);
    ROUGHNESS=clamp(rough+.351*ferric-.129*wet-.178*rain*bead.b,.155,.94);
    SPECULAR=.41;
    NORMAL_MAP=vec3(.5+imprint+.483*rain*(bead.rg-.5),1.);
    if(kind!=1){
        float chip=rain*bead.b;
        ALBEDO*=1.+wet*.128;
        EMISSION=(1.-km_weather.z)*(ALBEDO*(.087+.147*wet)+.112*chip);
    }
    AO=clamp(occlusion,.04,1.);
}
