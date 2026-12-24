shader_type spatial;
#include "res://tr_base.gdshaderinc"
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec3 a=gr(pp,on,.57),b=gr(pp,on,2.7);
 float d=clamp((road(pp,on,a)*.42+smoothstep(.45,.75,b.g*(.5+a.r))*.35+(1.-COLOR.a)*(.3+.5*a.r)+.03)*grime_gain,0.,.85);
 vec3 fl=chips(mark,a,b,pp,on);
 d=clamp(d+fl.x*.6+mark.z*.4*a.r+mark.y*.12,0.,.9);
 ALBEDO=mix(c*.86,vec3(.12,.104,.084)*mix(1.,.45,wet),d);
 METALLIC=1.-d;
 ROUGHNESS=mix(.055+.06*a.r+mark.y*.12,.7,d);
 SPECULAR=.6;
}
