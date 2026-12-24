shader_type spatial;
render_mode cull_disabled;
#include "res://tr_base.gdshaderinc"
// Пластик и крашеная рама. COLOR.a: 1 зернистый мат, .75 глянец, меньше .5 сотовая сетка (UV в метрах)
void vertex(){BEND}
float hexa(vec2 p,out float cell){
 vec2 s=vec2(1.,1.7320508);
 vec2 a=mod(p,s)-s*.5,b=mod(p-s*.5,s)-s*.5;
 vec2 g=dot(a,a)<dot(b,b)?a:b;
 vec2 q=abs(g);
 cell=max(q.x,dot(q,s*.5));
 return cell;
}
void fragment(){
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 vec3 a=gr(pp,on,.37),b=gr(pp,on,2.1);
 vec3 st=streak(pp,on);
 float mesh=step(COLOR.a,.5);
 float gloss=(1.-smoothstep(.76,.97,COLOR.a))*(1.-mesh);
 float d=road(pp,on,a);
 float dust=clamp((d*.50+smoothstep(.4,.75,b.g*(.5+a.r))*d*1.1+smoothstep(.6,.95,st.b)*.08+smoothstep(.6,.95,on.y)*.18*a.r+.02)*grime_gain,0.,.9);
 float dist=length(VERTEX);
 float near=1.-smoothstep(1.5,6.,dist);
 vec3 n=NORMAL;
 if(mesh>.5){
  float cell;hexa(UV/.021,cell);
  float w=fwidth(cell)+.02;
  float rib=smoothstep(.36-w,.36+w,cell);
  float soft=smoothstep(.10,.5,fwidth(UV.x/.021));
  rib=mix(rib,.36,soft);
  c=mix(vec3(.0025),vec3(.05,.052,.055),rib);
  dust*=rib*.8;
  n=normalize(mix(n,bump(n,VERTEX,smoothstep(.30,.48,cell)*.003),(1.-soft)*.9));
 }
 vec2 fu=abs(on.x)>.6?pp.zy:(abs(on.y)>.7?pp.xz:pp.xy);
 float grain=texture(grime,fu*9.).r*.0009;
 n=normalize(mix(n,bump(n,VERTEX,grain),near*(1.-gloss)*(1.-mesh)));
 vec3 mud=vec3(.128,.110,.088)*(.65+.7*a.r);
 mud*=mix(1.,.42,wet);
 c=mix(c,mud,dust);
 // пластик белеет на изломе, у контакта покрыт пылью
 vec3 fl=chips(mark,a,b,pp,on);
 float sc=max(fl.x*.55,clamp(mark.z*.8+mark.y*.15,0.,1.)*(.4+.6*a.r)*.45*(1.-wet*.6));
 c=mix(c,vec3(.27,.26,.245),sc);
 float white=frost(on,a,b)*(1.-mesh);
 c=mix(c,vec3(.78),white);
 dust=max(dust,white);
 ALBEDO=c;
 METALLIC=0.;
 SPECULAR=mix(.42,.55,gloss);
 float r=mix(.60+.12*a.r,.13+.05*a.r,gloss);
 ROUGHNESS=mix(mix(r,.86,dust),.75,clamp(sc*1.6,0.,1.))*mix(1.,.45,wet*(1.-mesh));
 CLEARCOAT=gloss*.6*(1.-dust);
 CLEARCOAT_ROUGHNESS=.05;
 NORMAL=n;
 AO=mix(1.,.55,mesh);
}
