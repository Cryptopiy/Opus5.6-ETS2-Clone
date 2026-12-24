shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
uniform bool snow=false;
uniform float light=1.;
global uniform vec3 eye_pos;
varying float fade;
void vertex(){
 vec3 c=MODEL_MATRIX[3].xyz;float s=length(MODEL_MATRIX[0].xyz);
 vec3 d=INV_VIEW_MATRIX[3].xyz-c;
 vec3 up=snow?INV_VIEW_MATRIX[1].xyz:normalize(MODEL_MATRIX[1].xyz);
 vec3 r=normalize(cross(up,d));
 vec3 w=c+(r*VERTEX.x+up*VERTEX.y)*s;
 VERTEX=(inverse(MODEL_MATRIX)*vec4(w,1.)).xyz;
 // nothing falls inside the cab
 fade=smoothstep(1.9,3.2,length(d))*(1.-smoothstep(20.,42.,length(d)));
}
void fragment(){
 vec2 q=UV-.5;
 float a=snow?smoothstep(.5,.12,length(q)):smoothstep(.5,.1,abs(q.x))*smoothstep(.5,.2,abs(q.y));
 ALBEDO=vec3(.80,.84,.88)*light*(snow?.85:.75);
 ALPHA=a*fade*(snow?.9:.34);
}
