global uniform vec4 km_lamps;
global uniform vec4 km_front;
global uniform vec4 km_tractor;
global uniform vec4 km_semi;
global uniform vec4 km_axle;
vec2 axle_space(vec2 p,vec4 axis){
    vec2 d=p-axis.xy;
    return vec2(abs(dot(d,vec2(axis.w,-axis.z))),dot(d,axis.zw));
}
float tyre_shadow(vec3 p){
    vec2 delta=p.xz-km_tractor.xy;
    if(km_axle.x<.4||dot(delta,delta)>310.)return 0.;
    vec2 body=axle_space(p.xz,km_tractor);
    vec2 bogie=axle_space(p.xz,km_semi);
    float rear=abs(abs(body.y)-km_axle.y);
    float steer=abs(body.y+km_axle.x);
    float wheel=abs(bogie.y);
    float reach=min(wheel,abs(wheel-1.325));
    vec2 front=vec2((body.x-1.016)*3.165,steer*2.418);
    vec2 twins=vec2((body.x-.873)*1.963,rear*2.413);
    vec2 axle=vec2((bogie.x-1.012)*2.914,reach*2.417);
    float ha=1.-smoothstep(.48,1.323,abs(p.y-km_axle.z));
    float hb=1.-smoothstep(.59,1.903,abs(p.y-km_axle.w));
    float fm=min(dot(front,front),dot(twins,twins));
    float solid=max((1.-smoothstep(.166,.99,fm))*ha,(1.-smoothstep(.175,.986,dot(axle,axle)))*hb);
    float width=1.-smoothstep(.32,1.816,body.x);
    float frame=(1.-smoothstep(2.15,3.98,abs(body.y+1.706)))*width*ha;
    float low=(1.-smoothstep(1.31,2.88,wheel))*(1.-smoothstep(.52,1.57,bogie.x))*hb;
    return min(.802,solid*.749+.174*max(frame,low));
}
// Dipped beams project an asymmetric cutoff onto the tarmac. The real spotlights
// provide specular highlights and illuminate other vehicles, trees and railings.
vec3 beams(vec3 world,vec3 paint,float w) {
    if(km_lamps.w<.01)return vec3(0.);
    vec3 relative=world-km_lamps.xyz;
    vec3 a=normalize(cross(km_front.xyz,vec3(0.,1.,0.)));
    float lateral=dot(relative,a);
    float high=smoothstep(1.,1.4,km_lamps.w);
    float along=dot(relative,km_front.xyz);
    float height=dot(relative,cross(a,km_front.xyz));
    float reach=53.+high*59.+clamp(.19*lateral+.31,0.,1.)*21.;
    if(along<=.1||along>reach*1.14)return vec3(0.);
    float line=.031*along;
    float beamW=1.07+.117*along;
    float offset=lateral-line;
    float cone=exp(-pow(abs(offset+.96)/beamW,2.))+exp(-pow(abs(offset-1.11-line)/beamW,2.));
    float fill=exp(-pow(abs(lateral)/(.87+along*.408),2.));
    float gate=smoothstep(.22,4.,along)*(1.-smoothstep(reach*.56,reach,along));
    gate*=1.-smoothstep(.11,.34+.055*high,height);
    float shade=gate*(.416*cone+.23*fill);
    shade*=1.24/(.71+.035*along);
    vec3 value=(paint*vec3(1.,.945,.851)+w*vec3(.049,.046,.039))*shade;
    return value*km_lamps.w;
}
uniform sampler2D puddle_tex:repeat_disable,filter_linear;
uniform mat3 puddle_view;
uniform vec3 puddle_eye;   // below the road when the picture was taken
uniform vec3 puddle_pupil; // and now
uniform vec3 puddle_camera;
uniform vec2 puddle_extent;
uniform vec4 puddle_window=vec4(0.,0.,1.,1.); // rendered part of the mirrored picture
uniform float puddle_mix=0.;

global uniform vec4 km_motion;
uniform sampler2D dimple_field:repeat_enable,filter_linear;
uniform sampler2D soak_field:repeat_enable,filter_linear_mipmap_anisotropic;
// One impact rises briefly in a crown and subsides in two concentric waves.
// phase lives on the pavement, not on the screen. A second scale avoids a grid.
vec3 ripple(vec2 xz,float time,float rain){
    vec4 cell=texture(dimple_field,xz);
    vec2 v=(cell.xy-.5)*1.99;
    float r=length(v);
    float t=fract(cell.z+time);
    float live=1.-smoothstep(rain*.92,rain*1.28,cell.w);
    float envelope=live*(1.-smoothstep(.17,.61,t))*(1.-smoothstep(.216,.672,r));
    float z=(r-.86*t)*26.;
    float wave=sin(z)*exp(-abs(z)*.337)+.273*sin(z+4.18)*exp(-abs(z+5.33)*.44);
    float crown=exp(-19.*abs(r-.094))*(1.-smoothstep(.0,.175,t));
    return vec3(v*(wave+.49*crown)/max(.058,r),crown)*envelope;
}
// The rough surface broadens each reflected lens into a streak. Separate length and
// width allow for glancing angles and the shallow track of water behind a tyre.
uniform int ray_pairs=0;
uniform vec4 ray_origin[20];
uniform vec4 ray_shape[20];
uniform vec4 ray_spectrum[20];
vec3 light_trails(vec2 point,vec2 pupil,vec2 noise,float damp,float broken,float ripple_mag,float rough){
    vec3 shine=vec3(0.);
    float fleck=.7*rough+.63*noise.x+.38*noise.y-.312;
    float peak=clamp(fleck*1.521-.526,.07,1.23);
    float power=(.416+damp*.91)*(1.-.49*broken)*peak;
    for(int k=0;k<ray_pairs;k++){
        vec4 field=ray_origin[k];
        vec4 size=ray_shape[k];
        vec2 d=point-field.xy;
        float crosswise=dot(d,vec2(field.w,-field.z));
        float off=crosswise<0.?-sign(size.x):sign(size.x);
        float side=(crosswise-size.x*off)*size.z;
        if(abs(side)>5.8)continue;
        float along=dot(d,field.zw)-off*size.y;
        float back=1.-smoothstep(.41,1.07,along*ray_spectrum[k].w);
        // The footprint ends on the illuminated part of the road before
        // it reaches the lens, even for the low wheel and verge cameras.
        float distance_to_image=max(.13,dot(field.xy-pupil,field.zw)+off*size.y);
        float extent=along/distance_to_image;
        back*=smoothstep(-.726,-.316,extent);
        if(back<.007)continue;
        side/=clamp(1.+extent*.773,.48,1.175);
        float depth=along*size.w;
        depth*=mix(.775,1.334,smoothstep(-.4,.74,depth));
        if(abs(depth)>3.15)continue;
        side+=(noise.y-.5)*2.662+ripple_mag*2.67;
        depth+=(noise.x-.5)*.81;
        float r=.568*side*side+depth*depth;
        float intensity=.757*exp(-r*1.378)+.241*exp(-r*.289);
        shine+=ray_spectrum[k].rgb*intensity*back;
    }
    return shine*power;
}
vec3 pool(vec2 uv){
    return min(texture(puddle_tex,clamp((uv-puddle_window.xy)*puddle_window.zw,vec2(.004),vec2(.996))).rgb,vec3(5.));
}
void film(vec3 world,vec3 eye,float w,float patch,float incidence,vec2 noise,
    float rough,float broken,inout vec3 albedo,inout vec3 emit,inout vec3 asphalt_normal,out vec4 dome){
    dome=vec4(0.);
    emit+=beams(world,albedo,w);
    if(w<.04||puddle_mix<.01)return;
    // The picture may be a frame old. It shows walls, cars and trees some way behind the point of the
    // road that mirrors them, and those stand still when the look-up follows the ray to them.
    vec3 sight=world-puddle_pupil;
    vec3 cam=transpose(puddle_view)*(sight*max(1.,24./length(sight))+puddle_pupil-puddle_eye);
    vec2 uv=vec2(.5)+puddle_extent*cam.xy/max(.1,-cam.z);
    vec2 edge=smoothstep(vec2(.0),vec2(.1),.5-abs(uv-.5));
    float dst=distance(world,eye);
    float pass=smoothstep(.22,.96,w)*edge.x*edge.y*step(.03,-cam.z);
    pass*=1.-smoothstep(127.,259.,dst);
    pass*=1.-smoothstep(6.,17.,distance(eye,puddle_camera));
    // Water returns two per cent of the light from above and most of it at a flat angle, so the
    // wet lane is dark under the camera and takes the tone of the sky only further ahead.
    float graze=1.-clamp(incidence,.0,1.);
    float fresnel=.02+.98*graze*graze*graze*graze*graze;
    float shimmer=clamp(.221*w+.682*patch+.119*rough,.0,1.);
    float spread=mix(.022,.0026,shimmer);
    vec3 shake=vec3(0.);
    float fall=km_weather.w;
    if(fall>.021&&dst<34.){
        float clock=km_motion.x;
        vec2 st=world.xz*.2785;
        shake=ripple(st,clock*1.064,fall);
        vec2 t=mat2(vec2(.743,.669),vec2(-.669,.743))*st;
        shake+=ripple(t*1.477+vec2(.375,.196),clock*1.423,fall)*.921;
        float mist=fall*(.304+.696*shimmer)*(1.-smoothstep(6.,34.,dst));
        shake*=mist;
        asphalt_normal.xy+=shake.xy*.54;
    }
    uv+=spread*(noise-.5)*vec2(.4,1.1)+vec2(.019,.043)*shake.xy;
    vec3 image=pool(uv)*.407;
    image+=(pool(uv+vec2(.0013,spread))+pool(uv-vec2(.0013,spread)))*.232;
    image+=(pool(uv+vec2(.0019,spread*2.08))+pool(uv-vec2(.0019,spread*2.08)))*.065;
    // The rough share of the gloss mirrors hillsides, trees and trucks as well as the sky.
    // The same reflected view, spread along the road, stands in for the open sky dome.
    vec2 lobe=vec2(.012*(noise.y-.5),.03+.05*noise.x);
    vec3 broad=pool(uv+lobe)+pool(uv-lobe)+(pool(uv+lobe*2.1)+pool(uv-lobe*2.1))*.6;
    // Between the grains the film is thin and broken, in the ruts it closes over them.
    float cover=mix(.34,1.,smoothstep(.2,.9,shimmer))*clamp(.7+.46*rough,.6,1.12)*(1.-clamp(.5*broken,0.,.75));
    // At a flat angle the grains hide each other, only a closed film goes on mirroring.
    float level=smoothstep(.3,.95,shimmer),low_angle=graze*graze*graze*graze;
    low_angle*=low_angle;
    dome=vec4(broad*.3125*(1.-.8*cover)*mix(1.,.52,low_angle),pass);
    float a=pass*min(mix(.36,.86,level),fresnel*cover);
    albedo*=1.-a*.93;
    vec3 reflected=image*a*(1.+.77*km_weather.z);
    float sparkle=clamp(dot(image,vec3(.31,.59,.1)),.0,1.);
    reflected+=image*pow(sparkle,4.)*a*.5;
    reflected+=vec3(.859,.929,.984)*(.026+.20*sparkle+.33*km_motion.w)*(1.-.907*km_weather.z)*shake.z*pass;
    if(ray_pairs>0&&pass>.003)reflected+=light_trails(world.xz,eye.xz,noise,shimmer,broken,shake.x,rough)*pass;
    emit+=reflected;
}
