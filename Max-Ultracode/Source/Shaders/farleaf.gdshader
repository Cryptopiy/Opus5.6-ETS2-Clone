shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
// Distant trees: three crossed pictures of the same specimens that stand beside the road.
global uniform vec4 km_motion;
global uniform vec3 km_lens;
global uniform vec4 km_sun;
global uniform vec4 km_weather;
uniform sampler2D cover : source_color,filter_linear_mipmap,repeat_disable;
// Leaf normal in the plane of the picture, openness, number of the clump.
uniform sampler2D needles : filter_linear_mipmap,repeat_disable;
uniform bool whole=false; // no gap around the lens, for the shade that only mirrors see
#include "canopy.gdshaderinc"
#include "forestlight.gdshaderinc"
varying vec3 pos;
#include "sway.gdshaderinc"
#include "crownfade.gdshaderinc"
varying vec3 side;
varying vec3 up;
varying vec3 front;
varying flat float facing;
varying flat float open;
varying flat float veil;
varying flat float slide;
varying flat float genus;
varying flat float lot;
varying flat float notch;
varying flat vec2 body;
varying vec3 heart;
void vertex(){
    vec3 base=MODEL_MATRIX[3].xyz;
    vec3 eye=MAIN_CAM_INV_VIEW_MATRIX[3].xyz;
    vec3 ray=eye-base;
    float d=length(ray);
    ray/=max(d,.0001);
    front=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    up=normalize(MODEL_NORMAL_MATRIX[1]);
    side=cross(up,front);
    float incidence=dot(ray,front);
    facing=abs(incidence);
    slide=sign(incidence);
    float variation=fract(dot(base.xz,vec2(.312,.679)));
    // Always retain a silhouette in the mirrors, wheel reflections and shore pass.
    genus=UV2.y;
    bool leafy=genus>3.5;
    lot=variation*6.283;
    notch=leafy?.21*smoothstep(135.,230.,d):0.;
    float reveal=1.;
    bool near=!whole&&(CAMERA_VISIBLE_LAYERS&8192u)!=0u&&COLOR.a<.625;
    if(near)reveal=leafy?smoothstep(CROWN_PAINT.x,CROWN_PAINT.y,d):smoothstep(82.,129.,d+variation*8.);
    float retire=1.-smoothstep(986.,1284.,d);
    open=(leafy?1.:reveal)*retire;
    veil=leafy?reveal:1.;
    float phase=base.x*.19+base.z*.087+km_motion.x*1.74;
    float gust=sin(phase)+sin(.62*phase+km_motion.x*.45)*.7;
    VERTEX+=deflect(VERTEX,UV2.x,gust,phase);
    if(!leafy){
        VERTEX.xz*=mix(.911,1.,reveal);
        VERTEX.y*=mix(.967,1.,reveal);
    }
    VERTEX.y-=21.*(1.-retire);
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    body=vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz));
    heart=pos-base-up*body.y*8.9;
    UV=panel_uv(UV,COLOR.a);
    if(min(open,veil)<.002||facing<.125&&abs(ray.y)<.86)VERTEX=vec3(0.);
}
// Metres of foliage between a point of an egg-shaped crown and the sun.
float passage(vec3 p,vec3 sun,vec3 radius){
    vec3 a=p/radius,b=sun/radius;
    float bb=dot(b,b),ab=dot(a,b),c=dot(a,a)-1.;
    return (-ab+sqrt(max(0.,ab*ab-bb*min(c,0.))))/bb;
}
// The boughs of a broadleaf crown stand out as uneven lumps with shade in the hollows between
// them, two sizes of a gyroid. xyz is its slope, w falls to zero in the hollows.
// p is a point of the unit egg.
vec4 lumps(vec3 p,float own){
    vec3 w=p*vec3(5.1,5.9,5.1)+own*vec3(1.,1.73,2.31);
    vec3 s=sin(w),c=cos(w);
    vec3 v=w.zxy*1.93+c*.6+2.1,t=sin(v),d=cos(v);
    float high=dot(s,c.yzx)*.66+dot(t,d.yzx)*.42;
    return vec4((c*c.yzx-s*s.zxy)*.66+(d*d.yzx-t*t.zxy).yzx*.42,smoothstep(-.92,.55,high));
}
void fragment(){
    float height=clamp(UV2.x,0.,1.);
    // Nine pictures stand for thousands of trees. Every one is drawn in at other heights and
    // on either side by its own measure, so no outline comes twice.
    vec2 spot=UV;
    if(notch>.001){
        float x=fract(UV.x*9.)-.5,k=height*16.6,s=x<0.?0.:2.4;
        float a=.5+.5*sin(k*.83+lot+s),b=.5+.5*sin(k*1.93+lot*1.7+s*1.6);
        spot.x+=x*notch*(a*a*.62+b*b*.38)/9.;
    }
    vec4 leaf=texture(cover,spot,-.62);
    vec4 fine=texture(needles,spot,-.62);
    float angle=smoothstep(.161,.746,facing);
    float leafy=step(3.5,genus);
    float sparse=smoothstep(2.5,2.9,genus)*(1.-leafy);
    float breakup=clamp(.19+.451*leaf.a+.25*leaf.g+.17*UV2.x,0.,1.);
    float edge=smoothstep(.0,.32,breakup+open-1.);
    // Broadleaf crowns arrive clump by clump while the live boughs leave.
    float arrive=1.-smoothstep(veil*1.16-.18,veil*1.16-.02,fine.a);
    ALPHA=leaf.a*edge*mix(1.,max(arrive,step(.999,veil)),leafy);
    ALPHA_SCISSOR_THRESHOLD=mix(mix(.75,.351,angle)-.097*sparse,mix(.62,.40,angle),leafy)+.18*(1.-open);
    vec2 slope=fine.rg*2.-1.;
    vec3 n=vec3(slope.x*slide,slope.y,sqrt(max(.03,1.-dot(slope,slope))));
    vec3 ray=mat3(INV_VIEW_MATRIX)*VIEW;
    // Light the picture in the frame of the viewer and at the point where his ray meets the
    // egg of the crown. The crossed planes then agree and no fold is visible between them.
    vec3 right=normalize(cross(up,ray)+vec3(1e-5,0.,0.));
    vec3 leafnormal=normalize(right*n.x+up*n.y+cross(right,up)*n.z);
    float girth=mix(3.1,genus<4.5?6.7:genus<5.5?3.9:5.7,leafy)*body.x;
    vec3 span=vec3(girth,7.0*body.y,girth);
    vec3 a=heart/span,b=ray/span;
    float bb=dot(b,b),ab=dot(a,b),cc=dot(a,a)-1.;
    vec3 place=heart+ray*((-ab+sqrt(max(.0,ab*ab-bb*cc)))/bb);
    place/=max(1.,length(place/span));
    vec3 mass=normalize(place/(span*span)+vec3(0.,.010,0.));
    // Without the shade between its boughs a far crown is a clipped ball. The hollows also bite
    // into the outline, shoot by shoot. rim is one where the ray only grazes the egg.
    float seam=1.;
    if(leafy>.5){
        vec4 bough=lumps(place/span,lot);
        seam=bough.w;
        mass=normalize(mass-bough.xyz*.55);
        vec3 graze=a-b*(ab/bb);
        float rim=length(graze);
        if(rim>.55&&notch>.001){
            float most=mix(.70,1.16,lumps(graze/rim,lot).w)+.20*(fine.a-.5);
            ALPHA*=1.-smoothstep(most-.03,most+.03,rim)*notch/.21*smoothstep(.16,.30,height);
        }
    }
    vec3 world=normalize(leafnormal*mix(.80,.78,leafy)+mass*mix(.42,.84,leafy)+km_sun.xyz*.27*leafy);
    NORMAL=normalize(mat3(VIEW_MATRIX)*world);
    float depth=passage(place,km_sun.xyz,span);
    float reach=smoothstep(.05,.80,exp(-depth*.52));
    float wet=km_weather.x;
    vec3 base=leaf.rgb*pow(COLOR.rgb,vec3(1.63));
    // The needles were painted without the shade between the whorls.
    // They were also taken in the cooler green of the first sheets.
    base*=mix(vec3(1.22,1.10,.96)*(.763+.203*height),vec3(1.28,1.28,1.65),leafy);
    float grey=dot(base,vec3(.22,.56,.22));
    vec3 c=mix(base,vec3(.971,1.,1.05)*grey,mix(.116,.06,leafy));
    // Both shadow maps also hold this very tree, and the picture stands in the middle of it.
    // Ask them where the sun leaves the crown, its own shade is in reach already.
    vec3 outside=pos-heart+place+km_sun.xyz*(depth+1.2);
    LIGHT_VERTEX=(VIEW_MATRIX*vec4(outside,1.)).xyz;
    float shade=forestShade(outside,CAMERA_POSITION_WORLD);
    float shelter=mix(.42+.58*height,1.,leafy*.5);
    float snow=km_weather.y*smoothstep(.10,.62,world.y*.72+.38*fine.b+.30*height-.30);
    c*=1.-.20*wet;
    ALBEDO=mix(c,vec3(.56,.61,.69)*(.72+.28*fine.b),snow);
    // The sky reaches needles and leaves alike, only the hollows between the boughs stay dark.
    float air=mix(.26,1.,fine.b)*shelter;
    air=mix(air,mix(.14,1.,fine.b)*shelter*mix(.42,1.,seam),leafy);
    float gap=mix(mix(.45,1.,smoothstep(.10,.70,fine.b)),mix(.16,1.22,smoothstep(.10,.60,fine.b))*mix(.26,1.,seam),leafy);
    float ray_in=mix(.12,1.,reach)*gap*(1.-.86*shade);
    AO=max(.02,air*(1.-.55*shade));
    AO_LIGHT_AFFECT=clamp((1.-ray_in)/max(.02,1.-AO),0.,1.);
    float against=pow(clamp(-dot(ray,km_sun.xyz)*.5+.5,0.,1.),3.);
    vec3 juice=mix(vec3(.62,.72,.42)*ALBEDO*.7,vec3(.98,1.14,.36)*pow(max(c,vec3(1e-4)),vec3(.86))*(.34+.62*against),leafy);
    BACKLIGHT=juice*(1.-snow)*(.55+.45*fine.b);
    ROUGHNESS=.80-.16*wet;
    SPECULAR=.12+.10*wet;
    float day=(1.-km_weather.z)*mix(.30,1.,smoothstep(.06,.42,km_sun.y));
    EMISSION=ALBEDO*vec3(.92,1.,.66)*mix((.12+.12*fine.b)*(.44+.56*shelter),(.10+.11*fine.b)*(.38+.62*shelter)*mix(.42,1.,seam),leafy)*day;
}
