// Guard rails which the wreck has run into. The knots are the posts and the middles between them, two
// metres apart over a stretch of 64 m round the block. World/Railbend.cs works them out.
uniform vec4 knots[32];             // left rail out and down, right rail out and down, metres
uniform vec4 bend_site=vec4(0.);    // place of the block and direction of the lane, world x and z
uniform vec4 bend_lane=vec4(0.);    // place of the left and the right rail across the lane, station of the block, 1 when bent
vec3 bent(vec3 w,float lift){
    vec2 d=w.xz-bend_site.xy,f=bend_site.zw,r=vec2(-f.y,f.x);
    float along=dot(d,f),across=dot(d,r);
    if(abs(along)>31.)return w;
    bool right=abs(across-bend_lane.y)<.75;
    if(!right&&abs(across-bend_lane.x)>.27)return w;
    float s=mod(bend_lane.z+along,64.)*.5;int k=int(s+.5);
    vec4 q=knots[k&31];vec2 g=right?q.zw:q.xy;
    w.xz+=r*((right?1.:-1.)*g.x*lift);w.y-=g.y*lift;
    return w;
}
