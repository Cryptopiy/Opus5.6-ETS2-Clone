shader_type spatial;
#include "res://tr_base.gdshaderinc"
// Доски настила и ящиков. UV в метрах: x вдоль волокна; COLOR.a сдвиг рисунка доски
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec2 u=UV+vec2(COLOR.a*17.,COLOR.a*31.);
 float g1=texture(grime,vec2(u.y*2.6,u.x*.17)).b,g2=texture(grime,vec2(u.y*9.,u.x*.5)).b;
 float knot=smoothstep(.72,.86,texture(grime,u*vec2(.7,2.6)).g);
 vec3 a=gr(pp,on,.35),b=gr(pp,on,1.9);
 c*=.30+.44*g1+.26*g2;
 c=mix(c,vec3(.05,.03,.02),knot*.45);
 float worn=smoothstep(.45,.9,a.r);
 c=mix(c,vec3(.23,.215,.19)*(.7+.5*g2),worn*.45);
 float oil=smoothstep(.62,.88,1.-gr(pp,on,.17).r)*.55;
 c*=1.-oil*step(.6,on.y);
 float spat=smoothstep(.5,.8,b.g*(.5+a.r))*.4;
 c=mix(c,vec3(.13,.112,.09),spat);
 ALBEDO=mix(c*mix(1.,.48,wet),vec3(.78),frost(on,a,b));
 ROUGHNESS=mix(.86,.26+.25*a.r,wet*.9);
 SPECULAR=.38;
 float near=1.-smoothstep(1.5,7.,length(VERTEX));
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,(g2*.0016+g1*.0014)),near));
}
