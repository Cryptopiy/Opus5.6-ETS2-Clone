shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;
uniform sampler2D rain:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_weather;
varying vec3 location;
void vertex(){
    location=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 n=normalize((INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz);
    vec3 v=normalize((INV_VIEW_MATRIX*vec4(VIEW,0.)).xyz);
    vec2 pane=vec2(dot(location.xz,vec2(.5,.91)),location.y);
    vec3 grit=texture(rain,pane*vec2(5.,.97)).rgb;
    vec3 rain_line=texture(rain,pane*vec2(18.,.65)).rgb;
    float drip=smoothstep(.78,.92,.35*rain_line.g+.53*rain_line.b+.24*grit.b);
    float face=clamp(dot(n,v),.001,1.);
    float edge=.058+.94*pow(1.-face,3.8);
    vec3 refl=reflect(-v,n);
    float top=smoothstep(-.016,.26,refl.y+.057*(grit.b-.47));
    vec3 env=mix(vec3(.051,.062,.04),vec3(.27,.347,.46),top);
    ALBEDO=env;
    EMISSION=env*(1.-km_weather.z)*.18;
    METALLIC=.46;
    SPECULAR=.263;
    ROUGHNESS=.124+.046*grit.g;
    ALPHA=clamp(edge+.106+.09*grit.g+drip*(.187+.42*km_weather.x),.04,.746);
}
