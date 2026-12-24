// Common deflection field for the leader, boughs and their tips.
// The metrical fade precedes the conservative 5.5 m CPU bin boundary.
vec3 deflect(vec3 p,float flutter,float gust,float phase){
    float h=max(.0,p.y*.0625);
    float wave=sin(p.x*.735+p.z*.816+p.y*.141+phase)*.34+sin(p.y*.93-phase*1.41)*.32;
    return vec3(.092*gust*h*h+wave*flutter*.055,.034*wave*flutter,
                .061*gust*h*h-wave*flutter*.023)*km_motion.y;
}
float crown_range(vec3 origin,float span){
    return distance(origin,km_lens)/max(.60,span);
}
