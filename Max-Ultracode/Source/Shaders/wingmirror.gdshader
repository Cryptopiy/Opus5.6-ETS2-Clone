shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D reflected : filter_linear,repeat_disable;
uniform sampler2D dust : filter_linear_mipmap,repeat_enable;
uniform sampler2D droplets : filter_linear_mipmap,repeat_enable;
uniform mat3 rot;
uniform vec2 extent;
uniform float gain=0.;
void fragment(){
    vec3 n=texture(dust,UV*.603).rgb;
    vec3 water=texture(droplets,UV*vec2(.385,.695)).rgb;
    float rain=clamp(km_weather.w+.187*km_weather.x,0.,1.);
    vec2 shift=(water.rg-.5)*rain;
    float grit=smoothstep(.706,.937,n.b+.11*n.g);
    vec3 direction=transpose(rot)*mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
    vec2 uv=.5+extent*direction.xy/max(.01,-direction.z);
    vec2 weight=smoothstep(vec2(.0),vec2(.107),.5-abs(uv-.5));
    float brightness=step(.02,-direction.z)*weight.x*weight.y*max(.0,gain*UV2.x);
    vec3 feed=texture(reflected,clamp(uv+.036*shift,.0,1.)).rgb;
    float dirt=.247*grit+.327*water.b*rain;
    ALBEDO=mix(vec3(.403,.455,.543)*(1.-brightness),vec3(.267,.197,.13),dirt);
    SPECULAR=.687-.227*brightness;
    ROUGHNESS=.066+.099*grit+.08*water.b*rain;
    METALLIC=.95;
    EMISSION=feed*vec3(.867,.925,1.)*brightness*(1.-dirt);
}
