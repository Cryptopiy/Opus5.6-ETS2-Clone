shader_type spatial;
render_mode unshaded,blend_add,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
// Tongues of burning coolant and oil under the crushed front. Each quad is one tongue which rises,
// tears off and is born again.
uniform sampler2D field : filter_linear_mipmap,repeat_enable;
uniform sampler2D depth_map : hint_depth_texture,repeat_disable,filter_nearest;
varying flat vec4 info;
void vertex(){
    info=INSTANCE_CUSTOM;
    float wide=length(MODEL_MATRIX[0].xyz),tall=length(MODEL_MATRIX[1].xyz);
    vec4 foot=VIEW_MATRIX*vec4(MODEL_MATRIX[3].xyz,1.);
    vec3 up=mat3(VIEW_MATRIX)*vec3(0.,1.,0.);
    vec3 side=normalize(cross(up,-foot.xyz));
    MODELVIEW_MATRIX=mat4(1.);
    VERTEX=foot.xyz+side*(VERTEX.x*wide)+up*((VERTEX.y+.5)*tall);
}
void fragment(){
    float y=1.-UV.y,age=info.y,seed=info.x,t=seed*13.+age*.9;
    float q=UV.x-.5;
    // The rising air tears the flame: wide slow waves low down, fine ones at the tip.
    float a=texture(field,vec2(q*.40+seed*3.1,y*.26-t*.62)).g-.5;
    float b=texture(field,vec2(q*1.05-seed*5.3,y*.62-t*1.25)).r-.5;
    float c=texture(field,vec2(q*2.7+seed*1.7,y*1.5-t*2.2)).b-.5;
    float x=q*2.+(a*2.1+b*.8)*smoothstep(0.,.75,y);
    float wide=.60*pow(max(0.,1.-y),.85);
    float body=1.-smoothstep(wide*.05,wide+.06,abs(x));
    body*=smoothstep(0.,.12,y)*(1.-smoothstep(.40,.98,y+.30*age));
    // Holes and licks: the thin parts of the flame go out first.
    float lick=clamp(body*2.0-.62+1.25*(.55*a+.8*b+.6*c)*(.45+1.1*y),0.,1.);
    float z=texture(depth_map,SCREEN_UV).r;
    vec4 v=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,z,1.);
    float soft=clamp((VERTEX.z-v.z/v.w)*6.,0.,1.)*clamp((-VERTEX.z-.2)*2.,0.,1.);
    float life=smoothstep(0.,.22,age)*smoothstep(1.,.55,age);
    float hot=lick*life*soft*info.z;
    vec3 k=mix(vec3(.62,.075,.008),vec3(1.05,.33,.045),smoothstep(.08,.5,hot));
    k=mix(k,vec3(1.3,.74,.24),smoothstep(.55,1.,hot)*(1.-.75*y));
    ALBEDO=k*(1.15+.9*hot);
    ALPHA=clamp(hot*.85,0.,1.);
}
