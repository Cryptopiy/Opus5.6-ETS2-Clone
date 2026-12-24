shader_type sky;
uniform sampler2D suntex :filter_linear_mipmap;
uniform sampler2D clouds :filter_linear_mipmap;
uniform sampler2D dawn :filter_linear_mipmap;
uniform float grey;
uniform float dusk;
uniform float night;
uniform float mist;
uniform float scroll;
uniform vec3 sun;
uniform float intensity;
uniform float storm;
float h21(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h21(i),h21(i+vec2(1,0)),f.x),mix(h21(i+vec2(0,1)),h21(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<5;i++){s+=a*vn(p);p=mat2(vec2(1.62,1.18),vec2(-1.18,1.62))*p+3.1;a*=.5;}return s;}
void sky(){
 vec3 d=EYEDIR;
 float pitch=acos(clamp(d.y,-1.,1.))/3.141593;
 float u=atan(d.x,-d.z)/6.2831853;
 vec2 uv=vec2(fract(u+.59+scroll),pitch);
 vec3 a=texture(suntex,uv).rgb;
 vec3 b=texture(clouds,uv).rgb;
 vec3 c=texture(dawn,vec2(fract(u+.534+scroll),pitch)).rgb;
 vec3 col=mix(min(a*1.64,vec3(3.2))*vec3(.8,.96,1.15),min(c*1.46,vec3(4.))*vec3(1.3,1.,.79),dusk);
 if(grey>.01){
  // пасмурное небо: панорама, поверх неё слои рваных туч с тёмным низом и светлой полосой у горизонта
  vec3 g=b*vec3(.43,.48,.54);float gl0=dot(g,vec3(.3,.6,.1));
  g*=mix(1.,clamp(pow(gl0/.50,.9),.45,1.5),.75);
  float up=max(d.y,0.);vec2 q=d.xz/(up+.16);
  float drift=scroll*55.;
  float big=fbm(q*.55+vec2(drift,drift*.4));float small=fbm(q*1.9+vec2(drift*1.7,-drift)+big*1.6);
  float belly=smoothstep(.34,.70,big*.72+small*.34);
  float shade=mix(1.18,mix(.66,.44,storm),belly)*mix(1.,.84+.36*small,.8);
  g*=mix(1.,shade,smoothstep(.0,.10,d.y));
  g+=vec3(.10,.105,.11)*(1.-belly)*exp(-up*7.)*(1.-.35*storm);
  col=mix(col,g,grey);
 }
 col=mix(col,vec3(.76,.81,.85),mist);
 float l=max(dot(d,sun),0.);
 col+=(1.-grey)*(pow(l,22.)*.28+pow(l,390.)*1.9+smoothstep(.99991,.99997,l)*9.)*mix(vec3(1.),vec3(1.9,1.,.39),dusk);
  float gl=dot(col,vec3(.3,.6,.1));
 vec3 nt=mix(vec3(gl),col,.35)*vec3(.0085,.0112,.0175)+vec3(.0016,.0021,.0036);
 vec3 sp=d*190.;vec3 si=floor(sp);float sh=fract(sin(dot(si,vec3(12.99,78.23,37.72)))*43758.5);
 nt+=vec3(.55,.6,.7)*step(.9965,sh)*(1.-smoothstep(.05,.32,length(fract(sp)-.5)))*(1.-smoothstep(.25,.9,gl))*smoothstep(.02,.25,d.y)*(1.-grey);
 nt+=vec3(.012,.008,.004)*exp(-max(d.y,0.)*9.);
 col=mix(col,nt,night);
 if(AT_CUBEMAP_PASS){
  // нижняя полусфера отдаёт свет, отражённый от земли
  vec3 rim=mix(vec3(.20,.21,.15),vec3(.26,.27,.27),grey)*mix(1.,.03,night)*mix(vec3(1.),vec3(1.25,.95,.70),dusk);
  col=mix(col,rim,smoothstep(.02,-.10,d.y));
 }
 COLOR=col*intensity;
}

