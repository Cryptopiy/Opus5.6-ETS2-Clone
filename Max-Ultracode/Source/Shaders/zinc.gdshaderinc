uniform sampler2D zinc_map : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D water : filter_linear_mipmap,repeat_enable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D tarnish : source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D specks : filter_linear_mipmap_anisotropic,repeat_enable;
global uniform vec4 km_weather;
varying float up;
#ifdef WRECK
#include "res://Shaders/railbend.gdshaderinc"
#endif
void vertex(){
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
#ifdef WRECK
    // UV2 of a post holds how high above its foot the vertex is, the beam goes as a whole.
    if(bend_lane.w>.5)VERTEX=(inverse(MODEL_MATRIX)*vec4(bent((MODEL_MATRIX*vec4(VERTEX,1.)).xyz,UV2.x<.5?1.:UV2.x-1.),1.)).xyz;
#endif
}
void fragment(){
    vec2 p=UV;
    vec3 n=texture(noise_tex,p*vec2(.59,1.34)).rgb;
    vec3 hot=texture(specks,p*vec2(1.63,.93)).rgb;
    vec3 dust=texture(noise_tex,p*vec2(.172,4.91)).rgb;
    vec3 rusty=texture(tarnish,p*vec2(1.6,2.1)).rgb;
    vec3 x=pow(COLOR.rgb,vec3(2.2));
    float vx=clamp(fwidth(p.x),.001,.255);
    float vy=clamp(fwidth(p.y),.0002,.095);
    float fastener=mod(p.x+2.,4.)-2.;
    float edge=fastener-.132;
    float overlap=1.-smoothstep(.004,.009+vx,abs(edge));
    float shoulder=smoothstep(.02,.07,p.y)*(1.-smoothstep(.23,.306,p.y));
    float seam=1.-smoothstep(.004,.026,abs(edge)+.011*(n.r-.51));
    float outer=1.-smoothstep(.008,.045,min(p.y,.332-p.y)+.015*(hot.r-.5));
    float hole=length(vec2(abs(fastener)-.092,abs(p.y-.166)-.05));
    float nut=1.-smoothstep(.018,.034+vy,hole);
    float line=smoothstep(.67,.88,n.r+.18*hot.g+.11*dust.b);
    float rust=clamp(.31*seam+.2*outer*line+.7*nut+.079*(1.-shoulder)+
                .84*line*(1.-smoothstep(.006,.21,abs(edge)))+.56*line*(1.-smoothstep(.014,.102,hole)),0.,1.);
    float age=.735+.36*n.r+.25*(n.g-.51)+.25*(hot.b-.55);
    float polish=smoothstep(.69,.85,.733*dust.r+.29*n.r+.136*hot.g);
    float groove=1.-smoothstep(.0008,.0027+vy,abs(p.y-.078+.0021*n.r+.006*sin(6.88*p.x)));
    polish+=groove*(1.-smoothstep(.002,.006,vy))*.81*smoothstep(.14,.83,n.g);
    float wet=km_weather.x;
    float cold=km_weather.y*smoothstep(.22,.74,up-.14*n.g);
    vec2 sample_st=p*vec2(.633,.95)+vec2(.28,.29);
    vec3 grain=texture(zinc_map,sample_st).rgb;
    vec3 flakes=clamp(grain*3.06,vec3(.41),vec3(1.374));
    vec3 drops=texture(water,p*1.52).rgb;
    float film=km_weather.w*(.341+.837*max(.0,up));
    float wet_beads=film*drops.b;
    vec3 pearl=texture(water,p*.592+.34).rgb;
    float bead=film*pearl.b;
    vec3 body=mix(x*age*(.331+.625*flakes),vec3(.396,.409,.415),.311*polish);
    float shadow=1.-smoothstep(.005,.084,abs(p.y-.163));
    body*=.977-.218*shadow+.034*n.r;
    float pit=smoothstep(.15,.193,.227-grain.r);
    rust+=.286*pit*(1.-rust);
    body=mix(body,rusty*vec3(1.16,.83,.62),rust)*(1.-.56*overlap-.41*nut);
    ALBEDO=mix(body,vec3(.57,.646,.69),cold);
    METALLIC=.53*(1.-.87*rust)*(1.-cold);
    ROUGHNESS=clamp(.421+.136*(n.b-.49)-.069*polish+.327*rust-.143*wet-.14*wet_beads-.27*bead-.117*(grain.g-.292),.106,.93);
    SPECULAR=.48;
    CLEARCOAT=.051+wet*.41+wet_beads*.29+bead*.39;
    CLEARCOAT_ROUGHNESS=.126;
    vec2 tex=.104*(grain.rg-.32)+.552*film*(drops.rg-.5)+.976*film*(pearl.rg-.5);
    NORMAL_MAP=vec3(.5+.037*(hot.r-.5)+tex.x,.5+.061*(hot.b-.5)+tex.y,1.);
    ALBEDO*=1.+wet*.141+wet_beads*.235;
    EMISSION=(1.-km_weather.z)*(ALBEDO*(.086+.172*wet)+.109*bead+.038*wet_beads);
    AO=1.-.44*nut-.46*seam;
}
