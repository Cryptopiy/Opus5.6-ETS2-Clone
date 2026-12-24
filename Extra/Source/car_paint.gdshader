shader_type spatial;
render_mode cull_back,depth_draw_opaque,specular_schlick_ggx;
// Лак: металлик с чешуйкой под прозрачным слоем. Нормаль и щели кузова берутся из карты вида (бок, верх, нос, корма)
#include "res://car_base.gdshaderinc"
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D fleck:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2DArray nmap:filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2DArray smap:filter_linear_mipmap_anisotropic,repeat_disable;
uniform vec4 axle[32];    // z передней и задней оси, радиус, высота пояса
uniform vec4 paint=vec4(.5,.5,.5,.8); // краска sRGB, доля металлика
uniform float livery=0.;  // 1 полиция
uniform float wet=0.;
uniform float snow=0.;
uniform float dirt=1.;
varying vec3 p;
varying vec3 on;
varying flat int code;
varying float ao;
varying float mask;
// COLOR.rgb своя краска при a=1; UV координаты карты; UV2.x слой*4+вид (-1 без карты), UV2.y открытость неба
float hs(vec3 q){q=fract(q*.1031);q+=dot(q,q.zyx+31.32);return fract((q.x+q.y)*q.z);}
void vertex(){
 p=VERTEX;on=NORMAL;code=int(round(UV2.x));ao=clamp(UV2.y,0.,1.);mask=clamp(COLOR.a,0.,1.);
 float cap=snow*smoothstep(.72,.95,NORMAL.y)*step(.6,p.y)*.016;
 vec3 n=crush_n(p,NORMAL);VERTEX=body_at(p+NORMAL*cap);NORMAL=n;
}
void fragment(){
 float px=max(length(dFdx(p)),length(dFdy(p)));
 vec3 n=normalize(on+vec3(0.,1e-6,0.));float gap=1.;
 if(code>=0){
  int v=code&3;float layer=float(code>>2);
  vec2 e=texture(nmap,vec3(UV,layer)).rg;float c=sqrt(max(1.-dot(e,e),0.));float sx=p.x<0.?-1.:1.;
  n=v==0?vec3(c*sx,e.y,e.x):(v==1?vec3(e.x*sx,c,e.y):vec3(e.x*sx,e.y,v==2?-c:c));
  gap=texture(smap,vec3(UV,layer)).r*.040;
 }
 vec3 n0=n;
 vec3 own=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2)),col=mix(pow(max(paint.rgb,vec3(0.)),vec3(2.2)),own,clamp(mask,0.,1.));
 float flake=mix(paint.a,.05,mask);
 col=max(mix(vec3(dot(col,vec3(.25,.65,.10))),col,1.12),vec3(0.))*mix(.80,.92,flake);
 vec4 ax=axle[max(code,0)>>2];
 if(livery>.5&&abs(n.x)>.5&&mask<.5){
  float y=p.y+.02*p.z,h=ax.w-.40;
  float a=smoothstep(h-px,h+px,y)*(1.-smoothstep(h+.24-px,h+.24+px,y)),t=smoothstep(h-.035-px,h-.035+px,y)*(1.-smoothstep(h+.275-px,h+.275+px,y));
  col=mix(col,vec3(.62,.72,.04),t);col=mix(col,vec3(.010,.055,.26),a);flake*=1.-t;
 }
 // щели
 float line=clamp((.0022+px*.30-gap)/max(px,.0020)+.5,0.,1.)*min(1.,.0085/px),near=exp(-gap*gap/.00010)*(1.-smoothstep(.006,.03,px));
 // грязь
 vec2 uv=vec2(p.x*.83+p.z,p.y);
 float n1=texture(grain,uv*vec2(.43,.61)).r,n2=texture(fleck,uv*vec2(1.7,1.9)).g,n3=texture(grain,vec2(p.z*1.9+p.x*1.7,p.y*.16)).r;
 float m=.55*n1+.45*n2,low=1.-smoothstep(.10,.62+.5*m,p.y-.12);
 float ds=p.z-ax.x,dr=p.z-ax.y,spray=0.;
 spray+=smoothstep(ax.z*.7,ax.z*1.5,ds)*(1.-smoothstep(ax.z*2.,ax.z*4.6,ds));
 spray+=smoothstep(ax.z*.7,ax.z*1.5,dr)*(1.-smoothstep(ax.z*2.,ax.z*4.6,dr));
 spray*=1.-smoothstep(.30,.60+.5*m,p.y-.05);
 float back=smoothstep(.2,.8,n.z)*(1.-smoothstep(.25,ax.w+.25*m,p.y))*(.7+.9*smoothstep(.35,.7,n3)*step(2.,ax.w)+.6*step(2.,ax.w));
 float speck=smoothstep(.60,.78,n2+.25*spray+.16*low);
 float film=dirt*(.035*m+.46*low*low*(.30+m)+.46*spray*(.25+m)+.30*back*(.25+m)*(1.-smoothstep(.55,.95,p.y/ax.w))+.07*smoothstep(.6,.9,n3)*(1.-smoothstep(.4,1.1,p.y))+.10*speck*(low+spray+.5*back));
 film+=dirt*.025*smoothstep(.35,.95,n.y)*(.4+m);
 film=clamp(film+near*.08*dirt,0.,.82);
 vec3 dust=mix(vec3(.140,.126,.106),vec3(.060,.054,.047),clamp(wet*.8+.5*spray,0.,1.));
 // снег лежит сверху, края изморозью
 float lay=snow*smoothstep(.60,.86,n.y+.22*(m-.5))*step(.5,p.y);
 float rime=snow*clamp(low*.5*m+.32*near+.20*smoothstep(.25,.6,n.y)*m+.10*smoothstep(.45,.8,n1*n2*2.),0.,.6);
 // удар: складки, сколы, трещины лака
 float w=hit_w(p)*step(.001,hit_p.w),scar=0.,crack=0.;
 if(w>0.){
  float hv=clamp(length(hit_d.xyz)*2.2,0.,1.);
  float a=cn3(p*vec3(9.,21.,9.)),b=cn3(p*47.),r1=abs(cn3(p*vec3(26.,30.,26.))-.5)*2.;
  crack=(1.-smoothstep(.02,.050,r1))*smoothstep(.45,.9,w*hv+.15*a)*(1.-smoothstep(.002,.010,px))*.75;
  scar=smoothstep(.70,.80,a*.50+b*.22+w*hv*.32)*smoothstep(.15,.5,w*hv);
  col*=1.-.22*w*hv;film=max(film,.22*w*hv*b);
 }
 vec3 no=n;
 if(hit_p.w>0.)no=mix(crush_n(p,n),normalize(mat3(inverse(VIEW_MATRIX*MODEL_MATRIX))*normalize(cross(dFdy(VERTEX),dFdx(VERTEX))+vec3(0.,0.,1e-9))),.55*smoothstep(.1,.6,w));
 // дождь: стоячие капли сверху, потёки на боках
 float rough_w=0.;
 if(wet>.05&&snow<.5){
  vec3 dp=abs(n.y)>.6?drops(p.xz,0.,0.,px):(abs(n.x)>.6?drops(p.zy,1.,0.,px):drops(p.xy,1.,0.,px));
  float cover=smoothstep(.35,.62,texture(fleck,uv*.9).r+.25*wet);
  dp*=wet*cover;vec3 t=abs(n.y)>.6?vec3(dp.x,0.,dp.y):(abs(n.x)>.6?vec3(0.,dp.y,dp.x):vec3(dp.x,dp.y,0.));
  no=normalize(no-t*.55);rough_w=dp.z;
  // затёки
  float s=texture(grain,vec2((abs(n.x)>.6?p.z:p.x)*4.3,p.y*.20)).r;film*=1.-.35*wet*smoothstep(.45,.7,s)*step(abs(n.y),.6);
 }
 vec3 vn=normalize((VIEW_MATRIX*MODEL_MATRIX*vec4(no,0.)).xyz);
 float nv=clamp(dot(vn,VIEW),0.,1.);
 // чешуйка: искры вблизи, ровный перелив издали
 float fl=0.;
 if(px<.004&&flake>.2){vec3 c=floor(p*900.);float h=hs(c);fl=(h-.5)*.6*(1.-smoothstep(.0007,.0025,px))*flake;vn=normalize(vn+(vec3(hs(c+7.),hs(c+13.),hs(c+19.))-.5)*.05*flake*(1.-smoothstep(.0007,.0025,px)));}
 vec3 deep=col*mix(vec3(1.),vec3(.42)+col*.35,flake);
 col=mix(col,mix(deep,col*1.18,pow(max(nv,1e-4),1.6)),flake);col*=1.+fl*.55;
 col=mix(col,dust,film);
 col=mix(col,mix(vec3(.17,.165,.16),vec3(.070,.055,.045),step(.55,cn3(p*19.))),scar*.85);col=mix(col,vec3(.012),crack*.9);
 float white=clamp(lay+rime,0.,1.);col=mix(col,vec3(.80,.83,.87),white);
 float ln=line*(1.-lay);col=mix(col,vec3(.004),ln);
 ALBEDO=col*mix(1.,.86,near);
 float keep=(1.-film)*(1.-ln)*(1.-white)*(1.-scar)*(1.-crack);
 NORMAL=normalize(mix(vn,normalize((VIEW_MATRIX*MODEL_MATRIX*vec4(no,0.)).xyz),1.-keep));
 // у тёмной краски блеск даёт прозрачный слой, у светлого металлика сама чешуйка
 float lum=dot(col,vec3(.25,.65,.10)),shine=flake*smoothstep(.03,.22,lum);
 LIGHT_VERTEX=VERTEX+vn*.045; // сглаженная граница тени на гранёной сетке
 METALLIC=max(.78*shine*keep,.7*scar);
 ROUGHNESS=mix(mix(.050,.24,shine),.80,(1.-keep)*(1.-keep)*.6+(1.-keep)*.4)*(1.-.30*wet*(1.-ln)*(1.-white));
 SPECULAR=mix(mix(1.,.62,smoothstep(.015,.12,lum)),.55,shine)*(1.-ln)*(1.-.6*film);
 CLEARCOAT=keep*keep;CLEARCOAT_ROUGHNESS=mix(.030,.42,clamp(film*1.7+.5*w,0.,1.))*(1.-.6*wet);
 AO=mix(clamp(ao,0.,1.),1.,.12)*(1.-.85*ln)*mix(1.,.80,near);AO_LIGHT_AFFECT=.30;
}
