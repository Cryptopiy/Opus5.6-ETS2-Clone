shader_type spatial;
render_mode cull_disabled;
// Осколки: полёт, отскок и покой считаются формулой от времени, поэтому замедление и пауза им безразличны.
// INSTANCE_CUSTOM: x зерно, y задержка, z группа 0..3, w разлёт. Матрица экземпляра: форма и место вылета
uniform mat3 frame=mat3(1.);
uniform vec3 base;          // мировая точка отсчёта
uniform float clock[4];
uniform vec3 origin[4];
uniform vec3 drift[4];
uniform vec4 spread[4];   // x наружу по кругу, y вверх, z доля скорости машины, w сколько осколков показывать
uniform float gloss=.1;
uniform float metal=0.;
uniform float glint=0.;
varying vec3 seed;
float h(float x){return fract(sin(x*127.1+3.7)*43758.5453);}
mat3 rot(vec3 a,float t){float c=cos(t),s=sin(t);vec3 k=a*(1.-c);return mat3(vec3(c+k.x*a.x,k.x*a.y+s*a.z,k.x*a.z-s*a.y),vec3(k.y*a.x-s*a.z,c+k.y*a.y,k.y*a.z+s*a.x),vec3(k.z*a.x+s*a.y,k.z*a.y-s*a.x,c+k.z*a.z));}
void vertex(){
 int g=int(INSTANCE_CUSTOM.z+.5);
 float id=INSTANCE_CUSTOM.x;
 seed=vec3(h(id*91.),h(id*57.+1.),h(id*33.+2.));
 float t=clock[g]-INSTANCE_CUSTOM.y;
 vec4 sp=spread[g];
 mat3 shape=transpose(frame)*mat3(MODEL_MATRIX);
 vec3 off=transpose(frame)*(MODEL_MATRIX[3].xyz-base);
 if(t<0.||id>sp.w){VERTEX=vec3(0.);}
 else{
  float a=seed.x*6.2831853,k=INSTANCE_CUSTOM.w;
  float share=sp.z*(.35+.85*h(id*17.));
  vec3 v=drift[g]*share+vec3(cos(a)*sp.x,(.15+seed.y)*sp.y,sin(a)*sp.x)*k;
  vec3 p=origin[g]+off;
  float hh=max(.02,p.y-.008);
  float t1=(v.y+sqrt(v.y*v.y+19.62*hh))/9.81;
  vec3 fl=v*(1.-.05*min(t,3.));
  float spin=(6.+18.*seed.z)*k;
  float rest=t1;
  if(t<t1){p+=vec3(fl.x,0.,fl.z)*t;p.y+=v.y*t-4.905*t*t;}
  else{
   vec3 q=p+vec3(fl.x,0.,fl.z)*t1;
   float u=(9.81*t1-v.y)*(.20+.16*seed.y);
   vec2 w=fl.xz*(.42+.2*seed.z)+vec2(cos(a*3.),sin(a*3.))*u*.35;
   float t2=2.*u/9.81;float s=t-t1;
   rest=t1+t2;
   if(s<t2){q.xz+=w*s;q.y=.008+u*s-4.905*s*s;}
   else{float tau=.22+.25*seed.x;q.xz+=w*t2+w*.6*tau*(1.-exp(-(s-t2)/tau));q.y=.008;}
   p=q;
  }
  vec3 ax=normalize(seed-.5+vec3(.01));
  float ang=max(0.,rest-t)*spin;
  // у самого объектива крошка превращалась в кирпич
  float cam=distance(frame*p+base,CAMERA_POSITION_WORLD);
  VERTEX=rot(ax,ang)*(shape*VERTEX)*smoothstep(.40,1.1,cam)+p;
  NORMAL=rot(ax,ang)*normalize(shape*NORMAL);
  VERTEX=(inverse(MODEL_MATRIX)*vec4(frame*VERTEX+base,1.)).xyz;
  NORMAL=normalize(transpose(mat3(MODEL_MATRIX))*(frame*NORMAL));
 }
}
void fragment(){
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 ALBEDO=c*(.8+.4*seed.y);
 METALLIC=metal*step(.5,COLOR.a);
 ROUGHNESS=mix(gloss,.8,step(COLOR.a,.3));
 SPECULAR=.6;
 // грань, поймавшая свет
 EMISSION=c*glint*pow(max(0.,dot(NORMAL,normalize(VIEW+vec3(seed.x-.5,.5,seed.z-.5)))),24.);
}
