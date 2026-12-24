shader_type spatial;
render_mode cull_disabled,diffuse_burley;
// Driver's airbag. The shapes of the cloth were solved beforehand by Tools/claude/airbagcloth.py: the
// bag springs out of the hub, empties and hangs limp over the wheel. Every column of the two
// textures is one point of the cloth, every row one moment.
uniform sampler2D shape : filter_nearest,repeat_disable;
uniform sampler2D facing : filter_nearest,repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic,repeat_enable;
uniform float pose=0.;
uniform float age=0.;
uniform float limp=0.;
varying vec3 sheet;
varying float open;
void vertex(){
    int i=int(UV2.x+.5),k=int(pose),last=textureSize(shape,0).y-1;float f=pose-float(k);
    vec4 a=texelFetch(shape,ivec2(i,min(k,last)),0),b=texelFetch(shape,ivec2(i,min(k+1,last)),0);
    vec3 n=texelFetch(facing,ivec2(i,min(k,last)),0).xyz,m=texelFetch(facing,ivec2(i,min(k+1,last)),0).xyz;
    VERTEX=mix(a.xyz,b.xyz,f);open=mix(a.w,b.w,f);
    // Taut cloth hums while the gas rushes out.
    n=normalize(mix(n,m,f)*2.-1.+vec3(0.,0.,1e-4));
    VERTEX+=n*(1.-smoothstep(.02,.22,age))*.004*sin(age*190.+UV.x*9.+UV.y*7.);
    NORMAL=n;sheet=vec3(UV,UV2.y);
}
float height(vec2 p){
    // Soft wrinkles of thick cloth and the creases of the packing. Smooth functions: the slope of a
    // picture jumps from texel to texel and turns the cloth into a mosaic.
    float a=sin(dot(p,vec2(10.6,3.7))+1.7*sin(p.y*6.1+.4)),b=sin(dot(p,vec2(-4.9,12.7))+1.5*sin(p.x*7.3+2.)),c=sin(dot(p,vec2(21.,-16.))+1.3*sin(p.x*11.+p.y*9.));
    vec2 q=abs(fract(p*2.6+.5)-.5)/2.6;
    return (.0075*a+.0062*b+.0020*c)*mix(.25,1.,limp)+.0016*(exp(-q.x*80.)+exp(-q.y*80.));
}
void fragment(){
    vec2 p=sheet.xy;float r=length(p),e=.006;
    float h=height(p),hu=(height(p+vec2(e,0.))-h)/e,hv=(height(p+vec2(0.,e))-h)/e;
    vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);vec2 sx=dFdx(p),sy=dFdy(p);
    float det=sx.x*sy.y-sy.x*sx.y;det=abs(det)<1e-9?1e-9:det;
    vec3 u=normalize((dx*sy.y-dy*sx.y)/det+1e-6),v=normalize((dy*sx.x-dx*sy.x)/det+1e-6);
    vec3 slope=u*hu+v*hv;
    slope*=min(1.,.5/max(length(slope),1e-4));
    NORMAL=normalize(NORMAL-slope);
    vec3 n=textureLod(noise_tex,p*.7+.4,4.).rgb;
    float px=fwidth(p.x)+fwidth(p.y);
    float weave=(sin(p.x*1900.)*sin(p.y*1900.))*(1.-smoothstep(.0006,.0022,px));
    // Double seam round the rim, the stitched ring of the tether and the line of its patch.
    float seam=0.;
    for(int i=0;i<2;i++)seam=max(seam,1.-smoothstep(.0028,.0028+px*1.2,abs(r-(.945+.028*float(i)))));
    float ring=1.-smoothstep(.0030,.0030+px*1.2,abs(r-.315));
    float dash=step(.4,fract(atan(p.y,p.x)*46.));
    seam=max(seam*step(.4,fract(atan(p.y,p.x)*140.)),ring*dash);
    vec3 cloth=vec3(.40,.402,.39)*(.93+.12*n.g)*(1.+.05*weave);
    cloth*=1.-.40*seam*(1.-smoothstep(.004,.02,px));
    // Soot round the vents and at the hub.
    float vent=min(length(p-vec2(-.42,.38)),length(p-vec2(.42,.38)));
    float back=step(.75,sheet.z);
    cloth*=1.-back*(.50*(1.-smoothstep(.040,.050,vent))+.22*smoothstep(.24,.05,vent));
    cloth*=1.-.24*smoothstep(.30,.10,r+.10*(n.b-.5));
    ALBEDO=cloth*mix(1.,.42+.58*open,.85);
    ROUGHNESS=.86;SPECULAR=.22;AO=open;AO_LIGHT_AFFECT=.55;
    BACKLIGHT=vec3(.085,.085,.08);
}
