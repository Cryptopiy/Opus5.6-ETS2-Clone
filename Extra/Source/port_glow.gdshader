shader_type spatial;
// Плафоны: COLOR свет, COLOR.a яркость. lit 0..1 включает
uniform float lit=1.;
void fragment(){
 vec3 c=pow(max(COLOR.rgb,vec3(0.)),vec3(2.2));
 float sat=max(max(c.r,c.g),c.b)-min(min(c.r,c.g),c.b);ALBEDO=mix(vec3(.62),c,clamp(.35+sat,0.,1.))*mix(.75,.42,sat);EMISSION=c*COLOR.a*(UV.y<-20.?7.:mix(.05,9.,lit));ROUGHNESS=.22;SPECULAR=.6;
 // UV.x меньше -20: окно, днём тёмное стекло, ночью тёплый свет
 if(UV.x<-20.){ALBEDO=vec3(.010,.014,.019);METALLIC=.45;ROUGHNESS=.10;}
}
