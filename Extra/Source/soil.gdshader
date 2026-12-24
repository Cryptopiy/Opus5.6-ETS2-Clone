shader_type spatial;
#include "res://tint.gdshaderinc"
uniform sampler2D turf:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D turf_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D duff:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D duff_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grit:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D grit_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D pale:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D pale_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D dark:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D dark_n:filter_linear_mipmap_anisotropic,repeat_enable;
uniform sampler2D field:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float snow;
uniform float wet;
varying vec3 wp;
varying vec3 wn;
void vertex(){
 // дно фьорда под водой не видно: стягиваем его в линию у берега, чтобы не красить
 if(UV.x>0.&&UV2.y>18.5&&VERTEX.y<-3.&&UV.y>5900.&&UV.y<10900.)VERTEX.x-=UV2.y-18.;
 wp=VERTEX;wn=NORMAL;
}
float lum(vec3 c){return dot(c,vec3(.3,.6,.1));}
void fragment(){
 vec2 xz=wp.xz;float s=UV.y;float r=UV2.y; // r: метры от края асфальта
 vec3 w=normalize(wn);
 vec2 ux=vec2(wp.z,-wp.y),uz=vec2(wp.x,-wp.y),uy=xz;
 float fj=smoothstep(5700.,6300.,s)*(1.-smoothstep(10600.,11300.,s));
 float bank=fj*step(UV.x,0.); // скальный берег слева от дороги у фьорда
 // на крутых склонах грунт кладём сбоку, иначе рисунок тянется полосами
 float kt=w.y>.905?1.:smoothstep(.56,.84,w.y+.12*(tn(vec2(wp.z,wp.y)*.6)-.5));
 vec2 top=xz;
 vec2 dx1=dFdx(xz),dy1=dFdy(xz),dx2,dy2,us;
 vec2 ax=dFdx(ux),ay=dFdy(ux),zx=dFdx(uz),zy=dFdy(uz);
 if(abs(w.x)>=abs(w.z)){us=ux;dx2=ax;dy2=ay;}else{us=uz;dx2=zx;dy2=zy;}
 #define GT(T,K,O) (kt>.99?textureGrad(T,top*K+O,dx1*K,dy1*K).rgb:mix(textureGrad(T,us*K+O,dx2*K,dy2*K).rgb,textureGrad(T,top*K+O,dx1*K,dy1*K).rgb,kt))
 float near=1.-smoothstep(60.,240.,length(VERTEX));
 xz.x-=bank*wp.y;
 float n1=tn(xz*.43),n2=tn(xz*1.9+5.);
 vec3 tint=meadow_tint(xz,s);
 vec3 t1=GT(turf,.41,0.);
 float tl=mix(1.,lum(t1)/.20,near);
 float t2=lum(GT(turf,.107,.37))/.244;
 float t3=lum(GT(turf,.033,.61))/.244;
 float hum=tn(xz*1.35)*.45+tn(xz*.52+9.)*.35+tn(xz*3.1+2.)*.20*near; // кочки и пучки
 vec3 ground=tint*clamp(pow(tl,1.35)*pow(t2,1.35)*mix(1.,t3,.6),.22,2.6)*mix(.66,1.26,hum);
 ground=mix(ground,ground*vec3(1.30,1.10,.74),smoothstep(.56,.80,tn(xz*.19+33.))*.55);
 // поля у Линденау: стерня, всходы, пашня
 float fm=smoothstep(16.,22.,abs(UV.x))*smoothstep(18000.,18500.,s)*(1.-smoothstep(22900.,23800.,s));
 fm=max(fm,smoothstep(70.,90.,abs(UV.x))*smoothstep(11000.,11600.,s)*(1.-smoothstep(17300.,17900.,s))*step(.42,tn(vec2(s*.0031,sign(UV.x)*3.))));
 float plot=floor(s/170.+sign(UV.x)*.37+floor(abs(UV.x)/210.)*.61);
 float kind=th(vec2(plot,floor(abs(UV.x)/210.)+sign(UV.x)));
 float rows=sin((UV.x+.6*sin(s*.004))*(kind>.5?4.2:2.3))*(1.-smoothstep(25.,110.,length(VERTEX)));
 vec3 straw=vec3(.34,.255,.115)*(.86+.16*rows),green=vec3(.092,.135,.036)*(.86+.2*rows),loam=vec3(.115,.078,.052)*(.8+.25*rows);
 vec3 crop=kind<.42?straw:(kind<.8?green:loam);
 crop*=.62+.75*lum(texture(field,xz*.16).rgb)/.22*.6+.25*n1;
 ground=mix(ground,crop,fm*.96);
 // лесная подстилка
 float woods=smoothstep(.25,.75,COLOR.r+.35*(n1-.5));
 vec3 needle=GT(duff,.33,0.);needle=mix(vec3(lum(needle)),needle,.6)*vec3(.62,.60,.47);
 needle=mix(needle,vec3(.055,.085,.022)*(.6+lum(t1)*4.)*mix(1.,.46,smoothstep(50.,190.,length(VERTEX))),max(smoothstep(.52,.80,tn(xz*.23+11.))*.75,(.45+.5*n1)*smoothstep(50.,190.,length(VERTEX))));
 ground=mix(ground,needle,woods);
 // обочина: гравий -> грязь -> трава
 float edge=r+(n1-.5)*1.1+(n2-.5)*.5;
 float shoulder=1.-smoothstep(.75,1.75,edge);
 float gm=lum(GT(grit,.135,.2))/.389,gl=lum(texture(grit,xz.yx*.041).rgb)/.389;
 vec3 g1=GT(grit,.62,0.)*pow(gm,1.5)*mix(1.,gl,.6);g1=mix(vec3(lum(g1)),g1,.65)*vec3(.60,.575,.53);
 g1*=.66+.5*n1;
 vec3 mud=vec3(.105,.082,.058)*(.6+1.5*lum(GT(duff,.52,0.))/.2*.5);
 ground=mix(ground,mud,(1.-smoothstep(1.5,2.9,edge))*.72);
 ground=mix(ground,g1,shoulder);
 // скала

 vec3 tw=pow(abs(w),vec3(4.));tw/=tw.x+tw.y+tw.z;
 vec2 ru=tw.x>tw.z?ux:uz;
 #define TRI(T,K) (texture(T,ux*K).rgb*tw.x+texture(T,uz*K).rgb*tw.z+texture(T,uy*K).rgb*tw.y)
 vec3 pl=TRI(pale,.115)*(.35+1.2*TRI(pale,.029).g)*vec3(.80,.79,.77);
 vec3 dk=TRI(dark,.135)*(.30+1.9*TRI(dark,.034).g)*vec3(.72,.76,.76);
 vec3 rock=mix(pl,dk,fj);
 float rn1=tn(xz*.037)*.6+tn(xz*.11+4.)*.4;
 float rk=smoothstep(.30,.46,1.-w.y+(lum(texture(pale,ru*.06).rgb)-.5)*.30+UV2.x*.26-.10*woods+(rn1-.5)*.34+.15*bank);
 rk*=smoothstep(1.2,3.,r+bank*(n1-.5)*2.);
 float ledge=smoothstep(.62,.86,w.y+.4*(tn(ru*.5)-.5))*(1.-fj*.2);
 float moss=bank*smoothstep(.46,.72,tn(ru*.33)*.5+tn(ru*1.1+3.)*.3+w.y*.30);
 vec3 col=mix(ground,mix(rock,ground*.9,max(ledge*.55,moss*.8)),rk);
 // рельеф
 vec3 nm=mix(GT(turf_n,.41,0.),GT(duff_n,.33,0.),woods);
 nm=mix(nm,GT(grit_n,.62,0.),shoulder)*2.-1.;
 vec3 nx=(mix(texture(pale_n,ux*.115).xyz,texture(dark_n,ux*.135).xyz,fj)+.9*mix(texture(pale_n,ux*.029).xyz,texture(dark_n,ux*.034).xyz,fj))*2.-1.9;
 vec3 nz=(mix(texture(pale_n,uz*.115).xyz,texture(dark_n,uz*.135).xyz,fj)+.9*mix(texture(pale_n,uz*.029).xyz,texture(dark_n,uz*.034).xyz,fj))*2.-1.9;
 vec3 gn=normalize(w+mix(abs(w.x)>=abs(w.z)?vec3(0.,nm.y,nm.x):vec3(nm.x,nm.y,0.),vec3(nm.x,0.,-nm.y),kt)*(.55+.35*shoulder)*near);
 vec3 rn=normalize(w+(vec3(0.,nx.y,nx.x)*(tw.x+tw.y*.5)+vec3(nz.x,nz.y,0.)*(tw.z+tw.y*.5))*.95);
 vec3 N=normalize(mix(gn,rn,rk));
 float cover=snow*smoothstep(.34,.72,w.y+(lum(t1)-.24)*.6+.2*rk*(N.y-w.y))*smoothstep(.15,1.6,r+.8*n1);
 vec3 sn=vec3(.79,.83,.90)*(.93+.1*n2);
 ALBEDO=mix(col*(1.-wet*mix(.34,.5,rk)),sn,cover);
 NORMAL=normalize((VIEW_MATRIX*vec4(mix(N,normalize(w+vec3(n2-.5,0.,n1-.5)*.18),cover),0.)).xyz);
 ROUGHNESS=mix(mix(.95,.84,rk)-wet*(.12+.20*rk+.2*shoulder),.62,cover);
 SPECULAR=mix(.16,.20,wet*rk);
 AO=mix(1.,.62,woods*(1.-rk)*.8);
 AO_LIGHT_AFFECT=.25;
}
