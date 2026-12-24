shader_type spatial;
#include "res://tint.gdshaderinc"
// Контейнеры. UV в метрах от левого нижнего угла грани, UV2.x вид грани, UV2.y длина грани.
// 0 борт, 1 дверь, 2 глухой торец, 3 крыша, 4 рама, 5 цинк, 6 фитинг, 7 борт рефрижератора, 8 агрегат, 9 цистерна, 10 борт без геометрии гофры, 11 торец без гофры
// COLOR краска экземпляра, INSTANCE_CUSTOM: зерно, линия 0..9, износ, без логотипа
uniform sampler2D marks:filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D stain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D rustmap:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying flat vec4 id;
varying flat float kind;
varying vec3 tv;
varying vec3 uvv;
varying vec3 on;
varying vec3 sv;
void vertex(){
 sv=(MODELVIEW_MATRIX*vec4(sign(NORMAL.x),0.,0.,0.)).xyz;
 id=INSTANCE_CUSTOM;kind=UV2.x;on=NORMAL;
 vec3 t=abs(NORMAL.y)>.8?vec3(1.,0.,0.):normalize(cross(vec3(0.,1.,0.),NORMAL));
 tv=(MODELVIEW_MATRIX*vec4(t,0.)).xyz;uvv=(MODELVIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz;
}
const ivec4 OWN[10]={ivec4(46,43,33,53),ivec4(51,43,54,53),ivec4(40,35,55,53),ivec4(47,51,52,53),ivec4(55,45,43,53),ivec4(38,44,43,53),ivec4(52,50,54,53),ivec4(44,53,45,53),ivec4(43,41,50,53),ivec4(33,44,48,53)};
float ink(float v,float w){return smoothstep(.5-w,.5+w,v);}
vec4 mark(vec2 o,vec2 sz,vec2 t,vec2 dx,vec2 dy){ // o и sz в пикселях атласа, t 0..1 вниз
 return textureGrad(marks,(o+t*sz)/2048.,dx*sz/2048.,dy*sz/2048.);
}
float code(vec2 q,vec2 at,float h,int from,int n,vec2 dx,vec2 dy,float w){
 float cell=h/.5547,pt=cell*.50;vec2 r=q-at;
 int i=int(floor(r.x/pt));if(i<0||i>=n||r.y<-.18*cell||r.y>.68*cell)return 0.;
 int g;int k=i+from;float sd=floor(id.x*9973.);
 ivec4 ow=OWN[int(id.y)];
 if(k<4)g=ow[k];else if(k==4||k==11)return 0.;else if(k<13)g=16+int(th(vec2(sd+float(k)*3.1,7.))*9.99);
 else if(k==20)g=20;else if(k==21)g=21;else if(k==22)g=39;else g=17;
 vec2 t=vec2((r.x-(float(i)+.5)*pt)/cell+.5,1.-(r.y/cell+.22));
 vec4 m=mark(vec2(float(g%16)*128.,1000.+float(g/16)*128.),vec2(128.),clamp(t,.02,.98),vec2(dx.x,-dx.y)/cell,vec2(dy.x,-dy.y)/cell);
 return ink(m.r,w);
}
void fragment(){
 vec2 q=UV,dx=dFdx(UV),dy=dFdy(UV);float L=UV2.y;int k=int(kind+.5);
 float sd=id.x,wr=id.z;float pix=max(length(dx),length(dy));
 float dist=length(VERTEX);
 vec3 paint=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float white=step(.42,dot(paint,vec3(.3,.6,.1)));
 vec2 gq=q+vec2(sd*37.,sd*11.)+kind*3.7;
 float m=textureGrad(stain,gq*.23,dx*.23,dy*.23).g;
 float m2=textureGrad(stain,gq.yx*.71+.3,dx.yx*.71,dy.yx*.71).g;
 vec3 ru=textureGrad(rustmap,gq*.41,dx*.41,dy*.41).rgb;
 float H=2.9;
 vec3 n=NORMAL;float ao=1.;
 if(k==0)n=normalize(mix(n,sv,.85*smoothstep(.018,.060,pix))); // вдали гофра сливается в плоскость, без муара
 bool wall=k==0||k==10||k==1||k==2||k==11||k==7;
 float fade=1.-smoothstep(.045,.15,pix);float pw=clamp(pix/.278*.9,.02,.12);
 if(k==10||k==11){ // профиль гофры в шейдере
  float x=fract((q.x-.139)/.278);
  float up=smoothstep(.15-pw,.15+pw,x)*(1.-smoothstep(.37-pw,.37+pw,x)),dn=smoothstep(.65-pw,.65+pw,x)*(1.-smoothstep(.87-pw,.87+pw,x));
  n=normalize(n+tv*(up-dn)*.52*fade);
  float deep=smoothstep(.17,.37,x)*(1.-smoothstep(.65,.86,x));ao=mix(.87,mix(1.,.74,deep),fade);
 }
 if(k==1){ // створки: рамка и пять горизонтальных гофр
  float hx=mod(q.x,L*.5);float in_=step(.10,hx)*step(hx,L*.5-.10)*step(.14,q.y)*step(q.y,2.62);
  float x=fract((q.y-.14)/.62);
  float up=smoothstep(.20,.26,x)*(1.-smoothstep(.34,.40,x)),dn=smoothstep(.70,.76,x)*(1.-smoothstep(.84,.90,x));
  n=normalize(n+uvv*(dn-up)*.42*in_*fade);
  ao=mix(1.,.80,in_*smoothstep(.3,.4,x)*(1.-smoothstep(.72,.86,x)));
  float gas=min(min(hx,L*.5-hx),min(q.y-.02,2.74-q.y));ao*=mix(.30,1.,smoothstep(.012,.03,gas));
 }
 if(k==3){float x=fract(q.y/.209);n=normalize(n+uvv*0.+tv*(smoothstep(.1,.2,x)-smoothstep(.5,.6,x))*.0);ao=mix(.9,mix(1.,.84,smoothstep(.4,.5,x)*(1.-smoothstep(.9,1.,x))),fade);}
 if(k==7){float x=abs(fract(q.x/1.17)-.5)*1.17;ao=1.-.35*(1.-smoothstep(.0,.012,.585-x))*fade;}
 n=normalize(n+(tv*(tn(q*vec2(1.9,1.1)+sd*50.)-.5)+uvv*(tn(q*vec2(1.3,1.7)+sd*70.)-.5))*(wall?.075:.03));
 // выцветание, грязь
 float lum=dot(paint,vec3(.3,.6,.1));
 float cloud=tn(gq*.55)*.6+tn(gq*2.1)*.4;
 vec3 c=mix(paint,vec3(lum)*1.25+.02,(.10+.38*wr)*(.45+.8*cloud)*(k==3?1.5:1.));
 c*=.72+.50*m;
 float st=tn(vec2(gq.x*7.,q.y*.45))*.55+tn(vec2(gq.x*17.,q.y*.9+3.))*.45;
 float inkv=0.;vec3 inkc=mix(vec3(.80,.81,.79),vec3(.035,.075,.18),white);
 float w=clamp(pix*3.2,.05,.45);
 if(wall&&k!=1&&k!=2&&k!=11){
  if(id.w<.5){
   vec2 ls=L>9.?vec2(6.7,1.309):vec2(4.1,.80);vec2 o=(q-vec2(L*.5+(fract(sd*31.)-.5)*L*.16,1.46))/ls+.5;
   if(o.x>0.&&o.x<1.&&o.y>0.&&o.y<1.){
    vec4 t=mark(vec2(mod(id.y,2.)*1024.,floor(id.y*.5)*200.),vec2(1024.,200.),vec2(o.x,1.-o.y),vec2(dx.x,-dx.y)/ls,vec2(dy.x,-dy.y)/ls);
    float e=clamp(pix*1.4,.04,.45);
    inkv=ink(t.r,e);float em=ink(t.g,e);
    vec3 ac=vec3[4](vec3(.80,.81,.79),vec3(.75,.30,.03),vec3(.10,.42,.62),vec3(.72,.60,.10))[int(mod(id.y,4.))];
    inkc=mix(inkc,ac,em*(1.-inkv));inkv=max(inkv,em);
   }
  }
  inkv=max(inkv,code(q,vec2(L-2.05,2.34),.135,0,13,dx,dy,w));
  inkv=max(inkv,code(q,vec2(L-.98,2.10),.105,20,4,dx,dy,w));
 }
 if(k==1){
  inkv=max(inkv,code(q,vec2(L*.5+.13,2.30),.088,0,13,dx,dy,w));
  inkv=max(inkv,code(q,vec2(L*.5+.13,2.10),.088,20,4,dx,dy,w));
  vec2 ts=vec2(.86,.332),o=(q-vec2(L*.5+.13,1.60))/ts;
  if(o.x>0.&&o.x<1.&&o.y>0.&&o.y<1.)inkv=max(inkv,ink(mark(vec2(8.,1898.),vec2(392.,150.),vec2(o.x,1.-o.y),vec2(dx.x,-dx.y)/ts,vec2(dy.x,-dy.y)/ts).r,clamp(pix*8.,.1,.45)));
  vec2 ps=vec2(.23,.27);o=(q-vec2(.18,.42))/ps;
  if(o.x>0.&&o.x<1.&&o.y>0.&&o.y<1.){inkv=1.;inkc=mix(vec3(.045),vec3(.42,.42,.40),ink(mark(vec2(516.,1898.),vec2(126.,144.),vec2(o.x,1.-o.y),vec2(dx.x,-dx.y)/ps,vec2(dy.x,-dy.y)/ps).g,.3));}
  ps=vec2(.24,.24);o=(q-vec2(.20,1.52))/ps;
  if(o.x>0.&&o.x<1.&&o.y>0.&&o.y<1.){float tr=ink(mark(vec2(656.,1898.),vec2(148.,144.),vec2(o.x,1.-o.y),vec2(dx.x,-dx.y)/ps,vec2(dy.x,-dy.y)/ps).g,.25);if(tr>.02){inkv=max(inkv,tr);inkc=vec3(.72,.46,.02);}}
  if(id.w<.5){vec2 es=vec2(.62);o=(q-vec2(.30,2.0))/es;if(o.x>0.&&o.x<1.&&o.y>0.&&o.y<1.)inkv=max(inkv,ink(mark(vec2(mod(id.y,2.)*1024.+10.,floor(id.y*.5)*200.+10.),vec2(180.),vec2(o.x,1.-o.y),vec2(dx.x,-dx.y)/es,vec2(dy.x,-dy.y)/es).g,clamp(pix*3.,.05,.45)));}
 }
 if(k==2||k==11)inkv=max(inkv,code(q,vec2(L-1.95,2.36),.10,0,13,dx,dy,w));
 float chip=smoothstep(.30,.62,cloud*.6+m2*.5);
 c=mix(c,inkc*(.72+.36*m),inkv*mix(1.,.62+.38*chip,wr));
 // ржавчина: низ, рёбра, потёки из пятен
 float low=1.-smoothstep(.0,.55,q.y),top=smoothstep(2.35,2.75,q.y);
 float edge=wall?max(low*.9,max(top*.45,1.-smoothstep(.0,.35,min(q.x,L-q.x)))):.75;
 float spot=tn(gq*1.7+9.)*.42+tn(gq*6.3)*.26+(.8-m2)*.45;
 float rust=smoothstep(.90-.42*wr,.97-.34*wr,spot+.30*edge*(.4+wr)+.10*(st-.5));
 float run=smoothstep(.60,.86,st+.22*wr*edge)*wr*.55*(1.-rust);
 if(k==5||k==6){c=mix(vec3(.33,.34,.34),c,k==5?.25:.75)*(.7+.5*m);}
 if(k==8){c=vec3(.42,.43,.42)*(.6+.5*m);vec2 z=fract(q*vec2(.9,1.35));float gr=step(.5,fract(q.y*22.))*step(.12,z.x)*step(z.x,.88)*step(.12,z.y)*step(z.y,.88);c*=1.-.72*gr;rust*=.3;}
 if(k==9){rust*=.35;run*=.6;}
 c=mix(c,ru*vec3(.95,.80,.70)*.75,run);
 c=mix(c,ru*vec3(1.05,.88,.78)*(.65+.6*m2),rust);
 float grime=(low*.50+(k==3?.45:.10)+.35*st*(1.-m))*(.45+.55*wr);
 c=mix(c,vec3(.075,.066,.056),clamp(grime,0.,.7)*.62);
 float dry=1.-wet*.30;
 float ice=snow*smoothstep(.6,.9,on.y);
 ALBEDO=mix(c*ao*dry,vec3(.76,.80,.86),ice);
 AO=ao;AO_LIGHT_AFFECT=.35;
 METALLIC=(k==5?.55:.03)*(1.-rust);
 float ro=mix(.46+.24*wr*cloud+.12*grime,.90,max(rust,run*.7));
 ro=mix(max(ro,wall?.50:.0),ro,fade);ROUGHNESS=mix(mix(ro,k==3?.12+.2*cloud:max(.46,ro*.85),wet*.85),.7,ice);
 SPECULAR=mix(wall?.20:.40,.18,rust);
 NORMAL=n;
}
