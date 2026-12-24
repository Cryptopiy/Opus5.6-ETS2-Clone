shader_type spatial;
render_mode diffuse_burley,cull_disabled;
global uniform vec4 km_weather;
uniform sampler2D timber:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D metal:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D drops:repeat_enable,filter_linear_mipmap;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform bool steel=false;
varying vec3 pos;
varying vec3 nor;
void vertex(){
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    nor=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment(){
    vec3 n=normalize(nor);
    vec3 shade=pow(COLOR.rgb,vec3(2.12));
    vec2 p=pos.xz*.87+pos.y*vec2(.811,.512);
    vec3 noise=texture(noise_tex,p).rgb;
    float snow=km_weather.y*smoothstep(.316,.849,n.y+.193*(noise.r-.51));
    float wet=km_weather.x;
    vec3 body;
    if(steel){
        vec3 w=pow(abs(n),vec3(4.));
        w/=max(.001,dot(w,vec3(1.)));
        vec3 z=pos*2.59;
        vec3 flakes=texture(metal,z.zy,-.46).rgb*w.x+
                texture(metal,z.xz,-.46).rgb*w.y+texture(metal,z.xy,-.46).rgb*w.z;
        float age=smoothstep(.025,.069,flakes.r-flakes.g);
        vec3 spritz=texture(drops,p*1.72).rgb;
        float damp=km_weather.w*(.422+.52*max(.0,n.y));
        body=shade*(flakes*1.22+.041)*(.748+.334*noise.r);
        vec3 norm=normalize(n+.124*(flakes-.34)+vec3((spritz.rg-.5)*damp,0.));
        NORMAL=normalize(mat3(VIEW_MATRIX)*norm);
        METALLIC=.722*(1.-age*.771)*(1.-snow);
        ROUGHNESS=clamp(.416+.311*age+.246*(noise.b-.52)-.169*wet-.202*spritz.b*damp,.126,.986);
        SPECULAR=.579;
        CLEARCOAT=.44*wet;
        CLEARCOAT_ROUGHNESS=.219;
    }else{
        vec3 wood=texture(timber,UV,-.553).rgb;
        float light=.31+.76*smoothstep(.032,.42,UV2.x+.092*noise.b);
        float dry=1.-.401*wet;
        float root=smoothstep(.45,.83,.68*noise.g+.41*wood.b)*.72;
        body=wood*vec3(1.021,1.011,.983)*shade*light*dry;
        body=mix(body,body*vec3(.72,.79,.51),root);
        if(UV2.y>1.572){
            float moss=smoothstep(.542,.785,.473*noise.g+.417*wood.r+.378*noise.r);
            body=mix(body,vec3(.136,.134,.043),moss*.667);
            if(UV2.y>2.66){
                float rings=length(UV-vec2(.57,.44)+.023*(noise.bg-.5));
                body*=.843+.171*cos(rings*352.);
            }
        }
        vec2 shift=vec2(.00232,0.);
        float dx=texture(timber,UV+shift).g-texture(timber,UV-shift).g;
        float dy=texture(timber,UV+shift.yx).g-texture(timber,UV-shift.yx).g;
        vec3 tangent=normalize(cross(n,vec3(.112,.946,.391)));
        NORMAL=normalize(mat3(VIEW_MATRIX)*(n+(dx*tangent+dy*cross(n,tangent))*1.213));
        SPECULAR=.141+.12*wet;
        ROUGHNESS=.894-.231*wet;
        AO=.554+.395*light;
        AO_LIGHT_AFFECT=.29;
    }
    ALBEDO=mix(body,vec3(.58,.608,.613),snow);
    EMISSION=ALBEDO*(1.-km_weather.z)*.136;
}
