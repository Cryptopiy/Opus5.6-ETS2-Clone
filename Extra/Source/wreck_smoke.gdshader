shader_type spatial;
render_mode blend_mix,cull_disabled,depth_draw_never,shadows_disabled,diffuse_lambert_wrap,specular_disabled;
// Пыль, дым шин, пар и струи: спрайты по формуле от времени. INSTANCE_CUSTOM: x зерно, y задержка, z группа 0..3, w размер
uniform mat3 frame=mat3(1.);
uniform vec3 base;          // мировая точка отсчёта
uniform float clock[4];
uniform vec3 origin[4];
uniform vec3 extent[4];
uniform vec3 wind[4];
uniform vec4 body[4];      // x непрозрачность, y время жизни, z рост, w 1 непрерывно, 0 один раз
uniform vec4 lift[4];      // x вверх, y торможение, z разброс, w притяжение вниз (струя)
uniform vec4 tone[4]:source_color;
uniform sampler2D grime:filter_linear_mipmap,repeat_enable;
uniform mat4 to_head=mat4(1.); // мир -> кабина: облако не заходит в салон
uniform sampler2D depth_tex:hint_depth_texture,filter_nearest,repeat_disable;
varying float life;
varying vec2 sd;
varying float kind;
varying float dist;
varying vec4 ink;
varying vec4 bod;
varying float jet;
varying vec3 vq; // точка в координатах камеры: штатный VERTEX после POSITION сдвинут
float h(float x){return fract(sin(x*127.1+3.7)*43758.5453);}
void vertex(){
 int g=int(INSTANCE_CUSTOM.z+.5);
 float id=INSTANCE_CUSTOM.x;
 bod=body[g];ink=tone[g];vec4 lf=lift[g];
 float t=clock[g]-INSTANCE_CUSTOM.y*mix(1.,bod.y,bod.w);
 float cyc=0.;
 if(bod.w>.5){cyc=max(0.,floor(t/bod.y));t-=cyc*bod.y;}
 float r1=h(id*91.+cyc*.37),r2=h(id*57.+cyc*.71+1.),r3=h(id*33.+cyc*.13+2.);
 sd=vec2(r1*7.+cyc,r2*5.);
 life=t/(bod.y*mix(.55+.45*r3,1.,bod.w));
 kind=lf.w;
 float size=0.;
 vec3 p=vec3(0.);
 if(t>=0.&&life<1.&&clock[g]>0.){
  float drag=lf.y;
  float s=(1.-exp(-drag*t))/drag;
  float a=r1*6.2831853;
  vec3 v=vec3(cos(a)*lf.z*(.3+r2),lf.x*(.35+.9*r3),sin(a)*lf.z*(.3+r2))+wind[g]*(.6+.7*r2);
  p=origin[g]+extent[g]*(vec3(r1,r2,r3)*2.-1.)+v*s;
  p.y-=lf.w*t*t*.5;
  p.y=max(p.y,.02+.12*INSTANCE_CUSTOM.w);
  size=INSTANCE_CUSTOM.w*(.45+bod.z*pow(life,.6));
 }
 vec4 q=VIEW_MATRIX*vec4(frame*p+base,1.);
 jet=step(.5,lf.w);
 dist=length(q.xyz);
 float sp=(r2-.5)*(1.6*life+6.);
 mat2 m=mat2(vec2(cos(sp),sin(sp)),vec2(-sin(sp),cos(sp)));
 if(jet>.5&&size>0.){
  // струя: капли вытянуты вдоль полёта
  float s2=(1.-exp(-lf.y*(t+.03)))/lf.y,s1=(1.-exp(-lf.y*t))/lf.y;
  float a=r1*6.2831853;
  vec3 v=vec3(cos(a)*lf.z*(.3+r2),lf.x*(.35+.9*r3),sin(a)*lf.z*(.3+r2))+wind[g]*(.6+.7*r2);
  vec3 dv=(VIEW_MATRIX*vec4(v*(s2-s1)-vec3(0.,lf.w*(t*.03+.00045),0.),0.)).xyz;
  vec2 dn=normalize(dv.xy+vec2(1e-5));
  m=mat2(dn*(1.6+length(dv.xy)*9.),vec2(-dn.y,dn.x)*.42);
 }
 q.xy+=m*(VERTEX.xy*size);
 POSITION=PROJECTION_MATRIX*q;
 VERTEX=q.xyz;vq=q.xyz;
 NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz+vec3(VERTEX.xy*0.,.35));
}
void fragment(){
 vec3 hq=(to_head*INV_VIEW_MATRIX*vec4(vq,1.)).xyz;
 if(abs(hq.x)<1.19&&hq.y>1.15&&hq.y<3.75&&hq.z>-4.95&&hq.z<-2.36)discard;
 vec2 d=(UV-.5)*2.;
 float r=length(d);
 float n=texture(grime,UV*.42+sd*.17+life*.05).r*.6+texture(grime,UV*.95-sd*.11).r*.4;
 float b=1.-smoothstep(.10,.98,r+(n-.5)*1.15);
 b=mix(b,smoothstep(.95,.2,r)*smoothstep(.35,.62,n+.12*(1.-r)),jet);
 float a=b*smoothstep(0.,.06,life)*pow(max(0.,1.-life),1.35)*bod.x;
 // мягкое касание земли и кузова
 float z=texture(depth_tex,SCREEN_UV).r;
 vec4 e=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,z,1.);
 a*=clamp((e.z/e.w*-1.+vq.z)/.45,0.,1.)*smoothstep(.4,2.2,dist);
 // объём: край к небу светлее, низ темнее
 NORMAL=normalize(NORMAL+vec3(d*.75,.2)+vec3((n-.5)*.8));
 ALBEDO=ink.rgb*(.80+.35*n);
 ALPHA=clamp(a,0.,.92);
 ROUGHNESS=1.;
}
