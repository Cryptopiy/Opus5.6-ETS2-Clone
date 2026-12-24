shader_type spatial;
render_mode cull_disabled,depth_prepass_alpha;
void fragment(){
    vec2 grid=UV*vec2(12.,6.6);
    vec2 d=abs(fract(grid)-.5);
    vec2 span=clamp(fwidth(grid)*.47,vec2(.007),vec2(.5));
    vec2 ratio=1.-smoothstep(.028-span,.028+span,d);
    ratio=mix(ratio,vec2(.061),smoothstep(.34,.75,span));
    ALBEDO=vec3(.11,.14,.153);
    METALLIC=.7;
    ROUGHNESS=.53;
    ALPHA=clamp(max(ratio.x,ratio.y),.0,.95);
}
