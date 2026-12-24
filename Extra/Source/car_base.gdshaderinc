// Общее для всех шейдеров машин потока: параметры узла, подвеска, смятие, капли
instance uniform float roll:instance_index(0)=0.;   // пройденный путь, м
instance uniform float spin:instance_index(1)=0.;   // скорость, м/с: выше 7 спицы сливаются
instance uniform float brake:instance_index(2)=0.;  // стоп-сигнал 0..1
instance uniform float turn:instance_index(3)=0.;   // -1 левый, 1 правый, 2 аварийка (мигание задаёт вызывающий)
instance uniform float steer:instance_index(4)=0.;  // поворот передних колёс, рад, вправо плюс
instance uniform vec4 bounce:instance_index(5)=vec4(0.); // ход кузова м, клевок рад, крен рад, 1 у фур (качается кабина)
instance uniform vec4 hit_p:instance_index(6)=vec4(0.);  // точка удара в координатах машины, радиус
instance uniform vec4 hit_d:instance_index(7)=vec4(0.);  // сдвиг, доля гофры
float ch3(vec3 p){p=fract(p*.3183099+.1);p*=17.;return fract(p.x*p.y*p.z*(p.x+p.y+p.z));}
float cn3(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);
 return mix(mix(mix(ch3(i),ch3(i+vec3(1,0,0)),f.x),mix(ch3(i+vec3(0,1,0)),ch3(i+vec3(1,1,0)),f.x),f.y),
  mix(mix(ch3(i+vec3(0,0,1)),ch3(i+vec3(1,0,1)),f.x),mix(ch3(i+vec3(0,1,1)),ch3(i+vec3(1,1,1)),f.x),f.y),f.z);}
float hit_w(vec3 p){return hit_p.w>0.?1.-smoothstep(.18,1.,length((p-hit_p.xyz)*vec3(1.,.72,1.))/hit_p.w):0.;}
vec3 crush(vec3 p){
 // смятие: сдвиг к центру машины, гармошка поперёк удара, выпучивание вверх
 if(hit_p.w<=0.)return p;
 float w=hit_w(p),L=length(hit_d.xyz);if(w<=0.||L<.001)return p;
 vec3 d=hit_d.xyz/L;float s=dot(p-hit_p.xyz,d);
 float n1=cn3(p*5.3+3.)-.5,n2=cn3(p*13.+7.)-.5;
 float a=hit_d.w*min(L,.8),fold=sin(s*31.+n1*7.);
 vec3 q=p+hit_d.xyz*w*(1.+n1*.9*hit_d.w);
 vec3 o=normalize(vec3(p.x*.7,p.y-.45,p.z*.12)+.001);
 q+=o*w*a*(fold*.085+n1*.24+n2*.10);
 q.y+=a*.34*w*(1.-w)*4.*smoothstep(.55,.95,p.y)*(1.-smoothstep(1.5,2.2,p.y));
 return q;
}
mat3 crush_j(vec3 p){float e=.012;vec3 a=crush(p);return mat3(crush(p+vec3(e,0,0))-a,crush(p+vec3(0,e,0))-a,crush(p+vec3(0,0,e))-a)/e;}
vec3 crush_n(vec3 p,vec3 n){
 if(hit_p.w<=0.)return n;
 mat3 j=crush_j(p);vec3 r=cross(j[1],j[2])*n.x+cross(j[2],j[0])*n.y+cross(j[0],j[1])*n.z;
 float l=length(r);return l>1e-5?r/l:n;
}
vec3 ride(vec3 q){
 // кузов ходит на подвеске относительно колёс
 float k=bounce.w>.5?1.-smoothstep(-2.02,-1.98,q.z):1.;
 q.y+=k*(bounce.x+bounce.y*(q.z+(bounce.w>.5?2.9:0.))+bounce.z*q.x);
 q.x-=k*bounce.z*(q.y-.4);
 return q;
}
vec3 body_at(vec3 p){return ride(crush(p));}
// капли дождя: xy наклон нормали, z заполнение; uv метры, вниз по стеклу или стоячие
vec3 drops(vec2 uv,float slope,float t,float px){
 vec3 r=vec3(0.);if(px>.004)return r;
 for(int k=0;k<2;k++){
  float sc=k==0?62.:118.;vec2 g=uv*sc;if(slope>.3&&k==0){g.y-=0.;g=vec2(g.x,g.y*.55);}
  vec2 i=floor(g),f=fract(g)-.5;float h=ch3(vec3(i,float(k)*7.+1.));vec2 c=(vec2(ch3(vec3(i,3.)),ch3(vec3(i,9.)))-.5)*.5;
  float R=.16+.22*fract(h*7.),live=step(h,.42);vec2 d=(f-c);float l=length(d)/R;
  float m=live*(1.-smoothstep(.75,1.,l));r.xy+=d/R*m;r.z=max(r.z,m);
 }
 return r*(1.-smoothstep(.0015,.004,px));
}
