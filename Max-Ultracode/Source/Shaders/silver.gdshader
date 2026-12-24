shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D fibres:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D normals:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_weather;
varying float height;
void vertex(){height=VERTEX.y;}
void fragment(){
    vec3 n=texture(fibres,UV).rgb;
    vec3 fine=texture(normals,UV).rgb;
    vec2 uv=vec2(UV.x*.281,UV.y*.75);
    vec3 c=texture(noise_tex,uv).rgb;
    float splits=texture(noise_tex,uv*vec2(.21,3.8)+c.rg*.009).b;
    float lenticel=smoothstep(.647,.735,splits*.717+c.g*.336);
    float scar=smoothstep(.566,.682,c.r*.67+c.b*.46+.13*(1.-smoothstep(.2,2.4,height)));
    float worn=clamp(scar+lenticel+.33*(1.-smoothstep(1.,3.,height)),.0,1.);
    vec3 cork=mix(vec3(.44,.419,.348),vec3(.87,.86,.784),c.b)*(.68+.56*c.g);
    vec3 bark=mix(cork,vec3(.05,.037,.034)*(.84+n.r),worn);
    ALBEDO=mix(bark,n*.31,smoothstep(5.,11.,height))*(1.-.24*km_weather.x);
    NORMAL_MAP=vec3(fine.rg,1.);
    NORMAL_MAP_DEPTH=.394+.69*worn;
    ROUGHNESS=.795-km_weather.x*.264;
    SPECULAR=.26;
}
