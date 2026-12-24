shader_type spatial;
render_mode cull_back,depth_draw_opaque,specular_schlick_ggx;
// Всё неокрашенное: пластик, резина, диски, хром, салон, номера, решётки. Вид материала в COLOR.a (шаг 0.1)
#include "res://car_base.gdshaderinc"
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform float wet=0.;
uniform float snow=0.;
uniform float night=0.;
varying vec3 p;
varying vec3 on;
varying flat float layer; // 0 кузов, 1 колесо, 2 смазанный диск, 3 спицы, 4 диск издали, 5 суппорт
varying float ao;
varying flat float var_;
varying vec2 wq; // точка колеса после поворота, от оси
void vertex(){
 p=VERTEX;on=NORMAL;layer=0.;ao=1.;var_=0.;wq=vec2(0.);
 if(UV2.x>=1.){
  layer=floor(UV2.x+.0005);
  float k=floor((UV2.y+16.)/32.);vec3 hub=vec3(k*.01*(VERTEX.x<0.?-1.:1.),UV2.x-layer,UV2.y-k*32.);
  bool fast=spin>7.;vec3 q=VERTEX,n=NORMAL;
  if((layer==3.&&fast)||(layer==2.&&!fast))q=hub;
  else if(layer<6.){
   if(layer<5.){float a=mod(roll/hub.y,6.2831853),c=cos(a),s=sin(a);vec2 e=q.yz-hub.yz;
    q.yz=hub.yz+vec2(e.x*c+e.y*s,-e.x*s+e.y*c);n.yz=vec2(n.y*c+n.z*s,-n.y*s+n.z*c);}
   if(hub.z<0.&&(bounce.w<.5||hub.z<-2.)){float c=cos(steer),s=sin(steer);vec2 e=q.xz-hub.xz;q.xz=hub.xz+vec2(e.x*c-e.y*s,e.x*s+e.y*c);n.xz=vec2(n.x*c-n.z*s,n.x*s+n.z*c);}
   if(hit_p.w>0.){ // колесо уходит целиком и заваливается
    vec3 m=crush(hub)-hub;float l=length(m);q+=m;q.y=max(q.y,0.);q.x+=sign(hub.x)*(q.y-hub.y)*min(l*1.3,.5);}
  }
  wq=q.zy-hub.zy;VERTEX=q;NORMAL=n;
 }else{ao=UV2.y;var_=floor(UV2.x*10.+.5);VERTEX=body_at(p);NORMAL=crush_n(p,NORMAL);}
}
float bar(float x,float w,float e){return smoothstep(-e,e,w-abs(x));}
void fragment(){
 int code=int(COLOR.a*10.+.5);
 float px=max(length(dFdx(p)),length(dFdy(p)));
 vec3 col=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec2 uv=vec2(p.x+p.z,p.y);
 float n1=texture(grain,uv*vec2(.7,.9)).r,n2=texture(grain,uv*vec2(3.1,3.7)+.3).g;
 float m=.6*n1+.4*n2,low=1.-smoothstep(.15,1.15,p.y);
 float soil=.08+.38*low*m+.14*m;
 float rough=.62,metal=0.,spec=.42,coat=0.;
 vec3 glow=vec3(0.);
 if(code==0){rough=.58+.16*n2;col*=.85+.4*n2;soil*=.5;}
 else if(code==1){rough=.12;coat=1.;soil*=.45;}
 else if(code==2){
  // резина: боковина с рёбрами и надписью, протектор с канавками и ламелями
  float t=UV.y,e=fwidth(t)*1.2;
  if(t<.5){
   float ring=.5+.5*cos(t*150.);ring=mix(ring,.5,smoothstep(.01,.03,fwidth(t)));col*=.80+.40*ring;
   vec4 s=texture(atlas,vec2(.4155+fract(UV.x*2.)*.583,mix(.8785,.8215,clamp((t-.17)/.16,0.,1.))));
   col+=smoothstep(.10,.25,s.r)*.030*bar(t-.25,.075,.004);
   float edge=smoothstep(.40,.46,t)*step(.25,fract(UV.x*58.));col*=1.-.35*edge*(1.-smoothstep(.002,.01,px));
  }else{
   float r=clamp((t-.60)/.32,0.,1.);
   float gr=max(max(bar(r-.20,.032,.012),bar(r-.41,.036,.012)),max(bar(r-.62,.036,.012),bar(r-.83,.032,.012)));
   float zig=abs(fract(r*4.8)-.5)*.5,lug=smoothstep(.62,.80,abs(fract(UV.x*64.+zig)-.5)*2.);
   lug*=mix(.55,1.,step(.12,abs(r-.5)));
   float far=smoothstep(.0012,.006,px);
   col*=1.-.80*mix(max(gr,lug*.8),.38,far);rough=.80;
   soil+=.10;
  }
  rough=.84;spec=.28;soil=soil*.50+.03;
 }
 else if(code==3){rough=.93;spec=.2;soil=0.;col*=.8+.4*n2;}
 else if(code==4){metal=.92;rough=.27+.12*n2;soil=soil*.75;}
 else if(code==5){metal=1.;rough=.055+.05*n2;soil*=.28;}
 else if(code==6){
  // решётка в метрах: 0 рёбра, 1 соты, 2 стойки, 3 ромб
  float g,e;
  if(var_==1.){vec2 q=UV/vec2(.030,.026);float r=floor(q.y);q.x+=.5*mod(r,2.);vec2 f=fract(q)-.5;float h=max(abs(f.x)+abs(f.y)*.55,abs(f.y)*1.15);e=fwidth(h);g=smoothstep(.40-e,.40+e,h);g=mix(g,.34,smoothstep(.12,.45,e));}
  else if(var_==3.){vec2 q=vec2(UV.x+UV.y,UV.x-UV.y)/.016;vec2 f=abs(fract(q)-.5);float h=max(f.x,f.y);e=fwidth(h);g=smoothstep(.36-e,.36+e,h);g=mix(g,.44,smoothstep(.12,.45,e));}
  else{float y=(var_==2.?UV.x:UV.y)/.021;e=fwidth(y);float r=fract(y),s=smoothstep(.62-e,.62+e,r)*(1.-smoothstep(1.-e*1.5,1.,r));g=mix(s*(.45+.9*smoothstep(.62,1.,r)),.30,smoothstep(.5,1.4,e));}
  col=mix(vec3(.002),col,g);rough=mix(.95,.32,g);spec=.5*g;soil*=g*.7;
 }
 else if(code==7){vec3 t=texture(atlas,UV).rgb;col*=t;rough=.40;soil*=.42;glow=t*night*(on.z>.3?.55:.05);}
 else if(code==8){
  // световозвращающая плёнка: соты гасятся вдали
  vec2 h=UV*160.;float e=max(fwidth(h.x),fwidth(h.y));
  float c=mix(.80+.4*step(.12,fract(h.x))*step(.12,fract(h.y)),1.1,smoothstep(.3,1.,e));
  col*=c;rough=.32;soil*=.6;glow=col*(.05+night*1.3*pow(clamp(dot(NORMAL,VIEW),0.,1.),3.));
 }
 else if(code==9){rough=.55+.2*n2;metal=.35;soil=.18+.5*low*m+.3*m;col*=.7+.6*n1;}
 else if(code==10){
  // стальной диск грузовика: UV.x угол, UV.y радиус 0..1
  float a=(fract(UV.x*10.)-.5)*2.,r=UV.y,hole=length(vec2(a*r*1.02,(r-.665)*4.6)),e=max(fwidth(hole),.002);
  float h=1.-smoothstep(.30-e,.30+e,hole),lip=smoothstep(.30,.36,hole)-smoothstep(.36,.46,hole);
  float nut=length(vec2((fract(UV.x*10.+.5)-.5)*2.*r,(r-.41)*3.4)),nu=1.-smoothstep(.085,.115+e,nut);
  float bl=smoothstep(5.,9.,spin);
  h=mix(h,.34*(1.-smoothstep(.02,.10,abs(r-.665))),bl);nu=mix(nu,.3*(1.-smoothstep(.0,.06,abs(r-.41))),bl);
  col*=(.72+.5*n2)*(1.+.22*lip*(1.-bl));col=mix(col,vec3(.004),h);col=mix(col,vec3(.055,.050,.046),nu*.8);
  metal=.80*(1.-h);rough=mix(.38+.15*n2,.95,h);spec=.5*(1.-h);soil=(.14+.26*m+.25*smoothstep(.75,1.,r)*m)*(1.-h);
 }
 if(layer==2.||layer==4.){
  // смазанные спицы: светлая кромка, полупрозрачная середина, неподвижный блик «бабочкой»
  float r=UV.y,k=mix(.62,.27,smoothstep(.16,.42,r));k=mix(k,.36,smoothstep(.60,.85,r));k=mix(k,1.,smoothstep(.90,.95,r));
  k*=1.-.45*(1.-smoothstep(.02,.05,abs(r-.20)));
  float a=atan(wq.x,wq.y+1e-6),bow=pow(abs(cos(a-.35)),5.)*smoothstep(.10,.35,r);
  col=mix(vec3(.010),col*(1.+.9*bow),clamp(k,0.,1.));metal=.55;rough=.38;soil=.08;
 }
 float w=layer==0.?hit_w(p):0.;if(w>0.&&code!=3){float c=cn3(p*31.);col=mix(col,vec3(.05),.4*w*c);rough=mix(rough,.8,.5*w);}
 vec3 dust=mix(vec3(.118,.108,.092),vec3(.048,.043,.038),wet*.85);
 soil=clamp(soil,0.,.8);
 col=mix(col,dust,soil);
 col=mix(col,vec3(.78,.81,.85),snow*(smoothstep(.6,.95,normalize(on+vec3(0.,1e-6,0.)).y)*(.35+.5*m)+.22*low*m*step(.5,layer))*float(code!=3));
 ALBEDO=col;METALLIC=metal*(1.-soil);
 ROUGHNESS=clamp(mix(rough,.90,soil)*(1.-.45*wet*float(code!=3)),.04,1.);
 SPECULAR=spec;CLEARCOAT=coat*(1.-soil);CLEARCOAT_ROUGHNESS=.06;
 EMISSION=glow*.5;
 AO=layer>0.?mix(.35,1.,smoothstep(.02,.40,p.y)):clamp(ao,0.,1.);AO_LIGHT_AFFECT=.35;
}
