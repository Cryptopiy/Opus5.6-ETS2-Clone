shader_type spatial;
render_mode unshaded,skip_vertex_transform,blend_mix,depth_draw_never,cull_disabled,shadows_disabled;
#include "res://Shaders/waterlight.gdshaderinc"
global uniform vec4 km_weather;
global uniform vec4 km_motion;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform vec3 lamp;
uniform vec3 forward;
varying vec4 light;
varying vec2 drift;
varying vec2 mist;
void vertex(){
    float t=km_motion.x;
    float track=INSTANCE_CUSTOM.x;
    float speed=INSTANCE_CUSTOM.y;
    float pressure=INSTANCE_CUSTOM.z;
    float gear=INSTANCE_CUSTOM.w;
    float power=smoothstep(1.7,22.,speed);
    bool beads=UV2.y>.5;
    float key=fract(gear);
    float tail=step(1.,gear)*power;
    vec3 n=VERTEX;
    float rate=beads?4.41+COLOR.x*5.711:(1.41+COLOR.x*1.143)*(1.-.54*tail);
    float a=fract(n.x+t*rate+key);
    float elapsed=a/rate;
    float q=elapsed*speed;
    float x=track + (n.z-.44)*.279;
    float z=(.04+.84*power)+q*(.42+.41*n.y);
    float y=(.11+.46*power+tail*.52)*a*(.36+.89*COLOR.y);
    float diameter=(.152+.34*COLOR.z+(.91+.72*tail)*a+.17*power);
    if(beads){
        z=.096+q*(.281+.831*n.y);
        y=elapsed*(.21+.53*COLOR.z+(.173+.127*tail)*speed*n.y)-4.993*elapsed*elapsed;
        x+=q*(.071+.296*COLOR.y)*(.24+.87*COLOR.x);
        diameter=.00151+.00251*COLOR.a;
    }else{
        x+=(.092+(.116-.048*tail)*q)*(.64+.941*COLOR.g);
        // The rotating shear layers roll up behind each mudguard.
        float twist=.52*z-5.01*t+n.z*.783+key*TAU;
        y+=a*(.124+.31*tail)*(.316+.684*sin(twist));
        x+=a*(.128+.341*tail)*cos(twist);
        y+=.154*power*smoothstep(.04,.64,a)*COLOR.x;
        x+=a*sin(.83*t+n.y*TAU)*.314;
        z-=.68*power*(1.-a);
    }
    x*=UV2.x;
    vec3 offset=vec3(x,y+.017,z);
    vec3 world=(MODEL_MATRIX*vec4(offset,1.)).xyz;
    vec3 eye=(MODELVIEW_MATRIX*vec4(offset,1.)).xyz;
    float range=length(eye);
    vec3 distance_source=world-lamp;
    float f=dot(distance_source,forward);
    float lit=smoothstep(.35,2.1,f)*(1.-smoothstep(23.,76.,f))*
        (1.-smoothstep(.2,1.82+max(0.,f)*.34,length(distance_source-f*forward)));
    float night=km_weather.z;
    float wet=km_weather.x;
    float fade=smoothstep(.0,.08,a)*(1.-smoothstep(.29,1.,a));
    float size=beads?max(.00059*range,diameter):diameter;
    float opacity=power*pressure*fade*(beads?.58:.064+.022*tail);
    opacity*=.387+.613*max(km_weather.w,km_weather.y);
    if(beads)opacity*=smoothstep(-.01,.028,y)*(1.-smoothstep(23.,70.,range))*min(1.,diameter/size);
    vec3 c=vec3(.388,.431,.461)*(1.-night*.913)*(1.+.42*km_weather.y);
    c*=.88+COLOR.b*.34;
    vec3 glow=vec3(.0);
    if(range<69.&&opacity>.002){
        glow=catch_light(world,normalize(CAMERA_POSITION_WORLD-world));
        glow*=1.-smoothstep(41.,69.,range);
    }
    c+=glow*(beads?.716:.149);
    c+=vec3(.441,.395,.317)*lit;
    c+=vec3(.082,.002,.001)*step(.9999,gear)*night*(1.-a);
    c+=vec3(.31,.38,.42)*km_motion.w;
    light=vec4(c,opacity*smoothstep(.36,1.28,range));
    drift=vec2(n.x+key*.052,n.z)-vec2(.017,.041)*elapsed;
    vec2 polar=UV*2.-1.;
    if(beads){
        vec2 trail=(mat3(MODELVIEW_MATRIX)*vec3(UV2.x*.19,.39*(1.-a),.84)).xy;
        float len=length(trail);
        vec2 u=len>.001?trail/len:vec2(0.,1.);
        eye.xy+=u*polar.y*(.00086*speed*len+size)+vec2(-u.y,u.x)*polar.x*size;
    }else{
        eye.xy+=size*polar*vec2(.90,.71);
    }
    mist=vec2(y,max(.024,size));
    VERTEX=eye;
}
void fragment(){
    vec2 uv=UV*2.-1.;
    float d=dot(uv,uv);
    float intensity=clamp(1.-d,0.,1.);
    float a=intensity*intensity;
    if(UV2.y<.5){
        vec2 n=texture(noise_tex,drift+uv*.086).rg;
        float micro=texture(noise_tex,drift*2.+uv*.517).r;
        a*=(.119+.828*smoothstep(.341,.741,.761*n.g+.239*n.r))*(.561+1.047*micro);
        a*=smoothstep(-.036,.068,mist.x+uv.y*mist.y*.71);
    }
    ALBEDO=light.rgb;
    ALPHA=a*light.a;
}
