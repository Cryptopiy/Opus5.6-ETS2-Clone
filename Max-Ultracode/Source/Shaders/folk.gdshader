shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,cull_disabled;
// Одежда, обувь, кисти и вещи. Рисунок и рельеф запечены в Tools/claude/folk.
#include "res://Shaders/folk.gdshaderinc"
uniform sampler2D paint:source_color,repeat_disable,filter_linear_mipmap_anisotropic;   // цвет, доля окраски
uniform sampler2D bump:repeat_disable,filter_linear_mipmap_anisotropic;                 // нормаль xy, затенение, шероховатость
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform float metric=2.2;                                                               // метров на весь лист
instance uniform vec4 coat:source_color=vec4(1.);
instance uniform vec4 pants:source_color=vec4(1.);
instance uniform vec4 accent:source_color=vec4(1.);
instance uniform vec4 skin:source_color=vec4(1.);
// Ноги в координатах фигуры: колено и высота бедра, лодыжка и x бедра, z обоих бёдер и рост
instance uniform vec4 knee_r=vec4(0.);
instance uniform vec4 foot_r=vec4(0.);
instance uniform vec4 knee_l=vec4(0.);
instance uniform vec4 foot_l=vec4(0.);
instance uniform vec4 hips=vec4(0.);
instance uniform vec4 leg_size=vec4(.094,.076,.066,0.);   // радиус штанины у бедра, колена, голени
varying flat float dye;
varying flat float shell;                                  // воротник, шарф, обувь: лист с толщиной, изнанка не нужна
// Сечение ноги на высоте y: ось и радиус
vec3 slice(vec4 knee,vec4 foot,float hz,float y){
    vec3 H=vec3(foot.w,knee.w,hz),K=knee.xyz,A=foot.xyz;
    if(y>K.y){
        float t=clamp((H.y-y)/max(H.y-K.y,.02),0.,1.);
        return vec3(mix(H,K,t).xz,mix(leg_size.x,leg_size.y,t)/clamp((H.y-K.y)/length(H-K),.6,1.));
    }
    float t=clamp((K.y-y)/max(K.y-A.y,.02),0.,1.);
    return vec3(mix(K,A,t).xz,mix(leg_size.y,leg_size.z,t)/clamp((K.y-A.y)/length(K-A),.6,1.));
}
// Контур ткани, натянутой от круга r0 вокруг оси таза на круг r1 вокруг ноги в точке p: дуга, касательная, дуга
float tent(vec2 o,vec2 p,float r0,float r1){
    float d=max(length(p),.001);vec2 u=p/d;
    float s=clamp((r0-r1)/d,-.95,.95),c=dot(o,u),w=abs(o.x*u.y-o.y*u.x),q=sqrt(1.-s*s);
    if(c<=s)return r0;
    if(c>0.&&w*(d+r1*s)<c*r1*q){float k=c*d;return max(r0,k+sqrt(max(0.,r1*r1-d*d+k*k)));}
    return max(r0,r0/max(c*s+w*q,.05));
}
// Пола висит от таза. Нога, вышедшая за неё, натягивает ткань, следующий слой лежит дальше предыдущего
vec3 drape(vec3 p,float loose,float layer){
    vec3 r=slice(knee_r,foot_r,hips.x,p.y),l=slice(knee_l,foot_l,hips.y,p.y);
    vec2 c=vec2(.5*(foot_r.w+foot_l.w),.5*(hips.x+hips.y)+.020),o=p.xz-c,h=r.xy-l.xy;
    float now=max(length(o),.001),gap=.016+.017*layer;o/=now;
    float need=max(tent(o,r.xy-c,now*.93,r.z+gap),tent(o,l.xy-c,now*.93,l.z+gap));
    // Натяжение вперёд и назад стягивает бока
    float span=length(h);vec2 u=h/max(span,.001);float b=o.x*u.y-o.y*u.x;
    float slim=now*(1.-.24*b*b*clamp((span*.5+.07)/now-1.,0.,.6)*loose);
    float d=slim-need,go=mix(now,.5*(slim+need+sqrt(d*d+.00012)),loose);
    float push=max(0.,go-now),drop=max(.18,knee_r.w+.08-p.y);
    return vec3(c.x+o.x*go,p.y+loose*.5*push*push/drop,c.y+o.y*go);
}
void vertex(){
    dye=COLOR.r*255./40.;shell=COLOR.g;
    if(hips.z>.1&&COLOR.b>.02){
        float loose=COLOR.b,layer=(1.-COLOR.a)*25.5;vec3 t=TANGENT*.012,s=BINORMAL*.012;
        vec3 p=drape(VERTEX,loose,layer),pt=drape(VERTEX+t,loose,layer),ps=drape(VERTEX+s,loose,layer);
        vec3 n=cross(pt-p,ps-p);n*=sign(dot(n,NORMAL)+1e-9);
        VERTEX=p;NORMAL=normalize(mix(NORMAL,normalize(n),min(1.,loose*3.)));
        TANGENT=normalize(pt-p);BINORMAL=normalize(ps-p);
    }
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    presence=IN_SHADOW_PASS?1.:dissolve(MODEL_MATRIX,CAMERA_POSITION_WORLD);
}
void fragment(){
    if(gone(presence,FRAGCOORD.xy,TIME)||shell>.5&&!FRONT_FACING)discard;
    vec4 c=texture(paint,UV),b=texture(bump,UV);
    int k=int(dye+.5);
    vec3 tint=k==1?coat.rgb:k==2?pants.rgb:k==3?accent.rgb:k==4?skin.rgb:vec3(1.);
    vec3 col=c.rgb*mix(vec3(1.),tint,c.a)*(k==4?.81:1.);
    float strip=smoothstep(.075,.035,b.w);                                              // возвратная лента помечена нулевой шероховатостью
    vec2 n=(b.xy*2.-1.)*vec2(1.);
    // Переплетение нитей видно только вблизи
    float px=length(fwidth(world)),near=1.-smoothstep(.0006,.0026,px);
    float rough=b.w;
    if(near>.01){
        vec2 q=UV*metric;vec3 w=texture(noise_tex,q*21.).rgb,v=texture(noise_tex,q*vec2(83.,71.)).rgb;
        n+=(vec2(w.r-w.g,w.b-w.g)*.16+vec2(v.g-v.r,v.b-v.r)*.22)*near*(k==4?.35:1.);
        col*=1.+(v.g-.5)*.22*near;
    }
    float z=sqrt(max(.04,1.-dot(n,n)));
    vec3 N=normalize(TANGENT*n.x+BINORMAL*n.y+NORMAL*z);
    if(!FRONT_FACING){N=-N;col*=.42;}
    vec3 wn=mat3(INV_VIEW_MATRIX)*N;
    // Дождь темнит ткань сверху, плащ блестит; снег ложится на плечи
    float soak=km_weather.x*(.35+.65*smoothstep(-.25,.65,wn.y))*(1.-strip);
    float cloth=k==4?.15:1.;
    col*=1.-.34*soak*cloth*(1.-.5*smoothstep(.5,.3,rough));
    rough=mix(rough,max(.22,rough*.52),soak*.8);
    float flake=km_weather.y*smoothstep(.45,.85,wn.y+.45*(texture(noise_tex,world.xz*5.+world.y*2.).r-.5))*smoothstep(.25,.9,(world.y-NODE_POSITION_WORLD.y));
    col=mix(col,vec3(.72,.75,.79),flake*.72);
    ALBEDO=col;NORMAL=N;ROUGHNESS=mix(rough,.36,strip);SPECULAR=mix(k==4?.42:.30,.5,strip);
    AO=b.z;AO_LIGHT_AFFECT=.28;
    EMISSION=vec3(0.);
    if(strip>.01){
        vec3 eye=mat3(INV_VIEW_MATRIX)*VIEW;
        float dark=max(km_weather.z,km_motion.z);
        float back=sheeting(world,wn,eye,km_lamps,km_front.xyz);
        EMISSION=strip*vec3(.95,.97,1.)*(back*(.30+dark*1.9)+.018*dark*pow(max(0.,dot(N,VIEW)),4.)+.012);
    }
    RIM=k==4?0.:.10;RIM_TINT=.75;
}
