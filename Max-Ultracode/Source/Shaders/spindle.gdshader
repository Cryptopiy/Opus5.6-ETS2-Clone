shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D dust : filter_linear_mipmap,repeat_enable;
uniform sampler2D grit : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D scars : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D beads : filter_linear_mipmap_anisotropic,repeat_enable;

varying vec3 p;
varying vec3 n;
varying mat3 frame;
void vertex(){
    p=VERTEX;
    n=NORMAL;
    frame=MODELVIEW_NORMAL_MATRIX;
}

void fragment(){
    vec2 h=p.zy;
    float r=length(h);
    float rear=step(.5,UV2.y);
    float base=UV2.x;
    float brushed=1.-step(.49,base);
    float dark=1.-step(.49,abs(base-1.));
    float polished=1.-step(.49,abs(base-2.));
    float zinc=1.-step(.49,abs(base-3.));
    float cast=1.-step(.49,abs(base-4.));
    float disc=1.-step(.49,abs(base-5.));
    float rubber=step(5.5,base);
    float deep=1.-smoothstep(-.185,.146,p.x);
    float side=smoothstep(.15,.83,abs(n.x));
    float wet=km_weather.x;
    // Two overlapping projections on the bowl, both fixed to local metal.
    vec2 map=vec2(1.379*p.x,.318309886*atan(p.z,p.y))+.327;
    vec2 panel=h*1.472+.297;
    vec2 q=mix(map,panel,side);
    vec3 chips=mix(texture(scars,map*2.).rgb,texture(scars,panel*1.581).rgb,side);
    vec3 micro=texture(dust,q*12.04).rgb;
    vec3 grain=texture(dust,q*1.47+.099).rgb;
    vec3 turning=texture(dust,vec2(4.21*p.x+12.*r,1.688*p.z+.317)).rgb;
    vec3 drop=texture(beads,q*1.696).rgb;
    float d1=texture(grit,panel*1.082+vec2(.136,.214)).r;
    float d2=mix(texture(grit,map.yx*2.-.03).r,texture(grit,panel.yx*1.472+.193).r,side);
    float splash=smoothstep(.071,.934,sqrt(d1+d2*.856)*1.408);
    float flecks=smoothstep(.712,.902,grain.b+.173*micro.b);
    float dirt=clamp(splash+flecks*.367+.29*smoothstep(.43,.87,chips.r),0.,1.);
    float exposure=.368*brushed+.783*dark+.102*polished+.293*zinc+.89*cast+.04*disc+.643*rubber;
    float age=clamp(exposure+rear*.047+.153*deep,.0,1.);
    float oil=age*clamp(.19+.408*deep+.109*grain.g+.183*chips.g-.061*micro.r,.04,.89);
    float scratches=smoothstep(.162,.576,chips.b+.146*grain.b);
    float chip=smoothstep(.52,.892,grain.g*.62+micro.b*.244+chips.g*.36);
    float salt=dirt*(.246+.82*age)*(1.-disc);
    vec3 steel=pow(COLOR.rgb,vec3(2.2));
    vec3 oxidized=mix(vec3(.104,.086,.061),vec3(.236,.137,.067),chip)*(.538+.84*grain.g);
    vec3 body=mix(steel,oxidized,oil);
    body=mix(body,vec3(.257,.188,.115)*(.718+.712*micro.r),salt*.921);
    body*=1.-.346*wet*salt;
    body*=.935+(.091+.166*cast+.092*dark)*micro.r;
    body=mix(body,vec3(.491,.473,.436),scratches*(.08+.173*age)*(1.-disc*.93));
    float turn=sin(6427.*r)*.5+.5;
    float fade=1.-smoothstep(.00017,.0014,fwidth(r));
    float tool=mix(.5,turn,fade);
    body*=1.+(.136*turning.r+.179*tool-.17)*(.41*brushed+.271*polished+1.84*disc);
    float bead=drop.b*km_weather.w*(1.-disc)*.853;
    float rough=.297*brushed+.348*dark+.092*polished+.223*zinc+.466*cast+
        (.216+.104*tool)*disc+.57*rubber;
    float metal=.88*brushed+.678*dark+.988*polished+.891*zinc+.583*cast+.948*disc+.146*rubber;
    ALBEDO=body;
    METALLIC=metal*(1.-oil*.39)*(1.-salt*.797);
    ROUGHNESS=clamp(rough+.122*oil+.203*salt+.078*(micro.b-.5)+.043*scratches-.046*wet-.126*bead,.064,.94);
    SPECULAR=.43+.075*bead;
    CLEARCOAT=.349*polished+.071*brushed+.69*bead;
    CLEARCOAT_ROUGHNESS=.195;
    AO=1.-.342*deep-.18*(1.-side)-.218*oil;
    AO_LIGHT_AFFECT=.183;
    ALBEDO*=.616+.384*AO;
    vec3 radial=vec3(0.,p.yz)/max(.001,r);
    vec3 raised=radial*((.019+.026*disc)*(tool-.5))+(micro-.5)*(.041*age+.096*salt+.069*cast)
        +vec3(0.,drop.rg-.5)*(.627*km_weather.w*(1.-disc));
    NORMAL=normalize(NORMAL+frame*raised);
}
