shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform bool snow;
uniform float proximity;
uniform float brightness;
void vertex(){
 float scale=length(MODEL_MATRIX[0].xyz);
 MODELVIEW_MATRIX=VIEW_MATRIX*mat4(INV_VIEW_MATRIX[0],INV_VIEW_MATRIX[1],INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
 VERTEX*=scale;
 if(!snow) VERTEX.x+=VERTEX.y*.046;
}
void fragment(){
 vec2 d=(UV-.5)*2.;
 float radial=length(d);
 float masking=smoothstep(proximity,proximity+1.6,length(VERTEX));
 float shape=snow?1.-smoothstep(.17,1.,radial):1.-smoothstep(.22,1.,radial);
 ALBEDO=mix(vec3(.29,.34,.43),vec3(.77,.82,.9),brightness);
 ALPHA=masking*shape*(snow?.81:.286);
}
