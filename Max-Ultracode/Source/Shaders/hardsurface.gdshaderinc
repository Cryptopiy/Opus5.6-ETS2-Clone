// Work from each yard's own surveyed axes, not a projected road texture.
float field_rail(float w,float s,float crossfall,float view){
    float trail=abs(abs(w)-1.04-.043*sin(.681*s));
    float path=1.-smoothstep(.068,.437,trail+.049*crossfall);
    float tooth=abs(fract(s*3.47+abs(w)*1.13)-.5);
    float cut=(1.-smoothstep(.073,.22,tooth))*(1.-smoothstep(8.,45.,view));
    return path*(.47+.529*cut);
}
void yard(vec2 uv,vec2 point,float view,float flip,vec3 tiny,inout vec3 colour,inout vec3 bump){
    float x=uv.x*flip,z=uv.y;
    float jolt=.331*(tiny.r-.5);
    vec3 blot=texture(noise_tex,point*.067).rgb;
    float area=(1.-smoothstep(42.,60.,abs(x)))*(1.-smoothstep(31.,42.,abs(z)));
    float apron=1.-smoothstep(32.,43.,abs(x));
    float joint=x+.129*z+3.1*sin(z*.043)+jolt;
    float stamp=abs(z+.29*sin(.231*x));
    float road=(1.-smoothstep(7.16,12.37,stamp+2.63*blot.r-1.+.69*jolt))*apron;
    float a=1.-smoothstep(2.94,4.96,abs(joint)+jolt);
    float entry=a*smoothstep(-3.,8.,z);
    float bend=length(vec2(x-8.73,z-11.84));
    float bend2=length(vec2(x+16.04,z-8.94));
    float curve=1.-smoothstep(1.81,4.17,abs(bend-12.31+jolt));
    float turn=curve*smoothstep(-6.,-1.,x)*(1.-smoothstep(7.56,13.6,x))*(1.-smoothstep(6.7,12.,z));
    float r=field_rail(joint,z,tiny.b,view)*entry;
    float l=field_rail(z+.62*sin(x*.13),x,tiny.r,view)*road;
    float tyre=field_rail(bend-12.31,atan(z-11.84,x-8.73)*12.31,tiny.r,view)*turn;
    float stripe=field_rail(bend2-9.16,atan(z-8.94,x+16.04)*9.16,tiny.g,view);
    stripe*=smoothstep(-22.,-13.,x)*(1.-smoothstep(7.,10.4,z));
    float lane=max(road,max(entry,turn));
    vec3 aggregate=texture(gravel_tex,point*.394).rgb;
    vec3 source=texture(gravel_nr,point*.394).rgb;
    vec3 dry=texture(drygrass_tex,point*.153).rgb;
    vec3 moss=texture(meadow_tex,point*.218).rgb;
    float grain=clamp(dot(aggregate,vec3(.189,.467,.34))*2.,.039,.637);
    vec3 gravel=(.052+.567*grain)*vec3(1.,.809,.624);
    gravel*=.569+.355*tiny.g+.285*blot.r+.26*source.b;
    vec3 grass=mix(.239*dry*vec3(.719,.827,.41),moss*vec3(.65,.798,.358),.58);
    float fence=1.-smoothstep(.44,1.56,abs(z-26.8));
    float boundary=min(abs(abs(x)-40.22),abs(z-26.76));
    float mulch=1.-smoothstep(.1,2.1,boundary+.43*(tiny.g-.48));
    float patch=clamp(area*(.63*(1.-lane)+mulch*.19),0.,1.);
    colour=mix(colour,grass*(.91+.43*blot.r),patch);
    colour=mix(colour,gravel,lane*area*.774);
    float oxidation=smoothstep(.57,.823,.317*tiny.r+.488*blot.g+.195*tiny.b);
    float mark=clamp(r+l+tyre+.693*stripe,0.,1.);
    colour*=1.-area*(.391*mark+.33*oxidation+.107*mulch);
    bump=mix(bump,source,area*lane);
}
