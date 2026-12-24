shader_type spatial;
render_mode cull_disabled,diffuse_burley;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
varying vec3 world_n;
void vertex(){
    world_n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    float t=km_motion.x;
    if(UV2.x>1.5){
        float phase=fract(t*3.1+UV2.y);
        VERTEX.y+=.127*phase*(1.-phase)-.061*phase;
    }else if(UV2.x>.5){
        float x=t*41.-UV2.y*25.;
        VERTEX.xz+=.0013*UV2.y*vec2(sin(x),sin(x*1.239));
    }
}
void fragment(){
    float t=km_motion.x;
    vec3 n=normalize(world_n);
    vec3 color=vec3(.039,.071,.061);
    float foam=0.;
    if(UV2.x<.5){
        vec2 p=UV;
        float r=length(p);
        vec3 noise=texture(noise_tex,p*vec2(.73,.38)+t*.16).rgb;
        float wave=sin(85.*r+2.6*noise.g-t*12.)*.56+sin(103.*r+1.6*noise.r-t*12.7)*.23;
        float near=.78-.56*smoothstep(.03,.62,r);
        foam=(1.-smoothstep(.032,.086,r+.079*(noise.g-.53)))*smoothstep(.15,.83,noise.r+noise.b-.24);
        n.xz=(p/(r+.01)*wave*near+(noise.rg-.5)*.732)*.44;
        color=mix(color,vec3(.43,.48,.42),foam);
    }else{
        vec3 jet=texture(noise_tex,UV*vec2(.079,.637)-vec2(.0,t*2.351)).rgb;
        n+=.49*(jet-.5);
        color=vec3(.183,.217,.211)*(.43+1.19*jet.r);
        foam=.261+.43*jet.g;
    }
    NORMAL=normalize(mat3(VIEW_MATRIX)*n);
    ALBEDO=color;
    EMISSION=vec3(.296,.35,.351)*foam*(1.-km_weather.z);
    ROUGHNESS=.036+.154*foam;
    METALLIC=.26;
    SPECULAR=.981;
    CLEARCOAT=.66;
    CLEARCOAT_ROUGHNESS=.172;
}
