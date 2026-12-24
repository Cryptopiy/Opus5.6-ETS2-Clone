shader_type spatial;
// Окно: за стеклом комната (параллакс), шторы и тюль, снаружи отражение неба с кривизной старого стекла
// UV метры от левого нижнего угла проёма, UV2 размер проёма, COLOR.r семя, COLOR.g вид штор, COLOR.b число ячеек стекла
#include "res://house_common.gdshaderinc"
uniform float lit=0.;
uniform float glow=1.;
varying vec3 vw;
varying vec3 nw;
void vertex(){
 vec3 w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 vw=w-CAMERA_POSITION_WORLD;
 nw=normalize((MODEL_MATRIX*vec4(NORMAL,0.)).xyz);
}
void fragment(){
 vec3 n=normalize(nw),t=normalize(cross(vec3(0.,1.,0.),n));
 vec3 d=normalize(vw);
 vec3 r=vec3(dot(d,t),d.y,max(-dot(d,n),.02));
 float s=COLOR.r,s2=th(vec2(s*91.,3.)),s3=th(vec2(s*57.,8.));
 vec2 z=UV2;
 // комната
 vec3 lo=vec3(-1.1-s,-.92,0.),hi=vec3(z.x+1.4+s2,z.y+.55,3.4+1.4*s3);
 vec3 p=vec3(UV,0.);
 vec3 q=mix(lo,hi,step(vec3(0.),r));
 vec3 u=(q-p)/(r+sign(r)*1e-4+1e-6);
 float m=min(u.x,min(u.y,u.z));
 vec3 e=p+r*m;
 vec3 paper=mix(vec3(.40,.36,.28),mix(vec3(.24,.30,.28),vec3(.44,.40,.36),s2),s3);
 vec3 room;
 if(m==u.z){
  room=paper;
  vec2 b=e.xy-vec2(z.x*.5+(s-.5)*1.6,z.y*.62);
  if(abs(b.x)<.42&&abs(b.y)<.30)room=mix(vec3(.10,.07,.05),vec3(.26,.24,.18),step(abs(b.x),.36)*step(abs(b.y),.24));
  vec2 c=e.xy-vec2(z.x*.5+(s2-.5)*2.6,-.2);
  if(abs(c.x)<.55&&c.y<.75)room=vec3(.09,.055,.035)*(1.+.6*step(.9,fract(c.y*2.6)));
 }else if(m==u.y)room=r.y>0.?vec3(.55,.53,.48):vec3(.13,.085,.05);
 else room=paper*.8;
 float fall=1./(1.+e.z*e.z*.32);
 // шторы в 12 см за стеклом
 vec3 k=p+r*(.12/r.z);
 float cx=k.x/z.x;
 float kind=COLOR.g;
 float open=mix(.14,.34,s2);
 float fold=sin(k.x*62.+sin(k.y*2.3+s*9.)*1.4)*.5+.5;
 float side=min(cx,1.-cx);
 float drape=step(side+.03*sin(k.y*3.+s*20.),open)*step(.16,kind)*step(kind,.80);
 vec3 cloth=mix(vec3(.52,.48,.40),mix(vec3(.30,.16,.12),vec3(.26,.30,.27),step(.4,s3)),step(.66,s2))*(.45+.62*fold);
 float net=0.;
 if(kind>.42&&kind<.62)net=(.50+.22*fold)*step(k.y,z.y*mix(.52,1.,step(.54,kind)));
 float blind=step(z.y*(1.-.45*s3),k.y)*step(.80,kind);
 vec3 day=room*fall*.22;
 day=mix(day,vec3(.40,.39,.36)*(.5+.4*fold),net*.55);
 day=mix(day,cloth*.36,drape);
 day=mix(day,vec3(.50,.47,.39)*.5,blind);
 // тень от рамы и откоса по краям
 vec2 bd=min(UV,z-UV);
 day*=mix(.45,1.,smoothstep(0.,.10,min(bd.x,bd.y)));
 vec3 lamp=vec3(1.,.62,.27);
 vec3 ev=room*lamp*(1.3/(1.+dot(e-vec3(z.x*.5,z.y*.9,1.7),e-vec3(z.x*.5,z.y*.9,1.7))*.45));
 ev=mix(ev,vec3(1.,.72,.42)*(.42+.20*fold),net*.62);
 ev=mix(ev,cloth*lamp*1.05,drape);
 ev=mix(ev,vec3(1.,.66,.34)*.62,blind);
 ALBEDO=day*mix(1.,.5,lit);
 EMISSION=ev*lit*glow;
 // кривизна и разворот каждой ячейки
 float cells=max(1.,floor(COLOR.b*16.+.5));
 vec2 id=floor(UV/z*vec2(cells,3.));
 vec2 w=vec2(th(id+s*31.),th(id+s*57.+4.))-.5;
 w=w*.040+(vec2(tn(UV*2.6+s*40.),tn(UV*2.6+s*40.+30.))-.5)*.055;
 NORMAL=normalize(NORMAL+vec3(w,0.));
 float dirt=smoothstep(.45,.9,fbm3(UV*5.+s*20.))*.35+.5*(1.-smoothstep(0.,.07,min(bd.x,bd.y)));
 ALBEDO=mix(ALBEDO,vec3(.18,.17,.15),dirt*.16);
 ROUGHNESS=mix(.035,.22,dirt*.5);
 SPECULAR=1.;
}
