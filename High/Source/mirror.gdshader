shader_type spatial;
render_mode unshaded;
uniform sampler2D view:filter_linear,repeat_disable;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
uniform vec4 part=vec4(0.,0.,1.,1.);
uniform vec2 size=vec2(.247,.458);
uniform float bulge=0.;
uniform float water=0.;
uniform float guard=.014;
// 24 km from the origin a float step is 2 mm, the same as the gap to the housing.
// Depth alone is taken 14 mm nearer to the viewer, the plate itself stays in place.
void vertex(){
 vec4 v=MODELVIEW_MATRIX*vec4(VERTEX,1.);
 vec4 c=PROJECTION_MATRIX*v;
 vec4 n=PROJECTION_MATRIX*vec4(v.xyz*(1.-guard/max(length(v.xyz),.1)),1.);
 POSITION=vec4(c.xy,n.z/n.w*c.w,c.w);
}
void fragment(){
 vec2 q=(UV-.5)*size;vec2 b=abs(q)-size*.5+.026;
 float d=length(max(b,0.))+min(max(b.x,b.y),0.)-.026;
 if(d>0.)discard;
 vec2 c=UV-.5;c*=1.+bulge*dot(c,c);
 vec2 u=part.xy+(vec2(-c.x,c.y)+.5)*part.zw;
 float r=texture(dirt,UV*vec2(3.1,5.3)).r,s=texture(dirt,UV*vec2(9.,4.)).r;
 float drop=water*smoothstep(.62,.70,texture(dirt,UV*vec2(14.,19.)).r*.6+s*.4);
 vec3 v=texture(view,u+drop*vec2(.02,.05)).rgb;
 v=mix(v,vec3(.35,.34,.32)*dot(v,vec3(.33)),.05+.10*smoothstep(.55,.8,r));
 ALBEDO=v*vec3(.90,.95,.96)*mix(1.,.25,smoothstep(-.006,-.0015,d));
}
