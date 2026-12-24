shader_type spatial;
render_mode cull_disabled;
#include "res://dent.gdshaderinc"
// Подушка безопасности: air 1 надута, 0 обвисла. Начало у руля, ось Z к водителю, span радиус полотна
instance uniform float air=1.;
instance uniform float span=.30;
instance uniform float ride=0.; // 1: подушка салона, едет вместе с рулём, который сдвигает interior.gdshader
uniform mat4 to_cab=mat4(1.);
uniform sampler2D grime:filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 pp;
float h2(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float n2(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
float pleat(float x){return asin(.95*sin(x*6.2831853))*.80;}
vec3 bag(vec3 p){
 float s=1.-air;
 vec2 q=p.xy/span;
 float r=clamp(length(q),0.,1.);
 float a=atan(q.y,q.x);
 float n=n2(q*2.3+4.),m=n2(q*5.1+9.);
 // под давлением ткань тянут шов по кругу и ленты внутри
 p.z-=air*.018*exp(-pow((r-.60)/.045,2.));
 p.z+=air*.006*pleat(a*1.91+n*.6)*smoothstep(.45,1.,r);
 // без газа полотно опадает, верх сползает на низ и свешивается мешком
 float body=p.z;
 p.z=mix(p.z,p.z*(.20+.16*n)+.020,s);
 float low=smoothstep(.45,-.75,q.y);
 p.z+=s*span*(.20*low*(1.-r*r)+.05*n);
 p.y-=s*span*(.30*(1.-r*r)+.34*smoothstep(.1,1.,-q.y)*(1.-.5*abs(q.x))+.10*m);
 p.x*=1.-s*.10*smoothstep(-.2,.9,q.y);
 // складки от ступицы к краям и поперечные провисы
 float f1=pleat(a*1.59+1.7*n)*smoothstep(.10,.55,r);
 float f2=pleat(q.y*2.1+q.x*.5+1.5*m);
 p.z+=s*span*(.070*f1+.052*f2*(1.-r*.5)+.030*pleat(q.x*3.7+q.y*1.3+2.*m));
 p.y+=s*span*.030*pleat(q.x*2.6+n);
 // верх опал на обод, полотно лежит поверх руля, ниже обода свисает
 p.y-=s*max(p.y,0.)*.42;
 float rim=smoothstep(.62,.40,length(p.xy)/.36);
 float over=.034+.026*n+.006*f1+.014*(1.-smoothstep(.09,.17,length(p.xy)));
 p.z=mix(p.z,max(p.z,over),s*smoothstep(-.34,-.18,p.y));
 p.z=mix(p.z,max(p.z,.018),s);
 p.z+=s*.016*rim*m;
 return p;
}
void vertex(){
 pp=VERTEX;
 vec3 u=NORMAL,t=normalize(abs(u.y)<.9?cross(u,vec3(0.,1.,0.)):cross(u,vec3(1.,0.,0.))),b=cross(u,t);
 vec3 c=bag(pp);
 NORMAL=normalize(cross(bag(pp+t*.006)-c,bag(pp+b*.006)-c)+u*1e-7);
 VERTEX=c;
 if(ride>.5&&dent_n>0){
  mat4 m=to_cab*MODEL_MATRIX;
  vec3 q=(m*vec4(VERTEX,1.)).xyz+vec3(-.61,2.77,-3.695);
  VERTEX+=transpose(mat3(m))*(dent(q)-q)*.62;
 }
}
void fragment(){
 vec2 q=pp.xy/span;
 float r=length(q);
 float a=atan(q.y,q.x);
 float near=1.-smoothstep(.6,2.5,length(VERTEX));
 vec2 w=pp.xy*520.;
 float weave=mix(.5,.5+.25*sin(w.x)+.25*sin(w.y),near*(1.-smoothstep(.5,2.,fwidth(w.x))));
 float g=texture(grime,pp.xy*3.1).r,g2=texture(grime,pp.xy*7.7+.3).g;
 vec3 c=vec3(.60,.585,.545)*(.80+.16*weave+.14*g);
 // двойной шов с прошивкой, выпускные отверстия и след пудры
 float seam=0.;
 for(int i=0;i<2;i++){float d=abs(r-(.60+float(i)*.045));seam=max(seam,(1.-smoothstep(.006,.012,d))*step(.35,fract(a*47.+float(i)*.5)));}
 float edge=1.-smoothstep(.0,.03,abs(r-.955));
 c*=1.-.42*seam-.25*edge;
 float vent=1.-smoothstep(.050,.060,length(vec2(abs(q.x)-.52,q.y-.50)));
 c=mix(c,vec3(.05),vent*.85);
 c=mix(c,vec3(.36,.33,.28),(1.-air)*smoothstep(.45,.75,g2)*.35);
 if(!FRONT_FACING)c*=.45;
 ALBEDO=c;
 ROUGHNESS=.92;SPECULAR=.18;
 AO=1.-.35*(1.-air)*smoothstep(.35,.7,1.-g);
 AO_LIGHT_AFFECT=.3;
}
