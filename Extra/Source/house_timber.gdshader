shader_type spatial;
// Дерево: UV.x поперёк волокон, UV.y вдоль, метры. COLOR.rgb тон, COLOR.a: 1 брёвна сруба, .5 доски, 0 цельный брус
#include "res://house_common.gdshaderinc"
uniform sampler2D tex:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D nrm:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying float h;
void vertex(){h=VERTEX.y;}
void fragment(){
 float logs=step(.75,COLOR.a),board=step(.25,COLOR.a)*(1.-logs);
 float pitch=mix(1.,mix(.165,.21,logs),max(logs,board));
 float k=floor(UV.x/pitch),f=fract(UV.x/pitch);
 float id=th(vec2(k,3.)+floor(COLOR.rg*40.));
 vec2 uv=vec2(UV.x*1.35+id*7.3,UV.y*mix(.62,.40,logs)+id*3.7);
 vec2 dx=dFdx(UV)*vec2(1.35,.6),dy=dFdy(UV)*vec2(1.35,.6);
 vec3 t=textureGrad(tex,uv,dx,dy).rgb;
 vec2 nm=textureGrad(nrm,uv,dx,dy).rg*2.-1.;
 float w=fwidth(UV.x)/pitch;
 float solid=1.-max(logs,board);
 // щель между досками, круглый профиль бревна
 float gap=mix(.035,.055,logs)+w*.6;
 float e=min(f,1.-f);
 float seam=(1.-smoothstep(gap*.35,gap,e))*(1.-solid)*clamp(1.4-w*2.,.35,1.);
 float r=(f-.5)*2.;
 nm.x=nm.x*1.15+logs*r*abs(r)*.95*clamp(1.3-w*2.,.0,1.)+board*(th(vec2(k,9.))-.5)*.10;
 vec3 tone=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float g=lum(t);
 float age=fbm3(vec2(UV.x*1.1+id,UV.y*.45));
 vec3 col=tone*mix(.35,1.75,smoothstep(.02,.30,g))*mix(.74,1.24,id)*mix(.80,1.15,age);
 // выгоревшее серое дерево, чёрные потёки
 col=mix(col,vec3(lum(col))*vec3(1.10,1.05,.98)*1.25,.45*smoothstep(.45,.8,age));
 float dr=tn(vec2(UV.y*7.,h*.5))*.5+tn(vec2(UV.y*19.,h*.7))*.5;
 col*=1.-.38*smoothstep(.55,.85,dr)*logs;
 col*=1.-seam*.86;
 col*=mix(1.,.52,1.-smoothstep(.0,.7,h+age*.4-.2));
 float cap=snow*smoothstep(.45,.75,(INV_VIEW_MATRIX*vec4(NORMAL,0.)).y);
 col*=mix(1.,.58,wet*.8);
 ALBEDO=mix(col,vec3(.80,.85,.92),cap);
 NORMAL=bumped(NORMAL,VERTEX,UV,vec2(nm.x,-nm.y*.6));
 ROUGHNESS=mix(.82,.5,wet*.7);
 SPECULAR=.3;
 AO=1.-seam*.8;
 AO_LIGHT_AFFECT=.6;
}
