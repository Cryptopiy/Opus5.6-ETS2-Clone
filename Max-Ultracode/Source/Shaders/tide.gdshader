shader_type spatial;
render_mode cull_disabled,unshaded,fog_disabled;
uniform sampler2D reflected:repeat_disable,filter_linear;
uniform sampler2D wave_tex:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform mat3 mirror;
uniform vec3 eye;   // below the water when the picture was taken
uniform vec3 pupil; // and now
uniform vec2 extent;
uniform vec4 window=vec4(0.,0.,1.,1.); // rendered part of the mirrored picture
uniform vec3 haze:source_color;
uniform vec3 sunlight:source_color;
uniform float density;
uniform float capture=0.;
global uniform vec4 km_motion;
global uniform vec4 km_sun;
global uniform vec4 km_weather;
varying vec3 world;
varying float chop;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec2 p=world.xz;
    float t=km_motion.x;
    float wind=km_motion.y;
    float broad=textureLod(wave_tex,p/236.+vec2(.007,-.002)*t,1.).b;
    float chop_t=textureLod(wave_tex,p/48.+vec2(-.016,.005)*t,1.).b;
    float height=(broad-.5)*.51+(chop_t-.5)*.265;
    chop=(.55+.58*wind)*height*mix(1.,.28,step(5.,world.y));
    VERTEX.y+=chop;
}
void fragment(){
    vec2 p=world.xz;
    vec3 dir=normalize(CAMERA_POSITION_WORLD-world);
    float dst=distance(world,CAMERA_POSITION_WORLD);
    float t=km_motion.x;
    float wind=km_motion.y;
    float night=km_weather.z;
    vec2 w0=p/236.+vec2(.007,-.002)*t;
    vec2 w1=p/48.+vec2(-.016,.005)*t;
    vec2 w2=vec2(p.y*.82+p.x*.52,p.x*.82-p.y*.52)/11.+vec2(.002,-.033)*t;
    vec2 w3=p/3.2+vec2(-.025,.043)*t;
    vec2 wind_shape=texture(noise_tex,p/321.+t*.0011).gb;
    float windPatch=.48+.68*smoothstep(.15,.83,wind_shape.g);
    vec3 swell=texture(wave_tex,w0).rgb-.5;
    vec3 ripples=texture(wave_tex,w1).rgb-.5;
    vec3 small=texture(wave_tex,w2).rgb-.5;
    vec3 tiny=texture(wave_tex,w3).rgb-.5;
    vec2 slopes=(.109*swell.rg+.157*ripples.rg+.141*small.gr+.12*tiny.rg)*windPatch*(.78+.48*wind);
    float lake=step(5.,world.y);
    slopes*=mix(1.,.62,lake);
    vec3 normal=normalize(vec3(slopes.x,1.,slopes.y));
    vec3 viewR=reflect(-dir,normal);
    // The mean over all slopes of a wind sea: at a flat angle ripples turn half of the surface away,
    // so the water stays darker than the sky above it.
    float ruffle=(.082+.075*wind)*mix(1.,.6,lake);
    float fresnel=.02+.98*pow(1.-clamp(dot(dir,normal),0.,1.),5.*exp(-2.69*ruffle))/(1.+22.7*pow(ruffle,1.5));
    float glint=max(0.,dot(viewR,km_sun.xyz));
    float glow=pow(glint,2750.)*4.3+pow(glint,348.)*.45+pow(glint,23.)*.023;
    // The full scene above the waterline is rendered at the mirrored position.
    // The picture is a few frames old. What it shows stands far behind the water surface, so the
    // point to look up lies along the ray, not on the wave. Otherwise the hills slide and jump back.
    vec3 ray=world-pupil;
    vec3 to_view=transpose(mirror)*(ray*max(1.,280./length(ray))+pupil-eye);
    vec2 uv=vec2(.5)+extent*to_view.xy/max(.01,-to_view.z);
    vec2 error=smoothstep(vec2(.0),vec2(.076),.5-abs(uv-.5));
    float valid=error.x*error.y*capture*step(.01,-to_view.z);
    valid*=1.-smoothstep(8.,29.,length(CAMERA_POSITION_WORLD-eye*vec3(1.,-1.,1.)-vec3(0.,2.*world.y,0.)));
    float farWater=smoothstep(140.,1390.,dst);
    // Project the wind slopes into the reflection basis. At grazing angles even a
    // slight ripple sees the sky, while cross-screen displacement stays small.
    vec2 capillary=vec2(dot(mirror[0].xz,ripples.rg),dot(mirror[2].xz,small.gr));
    vec2 distort=vec2(dot(mirror[0].xz,slopes),dot(mirror[2].xz,slopes));
    distort.y+=.072*windPatch*capillary.x;
    distort.y+=(.02+.061*farWater)*sin(dot((world-eye).xz,mirror[2].xz)*2.1+t*1.63+capillary.y*5.)*capillary.y;
    distort.x*=mix(.48,.16,farWater);
    vec3 reflection=min(texture(reflected,clamp((uv+distort*vec2(.086,.68)-window.xy)*window.zw,vec2(.002),vec2(.998))).rgb,vec3(4.));
    float day=(1.-night*.957)*(1.-.49*km_weather.w);
    vec3 sky=haze*day*(.71+.86*smoothstep(-.1,.4,viewR.y));
    vec3 reflected_tint=mix(sky,reflection,valid);
    float shimmer=clamp(abs(distort.y)*(.74+farWater*1.26),.0,.22);
    reflected_tint=mix(reflected_tint,sky,shimmer);
    vec3 depth=mix(vec3(.018,.042,.044),vec3(.041,.087,.082),wind_shape.r);
    depth=mix(depth,vec3(.031,.133,.122)*(.8+.36*wind_shape.r),lake);
    depth*=day*(.396+.48*windPatch+.13*km_sun.w);
    // Gusts write long dark and light streaks on the far water.
    float gust=texture(noise_tex,vec2(dot(p,vec2(.86,.51))*.0011,dot(p,vec2(-.51,.86))*.0074)+t*vec2(.0009,.0004)).r;
    fresnel*=1.+(gust-.5)*(.55+.35*wind)*smoothstep(60.,420.,dst);
    vec3 color=mix(depth,reflected_tint*vec3(.87,.916,.931),.045+.93*fresnel+.11*lake);
    color+=sunlight*glow*km_sun.w*(.115+fresnel*.63);
    color+=smoothstep(.41,.69,chop+small.z*.51+ripples.g)*wind*.042*day;
    color+=km_motion.w*vec3(.075,.104,.15);
    float fog=1.-exp(-density*dst);
    ALBEDO=mix(color,haze*day*.76,fog*.73);
}
