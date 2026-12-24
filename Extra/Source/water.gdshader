shader_type spatial;
render_mode cull_disabled;
uniform sampler2D noise_tex:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D ridge:filter_linear,repeat_disable;
uniform vec3 far_pos;
uniform vec3 air_color=vec3(.4,.5,.6);
uniform float haze=.00006;
uniform float grey;
uniform float clock;
uniform float origin;
uniform float rain;
uniform vec3 deep=vec3(.010,.030,.038);
varying vec3 w;
// сумма бегущих волн: рябь, ветровая волна, полосы ветра
float h1(vec2 p){p=mod(p,4096.);p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float n1(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x),f.y);}
float slope_at(vec2 q){return textureLod(ridge,(q-far_pos.xz+13000.)/26000.,0.).r*smoothstep(760.,1300.,q.x);}
void vertex(){w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;w.z-=origin;TANGENT=vec3(1.,0.,0.);BINORMAL=vec3(0.,0.,-1.);}
void fragment(){
 vec2 p=w.xz;float d=length(VERTEX);
 // порывы ветра пятнами, гладкие дорожки вдоль ветра
 vec2 wd=normalize(vec2(.55,1.));vec2 al=vec2(dot(p,wd),dot(p,vec2(wd.y,-wd.x)));
 float gust=smoothstep(.34,.72,n1(al*vec2(.0042,.0105)+clock*vec2(-.020,.004))*.62+n1(al*vec2(.017,.041)+clock*vec2(-.05,0.))*.38);
 float slick=smoothstep(.60,.80,n1(al*vec2(.0026,.031)+vec2(clock*-.006,3.))*.7+n1(al*vec2(.011,.12))*.3)*(1.-.55*rain);
 float fp=d*d*.00065/max(2.,abs((INV_VIEW_MATRIX[3].xyz-(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz).y));
 vec2 g=vec2(0.);
 float amp=1.;vec2 dir=wd;float k=.17;
 for(int i=0;i<9;i++){
  if(k*fp>3.)break; // дальше волны мельче пикселя
  float ph=dot(p,dir)*k+clock*sqrt(9.8*k)*.62+n1(p*k*.23+float(i)*7.)*3.2;
  float fade=1.-smoothstep(.9,3.,k*fp);
  g+=dir*cos(ph)*.044*amp*fade;
  k*=1.62;amp*=.93;dir=normalize(mat2(vec2(cos(1.1+float(i)),sin(1.1+float(i))),vec2(-sin(1.1+float(i)),cos(1.1+float(i))))*dir+wd*.55);
 }
 vec2 a=texture(noise_tex,p*.043+clock*vec2(.011,.018)).xy*2.-1.;
 vec2 b=texture(noise_tex,p*.151-clock*vec2(.019,.026)).xy*2.-1.;
 vec2 c=texture(noise_tex,p*.0117+clock*vec2(.004,.006)).xy*2.-1.;
 float near=1.-smoothstep(60.,420.,d);
 g+=(a+b)*.17*near+c*.10*(1.-smoothstep(6.,40.,fp));
 g*=mix(.42,1.45,gust)*mix(1.,.28,slick);
 float rough=mix(.07,.19,smoothstep(40.,1500.,d))+.15*gust+.05*rain-.05*slick;
 g=clamp(g,-.9,.9);
 NORMAL_MAP=vec3(g*.5+.5,1.);
 // отражение берега: луч от воды идёт по карте высот склонов
 vec3 v=normalize((INV_VIEW_MATRIX*vec4(-VERTEX,0.)).xyz);
 vec3 nw=normalize(vec3(g.x*.6,1.,-g.y*.6));
 vec3 r=reflect(-v,nw);
 float rl=max(length(r.xz),.05);vec2 rd=r.xz/rl;float tr=max(r.y,.004)/rl;
 float best=0.,far_t=900.;
 float t=260.;
 for(int i=0;i<6;i++){float q=slope_at(p+rd*t)/t;if(q>best){best=q;far_t=t;}t*=1.52;}
 float sh=(1.-smoothstep(best-.07-rough*.5,best+.05+rough*.5,tr))*smoothstep(.01,.06,best);
 float mist=1.-exp(-(far_t+d)*haze*1.2);
 float fr=.045+.955*pow(1.-clamp(dot(nw,v),0.,1.),5.)*(1.-rough*1.1);
 vec3 land=mix(air_color*mix(vec3(.13,.17,.13),vec3(.17,.20,.19),grey),air_color,mist);
 ALBEDO=deep*mix(vec3(1.2,1.25,1.05),vec3(1.),gust);
 // барашки на порывах
 float foam=0.;
 if(fp<5.&&gust>.01){
 float crest=n1(al*vec2(.42,.17)+clock*vec2(-.55,.02))*.6+n1(al*vec2(1.3,.6)+clock*vec2(-.8,0.))*.4;
 crest*=mix(1.,.72+.42*n1(al*vec2(7.,2.6)+3.),1.);
 foam=smoothstep(.74,.86,crest)*gust*(1.-smoothstep(1.,5.,fp))*(.12+.36*rain);
 }
 ALBEDO=mix(ALBEDO,vec3(.5,.55,.56),foam*.8);
 EMISSION=land*fr*sh*(1.-foam);
 METALLIC=0.;ROUGHNESS=mix(rough,.7,foam);SPECULAR=.62*(1.-sh);
 ALPHA=1.; // вода рисуется после непрозрачных: экранные отражения давали на ней тёмную крошку
}
