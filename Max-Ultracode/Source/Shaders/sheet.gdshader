shader_type spatial;
render_mode diffuse_burley,cull_disabled;
global uniform vec4 km_weather;
uniform sampler2D steel:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D grain:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D flecks:repeat_enable,filter_linear_mipmap;
uniform bool plated=false;
uniform bool red=false;
varying vec3 pos;
varying vec3 n;
void vertex(){
    pos=VERTEX;
    n=MODEL_NORMAL_MATRIX*NORMAL;
}
// The shallow corrugations would turn into a comb of bright pixels at
// motorway speed. Integrate their profile across the pixel footprint.
void fragment(){
    vec2 p=plated?UV:UV.yx;
    float pitch=plated?8.21:9.19;
    float rib=p.x*pitch;
    float wave=sin(6.283185*fract(rib));
    float tooth=1.-smoothstep(.119,.748,fwidth(rib));
    float stitched=(1.-smoothstep(.005,.021,abs(fract(p.x*.941)-.5)))*(1.-smoothstep(.031,.16,fwidth(p.x)));
    vec3 galv=texture(steel,p*.337).rgb;
    vec3 worn=texture(grain,p*.337).rgb;
    vec3 fine=texture(flecks,p*vec2(1.11,.304)).rgb;
    vec3 dull=texture(flecks,p*vec2(.397,.228)).rgb;
    float brushed=texture(flecks,p*vec2(1.86,.073)).r;
    float water=km_weather.x;
    vec3 al=pow(COLOR.rgb,vec3(2.2));
    float luma=dot(galv,vec3(.23,.59,.18));
    float stain=.676+.13*dull.r+.18*fine.g+.25*brushed;
    float crown=plated?1.:1.-smoothstep(0.,2.8,abs(pos.y-4.34));
    float aging=red?.103:plated?.036:-.048;
    float fleck=smoothstep(.609,.814,.503*dull.g+.333*brushed+.164*fine.b+aging+.053*crown);
    vec3 base=al*mix(.394,.991,smoothstep(.028,.39,luma))*stain;
    float corrosion=texture(flecks,(MODEL_MATRIX[3].xz+pos.xz*.137+vec2(pos.y*.091,.0))).r;
    float oxide=smoothstep(.31,.706,corrosion+dull.g*.36+fine.r*.113);
    fleck*=red?oxide+.19:oxide;
    if(red)base=mix(base,vec3(.238,.229,.226)*(.72+.49*fine.r),.66-.52*oxide);
    base*=.721+.226*oxide+.136*fine.g;
    vec3 rust=vec3(.232,.064,.023)*(.52+.681*dull.b+.423*fine.g);
    vec3 metal=mix(base,rust,fleck*.914);
    metal*=.94-.062*wave*tooth-.24*stitched;
    metal*=smoothstep(-2.,1.24,pos.y)*.57+.43;
    vec2 direction=plated?vec2(1.,0.):vec2(0.,1.);
    vec2 grad=(worn.rg-.5)*.49+direction*(wave*.217*tooth);
    NORMAL_MAP=vec3(.5+clamp(grad,vec2(-.493),vec2(.493)),1.);
    NORMAL_MAP_DEPTH=1.;
    float snow=km_weather.y*smoothstep(.29,.83,n.y);
    ALBEDO=mix(metal*(1.-.19*water),vec3(.62,.67,.76)*(.77+dull.b*.32),snow);
    METALLIC=(plated?.34:.653)*(1.-.88*fleck)*(1.-snow);
    ROUGHNESS=clamp(.377+.151*worn.b+.259*fleck+.109*(1.-tooth)-.14*water+.323*snow,.23,.96);
    SPECULAR=.42;
}
