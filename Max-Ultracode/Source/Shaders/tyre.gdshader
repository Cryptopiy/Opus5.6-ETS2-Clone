shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
instance uniform vec4 substrate:instance_index(6)=vec4(0.,1.,0.,.51324);
instance uniform vec4 twin:instance_index(7)=vec4(0.,1.,0.,.51324);
uniform sampler2D rubber : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D dirt : filter_linear_mipmap,repeat_enable;
uniform sampler2D fling : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D scoring : filter_linear_mipmap_anisotropic,repeat_enable;
global uniform vec4 km_weather;
varying vec3 loc;
varying vec3 norm;
varying mat3 frame;
varying float pressure;
void vertex(){
    loc=VERTEX-vec3(UV2.y,0.,0.);
    norm=NORMAL;
    frame=MODELVIEW_NORMAL_MATRIX;
    vec4 bed=UV2.y<-.01?twin:substrate;
    vec3 up=normalize(transpose(mat3(MODEL_MATRIX))*bed.xyz);
    float low=-dot(up,loc);
    pressure=smoothstep(.417,.515,low);
    float r=length(loc.zy);
    // Flatten only the loaded part of the footprint. Axial expansion is largest
    // half way down the sidewall and falls to zero at the protected bead.
    float height=max(.0,low-bed.w);
    VERTEX+=up*height;
    float radial=-dot(up,VERTEX-vec3(UV2.y,0.,0.))/max(r,.02);
    float across=sign(loc.x);
    float spread=UV2.x>1.5?.0125:.0095;
    float bulge=smoothstep(.81,1.,radial)*smoothstep(.306,.449,r)*(1.-smoothstep(.46,.529,r));
    VERTEX.x+=spread*across*bulge*clamp((.534-bed.w)*48.,.45,1.44);
    vec3 n=normalize(NORMAL+up*(bulge*(.43-r)*2.21));
    NORMAL=normalize(mix(n,-up,clamp(height*129.,0.,1.)*smoothstep(.38,.93,-dot(n,up))));
}

float ridge(vec2 uv,vec3 channel){return dot(texture(rubber,uv).rgb,channel);}
float tooth(float x,float softness){
    return 1.-smoothstep(.012,.036+softness,abs(fract(x)-.5));
}

void fragment(){
    vec2 side=.5-loc.zy/1.078;
    float r=length(loc.zy);
    float x=loc.x;
    float axial=abs(x);
    float role=UV2.x;
    float half_width=role>1.5?.192:.159;
    float angle=atan(loc.z,loc.y);
    vec3 across=role<.5?vec3(1.,0.,0.):role<1.5?vec3(0.,1.,0.):vec3(0.,0.,1.);
    vec3 radial=normalize(vec3(0.,loc.yz));
    vec3 tangent=vec3(0.,-radial.z,radial.y);
    float hit=smoothstep(.944,.999,abs(norm.x))*(1.-smoothstep(.485,.503,r));
    float wall=smoothstep(.52,.92,abs(norm.x))*(1.-smoothstep(.455,.508,r));
    float crown=smoothstep(.48,.52,r);
    float drive=across.g;
    vec2 tex=.91*loc.zy+vec2(.269*x,-.23*x)+vec2(.117,.14)+UV2.y;
    vec3 grain=texture(dirt,tex*3.897).rgb;
    vec3 grit=texture(dirt,tex*11.639+.63*vec2(x,x)).rgb;
    vec3 spots=texture(dirt,tex*1.04).rgb;
    vec3 gouges=texture(scoring,tex*vec2(1.11,1.48)).rgb;
    float splash=texture(fling,tex*vec2(.836,.92)+.375).r;
    float muck=texture(fling,tex.yx*vec2(-1.177,1.346)+.286).r;
    // Lay the dirt on the circumference in cylindrical coordinates. Projecting
    // a sidewall onto the crown draws long stripes between the wheel shoulders.
    float turn=smoothstep(.467,.517,r);
    vec2 running=vec2(1.307*x,angle*.636619772);
    float stamp=texture(fling,running+.469+UV2.y).r;
    float smudge=texture(fling,running.yx*2.+.221).r;
    splash=mix(splash,stamp,turn);
    muck=mix(muck,smudge,turn);
    grain=mix(grain,texture(dirt,running*3.).rgb,turn);
    grit=mix(grit,texture(dirt,running*7.).rgb,turn);
    float stone=smoothstep(.604,.839,grain.b+.189*(spots.r-.398));
    float spatter=smoothstep(.03,.81,sqrt(splash+.71*muck)*(1.104-.246*turn)+.147*stone);
    float width=fwidth(angle);
    float mark=ridge(side,across)-.1529;
    vec2 stepv=vec2(1./2048.,0.);
    float dy=ridge(side+stepv.yx,across)-ridge(side-stepv.yx,across);
    float dz=ridge(side+stepv.xy,across)-ridge(side-stepv.xy,across);
    float lip=clamp(sqrt(dy*dy+dz*dz),0.,1.);
    float scuff=smoothstep(.063,.438,gouges.b*(.341+.718*spots.r))*(1.-crown);

    // In addition to the geometry of the tread, mould thin cuts into its ribs.
    float pitch=drive>.5?44.:94.;
    float tooth_phase=angle*(pitch*.15915494);
    float fade=1.-smoothstep(.014,.059,width);
    float flare=clamp(fwidth(tooth_phase),.001,.278);
    float z=abs(x)/(half_width-.034);
    float seam=tooth_phase+(x<0.?-1.:1.)*fract(z*(role>1.5?3.:2.5))*.483;
    if(drive>.5){
        float shift=x<-.05?-.342:x>.05?-.532:0.;
        seam=1.*(tooth_phase+shift)+.45+.127*sin(z*8.81)+.059*abs(sin(z*22.2))+.087*z;
    }
    float sipe=tooth(seam,flare)*fade*crown*(.573+.015*drive)*(1.-smoothstep(1.05,1.18,z));
    float shoulder=smoothstep(.468,.491,r)*smoothstep(.85,1.12,z);
    float cut=tooth(tooth_phase*.5-z*.331,flare)*fade*shoulder;
    float groove=(1.-smoothstep(.513,.527,r))*crown;
    float gum=clamp(.05+.37*spots.r+.232*grain.g+.13*grit.b+.123*stone,.0,.78);
    float wet=km_weather.x;
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    vec3 dust=vec3(.084,.071,.058)*(.694+.657*spots.b);
    vec3 body=mix(base,dust,gum*gum*(.914-.257*wet));
    body*=.851+.279*grain.r+.115*(grit.r-.5);
    body*=1.-.618*groove-.243*crown*(1.-smoothstep(.19,.89,dot(radial,norm)));
    body=mix(body,vec3(.227,.192,.147),scuff*.57);
    body*=1.+wall*(mark*.72+.118*lip);
    float clay=clamp(.806*spatter+.211*stone+.32*smoothstep(.599,.89,gouges.r),0.,.917);
    body=mix(body,vec3(.234,.168,.104)*(.66+grain.g*.754),clay*(1.-.45*wet));
    body*=1.-.418*wet+.167*wet*spots.r;
    body*=1.-clamp(sipe*.809+.59*cut,0.,.76);
    float salt=km_weather.y*smoothstep(.44,.759,gum*.674+groove*.647+clay*.37);
    ALBEDO=mix(body,vec3(.464,.478,.478),.84*salt);
    ROUGHNESS=clamp(.584+.207*grain.g+.133*clay-.239*wet-wall*mark*.162+.04*sipe,.279,.913);
    SPECULAR=.264+.157*wet;
    float beads=sin(angle*1157.)*.076*(1.-smoothstep(.0008,.0027,width));
    float streak=sin(r*2977.)*.081*(1.-smoothstep(.0004,.00152,fwidth(r)));
    vec3 raised=vec3(0.,dy,dz)*wall*1.199+radial*streak*wall+tangent*(beads*hit+sign(fract(seam)-.5)*sipe*.69);
    NORMAL=normalize(NORMAL+frame*(raised+(grain-.5)*.181+(grit-.5)*(.173+clay*.27)));
    AO=1.-.49*groove-.237*pressure;
}
