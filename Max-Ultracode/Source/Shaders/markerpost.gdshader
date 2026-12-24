shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D spray:filter_linear_mipmap,repeat_enable;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
varying vec3 world;
void vertex(){world=VERTEX;}
void fragment(){
    vec2 p=vec2(world.x+world.z*.769,-UV2.x);
    vec3 n=texture(noise_tex,p*vec2(4.136,1.9)).rgb;
    float coat=texture(spray,vec2(p.x*1.561+.05*n.r,.974+p.y*.604)).r;
    float salt=smoothstep(.028,.73,pow(max(.0,coat),.504)*.84+n.g*.299);
    float line=smoothstep(.54,.813,.663*n.g+.564*n.b);
    float deposit=1.-smoothstep(.017,.499,UV2.x+.092*(n.r-.51));
    float grime=clamp((.197*line+.685*salt+.074*n.g)*(.71+.53*UV2.y)+deposit*.487,0.,.966);
    vec3 pigment=pow(COLOR.rgb,vec3(2.2));
    vec3 soil=vec3(.119,.092,.064)*(.74+.62*n.r);
    ALBEDO=mix(pigment,soil,grime)*(1.-deposit*.31);
    ROUGHNESS=.594+.246*grime-.151*km_weather.x;
    SPECULAR=.337;
}
