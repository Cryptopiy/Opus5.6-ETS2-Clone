shader_type spatial;
render_mode world_vertex_coords,cull_disabled,diffuse_burley;
global uniform vec3 eye_pos;
global uniform float zero_z;
uniform float snow=0.;
uniform float reach=78.;
uniform vec3 low:source_color=vec3(.13,.19,.05);
uniform vec3 high:source_color=vec3(.33,.43,.15);
uniform vec3 dry:source_color=vec3(.53,.49,.27);
varying vec3 col;
void vertex(){
 vec3 c=MODEL_MATRIX[3].xyz;
 float f=smoothstep(reach*.55,reach,distance(c,eye_pos));
 float h=UV.y;
 float g=TIME*2.1+c.x*.35+c.z*.22;
 VERTEX.y=mix(VERTEX.y,c.y-.12,f);
 float a=(.07*sin(g)+.035*sin(g*2.3+UV.x*20.))*h*h;
 VERTEX.x+=a;VERTEX.z+=a*.5;
 float d=clamp(INSTANCE_CUSTOM.y*.75+(UV.x-.5)*.7,0.,1.);
 float drift=.5+.5*sin(c.x*.19+1.7*sin((c.z-zero_z)*.083))*sin((c.z-zero_z)*.13+c.x*.07);
 d=clamp(d*mix(.35,1.15,drift),0.,1.);
 col=mix(low,mix(high,dry,d),h*.85+.1)*mix(.72,1.2,INSTANCE_CUSTOM.x)*mix(.78,1.1,drift);
 col=mix(col,vec3(.8,.85,.9),snow*smoothstep(.2,.9,h));
 NORMAL=normalize(mix(NORMAL,vec3(0.,1.,0.),.72));
}
void fragment(){
 if(!FRONT_FACING)NORMAL=-NORMAL;
 ALBEDO=col;ROUGHNESS=.8;SPECULAR=.25;BACKLIGHT=col*.55;
}
