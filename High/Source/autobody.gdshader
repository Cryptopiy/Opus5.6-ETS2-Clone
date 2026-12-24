shader_type spatial;
render_mode diffuse_burley;
instance uniform vec3 tone:source_color=vec3(.4,.42,.44);
instance uniform float brake=0.;
instance uniform float flick=0.;
instance uniform float bent=0.;
uniform vec4 glass;   // front screen z0,z1, rear screen z0,z1
uniform vec4 flank;   // side glazing z0,z1, belt at both ends
uniform vec2 roofline;
uniform vec3 doors;
uniform vec4 frame;   // arch z front, rear, wheel radius, half width
uniform vec2 ends;
uniform float deck;   // lamp height
uniform float lamps=0.;
uniform float water=0.;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
varying vec3 p;
varying vec3 n0;
void vertex(){p=bent>.5?CUSTOM0.xyz:VERTEX;n0=NORMAL;}
float quad(vec2 q,vec2 a,vec2 b,vec2 c,vec2 d,float r){
 vec2 v[4]={a,b,c,d};float s=1e9;float w=1.;
 for(int i=0,j=3;i<4;j=i,i++){
  vec2 e=v[j]-v[i],o=q-v[i];vec2 h=o-e*clamp(dot(o,e)/dot(e,e),0.,1.);s=min(s,dot(h,h));
  bvec3 k=bvec3(q.y>=v[i].y,q.y<v[j].y,e.x*o.y>e.y*o.x);if(all(k)||all(not(k)))w*=-1.;
 }
 return w*sqrt(s)-r;
}
void fragment(){
 vec3 n=normalize(n0);
 float ax=abs(p.x),px=fwidth(p.y)+fwidth(p.z);
 bool side=ax>frame.w*.55&&n.y<.62&&abs(n.z)<.75;
 float seam=1.,win=0.,black=0.,sm=px*.7;
 if(side){
  float a=min(length(vec2(p.z-frame.x,p.y-frame.z)),length(vec2(p.z-frame.y,p.y-frame.z)))-frame.z*1.13;
  if(a<0.)discard;
  black=1.-smoothstep(.0,.03+px,a)*1.;
  float r=.035;
  float d=quad(p.zy,vec2(flank.x+.10+r,flank.z+.045+r),vec2(flank.x+.62,roofline.x-.055-r),vec2(flank.y-.40,roofline.y-.055-r),vec2(flank.y-.05-r,flank.w+.045+r),r);
  win=1.-smoothstep(-.012-sm,-.012+sm,d);
  black=max(black,(1.-smoothstep(.012-sm,.012+sm,d)));
  black=max(black,win*(1.-smoothstep(.028,.034+sm,abs(p.z-doors.y))));win*=smoothstep(.028,.034+sm,abs(p.z-doors.y));
  for(int i=0;i<3;i++)seam=min(seam,mix(1.,smoothstep(.002,.006+sm,abs(p.z-doors[i]-.05*smoothstep(.5,.35,p.y)*float(i-1))),step(.30,p.y)*step(d,.10+step(p.y,flank.z))));
  seam=min(seam,mix(1.,smoothstep(.002,.006+sm,abs(p.y-.30)),step(doors.x,p.z)*step(p.z,doors.z)));
  black=max(black,1.-smoothstep(.255,.27+sm,p.y));
 }else if(n.y>.12&&ax<frame.w*.92){
  float e=.86*frame.w-(p.y-flank.z)*.42;
  float f=max(max(glass.x+.03-p.z,p.z-glass.y+.035),ax-e),b=max(max(glass.z+.04-p.z,p.z-glass.w+.02),ax-e+.03);
  float d=min(f,b);
  win=1.-smoothstep(-.03-sm,-.03+sm,d);black=1.-smoothstep(-.002-sm,sm,d);
  if(p.z<glass.x){seam=min(smoothstep(.002,.006+sm,abs(ax-frame.w*.80+(p.z-glass.x)*-.05)),smoothstep(.002,.006+sm,abs(p.z-ends.x-.20)));}
  if(p.z>glass.w)seam=smoothstep(.002,.006+sm,abs(ax-frame.w*.72));
 }
 float hz=smoothstep(ends.x+.44,ends.x+.40,p.z)*smoothstep(.40,.43,ax);
 vec2 hl=vec2(ax,p.y);
 float head=hz*(1.-smoothstep(0.,.008+sm,quad(hl,vec2(.47,deck-.045),vec2(.44,deck+.05),vec2(1.0,deck+.105),vec2(1.0,deck-.015),.012)));
 float tz=smoothstep(ends.y-.30,ends.y-.27,p.z);
 float tail=tz*(1.-smoothstep(0.,.008+sm,quad(hl,vec2(.40,deck+.115),vec2(.38,deck+.21),vec2(1.,deck+.245),vec2(1.,deck+.10),.012)));
 float g=texture(dirt,p.zy*vec2(.45,.6)+p.xx*.2).r,h=texture(dirt,p.zy*2.7+p.xx).r;
 float grime=clamp(smoothstep(.75,.22,p.y+(g-.5)*.4)*.55+.10*g,0.,.7);
 vec3 c=mix(tone*mix(.95,1.04,g),vec3(.15,.13,.105),grime*mix(.6,1.,h));
 c*=mix(.12,1.,seam);
 float gl=max(win,max(head,tail));
 c=mix(c,vec3(.012),black);
 c=mix(c,vec3(.007,.010,.011),win);
 float refl=fract(ax*13.)*.5+.5;
 c=mix(c,vec3(.55)*mix(.35,1.,step(.4,fract(ax*7.))),head);
 c=mix(c,vec3(.42,.012,.008)*mix(.6,1.,refl),tail);
 ALBEDO=c;
 ROUGHNESS=mix(mix(mix(.34,.6,grime),.55,black*(1.-win)),.04,gl)-water*.05*(1.-gl);
 METALLIC=.30*(1.-grime)*(1.-black)*(1.-gl);
 SPECULAR=mix(.5,.75,win);
 CLEARCOAT=(1.-black)*(1.-grime)*(1.-gl);CLEARCOAT_ROUGHNESS=.05;
 float proj=1.-smoothstep(.028,.042,min(length(hl-vec2(.60,deck+.018)),length(hl-vec2(.74,deck+.034))));
 float band=1.-smoothstep(.006,.011,abs(p.y-deck-.045-(ax-.5)*.09));
 float on=lamps*(1.-flick);
 EMISSION=head*vec3(1.,.95,.86)*(on*(proj*26.+1.2)+band*2.6*(1.-flick))+tail*vec3(1.,.03,.015)*(.12+on*1.3+brake*4.)*mix(.5,1.,refl);
}
