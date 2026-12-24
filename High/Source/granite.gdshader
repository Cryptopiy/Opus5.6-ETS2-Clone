shader_type spatial;
render_mode cull_disabled;
uniform sampler2D stone:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D lichen:source_color,repeat_enable,filter_linear_mipmap;
varying vec3 world;
varying vec3 n;
void vertex(){
 world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 n=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
 vec3 dir=normalize(n);
 vec3 w=pow(abs(dir),vec3(3.));
 w/=max(.001,w.x+w.y+w.z);
 vec3 p=vec3(world.x,world.y+.23*world.x-.31*world.z,world.z)*.245;
 vec3 t=texture(stone,p.zy).rgb*w.x+texture(stone,p.xz).rgb*w.y+texture(stone,p.xy).rgb*w.z;
 float grain=texture(stone,p.zy*3.3+p.xx).g;
 float m=dot(t,vec3(.39,.5,.11));
 vec3 grass=texture(lichen,p.xz*.78+p.yy*.23).rgb;
 float moss=smoothstep(.33,.965,dir.y+(grain-.16)*1.6);
 vec3 slate=vec3(.84,.93,1.)*pow(max(.006,m),1.2)*(.61+2.9*grain);
 vec3 bed=mix(slate,grass*vec3(.52,.67,.24),moss);
 ALBEDO=bed*(.7+smoothstep(.06,.31,m)*.68);
 float h=(m+grain*.154)*.083;
 vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
 vec3 a=cross(dy,NORMAL),b=cross(NORMAL,dx);
 float det=dot(dx,a);
 vec3 grad=a*dFdx(h)+b*dFdy(h);
 NORMAL=normalize(max(abs(det),.0000002)*NORMAL-sign(det)*grad);
 ROUGHNESS=.935;
 SPECULAR=.13;
}
