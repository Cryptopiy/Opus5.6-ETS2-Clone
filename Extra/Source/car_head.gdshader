shader_type spatial;
render_mode cull_back,depth_draw_opaque,specular_schlick_ggx;
// Начинка фар под прозрачным колпаком. COLOR.a*10: 1 чёрный корпус, 2 линза, 3 световод ДХО, 4 противотуманная, 5 отражатель, 6 поворотник, 7 маркер, 8 хромовая маска
#include "res://car_base.gdshaderinc"
uniform float gain=.35;          // ДХО днём 0.35, ближний ночью 1
uniform float night=0.;
varying vec3 p;
void vertex(){p=VERTEX;VERTEX=body_at(p);NORMAL=crush_n(p,NORMAL);}
void fragment(){
 int t=int(COLOR.a*10.+.5);
 float side=sign(p.x),tl=max(step(.5,turn)*step(0.,side),step(turn,-.5)*step(side,0.));if(turn>1.5)tl=1.;
 float dead=1.-smoothstep(.10,.35,hit_w(p)*length(hit_d.xyz)*2.);
 vec3 white=vec3(1.,.96,.90),amb=vec3(1.,.36,.03),col=vec3(.012),glow=vec3(0.);float metal=0.,rough=.35,spec=.5;
 float nv=clamp(dot(NORMAL,VIEW),0.,1.);
 if(t==1){float y=UV.y*110.,e=fwidth(y),r=mix(smoothstep(.35,.65,fract(y)),.5,smoothstep(.3,1.,e));col=vec3(.010,.011,.013)*(.5+1.1*r);rough=.22;metal=.3;glow=white*gain*(.03+.10*night);}
 else if(t==2){ // стеклянная линза: тёмная глубина, радужная кромка, ближний ночью
  float r=UV.y;col=mix(vec3(.020,.026,.036),vec3(.16,.18,.21),(1.-nv)*(1.-nv));rough=.03;spec=.9;glow=white*(mix(.80,1.,night)*gain*(14.*(1.-smoothstep(.55,1.,r))+2.));}
 else if(t==3){col=vec3(.80,.82,.85);rough=.15;glow=mix(white*mix(6.2,7.5,night),amb*8.,tl);}
 else if(t==4){col=vec3(.42)*(.6+.4*sin(p.x*420.));metal=.6;rough=.12;glow=white*gain*night*2.5;}
 else if(t==5){col=vec3(.80,.81,.83);metal=1.;float a=.5+.5*sin(atan(NORMAL.y,NORMAL.x)*22.);rough=.06+.10*a;glow=white*gain*(mix(2.6,2.4,night)*(1.-smoothstep(.15,1.,UV.y))+.25);}
 else if(t==6){col=vec3(.62,.30,.08);rough=.12;glow=amb*tl*7.;}
 else if(t==7){col=vec3(.55,.42,.25);glow=vec3(1.,.72,.36)*mix(1.6,2.2,night);}
 else if(t==9){col=vec3(.10,.105,.115);rough=.15;glow=mix(white,amb,tl)*max(gain,tl)*mix(4.4,3.3,night);} // фара целиком издали
 else if(t==8){col=vec3(.55,.56,.58);metal=1.;rough=.14;}
 glow*=dead;ALBEDO=mix(vec3(.03),col,mix(.5,1.,dead));EMISSION=glow;METALLIC=metal;ROUGHNESS=rough;SPECULAR=spec;
 AO=t==1?.5:1.;
}
