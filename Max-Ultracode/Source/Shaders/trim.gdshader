shader_type spatial;
// Upholstery and mouldings. Grain projected in local metres rather than scaled to the bounding box.
uniform sampler2D hide_tex:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D hide_nr:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D speck:repeat_enable,filter_linear_mipmap;
uniform vec4 spec=vec4(.49,.05,.28,4.0); // rough, metal, normal strength, repeat per metre
uniform float pattern=0.;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_haze;
varying vec3 local;
varying vec3 axis;
uniform sampler2D sun_trim : filter_nearest, repeat_disable;
uniform vec2 trim_scale=vec2(0.);
uniform vec3 trim_eye;
uniform mat3 trim_frame;
varying vec3 through;
varying float direct;
// Bare hands. x is how far the fingers have let go of the rim, y the side of the body.
instance uniform vec2 grasp=vec2(0.,1.);
// Turn of the forearm against the palm, a quaternion in the frame of the hand.
instance uniform vec4 wrist=vec4(0.,0.,0.,1.);
vec3 bent(vec4 q,vec3 v){return v+2.*cross(q.xyz,cross(q.xyz,v)+q.w*v);}
const vec4 joints[5]={vec4(6.,43.,13.,30.6),vec4(19.,45.,26.,26.4),vec4(28.,42.,33.6,21.7),vec4(33.,34.,37.4,14.9),vec4(-3.,53.,-22.8,30.6)};
void swing(inout vec3 p,inout vec3 n,vec2 pivot,float turn){
    float c=cos(turn),s=sin(turn);
    p.xz-=pivot;
    p=vec3(p.x*c+p.z*s,p.y,p.z*c-p.x*s);
    n=vec3(n.x*c+n.z*s,n.y,n.z*c-n.x*s);
    p.xz+=pivot;
}
void vertex(){
    local=VERTEX;axis=NORMAL;
    if(pattern>14.5){
        vec3 carpus=vec3(.016*grasp.y,-.090,.068);
        float along=dot(VERTEX-carpus,vec3(-.10790326*grasp.y,-.8882037,.44659957));
        float part=smoothstep(-.018,.026,along);
        if(part>0.){
            vec4 q=normalize(mix(vec4(0.,0.,0.,1.),wrist,part));
            VERTEX=carpus+bent(q,VERTEX-carpus);
            NORMAL=bent(q,NORMAL);
        }
    }
    if(pattern>14.5&&UV.x>.5&&grasp.x>.001){
        vec4 j=joints[int(UV.x-.5)]*.001;
        float side=grasp.y,thumb=step(4.5,UV.x);
        j.xz*=side;
        float open=grasp.x*side*mix(-1.,.62,thumb);
        swing(VERTEX,NORMAL,j.zw,open*.52*clamp(UV.y-1.,0.,1.));
        swing(VERTEX,NORMAL,j.xy,open*.47*clamp(UV.y,0.,1.));
    }
    through=transpose(trim_frame)*((MODEL_MATRIX*vec4(VERTEX,1.)).xyz-trim_eye);
}
float compare_depth(ivec2 cell,float receiver){
    vec3 part=round(texelFetch(sun_trim,cell,0).rgb*32.)-1.;
    float z=dot(part,vec3(1024.,32.,1.))/4096.;
    return step(0.,part.b)*smoothstep(.0009,.0038,receiver-z);
}
float window_mask(vec3 normal){
    if(trim_scale.x<.001)return 1.;
    vec2 uv=vec2(through.x,-through.y)*(1./trim_scale.x)+.5;
    if(min(min(uv.x,uv.y),min(1.-uv.x,1.-uv.y))<.007)return .068;
    vec2 grid=uv*trim_scale.y-.5;
    ivec2 address=ivec2(floor(grid+.5));
    vec2 d=grid-vec2(address);
    float obscured=0.;
    float footprint=trim_scale.x/trim_scale.y;
    float grazing=abs(dot(trim_frame[2],normal));
    float bias=.00016+footprint*min(4.5,1.18*sqrt(max(0.,1.-grazing*grazing))/max(.05,grazing));
    for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){
        vec2 shift=vec2(float(x),float(y))-d;
        vec2 weight=1.5-abs(shift);
        obscured+=compare_depth(address+ivec2(x,y),-through.z-bias)*weight.x*weight.y;
    }
    float total=(2.5-abs(d.x))*(2.5-abs(d.y));
    return clamp(1.-.983*obscured/total,.017,1.);
}
void fragment(){
    direct=window_mask(mat3(INV_VIEW_MATRIX)*NORMAL);
    vec3 n=abs(axis);
    vec2 uv= n.x>=n.y && n.x>=n.z?local.zy : n.y>=n.z?local.xz:local.xy;
    if(UV2.x>.95 && pattern>3.5)uv=UV;
    uv*=spec.w;
    vec3 dots=texture(speck,uv*.73).rgb;
    vec3 wide=texture(speck,uv*.26).rgb;
    vec3 sheet=texture(hide_tex,uv).rgb;
    float surface=sheet.r;
    vec3 nh=texture(hide_nr,uv).rgb;
    vec3 rgb=pow(COLOR.rgb,vec3(2.2));
    float tone=.84+.26*surface+.085*(wide.z-.5);
    float dust=smoothstep(.75,.97,dots.r+wide.z*.12)*(.24+.76*max(axis.y,0.));
    float scratch=smoothstep(.87,.982,texture(speck,uv*vec2(.093,2.4)).g)*smoothstep(.42,.61,wide.r);
    vec2 h=(nh.rg-.5)*2.;
    float relief=0.;
    if(pattern>14.5){
        // Skin. The hide scan at a tenth of its size gives the lattice of fine lines and pores.
        float nail=UV2.x,crease=UV2.y;
        vec3 pore=texture(speck,uv*2.9).rgb;
        vec3 patchy=texture(speck,uv*.083).rgb;
        float cell=dot(sheet,vec3(.333));
        tone=mix(.885+.22*cell+.06*(pore.g-.5),1.,nail);
        rgb*=mix(vec3(1.),vec3(1.055,.965,.952),(patchy.r-.45)*2.2*(1.-nail));
        rgb*=1.-.12*crease;
        h=mix(h*(1.-.35*crease)+(pore.rg-.5)*.36,vec2(0.),nail*.94);
        relief=(cell*.24+pore.b*.09)*(1.-nail);
        dust=scratch=0.;
    }else if(pattern>13.5){
        vec2 pitch=uv*vec2(13.4,14.4);
        vec2 warp=abs(fract(pitch)-.5);
        vec2 size=fwidth(pitch)*.52+vec2(.0002);
        vec2 bars=smoothstep(.193-size,.193+size,warp);
        vec2 rim=vec2(1.)-smoothstep(.012-size,.012+size,abs(warp-.091));
        float twill=sin(uv.x*4121.+uv.y*3894.)*(1.-smoothstep(.00046,.0018,length(fwidth(uv))));
        if(UV2.y>.55){
            vec3 yarn=mix(vec3(.403,.22,.102),vec3(.132,.065,.037),bars.x);
            yarn=mix(yarn,vec3(.456,.134,.043),bars.y*.495);
            rgb=mix(yarn,vec3(.69,.561,.39),max(rim.x,rim.y)*.86);
        }else{
            float bar=bars.x+rim.x;
            rgb=mix(rgb,vec3(.049,.064,.091),min(1.,bar)*(.52+.17*step(UV2.y,.095)));
        }
        h=(dots.zy-.5)*1.6;
        tone=.89+.23*wide.z+.081*twill;
        relief=dots.z*.35;
    }else if(pattern>12.5){
        float fibre=dot(sheet,vec3(.2126,.7152,.0722));
        tone=mix(.26,1.8,pow(fibre,.471));
        h=dots.zy-.5;
        relief=fibre*2.;
        rgb*=1.17+.341*(wide.y-.5);
    }else if(pattern>11.5){
        vec2 hex=uv*vec2(276.,318.);
        float fade=1.-smoothstep(.475,1.3,max(fwidth(hex).x,fwidth(hex).y));
        hex.x+=.5*mod(floor(hex.y),2.);
        vec2 radial=fract(hex)-.5;
        float d=length(radial);
        float hole=1.-smoothstep(.241,.368,d);
        h=radial*fade*hole*3.89+(dots.xy-.5)*.49;
        relief=d*.61*fade;
        tone=mix(.69,1.13-hole*.992,fade)*(.79+.49*dots.b);
    }else if(pattern>10.5){
        rgb*=texture(hide_tex,UV).rgb;
        tone=.881+.093*dots.b+.084*wide.r;
        h=dots.xy-.5;
        relief=dots.g*.251;
    }else if(pattern>8.5){
        rgb*=pattern>9.5?sheet*vec3(1.09,1.44,1.915):sheet*vec3(2.31,1.94,1.74);
        tone=.89+.207*dots.b+.175*(wide.y-.5);
        h=dots.xy-.5;
        relief=pattern>9.5?surface*.38:sqrt(surface)*.98;
    }else if(pattern>7.5){
        rgb*=mix(vec3(.197),sheet*vec3(3.35,5.24,7.15),.786);
        tone=.96+.14*wide.z;
        h=dots.xy-.5;
        relief=surface*.26;
    }else if(pattern>6.5){
        rgb*=sheet*1.83;
        tone=.92+.18*wide.x;
        h=dots.xy-.5;
        relief=clamp(surface,.18,.72)*.66;
    }else if(pattern>4.5){
        float grain=sqrt(max(.0,dot(sheet,vec3(.4,.5,.1))));
        if(pattern>5.5)rgb*=sheet*vec3(.914,1.,1.126);
        else rgb*=clamp(.318+4.57*grain,.57,1.517);
        tone=.897+.196*dots.b+.107*(wide.y-.5);
        h=h*2.7+.3*(dots.rg-.5);
        relief=grain*1.77;
    }else if(pattern>3.5){
        vec2 bound=uv*90.;
        bound.x+=.5*mod(floor(bound.y),2.);
        float d=length(fract(bound)-.5);
        float contrast=1.-smoothstep(.21,.89,max(fwidth(bound).x,fwidth(bound).y));
        float hole=1.-smoothstep(.1,.22,d);
        tone*=1.-hole*.57*contrast+.36*(wide.y-.5)+.39*(dots.r-.5);
        h+=(fract(bound)-.5)*.81*contrast*hole;
    }else if(pattern>2.5){
        float fine=sin(uv.y*632.);
        tone=mix(.92+.04*fine,.73+wide.z*.39+.067*sin(uv.y*69.+wide.z*7.),.56);
        h=(vec2(dots.g,wide.r*1.7)-.5);
    }else if(pattern>1.5){
        float weave=sin(uv.x*141.+uv.y*154.)*sin(uv.y*261.-uv.x*17.);
        tone=.89+smoothstep(-.8,.85,weave)*.13+.23*(dots.z-.49);
        h=mix(h,dots.xy-.5,.75);
    }else if(pattern>.5){
        tone=.84+.29*dots.z+.087*(wide.g-.5);
        h=(dots.rg-.5)*1.3;
    }
    ALBEDO=rgb*tone+(dust*.0032+scratch*.009)*vec3(1.,.924,.85);
    METALLIC=spec.g;
    ROUGHNESS=clamp(spec.r+.16*(nh.b-.52)+.18*(dots.y-.5)-scratch*.075,.11,.99);
    SPECULAR=.358;
    if(pattern>14.5){
        // A thin film of oil on the knuckles, dry in the creases, polished keratin on the nail.
        float film=texture(speck,uv*.19).g;
        ROUGHNESS=mix(clamp(.43+.17*(film-.45)+.14*UV2.y+.10*(nh.b-.5),.3,.72),.2,UV2.x);
        SPECULAR=mix(.36,.47,UV2.x);
    }
    // Local relief perturbs the reflected cabin light even at a glancing view.
    vec3 px=dFdx(VERTEX),py=dFdy(VERTEX);
    vec2 ux=dFdx(uv),uy=dFdy(uv);
    vec3 xv=cross(py,NORMAL),yv=cross(NORMAL,px);
    vec3 tangent=xv*ux.x+yv*uy.x;
    vec3 bitangent=xv*ux.y+yv*uy.y;
    float scale=inversesqrt(max(1.e-19,max(dot(tangent,tangent),dot(bitangent,bitangent))));
    vec3 gradient=dFdx(relief)*xv+dFdy(relief)*yv;
    float strength=pattern>14.5?.9*min(3.,.00124/max(.000001,length(px)+length(py))):min(6.,.00124/max(.000001,length(px)+length(py)));
    NORMAL=normalize(NORMAL+spec.b*(h.x*tangent-h.y*bitangent)*scale-
        .93*strength*gradient*inversesqrt(max(1.e-18,dot(px,px)+dot(py,py))));
    if(pattern<.5) ALBEDO*=.71+.28*wide.z+.29*dots.r;
    float seen=1.-max(km_motion.z,km_weather.z);
    float transfer=COLOR.a;
    ALBEDO*=.51+.49*transfer;
    // Under a clear sky the open dome tints the cab blue. Inside, the light comes through the windows
    // from the road and the haze, and the camera is balanced for it.
    float cast=clamp((km_haze.b/max(km_haze.r,.001)-1.)*1.25,0.,1.)*seen;
    ALBEDO*=mix(vec3(1.),vec3(1.2,1.,.8),cast);
    AO=.079+.865*transfer;
    AO_LIGHT_AFFECT=.16;
    EMISSION=ALBEDO*(.009+.05*seen);
}
// A GGX lobe receives the small-scale cab shadow as well as the shadow
// of buildings, passing trees and gantries. Preserve the diffuse cabin fill.
void light(){
    float ndl=clamp(dot(NORMAL,LIGHT),0.,1.);
    float ndv=clamp(dot(NORMAL,VIEW),.001,1.);
    vec3 h=normalize(LIGHT+VIEW);
    float ndh=clamp(dot(NORMAL,h),.001,.99999);
    float vdh=clamp(dot(VIEW,h),0.,1.);
    float a=ROUGHNESS*ROUGHNESS;
    float a2=max(.0006,a*a);
    float q=ndh*ndh*(a2-1.)+1.;
    float D=a2/(3.14159265*q*q);
    float vis=.5/max(.001,ndl*sqrt(ndv*(ndv-ndv*a2)+a2)+ndv*sqrt(ndl*(ndl-ndl*a2)+a2));
    vec3 f0=mix(vec3(.0294),ALBEDO,METALLIC);
    vec3 fresnel=mix(f0,vec3(1.),pow(1.-vdh,5.));
    float aperture=LIGHT_IS_DIRECTIONAL?direct:1.;
    vec3 source=ATTENUATION*LIGHT_COLOR*ndl*aperture;
    if(pattern>14.5){
        // Red light travels furthest under the skin and carries over the edge of the shadow.
        float raw=dot(NORMAL,LIGHT);
        vec3 reach=vec3(.36,.15,.085);
        vec3 soft=clamp((raw+reach)/(1.+reach),0.,1.);
        soft*=mix(soft,vec3(1.),.35);
        float thin=pow(clamp(dot(VIEW,-LIGHT),0.,1.),3.)*(1.-abs(raw));
        DIFFUSE_LIGHT+=ATTENUATION*LIGHT_COLOR*(soft*mix(vec3(aperture),vec3(1.,.6,.5),.06)*max(aperture,.05)+vec3(.21,.045,.02)*thin*aperture)*(1.-fresnel)*.31830988;
    }else DIFFUSE_LIGHT+=source*(1.-fresnel)*(1.-METALLIC)*.31830988;
    SPECULAR_LIGHT+=source*fresnel*D*vis*SPECULAR_AMOUNT;
}
