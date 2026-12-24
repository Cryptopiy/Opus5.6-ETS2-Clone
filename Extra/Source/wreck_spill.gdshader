shader_type spatial;
render_mode blend_mix,depth_draw_never,shadows_disabled;
// Лужа: растёт из точки, край рваный по зерну асфальта, внутри гладкая плёнка
instance uniform float grow=0.;   // 0..1
instance uniform vec4 fluid:source_color=vec4(.02,.02,.02,.85);
instance uniform vec3 lean=vec3(0.); // xz снос пятна, y зерно
uniform sampler2D grime:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D tar:filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 w;
void vertex(){w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
 vec2 p=(UV-.5)*2.;
 vec2 q=p-lean.xz*grow*.35;
 float n=texture(grime,w.xz*.23+lean.y).r*.55+texture(grime,w.xz*.71+lean.y*2.).r*.28+texture(grime,w.xz*2.9).r*.17;
 float g2=texture(tar,w.xz*.36).g;
 float ang=atan(q.y,q.x);
 float arm=.42*(texture(grime,w.xz*.085+lean.y*3.).g-.5)+.03*sin(ang*2.+lean.y*9.);
 float r=length(q)+(n-.5)*.50+arm+(g2-.25)*.10;
 float lim=grow*.72;
 float m=1.-smoothstep(lim-.05,lim+.012,r);
 float rim=smoothstep(lim-.10,lim-.02,r)*m;
 float damp=1.-smoothstep(lim,lim+.10,r);
 ALBEDO=mix(fluid.rgb,fluid.rgb*1.6,rim*.5);
 ALPHA=clamp(m*fluid.a+damp*.28*(1.-m),0.,1.)*step(.001,grow);
 ROUGHNESS=mix(.55,.045+.05*rim,m);
 SPECULAR=.5;
 NORMAL=normalize(NORMAL+(VIEW_MATRIX*vec4((n-.5)*.012,0.,(g2-.25)*.02,0.)).xyz);
}
