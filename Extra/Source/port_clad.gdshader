shader_type spatial;
#include "res://tint.gdshaderinc"
// Профилированный лист. UV метры (вдоль, вверх). COLOR.a: 1 вертикальный профиль, .75 секционные ворота, .5 горизонтальный профиль, .25 гладкий лист, 0 рейки шумозащиты
uniform sampler2D stain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D rustmap:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying vec3 tv;
varying vec3 bv;
varying vec3 on;
void vertex(){
 on=NORMAL;vec3 t=abs(NORMAL.y)>.9?vec3(1.,0.,0.):normalize(cross(vec3(0.,1.,0.),NORMAL));vec3 b=cross(NORMAL,t);
 tv=(MODELVIEW_MATRIX*vec4(t,0.)).xyz;bv=(MODELVIEW_MATRIX*vec4(b,0.)).xyz;
}
vec2 prof(float x,float a,float b){ // наклон и глубина трапеции
 float u=smoothstep(a-.03,a+.01,x)*(1.-smoothstep(b-.01,b+.03,x));
 float d=smoothstep(1.-b-.03,1.-b+.01,x)*(1.-smoothstep(1.-a-.01,1.-a+.03,x));
 return vec2(u-d,smoothstep(a,b,x)*(1.-smoothstep(1.-b,1.-a,x)));
}
void fragment(){
 vec2 q=UV;vec2 fw=fwidth(q);float a=COLOR.a;
 float m=texture(stain,q*.17).g,m2=texture(stain,q.yx*.61+.2).g;
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));vec3 n=NORMAL;float ao=1.;
 float roof=smoothstep(.6,.9,on.y);
 if(a>.9){
  vec2 f=prof(fract(q.x/.30),.22,.36);float k=1.-smoothstep(.03,.16,fw.x);
  n=normalize(n-tv*f.x*.62*k);ao=mix(.88,1.-.30*f.y,k);
  c*=.93+.14*th(vec2(floor(q.x/1.05),3.));
  c*=1.-.20*(1.-smoothstep(.0,.012,abs(fract(q.x/1.05)-.5)*1.05))*k;
 }else if(a>.65){
  float y=fract(q.y/.52);float k=1.-smoothstep(.02,.12,fw.y);
  ao=1.-.55*(1.-smoothstep(.0,.022,min(y,1.-y)*.52))*k;
  float r=fract(q.y/.104);n=normalize(n+bv*(smoothstep(.0,.2,r)*(1.-smoothstep(.2,.4,r))-smoothstep(.6,.8,r)*(1.-smoothstep(.8,1.,r)))*.16*k);
 }else if(a>.4){
  vec2 f=prof(fract(q.y/.25),.2,.36);float k=1.-smoothstep(.03,.14,fw.y);
  n=normalize(n-bv*f.x*.6*k);ao=mix(.88,1.-.32*f.y,k);
 }else if(a<.1){
  float y=q.y/.145;float r=fract(y);float k=1.-smoothstep(.02,.09,fw.y);
  float id=floor(y)+floor(q.x/4.)*17.;
  ao=mix(.78,mix(.34,1.,smoothstep(.0,.16,r)*(1.-smoothstep(.86,1.,r))),k);
  n=normalize(n+bv*(r-.5)*.5*k);
  c*=mix(1.,.74+.46*th(vec2(id,5.)),k)*(.84+.34*tn(vec2(q.x*1.1,floor(y)*9.)));
 }
 float st=tn(vec2(q.x*3.3,q.y*.12))*.5+tn(vec2(q.x*9.1,q.y*.26+4.))*.5;
 float low=1.-smoothstep(.2,2.1,q.y);
 float cl=tn(q*.23)*.6+tn(q*.9)*.4;
 float lum=dot(c,vec3(.3,.6,.1));
 c=mix(c,vec3(lum)*1.1,.12+.2*cl);
 c*=.78+.36*m;
 c=mix(c,vec3(.088,.080,.068),clamp(.42*low*(.5+m2)+.40*smoothstep(.45,.75,st)*(.5+.5*cl)+roof*.35*cl,0.,.7));
 float rust=smoothstep(.80,.92,tn(q*vec2(2.1,1.3)+20.)*.55+st*.40+.16*low+.12*(.8-m2));
 c=mix(c,texture(rustmap,q*.4).rgb*.85,rust*.8);
 float ice=snow*roof;
 ALBEDO=mix(c*ao*(1.-.28*wet),vec3(.77,.81,.87),ice);
 AO=ao;AO_LIGHT_AFFECT=.3;
 METALLIC=.06;
 ROUGHNESS=mix(mix(.52+.2*cl,.88,rust),mix(.36,.20,roof)+.18*cl,wet*(.55+.35*roof));
 SPECULAR=mix(.24,.45,roof);
 NORMAL=n;
}
