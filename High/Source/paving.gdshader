shader_type spatial;
uniform sampler2D road:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D fine:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D fine_n:hint_normal,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D old:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D old_n:hint_normal,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D mask:repeat_enable,filter_linear_mipmap_anisotropic;
uniform float water;
uniform float snow;
uniform float beam;
uniform mat4 from_truck;
uniform mat4 from_trailer;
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
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
void fragment(){
 float s=UV.y;
 float highway=smoothstep(5750.,6120.,s)*(1.-smoothstep(11600.,11990.,s));
 float w0=4.12+5.73*highway;
 float x=abs(UV.x);
 vec2 p=vec2(UV.x,-s);
 float big=texture(mask,p*vec2(.021,.0061)).r,mid=texture(mask,p*vec2(.11,.043)+.31).r,tiny=texture(mask,p*.71).r;
 // lanes: distance to the nearest lane centre in metres, wheel tracks at 0.98 m
 float lc=mix(1.95,3.2+3.5*step(5.05,x),step(.5,highway));
 float tr=abs(abs(x-lc)-.98);
 float rut=1.-smoothstep(.12,.52,tr+(mid-.5)*.25);
 float oil=1.-smoothstep(.0,.42,abs(x-lc)+(mid-.5)*.2);
 vec3 a=texture(fine,p*.52).rgb;
 vec3 b=texture(old,p.yx*vec2(.105,.21)).rgb;
 vec3 b2=texture(old,vec2(p.y,-p.x)*vec2(.061,.1)+.43).rgb;
 float crackzone=smoothstep(.46,.62,texture(mask,p*vec2(.017,.0093)+.17).r);
 float la=dot(a,vec3(.33)),lb=min(dot(b,vec3(.33)),mix(1.,dot(b2,vec3(.33))*1.05,.5));
 float tar=mix(.125+la*.62,lb*.95+la*.22,.35+.5*crackzone);
 tar*=mix(.86,1.16,big)*mix(.92,1.08,mid);
 // resurfaced slabs, one lane wide, sealed edges
 float lane_id=floor(UV.x/3.75+.0)+step(0.,UV.x)*7.;
 float seg=floor(s/19.);
 float hp=hash(vec2(seg,lane_id));
 float len=4.+13.*hash(vec2(seg+3.,lane_id));
 vec2 cell=vec2(fract(s/19.)*19.-1.,x-lc);
 float inside=step(hp,.17)*step(0.,cell.x)*step(cell.x,len)*step(abs(cell.y),1.2+.5*hash(vec2(lane_id,seg)));
 float rim=min(min(abs(cell.x),abs(cell.x-len)),abs(abs(cell.y)-(1.2+.5*hash(vec2(lane_id,seg)))));
 float seal=step(hp,.17)*(1.-smoothstep(.01,.035,rim))*step(-.05,cell.x)*step(cell.x,len+.05)*step(abs(cell.y),1.3+.5*hash(vec2(lane_id,seg)));
 tar=mix(tar,.105+la*.46,inside*.6);
 tar=mix(tar,.055,seal*.55*smoothstep(.3,.5,mid));
 // crack sealing bands
 float vein=abs(texture(mask,p*vec2(.045,.019)+.6).r-.5+(tiny-.5)*.03);
 tar=mix(tar,.03,(1.-smoothstep(.0035,.0075,vein))*crackzone*.75);
 float joint=1.-smoothstep(.008,.03,abs(UV.x-mix(.16,4.95,highway)));
 tar=mix(tar,.07,joint*.35);
 tar*=1.-.17*rut*(1.-inside*.6)-.12*oil;
 vec3 base=vec3(1.,.985,.955)*tar;
 // paint
 float px=fwidth(x),ps=fwidth(s);
 float blur=clamp(px,.006,.4);
 float cyc=mix(12.,18.,highway),on=mix(4.,6.,highway);
 float m0=abs(mod(s+cyc*.5,cyc)-cyc*.5);
 float dash=1.-smoothstep(on*.5-.02,on*.5+.02+min(.9,ps),m0);
 float lw=.062+.015*highway;
 float side=1.-smoothstep(lw-blur*.5,lw+blur,abs(x-w0+.42));
 float center=1.-smoothstep(lw-blur*.5,lw+blur,abs(x-4.95*smoothstep(.72,1.,highway)));
 float bank=(1.-smoothstep(lw-blur*.5,lw+blur,abs(x-1.32)))*smoothstep(.89,.97,highway);
 float line=max(bank,max(side,dash*center));
 float worn=smoothstep(.16,.44,la*.55+tiny*.42+big*.2-.12*rut)*mix(.55,1.,smoothstep(.25,.5,mid+.12));
 vec3 paint=vec3(.70,.69,.655)*mix(.72,1.05,tiny)*mix(.8,1.,big);
 // Nordic roads: yellow centre line beyond the port
 paint=mix(paint,paint*vec3(1.02,.74,.10),smoothstep(23900.,23960.,s)*step(x,1.));
 base=mix(base,paint,line*mix(.35,.97,worn)*(1.-seal*.8));
 // broken edge, dust and gravel towards the verge
 float edge=smoothstep(w0-.34,w0+.02,x+(tiny-.5)*.34+(mid-.5)*.25);
 base=mix(base,vec3(.205,.175,.14)*mix(.6,1.3,tiny),edge*.75);
 base=mix(base,base*vec3(1.18,1.08,.92),.35*smoothstep(w0-1.4,w0-.2,x));
 // water film and puddles gather in the ruts and near the edge
 float hollow=texture(mask,p*vec2(.055,.0165)+.77).r*.62+mid*.22+rut*.2+smoothstep(w0-1.2,w0-.3,x)*.12;
 float pool=smoothstep(.86-.42*water,1.04-.40*water,hollow+.24)*smoothstep(.25,.7,water);
 float film=smoothstep(0.,.55,water)*mix(.72,1.,smoothstep(.3,.62,mid+rut*.15));
 base*=mix(1.,.46,film);
 float sn=snow*smoothstep(.36,.62,big*.5+mid*.55+.12-rut*.42+smoothstep(w0-1.6,w0,x)*.35);
 base=mix(base,vec3(.78,.82,.87),sn);
 ALBEDO=base;
 vec3 q=(from_truck*vec4(wp,1.)).xyz;
 vec3 r=(from_trailer*vec4(wp,1.)).xyz;
 float shade=(1.-smoothstep(.75,1.7,abs(q.x)))*(1.-smoothstep(2.3,3.6,abs(q.z-1.42)));
 float shade2=(1.-smoothstep(.7,1.75,abs(r.x)))*(1.-smoothstep(5.8,7.3,abs(r.z-5.19)));
 AO=1.-.72*max(shade,shade2);AO_LIGHT_AFFECT=.35;
 vec3 n=mix(texture(fine_n,p*.52).xyz,texture(old_n,p.yx*vec2(.105,.21)).xyz,.45*crackzone);
 n=mix(n,vec3(.5,.5,1.),max(line*.5,max(pool,film*.62)));
 // moving ripple on the standing water
 vec2 rp=vec2(texture(mask,p*.9+TIME*vec2(.11,.07)).r,texture(mask,p.yx*.83-TIME*vec2(.09,.12)).r)-.5;
 n.xy+=rp*.05*pool;
 NORMAL_MAP=n;NORMAL_MAP_DEPTH=1.;
 float rough=mix(.86,.74,rut*.6+oil*.3);
 rough=mix(rough,.6,line*.5);
 rough=mix(rough,mix(.42,.3,rut),film);rough=mix(rough,.035,pool);
 ROUGHNESS=mix(rough,.85,sn);
 SPECULAR=mix(.42,.5,film);
 float seed=fract(52.9829189*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))));
 float ndv=clamp(dot(normalize(VIEW),normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz)),0.,1.);
 float fr=.025+.975*pow(1.-ndv,5.);
 float gloss=max(pool,film*.62)*(1.-sn)*pond_on;
 float fade=1./(1.+length(VERTEX)*.045);
 vec3 rf=reflect_road(SCREEN_UV,(n.xy-.5)*vec2(.06,.10)*fade+rp*.02*pool*fade,mix(.16,.012,pool)*mix(1.,.45,1.-fade),seed);
 EMISSION=rf*fr*gloss*mix(.62,.95,pool)*(1.-line*.25);
 SPECULAR*=1.-.8*gloss;
}
