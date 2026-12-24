shader_type spatial;
render_mode unshaded, fog_disabled;
uniform sampler2D image:repeat_disable,filter_linear;
uniform sampler2D dust:repeat_enable,filter_linear_mipmap;
uniform sampler2D beads:repeat_enable,filter_linear_mipmap_anisotropic;
uniform vec4 unit;
uniform vec4 window=vec4(0.,0.,1.,1.); // corner and inverse size of the rendered part of the view
global uniform vec4 km_weather;
global uniform vec4 km_motion;
void fragment(){
    bool wide=UV2.x>.5;
    float side=UV2.y;
    vec2 centered=UV-.5;
    vec2 cloth=vec2(.238,wide?.178:.413);
    vec2 p=UV*cloth;
    // The lower section has a significantly shorter radius. It sees the
    // side underrun protection, wheels and the ground nearer to the cab.
    float k=dot(centered,centered);
    vec2 aperture=wide?vec2(.777,.493):vec2(.281,.409);
    vec2 origin=wide?vec2(side*.067,.117):vec2(side*-.055,-.074);
    vec2 coord=.5+origin+centered*aperture*(1.+(wide?.199:.084)*k);
    coord.y+=unit.z*.146;
    vec3 n=texture(dust,p*3.47+vec2(side*.213,0.)).rgb;
    vec3 film=texture(beads,p*1.14+vec2(.26*side,wide?.71:.0)).rgb;
    float rain=unit.y;
    float water=rain*smoothstep(.172,.565,film.b)*(.138+.489*n.x);
    vec2 flow=(film.rg-.5)*water;
    vec2 fetch=clamp((vec2(1.-coord.x,coord.y)+flow*.033-window.xy)*window.zw,.002,.998);
    vec3 feed=min(texture(image,fetch).rgb,vec3(7.));
    float knee=unit.w;
    vec3 reflected=feed*vec3(.923,.966,.985)*(1.04+.76*knee);
    float brightness=dot(reflected,vec3(.2126,.7152,.0722));
    float low_sun=1.-smoothstep(.15,.295,abs(knee-.69));
    float tint=1.-(.37*low_sun+.097*knee)*smoothstep(.022,.201,brightness);
    float suppress=1.-(.34*knee+.134*rain)*smoothstep(.13,1.73,brightness);
    reflected*=suppress*tint;
    reflected+=vec3(.036,.054,.072)*knee*sqrt(max(.001,brightness))*(1.-smoothstep(.064,.392,brightness));
    float scattering=1.-.651*knee;
    float speck=smoothstep(.785,.876,n.r+.064*n.b);
    reflected+=vec3(.71,.81,1.)*scattering*(.002+.056*speck+.004*knee);
    reflected*=1.-.16*water;
    reflected+=vec3(.68,.748,.841)*max(.0,-flow.y)*scattering*.427;
    // Dark silver return at the perimeter and a fine cold glint.
    vec2 edge=cloth*(.5-abs(centered));
    float bevel=min(edge.x,edge.y);
    reflected*=.69+.31*smoothstep(.0007,.003,bevel);
    reflected+=vec3(.091)*scattering*(1.-smoothstep(.0006,.002,bevel));
    if(!wide){
        vec2 v=(UV-vec2(.5-.376*side,.924))*vec2(1.,1.736);
        float inside=max(abs(v.x)*.866-v.y*.5,v.y)-.018;
        float glyph=(1.-smoothstep(.002,.007,abs(inside)));
        glyph=max(glyph,(1.-smoothstep(.002,.006,abs(v.x)))*(1.-smoothstep(.005,.009,abs(v.y+.007))));
        glyph=max(glyph,1.-smoothstep(.003,.005,length(v-vec2(0.,.008))));
        reflected=mix(reflected,vec3(1.,.317,.026)*unit.x*(1.71+1.25*knee)+vec3(.026),glyph*(.33+.67*unit.x));
    }
    ALBEDO=max(reflected,vec3(0.));
}
