// Трещины лобового стекла по карте wreck_glass (узел head, x -1.2..1.2, y 2.15..3.35): одинаковы снаружи и из кабины
uniform sampler2D web:filter_linear_mipmap_anisotropic,repeat_disable;
vec2 web_uv(vec3 p){return vec2((p.x+1.2)/2.4,(3.35-p.y)/1.2);}
// прогиб внутрь: общий у центра удара и ступенька по осколкам
vec3 web_sag(vec3 p){
 vec4 g=dm(2,3);
 if(g.z<=0.)return vec3(0.);
 vec2 o=p.xy-vec2(-.30,2.50),q=p.xy-vec2(.62,2.42);
 float w=exp(-dot(o,o)*5.5)+.6*exp(-dot(q,q)*8.);
 float e=smoothstep(1.16,.95,abs(p.x))*smoothstep(2.22,2.36,p.y)*smoothstep(3.2,3.02,p.y);
 return vec3(0.,-.10*g.w*w*e,g.w*w*e);
}
// x линия, y выпал, z побелевшая крошка, w номер осколка
vec4 web_at(vec3 p,float far){
 vec4 g=dm(2,3);
 if(g.z<=0.)return vec4(0.);
 vec4 t=texture(web,web_uv(p));
 float come=smoothstep(t.g-.04,t.g+.04,g.z*1.15);
 float gone=step(t.b,smoothstep(.50,1.,g.z)*g.w*.62)*step(.5,come);
 float line=clamp(t.r*(1.+far*2.5),0.,1.);
 return vec4(line*come,gone,t.a*come*smoothstep(.05,.75,g.z),t.b);
}
