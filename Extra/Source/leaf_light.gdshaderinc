// Общая часть растительности: размеры крон, ветер, самотень по толще листвы, свет с просветом
uniform vec4 crown[24];   // центр по высоте, полуоси горизонтальная и вертикальная, плотность листвы на метр
uniform float snow;
uniform float wet;
uniform float wind=1.;
uniform float clock;
uniform float origin;
uniform float swap=78.;       // средний план уходит в дальний вид
uniform float near_swap=1000.;  // ближний меш уходит в средний; больше swap значит среднего уровня в мире нет
varying flat vec4 cr;
varying flat vec3 csc;
varying vec3 cq;
varying float cao;
varying float cleaf;
varying flat float chash;
// доля видимости уровня: следующий уровень полностью встаёт под текущим, затем текущий растворяется
float level_fade(float lvl,float dist){
 if(near_swap>=swap)return lvl<.5?1.-smoothstep(swap,swap+11.,dist):0.;
 float n=min(near_swap,swap-10.);
 return lvl<.5?1.-smoothstep(n,n+5.,dist):smoothstep(n-6.,n-1.,dist)*(1.-smoothstep(swap,swap+11.,dist));
}
float ign(vec2 p){return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));}
// качание: одно поле для веток и листвы, поэтому карты не отрываются от сучьев
vec3 sway(vec3 p,vec3 at){
 vec2 g=at.xz+vec2(0.,-origin);float t=clock;
 float gust=sin(g.x*.043+g.y*.031+t*.71)*.5+.5;gust=.30+gust*gust;
 float far=clamp(length(p.xz)*.22,0.,1.);float hi=clamp(p.y*.07,0.,1.2);
 float a=wind*gust;
 vec3 o=vec3(sin(t*.93+g.x*.31),0.,cos(t*.81+g.y*.27))*.045*hi*hi;
 o+=vec3(sin(t*1.7+p.y*.55+p.z*.8+g.x*.6),.6*sin(t*2.1+p.x*.9+p.z*.7+g.y),cos(t*1.43+p.y*.47+p.x*.8+g.y*.5))*.038*far*min(1.,p.y*.4);
 return o*a;
}
#define CROWN(m,kind,wp) cr=crown[int(clamp(kind+.5,0.,23.))];csc=1./vec3(length(m[0].xyz),length(m[1].xyz),length(m[2].xyz));cq=(wp-m[3].xyz)*csc-vec3(0.,cr.x,0.)
// доля света, прошедшая через крону от точки к источнику
float through(vec3 l,float thin,vec4 cr_,vec3 csc_,vec3 cq_,float hash_){
 vec3 ax=vec3(cr_.y,cr_.z,cr_.y);vec3 d=l*csc_/ax;vec3 q=cq_/ax;
 float a=dot(d,d),b=dot(q,d),c=dot(q,q)-1.,h=b*b-a*c;
 if(h<=0.)return 1.;
 float t=max(0.,(-b+sqrt(h))/a)*csc_.y;
 // разные карты пропускают по-разному: солнечные блики внутри кроны
 return .15+.85*exp(-t*cr_.w*thin*(.18+.30*hash_));
}
