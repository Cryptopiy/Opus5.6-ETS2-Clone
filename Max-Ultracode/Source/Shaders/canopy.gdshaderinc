// Prototype colours carry the form number in their alpha channel. Keep one
// draw call per species. The same mapping is used on the distant solar pass.
vec2 panel_uv(vec2 uv,float alpha){
    // The lower half marks trees which also have a near-field mesh.
    if(alpha<.625)alpha+=.5;
    float form=floor(clamp((1.-alpha)*8.+.5,.0,2.1));
    float shifted=uv.x+form/3.;
    return vec2(fract(shifted),uv.y+floor(shifted)/6.);
}
