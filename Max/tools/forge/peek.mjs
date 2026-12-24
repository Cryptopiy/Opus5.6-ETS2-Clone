// Software preview of forged parts: perspective raster, sky lighting, traced sun shadow. No GPU needed.
import {createRequire} from 'node:module'
import fs from 'node:fs'
import {ROOT} from './mesh.mjs'
import {Rays} from './rays.mjs'
const require=createRequire(ROOT+'/package.json'),{createCanvas,ImageData}=require('@napi-rs/canvas')
const {abs,min,max,sqrt,hypot,cos,sin,tan,PI,floor,ceil,exp,pow}=Math
const norm=a=>{const l=hypot(...a)||1;return a.map(v=>v/l)},cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
const SUN=norm([.55,.72,-.42])
function sky(x,y,z){
 // Bright sky, tree line, dark ground: enough structure to judge the flow of reflections.
 const line=.035+.03*sin(x*9+z*7)+.02*sin(x*23-z*17),k=1/(1+exp(-(y-line)*60)),up=max(0,y),g=[.10+.05*max(0,-y),.095+.05*max(0,-y),.08+.05*max(0,-y)],s=[1.25-.95*sqrt(up),1.28-.80*sqrt(up),1.32-.52*sqrt(up)]
 return [g[0]+(s[0]-g[0])*k,g[1]+(s[1]-g[1])*k,g[2]+(s[2]-g[2])*k]
}
// parts: [{pos,nor,idx,ao?,c:[r,g,b] linear,r,m,coat,glow}]
export async function peek(parts,views,file,{w=900,h=560,cols=2,ss=2,shadow=true,floor:fl=0}={}){
 const rays=shadow?new Rays(parts.filter(p=>!p.alpha)):null,rows=ceil(views.length/cols),sheet=createCanvas(w*cols,h*rows),g=sheet.getContext('2d')
 for(let n=0;n<views.length;n++){const v=views[n]
  const W=w*ss,H=h*ss,eye=v.eye,f=norm(v.at.map((q,i)=>q-eye[i])),r=norm(cross(f,[0,1,0])),u=cross(r,f),K=H/2/tan((v.fov??35)*PI/360)
  const Z=new Float32Array(W*H).fill(1e9),ID=new Int32Array(W*H).fill(-1),N=new Float32Array(W*H*3),A=new Float32Array(W*H)
  const layerOf=[[],[]];parts.forEach((p,i)=>layerOf[p.alpha?1:0].push(i))
  const draw=(pi,Z,ID,N,A)=>{const p=parts[pi],V=p.pos.length/3,S=new Float32Array(V*3);for(let i=0;i<V;i++){const x=p.pos[i*3]-eye[0],y=p.pos[i*3+1]-eye[1],z=p.pos[i*3+2]-eye[2],d=x*f[0]+y*f[1]+z*f[2];S[i*3]=(x*r[0]+y*r[1]+z*r[2])/d*K+W/2;S[i*3+1]=H/2-(x*u[0]+y*u[1]+z*u[2])/d*K;S[i*3+2]=d}
   for(let t=0;t<p.idx.length;t+=3){const a=p.idx[t],b=p.idx[t+1],c=p.idx[t+2],za=S[a*3+2],zb=S[b*3+2],zc=S[c*3+2];if(za<.05||zb<.05||zc<.05)continue;const ax=S[a*3],ay=S[a*3+1],bx=S[b*3],by=S[b*3+1],cx=S[c*3],cy=S[c*3+1],ar=(bx-ax)*(cy-ay)-(by-ay)*(cx-ax);if(abs(ar)<1e-9||(ar>0&&!v.back&&!p.two))continue
    const x0=max(0,floor(min(ax,bx,cx))),x1=min(W-1,ceil(max(ax,bx,cx))),y0=max(0,floor(min(ay,by,cy))),y1=min(H-1,ceil(max(ay,by,cy)))
    for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){const px=x+.5,py=y+.5,w0=((bx-px)*(cy-py)-(by-py)*(cx-px))/ar,w1=((cx-px)*(ay-py)-(cy-py)*(ax-px))/ar,w2=1-w0-w1;if(w0<-1e-6||w1<-1e-6||w2<-1e-6)continue;const iz=w0/za+w1/zb+w2/zc,z=1/iz,o=y*W+x;if(z>=Z[o])continue;Z[o]=z;ID[o]=pi;const e0=w0/za*z,e1=w1/zb*z,e2=w2/zc*z;for(let k=0;k<3;k++)N[o*3+k]=p.nor[a*3+k]*e0+p.nor[b*3+k]*e1+p.nor[c*3+k]*e2;A[o]=p.ao?p.ao[a]*e0+p.ao[b]*e1+p.ao[c]*e2:1}}}
  for(const i of layerOf[0])draw(i,Z,ID,N,A)
  const G=layerOf[1].length?{Z:Z.slice(),ID:new Int32Array(W*H).fill(-1),N:new Float32Array(W*H*3),A:new Float32Array(W*H)}:null;if(G)for(const i of layerOf[1])draw(i,G.Z,G.ID,G.N,G.A)
  // Shadow rays of the whole picture go to the crew in one batch.
  const sun=async(Z,ID,N)=>{if(!rays)return new Uint8Array(W*H);const O=new Float32Array(W*H*3),skip=new Uint8Array(W*H)
   for(let y=0;y<H;y++)for(let x=0;x<W;x++){const o=y*W+x,sx=(x+.5-W/2)/K,sy=(H/2-y-.5)/K,d=[f[0]+r[0]*sx+u[0]*sy,f[1]+r[1]*sx+u[1]*sy,f[2]+r[2]*sx+u[2]*sy];let t=Z[o],e=0,nn=[0,1,0];if(ID[o]<0){t=d[1]<0?(eye[1]-fl)/-d[1]:0;if(!(t>0&&t<60)){skip[o]=1;continue}}else{nn=norm([N[o*3],N[o*3+1],N[o*3+2]]);if(dot(nn,d)>0)nn=nn.map(q=>-q);if(dot(nn,SUN)<=0){skip[o]=1;continue}}for(let k=0;k<3;k++)O[o*3+k]=eye[k]+d[k]*t+nn[k]*.004}
   const h=await rays.cast(O,SUN,20,skip);return Uint8Array.from(h,(q,i)=>!skip[i]&&q<20?1:0)}
  const dark=[await sun(Z,ID,N),G?await sun(G.Z,G.ID,G.N):null]
  const lit=(x,y,z,o,ID,N,A,S)=>{
   const d=norm([f[0]+r[0]*x+u[0]*y,f[1]+r[1]*x+u[1]*y,f[2]+r[2]*x+u[2]*y]);if(ID[o]<0){if(d[1]<0){const t=(eye[1]-fl)/-d[1],X=eye[0]+d[0]*t,Q=eye[2]+d[2]*t;const s=S[o]?.25:1;return [.16*s+.05,.155*s+.05,.15*s+.055]}return sky(...d).map(v=>v*.8)}
   const p=parts[ID[o]];let nn=norm([N[o*3],N[o*3+1],N[o*3+2]]);const X=eye[0]+(f[0]+r[0]*x+u[0]*y)*z,Y=eye[1]+(f[1]+r[1]*x+u[1]*y)*z,Q=eye[2]+(f[2]+r[2]*x+u[2]*y)*z;let nv=-dot(nn,d);if(nv<0){nn=nn.map(q=>-q);nv=-nv}
   const ao=A[o],nl=max(0,dot(nn,SUN)),sh=S[o]?0:1,ref=[0,1,2].map(i=>d[i]+2*nv*nn[i]),rr=p.r,e=sky(...ref),b=sky(nn[0],nn[1]*.6+.25,nn[2]),mx=min(1,rr*1.4),E=e.map((q,i)=>q*(1-mx)+(.35+.4*max(0,ref[1]))*mx),hv=norm(SUN.map((q,i)=>q-d[i])),nh=max(0,dot(nn,hv)),al=max(.02,rr*rr),D=al*al/(PI*pow(nh*nh*(al*al-1)+1,2)),F5=pow(1-min(1,nv),5)
   const amb=(.42+.4*max(0,nn[1])+.12*nn[1])*ao,out=[0,0,0]
   for(let i=0;i<3;i++){const c=p.c[i],f0=.04*(1-p.m)+c*p.m,F=f0+(max(1-rr,f0)-f0)*F5;out[i]=c*(1-p.m)*(amb+2.3*nl*sh)+(E[i]*F*min(1,ao*1.3)+D*F*nl*sh*.5);if(p.coat){const Fc=.045+.955*F5;out[i]=out[i]*(1-Fc)+e[i]*Fc*min(1,ao*1.3)+(nh>.9995?6*sh:0)*Fc}out[i]+=(p.glow??0)*c}
   return out}
  const img=new ImageData(w,h),a=1/(ss*ss)
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){let c=[0,0,0];for(let j=0;j<ss;j++)for(let i=0;i<ss;i++){const X=x*ss+i,Y=y*ss+j,o=Y*W+X,sx=(X+.5-W/2)/K,sy=(H/2-Y-.5)/K;let q=lit(sx,sy,Z[o],o,ID,N,A,dark[0]);if(G&&G.ID[o]>=0){const p=parts[G.ID[o]],k=p.alpha,s=lit(sx,sy,G.Z[o],o,G.ID,G.N,G.A,dark[1]);q=q.map((v,i)=>v*(1-k)*(.4+.6*(p.tint?.[i]??1))+s[i]*k)}for(let i=0;i<3;i++)c[i]+=min(q[i],4)*a}
   const o=(y*w+x)*4;for(let i=0;i<3;i++){let v=c[i]*.78;v=v*(2.51*v+.03)/(v*(2.43*v+.59)+.14);img.data[o+i]=255*pow(min(1,max(0,v)),1/2.2)}img.data[o+3]=255}
  g.putImageData(img,(n%cols)*w,floor(n/cols)*h)
 }
 fs.writeFileSync(file,sheet.toBuffer('image/jpeg',90))
}
// Camera on a sphere around a point.
export const orbit=(at,yaw,pitch,dist,fov=32)=>({eye:[at[0]+sin(yaw)*cos(pitch)*dist,at[1]+sin(pitch)*dist,at[2]-cos(yaw)*cos(pitch)*dist],at,fov})
