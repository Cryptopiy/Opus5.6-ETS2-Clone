shader_type spatial;
render_mode cull_disabled,alpha_to_coverage_and_one;
// Дальние виды: 16 кадров в строке, два вида растений по 8 сторон. normals: rg нормаль, b открытость, a глубина
#include "res://leaf_light.gdshaderinc"
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D winter:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D normals:filter_linear_mipmap_anisotropic;
uniform float rows=12.;
uniform float leafy[24];    // 1 лиственные: зимой отдельный атлас
uniform vec2 span[24];
uniform float keep_mip[6];
varying flat vec3 tone;
varying flat float fade;
varying flat float row;
varying flat float frame;
varying flat float bare;
varying flat vec3 rgt;
varying flat vec3 fwd;
varying flat vec2 sz;
varying flat float cut;
void vertex(){
 vec3 at=MODEL_MATRIX[3].xyz;
 vec3 eye=MAIN_CAM_INV_VIEW_MATRIX[3].xyz;
 // дальний вид появляется раньше, чем растворится ближний
 fade=smoothstep(swap-14.,swap-3.,length(at-eye));
 if(IN_SHADOW_PASS||VIEWPORT_SIZE.x<420.)fade=1.;
 cut=IN_SHADOW_PASS?.4:.06;
 vec3 beam=INV_VIEW_MATRIX[2].xyz;
 vec3 look=IN_SHADOW_PASS?beam:eye-at;
 look.y=0.;look=normalize(look+vec3(.0001,0.,0.));
 rgt=normalize(cross(vec3(0.,1.,0.),look));fwd=look;
 float w=length(MODEL_MATRIX[0].xyz);float h=length(MODEL_MATRIX[1].xyz);
 vec3 p=at+rgt*VERTEX.x*w+vec3(0.,1.,0.)*VERTEX.y*h+look*VERTEX.z*w;
 row=floor(INSTANCE_CUSTOM.a+.5);
 int i=int(row);
 // тень кроны на саму себя считает through(), поэтому теневая плоскость отклонена за крону вдоль луча: тень на земле та же
 if(IN_SHADOW_PASS)p-=beam*VERTEX.y*w*.55;
 if(fade<=0.)p=at;
 VERTEX=(inverse(MODEL_MATRIX)*vec4(p,1.)).xyz;
 vec3 local=normalize((transpose(mat3(MODEL_MATRIX))*look));
 frame=atan(local.x,local.z)/6.2831853*8.+8.;
 tone=INSTANCE_CUSTOM.rgb;
 sz=span[i];
 float hs=fract(at.x*.713+at.y*.37);
 chash=.5;
 bare=leafy[i]*step(hs*.5+.2,snow);
 cr=crown[i];csc=vec3(sz.x/w,sz.y/h,sz.x/w);
 NORMAL=look;
}
vec2 cell(float f,vec2 q){return vec2((mod(f,8.)+8.*mod(row,2.)+clamp(q.x,.006,.994))/16.,(floor(row*.5)+clamp(q.y,.003,.997))/rows);}
void fragment(){
 // клетка вытянута 1:2, а куст широкий, поэтому берём анизотропную выборку по градиентам
 vec2 gx=dFdx(UV)*.72,gy=dFdy(UV)*.72;
 vec2 dx=gx*vec2(256.,512.),dy=gy*vec2(256.,512.);
 float lod=clamp(.5*log2(max(min(dot(dx,dx),dot(dy,dy)),max(dot(dx,dx),dot(dy,dy))*.0625)),0.,4.9);
 gx/=vec2(16.,rows);gy/=vec2(16.,rows);
 float f0=floor(frame),w=smoothstep(.36,.64,frame-f0);
 vec2 u0=cell(f0,UV),u1=cell(f0+1.,UV);
 vec4 t,m;
 bool one=w<=0.||w>=1.;vec2 ua=w>=1.?u1:u0;
 if(bare>.5){
  t=textureGrad(winter,ua,gx,gy);if(!one){vec4 q=textureGrad(winter,u1,gx,gy);float a=mix(t.a,q.a,w);t=vec4(mix(t.rgb*t.a,q.rgb*q.a,w)/max(a,.004),a);}
 }else{
  t=textureGrad(atlas,ua,gx,gy);if(!one){vec4 q=textureGrad(atlas,u1,gx,gy);float a=mix(t.a,q.a,w);t=vec4(mix(t.rgb*t.a,q.rgb*q.a,w)/max(a,.004),a);}
 }
 m=textureGrad(normals,ua,gx,gy);if(!one)m=mix(m,textureGrad(normals,u1,gx,gy),w);
 int li=int(lod);
 float a=t.a*mix(keep_mip[li],keep_mip[li+1],fract(lod));
 if(bare>.5)a=clamp(t.a*1.5,0.,1.);
 else a=clamp((a-.5)/max(fwidth(a),.12)+.5,0.,1.);
 a*=clamp(fade+(ign(FRAGCOORD.xy)-.5)*.13*step(fade,.999),0.,1.);
 if(a<cut)discard;
 ALPHA=a;
 // порог нужен, чтобы движок рисовал вид в непрозрачном проходе: глубина, тени, порядок
 ALPHA_SCISSOR_THRESHOLD=.0;
 vec2 b=m.xy*2.-1.;float bz=sqrt(max(0.,1.-dot(b,b)));
 vec3 n=normalize(rgt*b.x+vec3(0.,1.,0.)*b.y+fwd*max(bz,.12));
 float lum=dot(t.rgb,vec3(.3,.6,.1));
 vec3 c=mix(t.rgb*tone*vec3(.93,1.,.95),t.rgb,bare)*(1.-wet*.24);
 float cover=snow*smoothstep(-.05,.55,n.y+lum*1.1-.08)*mix(1.,.55,bare);
 c=mix(c,vec3(.80,.85,.92),cover*.94);
 ALBEDO=c;
 cleaf=smoothstep(.95,1.25,t.g/max(t.r,.002))*(1.-cover)*(1.-bare)*.9;
 cao=m.z;
 // точка кроны под этим пикселем, в осях мира и в метрах меша
 cq=rgt*((UV.x-.5)*sz.x)+vec3(0.,(1.-UV.y)*sz.y-cr.x,0.)+fwd*((m.w*2.-1.)*sz.x*.5);
 NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
 ROUGHNESS=mix(.72,.6,wet);
 SPECULAR=mix(.05,.13,wet);
 AO=cao;
 AO_LIGHT_AFFECT=0.;
}
void light(){
 vec3 lw=(INV_VIEW_MATRIX*vec4(LIGHT,0.)).xyz;
 float s=through(lw,bare>.5?.10:1.,cr,csc,cq,chash);
 float nl=dot(NORMAL,LIGHT);
 float d=clamp((nl+.28)/1.28,0.,1.);
 float b=clamp(.32-nl*.68,0.,1.);
 float fw=pow(clamp(dot(-VIEW,LIGHT),0.,1.),5.);
 vec3 e=LIGHT_COLOR*(ATTENUATION*s/PI)*mix(.42,1.08,cao);
 DIFFUSE_LIGHT+=e*(vec3(d*.92)+vec3(.98,1.06,.46)*(b*(.44+1.5*fw)*cleaf));
}
