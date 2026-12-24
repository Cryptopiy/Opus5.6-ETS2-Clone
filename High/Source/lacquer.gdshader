shader_type spatial;
render_mode diffuse_burley,cull_disabled;
uniform vec4 base:source_color;
uniform sampler2D dirt:repeat_enable,filter_linear_mipmap;
uniform sampler2D surface:repeat_enable,filter_linear_mipmap;
uniform bool cut=false;      // carve glazing and panel gaps from the skin
uniform vec4 screen;         // windscreen y0,y1, half widths
uniform vec4 light_a;        // side glazing: rear z, y0, y1, front z at y0
uniform vec4 light_b;        // front z at y1, corner radius, door y0, door rear z
uniform float gloss=1.;
uniform float metal=.35;
uniform float rust=0.;
uniform float mud=1.;
uniform float water=0.;
varying vec3 lp;
varying vec3 ln;
void vertex(){lp=VERTEX;ln=NORMAL;}
float quad(vec2 p,vec2 a,vec2 b,vec2 c,vec2 d,float r){
 vec2 v[4]={a,b,c,d};float s=1e9;float w=1.;
 for(int i=0,j=3;i<4;j=i,i++){
  vec2 e=v[j]-v[i],q=p-v[i];vec2 h=q-e*clamp(dot(q,e)/dot(e,e),0.,1.);s=min(s,dot(h,h));
  bvec3 k=bvec3(p.y>=v[i].y,p.y<v[j].y,e.x*q.y>e.y*q.x);if(all(k)||all(not(k)))w*=-1.;
 }
 return w*sqrt(s)-r;
}
void fragment(){
 float gap=1.;
 vec2 u=vec2(UV.x,1.-UV.y);
 if(cut){
  float r=light_b.y;
  if(UV2.x>.5){
   float d=quad(u,vec2(-screen.z+r,screen.x+r),vec2(-screen.w+r,screen.y-r),vec2(screen.w-r,screen.y-r),vec2(screen.z-r,screen.x+r),r);
   if(d<0.)discard;
   gap=smoothstep(.0,.004,abs(u.y-(screen.x-.055)))*1.;
  }else{
   float d=quad(u,vec2(light_a.w+r,light_a.y+r),vec2(light_b.x+r,light_a.z-r),vec2(light_a.x-r,light_a.z-r),vec2(light_a.x-r,light_a.y+r),r);
   if(d<0.)discard;
   float k=quad(u,vec2(light_a.w-.10,light_b.z),vec2(light_b.x-.07,light_a.z+.10),vec2(light_b.w,light_a.z+.10),vec2(light_b.w,light_b.z),.03);
   gap=smoothstep(.0025,.0065,abs(k));
   gap*=mix(1.,smoothstep(.002,.006,abs(u.y-(light_b.z+.62))),step(k,0.)*.35);
  }
 }
 vec3 a=abs(normalize(ln));
 vec2 p=a.x>.6?lp.zy:(a.z>.6?lp.xy:lp.xz);
 float g1=texture(dirt,p*vec2(.31,.27)).r,g2=texture(dirt,p*vec2(1.7,.19)+.3).r,g3=texture(dirt,p*2.6).r;
 float grit=texture(surface,p*1.4).r;
 float low=1.-smoothstep(.35,1.9,lp.y+(g1-.5)*1.1);
 float grime=mud*clamp(low*smoothstep(.25,.7,g1*.5+g3*.5+low*.25)+.12*smoothstep(.52,.8,g2)*(1.-low),0.,1.);
 vec3 c=base.rgb*COLOR.rgb*mix(.985,1.01,g1);
 c=mix(c,vec3(.17,.075,.032)*mix(.6,1.5,g3),rust*smoothstep(.60,.72,g3*.6+g2*.42));
 c*=mix(.10,1.,gap);
 ALBEDO=mix(c,vec3(.135,.115,.092)*mix(.8,1.2,g3),grime*.72);
 float shine=gloss*(1.-grime);
 ROUGHNESS=clamp(mix(.72,.30,shine)+.02*(grit-.6)-water*.12,.05,1.);
 METALLIC=metal*(1.-grime);
 SPECULAR=.5;
 CLEARCOAT=shine*gap;CLEARCOAT_ROUGHNESS=.045+.05*g1;
 AO=gap;
 if(!FRONT_FACING){NORMAL=-NORMAL;ALBEDO=vec3(.05,.052,.055);METALLIC=0.;CLEARCOAT=0.;ROUGHNESS=.8;}
}
