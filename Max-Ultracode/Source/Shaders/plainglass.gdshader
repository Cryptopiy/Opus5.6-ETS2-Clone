shader_type spatial;
render_mode cull_disabled,diffuse_burley;
// Vertex colour, roughness and metal, the arithmetic of the engine's own material.
uniform vec2 plain_finish=vec2(.5,0.);
uniform float plain_alpha=1.;
void vertex()
{
    COLOR.rgb=mix(pow((COLOR.rgb+vec3(.055))*(1./(1.+.055)),vec3(2.4)),COLOR.rgb*(1./12.92),lessThan(COLOR.rgb,vec3(.04045)));
}
void fragment()
{
    ALBEDO=COLOR.rgb;
    ROUGHNESS=plain_finish.x;
    METALLIC=plain_finish.y;
    SPECULAR=.5;
    ALPHA=plain_alpha*COLOR.a;
}
