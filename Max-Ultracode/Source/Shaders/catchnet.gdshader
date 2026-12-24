shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;
global uniform vec4 km_weather;
varying float range;
void vertex(){
    range=length((MODELVIEW_MATRIX*vec4(VERTEX,1.)).xyz);
}
// Coverage of each strand is integrated over a pixel footprint.
// The edge-on parts where an entire cell is subpixel fade into dull zinc.
vec2 strand(float k,float w,float thickness){
    float d=fract(k+.5)-.5;
    float a=max(w*.55,.00015);
    float cover=clamp(min(d+a,thickness)-max(d-a,-thickness),0.,a*2.)/(a*2.);
    return vec2(mix(cover,2.*thickness,smoothstep(.43,1.05,w)),clamp(d/thickness,-1.,1.)*(1.-smoothstep(.09,.26,w)));
}
void fragment(){
    vec2 p=UV*vec2(6.7,4.76);
    p.x+=sin(p.y*6.2831853)*.03;
    vec2 k=vec2(p.x+p.y,p.x-p.y);
    vec2 w=fwidth(k);
    vec2 x=strand(k.x,w.x,.0167);
    vec2 y=strand(k.y,w.y,.0167);
    float twist=sin(10.*p.x+16.*p.y);
    float shade=clamp(.731+.189*twist+.42*(x.y+y.y),.1,1.4);
    float grain=fract(sin(dot(floor(k),vec2(5.41,71.31)))*3273.73);
    vec3 tint=mix(vec3(.175,.151,.13),vec3(.31,.339,.36),mix(.78,grain,1.-smoothstep(.2,.86,w.x)));
    ALBEDO=tint*shade;
    METALLIC=.31;
    SPECULAR=.43;
    ROUGHNESS=.49-.2*km_weather.x;
    ALPHA=(x.x+y.x-x.x*y.x)*.78*(1.-smoothstep(21.,79.,range));
}
