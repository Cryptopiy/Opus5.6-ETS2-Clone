shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
uniform sampler2D screen:hint_screen_texture,filter_linear_mipmap;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
uniform float water;
uniform float phase;
uniform float t;
uniform float damage;
uniform float light=1.;
uniform float sunny=0.;
uniform float speed=0.;
uniform vec2 hit=vec2(.98,.64);
float rand(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
// xy lens offset, z cover
vec3 beads(vec2 p,float scale,float amount,float seed){
 vec2 u=p*scale,id=floor(u);vec3 best=vec3(0.);
 for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
  vec2 c=id+vec2(float(i),float(j));float r=rand(c+seed),r2=rand(c.yx+seed+3.7);
  if(r>amount)continue;
  vec2 d=u-c-vec2(.2+.6*r2,.2+.6*fract(r*17.3));
  float rad=.10+.30*fract(r*91.7)*fract(r*91.7);
  d.x*=1.+.35*sin(r*40.+atan(d.y,d.x)*2.);
  float l=length(d);float k=1.-smoothstep(rad*.82,rad,l);
  if(k>best.z)best=vec3(d/rad,k);
 }
 return best;
}
vec3 runs(vec2 p,float amount,float time){
 vec2 g=vec2(17.,2.6);float col=floor(p.x*g.x);float o=rand(vec2(col,3.));
 float y=p.y*g.y+time*(.10+.35*o)*mix(1.,-.7,clamp(speed,0.,1.))+o*9.;
 float row=floor(y);float r=rand(vec2(col,row));
 if(r>amount)return vec3(0.);
 float wob=.12*sin(p.y*31.+r*20.)+.05*sin(p.y*83.);
 vec2 f=vec2(fract(p.x*g.x)-.5-wob*.6,fract(y)-.12);
 vec2 h=vec2(f.x/g.x,f.y/g.y)*vec2(1.,.8);
 float head=1.-smoothstep(.0048,.0064,length(h));
 float tail=step(0.,f.y)*(1.-smoothstep(.0011,.0021,abs(h.x)))*(1.-f.y)*.55;
 return head>tail?vec3(h/.006,head):vec3(h.x/.003,0.,tail);
}
void fragment(){
 vec2 p=vec2(UV.x*2.4,1.18*(1.-UV.y));
 vec2 q=p-vec2(.13,.065);
 if(q.x>1.19)q.x-=1.17;
 float a=atan(q.y,q.x),len=length(q);
 float washed=smoothstep(1.085,1.072,len)*smoothstep(.115,.125,len)*step(.02,a)*smoothstep(1.55,1.53,a);
 float contact=acos(clamp(1.-(a-.053)/.751,-1.,1.));
 float elapsed=min(mod(phase-contact,6.283),mod(phase+contact,6.283));
 float fresh=smoothstep(.05,2.9,elapsed);
 float f=water*mix(1.,fresh,washed*step(0.,phase));
 vec3 d=beads(p,95.,f*.75,1.);
 vec3 b=beads(p,38.,f*.42,5.);if(b.z>d.z)d=b;
 b=runs(p,f*.38,t);if(b.z>d.z)d=b;
 float smear=water*washed*step(0.,phase)*(1.-smoothstep(0.,.5,elapsed));
 // composed back to front as premultiplied colour, so signs, spray and rain behind the glass stay visible
 vec3 c=vec3(0.);float al=0.;
 #define OVER(X,K) {float k_=clamp(K,0.,1.);c=(X)*k_+c*(1.-k_);al=k_+al*(1.-k_);}
 vec2 lens=d.xy*d.z;
 vec3 bent=textureLod(screen,clamp(SCREEN_UV-vec2(lens.x,-lens.y)*vec2(.030,.055),.002,.998),1.).rgb;
 float edge=smoothstep(.55,1.,length(d.xy));
 float mist=water*(1.-washed*step(0.,phase)*(1.-fresh))*.10*(1.-d.z)+smear*.05*(.5+.5*sin(len*900.));
 OVER(light*vec3(.62,.67,.70)*.7,mist)
 float n1=texture(dirt,p*vec2(1.1,.9)).r,n2=texture(dirt,p*4.3).r;
 float arc=texture(dirt,vec2(len*9.,a*.35)).r;
 float film=mix(.050,.018,washed)*mix(.5,1.5,n1)+.020*washed*smoothstep(.55,.75,arc);
 film+=.05*(1.-washed)*smoothstep(.45,.75,n2);
 OVER(light*vec3(.70,.67,.60),film*(.38+.95*sunny)*(1.-water*.8))
 vec2 sc=floor(p*26.);float sr=rand(sc+7.);vec2 sp=fract(p*26.)-.5-.3*vec2(rand(sc)-.5,rand(sc.yx)-.5);
 float bug=step(sr,.022)*(1.-smoothstep(.03+.09*rand(sc+2.),.05+.12*rand(sc+2.),length(sp*vec2(1.,1.+rand(sc+4.)))+.08*n2));
 OVER(vec3(.09,.075,.045)*light,bug*.55*(1.-water*.5))
 OVER(light*vec3(.5,.48,.45),(1.-smoothstep(.0,.34,p.y-.05))*.020)
 OVER(bent*mix(1.12,.42,edge)+light*.10*smoothstep(.3,.0,length(d.xy-vec2(-.35,.4))),d.z)
 vec2 crack=p-hit;float rad=length(crack),an=atan(crack.y,crack.x);
 if(damage>0.){
  float sp1=abs(fract(an*3.+rand(vec2(floor(an*3.),1.))*.6+.06*sin(rad*27.))-.5);
  float ln=1.-smoothstep(0.,.006/(.05+rad),sp1);
  float rg=abs(fract(rad*(8.-rad*2.)+.16*sin(an*9.))-.5);
  ln=max(ln,(1.-smoothstep(0.,.016/(.12+rad),rg))*step(.3,rand(vec2(floor(an*3.),floor(rad*8.)))));
  float cover=1.-smoothstep(damage*.9,damage*1.5+.05,rad);
  float cell=rand(vec2(floor(an*3.)+9.,floor(rad*8.)));
  if(damage>.75&&cell<(damage-.6)*.62*(1.-smoothstep(.35,1.4,rad))&&ln<.4&&min(p.x,2.4-p.x)>.12)discard;
  vec2 sh=(vec2(rand(vec2(floor(an*3.),floor(rad*8.))),rand(vec2(floor(rad*8.),floor(an*3.))))-.5)*.03;
  OVER(textureLod(screen,clamp(SCREEN_UV+sh,.002,.998),0.).rgb,cover*.8)
  OVER(light*vec3(.95,1.,1.)*1.1,ln*cover*.75)
  OVER(light*vec3(.8),(1.-smoothstep(.02,.07,rad))*.8*step(.05,damage))
 }
 float rim=min(min(p.x-.02,2.38-p.x),.80-p.y);
 float band=smoothstep(.60,.78,p.y);
 OVER(vec3(.004,.010,.010)*light,band*.42+.02)
 float dots=step(length(fract(p*150.)-.5),mix(.0,.62,1.-smoothstep(.0,.045,rim)));
 OVER(vec3(.004),max(dots,1.-smoothstep(.0,.006,rim)))
 ALBEDO=c/max(al,.0001);
 ALPHA=al;
}
