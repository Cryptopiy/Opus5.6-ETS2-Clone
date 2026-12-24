shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D paint0:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump0:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint1:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump1:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint2:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump2:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint3:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump3:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint4:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump4:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint5:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump5:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint6:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump6:repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D paint7:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D bump7:repeat_enable,filter_linear_mipmap_anisotropic;
global uniform vec4 km_weather;
varying float up;
void vertex(){
    up=(MODEL_NORMAL_MATRIX*NORMAL).y;
}
void fragment(){
    vec2 dx=dFdx(UV),dy=dFdy(UV);
    if(UV2.x<1.){
        vec3 c=COLOR.rgb;
        ALBEDO=mix(c/12.92,pow((c+.055)/1.055,vec3(2.4)),step(vec3(.04045),c));
        ROUGHNESS=UV2.x;
        METALLIC=UV2.y;
        SPECULAR=.5;
        NORMAL_MAP=vec3(.5,.5,1.);
        NORMAL_MAP_DEPTH=0.;
    }else{
        int slot=int(UV2.x-1.5);
        vec3 col,nr;
        if(slot==0){
            col=textureGrad(paint0,UV,dx,dy).rgb;
            nr=textureGrad(bump0,UV,dx,dy).rgb;
        }
        else if(slot==1){
            col=textureGrad(paint1,UV,dx,dy).rgb;
            nr=textureGrad(bump1,UV,dx,dy).rgb;
        }
        else if(slot==2){
            col=textureGrad(paint2,UV,dx,dy).rgb;
            nr=textureGrad(bump2,UV,dx,dy).rgb;
        }
        else if(slot==3){
            col=textureGrad(paint3,UV,dx,dy).rgb;
            nr=textureGrad(bump3,UV,dx,dy).rgb;
        }
        else if(slot==4){
            col=textureGrad(paint4,UV,dx,dy).rgb;
            nr=textureGrad(bump4,UV,dx,dy).rgb;
        }
        else if(slot==5){
            col=textureGrad(paint5,UV,dx,dy).rgb;
            nr=textureGrad(bump5,UV,dx,dy).rgb;
        }
        else if(slot==6){
            col=textureGrad(paint6,UV,dx,dy).rgb;
            nr=textureGrad(bump6,UV,dx,dy).rgb;
        }
        else {
            col=textureGrad(paint7,UV,dx,dy).rgb;
            nr=textureGrad(bump7,UV,dx,dy).rgb;
        }
        float rain=km_weather.x*clamp(up+.25,.13,1.);
        float frost=smoothstep(.35,.91,up)*km_weather.y;
        ALBEDO=mix(col*pow(COLOR.rgb,vec3(2.2))*(1.-.24*rain),vec3(.69,.73,.77)*(.67+.33*nr.b),frost);
        NORMAL_MAP=vec3(nr.rg,1.);
        NORMAL_MAP_DEPTH=.85;
        ROUGHNESS=clamp(nr.b*(1.-.59*rain)+.08+frost*.2,.21,.97);
        SPECULAR=.33+.2*rain;
        METALLIC=0.;
    }
}
