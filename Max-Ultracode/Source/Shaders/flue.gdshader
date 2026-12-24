shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, shadows_disabled;
global uniform vec4 km_motion;
uniform float height=1.;
uniform float duration=1.;
uniform float weight=1.;
uniform float cutoff=408.;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
varying vec2 drift;
varying float mask;
void vertex(){
    vec3 root=MODEL_MATRIX[3].xyz;
    float seed=fract(root.z*.5293+root.x*.1843);
    float t=km_motion.x/duration;
    float age=fract(t*.126+UV2.x+seed);
    float x=age*age*(2.5+7.8*km_motion.y)+sin(t*1.72+age*7.+seed*21.)*.33*age;
    float w=(.27+age*1.91+sqrt(age)*.39)*(1.+.44*UV2.y);
    vec3 center=root+height*vec3(x,age*5.61+age*age*2.7,.32*x+sin(t*.72+age*7.)*age*.731);
    vec3 right=INV_VIEW_MATRIX[0].xyz,up=INV_VIEW_MATRIX[1].xyz;
    vec2 q=vec2(VERTEX.x,VERTEX.y);
    float rot=.64*sin(age*2.1+t*.31+UV2.x*6.28);
    q=mat2(vec2(cos(rot),sin(rot)),vec2(-sin(rot),cos(rot)))*q;
    vec3 p=center+(right*q.x+up*q.y*1.21)*w*height;
    POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(p,1.);
    mask=smoothstep(.0,.053,age)*(1.-smoothstep(.097,.941,age))*(1.-smoothstep(.61*cutoff,cutoff,distance(root,CAMERA_POSITION_WORLD)));
    drift=vec2(seed+UV2.x*2.782+t*.011,-age*.182+t*.006);
}
void fragment(){
    vec2 q=UV-.5;
    float n=texture(noise_tex,q*.17+drift).g;
    float m=texture(noise_tex,q*.073+drift*.75).b;
    float a=clamp(1.02-4.*dot(q,q),0.,1.);
    ALPHA=weight*mask*pow(a,1.8)*(.08+.27*smoothstep(.33,.79,.69*n+.31*m));
    ALBEDO=vec3(.43,.412,.397)*(1.-.84*km_weather.z)*(.71+.34*n);
}
