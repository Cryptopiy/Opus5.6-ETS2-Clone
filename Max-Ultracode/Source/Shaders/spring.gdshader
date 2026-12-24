shader_type spatial;
render_mode cull_disabled, diffuse_burley;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
uniform sampler2D silt:filter_linear_mipmap,repeat_enable;
varying vec3 position;
void vertex(){
    float t=km_motion.x;
    position=VERTEX;
    bool falling=VERTEX.y>.623;
    if(falling){
        float reach=smoothstep(.04,.51,1.112-VERTEX.y);
        VERTEX.x+=reach*.011*sin(t*24.-VERTEX.y*32.);
        VERTEX.z+=reach*.015*cos(t*22.+VERTEX.y*22.);
    }
}
void fragment(){
    float t=km_motion.x;
    vec2 p=position.xz;
    float dist=length(p+vec2(.284,.0));
    float flow=exp(-2.87*dist);
    vec3 surface=texture(silt,p*1.12+t*.036).rgb;
    float phase=dist*66.-t*11.41+1.93*surface.r;
    bool falling=position.y>.623;
    float slosh=(.73*sin(phase)+.31*sin(dist*77.+t*9.161))*flow;
    vec2 d=normalize(p+vec2(.284,.0)+.001);
    float foam=1.-smoothstep(.056,.145+surface.g*.054,dist);
    vec3 n=vec3(d.x*slosh+surface.r-.5,.0,d.y*slosh+surface.b-.5);
    vec3 perturb=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*n;
    vec3 body=mix(vec3(.026,.054,.037),vec3(.121,.101,.078),surface.r);
    NORMAL=normalize(NORMAL+.29*perturb);
    if(falling){
        float a=texture(silt,vec2(position.x*21.,position.y*4.+t*2.7)).r;
        body=vec3(1.147,1.324,1.427)*a*a;
        foam=.0;
    }
    EMISSION=falling?vec3(.113,.139,.149)*(.83+surface.g)*(1.-km_weather.z):vec3(0.);
    ALBEDO=mix(body,vec3(.63,.67,.67),foam*surface.g*1.46);
    METALLIC=.52;
    SPECULAR=.74;
    ROUGHNESS=.069+surface.b*.104;
}
