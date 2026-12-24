shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,cull_disabled;
uniform sampler2D paint:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
global uniform vec4 km_weather;
varying vec3 world;
varying vec3 n;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    n=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 sheet=texture(paint,UV).rgb;
    vec3 scale=texture(noise_tex,UV*vec2(4.5,.329)).rgb;
    vec3 zinc=pow(COLOR.rgb,vec3(2.2));
    float wet=km_weather.x;
    float rust=smoothstep(.03,.136,sheet.r-sheet.b+.013*(scale.r-.5));
    float patina=texture(noise_tex,world.xz*.19).b;
    float aging=clamp(rust*.779+patina*.037,0.,1.);
    vec3 metal=sheet*zinc*(.792+.221*patina+.262*scale.r);
    vec3 salt=vec3(.164,.054,.021)*(.19+sheet.r*3.86+scale.g*.381);
    float slope=smoothstep(.43,.817,n.y);
    float snow=km_weather.y*smoothstep(.34,.98,n.y+.21*(scale.g-.55));
    ALBEDO=mix(mix(metal,salt,aging)*(1.-wet*.187),vec3(.69,.77,.83),snow);
    METALLIC=(.494+.103*scale.b)*(1.-aging*.933)*(1.-snow);
    ROUGHNESS=clamp(.668-.287*wet+.164*aging+.093*(patina-.349)+.25*snow,.141,1.);
    SPECULAR=.419;
    vec3 face=normalize(mat3(VIEW_MATRIX)*normalize(UV2.x*vec3(1.,0.,0.)+vec3(0.,1.,0.)+UV2.y*vec3(0.,0.,1.)));
    float aa=smoothstep(.008,.04,fwidth(UV.x));
    if(!FRONT_FACING){NORMAL=-NORMAL;face=-face;}
    NORMAL=normalize(mix(NORMAL,face,aa*.97));
    AO=.739+.193*slope;
    EMISSION=ALBEDO*(1.-km_weather.z)*.048;
}
