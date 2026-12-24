shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
uniform sampler2D frame : hint_screen_texture,filter_linear_mipmap;
uniform sampler2D smudge : filter_linear_mipmap;
uniform float water;
uniform float angle;
uniform float last;
uniform float light;
uniform float wet;
uniform float clock;
uniform bool wiping;
uniform bool shattered;
float hash(vec2 p){return fract(sin(dot(mod(p,93.),vec2(12.375,71.67)))*1783.527);}
vec3 drops(vec2 p,float density,float time,float mask){
 vec2 a=p*vec2(density,density*.87);
 vec2 id=floor(a);
 float r=hash(id);
 float sy=fract(r*439.);
 float age=fract(time*.13+r);
 float w=smoothstep(.04,.31,age)*(1.-smoothstep(.77,1.,age));
 vec2 delta=fract(a)-.21-.58*vec2(sy,fract(r*155.));
 delta.y*=.89;
 float rad=mask*(.048+.183*r*r)*w;
 float value=(1.-smoothstep(rad*.66,rad,length(delta)))*step(.003,rad);
 return vec3(delta*value,value);
}
vec3 rivulet(vec2 p,float t,float mask){
 // струйка: капля сползает рывками, за ней тает мокрый след
 float n=19.;float id=floor(p.x*n);float r=hash(vec2(id,3.));
 float cyc=t*(.05+.07*r)+r*9.;float c=floor(cyc);float f=fract(cyc);
 float r2=hash(vec2(id,c+11.));
 if(r2<.45)return vec3(0.);
 float y=1.16-1.25*(f+.035*sin(f*40.+r*6.));
 float x=(id+.5+.32*(r2-.5)+.15*sin(p.y*8.3+r*30.)+.06*sin(p.y*29.+r2*20.)+.025*sin(p.y*83.+r*11.))/n;
 float dx=(p.x-x)*n;float up=p.y-y;
 // след рвётся на мелкие бусины, целой полосы за каплей нет
 float bead=hash(vec2(id+7.,floor(p.y*46.+r*13.)));float bx=length(vec2(dx-.05*(bead-.5),(fract(p.y*46.+r*13.)-.5)*.40));
 float wd=.030+.055*bead*bead;
 float tail=step(0.,up)*exp(-up*5.2)*(.62*(1.-smoothstep(wd*.5,wd,bx))*step(.35,bead)+.20*(1.-smoothstep(.015,.055,abs(dx)))*exp(-up*9.));
 vec2 h=vec2(dx*(.95+1.4*max(0.,up*n*.5)),up*n*.50);float head=1.-smoothstep(.075,.12,length(h));
 float v=clamp(tail*1.2+head,0.,1.)*smoothstep(.15,.55,mask);
 return vec3(dx*v*.55,h.y*head*.6,v);
}
void fragment(){
 vec2 p=vec2(UV.x*2.39,(1.-UV.y)*1.133);
 float mask=water;
 for(int i=0;i<2;i++){
  vec2 a=p-vec2(1.038+float(i)*1.159,.019);
  float ang=atan(a.y,-a.x);
  float r=length(a);
  float cleared=smoothstep(.145,.168,r)*(1.-smoothstep(.969,.985,r))*smoothstep(-.012,.025,ang)*(1.-smoothstep(1.62,1.67,ang));
  float trail=abs(ang-angle);
  float acc=wiping?smoothstep(.015,1.5,trail)*.79:clamp(last*.29,0.,1.);
  mask*=1.-cleared*(1.-acc);
 }
 vec2 a=p-vec2(.0,.004*clock);
 vec3 d=drops(p,68.,clock,mask)+drops(a,31.,clock+.39,mask)+drops(p,124.,clock*.76,mask*.86)+rivulet(p,clock,mask);
 float grit=texture(smudge,p*2.6).r;
 float speck=step(.51,grit)*.24;
 vec3 bg=textureLod(frame,SCREEN_UV+d.xy*.077,1.2).rgb;
 vec3 reflectance=vec3(.21,.31,.38)*light*(.28+grit*.43);
 vec2 inverted=vec2(.5+(SCREEN_UV.x-.5)*.953,1.572-SCREEN_UV.y*.93);
 vec3 cabin=textureLod(frame,clamp(inverted,vec2(.0),vec2(1.)),2.3).rgb;
 float coat=smoothstep(.586,.807,SCREEN_UV.y);
 reflectance=mix(reflectance,clamp(cabin*vec3(.69,.86,.97),vec3(.004),vec3(.47)),coat);
 float reflection=.013+.077*coat;
 vec2 fly=vec2(fract(p*vec2(21.,13.))-.5);
 float splat=step(.93,hash(floor(p*vec2(21.,13.))))*(1.-smoothstep(.007,.036,length(fly*vec2(.7,1.))));
 speck+=splat*.57;
 if(shattered){
  vec2 v=p-vec2(.435,.392);
  float q=length(v);
  float x=atan(v.y,v.x);
  float spoke=abs(sin(x*13.+.87*sin(x*11.)+.084*sin(q*187.)));
  float shard=(1.-smoothstep(.0,.24,spoke))*(1.-smoothstep(.07,.61,q));
  speck+=shard*.85;
  reflectance+=vec3(.68)*shard;
 }
 float frit=(1.-smoothstep(.0,.045,min(min(UV.x,1.-UV.x)*2.1,UV.y)))*step(.4,fract(p.x*197.))*step(.4,fract(p.y*197.));
 float r=clamp(d.z,0.,1.);
 vec3 col=mix(reflectance,bg*(1.-1.7*d.y)+vec3(.34)*light*smoothstep(.03,.11,-d.y),r);
 ALBEDO=mix(col,vec3(.009),frit);
 ALPHA=clamp(r+reflection+frit+speck+wet*.013,0.,1.);
}
