shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D paint_tex : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D loss_tex : filter_linear_mipmap,repeat_enable;
global uniform vec4 km_weather;
varying vec3 world;
varying vec3 direction;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    direction=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 axis=abs(normalize(direction));
    vec2 p=world.xz+vec2(.22,-.417)*world.y;
    vec2 uv=vec2(dot(world.xz,vec2(.754,.923))+p.x*.37,-world.y+p.y*axis.y);
    vec3 smudge=texture(loss_tex,p*.51).rgb;
    vec3 scar=texture(loss_tex,uv*vec2(1.47,.56)).rgb;
    float a=length(fwidth(uv));
    vec2 tiled=abs(fract(.676*uv)*2.-1.);
    vec3 paint=textureLod(paint_tex,vec2(0.,.5)+.5*clamp(tiled,vec2(.006),vec2(.994)),clamp(log2(682.*a),0.,7.7)).rgb;
    float chips=smoothstep(.51,.68,paint.r-paint.b);
    float grime=1.-smoothstep(.271,.709,scar.r+.17*smudge.r);
    vec3 tone=pow(COLOR.rgb,vec3(2.2));
    vec3 base=mix(tone,paint*(.577+.367*smudge.g),.79);
    ALBEDO=mix(base,vec3(.097,.066,.044),grime*.36)*(.693+.42*scar.g+.076*smudge.r);
    METALLIC=mix(.43,.11,chips);
    ROUGHNESS=.42+.17*grime+.12*chips+.14*scar.g-.177*km_weather.x;
    SPECULAR=.43;
}
