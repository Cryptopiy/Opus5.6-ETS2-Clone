shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
void fragment(){
    vec2 grid=vec2(UV.x+UV.y,UV.y-UV.x)*11.5;
    vec2 span=fwidth(grid);
    vec3 grain=texture(noise_tex,UV*.76).rgb;
    vec2 lane=abs(fract(grid+.061*grain.rg+.019*grain.gb)-.5);
    float knots=1.-smoothstep(.078,.158,length(lane));
    float low=min(lane.x,lane.y);
    float thread=1.-smoothstep(.028,.102,low);
    float fade=smoothstep(.22,.62,max(span.x,span.y));
    float fuse=.5+.5*cos(UV.x*927.6+UV.y*847.2);
    // Fine web of knotted net fades to a woven material before the
    // distance at which individual strands alias into checker patterns.
    vec3 base=pow(max(COLOR.rgb,vec3(.0)),vec3(2.15));
    vec3 picked=base*(.71+.28*thread+.19*knots+.34*grain.r+.32*fuse);
    picked=mix(picked,base*(.89+grain.g*.51),fade);
    ALBEDO=picked*(1.-km_weather.x*.31);
    ROUGHNESS=.746-km_weather.x*.237;
    EMISSION=ALBEDO*(1.-km_weather.z)*.156;
    ALPHA=mix(max(thread,knots),.68,fade);
    ALPHA_SCISSOR_THRESHOLD=.48;
    if(!FRONT_FACING)NORMAL=-NORMAL;
}
