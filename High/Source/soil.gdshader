shader_type spatial;
global uniform float zero_z;
uniform sampler2D grass:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D grass_n:hint_normal,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D forest:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D gravel:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D gravel_n:hint_normal,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D cliff:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D cliff_n:hint_normal,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D mask:repeat_enable,filter_linear_mipmap;
uniform vec3 lawn:source_color=vec3(1.);
uniform vec3 stone:source_color=vec3(1.);
uniform float snow=0.;
uniform float water=0.;
uniform sampler2D pond:filter_linear,repeat_disable;
uniform float pond_on=0.;
vec3 reflect_road(vec2 uv,vec2 bend,float blur,float seed){
 vec3 c=vec3(0.);float w=0.;
 for(int i=0;i<7;i++){
  float t=(float(i)+seed)/7.-.5;
  vec2 q=vec2(1.-uv.x,uv.y)+vec2(-bend.x,bend.y)+vec2(t*blur*.10*(mod(float(i),2.)*2.-1.),t*blur);
  float k=1.-t*t*2.;c+=min(texture(pond,clamp(q,.002,.998)).rgb,vec3(6.))*k;w+=k;
 }
 return c/w;
}
varying vec3 wp;
varying vec3 wn;
varying vec4 kind; // forest floor, field crop, bare rock, paved
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;wp.z-=zero_z;wn=NORMAL;kind=COLOR;}
void fragment(){
 float k=UV2.x;
 vec2 p=wp.xz;
 float big=texture(mask,p*.0041).r,mid=texture(mask,p*.031+.37).r,fine=texture(mask,p*.23).r;
 vec2 r=vec2(p.x*.8-p.y*.6,p.x*.6+p.y*.8);
 vec3 g=mix(texture(grass,p*.31).rgb,texture(grass,r*.137+.3).rgb,smoothstep(.3,.6,mid));
 g=mix(g,vec3(dot(g,vec3(.3,.6,.1))),.12)*lawn*mix(.62,1.35,big)*mix(.8,1.2,mid);
 g=mix(g,g*vec3(1.16,1.05,.80),smoothstep(.45,.75,texture(mask,p*.013+.11).r)*.45);
 float crop=kind.g;
 // field plots: wheat, stubble with swaths, maize rows, mown meadow, ploughed soil, rape
 vec2 cell=vec2(floor((abs(UV.x)-26.)/118.),floor((UV.y+41.*floor((abs(UV.x)-26.)/118.))/157.));
 float id=fract(sin(dot(cell,vec2(12.98,78.23))+step(0.,UV.x)*4.7)*43758.5);
 vec2 loc=vec2(fract((abs(UV.x)-26.)/118.)*118.,fract((UV.y+41.*cell.x)/157.)*157.);
 float rim=min(min(loc.x,118.-loc.x),min(loc.y,157.-loc.y));
 float far0=length(VERTEX);
 float rowfade=1.-smoothstep(30.,170.,far0);
 float along=id<.5?loc.x:loc.y;
 float tram=(1.-smoothstep(.16,.30,abs(abs(mod(along,24.)-12.)-.9)))*(1.-smoothstep(120.,420.,far0));
 float swath=.5+.5*sin(along*.698);
 float rows=.5+.5*sin(along*8.4);
 vec3 fc;
 if(id<.24)fc=mix(vec3(.43,.32,.12),vec3(.56,.44,.19),fine)*mix(1.,.86+.2*rows,rowfade);
 else if(id<.42)fc=mix(vec3(.47,.38,.19),vec3(.36,.29,.14),swath*smoothstep(.3,.6,mid))*mix(1.,.8+.35*rows,rowfade);
 else if(id<.58)fc=mix(vec3(.10,.085,.05),vec3(.075,.135,.03),mix(.72,smoothstep(.25,.6,rows+fine*.3),rowfade));
 else if(id<.82)fc=mix(vec3(.13,.19,.05),vec3(.20,.25,.075),step(.5,fract(along/12.)))*mix(.8,1.2,mid);
 else if(id<.92)fc=mix(vec3(.105,.075,.048),vec3(.17,.125,.082),mix(.5,rows,rowfade))*mix(.8,1.2,mid);
 else fc=mix(vec3(.42,.38,.03),vec3(.18,.24,.05),smoothstep(.45,.75,fine));
 fc=mix(fc,fc*vec3(.55,.52,.45),tram*step(id,.58));
 fc*=mix(.74,1.22,big)*mix(.86,1.12,mid);
 vec3 margin=g*mix(.75,1.1,fine);
 vec3 field=mix(margin,fc,smoothstep(1.6,3.2,rim+(mid-.5)*2.));
 g=mix(g,field,crop);
 vec3 fl=texture(forest,p*.22).rgb*vec3(.62,.6,.46);
 fl=mix(fl,g*vec3(.70,.78,.66),.42);
 g=mix(g,fl,clamp(kind.r*1.3-.2+(mid-.5)*.9,0.,1.));
 // bare earth and old needles between the tufts of the verge
 float earth=smoothstep(.50,.66,texture(mask,p*.027+.53).r*.7+fine*.3)*smoothstep(1.2,3.,k)*(1.-smoothstep(18.,45.,k))*(1.-crop)*(1.-kind.a);
 g=mix(g,mix(fl*1.15,texture(gravel,r*.6).rgb*vec3(.62,.52,.40),fine),earth*.6);
 vec3 n1=texture(grass_n,p*.31).xyz;
 vec3 w=pow(abs(normalize(wn)),vec3(4.));w/=w.x+w.y+w.z;
 vec3 cp=vec3(p.x,wp.y,p.y)*.115;
 vec3 c1=texture(cliff,cp.zy).rgb*w.x+texture(cliff,cp.xy).rgb*w.z+texture(cliff,cp.xz).rgb*w.y;
 vec3 c2=texture(cliff,cp.zy*.27+.4).rgb*w.x+texture(cliff,cp.xy*.27).rgb*w.z+texture(cliff,cp.xz*.27).rgb*w.y;
 float l=dot(c1,vec3(.33))*.65+dot(c2,vec3(.33))*.5;
 vec3 rockc;
 l=mix(l,dot(c2,vec3(.33))*1.15,smoothstep(50.,190.,length(VERTEX)));c1=mix(c1,c2,smoothstep(50.,190.,length(VERTEX)));
 rockc=mix(vec3(l),c1,.25)*stone*1.25;
 if(UV.x<0.)rockc*=mix(1.,mix(.36,.62,mid),kind.b); // wave-washed shore below the road
 vec3 n3=w.x>w.z?texture(cliff_n,cp.zy).xyz:texture(cliff_n,cp.xy).xyz;
 float steep=smoothstep(.80,.60,normalize(wn).y+(mid-.5)*.26+(l-.4)*.3);
 steep=max(steep,kind.b*smoothstep(.35,.6,mid+kind.b*.35));
 vec3 c=mix(g,rockc,steep);
 // verge: gravel shoulder breaks into grass
 vec3 gr=texture(gravel,p*.45).rgb;gr=mix(vec3(dot(gr,vec3(.33))),gr,.14)*vec3(1.05,1.,.93)*mix(.75,1.15,fine);
 float verge=(1.-smoothstep(.55,1.75,k+(fine-.5)*2.1+(mid-.5)*1.6));
 verge=max(verge,(1.-smoothstep(0.,.35,k)));
 c=mix(c,gr,verge*(1.-kind.a));
 vec3 paved=mix(vec3(.13,.128,.122),vec3(.21,.205,.195),mid)*mix(.8,1.15,fine);
 // yard markings, joints and stains
 float ax=abs(UV.x),fw=fwidth(UV.x)+.004;
 float mark=(1.-smoothstep(.07,.07+fw,abs(ax-11.6)))*step(k,60.);
 mark=max(mark,(1.-smoothstep(.06,.06+fw,abs(ax-44.)))*step(UV.x,0.));
 float slot=(1.-smoothstep(.05,.05+fwidth(UV.y),abs(fract(UV.y/5.35)-.5)*5.35))*step(14.,UV.x)*step(UV.x,29.);
 vec2 slab=floor(vec2(UV.x/12.,UV.y/16.05));
 paved*=mix(.80,1.20,fract(sin(dot(slab,vec2(41.3,17.7)))*9171.3)); // slabs poured in different years
 paved*=1.-.35*(1.-smoothstep(.01,.03+fw,abs(fract(UV.x/6.)-.5)*6.));
 paved*=mix(.72,1.,smoothstep(.36,.5,texture(mask,UV*vec2(.13,.017)).r));
 paved=mix(paved,vec3(.62,.44,.06)*mix(.6,1.,fine),max(mark,0.)*smoothstep(.3,.5,fine+.12)*.85);
 paved=mix(paved,vec3(.62)*mix(.6,1.,fine),slot*smoothstep(.3,.5,fine+.1)*.8);
 c=mix(c,paved,kind.a);
 float far=length(VERTEX);
 // distant slopes carry a canopy tone instead of bare turf
 float canopy=smoothstep(260.,520.,k)*smoothstep(.32,.46,texture(mask,p*.0052+.7).r+kind.r*.25)*(1.-crop)*(1.-kind.a);
 c=mix(c,vec3(.036,.052,.026)*mix(.5,1.6,texture(mask,p*.09).r)*mix(.8,1.3,mid),canopy*(1.-steep*.6));
 float wet=water*(.5+.5*kind.a);
 float pool=kind.a*water*smoothstep(.5,.62,texture(mask,p*.02+.2).r+mid*.25-.1);
 c=mix(c,vec3(.84,.88,.93)*mix(.85,1.05,fine),snow*clamp(1.-steep*.75,0.,1.));
 ALBEDO=c*(1.-.42*wet);
 vec3 nm=mix(n1,vec3(.5,.5,1.),crop*.5);nm=mix(nm,texture(gravel_n,p*.45).xyz,verge);nm=mix(nm,n3,steep);nm=mix(nm,vec3(.5,.5,1.),max(snow*.6,pool));
 NORMAL_MAP=nm;NORMAL_MAP_DEPTH=mix(1.1,1.6,steep)*(1.-smoothstep(60.,240.,far)*.6);
 ROUGHNESS=mix(mix(.93,.62,wet),.04,pool);SPECULAR=mix(.28,.5,pool);
 if(kind.a>.5&&pond_on>.5){
  float seed=fract(52.9829189*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))));
  float ndv=clamp(dot(normalize(VIEW),normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz)),0.,1.);
  float fr=.025+.975*pow(1.-ndv,5.);
  float gl=max(pool,wet*.55);
  EMISSION=reflect_road(SCREEN_UV,vec2(mid-.5,fine-.5)*.01,mix(.14,.01,pool),seed)*fr*gl*mix(.6,.95,pool);
  SPECULAR*=.2;
 }
}
