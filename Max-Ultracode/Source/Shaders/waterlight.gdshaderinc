uniform int pool_count=0;
uniform vec4 pools[14];  // centre and squared inverse reach
uniform vec4 bulbs[14];  // intensity, 1 projector 0 strobe -1 hooded
uniform vec4 pool_aim[14];
vec3 catch_light(vec3 world,vec3 eye){
    vec3 lighting=vec3(.0);
    for(int i=0;i<pool_count;i++){
        vec3 dist=world-pools[i].xyz;
        float d2=dot(dist,dist);
        float rho=d2*pools[i].w;
        if(rho>=1.)continue;
        float inv=inversesqrt(max(d2,.029));
        float front=clamp(dot(eye,dist)*inv,.0,1.);
        float scatter=.251+.29*front+.992*pow(front,5.);
        float f=1.-rho;
        float influence=f*f/(1.+rho*21.);
        if(bulbs[i].w>.5){
            vec3 axis=pool_aim[i].xyz;
            float axial=dot(dist,axis);
            vec3 normal=dist-axis*axial;
            float slope=max(.0,axial)*.202;
            normal.y*=1.33;
            float radius=dot(normal,normal);
            influence*=smoothstep(-.47,.481,axial)*(1.-smoothstep(.119,1.,radius/((slope+1.528)*(slope+1.528))));
            influence*=.73;
        }else if(bulbs[i].w<-.5){
            float coverage=1.-smoothstep(.26,2.4,dist.y);
            influence*=coverage*(.59+.781*max(.0,-dist.y*inv));
        }
        lighting+=bulbs[i].rgb*influence*scatter;
    }
    return lighting;
}
