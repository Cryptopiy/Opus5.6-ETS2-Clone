shader_type spatial;
render_mode unshaded,skip_vertex_transform,blend_add,depth_draw_never,cull_disabled,shadows_disabled,fog_disabled;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
global uniform vec4 km_lamps;
global uniform vec4 km_front;
instance uniform vec4 motion:instance_index(1)=vec4(0.,0.,0.,-1.);
uniform float extinction=.00028;
uniform vec3 strobes=vec3(0.);
uniform float beacon=0.;
varying float strength;
varying flat float optic;
void vertex(){
    vec3 n=normalize(mat3(MODELVIEW_MATRIX)*NORMAL);
    vec3 p=(MODELVIEW_MATRIX*vec4(VERTEX,1.)).xyz;
    float d=max(.01,length(p));
    float cone=dot(-p/d,n);
    float span=UV2.x;
    float light=UV2.y;
    float radiance=light>.51?strobes[clamp(int(light-.98),0,2)]:1.;
    float gain=.73+.58*km_weather.z+.27*km_weather.w;
    float night=clamp(km_weather.z+.87*km_motion.z,0.,1.);
    float gloom=.38+.84*night+.47*km_weather.w;
    float limit=456.;
    float widen=.0054;
    int which=int(-light+.49);
    optic=light;
    if(which==1){
        radiance*=smoothstep(.17,.95,cone)*(km_weather.z+.55*km_weather.w+.77*km_motion.z+.13);
    }else if(which==2||which==4){
        float lit=which==2?max(0.,motion.w):km_lamps.w;
        radiance=smoothstep(.03,.91,cone)*(.025+lit*gloom*.432);
        radiance*=smoothstep(1.61,8.,d)*(.36+.83*smoothstep(-.16,1.,cone));
        if(which==2)radiance*=step(-.01,motion.w);
        if(which==4){
            float wet=km_weather.w;
            float narrow=smoothstep(.901,.996,cone);
            float at=smoothstep(3.,21.,d);
            radiance=(.016+lit*gloom*.261)*smoothstep(.06,.918,cone);
            radiance*=(.265+.735*at)*(.691+.313*narrow+.753*wet);
            span*=.566+.237*at+.161*wet;
        }
        widen=.0139;
        limit=668.;
    }else if(which==3||which==5){
        float brake=which==3?motion.y:km_front.w;
        float lit=which==3?max(0.,motion.w):km_lamps.w;
        radiance=smoothstep(.0,.63,cone)*(.037+.81*brake+lit*.354*gloom);
        if(which==3)radiance*=step(-.01,motion.w);
        else radiance*=smoothstep(.923,4.14,d)*(.27+.186*smoothstep(8.,31.,d));
        widen=.0164;
    }else if(which==6){
        radiance=smoothstep(.17,.77,night+.281*km_weather.w)*1.127;
        widen=.00391;
        limit=793.;
    }else if(which==7){
        radiance=.899;
        limit=171.;
    }else if(which==8){
        radiance=(.213+.98*night+.39*km_weather.w)*(3.17*smoothstep(.86,.99,cone)+.21);
        widen=.00128;
        limit=3180.;
    }else if(which==9){
        radiance=(.21+1.76*night+.57*km_weather.w)*(.33+1.49*smoothstep(.86,.95,sin(km_motion.x*3.4+VERTEX.x*.66)));
        widen=.00162;
        limit=2970.;
    }else if(which==17||which==18){
        float facing=smoothstep(-.05,.46,cone);
        float lit=smoothstep(.02,.58,km_lamps.w)*(.124+.762*night+.376*km_weather.w);
        widen=.0097;
        limit=174.;
        radiance=lit*facing*(.471+.249*smoothstep(-.01,.964,cone))*smoothstep(.852,2.14,d);
        radiance*=which==18?.461:.265;
        span*=which==18?.83:.631;
    }else if(which>=12){
        // Distant practical lights, low-wattage windows and obstruction beacons.
        float dusk=smoothstep(.137,.729,night+.279*km_weather.w);
        widen=.00326;
        limit=3760.;
        radiance=dusk;
        if(which==12)radiance*=.813+.85*smoothstep(264.,677.,d);
        if(which==13){
            radiance=(.184+.89*dusk)*(.197+1.123*smoothstep(.623,.92,sin(km_motion.x*3.077+VERTEX.y*.263)));
            widen=.00235;
        }
        if(which==14){radiance*=.473*smoothstep(-.13,.48,cone);widen=.00342;}
        if(which==15){radiance*=.36;widen=.0014;}
        if(which==16){radiance*=.568*(1.-.69*smoothstep(83.,457.,d));widen=.00146;limit=1043.;}
    }else if(which==11){
        radiance=smoothstep(.57,.98,cone)*smoothstep(1.05,1.42,km_lamps.w)*smoothstep(1.7,7.,d)*gloom*.536;
        widen=.0097;
        limit=566.;
    }else if(which==10){
        float phase=13.8*km_motion.x+4.43*sign(VERTEX.x);
        vec3 axis=mat3(MODELVIEW_MATRIX)*vec3(sin(phase),.0,cos(phase));
        float strike=pow(clamp(dot(-p/d,axis),.0,1.),13.);
        radiance=beacon*min(.79,gloom)*(.014+strike*1.526);
        widen=.0096;
        limit=413.;
    }
    float haze=extinction*(which>=12?.74:1.35);
    strength=gain*radiance*(1.-smoothstep(.43*limit,limit,d))*exp(-d*haze);
    float tele=smoothstep(2.,4.,PROJECTION_MATRIX[1][1])*smoothstep(8.,39.,d);
    span*=1.-tele*.18;
    span*=1.-.25*step(VIEWPORT_SIZE.x,620.);
    VERTEX=p-p/d*min(.21,d*.045);
    VERTEX.xy+=(UV*2.-1.)*span*clamp(1.+d*widen,.9,6.31)*step(.003,strength);
}
void fragment(){
    vec2 p=UV*2.-1.;
    float d=dot(p,p);
    float core=exp(-196.*d);
    float aura=exp(-22.*d);
    float spread=exp(-4.3*d)*smoothstep(0.,.39,1.-d);
    float streak=exp(-2600.*p.y*p.y-6.*p.x*p.x);
    vec3 c=pow(COLOR.rgb,vec3(2.2));
    float spikes=0.;
    if(optic< -5.5){
        vec2 s=vec2(dot(p,vec2(.831,.554)),dot(p,vec2(-.554,.831)));
        spikes=exp(-2900.*s.y*s.y-9.*s.x*s.x)+exp(-2900.*s.x*s.x-9.*s.y*s.y);
    }
    ALBEDO=(c*(.082*spread+.47*aura+.33*streak+2.17*core+.28*spikes)+vec3(.39)*core)*strength;
    if(abs(optic+4.)<.25){
        float halo=exp(-16.*d)*(.36+.64*exp(-abs(p.y-p.x*.06)*6.8));
        float wing=exp(-855.*p.y*p.y-2.41*p.x*p.x);
        vec3 xenon=mix(vec3(.91,.967,1.),c,.29);
        ALBEDO=(xenon*(.094*spread+.376*halo+.258*wing+2.172*core)+vec3(.69)*core)*strength;
    }
    if(optic< -11.5 && optic> -16.5){
        float w=exp(-443.*d);
        ALBEDO=(c*(.041*spread+.278*aura+.081*streak+2.68*core+.169*spikes)+vec3(.316)*w)*strength;
    }
    if(optic< -16.5){
        float bloom=exp(-106.*d);
        ALBEDO=(c*(.057*spread+.627*aura+.148*streak+1.872*bloom)+vec3(.201,.09,.015)*core)*strength;
    }
    if(abs(optic+5.)<.26)
        ALBEDO=(c*(.058*spread+.277*aura+.141*streak+.83*core)+vec3(.039)*core)*strength;
    ALPHA=1.-smoothstep(.68,1.,d);
}
