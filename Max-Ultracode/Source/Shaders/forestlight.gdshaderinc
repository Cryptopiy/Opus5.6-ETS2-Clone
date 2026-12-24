uniform sampler2D sundial:filter_nearest,repeat_disable;
uniform vec3 sunEye;
uniform mat3 sunFrame;
uniform vec4 penumbra=vec4(0.);
float silhouette(ivec2 cell,float test){
    // Darkroom keeps the 15 bits of distance in one channel. Zero is empty sky.
    float code=round(texelFetch(sundial,cell,0).r*65535.);
    return step(.5,code)*smoothstep(.15,.83,test-(code-1.)*.125);
}
float forestShade(vec3 point,vec3 eye){
    float span=penumbra.x;
    if(span<1.)return 0.;
    float d=distance(point,eye);
    float gap=smoothstep(.70,1.01,d/penumbra.z);
    if(gap<.001)return 0.;
    vec3 p=transpose(sunFrame)*(point-sunEye);
    vec2 shift=vec2(p.x,-p.y)/span;
    float edge=max(abs(shift.x),abs(shift.y));
    if(edge>.49)return 0.;
    vec2 grid=(shift+.5)*penumbra.y-.5;
    ivec2 cell=ivec2(floor(grid));
    float shadow=mix(mix(silhouette(cell,-p.z),silhouette(cell+ivec2(1,0),-p.z),fract(grid.x)),
                     mix(silhouette(cell+ivec2(0,1),-p.z),silhouette(cell+ivec2(1,1),-p.z),fract(grid.x)),fract(grid.y));
    return shadow*gap*penumbra.w*(1.-smoothstep(.4,.49,edge))*smoothstep(.07,.87,km_sun.w);
}
