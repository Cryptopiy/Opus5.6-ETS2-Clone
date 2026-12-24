shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx,cull_disabled;
global uniform vec4 km_weather;
uniform sampler2D noise_tex:repeat_enable,filter_linear_mipmap;
uniform sampler2D rust_tex:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D steel_tex:source_color,repeat_enable,filter_linear_mipmap;
instance uniform vec4 register_colour:instance_index(11)=vec4(.023,.055,.092,.38);
varying vec3 local;
varying vec3 local_face;
void vertex(){
    local=VERTEX;
    local_face=NORMAL;
}
float joint(float p,float thick) {
    float a=abs(fract(p+.5)-.5);
    float cover=max(.00001,fwidth(p));
    return (1.-smoothstep(thick*.18,thick+.64*cover,a))*min(1.,thick/cover);
}
void fragment(){
    vec3 n=normalize(local_face);
    vec3 base=pow(COLOR.rgb,vec3(2.2));
    float wear=register_colour.a;
    bool hull=COLOR.b>COLOR.r*1.35 && COLOR.b>.24 && COLOR.b<.401 && local.y<13.;
    if(hull)base=register_colour.rgb;
    bool zinc=base.g>.42;
    vec2 side=abs(n.x)>abs(n.z)?local.zy:local.xy;
    vec2 p=abs(n.y)>.75?local.xz:side;
    vec3 wide=texture(noise_tex,p/17.).rgb;
    vec3 micro=texture(noise_tex,p*1.71).rgb;
    vec3 roll=texture(steel_tex,p/4.83).rgb;
    vec3 patina=texture(rust_tex,p*.29).rgb;
    vec2 plate=p/vec2(4.44,2.13)+vec2(.17,.24);
    float weldx=joint(plate.x,.009);
    float weldy=joint(plate.y,.013);
    float bead=max(weldx,weldy);
    float sea=1.-smoothstep(.17,1.98,local.y+.35*wide.b);
    float damp=mix(km_weather.x,1.,sea);
    vec3 drag=texture(noise_tex,p*vec2(.86,.053)).rgb;
    vec3 fine=texture(noise_tex,p*vec2(2.15,.22)).rgb;
    float line=smoothstep(.55,.78,.56*drag.r+.21*drag.g+.27*micro.b+.13*(wide.r-.49));
    float leak=smoothstep(.46,.79,drag.g*.63+fine.g*.29+.06*wide.r+.04*micro.r);
    float ox=clamp(wear*(.88*line+.53*leak+.43*bead*micro.g+.53*sea*.75*wide.g),.0,.83);
    float soot=(.81+.16*wide.b+.14*micro.b)*(.75+.88*dot(roll,vec3(.333)));
    vec3 body=base*soot*(1.-.33*bead)*(.69+.39*wide.r);
    vec3 mud=mix(patina*vec3(.78,.64,.59),vec3(.17,.067,.024),.34);
    body=mix(body,mud,ox*(zinc?.64:1.));
    vec3 salts=vec3(.44,.49,.45)*(.23+.39*micro.g);
    body=mix(body,salts,sea*wear*smoothstep(.24,.73,fine.g+.25*(micro.b-.5)));
    vec3 tangent=normalize(abs(NORMAL.y)<.82?cross(NORMAL,vec3(0.,1.,0.)):cross(NORMAL,vec3(1.,0.,0.)));
    NORMAL=normalize(NORMAL+.044*((micro.b-.5)*tangent+(micro.g-.5)*cross(NORMAL,tangent)));
    ALBEDO=max(body*(1.-.32*damp),vec3(.003));
    METALLIC=mix(zinc?.11:.32,.02,ox);
    ROUGHNESS=clamp(.56+.36*ox+.17*(micro.g+wide.g-1.)-.21*damp,.17,.97);
    SPECULAR=.33+.13*damp;
}
