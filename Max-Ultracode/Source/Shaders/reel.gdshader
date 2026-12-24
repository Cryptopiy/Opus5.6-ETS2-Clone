shader_type spatial;
render_mode cull_disabled,diffuse_burley,specular_schlick_ggx;
// Paper reel in its kraft wrap: crimped ends, a label, scuffs of the road. After the crash the rim
// is crushed, the wrap is torn open and its loose end curls away from the white paper.
// UV: turn and height, UV2: kind (0 side, 1 end, 2 steel band, 3 loose wrap) and radius of the end.
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic,repeat_enable;
instance uniform float worn=0.;
instance uniform float seed=0.;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
varying flat float kind;
varying vec2 place;
varying float radius;
varying vec3 along;
varying vec3 around;
const float HIGH=1.06;
float ease(float a,float b,float x){float t=clamp((x-a)/(b-a),0.,1.);return t*t*(3.-2.*t);}
// The rim gives way where the reel fell on it.
vec3 crush(vec3 p){
    float r=length(p.yz);if(r<.02)return p;
    float a=atan(p.z,p.y),k=worn*(.55+.45*sin(seed*7.));
    float rim=ease(HIGH-.24,HIGH,abs(p.x)),out_=ease(.30,.58,r);
    float side=p.x>0.?1.:-1.;
    float where=pow(max(0.,cos(a-seed*5.1-side*1.3)),3.)+.6*pow(max(0.,cos(a+seed*3.7+side*2.1)),5.);
    float wave=.5+.5*sin(a*11.+seed*9.+side*2.)*sin(a*5.+seed*3.);
    float dent=k*rim*out_*(where*(.055+.05*wave)+.010*wave);
    p.yz*=1.-dent/r;p.x-=side*k*rim*out_*where*(.05*wave+.02);
    // A flat where it has lain on the floor.
    float flat_=k*.030*pow(max(0.,cos(a-seed*2.3)),14.);p.yz*=1.-flat_/r;
    return p;
}
void vertex(){
    kind=UV2.x;place=UV;radius=UV2.y;
    vec3 p=VERTEX;
    if(kind>2.5){
        // UV.x runs along the loose strip. It rolls away from the reel and shivers in the wind.
        float s=UV.x,open=ease(.25,.8,worn);
        float a=UV2.y+s*1.25,r=.5885+open*(.62*s*s-.23*s*s*s*s)+.02*open*s*sin(p.x*9.+seed*4.+km_motion.x*7.)*(1.+.6*sin(km_motion.x*11.+p.x*3.));
        a-=open*.55*s*s;
        p=vec3(p.x+.05*open*s*s*sin(seed*6.+p.x*2.),cos(a)*r,sin(a)*r);
        if(worn<.2)p*=.0;
        NORMAL=normalize(vec3(0.,cos(a+.8*open*s),sin(a+.8*open*s)));
    }else p=crush(p);
    VERTEX=p;
    along=mat3(MODELVIEW_MATRIX)*vec3(1.,0.,0.);
    around=mat3(MODELVIEW_MATRIX)*(kind>.5&&kind<1.5?normalize(vec3(0.,VERTEX.y,VERTEX.z)+1e-4):normalize(cross(vec3(1.,0.,0.),vec3(0.,VERTEX.y,VERTEX.z)+1e-4)));
}
float box(vec2 p,vec2 c,vec2 h,float soft){vec2 d=abs(p-c)-h;return 1.-smoothstep(0.,soft,max(d.x,d.y));}
void fragment(){
    float turn=place.x*3.676,h=place.y;                 // metres round the wrap and along the axis
    vec2 uv=vec2(turn,h);
    if(kind>.5&&kind<1.5)uv=vec2(place.x*1.7,radius);
    vec3 a=texture(noise_tex,uv*.31+seed).rgb,b=texture(noise_tex,uv*1.27+seed*.7).rgb,c=texture(noise_tex,uv*6.1).rgb;
    float fibre=texture(noise_tex,vec2(uv.x*1.3,uv.y*23.)).g,px=max(.0006,fwidth(h));
    vec3 kraft=vec3(.395,.268,.142)*(.83+.22*a.g+.13*(fibre-.5)+.10*(c.r-.5));
    vec3 paper=vec3(.66,.645,.60)*(.93+.10*c.g);
    vec3 col=kraft;float rough=.74,metal=0.,shade=1.;vec2 slope=(b.rg-.5)*.10+(c.rg-.5)*.05;
    // Broad ripples of a tight wrap, stronger when the reel has been thrown about.
    slope+=vec2(cos(turn*5.+a.g*6.),cos(h*4.+a.r*7.))*(.018+.05*worn);
    if(kind<.5||kind>2.5){
        // The wrap overlaps along one line, with a strip of glue which shows darker.
        float lap=place.x-.13-.004*(a.r-.5),w=fwidth(place.x)+.0004;
        float edge=smoothstep(w,0.,abs(lap));col*=1.-.42*edge;slope.x+=edge*.5;
        col*=1.-.07*smoothstep(0.,.001,lap)*smoothstep(.022,.018,lap);
        // Two labels, half a turn apart.
        for(int i=0;i<2;i++){
            vec2 q=vec2(fract(place.x-.31-float(i)*.5+.5)-.5,h)*vec2(3.676,1.)-vec2(0.,.22);
            float sheet=box(q,vec2(0.),vec2(.148,.105),px*1.5);
            if(sheet>.001&&kind<.5){
                float bars=box(q,vec2(-.045,-.055),vec2(.085,.028),px)*step(.5,fract(q.x*97.+.31*sin(q.x*211.)));
                float text=0.;for(int k=0;k<4;k++)text+=box(q,vec2(-.02-.012*float(k%2),.072-.023*float(k)),vec2(.095-.018*float(k%3),.0065-.0012*float(k)),px)*step(.36,texture(noise_tex,vec2(q.x*5.3,float(k)*.37+seed)).r);
                float number=box(q,vec2(.093,-.052),vec2(.036,.03),px)*step(.44,texture(noise_tex,q*vec2(6.,4.)+.2).g);
                vec3 white=vec3(.64,.65,.63)*(.95+.08*c.g);
                white=mix(white,vec3(.05,.09,.22),box(q,vec2(0.,.094),vec2(.148,.009),px));
                white=mix(white,vec3(.035),clamp(bars+text+number,0.,1.)*.9);
                col=mix(col,white,sheet);rough=mix(rough,.5,sheet);
            }
        }
        // Damp marks and dirt low on the wrap where the forks took it.
        col*=1.-.16*smoothstep(.55,.8,a.b);
    }
    float tear=0.;
    if(kind<.5){
        // Torn places: the wrap has gone, the white web below is scuffed. The rims are ragged and light.
        float rim=ease(HIGH-.34,HIGH-.02,abs(h));
        float field=.52*a.r+.30*b.g+.18*c.b+.13*rim+.03*sin(turn*2.3+seed*8.);
        float level=mix(.99,.585,ease(.12,1.,worn));
        float d=field-level,wide=fwidth(field)+.003;
        tear=smoothstep(-wide,wide,d);
        float lip=smoothstep(.030,.0,abs(d+.006))*worn;
        col=mix(col,paper,tear);col=mix(col,vec3(.62,.52,.38),lip*.55);
        shade*=1.-.45*smoothstep(.05,.0,d)*tear;slope+=normalize(vec2(dFdx(field),dFdy(field))+1e-6)*lip*.25;
        rough=mix(rough,.86,tear);
    }else if(kind<1.5){
        // The wrap is folded over the end in pleats and holds a round cover sheet.
        float pleat=abs(fract(place.x*46.+.12*sin(place.x*39.))-.5)*2.,cover=smoothstep(.452,.449,radius+.004*(b.g-.5));
        vec3 folded=kraft*(.80+.28*smoothstep(.0,.5,pleat));slope+=vec2(0.,(pleat-.5)*.5)*(1.-cover);
        vec3 sheet=paper*vec3(.97,.94,.87)*(.95+.07*a.g);
        // Where the cover has gone the edges of the web lie bare, ring by ring.
        float bare=smoothstep(.0,.02,.5*a.g+.3*b.r+.2*c.g-mix(.95,.50,ease(.3,1.,worn)));
        float rings=.5+.5*sin(radius*1150.+a.g*9.),fine=1.-smoothstep(.0006,.004,fwidth(radius));
        vec3 web=paper*(.86+.17*mix(.5,rings,fine)-.10*smoothstep(.45,.9,texture(noise_tex,vec2(radius*9.,.3)).r));
        col=mix(folded,mix(sheet,web,bare),cover);
        float hollow=smoothstep(.078,.074,radius),tube=smoothstep(.084,.081,radius)*(1.-hollow);
        col=mix(col,vec3(.20,.125,.065),tube);col=mix(col,vec3(.012,.010,.008),hollow);shade*=1.-.7*hollow;
        col*=1.-.5*smoothstep(.004,.0,abs(radius-.451))*(1.-hollow);rough=.84;
    }else if(kind<2.5){
        col=vec3(.045,.060,.082)*(.9+.3*b.g);rough=.36;metal=.35;slope*=.25;
    }else{
        if(!FRONT_FACING)col=mix(kraft,vec3(.52,.40,.26),.5);
        float s=place.x,ragged=.10*(b.g-.5)+.05*(c.r-.5);
        if(s>.95+ragged*1.2||abs(h)>.985+ragged*.1)discard;
        if(worn<.2)discard;
        slope*=2.2;
    }
    // Dust of the road, rubber and wood on what has rolled over the asphalt.
    if(kind<2.5){
        float drag=texture(noise_tex,vec2(uv.x*.19+seed,uv.y*2.7)).r;
        float dirt=worn*smoothstep(.50,.74,.45*drag+.35*b.b+.2*a.g);
        col=mix(col,vec3(.085,.078,.068)*(.7+.6*c.g),dirt*.72);rough=mix(rough,.9,dirt);
        col*=1.-.55*worn*smoothstep(.62,.7,texture(noise_tex,vec2(uv.x*2.9,uv.y*.21+seed)).b);
    }
    float wet=km_weather.x*(1.-km_weather.y),soak=wet*smoothstep(.25,.65,.6*a.g+.4*b.r+.35*worn);
    if(kind<1.5||kind>2.5){col*=mix(1.,.52,soak);rough=mix(rough,.34,soak*.8);}
    vec3 up=(INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz;
    float snow=km_weather.y*smoothstep(.55,.9,up.y+.3*(b.g-.5))*(1.-.6*worn);
    ALBEDO=mix(col,vec3(.68,.71,.75),snow*.8);ROUGHNESS=mix(rough,.85,snow);METALLIC=metal;SPECULAR=.32;
    AO=shade;AO_LIGHT_AFFECT=.4;
    vec3 n=NORMAL;NORMAL=normalize(n+normalize(around)*slope.x*(FRONT_FACING?1.:-1.)+normalize(along)*slope.y*(FRONT_FACING?1.:-1.));
    if(kind>2.5)BACKLIGHT=vec3(.10,.065,.03);
}
