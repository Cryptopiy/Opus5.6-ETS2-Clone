shader_type spatial;
render_mode cull_disabled;
#include "res://tr_base.gdshaderinc"
// Лак тягача. COLOR.a>.5 красится в tint (COLOR.rgb множитель), иначе COLOR.rgb это собственный цвет
uniform vec3 tint:source_color=vec3(.1,.2,.3);
uniform float flake=.40;
void vertex(){BEND}
void fragment(){
 SCAR
 vec3 lit=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float own=step(COLOR.a,.5);
 vec3 a=gr(pp,on,.31),b=gr(pp,on,3.3);
 vec3 st=streak(pp,on);
 float dist=length(VERTEX);
 float near=1.-smoothstep(2.,9.,dist);
 vec3 base=mix(tint*lit*.66,lit,own);
 // металлик: зерно видно только вблизи
 vec2 fu=abs(on.x)>.6?pp.zy:(abs(on.y)>.7?pp.xz:pp.xy);
 float sp=fract(sin(dot(floor(fu*700.),vec2(12.99,78.2)))*43758.5);
 float met=flake*(1.-.8*own);
 base*=1.+(sp-.5)*.5*met*near*(1.-smoothstep(1.,4.,dist));
 float film=road(pp,on,a);
 float spat=smoothstep(.34,.95,b.g*(.45+.9*a.r))*clamp(film*2.2,0.,1.);
 float run=smoothstep(.56,.92,st.b)*(.04+.12*smoothstep(2.6,.8,pp.y));
 float top=smoothstep(.6,.95,on.y)*(.05+.22*a.r);
 float front=smoothstep(.55,.9,-on.z)*smoothstep(.75,1.3,pp.y);
 float bug=smoothstep(.55,.80,texture(grime,pp.xy*vec2(.83,.71)+.2).g)*front*(1.-smoothstep(2.4,3.7,pp.y)*.5);
 float chip=smoothstep(.66,.80,texture(grime,pp.xy*vec2(2.7,2.4)+.47).g)*smoothstep(.55,.9,-on.z)*(1.-smoothstep(.9,1.9,pp.y));
 float d=clamp((film*.62+spat*.55+run+top)*grime_gain,0.,.93);
 vec3 mud=vec3(.128,.110,.089)*(.60+.7*a.r);
 mud=mix(mud,mud*.42,wet*.8);
 vec3 col=mix(base,mud,d);
 col=mix(col,vec3(.16,.14,.09)*(.4+a.r),bug*.42);
 col=mix(col,vec3(.31,.31,.30),chip*.7*near);
 // после удара: трещины лака по изломам, содранный грунт, голый металл, бетонная пыль в месте контакта
 vec3 fl=chips(mark,a,b,pp,on);
 float mist=clamp(mark.z*.75+smoothstep(.25,.95,mark.y)*.42,0.,1.)*(.35+.8*a.r)*(1.-wet*.7);
 col*=1.-.55*fl.z;
 // на гребне лак натянут и помутнел, в складке пыль
 float worn=mark.x*smoothstep(.05,.5,mark.y)*(.55+.6*b.r);
 col=mix(col,col*1.45+vec3(.022,.023,.024),worn*.65);
 col=mix(col,vec3(.165,.155,.140)*(.7+.5*b.r),fl.x);
 col=mix(col,vec3(.40,.405,.41),fl.y);
 col=mix(col,vec3(.36,.335,.30),mist*.42);
 float sc=clamp(max(fl.x,mist*.8),0.,1.);
 if(!FRONT_FACING){col=vec3(.055,.058,.062)+.25*base*.3;sc=1.;fl.y=0.;}
 float white=frost(on,a,b);
 ALBEDO=mix(col,vec3(.8),white);
 float gloss=1.-clamp(d*1.15+bug*.5,0.,1.);
 gloss*=1.-white;
 METALLIC=mix(min(met*1.35,.62)*gloss*(1.-sc),.85,fl.y);
 ROUGHNESS=mix(mix(mix(.78,.30,wet),.115+.05*a.r+mark.y*.17+worn*.26,gloss),mix(.62,.38,fl.y),sc);
 SPECULAR=.5;
 CLEARCOAT=.85*gloss*(1.-sc)*(1.-.55*mark.y)*(1.-.6*worn);
 CLEARCOAT_ROUGHNESS=.035+.05*b.r;
 // апельсиновая корка и капли
 float peel=texture(grime,fu*2.9).r*.0005;
 float hammer=(texture(grime,fu*.55+.31).r*.75+texture(grime,fu*1.3).g*.12)*.007*smoothstep(.12,.8,mark.y);
 float drop=wet*smoothstep(.5,.8,texture(grime,fu*2.3+.7).g)*.0011;
 NORMAL=normalize(mix(NORMAL,bump(NORMAL,VERTEX,peel+drop+hammer),near));
}
