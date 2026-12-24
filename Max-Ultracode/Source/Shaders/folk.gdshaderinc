// Общее для людей: растворение уровней детализации, дождь и снег, свет фар на возвратной ленте.
#include "res://Shaders/returnbeam.gdshaderinc"
global uniform vec4 km_weather;   // влага, снег, ночь, дождь
global uniform vec4 km_motion;    // часы, ветер, тоннель, молния
global uniform vec4 km_lamps;
global uniform vec4 km_front;
instance uniform vec4 fade=vec4(-2.,-1.,900.,901.);   // начало и конец появления, начало и конец исчезновения
varying flat float presence;
varying vec3 world;
// Расстояние от камеры до середины человека одно на всю сетку, соседние уровни берут встречные доли узора
float dissolve(mat4 model,vec3 lens){
    float d=distance((model*vec4(0.,.95,0.,1.)).xyz,lens);
    float a=clamp((d-fade.x)/(fade.y-fade.x),0.,1.),b=clamp((d-fade.z)/(fade.w-fade.z),0.,1.);
    return a<1.?a:1.+b;                                        // 0..1 появляется, 1..2 исчезает
}
float grain(vec2 p,float time){
    p=floor(p)+5.588238*float(int(time*97.)%61);
    return fract(52.9829189*fract(dot(p,vec2(.06711056,.00583715))));
}
bool gone(float k,vec2 pixel,float time){
    if(k==1.)return false;
    float g=grain(pixel,time);
    return k<1.?g>=k:g<k-1.;
}
