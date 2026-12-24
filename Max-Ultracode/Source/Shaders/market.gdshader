shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D skin:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D grain:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform bool roof=false;
global uniform vec4 km_weather;
varying vec3 local;
varying vec3 world_p;
varying vec3 world_n;
void vertex(){
    local=VERTEX;
    world_n=MODEL_NORMAL_MATRIX*NORMAL;
    world_p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 n=normalize(world_n);
    vec3 map=texture(skin,UV).rgb;
    vec2 g=vec2(dot(world_p.xz,vec2(.71,.95)),world_p.y);
    vec3 coarse=texture(noise_tex,g*vec2(.51,.25)).rgb;
    vec3 salts=texture(noise_tex,g*vec2(4.,1.24)).rgb;
    vec3 pitting=texture(grain,UV*(roof?1.44:2.55)).rgb;
    vec3 pigment=pow(COLOR.rgb,vec3(2.2));
    float high=smoothstep(.06,.72,n.y);
    float marks=.32*coarse.r+.39*coarse.g+.28*salts.b;
    float foot=1.-smoothstep(.07,.96,local.y+.32*(salts.r-.66));
    float mildew=smoothstep(.61,.79,marks+.21*foot+.04*salts.g);
    float wet=km_weather.x*(.24+.57*high+.14*coarse.b);
    float y=dot(map,vec3(.248,.659,.093));
    if(roof){
        map*=vec3(1.,.945,.883)*(1.02+.47*coarse.r);
        map=mix(map,vec3(.104,.122,.058),.52*mildew);
    }else{
        map=mix(map,vec3(.061,.053,.026),.39*mildew+.116*foot);
        map=mix(map,vec3(y),.147);
    }
    map*=pigment*(.732+.244*salts.r+.274*coarse.b)*(1.-.27*wet);
    vec3 dp1=dFdx(VERTEX),dp2=dFdy(VERTEX);
    vec3 a=cross(dp2,NORMAL),b=cross(NORMAL,dp1);
    float det=dot(dp1,a);
    vec3 slope=(dFdx(y)*a+dFdy(y)*b)*sign(det)/max(abs(det),1e-8);
    float fade=1.-smoothstep(15.,97.,length(VERTEX));
    vec3 grit=TANGENT*(pitting.r-.5)+BINORMAL*(pitting.g-.5);
    float ice=km_weather.y*smoothstep(.42,.85,n.y);
    vec3 coarse_n=clamp(slope*(roof?.16:.054),vec3(-1.),vec3(1.));
    NORMAL=normalize(NORMAL-(roof?.46:.39)*coarse_n*fade+grit*(roof?.23:.67));
    ALBEDO=mix(map,vec3(.63,.68,.71)*(.57+.65*salts.g),ice);
    ROUGHNESS=clamp(.65+.24*pitting.b-.348*wet,.27,.92);
    SPECULAR=.27+.086*wet;
    AO=.34+.66*smoothstep(.003,.084,y);
}
