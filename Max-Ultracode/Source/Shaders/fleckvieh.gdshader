shader_type spatial;
render_mode diffuse_burley,cull_disabled;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D coat:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 rest;
varying vec3 before;
varying flat float phase;
varying float up;
varying float alt;
mat2 roll(float a){
    float ca=cos(a),sa=sin(a);
    return mat2(vec2(ca,-sa),vec2(sa,ca));
}
void vertex(){
    rest=VERTEX;
    before=NORMAL;
    float t=km_motion.x;
    phase=fract(sin(dot(MODEL_MATRIX[3].xz,vec2(.51,.28)))*798.5);
    float clock=t*(.96+.16*phase)+phase*51.;
    float slow=sin(clock*.311+1.23*sin(.16*clock));
    float low=1.-smoothstep(.19,.864,slow);
    float head=.015+low*.895+.011*sin(3.21*clock)+.024*sin(.981*clock);
    float turn=.13*sin(.85*clock)+.37*sin(.53*clock)*(.92-.7*low);
    vec3 p=VERTEX;
    float zone=UV2.y;
    if(abs(zone-3.)<.41){
        float power=smoothstep(.22,.86,sin(.69*clock))*sin(4.18*clock);
        float free=1.-smoothstep(.23,1.35,p.y);
        p.z+=free*(.42*power+.09*cos(clock));
        p.x-=free*(.064+.132*power*power);
        p.y+=free*.17*power*power;
    }else if(UV2.x>0.){
        float weight=UV2.x;
        vec3 link=vec3(.32,1.227,0.);
        vec3 swing=vec3(1.011,1.075,0.);
        if(abs(zone-7.)<.1||abs(zone-8.)<.1){
            float d=sign(p.z);
            float flick=.062*sin(clock*1.37+d*2.)+.234*cos(14.*clock)*smoothstep(.758,.983,sin(.789*clock+d*1.41));
            vec3 ear=vec3(1.115,1.552,d*.13);
            vec3 e=p-ear;
            e.yz=roll(d*flick)*e.yz;
            NORMAL.yz=roll(d*flick)*NORMAL.yz;
            if(zone>7.5)e.yz=roll(.078*sin(clock*3.1))*e.yz;
            p=ear+e;
        }
        if(abs(zone-9.)<.2||abs(zone-10.)<.2){
            float blink=1.-smoothstep(.011,.118,abs(mod(clock,5.386)-.45));
            p.y=mix(p.y,1.489,blink*.977);
        }
        float jaw=.0049*sin(4.311*clock);
        float chin=smoothstep(1.29,1.54,p.x)*(1.-smoothstep(1.106,1.18,p.y));
        p.y+=chin*jaw;
        p.z+=chin*jaw*.721;
        if(abs(zone-4.)>.4){
            float tilt=(.115*low+.027*sin(clock*.81))*smoothstep(1.06,1.197,rest.x);
            vec2 hinge=vec2(1.14,1.37);
            p.xy=hinge+roll(tilt)*(p.xy-hinge);
            NORMAL.xy=roll(tilt)*NORMAL.xy;
        }
        vec3 radial=p-link;
        if(abs(zone-4.)<.36)radial=swing-link;
        mat2 down=roll(head*weight);
        mat2 side=roll(turn*weight);
        radial.xy=down*radial.xy;
        radial.xz=side*radial.xz;
        p=link+radial;
        // The soft part of the neck compresses instead of clipping the chest.
        float relief=low*weight*(1.-smoothstep(1.08,1.43,rest.y))*smoothstep(.507,.83,rest.x);
        p.x+=.053*relief;
        if(abs(zone-4.)<.36){
            vec3 bell=VERTEX-swing;
            bell.xy=roll(.108*sin(4.*clock)+.124*sin(1.93*clock))*bell.xy;
            p+=bell;
        }else{
            NORMAL.xy=down*NORMAL.xy;
            NORMAL.xz=side*NORMAL.xz;
        }
    }else{
        p.z*=1.+.014*cos(clock*2.3)*smoothstep(.61,.91,p.y);
    }
    up=NORMAL.y;
    alt=p.y;
    VERTEX=p;
}
float hair_tex(vec3 p,vec3 n){
    vec3 w=n*n;
    w=w*w;
    w/=max(.01,dot(w,vec3(1.)));
    p*=3.751;
    return dot(w,vec3(texture(coat,p.zy,-.293).r,texture(coat,p.xz,-.213).r,texture(coat,p.xy,-.36).r));
}
void fragment(){
    vec3 p=rest;
    float u=phase*5.7;
    vec2 uv=vec2(p.x+.38*p.z,p.y+.23*p.z)+vec2(u,u*.81);
    vec3 hair=texture(noise_tex,uv*vec2(4.12,2.1)).rgb;
    float knot=texture(noise_tex,uv*.77+hair.br*.002).g;
    float m=texture(noise_tex,uv*vec2(.104,.092)+.012*(knot-.5)).r;
    float m2=texture(noise_tex,uv*.25+.67).r;
    float mask=4.31*(m-.517)+1.62*(m2-.48)+.136*(knot-.493)+.086*(hair.r-.5);
    float wet=km_weather.x;
    float ivory=1.-smoothstep(.41,.69,rest.y);
    ivory=max(ivory,1.-smoothstep(.69,.94,rest.y+.12*(m-.5)+.19*up));
    ivory=max(ivory,.63*smoothstep(1.37,1.453,rest.y));
    float pet=smoothstep(-.075,.082,mask-.786+1.26*ivory+.78*phase);
    vec3 brindle=mix(vec3(.113,.041,.016),vec3(.284,.115,.049),phase);
    vec3 milk=vec3(.536,.465,.362);
    vec3 color=pow(COLOR.rgb,vec3(2.19));
    float zone=UV2.y;
    float light=1.;
    float nostril=0.;
    float lip=0.;
    float nasal=0.;
    if(zone>.61&&zone<1.53){
        float cheek=smoothstep(1.04,1.16,p.x+.107*(knot-.52)+.051*(m2-.5)+.187*(1.421-p.y));
        float crown=smoothstep(1.56,1.69,p.y);
        float cream=smoothstep(.11,.821,cheek);
        pet=max(pet*(1.-.91*smoothstep(.244,.912,p.x)*smoothstep(.864,1.297,p.y)),cream);
        pet=mix(pet,1.,crown);
        color=mix(brindle,milk,pet);
        light=.11+.89*min(1.,UV.x);
        vec3 muzzle=vec3(p.x,p.y,abs(p.z))-vec3(1.675,1.231,.082);
        float s=length(vec3(dot(muzzle.xz,vec2(.77,.637))/.054,
            (muzzle.y+.112*muzzle.x+.15*muzzle.z)/.019,(muzzle.z*.77-muzzle.x*.637-.332*muzzle.y)/.029));
        nostril=1.-smoothstep(.749,1.122,s);
        nasal=1.-smoothstep(.842,1.01,length((vec3(p.xy,abs(p.z))-vec3(1.681,1.245,.02))*vec3(10.,10.7,7.23))+.32*(hair.g-.44));
        nasal=max(nasal,1.-smoothstep(.77,1.318,s*.726));
        float fleck=smoothstep(.472,.831,hair.g+.285*(knot-.5)+.661*(hair.r-.5));
        vec3 blush=mix(vec3(.475,.261,.191),vec3(.325,.156,.118),hair.b*.66+fleck*.337);
        color=mix(color,blush*(1.-.326*fleck),nasal);
        color=mix(color,vec3(.076,.03,.021),nostril);
        lip=abs(p.y-1.117-.036*(1.671-p.x)-.021*pow(abs(p.z)/.13,2.));
        lip=(1.-smoothstep(.003,.0113,lip))*smoothstep(1.529,1.587,p.x);
        color*=1.-.768*lip;
        float skin=length((vec3(p.xy,abs(p.z))-vec3(1.332,1.488,.166))*vec3(8.61,12.,11.9));
        color=mix(color,vec3(.152,.065,.028),.683*(1.-smoothstep(.11,.68,skin)));
        float dust=(1.-smoothstep(.132,.67,p.y))*(.64+.752*(knot-.51)+.923*(hair.r-.52));
        dust=clamp(dust,0.,.926);
        color=mix(color,color*vec3(.373,.278,.243),dust);
    }
    if(abs(zone-2.)<.32)color=mix(milk,brindle,smoothstep(.54,.65,mask)*smoothstep(1.52,1.68,p.y));
    if(abs(zone-7.)<.29){
        float flap=1.-smoothstep(.353,.872,abs(UV.x-.47)*1.78);
        color*=1.-flap*.48;
    }
    if(abs(zone-6.)<.37&&p.x>1.49){
        float freckles=smoothstep(.21,.89,2.379*(hair.g-.44)+1.027*(knot-.61));
        color=mix(color,color*vec3(.49,.49,.517),freckles*smoothstep(1.48,1.711,p.x));
    }
    if(abs(zone-3.)<.36){
        color=mix(color,brindle,smoothstep(.716,1.291,p.y));
        color*=.62+.38*smoothstep(.231,.756,p.y);
    }
    bool fur=zone>.52&&zone<3.41||abs(zone-5.)<.25||abs(zone-7.)<.341;
    float reach=distance(VERTEX,vec3(0.));
    float veil=1.-smoothstep(11.,42.,reach);
    float texture_hair=.181;
    if(fur&&veil>.01){
        vec3 v=p*vec3(1.,-1.,1.);
        v.x+=.013*(knot-.48)+.0137*sin(17.16*v.y-6.*v.x);
        v.y+=.023*(hair.b-.36)+.012*sin(v.x*8.);
        texture_hair=hair_tex(v,before);
        float fibres=clamp(.513+2.739*texture_hair,.548,1.713);
        color*=mix(1.,fibres,veil);
        float waves=.311*hair.r+.443*hair.g-.377;
        float skin=(1.-smoothstep(.786,1.47,p.x))*veil;
        color*=1.+skin*.583*waves;
        NORMAL=normalize(NORMAL+.416*(texture_hair-.181)*vec3(.44,.84,-.23)*veil);
    }
    float ground=.487+.513*smoothstep(-.032,.62,alt);
    ALBEDO=color*(.59+.32*hair.b+.341*knot)*ground*(1.-.24*wet)*(.644+.356*smoothstep(-.961,.343,up))*light;
    AO=.22+.78*light*ground;
    AO_LIGHT_AFFECT=.38;
    bool bell=abs(zone-4.)<.51;
    bool eye=abs(zone-10.)<.21;
    bool snout=nasal>.516||abs(zone-6.)<.25&&p.x>1.48;
    SPECULAR=bell||eye?.62:snout?.364:.136;
    ROUGHNESS=bell?.398:eye?.147:snout?.439:.915-.198*wet;
    METALLIC=bell?.62:0.;
    RIM=fur?.132:0.;
    RIM_TINT=.732;
}
