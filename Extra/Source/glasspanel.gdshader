shader_type spatial;
// Экран под стеклом: картинка светится, поверх лёгкий блик
uniform sampler2D face:source_color,filter_linear_mipmap_anisotropic;
uniform mat4 to_cab;
uniform float night;
uniform vec3 lamp;
void fragment(){
 vec3 t=texture(face,UV).rgb;
 vec2 e=min(UV,1.-UV);
 ALBEDO=vec3(.012);
 EMISSION=t*mix(1.05,.62,night)*smoothstep(.0,.012,min(e.x*2.4,e.y));
 ROUGHNESS=.10;SPECULAR=.42;AO=.35;AO_LIGHT_AFFECT=0.;
}
