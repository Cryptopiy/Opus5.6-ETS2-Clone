// Смятие. crash.gd каждый кадр пишет карту dent_map 32x12 (RGBAF), шейдер восстанавливает по ней форму металла.
// Строки: 0 сечения передка (низ, верх, потёртость, цвет) x=-1.2+.2k; 1,2 борта тягача слева и справа z=-5+.4k (низ, верх, царапины, кабина);
// 3 (толчок в заднюю стенку, его перекос, низ, верх)(просадка крыши, перегиб рамы, -, -)(стекло: x, y, трещины, прогиб)(боковые стёкла: лево, право, -, -);
// 4,5 борта прицепа z=-1.5+.58k (выпирание, отрыв низа рад, прореха, вмятина); 6 (выпирание передней стенки, x, y, вид прицепа)(гофра обечайки, угол, z, -)(перегиб рамы, -, -, -)(смятие торца контейнера, перекос, -, -);
// 7 матрицы «узел -> барьер» по три строки: кабина, рама, прицеп, груз; 8 барьер (полудлина, высота, есть ли, -)
uniform int dent_n=0;
uniform sampler2D dent_map:filter_nearest,repeat_disable;
vec4 dm(int x,int y){return texelFetch(dent_map,ivec2(x,y),0);}
vec4 dl(float x,int y){int i=int(floor(x));return mix(dm(i,y),dm(i+1,y),x-float(i));}
float d_s(float a,float b,float x){return clamp((x-a)/(b-a),0.,1.);}
float d_h(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float d_n(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(d_h(i),d_h(i+vec2(1,0)),f.x),mix(d_h(i+vec2(0,1)),d_h(i+vec2(1,1)),f.x),f.y);}
// складка: пила с чуть скруглённым изломом, период 1, размах -1..1
float fold(float x){return asin(.972*sin(x*6.2831853))*.7494;}
float d_tri(float x){return abs(fract(x)-.5)*4.-1.;}
float ridge(float v){return smoothstep(.70,1.,abs(v));}
// ---- кабина и рама тягача. core=1: двигатель и лонжероны сдвигаются целиком. mark: излом, растяжение, контакт
vec3 cab_field(vec3 p,float gain,float core,out vec3 mark){
 mark=vec3(0.);
 vec3 d=vec3(0.);
 float ax=abs(p.x),sg=p.x<0.?-1.:1.;
 float wx=smoothstep(.50,1.08,ax);
 vec4 s=dl(clamp((p.x+1.2)*5.,0.,11.999),0)*vec4(gain,gain,1.,1.);
 float cl=mix(s.x,s.y,d_s(.45,1.0,p.y));
 float ct=max(0.,cl*.58-.10);
 // выше кромки барьера смятие спадает, на уровне кромки залом
 float c=mix(cl,ct,d_s(1.24,2.12,p.y));
 c=mix(c,ct*.45,d_s(2.12,3.30,p.y));
 c=mix(c,ct*.16,d_s(3.30,4.10,p.y));
 float nz=d_n(p.yz*vec2(1.7,2.1)+vec2(sg*3.,7.));
 float S=0.,cr=0.;
 float zf=-5.07+.055*max(0.,p.y-1.7);
 if(c>.004){
  float in_=core*(1.-smoothstep(.50,.62,ax));
  float ce=max(0.,cl-.50);
  float L=.55+1.45*c;
  float u=clamp((p.z-zf)/L,0.,1.);
  float q=1.-u;
  float dz=c*pow(q,1.35);
  float k=1.-1.35*c/L*pow(q,.35);
  if(in_>0.){
   float eng=mix(cl,ce,d_s(-5.05,-4.42,p.z))*(1.-d_s(-2.95,-1.75,p.z));
   dz=mix(dz,eng,in_);k=mix(k,1.,in_);
  }
  d.z+=dz;
  S=sqrt(max(0.,1.-k*k));
  // борта: гармошка поперёк удара, фаза ломается по высоте ромбами
  float la=.40-.10*S;
  // шаг складок плывёт, часть из них гаснет или сливается
  float f1=fold(p.z/.47+.30*d_tri(p.y*.80+.2+sg*.1)+1.15*(nz-.5));
  float a=S*.105*smoothstep(.12,.80,d_n(vec2(p.y*1.5+sg*5.,p.z*1.9)))+S*.018;
  // поперёк крупных складок лист ломается ещё раз, мельче и под углом
  float f1b=fold((p.z*.62+p.y*.78)/.29+1.3*d_n(p.yz*2.3+sg*9.));
  d.x+=sg*wx*(a*(f1+.40)+.05*S*sin(3.14159*u)+S*S*(.016*f1b+.007*fold((p.z*.88-p.y*.47)/.155+1.4*d_n(p.yz*3.3+sg*4.))*smoothstep(.35,.8,d_n(p.yz*2.1+9.))+.012*(d_n(p.yz*5.7+sg)-.5)));
  // крыша, пол и полки: волны по длине
  float f2=fold(p.z/.46+.16*d_tri(p.x*.8)+.4*(nz-.5));
  float top=smoothstep(3.30,3.62,p.y);
  d.y+=S*.060*f2*(top+.35*(1.-smoothstep(1.0,1.22,p.y)))*(1.-in_);
  // лоб: крупные косые заломы и горизонтальный излом у кромки барьера
  float n2=d_n(p.xy*1.3+3.);
  float g1=fold(p.y/.52+.30*d_tri(p.x*.62+.15)+.9*(n2-.5));
  float g2=fold((p.x*.83+p.y*.56)/.61+.5*n2);
  float g3=fold((p.x*-.71+p.y*.70)/.38+.7*n2);
  float af=(.010+.050*clamp(c*1.2,0.,1.))*q*q*q*(1.-in_);
  // второй масштаб: мелкие заломы лучами от крупных и вмятины с ладонь
  float n3=d_n(p.xy*3.1+11.);
  float g4=fold((p.x*.93-p.y*.37)/.185+1.3*n3)*smoothstep(.30,.75,d_n(p.xy*2.2+17.));
  float g5=(d_n(p.xy*6.5+2.)-.5)*2.;
  d.z+=af*(.60*g1+.42*g2+.24*g3+.15*g4+.20*g5);
  // кромка: мелкая гофра на последних сантиметрах
  float edge=pow(q,9.)*clamp(c*2.,0.,1.);
  d.x+=sg*wx*edge*.010*fold(p.y/.083+n2*2.);
  d.y+=-c*.12*d_s(1.3,3.3,p.y)*q-c*.05*q*(1.-d_s(.3,1.,p.y));
  d.x*=1.-.6*in_;
  float crf=max(max(ridge(g1),ridge(g2)*.8),ridge(g3)*.5)*clamp(c*1.6,0.,1.)*q*q;
  cr=max(crf,max(ridge(f1),ridge(f1b)*.55)*S*wx);
  cr=max(cr,ridge(f2)*S*top);
  // прямой контакт с бетоном
  mark.z=s.z*smoothstep(.10,.0,u)*(1.-d_s(1.20,1.55,p.y));
 }
 // борта: продавленная полоса с продольными заломами
 float kz=clamp((p.z+5.)*2.5,0.,14.999);
 vec4 r=dl(kz,sg<0.?1:2);
 float dep=mix(r.x,r.y,d_s(.70,1.10,p.y))*(1.-d_s(1.22,1.75,p.y));
 dep=max(dep,r.w*d_s(1.5,2.1,p.y));
 dep*=gain;
 if(dep>.001||r.z>.01){
  float h1=fold(p.y/.27+.35*nz+.12*d_tri(p.z*.7));
  float h2=fold(p.z/.62+.5*d_n(p.yz*1.1));
  d.x-=sg*smoothstep(.45,1.15,ax)*dep*(1.+.13*h1+.10*h2);
  float sd=clamp(dep*4.,0.,1.);
  cr=max(cr,max(ridge(h1),ridge(h2)*.7)*sd*wx);
  S=max(S,sd*.7*wx);
  mark.z=max(mark.z,r.z*smoothstep(1.02,1.16,ax)*(1.-d_s(1.26,1.40,p.y)));
 }
 // задняя стенка: груз или контейнер упёрся в кабину
 vec4 e=dm(0,3);
 float rr=max(0.,e.x+e.y*p.x)*gain;
 if(rr>.001&&p.z>-3.9){
  float wz=d_s(-3.9,-2.37,p.z);
  float wy=d_s(e.z-.5,e.z,p.y)*(1.-d_s(e.w,e.w+.6,p.y));
  float kk=1.4*rr*pow(wz,.4)/1.5*wy;
  float s2=sqrt(clamp(kk*1.4,0.,1.));
  d.z-=rr*pow(wz,1.4)*wy;
  float f3=fold(p.z/.56+1.7*nz)*smoothstep(.15,.75,d_n(vec2(p.y*1.7+sg*4.,p.z*2.1)));
  float g4=fold(p.y/.80+1.6*d_n(p.xy*vec2(.9,.7)+2.));
  d.x+=sg*wx*s2*.040*(f3+.3)*smoothstep(.0,.6,wz);
  d.y+=smoothstep(3.3,3.7,p.y)*s2*.045*f3;
  d.z+=.06*s2*g4*smoothstep(-2.6,-2.4,p.z);
  cr=max(cr,ridge(f3)*s2*wx);
  S=max(S,s2*.8);
 }
 vec4 m=dm(1,3)*gain;
 d.y-=m.x*d_s(2.6,3.9,p.y)*(1.-d_s(-4.2,-2.4,p.z));
 float fr=max(0.,-2.0-p.z);
 d.y-=core*m.y*fr*fr;
 mark.x=cr;mark.y=S;
 return d;
}
// для салона: тот же рисунок, но не глубже полуметра, иначе панель уходит за камеру
vec3 dent(vec3 p){vec3 m;vec3 d=cab_field(p,1.,0.,m);float l=length(d);return p+d*(min(l,.42+.1*l)/max(l,1e-4));}
