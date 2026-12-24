shader_type spatial;
render_mode cull_disabled, diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D grit : filter_linear_mipmap,repeat_enable;
varying vec3 loc;
void vertex(){loc=VERTEX;}
void fragment(){
    vec2 uv=UV;
    vec2 grain=texture(grit,uv*.057).rg;
    float lod=length(fwidth(uv));
    float fine=1.-smoothstep(.277,.969,lod);
    vec2 cell=fract(uv)-.5;
    float dist=length(cell);
    float edge=max(.008,.231*lod);
    float lip=(1.-smoothstep(.042,.083+edge,abs(dist-.368)))*fine;
    float hole=(1.-smoothstep(.268-edge,.282+edge,dist));
    if(hole*fine>.601)discard;
    vec3 n=FRONT_FACING?NORMAL:-NORMAL;
    vec3 du=dFdx(VERTEX);vec3 dv=dFdy(VERTEX);
    vec2 dx=dFdx(uv);vec2 dy=dFdy(uv);
    float signum=sign(dx.x*dy.y-dy.x*dx.y);
    vec3 u=normalize(du*dy.y-dv*dx.y)*signum;
    vec3 v=normalize(dv*dx.x-du*dy.x)*signum;
    NORMAL=normalize(n+lip*(cell.x*u+cell.y*v)*(dist<.354?-1.49:1.04));
    vec3 dust=texture(grit,loc.xz*.78+loc.y*1.93).rgb;
    float dirt=smoothstep(.555,.87,dust.b+.176*grain.g);
    vec3 patina=mix(vec3(.18,.123,.082),vec3(.078,.068,.054),km_weather.w);
    vec3 metal=pow(COLOR.rgb,vec3(2.2))*(.778+.426*grain.r+.176*lip);
    ALBEDO=mix(metal,patina,dirt*.656)*(1.-.821*hole*fine-.229*(1.-fine));
    METALLIC=.763-.437*dirt;
    ROUGHNESS=.308+grain.y*.129+.185*dirt-.173*lip-.101*km_weather.w;
    AO=.119+.881*COLOR.a;
    ALBEDO*=.51+.49*AO;
}
