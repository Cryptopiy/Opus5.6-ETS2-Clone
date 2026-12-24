shader_type sky;
uniform sampler2D pano:filter_linear_mipmap,repeat_enable;
uniform float strength=1.;
uniform float offset=0.;
uniform float turn=0.;
uniform vec3 tint=vec3(1.);
uniform vec3 sun;
uniform float glow;
uniform float stars;
float rnd(vec3 p){return fract(sin(dot(p,vec3(12.98,78.23,37.71)))*43758.5453);}
void sky(){
 vec2 t=SKY_COORDS;
 t.x+=offset+turn;
 vec3 c=textureLod(pano,t,0.).rgb;
 float k=max(0.,dot(EYEDIR,sun));
 vec3 s=min(c,vec3(7.))*tint*strength;
 if(!AT_CUBEMAP_PASS){
  s+=vec3(1.,.82,.6)*glow*(pow(k,60.)*.12+pow(k,900.)*.9+pow(k,40000.)*30.);
  vec3 g=floor(EYEDIR*230.);
  s+=stars*step(.9978,rnd(g))*vec3(.8,.9,1.)*.35*smoothstep(.02,.3,EYEDIR.y)*rnd(g+4.);
 }
 COLOR=s;
}
