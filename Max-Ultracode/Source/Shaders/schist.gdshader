shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D trail : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D bryum : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D jetty : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
global uniform vec4 km_motion;
uniform sampler2D bedding : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D slab : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D micro : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D crags : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D flake : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D mat : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D worn : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D hedge : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D bump : repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D relief : repeat_enable,filter_linear_mipmap_anisotropic; // facets and depth of the block picture
uniform sampler2D noise_tex : repeat_enable, filter_linear_mipmap;
global uniform vec4 km_weather;
global uniform vec3 km_lens;
varying vec3 world_position;
varying vec3 world_normal;
// The last fraction of a closing bevel may cover much less than a
// pixel. Do not send an indeterminate normal into a reflection cubemap.
vec3 safe_axis(vec3 v,vec3 fallback){
    float len2=dot(v,v);
    return len2>1.e-17 && len2<1.e17?v*inversesqrt(max(len2,1.e-17)):fallback;
}
vec2 lay(int plane,vec3 v){
    return plane==1?v.xz:plane==0?vec2(v.z+.13*v.y,-v.y+.21*v.z):vec2(v.x-.11*v.y,-v.y+.17*v.x);
}
void vertex(){
    if(UV2.y>.5){
        float r=max(.6,length(MODEL_MATRIX[0].xyz));
        float d=distance(km_lens,MODEL_MATRIX[3].xyz)/r;
        float word=floor(UV2.y+.5)-1.;
        bool mid=word>=1048576.;
        float f=mid?smoothstep(max(26.,14.+11./r),35.,d):smoothstep(8.7,14.,d);
        if(f>.00001){
            vec2 oct=vec2(mod(word,1024.),mod(floor(word/1024.),1024.))/511.5-1.;
            vec3 normal=vec3(oct,1.-dot(abs(oct),vec2(1.)));
            if(normal.z<0.)normal.xy=(1.-abs(normal.yx))*sign(normal.xy);
            VERTEX+=f*vec3(UV,UV2.x);
            NORMAL=safe_axis(mix(NORMAL,safe_axis(normal,NORMAL),f),NORMAL);
        }
    }
    world_position=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    world_normal=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    // Geometry below the water line must not intercept the mirrored view.
    if(CAMERA_POSITION_WORLD.y<-.12 && world_position.y<.022){discard;}
    vec3 n=safe_axis(world_normal,vec3(0.,1.,0.));
    vec3 w=world_position;
    vec3 faceted=safe_axis(cross(dFdx(w),dFdy(w)),n);
    if(dot(faceted,n)<0.)faceted=-faceted;
    n=normalize(mix(n,faceted,.26));
    vec3 importance=pow(abs(n),vec3(3.1));
    importance/=max(.001,dot(importance,vec3(1.)));
    vec3 n1=texture(noise_tex,(w.xz+.48*w.y)/22.7).rgb;
    float low=texture(noise_tex,(w.xz-.27*w.y)/86.7).r;
    vec3 q=w*vec3(.103,-.113,.105)+vec3(.061,-.055,.084)*(n1.r-.5);
    // The grain lies in the plane that a face is closest to. One slanted projection for the whole
    // cutting drew it out into waves. The border between two planes wanders like a joint.
    vec3 lean=abs(n)+vec3(.0,-.16,.0)+.34*(n1.rgb-.5);
    int plane=lean.y>max(lean.x,lean.z)?1:lean.x>lean.z?0:2;
    vec2 stria=lay(plane,w),gx=lay(plane,dFdx(w)),gy=lay(plane,dFdy(w));
    vec3 chip=texture(slab,q.xy).rgb*importance.z+texture(slab,q.zy).rgb*importance.x+texture(slab,q.xz).rgb*importance.y;
    // Angular blocks with moss on the ledges, one repeat in seven metres. Every other stretch of
    // the wall takes the picture mirrored and larger, so the eye does not find the repeat.
    vec2 stone=stria*.137+vec2(.21,.17)*(low-.5);
    vec2 turned=vec2(-stria.x,stria.y)*.103+vec2(.37,.59);
    float other=smoothstep(.43,.57,n1.g);
    vec3 fold=mix(textureGrad(crags,stone,gx*.137,gy*.137).rgb,textureGrad(crags,turned,gx*.103,gy*.103).rgb,other);
    vec3 ledge=textureGrad(relief,stone,gx*.137,gy*.137).rgb,ledge2=textureGrad(relief,turned,gx*.103,gy*.103).rgb;
    ledge2.r=1.-ledge2.r;
    ledge=mix(ledge,ledge2,other);
    vec2 tilt=ledge.rg*2.-1.;
    vec3 mica=textureGrad(micro,stria*.36,gx*.36,gy*.36).rgb;
    vec3 large=textureGrad(flake,stria*.0093,gx*.0093,gy*.0093).rgb;
    float fleck=textureGrad(noise_tex,stria*.44,gx*.44,gy*.44).g;
    float rough=dot(mica,vec3(.33));
    vec3 rock=mix(chip*.62,fold*2.15,.70+.16*low);
    rock*=(.42+rough*1.63+fleck*.13)*(.53+.33*low+large*1.18)*vec3(.93,.945,.96);
    vec3 splinter=texture(bedding,q.xy*1.738).rgb*importance.z+
                  texture(bedding,q.zy*1.738).rgb*importance.x+
                  texture(bedding,q.xz*1.738).rgb*importance.y;
    float seam=clamp(.17+.42*(n1.r-.5)+.055*low,.03,.42);
    vec3 oxide=texture(noise_tex,vec2(w.x+.63*w.z,-w.y*.16)*.36).rgb;
    float wash=smoothstep(.64,.83,oxide.r+.21*(n1.g-.5)+.22*(n1.r-.45));
    float exposure=.79+splinter.g*1.57;
    float ocean=COLOR.b;
    float polished=1.-smoothstep(.42,.56,COLOR.a);
    vec3 layer=mix(rock*exposure*vec3(.90,.905,.90),splinter*(.84+.89*rough+.49*large),seam);
    rock=mix(layer,layer*vec3(1.47,.72,.37),wash*.83);
    vec2 damp_uv=w.xz+vec2(.42,-.33)*w.y;
    vec3 moss=texture(mat,damp_uv*.22).rgb;
    vec3 grass=texture(worn,damp_uv*.17).rgb;
    vec3 alpine=mix(moss*vec3(.72,.84,.57),grass*vec3(.41,.69,.36),.79);
    vec3 green=mix(alpine,texture(hedge,(w.xz-.49*w.y)/6.7).rgb*vec3(.28,.65,.41),.4+.24*low);
    float damp=smoothstep(.35,.76,COLOR.r+.58*(n1.r-.57)+.27*(n1.g-.51));
    float upward=clamp(min(n.y,faceted.y+.29)-.34*tilt.y*(1.-abs(n.y)),0.,1.);
    float mossy=smoothstep(.562,.95,upward+.63*(damp-.55)+.34*(fleck-.5)+.25*(n1.b-.5))*.953;
    vec3 lichen=moss*vec3(.99,.88,.59);
    float stains=smoothstep(.485,.86,.61*damp+.28*upward+.45*(moss.g-.19)+.13*fleck);
    rock=mix(rock,lichen*.711,stains*.61);
    // The broken faces above the sound are glacially polished. Broad bands
    // of quartz follow the outward dip. Oxide marks the vertical drainage runs.
    float runoff=0.;
    if(ocean>.02){
        vec3 a=q*vec3(.817,.966,.817);
        a.y+=.037*low+.021*n1.g;
        vec3 worn_face=texture(jetty,a.xy).rgb*importance.z+
                       texture(jetty,a.zy).rgb*importance.x+
                       texture(jetty,a.xz).rgb*importance.y;
        vec2 cliff_plane=vec2(.623*w.x+.82*w.z,-w.y);
        vec2 flow=vec2(cliff_plane.x*.779,cliff_plane.y*.092);
        vec3 ribbon=texture(noise_tex,flow).rgb;
        float strata=texture(noise_tex,vec2(.18*w.x+.114*w.z,-.773*w.y+.171*w.x+.295*w.z)).g;
        float quartz=smoothstep(.72,.912,.35*n1.r+.41*strata+.26*fleck+.145*n1.b);
        float run=smoothstep(.573,.838,.684*ribbon.r+.219*ribbon.g+.25*oxide.r);
        vec3 gray=worn_face*(.736+1.317*rough+.26*n1.g)*vec3(.93,.91,.917);
        vec3 gneiss=mix(rock,gray,.569+.21*low);
        gneiss=mix(gneiss,vec3(.392,.404,.386),quartz*.677);
        gneiss=mix(gneiss,gneiss*vec3(2.13,.97,.45),.776*run);
        float hanging=smoothstep(.34,.79,n.y+.29*damp+.23*(n1.b-.5));
        mossy=mix(mossy,max(mossy,hanging*smoothstep(.46,.79,damp+.16*(n1.r-.45)+.11*fleck)),ocean);
        green*=mix(vec3(1.),vec3(1.34,.9,.571),ocean);
        if(mossy>.02){
            vec2 velour=cliff_plane*.811+vec2(.738,.411)*w.z;
            vec3 cushion=texture(bryum,velour*.857).rgb;
            float root=smoothstep(.15,.83,stains+fleck*.538-.176*polished);
            green=mix(green*1.14,cushion*vec3(1.406,1.304,1.057),root*.829);
        }
        rock=mix(rock,gneiss,ocean);
        if(polished>.01){
            // Silica and dried lichens pale on the exposed seaward face.
            vec3 weathered=rock*vec3(1.216,1.184,1.107);
            float streaks=texture(noise_tex,vec2(.31*w.z+.631*w.x,.27*w.z+.13*w.y)).g;
            float subaerial=smoothstep(.32,1.436,w.y);
            float freckles=smoothstep(.55,.849,.377*fleck+.361*streaks+.29*oxide.g+.16*moss.g);
            float salt=smoothstep(.53,.827,streaks*.31+mica.r*.36+fleck*.55+.21*gray.g);
            weathered=mix(weathered,vec3(.368,.382,.37),salt*.39*subaerial);
            weathered=mix(weathered,vec3(.481,.238,.041)*(.71+1.4*rough),freckles*.647*subaerial);
            rock=mix(rock,weathered,polished);
            mossy*=1.-.26*polished;
        }
        float rain=km_weather.w;
        vec3 streak=texture(noise_tex,flow*vec2(4.4,1.31)-vec2(.0,km_motion.x*.361)).rgb;
        runoff=clamp(ocean*km_weather.x*(1.-mossy)*(.33+.62*rain)*(run+.11+.32*streak.g),.0,1.);
    }
    vec3 surface=mix(rock*(1.-.16*damp),green*(.65+.55*low),mossy);
    if(UV2.y < -3.93){
        vec3 dust=texture(trail,(UV*vec2(.597,.59))).rgb;
        float path=smoothstep(.03,.81,UV2.x+.185*(fleck-.5)+.208*(n1.b-.5));
        vec3 rockdust=dust*(.692+low*1.41)+vec3(.052,.042,.034);
        float crown=smoothstep(.215,.829,n.y+.29*(damp-.316))*smoothstep(.72,1.52,w.y);
        vec3 turf=grass*vec3(1.536,1.572,.921)*(.564+.978*rough);
        surface=mix(surface,turf,crown*.834);
        surface=mix(surface,rockdust,path);
    }
    // The wrack band is fixed by the tide, not by the local origin of
    // an individual slab. Only the lowest part is washed by each swell.
    float line=w.y+.137*(n1.g-.35)+.12*sin(.897*w.z+.379*w.x+km_motion.x*.86);
    float fringe=(1.-smoothstep(.39,1.09,line+.14*fleck))*ocean;
    float wrack=fringe*smoothstep(-.156,.28,line)*smoothstep(.42,.79,.51*fleck+.39*n1.g+.202*low);
    surface=mix(surface,vec3(.132,.082,.021)*(.66+1.23*rough),wrack*.877);
    float wash_zone=(1.-smoothstep(.084,.652,line))*ocean;
    surface*=1.-.577*wash_zone-.147*fringe;
    float crystal=smoothstep(.31,.83,upward+.21*(n1.g-.5))*km_weather.y*(1.-fringe);
    float gap=smoothstep(.04,.42,ledge.b);
    float ao=clamp(COLOR.g+.24*(n1.g-.41)-.08*(.47-splinter.g*2.7),.18,1.)*mix(mix(.46,1.,gap),1.,mossy*.8);
    ALBEDO=mix(surface*(1.-.27*km_weather.x),vec3(.64,.7,.75),crystal)*ao*mix(1.,.924+.229*km_weather.w,ocean);
    vec3 fine=textureGrad(bump,stria*.255,gx*.255,gy*.255).rgb;
    vec3 across=normalize(cross(abs(n.y)>.96?vec3(1.,0.,0.):vec3(0.,1.,0.),n));
    vec3 side=cross(n,across);
    vec3 along=plane==0?vec3(0.,0.,1.):vec3(1.,0.,0.),down=plane==1?vec3(0.,0.,1.):vec3(0.,-1.,0.);
    n=safe_axis(mix(n,faceted,.16*(1.-mossy))+(1.-.53*crystal)*(.62*((fine.r-.5)*across+(fine.g-.5)*side)+.95*(1.-.75*mossy)*(tilt.x*along+tilt.y*down)),n);
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
    SPECULAR=.27+.15*km_weather.x+.093*runoff+.16*wash_zone;
    ROUGHNESS=clamp(.79+.14*fleck-.35*km_weather.x+.18*mossy-.34*runoff-.54*wash_zone,.119,.97);
    AO=clamp(ao+.14,.37,1.);
    EMISSION=(ALBEDO*(.041+.092*(1.-max(0.,n.y))+ocean*(.171+.127*km_weather.w))
             +polished*(1.-fringe)*(ALBEDO*.134+vec3(.004,.005,.006)))*(1.-km_weather.z);
}
