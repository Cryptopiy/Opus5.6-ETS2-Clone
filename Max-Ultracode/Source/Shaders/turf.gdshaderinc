// Shared state of a living sward. The soil under it, every tuft and the planting
// code read the same 205 metre survey, so the last cards sink into ground of
// their own colour.  r dryness, g growth, b species, a ripple.
uniform sampler2D field_tex:repeat_enable,filter_linear_mipmap_anisotropic;
vec4 turf_mix(vec4 a,vec4 b){
    return vec4(a.r*.74+b.r*.36-.05,a.g*.83+b.b*.22-.025,a.b,a.a);
}
vec2 turf_far(vec2 p){return vec2(p.x*.8-p.y*.6,p.x*.6+p.y*.8)*.00113+vec2(.31,.77);}
vec4 turf_state(vec2 p){
    return turf_mix(texture(field_tex,p*.0048828125),texture(field_tex,turf_far(p)));
}
vec4 turf_state_lod(vec2 p,float lod){
    return turf_mix(textureLod(field_tex,p*.0048828125,lod),textureLod(field_tex,turf_far(p),0.));
}
// Sap green, ripe meadow, standing hay.  Linear albedo of a closed canopy.
vec3 turf_colour(float dry,float rich){
    vec3 c=mix(vec3(.058,.079,.017),vec3(.108,.116,.026),smoothstep(.16,.52,dry));
    c=mix(c,vec3(.196,.159,.054),smoothstep(.50,.92,dry));
    return c*mix(.80,1.18,rich);
}
// Climate of the four landscapes along the loop, by road station.
float turf_climate(float s){
    float fjord=smoothstep(6700.,7300.,s)*(1.-smoothstep(12100.,12700.,s));
    float plain=smoothstep(15700.,16300.,s)*(1.-smoothstep(23200.,23800.,s));
    float valley=smoothstep(23200.,23800.,s)*(1.-smoothstep(27900.,28500.,s));
    return -.02-.13*fjord+.03*plain+.07*valley;
}
