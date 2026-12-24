shader_type spatial;
render_mode cull_disabled,alpha_to_coverage;
// Волосы: вырез по альфе с мягким краем, блик вытянут поперёк прядей
uniform sampler2D paint:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D relief:filter_linear_mipmap_anisotropic;
uniform float wet=0.;
varying float ao;
varying vec3 strand;
void vertex(){ao=COLOR.r;}
void fragment(){
 vec4 c=texture(paint,UV);
 float far=clamp((-VERTEX.z-4.)/30.,0.,1.);
 ALPHA=c.a;
 ALPHA_SCISSOR_THRESHOLD=mix(.48,.26,far);
 ALPHA_ANTIALIASING_EDGE=mix(.34,.2,far);
 ALPHA_TEXTURE_COORDINATE=UV*vec2(2048.,1024.);
 ALBEDO=c.rgb*(1.-wet*.35)*mix(.62,1.,ao);
 strand=normalize(BINORMAL);
 vec2 n=texture(relief,UV).rg*2.-1.;
 NORMAL_MAP=vec3(n*.5+.5,1.);
 ROUGHNESS=mix(.55,.38,wet);
 SPECULAR=.35;
 AO=ao;AO_LIGHT_AFFECT=.35;
}
void light(){
 vec3 N=NORMAL,L=LIGHT,V=VIEW;
 float nl=dot(N,L);
 DIFFUSE_LIGHT+=clamp((nl+.28)/1.64,0.,1.)*ATTENUATION*LIGHT_COLOR/PI;
 vec3 T=strand;
 vec3 H=normalize(L+V);
 float th=dot(T,H),s=sqrt(max(0.,1.-th*th));
 float k=smoothstep(-.2,.5,nl)*ATTENUATION;
 SPECULAR_LIGHT+=k*LIGHT_COLOR*(pow(s,110.)*.010+ALBEDO*pow(s,22.)*.055);
}
