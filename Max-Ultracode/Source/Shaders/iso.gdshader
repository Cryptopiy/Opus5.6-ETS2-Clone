shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D ink : source_color,filter_linear_mipmap_anisotropic,repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap,repeat_enable;
uniform sampler2D rust_tex : source_color,filter_linear_mipmap,repeat_enable;
varying vec3 world;
varying flat float make;
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    make=floor(4.*fract((MODEL_MATRIX[3].x*1.72+MODEL_MATRIX[3].z*.641+MODEL_MATRIX[3].y*.529)+COLOR.r*8.76));
}
vec4 stencil(vec2 p,float cell){
    return texture(ink,(vec2(mod(cell,4.),floor(cell*.25))+clamp(p,vec2(.01),vec2(.99)))*vec2(.25,.125));
}
vec3 lay(vec3 body,vec4 letters){
    return mix(body,letters.rgb,letters.a*.86);
}
void fragment(){
    vec2 p=vec2(world.x+world.z,world.y);
    vec3 n=texture(noise_tex,p*.41).rgb;
    vec3 streaks=texture(noise_tex,p*vec2(2.42,.19)).rgb;
    vec3 oxide=texture(rust_tex,p*.97).rgb;
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    float face=UV2.x;
    float ridges=UV2.y;
    float data=0.;
    float edge=0.;
    float metal=.41;
    if(face<2.5){
        vec2 bound=abs(UV-.5)*2.;
        edge=max(smoothstep(.83,1.,bound.y),smoothstep(.97,1.,bound.x));
        if(face<.5){
            base=lay(base,stencil((UV-vec2(.135,.19))/vec2(.414,.65),make));
            base=lay(base,stencil((UV-vec2(.822,.088))/vec2(.139,.21),4.+make));
        }else if(face<1.5){
            base=lay(base,stencil((UV-vec2(.091,.114))/vec2(.30,.143),make));
            base=lay(base,stencil((UV-vec2(.601,.113))/vec2(.31,.14),4.+make));
            base=lay(base,stencil((UV-vec2(.6,.336))/vec2(.29,.169),8.));
            base=lay(base,stencil((UV-vec2(.086,.48))/vec2(.35,.182),9.));
            data=1.-smoothstep(.003,.011,abs(UV.x-.5));
        }
        float wave=UV.x*ridges;
        float broad=fract(wave);
        float line=step(.02,ridges)*(1.-smoothstep(.05,.81,fwidth(wave)));
        float light=(smoothstep(.29,.47,broad)-smoothstep(.77,.94,broad));
        float hard=(1.-smoothstep(.03,.117,abs(broad-.415)))-(1.-smoothstep(.03,.117,abs(broad-.863)));
        base*=1.-line*(light*.24+hard*.26)-data*.69;
        vec3 u=normalize(mat3(VIEW_MATRIX)*vec3(.69,0.,.72));
        NORMAL=normalize(NORMAL+.45*hard*line*u);
    }else if(face>3.5){
        base=mix(vec3(.32,.33,.287),vec3(.012,.008,.005),step(4.5,face));
        metal=.75;
    }
    float wear=fract(sin(dot(floor(MODEL_MATRIX[3].xz),vec2(.513,.357))+.644*floor(MODEL_MATRIX[3].y))*47.61);
    float rust=clamp(smoothstep(.62,.95,streaks.r*.63+n.g*.19+edge*.41+n.b*.23-.101+.13*wear)*.94,.0,.94);
    float contact=face<1.6?(1.-smoothstep(0.,.26,1.-UV.y)):0.;
    float seal=face<1.6?smoothstep(.87,1.,abs(UV.x-.5)*2.):0.;
    float shade=1.-.312*contact-.142*seal-.083*edge;
    AO=shade;
    ALBEDO=mix(base*(.61+n.r*.34+streaks.r*.25),oxide*.451,rust)*shade;
    ROUGHNESS=clamp(.65+n.g*.22-.24*km_weather.x-.24*metal,.22,.91);
    SPECULAR=.42;
    METALLIC=metal*(1.-rust*.82);
}
