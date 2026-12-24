shader_type spatial;
uniform sampler2D skin:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D relief:hint_normal,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float snow;
uniform float wet;
uniform bool leaf=false;
varying vec3 wn;
varying vec3 tint;
varying float shade;
void vertex(){
 wn=normalize((MODEL_MATRIX*vec4(NORMAL,0.)).xyz);
 tint=INSTANCE_CUSTOM.rgb;shade=INSTANCE_CUSTOM.a;
 if(leaf&&snow>.5)VERTEX*=.0;
}
void fragment(){
 vec4 t=texture(skin,UV);
 if(leaf){ALPHA=t.a;ALPHA_SCISSOR_THRESHOLD=.42;BACKLIGHT=t.rgb*.4;}
 float l=dot(t.rgb,vec3(.3,.6,.1));
 vec3 c=mix(t.rgb,vec3(l),leaf?0.:shade)*tint;
 if(!leaf)c*=2.5;
 float moss=leaf?0.:smoothstep(.45,.85,wn.y+l*.9-.25);
 c=mix(c,vec3(.075,.095,.030)*(.5+l*2.2),moss*.6);
 float cover=snow*smoothstep(.35,.65,wn.y+l*.5-.1);
 ALBEDO=mix(c*(1.-wet*(leaf?.25:.34)),vec3(.79,.83,.90),cover);
 NORMAL_MAP=texture(relief,UV).rgb;
 ROUGHNESS=mix(.90,leaf?.6:.62,wet*(1.-moss*.6));
 SPECULAR=mix(.2,.24,wet);
}
