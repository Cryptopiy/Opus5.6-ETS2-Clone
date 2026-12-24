// Print of a collision on a road user. The body gives way as under a flat press, the sheet in front
// of the press folds up. A whole car does not pay for it.
instance uniform vec4 dent:instance_index(3)=vec4(0.);   // middle and half of the struck strip, its plane, depth
instance uniform vec4 blow:instance_index(4)=vec4(0.);   // side 1 rear 2 front 3 left 4 right, seed, lowest and highest point
varying float lost;
float zigzag(float x){return abs(fract(x)-.5)*4.-1.;}
vec3 pushing(){return blow.x<1.5?vec3(0.,0.,-1.):blow.x<2.5?vec3(0.,0.,1.):blow.x<3.5?vec3(1.,0.,0.):vec3(-1.,0.,0.);}
// Depth of the print at this place, then the share of the crumple zone in front of it.
vec2 given(vec3 p){
    float s,across;
    if(blow.x<1.5){s=dent.z-p.z;across=p.x;}
    else if(blow.x<2.5){s=p.z-dent.z;across=p.x;}
    else if(blow.x<3.5){s=p.x-dent.z;across=p.z;}
    else{s=dent.z-p.x;across=p.z;}
    float edge=blow.x<2.5?.16+dent.w*.5:.22+dent.w*1.7;
    float k=dent.w*(1.-smoothstep(dent.y,dent.y+edge,abs(across-dent.x)));
    k*=smoothstep(blow.z-.16,blow.z+.06,p.y)*(1.-smoothstep(blow.w,blow.w+.3,p.y));
    return vec2(k,clamp(s/max(k*1.55,k+.32),0.,1.));
}
vec3 shoved(vec3 p){vec2 g=given(p);return pushing()*(g.x*pow(1.-g.y,1.2));}
// Thin sheet folds into flat facets between sharp creases. The second figure is the nearness of a crease.
vec2 folds(vec3 p,bool fine){
    float seed=abs(blow.y)*9.;
    vec3 q=blow.x>2.5?p*vec3(1.,1.5,.31):p;    // a scrape pulls long folds
    q+=.055*sin(q.yzx*vec3(6.3,5.1,7.7)+seed)+.028*sin(q.zxy*vec3(13.1,11.7,9.3)+seed*1.7);
    float a=zigzag(dot(q,vec3(.6,2.5,3.1))+seed),b=zigzag(dot(q,vec3(-2.6,1.3,1.5))+seed*1.3),c=zigzag(dot(q,vec3(1.9,-1.1,3.6))+seed*.7);
    float w=.46*a+.34*b+.2*c;
    if(fine)w+=.055*zigzag(dot(q,vec3(5.1,7.4,-3.2))+seed*.4)+.022*zigzag(dot(q,vec3(-9.3,4.1,6.))+seed);
    return vec2(w*(.62+.38*sin(q.x*3.1+q.y*4.3+q.z*2.7+seed)),max(abs(a),.985*abs(b)));
}
vec3 pressed(vec3 p,vec3 n,bool fine){
    vec2 g=given(p);
    if(g.x<.003||g.y>=1.)return p;
    vec3 into=pushing();
    // Both skins of a panel go the same way, otherwise the inner one would come through the outer.
    vec3 o=blow.x<2.5?vec3(sign(p.x)*abs(n.x),abs(n.y),-into.z*abs(n.z)):vec3(-into.x*abs(n.x),abs(n.y),sign(p.z-dent.x)*abs(n.z));
    // Doors of a trailer are large plates over a frame, their folds are left to the shading.
    float high=min(.056,g.x*.21)*(blow.y<0.?(fine?.6:.05):1.);
    vec3 q=p+into*(g.x*pow(1.-g.y,1.2))+o*(folds(p,fine).x*high*(1.-g.y*g.y)*smoothstep(.0,.17,g.x));
    if(blow.x<2.5)q.y+=.2*g.x*sin(3.14159*g.y)*smoothstep(.55,.95,p.y);
    return q;
}
vec3 leaning(vec3 p,vec3 n,float e,bool fine){
    vec3 a=normalize(abs(n.y)<.9?cross(n,vec3(0.,1.,0.)):cross(n,vec3(1.,0.,0.))),b=cross(n,a),q=pressed(p,n,fine);
    vec3 m=cross(pressed(p+a*e,n,fine)-q,pressed(p+b*e,n,fine)-q);
    return dot(m,m)>1e-14?normalize(m):n;
}
float hurting(vec3 p){
    if(dent.w<.004)return 0.;
    vec2 g=given(p);
    return g.x<.003||g.y>=1.?0.:(1.-g.y*g.y)*smoothstep(.0,.17,g.x);
}
