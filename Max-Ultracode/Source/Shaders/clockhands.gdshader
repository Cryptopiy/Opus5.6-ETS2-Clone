shader_type spatial;
render_mode cull_disabled;
global uniform float km_time;
void vertex(){
    bool minutes=UV2.x>2.;
    vec3 n=vec3(UV2.x-(minutes?4.:0.),0.,UV2.y);
    vec3 u=cross(vec3(0.,1.,0.),n);
    float rad=km_time*6.28318530718*(minutes?1.:1./12.);
    float c=cos(rad),s=sin(rad);
    vec2 shift=mat2(vec2(c,-s),vec2(s,c))*UV-UV;
    VERTEX+=shift.x*u+vec3(0.,shift.y,0.);
    NORMAL=c*NORMAL-s*cross(n,NORMAL)+(1.-c)*dot(n,NORMAL)*n;
}
void fragment(){
    ALBEDO=pow(COLOR.rgb,vec3(2.2));
    ROUGHNESS=.52;
    METALLIC=.37;
}
