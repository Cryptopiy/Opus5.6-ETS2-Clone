shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform sampler2D field : filter_linear_mipmap,repeat_enable;
uniform vec4 timing;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
varying vec3 seed;
varying float life;
varying float grit;
void vertex(){
    float t=timing.x;
    float start=COLOR.b*.24;
    float a=max(0.,t-start);
    float kick=timing.y;
    float dir=VERTEX.x;
    float width=COLOR.r;
    float roll=exp(-a*1.1);
    vec3 local=vec3(dir*(.79+COLOR.r*.41)+timing.z,.082+COLOR.b*.88,.38+COLOR.g*1.4);
    local.x+=dir*(.56+VERTEX.y*2.9)*(1.-roll)*kick;
    local.z+=VERTEX.z*4.85*(1.-roll)*kick;
    local.y+=COLOR.a*(1.-exp(-a*1.15))*1.91*kick;
    float span=mix(.37,2.77,VERTEX.y);
    float radius=(.04+span*(1.-roll)+.16*COLOR.g)*kick;
    vec3 p=(MODEL_MATRIX*vec4(local,1.)).xyz;
    p+=mat3(INV_VIEW_MATRIX)*vec3((UV-.5)*radius*1.97,0.);
    POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(p,1.);
    seed=vec3(COLOR.rg,a*.057);
    life=smoothstep(.0,.093,a)*(1.-smoothstep(.053,.54+1.25*COLOR.a,a));
    life*=kick*(1.-.54*km_weather.x);
    grit=VERTEX.y;
}
void fragment(){
    vec2 s=UV-.5;
    float edge=max(0.,1.-4.*dot(s,s));
    float lobe=texture(field,UV*.37+seed.xy+seed.z).g;
    float micro=texture(field,UV*1.71+seed.yx).r;
    float soft=clamp(.19+1.8*(lobe-.35)+.52*(micro-.55),0.,1.);
    ALPHA=life*edge*edge*soft*.039;
    ALBEDO=mix(vec3(.24,.205,.168),vec3(.423,.414,.391),.31+.64*grit)
            *(.24+.67*km_sun.w)*(1.-km_weather.z*.45);
}
