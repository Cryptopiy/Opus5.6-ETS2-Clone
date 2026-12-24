shader_type spatial;
render_mode cull_disabled,diffuse_burley;
global uniform vec3 eye_pos;
global uniform vec3 sun_dir;
uniform sampler2D albedo:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform bool leaf=true;
uniform vec3 tint:source_color=vec3(1.);
uniform float snow=0.;
uniform bool round_leaf=false;
uniform float from=0.;
uniform float reach=46.;
uniform float band=9.;
uniform float sway=1.;
varying float far;
varying flat float start;
varying float hue;
varying vec3 wn;
varying float hgt;
void vertex(){
 vec3 c=MODEL_MATRIX[3].xyz;
 far=distance(c,eye_pos);
 hue=INSTANCE_CUSTOM.y;
 hgt=VERTEX.y;
 vec3 w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 float g=TIME*1.6+c.x*.31+c.z*.17;
 float a=sway*(.012*sin(g)+.006*sin(g*2.7+VERTEX.y))*VERTEX.y*.28;
 if(leaf)a+=sway*.018*sin(TIME*4.1+w.x*2.3+w.z*1.9+w.y*3.);
 VERTEX.x+=a;VERTEX.z+=a*.6;
 wn=normalize(MODEL_NORMAL_MATRIX*NORMAL);
 // tiers outside their distance collapse to a point and cost no pixels
 start=VIEWPORT_SIZE.x<VIEWPORT_SIZE.y||INSTANCE_CUSTOM.w>.5?0.:from; // the portrait mirrors have no finest tier
 if(far>reach||(start>0.&&far<start-band))VERTEX=vec3(0.);
}
global uniform vec2 beat; // dither phase and the width of the main picture
float speckle(vec2 p,vec2 view){return fract(52.9829189*fract(dot(p+(abs(view.x-beat.y)<1.5?beat.x*5.588238:0.),vec2(.06711056,.00583715))));}
void fragment(){
 float k=speckle(FRAGCOORD.xy,VIEWPORT_SIZE);
 if(k>smoothstep(1.3,3.6,length(VERTEX)))discard; // a twig right at the lens dissolves
 if(k<smoothstep(reach-band,reach,far)||(start>0.&&k>=smoothstep(start-band,start,far)))discard;
 vec4 t=texture(albedo,UV,leaf?-.6:0.);
 if(leaf){ALPHA=t.a;ALPHA_SCISSOR_THRESHOLD=.33;}
 vec3 n=wn*(FRONT_FACING?1.:-1.);
 if(leaf)n=normalize(n+vec3(0.,.55,0.));
 vec3 c=t.rgb*tint*mix(.72,1.3,hue);
 c=mix(c,vec3(.86,.9,.95),snow*.9*smoothstep(.45,.95,wn.y*.75+.25+(sin(wn.x*9.+hgt*3.1)+sin(hgt*7.3+hue*20.))*.13));
 if(leaf){
  // the crown is shaded by its own flat picture: break the straight border into clumps
  vec3 w=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
  float clump=sin(w.x*1.9+w.y*1.3)*sin(w.z*2.2-w.y*1.7)+.6*sin(w.x*4.1-w.z*3.3+w.y*4.7);
  LIGHT_VERTEX=VERTEX+(VIEW_MATRIX*vec4(sun_dir*(2.1+1.5*clump),0.)).xyz;
 }
 ALBEDO=c;
 NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
 ROUGHNESS=.82;SPECULAR=.22;
 if(leaf)BACKLIGHT=c*(round_leaf?.9:.55);
 AO=leaf?.86:.8;
}
