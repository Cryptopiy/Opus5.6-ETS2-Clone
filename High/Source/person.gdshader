shader_type spatial;
render_mode diffuse_burley,cull_disabled;
instance uniform float stride=1.;
instance uniform float shift=0.;
instance uniform vec3 wear:source_color=vec3(.2);
uniform bool cloth=true;
uniform vec3 base:source_color=vec3(1.);
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
varying vec3 p0;
vec3 turn(vec3 p,float y,float a){float c=cos(a),s=sin(a);p.y-=y;p=vec3(p.x,p.y*c-p.z*s,p.y*s+p.z*c);p.y+=y;return p;}
void vertex(){
 p0=VERTEX;
 float on=min(1.,stride*2.);
 float t=TIME*5.4*stride+shift,side=COLOR.g>.5?1.:-1.;
 float ph=t+(side>0.?0.:3.14159);
 if(COLOR.r>.75){
  float w=smoothstep(.98,.80,VERTEX.y);
  float k=max(0.,sin(ph+.9))*.85*step(.05,stride);
  if(VERTEX.y<.52)VERTEX=turn(VERTEX,.50,k*smoothstep(.55,.42,p0.y));
  VERTEX=turn(VERTEX,.90,-sin(ph)*.46*w*min(1.,stride*2.));
 }else if(COLOR.r<.4){
  float w=smoothstep(1.44,1.22,VERTEX.y);
  if(VERTEX.y<1.12)VERTEX=turn(VERTEX,1.12,-.35*smoothstep(1.16,1.0,p0.y)*on);
  VERTEX=turn(VERTEX,1.40,sin(ph)*.38*w*min(1.,stride*2.));
 }
 VERTEX.y+=abs(sin(t))*.022*min(1.,stride*2.)-.012;
}
uniform sampler2D albedo:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bumps:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform bool bumpy=false;
uniform bool cutout=false;
void fragment(){
 vec4 t=texture(albedo,UV);
 vec3 c=t.rgb;
 if(cloth)c*=mix(vec3(1.),wear*1.6,.85);
 ALBEDO=c*base;
 if(cutout){ALPHA=t.a;ALPHA_SCISSOR_THRESHOLD=.38;}
 if(bumpy){NORMAL_MAP=texture(bumps,UV).xyz;}
 if(!FRONT_FACING)NORMAL=-NORMAL;
 ROUGHNESS=cloth?.88:(cutout?.62:.52);SPECULAR=.35;
}
