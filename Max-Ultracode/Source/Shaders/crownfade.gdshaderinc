// The three sets of foliage cards and the painted distant crown share these ranges with
// Proximity.cs. r is the distance divided by the scale of the tree, far is in metres.
// The result is the interval of leaf numbers that are on show.
// At twelve metres a texel of a branch is still a third of a pixel at 1440 lines.
const vec4 CROWN_NEAR=vec4(12.,17.,14.,20.);   // branches arrive, shoots leave
const vec4 CROWN_FAR=vec4(47.,60.,52.,70.);    // boughs arrive, branches leave
const vec2 CROWN_PAINT=vec2(104.,140.);        // the distant picture arrives, in metres
// close: distance in metres over which the last cards leave.
vec2 crown_share(float code,float r,float far,vec2 close){
    float paint=smoothstep(close.x,close.y,far)*1.16;
    if(code>.83)return vec2(max(smoothstep(CROWN_NEAR.z,CROWN_NEAR.w,r)*1.16,paint),1.);
    if(code>.5)return vec2(max(smoothstep(CROWN_FAR.z,CROWN_FAR.w,r)*1.16,paint),smoothstep(CROWN_NEAR.x,CROWN_NEAR.y,r)*1.16-.14);
    return vec2(paint,smoothstep(CROWN_FAR.x,CROWN_FAR.y,r)*1.16-.14);
}
// Air pushed aside by the cab and dragged along behind the trailer of a passing lorry.
// xy position of its nose, zw velocity in metres per second.
global uniform vec4 km_gale;
global uniform vec4 km_gale2;
vec3 gale(vec3 p,vec4 lorry){
    float pace=length(lorry.zw);
    if(pace<3.)return vec3(0.);
    vec2 ahead=lorry.zw/pace,d=p.xz-lorry.xy;
    float along=dot(d,ahead),across=d.x*ahead.y-d.y*ahead.x;
    if(abs(across)>21.||along>7.||along<-46.)return vec3(0.);
    vec2 out_=vec2(ahead.y,-ahead.x)*sign(across);
    float near=exp(-across*across*.0085)*min(1.,pace*.052);
    float bow=exp(-(along+1.5)*(along+1.5)*.055);
    float wake=smoothstep(1.,-9.,along)*smoothstep(-46.,-19.,along);
    float eddy=sin(along*.62+p.x*1.7+km_motion.x*7.3)*.55+sin(along*.31-p.z*1.3+km_motion.x*4.7)*.45;
    vec2 push=out_*(bow*1.15+wake*eddy*.55)+ahead*(wake*(.62+.38*eddy)-bow*.25);
    return vec3(push.x,wake*eddy*.22-.18*bow,push.y)*near;
}
vec3 draught(vec3 p,float flex){return (gale(p,km_gale)+gale(p,km_gale2))*flex*.48;}
// Leaves never stand quite still. Every spray trembles at its own pace, the breeze
// that wakes them wanders through the trees. Metres in the world.
vec3 tremble(vec3 p,float flex){
    float t=km_motion.x;
    float breeze=.55+.45*sin(t*.37+p.x*.031+p.z*.023);
    float a=sin(t*4.1+p.x*2.3+p.y*3.1),b=sin(t*5.7+p.z*2.9-p.y*1.7);
    return vec3(a,.45*b,b-.4*a)*flex*(.022+.062*km_motion.y)*breeze;
}
