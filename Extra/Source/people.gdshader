shader_type spatial;
render_mode cull_disabled;
// Люди. COLOR: r затенение, g вид ткани/8 (0 кожа 1 ткань 2 волосы 3 кожа обуви 4 пластик 5 глаз 6 металл 7 вязка 8 джинса), b номер перекраски/4
uniform sampler2D paint:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D relief:filter_linear_mipmap_anisotropic; // rg нормаль, b световозврат, a шероховатость
uniform sampler2D weave:filter_linear_mipmap_anisotropic,repeat_enable; // r полотно g вязка b саржа a поры
uniform float wet=0.;
uniform float snow=0.;
instance uniform vec4 dye1:source_color=vec4(1.,1.,1.,0.);
instance uniform vec4 dye2:source_color=vec4(1.,1.,1.,0.);
varying float kind;
varying flat float slot;
varying vec3 surf; // кожа, лента, ткань
void vertex(){kind=COLOR.g*8.;slot=floor(COLOR.b*4.+.5);}
float is(float k){return step(abs(kind-k),.5);}
void fragment(){
 vec3 c=texture(paint,UV).rgb;
 vec4 r=texture(relief,UV);
 float ao=COLOR.r;
 vec4 d=slot<1.5?dye1:dye2;
 if(slot>.5&&slot<2.5&&d.a>0.){float l=dot(c,vec3(.3,.59,.11));c=mix(c,d.rgb*(l*2.6+.04),d.a);}
 vec2 q=UV*vec2(46.,23.);
 vec4 w=texture(weave,q);
 float cloth=is(1.),knit=is(7.),denim=is(8.),skin=is(0.);
 vec4 pick=vec4(cloth,knit,denim,skin*.55);
 float near=clamp(1.-(-VERTEX.z-1.2)/4.5,0.,1.);
 float h=dot(w,pick);
 vec2 e=vec2(1./512.,0.);
 vec2 g=vec2(dot(texture(weave,q+e.xy)-w,pick),dot(texture(weave,q+e.yx)-w,pick))*near;
 vec2 n=r.rg*2.-1.;
 n-=g*vec2(1.,1.)*(.42*cloth+.8*knit+.5*denim+.28*skin);
 vec3 t=vec3(n,sqrt(max(.04,1.-dot(n,n))));
 NORMAL_MAP=vec3(n*.5+.5,1.);
 float any=cloth+knit+denim;
 c*=mix(1.,.80+.40*h/max(dot(pick,vec4(1.)),.5),near*any*.8);
 float rough=r.a;
 float refl=r.b;
 float damp=wet*(1.-skin*.7)*(1.-is(5.));
 c*=1.-damp*.38*(any+.4*is(3.));
 rough=mix(rough,rough*mix(.62,.8,any),damp);
 c=mix(c,vec3(.82,.85,.9),snow*smoothstep(.55,.85,(INV_VIEW_MATRIX*vec4(NORMAL,0.)).y)*.55*(1.-skin)*(1.-is(5.)));
 ALBEDO=c;
 ROUGHNESS=clamp(rough,.06,1.);
 METALLIC=is(6.)*.8;
 SPECULAR=mix(.42,.18,any*(1.-damp));
 AO=ao;AO_LIGHT_AFFECT=.25;
 surf=vec3(skin,refl,any);
}
void light(){
 vec3 L=LIGHT,V=VIEW,N=NORMAL;
 float skin=surf.r,refl=surf.g,cloth=surf.b;
 float nl=dot(N,L),nv=max(dot(N,V),.001);
 // кожа: свет заходит за край тени и краснеет
 vec3 wr=skin*vec3(.24,.11,.07)+cloth*.06;
 vec3 df=clamp((nl+wr)/((1.+wr)*(1.+wr)),0.,1.);
 DIFFUSE_LIGHT+=df*ATTENUATION*LIGHT_COLOR/PI;
 vec3 H=normalize(L+V);
 float nh=max(dot(N,H),0.),lh=max(dot(L,H),0.),a=max(ROUGHNESS*ROUGHNESS,.003),a2=a*a;
 float D=a2/(PI*pow(nh*nh*(a2-1.)+1.,2.));
 float n1=max(nl,0.),k=(ROUGHNESS+1.)*(ROUGHNESS+1.)*.125;
 float G=1./((n1*(1.-k)+k)*(nv*(1.-k)+k)*4.);
 float F=.04+.96*pow(1.-lh,5.);
 float sheen=cloth*pow(1.-nv,3.5)*.05;
 SPECULAR_LIGHT+=(min(D*G*F,40.)+sheen)*n1*ATTENUATION*LIGHT_COLOR*SPECULAR_AMOUNT;
 // лента возвращает свет фар к глазу
 SPECULAR_LIGHT+=refl*ATTENUATION*LIGHT_COLOR*(pow(max(dot(L,V),0.),90.)*2.4+pow(max(dot(L,V),0.),9.)*.10)*step(0.,nl);
}
