shader_type spatial;
render_mode blend_mix,depth_draw_opaque,cull_back;
#include "res://tr_base.gdshaderinc"
// Наклейки, номера, маркировка и световозврат из атласа tr_decal. COLOR.rgb множитель, COLOR.a>.5 световозврат
uniform sampler2D decal:source_color,filter_linear_mipmap_anisotropic;
void vertex(){
 BEND
 // на смятом листе наклейка чуть ближе к камере, иначе тонет в складках
 vec4 v=MODELVIEW_MATRIX*vec4(VERTEX,1.);
 if(hurt>0.)v.xyz*=1.-.007/max(.3,length(v.xyz));
 POSITION=PROJECTION_MATRIX*v;
}
void fragment(){
 SCAR
 vec4 t=texture(decal,UV);
 vec3 a=gr(pp,on,.6),b=gr(pp,on,2.2);
 vec3 st=streak(pp,on);
 float film=road(pp,on,a);
 float d=clamp((film*.42+smoothstep(.5,.8,b.g*(.5+a.r))*.35+smoothstep(.6,.95,st.b)*.16+.06)*grime_gain,0.,.72);
 vec3 c=t.rgb*pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 ALBEDO=mix(c,vec3(.13,.112,.09)*mix(1.,.5,wet),d);
 // отражающая плёнка чуть светит навстречу
 float back=pow(clamp(dot(NORMAL,VIEW),0.,1.),3.);
 EMISSION=c*step(.5,COLOR.a)*.05*back*(1.-d);
 vec3 fl=chips(mark,a,b,pp,on);
 ALPHA=(1.-fl.x)*t.a*(1.-smoothstep(.80,.95,b.r*.5+b.g*.6)*.5);
 ROUGHNESS=mix(.34,.7,d)*mix(1.,.5,wet);
 SPECULAR=.5;
}
