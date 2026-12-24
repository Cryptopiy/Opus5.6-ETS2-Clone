// Road surface of the Claude stage: aggregate, repairs, sealed and fatigue cracks, worn paint,
// wheel ruts, water film with Fresnel reflections and rain rings. Coordinates: x across, s along.
import {pic} from './flora.js'
const varying='varying vec2 coord; varying vec3 localP;'
export const pavementUniforms=()=>({asphT:{value:pic('asphalt')},asphN:{value:pic('asphalt_n',false)},wornT:{value:pic('worn')}})
export const pavementCode={
'#include <common>':`#include <common>
 ${varying}
 uniform float wet,nightVal,snow,lampGlow,rainAmt,mirrorOn,clockTime;
 uniform sampler2D asphT,asphN,wornT,reflection;
 uniform mat4 projectionR;
 float wetL,puddle,gLum;vec3 geoN;
 float stroke(float d,float w){float f=max(fwidth(d),.004);return (1.-smoothstep(w-f*.6,w+f*.6,abs(d)))*min(1.,w*2.4/f+.15);}
 float hs(vec2 p){p=fract(p*vec2(.1031,.1137));p+=dot(p,p.yx+33.33);return fract((p.x+p.y)*p.x*7.13);}
 float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hs(i),hs(i+vec2(1,0)),f.x),mix(hs(i+vec2(0,1)),hs(i+vec2(1,1)),f.x),f.y);}
 float fbm(vec2 p){return vn(p)*.52+vn(p*2.17+7.)*.27+vn(p*4.9+3.)*.14+vn(p*10.3)*.07;}
 // Distance to the nearest Voronoi edge: polygonal fatigue cracking.
 float cells(vec2 p){vec2 n=floor(p),f=fract(p),mr=vec2(0.);float md=8.;
 for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){vec2 g=vec2(i,j),o=vec2(hs(n+g),hs(n+g+57.)),r=g+o-f;float d=dot(r,r);if(d<md){md=d;mr=r;}}
 md=8.;for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){vec2 g=vec2(i,j),o=vec2(hs(n+g),hs(n+g+57.)),r=g+o-f;if(dot(mr-r,mr-r)>.0001)md=min(md,dot(.5*(mr+r),normalize(r-mr)));}
 return md;}
 `,
'#include <map_fragment>':`
 vec2 q=coord;float x=abs(q.x),z=q.y,dist=length(vViewPosition),sg=sign(q.x);
 float hw=smoothstep(11825.,12000.,z)*(1.-smoothstep(18000.,18175.,z));
 float vill=smoothstep(18040.,18200.,z)*(1.-smoothstep(23800.,23960.,z));
 float fjord=smoothstep(5990.,6010.,z)*(1.-smoothstep(11800.,11830.,z)),quay=smoothstep(23960.,24100.,z);
 float lane=mix(1.9-.22*vill,6.45,hw),near=1.-smoothstep(22.,95.,dist);
 float inTube=smoothstep(2050.,2070.,z)*(1.-smoothstep(2410.,2430.,z))+smoothstep(9270.,9290.,z)*(1.-smoothstep(9650.,9670.,z));
 wetL=wet*(1.-inTube*.9);
 float big=fbm(q*vec2(.13,.021)),mid=fbm(q*vec2(.43,.11)+11.),fine=vn(q*vec2(2.3,.8));
 vec3 a0=texture2D(asphT,q*.41).rgb,a1=texture2D(asphT,mat2(.83,.56,-.56,.83)*q*.137+.31).rgb;
 vec3 agg=mix(a0,a1,.34);agg=mix(vec3(dot(agg,vec3(.30,.55,.15))),agg,.22)*vec3(.855,.870,.885);gLum=dot(agg,vec3(.333));
 // Resurfaced stretches change tone; repairs are rectangular, darker and sealed.
 float era=step(.5,hs(vec2(floor(z/310.),3.)))*.16+.10*hs(vec2(floor(z/310.),9.));
 vec3 col=agg*mix(vec3(1.10,1.09,1.06),vec3(.86,.86,.88),era*2.6+.35*big);
 float track=abs(abs(x-lane)-.94);if(hw>.01)track=min(track,abs(abs(x-2.7)-.94)+1.-hw);
 float rut=exp(-track*track*4.4);
 col*=mix(1.05,.80,rut*(.45+.55*mid));
 col*=1.-.15*exp(-pow((x-lane)*1.55,2.))*(.4+big);
 col*=.80+.42*mid;
 float edgeD=(4.5+6.*hw-.75*vill)-x;col=mix(col,vec3(.165,.155,.135)*(.6+gLum*2.),(1.-smoothstep(.0,.42,edgeD+fine*.30-.1))*.55);
 float cut=0.,fresh=0.;
 {float cz=27.,id=floor(z/cz),h1=hs(vec2(id,sg*3.+11.)),h2=hs(vec2(id,sg*7.+5.));if(h1>.70){vec2 c=vec2(lane+(h2-.5)*2.1,(id+.2+.6*hs(vec2(id,21.)))*cz),e=vec2(.55+1.1*h2,.9+3.8*hs(vec2(id,31.)));
  vec2 d=abs(vec2(x+.05*sin(z*3.1),z+.05*sin(x*5.))-c)-e;float m=max(d.x,d.y);fresh=1.-smoothstep(-.01,.01+fwidth(m),m);cut=stroke(m,.012+.022*fine)*near*smoothstep(.25,.6,fine+.2);}}
 col=mix(col,agg*vec3(.60,.60,.63),fresh*.8);col=mix(col,vec3(.026),cut*.7);
 // Fatigue cracking in the wheel paths, long joint cracks, thermal cracks across the lane.
 float dm=smoothstep(.70,.86,fbm(q*vec2(.21,.047)+31.)+.07*rut)*(1.-fresh)*(1.-.75*hw);
 vec2 wq=q+vec2(vn(q*3.1),vn(q*3.1+9.))*.17;
 float ck=0.;if(dist<60.&&dm>.01){float c0=cells(wq*vec2(4.6,3.7)),w=.004+.030*vn(q*1.7);ck=(1.-smoothstep(w,w+.020+fwidth(c0)*1.2,c0))*dm*(1.-smoothstep(25.,60.,dist))*.75;}
 float jn=x-lane-1.40+.05*sin(z*.81)+.08*sin(z*1.71)+.02*sin(z*7.7)+.05*fine;
 float seal=stroke(jn,.017)*smoothstep(.62,.80,fbm(vec2(z*.013+sg*9.,4.))+.10*mid);
 float tz=mod(z+2.4*fbm(vec2(x*.9,floor(z/19.)*7.))+hs(vec2(floor(z/19.),2.))*9.,19.)-9.5;float trans=stroke(tz,.013)*step(.80,hs(vec2(floor(z/19.),17.)))*(1.-hw*.7);
 float dark=clamp(ck*near*(.35+.65*vn(q*.9+5.))+seal*.9+trans*.8,0.,1.);col=mix(col,vec3(.024,.024,.025),dark*.80);
 vec3 wr=texture2D(wornT,q*vec2(.19,.16)).rgb;col=mix(col,wr*vec3(.62,.62,.64),dm*.34);
 // Markings worn by wheels and dust.
 float yel=fjord*(1.-smoothstep(.2,.4,x));
 float paint=stroke(x-(3.79+4.58*hw-.44*vill),.078);
 float dash=smoothstep(.0,.05,mod(z,12.))*(1.-smoothstep(3.95,4.0,mod(z,12.)));
 paint+=stroke(q.x,.066)*dash*(1.-hw)+hw*(stroke(x-.84,.07)+stroke(x-4.57,.076)*dash);
 float worn=smoothstep(.16,.46,gLum*.9+mid*.55+.18*fine-rut*.16);paint=clamp(paint,0.,1.)*(.32+.68*worn)*(1.-.75*dark)*(1.-fresh*.85);
 col=mix(col,mix(vec3(.66,.655,.62),vec3(.68,.46,.085),yel)*(.70+.5*gLum+.18*mid),paint);
 // Quay: rubber arcs from turning trailers.
 if(quay>.01){vec2 c=vec2(3.,floor(z/46.));float rr=length(vec2(q.x-14.*(hs(c)-.5),mod(z,46.)-23.*hs(c.yx+3.)))-(9.+9.*hs(c+5.));col*=1.-.42*quay*exp(-pow(abs(abs(rr)-.95)*4.,2.))*smoothstep(.35,.7,mid+.2);}
 float snowiness=snow*clamp((track*.53+smoothstep(lane+1.1,lane+2.,x)*.6)*(.4+gLum*5.),0.,1.);
 // Standing water gathers in the ruts, along the edge line and in low spots.
 float low=fbm(q*vec2(.24,.060)+3.),lvl=low+.19*rut*(.5+big)+.13*(1.-smoothstep(.2,1.5,edgeD))-.10*fresh-gLum*.30+.09*(fine-.5)+.10*(mid-.5)-.10*hw;
 puddle=smoothstep(.795,.850,lvl+.17*wetL)*smoothstep(.12,.6,wetL);
 float damp=smoothstep(-.12,.55,wetL*1.55-.5+lvl*.55)*step(.004,wetL);
 col*=mix(1.,.44,damp);col=mix(col,col*.62+vec3(.004,.005,.005),puddle);
 diffuseColor.rgb=mix(col,vec3(.68,.72,.75),snowiness);
 `,
'#include <color_fragment>':'',
'#include <roughnessmap_fragment>':'float roughnessFactor=mix(mix(.90-.12*rut-gLum*.1,.60,paint*.6),mix(.30,.095,puddle),damp);roughnessFactor=mix(roughnessFactor,.5,dark*(1.-wetL)*.6);roughnessFactor=mix(roughnessFactor,.85,snowiness);',
'#include <normal_fragment_maps>':`
 {geoN=normal;vec3 q0=dFdx(-vViewPosition),q1=dFdy(-vViewPosition);vec2 t0=dFdx(coord),t1=dFdy(coord);vec3 c1=cross(q1,normal),c0=cross(normal,q0);vec3 tx=c1*t0.x+c0*t1.x,ty=c1*t0.y+c0*t1.y;float dt=max(dot(tx,tx),dot(ty,ty));dt=dt==0.?0.:inversesqrt(dt);
 vec3 n1=texture2D(asphN,q*.41).rgb*2.-1.,n2=texture2D(asphN,mat2(.83,.56,-.56,.83)*q*.137+.31).rgb*2.-1.;vec2 g=(n1.xy+n2.xy*.6)*(.9-.5*fresh)*(1.-smoothstep(12.,60.,dist)*.8);
 g*=mix(1.,.30,damp);g*=1.-puddle*.97;
 if(rainAmt>.01&&dist<34.){vec2 rg=vec2(0.);for(int k=0;k<2;k++){vec2 rq=q*(1.6+float(k)*.7)+float(k)*3.7,id=floor(rq),f=fract(rq)-.5;float h=hs(id+float(k)*19.),t=fract(clockTime*1.35+h*7.);vec2 o=f-(vec2(hs(id+3.),hs(id+8.))-.5)*.5;float d=length(o),r=t*.42;rg+=normalize(o+1e-4)*sin((d-r)*62.)*exp(-pow((d-r)*21.,2.))*(1.-t);}g+=rg*rainAmt*(.25+.9*puddle)*wetL*(1.-dist/34.);}
 normal=normalize(normal+(tx*g.x+ty*g.y)*dt);}`,
'#include <lights_fragment_end>':'#include <lights_fragment_end>\n reflectedLight.indirectSpecular*=1.-(.52+.45*puddle)*damp*mirrorOn;',
'#include <opaque_fragment>':`
 if(wetL>.01&&mirrorOn>.5){
 vec4 tc=projectionR*vec4(localP,1.);vec2 ruv=tc.xy/max(.01,tc.w)*.5+.5;
 vec3 dn=normal-geoN;ruv+=vec2(dn.x*.045,dn.y*.15);
 float ndv=clamp(dot(normalize(vViewPosition),mix(geoN,normal,.4)),0.,1.),fr=.022+.978*pow(1.-ndv,5.);
 float spread=mix(.052,.0035,puddle),lodv=mix(3.6,.6,puddle);vec3 mir=vec3(0.);float ws=0.;
 for(int i=0;i<7;i++){float f=(float(i)-3.)/3.;vec2 u=ruv+vec2((hs(gl_FragCoord.xy+float(i))-.5)*.004*(1.-puddle),f*spread);float w=(1.-.55*abs(f));mir+=textureLod(reflection,clamp(u,.003,.997),lodv).rgb*w;ws+=w;}
 mir/=ws;float cover=mix(damp*(.40+.34*(1.-gLum*4.)+.16*lvl),1.,puddle);float edge=smoothstep(-.06,.03,ruv.y)*smoothstep(-.06,.03,1.-ruv.y)*step(0.,tc.w);
 outgoingLight=mix(outgoingLight,mir,clamp(fr*cover*1.22,0.,.94)*mix(.75,1.,edge));
 }
 outgoingLight+=inTube*vec3(1.,.62,.30)*(.055+.045*cos(z*.392699))*(.5+2.*diffuseColor.g);
 #include <opaque_fragment>`
}
// Port apron: worn asphalt on the landward side, concrete slabs on the quay, puddles, rubber and oil.
export const yardCode={...pavementCode,'#include <map_fragment>':`
 vec2 q=coord;float x=abs(q.x),z=q.y,dist=length(vViewPosition),near=1.-smoothstep(30.,130.,dist),inTube=0.,rut=0.,fresh=0.,paint=0.;wetL=wet;
 float big=fbm(q*vec2(.047,.041)),mid=fbm(q*.23+11.),fine=vn(q*2.3);
 vec3 a0=texture2D(asphT,q*.41).rgb,a1=texture2D(asphT,mat2(.83,.56,-.56,.83)*q*.137+.31).rgb;vec3 agg=mix(a0,a1,.34);agg=mix(vec3(dot(agg,vec3(.30,.55,.15))),agg,.25)*vec3(.97,.985,1.);gLum=dot(agg,vec3(.333));
 vec3 col=agg*mix(vec3(.78,.78,.79),vec3(1.20,1.17,1.11),big)*(.74+.46*mid);
 float slab=smoothstep(13.7,13.8,q.x);vec2 sl=abs(fract(q/vec2(6.2,5.))-.5)*vec2(6.2,5.),sj=vec2(3.1,2.5)-sl;float jw=.018+fwidth(q.y)*.6;
 float joint=1.-smoothstep(jw*.4,jw,min(sj.x,sj.y));vec2 cellId=floor(q/vec2(6.2,5.));
 vec3 conc=mix(vec3(.21,.205,.193),vec3(.145,.142,.137),hs(cellId)*.55+.45*mid)*(.62+gLum*3.4);col=mix(col,conc,slab);
 float ck=0.,dm=smoothstep(.56,.70,fbm(q*.083+31.));if(dist<90.&&dm>.01){float c0=cells((q+vec2(vn(q*2.),vn(q*2.+9.))*.4)*.62),w=.004+.010*fine;ck=(1.-smoothstep(w,w+.010+fwidth(c0)*1.2,c0))*dm*near;}
 float dark=clamp(joint*slab*.8+ck*.85,0.,1.);
 // Trailers swing into the bays and leave paired arcs.
 float arcs=0.;for(int i=0;i<3;i++){vec2 g=vec2(sign(q.x)*3.+float(i)*7.,floor(z/38.+float(i)*.33)),c=vec2(sign(q.x)*(10.+26.*hs(g)),(g.y-float(i)*.33+hs(g+4.))*38.);float rr=length(q-c)-(8.+13.*hs(g+9.)),a=atan(q.y-c.y,q.x-c.x);arcs=max(arcs,exp(-pow((abs(abs(rr)-.97)-.12)*5.2,2.))*smoothstep(.2,.55,sin(a+6.28*hs(g+2.))*.5+.5)*smoothstep(.3,.62,mid+.18*fine));}
 col*=1.-.50*arcs;
 float oil=smoothstep(.64,.74,fbm(q*.31+53.));col*=1.-.48*oil;
 float bay=step(12.6,x)*step(x,31.)*(1.-slab);paint=bay*(1.-smoothstep(.05,.05+fwidth(z)*1.1,abs(mod(z,3.75)-1.875)))*step(14.,x)*step(x,27.);paint+=1.-smoothstep(.065,.065+fwidth(x)*1.1,abs(q.x-13.1));paint=clamp(paint,0.,1.)*smoothstep(.30,.62,mid+.25*fine)*(1.-.6*arcs);
 col=mix(col,vec3(.60,.43,.095)*(.6+gLum*3.),paint*.8);col=mix(col,vec3(.02),dark*.85);
 float low=fbm(q*vec2(.105,.088)+3.),lvl=low+.07*(fine-.5)+.16*joint*slab-gLum*.22+.05*arcs;puddle=smoothstep(.705,.755,lvl+.10*wetL)*smoothstep(.12,.6,wetL);
 float damp=smoothstep(-.12,.55,wetL*1.55-.5+lvl*.55)*step(.004,wetL),snowiness=snow*clamp(.75+gLum*1.5,0.,1.);
 col*=mix(1.,.46,damp);col=mix(col,col*.6+vec3(.004,.005,.005),puddle);diffuseColor.rgb=mix(col,vec3(.72,.76,.80),snowiness);
`}
