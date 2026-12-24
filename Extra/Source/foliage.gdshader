shader_type spatial;
render_mode cull_disabled,alpha_to_coverage_and_one;
// Карты веточек. COLOR: r открытость, g ветер, b оттенок, a случайное число карты. CUSTOM0 центр карты и уровень.
#include "res://leaf_light.gdshaderinc"
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D winter:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D normals:filter_linear_mipmap_anisotropic;
uniform float keep_mip[6];
varying vec3 tone;
varying float fade;
varying flat float bare;
void vertex(){
 vec3 at=MODEL_MATRIX[3].xyz;
 float dist=length(at-MAIN_CAM_INV_VIEW_MATRIX[3].xyz);
 // CUSTOM0.w уровень: 0 ближний меш, 1 средний из крупных веток
 float lvl=CUSTOM0.w;
 fade=level_fade(lvl,dist);
 float h=COLOR.a;
 chash=h;
 // лиственные занимают верхние пять строк атласа, зимой карта сменяется голым побегом
 bare=UV.y<.625?step(h*.8+.08,snow):0.;
 // к концу среднего плана остаётся две трети карт, оставшиеся крупнее: мелочь не рябит, площадь листвы та же
 float keep=mix(1.,.66,lvl*smoothstep(near_swap+8.,swap-4.,dist));
 float on=clamp((keep*1.08-h)*12.5,0.,1.)*mix(1.,inversesqrt(keep),.9);
 vec3 cen=CUSTOM0.xyz;
 vec3 v=cen+(VERTEX-cen)*on;
 float tip=(1.-fract(UV.y*8.))*(1.-lvl);
 float t=clock;
 v+=NORMAL*(COLOR.g*wind*tip*.022*sin(t*5.1+cen.x*7.+cen.z*5.+h*30.))*(1.-bare*.7);
 v+=sway(cen,at);
 if(fade<=0.)v=vec3(0.);
 VERTEX=v;
 vec3 wp=(MODEL_MATRIX*vec4(v,1.)).xyz;
 CROWN(MODEL_MATRIX,INSTANCE_CUSTOM.a,wp);
 cao=COLOR.r;
 tone=INSTANCE_CUSTOM.rgb*mix(vec3(.90,1.,1.05),vec3(1.12,1.03,.84),COLOR.b);
}
void fragment(){
 vec2 dx=dFdx(UV),dy=dFdy(UV);
 vec3 px=dFdx(VERTEX),py=dFdy(VERTEX);
 // сначала только альфа: пустые места карты отбрасываем до всех расчётов
 vec4 t;
 if(bare>.5)t=textureGrad(winter,vec2(UV.x,UV.y*1.6),dx*vec2(1.,1.6),dy*vec2(1.,1.6));
 else t=textureGrad(atlas,UV,dx,dy);
 if(t.a<.05)discard;
 float lod=clamp(.5*log2(max(dot(dx,dx),dot(dy,dy))*16777216.),0.,4.9);
 vec3 g=normalize(cross(px,py));
 vec3 view=normalize(-VERTEX);
 float ed=smoothstep(.07,.30,abs(dot(g,view)));
 float a;float needle=step(.626,UV.y);
 if(bare>.5)a=clamp(t.a*1.45*ed,0.,1.);
 else{
  int li=int(lod);
  a=t.a*mix(keep_mip[li],keep_mip[li+1],fract(lod))*ed;
  // вблизи чёткий край листа, вдали честная доля покрытия, чтобы лапы и веточки не слипались в пластины
  a=mix(clamp((a-.5)/max(fwidth(a),.0001)+.5,0.,1.),clamp(a*mix(1.12,1.,needle),0.,1.),smoothstep(mix(.6,.0,needle),mix(2.6,1.2,needle),lod));
 }
 // растворение долями покрытия MSAA, дизеринг лишь сглаживает ступени
 if(fade<.999)a*=clamp(fade+(ign(FRAGCOORD.xy)-.5)*.13,0.,1.);
 if(a<.06)discard;
 ALPHA=a;
 ALPHA_SCISSOR_THRESHOLD=.0;
 vec3 nm=textureGrad(normals,UV,dx,dy).xyz;
 // касательная рамка карты по производным
 if(dot(g,view)<0.)g=-g;
 vec3 r1=cross(py,g),r2=cross(g,px);
 vec3 T=r1*dx.x+r2*dy.x,B=-(r1*dx.y+r2*dy.y);
 float m=inversesqrt(max(max(dot(T,T),dot(B,B)),1e-20));
 vec2 k=nm.xy*2.-1.;
 vec3 base=NORMAL;
 if(!FRONT_FACING)base=-base;
 float fine=mix(1.,.45,clamp(lod*.25,0.,1.));
 vec3 n=normalize(base+(T*k.x+B*k.y)*m*1.15*fine*(1.-bare));
 float lum=dot(t.rgb,vec3(.3,.6,.1));
 vec3 c=mix(t.rgb*tone*vec3(.93,1.,.95),t.rgb,bare);
 float up=(INV_VIEW_MATRIX*vec4(n,0.)).y;
 float cover=snow*smoothstep(-.05,.55,up+lum*1.1-.10+(chash-.5)*.35)*mix(1.,.62,bare);
 c*=1.-wet*.24;
 c=mix(c,vec3(.80,.85,.92),cover*.94);
 ALBEDO=c;
 cleaf=nm.z*(1.-cover)*(1.-bare);
 NORMAL=n;
 ROUGHNESS=mix(.70,.58,wet);
 SPECULAR=mix(.05,.13,wet);
 AO=cao;
 AO_LIGHT_AFFECT=0.;
}
void light(){
 vec3 lw=(INV_VIEW_MATRIX*vec4(LIGHT,0.)).xyz;
 float s=through(lw,bare>.5?.10:1.,cr,csc,cq,chash);
 float nl=dot(NORMAL,LIGHT);
 float d=clamp((nl+.28)/1.28,0.,1.);
 float b=clamp(.32-nl*.68,0.,1.);
 float fw=pow(clamp(dot(-VIEW,LIGHT),0.,1.),5.);
 vec3 e=LIGHT_COLOR*(ATTENUATION*s/PI)*mix(.62,1.,cao);
 DIFFUSE_LIGHT+=e*(vec3(d*.92)+vec3(.98,1.06,.46)*(b*(.44+1.5*fw)*cleaf));
 vec3 h=normalize(VIEW+LIGHT);
 SPECULAR_LIGHT+=e*pow(clamp(dot(NORMAL,h),0.,1.),mix(14.,40.,wet))*mix(.018,.06,wet)*cleaf*d;
}
