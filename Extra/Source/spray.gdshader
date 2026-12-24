shader_type spatial;
render_mode blend_mix,cull_disabled,depth_draw_never,shadows_disabled,diffuse_lambert_wrap;
// Водяная пыль за колёсами: каждый спрайт рождается у шины, летит назад, растёт и тает
uniform float strength;
uniform float clock;
varying float life;
varying float kind;
varying vec2 seed;
varying float cam;
float h1(vec2 p){p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float n1(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x),f.y);}
void vertex(){
 kind=COLOR.b;
 float rate=mix(1.25,2.3,kind);
 float t=clock*rate+COLOR.r;
 float cyc=floor(t);life=fract(t);
 seed=vec2(COLOR.r*91.+cyc*7.13,COLOR.g*57.+cyc*3.7);
 float a=h1(seed),b=h1(seed+5.1),c=h1(seed+9.7);
 vec3 p=VERTEX;
 p.z+=life*mix(5.4,2.2,kind)*(.7+.6*a);
 p.y+=mix((1.15+.9*b)*life*(1.2-.55*life),(1.9*b+.4)*life-2.6*life*life,kind);
 p.x+=(a-.5)*(.5+life*1.5);
 float size=mix(.28+1.25*life*(.7+.6*c),.010+.014*c,kind);
 vec4 v=MODELVIEW_MATRIX*vec4(p,1.);
 cam=length(v.xyz);
 float spin=a*6.28;mat2 r=mat2(vec2(cos(spin),sin(spin)),vec2(-sin(spin),cos(spin)));
 // мелкие брызги вытянуты по полёту, водяная пыль круглая
 vec2 o=(UV-.5)*2.;
 v.xy+=mix(r*o*size,vec2(o.x*size*.55,o.y*size*3.2),kind);
 POSITION=PROJECTION_MATRIX*v;
 VERTEX=v.xyz;
 NORMAL=vec3(0.,1.,0.);
}
void fragment(){
 vec2 d=(UV-.5)*2.;
 float r=length(d);
 float body=1.-smoothstep(.15,1.,r+.55*(n1(d*2.3+seed)-.5)+.28*(n1(d*5.7+seed)-.5));
 float a=mix(body*.155*smoothstep(0.,.10,life)*pow(1.-life,1.5),(1.-smoothstep(.2,.95,r))*.30*(1.-life),kind);
 ALBEDO=vec3(.66,.69,.72);
 ROUGHNESS=1.;SPECULAR=0.;
 NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz);
 ALPHA=a*strength*smoothstep(1.4,5.2,cam);
}
