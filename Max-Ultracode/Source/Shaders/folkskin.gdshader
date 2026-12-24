shader_type spatial;
render_mode cull_back;
// Кожа лица с рассеянием света под поверхностью и живые глаза с влажным бликом.
#include "res://Shaders/folk.gdshaderinc"
uniform sampler2D paint:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump:repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
varying float globe;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;globe=COLOR.g;
    presence=IN_SHADOW_PASS?1.:dissolve(MODEL_MATRIX,CAMERA_POSITION_WORLD);
}
void fragment(){
    if(gone(presence,FRAGCOORD.xy,TIME))discard;
    vec4 c=texture(paint,UV),b=texture(bump,UV);
    vec2 n=b.xy*2.-1.;
    float px=length(fwidth(world)),near=1.-smoothstep(.0005,.0022,px);
    float ball=step(.5,globe);
    if(near>.01&&ball<.5){
        vec3 w=texture(noise_tex,UV*vec2(4.,3.)*19.).rgb,v=texture(noise_tex,UV*vec2(4.,3.)*47.).rgb;
        n+=(vec2(w.r-w.g,w.b-w.g)*.10+vec2(v.g-v.r,v.b-v.r)*.13)*near;
    }
    float z=sqrt(max(.04,1.-dot(n,n)));
    vec3 N=mix(normalize(TANGENT*n.x+BINORMAL*n.y+NORMAL*z),NORMAL,ball);
    N=normalize(N);
    vec3 wn=mat3(INV_VIEW_MATRIX)*N;
    float wet=km_weather.x*.5*smoothstep(-.2,.6,wn.y);
    // В складках и под подбородком свет приходит сквозь кожу и краснеет
    ALBEDO=c.rgb*vec3(.82,.81,.80)*(1.-.10*wet)*mix(vec3(1.16,.96,.88),vec3(1.),mix(smoothstep(.25,.95,b.z),1.,ball));NORMAL=N;
    // Верхнее веко затеняет глазное яблоко
    float lid=ball*smoothstep(.15,.75,wn.y);
    ALBEDO*=1.-.55*lid;
    float fur=smoothstep(.69,.76,b.w);                                                      // под волосами нет кожного отражения неба
    ROUGHNESS=mix(b.w-.22*wet,.10,ball);SPECULAR=mix(.42*(1.-.78*fur),.22,ball);
    AO=mix(b.z,.42,ball);AO_LIGHT_AFFECT=.32;
}
void light(){
    float ball=step(.5,globe);
    float nl=dot(NORMAL,LIGHT);
    // Красный свет проходит под кожей дальше зелёного и синего
    float fur=smoothstep(.69,.76,ROUGHNESS)*(1.-ball);                                    // кожа под волосами и щетиной не светится
    vec3 w=vec3(.36,.13,.075)*(1.-ball)*(1.-.85*fur);
    vec3 d=clamp((nl+w)/((1.+w)*(1.+w)),0.,1.);
    vec3 glow=vec3(.42,.10,.05)*pow(clamp(-dot(VIEW,normalize(LIGHT+NORMAL*.45)),0.,1.),3.)*.35*(1.-ball)*(1.-fur);
    DIFFUSE_LIGHT+=(d+glow)*ATTENUATION*LIGHT_COLOR/PI;
    vec3 h=normalize(LIGHT+VIEW);float nh=clamp(dot(NORMAL,h),0.,1.),nv=clamp(dot(NORMAL,VIEW),.001,1.),lh=clamp(dot(LIGHT,h),0.,1.);
    float c=clamp(nl,0.,1.);
    if(c>0.){
        float a=ROUGHNESS*ROUGHNESS,a2=a*a,q=nh*nh*(a2-1.)+1.,D=a2/(PI*q*q);
        float a3=min(1.,ROUGHNESS*1.55);a3*=a3;a3*=a3;float q2=nh*nh*(a3-1.)+1.,D2=a3/(PI*q2*q2);
        float F=.028+.972*pow(1.-lh,5.);float V=.25/max(.08,mix(c*nv,1.,.25));
        SPECULAR_LIGHT+=mix(D*.45+D2*.55,D*3.2,ball)*F*V*c*ATTENUATION*LIGHT_COLOR*SPECULAR_AMOUNT;
    }
}
