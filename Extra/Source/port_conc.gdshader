shader_type spatial;
#include "res://tint.gdshaderinc"
// Бетон: COLOR.rgb оттенок, COLOR.a сила потёков. UV в метрах вдоль и вверх
uniform sampler2D stain:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stain_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying vec3 p;
varying vec3 on;
varying vec3 tv;
varying vec3 bv;
void vertex(){
 p=VERTEX;on=NORMAL;vec3 a=abs(NORMAL);
 vec3 t=a.y>.72?vec3(1.,0.,0.):(a.x>a.z?vec3(0.,0.,1.):vec3(1.,0.,0.));vec3 b=a.y>.72?vec3(0.,0.,1.):vec3(0.,1.,0.);
 tv=(MODELVIEW_MATRIX*vec4(t,0.)).xyz;bv=(MODELVIEW_MATRIX*vec4(b,0.)).xyz;
}
void fragment(){
 vec3 a=abs(on),px=dFdx(p),py=dFdy(p);vec2 uv,dx,dy;
 if(a.y>.72){uv=p.xz;dx=px.xz;dy=py.xz;}
 else if(a.x>a.z){uv=p.zy;dx=px.zy;dy=py.zy;}
 else{uv=p.xy;dx=px.xy;dy=py.xy;}
 vec3 t1=textureGrad(stain,uv*.36,dx*.36,dy*.36).rgb;
 float t2=textureGrad(stain,uv.yx*1.27+.4,dx.yx*1.27,dy.yx*1.27).g;
 vec3 nm=textureGrad(stain_n,uv*.36,dx*.36,dy*.36).xyz*2.-1.;
 vec3 tint=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));float s=COLOR.a;
 float l=dot(t1,vec3(.3,.6,.1));
 l=mix(.30,l,.40);vec3 c=tint*mix(vec3(l),t1*l/max(.02,dot(t1,vec3(.3,.6,.1))),.45)*4.1*(.93+.18*t2);
 float side=1.-smoothstep(.5,.8,a.y);
 float big=tn(uv*.31)*.6+tn(uv*1.1+5.)*.4;
 c*=.80+.36*big;
 float st=tn(vec2(uv.x*2.3,uv.y*.21))*.45+tn(vec2(uv.x*6.7,uv.y*.33+3.))*.33+tn(vec2(uv.x*19.,uv.y*.7))*.22;
 float run=smoothstep(.50,.86,st+.10*(big-.5))*side*s;
 c=mix(c,c*vec3(.44,.42,.39),run*.52);
 float lime=smoothstep(.66,.80,tn(vec2(uv.x*3.1+40.,uv.y*.25)))*side*s;c=mix(c,vec3(.52,.51,.47),lime*.22);
 float rs=smoothstep(.74,.86,tn(vec2(uv.x*2.7+80.,uv.y*.3)))*side*s;c=mix(c,vec3(.23,.125,.065),rs*.20);
 // подошва: сырость и брызги
 float foot=smoothstep(.55,.0,UV.y)*side*step(-.01,UV.y);
 c*=1.-.30*foot*(.6+.5*t2);
 // поры литья: мелкие раковины, а не пятна
 vec2 hc=uv*15.,hi=floor(hc);float hr=th(hi+5.);
 float hole=(1.-smoothstep(.05,.05+.07*hr,length(fract(hc)-.5-(vec2(th(hi),th(hi+17.))-.5)*.62)))*step(.62,hr)*.5;
 c*=1.-hole*(1.-smoothstep(6.,18.,length(VERTEX)));
 float w=wet*(1.-.35*side*(1.-st));
 float ice=snow*smoothstep(.55,.85,on.y+.3*(t2-.5));
 ALBEDO=mix(c*(1.-.45*w),vec3(.77,.81,.87),ice);
 ROUGHNESS=mix(mix(.86,.34,w*(.55+.45*big)),.7,ice);
 SPECULAR=.36;
 NORMAL=normalize(NORMAL+(tv*nm.x+bv*nm.y)*.75);
}
