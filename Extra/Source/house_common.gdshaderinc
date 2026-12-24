// Общие функции построек: шум, касательный базис из UV (в метрах), мокрый и снежный верх
#include "res://tint.gdshaderinc"
float lum(vec3 c){return dot(c,vec3(.3,.59,.11));}
// нормаль из карты, базис строится по производным, UV могут быть повёрнуты
vec3 bumped(vec3 n,vec3 v,vec2 uv,vec2 m){
 vec3 a=dFdx(v),b=dFdy(v);vec2 s=dFdx(uv),t=dFdy(uv);
 vec3 x=cross(b,n),y=cross(n,a);
 vec3 T=x*s.x+y*t.x,B=x*s.y+y*t.y;
 float k=1./sqrt(max(max(dot(T,T),dot(B,B)),1e-20));
 return normalize(n+(T*k*m.x+B*k*m.y)*sign(dot(cross(a,b),n)+1e-9));
}
float fbm3(vec2 p){return tn(p)*.55+tn(p*2.13+9.)*.29+tn(p*4.7+3.)*.16;}
