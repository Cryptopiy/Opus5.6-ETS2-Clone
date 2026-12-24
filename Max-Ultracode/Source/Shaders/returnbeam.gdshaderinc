// Relative lamp aperture, entrance angle and beta between illumination and eye.
// The wide lobe imitates bead sheeting, the narrow one a microprism return.
float sheeting(vec3 p,vec3 n,vec3 eye,vec4 lamp,vec3 axis){
    vec3 u=p-lamp.xyz;
    float z=dot(u,axis);
    if(lamp.w<=.002||z<.17||z>255.)return 0.;
    float d=max(.13,length(u));
    vec3 ray=u/d;
    float inc=clamp(dot(n,-ray),0.,1.);
    float face=smoothstep(.011,.37,inc)*(.16+.84*sqrt(inc));
    float high=smoothstep(1.02,1.48,lamp.w);
    vec3 lateral=normalize(cross(axis,vec3(.0,1.,.0)));
    float x=dot(lateral,u);
    float h=dot(u,cross(lateral,axis));
    float width=1.255+z*.237;
    float spread=exp(-x*x/(width*width));
    float edge=.13-.005*z+smoothstep(-.4,.175*z,x)*.023*z;
    float above=(h-edge)/(1.137+.117*z);
    float spill=1.-smoothstep(.0,1.17+.76*high,above);
    float penumbra=mix(.161,.338,high)+.834*spill;
    float slope=max(0.,1.+dot(ray,eye));
    float bulb=1./(1.+slope*185.3);
    float view=.021+.298/(1.+slope*49.7)+.803*bulb;
    float reach=(1.-smoothstep(131.,253.,d))*min(1.22,85./(d+13.));
    return lamp.w*face*penumbra*spread*view*reach;
}
