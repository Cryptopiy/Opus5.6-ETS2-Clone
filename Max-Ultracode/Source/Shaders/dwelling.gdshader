shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D interiors:source_color,repeat_disable,filter_linear_mipmap;
uniform sampler2D timber:source_color,repeat_enable,filter_linear_mipmap;
varying vec3 world;

void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}

// Nearest intersection of a ray from the glass with an interior object.
float timberwork(vec3 p,vec3 r,vec3 centre,vec3 size){
    vec3 a=(centre-size-p)*r;
    vec3 b=(centre+size-p)*r;
    vec3 lo=min(a,b),hi=max(a,b);
    float t=max(max(lo.x,lo.y),lo.z);
    return min(hi.x,min(hi.y,hi.z))>=t?t:1000.;
}
float shade(vec3 p,vec3 dir,float radius,float height){
    float a=dot(dir.xz,dir.xz);
    float b=dot(p.xz,dir.xz);
    float c=dot(p.xz,p.xz)-radius*radius;
    float disc=b*b-a*c;
    if(disc<0.)return 1000.;
    float t=(-b-sqrt(disc))/max(a,1.0e-6);
    float y=p.y+dir.y*t;
    if(abs(y)>height)return 1000.;
    return t;
}
vec3 parlour(vec2 coord,vec2 aperture,vec3 dir,vec3 tint,float lod){
    vec3 p=vec3((coord-.5)*aperture*vec2(1.,-1.)+vec2(.0,1.565),.005);
    float seed=fract(tint.g*6.442+tint.r*9.711);
    float swap_lr=seed>.536?-1.:1.;
    dir.x*=swap_lr;
    p.x*=swap_lr;
    vec3 limits=vec3(2.166,2.822,3.951);
    vec3 r=1./(dir+vec3(.000013));
    vec3 diff=vec3(dir.x>0.?limits.x:-limits.x,dir.y>0.?limits.y:.0,limits.z)-p;
    vec3 edge=abs(diff*r);
    float t=min(min(edge.x,edge.y),edge.z);
    bool side=edge.x<edge.z;
    vec3 at=p+dir*t;
    vec2 wall=vec2(side?at.z/limits.z:.5+.5*at.x/limits.x,1.-at.y/limits.y);
    float scene=mod(floor(3.981*seed)+(side?2.:0.),4.);
    vec2 cell=vec2(mod(scene,2.),floor(scene*.5));
    vec3 material=textureLod(interiors,cell*.5+clamp(wall,vec2(.024),vec2(.976))*.5,lod).rgb;
    float trim=.51+.49*smoothstep(0.,.16,1.-max(abs(2.*wall.x-1.),abs(2.*wall.y-1.)));
    float high=step(2.552,at.y);
    vec3 oak=textureLod(timber,at.xz*.87,lod+.86).rgb;
    if(edge.y<t+.001){
        float beam=abs(fract(at.z*1.133)-.5);
        material=mix(oak*.52,vec3(.426,.345,.258)*(.89+oak.g),high*smoothstep(.094,.114,beam));
        trim=.87;
    }
    vec3 center=vec3(.236+(seed-.5)*1.028,.48,2.834);
    vec3 bulb=center+vec3(-.311,.946,-.048);
    float dist=length(bulb-at);
    vec3 col=material*trim*(.212+1.101/(.336+dist*dist));
    // Cupboard, overhanging walnut top and recessed panel doors
    float cupboard=timberwork(p,r,center,vec3(.916,.417,.352));
    float ledge=timberwork(p,r,center+vec3(0.,.453,0.),vec3(.952,.047,.393));
    float furniture=min(cupboard,ledge);
    if(furniture<t){
        t=furniture;
        vec3 u=p+t*dir-center;
        vec2 face=vec2(u.x+u.z,-u.y);
        vec3 grain=textureLod(timber,face.yx*.715,lod).rgb;
        vec2 joint=vec2(fract(u.x*2.186)-.5,u.y);
        float bevel=max(abs(joint.x),abs(joint.y)*1.165);
        float relief=.61+.34*smoothstep(.368,.407,bevel)-.44*step(.488,bevel);
        relief+=step(bevel,.327)*.431;
        col=grain*vec3(.84,.683,.481)*relief;
        if(t==ledge)col=grain*(u.y>.49?1.426:.48);
        if(t==cupboard&&length((joint-vec2(.263,.172))*vec2(.46,1.))<.021)col=vec3(.643,.38,.175);
    }
    // Brass stem, foot and fluted lampshade
    float base=shade(p-bulb+vec3(0.,.401,0.),dir,.124,.049);
    float stem=shade(p-bulb+vec3(0.,.208,0.),dir,.027,.194);
    float canopy=shade(p-bulb,dir,.213,.137);
    float nearest=min(min(base,stem),canopy);
    if(nearest<t){
        vec3 u=p+dir*nearest-bulb;
        col=vec3(.236,.107,.041)*(.51+smoothstep(.0,.026,u.x));
        if(nearest==canopy){
            float pleat=.72+.27*cos(atan(u.x,u.z)*29.);
            col=vec3(2.81,1.76,.845)*pleat*(1.-2.63*abs(u.y));
        }
    }
    return col;
}
void fragment(){
    vec3 v=normalize((INV_VIEW_MATRIX*vec4(VIEW,0.)).xyz);
    vec3 n=normalize((INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz);
    vec3 r=reflect(-v,n);
    float dotp=abs(dot(v,n));
    float grey=texture(noise_tex,(r.xz+r.yy)*.49+world.xz*.016).g;
    vec3 dx=normalize(cross(vec3(.0,1.,.0),n));
    vec3 dir=vec3(-dot(v,dx),-v.y,dotp);
    float d=length(VERTEX);
    vec2 aperture=UV2.x<.1?vec2(.72,1.16):UV2;
    vec2 p=UV+dir.xy*vec2(1.,-1.)*.095/(max(.213,dir.z)*aperture);
    float roll=sin(14.295*COLOR.g+.77*p.y);
    float gap=.317-.083*cos(p.y*4.68)+.078*roll;
    gap+=.007*sin(p.y*37.);
    float exposure=smoothstep(gap,gap+.016,abs(p.x-.5));
    float u=abs(p.x-.5)-gap;
    float fold=.385+.11*cos(u*51.+.31*sin(p.y*5.))+.155*cos(u*114.);
    float lace=.712+.183*cos(151.*u)+.217*cos(p.y*94.+sin(u*102.)*4.);
    float valance=1.-smoothstep(.078,.102,p.y+.019*fold);
    float curtains=clamp(.839*exposure*lace+valance,.0,1.);
    float seed=fract(COLOR.g*13.41);
    float lit=COLOR.r;
    float lod=clamp(log2(.254*d/max(dotp,.174)),.0,6.);
    float night=km_weather.z;
    vec3 fabric=mix(vec3(.09,.076,.044),vec3(.731,.516,.379),fold);
    vec3 home=vec3(.34,.231,.148);
    if(d<95.){
        vec3 hit=parlour(UV,aperture,dir,COLOR.rgb,lod);
        home=mix(hit,home,smoothstep(41.,93.,d));
    }
    home=mix(home,fabric,curtains);
    vec3 refl=mix(vec3(.015,.021,.022),vec3(.18,.218,.248),smoothstep(.0,.29,r.y+(grey-.56)*.47));
    float grazing=.23+.62*pow(1.-dotp,3.1);
    ALBEDO=(vec3(.014,.019,.018)+home*.094+refl*grazing*(1.-night))*(.7+.51*COLOR.g);
    METALLIC=.48;
    ROUGHNESS=.145+.06*grey;
    SPECULAR=.18;
    vec3 heat=mix(vec3(1.,.583,.312),vec3(1.,.773,.534),seed);
    EMISSION=heat*home*lit*(1.242-.603*grazing)*smoothstep(.12,.54,night);
}
