shader_type spatial;
render_mode cull_disabled,fog_disabled,shadows_disabled;
#include "res://tint.gdshaderinc"
uniform sampler2D face:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D relief:filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D mask:filter_linear_mipmap_anisotropic,repeat_disable;
uniform int kind;
uniform vec2 mid;
uniform vec3 air_color=vec3(.4,.5,.6);
uniform vec3 blue=vec3(.22,.33,.50);
uniform float haze=.00006;
uniform float cloud=9000.;
uniform float snow;
uniform float grey;
uniform vec3 veil=vec3(.5);
varying vec3 pos;
varying float keep;
void vertex(){
 vec2 d=VERTEX.xz-mid;
 float ahead=-d.y;
 float x=kind==1&&d.x>0.?smoothstep(760.,1300.,d.x):smoothstep(620.,1650.,abs(d.x));
 float w=max(x,smoothstep(2300.,4300.,abs(ahead))*(kind==1?.0:1.));
 VERTEX.y*=kind==0?mix(1.,1.14,smoothstep(4200.,10500.,length(d))):1.;
 float lowv=kind==1?-14.:VERTEX.y*.10-46.;
 VERTEX.y=mix(lowv,VERTEX.y,w);
 keep=w;
 pos=VERTEX;
}
void fragment(){
 vec3 r=texture(relief,UV).xyz;
 vec3 m=texture(mask,UV).xyz;
 vec3 n=vec3(r.x*2.-1.,0.,r.y*2.-1.);n.y=sqrt(max(.02,1.-n.x*n.x-n.z*n.z));
 float dist=length(VERTEX);
 vec2 xz=pos.xz;
 // две проекции вдоль осей: координаты гладкие, на дальних склонах нет ряби
 vec2 pw=n.xz*n.xz+.02;pw=pw*pw;pw/=pw.x+pw.y;
 vec2 ua=vec2(pos.z,-pos.y*1.15),ub=vec2(pos.x+37.,-pos.y*1.15);
 float near=1.-smoothstep(1800.,5200.,dist);
 #define DUO(K) (texture(face,ua*K).rgb*pw.x+texture(face,ub*K).rgb*pw.y)
 vec3 st=DUO(.0042);float st2=DUO(.0011).g;vec3 st3=DUO(.017);
 float grit=dot(st,vec3(.33))*.6+dot(st3,vec3(.33))*.4*near+.18*(1.-near);
 // рёбра и ложбины вдоль линии ската
 float soft=1.-smoothstep(3500.,9000.,dist);
 // ложбины петляют и сходятся, ровных параллельных полос нет
 float wa=130.*(tn(vec2(ua.x*.0041,pos.y*.0034+5.))-.5)+34.*(tn(vec2(ua.x*.019,pos.y*.013))-.5);
 float wb=130.*(tn(vec2(ub.x*.0041,pos.y*.0034+9.))-.5)+34.*(tn(vec2(ub.x*.019,pos.y*.013+4.))-.5);
 ua.x+=wa;ub.x+=wb;
 float ra=tn(vec2(ua.x*.021,pos.y*.0031))*.55+tn(vec2(ua.x*.058,pos.y*.0075)+7.)*.30+mix(.5,tn(vec2(ua.x*.16,pos.y*.021)+3.),soft)*.15;
 float rb=tn(vec2(ub.x*.021,pos.y*.0031))*.55+tn(vec2(ub.x*.058,pos.y*.0075)+7.)*.30+mix(.5,tn(vec2(ub.x*.16,pos.y*.021)+3.),soft)*.15;
 float rib=ra*pw.x+rb*pw.y;
 float patchy=tn(xz*.0057)*.6+tn(xz*.021+5.)*.4;
 float steep=1.-n.y;
 vec3 rock=mix(vec3(.225,.215,.205),vec3(.315,.300,.280),st2)*(.30+1.55*grit)*(.74+.50*rib);
 if(kind==1){rock*=.66;rock*=mix(.55,1.35,smoothstep(.25,.75,tn(vec2(xz.y*.034,pos.y*.012)+11.)*.6+tn(vec2(xz.y*.11,pos.y*.03))*.4));}
 float c1=tn(xz*.105),c2=tn(xz*.23),c3=tn(xz*.013),c4=tn(xz*.047);
 float glade=tn(vec2(xz.y*.0085,pos.y*.012)+17.)*.65+tn(vec2(xz.y*.026,pos.y*.035)+2.)*.35;
 float crowns=mix(.42+.62*c1+.40*(c2-.5),1.,smoothstep(1500.,7000.,dist)*.55);
 vec3 fir=vec3(.021,.034,.019)*(.50+1.10*crowns)*mix(.74,1.28,c3)*mix(.86,1.14,c4);
 if(kind==2)fir*=vec3(1.5,1.55,1.2);
 if(kind==1){
  // отдельные ели и группы: кроны вытянуты вверх по склону
  float t1=tn(vec2(pos.z*.115,pos.y*.060+xz.x*.045)),t2=tn(vec2(pos.z*.27+5.,pos.y*.13+xz.x*.09));
  fir*=mix(.55,1.75,smoothstep(.3,.7,glade))*(.30+1.05*t1+.75*t2*(1.-smoothstep(2500.,5500.,dist))+.37*smoothstep(2500.,5500.,dist));
 }
 vec3 mead=mix(vec3(.066,.082,.032),vec3(.118,.108,.052),smoothstep(.3,.7,patchy));
 if(kind==2)mead=mix(mead,vec3(.24,.19,.09),step(.55,th(floor(xz/vec2(310.,240.)))));
 mead*=.62+.76*tn(xz*.021+rib);
 float high=smoothstep(560.,1150.,pos.y);
 mead=mix(mead,vec3(.135,.112,.082)*(.6+.8*grit),high*.65*(kind==0?1.:.6));
 float woods=kind==1?.34*(1.-smoothstep(260.,620.,pos.y+160.*(c3-.5)))*(1.-smoothstep(.30,.48,steep)):0.;
 float fo=smoothstep(.34,.60,m.x+woods+(c1-.5)*.30+(c4-.5)*.34-(kind==1?(smoothstep(.54,.68,glade)*.55+smoothstep(.20,.34,steep+(rib-.5)*.3)*.35):0.));
 float rk=clamp((steep-(kind==1?.115:.17)+(rib-.5)*.30+(grit-.42)*.34+high*.09)/.09,0.,1.)*(1.-fo);
 // осыпи под скалами
 float talus=smoothstep(.50,.72,rib+high*.12)*smoothstep(.10,.22,steep)*(1.-fo)*high;
 vec3 col=mix(mead,vec3(.235,.225,.21)*(.55+.8*grit),talus*.7);
 col=mix(col,rock,rk);
 col=mix(col,fir,fo);
 float sn=smoothstep(.36,.58,m.z+(patchy-.5)*.42+(rib-.5)*.26+(.69-r.z)*.55-smoothstep(.20,.40,steep+(grit-.4)*.55)*.62+smoothstep(1500.,2300.,pos.y)*.25);
 // ниже 1500 м снег лежит пятнами в ложбинах, гребни и крутые бока голые
 sn*=mix(1.,smoothstep(.30,.62,smoothstep(780.,1650.,pos.y)+(.5-rib)*.45+(.69-r.z)*.9+(patchy-.5)*.7+(grit-.42)*-.5),kind==0?1.:.55);
 sn=max(sn,snow*smoothstep(.45,.8,n.y)*(1.-fo*.55));
 float drift=.90+.16*(tn(vec2(ua.x*.012,pos.y*.02))*pw.x+tn(vec2(ub.x*.012,pos.y*.02))*pw.y)+.05*(grit-.4);
 col=mix(col,vec3(.79,.83,.90)*drift,sn);
 if(kind==1){
  // тёмная кромка у воды
  col*=mix(.42,1.,smoothstep(1.,11.,pos.y+4.*c2));
 }
 vec3 jit=vec3(tn(xz*.105+9.)-.5,0.,tn(xz*.105+31.)-.5)*(fo*1.5+rk*.7)*(1.-smoothstep(1800.,5200.,dist));
 float ga=tn(vec2((ua.x+6.)*.021,pos.y*.0031))-tn(vec2((ua.x-6.)*.021,pos.y*.0031))+.6*(tn(vec2((ua.x+3.)*.058,pos.y*.0075)+7.)-tn(vec2((ua.x-3.)*.058,pos.y*.0075)+7.));
 float gb=tn(vec2((ub.x+6.)*.021,pos.y*.0031))-tn(vec2((ub.x-6.)*.021,pos.y*.0031))+.6*(tn(vec2((ub.x+3.)*.058,pos.y*.0075)+7.)-tn(vec2((ub.x-3.)*.058,pos.y*.0075)+7.));
 vec3 ribn=vec3(gb*pw.y,0.,ga*pw.x)*-1.5*(1.-fo)*smoothstep(.08,.30,steep);
 n=normalize(n+jit+ribn);
 // под сплошной облачностью солнца нет: склоны различаются светом неба со стороны фьорда
 vec3 ng=normalize(vec3(n.x*1.9,n.y,n.z*1.9));
 col*=mix(1.,.30+.95*max(0.,dot(ng,normalize(vec3(-.45,.72,.38))))+.30*smoothstep(.75,.98,n.y),grey);
 // воздух: голубая дымка по дальности и высоте, облачный слой прячет вершины
 vec3 wp=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
 float hf=exp(-max(0.,wp.y)*.00055);
 float od=dist*haze*mix(.55,1.35,hf);
 float mist=1.-exp(-od);
 float cl=smoothstep(cloud-260.,cloud+240.,wp.y+190.*(tn(xz*.0021+TIME*.004)-.5)*2.+90.*(tn(xz*.0077-TIME*.006)-.5));
 vec3 air=mix(blue,air_color,smoothstep(.15,.85,mist));
 // клочья тумана лежат полосами на склонах и рвутся вдоль гребней
 float drift2=TIME*.0035;
 float w1=tn(vec2((xz.x+xz.y)*.0019+drift2,pos.y*.0115+2.2*tn(vec2(xz.y*.0011+drift2*.5,4.))));
 float w2=tn(vec2((xz.x*.7+xz.y)*.0062-drift2*2.,pos.y*.024+9.));
 float w3=tn(vec2((xz.x*.7+xz.y)*.021+drift2*3.,pos.y*.05+3.));
 float wisp=smoothstep(.50,.80,w1*.62+w2*.27+w3*.11)*smoothstep(8.,70.,pos.y)*(kind==1?1.:.75);
 wisp*=smoothstep(.55,.95,grey)*.88;
 vec3 cloudy=mix(air_color,veil,max(cl,wisp));
 float all=max(mist,max(cl,wisp));
 ALBEDO=col*(1.-all);
 EMISSION=(air*mist*(1.-max(cl,wisp))+cloudy*max(cl,wisp));
 NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
 AO=mix(1.,r.z,.75);AO_LIGHT_AFFECT=.35;
 ROUGHNESS=1.;SPECULAR=mix(.05,.2,sn);
 if(keep<.02)discard;
}
