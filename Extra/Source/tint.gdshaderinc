// Общий цвет лугов: грунт и трава берут один оттенок по мировой точке
// номер клетки держим в пределах 4096: дальше по трассе точности float не хватало, и на стыках клеток шли ступеньки
float th(vec2 p){p=mod(p,4096.);p=fract(p*vec2(.1031,.1030));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x);}
float tn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(th(i),th(i+vec2(1,0)),f.x),mix(th(i+vec2(0,1)),th(i+vec2(1,1)),f.x),f.y);}
vec3 meadow_tint(vec2 xz,float s){
 float a=tn(xz*.021+7.)*.6+tn(xz*.077)*.4;
 float b=tn(xz*.31+3.)*.55+tn(xz*.9)*.45;
 vec3 lush=vec3(.078,.098,.034);vec3 dry=vec3(.150,.133,.068);vec3 deep=vec3(.046,.063,.025);
 float low=smoothstep(11000.,12500.,s);
 vec3 c=mix(deep,lush,smoothstep(.2,.62,a+.18*(b-.5)));
 c=mix(c,dry,clamp(smoothstep(.50,.92,a*.40+b*.60+low*.10)*(.50+.35*low),0.,1.));
 float big=tn(xz*.0063+21.);c*=mix(.74,1.24,big);
 c=mix(c,c*vec3(1.22,1.06,.80),smoothstep(.55,.85,tn(xz*.013+40.))*.7);
 return c;
}
