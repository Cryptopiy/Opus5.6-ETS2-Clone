shader_type spatial;
render_mode cull_disabled, diffuse_burley,specular_disabled;
global uniform vec4 km_motion;
uniform sampler2D noise_tex: filter_linear_mipmap,repeat_enable;
varying vec3 local;
varying float wing;
varying float variety;
void vertex(){
    local=VERTEX;
    wing=UV2.x;
    variety=UV2.y;
    float clock=km_motion.x;
    float phase=INSTANCE_CUSTOM.x*6.283185;
    float scale=1.+INSTANCE_CUSTOM.y*.13;
    if(wing>.5){
        bool kite=variety>.5&&variety<1.5;
        bool swift=variety>1.5;
        float rate=kite?12.4:(swift?39.:17.8);
        float glide=kite?.69:(swift?.15:.21);
        float flap=smoothstep(glide-.27,glide+.24,sin(.91*clock+phase*.842)+.3*sin(1.63*clock+phase));
        float a=clock*rate*scale+phase;
        float side=sign(VERTEX.x);
        float distance_x=abs(VERTEX.x)-.048;
        float bend=smoothstep(.22,.53,distance_x);
        float tilt=mix(.047,.128+.526*sin(a),flap)+.045*sin(clock*1.7+phase);
        tilt+=bend*flap*(.23*sin(a-1.304)-.217*cos(a));
        float c=cos(tilt),s=sin(tilt);
        vec2 p=vec2(distance_x,VERTEX.y-.05);
        VERTEX.x=side*(.048+c*p.x-s*p.y);
        VERTEX.y=.05+c*p.y+s*p.x;
        VERTEX.z+=.085*bend*flap*cos(a+.28);
        NORMAL.xy=vec2(c*NORMAL.x-side*s*NORMAL.y,side*s*NORMAL.x+c*NORMAL.y);
    }
    VERTEX.y+=.091*sin(phase+2.32*clock);
    float d=distance(CAMERA_POSITION_WORLD,MODEL_MATRIX[3].xyz);
    VERTEX*=1.-smoothstep(396.,559.,d);
}
void fragment(){
    vec3 tint=pow(COLOR.rgb,vec3(2.16));
    if(!FRONT_FACING){
        NORMAL=-NORMAL;
        if(wing>.5){
            vec3 lower=variety<.5?vec3(.86,.85,.82):vec3(.399,.216,.085);
            tint=mix(tint,lower,smoothstep(.045,.31,tint.g)*.55);
        }
    }
    vec2 uv=vec2(abs(local.x)*.982+local.z*.41,local.z*.314+local.y*.455);
    vec3 fuzz=texture(noise_tex,uv*vec2(2.4,.53)).rgb;
    float fibre=.38*fuzz.r+.40*fuzz.g+.22*fuzz.b;
    float shaft=.86+.28*fuzz.r;
    float marks=wing>.5?shaft:1.;
    if(variety>.5 && variety<1.5){
        float stripe=sin(local.z*176.+abs(local.x)*116.+fuzz.g*8.+fuzz.r*9.);
        float d=length(VERTEX);
        marks*=mix(1.-mix(.18,.48,wing)*smoothstep(.15,.80,stripe+fibre-.57),1.,smoothstep(5.,19.,d));
    }
    ALBEDO=tint*marks*(.66+.6*fibre);
    BACKLIGHT=wing*tint*.146;
    ROUGHNESS=.86;
}
