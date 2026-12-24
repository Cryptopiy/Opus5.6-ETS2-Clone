shader_type spatial;
#include "res://tr_base.gdshaderinc"
// Полированная нержавейка цистерны: круговая шлифовка, лёгкая волна листа, швы в UV.y (метры вдоль)
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 a=gr(pp,on,.23),b=gr(pp,on,1.6);
 float along=pp.z;
 float ang=atan(on.x,on.y);
 float w=texture(grime,vec2(along*.09,ang*.11)).r*.010+texture(grime,vec2(along*.35,ang*.3)).r*.0016;
 float ring=texture(grime,vec2(along*6.,ang*.13)).r;
 float seam=abs(fract((along+.822)/1.685+.5)-.5)*1.685;
 float weld=1.-smoothstep(.006,.022+fwidth(along),seam);
 float heat=(1.-smoothstep(.02,.10,seam));
 float under=smoothstep(.15,-.9,on.y);
 float st=texture(grime,vec2(along*.55,ang*.30)).b;
 float film=clamp((under*(.22+.5*a.r)+smoothstep(.62,.95,st)*.16*smoothstep(.9,.1,on.y)+smoothstep(.5,.8,b.g*(.5+a.r))*(.10+.5*under)+.03)*grime_gain,0.,.85);
 vec3 fl=chips(mark,a,b,pp,on);
 film=clamp(film+mark.z*.4*a.r,0.,.9);
 vec3 c=vec3(.66,.665,.66)*(.93+.10*ring);
 c*=1.-.35*fl.z;
 c=mix(c,vec3(.55,.52,.46),heat*.35);
 c=mix(c,vec3(.40),weld*.5);
 ALBEDO=mix(c,vec3(.13,.112,.09)*mix(1.,.5,wet),film);
 METALLIC=1.-film*.9;
 ROUGHNESS=mix(.13+.07*ring+.05*a.r+weld*.25+mark.y*.05+fl.x*.25,.7,film)*mix(1.,.8,wet);
 SPECULAR=.5;
 ANISOTROPY=.55;
 ANISOTROPY_FLOW=vec2(1.,0.);
 float near=1.-smoothstep(6.,30.,length(VERTEX));
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,w+weld*.002),near*.9));
}
