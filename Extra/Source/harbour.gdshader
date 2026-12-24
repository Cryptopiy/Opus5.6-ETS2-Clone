shader_type spatial;
#include "res://tint.gdshaderinc"
// Площадка порта. UV=(d,s) в метрах. UV2.x: 0 асфальт, 1 бетонные плиты, 2 лоток, 3 рельс, 4 обочина у воды. COLOR.rgb краска разметки, COLOR.a её сила
uniform sampler2D yard:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stone:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D tar:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D tar_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D worn:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D slab:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D slab_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stain:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float rain;
uniform float snow;
uniform float clock;
void vertex(){TANGENT=vec3(1.,0.,0.);BINORMAL=vec3(0.,0.,-1.);}
float lum(vec3 c){return dot(c,vec3(.3,.6,.1));}
float line(float d,float w){float f=max(fwidth(d)*.7,.006);return 1.-smoothstep(w-f,w+f,abs(d));}
vec2 ripple(vec2 p,float t){
 vec2 g=floor(p),f=fract(p)-.5;float h=th(g+3.);float a=fract(t*1.35+h*7.);
 vec2 c=(vec2(th(g+11.),th(g+29.))-.5)*.5;vec2 d=f-c;float r=length(d);
 float w=sin((r-a*.42)*70.)*exp(-abs(r-a*.42)*26.)*(1.-a)*step(r,.48);
 return d/max(r,.01)*w;
}
// дуги резины: спаренные следы грузовиков, повёрнутые клетки
float arcs(vec2 p,float cell,float sd){
 vec2 g=floor(p/cell),f=fract(p/cell)-.5;float o=0.;
 float h=th(g+sd);if(h<.42)return 0.;
 vec2 c=(vec2(th(g+sd+3.),th(g+sd+9.))-.5)*1.5;float R=cell*(.34+.55*th(g+sd+17.));
 float r=length(f-c)*cell-R;float n=tn(p*vec2(1.7)+sd);
 for(int i=0;i<2;i++){float x=r-float(i)*2.05;float k=max(line(x-.17,.115),line(x+.17,.115));o=max(o,k*(i==0?1.:.75));}
 vec2 e=smoothstep(vec2(.5),vec2(.30),abs(f));
 return o*e.x*e.y*smoothstep(.22,.62,n)*(h-.30)*1.35;
}
void fragment(){
 vec2 p=UV;float kind=UV2.x;float x=p.x,s=p.y;
 float dist=length(VERTEX);float far=smoothstep(35.,170.,dist);
 float n1=tn(p*vec2(.23,.11)),n2=tn(p*2.7),n3=tn(p*.061+4.),n4=tn(p*.47+17.);
 vec2 q=mat2(vec2(.956,.292),vec2(-.292,.956))*p;
 float g1=lum(texture(tar,p*.31).rgb)/.33,g2=lum(texture(tar,q*.77).rgb)/.33;
 float grain=mix(g1*.45+g2*.55,1.,far*.65);
 float w1=lum(texture(stain,p*.053).rgb),w2=lum(texture(stain,q*.19).rgb);
 float wl=lum(texture(worn,q/6.3).rgb)/.155;
 float conc=clamp(kind,0.,1.)*step(kind,1.5)+step(3.5,kind);
 // асфальт
 vec3 a=vec3(.172,.169,.162)*mix(.80,1.20,n3)*clamp(.42+.60*grain,.3,1.7)*mix(1.,clamp(wl,.45,1.45),.5);
 float cp=floor(s/41.)+floor(x/13.)*7.;float ph=th(vec2(cp,5.));
 vec2 pc=vec2(fract(x/13.)*13.-6.5-(ph-.5)*4.,fract(s/41.)*41.-14.-ph*13.);
 vec2 dp=abs(pc)-vec2(1.2+3.2*fract(ph*7.),1.6+7.*fract(ph*13.));float pd=max(dp.x,dp.y)+.02*(n2-.5);
 float pm=step(.52,ph)*(1.-smoothstep(-.012,.012,pd)),ps=step(.52,ph)*line(pd,.03);
 a=mix(a,vec3(.082)*(.5+.55*g2),pm*.8);
 float wob=(tn(vec2(s*.11,floor(x/7.7)*3.))-.5)*.3;
 float jt=line(fract(x/7.7+.31)*7.7-3.85+wob,.02)*step(.40,tn(vec2(s*.03,floor(x/7.7)*5.)));
 float jk=floor(s/27.);float jc=line(s-jk*27.-th(vec2(jk,2.))*20.-(tn(vec2(x*.5,jk*3.))-.5)*1.4,.02)*step(.35,tn(vec2(x*.07,jk*9.)));
 float tl=clamp(jt+jc+ps*.8,0.,1.);
 a=mix(a,vec3(.030,.030,.032)*(.7+.5*n2),tl*.85);
 // бетонные плиты 5 x 5
 vec2 sl=p/vec2(5.,5.);vec2 si=floor(sl),sf=(fract(sl)-.5)*5.;float sh=th(si+31.);
 vec3 st=texture(slab,p*.21+sh*3.).rgb;
 st=mix(vec3(.30),st,.62);vec3 b=mix(vec3(lum(st)),st,.40)*vec3(1.02,.99,.94)*(.88+.26*sh)*(.80+.28*w2)*1.12;
 vec2 jd=abs(abs(sf)-2.5);float jw=min(jd.x,jd.y);float sj=1.-smoothstep(.010,.010+max(fwidth(jw),.008),jw);
 float halo=1.-smoothstep(.0,.55,jw);
 b*=1.-.16*halo*n4;b=mix(b,vec3(.045,.044,.042),sj*.80);
 float ck=step(.62,fract(sh*7.))*line((sf.x*cos(sh*40.)+sf.y*sin(sh*40.))+(tn(p*.9+sh*9.)-.5)*1.7,.008);b*=1.-.6*ck;
 vec3 col=mix(a,b,conc);
 // общая грязь, масло, резина
 float lane=abs(abs(mod(x+400.,3.9)-1.95)-.95);
 float truck=(1.-smoothstep(.15,.6,lane))*(.35+.65*n1)*mix(.18,.05,conc);
 col*=1.-truck;
 col*=.84+.24*w1;
 vec2 oc=floor(p/6.);float oh=th(oc+77.);vec2 of=fract(p/6.)-.5-(vec2(th(oc+5.),th(oc+8.))-.5)*.6;
 float oil=step(.66,oh)*(1.-smoothstep(.05,.05+.13*oh,length(of*vec2(1.,.8))+.10*(n2-.5)));
 col=mix(col,col*vec3(.30,.29,.30),oil*.8);
 float rub=max(arcs(p,31.,2.),arcs(p+vec2(13.,9.),23.,41.)*.85);
 rub=max(rub,arcs(q+vec2(7.,3.),41.,63.)*.8);
 col=mix(col,vec3(.034,.033,.034),rub*.74);
 // краска
 float chips=lum(texture(stain,p*.47+.2).rgb);
 float paint=COLOR.a*clamp(1.05-.85*smoothstep(.40,.85,(1.-chips)*1.1+.45*n2+.25*n4-.25)-.5*rub,.10,1.);
 vec3 ink=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2))*(.70+.30*grain);
 col=mix(col,ink,paint*.88);
 float metal=0.,ro=.88;
 if(kind>1.5&&kind<2.5){ // водоотводной лоток с решёткой
  float u=fract(s/.05),v=abs(x-round(x/100.)*0.-UV2.y);
  float slot=smoothstep(.25,.35,u)*(1.-smoothstep(.65,.75,u))*(1.-smoothstep(.095,.105,v));slot=mix(slot,.42*(1.-smoothstep(.095,.105,v)),smoothstep(.006,.02,fwidth(s)));
  float rim=smoothstep(.13,.14,v);
  col=mix(vec3(.105,.098,.090)*(.6+.8*w2),vec3(.004),slot);col=mix(col,b*.8,rim);metal=.5*(1.-rim);ro=mix(.55,.9,slot);
  float jn=1.-smoothstep(.004,.012,abs(fract(s)-.5)-.488+.0);col*=mix(1.,.6,step(.49,abs(fract(s)-.5)));
 }
 if(kind>2.5&&kind<3.5){ // рельс крана в пазу
  float v=abs(x-UV2.y);float head=1.-smoothstep(.050,.056,v);float slot=smoothstep(.05,.06,v)*(1.-smoothstep(.10,.11,v));
  vec3 rl=mix(vec3(.17,.10,.065)*(.6+.7*w2),vec3(.48,.47,.45),1.-smoothstep(.024,.036,v));
  col=mix(col,rl,head);col=mix(col,vec3(.012,.011,.010),slot);
  float steel=smoothstep(.10,.11,v)*(1.-smoothstep(.16,.165,v));col=mix(col,vec3(.13,.085,.06)*(.6+.7*w2),steel*.8);
  metal=head*.8;ro=mix(.88,.34,head);
 }
 // вода
 float low=n3*.44+n1*.24+n4*.22+(1.-w1)*.30+.06*(1.-smoothstep(.2,.8,lane))-.05*pm+.07*halo*conc;
 float puddle=smoothstep(.590,.665,low);
 float film=wet*clamp(.62+.25*n1+puddle,0.,1.);float pool=puddle*smoothstep(.30,.95,wet);
 col*=mix(1.,.44,film*(1.-.35*paint));
 col=mix(col,col*.50+vec3(.004,.0045,.004),pool);
 // снег на площадке: сплошной покров с проталинами и следами, край рваный
 float sz=.30*tn(p*.21+5.)+.26*tn(p*.83)+.20*tn(p*2.7+3.)+.14*tn(p*vec2(7.,6.))+.10*tn(p*15.);
 float path=smoothstep(.55,.9,tn(vec2(p.x*.42,p.y*.021)+17.));
 float ice=snow*smoothstep(.36,.54,sz+.10-.26*path);
 ALBEDO=mix(col,vec3(.78,.82,.89)*(.94+.08*n2),ice);
 vec3 nf=texture(tar_n,q*.77).xyz*2.-1.,ns=texture(slab_n,p*.21+sh*3.).xyz*2.-1.;
 vec2 nn=mix(nf.xy*.85,ns.xy*.70,conc)*(1.-far*.75);
 nn+=vec2(sf.x*step(jd.x,.03),-sf.y*step(jd.y,.03))*.05*conc*(1.-far);
 nn*=1.-film*.55;nn*=1.-pool*.96;
 if(rain>.01){float cl=1.-smoothstep(6.,26.,dist);if(cl>0.)nn+=(ripple(p*7.,clock)+ripple(p*11.+3.7,clock*1.2)+ripple(p*17.+9.,clock*1.1)*.7)*.55*rain*cl*(.25+pool);}
 NORMAL_MAP=vec3(clamp(nn,-1.,1.)*.5+.5,1.);NORMAL_MAP_DEPTH=1.;
 float dry=ro-.10*rub-.18*tl*(1.-conc)-.08*paint-.24*oil;
 ROUGHNESS=mix(mix(dry,mix(.30+.12*grain*(1.-conc)+.06*w2,.030,pool),clamp(film,0.,1.)),.6,ice);
 SPECULAR=mix(.30,.5,film);METALLIC=metal*(1.-film*.5);
}
