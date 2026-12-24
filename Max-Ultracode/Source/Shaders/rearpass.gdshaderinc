#include "res://Shaders/returnbeam.gdshaderinc"
uniform vec4 following[3];
uniform vec4 headings[3];
uniform int returning=0;
float escort(vec3 world,vec3 n,vec3 eye){
    float v=.0;
    for(int i=0;i<returning;i++){
        v=max(v,sheeting(world,n,eye,following[i],headings[i].xyz));
    }
    return v;
}
