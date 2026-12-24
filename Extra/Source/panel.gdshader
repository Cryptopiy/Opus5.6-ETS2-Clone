shader_type spatial;
uniform sampler2D flecks:filter_linear_mipmap_anisotropic;
uniform sampler2D grain:filter_linear_mipmap_anisotropic;
uniform bool fabric;
varying vec3 p;
uniform float force=0.;
void vertex(){
 p=VERTEX;
 float crush=(1.-smoothstep(-5.3,-4.32,p.z))*(1.-smoothstep(.72,2.77,p.y))*force;
 VERTEX.z+=crush*(.38+.211*cos(p.x*11.+p.y*16.)+.063*sin(p.x*28.));
 VERTEX.x+=crush*.152*sign(p.x);
 VERTEX.y+=crush*.14*cos(p.x*5.);
}
void fragment(){
 vec2 uv=vec2(p.x+p.z,p.y+.01*sin(p.x*11.+p.z*8.));
 float dirt=texture(flecks,uv*1.04).r;
 float dust=texture(grain,uv*.42).g;
 float paint=texture(grain,uv*vec2(.31,.102)).r;
 float runs=texture(grain,uv*vec2(.417,.072)).r;
 float grit=texture(grain,uv*1.49).r;
 float spray=abs(texture(grain,uv*vec2(1.11,1.27)).g-.325);
 float lower=1.-smoothstep(.32,1.85+1.3*dust,p.y);
 float spat=smoothstep(.153,.32,spray+abs(grit-.343)*.18)*lower;
 float splash=clamp((.078+smoothstep(.16,.511,dust)*.24+spat*.697+paint*.26)*lower,0.,.86);
 float drizzle=smoothstep(.346,.55,runs)*.17;
 vec3 col=pow(max(COLOR.rgb,vec3(0.)),vec3(2.23));
 float soil=splash*.76+drizzle+smoothstep(.57,.74,dirt)*.11;
 vec3 oxide=vec3(.143,.113,.087)*(dirt+grit+.18);
 ALBEDO=mix(col*(.94+.23*paint),oxide,soil);
 if(fabric){
  float y=p.y-1.355;
  float fold=cos((p.z+.062*sin(y*2.+3.6*p.z))*22.+.91*sin(p.z*31.+4.*y));
  float pull=cos((y-.03*cos(p.z*8.+sin(y*11.+.16)+.68*sin(p.z*13.)))*43.);
  float tension=cos((p.z+.057*sin(y*2.7+p.z*8.))*10.58);
  float near_edge=1.-smoothstep(.21,.76,y);
  float wrinkle=pull*.142*near_edge+fold*(.056+.056*near_edge)+tension*.091;
  ALBEDO=mix(col,oxide,clamp(.05+.18*dust+drizzle+near_edge*(.18+spat*.47+spray),.0,.83));
  ALBEDO*=.91+wrinkle+.22*(dust-.31);
  NORMAL=normalize(NORMAL+vec3(wrinkle*.47,pull*.18*near_edge,0.));
 }
 ROUGHNESS=fabric?.692:.193+soil*.6+dust*.088;
 METALLIC=fabric?.033:.408*(1.-.78*soil);
 SPECULAR=.43;
 CLEARCOAT=fabric?0.:.45*(1.-soil);
 CLEARCOAT_ROUGHNESS=.235;
}
