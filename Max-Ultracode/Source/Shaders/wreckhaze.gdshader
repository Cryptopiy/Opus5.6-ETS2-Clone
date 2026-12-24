shader_type spatial;
render_mode cull_disabled,depth_draw_never,shadows_disabled,diffuse_lambert_wrap,specular_disabled;
uniform sampler2D field : filter_linear_mipmap,repeat_enable;
uniform sampler2D depth_map : hint_depth_texture,repeat_disable,filter_nearest;
varying flat vec4 info;
varying flat vec4 tone;
void vertex(){
    info=INSTANCE_CUSTOM;tone=COLOR;
    float size=length(MODEL_MATRIX[0].xyz);
    float s=sin(info.y),c=cos(info.y);
    vec2 q=mat2(vec2(c,s),vec2(-s,c))*VERTEX.xy*size;
    vec4 centre=VIEW_MATRIX*vec4(MODEL_MATRIX[3].xyz,1.);
    MODELVIEW_MATRIX=mat4(1.);
    VERTEX=centre.xyz+vec3(q,0.);
    NORMAL=vec3(0.,0.,1.);
}
void fragment(){
    vec2 s=UV-.5;
    float r=length(s)*2.;
    float lobe=texture(field,UV*.31+vec2(info.x,info.x*3.7)+info.z*.05).g;
    float micro=texture(field,UV*.93+vec2(info.x*5.1,-info.z*.09)).r;
    float body=clamp(1.18-r-.95*(1.-lobe)*(.45+info.z)+.42*(micro-.5),0.,1.);
    float z=texture(depth_map,SCREEN_UV).r;
    vec4 v=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,z,1.);
    float soft=clamp((VERTEX.z-v.z/v.w)*2.2,0.,1.)*clamp((-VERTEX.z-.25)*1.1,0.,1.);
    ALPHA=clamp(tone.a*body*soft*2.4,0.,.92);
    ALBEDO=tone.rgb*(.72+.28*micro);
    vec2 n=s*1.7+vec2(lobe-.5,micro-.5)*.7;
    NORMAL=normalize(vec3(n.x,-n.y,sqrt(max(.05,1.-dot(n,n)))));
    ROUGHNESS=1.;
    BACKLIGHT=vec3(.34);
}
