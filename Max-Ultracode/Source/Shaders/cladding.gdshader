shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D steel_tex:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D patina:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D rust:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 world;
varying vec3 orient;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    orient=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 n=normalize(orient);
    vec3 axis=normalize(abs(n.y)>.96?vec3(1.,0.,0.):cross(n,vec3(0.,1.,0.)));
    float x=dot(world,axis);
    vec2 p=vec2(x,-world.y);
    vec3 grain=texture(noise_tex,p*vec2(1.13,.052)).rgb;
    vec3 milled=texture(steel_tex,p*.211).rgb;
    float phase=x*4.86;
    float aa=1.-smoothstep(.21,.98,fwidth(phase));
    float seam=fract(phase);
    float slant=(smoothstep(.17,.33,seam)-smoothstep(.33,.51,seam))-(smoothstep(.59,.7,seam)-smoothstep(.7,.82,seam));
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    float wear=smoothstep(.57,.84,grain.g+grain.b*.10)*.24;
    float runoff=smoothstep(.48,.77,grain.r*.83+grain.g*.26)*(.37+.62*smoothstep(.0,.53,milled.g));
    base=mix(base,vec3(.128,.096,.084),clamp(wear+runoff*.28,.0,.59));
    vec3 warp=texture(noise_tex,p*.1367).rgb;
    // Drift the touch-up patches from panel to panel without bending the ribs.
    vec2 sample_st=p*vec2(.268,.314)+.052*(grain.rg-.5)+.781*(warp.gb-.5);
    sample_st.y+=.171*sin(.956*p.x)+.196*sin(.368*p.x);
    float lod=clamp(log2(max(.36,611.*length(fwidth(sample_st)))),0.,7.);
    float gutter=.005+.017*smoothstep(3.,7.,lod);
    vec2 loc=mix(vec2(gutter),vec2(1.-gutter),abs(fract(sample_st*.5-.25)*2.-1.));
    bool blue=COLOR.b-COLOR.r>.069;
    vec3 sheet=textureLod(patina,vec2(blue?0.:.5,0.)+.5*loc,lod).rgb;
    float mark=blue?smoothstep(-.02,.049,sheet.r-sheet.b):smoothstep(.0,.148,sheet.r-sheet.b);
    vec3 oxide=texture(rust,p*.511).rgb;
    vec3 streaks=texture(noise_tex,p*vec2(2.93,.074)).rgb;
    float run=smoothstep(.647,.857,streaks.r*.81+.278*streaks.b+.114*grain.r);
    float stain=.31+.461*streaks.g;
    vec3 powder=blue?sheet:sheet*(.76*base+.31);
    float depth=mix(.161,blue?.216:.341,stain)*(.63+.475*warp.r);
    float rusted=mark*smoothstep(.343,.69,.478*warp.b+.32*grain.g+.23*streaks.r);
    base=mix(base,powder,clamp(depth+.17*rusted,.0,.79));
    float joints=1.-smoothstep(.0,.112,abs(fract(x*.347+.4)-.5));
    base*=1.-.286*run*(.17+.59*joints)-.122*rusted;
    base=mix(base,oxide*vec3(.39,.207,.092),run*stain*.484);
    base*=.721+.386*grain.g+.139*streaks.r;
    ALBEDO=base*(.63+.27*grain.r+.32*milled.g)*(1.-aa*.44*smoothstep(.71,.95,seam));
    SPECULAR=.41;
    ROUGHNESS=.564+.19*grain.g-.22*km_weather.x+.161*mark;
    METALLIC=.26;
    NORMAL=normalize(NORMAL+.84*aa*slant*(mat3(VIEW_MATRIX)*axis));
}
