shader_type spatial;
#include "res://dent.gdshaderinc"
// Салон. finish: 0 мягкий пластик, 1 твёрдый, 2 чёрный глянец, 3 кожа, 4 ткань, 5 металл, 6 резина, 7 матовая бумага
uniform int finish;
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform mat4 to_cab;
uniform float night;
uniform vec3 lamp=vec3(.0);
uniform float scale=9.;
varying vec3 p;
varying vec3 n0;
varying vec3 c;
varying vec3 cn;
float h2(vec2 q){q=fract(q*vec2(.1031,.1030));q+=dot(q,q.yx+33.33);return fract((q.x+q.y)*q.x);}
float n2(vec2 q){vec2 i=floor(q),f=fract(q);f=f*f*(3.-2.*f);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+vec2(1,1)),f.x),f.y);}
void vertex(){
 p=VERTEX;n0=NORMAL;
 mat4 m=to_cab*MODEL_MATRIX;
 if(dent_n>0){vec3 q=(m*vec4(VERTEX,1.)).xyz+vec3(-.61,2.77,-3.695);vec3 d=dent(q)-q;VERTEX+=transpose(mat3(m))*d*.62;}
 c=(m*vec4(VERTEX,1.)).xyz;cn=normalize((m*vec4(NORMAL,0.)).xyz);
}
float pane(vec3 q,vec3 nw,float area,vec3 n){vec3 v=q-c;float d=dot(v,v);v/=sqrt(d);return area*max(dot(n,v),0.)*abs(dot(nw,v))/(3.1416*(d+.06));}
void fragment(){
 vec3 n=normalize(n0);
 vec3 w=pow(abs(n),vec3(5.));w/=w.x+w.y+w.z;
 vec2 uv=w.x>w.y&&w.x>w.z?p.zy:(w.y>w.z?p.xz:p.xy);
 vec3 t=texture(grain,uv*scale).xyz;
 vec3 t2=texture(grain,uv.yx*scale*.37+.3).xyz;
 vec2 s=t.xy*2.-1.;
 float smudge=n2(uv*31.)*.6+n2(uv*83.)*.4;
 vec3 col=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2))*1.85+(finish==2?.005:.016);
 col*=vec3(1.07,1.,.92);
 float depth=.55,rough=.62,spec=.38,metal=0.;
 if(finish==0){depth=.42;rough=.60-.10*t.z+.06*smudge;}
 else if(finish==1){depth=.26;rough=.47-.06*t.z+.10*smudge;spec=.42;}
 else if(finish==2){depth=0.;rough=.07+.20*smoothstep(.55,.85,smudge);spec=.5;}
 else if(finish==3){depth=.40;rough=.50-.16*t2.z+.10*smudge;spec=.40;col*=.82+.36*t2.z;}
 else if(finish==4){depth=.62;rough=.93;spec=.12;col*=.70+.55*t.z;}
 else if(finish==5){depth=.05;rough=.40+.10*smudge+.05*t.z;metal=.85;}
 else if(finish==6){depth=.3;rough=.80;spec=.25;}
 else{depth=.05;rough=.85;spec=.2;}
 col*=.90+.18*smudge;
 float dust=max(n.y,0.)*smoothstep(.45,.9,n2(uv*13.)*.7+smudge*.3);
 if(finish<2||finish==6)col=mix(col,vec3(.19,.18,.165),dust*.045);
 // сколько окон видит точка: лобовое, двери
 vec3 q=normalize(cn);
 float open=0.;
 for(int i=0;i<3;i++){float x=-.18+float(i)*.79;open+=pane(vec3(x,-.10,-1.20),vec3(0,.1,1.),.42,q)+pane(vec3(x,.44,-1.15),vec3(0,.1,1.),.42,q);}
 open+=pane(vec3(-.56,.10,-.62),vec3(1,0,0),.42,q)+pane(vec3(-.56,.10,-.05),vec3(1,0,0),.34,q)+pane(vec3(1.78,.10,-.45),vec3(1,0,0),.62,q);
 AO=clamp(.40+open*3.0,0.,1.);
 AO_LIGHT_AFFECT=0.;
 ALBEDO=col;
 METALLIC=metal;ROUGHNESS=rough;SPECULAR=spec*clamp(.45+open*2.,0.,1.);
 EMISSION=col*lamp*2.2*(.35+.65*max(0.,q.y*.4+.6))+col*vec3(.9,.75,.6)*night*.010;
 float fade=1.-smoothstep(.0006,.0028,fwidth(uv.x)+fwidth(uv.y));
 vec3 dn=vec3(0.);
 if(w.x>w.y&&w.x>w.z)dn=vec3(0.,s.y,s.x);else if(w.y>w.z)dn=vec3(s.x,0.,s.y);else dn=vec3(s.x,s.y,0.);
 vec3 nv=normalize(n-dn*depth*mix(.25,1.,fade));
 NORMAL=normalize((VIEW_MATRIX*vec4(MODEL_NORMAL_MATRIX*nv,0.)).xyz);
}
