shader_type spatial;
render_mode blend_mix,depth_draw_never,shadows_disabled,cull_disabled;
// Следы на асфальте. COLOR: r темнота, g вид (0 резина, 1 царапина металлом), b зерно, a сила
uniform sampler2D grime:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet=0.;
varying vec3 w;
void vertex(){w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
 float g=texture(grime,w.xz*2.3).r,f=texture(grime,w.xz*vec2(7.,7.)+.3).g;
 float x=abs(UV.x-.5)*2.;
 float edge=1.-smoothstep(.72,1.,x+.2*(g-.5));
 float rib=mix(1.,.62,smoothstep(.12,.05,abs(fract(UV.x*4.)-.5)));
 float a=COLOR.a*edge*rib*(.55+.6*g)*smoothstep(.25,.5,f+.25*COLOR.a);
 if(COLOR.g>.5){
  float s=texture(grime,vec2(UV.x*1.7+COLOR.b*3.,w.z*.07)).b;
  a=COLOR.a*edge*smoothstep(.55,.72,s)*(.5+.5*g);
  ALBEDO=vec3(.34,.33,.31);ROUGHNESS=.8;
 }else{ALBEDO=vec3(.012,.012,.013);ROUGHNESS=mix(.72,.35,wet);}
 ALPHA=clamp(a*mix(1.,.45,wet),0.,.88);
 SPECULAR=.3;
}
