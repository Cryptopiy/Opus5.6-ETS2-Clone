# Eroded mountain ring: heights for the mesh, masks (rock detail, snow, forest, occlusion) and normals in polar layout
import numpy as np,cv2,time
from scipy import ndimage as nd
rs=np.random.default_rng(11); N=2048; EXT=13600.; px=EXT/N
def noise(cells,seed):
    r=np.random.default_rng(seed); g=r.standard_normal((cells+3,cells+3)).astype('f'); y,x=np.mgrid[0:N,0:N].astype('f')*cells/N+1
    return x,y,g
def val(cells,seed,wx=0,wy=0):
    x,y,g=noise(cells,seed); return cv2.remap(cv2.resize(g,None,fx=1,fy=1),x+wx*cells/N,y+wy*cells/N,cv2.INTER_CUBIC,borderMode=cv2.BORDER_REFLECT)
wx=95*val(5,1)+34*val(14,2)+9*val(48,21); wy=95*val(5,3)+34*val(14,4)+9*val(48,22)
h=np.zeros((N,N),'f'); w=1.; amp=1.; tot=0
for i,c in enumerate([5,11,23,47,95,190,380]):
    r=(1-np.abs(val(c,30+i,wx,wy))*1.25).clip(-.6,1); r=np.sign(r)*np.abs(r)**1.6; h+=amp*w*r; w=(.35+r.clip(0,1)*.9); tot+=amp; amp*=.47
h=(h-h.min())/(h.max()-h.min())
yy,xx=(np.mgrid[0:N,0:N].astype('f')-N/2)*px; R=np.hypot(xx,yy); th=np.arctan2(xx,-yy)
env=np.interp(R,[0,1000,1500,2300,3300,4700,6000,6900],[0,.0,.07,.26,.55,1,.9,.5])
env*=1-.42*np.exp(-(np.abs(np.sin(th))/.17)**2)*np.interp(R,[0,2800,3900],[1,1,0])
H=(env*(h*1.5-.1)).clip(0); H=1250*(1-np.exp(-H*1.05))
# droplet erosion, vectorised batches
def drops(H,n,steps,batches):
    for b in range(batches):
        p=rs.uniform(2,N-3,(n,2)).astype('f'); d=np.zeros((n,2),'f'); v=np.ones(n,'f'); wat=np.ones(n,'f'); sed=np.zeros(n,'f')
        gy,gx=np.gradient(H); D=np.zeros(N*N,'f')
        for s in range(steps):
            i=p.astype('i'); k=i[:,0]*N+i[:,1]; g=np.stack([gy.ravel()[k],gx.ravel()[k]],1); d=d*.35-g*.65; d/=np.linalg.norm(d,axis=1,keepdims=True)+1e-6
            q=(p+d).clip(2,N-3); j=q.astype('i'); kj=j[:,0]*N+j[:,1]; dh=H.ravel()[kj]-H.ravel()[k]
            cap=np.maximum(-dh,.05)*v*wat*2.4; dep=np.where(dh>0,np.minimum(dh,sed),(sed-cap)*np.where(sed>cap,.25,.3)); dep=np.maximum(dep,dh*.45*(dh<0)); dep=np.where((dh<=0)&(sed<cap),-np.minimum((cap-sed)*.3,-dh*.45),dep)
            np.add.at(D,k,dep*.5); sed-=dep; v=np.sqrt((v*v-dh*.25).clip(.05,30)); wat*=.975; p=q
        H=H+nd.gaussian_filter(D.reshape(N,N).clip(-9,1.6),.9); m=cv2.medianBlur(H.astype('f'),5); H=np.where(H>m+4,m,H).clip(0)
    return H
t=time.time(); H0=H.copy(); H=drops(H,220000,70,9); H=(.7*H+.3*nd.gaussian_filter(H,1.)).astype('f'); print('erosion',time.time()-t,H.max())
gy,gx=np.gradient(H,px); slope=np.hypot(gx,gy)
ao=(1-(nd.gaussian_filter(H,9)-H)/60).clip(.35,1.25)*(1-(nd.gaussian_filter(H,40)-H)/420).clip(.5,1.2)
fine=val(700,60)*.5+val(1000,61)*.5
snow=1/(1+np.exp(-(H+90*val(40,62)+70*fine-430*slope+80*(ao-1)*4-350)/55)); snow*=1/(1+np.exp((slope-1.35+.35*fine)/.13))
forest=1/(1+np.exp((H+110*val(30,63)+60*fine-560+200*slope)/50))*1/(1+np.exp((slope-1.05)/.1)); mead=1/(1+np.exp(-(val(26,64)+.35*val(90,65)-.75)/.07))*(slope<.55); forest*=1-mead
# polar resampling
W2,H2,r0,r1=8192,1024,900.,6700.
v,u=np.mgrid[0:H2,0:W2].astype('f'); a=(u/W2-.5)*2*np.pi; r=r0+(r1-r0)*(v/(H2-1))**1.25
mx=(r*np.sin(a))/px+N/2; my=(-r*np.cos(a))/px+N/2
S=lambda f:cv2.remap(f.astype('f'),mx.astype('f'),my.astype('f'),cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE)
det=S(slope); lay=np.sin(S(H)*.13+S(fine)*2+a*40)*.5+.5
rock=(.45+.22*S(fine)+.18*lay*np.clip(det,0,1)).clip(0,1)
cv2.imwrite('game/nature/massif.png',(np.dstack([S(forest),S(snow),rock,S(ao)/1.3]).clip(0,1)*255).astype('u1'))
cv2.imwrite('game/nature/massif_n.png',(np.dstack([np.zeros_like(rock)+.5,S(-gy)*.25+.5,S(-gx)*.25+.5]).clip(0,1)*255).astype('u1'))
MW,MH=1025,161; v,u=np.mgrid[0:MH,0:MW].astype('f'); a=(u/(MW-1)-.5)*2*np.pi; r=r0+(r1-r0)*(v/(MH-1))**1.25
m=cv2.remap(H.astype('f'),((r*np.sin(a))/px+N/2).astype('f'),((-r*np.cos(a))/px+N/2).astype('f'),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
(m/2000*65535).clip(0,65535).astype('<u2').tofile('game/nature/massif.bin')
# preview: panoramic render
c=np.dstack([np.full_like(rock,.1),np.full_like(rock,.13),np.full_like(rock,.07)])
f,s=S(forest)[...,None],S(snow)[...,None]; k=(rock[...,None]*np.array([.42,.40,.38]))*(1-f)+c*f; k=k*(1-s)+s*.95; n=np.dstack([-S(gx),np.ones_like(rock),-S(gy)]); n/=np.linalg.norm(n,axis=2,keepdims=True)
k=k*(n@np.array([-.6,.6,.5]))[...,None].clip(.12)*S(ao)[...,None]; PW,PH=2000,420; img=np.zeros((PH,PW,3),'f')+np.array([.8,.7,.55]); hh=S(H); rr=r0+(r1-r0)*((np.arange(H2)/(H2-1))**1.25)
cols=np.linspace(W2*.25,W2*.75,PW).astype(int)
for i in range(H2-1,-1,-4):
    e=(PH-20-(np.degrees(np.arctan((hh[i,cols]-40)/rr[i])))*18).astype(int).clip(0,PH-1)
    for x in range(PW): img[e[x]:,x]=k[i,cols[x],::-1]*(1-min(.45,rr[i]/14000))+np.array([.75,.62,.5])*min(.45,rr[i]/14000)
cv2.imwrite('work/claude/tmp/massif.jpg',(img.clip(0,1)**.6*255).astype('u1'))
