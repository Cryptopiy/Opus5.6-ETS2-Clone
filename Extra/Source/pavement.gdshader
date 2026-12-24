shader_type spatial;
#include "res://tint.gdshaderinc"
// Мощение деревни. UV метры (вдоль, поперёк). COLOR.r вид: 0 брусчатка тротуара, .25 бордюр, .5 лоток из булыжника, .75 плитняк дорожек. COLOR.g близость стены или травы
uniform sampler2D stone:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stone_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying flat float kind;
void vertex(){kind=floor(COLOR.r*4.+.5);TANGENT=vec3(0.,0.,-1.);BINORMAL=vec3(1.,0.,0.);}
float lum(vec3 c){return dot(c,vec3(.3,.6,.1));}
void fragment(){
 vec2 p=UV;float px=max(length(dFdx(p)),length(dFdy(p)));
 vec2 cell=vec2(.205,.103);float gap=.0045,round_=.010;
 vec3 lo=vec3(.150,.138,.122),hi=vec3(.245,.226,.200);
 vec2 q=p;
 if(kind==2.){cell=vec2(.145,.135);gap=.011;round_=.030;lo=vec3(.085,.083,.080);hi=vec3(.185,.178,.168);q+=vec2(tn(p*3.1)-.5,tn(p*2.7+5.)-.5)*.03;}
 if(kind==1.){cell=vec2(1.0,9.);gap=.006;lo=hi=vec3(.235,.226,.212);}
 if(kind==3.){cell=vec2(.62,.47);gap=.013;round_=.035;lo=vec3(.140,.128,.110);hi=vec3(.255,.232,.196);q+=vec2(tn(p*1.3)-.5,tn(p*1.1+5.)-.5)*.22;}
 vec2 g=q/cell;float row=floor(g.y);g.x+=.5*mod(row,2.)+(kind==3.?.37*th(vec2(row,2.)):0.);
 vec2 id=vec2(floor(g.x),row);vec2 f=(fract(g)-.5)*cell;
 vec2 e=cell*.5-abs(f);float d=kind==1.?e.x:min(e.x,e.y);
 float aa=px*.8+.0004;float joint=1.-smoothstep(gap-aa,gap+aa,d);float far=smoothstep(.02,.07,px);
 joint=mix(joint,.12,far);
 float h1=th(id+3.),h2=th(id+71.);
 vec3 t=texture(stone,p*1.7+id*.13).rgb;float l=lum(t)/.35;
 vec3 c=mix(lo,hi,mix(h1,.5,far*.7))*mix(vec3(1.),vec3(1.10,.95,.84),step(.72,h2)*.8*(1.-far))*clamp(.45+.6*l,.5,1.5);
 float big=tn(p*.42)*.6+tn(p*1.9)*.4;c*=mix(.66,1.16,big);
 // швы: песок, грязь, мох у края
 float damp=smoothstep(.45,.85,COLOR.g+.45*(tn(p*2.3+9.)-.5));
 vec3 soilc=mix(vec3(.075,.062,.048),vec3(.050,.068,.022),clamp(damp+.25*step(.6,tn(p*5.)),0.,1.));
 c=mix(c,soilc,joint*.88);
 c=mix(c,soilc*1.5,damp*.45*smoothstep(.35,.7,tn(p*7.)));
 // жвачка и пятна
 vec2 sp=floor(p*2.6);vec2 so=(fract(p*2.6)-.5)-(vec2(th(sp),th(sp+9.))-.5)*.7;
 c*=1.-.35*step(.80,th(sp+31.))*(1.-smoothstep(.02,.05,length(so)));
 float puddle=smoothstep(.62,.75,tn(p*vec2(.35,1.1)+3.)+(kind==2.?.18:0.))*wet;
 c*=1.-wet*.42;
 float cover=snow*smoothstep(.2,.5,.9-.3*tn(p*1.4));
 ALBEDO=mix(c,vec3(.78,.82,.89),cover);
 vec2 b=(1.-smoothstep(vec2(gap),vec2(gap+round_),e))*sign(f);if(kind==1.)b.y=0.;
 vec3 nt=texture(stone_n,p*1.7+id*.13).xyz*2.-1.;
 vec2 tilt=(vec2(h1,h2)-.5)*(kind>=2.?.16:.07);
 vec2 nn=(b*.75+tilt)*(1.-far)+nt.xy*.35*(1.-far);nn*=1.-puddle*.9;
 NORMAL_MAP=vec3(clamp(nn,-1.,1.)*.5+.5,1.);
 ROUGHNESS=mix(mix(.86,.93,joint),mix(.42,.10,puddle),wet);
 SPECULAR=.35;AO=1.-.35*joint*(1.-far);AO_LIGHT_AFFECT=.3;
}
