shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
void fragment(){
    // Fifteen bits, in local space. One count is just under a quarter millimetre.
    float unit=floor(clamp(-VERTEX.z*4096.,0.,32767.));
    vec3 part=vec3(floor(unit/1024.),mod(floor(unit/32.),32.),mod(unit,32.));
    ALBEDO=(part+1.)/32.;
}
