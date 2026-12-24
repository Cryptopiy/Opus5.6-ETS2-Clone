shader_type spatial;
render_mode cull_disabled;
#include "res://tint.gdshaderinc"
uniform sampler2D tar:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D tar_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D worn:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D bumps:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D edge_tex:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D edge_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wear:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D flaws:filter_linear_mipmap_anisotropic,repeat_disable;
uniform float wet;
uniform float snow;
uniform float rain;
uniform float clock;
varying vec3 vp;
void vertex(){vp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;TANGENT=vec3(1.,0.,0.);BINORMAL=vec3(0.,0.,-1.);}
float lum(vec3 c){return dot(c,vec3(.3,.6,.1));}
float line(float d,float w){float f=max(fwidth(d)*.7,.008);return 1.-smoothstep(w-f,w+f,abs(d));}
vec2 ripple(vec2 p,float t){ // круги от капель
 vec2 g=floor(p),f=fract(p)-.5;vec2 o=vec2(0.);
 float h=th(g+3.);float a=fract(t*1.35+h*7.);
 vec2 c=(vec2(th(g+11.),th(g+29.))-.5)*.5;vec2 d=f-c;float r=length(d);
 float w=sin((r-a*.42)*70.)*exp(-abs(r-a*.42)*26.)*(1.-a)*step(r,.48);
 return d/max(r,.01)*w;
}
float indoors(float s){return max(smoothstep(3117.,3135.,s)*(1.-smoothstep(3545.,3563.,s)),max(smoothstep(5207.,5225.,s)*(1.-smoothstep(5495.,5513.,s)),smoothstep(9467.,9485.,s)*(1.-smoothstep(9855.,9873.,s))));}
void fragment(){
 float dry=1.-indoors(UV.y);float damp=wet*mix(.18,1.,dry);float frost=snow*dry;float drizzle=rain*dry;
 vec2 p=UV;float x=abs(p.x),s=p.y,hw=UV2.x,e=UV2.y;
 float far=smoothstep(35.,160.,length(VERTEX));
 float n1=tn(p*vec2(.9,.16)),n2=tn(p*3.1),n3=tn(vec2(p.x*.33,p.y*.031)+4.),n4=tn(p*.62+17.);
 vec2 q=mat2(vec2(.956,.292),vec2(-.292,.956))*p;
 float g1=lum(texture(tar,p*.36).rgb)/.226,g2=lum(texture(tar,q*.83).rgb)/.226;
 float grain=mix(g1*.45+g2*.55,1.,far*.6);
 vec3 wt=texture(worn,p/vec2(5.5,5.5)).rgb;float wl=lum(wt)/.046;
 // полоса и колеи
 float lane=x-1.94-hw*.5;lane=mix(lane,mod(lane+1.94,3.88)-1.94,hw);
 float rail=abs(abs(lane+.05*sin(s*.21))-.92);
 float rut=1.-smoothstep(.10,.52,rail);
 float oil=(1.-smoothstep(.0,.42,abs(lane)))*(.4+.6*n1);
 // основа: мелкая крошка, продольные полосы от колёс, накатанные колеи светлее, масло темнее
 float l1=tn(vec2(p.x*4.6,p.y*.045)),l2=tn(vec2(p.x*13.,p.y*.09)),l3=tn(vec2(p.x*1.3,p.y*.021)+8.);
 vec3 a=vec3(.099,.097,.093)*mix(.84,1.16,n3)*(1.+.20*(l1-.5)+.12*(l2-.5)+.20*(l3-.5));
 a*=clamp(.52+.48*grain,.45,1.5)*mix(1.,clamp(wl,.6,1.25),.16);
 a*=1.+.15*rut*(.4+.6*l1)-.20*oil*(.5+.5*l3);
 a=mix(a,a*vec3(1.09,1.02,.93),n4*.5);
 // дефекты: отпечатки 3.9x7.8 м по полосам, выбор и отражение случайны
 float li=hw>.5?sign(p.x)*(1.+floor((x-.49)/3.88)):sign(p.x);
 float sh=s+th(vec2(li,5.))*7.8;float cell=floor(sh/7.8);
 vec2 sel=vec2(cell,li*3.7);float h1=th(sel),h2=th(sel+17.),h3=th(sel+41.);
 vec2 uv=vec2(clamp(lane/3.9+.5,.0,1.),fract(sh/7.8));
 if(h2>.5)uv.x=1.-uv.x;if(h3>.5)uv.y=1.-uv.y;
 float many=s>18300.&&s<20400.?.62:(hw>.5?.36:.44);
 vec4 fl=vec4(0.);
 if(h1<many){
  float id=floor(fract(h1*57.31)*8.);if(hw>.5&&id==1.)id=5.;
  vec2 scale=vec2(1./(3.9*4.),1./(7.8*2.));
  vec2 org=vec2(mod(id,4.),floor(id*.25));
  fl=textureGrad(flaws,(org+clamp(uv,vec2(.004,.002),vec2(.996,.998)))*vec2(.25,.5),dFdx(p)*scale,dFdy(p)*scale);
  fl.r*=1.35;
 }
 float pm=fl.g,crack=clamp(fl.r,0.,1.),tarline=clamp(fl.b,0.,1.);
 a=mix(a,vec3(.060,.060,.061)*(.55+.45*g2)*(1.+.12*(l1-.5)),pm*.80);
 a=mix(a,vec3(.175,.168,.155)*(.7+.3*grain),fl.a*.42*(1.-pm));
 a*=1.-.86*crack;
 // продольный стык полос и редкие поперечные швы
 float wob=(tn(vec2(s*.13,2.))-.5)*.10+(tn(vec2(s*1.7,9.))-.5)*.04;
 float joint=line(p.x-(hw>.5?sign(p.x)*4.37:0.)-.15+wob*.5,.011)*smoothstep(.40,.62,tn(vec2(s*.031,5.)));
 a*=1.-.55*joint*(1.-pm);
 a=mix(a,vec3(.024,.024,.026)*(.7+.5*n2),tarline*.90);
 // разметка
 float chips=texture(wear,p*.68).g;
 float stripe=line(x-e+.54,.078);
 float dash=smoothstep(-.03,.03,sin(s*.54)-.39);
 float sep=line(x,.075)*(1.-hw)*dash;
 float paint=max(stripe,max(sep,hw*max(line(x-.55,.09),line(x-4.37,.078)*dash)));
 float faded=clamp(1.08-.9*smoothstep(.55,1.05,chips*2.4+n2*.55+.35*grain-.25)-.60*crack,.06,1.);
 vec3 ink=vec3(.60,.595,.565)*(.80+.24*grain);
 if(sep>0.&&s>6000.&&s<11000.)ink=vec3(.66,.36,.045)*(.8+.24*grain);
 a=mix(a,ink,paint*faded*.92*(1.-tarline*.8));
 // край: рваная кромка, гравий и пыль
 float rag=x-e-.30+.34*(tn(p*vec2(1.,.8))-.5)+.20*(n2-.5);
 float edge=smoothstep(-.03,.07,rag);
 float dust=smoothstep(-1.15,-.05,rag)*(.35+.65*n2);
 vec3 gr=texture(edge_tex,p*.62).rgb*pow(lum(texture(edge_tex,p*.135+.2).rgb)/.42,1.5);gr=mix(vec3(lum(gr)),gr,.65)*vec3(.60,.575,.53)*(.66+.5*tn(p*.43));
 a=mix(a,vec3(.205,.180,.145)*(.6+.5*grain),dust*.42*(1.-edge));
 a=mix(a,gr,edge);
 // вода: сначала колеи и низины
 float ln=tn(vec2(p.x*1.15,p.y*.11)+9.)*.6+tn(vec2(p.x*2.3,p.y*.34))*.4;
 float low=ln*.62+n3*.16+n2*.07+rut*.17+.14*smoothstep(e-1.5,e-.2,x)-.10*pm;
 float puddle=smoothstep(.54,.76,low)*(1.-edge*.5);
 float film=damp*clamp(.55+.35*rut+puddle,0.,1.);
 float pool=smoothstep(.45,.95,puddle)*smoothstep(.35,.95,damp);
 a*=mix(1.,.46,film*(1.-.35*paint));
 a=mix(a,a*.75,pool);
 // снег: валик у кромки и между колеями, в колеях мокрая каша, край рваный из комков
 float nz=.34*tn(p*vec2(1.3,.42)+11.)+.28*tn(p*vec2(3.9,1.7)+3.)+.20*tn(p*vec2(9.,5.))+.18*clamp(g1*.8,0.,1.);
 float bed=max(smoothstep(e-1.9,e-.35,x),(1.-rut)*(.50+.22*l3)+.10*smoothstep(.5,.0,abs(lane)));
 float ice=frost*smoothstep(.50,.66,bed+(nz-.46)*1.05);
 float mush=frost*smoothstep(.30,.62,bed+(nz-.46)*1.3)*(1.-ice);
 vec3 slush=vec3(.235,.238,.242)*(.65+.7*nz);
 a=mix(a,slush,mush*.72);
 vec3 packed=mix(vec3(.50,.52,.545),vec3(.79,.83,.90),smoothstep(.62,.95,bed+(nz-.46)*.9))*(.92+.13*n2);
 ALBEDO=mix(a,packed,ice);
 vec3 nf=texture(tar_n,q*.83).xyz*2.-1.;vec3 nw=texture(bumps,p/5.5).xyz*2.-1.;vec3 ne=texture(edge_n,p*.62).xyz*2.-1.;
 vec2 nn=mix(nf.xy*.62+nw.xy*.16,ne.xy*1.2,edge)*(1.-far*.75);
 vec2 dc=vec2(dFdx(fl.r),dFdy(fl.r));nn+=clamp(vec2(dc.x,-dc.y)*1.2,-.5,.5)*(1.-far)*(1.-film*.8);
 nn*=1.-film*.55;nn*=1.-pool*.96;
 if(drizzle>.01){float cl=1.-smoothstep(6.,26.,length(VERTEX));if(cl>0.)nn+=(ripple(p*7.,clock)+ripple(p*11.+3.7,clock*1.2)+ripple(p*17.+9.,clock*1.1)*.7)*.55*drizzle*cl*(.25+pool);}
 if(frost>.01){vec2 dz=vec2(tn(p*vec2(9.,5.)+vec2(.35,0.))-tn(p*vec2(9.,5.)-vec2(.35,0.)),tn(p*vec2(9.,5.)+vec2(0.,.35))-tn(p*vec2(9.,5.)-vec2(0.,.35)));nn=mix(nn,-dz*.9,max(ice,mush*.6)*(1.-far));}
 NORMAL_MAP=vec3(clamp(nn,-1.,1.)*.5+.5,1.);
 NORMAL_MAP_DEPTH=1.;
 float dryr=.90-.13*rut-.30*tarline-.10*paint-.04*pm;
 ROUGHNESS=mix(mix(dryr,mix(.24+.09*grain,.05,pool),clamp(film,0.,1.)),.62,ice);ROUGHNESS=mix(ROUGHNESS,.30,mush*.6);
 SPECULAR=mix(.30,.5,film);
}
