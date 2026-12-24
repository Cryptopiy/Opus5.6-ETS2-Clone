// Buckled sheet between its vertices: flat facets with sharp creases, lacquer which cracked along
// them, primer and bare steel in the cracks, marks of the concrete. The lattice is the one of
// Fold.Buckle in Drive/Imprint.cs, so the shading and the shape have the same creases.
instance uniform vec3 berth:instance_index(2)=vec3(0.);
instance uniform vec2 brow:instance_index(3)=vec2(-5.5,3.9);
uniform sampler3D lattice : filter_nearest,repeat_enable;
varying float lost;
float ease(float a,float b,float x){float t=clamp((x-a)/(b-a),0.,1.);return t*t*(3.-2.*t);}
float knot(ivec3 c){return texelFetch(lattice,ivec3(c.x&15,c.y&15,c.z&31),0).r;}
vec3 facets(vec3 u,out float height){
    vec3 f=floor(u);ivec3 c=ivec3(f);u-=f;ivec3 d=ivec3(1);
    if((c.x&1)!=0){u.x=1.-u.x;c.x++;d.x=-1;}
    if((c.y&1)!=0){u.y=1.-u.y;c.y++;d.y=-1;}
    if((c.z&1)!=0){u.z=1.-u.z;c.z++;d.z=-1;}
    ivec3 X=ivec3(d.x,0,0),Y=ivec3(0,d.y,0),Z=ivec3(0,0,d.z);
    float a=knot(c),e=knot(c+d),b,g;vec3 s;
    if(u.x>=u.y){
        if(u.y>=u.z){b=knot(c+X);g=knot(c+X+Y);s=vec3(b-a,g-b,e-g);}
        else if(u.x>=u.z){b=knot(c+X);g=knot(c+X+Z);s=vec3(b-a,e-g,g-b);}
        else{b=knot(c+Z);g=knot(c+X+Z);s=vec3(g-b,e-g,b-a);}
    }else{
        if(u.x>=u.z){b=knot(c+Y);g=knot(c+X+Y);s=vec3(g-b,b-a,e-g);}
        else if(u.y>=u.z){b=knot(c+Y);g=knot(c+Y+Z);s=vec3(e-g,b-a,g-b);}
        else{b=knot(c+Z);g=knot(c+Y+Z);s=vec3(e-g,g-b,b-a);}
    }
    height=a+dot(s,u);
    return s*vec3(d);
}
vec3 cells(vec3 p){
    float wz=.055*sin(2.3*p.y+1.1*p.x+.6),wy=.07*sin(1.9*p.z+.7*p.y+2.1);
    return vec3(p.x*2.1+7.3+.25*p.y,(p.y+wy)*2.05+3.1,(p.z+wz)*3.7+.45*p.y+9.2);
}
// Slope in the lattice to slope over the sheet.
vec3 chain(vec3 g,vec3 p){
    float cz=.055*cos(2.3*p.y+1.1*p.x+.6),cy=.07*cos(1.9*p.z+.7*p.y+2.1);
    return .104*vec3(g.x*2.1+g.z*3.7*cz*1.1,g.x*.25+g.y*2.05*(1.+cy*.7)+g.z*(3.7*cz*2.3+.45),g.y*2.05*cy*1.9+g.z*3.7);
}
void rib(float d,vec3 g,vec3 q,vec3 n,inout float best,inout float dist,inout vec3 way){
    g-=n*dot(n,g);float l=length(g);
    if(l>.5&&abs(d)/l<best){best=abs(d)/l;dist=d;way=q;}
}
// Distance along the sheet to the nearest crease, and how sharp it is.
float crease(vec3 p,vec3 n,out float jump){
    vec3 u=cells(p);vec3 f=fract(u),m=vec3(1.);ivec3 c=ivec3(floor(u));
    if((c.x&1)!=0){f.x=1.-f.x;m.x=-1.;}if((c.y&1)!=0){f.y=1.-f.y;m.y=-1.;}if((c.z&1)!=0){f.z=1.-f.z;m.z=-1.;}
    vec3 gx=vec3(2.1,.25,0.)*m.x,gy=vec3(0.,2.05,.27)*m.y,gz=vec3(.2,.8,3.7)*m.z,way=vec3(0.);
    float best=9.,dist=0.;
    rib(f.x,gx,vec3(1,0,0),n,best,dist,way);rib(f.x-1.,gx,vec3(1,0,0),n,best,dist,way);
    rib(f.y,gy,vec3(0,1,0),n,best,dist,way);rib(f.y-1.,gy,vec3(0,1,0),n,best,dist,way);
    rib(f.z,gz,vec3(0,0,1),n,best,dist,way);rib(f.z-1.,gz,vec3(0,0,1),n,best,dist,way);
    rib(f.x-f.y,gx-gy,vec3(.5,-.5,0),n,best,dist,way);rib(f.y-f.z,gy-gz,vec3(0,.5,-.5),n,best,dist,way);rib(f.x-f.z,gx-gz,vec3(.5,0,-.5),n,best,dist,way);
    vec3 o=u-way*m*dist;float none;
    vec3 e=chain(facets(o+way*m*.012,none)-facets(o-way*m*.012,none),p);
    jump=length(e-n*dot(n,e));
    return best;
}
vec3 mottle(sampler2D t,vec3 w,vec3 p){return w.x*texture(t,p.zy).rgb+w.y*texture(t,p.xz).rgb+w.z*texture(t,p.xy).rgb;}
// Thick plate takes wide bends, thin sheet small folds between them.
#ifndef WIDE
#define WIDE 1.
#define SMALL 1.
#endif
// The normal alone, for bare steel. Returns which way the sheet faced.
vec3 buckled(vec3 p,mat3 axes,inout vec3 normal){
    float height,fine;
    vec3 big=chain(facets(cells(p),height),p);
    vec3 s=facets(vec3(p.x*6.3+2.2,p.y*5.1-p.z*.9+5.7,p.z*8.1+p.y*1.7+3.4),fine);
    vec3 g=WIDE*big+SMALL*.017*vec3(s.x*6.3,s.y*5.1+s.z*1.7,-.9*s.y+s.z*8.1);
    height=.104*height+.017*fine;
    float x=ease(.5,1.04,abs(p.x)),y=ease(brow.y-.6,brow.y-.08,p.y),level=1.-x*(1.-y);
    float frame=1.-.62*ease(brow.y*.5,brow.y*.56,p.y)*(1.-y);
    vec3 way=vec3(x*sign(p.x)*(1.-.4*y),y,(1.-x)*(1.-y)*.85);
    g*=mix(1.,height<0.?-1.:1.,level)*frame;
    vec3 n=normalize(transpose(axes)*normal);
    // Metal which lost its length stands on edge, the slope along the crush grows.
    g.z/=sqrt(max(.16,1.-lost*lost));
    g*=lost*dot(way,n);g-=n*dot(n,g);
    float steep=length(g);g*=min(1.,.9/max(steep,.001));
    normal=normalize(axes*(n-g));
    return way;
}
void crumple(vec3 p,mat3 axes,sampler2D noise,inout vec3 colour,inout vec3 normal,inout float rough,inout float metal,inout float coat,inout float shade,vec4 weather){
    vec3 way=buckled(p,axes,normal);
    vec3 w=pow(abs(way),vec3(4.));w/=max(.0001,w.x+w.y+w.z);
    float worked=ease(.1,.6,lost),jump;
    float d=crease(p,normalize(way+vec3(0,0,1e-4)),jump);
    vec3 a=mottle(noise,w,p*1.37),b=mottle(noise,w,p*5.3+vec3(.31,.17,.73)),c=mottle(noise,w,p*21.);
    float strain=worked*ease(.16,.75,jump*lost);
    // Lacquer cracks on the fold and comes off in flakes, down to primer, on the ridge to steel.
    float width=.0105*strain*ease(.42,.66,a.g);
    float px=max(.0035,fwidth(d)*.7);
    float flake=ease(0.,px,width*(.15+1.7*b.r)-d);
    float bare=ease(.0042+px*.5,.0008,d+.005*(b.g-.42))*ease(.12,.5,strain)*ease(.36,.46,a.r);
    float craze=ease(.05,0.,d)*strain;
    colour*=1.-.12*craze;coat*=1.-.75*craze;rough+=.16*craze;
    // Light lacquer lies on a light primer, dark cracks all over a white cab look drawn with a pen.
    vec3 ground_coat=mix(mix(vec3(.17,.17,.168),colour,.25),vec3(.43,.42,.40),ease(.3,.65,dot(colour,vec3(.3,.6,.1))));
    colour=mix(colour,ground_coat*(.75+.5*b.r),flake);
    colour=mix(colour,vec3(.42,.42,.43)*(.6+.8*c.r),bare);
    rough=mix(mix(rough,.72,flake),.38,bare);metal=mix(mix(metal,0.,flake),.82,bare);coat*=(1.-flake)*(1.-bare);
    shade*=1.-.20*ease(.03,0.,d)*strain;
    // Scratches, dust and rubber where the sheet was pressed on the concrete.
    float touch=ease(.27,.13,p.z-brow.x)*ease(.05,.25,lost);
    float flank=ease(1.12,1.2,abs(p.x))*ease(.06,.2,lost)*(1.-ease(.44,.5,lost));
    touch=max(touch,flank);
    float scratch=ease(.56,.66,texture(noise,vec2(dot(p.xz,vec2(.41,.31)),p.y*8.3)).g)*ease(.4,.58,a.g);
    float powder=ease(.42,.74,a.r*.55+b.g*.45);
    colour=mix(colour,vec3(.30,.30,.29),touch*scratch*.6);
    colour=mix(colour,vec3(.33,.31,.27),touch*powder*.34*(1.-.7*weather.x));
    colour=mix(colour,vec3(.03),touch*ease(.56,.7,mottle(noise,w,p*.71+vec3(.9,.2,.4)).g)*.7);
    float worn=touch*max(powder*.7,scratch);
    rough=mix(rough,.8,worn);metal*=1.-worn;coat*=1.-worn;
}
