shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
// Tufts and seed heads on bent cards. Every card grows out of the ground at its own
// distance and height, there is no visible edge of a patch or of a detail level.
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D sheet:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
// Single clumps of the older planting code: every one brings a tint and its own range.
uniform bool planted=false;
#include "turf.gdshaderinc"
#include "floorlight.gdshaderinc"
#include "crownfade.gdshaderinc"
varying vec3 world_n;
varying vec3 tone;
varying float rise;
varying float light;
varying float own;
varying flat float lot;
void vertex(){
    vec3 at=(MODEL_MATRIX*vec4(VERTEX.x,0.,VERTEX.z,1.)).xyz;
    float d=distance(at,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float k=fract(UV2.y);
    float level=floor(UV2.y);
    float presence=level<.5?1.-smoothstep(18.,30.,d+k*5.):
        smoothstep(9.,23.,d+k*6.)*(1.-smoothstep(73.,101.,d+k*9.));
    float whole=2.*COLOR.g,extra=COLOR.r-.5;
    light=COLOR.b;
    if(planted){
        presence=1.-smoothstep(62.,100.,d+k*8.);
        whole=1.;
        extra=.05+1.1*(COLOR.r/max(.05,COLOR.g)-.96);
        light=mix(.84,1.12,smoothstep(.45,.95,dot(COLOR.rgb,vec3(.3,.55,.15))));
    }
    vec4 field=turf_state_lod(at.xz,1.5);
    // Neighbouring tufts differ, the meadow as a whole does not heave.
    float grow=mix(.70,1.24,smoothstep(.20,.84,field.g+.12*(k-.5)))*mix(.84,1.16,fract(k*13.7));
    rise=UV2.x;
    lot=k;
    // Fresh snow buries the sward and lays flat what leans. A third of the tufts stand
    // deep in it, only their dry heads look out.
    float white=km_weather.y;
    presence*=1.-white*smoothstep(.26,.40,k+.34*(field.b-.5));
    float high=VERTEX.y*presence*grow;
    VERTEX.y=max(high,min(VERTEX.y,0.))-white*(.36+.26*fract(k*5.1))*whole*presence*grow;
    // Long gusts travel over the meadow, blades shiver inside them.
    float t=km_motion.x;
    float front=dot(at.xz,vec2(.171,.113))-t*1.55;
    float gust=sin(front)+.55*sin(front*2.63+at.x*.21)+.25;
    float shiver=sin(t*5.7+k*41.+at.x*3.1)*.32+sin(t*8.3+k*77.)*.17;
    float bend=(gust*.72+shiver)*km_motion.y*rise*rise*max(0.,high)*.42;
    vec3 push=vec3(bend,-.33*abs(bend),bend*.61);
    mat3 frame=mat3(MODEL_MATRIX);
    push+=draught(at,rise*rise)*max(0.,high)*2.3;
    // Rain and wind have laid the tall stand in places, all blades of a patch the same way.
    float laid=smoothstep(.62,.76,field.g*.55+field.b*.50)*smoothstep(.22,.42,high)*(1.-white);
    float way=field.a*4.3+at.x*.021+at.z*.017;
    push+=vec3(cos(way)*.86,-.52,sin(way)*.86)*(laid*rise*rise*max(0.,high));
    push.y-=.10*km_weather.x*rise*rise*max(0.,high);
    VERTEX+=(push*frame)/max(.01,dot(frame[0],frame[0]));
    if(presence<.012)VERTEX=vec3(0.);
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    float dry=field.r+extra+.10*(k-.5);
    vec3 living=turf_colour(dry,field.g)*vec3(8.6,7.0,41.);
    own=COLOR.a;
    tone=mix(living,vec3(.86,.84,.78)*(.86+.3*field.g),own);
    tone*=(1.+.075*gust*rise*km_motion.y)*mix(.90,1.10,field.a);
    light*=1.-.47*grove_light(at.xz);
}
void fragment(){
    vec4 leaf=texture(sheet,UV,-.55);
    ALPHA=leaf.a;
    ALPHA_SCISSOR_THRESHOLD=.37;
    vec3 c=leaf.rgb;
    float petal=smoothstep(.27,.52,c.b);
    petal=max(petal,smoothstep(.0,.09,c.b-c.g));
    petal=max(petal,smoothstep(.44,.64,c.r)*(1.-smoothstep(.05,.13,c.b)));
    // The painted foot of a tuft is almost black.  From above it would outline every card,
    // so the base takes the colour of the soil's own sward.
    vec3 blade=mix(tone*vec3(.100,.123,.021),c*tone,mix(smoothstep(.05,.52,rise),1.,.18+.6*own));
    float wet=km_weather.x;
    vec3 colour=mix(blade,c*.72,petal)*light;
    // Seen from a high cab the shaded feet of the far tufts would draw terraces.
    float far=smoothstep(12.,58.,length(VERTEX));
    colour*=mix(mix(.86,1.10,rise),1.02,.85*far)*(1.-.22*wet);
    float snow=0.;
    if(km_weather.y>.004){
        // Winter straw with a little load on the heads.
        float load=smoothstep(.50,.74,leaf.g*.55+.42*fract(lot*7.3+rise*1.7));
        snow=km_weather.y*load*.55;
        float grey=dot(colour,vec3(.3,.5,.2));
        colour=mix(colour,grey*vec3(1.30,1.06,.66),.80*km_weather.y);
        colour=mix(colour,vec3(.70,.74,.79),snow);
    }
    ALBEDO=colour;
    NORMAL=normalize(mat3(VIEW_MATRIX)*world_n);
    // Thin blades pass the sun. Looking into it the tips glow, with it they are matt.
    float into=pow(clamp(dot(mat3(INV_VIEW_MATRIX)*-VIEW,km_sun.xyz)*.5+.5,0.,1.),5.);
    BACKLIGHT=colour*vec3(1.02,1.,.62)*(.16+.44*rise)*(.42+1.35*into)*(1.-snow);
    ROUGHNESS=.80-.26*wet;
    SPECULAR=.16*rise+.12*wet;
    AO=mix(mix(.80,1.,smoothstep(.02,.55,rise)),1.,far*.8);
    AO_LIGHT_AFFECT=.38;
    EMISSION=colour*(.055*(1.-km_weather.z));
}
