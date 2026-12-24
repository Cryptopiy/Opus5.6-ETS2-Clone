shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
#include "canopy.gdshaderinc"
uniform bool masked=false;
uniform bool tree_form=false;
void vertex(){
    if(tree_form)UV=panel_uv(UV,COLOR.a);
}
uniform sampler2D opacity : filter_linear_mipmap,repeat_disable;
void fragment(){
    if(masked&&texture(opacity,UV).a<.326)discard;
    // 15 bits of orthographic depth at 1/8 m precision. Spare zero is empty sky.
    float unit=floor(clamp(-VERTEX.z*8.,0.,32767.));
    vec3 part=vec3(floor(unit/1024.),mod(floor(unit/32.),32.),mod(unit,32.));
    ALBEDO=(part+1.)/32.;
}
