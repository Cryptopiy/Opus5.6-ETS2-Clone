shader_type spatial;
render_mode cull_disabled,depth_prepass_alpha,diffuse_burley;
// Laminated glass with a web of cracks. Every splinter leans a little and mirrors another piece of
// the sky, the crushed middle is white powder held by the film.
uniform sampler2D web : filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform float growth=0.;
global uniform vec4 km_weather;
varying vec3 across;
varying vec3 upward;
void vertex(){
    across=mat3(MODELVIEW_MATRIX)*vec3(1.,0.,0.);
    upward=mat3(MODELVIEW_MATRIX)*vec3(0.,1.,0.);
}
void fragment(){
    vec4 t=texture(web,UV);
    vec3 n=texture(noise_tex,UV*vec2(7.,3.4)).rgb;
    float run=growth*1.12;
    float on=smoothstep(t.a-.02,t.a+.03,run)*step(.002,growth);
    // A crack is a small mirror of its own: its brightness goes with the angle, one rim lies in shade.
    float glint=.50+.85*fract(t.g*7.3+t.b*4.1+(VIEW.x*1.7+VIEW.y*2.3)*.9);
    float line=t.r*on*min(glint,1.2),rim=clamp(texture(web,UV+vec2(.0009,.0017)).r-t.r,0.,1.)*on;
    // Near the centres the web is so dense that it turns white.
    float dense=on*(1.-smoothstep(.0,.34,t.a+.10*(n.g-.5)))*smoothstep(.25,.9,growth);
    float powder=clamp(line*1.15+dense*(.25+.5*n.r),0.,1.);
    vec2 tilt=(t.gb-.5)*1.5*on;
    vec3 side=normalize(across-NORMAL*dot(across,NORMAL)),up=normalize(upward-NORMAL*dot(upward,NORMAL));
    NORMAL=normalize(NORMAL+side*(tilt.x+.35*line*(n.b-.5))+up*(tilt.y+.35*line*(n.r-.5)));
    float edge=1.-smoothstep(0.,.024,min(min(UV.x*2.,1.-UV.x*2.+1.),min(UV.y,1.-UV.y))+.012*(n.g-.5));
    float fres=pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),4.);
    vec3 tint=vec3(.035,.055,.052);
    ALBEDO=mix(tint,vec3(.78,.83,.82),powder);
    ALBEDO*=1.-.8*rim;
    ALBEDO=mix(ALBEDO,vec3(.016,.017,.018),edge*.92);
    ROUGHNESS=mix(.07,.55,powder);ROUGHNESS=mix(ROUGHNESS,.8,edge);
    // From the seat the pane mirrors the dark cab, from outside the sky.
    float mirror=(CAMERA_VISIBLE_LAYERS&2u)!=0u?.22:1.;
    SPECULAR=.55*mirror;METALLIC=.0;
    // Drops spoil the mirror, the cracks fill with water and grow darker.
    ROUGHNESS+=.12*km_weather.w;ALBEDO*=1.-.25*km_weather.x*powder;
    BACKLIGHT=vec3(.34,.36,.355)*powder;
    // Between the cracks the film stays clear, the wheel and the desk under a fallen pane show through.
    ALPHA=clamp(.15+.62*powder+.36*fres*mirror+.04*on+.30*rim+edge,0.,.97);
}
