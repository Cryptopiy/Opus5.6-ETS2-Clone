shader_type spatial;
render_mode cull_disabled;
#include "res://tint.gdshaderinc"
// kind 0: тёсаный камень портала, 1: бетон свода тоннеля (UV.x метры вдоль, UV.y метры по дуге от левой обочины)
uniform int kind;
uniform sampler2D stone:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stone_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying vec3 wp;varying vec3 wn;
void vertex(){wp=VERTEX;wn=NORMAL;}
void fragment(){
 vec3 n=normalize(wn);
 if(kind==0){
  vec2 uv=abs(n.x)>.6?vec2(wp.z,wp.y):(abs(n.y)>.7?wp.xz:vec2(wp.x,wp.y));
  vec2 b=uv*vec2(1.05,2.1);float row=floor(b.y);b.x+=.5*mod(row,2.)+th(vec2(row,3.))*.3;
  vec2 id=vec2(floor(b.x),row);vec2 f=fract(b);
  vec2 e=min(f,1.-f)/vec2(1.05,2.1);float joint=smoothstep(.008,.026,min(e.x,e.y)+.006*(tn(uv*17.)-.5));
  vec3 t=texture(stone,uv*.31+id*.37).rgb;float l=dot(t,vec3(.3,.6,.1));
  vec3 c=mix(vec3(l),t,.5)*mix(.55,1.05,th(id+7.));
  float run=tn(vec2(uv.x*1.9,uv.y*.16))*.6+tn(vec2(uv.x*5.,uv.y*.4))*.4;
  c*=mix(.52,1.1,smoothstep(.25,.7,run));
  c=mix(vec3(.13,.125,.115),c,joint);
  float moss=smoothstep(.55,.8,tn(uv*1.3)+.25*(1.-joint));
  c=mix(c,vec3(.045,.06,.02),moss*.6);
  float cover=snow*smoothstep(.5,.8,n.y);
  ALBEDO=mix(c*(1.-.4*wet),vec3(.8,.84,.9),cover);
  vec3 nm=texture(stone_n,uv*.31+id*.37).xyz*2.-1.;
  vec2 bev=(smoothstep(0.,.05,f)-smoothstep(1.,.95,f)*0.-1.+smoothstep(0.,.05,1.-f))*0.;
  vec3 tx=normalize(cross(vec3(0,1,0),n)+vec3(.001,0.,0.)),ty=cross(n,tx);
  vec3 N=normalize(n+(tx*nm.x+ty*nm.y)*.8);
  NORMAL=normalize((VIEW_MATRIX*vec4(MODEL_NORMAL_MATRIX*N*(FRONT_FACING?1.:1.),0.)).xyz);
  ROUGHNESS=mix(.9,.4,wet*.7);SPECULAR=.3;
 }else{
  vec2 uv=UV;float y=min(uv.y,19.6-uv.y); // метры от низа стены
  vec3 t=texture(stone,uv*.23).rgb;float l=dot(t,vec3(.3,.6,.1));
  float panel=1.-smoothstep(3.02,3.06,y);
  float seam=1.-smoothstep(.006,.016,min(abs(fract(uv.x/2.4+.5)-.5)*2.4,abs(y-1.55)));
  float ring=1.-smoothstep(.02,.05,abs(fract(uv.x/9.6+.5)-.5)*9.6);
  vec3 wall=vec3(.52,.52,.49)*(.72+.45*l),roof=vec3(.165,.155,.145)*(.45+1.3*l);
  float grime=smoothstep(2.6,.1,y)*(.45+.6*tn(uv*vec2(.35,1.4)))+.35*smoothstep(.45,.8,tn(uv*vec2(1.7,.22)));
  wall=mix(wall,vec3(.10,.088,.075),clamp(grime,0.,.86));
  float streak=smoothstep(.55,.85,tn(vec2(uv.x*2.3,uv.y*.12))*.7+tn(vec2(uv.x*7.,uv.y*.3))*.3);
  roof=mix(roof,vec3(.30,.29,.26),streak*.35);
  roof*=1.-.5*smoothstep(5.,9.5,y);
  vec3 c=mix(roof,wall,panel);
  c*=1.-.6*seam*panel;c*=1.-.45*ring*(1.-panel);
  // красная полоса и отражатели
  float band=smoothstep(.93,.95,y)*(1.-smoothstep(1.05,1.07,y));
  c=mix(c,vec3(.36,.05,.03)*(1.-grime*.5),band*.8);
  ALBEDO=c;ROUGHNESS=mix(.88,.42,panel*(1.-grime));SPECULAR=.35;
 }
}
