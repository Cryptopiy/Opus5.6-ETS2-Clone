shader_type spatial;
render_mode cull_disabled;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
    vec2 v=p.xy+vec2(.016*p.z,0.);
    v*=vec2(42.,54.);
    vec2 by=fwidth(v);
    v.x+=.5*mod(floor(v.y),2.);
    vec2 u=abs(fract(v)-.5);
    float hex=max(u.x,.86*u.y+.48*u.x);
    float edge=smoothstep(.30,.39,hex);
    float w=mix(edge,.41,smoothstep(.28,.99,max(by.x,by.y)));
    vec3 grime=texture(noise_tex,p.xy*.86).rgb;
    float frost=smoothstep(.44,.8,grime.g)*smoothstep(.69,.78,grime.b);
    ALBEDO=mix(vec3(.003,.004,.0045),pow(COLOR.rgb,vec3(2.2))*(.79+.41*grime.r),w)+frost*vec3(.145,.116,.087);
    ROUGHNESS=.49+.13*grime.r;
    SPECULAR=.06+.35*w;
    METALLIC=.19+.36*w;
    AO=(.39+.56*w)*COLOR.a;
    AO_LIGHT_AFFECT=.17;
}
