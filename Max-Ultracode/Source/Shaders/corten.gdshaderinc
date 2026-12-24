uniform sampler2D primer : source_color,filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ink : source_color,filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D dirt : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D slurry : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D wear : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D drops : filter_linear_mipmap_anisotropic, repeat_enable;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
// Project in the steelworks coordinate system, independent of the corrugation.
// The vertex channels distinguish panels, weld edges and unpainted castings.
#ifdef WRECK
#include "res://Shaders/crease.gdshaderinc"
#endif
varying vec3 p;
varying vec3 axis_x;
varying vec3 axis_y;
#ifdef WRECK
varying float outer;
#endif
void vertex(){
#ifdef WRECK
    p=CUSTOM0.xyz;lost=CUSTOM0.w;
    outer=NORMAL.z*sign(p.z);
#else
    p=VERTEX;
#endif
    axis_x=mat3(MODELVIEW_MATRIX)*normalize(cross(abs(NORMAL.y)<.92?vec3(.0,1.,.0):vec3(.0,.0,1.),NORMAL));
    axis_y=mat3(MODELVIEW_MATRIX)*cross(NORMAL,normalize(cross(abs(NORMAL.y)<.92?vec3(.0,1.,.0):vec3(.0,.0,1.),NORMAL)));
}
vec4 stencil(vec2 xy,vec2 span,vec2 anchor){
    vec2 uv=xy/span+.5;
    vec2 sz=vec2(.5,.25);
    vec2 c=anchor+clamp(uv,vec2(.009),vec2(.992))*sz;
    vec4 mark=textureGrad(ink,c,dFdx(uv)*sz,dFdy(uv)*sz);
    mark.a*=1.-step(.502,max(abs(uv.x-.5),abs(uv.y-.5)));
    return mark;
}
void fragment(){
    vec2 wall=vec2((p.z-5.095)*-sign(p.x),2.646-p.y);
    vec2 door=vec2(p.x,2.646-p.y);
    bool side=COLOR.b>.9;
    bool endcap=COLOR.b>.65&&!side;
    bool roof=COLOR.b>.48&&!side&&!endcap;
    bool front=COLOR.b>.28&&!side&&!endcap&&!roof;
    bool casting=COLOR.b<.041;
    float shift=side?sign(p.x):sign(p.z);
    vec2 field=side?wall:endcap?door:front?vec2(-p.x,-p.y):roof?p.xz:vec2(p.x+p.z*.847,-p.y+.422*p.z+.192*p.x);
    field+=shift*vec2(4.451,1.732);
    vec3 wide=texture(dirt,field*vec2(.41,.231)).rgb;
    vec3 noise=texture(dirt,field*vec2(2.897,1.414)).rgb;
    vec3 fleck=texture(dirt,field*13.719).rgb;
    vec3 carry=texture(dirt,field*vec2(4.792,.249)).rgb;
    vec3 stain=texture(wear,field*vec2(.807,.724)).rgb;
    vec3 drip=texture(drops,field*1.41).rgb;
    vec3 metal=texture(primer,field*vec2(.493,.537)+.063*(wide.rg-.5)).rgb;
    vec3 zinc=texture(primer,field*vec2(-1.138,1.246)+.193).rgb;
    metal=mix(metal,zinc,.31+.253*(wide.g-.5));
    float flow=smoothstep(.376,.924,carry.g*.63+stain.g*.361+.112*fleck.g);
    float spot=smoothstep(.627,.852,fleck.b+.341*(noise.x-.5)+.274*stain.r);
    float scratch=smoothstep(.43,.736,stain.b+.097*fleck.b+.093*noise.x);
    float scale=smoothstep(.56,.751,.622*noise.y+.528*fleck.x+.185*(noise.r-.67));
    float row=1.-smoothstep(.0,.205,min(p.y-1.446,3.8-p.y)+.11*(noise.r-.5));
    float apron=1.-smoothstep(1.37,2.34,p.y+.347*(carry.r-.58));
    float edge=COLOR.g;
    float seed=.51*noise.g+.283*fleck.b+.163*carry.r+.289*(wide.g-.52)+.202*edge+.071*row+.092*flow;
    if(roof)seed-=.116+.143*(wide.b-.448);
    if(!side&&!endcap&&!roof&&!front)seed-=.069*(1.-edge*.36);
    float chips=smoothstep(.701,.819,seed);
    float oxide=smoothstep(.624,.811,seed)-.22*chips;
    float pit=smoothstep(.002,.054,metal.r-metal.b);
    float corrosion=clamp(.721*oxide+chips*.36+.751*pit,0.,.957);
    vec3 orange=mix(vec3(.091,.041,.013),vec3(.414,.198,.056),smoothstep(.27,.79,fleck.r*.452+noise.b*.62));
    vec3 gray=vec3(.431,.405,.348)*(.621+.423*noise.b);
    float raw=clamp(.72*edge+.78*scratch+.38*row,0.,1.);
    float exposed=(casting?.211:.014)+raw*(.31*scale+.355*scratch+.183*spot);
    vec3 base=metal*vec3(1.266,1.324,1.458)*COLOR.r*(.757+wide.r*.64);
    base=mix(base,gray,exposed);
    base=mix(base,orange,corrosion);
    base*=1.-.146*flow;
    vec4 art=vec4(.0);
    if(side){
        vec4 l=stencil(wall-vec2(-.364,.135),vec2(5.116,1.965),vec2(.0,.25));
        vec4 id=stencil(wall-vec2(4.596,-.715),vec2(1.431,.563),vec2(.5,.25));
        art.rgb=mix(l.rgb,id.rgb,id.a);
        art.a=max(l.a,id.a);
    }else if(endcap){
        vec4 l=stencil(door-vec2(-.599,-.706),vec2(.71,.341),vec2(.0,.25));
        vec4 id=stencil(door-vec2(.604,-.7),vec2(.712,.356),vec2(.5,.25));
        vec4 wt=stencil(door-vec2(.622,-.088),vec2(.678,.451),vec2(.0,.5));
        art=mix(mix(l,id,step(.0,door.x)),wt,step(-.4,door.y)*step(.0,door.x));
    }else if(front){
        art=stencil(vec2(-p.x-.543,3.326-p.y),vec2(.765,.328),vec2(.5,.25));
    }
#ifdef WRECK
    // An open door shows its back, the lettering is on the outside only.
    if(endcap&&outer<.1)art.a=0.;
#endif
    float coverage=clamp(1.-.61*corrosion-.663*spot-.852*scratch-.187*flow,0.,1.);
    float loss=smoothstep(.494,.814,.46*fleck.b+.363*noise.g+.192*stain.r+.478*scratch+.147*carry.y);
    float printed=coverage*art.a*(1.-loss*(side?.877:.47))*(side?.829:.96);
    vec3 chalk=art.rgb*(.674+.321*noise.g+.141*fleck.r);
    base=mix(base,chalk,printed*.913);
    float wet=km_weather.x;
    float rain=km_weather.w;
    float bead=drip.b*rain;
    float silt=texture(slurry,vec2(field.x*.893+.253,clamp(.85-(p.y-1.343)*.58,.001,.999))).r;
    float dust=clamp(sqrt(silt)*.77+apron*(.075+.211*flow)+.119*row*stain.r+.126*stain.r,0.,.833);
    vec3 road=vec3(.165,.103,.057)*(.652+.517*noise.g+.194*fleck.b);
    base=mix(base,road,dust*(1.-.41*wet));
    base*=1.-wet*(.21-.135*printed);
    float sunbleach=.38*(wide.g-.451)+.16*(noise.y-.5);
    float rain_pool=0.;
    if(roof){
        float pool_depth=1.-smoothstep(.0,.014,p.y-3.927);
        rain_pool=smoothstep(.437,.655,wide.y*.47+.242*wide.b+.308*noise.g+.299*pool_depth)*wet;
        base*=1.-rain_pool*.197;
    }
    float snow=km_weather.y*(roof?1.:clamp((abs(p.x)-1.191)*24.,0.,.26))*smoothstep(.169,.692,.669*wide.b+.294*noise.r+.11);
    ALBEDO=mix(base*(.617+.383*COLOR.a)*(1.+sunbleach),vec3(.572,.599,.651),snow);
    AO=COLOR.a;
    AO_LIGHT_AFFECT=.234;
    float polished=(1.-printed)*(1.-corrosion*.881);
    METALLIC=clamp((.178+.57*exposed)*polished,.017,.842);
    SPECULAR=.371+bead*.089;
    ROUGHNESS=clamp(.524+.245*corrosion+.187*dust+.116*noise.r-.116*exposed-.257*wet-.211*bead,.137,.926);
    vec2 slope=(fleck.xy-.5)*(.064+.128*oxide)+.041*(noise.gb-.5)+.06*(stain.gb-.5);
    slope+=vec2(metal.r-metal.b,metal.b-.057)*.49;
    slope+=rain*(drip.rg-.5)*.84;
    if(roof){
        float t=km_motion.x;
        vec2 dot_cell=fract(field*6.28)-.5;
        float phase=fract(t*1.461+dot(floor(field*6.28),vec2(.318,.714)));
        float r=length(dot_cell);
        float ripple=sin((r-phase*.465)*64.)*(1.-smoothstep(.0,.163,abs(r-phase*.465)))*(1.-phase);
        slope=mix(slope,.089*dot_cell*rain*ripple,rain_pool);
        ROUGHNESS=mix(ROUGHNESS,.097,rain_pool);
        CLEARCOAT=.471*rain_pool;
        CLEARCOAT_ROUGHNESS=.062;
    }
    ROUGHNESS=mix(ROUGHNESS,.814,snow);
    NORMAL=normalize(NORMAL+axis_x*slope.x+axis_y*slope.y);
#ifdef WRECK
    if(lost>.004){
        float coat=0.;
        crumple(p+berth,mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),dirt,ALBEDO,NORMAL,ROUGHNESS,METALLIC,coat,AO,km_weather);
    }
#endif
}
