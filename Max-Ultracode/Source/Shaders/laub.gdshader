shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
// Living crowns. Every card shows scanned leaves at their true size: a shoot, a branch or
// a whole bough. The three sets of cards stand on the same domes of the crown and replace
// each other leaf by leaf, so there is neither a dither pattern nor a visible switch.
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
global uniform vec3 km_lens;
uniform sampler2D crown:source_color,filter_linear_mipmap,repeat_disable;
// Leaf normal in the card, openness inside the spray, number of the leaf.
uniform sampler2D relief:filter_linear_mipmap,repeat_disable;
uniform vec3 balance=vec3(1.);
uniform float gloss=.20;
uniform float glow=1.;
uniform float cut=.42;
// Shrubs carry the same cards at a smaller scale and change them sooner.
uniform float haste=1.;
uniform vec2 horizon=vec2(116.,154.);
// Share of the snow that stays on the plant: little on ivy that hangs on a wall. Herbs of the
// verge go down under it.
uniform float burden=1.;
uniform float frail=0.;
// The coarser levels of a conifer are subsets of the finer one: the side twigs only leave.
uniform bool tiers=false;
#include "sway.gdshaderinc"
#include "crownfade.gdshaderinc"
varying vec3 dome;
varying vec2 share;
varying vec3 stain;
varying float sky;
varying float sun;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    float span=length(MODEL_MATRIX[0].xyz);
    float r=crown_range(base,span);
    float far=distance(base,km_lens);
    // Mirrors and water get one coarse set of their own, chosen by Proximity.cs.
    bool glass=(CAMERA_VISIBLE_LAYERS&8192u)==0u;
    if(IN_SHADOW_PASS||glass&&!tiers)share=vec2(0.,1.);
    else if(tiers)share=vec2(max(smoothstep(horizon.x,horizon.y,far),COLOR.a<.62?smoothstep(17.,28.,r):COLOR.a<.91?smoothstep(43.,69.,r):0.)*1.16,1.);
    else share=crown_share(COLOR.a,r*haste,far,horizon);
    float phase=base.x*.19+base.z*.087+km_motion.x*1.74;
    float gust=sin(phase)+sin(.62*phase+km_motion.x*.45)*.7;
    VERTEX*=1.-frail*km_weather.y*vec3(.34,.74,.34);
    vec3 root=VERTEX;
    VERTEX+=deflect(VERTEX,UV2.y,gust,phase);
    vec3 there=(MODEL_MATRIX*vec4(root,1.)).xyz;
    VERTEX+=(draught(there,UV2.y)+tremble(there,UV2.y))*mat3(MODEL_MATRIX)/max(.04,span*span);
    if(share.y-share.x<.004)VERTEX=vec3(0.);
    dome=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    // Transmission of the crown towards the sun, fitted to rays through its foliage.
    vec3 s=km_sun.xyz;
    vec3 own=normalize(vec3(dot(MODEL_MATRIX[0].xyz,s)/dot(MODEL_MATRIX[0].xyz,MODEL_MATRIX[0].xyz),
        dot(MODEL_MATRIX[1].xyz,s)/dot(MODEL_MATRIX[1].xyz,MODEL_MATRIX[1].xyz),
        dot(MODEL_MATRIX[2].xyz,s)/dot(MODEL_MATRIX[2].xyz,MODEL_MATRIX[2].xyz)));
    sun=dot(CUSTOM0.xyz*2.-1.,own)+CUSTOM0.w;
    sky=UV2.x;
    stain=pow(COLOR.rgb,vec3(1.63))*balance*1.6667;
}
void fragment(){
    vec4 leaf=texture(crown,UV,-.85);
    ALPHA_SCISSOR_THRESHOLD=cut;
    if(IN_SHADOW_PASS)ALPHA=leaf.a;
    else{
        // Leave the cutting to the scissor. An early discard cost 2 ms more per frame at 1440p.
        vec4 fine=texture(relief,UV,-.85);
        vec3 px=dFdx(VERTEX),py=dFdy(VERTEX);
        vec2 tx=dFdx(UV),ty=dFdy(UV);
        vec3 plane=normalize(cross(py,px)+vec3(0.,0.,1e-12));
        plane*=sign(dot(plane,VIEW)+1e-5);
        // Leaves leave and arrive one by one.
        float veil=leaf.a*smoothstep(share.x-.10,share.x+.02,fine.a+.001)*(1.-smoothstep(share.y-.02,share.y+.10,fine.a-.001));
        // A spray seen along its own plane is a smear, not foliage. Let the light through.
        veil*=smoothstep(.05,.26,abs(dot(plane,VIEW)));
        // Twigs that brush the lens would smear over half of the picture.
        veil*=smoothstep(.8,2.3,length(VERTEX));
        ALPHA=veil;
        float turn=sign(tx.x*ty.y-tx.y*ty.x+1e-20);
        vec3 right=normalize((px*ty.y-py*tx.y)*turn+vec3(1e-9));
        vec3 up=-normalize((py*tx.x-px*ty.x)*turn+vec3(1e-9));
        vec2 slope=fine.rg*2.-1.;
        vec3 blade=normalize(right*slope.x+up*slope.y+plane*sqrt(max(.04,1.-dot(slope,slope))));
        vec3 mass=normalize(mat3(VIEW_MATRIX)*dome);
        // Leaves of a crown face every way, some always look into the sun. Without this share
        // light from the side would leave the whole front dull. The same in farleaf.
        NORMAL=normalize(blade*.60+mass*.66+mat3(VIEW_MATRIX)*km_sun.xyz*(tiers?0.:.34));
        // The shadow map is drawn with coarser boughs than these leaves. Read it a little way
        // towards the sun, the depth of the crown is in CUSTOM0.
        LIGHT_VERTEX=VERTEX+mat3(VIEW_MATRIX)*km_sun.xyz*(tiers?.25:.70);
        vec3 world=mat3(INV_VIEW_MATRIX)*NORMAL;
        float open=fine.b;
        float shelter=clamp(sky*1.18,0.,1.);
        float reach=smoothstep(.02,.74,sun);
        vec3 colour=leaf.rgb*stain;
        // No two leaves of a shoot hold the same tone, from thirty metres on they would run together.
        if(!tiers)colour*=.81+.38*fract(fine.a*11.3);
        float wet=km_weather.x;
        float snow=km_weather.y*smoothstep(.10,.62,world.y*.80+.34*open+.46*shelter-.34)*smoothstep(.12,.55,shelter);
        // Single leaves shake it off, whole white sprays look like cut paper.
        snow*=burden*mix(.46,1.,fract(fine.a*7.7));
        colour*=1.-.20*wet;
        ALBEDO=mix(colour,vec3(.60,.65,.72)*(.72+.28*open),snow);
        // Ambient light reaches a leaf through the spray and through the crown. The sun has its
        // own path, coarse here and sharpened by the shadow map.
        // At noon the near side of a crown hangs in its own shade: the sky and the light passed on
        // from leaf to leaf keep it green.
        float air=mix(tiers?.52:.17,1.,open)*mix(tiers?.64:.47,1.,shelter);
        air=mix(air,1.,.35*snow);
        float ray=mix(.10,1.,reach)*mix(.42,1.,smoothstep(.16,.86,open));
        AO=max(air,.02);
        AO_LIGHT_AFFECT=clamp((1.-ray)/max(.02,1.-AO),0.,1.);
        vec3 look=mat3(INV_VIEW_MATRIX)*VIEW;
        float against=pow(clamp(-dot(look,km_sun.xyz)*.5+.5,0.,1.),3.);
        vec3 juice=vec3(.98,1.14,.36)*pow(colour,vec3(.86));
        BACKLIGHT=juice*(.34+.95*against)*glow*(1.-snow)*(.55+.45*open);
        ROUGHNESS=mix(.66,.42,wet)+.25*snow;
        SPECULAR=gloss*mix(.35,1.,open)*mix(1.,1.7,wet)*(1.-.6*snow);
        // Light that has been scattered several times between the leaves.
        float day=(1.-km_weather.z)*mix(.30,1.,smoothstep(.06,.42,km_sun.y));
        EMISSION=ALBEDO*vec3(.92,1.,.62)*(tiers?(.165+.165*open)*(.5+.5*shelter):(.10+.11*open)*(.38+.62*shelter))*day;
    }
}
