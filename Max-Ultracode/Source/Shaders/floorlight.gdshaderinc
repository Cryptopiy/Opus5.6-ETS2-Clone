// Integrated interception of broad sky light. A secondary axis-independent
// projection avoids a ring translating with the screen as the driver turns.
uniform sampler2D roots:filter_linear,repeat_disable;
uniform vec3 underwood;
float grove_light(vec2 point){
    vec2 shift=(point-underwood.xy)*underwood.z;
    float edge=max(abs(shift.x),abs(shift.y));
    if(underwood.z<=0.||edge>.496)return 0.;
    float depth=textureLod(roots,.5+shift,0.).r;
    return (1.-exp(-depth*1.249))*(1.-smoothstep(.398,.495,edge));
}
