shader_type spatial;
render_mode specular_schlick_ggx,diffuse_burley;
global uniform vec4 km_weather;
#include "res://Shaders/returnwet.gdshaderinc"
uniform sampler2D apron_ao:filter_linear_mipmap,repeat_disable;
uniform sampler2D freight_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D floor_tex: source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D nr_tex: filter_linear_mipmap,repeat_enable;
uniform sampler2D tread_tex: source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex: filter_linear_mipmap,repeat_enable;
uniform sampler2D patch_tex: filter_linear_mipmap,repeat_enable;
float stripe(float pos,float w,float aa){return 1.-smoothstep(w-aa,w+aa,abs(pos));}
void fragment(){
    vec2 p=UV;
    float rain=km_weather.x;
    vec2 jut=p/9.;
    vec3 concrete=texture(floor_tex,jut).rgb;
    vec3 dirt=texture(tread_tex,p/4.61).rgb;
    vec3 nr=texture(nr_tex,jut).rgb;
    vec3 noise=texture(noise_tex,p/27.).rgb;
    vec3 fine=texture(noise_tex,p/3.73).rgb;
    vec3 patch=texture(patch_tex,p/vec2(23.,39.)).rgb;
    float along=p.y, x=abs(p.x), q=UV2.x, gap=UV2.y;
    float ax=clamp(.56*fwidth(p.x),.003,.49);
    float ay=clamp(.56*fwidth(p.y),.004,.49);
    float track=abs(fract((x+noise.y*.86)/6.7)-.5)*6.7;
    vec3 base=mix(concrete*.65,dirt*1.1,.38+noise.y*.21);
    float dark=1.-smoothstep(.06,.41,abs(track-.92));
    float grate=stripe(gap-1.42,.135,ax);
    vec2 slab=abs(fract((p+vec2(.3,0.))/vec2(6.7,5.))-.5)*vec2(6.7,5.);
    float seam=max(stripe(slab.x,.012,ax),stripe(slab.y,.012,ay));
    base*=(1.-.37*(seam+dark*noise.r)-.36*patch.g)*(.71+.31*noise.r+.22*fine.g);
    float marking=max(.76*stripe(gap-1.79,.058,ax),stripe(q-1.25,.122,ax));
    float dashed=step(.29,fract((along+2.6)/8.));
    float lanes=max(stripe(slab.x,.061,ax)*dashed,stripe(slab.y,.057,ay))*smoothstep(4.,14.,gap);
    if(COLOR.r<.5){
        float along_bay=abs(fract((along-21809.)/2.95+.5)-.5)*2.95;
        float bay_len=stripe(along-21819.3,10.36,ay);
        float entry=stripe(x-18.7,2.77,ax);
        float car_line=max(stripe(along_bay,.047,ay)*entry,stripe(x-21.42,.076,ax))*bay_len;
        float crosswalk=stripe(x-15.15,7.81,ax)*step(.46,fract((x+.31)*1.3))*stripe(along-21833.,1.04,ay);
        float bar=stripe(x-11.14,.085,ax)*dashed*(1.-stripe(along-21791.,23.,ay));
        lanes=max(car_line,max(crosswalk,bar));
        float stamp=stripe(x-43.12,2.71,ax)*stripe(along-21796.,38.28,ay)*
                       stripe(abs(fract(along/3.5+.5)-.5)*3.5,.059,ay);
        lanes=max(stamp,lanes);
        base=base*(.984-.089*patch.r);
    }
    float stop=0.;
    float smear=0.;
    if(COLOR.r>.5){
        stop=texture(apron_ao,(p-vec2(-160.,12600.))/vec2(256.,3200.)).r;
        stop=max(stop,.34*(1.-smoothstep(.46,1.14,gap)));
        float bay=1.-smoothstep(.18,.92,abs(fract(along*.0231+x*.0021)-.5)*2.);
        lanes*=mix(.67,.18,bay)*(.71+.34*fine.r);
        marking*=.91-.28*patch.r;
        float skid=abs(fract((x+3.1*noise.r+2.1*sin(along*.041))/8.)-.5)*8.;
        float rubber=(1.-smoothstep(.11,.29,abs(skid-1.06)))*smoothstep(.39,.75,patch.r+.46*noise.r);
        vec3 haul=texture(freight_tex,p/vec2(32.,128.)+vec2(.5,.0)).rgb;
        smear=haul.g;
        base*=clamp(1.-.231*rubber-.43*haul.r-.288*haul.g-.354*haul.b,.35,1.);
        lanes*=1.-.62*haul.r-.38*haul.g;
        marking*=1.-.42*haul.r-.76*haul.b;
        base*=.98-.102*stop-.078*noise.b;
        if(p.x>0. && along>14120. && along<14263.){
            float span=stripe(along-14177.,46.9,ay);
            float outer=stripe(x-7.64,.073,ax)*span;
            float rack=max(stripe(x-18.96,.091,ax),stripe(x-7.841,.057,ax));
            float zone=stripe(x-13.41,5.63,ax);
            float storage=stripe(along-14153.24,17.846,ay);
            float rail=stripe(abs(along-14153.24)-17.846,.086,ay)*zone;
            float mark=stripe(along-14171.893,1.083,ay);
            float hatched=stripe((fract((along-x*.814)/1.07)-.5)*1.07,.171,ax+ay);
            float lane=stripe(x-20.749,.083,ax)*step(.38,fract(along*.251))*stripe(along-14197.,56.832,ay);
            float weathered=(.42+fine.r*.894)*(1.-.56*haul.g-.31*patch.r);
            float stripefront=max(outer,max(mark*hatched*zone,max(rack*storage,rail)));
            float apron=stripe(along-14190.,56.7,ay)*stripe(x-26.47,20.103,ax);
            float crossing=stripe(along-14209.81,.86,ay)*zone*step(.421,fract(x*.941));
            vec2 yard=p-vec2(17.257,14223.581);
            float berth=stripe(yard.x+.674,3.892,ax)*stripe(abs(yard.y+.097*yard.x+10.617)-1.739,.061,ay+.12*ax);
            base*=1.-.08*apron;
            lanes=lanes*(1.-apron*.836)+crossing*weathered;
            marking=max(marking,max(stripefront,max(berth,lane))*weathered);
            float turn=length(p-vec2(33.07,14184.68))+.13*noise.b;
            float trace=stripe(abs(turn-10.74)-.928,.18,ax+ay+.087)*stripe(along-14179.91,12.077,ay);
            smear+=trace*.271;
            base*=1.-trace*.32*(.61+fine.r*.731);
        }
        if(p.x<0. && along>13626. && along<13676.){
            float hatch=stripe(along-13651.4,1.41,ay)*stripe(x-11.21,5.08,ax);
            float leg=stripe((fract(x/1.03)-.5)*1.03,.236,ax);
            float bed=(fract((along-13645.685)/4.404)-.5)*4.404;
            float slot=stripe(along-13650.1,6.777,ay);
            float tees=max(stripe(bed,.059,ay)*stripe(x-44.877,8.589,ax),
                       stripe(abs(x-44.877)-8.566,.074,ax)*stripe(bed,.416,ay));
            float lay=stripe(abs(along-13660.09)-1.995,.062,ay)*stripe(x-29.303,7.45,ax);
            float band=stripe(x-36.72,.126,ax)*stripe(along-13660.09,2.11,ay);
            float wear=(.47+fine.g*.719)*(1.-.39*haul.g-.23*patch.r);
            lanes*=1.-.89*stripe(along-13657.48,14.,ay)*stripe(x-37.71,23.42,ax);
            marking=max(marking,max(hatch*leg,band)*wear);
            lanes=max(lanes,max(slot*tees,lay)*wear);
            vec2 hub=p-vec2(-21.,13650.);
            float tyre=abs(abs(length(hub)-11.2-noise.g*.263)-.979);
            float reach=(1.-smoothstep(.102,.26,tyre))*smoothstep(-2.,7.,hub.x+hub.y);
            float trail=(1.-smoothstep(.139,.358,abs(abs(bed)-1.166)))*slot*stripe(x-42.112,9.54,ax);
            float tar=(reach+.57*trail)*(.36+.429*noise.b+.21*fine.b);
            base*=1.-tar*.349;
            smear+=tar*.247;
        }
    }
    float worn=clamp(.36+fine.b*.84-.67*patch.g-1.31*dirt.b-.28*dark,0.,1.);
    // Rain blackens the concrete between the lines, the paint stays readable.
    base*=1.-.64*rain;
    base=mix(base,vec3(.69,.49,.108)*(1.-.18*rain),marking*worn);
    base=mix(base,vec3(.69,.673,.602)*(1.-.18*rain),lanes*worn);
    base=mix(base,vec3(.041,.045,.049)*(.65+.26*sin(along*86.)),grate);
    float puddle=rain*smoothstep(.485,.61,.41*noise.r+.27*noise.b+.25*patch.b+.29*rain+.1*dark-.16+.17*smear);
    ALBEDO=mix(base*(1.-puddle*.24),vec3(.52,.56,.58),km_weather.y*(.72-.33*dark));
    ROUGHNESS=clamp(.79+.12*nr.b-rain*.51-puddle*.25+km_weather.y*.27,.078,.97);
    SPECULAR=.31+rain*.28+puddle*.16;
    NORMAL_MAP=vec3(nr.rg,1.);
    NORMAL_MAP_DEPTH=(.6-.31*rain)*(1.-puddle*.83);
    vec3 shine=vec3(0.);
    vec3 world=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    vec4 dome;
    film(world,CAMERA_POSITION_WORLD,rain,puddle,abs(dot(VIEW,NORMAL)),mix(fine.rg,nr.rg,.35),fine.g,.428*dark,ALBEDO,shine,NORMAL_MAP,dome);
    RADIANCE=dome;
    ALBEDO*=1.-.546*stop;
    AO=1.-.73*stop;
    AO_LIGHT_AFFECT=.7;
    float patch_occlusion=tyre_shadow(world);
    shine*=1.-patch_occlusion;
    ALBEDO*=1.-patch_occlusion*.637;
    SPECULAR*=1.-patch_occlusion;
    ROUGHNESS=mix(ROUGHNESS,.695,patch_occlusion);
    AO*=1.-patch_occlusion;
    EMISSION=shine*(1.-.375*stop);
}
