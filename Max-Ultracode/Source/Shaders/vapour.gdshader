shader_type spatial;
render_mode cull_back,unshaded,depth_draw_never,shadows_disabled,fog_disabled;
global uniform vec4 km_motion;
global uniform vec4 km_sun;
uniform vec4 atmosphere;
uniform sampler2D cloud_noise : filter_linear_mipmap,repeat_enable;
varying vec3 world_p;
varying float life;
void vertex(){
    float delay=UV.x/216.;
    float t=UV.x/9800.;
    float twin=UV.y;
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float along=p.x*.47+p.z*.173;
    vec2 k=vec2(along*.0018,.171+km_motion.x*.0012);
    float mixnoise=textureLod(cloud_noise,k,2.).r*2.-1.;
    float stretch=mix(.99,1.31,sin(.065*along+twin)*.5+.5);
    float spread=1.84+pow(t,.875)*52.1;
    VERTEX.xy+=(spread*stretch-1.)*NORMAL.xy;
    VERTEX.x+=t*(mixnoise*41.+9.1*sin(along*.0024)-211.)*km_motion.y;
    VERTEX.y+=t*(-94.+mixnoise*19.+11.*sin(twin+.006*along));
    world_p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    life=smoothstep(.03,.584,delay)*(1.-smoothstep(.121,1.,t));
}
void fragment(){
    vec3 p=world_p+vec3(-2.9,0.,.31)*km_motion.x*km_motion.y;
    float noise=texture(cloud_noise,vec2(p.x-.36*p.y,p.z+.516*p.y)*.00196).g;
    float grain=texture(cloud_noise,p.zx*.0143).r;
    float mixnoise=smoothstep(.17,.76,.61*noise+.39*grain);
    float rim=max(.018,dot(VIEW,NORMAL));
    float range=length(VERTEX);
    vec3 color=mix(vec3(1.054,1.161,1.24),vec3(1.62,1.04,.609),atmosphere.y);
    ALBEDO=color*(.89+.329*mixnoise)*(1.-.946*atmosphere.z);
    ALPHA=rim*life*(.276+.42*mixnoise)*atmosphere.x*(1.-smoothstep(8240.,13151.,range));
}
