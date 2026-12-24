shader_type spatial;
render_mode cull_disabled,unshaded,depth_draw_never,shadows_disabled;
instance uniform vec4 springs:instance_index(2)=vec4(0.);
void vertex(){
    if(abs(UV2.x)>.5){
        vec2 shift=mix(springs.xy,springs.zw,UV2.y);
        VERTEX.y+=UV2.x<0.?shift.x:shift.y;
    }
}
void fragment(){
    vec2 p=abs(UV*2.-1.);
    float x=1.-smoothstep(.29,1.,p.x*p.x);
    float y=1.-smoothstep(.46,1.,p.y*p.y);
    ALBEDO=vec3(.003,.003,.004);
    ALPHA=x*y*COLOR.r*.74;
}
