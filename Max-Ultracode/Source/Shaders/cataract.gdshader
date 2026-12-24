shader_type spatial;
render_mode unshaded, cull_disabled,blend_mix,depth_draw_never,shadows_disabled;
global uniform vec4 km_motion;
global uniform vec4 km_haze;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D noise_tex:filter_linear_mipmap_anisotropic,repeat_enable;
void fragment(){
    float t=km_motion.x;
    float phase=UV2.y;
    float progress=UV2.x;
    float jet=COLOR.r;
    float wet=km_weather.x;
    float lower=.29*sin(progress*.093+phase)+.14*sin(progress*.207)+.088*sin(progress*.499+phase);
    float mass=COLOR.b;
    vec2 a=vec2(UV.x*.38+phase,UV.y*.122-t*.122);
    vec3 stream=texture(noise_tex,a).rgb;
    float drift=(stream.r-.5)*.42;
    float change=texture(noise_tex,vec2(progress*.0071,phase)).r;
    float x=UV.x+.26*lower+drift+(COLOR.g-.493)*.23;
    float rim=abs(x)*(.71+.62*mass-.14*wet+.41*change);
    vec3 fine=texture(noise_tex,vec2(a.x*2.7,a.y*.64)).rgb;
    float branch=abs(x-(.22+.54*change)*jet+.23*lower);
    float centre=1.-smoothstep(.085,.44,rim);
    float threads=1.-smoothstep(.035,.18,branch);
    float wash=(1.-smoothstep(.09,.98,rim))*.41*stream.r*jet;
    float foam=clamp(.24+jet*.64+fine.r*.46+stream.g*.34-.34,.0,1.3);
    float braid=texture(noise_tex,vec2(x*.49+phase,(UV.y-.9*t)*.072)).r;
    foam*=.51+.68*smoothstep(.26,.64,braid);
    threads*=.33+1.29*smoothstep(.32,.68,change);
    float shade=.32+.38*foam+.36*fine.r;
    float strength=min(1.,.52+km_sun.w*.26);
    vec3 tint=mix(vec3(.32,.44,.47),vec3(.82,.89,.965),shade);
    ALBEDO=tint*strength*(1.-km_weather.z*.873);
    // The thin water ribbons blend after the opaque atmospheric pass.
    // Attenuate their contrast in the same air column as the cliff, so
    // white water is not visible through a fully obscured mountainside.
    float d=length(VERTEX);
    float y=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).y;
    float height=max(.0,min(y,CAMERA_POSITION_WORLD.y));
    float low=1.-smoothstep(70.,570.,height);
    float column=d*km_haze.w*(.268+.863*low);
    float mantle=smoothstep(.33,1.81,column)*(.3+.59*km_weather.w);
    float cloud=1.-smoothstep(90.,473.,y);
    float sight=exp(-column*(.738+mantle*.53))*(1.-.531*mantle*cloud);
    ALPHA=(clamp((max(centre,threads*.84)*foam+wash)*COLOR.a,.0,.96))*sight;
}
