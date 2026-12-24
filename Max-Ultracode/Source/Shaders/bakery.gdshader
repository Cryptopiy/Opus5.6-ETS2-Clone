shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D speck:repeat_enable,filter_linear_mipmap;
uniform sampler2D board:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
global uniform vec4 km_weather;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
    vec3 n=abs((INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz);
    vec3 grain=texture(speck,p.xy*vec2(5.1,7.)+p.z*1.41).rgb;
    vec3 seed=texture(speck,(p.xy+p.z*vec2(.6,.4))*1.29).rgb;
    vec3 timber=texture(board,vec2(p.x+p.z*1.13,p.y*.65+p.z*.8)*.923).rgb;
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    bool bread=COLOR.b<.47&&COLOR.r>.53;
    bool indoor=abs(p.x)>1.||p.z<-.199&&p.y>1.17;
    if(bread){
        float dust=smoothstep(.658,.861,grain.b*.6+seed.r*.35+n.y*.179);
        base=base*(.27+.54*seed.g+.58*grain.g);
        base=mix(base,vec3(.598,.453,.301),dust*.65);
        base*=.691+.461*smoothstep(.0,.673,n.y);
    }else base*=vec3(.51,.57,.67)+timber*2.56;
    float depth=-p.z;
    float light=exp(-.587*min(4.,max(.0,depth-.5)));
    float pendent=.65+.35*cos((p.x+.12)*3.76);
    vec3 warm=vec3(1.,.661,.355);
    ALBEDO=base;
    ROUGHNESS=.74+.18*seed.g;
    SPECULAR=.261;
    EMISSION=base*warm*(.18+.36*pendent)*light*(1.-.49*km_weather.z)*(indoor?1.:.019);
}
