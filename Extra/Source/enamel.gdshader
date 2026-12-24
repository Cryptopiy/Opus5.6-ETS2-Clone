shader_type spatial;
#include "res://tint.gdshaderinc"
// Окрашенная сталь и цинк. COLOR.rgb краска sRGB, COLOR.a: 0..0.5 доля ржавчины на краске, 0.5..0.99 цинк и доля его износа, ровно 0.5 тонированное стекло. 1.0 старые модели
uniform sampler2D patina:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D wear:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D rustmap:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float wet;
uniform float snow;
varying vec3 p;
varying vec3 on;
void vertex(){p=VERTEX;on=NORMAL;}
void fragment(){
 vec3 a=abs(on),px=dFdx(p),py=dFdy(p);vec2 uv,dx,dy;
 if(a.y>.72){uv=p.xz;dx=px.xz;dy=py.xz;}
 else if(a.x>a.z){uv=p.zy;dx=px.zy;dy=py.zy;}
 else{uv=p.xy;dx=px.xy;dy=py.xy;}
 float zinc=step(.5046,COLOR.a)*step(COLOR.a,.996);
 float r=COLOR.a>.996?.35:(zinc>.5?(COLOR.a-.5)*2.:COLOR.a*2.);
 float far=smoothstep(60.,260.,length(VERTEX));
 vec3 g1=textureGrad(patina,uv*.31,dx*.31,dy*.31).rgb;
 float m=g1.g;
 float w=textureGrad(wear,uv*.93,dx*.93,dy*.93).g;
 vec3 ru=textureGrad(rustmap,uv*.57,dx*.57,dy*.57).rgb;
 float side=1.-smoothstep(.55,.85,a.y);
 float st=tn(vec2(uv.x*5.3,uv.y*.31))*.6+tn(vec2(uv.x*13.,uv.y*.55+7.))*.4;
 float bl=tn(uv*1.13+3.)*.5+tn(uv*3.9)*.3+tn(uv*11.)*.2;
 float v=bl*.62+st*.30*side+(.75-m)*.55;
 float rust=smoothstep(.98-.62*r,1.10-.62*r,v+.12*(w-.35));
 float halo=smoothstep(.86-.62*r,1.06-.62*r,v)*.45*(1.-rust);
 vec3 paint=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float lum=dot(paint,vec3(.3,.6,.1));
 vec3 c=mix(paint,vec3(lum)*1.12+.012,.10+.16*bl);
 c*=.78+.42*m+.14*(st-.5)*side;
 c=mix(c,vec3(.17,.105,.062)*(.6+lum),halo*.6);
 vec3 z=paint*(.82+.28*m)*(.93+.14*tn(uv*9.));
 c=mix(c,z,zinc);
 float dirt=clamp(.30*st*side+.26*(1.-m)+.20*bl,0.,1.)*.55;
 c=mix(c,vec3(.070,.062,.052),dirt*(.35+.3*r));
 c=mix(c,ru*vec3(1.05,.92,.84)*(.7+.6*w),rust);
 float ice=snow*smoothstep(.55,.9,on.y+.3*(bl-.5));
 c=mix(c*(1.-.24*wet),vec3(.76,.80,.86),ice);
 ALBEDO=c;
 METALLIC=mix(.04,.62,zinc)*(1.-rust)*(1.-dirt)*(1.-ice);
 if(abs(COLOR.a-.5)<.0045){ALBEDO=paint*(.7+.5*m);METALLIC=.45;ROUGHNESS=.07+.16*dirt+.05*bl;SPECULAR=.75;}
 else{
 float ro=mix(mix(.40,.50,zinc)+.22*bl+.12*dirt,.88,rust);
 ROUGHNESS=mix(mix(ro,ro*mix(.42,.74,side),wet*.8),.7,ice);
 SPECULAR=mix(mix(.45,.28,side),.22,rust);
 }
}
