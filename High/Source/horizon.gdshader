shader_type spatial;
render_mode cull_disabled,shadows_disabled;
uniform sampler2D masks:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D slopes:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D cliff:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform float lift=1.;
uniform float alpine=1.;
uniform float snow=0.;
varying vec3 lp;
float h21(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h21(i),h21(i+vec2(1.,0.)),f.x),mix(h21(i+vec2(0.,1.)),h21(i+1.),f.x),f.y);}
void vertex(){lp=VERTEX;VERTEX.y=mix(VERTEX.y,1250.*(1.-exp(-VERTEX.y/950.)),1.-alpine);} // lowland hills have round tops
void fragment(){
 vec2 u=UV;
 vec4 m=texture(masks,u,.8).bgra; // forest, snow, rock detail, occlusion
 vec2 g=(texture(slopes,u,1.4).rg-.5)*4.*lift*1.25;
 vec3 n=normalize((MODEL_MATRIX*vec4(g.x,1.,g.y,0.)).xyz*vec3(1.,1.,1.));
 vec3 q=vec3(lp.x,lp.y*1.4,lp.z)*.0046;
 vec3 w=abs(n);w.y*=.6;w/=w.x+w.y+w.z;
 float r=texture(cliff,q.zy).g*w.x+texture(cliff,q.xy).g*w.z+texture(cliff,q.xz).g*w.y;
 q*=5.3;
 float r2=texture(cliff,q.zy).g*w.x+texture(cliff,q.xy).g*w.z+texture(cliff,q.xz).g*w.y;
 vec3 rock=vec3(.33,.335,.35)*(.35+m.b*.95)*(.6+r*.7+r2*.45);
 vec3 wood=vec3(.03,.046,.027)*(.55+r2*1.5+r*.4);
 vec3 mead=vec3(.13,.16,.055)*(.75+r*.5);
 float f=m.r;
 // farmland and copses on the lowland hills
 float lowland=1.-alpine;
 vec2 wq=lp.xz+vec2(vn(lp.xz*.004),vn(lp.zx*.004+7.))*90.;
 vec2 pl=floor(wq*vec2(.0052,.0071));
 vec2 pf=abs(fract(wq*vec2(.0052,.0071))-.5);
 float pick=h21(pl);
 vec3 crop_=pick<.3?vec3(.36,.29,.12):(pick<.55?vec3(.10,.15,.045):(pick<.75?vec3(.17,.20,.07):(pick<.88?vec3(.20,.15,.095):vec3(.27,.25,.10))));
 mead=mix(mead,crop_*(.75+r*.5),lowland*.85);
 float copse=smoothstep(.54,.60,vn(wq*.0043)*.62+vn(wq*.013)*.28+vn(wq*.05)*.10);
 float hedge=smoothstep(.470,.485,max(pf.x,pf.y))*step(.35,vn(wq*.02));
 f=max(f,lowland*max(copse,hedge*.9));
 vec3 c=mix(mix(mead,rock,alpine*smoothstep(.45,.9,length(g))),wood,f);
 float sn=max(m.g*alpine,snow*smoothstep(.3,.8,n.y));
 c=mix(c,vec3(.88,.91,.96)*(.86+.2*r),smoothstep(.25,.7,sn+(r2-.45)*.35));
 ALBEDO=c*mix(1.,m.a*1.3,.8);
 NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
 ROUGHNESS=.95;SPECULAR=.15;
}
