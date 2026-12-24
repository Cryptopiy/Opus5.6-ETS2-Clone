shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,cull_disabled;
uniform sampler2D dirt:filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D film:filter_linear_mipmap_anisotropic, repeat_enable;
global uniform vec4 km_weather;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
    vec2 h=vec2(p.x+p.z*1.713,p.y+p.z*.151);
    vec3 drop=texture(film,h*1.413).rgb;
    vec3 grain=texture(dirt,vec2(UV.x*1.62,UV.y)*8.547).rgb;
    vec3 fade=texture(dirt,vec2(UV.x,UV.y)*vec2(.416,2.52)).rgb;
    float abrasion=smoothstep(.641,.889,.73*grain.r+.374*fade.g);
    float product=UV.y*1657.;
    float apparent=1.-smoothstep(.72,4.7,fwidth(product));
    float tooth=sin(product)*apparent;
    float lane=abs(UV.x-.5);
    float stitching=(1.-smoothstep(.011,.026,abs(lane-.406)))*step(.071,sin(UV.y*834.6));
    float border=smoothstep(.443,.493,lane);
    float twist=sin(UV.x*254.)*(1.-smoothstep(.85,3.8,fwidth(UV.x)*254.));
    float weave=.716+.294*grain.g+.143*tooth+.131*twist+.098*fade.b;
    vec3 colour=pow(COLOR.rgb,vec3(2.2))*weave;
    colour=mix(colour,vec3(.497,.301,.104),stitching*.61+border*.33);
    colour=mix(colour,vec3(.066,.042,.026),abrasion*.871);
    float rain=km_weather.w;
    ALBEDO=colour*(.603+.397*COLOR.a)*(1.-.278*km_weather.x);
    AO=COLOR.a; AO_LIGHT_AFFECT=.181;
    ROUGHNESS=clamp(.65+.094*grain.r-.211*rain-.251*drop.b*rain,.158,.857);
    SPECULAR=.352+.101*rain;
    METALLIC=.052;
    NORMAL=normalize(NORMAL+TANGENT*(.121*twist+.838*rain*(drop.r-.5))+BINORMAL*(.14*tooth+.838*rain*(drop.g-.5)));
}
