shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
void fragment(){
    vec3 n=normalize(NORMAL);
    vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
    vec3 a=cross(dy,n),b=cross(n,dx);
    float m=dot(dx,a);
    float turn=UV.x*3.+UV.y*24.;
    float ang=6.2831853*turn;
    float lay=.5+.5*cos(ang);
    float thread=cos(ang*4.+UV.x*18.849556+UV.y*23.);
    vec3 noise=texture(noise_tex,UV*vec2(.421,2.38)).rgb;
    float filter_f=1.-smoothstep(.15,.698,max(fwidth(UV.y)*24.,fwidth(UV.x)*3.));
    float form=0.16+lay*.716+thread*.089+noise.b*.211;
    float yarn=mix(.55,form,filter_f);
    float wet=km_weather.x;
    vec3 rgb=pow(max(COLOR.rgb,vec3(0)),vec3(2.17));
    ALBEDO=rgb*(.384+.77*yarn+.382*noise.r)*(1.-wet*.24);
    ROUGHNESS=.836-.29*wet;
    float norm=.0041*sign(m)/max(.000001,abs(m));
    vec3 bump=(a*dFdx(form)+b*dFdy(form))*norm;
    NORMAL=normalize(n-bump*filter_f*min(1.,.803/max(.02,length(bump))));
    EMISSION=ALBEDO*(1.-km_weather.z)*.083;
}
