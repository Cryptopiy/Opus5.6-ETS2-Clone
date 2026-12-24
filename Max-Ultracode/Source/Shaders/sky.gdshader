shader_type sky;
render_mode disable_fog;
uniform sampler2D panorama : filter_linear_mipmap,repeat_enable;
uniform sampler2D layer_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D patchy : filter_linear_mipmap,repeat_enable;
uniform sampler2D cirrus : filter_linear_mipmap,repeat_enable;
uniform vec3 sun_dir=vec3(.5,.4,-.7);
uniform vec3 sun_tint : source_color=vec3(1.,.95,.89);
uniform vec3 sky_tint : source_color=vec3(.96,.97,1.);
uniform vec3 haze : source_color=vec3(.67,.75,.86);
uniform vec3 grade=vec3(1.,1.,0.); // exposure, visible solar disk, extra cloud opacity
uniform vec3 horizon=vec3(.29,.0,.0); // HDRI light v, storm, full night
uniform float veil=0.;
uniform vec3 bounce=vec3(0.); // sunlight returned by the ground, linear
uniform float first_light=0.;
uniform float lightning=0.;
uniform float clock_secs=0.;
const float HALF_PI_R=0.15915494309;
void sky(){
    vec3 d=EYEDIR;
    float angle=atan(d.x,-d.z)-atan(sun_dir.x,-sun_dir.z);
    float elevation=asin(clamp(d.y,-1.,1.))/PI;
    float sun_h=asin(clamp(sun_dir.y,-1.,1.))/PI;
    float src_h=.5-horizon.x;
    float v=.5-elevation;
    if(elevation>0.){
        v=elevation<sun_h ? .5-elevation*src_h/max(sun_h,.001) : horizon.x*(.5-elevation)/max(.5-sun_h,.001);
    }
    vec2 uv=vec2(.6+angle*HALF_PI_R,clamp(v,.001,.999));
    float nds=clamp(dot(d,sun_dir),0.,1.);
    float drift=clock_secs*.00037;
    float wind=drift*(1.-pow(nds,12.));
    vec3 panorama_rgb=textureLod(panorama,uv+vec2(wind*.46,0.),AT_CUBEMAP_PASS?3.:0.).rgb;
    vec3 layer=textureLod(layer_tex,vec2(uv.x+wind,.5-elevation),AT_CUBEMAP_PASS?3.:.25).rgb;
    vec2 clouds=d.xz/max(.055,d.y+.085);
    float noise=textureLod(cirrus,clouds*.095+vec2(drift,.63*drift),AT_CUBEMAP_PASS?3.:1.).r;
    float shape=smoothstep(.22,.74,noise);
    vec3 c=panorama_rgb*sky_tint;
    // Leave room above the haze for local convection. The upper, rarified sky is bluer.
    float blue=(1.-horizon.z)*(1.-grade.z)*smoothstep(.15,.43,sun_dir.y)*smoothstep(.018,.28,d.y);
    vec3 clear=mix(vec3(.491,.684,.898),vec3(.081,.241,.536),smoothstep(.0,.37,d.y));
    clear*=mix(1.,.51,smoothstep(.22,1.,d.y));
    c=mix(c,min(c,clear*1.14),blue*.88*(1.-pow(nds,12.)));
    vec3 overcast=mix(layer,layer*(.35+.81*shape)*vec3(.64,.77,.94),horizon.y);
    // A light rain falls from a torn ceiling: dark bellies overhead, a bright rift over the horizon.
    float torn=smoothstep(.12,.40,horizon.y)*(1.-smoothstep(.66,.95,horizon.y));
    if(torn>.01){
        float second=textureLod(cirrus,clouds*.041+vec2(.37+drift*.6,.12),AT_CUBEMAP_PASS?3.:1.).g;
        float rift=smoothstep(.50,.78,second+.10*(noise-.47))*smoothstep(.0,.07,d.y);
        float belly=smoothstep(.40,.72,noise*.6+second*.4);
        overcast*=mix(1.,.66+.30*(1.-belly)+.92*rift*(1.-smoothstep(.18,.62,d.y)),torn);
    }
    c=mix(c,overcast*sky_tint,grade.z);
    c*=1.-horizon.y*.15*(1.-shape);
    float low_sun=1.-smoothstep(.102,.335,sun_dir.y);
    float golden=low_sun*(1.-grade.z)*(1.-horizon.z);
    if(golden>.001){
        // Resolve the lower evening bank independently of the direct beam.
        vec2 puff_uv=vec2(.34+angle*HALF_PI_R+drift*.29,.44-elevation*.78);
        vec3 billows=textureLod(patchy,puff_uv,AT_CUBEMAP_PASS?3.:0.).rgb;
        float bank=smoothstep(.15,.55,billows.r/billows.b-.41);
        float relief=clamp(billows.r*.45+.22*shape,.0,1.42);
        vec3 filtered=c/(1.+.47*max(c.x,max(c.y,c.z)));
        filtered=mix(filtered,vec3(.69,.425,.26),pow(nds,18.)*.32);
        // Away from the sun the low sky is a pale rose over a blue band, overhead it is deep blue.
        float toward=smoothstep(-.45,.9,dot(normalize(d.xz+vec2(1e-5)),normalize(sun_dir.xz)));
        vec3 cool=mix(vec3(.93,.82,.86),vec3(.62,.70,.90),smoothstep(.02,.34,d.y));
        vec3 warm=mix(vec3(1.06,.93,.76),vec3(.80,.85,.95),smoothstep(.10,.62,d.y));
        // The road sees the whole dome. The operator balances the shade of the evening for grey asphalt.
        if(AT_CUBEMAP_PASS){cool=mix(cool,vec3(dot(cool,vec3(.33))),.55);warm=mix(warm,vec3(dot(warm,vec3(.33))),.45);}
        filtered*=mix(cool,warm,toward);
        vec3 storm=mix(vec3(.142,.134,.181),vec3(.91,.437,.245),relief)*(.65+.37*shape);
        filtered=mix(filtered,storm,bank*.79*smoothstep(.01,.12,d.y));
        float glare=pow(nds,270.)*.94+pow(nds,1200.)*1.4;
        filtered+=sun_tint*glare*(.52+.42*shape);
        c=mix(c,filtered,min(1.,golden*1.29));
    }
    c+=sun_tint*pow(nds,32.)*(.35-.178*golden)*grade.y;
    c+=sun_tint*pow(nds,320.)*1.12*grade.y;
    if(first_light>.001){
        // High overcast stays cool while a thin gap between the distant
        // cloud shelf and the ridge admits a shallow orange source.
        float stretch=abs(d.y-sun_dir.y);
        float rim=exp(-stretch*32.)*pow(nds,21.);
        float front=pow(nds,137.);
        float b=clamp(dot(c,vec3(.21,.71,.08)),0.,2.);
        float t=smoothstep(.13,.96,b);
        vec3 bluegray=mix(vec3(.123,.177,.251),vec3(.575,.692,.858),t);
        vec3 lit=bluegray*(.316+.24*b);
        lit*=mix(1.,.621+.272*shape,smoothstep(.03,.166,d.y));
        lit*=mix(1.,.61,smoothstep(.065,.371,d.y));
        lit=mix(lit,vec3(1.,.487,.156)*(.692+.716*b),rim*.891);
        lit+=vec3(1.,.291,.039)*pow(nds,1480.)*(.746+2.826*rim);
        lit*=1.-.232*front*(1.-rim);
        c=mix(c,lit,first_light*(1.-smoothstep(.15,.769,grade.z)));
    }
    c=mix(c,haze,veil*.88);
    c*=grade.x;
    if(AT_CUBEMAP_PASS){
        c=mix(max(vec3(.15,.16,.135)*grade.x*.62+bounce,vec3(.15,.16,.135)*grade.x),c,smoothstep(-.30,.025,d.y));
        c=min(c,vec3(8.));
    }else{
        float disc=smoothstep(.999973,.99999,nds);
        c+=sun_tint*disc*grade.y*13.;
        c+=sun_tint*pow(nds,2400.)*.65*grade.y;
    }
    if(horizon.z>.94){
        // A low silver moon surrounded by fast fragments of the same high cloud
        // bank that the daytime sky uses. Suppress the daylight in the HDR horizon.
        float cloud=dot(panorama_rgb,vec3(.22,.587,.193));
        float haze_fraction=1.-smoothstep(.0,.424,d.y);
        float bank=dot(layer,vec3(.27,.57,.16));
        float under=smoothstep(.04,.631,bank);
        vec2 puff_uv=vec2(.34+angle*HALF_PI_R+drift*.29,.44-elevation*.78);
        vec3 plume=textureLod(patchy,puff_uv,AT_CUBEMAP_PASS?3.:0.).rgb;
        float mist=clamp(.19*shape+.771*under+.22*plume.r/(plume.b+.002)+.157*noise,.0,1.2);
        float scattered=clamp((cloud-.34)*.824,.0,1.);
        float air=1.-.53*grade.z-.17*horizon.y;
        vec3 dusk=vec3(.0099,.0224,.0498)*(.442+.53*haze_fraction+.51*scattered);
        vec3 ink=vec3(.11,.164,.247)*(.176+scattered*.098);
        vec3 over=mix(dusk*.51,ink,.38*shape+.33*under+.19*scattered);
        c=mix(dusk,over,clamp(grade.z+.22*mist,.0,1.))*air;
        float moon_mask=1.-smoothstep(.14,.96,grade.z);
        vec2 crag=vec2(.617+angle*.121+wind,.5-elevation);
        vec3 banks=textureLod(patchy,crag,AT_CUBEMAP_PASS?4.:0.).rgb;
        float silver=smoothstep(.245,.9,.297*banks.b+.664*banks.r);
        float rays=pow(nds,8.)*.047+pow(nds,86.)*.143+pow(nds,1050.)*.355;
        float veil_moon=clamp(.212+.321*mist+.573*silver,.0,1.);
        vec3 beam=vec3(.449,.674,1.)*moon_mask;
        c+=beam*rays*(.069+.635*silver+.19*scattered);
        if(!AT_CUBEMAP_PASS){
            // The apparent angular diameter stays fixed with a zoom lens.
            vec2 disc_uv=vec2(angle*cos(sun_h*PI),PI*(elevation-sun_h))/.00776;
            float disk=1.-smoothstep(.947,1.044,length(disc_uv));
            float basin=smoothstep(.113,.834,textureLod(cirrus,disc_uv*.044,1.).r);
            c+=vec3(.804,.861,.938)*disk*(2.62-.919*basin)*moon_mask;
            c+=beam*pow(nds,11600.)*.611*veil_moon;
            // Keep the few brightest stars in the HDR field. They are behind
            // the travelling cloud layer, so move only the mask, never the stars.
            vec3 star=textureLod(panorama,uv,.0).rgb;
            float skyward=smoothstep(.19,.587,d.y);
            c+=min(vec3(.33),max(star-vec3(3.83),vec3(.0))*.038)*moon_mask*skyward*(1.-veil_moon);
        }
        c=mix(c,vec3(.019,.026,.032),veil*.52);
        if(AT_CUBEMAP_PASS)c=mix(vec3(.018,.021,.027),c,smoothstep(-.21,.016,d.y));
    }
    c+=vec3(.58,.71,1.)*lightning*(shape+.26);
    COLOR=max(vec3(.0005),c);
}
