shader_type spatial;
// Стены: UV в метрах, COLOR.rgb оттенок (0.5 нейтрально), COLOR.a 1 чисто, меньше: потёк под подоконником, VERTEX.y высота от земли
#include "res://house_common.gdshaderinc"
uniform sampler2D tex:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D nrm:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D under:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float tile=4.65;
uniform float relief=1.;
uniform float gloss=.9;
uniform float mixing=0.;
uniform float render=0.;   // штукатурка: 1, цвет берётся из вершины
uniform float moss=.5;
uniform vec3 grade=vec3(1.);
uniform float dull=0.;    // приглушить цвет
uniform float flatten=0.; // сгладить контраст текстуры
uniform float wet;
uniform float snow;
varying float h;
varying float seed;
void vertex(){
 h=VERTEX.y;
 vec3 o=MODEL_MATRIX[3].xyz;
 seed=fract(o.x*.071+o.z*.053)*17.;
}
void fragment(){
 vec2 uv=UV/tile;
 vec3 a=texture(tex,uv).rgb;
 vec3 m=texture(nrm,uv).rgb;
 float big=fbm3(UV*.33+seed),mid=fbm3(UV*1.7+seed*3.),fine=tn(UV*vec2(31.,27.));
 if(mixing>0.){
  vec2 q=uv+vec2(.37,.61);
  vec3 b=texture(tex,q).rgb;
  float w=smoothstep(.45,.55,fbm3(UV*.9+4.)+(lum(b)-lum(a))*.55);
  a=mix(a,b,w);m=mix(m,texture(nrm,q).rgb,w);
 }
 vec3 col=mix(a,vec3(.235,.135,.085),flatten)*grade;
 col=mix(col,vec3(lum(col)),dull);
 float rough=gloss;
 vec2 nm=(m.xy*2.-1.)*relief;
 vec3 tint=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2))*4.6;
 float low=1.-smoothstep(.05,1.25,h+(mid-.5)*1.1);
 float foot=1.-smoothstep(.0,.42,h+(mid-.5)*.5);
 if(render>.5){
  col=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2))*mix(.62,1.22,smoothstep(.10,.42,lum(a)))*mix(.88,1.06,big);
  // отставшая штукатурка у цоколя и углов, под ней кирпич
  float p=fbm3(UV*.62+seed*1.7+(mid-.5)*.9)+.30*exp(-max(h,0.)*1.25)-.10*big+(fbm3(UV*4.3)-.5)*.20;
  float edge=smoothstep(.735,.752,p+.03*fine);
  float rim=smoothstep(.700,.735,p+.03*fine)*(1.-edge)*float(render>1.5);
  vec3 br=texture(under,UV/4.65).rgb;
  col=mix(col*(1.-.28*rim),br*1.05,edge*float(render>1.5));
  nm+=vec2(dFdx(p),-dFdy(p))*0.;
 }else col*=tint;
 // каждый дом чуть своего оттенка
 float own=fract(seed*1.37);
 col*=mix(vec3(.88,.92,.97),vec3(1.10,1.02,.92),own)*mix(.90,1.08,fract(seed*3.71));
 // тон кладки гуляет крупными пятнами
 col*=mix(mix(vec3(.74,.74,.77),vec3(1.18,1.14,1.07),smoothstep(.25,.72,big*.7+mid*.3)),vec3(1.03),step(.5,render)*.55);
 // копоть под карнизом, потёки, брызги грязи, зелень понизу
 float drip=tn(vec2(UV.x*9.,UV.y*.55))*.6+tn(vec2(UV.x*23.,UV.y*.8))*.4;
 float streak=(1.-COLOR.a)*smoothstep(.28,.70,drip);
 streak+=.20*smoothstep(.58,.82,drip)*smoothstep(.3,.7,big);
 col=mix(col,col*vec3(.40,.39,.37),clamp(streak,0.,1.)*.75);
 col=mix(col,col*vec3(.50,.47,.40)+vec3(.010,.008,.004),low*.62);
 col=mix(col,vec3(.060,.050,.034)*(.6+.8*fine),foot*.60);
 float green=moss*smoothstep(.50,.74,mid*.55+big*.3+low*.36);
 col=mix(col,col*vec3(.62,.80,.42)+vec3(.008,.014,.002),green*.75);
 float salt=smoothstep(.66,.80,big+.25*mid*low)*(1.-render)*.22;
 col=mix(col,vec3(lum(col))*1.5+.05,salt);
 col*=mix(1.,.55,wet*(.35+.65*low));
 float cap=snow*smoothstep(.45,.75,(INV_VIEW_MATRIX*vec4(NORMAL,0.)).y+.12*fine);
 col=mix(col,vec3(.80,.85,.92),max(cap,snow*foot*.7));
 ALBEDO=col;
 NORMAL=bumped(NORMAL,VERTEX,UV,vec2(nm.x,-nm.y));
 ROUGHNESS=mix(rough,.52,wet*.7);
 SPECULAR=.28;
 AO=mix(1.,.72,low*.6)*mix(.75,1.,smoothstep(.05,.30,lum(a)));
 AO_LIGHT_AFFECT=.25;
}
