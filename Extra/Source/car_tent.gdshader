shader_type spatial;
render_mode cull_back,depth_draw_opaque,specular_schlick_ggx;
// Борта прицепов. COLOR.a: 0 крыша ПВХ, 0.05 стальная рама контейнера, 0.5 жёсткая панель, 1 шторный борт
#include "res://car_base.gdshaderinc"
uniform sampler2D grain:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D atlas:source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform float wet=0.;
uniform float snow=0.;
varying vec3 p;
varying vec3 on;
// UV метры (вдоль, высота от кромки), UV2.x номер надписи (-1 нет), UV2.y высота полотнища
void vertex(){
 p=VERTEX;on=NORMAL;float s=sin(spin*.9+p.z*1.7+roll*.35)*.004*step(.9,COLOR.a)*smoothstep(4.,18.,spin)*sin(clamp(UV.y/2.72,0.,1.)*3.14159); // полотно дышит на ходу
 VERTEX=crush(p+NORMAL*s);NORMAL=crush_n(p,NORMAL);
}
float fold(vec2 q,float H,float FOLD){
 float s=q.x/.60,c=abs(fract(s)-.5)*2.; // 1 у ремня
 float low=.22+.78*exp(-q.y*1.7),ph=sin(q.x*.71+2.)*2.;
 float w=.0075*low*cos(s*6.2831853+.35*sin(q.y*2.+ph))+.0020*low*cos(s*18.85+q.y*3.+ph);
 float sag=.0060*sin(q.x*3.1+1.4*sin(q.y*.8+ph))*sin(q.y/H*3.14159)+.0025*sin(q.x*8.3+ph*2.+q.y*.6);
 float diag=.0030*exp(-abs(q.y-.30-.75*c)*5.)*c;
 float n=texture(grain,vec2(q.x*.050,q.y*.022)).r;
 return (w+sag+diag+.0040*n)*FOLD;
}
void fragment(){
 float px=max(length(dFdx(p)),length(dFdy(p)));
 vec3 col=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2)),n=normalize(on+vec3(0.,1e-6,0.));vec2 uv=UV;float H=max(UV2.y,.5);
 bool frame=COLOR.a>.02&&COLOR.a<.2;float side=step(.25,COLOR.a),rigid=float(COLOR.a>.25&&COLOR.a<.8),soft=side*(1.-rigid);
 vec3 nn=n;float h0=0.;
 if(!frame){
  float e=max(.012,px),k=side>.5?mix(.05,1.,soft):.8;h0=fold(uv,H,k);float hx=(fold(uv+vec2(e,0.),H,k)-h0)/e,hy=(fold(uv+vec2(0.,e),H,k)-h0)/e;
  nn=normalize(n-(vec3(0.,0.,1.)*hx+(side>.5?vec3(0.,1.,0.):vec3(1.,0.,0.))*hy)*(side>.5?1.:.6));
 }
 float w=hit_w(p);if(hit_p.w>0.)nn=crush_n(p,nn);
 NORMAL=normalize((VIEW_MATRIX*MODEL_MATRIX*vec4(nn,0.)).xyz);
 if(side>.5){
  // рёбра каркаса и планки просвечивают тёмными полосами, у панелей видны стыки и заклёпки
  float slat=abs(fract(uv.y/.62)-.5)*.62,post=abs(fract(uv.x/2.32+.5)-.5)*2.32;
  float sh=.060*(1.-smoothstep(.03,.075+px,.31-slat))+.075*(1.-smoothstep(.03,.07+px,post));
  float weld=(1.-smoothstep(.012,.012+px*1.5,abs(fract(uv.x/2.96+.27)-.5)*2.96))*min(1.,.02/px);
  col*=1.-sh*soft;col*=1.-.22*weld*soft;
  float joint=(1.-smoothstep(.002,.002+px*1.5,abs(fract(uv.x/1.24+.13)-.5)*1.24))*min(1.,.005/px);col*=1.-.35*joint*rigid*step(8.,UV2.x+8.9);
 }
 if(side>.5&&UV2.x>-.5){
  // надпись вписана в середину борта, читается с обеих сторон
  float lw=6.6,hh=lw*.125,lg=floor(UV2.x+.5);float d=(p.x>0.?1.:-1.)*(p.z-2.95);
  vec2 q=vec2(.5-d/lw,.5-(uv.y-H*.54)/hh);
  if(all(greaterThan(q,vec2(.01)))&&all(lessThan(q,vec2(.99)))){
   vec2 c=vec2(mod(lg,2.),floor(lg*.5+.1));float a=texture(atlas,vec2((c.x+q.x)*.5,(448.+(c.y+q.y)*128.)/1024.)).r,lum=dot(col,vec3(.3,.6,.1));
   a=smoothstep(.30,.62,a);col=mix(col,lum>.22?vec3(.022,.045,.10):vec3(.70,.71,.70),a*.93);
  }
 }
 float g1=texture(grain,uv*vec2(.29,.33)).r,g2=texture(grain,uv*vec2(1.3,.10)).r,g3=texture(grain,uv*vec2(2.1,2.3)).g;
 float low=1.-smoothstep(0.,.95+g1,frame?p.y-1.1:uv.y);
 float film=side>.5||frame?clamp(.08+.14*g1+low*(.16+.40*g3*g1*2.)+.28*smoothstep(.42,.75,g2)*(.35+.65*low),0.,.68):clamp(.20+.42*g1*g3*2.,0.,.65);
 col*=.90+.14*g3-smoothstep(.0,.0045,h0-.006)*.04;
 vec3 dust=mix(vec3(.155,.138,.112),vec3(.070,.062,.052),wet*.8);
 col=mix(col,dust,film);
 float flat_=1.-max(side,float(frame)*step(n.y,.6));
 col=mix(col,vec3(.80,.83,.87),snow*clamp(flat_*.92+.25*low*g3,0.,1.));
 if(w>0.&&soft>.5){float t=abs(cn3(p*vec3(3.,5.,3.))-.5)*2.,E2=w*clamp(length(hit_d.xyz)*2.,0.,1.);if(t<.10*smoothstep(.45,.9,E2))discard;col*=1.-.25*E2;} // разрывы полотна
 ALBEDO=col;ROUGHNESS=mix(mix(.46,.30,rigid+float(frame)*.5),.82,film)*(1.-.4*wet);SPECULAR=.45;METALLIC=0.;
 AO=mix(.8,1.,smoothstep(0.,.3,uv.y));
}
