shader_type spatial;
#include "res://tr_base.gdshaderinc"
// Огни. COLOR.rgb цвет рассеивателя, COLOR.a*16 = канал: 0 отражатель, 1 габарит, 2 стоп, 3 ход назад, 4 боковые жёлтые, 5 ближний, 6 ДХО, 7 поворот (узел включают видимостью), 8 дальний и верхний свет, 9 погашенный рассеиватель
// UV в метрах для рисунка диодов
uniform float power[10];
instance uniform float dead=0.; // фара разбита
void vertex(){BEND}
void fragment(){
 SCAR
 int ch=int(COLOR.a*16.+.5);
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec3 a=gr(pp,on,.5),b=gr(pp,on,2.5);
 float dist=length(VERTEX),near=1.-smoothstep(1.5,7.,dist);
 float fw=fwidth(UV.x)+fwidth(UV.y);
 float soft=smoothstep(.004,.012,fw);
 vec2 g=fract(UV/.0125)-.5;
 float dot_=smoothstep(.38,.10,length(g));
 float led=mix(dot_*2.6,1.,soft);
 float film=(road(pp,on,a)*.35+.05)*grime_gain;
 float p=power[clamp(ch,0,9)];
 p*=1.-dead;
 float pris=(abs(g.x)+abs(g.y));
 vec3 e=vec3(0.);
 if(ch==1||ch==2||ch==3||ch==7)e=c*p*(.25+led);
 else if(ch==4)e=c*p*(.5+.7*led);
 else if(ch==6)e=c*p;
 else if(ch==5||ch==8){e=c*p;}
 ALBEDO=mix(c*(ch==0?1.:.50)*(.75+.35*pris*near),vec3(.12,.10,.08),film);
 EMISSION=e*(1.-film*.7);
 METALLIC=ch==0?.95:0.;
 ROUGHNESS=mix(ch==0?.10:.07,.6,film);
 SPECULAR=.7;
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,pris*.0011),near*(ch==6?0.:.8)));
}
