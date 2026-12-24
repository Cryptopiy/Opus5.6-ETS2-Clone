shader_type spatial;
// Кровля. UV.x метры вдоль конька, UV.y номер ряда + доля (0 верх, 1 нижняя кромка). COLOR.r доля ската 0 конёк 1 свес, COLOR.g семя, COLOR.a 0 торец ряда
#include "res://house_common.gdshaderinc"
uniform sampler2D grain:source_color,filter_linear_mipmap_anisotropic,repeat_enable;
uniform float width=.25;
uniform float course=.24;
uniform float wave=0.;    // волна желобчатой черепицы
uniform float shake=0.;     // дранка: разная ширина, волокно
uniform vec3 c0:source_color;
uniform vec3 c1:source_color;
uniform vec3 c2:source_color;
uniform vec3 c3:source_color;
uniform float moss=.6;
uniform float wet;
uniform float snow;
varying float own;
void vertex(){vec3 o=MODEL_MATRIX[3].xyz;own=fract(o.x*.137+o.z*.061);}
void fragment(){
 float row=floor(UV.y),fy=UV.y-row;
 float seed=floor(COLOR.g*255.);
 float rh=th(vec2(row,seed+1.));
 float x=UV.x/width+.5*mod(row,2.)*(1.-wave)+(rh-.5)*mix(.16,1.,shake)*(1.-wave)+40.;
 // неровная ширина плиток
 float c=floor(x);
 float j0=(th(vec2(c,row+seed))-.5)*mix(.10,.62,shake)*(1.-wave),j1=(th(vec2(c+1.,row+seed))-.5)*mix(.10,.62,shake)*(1.-wave);
 float f=x-c;
 if(f<j0){c-=1.;j1=j0;j0=(th(vec2(c,row+seed))-.5)*mix(.10,.62,shake)*(1.-wave);f=x-c;}
 else if(f>1.+j1){c+=1.;j0=j1;j1=(th(vec2(c+1.,row+seed))-.5)*mix(.10,.62,shake)*(1.-wave);f=x-c;}
 float wd=1.+j1-j0;float fx=(f-j0)/wd;
 float r1=th(vec2(c*1.7+3.,row*2.3+seed)),r2=th(vec2(c*3.1+11.,row*1.3+seed)),r3=th(vec2(c+.5,row*5.1+seed));
 vec3 col=mix(mix(c0,c1,smoothstep(.15,.6,r1)),mix(c2,c3,r3),step(.62,r2));
 vec2 g0=vec2(UV.x,UV.y*course);
 vec2 k=mix(vec2(1.25),vec2(3.1,.7),shake);
 vec3 t=textureGrad(grain,g0*k+vec2(r1,r2)*5.,dFdx(g0)*k,dFdy(g0)*k).rgb;
 float tl=lum(t);
 float px=fwidth(UV.x)/width,py=fwidth(UV.y);
 float far=clamp(max(px,py)*1.3,0.,1.);
 col*=mix(mix(.55,1.45,smoothstep(.05,.42,tl)),1.,far*.7)*mix(.80,1.18,r3);
 float big=fbm3(vec2(UV.x*.35,UV.y*course*.35)+seed),mid=fbm3(vec2(UV.x*1.4,UV.y*course*1.4)+seed*2.);
 col*=mix(.70,1.18,smoothstep(.25,.75,big))*mix(vec3(.84,.88,.93),vec3(1.10,1.,.90),own);
 // шов между плитками и тень под верхним рядом
 float e=min(fx,1.-fx)*wd*width;
 float jw=.004+.004*shake;
 float seam=(1.-smoothstep(jw,jw+.006+px*width*.7,e))*(1.-far)*(1.-wave*.6);
 float shade=mix(.34,1.,smoothstep(-.02,.17+.1*far,fy));
 float lip=smoothstep(.90,.985,fy)*(1.-far);
 col*=(1.-.82*seam);
 col=mix(col,col*1.28+.01,lip*.45);
 // вода стекает: вертикальные полосы
 float run=tn(vec2(UV.x*6.,UV.y*course*.4+seed))*.6+tn(vec2(UV.x*17.,UV.y*course*.7))*.4;
 col*=1.-.30*smoothstep(.5,.85,run);
 // лишайник и мох
 float spots=smoothstep(.66,.74,tn(g0*vec2(38.,34.)+seed)*.62+mid*.42);
 col=mix(col,mix(vec3(.42,.42,.36),vec3(.46,.33,.10),step(.72,r1)),spots*.42*moss*(1.-far*.5));
 float mo=smoothstep(.52,.80,mid*.62+big*.28+.13*seam+.10*(1.-fy)+.12*COLOR.r+.06*tl)*moss;
 vec3 green=mix(vec3(.045,.060,.014),vec3(.120,.125,.030),tn(g0*61.));
 col=mix(col,green,mo*.80);
 float gone=step(r2*r1,.0016);
 col*=mix(1.,.25,gone*(1.-far));
 col*=shade;
 col*=mix(.45,1.,step(.5,COLOR.a));
 float a=(fx-.5);
 vec2 n=vec2((r1-.5)*.13+sign(a)*smoothstep(.40,.5,abs(a))*.25*(1.-wave),(r2-.5)*.10+.05);
 n.x+=wave*(cos((f+.12)*6.2831)*.95+.35*smoothstep(.86,.97,f));
 n+=vec2(dFdx(tl)*0.,(tl-.25)*.35);
 n*=1.-far*.65;
 vec3 nn=bumped(NORMAL,VERTEX,vec2(UV.x,UV.y*course),n);
 vec3 up=(INV_VIEW_MATRIX*vec4(nn,0.)).xyz;
 float cover=snow*smoothstep(.12,.42,up.y+.25*mid-.1);
 col*=mix(1.,.50,wet*.85);
 ALBEDO=mix(col,vec3(.80,.85,.92),cover);
 NORMAL=normalize(mix(nn,NORMAL,cover*.6));
 ROUGHNESS=mix(mix(.80,.92,mo),mix(.34,.75,mo),wet)*mix(1.,.92,cover);
 SPECULAR=.35;
 AO=mix(shade,1.,.35)*(1.-seam*.6);
 AO_LIGHT_AFFECT=.35;
}
