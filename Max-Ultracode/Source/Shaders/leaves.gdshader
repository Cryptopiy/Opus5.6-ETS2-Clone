shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
// Painted garden plants, crops and far thickets. Trees and shrubs use laub.gdshader,
// herbs of the verge gras.gdshader.
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D crown : source_color,filter_linear_mipmap,repeat_disable;
uniform vec3 balance=vec3(1.);
uniform vec4 reach=vec4(0.,0.,180.,210.);
uniform float flexible=1.;
uniform float cut=.46;
uniform float below=.4;
uniform float offset=0.;
varying vec3 world_n;
varying float distance_mask;
varying float vigor;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    vec3 vertex=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    float clock=km_motion.x;
    float phase=base.x*.19+base.z*.087+clock*1.74;
    float still=sin(phase)+sin(.62*phase+clock*.45)*.7;
    float wave=sin(vertex.x*1.11+vertex.z*.92+clock*3.1)*.52+sin(vertex.y*.666+clock*2.7)*.4;
    float wt=UV2.y*km_motion.y*flexible;
    vec3 drift=vec3((still+wave)*.075,wave*.018,(still-wave)*.038)*wt;
    VERTEX+=drift;
    vec3 eye=MAIN_CAM_INV_VIEW_MATRIX[3].xyz-base;
    float d=length(eye);
    // Pictures of whole trees and thickets show the side that faces the viewer.
    if(reach.y>0.)world_n=normalize(world_n*.40+vec3(eye.x,0.,eye.z)*(.80/max(d,1.))+vec3(0.,.30,0.));
    if(reach.z>2000.)d=distance(vertex,MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
    float variation=fract(dot(base.xz,vec2(.312,.679)));
    float fade=smoothstep(reach.z,reach.w,d+offset);
    distance_mask=1.-fade;
    if(reach.y>0.){
        // Narrow the crossed crowns inside the live geometry. At the outer edge let
        // trees settle into the coloured tree line instead of a screen-space dither.
        float open=1.;
        if((CAMERA_VISIBLE_LAYERS&8192u)!=0u)open=smoothstep(reach.x,reach.y,d+offset+variation*8.);
        distance_mask*=open;
        VERTEX.xz*=mix(.32,1.,open);
        VERTEX.y*=mix(.666,1.,open);
        VERTEX*=1.-fade;
    }else if(reach.w<300.){
        // Garden plants sink into the snow, only their heads stay above it.
        VERTEX.y*=(1.-fade*.34)*(1.-.52*km_weather.y);
        VERTEX.xz*=(1.-fade*.25)*(1.-.24*km_weather.y);
    }
    if(distance_mask<.001)VERTEX=vec3(0.);
    vigor=UV2.x;
}
void fragment(){
    vec4 leaf=texture(crown,UV,-.4);
    // Erode the extremities first. No locked Bayer pattern, no screenspace holes.
    float p=clamp(distance_mask,0.,1.);
    float variation=clamp(.17+.49*leaf.a+.23*leaf.g+.17*vigor,0.,1.);
    float edge=1.-smoothstep(.0,.32,variation+p-1.);
    ALPHA=leaf.a*(1.-edge);
    ALPHA_SCISSOR_THRESHOLD=mix(cut+.26,cut,p);
    NORMAL=normalize(mat3(VIEW_MATRIX)*world_n);
    vec3 colour=leaf.rgb*pow(COLOR.rgb,vec3(1.63))*balance;
    float green=dot(colour,vec3(.22,.56,.22));
    float load=km_weather.y*smoothstep(.22,.74,green*1.3+world_n.y*.43+.23*vigor);
    colour=mix(colour,vec3(green)*vec3(.90,1.,1.05),.28);
    colour*=.48+.38*vigor;
    colour=mix(colour,vec3(.64,.68,.73)*(.80+.7*green),load);
    colour*=1.-.24*km_weather.x;
    float light=dot(world_n,km_sun.xyz);
    float back=pow(max(-light,.0),1.85);
    BACKLIGHT=colour*vec3(.80,.98,.70)*below;
    ALBEDO=colour;
    ROUGHNESS=.85-.23*km_weather.x;
    SPECULAR=.11+.06*km_weather.x;
    AO=mix(.39+.61*vigor,1.,.6*load);
    AO_LIGHT_AFFECT=.52;
    EMISSION=colour*km_sun.w*.036*back;
}
