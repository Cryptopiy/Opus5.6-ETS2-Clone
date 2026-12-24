shader_type spatial;
uniform vec3 a:source_color=vec3(.72,.05,.03);
uniform vec3 b:source_color=vec3(.85,.85,.82);
varying vec3 lp;
void vertex(){lp=VERTEX;}
void fragment(){
 float s=step(.5,fract((lp.x*sign(lp.x)+lp.y)*5.2));
 vec2 h=abs(fract(lp.xy*180.)-.5);
 ALBEDO=mix(a,b,s);ROUGHNESS=.32;SPECULAR=.7;EMISSION=ALBEDO*(.02+.03*step(h.x+h.y,.4));
}
