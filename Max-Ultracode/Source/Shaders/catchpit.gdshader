shader_type spatial;
render_mode diffuse_burley;
global uniform vec4 km_weather;
uniform sampler2D scale_tex : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D form : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D gravel : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D stone : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D cement : filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
varying vec3 world;
varying float up;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec2 p=vec2(dot(world.xz,vec2(.79,.88)),world.y+UV.y*.15);
    vec3 n=texture(noise_tex,p/2.98).rgb;
    vec3 grain=texture(noise_tex,p*1.98).rgb;
    vec2 surface=UV+vec2(COLOR.a*2.7,n.x*.03);
    float alternate=step(.51,COLOR.a);
    vec2 face_uv=vec2(UV.x*(.478+COLOR.a*.29)+COLOR.a*1.27,
                      alternate*.5+clamp(.015+abs(.294-UV.y)*(.978+.225*COLOR.a)+.029*(n.r-.44),.014,.479));
    vec3 pit=texture(gravel,surface/.51).rgb;
    float grit=dot(pit,vec3(.29,.55,.16));
    vec3 colour=texture(form,surface/1.53).rgb;
    vec3 streaks=texture(noise_tex,vec2(p.x*1.86,p.y*.31)).rgb;
    vec3 moss=texture(stone,surface/.75).rgb;
    float joint=1.-smoothstep(.0,.054,min(UV.x,1.99-UV.x)+.026*(grain.g-.51));
    float face=1.-smoothstep(.15,.83,up);
    float seal=1.-smoothstep(-.19,.25,UV.y+.16*(n.x-.47)+.153*(grain.b-.47));
    float wicking=smoothstep(.35,.83,streaks.r*1.13+.14*(n.g-.5)+.19*joint)*face;
    float line=smoothstep(.37,.96,seal+.27*(n.g-.5)+.17*grain.r+.49*joint+.27*wicking);
    float smear=clamp(.19*joint+.21*wicking+.5*seal,0.,.77);
    float age=.62+.72*grit+.29*(grain.g-.55);
    vec3 chalk=colour*pow(COLOR.rgb,vec3(2.16))*age*.65*vec3(.96,.969,1.02);
    vec3 crust=texture(scale_tex,face_uv).rgb;
    float pale=clamp(.42+1.6*grit,.42,.99);
    chalk=mix(chalk,crust*pale*vec3(.764,.806,.823)*(.66+.26*COLOR.a),.897);
    chalk=mix(chalk,chalk*vec3(.286,.245,.18),smear*.67);
    vec3 deposit=moss*vec3(.78,.718,.32)*(.35+grit*.87);
    chalk=mix(chalk,deposit,line*(.373+.12*wicking));
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.36,.85,up+.32*(grain.g-.58));
    ALBEDO=mix(chalk*.871*(1.-wet*(.21+.34*wicking)),vec3(.67,.696,.73),snow);
    vec3 packed=texture(cement,surface*.924).rgb;
    NORMAL_MAP=vec3(packed.rg,1.);
    NORMAL_MAP_DEPTH=1.567;
    ROUGHNESS=clamp(packed.b+.071-.31*wet+.08*smear,.39,.95);
    SPECULAR=.25+.11*wet;
    AO=.66+.25*smoothstep(-.17,.23,UV.y)-joint*.28;
}
