shader_type spatial;
render_mode unshaded, cull_disabled,blend_mix,depth_draw_never,shadows_disabled;
global uniform vec4 km_motion;
global uniform vec4 km_haze;
global uniform vec4 km_weather;
global uniform vec4 km_sun;
uniform sampler2D noise_tex:filter_linear_mipmap,repeat_enable;
void fragment(){
    vec2 spot=vec2(UV.x-UV.y*.22,UV.y+.05);
    float edge=1.-smoothstep(.08,.98,length(spot));
    vec2 flow=UV*.252+UV2.xx+vec2(-.054,-.082)*km_motion.x;
    vec3 vapor=texture(noise_tex,flow).rgb;
    float puff=smoothstep(.22,.86,vapor.r*.79+vapor.g*.29);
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
    ALPHA=(edge*UV2.y*(.15+.62*puff))*sight;
    ALBEDO=vec3(.58,.68,.78)*(.52+.174*km_sun.w)*(1.-.84*km_weather.z);
}
