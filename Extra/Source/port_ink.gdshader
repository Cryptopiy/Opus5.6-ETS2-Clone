shader_type spatial;
render_mode depth_draw_never,cull_back;
// Буквы и эмблемы из SDF атласа. COLOR.a=.5 берёт зелёный канал
uniform sampler2D marks:filter_linear_mipmap_anisotropic,repeat_disable;
uniform float wet;
void fragment(){
 vec4 t=texture(marks,UV);float v=COLOR.a<.75?t.g:t.r;
 float w=clamp(length(fwidth(UV))*2048./20.,.03,.45);
 ALPHA=smoothstep(.5-w,.5+w,v)*.94;
 ALBEDO=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));ROUGHNESS=mix(.6,.35,wet);SPECULAR=.4;
}
