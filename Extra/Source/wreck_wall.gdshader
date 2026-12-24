shader_type spatial;
// Барьер полигона: литой бетон, полосы краской, сколы, трещины и следы лака в месте удара. UV: метры вдоль и вверх
uniform sampler2D conc:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D conc_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grime:filter_linear_mipmap_anisotropic,repeat_enable;
uniform vec4 hits[4];     // x вдоль, y высота, z радиус, w сила
uniform vec3 smear:source_color=vec3(.1,.2,.3);
uniform float wet=0.;
uniform float snow=0.;
uniform mat4 to_head=mat4(1.);
// взгляд из кабины: бетон не виден внутри салона, который мнётся слабее кузова
bool in_cab(vec3 q){return abs(q.x)<1.27&&q.y>.95&&q.y<4.&&q.z>-4.98&&q.z<-2.2;}
varying vec3 pp;
varying vec3 hp;
varying vec3 on;
uniform vec4 shove[5];    // блоки: x сдвиг от машины, y разворот, z наклон, w сдвиг вдоль
float dmg(vec3 p){float m=0.;for(int i=0;i<4;i++){vec2 d=(p.xy-hits[i].xy)/vec2(max(.05,hits[i].z),.62);m=max(m,hits[i].w*exp(-dot(d,d)*1.3));}return m*mix(.86,1.,smoothstep(-.45,.25,p.z));}
vec3 h3(vec3 p){p=fract(p*vec3(.1031,.1030,.0973));p+=dot(p,p.yxz+33.33);return fract((p.xxy+p.yxx)*p.zyx);}
// объёмные куски бетона: x отколот ли, y расстояние до края куска, z случайное число, w глубина
vec4 lump(vec3 p,float sz){
 vec3 q=p/sz+vec3(.35*sin(p.y*9.+p.z*4.),.35*sin(p.x*7.+p.z*6.),.3*sin(p.x*8.+p.y*5.))*.5;
 vec3 i=floor(q),f=fract(q);float a=9.,b=9.;vec3 best=vec3(0.),id=vec3(0.);
 for(int z=-1;z<2;z++)for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){vec3 o=vec3(float(x),float(y),float(z));vec3 r=h3(i+o+17.);vec3 d=o+r-f;float l=dot(d,d);if(l<a){b=a;a=l;best=(i+o+r)*sz;id=r;}else if(l<b)b=l;}
 float m=dmg(best),top=smoothstep(.62,.06,1.26-best.y);
 float g=step(fract(id.x*7.31+id.y*3.7),m*m*(.20+.85*top));
 return vec4(g,sqrt(b)-sqrt(a),id.z,g*(.030+.16*top*(.35+.65*fract(id.z*5.3))));
}
float crackle(vec3 p,float sz){
 vec3 q=p/sz+vec3(texture(grime,p.xy*.41).r,texture(grime,p.xy*.37+.4).r,texture(grime,p.zy*.40+.7).r)*.55;
 vec3 i=floor(q),f=fract(q);float a=9.,b=9.;
 for(int z=-1;z<2;z++)for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){vec3 o=vec3(float(x),float(y),float(z));vec3 d=o+h3(i+o+5.)-f;float l=dot(d,d);if(l<a){b=a;a=l;}else if(l<b)b=l;}
 return (sqrt(b)-sqrt(a))*sz;
}
float rift(vec3 p){
 // сквозная трещина по блоку напротив удара
 float r=0.;
 for(int i=0;i<3;i++){if(hits[i].w<.42)continue;float x=hits[i].x+.16*sin(p.y*5.1+float(i)*2.)+.05*sin(p.y*17.+p.z*6.)+.10*sin(p.z*4.+float(i))+(texture(grime,vec2(p.y*.6+float(i)*.3,p.z*.5)).r-.5)*.12;
  r=max(r,(1.-smoothstep(.35,1.,abs(p.x-x)/(.004+.011*hits[i].w)))*step(fract(float(i)*.37+hits[i].x*3.1),.75));}
 return r;
}
float spall(vec3 p,float m){
 float n=texture(grime,p.xy*.55+.2).r*.55+texture(grime,p.xy*1.7).r*.30+texture(grime,p.xy*4.7).g*.15;
 float edge=smoothstep(.16,.0,1.26-p.y)*.30;
 return smoothstep(.62,.72,m*.62+n*.42+edge*m);
}
void vertex(){
 pp=VERTEX;on=NORMAL;
 float m=dmg(pp);
 if(m>.02){
  float s=smoothstep(.45,.8,m*.62+texture(grime,pp.xy*.55+.2).r*.42+smoothstep(.16,.0,1.26-pp.y)*.30*m);
  vec4 l=lump(pp,.21);
  // к середине сечения: у общих рёбер направление одно, поэтому грани не расходятся
  vec3 core=normalize(vec3(0.,.50-pp.y,-pp.z*1.15)+1e-4);
  VERTEX+=core*(s*.030+l.w*(.72+.28*smoothstep(.0,.25,l.y)))*step(.05,pp.y);
 }
 int b=int(clamp(floor((pp.x+5.2)/2.08),0.,4.));
 vec4 sh=shove[b];
 vec3 o=vec3(-4.16+2.08*float(b),0.,-.62);
 VERTEX-=o;
 float ca=cos(sh.z),sa=sin(sh.z);
 VERTEX.yz=vec2(ca*VERTEX.y+sa*VERTEX.z,ca*VERTEX.z-sa*VERTEX.y);NORMAL.yz=vec2(ca*NORMAL.y+sa*NORMAL.z,ca*NORMAL.z-sa*NORMAL.y);
 ca=cos(sh.y);sa=sin(sh.y);
 VERTEX.xz=vec2(ca*VERTEX.x+sa*VERTEX.z,ca*VERTEX.z-sa*VERTEX.x);NORMAL.xz=vec2(ca*NORMAL.x+sa*NORMAL.z,ca*NORMAL.z-sa*NORMAL.x);
 VERTEX+=o+vec3(sh.w,0.,-sh.x);
 hp=(to_head*MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
vec3 bump(vec3 n,vec3 v,float h){vec3 dx=dFdx(v),dy=dFdy(v);vec3 r1=cross(dy,n),r2=cross(n,dx);float det=dot(dx,r1);vec3 g=sign(det)*(dFdx(h)*r1+dFdy(h)*r2);vec3 r=abs(det)*n-g;float l=dot(r,r);return l>1e-24?r/sqrt(l):n;}
void fragment(){
 if(in_cab(hp)&&in_cab((to_head*vec4(INV_VIEW_MATRIX[3].xyz,1.)).xyz))discard;
 vec3 w=pow(abs(on),vec3(4.));w/=w.x+w.y+w.z;
 vec2 u=w.z>.5?pp.xy:(w.y>.5?pp.xz:pp.zy);
 vec3 base=texture(conc,u*.42).rgb;
 float lum=dot(base,vec3(.3,.6,.1));
 vec3 c=vec3(.40,.395,.375)*(.55+.9*lum);
 float a=texture(grime,u*.37).r,b=texture(grime,u*2.1).r;
 float drip=texture(grime,vec2(u.x*1.6,u.y*.16)).b;
 c*=.82+.32*a;
 c*=1.-.20*smoothstep(.6,.95,drip)*smoothstep(1.3,.5,pp.y)*w.z;
 c*=1.-.45*smoothstep(.30,.0,pp.y)*(.4+a);
 // поры и стык опалубки
 float pore=smoothstep(.70,.80,texture(grime,u*5.1).g);
 c*=1.-.35*pore;
 float h=-pore*.004+a*.004;
 // полосы
 if(abs(on.z)>.6&&pp.y>.52&&pp.y<1.04){
  float st=fract((pp.x+(pp.y-.52)*.75)/.62);
  float edge_=fwidth(pp.x)*1.2;
  float y=smoothstep(.0,edge_,st)*(1.-smoothstep(.5,.5+edge_,st));
  vec3 k=mix(vec3(.030,.030,.032),vec3(.62,.40,.045),y);
  float worn=smoothstep(.62,.80,b*.50+a*.38+pore*.25);
  c=mix(c,k*(.75+.45*a),.93*(1.-worn));
 }
 float m=dmg(pp),s=spall(pp,m);
 vec4 lp=vec4(0.);float net=0.;
 if(m>.02){lp=lump(pp,.21);s=max(s,lp.x);net=(1.-smoothstep(.002,.007+.004*m,crackle(pp,.46)))*smoothstep(.10,.55,m+.35*(a-.5));}
 float rf=rift(pp);
 // скол: светлый излом со щебнем
 float agg=texture(grime,u*6.3).r;
 vec3 raw=mix(vec3(.47,.455,.42),vec3(.27,.26,.25),smoothstep(.45,.6,agg))*(.8+.4*b);
 c=mix(c,raw,s);
 h+=-s*.030+s*agg*.014;
 // трещины от удара
 float cr=0.;
 for(int i=0;i<4;i++){
  if(hits[i].w<.2)continue;
  vec2 d=pp.xy-hits[i].xy;float r=length(d);float an=atan(d.y,d.x);
  float wob=texture(grime,vec2(an*.31+float(i),r*.4)).r*1.4;
  float k=abs(fract(an*1.27+wob)-.5);
  float few=step(.45,fract(sin(floor(an*1.27+wob)*91.7+hits[i].x*13.)*437.5));
  cr=max(cr,few*smoothstep(.016,.0,k*r)*(1.-smoothstep(.3,1.,r/(hits[i].z*(1.2+wob))))*hits[i].w);
 }
 cr*=.25+.75*smoothstep(-.3,.2,pp.z);
 c*=1.-.7*cr*(1.-s);
 h-=cr*.008;
 net*=1.-s;
 c*=1.-.72*net;h-=net*.006;
 c*=1.-.90*rf;h-=rf*.012;
 // куски темнее в глубине и светлее по свежей кромке
 c*=1.-.35*lp.x*smoothstep(.0,.35,lp.y)*(.4+.6*lp.z);
 // лак, резина и пыль, втёртые в грань
 float sm=m*(1.-s)*smoothstep(.45,.75,texture(grime,vec2(u.x*.31,u.y*3.3)).b+.3*a-.1);
 c=mix(c,mix(smear,vec3(.03),step(.55,b)),sm*.62);
 float puddled=wet*(.55+.45*smoothstep(.3,.7,a));
 c*=1.-.45*puddled;
 float white=snow*smoothstep(.5,.9,on.y)*smoothstep(.25,.5,a);
 ALBEDO=mix(c,vec3(.8),white);
 ROUGHNESS=mix(.88-.08*b,.32,puddled*.8);
 SPECULAR=.35;
 vec3 n=texture(conc_n,u*.42).xyz*2.-1.;
 float near=1.-smoothstep(4.,25.,length(VERTEX));
 vec3 fl=normalize(cross(dFdx(VERTEX),dFdy(VERTEX)));if(dot(fl,VERTEX)>0.)fl=-fl;
 vec3 nn=normalize(mix(NORMAL,fl,lp.x*.85));
 NORMAL=normalize(mix(nn,bump(nn,VERTEX,h),near));
}
