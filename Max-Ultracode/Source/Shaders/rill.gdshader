shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D reflected:repeat_disable,filter_linear;
uniform sampler2D wave_tex:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D rapid_tex : repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bed_tex : source_color,repeat_enable,filter_linear_mipmap;
uniform mat3 mirror;
uniform vec3 eye;
uniform vec3 pupil; // the mirrored eye of this frame, eye belongs to the picture
uniform vec2 extent;
uniform vec4 window=vec4(0.,0.,1.,1.); // rendered part of the mirrored picture
uniform vec3 haze:source_color;
uniform float height=26.;
uniform float capture=0.;
global uniform vec4 km_motion;
global uniform vec4 km_sun;
global uniform vec4 km_weather;
varying vec3 world;
varying vec3 across;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    across=vec3(UV2.x,0.,UV2.y);
    float t=km_motion.x;
    float stir=(.011+.023*COLOR.r+.011*COLOR.b);
    float rise=sin(5.1*UV.y-3.68*t+UV.x*.413+COLOR.g*4.)+.58*sin(9.43*UV.y-4.1*t-3.81*UV.x+.416);
    VERTEX.y+=stir*rise;
}
void fragment(){
    vec3 n=normalize(NORMAL);
    vec3 u=normalize(mat3(VIEW_MATRIX)*across);
    vec3 v=cross(u,n);
    float t=km_motion.x;
    float grade=COLOR.r;
    float edge=COLOR.b;
    vec2 p=UV;
    vec2 flow=vec2(-.017,1.135);
    vec3 bend=texture(noise_tex,world.xz*.475+vec2(.02,-.067)*t).rgb;
    vec2 eddy=(bend.rg-.5)*.331+vec2(.177*COLOR.g,.217*COLOR.a);
    vec3 coarse=texture(wave_tex,(p-flow*t*.82+eddy)*.251).rgb;
    vec3 fine=texture(wave_tex,(p-flow*t*.63-eddy*.51)*.757).rgb;
    vec4 ripple=texture(rapid_tex,(p-flow*t*.75-eddy*.31)*.126).rgba;
    vec4 streak=texture(rapid_tex,(p-flow*t+eddy*.41)*.221).rgba;
    vec2 slopes=(coarse.rg-.5)*.194+(fine.rg-.5)*.157+(ripple.rg-.5)*.12+(bend.gb-.5)*.074;
    float broken=.52+.67*grade+.31*edge+.41*COLOR.a+.61*km_weather.w;
    slopes*=broken;
    n=normalize(n+u*slopes.x+v*slopes.y);
    float d=distance(world, CAMERA_POSITION_WORLD);
    vec3 wn=normalize(mat3(INV_VIEW_MATRIX)*n);
    vec3 ray=normalize(CAMERA_POSITION_WORLD-world);
    float grazing=pow(1.-clamp(abs(dot(wn,ray)),0.,1.),4.19);
    vec3 viewR=reflect(-ray,wn);
    float day=(1.-.94*km_weather.z)*(1.-.36*km_weather.w);
    vec3 sky=haze*day*(.151+.48*smoothstep(-.02,.531,viewR.y));
    // The rebased capture represents the nearest reach of the stream. Blend to
    // the local light probe past a bend or a slope break.
    vec3 match=world-vec3(0.,2.*(world.y-height),0.);
    vec3 sight=match-pupil;
    vec3 delta=transpose(mirror)*(sight*max(1.,36./length(sight))+pupil-eye);
    vec2 uv=vec2(.5)+extent*delta.xy/max(.01,-delta.z);
    vec2 near_edge=smoothstep(vec2(.0),vec2(.12),.5-abs(uv-.5));
    float valid=near_edge.x*near_edge.y*capture*step(.01,-delta.z);
    valid*=1.-smoothstep(.634,1.98,abs(world.y-height));
    valid*=1.-smoothstep(80.,214.,d);
    vec2 distort=vec2(dot(mirror[0].xz,wn.xz),dot(mirror[2].xz,wn.xz));
    vec3 reflection=texture(reflected,clamp((uv+distort*vec2(.214,.741)-window.xy)*window.zw,vec2(.002),vec2(.998))).rgb;
    vec3 bed=texture(bed_tex,(world.xz+.374*wn.xz)*.873).rgb;
    vec3 shallow=vec3(.11,.082,.041)*(.71+.84*COLOR.g)+bed*vec3(.713,.616,.492);
    vec3 deep=vec3(.021,.038,.033)*(.53+.81*bend.r);
    vec3 floor=mix(deep,shallow,smoothstep(.32,.96,edge+.39*(COLOR.g-.43)));
    float white=smoothstep(.88,1.38,.58*ripple.a+.58*streak.a+.52*ripple.b+.26*coarse.b+.41*grade+.26*edge);
    float reflectance=.068+.666*grazing;
    vec3 light=mix(sky,reflection,valid);
    vec3 foam=vec3(.42,.476,.451)*(.59+.61*bend.b);
    ALBEDO=mix(floor*(1.-reflectance),foam,white);
    EMISSION=light*reflectance*(1.-white);
    SPECULAR=.128+.19*(1.-valid);
    ROUGHNESS=mix(.119,.578,white+.076*grade+.074*edge);
    NORMAL=n;
}
