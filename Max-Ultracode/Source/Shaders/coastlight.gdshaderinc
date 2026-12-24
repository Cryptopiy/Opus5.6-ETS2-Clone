global uniform vec4 km_weather;
global uniform vec4 km_sun;
global uniform vec4 km_motion;
uniform sampler2D kysun: repeat_disable,filter_linear_mipmap;
uniform vec4 coastal_bounds=vec4(2380.,900.,8960.,3840.);
vec2 cliffUV(vec3 p){
    vec2 d=p.xz+vec2(1170.,5980.);
    vec2 a=normalize(vec2(-.851,.525));
    vec2 uv=vec2(dot(d,a),dot(d,vec2(-a.y,a.x)));
    return (uv+coastal_bounds.xy+.625)/coastal_bounds.zw;
}
float lightMask(vec2 p){
    vec3 sr=texture(kysun,p).rgb;
    float high=smoothstep(.22,.74,km_sun.y);
    float east=mix(sr.r,sr.g,smoothstep(.41,.70,km_sun.y));
    return mix(.76,mix(sr.b,east,smoothstep(-.18,.18,km_sun.x)),.62+.38*high);
}
