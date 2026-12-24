shader_type spatial;
render_mode world_vertex_coords,cull_disabled,diffuse_burley;
global uniform vec3 eye_pos;
global uniform vec3 sun_dir;
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D bumps:filter_linear_mipmap,repeat_disable;
uniform vec3 tint:source_color=vec3(1.);
uniform float snow=0.;
uniform bool round_leaf=false;
uniform float reach=46.;
uniform float band=9.;
uniform float views=16.;
uniform float warm=0.;
varying flat vec4 inst;
varying float frame;
varying float far;
varying flat float shade;
varying vec3 rt;
varying vec3 dr;
varying vec2 q;
varying flat float width_;
void vertex(){
 vec3 c=MODEL_MATRIX[3].xyz;
 vec3 s=vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),1.);
 bool ortho=PROJECTION_MATRIX[3][3]>.5;
 shade=ortho?1.:0.;
 vec3 d=ortho?INV_VIEW_MATRIX[2].xyz:INV_VIEW_MATRIX[3].xyz-c;
 d=normalize(vec3(d.x,.0001,d.z));
 float turn=atan(-MODEL_MATRIX[0].z,MODEL_MATRIX[0].x);
 frame=fract((atan(d.x,d.z)-turn)/6.2831853+2.)*views;
 rt=normalize(cross(vec3(0.,1.,0.),d));dr=d;
 q=UV;width_=s.x;
 inst=INSTANCE_CUSTOM;
 far=distance(c,eye_pos);
 float lean=.004*sin(TIME*1.3+c.x*.21+c.z*.13)*s.y*UV.y*UV.y;
 VERTEX=c+rt*((UV.x-.5)*s.x+lean)+vec3(0.,UV.y*s.y,0.);
 NORMAL=d;
 if(!ortho&&inst.x>.5&&far<reach-band)VERTEX=c;
}
global uniform vec2 beat; // dither phase and the width of the main picture
float speckle(vec2 p,vec2 view){return fract(52.9829189*fract(dot(p+(abs(view.x-beat.y)<1.5?beat.x*5.588238:0.),vec2(.06711056,.00583715))));}
void fragment(){
 float k=shade>.5?speckle(FRAGCOORD.xy,vec2(-9.)):speckle(FRAGCOORD.xy,VIEWPORT_SIZE);
 if(shade<.5&&inst.x>.5&&k>=smoothstep(reach-band,reach,far))discard;
 // neighbouring pictures melt into each other instead of being mixed pixel by pixel
 float f0=floor(frame+.5),part=fract(frame+.5)-.5;
 float melt=.5*smoothstep(.18,.5,abs(part));
 vec2 uv=vec2((mod(f0,views)+clamp(q.x,.006,.994))/views,1.-q.y);
 vec2 uv2=vec2((mod(f0+sign(part)+views,views)+clamp(q.x,.006,.994))/views,1.-q.y);
 vec4 t=texture(atlas,uv),t2=texture(atlas,uv2);
 t=vec4(mix(t.rgb,t2.rgb,melt),mix(t.a,t2.a,melt));
 float rim=min(q.x,1.-q.x)+.035*sin(q.y*61.)+.02*sin(q.y*173.);
 ALPHA=t.a*mix(1.,1.55,smoothstep(60.,420.,far))*(round_leaf?smoothstep(.0,.07,rim):1.); // no straight cut at the picture border
 ALPHA_SCISSOR_THRESHOLD=.4;
 vec3 n=mix(texture(bumps,uv).rgb,texture(bumps,uv2).rgb,melt)*2.-1.;
 vec3 w=normalize(rt*n.x+vec3(0.,1.,0.)*(n.y+.42)+dr*(abs(n.z)*.8+.12)+rt*(q.x-.5)*.9);
 vec3 c=t.rgb*tint*mix(.72,1.3,inst.y);
 c=mix(c,c*vec3(1.16,1.05,.80),warm*inst.z);
 c=mix(c,vec3(.86,.9,.95),snow*.9*smoothstep(.40,.92,w.y+(sin(q.y*41.+q.x*13.+inst.y*20.)+sin(q.y*97.-q.x*31.))*.10));
 // the card stands in its own shadow plane: look the shadow up in front of the crown
 float side_=q.x*2.-1.;
 float bulge=sqrt(max(0.,1.-side_*side_))*.5+(n.x+n.y)*.22+sin(q.y*23.+q.x*9.+inst.y*20.)*.10;
 LIGHT_VERTEX=VERTEX+(VIEW_MATRIX*vec4((sun_dir*.45+dr*bulge)*width_,0.)).xyz;
 ALBEDO=c;
 NORMAL=normalize((VIEW_MATRIX*vec4(w,0.)).xyz);
 ROUGHNESS=.85;SPECULAR=.2;BACKLIGHT=c*.8;
 AO=mix(.55,1.,smoothstep(0.,.5,q.y));
}
