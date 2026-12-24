shader_type spatial;
render_mode unshaded,shadows_disabled;
// Тёмная подложка под водой: без неё сквозь сглаженные края травы у берега просвечивало небо
uniform vec3 air_color=vec3(.4,.5,.6);
void fragment(){ALBEDO=air_color*vec3(.36,.47,.53);}
