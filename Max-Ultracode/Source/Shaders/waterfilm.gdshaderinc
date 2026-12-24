// Analytic coating in the tangent frame of the glass, in metres.
// The micro-lenses stay fixed to the pane as the driver turns or zooms in.
vec3 cell_hash(vec2 p){
    vec3 n=fract(vec3(p.xyx)*vec3(.1031,.103,.0973));
    n+=dot(n,n.yxz+33.33);
    return fract((n.xxy+n.yzz)*n.zyx);
}
// Return integrated surface slope, coverage, specular rim strength.
// A moving cell consists of a large bead and a short tapered channel
// which splits into much smaller beads as the water above it drains.
vec4 condensation(vec2 pos,float wet,float t,float scale,float mobile,float lean){
    vec2 g=pos*scale;
    // Rotate the falling axis with the airflow. Static beads don't swim when changing speed.
    vec2 travel=normalize(vec2(lean,1.));
    vec2 lateral=vec2(travel.y,-travel.x);
    vec2 a=vec2(dot(g,lateral),dot(g,travel));
    float id=floor(a.x);
    float rnd=fract(18.93123*fract(id*4.8297));
    a.y*=1.-mobile*.789;
    a.y-=.318*mobile*t*(.21+1.53*rnd);
    a.y+=13.6*rnd;
    vec3 seed=cell_hash(floor(a));
    vec2 cell=fract(a)-.5;
    float phase=fract(seed.y*34.7+t*(.044+.152*seed.z));
    float life=smoothstep(.0,.13,phase)*(1.-smoothstep(.76,1.,phase));
    float rate=fract(7.139*seed.y+2.764*seed.x);
    float keep=smoothstep(.951-rate*.94,1.069-rate*.94,wet);
    vec2 offset=(seed.xy-.5)*vec2(.511,.518-.472*mobile);
    offset.y+=.078*mobile;
    vec2 d=cell-offset;
    d.x+=.014*sin(d.y*28.+seed.x*45.)+.033*mobile*sin(t*2.7+seed.x*37.);
    d.y+=.063*mobile*cos(t*1.74+seed.x*12.);
    d.y*=1.+mobile*1.773;
    float r=mix(.062,.211,seed.z*seed.z)*(.581+.419*life);
    d.x*=clamp(1.-d.y*(.36+1.207*mobile),.65,1.75);
    vec2 v=d/r;
    float x=length(v);
    float footprint=min(.59,fwidth(x)*.331);
    float cap=(1.-smoothstep(.83-footprint,1.095+footprint,x))*keep*life;
    float wake=(1.-smoothstep(.037,.193,abs(v.x)))*smoothstep(.078,.158,-d.y)
                 *(1.-smoothstep(.139,1.19,-d.y))*mobile*keep*life;
    float pearl=.69+.31*sin(d.y*73.+seed.y*48.);
    vec2 unit=(v.x*lateral+v.y*travel)/max(1.,x);
    float rim=(1.-smoothstep(.047,.256+footprint,abs(x-.734)))*cap;
    float lobe=max(.0,dot(unit,vec2(.327,.945)));
    float light=rim*pow(lobe,4.)*2.45+.19*wake*pearl;
    float surface=cap+wake*pearl*.671;
    return vec4(unit*surface,surface,light);
}
vec3 glasswater(vec3 colour,vec4 drop,float luma,float flash,float backlight){
    // Reflected sky in the lower lip, dark horizon, narrow light source and a
    // weaker secondary crescent on the opposite side.
    float lit=luma+1.073*flash;
    float down=max(.0,drop.y);
    float top=max(.0,-drop.y);
    float edge=clamp(1.71*length(drop.xy)-.44*drop.z,.0,1.);
    float core=clamp(drop.z,.0,1.);
    vec3 silver=vec3(.714,.859,1.)*lit;
    colour*=clamp(1.-.366*core-.461*edge-.374*top,.09,1.);
    colour+=silver*(.021*core+.285*down*down+.142*top*top*top+.576*drop.w);
    colour+=vec3(1.,.817,.54)*backlight*(drop.w+.32*top);
    return max(vec3(0.),colour);
}
