shader_type spatial;
render_mode alpha_to_coverage_and_one;
// COLOR: r открытость, g порода (0 ель, .25 сосна и пихта, .5 липа и дуб, 1 берёза), b радиус ветви в метрах, a уровень: 0 ближний, 1 средний
#include "res://leaf_light.gdshaderinc"
uniform sampler2D skin:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D relief:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D skin_b:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D relief_b:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D skin_w:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D relief_w:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
varying float fade;
varying vec3 lp;
varying float bright;
varying flat float thin;
void vertex(){
 vec3 at=MODEL_MATRIX[3].xyz;
 fade=level_fade(COLOR.a,length(at-MAIN_CAM_INV_VIEW_MATRIX[3].xyz));
 lp=VERTEX;
 VERTEX+=sway(VERTEX,at);
 if(fade<=0.)VERTEX=vec3(0.);
 CROWN(MODEL_MATRIX,INSTANCE_CUSTOM.a,(MODEL_MATRIX*vec4(VERTEX,1.)).xyz);
 cao=COLOR.r;chash=.5;
 thin=mix(1.,.10,step(.5,snow)*step(.4,COLOR.g));
 bright=.86+.28*fract(at.x*.37+at.y*.21);
}
void fragment(){
 float a=clamp(fade+(ign(FRAGCOORD.xy)-.5)*.13*step(fade,.999),0.,1.);
 if(a<.06)discard;
 ALPHA=a;
 ALPHA_SCISSOR_THRESHOLD=.0;
 float kind=COLOR.g;vec3 c;vec3 n;float grit;
 if(kind>.75&&COLOR.b>.028){c=texture(skin_w,UV).rgb;n=texture(relief_w,UV).rgb;grit=.4;
  // у комля береста трескается и темнеет
  float foot=1.-smoothstep(.25,1.7,lp.y+.5*sin(lp.x*9.+lp.z*7.));c=mix(c,texture(skin_b,UV).rgb*.75,foot*.85);}
 else if(kind>.4){c=texture(skin_b,UV).rgb;n=texture(relief_b,UV).rgb;grit=dot(c,vec3(.33));
  if(kind>.75)c*=vec3(.62,.50,.46);}
 else{c=texture(skin,UV).rgb*1.15;n=texture(relief,UV).rgb;grit=c.r;
  // сосна рыжеет кверху
  if(kind>.2)c=mix(c,vec3(.200,.085,.035)*(.5+2.*c.r),smoothstep(3.,8.,lp.y)*.8);}
 float moss=(1.-smoothstep(.2,2.4,lp.y))*(1.-step(.75,kind));
 c=mix(c,vec3(.045,.056,.018)+c*.4,moss*.42);
 vec3 w=(INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz;
 float cover=snow*(smoothstep(.25,.75,w.y+grit*.3)*.95+.22*smoothstep(.2,.6,w.x*.6+grit));
 ALBEDO=mix(c*bright*(1.-wet*.42),vec3(.80,.85,.92),clamp(cover,0.,.95));
 NORMAL_MAP=n;
 ROUGHNESS=.92-wet*.35;
 SPECULAR=.2;
 AO=cao;
 AO_LIGHT_AFFECT=0.;
 cleaf=0.;
}
void light(){
 vec3 lw=(INV_VIEW_MATRIX*vec4(LIGHT,0.)).xyz;
 DIFFUSE_LIGHT+=LIGHT_COLOR*(ATTENUATION*through(lw,thin,cr,csc,cq,chash)*clamp(dot(NORMAL,LIGHT),0.,1.)*mix(.6,1.,cao)/PI);
}
