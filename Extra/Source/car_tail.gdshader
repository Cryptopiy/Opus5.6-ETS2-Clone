shader_type spatial;
render_mode cull_back,depth_draw_opaque,specular_schlick_ggx;
// Задние фонари. Рисунок световодов в листе car_lamp: r габарит, g стоп, b поворотник, a задний ход
#include "res://car_base.gdshaderinc"
uniform sampler2D lamp:filter_linear_mipmap_anisotropic,repeat_disable;
uniform float gain=.5;            // габариты: 0 выключены, 0.5 днём, 1.2 ночью
uniform float wet=0.;
varying vec3 p;
// UV 0..1 внутри фонаря (u от оси к борту), UV2.x номер клетки листа (4x4). COLOR.a*10: 1 по листу, 0 катафот, 5 верхний стоп, 6 грузовой, 7 боковой янтарный, 8 контурный красный; у них UV2 размер
void vertex(){p=VERTEX;VERTEX=body_at(p);NORMAL=crush_n(p,NORMAL);}
float on(float d,float e){return 1.-smoothstep(-e,e,d);}
void fragment(){
 int t=int(COLOR.a*10.+.5);
 vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);vec2 ux=dFdx(UV),uy=dFdy(UV);
 vec3 r1=cross(dy,NORMAL),r2=cross(NORMAL,dx);float det=dot(dx,r1);det=abs(det)<1e-12?1e-12:det;
 vec3 T=(r1*ux.x+r2*uy.x)/det,B=(r1*ux.y+r2*uy.y)/det;float vn=max(dot(VIEW,NORMAL),.25);
 vec2 par=vec2(dot(T,VIEW),dot(B,VIEW))/vn;
 float side=sign(p.x),tl=max(step(.5,turn)*step(0.,side),step(turn,-.5)*step(side,0.));if(turn>1.5)tl=1.;
 vec3 red=vec3(.23,.006,.005),col=red*.35,glow=vec3(0.),lite=vec3(1.,.035,.012),amb=vec3(1.,.30,.02);
 float dead=1.-smoothstep(.12,.4,hit_w(p)*length(hit_d.xyz)*2.);
 vec2 g=vec2(p.x+p.z,p.y)*240.;float ge=max(fwidth(g.x),fwidth(g.y)),prism=mix(.72+.56*fract(g.x)*fract(g.y),.88,smoothstep(.4,1.2,ge));
 float edge=0.;
 if(t==1){
  vec2 u=clamp(UV-clamp(par*.009,vec2(-.05,-.08),vec2(.05,.08)),vec2(.004),vec2(.996)),cell;float ti=floor(UV2.x+.5);cell=vec2(mod(ti+.01,4.),0.);cell.x=floor(cell.x);cell.y=floor((ti+.01)*.25);
  vec2 gx=dFdx(UV)*.25,gy=dFdy(UV)*.25;vec4 q=textureGrad(lamp,(cell+u)*.25,gx,gy),s=textureGrad(lamp,(cell+clamp(UV,vec2(.004),vec2(.996)))*.25,gx,gy);
  float c=smoothstep(.45,.75,q.r),b=smoothstep(.45,.75,q.g),i=smoothstep(.45,.75,q.b),r=smoothstep(.45,.75,q.a);
  col=vec3(.075,.004,.004)*(.6+.6*prism);
  col=mix(col,vec3(.52,.035,.025),c*.85);col=mix(col,vec3(.34,.012,.010)*(.6+.7*prism),b*.8);
  col=mix(col,vec3(.36,.10,.05)*(.7+.5*prism),i*.75);col=mix(col,vec3(.50,.46,.45)*(.6+.6*prism),r*.85);
  glow=lite*gain*(c*3.2+.06*prism+smoothstep(.05,.6,q.r)*.40)+lite*brake*(b*7.+c*1.5+smoothstep(.05,.6,q.g)*1.0)+amb*tl*(i*6.5+smoothstep(.05,.6,q.b)*.8);
 }
 else if(t==5){col=red*.4*prism;glow=lite*(brake*7.+gain*.03);}
 else if(t==6){
  // секции грузового фонаря: задний ход, габарит кольцом, стоп, поворотник
  vec2 sz=max(UV2,vec2(.01)),u=UV-clamp(par*.022,vec2(-.2),vec2(.2)),q=u*sz;float e=max(length(fwidth(UV)*sz),.0006),n=fract(u.x*3.),id=floor(u.x*3.);
  vec2 c=vec2((id+.5)/3.*sz.x,sz.y*.52);float r=min(sz.x/6.,sz.y*.5)*.80,d=length(q-c)-r,a=on(d,e),ri=on(abs(length(q-c)-r*.70)-.005,e);
  col=mix(red*.45*prism,vec3(.34,.010,.008)*(.6+.6*prism),a);
  if(id>1.5)col=mix(col,vec3(.44,.14,.02)*(.7+.5*prism),a);
  if(id<.5)col=mix(col,vec3(.40,.36,.34)*prism,a*.6);
  if(id>1.5)glow=amb*tl*a*5.5;else if(id>.5)glow=lite*(gain*(ri*2.8+a*.4)+brake*a*6.);else glow=lite*gain*ri*.5;
  edge=1.-smoothstep(0.,.006+e,min(min(UV.x,1.-UV.x)*sz.x,min(UV.y,1.-UV.y)*sz.y));
 }
 else if(t==7){col=vec3(.50,.17,.02)*prism;glow=amb*(gain*.7+tl*4.);}
 else if(t==8){col=red*.7*prism;glow=lite*gain*1.5;}
 else{col=vec3(.30,.010,.008)*(.45+.9*prism);glow=lite*gain*.03;}
 col=mix(col,vec3(.006),edge*.8);glow*=(1.-edge)*dead;
 float low=(1.-smoothstep(.4,1.1,p.y))*.10;
 ALBEDO=mix(mix(col,vec3(.13,.11,.09),low),vec3(.04),1.-dead);EMISSION=glow*(1.-low);
 ROUGHNESS=.09+low+.4*(1.-dead);SPECULAR=.6;METALLIC=0.;CLEARCOAT=1.;CLEARCOAT_ROUGHNESS=.03+low*.5;
}
