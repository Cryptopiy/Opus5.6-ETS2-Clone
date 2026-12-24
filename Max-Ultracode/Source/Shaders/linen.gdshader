shader_type spatial;
render_mode cull_disabled, diffuse_lambert;
global uniform vec4 km_motion;
global uniform vec4 km_weather;
uniform sampler2D weft:repeat_enable,filter_linear_mipmap;
varying float fold;
void vertex(){
    vec3 loc=MODEL_MATRIX[3].xyz;
    float phi=loc.x*.46+loc.z*.33;
    float active=km_motion.y;
    float t=km_motion.x*2.13;
    float air=sin(phi+VERTEX.x*.68+t)+.77*sin(phi+VERTEX.z*.4+t*.67);
    float wave=sin(UV.x*21.48+air*.52+UV.y*1.76+phi);
    float snap=sin(t*2.76+UV.y*6.-phi+UV.x*3.1);
    float f=UV.y;
    VERTEX.z+=.073*wave*f+.17*air*active*f+.061*snap*f*f*active;
    VERTEX.y+=.107*f*air*air*active+.018*wave*f*f;
    NORMAL.x-=.647*wave*f;
    NORMAL.y+=.18*air*f;
    NORMAL=normalize(NORMAL);
    fold=wave*.077-.118*sin(UV.x*21.48+air*.52+UV.y*1.76+phi+1.57);
}
void fragment(){
    vec3 slub=texture(weft,UV*4.12).rgb;
    float seam=1.-smoothstep(.007,.017,min(min(UV.x,1.-UV.x),min(UV.y,1.-UV.y)));
    vec3 dye=pow(COLOR.rgb,vec3(2.2));
    ALBEDO=dye*(.75+.27*slub.g+.12*slub.r+.8*fold-.217*seam);
    ROUGHNESS=.75+.21*slub.b-km_weather.x*.124;
    SPECULAR=.24;
    BACKLIGHT=ALBEDO*.319;
    if(!FRONT_FACING)NORMAL=-NORMAL;
}
