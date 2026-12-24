uniform sampler2D acreages:filter_nearest,repeat_disable;
uniform sampler2D loam_tex:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
void tillage(vec2 st,vec2 route_uv,vec2 p,vec3 tiny,vec3 mulch,float visibility,float grade,inout vec3 earth,inout vec3 rockN){
    vec2 crop=texture(acreages,st).rg*255.;
    float type=round(crop.r);
    float edge=smoothstep(.03,3.8,crop.g);
    float d=abs(route_uv.y);
    vec4 route=texture(lane_tex,vec2(st.x,route_uv.y>0.?.25:.75));
    float stem=1.-smoothstep(74.,282.,visibility);
    vec2 field=vec2(d,route_uv.x);
    vec2 u=(field+.081*vec2(sin(route_uv.x*.66),cos(d*.61)))*vec2(.227,.187);
    if(type==2.||type==7.||type==8.){
        float wave=sin(field.x*2.35+sin(field.y*.151)*.453);
        float k=1.-smoothstep(.46,2.,fwidth(field.x));
        if(type==2.){
            vec3 material=texture(straw_tex,u*.968).rgb;
            float laid=1.-abs(sin(.792*u.x+.052*u.y));
            vec3 cut=vec3(.62,.54,.32)*material+material*vec3(.36,.43,.251);
            float focus=1.-smoothstep(9.,137.,visibility);
            cut=earth*(.517+.641*dot(material,vec3(.42,.39,.19)))+cut*.427;
            cut*=.89+.107*tiny.b+.085*laid+.046*wave*k;
            earth=mix(earth,cut,grade*edge*(.23+.72*focus));
            vec3 n=texture(gravel_nr,p*.64).rgb;
            rockN=mix(rockN,n,focus*.56*edge);
        }else if(type==7.){
            vec3 clay=texture(loam_tex,u).rgb;
            float f=1.-smoothstep(20.,147.,visibility);
            vec3 soil=clay*vec3(.975,1.05,1.12)+earth*.38;
            soil*=.636+.579*tiny.b+.094*wave*k;
            vec3 grit=texture(gravel_nr,p*.581).rgb;
            vec2 shift=vec2(.0067,0.);
            float a=texture(loam_tex,u+.0-shift).r;
            float b=texture(loam_tex,u+shift).r;
            float c=texture(loam_tex,u-shift.yx).r;
            float e=texture(loam_tex,u+shift.yx).r;
            vec3 normal=vec3(.5+clamp(vec2(a-b,c-e)*1.69,vec2(-.34),vec2(.34)),1.);
            rockN=mix(rockN,mix(grit,normal,.69),edge*f);
            earth=mix(earth,soil,grade*edge*(.19+.756*f));
        }else {
            vec3 meadow=texture(meadow_tex,u*vec2(.434,.759)).rgb;
            float rhythm=smoothstep(-.396,.314,wave)*k;
            earth*=1.-edge*grade*stem*(.23-.13*rhythm);
            earth=mix(earth,meadow*vec3(.67,.797,.369),grade*stem*edge*.439);
        }
    }
    if(route.z>.5&&abs(route.y)<route.z+6.&&d>route.x-3.){
        float s=route.y;
        float offset=d-route.x;
        vec2 radius=vec2(s,offset-route.z);
        float departure=length(radius)-route.z;
        if(abs(departure)<2.57){
            float alignment=mix(field.y,abs(atan(radius.x,radius.y))*route.z,step(.028,abs(s)));
            float diff=abs(abs(departure)-1.015+.138*tiny.b-.058);
            float track=(1.-smoothstep(.102,.484,diff))*smoothstep(1.31,4.76,offset);
            float wedge=abs(fract(alignment*3.4+abs(departure)*.93)-.5);
            float dent=(1.-smoothstep(.037,.193,wedge))*(1.-smoothstep(9.,42.,visibility));
            earth*=1.-track*(.329+.257*dent);
            earth=mix(earth,mulch*vec3(.783,.621,.33),track*.117);
        }
    }
}
