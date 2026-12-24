shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_weather;
#include "res://Shaders/returnwet.gdshaderinc"
uniform sampler2D freight_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D shingle : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D posts : filter_nearest,repeat_enable;
uniform sampler2D gravel_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D main_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D patch_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grain_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D nr_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D repair_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D ice_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;

float stripe(float x,float width,float aa) {
    return 1.-smoothstep(width-aa,width+aa,abs(x));
}
float dash(float z,float spacing,float percent,float width){
    float d=abs(fract(z/spacing)-.5);
    float aa=clamp(width/spacing,.002,.5);
    float pattern=1.-smoothstep(percent*.5-aa,percent*.5+aa,d);
    return mix(pattern,percent,smoothstep(.22,.6,aa));
}
void fragment(){
    float x=UV.x, y=UV.y;
    bool spur=UV2.y<0.;
    float w=spur?4.251:UV2.x, edge=abs(UV2.y);
    float split=COLOR.r, extra=COLOR.g, fjord=COLOR.b;
    float tunnel=1.-COLOR.a;
    float median=split*1.38+extra*.32;
    float line=median+w*(1.+split+extra);
    float d=spur?abs(x-UV2.x):abs(x);
    if(spur)line=2.064;
    float u=d-median;
    float end=line-d;
    vec3 wide=texture(noise_tex,UV*vec2(.035,.016)).rgb;
    vec3 dirt=texture(noise_tex,UV*vec2(.32,.23)).rgb;
    vec2 repair_uv=UV/vec2(12.,60.);
    vec3 repair=texture(repair_tex,repair_uv+vec2(floor(y/60.)*.217,0.)).rgb;
    vec2 drift=textureLod(noise_tex,UV*vec2(.035,.016),5.4).rg-.5;
    vec2 road_uv=UV/4.27+.115*drift;
    vec3 aggregate=texture(main_tex,road_uv).rgb;
    vec3 bump=texture(nr_tex,road_uv).rgb;
    vec3 old=texture(patch_tex,UV/vec2(8.,9.)+.038*drift).rgb;
    vec3 grain=texture(grain_tex,UV*1.23).rgb;
    vec2 ground_uv=UV*vec2(.9765625,.48828125)+vec2(.038,-.049)*drift;
    vec3 chips=texture(gravel_tex,ground_uv).rgb;
    float lengthwise=texture(noise_tex,UV*vec2(.155,.012)).g;
    float wander=.17*(lengthwise-.5)+.19*(wide.r-.5);
    float strip=abs(fract((end+wander)/w)-.5)*w;
    float in_lane=smoothstep(-.21,.2,min(end,u));
    float track=(1.-smoothstep(.0,.48,abs(strip-.93)))*in_lane;
    float center=(1.-smoothstep(.2,1.3,strip))*in_lane;
    float base=.55*dot(aggregate,vec3(.30,.54,.16))+.45*dot(old,vec3(.3,.56,.14));
    float fine=dot(grain,vec3(.28,.61,.11));
    float patch=repair.r;
    float cracks=max(repair.g,clamp((.033-dot(aggregate,vec3(.33)))*19.,0.,.42));
    float value=(base*.90+fine*.33+.012)*(.78+.18*wide.r+.24*lengthwise+.18*dirt.g-.08);
    value*=1.-.18*track-.088*center;
    value*=mix(1.,.75+wide.g*.24,patch);
    value*=1.-.75*cracks;
    value*=mix(1.,.70,smoothstep(.0,1.72,-end));
    vec3 asphalt=vec3(.70,.712,.742)*value;
    asphalt=mix(asphalt,old*.72,smoothstep(.35,1.3,median-d));
    float shoulders=max(smoothstep(.1,.77,-end),split*smoothstep(.13,.96,median-d));
    float polished=track*(.19+.81*smoothstep(.27,.75,wide.r));
    float ravel=smoothstep(.29,.83,dirt.r*.5+.61*wide.g);
    float stains=.24+.37*polished+.41*patch;
    asphalt*=mix(vec3(1.),vec3(.925,.908,.858),stains);
    asphalt*=mix(vec3(1.),vec3(1.09,1.04,.972),ravel);
    asphalt+=vec3(.021,.017,.011)*shoulders*(.52+.76*dirt.r);
    float granules=(chips.g-.476)*(.59+.86*ravel+.71*shoulders);
    float pits=smoothstep(.787,.96,chips.r+.22*(chips.b-.51));
    asphalt*=clamp(1.+granules-.14*(chips.b-.47)-.39*pits,.42,1.775);
    asphalt+=vec3(.156,.141,.113)*smoothstep(.765,.968,chips.g+.04*chips.b)*(.64+.4*shoulders);
    float aa=clamp(fwidth(x)*.55,.004,.42);
    float ay=fwidth(y);
    float age=.62+.27*wide.r-.127*smoothstep(.03,.135,grain.g)-.19*(1.-split);
    float wear=clamp(.49+dirt.g*.42-grain.g*1.57-cracks*.63-(1.-split)*.077+.143*age,.065,.982);
    float flake=smoothstep(.648,.765,chips.r-.04+.22*(dirt.r-.54)+.123*(wide.b-.5)+.19*chips.g-.047*split);
    wear*=max(.05,1.-.94*flake-.51*pits);
    float border_wear=.011*(chips.r-.5)+.023*(dirt.g-.52)-.003*(1.-split);
    float edge_mark=stripe(end,.084+border_wear,aa);
    float middle=stripe(u,.08+border_wear,aa)*smoothstep(.04,.9,split);
    float marks=max(edge_mark,middle);
    float dashed=dash(y,12.,.40,ay);
    marks=max(marks,dashed*stripe(end-w,.083+border_wear,aa)*smoothstep(.01,.22,split));
    marks=max(marks,dashed*stripe(end-2.*w,.083+border_wear,aa)*smoothstep(.01,.22,extra));
    float center_mark=stripe(x,.074,aa)*dash(y,8.,.50,ay)*(1.-smoothstep(.02,.1,split));
    vec3 paint=mix(vec3(.71,.70,.645),vec3(.90,.48,.052),fjord*center_mark);
    marks=max(marks,center_mark);
    if(y>=18204. && y<=22496. && x>11.8){
        float depth=450.-min(abs(y-18800.),abs(y-21900.));
        if(depth> -146. && depth<64.){
            float short_paint=dash(y,5.25,.47,ay);
            float open=smoothstep(-139.,-64.,depth)*(1.-smoothstep(-15.,12.,depth));
            if(!spur)marks=max(marks*(1.-open),edge_mark*short_paint*open);
            else{
                float out_line=edge-1.304;
                marks=stripe(x-out_line,.094,aa)*smoothstep(-131.,-57.,depth);
                marks=max(marks,stripe(x-UV2.x+2.064,.099,aa));
            }
            float sep=spur?UV2.x-2.064:12.62+.00166*(depth+2.)*(depth+2.);
            float slash=dash(depth-max(0.,x-12.72)*.89,3.8,.152,ay);
            marks=max(marks,slash*smoothstep(12.645,12.715,x)*(1.-smoothstep(sep-.14,sep,x))*smoothstep(8.,18.,depth));
        }
    }
    if(spur&&x<UV2.x-2.22&&y>18100.&&y<22600.)marks=marks*(1.-smoothstep(56.,65.,450.-min(abs(y-18800.),abs(y-21900.))));
    float chalk=marks*wear*(.795+.28*dirt.b);
    chalk*=1.-.13*ravel-.33*patch;
    if(!spur&&y>23680.&&y<28100.){
        float abrasion=smoothstep(.43,.745,dirt.r*.69+grain.r*2.35+cracks*.24);
        chalk*=.885-.52*abrasion;
    }
    float dock=smoothstep(12598.,12624.,y)*(1.-smoothstep(15769.,15800.,y));
    float lowspot=0.;
    if(dock>.001){
        // Rain collects along joints, old repairs and the low areas between casting seams.
        vec2 mar=vec2(x/32.+.5,y/128.);
        vec3 haul=texture(freight_tex,mar).rgb;
        vec2 cell=abs(fract(UV/vec2(4.81,5.1)+.5)-.5)*vec2(4.81,5.1);
        float join=max(stripe(cell.x,.011,aa),stripe(cell.y,.012,clamp(ay*.54,.004,.39)));
        float boundary=smoothstep(edge-.93,edge-.16,d);
        float new_patch=.38*wide.b+.62*dirt.r;
        float seam=clamp(.63*join+.56*haul.b+.62*cracks,0.,1.);
        vec3 wharf=mix(asphalt*vec3(1.13,1.103,1.094),old*.64,.22+.31*new_patch);
        wharf*=1.-.51*haul.r-.244*haul.g-.47*seam-.21*boundary;
        float scraped=clamp(.41*grain.r+.57*dirt.g+1.23*haul.r+.44*seam+.67*repair.g,.0,.96);
        asphalt=mix(asphalt,wharf,dock);
        chalk*=1.-dock*(.08+.53*scraped);
        lowspot=dock*(.22*haul.g+.91*wide.b+.93*haul.b+.33*patch+.56*boundary-.22);
    }
    if(y>12634.&&y<15760.){
        float ux=abs(x)-w*.5;
        float start=mod(y+31.,70.)-4.;
        float v=x>0.?start:-start;
        float stem=stripe(ux,.121,aa)*stripe(v+1.011,1.36,clamp(ay*.53,.007,.76));
        float point=stripe(ux,.54*(1.-smoothstep(.15,2.1,v)),aa)*smoothstep(-.05,.16,v)*(1.-smoothstep(1.76,2.19,v));
        float arrow=max(stem,point)*wear*(1.-smoothstep(.43,1.6,ay));
        chalk=max(chalk,arrow*(.858-.22*dirt.g-.36*cracks));
    }
    vec3 dry=mix(asphalt,paint,chalk);
    float wet=km_weather.x*(1.-tunnel*.96);
    float frost=km_weather.y*(1.-tunnel);
    float flow=texture(noise_tex,UV*vec2(.079,.106)+wide.rg*.025).r;
    vec4 depress=texture(soak_field,UV/vec2(16.,50.)+drift*vec2(.018,.004));
    float lowline=depress.r*.316+depress.a*.217+depress.g*.093+flow*.082+(1.-wide.r)*.202;
    lowline+=lengthwise*.11-track*.057+repair.b*.154+dirt.g*.065+.13*patch-.071*cracks;
    lowline+=smoothstep(.48,.91,strip)*.036;
    float pool=smoothstep(.841,1.034,wet*.292+lowline+.035*(depress.b-.5));
    pool*=.77-.18*split+.086*shoulders;
    float puddle=mix(pool,smoothstep(.595,.936,flow*.49+lowspot*.69+wide.r*.26),dock*.785)*wet;
    float damp=clamp(wet*(.72+track*.2+.2*dirt.r),0.,1.);
    vec3 snow=texture(ice_tex,road_uv*1.35).rgb;
    float layer=frost*smoothstep(.09,.74,.34+wide.r*.40-track*.45+(1.-in_lane)*.25+(dirt.g-.5)*.49);
    float texture_depth=clamp(.441*depress.b+.137*chips.b+.135*depress.a+.421*(depress.g-.46)+.139*depress.r+.25*pool,.0,1.);
    float worn=clamp(.364*track+.379*cracks+.421*patch+.29*shoulders,.0,.92);
    // Rain blackens stone and binder, the glass beads in the markings stay bright.
    vec3 soaked=mix(asphalt*vec3(.215,.235,.252),paint*vec3(.80,.82,.84),chalk);
    vec3 road=mix(dry,soaked,damp);
    road*=mix(1.,.89+.22*texture_depth-.10*worn,wet);
    // Water stands in long tongues along the lane. The tyres sweep the wheel paths nearly bare.
    float tongue=texture(noise_tex,vec2(x*.24+wander*.6,y*.0113)).g*.62+texture(noise_tex,vec2(x*.61+.37,y*.031)).r*.38;
    float sheet=clamp(.42+1.35*(tongue-.5)-.46*track*(.5+wide.g),0.,.9)*smoothstep(.15,.8,wet);
    // Once the rain has stopped the camber drains the tongues, the lane stays damp.
    sheet*=mix(.42,1.,smoothstep(.0,.25,km_weather.w));
    road=mix(road,road*.5,puddle*(1.-chalk));
    ALBEDO=mix(road,snow*.96,layer);
    ROUGHNESS=clamp(mix(mix(.68+bump.b*.21+cracks*.1-track*.06,.285+.045*(dirt.r-.5)-.13*sheet+.07*(.53-texture_depth)+.136*cracks,wet),.086+.054*dirt.g,puddle)+.22*layer,.065,.98);
    METALLIC=.018+damp*.025;
    SPECULAR=.251+damp*(.141+.297*texture_depth-.184*worn)+puddle*.168;
    NORMAL_MAP=vec3(bump.xy+.149*(chips.bg-vec2(.468,.482)),1.);
    NORMAL_MAP_DEPTH=mix(.43,.255-.139*texture_depth,damp)*(1.-puddle*.662);
    float slant=clamp(1.-abs(km_weather.z-.25)*6.,0.,1.)*wet;
    float grains=.67*.48+.67*(depress.g-.422)+.9*(bump.g-.45)+.884*(chips.g-.42)+.245*pool;
    SPECULAR*=mix(1.,clamp(1.603*grains,.178,1.016),slant);
    NORMAL_MAP_DEPTH*=1.+.644*slant;
    if((CAMERA_VISIBLE_LAYERS&16384u)!=0u){
        // The small solid angle per unfiltered rear-facing light otherwise
        // makes the whole lane disappear in the reflection.
        SPECULAR*=1.-wet*.76;
        ROUGHNESS=max(ROUGHNESS,.312*wet);
    }
    float by_wall=split*(1.-smoothstep(.344,.781,d))*(1.-tunnel);
    AO=1.-.3*cracks-.35*dock*smoothstep(edge-.34,edge,d)-.235*pits-.39*by_wall;
    vec3 shine=vec3(0.);
    vec3 world=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec4 dome;
    film(world,CAMERA_POSITION_WORLD,wet*(1.-layer),max(puddle,sheet),abs(dot(VIEW,NORMAL)),mix(dirt.rg-.13+depress.ab*.26,bump.rg,.38),.5+.35*(texture_depth-.5),.4*cracks+.2*patch,ALBEDO,shine,NORMAL_MAP,dome);
    RADIANCE=dome;
    float patch_occlusion=tyre_shadow(world);
    float lim=edge-d;
    if(!spur&&dock<.01&&(lim<1.04||d<1.271)){
        vec4 row=textureLod(posts,vec2((floor(y*.25+.5)+.5)/7500.,.5),0.);
        float near_post=(x>0.?row.r:row.g);
        float lateral=lim-.077;
        if(d<1.271){
            lateral=d-(.27+.22*extra-.168);
            near_post=row.b;
        }
        float along=mod(y+2.,4.)-2.;
        vec2 contact=max(vec2(0.),abs(vec2(lateral,along))-vec2(.159,.184));
        float distance_to_pad=length(contact);
        float edge_ao=near_post*(1.-smoothstep(.0,.21,distance_to_pad));
        float haunch=near_post*(1.-smoothstep(.0,.051,distance_to_pad));
        float stain=near_post*(1.-smoothstep(.04,.31,distance_to_pad+.163*(dirt.g-.46)));
        float trim=1.-.189*edge_ao-.581*haunch;
        if(lim<1.02&&row.a>.5){
            float taper=clamp(.369*wide.r+.287*dirt.g+.121*lengthwise+.331*chips.r-.271,.085,.549);
            float rough=clamp(taper*.779+.217*stain,.06,.612);
            vec3 gravel=texture(shingle,world.xz*1.193).rgb;
            float flow_edge=lim+.148*(chips.b-.521)+.061*(dirt.r-.55)+.057*(gravel.g-.176);
            float loose=(1.-smoothstep(.014,rough,flow_edge))*row.a;
            float dirt_band=1.-smoothstep(.051,rough*1.517,flow_edge);
            loose*=1.-marks*.776;
            float granule=clamp(.76+1.482*gravel.g+.249*(dirt.r-.451),.2,1.52);
            vec3 dust=ALBEDO*(vec3(.923,.764,.591)*granule);
            vec3 dirt_surface=mix(dust,gravel*(.68-.39*damp),.511+.328*loose);
            ALBEDO=mix(ALBEDO,ALBEDO*vec3(.856,.791,.704),dirt_band*(1.-layer));
            ALBEDO=mix(ALBEDO,dirt_surface,loose*(1.-layer));
            float crag=abs(lim-rough*(.79+.33*(chips.r-.45)));
            float split_edge=(1.-smoothstep(.0,.028+.016*dirt.b,crag))*smoothstep(.21,.76,dirt.g);
            ALBEDO*=1.-.596*split_edge;
            NORMAL_MAP.xy+=vec2(.153*split_edge,.0)+.38*loose*(chips.bg-.476);
            NORMAL_MAP_DEPTH+=loose*.511;
            ROUGHNESS+=.115*loose;
            SPECULAR*=1.-.47*loose;
            shine*=1.-loose*.66;
        }
        ALBEDO*=trim*mix(vec3(1.),vec3(.91,.814,.689),stain);
        AO*=trim;
        shine*=trim;
        SPECULAR*=trim;
    }
    shine*=1.-patch_occlusion;
    ALBEDO*=1.-patch_occlusion*.637;
    SPECULAR*=1.-patch_occlusion;
    ROUGHNESS=mix(ROUGHNESS,.695,patch_occlusion);
    AO*=1.-patch_occlusion;
    EMISSION=shine;
}
