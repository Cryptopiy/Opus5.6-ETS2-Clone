shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
global uniform vec4 km_lamps;
instance uniform float alive:instance_index(4)=1.;
varying vec3 transverse;
varying vec3 upright;
void vertex(){
    vec3 top=vec3(.0,1.,.0);
    transverse=mat3(MODELVIEW_MATRIX)*vec3(1.,.0,.0);
    upright=mat3(MODELVIEW_MATRIX)*top;
}
void fragment(){
    // UV is measured across the aperture in radii. UV2 selects the light path
    // and the cutoff. The fine vertical facets filter out at a distance.
    float stage=UV2.x;
    float projector=1.-step(.5,stage);
    float refractor=step(1.5,stage);
    float bulb=step(2.5,stage);
    float radius=length(UV);
    vec2 width=fwidth(UV);
    vec2 count=vec2(10.5,2.4)+refractor*vec2(3.5,2.);
    vec2 res=1.-smoothstep(vec2(.26),vec2(.86),width*count);
    vec2 zone=fract(UV*count+.5)-.5;
    float cut=smoothstep(.316,.49,abs(zone.x))*res.x;
    vec2 facet=sin(TAU*zone)*res;
    float metal=clamp(1.-projector-.78*bulb,0.,1.);
    float rings=sin(radius*95.)*(1.-smoothstep(.006,.07,length(width)));
    vec2 slope=(.105*facet+vec2(.255,.117)*zone*res)*metal+UV*rings*.045;
    NORMAL=normalize(NORMAL+transverse*slope.x+upright*slope.y);
    vec3 spec=reflect(-VIEW,NORMAL);
    float h=dot(spec,upright);
    float central=exp(-6.3*radius*radius);
    float dark=1.-smoothstep(.746,1.012,radius);
    float glow=.216+.661*smoothstep(-.23,.383,h)+.09*(1.+rings);
    glow+=.52*pow(max(0.,1.-abs(h+.21)*2.1),5.);
    glow*=1.-metal*.65*cut;
    vec3 silver=pow(COLOR.rgb,vec3(2.2))*(.45+glow*.84);
    vec3 coating=mix(vec3(.091,.123,.136),vec3(.075,.054,.042),clamp(.5-h,.0,1.));
    vec3 iris=coating*(.346+.687*central+.342*glow);
    iris+=vec3(.201,.194,.151)*(.5+.5*rings)*pow(max(.0,1.-abs(radius-.749)*23.),2.);
    float edgeLight=exp(-34.*abs(h-.355))+.46*exp(-49.*abs(h+.361));
    iris+=vec3(.47,.619,.737)*edgeLight;
    ALBEDO=mix(silver,iris,projector);
    ROUGHNESS=.115+.064*cut+.021*rings-.036*projector;
    METALLIC=.76-.442*projector;
    SPECULAR=.63;
    CLEARCOAT=.69;
    CLEARCOAT_ROUGHNESS=.107;
    AO=.39+.61*COLOR.a;
    float on=km_lamps.w*alive;
    float heat=mix(on,max(.0,on-1.)*2.,UV2.y);
    float focus=mix(.627+glow*.693+central*2.113,.26+3.711*central,projector)*(1.-.232*cut);
    focus*=mix(.45+.55*dark,.665,refractor)+bulb*1.112;
    vec3 xenon=mix(vec3(1.,.888,.69),vec3(.831,.965,1.),projector);
    float angle=abs(dot(VIEW,normalize(cross(transverse,upright))));
    float silver_band=.46+.64*smoothstep(-.21,.161,h)+.284*edgeLight;
    float iris_ring=exp(-42.*abs(radius-.429));
    float cone=mix(.17,1.,smoothstep(.67,.996,angle));
    float catchment=mix(.886,1.26,glow)*(.66+.31*(1.-cut));
    float hot=focus*heat*mix(.78+.51*cone,.61+2.16*cone,projector);
    hot*=mix(.45+.93*catchment+.17*facet.x,1.,projector);
    float center=pow(max(.002,1.-radius*2.03),2.74);
    hot+=projector*heat*(center*(8.16+4.23*cone)+.46*iris_ring);
    float contact=step(.02,on)*(.012+.134*metal+projector*.027);
    EMISSION=xenon*hot+silver*metal*glow*(.087+contact)*silver_band+iris*(.224+contact+.31*iris_ring);
    EMISSION+=vec3(.379,.626,.76)*edgeLight*(.231+.279*heat);
}
