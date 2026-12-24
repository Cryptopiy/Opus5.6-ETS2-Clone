shader_type spatial;
global uniform vec4 km_weather;
uniform sampler2D col_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D nr_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D speckle : source_color,filter_linear_mipmap,repeat_enable;
varying vec3 world_pos;
varying vec3 orient;
void vertex(){
   world_pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
   orient=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    // Geometry below the water line must not intercept the mirrored view.
    if(CAMERA_POSITION_WORLD.y<-.12 && world_pos.y<.022){discard;}
    vec3 n=normalize(orient);
    vec3 grain=texture(speckle,(world_pos.xy+world_pos.zy*.73)*.51).rgb;
    float frost=km_weather.y*smoothstep(.22,.62,n.y+grain.r*.52);
    vec3 base=texture(col_tex,UV).rgb*pow(COLOR.rgb,vec3(2.2));
    vec3 albedo=base*(.87+grain*1.16);
    albedo=mix(albedo,dot(albedo,vec3(.38,.47,.15))*vec3(.96,.97,.99),.58);
    albedo*=mix(.41,1.,smoothstep(-.2,1.08,world_pos.y+grain.g*.51));
    float wet=km_weather.x;
    ALBEDO=mix(albedo*(1.-wet*.39),vec3(.71,.75,.765)*(.61+grain),frost);
    NORMAL_MAP=texture(nr_tex,UV).rgb;
    NORMAL_MAP_DEPTH=1.;
    ROUGHNESS=.90-wet*.51+.1*grain.r;
    SPECULAR=.27+.14*wet;
}
