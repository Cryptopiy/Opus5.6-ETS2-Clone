shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
#include "forestlight.gdshaderinc"
#include "floorlight.gdshaderinc"
uniform sampler2D meadow_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D farm_tex : repeat_disable,filter_nearest;
uniform sampler2D lane_tex : repeat_disable,filter_linear;
uniform sampler2D linden_tex : source_color, repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D land_use : repeat_disable,filter_nearest;
uniform sampler2D acre_tex : source_color, repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D paddock_tex : repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D scree_tex : source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D woods_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D straw_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D drygrass_tex : source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D powder_tex : source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D shingle:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D wrack : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D gravel_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D leaves_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D granite_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D quartz_tex : source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D canopy_tex : source_color, repeat_enable,filter_linear_mipmap;
uniform sampler2D strata_tex : source_color, repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D pale_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D lichen_tex : source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D noise_tex : repeat_enable,filter_linear_mipmap;
uniform sampler2D gravel_nr : repeat_enable,filter_linear_mipmap;
uniform sampler2D rock_nr : repeat_enable,filter_linear_mipmap;
#include "hardsurface.gdshaderinc"
#include "tillage.gdshaderinc"
#include "plough.gdshaderinc"
#include "grazing.gdshaderinc"
#include "almweide.gdshaderinc"
#include "turf.gdshaderinc"
uniform float stream_level=0.;
varying vec3 world_pos;
varying vec3 orient;
void vertex(){
    world_pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    orient=MODEL_NORMAL_MATRIX*NORMAL;
}
vec4 field_tint(vec2 uv) {
    vec2 sample_at=textureLod(land_use,uv,0.).rg;
    int type=int(255.*sample_at.r+.5);
    float cover=smoothstep(.35,2.52,sample_at.g*63.75);
    if(type==2)return vec4(cover,0.,0.,0.);
    if(type==7)return vec4(0.,cover,0.,0.);
    if(type==1)return vec4(0.,0.,1.,0.);
    if(type==8||type==5)return vec4(0.,0.,0.,1.);
    return vec4(0.,0.,0.,type==11?.77:.216);
}
void fragment(){
    if(CAMERA_POSITION_WORLD.y<-.12 && world_pos.y<.03){discard;}
    if((CAMERA_VISIBLE_LAYERS&524288u)!=0u&&world_pos.y<33.25){discard;}
    if((CAMERA_VISIBLE_LAYERS&262144u)!=0u&&world_pos.y<stream_level+.008){discard;}
    vec3 n=normalize(orient);
    vec2 p=world_pos.xz;
    float dist=length(VERTEX);
    vec3 tiny=texture(noise_tex,p/5.2).rgb;
    float noise=texture(noise_tex,p/174.).r;
    float large=texture(noise_tex,p/443.).r;
    vec3 wood=texture(woods_tex,p/5.5).rgb;
    vec3 meadow=texture(meadow_tex,p/13.).rgb;
    vec3 dry=texture(drygrass_tex,p/4.7).rgb;
    vec3 grass=mix(vec3(.64,1.06,.53),vec3(.86,1.22,.58),large)*meadow;
    grass*=mix(vec3(.55,.89,.76),vec3(1.,.96,.79),smoothstep(.15,.83,COLOR.g+noise*.42));
    grass=grass*vec3(.51,.68,.67)+vec3(.005,.010,.005);
    vec3 forest=wood*vec3(.48,.85,.48);
    vec3 speckle=texture(scree_tex,p/57.+vec2(.03,-.02)*noise).rgb;
    grass=mix(grass,vec3(.67,.75,.49)*speckle+.22*grass,.16*COLOR.b);
    float cover=smoothstep(.22,.80,COLOR.r+.34*(noise-.53));
    // How much of this pixel is living sward.  Everything laid over it below takes its share.
    float turf=(1.-cover)*step(UV2.y,30010.);
    vec3 earth=mix(grass,forest*.66,cover);
    earth*=.68+.54*large+.24*(noise-.35)+tiny.g*.13;
    // The woodland floor under the distant canopy is darker: moss, needles and shade.
    float trees=cover*smoothstep(72.,380.,UV2.x);
    earth=mix(earth,vec3(.036,.047,.023)*(.47+.80*noise+.38*tiny.g),trees);
    turf*=1.-trees;
    float wash=step(975.,UV2.y)*(1.-step(2300.,UV2.y))*COLOR.a;
    float incline=UV2.y>16030.&&UV2.y<23580.?COLOR.a:0.;
    float crop=COLOR.a-wash-incline;
    // Turf holds on a bank of forty degrees, on the alp of Steinjoch on a still steeper one.
    float alp=smoothstep(3640.,3710.,UV2.y)*(1.-smoothstep(4060.,4150.,UV2.y));
    float hold=mix(.29,.39,alp);
    float steep=smoothstep(hold,hold+.21,1.-max(n.y,0.)+noise*.21+tiny.g*.108);
    vec3 rockN=vec3(.5);
    if(steep>.005) {
        vec3 a=pow(abs(n),vec3(5.));a/=max(.001,dot(a,vec3(1.)));
        vec3 rockP=world_pos*vec3(.062,-.074,.061)+vec3(.063,.048,-.072)*(noise-.53);
        vec3 result=texture(strata_tex,rockP.xy).rgb*a.z+
            texture(strata_tex,rockP.zy).rgb*a.x+texture(strata_tex,rockP.xz).rgb*a.y;
        vec2 angle=vec2(rockP.x+.69*rockP.z,-rockP.y+.18*rockP.x);
        vec3 detail=texture(quartz_tex,angle*2.1).rgb;
        vec3 macro=texture(granite_tex,angle*.195+vec2(.045,.07)*noise).rgb;
        float g=dot(macro,vec3(.333))*.75+dot(detail,vec3(.33))*.25;
        vec3 granite=result*(.36+1.79*g)*vec3(.81,.85,.82);
        granite=mix(granite,texture(lichen_tex,angle*1.9).rgb,.16*smoothstep(.35,.8,noise));
        granite*=.47+.78*large;
        earth=mix(earth,granite,steep);
        turf*=1.-steep;
        rockN=texture(rock_nr,angle*2.1).rgb;
    }
    float belt=smoothstep(42.,271.,UV2.x)*smoothstep(.2,.8,COLOR.b)*(1.-crop);
    if(belt>.002){
        vec2 st=(p+vec2(.52,-.72)*world_pos.y+vec2(4.,-7.)*noise)/112.;
        vec3 treetop=texture(canopy_tex,st).rgb;
        float hill=1.-smoothstep(402.,623.,world_pos.y+noise*91.);
        float darkness=clamp(.65+noise*.35+large*.28,0.,1.15);
        float extent=clamp(.52*cover+.56+.32*(large-.5)+.47*(noise-.53),0.,1.);
        extent*=smoothstep(.29,.82,n.y+.29*noise-.15)*hill*smoothstep(0.,8.,world_pos.y);
        if(UV.y>159.&&UV.y<460.&&UV2.y>818.&&UV2.y<2540.&&abs(UV.x-UV2.y)<3.) {
            float plunge=1.-smoothstep(.49,.90,n.y+.16*(noise-.47));
            float sunken=(1.-smoothstep(364.,454.,UV.y))*smoothstep(170.,236.,UV.y);
            sunken*=smoothstep(832.,1068.,UV2.y)*(1.-smoothstep(2287.,2522.,UV2.y));
            sunken*=smoothstep(33.,47.,world_pos.y);
            vec2 wall=vec2(p.y*.0089+p.x*.0105,-world_pos.y*.019+p.y*.00187);
            vec3 drift=texture(strata_tex,wall+vec2(.041,.032)*noise).rgb;
            float relief=.61+1.82*drift.r;
            earth=mix(earth,vec3(.71,.74,.77)*earth*relief+.34*drift,plunge*sunken);
            extent*=1.-sunken*(.35+.63*plunge);
        }
        vec3 pine=vec3(.50,.59,.48)*treetop*darkness+vec3(.004,.008,.003);
        earth=mix(earth,pine,belt*extent);
        turf*=1.-belt*extent;
    }
    // The lee is forested. Spray and frost on the seaward side expose
    // pale, tilted metamorphic strata. The two projections do not repeat together.
    float soft_coast=smoothstep(6128.,6480.,UV2.y)*(1.-smoothstep(12200.,12700.,UV2.y));
    float swale=smoothstep(15790.,15820.,UV2.y)*(1.-smoothstep(16020.,16135.,UV2.y));
    soft_coast=max(soft_coast,swale);
    float flood=soft_coast*(1.-smoothstep(5.,33.,world_pos.y))*smoothstep(3.,16.,UV2.x);
    float outer=smoothstep(12000.,12700.,UV2.y)*(1.-smoothstep(15980.,16500.,UV2.y))*smoothstep(1040.,1530.,UV2.x);
    float reef=step(31900.,UV2.y);
    float ledge=step(34000.,UV2.y);
    float granite_coast=max(reef,max(flood,outer));
    if(granite_coast>.005) {
        vec3 axis=pow(abs(n),vec3(3.));
        axis/=max(.001,dot(axis,vec3(1.)));
        vec3 point=world_pos*vec3(.044,-.061,.0434)+vec3(.87,.41,-.32)*noise;
        vec3 ridge=texture(pale_tex,point.xy).rgb*axis.z+
            texture(pale_tex,point.zy).rgb*axis.x+texture(pale_tex,point.xz).rgb*axis.y;
        vec2 face=vec2(p.x-.71*p.y+.24*world_pos.y,-world_pos.y+.12*p.x);
        vec3 broad=texture(pale_tex,face/vec2(102.,73.)+vec2(.17,.057)*large).rgb;
        vec3 fine=texture(lichen_tex,p/vec2(4.4,4.7)).rgb;
        vec3 patches=texture(noise_tex,vec2(p.x+.34*world_pos.y,p.y)/34.74).rgb;
        float gully=texture(noise_tex,p/58.68+vec2(.021,-.078)*noise).r;
        vec3 feldspar=mix(ridge,broad,.47)*(vec3(.55,.58,.64)+.53*large+.18*gully)*(.59+1.9*dot(broad,vec3(.33)));
        feldspar=mix(feldspar,fine,.27*smoothstep(.35,.68,patches.g));
        float woodland=smoothstep(.34,.62,COLOR.r+.37*(gully-.51)+.33*(patches.g-.48));
        vec3 heather=mix(vec3(.032,.046,.023),vec3(.124,.132,.066),smoothstep(.19,.83,noise+.17*large));
        heather*=.52+.58*gully+.31*patches.g+.21*tiny.g;
        heather=mix(heather,vec3(.024,.043,.027)*(.31+1.22*patches.g),woodland*.76);
        float tide=1.-smoothstep(.62,17.,world_pos.y+8.*(gully-.52));
        float bare=.32*noise+.21*(1.-large)+.811*(1.-n.y)+.41*tide+.31*patches.r+.12*tiny.g-.27*woodland;
        float pin=smoothstep(.46,.79,bare+.074*reef);
        vec3 woodland_floor=heather;
        if(outer>.0||reef>.0) {
            vec3 cliff=world_pos*vec3(.0057,-.0079,.0057)+vec3(.12,.06,-.034)*(noise-.49);
            vec3 moss=texture(canopy_tex,cliff.xz).rgb*axis.y+texture(canopy_tex,cliff.xy).rgb*axis.z+texture(canopy_tex,cliff.zy).rgb*axis.x;
            moss=mix(moss,vec3(dot(moss,vec3(.31,.47,.22)))*vec3(.84,.9,.98),.47*outer);
            float stand=smoothstep(4.,38.,world_pos.y)*max(outer,woodland)*smoothstep(.41,.84,n.y+.31*(gully-.51));
            woodland_floor=mix(heather,moss*vec3(.41,.56,.63)+vec3(.001,.004,.004),stand);
        }
        pin=max(pin,max(ledge,outer*smoothstep(.03,.52,1.-n.y+.24*(gully-.41))));
        float shadow=clamp(.65+.53*noise+.41*(patches.g-.55),.31,1.15);
        vec3 dike=mix(woodland_floor,feldspar,pin)*shadow;
        dike*=mix(.76,1.,smoothstep(.12,3.8,world_pos.y));
        earth=mix(earth,dike,granite_coast);
        turf*=1.-granite_coast;
        rockN=mix(rockN,texture(rock_nr,point.xz*1.67+point.y*.48).rgb,granite_coast*pin);
        steep=max(steep,pin*granite_coast);
    }
    if(UV2.y>33000.&&UV2.y<33700.) {
        vec3 face=world_pos*vec3(.0104,-.0141,.0113);
        vec2 st=vec2(dot(face.xz,vec2(.462,.86))+.26*face.y,face.y-.14*face.x);
        vec3 dark=texture(strata_tex,st+.11*(large-.51)).rgb;
        float seams=texture(noise_tex,st*.83).g;
        float moist=smoothstep(.047,.72,(n.y-.38)+.57*(COLOR.r-.21)+.59*(noise-.51)+.33*(seams-.48));
        vec3 moss=mix(vec3(.021,.043,.015),vec3(.071,.077,.022),noise)*(.71+.63*seams);
        vec3 block=(earth*vec3(.27,.29,.26)+dark*vec3(.24,.25,.24))*(.44+.93*large+.29*seams);
        earth=mix(block,moss,.78*moist*smoothstep(3.,16.,world_pos.y));
    }
    if(ledge>.5)earth*=vec3(.51,.46,.39)*(.75+.56*noise);
    if(UV2.y>36000.) {
        vec3 local=normalize(mat3(INV_VIEW_MATRIX)*cross(dFdx(VERTEX),dFdy(VERTEX)));
        if(dot(local,n)<0.)local=-local;
        float sun=max(.23,1.28*COLOR.g);
        float growth=smoothstep(.71,1.21,COLOR.r*.84+.83*n.y-.19+.39*(tiny.g-.48));
        vec3 fern=texture(lichen_tex,p*.149).rgb;
        earth=mix(earth*vec3(1.42,1.54,1.76),fern*vec3(.34,.48,.21),growth*.89)*sun;
        NORMAL=normalize(mat3(VIEW_MATRIX)*mix(n,local,.39));
    }
    earth*=mix(.45,1.,smoothstep(-.37,2.1,world_pos.y+noise*.36));
    float damp=km_weather.x;
    if(UV2.y>15968.&&UV2.y<23675.&&UV2.x<43.){
        float berm=smoothstep(15968.,16245.,UV2.y)*(1.-smoothstep(23454.,23675.,UV2.y));
        float widen=.609*tiny.g+.421*noise;
        float turned=smoothstep(.094,.66,widen-.12*cover);
        float verge=smoothstep(1.02,4.42,UV2.x+.66*tiny.g)*(1.-smoothstep(15.,43.,UV2.x));
        vec3 rough_meadow=mix(earth*vec3(.94,1.036,.791),dry*vec3(.37,.45,.213)+grass*.344,.04+.407*turned);
        earth=mix(earth,rough_meadow,verge*berm*(1.-cover*.77)*(1.-steep*.81));
    }
    // Blades close over the gravel from the field side in ragged tongues.
    float dust=1.-smoothstep(.22,1.04,UV2.x+.50*(noise-.5)+.74*(tiny.g-.48));
    if(dust>.0){
        vec3 top=texture(gravel_tex,p/1.94).rgb*.66;
        vec3 chips=texture(shingle,world_pos.xz*1.193).rgb*.84;
        top=mix(top,chips,1.-smoothstep(.19,.984,UV2.x+.376*(noise-.487)));
        vec3 leaves=texture(leaves_tex,p/1.67).rgb;
        earth=mix(earth,mix(leaves,top,smoothstep(.21,.76,noise+.33*tiny.g)),dust);
        rockN=mix(rockN,texture(gravel_nr,p/1.94).rgb,dust);
        turf*=1.-dust;
    }
    if(UV2.x<7. && UV2.y<6000. && abs(UV.x-UV2.y)<3.){
        float s=UV2.y;
        float culvert=-99.;
        if(UV.y<0.){
            culvert=max(min(s-265.,337.-s),min(s-729.,808.-s));
            culvert=max(culvert,max(min(s-923.,1132.-s),min(s-1193.,1267.-s)));
            culvert=max(culvert,min(s-1485.,1578.-s));
        }else{
            culvert=max(min(s-3467.,3605.-s),min(s-4907.,4968.-s));
            culvert=max(culvert,max(min(s-5017.,5113.-s),min(s-5848.,5923.-s)));
        }
        float lateral=UV2.x-1.21*(noise-.51)-.44*(tiny.g-.48);
        float scatter=smoothstep(-5.,3.,culvert)*smoothstep(1.16,2.76,lateral)*(1.-smoothstep(4.34,5.76,lateral));
        scatter*=.52+.47*smoothstep(.19,.62,noise+.43*(tiny.g-.48));
        if(scatter>0.) {
            vec3 gravel=texture(gravel_tex,p/2.39).rgb;
            vec3 silt=texture(shingle,p/2.66).rgb;
            vec3 talus=mix(gravel*.586,silt*.55,smoothstep(.14,.74,noise+.37*(tiny.r-.38)))*vec3(.71,.73,.789);
            earth=mix(earth,talus,scatter);
            rockN=mix(rockN,texture(gravel_nr,p/2.39).rgb,scatter);
            turf*=1.-scatter;
        }
    }
    float saturated=0.;
    if(UV.y>0. && UV2.x<9.5 && UV2.y>6430. && UV2.y<12400. && abs(UV.x-UV2.y)<3.){
        float border=smoothstep(6450.,6690.,UV2.y)*(1.-smoothstep(12215.,12362.,UV2.y));
        vec3 chips=texture(shingle,p/1.53).rgb;
        vec3 gravel=texture(gravel_tex,p/2.54).rgb;
        vec3 rough=texture(gravel_nr,p/2.54).rgb;
        float strata=texture(noise_tex,vec2(UV.x*.086+.27*UV2.x,UV2.x*.73)).g;
        float side=UV2.x+.809*(tiny.g-.48)+2.25*(noise-.437)+.532*(tiny.b-.33);
        float verge=(1.-smoothstep(2.35,5.17,side))*.82+.18*(1.-smoothstep(2.65,7.8,side));
        float ravel=smoothstep(.04,.69,strata+.47*(.5-tiny.b)+.32*(.5-noise));
        float cover_talus=border*clamp(verge*(.544+.68*ravel)+.33*(ravel-.33),0.,1.);
        cover_talus*=smoothstep(.42,1.08,UV2.x)*(1.-smoothstep(5.8,9.33,UV2.x));
        saturated=damp*cover_talus*smoothstep(.36,.736,tiny.g+.24*strata);
        vec3 scree=mix(gravel*.52,chips*.497,smoothstep(.31,.713,noise*.63+tiny.g*.68));
        vec3 brim=scree*vec3(.69,.608,.566)*(.74+.53*ravel);
        vec3 silt=mix(brim,vec3(.037,.029,.019)*(.61+rough.g),smoothstep(.282,.779,strata));
        vec3 litter=texture(wrack,p*.636).rgb;
        float smother=smoothstep(.35,.76,tiny.r+.33*strata+.127*tiny.b);
        silt=mix(silt*1.261,litter*1.211,.231+.37*smother);
        earth=mix(earth,silt,.962*cover_talus);
        rockN=mix(rockN,rough,cover_talus*(1.-.52*saturated));
        turf*=1.-.962*cover_talus;
    }
    if(wash>0.001) {
        float ground=smoothstep(.04,.79,wash+.37*(noise-.51)+.23*(tiny.g-.48));
        vec3 alluvial=texture(gravel_tex,p*.26).rgb;
        vec3 river_stones=texture(quartz_tex,p*.08).rgb;
        float strata=smoothstep(.17,.69,steep+.46*large);
        vec3 brook=mix(alluvial,river_stones,strata)*vec3(.82,.88,.92);
        earth=mix(earth,brook*(1.12-.46*wash+.32*noise),ground);
        rockN=mix(rockN,texture(gravel_nr,p*.26).rgb,ground);
        damp=max(damp,.47*wash);
        turf*=1.-ground;
    }
    if(UV.y>289.&&UV.y<880.&&UV2.y>720.&&UV2.y<2768.&&abs(UV.x-UV2.y)<3.){
        vec3 field=texture(paddock_tex,(UV-vec2(720.,284.))/vec2(2048.,768.)).rgb;
        float border=smoothstep(.04,.9,field.r+.27*(tiny.g-.48));
        float rows=field.g+.18*(noise-.53)+.071*(tiny.g-.5);
        vec3 pasture=mix(vec3(.014,.038,.009),vec3(.075,.111,.023),smoothstep(.0,.54,rows));
        pasture=mix(pasture,vec3(.163,.101,.017),smoothstep(.49,1.05,rows));
        vec3 hay=mix(meadow*vec3(1.,.84,1.1),dry*vec3(.54,.91,1.6),smoothstep(.28,.92,rows));
        vec3 cut=pasture*(.35+.34*large+.21*noise)+hay*.064;
        vec3 top=texture(gravel_tex,p*.267).rgb;
        vec3 lane=mix(.12+vec3(.049,.031,.013),top,.61)*(.45+.57*noise+.14*tiny.g);
        vec3 mow=mix(cut,lane,field.b);
        earth=mix(earth,mow,border);
        turf*=1.-border;
        rockN=mix(rockN,texture(gravel_nr,p*.27).rgb,field.b*border);
    }
    if(UV2.y>16054.&&UV2.y<23590.&&abs(UV.y)<1022.&&abs(UV.x-UV2.y)<3.){
        vec2 st=(vec2(UV.x,-UV.y)-vec2(15872.,-1024.))/vec2(8192.,2048.);
        vec4 field=texture(acre_tex,st);
        float mask=clamp(field.a+.32*field.a*(1.-field.a)*(tiny.g-.48),0.,1.);
        float stalks=smoothstep(.011,.148,field.r-field.g);
        vec3 texture_colour=texture(straw_tex,vec2(p.y*.178,p.x*.242)).rgb;
        float scatter=.59+.283*large+.29*noise+.24*tiny.g;
        float stuff=clamp(mix(meadow.g*4.62,texture_colour.r*3.86,stalks),.43,1.52);
        vec3 worked=field.rgb*scatter*(.76+.18*stuff);
        float soften=1.-smoothstep(.17,.8,incline);
        vec3 fleck=texture(noise_tex,vec2(p.y*.058,p.x*.074)).rgb;
        float detail=clamp(.5+1.24*tiny.r+.53*(fleck.g-.46),.32,1.56);
        worked*=mix(.67+.289*detail,detail,stalks*.468);
        earth=mix(earth,worked,mask*soften*smoothstep(.796,.981,n.y));
        float hay=step(abs(texture(acreages,st).r*255.-8.),.5)*(1.-smoothstep(210.,560.,dist));
        turf*=1.-mask*(1.-hay*.94);
        if(dist<288.&&mask>.1)tillage(st,UV,p,tiny,dry,dist,soften*mask,earth,rockN);
        if(abs(UV.y)<392.&&abs(UV.y)>66.){
            vec4 row=texture(farm_tex,vec2(st.x,UV.y>0.?.25:.75));
            if(dot(row.zw,row.zw)>.21){
                vec2 local=vec2(dot(p-row.xy,row.zw),dot(p-row.xy,vec2(-row.w,row.z)));
                if(abs(local.x)<62.&&abs(local.y)<43.)yard(local,p,dist,UV.y>0.?-1.:1.,tiny,earth,rockN);
            }
        }
        if(abs(UV.y)<195.&&UV2.y>16172.&&UV2.y<23512.){
            float path_d=texture(lane_tex,vec2(st.x,UV.y>0.?.25:.75)).r;
            float offset=abs(UV.y)-path_d;
            if(abs(offset)<9.){
                float wiggle=.114*sin(UV.x*.432)+.195*sin(UV.x*.18)+.039*(tiny.r-.5);
                float mid=offset+wiggle;
                float r=abs(abs(mid)-.999-.047*sin(UV.x*.73113));
                float shoulder=mix(1.,.34,smoothstep(.34,2.1,abs(mid)));
                vec3 gravel=texture(gravel_tex,p*.41).rgb;
                float rut=1.-smoothstep(.079,.54,r+.33*(tiny.g-.48));
                float trace=1.-smoothstep(.27,1.13,r+.174*(detail-.89));
                float tread=abs(fract(UV.x*3.44+abs(mid)*.83)-.5);
                float teeth=1.-smoothstep(.018,.169,tread);
                float furrow=(1.-smoothstep(.084,.276,r))*teeth*(1.-smoothstep(8.,49.,dist));
                vec3 earth_dirt=mix(vec3(.103,.061,.037),gravel*vec3(.76,.52,.33),.56)*detail;
                earth_dirt*=1.-.24*furrow-.069*sin(r*46.)-.37*damp;
                vec3 soil=mix(grass*(1.15+.45*shoulder),dry*vec3(.45,.45,.22),.27+.29*trace);
                soil=mix(soil,earth_dirt*1.49,.62*trace);
                soil=mix(soil,earth_dirt,rut);
                float veil=1.-smoothstep(1.71,2.98,abs(mid)+.57*(tiny.b-.48));
                float lengthwise=smoothstep(16172.,16248.,UV2.y)*(1.-smoothstep(23371.,23508.,UV2.y));
                float mask_lane=veil*lengthwise*soften;
                earth=mix(earth,soil,mask_lane);
                turf*=1.-mask_lane*max(rut,.55*trace);
                rockN=mix(rockN,texture(gravel_nr,p*.41).rgb,mask_lane*trace);
            }
        }
    }
    if(UV2.y>23562.&&UV2.y<28000.&&abs(UV.y)<1024.&&abs(UV.x-UV2.y)<3.){
        vec2 st=(vec2(UV.x,-UV.y)-vec2(23000.,-1024.))/vec2(5632.,2048.);
        vec4 parcel=texture(linden_tex,st);
        vec3 fields=parcel.rgb*(.832+.22*noise+.15*tiny.g+.09*(large-.5));
        float lawn=0.;
        if(dist<662.){
            vec2 pixel=vec2(5632.,2048.);
            vec2 probe=st*pixel-.5+.41*(tiny.rg-.5);
            vec2 f=smoothstep(vec2(0.),vec2(1.),fract(probe));
            vec2 base=floor(probe)+.5;
            vec4 weight=mix(mix(field_tint(base/pixel),field_tint((base+vec2(1.,0.))/pixel),f.x),
                         mix(field_tint((base+vec2(0.,1.))/pixel),field_tint((base+vec2(1.,1.))/pixel),f.x),f.y);
            weight*=1.-smoothstep(246.,662.,dist);
            if(weight.r>.001){
                float x=UV.x-26000.;
                float d=abs(UV.y);
                float strip=d-13.63+sign(UV.y)*sward(x);
                float shifted=strip+.061*sin(x*.518)+.134*(tiny.r-.5);
                float cycle=fract(shifted/5.873+.5)-.5;
                float row=abs(cycle)*5.873;
                float cut=.5+.5*cos(31.3*shifted);
                float close=1.-smoothstep(.043,.212,fwidth(shifted));
                float laying=1.-smoothstep(.164,.89,row);
                float path=abs(row-1.026);
                float groove=1.-smoothstep(.141,.372,path);
                float fallow=.66+.46*tiny.b+.12*tiny.r;
                vec2 flow=vec2(strip*.367,x*.227)+.027*(tiny.rb-.48);
                vec3 straw=texture(straw_tex,flow,-.642).rgb;
                vec3 mix_stalks=texture(straw_tex,vec2(p.y*.897,p.x*.834),-.432).rgb;
                vec3 weed=texture(meadow_tex,p*.478).rgb;
                vec3 rind=.74*straw+.26*mix_stalks;
                vec3 floor_tint=vec3(.864,.903,.983)*rind+.123*fields;
                float relief=1.-smoothstep(.33,1.67,fwidth(strip));
                float crops=1.+(.5-cut)*.641*close-(.342*groove+.13*laying)*relief;
                float greens=smoothstep(.467,.738,.761*tiny.r+.42*texture(noise_tex,p/18.).b);
                vec3 stalk=mix(floor_tint,min(weed*vec3(.82,.93,.616),.71*floor_tint),.626*greens);
                vec3 near_soil=stalk*clamp(fallow*crops,.41,1.81)*(.853+.157*noise);
                float visibility=1.-smoothstep(27.,370.,dist);
                fields=mix(fields,near_soil,(.417+.567*visibility)*weight.r);
                vec3 grit=texture(gravel_nr,p*.611).rgb;
                rockN=mix(rockN,grit,.798*weight.r*visibility);
            }
            if(weight.g>.001){
                vec3 grit;
                float pond;
                vec3 farm=turned(vec2(UV.x-26000.,abs(UV.y)),tiny,vec3(.126,.067,.039),noise,dist,grit,pond);
                float soft=(.688+.311*(1.-smoothstep(106.,373.,dist)))*weight.g;
                fields=mix(fields,farm,soft);
                rockN=mix(rockN,grit,.983*soft);
                saturated=max(saturated,pond*soft);
            }
            float glen=smoothstep(27038.,27110.,UV.x)*(1.-smoothstep(27254.,27376.,UV.x));
            glen*=smoothstep(6.7,16.3,abs(UV.y))*(1.-smoothstep(135.,288.,abs(UV.y)));
            float passage=UV.y<0.?min(abs(UV.x-25059.),abs(UV.x-25513.)):abs(UV.x-26931.);
            float gateway=(1.-smoothstep(2.28,3.257,passage+.726*(tiny.b-.5)))*(1.-smoothstep(10.,14.,abs(UV.y)));
            float cover_grass=clamp(weight.a+weight.b+glen+gateway,0.,1.);
            if(cover_grass>.001){
                vec4 track=textureLod(alpway,vec2(st.x,UV.y>0.?.25:.75),0.);
                float lane=max(gateway,smoothstep(.011,.541,weight.b));
                vec3 tint=mix(fields,earth,glen);
                float bare;
                vec3 pasture=lea(UV,p,tint,tiny,dist,track,lane,cover_grass,rockN,saturated,bare);
                lawn=cover_grass*(1.-bare);
                fields=mix(fields,pasture,cover_grass);
                earth=mix(earth,pasture,max(glen,gateway)*(1.-smoothstep(131.,477.,dist)));
            }
        }
        float level=parcel.a*(1.-smoothstep(.03,.24,1.-max(0.,n.y)+.043*(noise-.5)));
        earth=mix(earth,fields,level);
        turf=mix(turf,lawn,level);
    }
    if(UV2.y>3775.&&UV2.y<3912.&&UV2.x<54.&&abs(UV.x-UV2.y)<3.)
        almweide(UV2.yx,UV.y<0.,p,tiny,dist,earth,rockN,saturated,turf);
    if(turf>.004){
        vec4 field=turf_state(p);
        float verge=1.-smoothstep(.4,1.7,UV2.x);
        float ripe=field.r+turf_climate(UV2.y)+.12*verge-.10*COLOR.r;
        vec3 sod=turf_colour(ripe,field.g);
        float close=1.-smoothstep(9.,74.,dist);
        // The photographed sward supplies clover, moss and dead stems between the tufts.
        vec3 mat=texture(grazed,p*.391+.05*(tiny.rg-.5),-.5).rgb;
        vec3 weave=texture(grazed,vec2(.781*p.x-.433*p.y,.433*p.x+.781*p.y)*.63,-.3).rgb;
        // A bank is seen from its side, there the plan view would stretch into streaks.
        float bank=smoothstep(.90,.72,n.y);
        if(bank>.004){
            vec2 wall=abs(n.x)>abs(n.z)?world_pos.zy:world_pos.xy;
            float turn=smoothstep(.0,.22,abs(abs(n.x)-abs(n.z)));
            vec3 face=texture(grazed,wall*.391,-.5).rgb,rough=texture(grazed,wall.yx*.71+.37,-.3).rgb;
            mat=mix(mat,face,bank*(.45+.55*turn));
            weave=mix(weave,rough,bank*(.45+.55*turn));
        }
        float body=dot(mix(mat,weave,.45),vec3(3.1,4.4,.9));
        sod*=mix(1.,clamp(.28+.76*body,.25,1.75),.38+.50*close);
        sod=mix(sod,mat*vec3(.94,.84,1.25)*(.66+.55*field.g),.30*close);
        // Seen from above there is shade between the stems, along the slope only lit tips.
        vec3 look=mat3(INV_VIEW_MATRIX)*VIEW;
        float graze=1.-clamp(dot(look,n),0.,1.);
        float tips=smoothstep(.34,.96,graze);
        float mound=field.g*.62+field.a*.38;
        sod*=mix(.66+.30*mound,1.01+.20*(mound-.5),tips);
        float into=pow(clamp(-dot(look,km_sun.xyz)*.5+.5,0.,1.),6.);
        sod*=1.+.34*into*tips*smoothstep(.2,1.4,km_sun.w);
        earth=mix(earth,sod,turf);
        vec2 e=vec2(.42,0.);
        vec2 lift=vec2(texture(field_tex,(p+e)*.0048828125).g-texture(field_tex,(p-e)*.0048828125).g,
                       texture(field_tex,(p+e.yx)*.0048828125).g-texture(field_tex,(p-e.yx)*.0048828125).g);
        // On a slope and in the wet these swells would shine like water.
        lift*=(1.-smoothstep(60.,330.,dist))*.80*smoothstep(.70,.95,n.y)*(1.-.55*km_weather.x);
        rockN=mix(rockN,vec3(.5-lift.x,.5-lift.y,.5),turf*.86);
    }
    float snow=clamp(km_weather.y+smoothstep(694.,932.,world_pos.y+large*130.)*COLOR.b,0.,1.);
    float frost=snow*smoothstep(.055,.56,n.y+tiny.g*.25);
    if(frost>.001)earth=mix(earth,texture(powder_tex,p/6.).rgb*(.84+.26*noise),frost);
    ALBEDO=max(earth,vec3(.003))*mix(1.,.63,damp*(1.-frost));
    ROUGHNESS=clamp(.93-.14*steep-damp*(.31+.25*steep)+.065*tiny.r,.24,.99);
    vec3 bump=vec3(rockN.r-.5,(tiny.b-.5)*.49,rockN.g-.5);
    NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*bump*.83);
    float canopyShade=forestShade(world_pos,CAMERA_POSITION_WORLD);
    ALBEDO*=1.-canopyShade*vec3(1.,.934,.84);
    float diffuseCover=grove_light(world_pos.xz);
    ALBEDO*=1.-diffuseCover*vec3(.511,.456,.338);
    AO*=1.-.294*diffuseCover;
    ROUGHNESS=max(.177,ROUGHNESS-.439*saturated);
    SPECULAR=(.24+.23*damp+.17*saturated)*(1.-canopyShade);
}
