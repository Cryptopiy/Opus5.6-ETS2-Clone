shader_type spatial;
uniform sampler2D albedo:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D relief:hint_normal,filter_linear_mipmap_anisotropic;
uniform mat4 to_cab;
uniform vec3 lamp=vec3(0.);
varying vec3 c;varying vec3 cn;
void vertex(){mat4 m=to_cab*MODEL_MATRIX;c=(m*vec4(VERTEX,1.)).xyz;cn=normalize((m*vec4(NORMAL,0.)).xyz);}
float pane(vec3 q,vec3 nw,float area,vec3 n){vec3 v=q-c;float d=dot(v,v);v/=sqrt(d);return area*max(dot(n,v)*.8+.2,0.)*abs(dot(nw,v))/(3.1416*(d+.06));}
void fragment(){
 vec3 t=texture(albedo,UV).rgb;
 vec3 n=texture(relief,UV).rgb;
 float l=dot(t,vec3(.3,.6,.1));
 ALBEDO=mix(vec3(l),t,.64)*vec3(.84,.83,.82);
 NORMAL_MAP=n;NORMAL_MAP_DEPTH=.55;
 ROUGHNESS=.50;SPECULAR=.42;
 SSS_STRENGTH=.16;
 vec3 q=normalize(cn);float open=0.;
 for(int i=0;i<3;i++){float x=-.18+float(i)*.79;open+=pane(vec3(x,-.10,-1.20),vec3(0,.1,1.),.42,q)+pane(vec3(x,.44,-1.15),vec3(0,.1,1.),.42,q);}
 open+=pane(vec3(-.56,.10,-.62),vec3(1,0,0),.42,q)+pane(vec3(-.56,.10,-.05),vec3(1,0,0),.34,q);
 AO=clamp(.10+open*1.8,0.,1.);AO_LIGHT_AFFECT=0.;
 EMISSION=ALBEDO*lamp*.9;
}
