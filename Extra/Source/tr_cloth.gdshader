shader_type spatial;
render_mode cull_disabled;
#include "res://tr_base.gdshaderinc"
// Тент ПВХ. COLOR.a>.5: борт шторного прицепа, UV 0..1 по 13.1 x 2.6 м, рисунок из tr_art. Иначе брезент по координатам
uniform sampler2D art:filter_linear_mipmap_anisotropic;
uniform vec3 ink:source_color=vec3(.9,.9,.88);
uniform vec3 ink2:source_color=vec3(.75,.33,.12);
uniform float flutter=0.; // 0..1 трепет на скорости
void vertex(){
 BEND
 if(COLOR.a>.5)VERTEX.x+=sign(on.x)*flutter*.012*sin(pp.z*3.1+TIME*17.)*sin(pp.y*2.3-TIME*9.)*smoothstep(1.4,2.2,pp.y)*smoothstep(3.95,3.2,pp.y);
}
float wrinkle(vec2 m,float k){
 // m: метры вдоль борта и от нижней кромки. Лучи складок сходятся к пряжкам через .594 м
 float s=fract(m.x/.594+.5)-.5;
 float low=1.-smoothstep(.0,.62+.25*k,m.y);
 float ray=atan(s*.594,m.y+.05);
 float fan=sin(ray*9.+k*4.)*exp(-m.y*3.2)*.010;
 float sag=(cos(s*6.2831853)*.5+.5)*low*.010;
 float hang=sin(m.x*21.+sin(m.y*1.7+m.x*.8)*1.1+k*5.)*(.0016+.0032*low);
 float tension=sin((m.y+.15*m.x)*7.5+k*9.)*.0013;
 return fan-sag+hang+tension;
}
float field(vec2 m){return wrinkle(m,texture(grime,m*.11).r)+texture(grime,m*vec2(.55,.16)).b*.0045;}
void fragment(){
 // прорехи: ткань вдоль линии разрыва выпала, край рваный
 float torn=0.;
 if(dent_n>0&&zone>4.5){
  for(int i=0;i<4;i++){
   vec4 q=dm(i,9);
   if(q.w*sign(pp.x)<.5||q.y<.002)continue;
   float dz=abs(pp.z-q.x-.10*fold(pp.y*.7+float(i)*.3));
   float jag=.084+.022*texture(grime,pp.zy*vec2(5.,9.)).r;
   if(dz<jag&&pp.y<q.z-.03)discard;
   torn=max(torn,(1.-smoothstep(jag,jag+.035,dz))*step(pp.y,q.z+.05));
  }
 }
 SCAR
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float side=step(.5,COLOR.a);
 vec3 a=gr(pp,on,.27),b=gr(pp,on,1.9);
 vec3 st=streak(pp,on);
 float dist=length(VERTEX),near=1.-smoothstep(3.,14.,dist);
 vec3 n=NORMAL;
 float crease=0.;
 float low=1.-smoothstep(.0,.7,pp.y-1.34);
 if(side>.5){
  vec2 m=vec2(UV.x*13.1,(1.-UV.y)*2.6);
  float e=.012;
  float h=field(m)*1.5,hx=field(m+vec2(e,0.))*1.5,hy=field(m+vec2(0.,e))*1.5;
  vec2 g=vec2(hx-h,hy-h)/e;
  mat3 mv=mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX);
  n=normalize(n+mv*vec3(0.,-g.y,sign(on.x)*g.x));
  crease=clamp(-h*45.,-.4,.6);
  vec3 k=texture(art,UV).rgb;
  c=mix(c,ink2,smoothstep(.35,.65,k.g));
  c=mix(c,ink,smoothstep(.35,.65,k.r));
  // сварные швы полотнищ и светлый кант
  float seam=abs(fract(m.x/2.62)-.5)*2.62;
  c*=1.-.10*(1.-smoothstep(.0,.012+fwidth(m.x),abs(seam-1.31+.02)));
 }else{
  vec3 q=pp;float k=a.r;
  // брезент: заломы хранения, мелкая мятость, швы полотнищ двойной строчкой, саржевое плетение
  vec2 u=abs(on.y)>.62?q.xz:(abs(on.x)>.6?q.zy:q.xy);
  vec2 wu=u+vec2(texture(grime,u*.31).r,texture(grime,u*.29+.4).r)*.06;
  // заломы: ломаные линии под разными углами, каждая живёт на своём пятне
  vec2 r1=mat2(vec2(.88,.47),vec2(-.47,.88))*wu,r2=mat2(vec2(.42,-.91),vec2(.91,.42))*wu;
  float c1=mix(1.,abs(fract(r1.x*1.35+.35*d_tri(r1.y*.8)+.13)-.5)*2.,smoothstep(.45,.62,d_n(wu*1.9+3.)));
  float c2=mix(1.,abs(fract(r2.x*2.1+.30*d_tri(r2.y*1.3)+.4)-.5)*2.,smoothstep(.48,.66,d_n(wu*2.3+11.)));
  float c3=d_n(wu*17.+3.);
  float cr1=1.-smoothstep(0.,.055,c1),cr2=1.-smoothstep(0.,.075,c2);
  float h=-cr1*.0022-cr2*.0016+c3*.0009*near+texture(grime,u*1.3).r*.004+d_n(wu*vec2(4.,3.))*.010;
  // складка-квадрат от хранения свёртком
  vec2 fq=abs(fract(u/vec2(.62,.54)+.13)-.5)*vec2(.62,.54);
  float fl=max(1.-smoothstep(0.,.010,fq.x),1.-smoothstep(0.,.010,fq.y))*smoothstep(.35,.6,b.r+.2*a.r);
  h-=fl*.0022;
  float sz=abs(fract(q.z/.98+.35)-.5)*.98,px=fwidth(q.z)+.0004;
  float sew=abs(on.z)<.75?1.:0.;
  float lap=(1.-smoothstep(.020,.024+px,sz))*sew;
  h+=lap*.0016;
  float stitch=((1.-smoothstep(.0016,.0030+px,abs(sz-.006)))+(1.-smoothstep(.0016,.0030+px,abs(sz-.017))))*sew*step(.35,fract((abs(on.y)>.62?q.x:q.y)*95.))*(1.-smoothstep(.002,.006,px));
  h-=stitch*.0008;
  n=normalize(mix(n,bump(n,VERTEX,h),.9));
  float tw=sin((u.x+u.y)*1500.)*.5+.5;
  tw=mix(.5,tw,(1.-smoothstep(.0006,.0016,fwidth(u.x)+fwidth(u.y))));
  c*=.84+.22*tw;
  c*=.80+.42*a.r;
  c=mix(c,c*1.45+.012,(cr1*.55+cr2*.35+fl*.5)*smoothstep(.35,.7,b.g+.15));
  c=mix(c,c*.72,lap*.45);
  c=mix(c,vec3(.33,.31,.24),stitch*.7);
  // разводы от стёкшей воды и пыль на верхе
  c*=1.-.22*smoothstep(.55,.9,st.b)*(1.-abs(on.y));
  c=mix(c,vec3(.24,.22,.18),smoothstep(.6,1.,on.y)*(.10+.22*a.g));
  crease=(cr1*.5+cr2*.25-.12);
 }
 float weave=texture(grime,(abs(on.x)>.5?pp.zy:pp.xy)*vec2(21.,19.)).r;
 c*=1.-.10*crease;
 if(!FRONT_FACING)c=mix(c,vec3(.42,.43,.42),.75)*.55;
 c=mix(c,vec3(.55,.54,.50),torn*.8);
 c*=.95+.10*weave*near;
 float film=road(pp,on,a);
 float tail=smoothstep(8.5,11.7,pp.z)*(1.-smoothstep(1.4,3.6,pp.y))*.3;
 float d=clamp((film*.4+low*(.12+.30*a.r)+tail*(.4+a.r)+smoothstep(.55,.95,st.b)*(.08+.18*smoothstep(3.95,2.6,pp.y))+smoothstep(.5,.8,b.g*(.5+a.r))*(low*.5+.05)+.04+.10*a.r)*grime_gain,0.,.85);
 vec3 mud=vec3(.155,.133,.107)*(.65+.6*a.r)*mix(1.,.5,wet);
 ALBEDO=mix(mix(c,mud,d*.8),vec3(.78),frost(on,a,b));
 ROUGHNESS=mix(.46+.12*a.r+.25*d,.20+.1*a.r,wet*.8);
 SPECULAR=.42;
 METALLIC=0.;
 NORMAL=n;
 AO=clamp(1.-crease*.5,.5,1.);
 AO_LIGHT_AFFECT=.35;
}
