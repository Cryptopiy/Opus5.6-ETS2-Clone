// Общая часть материалов тягача и прицепов: смятие, грязь, рельеф из высоты
#include "res://dent.gdshaderinc"
instance uniform vec3 pivot=vec3(0.); // опорная точка отделяемой детали в координатах своего узла
instance uniform float zone=0.;       // 0 не мнётся, 1 кабина, 2 рама и подножки, 3 прицеп, 4 груз, 5 штора, 11..14 то же, но деталь оторвана
instance uniform float held=1.;       // доля смятия, застывшая в момент отрыва
instance uniform vec3 warp=vec3(0.);  // собственный изгиб оторванной детали: дуга по x, скручивание, заломы
uniform float wet=0.;
uniform float snow=0.;
uniform float grime_gain=1.;
uniform sampler2D grime:filter_linear_mipmap_anisotropic,repeat_enable;
varying vec3 pp;
varying vec3 on;
varying float hurt;
vec3 clip_wall(vec3 q,int k){
 if(dm(0,8).z<.5)return q;
 vec4 a=dm(k*3,7),b=dm(k*3+1,7),c=dm(k*3+2,7);
 vec4 h=vec4(q,1.);
 vec3 w=vec3(dot(a,h),dot(b,h),dot(c,h));
 float hw=(w.y<.34?mix(.60,.50,d_s(.22,.34,w.y)):mix(.50,.40,d_s(.34,1.18,w.y)))+.012;
 float hl=dm(0,8).x,ht=dm(0,8).y+.01;
 vec3 n=w;
 if(abs(w.x)<hl&&w.y<ht&&w.z<hw&&w.z>-hw){
  float df=hw-w.z,du=ht-w.y,ds=hl-abs(w.x);
  if(df<du*1.6&&df<ds)n.z=hw;
  else if(du<ds)n.y=ht;
  else n.x=sign(w.x)*hl;
 }
 vec3 t=n-w;
 return q+a.xyz*t.x+b.xyz*t.y+c.xyz*t.z;
}
vec3 box_field(vec3 p,float z,out vec3 mark){
 mark=vec3(0.);
 vec3 d=vec3(0.);
 float sg=p.x<0.?-1.:1.,ax=abs(p.x);
 float kz=clamp((p.z+1.5)/.58,0.,22.999);
 vec4 s=dl(kz,sg<0.?4:5);
 vec4 f=dm(0,6);
 int kind=int(f.w+.5);
 float hog=dm(2,6).x;
 float bell=(p.z-2.0)/1.6;
 d.y+=hog*exp(-bell*bell);
 if(z>4.5){
  // штора: выпирание, отрыв нижней кромки, прорехи
  float t=clamp((3.87-p.y)/2.6,0.,1.04);
  float pr=pow(max(0.,sin(3.14159*pow(min(t,1.),.72))),.7);
  float n=d_n(p.zy*vec2(1.3,1.1));
  float loose=s.y;
  d.x+=sg*s.x*mix(pr,t,clamp(loose*2.,0.,1.));
  float a=loose*(.55+.45*t);
  float len=2.6*t;
  d.x+=sg*sin(a)*len;d.y+=(1.-cos(a))*len;
  float f1=fold(p.z/.62+.3*n+.10*d_tri(p.y*.7));
  float am=clamp(loose*1.6+s.x*1.2,0.,1.);
  d.x+=sg*am*t*.045*f1;
  float tm=dm(1,8).x;
  d.x+=sg*clamp(loose,0.,1.)*t*t*.05*sin(p.z*2.1+tm*5.)*exp(-tm*.5);
  mark.x=ridge(f1)*am*.35;mark.y=am;
  for(int i=0;i<4;i++){
   vec4 q=dm(i,9);
   if(q.w*sg<.5)continue;
   float open=q.y*(1.-d_s(q.z-.9,q.z,p.y));
   float dz=p.z-q.x-.10*fold(p.y*.7+float(i)*.3);
   float e=max(0.,1.-abs(dz)/1.1);
   d.z+=(dz<0.?-1.:1.)*open*e*e;
   d.x+=sg*open*(.55+.35*d_n(vec2(p.y*2.3,float(i))))*exp(-abs(dz)*3.2);
   mark.y=max(mark.y,exp(-abs(dz)*7.)*step(.001,open));
  }
  return d;
 }
 if(z>3.5){
  // контейнер: торец смят, гофра сложилась
  vec4 e=dm(3,6);
  float c=max(0.,e.x+e.y*p.x)*mix(1.,e.z,d_s(1.3,3.9,p.y));
  if(c>.002){
   float L=.45+1.9*c,u=clamp((p.z+.92)/L,0.,1.),q=1.-u;
   float k=1.-1.4*c/L*pow(q,.4);
   float S=sqrt(max(0.,1.-k*k));
   d.z+=c*pow(q,1.4);
   float n=d_n(p.yz*1.7+sg*2.);
   float f1=fold(p.z/.46+1.5*n+.3*d_n(p.yz*.7));
   d.x+=sg*smoothstep(.95,1.14,ax)*S*.085*(f1+.25);
   d.y+=smoothstep(3.85,4.02,p.y)*S*.07*fold(p.z/.44+1.4*d_n(vec2(p.x*1.1,p.z*.6)));
   float g=fold(p.y/.85+1.7*d_n(p.xy*vec2(.9,.6)+5.))*.7+fold(dot(p.xy,vec2(.62,.45))+1.1*d_n(p.xy*.8))*.5;
   d.z+=.075*clamp(c*2.,0.,1.)*q*q*q*g;
   mark.x=max(ridge(f1)*S*smoothstep(.95,1.14,ax),ridge(g)*q*q*clamp(c*2.,0.,1.));
   mark.y=S;mark.z=q*q*q*q*clamp(c*3.,0.,1.)*.18;
  }
 }else{
  if(kind==0&&p.z<-1.30&&p.y>1.2){
   float x=(p.x-f.y)/1.30,y=(p.y-f.z)/1.75;
   float dome=max(0.,1.-x*x)*max(0.,1.-y*y);
   float g=fold(p.x/(.62+.2*d_h(vec2(floor((p.y-1.357)/.43),7.)))+d_h(vec2(floor((p.y-1.357)/.43),5.)));
   // доски стенки гнутся по отдельности: у каждой свой прогиб и ступенька на стыке
   float row=floor((p.y-1.357)/.43);
   float own=d_h(vec2(row,3.))-.5;
   d.z-=f.x*pow(dome,.55)*(1.+.10*g)+f.x*own*.30*sqrt(dome);
   d.x+=f.x*own*.10*dome;
   mark.x=ridge(g)*clamp(f.x*2.,0.,1.)*dome;mark.y=clamp(f.x*2.,0.,1.);
  }
  if(kind==1){
   vec4 e=dm(1,6);
   vec2 r=p.xy-vec2(0.,2.501);
   float R=length(r);
   if(e.x>.001&&R>.80&&R<1.5&&p.y>1.55){
    float an=atan(r.x,r.y);
    float env=exp(-pow((p.z-e.z)/1.15,2.));
    float side=.30+.70*pow(max(0.,.5+.5*cos(an-e.y)),1.3);
    // главный залом и два неровных по сторонам; по окружности линия ломается ромбом
    float nn=d_n(vec2(an*1.7+3.,p.z*.9));
    float zz=(p.z-e.z)+.30*d_tri(an*.6366+.25)+.55*(nn-.5);
    float f1=fold(zz/1.02+.5);
    float a=e.x*env*side*(.55+1.3*nn)*1.35;
    d.xy-=r/R*a*(f1*.60+.40);
    mark.x=ridge(f1)*clamp(a*7.,0.,1.);mark.y=clamp(a*6.,0.,1.);
   }
   if(f.x>.001&&p.z<-.2){
    // вмятина переднего днища
    vec2 o=(p.xy-f.yz)/.85;
    float w=exp(-dot(o,o)*1.4)*d_s(-.2,-1.1,p.z);
    // залом дугой ниже центра и две лучевые складки к ободу
    float g=fold(o.y*.62+.35*o.x*o.x+.4*d_n(o*1.3+4.)+.1);
    d.z+=f.x*w*(1.+.16*g);
    mark.x=max(mark.x,ridge(g)*w*.7);mark.y=max(mark.y,w);
   }
  }
 }
 if(s.w>.001){
  float h=fold(p.y/.33+.3*d_n(p.yz*1.4));
  float h2=fold(p.z/.7+.4*d_n(p.yz));
  d.x-=sg*smoothstep(.5,1.18,ax)*s.w*(1.+.14*h+.12*h2);
  mark.x=max(mark.x,max(ridge(h),ridge(h2))*clamp(s.w*4.,0.,1.));
  mark.y=max(mark.y,clamp(s.w*4.,0.,1.));
  mark.z=max(mark.z,clamp(s.w*3.,0.,1.)*smoothstep(1.05,1.2,ax)*(1.-d_s(1.25,1.45,p.y)));
 }
 return d;
}
vec3 bentp(vec3 p,out vec3 mark){
 float z=zone;bool off=z>9.5;if(off)z-=10.;
 vec3 q;
 if(z<2.5){
  // зеркала на кронштейнах сами не мнутся, едут за стойкой
  bool arm=z<1.5&&abs(p.x)>1.315;
  q=p+cab_field(arm?vec3(sign(p.x)*1.22,p.y>2.5?2.9:2.3,-4.60):p,held,z>1.5?1.:0.,mark);
  if(arm)mark=vec3(0.);
 }
 else q=p+box_field(p,z,mark)*held;
 if(!off)q=clip_wall(q,z<1.5?0:(z<2.5?1:(z>3.5&&z<4.5?3:2)));
 else if(warp!=vec3(0.)){
  vec3 o=p-pivot;
  q.z+=warp.x*o.x*o.x;
  q.y+=warp.y*o.x*o.z;
  float g=fold(o.x/.41+.3*d_tri(o.y*1.4)+pivot.z);
  q.z+=warp.z*g;q.y+=warp.z*.6*fold(o.x/.33+.2);
  mark.x=max(mark.x,ridge(g)*clamp(warp.z*22.,0.,1.));
 }
 return q;
}
float bend(inout vec3 v,inout vec3 n){
 if(dent_n<=0||zone<.5)return 0.;
 vec3 m;
 vec3 d=bentp(v,m);
 if(length(d-v)<.0006)return 0.;
 vec3 t=normalize(abs(n.y)<.9?cross(n,vec3(0.,1.,0.)):cross(n,vec3(1.,0.,0.)));
 vec3 b=cross(n,t);
 vec3 c=cross(bentp(v+t*.02,m)-d,bentp(v+b*.02,m)-d);
 n=normalize(mix(n,c/max(length(c),1e-6),.95));
 v=d;
 return 1.;
}
#define BEND vec3 bo=VERTEX+pivot;vec3 bn=NORMAL;pp=bo;on=NORMAL;hurt=bend(bo,bn);VERTEX=bo-pivot;NORMAL=bn;
// нормаль смятой поверхности в каждой точке кадра, поэтому изломы резкие при любой сетке
vec3 crumple(vec3 n,float w,mat3 mv,bool front,out vec3 mark){
 mark=vec3(0.);
 if(dent_n<=0||zone<.5||hurt<=0.)return n;
 vec3 u=normalize(on);
 vec3 t=normalize(abs(u.y)<.9?cross(u,vec3(0.,1.,0.)):cross(u,vec3(1.,0.,0.)));
 vec3 b=cross(u,t);
 vec3 m2;
 float e=clamp(w*.6,.0045,.05);
 vec3 d=bentp(pp-(t+b)*e*.5,mark);
 vec3 c=cross(bentp(pp+(t-b)*e*.5,m2)-d,bentp(pp+(b-t)*e*.5,m2)-d);
 float l=length(c);
 if(l<1e-9)return n;
 vec3 r=normalize(mv*(c/l));
 return front?r:-r;
}
#define SCAR if(isnan(NORMAL.x))NORMAL=VIEW;vec3 mark;vec3 pw=fwidth(pp);NORMAL=crumple(NORMAL,max(pw.x,max(pw.y,pw.z)),mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX),FRONT_FACING,mark);
vec3 gr(vec3 p,vec3 n,float s){
 vec3 w=pow(abs(n),vec3(4.));w/=w.x+w.y+w.z;
 return texture(grime,vec2(p.z,-p.y)*s).rgb*w.x+texture(grime,p.xz*s+.37).rgb*w.y+texture(grime,vec2(p.x,-p.y)*s+.61).rgb*w.z;
}
vec3 streak(vec3 p,vec3 n){
 float w=smoothstep(.35,.65,abs(n.x));
 vec2 u=vec2(mix(p.x,p.z,w),-p.y*.22);
 return .5*(texture(grime,u*1.9+.13).rgb+texture(grime,u*vec2(4.7,2.3)).rgb);
}
vec3 bump(vec3 n,vec3 v,float h){
 vec3 dx=dFdx(v),dy=dFdy(v);
 vec3 r1=cross(dy,n),r2=cross(n,dx);
 float det=dot(dx,r1);
 vec3 g=sign(det)*(dFdx(h)*r1+dFdy(h)*r2);
 vec3 r=abs(det)*n-g;float l=dot(r,r);
 return l>1e-24?r/sqrt(l):n;
}
// снежный налёт на верхних гранях
float frost(vec3 n,vec3 a,vec3 b){return snow*smoothstep(.40,.85,n.y)*smoothstep(.22,.55,a.r+.35*b.r-.1);}
// дорожная плёнка снизу и факелы за колёсами (тягач z -3.65 и 0, прицеп 8.14..10.72)
float road(vec3 p,vec3 n,vec3 a){
 float low=1.-smoothstep(.30,1.25+.55*a.r,p.y);
 float sp=0.;
 float up=1.-smoothstep(.35,1.35,p.y);
 float q=p.z+3.65;sp+=smoothstep(.30,.62,q)*(1.-smoothstep(.62,1.6,q));
 q=p.z;sp+=smoothstep(.30,.62,q)*(1.-smoothstep(.62,1.6,q));
 q=p.z-10.72;sp+=smoothstep(-.2,.6,q);
 return clamp(low*(.16+.62*a.r)+sp*up*(.25+.5*a.r)+.10*(1.-smoothstep(.3,.8,p.y)),0.,1.);
}
// сколы: x грунт, y голый металл, z тёмная кромка. Идут по изломам, у контакта ложатся вдоль скольжения
vec3 chips(vec3 m,vec3 a,vec3 b,vec3 p,vec3 n){
 if(m.x+m.y+m.z<.01)return vec3(0.);
 float g=b.r*.55+b.g*.45;
 vec2 u=abs(n.x)>.55?p.zy:p.xy;
 float fine=texture(grime,u*5.3).r;
 // лак лопается кусками, а не сплошной нитью вдоль излома
 float mx=smoothstep(.62,1.,m.x);
 float where=smoothstep(.42,.66,a.g*.6+b.b*.4+.10*m.y);
 float k=mx*(.50+.75*m.y)*smoothstep(.15,.7,m.y+mx*.4)*where;
 float chip=smoothstep(.60,.74,k*.72+g*.42+fine*.12-.12);
 float bare=smoothstep(.78,.92,k*.72+g*.42+fine*.12-.12);
 // смятый участок исцарапан обломками: короткие штрихи под разными углами
 vec2 q1=mat2(vec2(.82,.57),vec2(-.57,.82))*u,q2=mat2(vec2(.34,-.94),vec2(.94,.34))*u;
 float hs=max(texture(grime,vec2(q1.x*3.3,q1.y*.27)).b*step(.55,a.r),texture(grime,vec2(q2.x*2.7,q2.y*.31)+.4).b*step(.5,b.g));
 float nick=smoothstep(.78,.92,hs)*smoothstep(.35,.8,m.y)*.75;
 chip=max(chip,nick);bare=max(bare,nick*.35);
 // царапины вдоль борта либо короткие вразнобой на передке
 float s1=texture(grime,vec2(u.y*2.6,u.x*.16)).b,s2=texture(grime,vec2(u.y*7.,u.x*.5+.3)).b;
 float sc=m.z*smoothstep(.52,.86,s1*.6+s2*.5+m.z*.28+(a.r-.5)*.3);
 chip=max(chip,smoothstep(.15,.6,sc)*.9);bare=max(bare,smoothstep(.62,1.,sc)*smoothstep(.45,.7,fine+.2*a.g)*.7);
 float rim=max(smoothstep(.54,.68,k*.72+g*.42+fine*.12-.12)*(1.-chip),mx*m.y*.22);
 return vec3(chip,bare,rim);
}
