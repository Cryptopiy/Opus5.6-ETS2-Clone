shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://Shaders/returnbeam.gdshaderinc"
#include "res://Shaders/fleetdent.gdshaderinc"
global uniform vec4 km_lamps;
global uniform vec4 km_front;
global uniform vec4 km_weather;
global uniform vec4 km_motion;
instance uniform vec4 liver:instance_index(0)=vec4(.8,.82,.83,0.);
instance uniform vec4 motion:instance_index(1)=vec4(0.,0.,0.,-1.);
instance uniform vec4 springs:instance_index(2)=vec4(0.);
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
uniform sampler2D sidewall:filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D spray:filter_linear_mipmap,repeat_enable;
uniform sampler2D dirt:filter_linear_mipmap,repeat_enable;
uniform sampler2D prowl:filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D patrons:source_color,filter_linear_mipmap,repeat_disable;
uniform sampler2D ink:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D freight:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D bloom_steel:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 local;
varying vec3 axes;
varying flat float role;
varying flat float service;
varying flat float running;
varying vec2 tile;
void vertex(){
    local=VERTEX;
    axes=NORMAL;
    float code=floor(UV2.x+.0001);
    tile=UV;
    service=code>=20.?0.:floor(UV2.y+.5);
    running=0.;
    if(code>=20.){
        float series=floor(code*.05);
        code-=20.*series;
        float r=fract(UV2.x);
        vec2 hub=vec2(r,UV2.y);
        vec2 a=vec2(cos(motion.x),sin(motion.x));
        mat2 spin=mat2(a,vec2(-a.y,a.x));
        vec2 u=(VERTEX.yz-hub)/max(r,.1);
        if(series<5.5)VERTEX.yz=hub+spin*(VERTEX.yz-hub);
        float back=hub.y>5.?clamp((hub.y-7.342)*.373,0.,1.):step(0.,hub.y);
        vec2 mount=mix(springs.xy,springs.zw,back);
        float lift=VERTEX.x<0.?mount.x:mount.y;
        if(code==5.||(code==3.&&series>=2.)){
            running=series;
            tile=.5-vec2(sign(VERTEX.x),1.)*u.yx*.479;
            VERTEX.y=max(VERTEX.y,r>.39?.012:.009);
        }
        VERTEX.y+=lift;
        if(series<5.5)NORMAL.yz=spin*NORMAL.yz;
        lost=0.;
        // The axle goes with the floor it hangs on.
        if(dent.w>.02)VERTEX+=shoved(vec3(sign(VERTEX.x)*.78,.45,hub.y))*vec3(.35,0.,.86);
    }else{
        lost=hurting(VERTEX);
        if(lost>0.){
            VERTEX=pressed(VERTEX,normalize(NORMAL),false);
            // The plate is one stiff piece and stays in front of its bent holder.
            if(abs(code-9.)<.1)VERTEX-=pushing()*.022*lost;
        }
    }
    if(abs(code-9.)<.1)tile=tile*vec2(.249,.124)+vec2(.0005)+vec2(mod(liver.w,4.)*.25,floor(liver.w*.25)*.125);
    role=code;
}
vec4 livery(vec2 here,vec2 span,float key){
    vec2 uv=here/span+.5;
    vec2 start=vec2(mod(key,4.),floor(key*.25))*.25;
    vec2 p=start+.25*clamp(uv,vec2(.007),vec2(.993));
    vec4 mark=textureGrad(freight,p,dFdx(uv)*.25,dFdy(uv)*.25);
    mark.a*=1.-step(.50,max(abs(uv.x-.5),abs(uv.y-.5)));
    return mark;
}
void fragment(){
    vec3 srgb=COLOR.rgb;
    vec3 base=pow(srgb,vec3(2.2));
    vec3 w=pow(abs(axes),vec3(4.0));
    vec2 uv=(w.x*local.zy+w.y*local.xz+w.z*local.xy)/max(.001,dot(vec3(1.),w));
    vec3 n=texture(noise_tex,uv*.87+vec2(liver.w*.0397,.0132)).rgb;
    vec3 grit=texture(noise_tex,uv*4.29).rgb;
    float stain=clamp(1.02-local.y*1.41+(n.g+grit.r-1.)*.39,0.,1.);
    float wet=km_weather.x;
    float splatter=smoothstep(.57,.91,grit.g*.6+n.r*.55);
    float grime=stain*(.045+.125*n.g+.25*splatter)*(1.-wet*.59);
    float coat=0.;
    float rough=.64;
    float metal=.07;
    vec3 emit=vec3(0.);
    int part=int(role);
    if(part==1||part==2){
        base*=part==1?pow(liver.rgb,vec3(2.2)):vec3(1.);
        metal=part==1?.39:.22; coat=.86;
        rough=.167+grit.r*.073;
    }else if(part==3){
        rough=.236; metal=.78; coat=.31;
        if(running>1.5){
            float radius=length(tile-.5)*2.0877;
            float groove=sin(radius*488.)*.037+sin(radius*916.)*.093;
            groove*=1.-smoothstep(.002,.011,fwidth(radius));
            base*=.721+.128*grit.b+.181*n.g+groove;
            rough+=.113+.15*grit.r+groove*.4;
            coat=.046;
            grime+=.043*n.r;
        }
    }else if(part==4){
        rough=.139;metal=.43;coat=.71;
        grime*=.24;
    }else if(part==5){
        rough=.75+grit.g*.081;
        base*=.87+grit.r*.28;
        grime*=.33;
        if(running>3.5){
            vec3 stamp=texture(prowl,tile).rgb;
            vec2 q=tile-.5;
            float radius=length(q)*2.0877;
            float angle=atan(q.y,q.x);
            float tooth=abs(fract(angle*13.369+.663*radius)-.5);
            float margin=1.-smoothstep(.049,.139,tooth);
            float strength=smoothstep(.71,.79,radius)*(1.-smoothstep(.96,.996,radius));
            vec2 bend=stamp.xy-.498;
            vec2 xy=vec2(bend.y,-sign(local.x)*bend.x);
            vec2 a=vec2(cos(motion.x),sin(motion.x));
            xy=mat2(a,vec2(-a.y,a.x))*xy;
            float shade=(stamp.b-.263)*strength;
            float tread=smoothstep(.909,.964,radius)*margin*(1.-smoothstep(.017,.077,fwidth(angle)));
            NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*vec3(0.,xy)*strength*1.973);
            float salt=texture(dirt,tile+vec2(liver.w*.171)).r;
            base*=.831+.29*grit.b+shade*.941-.741*tread;
            base+=vec3(.041,.032,.024)*(.071+.139*salt);
            grime=(.011+.039*salt+.019*grit.g)*(1.-wet*.44);
            rough=.702+.122*grit.g-.285*shade+.044*salt;
            metal=.021;coat=.019;
            rough+=.091*tread;
        }else if(running>.5){
            vec3 channel=running<1.5?vec3(1.,0.,0.):running<2.5?vec3(0.,1.,0.):vec3(0.,0.,1.);
            float mark=dot(texture(sidewall,tile).rgb,channel)-.1529;
            float radius=length(tile-.5)*2.0877;
            float rim=smoothstep(.525,.754,radius)*(1.-smoothstep(.891,.983,radius));
            vec2 q=tile-.5;
            float angle=atan(q.y,q.x);
            float tooth=abs(fract(angle*12.7324+2.6*radius)-.5);
            float edge=(1.-smoothstep(.036,.086,tooth))*smoothstep(.91,.967,radius)*(1.-smoothstep(.04,.18,fwidth(angle)));
            float path=texture(spray,tile*1.194).r;
            float wake=texture(dirt,tile+vec2(.127*liver.w)).g;
            float wash=sqrt(max(0.,path))*.183+.072*wake;
            float raised=mark*rim;
            float seam=sin(radius*301.);
            base*=.706+.779*raised+.128*seam*rim-.461*edge;
            base+=vec3(.039,.032,.025)*(wash+.021*grit.b);
            grime=.008+.334*wash+.013*grit.r;
            metal=.019;coat=.092;
            rough=.717+.17*grit.r-.327*raised+.066*seam*rim;
        }
    }else if(part==6||part==7||part==8||part==11){
        metal=.31;rough=.176;coat=.53;
        float on=step(-.5,motion.w);
        float beam=max(0.,motion.w);
        float brightness=part==6?.18+beam*5.45 : part==11?.92+beam*1.95 : part==7?.196+beam*1.01+motion.y*3.86 :
            (abs(motion.z)>1.5||local.x*motion.z>.12?4.7:0.);
        emit=base*(brightness*on);
        grime*=.49;
    }else if(part==9||part==10){
        vec4 decal;
        if(service>9.5)decal=texture(freight,tile);
        else decal=texture(ink,tile);
        if(decal.a<.43)discard;
        base=decal.rgb*base;
        metal=.13;rough=.40;
        emit=base*(service>.5?.005:.024+km_weather.z*.022);
    }else if(part==17){
        // Expanded aluminium behind the cooling ducts. Filter the perforations
        // over their projected footprint to avoid moire on approaching vehicles.
        vec2 cell=local.xy*vec2(16.1,24.5);
        vec2 stepv=vec2(1.,1.73205);
        vec2 a=mod(cell,stepv)-.5*stepv;
        vec2 b=mod(cell+.5*stepv,stepv)-.5*stepv;
        vec2 v=abs(dot(a,a)<dot(b,b)?a:b);
        float hex=max(v.x,dot(v,vec2(.5,.866025)));
        float span=length(fwidth(cell));
        float wire=smoothstep(.417,.47,hex);
        float shine=wire*(1.-smoothstep(.41,.5,hex))*(v.y+.16);
        float resolve=1.-smoothstep(.13,.74,span);
        base=vec3(.006,.007,.008)*(.63+.561*n.g)+vec3(.029,.031,.034)*mix(.21,wire,resolve)+vec3(.131)*shine*resolve;
        metal=.243;rough=.784; coat=.008;grime*=.191;
    }else if(part==18){
        rough=.274;metal=.164;coat=.811;
        emit=base*(.39+max(.0,motion.w)*2.41)*step(-.5,motion.w);
        grime*=.714;
    }else if(part==19){
        rough=.125+n.g*.059;metal=.733;coat=.94;
        grime*=.417;
    }else if(part==12){
        float seed=fract(liver.w*.38197);
        bool shade=seed>.718;
        vec2 face=vec2((local.z-5.3575)*-sign(local.x),2.602-local.y);
        vec3 crimson=vec3(.373,.028,.021);
        vec3 bottle=vec3(.016,.09,.07);
        base=shade?bottle:seed>.401?crimson:vec3(.41,.049,.043);
        if(seed<.117)base=vec3(.032,.068,.114);
        vec4 flash=livery(face+vec2(2.07,.06),vec2(5.418,1.805),0.);
        vec4 badge=livery(face-vec2(3.622,-.051),vec2(2.806,1.028),1.);
        base=mix(base,flash.rgb,.91*flash.a);
        base=mix(base,badge.rgb,.916*badge.a);
        vec3 crinkle=texture(noise_tex,vec2(face.x*2.83,face.y*.441)).rgb;
        float weld=abs(fract((local.z-.1)*.745)-.5);
        float filter_seam=1.-smoothstep(.007,.042,fwidth(local.z));
        float seam=(1.-smoothstep(.007,.014,weld))*filter_seam;
        float pleat=cos(local.z*10.786+crinkle.g*.53+face.y*.53);
        float lap=cos(local.z*28.5+face.y*.356+n.r*.41);
        rough=.441+pleat*.053+.057*n.g;
        base*=.859+pleat*.039+lap*.023+grit.r*.116+crinkle.b*.114-.147*seam;
        float low=1.-smoothstep(1.379,2.184,local.y+.231*crinkle.r);
        grime+=low*(.039+.107*n.g+.071*grit.b);
        metal=.031;coat=.254;
    }else if(part==16){
        rough=.414;
        metal=.09;
        coat=.064;
    }else if(part==15){
        // Large vinyl-backed doors are brushed and lightly battered.
        vec2 contact=vec2(mix(local.x,local.z,abs(axes.x)),local.y);
        float wash=texture(noise_tex,contact*vec2(4.78,.361)).g;
        float trails=smoothstep(.662,.89,wash*.76+n.b*.426);
        base*=.774+n.g*.125+grit.r*.082-.197*trails;
        rough=.482+.114*grit.b+.055*trails;
        if(abs(axes.x)>.9&&local.y>1.17){
            vec3 run=texture(noise_tex,local.zy*vec2(6.364,.426)).rgb;
            float spot=texture(spray,local.zy*vec2(.86,-.526)).r;
            float low=1.-smoothstep(1.176,2.284,local.y+.216*run.r);
            base*=.858+.142*run.r+.087*n.g;
            rough-=.158-.045*run.b;
            grime+=low*(.017+.123*run.r+.269*spot);
            if(service==4.){
                float filter_y=clamp(.5*fwidth(local.y),.002,.049);
                float belt=1.-smoothstep(.049-filter_y,.049+filter_y,abs(local.y-2.988));
                base=mix(base,vec3(.319,.025,.023),belt);
            }
        }
        metal=.071;
        coat=.036;
        grime+=.37*smoothstep(.12,.79,splatter)*max(.0,1.66-local.y*.7);
    }else if(part==14){
        base=texture(patrons,UV).rgb*.72;rough=.81;
    }else if(part==13){
        // Project stencils through the corrugation at constant shipping size.
        bool side=abs(local.x)>1.131&&local.z>-.956&&local.z<10.934;
        vec2 place=side?vec2((local.z-5.014)*-sign(local.x),2.58-local.y):vec2(local.x,-local.y);
        vec2 region=place*vec2(.37,.428)+vec2(.72*liver.w+.293,.013*liver.w);
        vec3 panel=texture(bloom_steel,region+vec2(.044*n.r,.019*n.b)).rgb;
        vec3 drain=texture(dirt,region*vec2(4.139,1.056)).rgb;
        float red=smoothstep(.002,.063,panel.r-panel.b);
        float lip=1.-smoothstep(.134,.477,min(local.y-1.268,3.951-local.y)+.11*grit.r);
        float rust=clamp(red+lip*.514*drain.r,0.,1.);
        float dark=side?.8+.146*axes.x*axes.x:1.;
        base=base*(.69+.211*grit.g)+panel*.441;
        base*=dark*(.861+n.b*.208);
        if(side){
            vec4 cod=livery(place-vec2(-1.412,-.19),vec2(3.42,1.19),3.);
            base=mix(base,cod.rgb,.86*cod.a);
            vec4 stencil=livery(place-vec2(4.757,-.906),vec2(1.057,.51),4.);
            base=mix(base,stencil.rgb,.82*stencil.a);
        }
        base=mix(base,vec3(.127,.049,.021)*(.73+1.052*n.g),rust);
        rough=.453+.16*rust+.08*grit.r;metal=.304-.217*rust;
    }
    if(lost>.004){
        // Folded sheet, worked out for every pixel: the creases stay sharp on large triangles too.
        // The lacquer cracks along them, lamps and glass of the zone are gone.
        vec3 level=normalize(axes);float foot=length(fwidth(local));
        vec3 bent=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*leaning(local,level,clamp(foot*.7,.004,.03),true);
        NORMAL=normalize(mix(NORMAL,normalize(bent),smoothstep(.004,.08,lost)));
        vec3 flake=texture(noise_tex,uv*1.31+.37).rgb;
        float crease=folds(local,false).y,much=smoothstep(.2,.6,lost);
        float bare=smoothstep(.955,.99,crease)*smoothstep(.55,.63,flake.r)*much;
        bare=max(bare,smoothstep(.70,.93,crease)*smoothstep(.655,.70,flake.b*.6+grit.g*.4)*much);
        float drag=0.;
        if(blow.x>2.5){
            // Long marks along the side, rubber and lacquer of the other vehicle in them.
            float wide=texture(noise_tex,vec2(local.z*.23+blow.y*5.,local.y*3.7)).g,thin=texture(noise_tex,vec2(local.z*.61+blow.y*3.,local.y*17.3)).r;
            drag=smoothstep(.50,.60,wide*.6+thin*.4)*smoothstep(.25,.75,lost);
            bare=max(bare*.4,drag*smoothstep(.56,.64,thin));
        }
        if(part==1||part==2){
            base=mix(base,vec3(.052,.054,.058),drag*.62);
            base=mix(base,mix(vec3(.20,.20,.195),vec3(.06,.052,.045),smoothstep(.45,.62,grit.b)),bare*.9);
            base*=1.-.22*lost*smoothstep(.58,.36,flake.g);
            metal=mix(metal,.4,bare);coat*=1.-max(.92*bare,max(.55*drag,.08*lost));rough+=.02*lost+.24*max(bare,drag);
        }else if(part==4||part==6||part==7||part==8||part==11||part==18||part==19){
            float out_=smoothstep(.3,.42,lost+.25*(flake.b-.5));
            base=mix(base,part==4?vec3(.012,.014,.016):vec3(.05,.048,.046),out_);
            emit*=1.-out_;rough=mix(rough,.8,out_);metal*=1.-out_;coat*=1.-out_;
        }else base*=1.-.25*drag;
        grime=mix(grime,.10+.16*flake.b,.45*lost);
    }
    float fill=COLOR.a;
    if(part==10||part==9)fill=1.;
    if(service>.45&&service<4.5&&part!=14&&part!=9&&part!=6&&part!=11){
        vec2 plane=vec2(mix(local.x,local.z,abs(axes.x)),local.y);
        float batch=fract(liver.w*.38197);
        vec2 film=plane*vec2(.57,.356)+vec2(batch,.017);
        vec3 mud=texture(spray,vec2(film.x,.968-min(.991,film.y))).rgb;
        vec3 salt=texture(dirt,plane*vec2(.436,.37)-vec2(.11,batch)).rgb;
        float hit=clamp(1.34-local.y*.787,0.,1.);
        float fly=smoothstep(.63,.99,salt.b+.26*grit.b+.21*mud.g);
        float wear=(.52+.67*batch)*(1.-wet*.51);
        float dust=wear*(.008+.105*hit+.113*(1.-fill)+.043*salt.r+.134*fly);
        dust+=wear*hit*(.37*mud.r+.19*mud.b);
        if(part==3)base*=.814+.121*n.r+.159*salt.g;
        if(part==15||part==3||part==13){
            float along=clamp(1.15-local.y*.411,0.,1.);
            float flake=smoothstep(.58,.88,.482*salt.b+.727*mud.r+.542*grit.g);
            float ooze=(.113*along+.036)*(grit.g+2.81*flake);
            grime+=ooze+along*(.31*mud.b);
            base=mix(base,vec3(.091,.042,.024),(.28+.271*along)*flake);
        }
        if(part==1||part==2){
            base*=.917+grit.r*.073+n.b*.079;
            rough+=.047*salt.r;
        }
        grime+=dust*(part==17?.31:part==18||part==19?.58:1.);
    }
    if(part==1&&(service==0.||service==6.||service==5.)){
        float ax=abs(local.x),z=local.z;
        float strip=local.y-.031*z;
        vec2 face=vec2(mix(local.x,z,abs(axes.x)),local.y);
        vec3 soil=texture(dirt,face*vec2(.516,.594)+vec2(.061*liver.w,0.)).rgb;
        vec3 spatter=texture(spray,face*vec2(.728,-.638)+vec2(.29,.978)).rgb;
        float ash=smoothstep(.087,.475,spatter.r+.207*grit.b);
        float heat=(.741+.62*fract(liver.w*.38197))*(1.-wet*.738);
        float dust=heat*(.021*soil.r+(.12*.61+.061*soil.g+.239*ash)*clamp(1.11-local.y,0.,1.));
        if(service==6.){
            base*=.917+grit.r*.073+n.b*.052;
            coat=.429;
            rough+=.057;
            dust*=1.33;
            float rim=1.-smoothstep(-2.521,-2.433,z);
            float line=1.-smoothstep(.751,.765,local.y+.386*max(0.,z+2.581));
            float rubber=rim*line;
            base=mix(base,vec3(.023,.026,.029)*(.59+.712*grit.b),rubber);
            metal=mix(metal,.024,rubber);
            coat*=1.-.941*rubber;
            rough+=.321*rubber;
        }
        if(service==5.){
            vec3 blue=vec3(.008,.066,.247);
            vec3 lemon=vec3(.81,.914,.063);
            float stripe=0.,block=0.;
            if(z< -1.032&&local.y>.667&&ax<.718){
                float wid=.521+(z+2.214)*.087;
                stripe=1.-smoothstep(wid-.012,wid,ax);
                block=stripe*(1.-smoothstep(-2.141,-2.131,z));
            }
            if(ax>.731&&local.y<1.01){
                float rise=.094*max(0.,-z-1.11);
                float y=strip+rise;
                float field=smoothstep(.417,.428,y)*(1.-smoothstep(.796,.811,y));
                float line=smoothstep(.824,.833,y)*(1.-smoothstep(.861,.867,y));
                float band=smoothstep(-2.033,-2.018,z)*(1.-smoothstep(2.192,2.208,z));
                stripe=max(stripe,max(line,field)*band);
                float col=z-.492*y;
                float cells=max(1.-smoothstep(-1.254,-1.24,col),smoothstep(-.301,-.293,col)*(1.-smoothstep(.387,.397,col)));
                cells=max(cells,smoothstep(.869,.891,col)*(1.-smoothstep(1.447,1.458,col)));
                block=max(block,(max(field*cells,line))*band);
            }
            if(z>2.161){
                float y=local.y;
                float field=smoothstep(.374,.383,y)*(1.-smoothstep(.807,.819,y));
                float cap=smoothstep(.886,.895,y)*(1.-smoothstep(.943,.955,y));
                stripe=max(stripe,max(field,cap));
                float pennant=ax+.682*(y-.619);
                block=max(block,max(cap,field*smoothstep(.381,.393,pennant)*(1.-smoothstep(.612,.623,pennant))));
            }
            base=mix(base,blue,stripe);
            base=mix(base,lemon,block);
            metal=mix(metal,.134,stripe);
            coat=mix(coat,.51,stripe);
            rough+=.055*stripe;
            dust*=.438;
            if(block>.005){
                vec3 pos=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
                vec3 nor=mat3(INV_VIEW_MATRIX)*NORMAL;
                float bounce=sheeting(pos,nor,mat3(INV_VIEW_MATRIX)*VIEW,km_lamps,km_front.xyz);
                emit=block*lemon*(.086+bounce*(.16+.971*max(km_weather.z,km_motion.z)));
            }
        }
        rough+=.061*soil.r;
        grime+=dust;
    }
    grime=clamp(grime,0.,.857);
    AO=.119+.881*fill;
    AO_LIGHT_AFFECT=.29;
    ALBEDO=mix(base,vec3(.119,.093,.074)*(.65+.59*n.r),grime)*(.809+.191*fill);
    METALLIC=metal*(1.-grime);
    SPECULAR=part==17?.082:.413;
    ROUGHNESS=clamp(rough+grime*.36-wet*.061,.088,.93);
    CLEARCOAT=coat;
    CLEARCOAT_ROUGHNESS=part==15?.57:.25;
    if(part==16||part==9){
        vec3 pos=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
        vec3 normal_world=mat3(INV_VIEW_MATRIX)*NORMAL;
        vec3 eye_world=mat3(INV_VIEW_MATRIX)*VIEW;
        float back=sheeting(pos,normal_world,eye_world,km_lamps,km_front.xyz);
        float night=max(km_weather.z,km_motion.z);
        float fade=(.921+.147*grit.b)*(1.-.71*grime);
        float dec=part==9?.358:base.r>base.g*2.7?1.711:1.;
        emit=base*(.012+fade*back*(.137+night*1.243)*dec);
        if(part==9)emit+=base*.059*max(.0,motion.w);
    }
    EMISSION=emit;
}
