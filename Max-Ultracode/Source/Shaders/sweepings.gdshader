shader_type spatial;
render_mode cull_disabled,diffuse_burley;
global uniform vec4 km_weather;
uniform sampler2D shingle:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D water:repeat_enable,filter_linear_mipmap;
uniform sampler2D slope:repeat_enable,filter_linear_mipmap;
uniform sampler2D freckle:repeat_enable,filter_linear_mipmap;
varying vec3 world;
varying vec3 faceted;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float d=distance(CAMERA_POSITION_WORLD,world);
    VERTEX.y-=.046*smoothstep(21.,UV2.x>.5?47.:36.,d);
    faceted=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec2 sample_st=world.xz*.61+world.y*.312;
    vec3 chips=texture(shingle,sample_st*.476).rgb;
    vec3 n=texture(freckle,sample_st*11.74).rgb;
    float grain=dot(chips,vec3(.315,.611,.074));
    bool leaf=UV2.x>.5;
    float wet=km_weather.x;
    float snow=km_weather.y*smoothstep(.03,.78,faceted.y+.358*(n.r-.51));
    vec3 body=pow(COLOR.rgb,vec3(2.2));
    float stone=.709+1.28*grain+.244*(n.g-.5);
    if(leaf){
        vec2 st=vec2(abs(UV.x-.5)*2.,UV.y);
        float centre=1.-smoothstep(.0,.051,st.x);
        float vein=abs(fract(st.y*13.4-st.x*1.14+.09*n.b+.113*sin(st.x*4.84))-.5);
        float split=(1.-smoothstep(.018,.086,vein))*(1.-st.x);
        float spot=smoothstep(.719,.87,.82*n.r+.36*n.g);
        float rim=smoothstep(.84,.988,st.x);
        body*=.837+.97*(n.r-.36)+.129*sin(st.x*18.+n.r*4.);
        body=mix(body,vec3(.048,.025,.014),.84*spot+.113*rim);
        body=mix(body,vec3(.326,.176,.058),.74*centre+.497*split);
        NORMAL=FRONT_FACING?NORMAL:-NORMAL;
    }else{
        body*=stone;
        vec3 facet=cross(dFdx(VERTEX),dFdy(VERTEX));
        NORMAL=normalize(mix(NORMAL,sign(dot(NORMAL,facet))*normalize(facet+vec3(.0000001)),.356));
    }
    vec3 drops=texture(water,sample_st*2.761).rgb;
    vec2 rag=texture(slope,sample_st*1.356).rg;
    float gloss=km_weather.w*drops.b;
    ALBEDO=mix(body*(1.-wet*.582),vec3(.479,.543,.61),snow);
    SPECULAR=.337+.256*wet;
    ROUGHNESS=clamp(.758+.12*n.g-.341*wet-.073*gloss,.218,.923);
    NORMAL_MAP=vec3(.5+.269*(rag-.5)+.058*(n.rg-.5)+.304*(drops.rg-.5)*km_weather.w,1.);
    AO=.317+.647*UV2.y;
}
