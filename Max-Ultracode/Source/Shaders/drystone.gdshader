shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D face_tex : source_color, repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D grain_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D pitted : repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex : repeat_enable,filter_linear_mipmap;
uniform sampler2D moss_tex : source_color,repeat_enable,filter_linear_mipmap_anisotropic;
global uniform vec4 km_weather;
varying vec3 world_p;
varying vec3 world_n;
void vertex(){
    world_p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    world_n=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec3 n=normalize(world_n);
    vec3 p=world_p;
    vec2 st=(p.xz+vec2(.73,.59)*p.y)*.971;
    vec3 irregular=texture(noise_tex,st*.329).rgb;
    vec3 seed=texture(noise_tex,st*3.71).rgb;
    vec3 stone=texture(face_tex,UV).rgb;
    vec3 face=texture(grain_tex,st).rgb;
    vec3 nv=texture(pitted,st).rgb;
    float v=dot(stone,vec3(.236,.686,.078));
    vec3 tint=pow(max(vec3(.006),COLOR.rgb),vec3(2.2));
    float high=smoothstep(.27,.97,n.y);
    float dust=seed.r*.39+irregular.g*.68;
    float lichen=smoothstep(.581,.772,dust+.181*high+.134*irregular.b-.268*v);
    float wet=km_weather.x*(.47+.48*high);
    float ice=km_weather.y*smoothstep(.34,.95,n.y);
    vec3 moss=texture(moss_tex,st*.724).rgb*vec3(.477,.574,.286);
    vec3 col=stone*(.392+1.052*face+.36*seed.r+.29*irregular.b)*(.64+.55*irregular.r)*tint;
    col=mix(col,moss*vec3(1.,.92,.81)*(.54+.84*irregular.r),.747*lichen);
    col=mix(col*(1.-.33*wet),vec3(.62,.67,.67)*(.53+.74*seed.b),ice);
    ALBEDO=col;
    ROUGHNESS=.854-.4*wet;
    SPECULAR=.242+.069*wet;
    AO=.39+.61*smoothstep(.014,.196,v);
    // Reconstruct relief in the tile frame and fine grain in world coordinates.
    vec3 dp1=dFdx(VERTEX);
    vec3 dp2=dFdy(VERTEX);
    vec3 v1=cross(dp2,NORMAL);
    vec3 v2=cross(NORMAL,dp1);
    float det=dot(dp1,v1);
    vec3 bump=(v1*dFdx(v)+v2*dFdy(v))*sign(det)/max(1e-7,abs(det));
    vec3 grit=mat3(VIEW_MATRIX)*vec3(nv.x-.5,0.,nv.y-.5);
    float fade=1.-smoothstep(11.,61.,length(VERTEX));
    NORMAL=normalize(NORMAL+.341*grit-.284*fade*clamp(.092*bump,vec3(-1.),vec3(1.)));
}
