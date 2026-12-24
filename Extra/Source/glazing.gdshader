shader_type spatial;
render_mode cull_back,depth_prepass_alpha;
uniform sampler2D dirt:filter_linear_mipmap;
varying vec3 pos;
void vertex(){pos=VERTEX;}
void fragment(){
 vec2 uv=vec2(pos.x+pos.z,pos.y);
 float speck=texture(dirt,uv*.35).r;
 float grit=texture(dirt,uv*3.1).g;
 float rim=pow(1.-abs(dot(NORMAL,VIEW)),3.);
 ALBEDO=vec3(.014,.028,.034)+.033*smoothstep(.64,.81,grit);
 METALLIC=.1;
 ROUGHNESS=.075+speck*.077;
 SPECULAR=.92;
 ALPHA=.376+.32*rim+.14*smoothstep(.51,.68,grit)+smoothstep(3.022,3.051,pos.y)*.27;
}
