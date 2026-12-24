shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled;
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
uniform sampler2D depth_tex:hint_depth_texture,filter_nearest;
uniform vec3 tint:source_color=vec3(1.);
uniform float light=1.;
varying float seed;
void vertex(){
 mat4 m=VIEW_MATRIX*mat4(INV_VIEW_MATRIX[0],INV_VIEW_MATRIX[1],INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
 vec3 s=vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
 seed=fract(MODEL_MATRIX[3].x*.37+INSTANCE_CUSTOM.x);
 MODELVIEW_MATRIX=m*mat4(vec4(s.x,0.,0.,0.),vec4(0.,s.y,0.,0.),vec4(0.,0.,s.z,0.),vec4(0.,0.,0.,1.));
}
void fragment(){
 vec2 q=UV-.5;float r=length(q)*2.;
 float n=texture(noise,UV*vec2(.55,.11)+seed).r*.6+texture(noise,UV*vec2(1.6,.32)-seed).r*.4;
 float a=smoothstep(1.,.15,r+(n-.5)*1.5);
 float d=texture(depth_tex,SCREEN_UV).r;
 vec4 p=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,d,1.);
 float soft=clamp((VERTEX.z-p.z/p.w)*.9,0.,1.);
 ALBEDO=tint*light*mix(.75,1.15,n)*COLOR.rgb;
 ALPHA=a*COLOR.a*soft*clamp(length(VERTEX)*.4-.3,0.,1.);
}
