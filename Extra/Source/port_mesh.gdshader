shader_type spatial;
render_mode cull_disabled,depth_draw_never,shadows_disabled;
// Сетка рабица и решётчатые настилы. UV метры, COLOR.a=1 рабица, .5 настил
uniform float wet;
void fragment(){
 vec2 q=UV;vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));float a;
 if(COLOR.a>.75){
  vec2 r=vec2(q.x+q.y,q.x-q.y)/.0849;vec2 f=abs(fract(r)-.5);vec2 w=fwidth(r);
  vec2 l=1.-smoothstep(vec2(.028),vec2(.028)+w,vec2(.5)-f);
  float near=max(l.x,l.y);float avg=.13;
  a=mix(near,avg,smoothstep(.25,1.1,max(w.x,w.y)));
 }else{
  vec2 r=q/vec2(.034,.10);vec2 f=abs(fract(r)-.5);vec2 w=fwidth(r);
  vec2 l=1.-smoothstep(vec2(.09,.05),vec2(.09,.05)+w,vec2(.5)-f);
  a=mix(max(l.x,l.y),.42,smoothstep(.25,1.1,max(w.x,w.y)));
 }
 ALPHA=a;ALBEDO=c;METALLIC=.4;ROUGHNESS=mix(.55,.3,wet);
}
