shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
// Materials are projected in metres in world space. On the crane the coating
// is registered in the steelwork's local co-ordinates to travel with its jib.
uniform sampler2D flecks:source_color,repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D corrosion:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D speckle:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D water:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform int item=0;
uniform float worn=.72;
uniform float scale=1.;
uniform bool on_arm=false;
varying vec3 world;
varying vec3 direction;
varying float up;
vec3 patina(vec2 p,int code){
    vec2 location=vec2(code%2,code/2)*.5;
    vec2 mirrored=abs(fract(p*.5-.25)*2.-1.);
    float lod=clamp(log2(max(.3,610.*length(fwidth(p)))),0.,7.);
    float gutter=.005+.017*smoothstep(3.,7.,lod);
    return textureLod(flecks,location+.5*mix(vec2(gutter),vec2(1.-gutter),mirrored),lod).rgb;
}
void vertex(){
    vec3 n=MODEL_NORMAL_MATRIX*NORMAL;
    up=n.y;
    direction=on_arm?NORMAL:n;
    world=on_arm?VERTEX:(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 n=abs(direction);
    vec2 p=n.y>.66?world.xz:(n.x>n.z?vec2(world.z,-world.y):vec2(world.x,-world.y));
    vec3 noise=texture(noise_tex,p*vec2(.884,.262)).rgb;
    vec3 rust=texture(corrosion,p*1.72).rgb;
    vec3 scar=texture(speckle,p*1.4).rgb;
    vec3 rain=texture(water,p*1.879).rgb;
    vec3 temper=texture(noise_tex,p*.148).rgb;
    vec2 st=p*scale+.039*(noise.rg-.5)+.353*(temper.rg-.5);
    float warp=sin(.341*p.x+.244*p.y);
    st.y+=.21*warp;
    vec3 enamel=patina(st,item%4);
    vec3 vertex=pow(COLOR.rgb,vec3(2.2));
    vec3 clean=vertex*(.61+.62*noise.g+.092*scar.r);
    float grain=dot(enamel,vec3(.29,.64,.07));
    float exposure=.78+.421*scar.g+.26*(noise.b-.52);
    float scuff=smoothstep(.633,.829,noise.r*.901+.149*noise.g+.317*(scar.g-.5));
    float chip=item==0?smoothstep(-.012,.052,enamel.r-enamel.b):item==1?1.-smoothstep(.068,.421,grain):
               item==2?smoothstep(.049,.31,enamel.r*1.56-enamel.g):smoothstep(.0,.062,enamel.r-enamel.b);
    float grade=clamp(worn*(.56+.581*noise.r)+scuff*.14,.06,1.);
    vec3 surface=enamel*vec3(.897,.909,.934);
    if(item==1) surface*=clamp(vertex*1.13+.278,.436,1.31);
    if(item==0) surface=mix(clamp(grain*10.8,.24,1.68)*vertex,enamel,clamp(.24+.78*chip,.029,1.));
    if(item==4 || item==5){
        chip=1.-smoothstep(.064,.622,enamel.r);
        surface*=clamp(.171+1.23*vertex.r,.43,1.081);
        surface=mix(surface,vertex*.51+surface*.324,smoothstep(.341,.693,temper.b)*.72);
    }
    if(item==6){
        chip=smoothstep(.048,.179,enamel.r-enamel.b);
        surface*=clamp(.32+vertex*1.83,.337,1.77);
    }
    if(item==7){
        chip=1.-smoothstep(.046,.203,enamel.g);
        surface*=clamp(.31+vertex*1.28,.473,1.51);
    }
    float dense=clamp(grade*(.914+.33*chip),0.,1.);
    float bead=rain.b*km_weather.w;
    float wet=km_weather.x;
    float age=.74+.291*noise.b+.078*scar.r;
    float ferric=(item==3 || item==7)?.0:scuff*(.47+.241*chip);
    vec3 c=mix(clean,surface,dense)*exposure;
    vec3 hue=mix(c,rust*vec3(.68,.419,.253),ferric)*age;
    float snow=km_weather.y*smoothstep(.31,.75,up+.243*(noise.g-.54));
    ALBEDO=mix(hue*(1.-.197*wet),vec3(.571,.602,.672),snow);
    float metal=(item==3 || item==7)?.056:item==6?.719:item==2?.39:.51;
    METALLIC=metal*(1.-.78*chip)*(1.-snow);
    SPECULAR=.43+.075*wet;
    ROUGHNESS=clamp(.471+.115*noise.r+.162*chip-.11*wet-.184*bead+.161*snow+((item==3||item==7)?.188:.0),.14,.91);
    vec2 grit=(scar.rg-.5)*.117+(enamel.rg-grain)*.166+.318*bead*(rain.rg-.5);
    NORMAL=normalize(NORMAL+vec3(grit,.0));
    AO=.941-.158*chip;
}
