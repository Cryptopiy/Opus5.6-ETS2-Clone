shader_type spatial;
render_mode unshaded,shadows_disabled;
uniform sampler2D view:source_color,filter_linear_mipmap_anisotropic;
uniform vec2 size=vec2(.262,.6);
void fragment(){
 vec2 q=abs(UV-.5)*size;
 float r=.022;vec2 d=q-(size*.5-r);
 float a=length(max(d,vec2(0.)))+min(max(d.x,d.y),0.)-r;
 if(a>0.)discard;
 vec3 t=texture(view,vec2(1.-UV.x,UV.y)).rgb;
 float edge=smoothstep(-.006,-.001,a);
 ALBEDO=t*vec3(.90,.94,.97)*(1.-edge*.55)+vec3(.02)*edge;
}
