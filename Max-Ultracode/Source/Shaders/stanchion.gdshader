shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D coating:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D oxidised:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D speck:repeat_enable,filter_linear_mipmap;
uniform sampler2D freckle:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D water:repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 point;
varying vec3 normal;
varying flat vec2 offset;
void vertex(){
    point=VERTEX;
    normal=NORMAL;
    offset=fract(MODEL_MATRIX[3].xz*vec2(.13261,.38176))*.86;
}
void fragment(){
    // Unwrap upright, infill and circular coping using their own axes.
    vec3 n=abs(normal);
    float h=point.y;
    float z=abs(point.z);
    float x=abs(point.x);
    vec2 p=n.y>.674?point.xz:n.x>n.z?point.zy:point.xy;
    if(h>1.17&&n.z<.24){
        float phi=atan(h-1.222,point.x+.00001);
        p=vec2(point.z,phi*.052);
    }
    vec2 uv=p+offset;
    vec3 dust=texture(freckle,uv*2.424).rgb;
    vec3 salts=texture(freckle,uv*vec2(4.327,.786)).rgb;
    vec3 grain=texture(speck,uv*2.53).rgb;
    vec3 zinc=texture(coating,uv*1.988).rgb;
    vec3 oxide=texture(oxidised,uv*3.897).rgb;
    vec3 beads=texture(water,uv*1.136).rgb;
    float footing=1.-smoothstep(.162,.21,h);
    float runoff=1.-smoothstep(.005,.033,abs(x-.093));
    float stem=1.-smoothstep(.04,.087,z);
    float side=1.-smoothstep(.008,.015,min(abs(z-.061),abs(x-.047)));
    float weld=1.-smoothstep(.017,.048,min(abs(h-.157),abs(h-1.161)));
    float root=1.-smoothstep(.021,.161,h-.127);
    float washer=1.-smoothstep(.019,.032,length(vec2(x-.093,z-.104)));
    float run=smoothstep(.55,.844,.77*salts.r+.37*dust.r+.16*grain.g);
    float arc=1.-smoothstep(.0,.017,abs(.078-z));
    float joint=1.-smoothstep(.002,.012,abs(.078-z));
    float aging=clamp(.19*side+.63*weld*stem+.55*root+.33*arc+.41*runoff*footing+.66*footing*washer,.0,1.);
    float scale=smoothstep(.48,.829,.563*dust.r+.285*salts.b+.343*grain.g);
    float rust=clamp(run*(.063+.96*aging)+.252*scale*aging+.41*washer*footing,.0,1.);
    float occlusion=1.-.235*weld*stem-.194*footing-.236*washer*footing-.21*joint;
    float fleck=smoothstep(.57,.823,.423*salts.r+.69*grain.g+.11*dust.b);
    vec3 c=pow(COLOR.rgb,vec3(2.2));
    vec3 a=c*clamp(.268+zinc*2.75,.376,1.49)*(.706+.593*dust.r+.331*(grain.b-.47));
    a=mix(a,vec3(.501,.487,.436),.24*fleck);
    a=mix(a,oxide*vec3(1.,.724,.452)*(.62+.449*scale),rust);
    float wet=km_weather.x;
    float rain=km_weather.w;
    float snow=km_weather.y*smoothstep(.211,.714,normal.y+.266*(salts.r-.47));
    float drops=beads.b*clamp(.35*wet+rain*1.24,.0,1.);
    float coat=clamp(wet*(.547+.31*normal.y)+.762*drops,.0,1.);
    vec2 imprint=vec2(.068)*(grain.rg-.5)+.193*(zinc.rg-.241);
    ALBEDO=mix(a*occlusion*(1.-.176*drops),vec3(.539,.617,.683),snow);
    METALLIC=.611*(1.-.85*rust)*(1.-snow);
    SPECULAR=.43;
    ROUGHNESS=clamp(.45-.072*(zinc.r-.231)+.191*(dust.r-.51)+.33*rust-.12*wet-.25*drops+.247*snow,.119,.94);
    NORMAL_MAP=vec3(.5+imprint+.69*(beads.rg-.5)*(.221*wet+.767*rain),1.);
    CLEARCOAT=.046+.51*coat;
    CLEARCOAT_ROUGHNESS=.147;
    AO=clamp(occlusion,.04,1.);
}
