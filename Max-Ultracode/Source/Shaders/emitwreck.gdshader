shader_type spatial;
render_mode cull_disabled;
uniform float energy=2.0;
uniform float lit=1.0;
uniform bool domestic=false;
uniform float independent=0.0;
// A lamp of the wreck: the crushed side goes out.
instance uniform float alive:instance_index(4)=1.;
void fragment(){
    vec3 color=pow(COLOR.rgb,vec3(2.2));
    ALBEDO=color*(.63-independent*.63);
    ROUGHNESS=.23;
    METALLIC=.19;
    EMISSION=color*energy*lit*alive;
    if(domestic){
        float facing=clamp(dot(NORMAL,VIEW),0.,1.);
        float edge=pow(1.-facing,3.);
        vec3 blue=vec3(.039,.065,.09)+vec3(.022,.038,.045)*edge;
        float tint=fract(COLOR.b*16.42);
        ALBEDO=(.65+.43*tint)*blue;
        METALLIC=.193;
        ROUGHNESS=.291;
        EMISSION*=1.-edge*.61;
    }
}
