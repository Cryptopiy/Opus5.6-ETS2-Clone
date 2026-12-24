"""Ветви лиственных: крупный лист исходных спреев дробится, на карточку приходится 250-400 мелких листьев.

Каждая карточка: ось ветки, боковые побеги в три слоя по глубине, задние темнее. 2x2 плитки по 1024.
Исходники — собственные листы проекта (drupe, silverleaf, pseudoplatanus, leafy, pendula).
"""
import sys,numpy as np,cv2 as cv
from sprites import *
N=1024
def stem(c,a,b,w0,w1,col):
    n=14
    for i in range(n):
        p=mix(a,b,i/n);q=mix(a,b,(i+1)/n);w=mix(w0,w1,i/n)
        for k,off in ((.66,0),(1.12,-.22)):
            d=q-p;nrm=np.array([-d[1],d[0]])/max(1e-6,np.hypot(*d))*w*off
            cv.line(c,tuple(int(v) for v in (p+nrm)),tuple(int(v) for v in (q+nrm)),(*(col*k).tolist(),1.),max(1,int(round(w*(1 if off==0 else .45)))),cv.LINE_AA)
def bough(sprs,rng,kind):
    """Рисуем на полях 1700x1500, основание ветки внизу по центру, потом вписываем в плитку."""
    W,H=1700,1500;c=np.zeros((H,W,4),'float32')
    birch=kind=='birch'
    bark=np.array([.34,.28,.21]) if not birch else np.array([.33,.23,.18])
    foot=np.array([W*.5,H*.997]);tall=N*(.80 if not birch else .86)
    lean=rng.uniform(-.16,.16)*N;ph=rng.uniform(0,6.28);amp=N*rng.uniform(.018,.034)
    def axis(t):return foot+np.array([lean*t**1.6+amp*np.sin(ph+t*7.3)*min(1,t*4),-tall*t])
    items=[]
    n=34 if not birch else 38
    for i in range(n):
        t=.10+.88*(i+rng.uniform(-.45,.45))/(n-1);t=min(.985,max(.09,t))
        s=1 if i%2 else -1
        ang=s*np.deg2rad(rng.uniform(26,76))*(1-.60*max(0,t-.45)/.55)
        reach=N*(.36*np.sin(np.pi*min(1,t*.80+.20))**.62+.02)*(rng.uniform(.05,1) if i%3 else rng.uniform(.72,1.06))
        items.append((int(rng.choice(3,p=(.38,.33,.29))),t,s,ang,reach))
    items.append((2,.985,1,rng.uniform(-.15,.15),N*.02))
    items.sort(key=lambda v:v[0])
    shade=(.63,.82,1.02);done=False
    for layer,t,s,ang,reach in items:
        if layer>=1 and not done:
            done=True;q=12
            for j in range(q):stem(c,axis(.93*j/q),axis(.93*(j+1)/q),mix(12,3,j/q),mix(12,3,(j+1)/q),bark)
        p=axis(t);d=np.array([np.sin(ang),-np.cos(ang)]);e=p+d*reach
        knee=p+d*reach*.5+np.array([d[1],-d[0]])*reach*rng.uniform(-.14,.14)
        if birch:e[1]+=reach*.30;knee[1]-=reach*.05
        th=5.6*(1-.5*t)*min(1,reach/220+.35)
        stem(c,p,knee,th,th*.7,bark*(.5+.22*layer));stem(c,knee,e,th*.7,2.,bark*(.5+.22*layer))
        k=(.345 if kind=='oak' else .33 if kind=='maple' else .37)*rng.uniform(.80,1.16)*(1-.12*t)
        spr=sprs[rng.integers(len(sprs))]
        yaw=ang*(.86 if not birch else .42)+rng.uniform(-.46,.46)
        g=shade[layer]*rng.uniform(.90,1.08)*(1.05-.14*(e[1]-H+N)/N)
        hue=rng.normal(0,.026,3)*np.array([1.4,.7,1.0])+1
        if rng.random()<.14:hue*=np.array([1.10,1.03,.90])
        paste(c,spr,e-d*18,k*N/sprs[0].size[0],yaw,(.5,.975),g,hue,rng.uniform(.70,1),rng.random()<.5)
    # Редкие побеги наружу: рваный край и просветы.
    for i in range(9):
        t=rng.uniform(.3,1);s=rng.choice([-1,1]);ang=s*rng.uniform(.15,1.2)
        p=axis(t)+np.array([np.sin(ang),-np.cos(ang)])*N*rng.uniform(.17,.33)
        paste(c,sprs[rng.integers(len(sprs))],p,.20*N/sprs[0].size[0]*rng.uniform(.8,1.2),ang+rng.uniform(-.4,.4),(.5,.975),rng.uniform(.86,1.08),(1,1,1),rng.uniform(.6,1),rng.random()<.5)
    return c
def fit(c):
    """Вписать ветку в плитку NxN: основание внизу по центру, поля по 8 пикселей."""
    H,W=c.shape[:2];a=c[...,3]>.3;ys=np.nonzero(a.any(1))[0];xs=np.nonzero(a.any(0))[0]
    kx=(N/2-8)/max(W/2-xs[0],xs[-1]-W/2);ky=(N-10)/(H-ys[0]);kx,ky=min(kx,ky*1.12),min(ky,kx*1.12)
    big=cv.resize(c,(round(W*kx),round(H*ky)),interpolation=cv.INTER_AREA if kx<1 else cv.INTER_CUBIC)
    out=np.zeros((N,N,4),'float32');h,w=big.shape[:2];y0=max(0,h-N);x0=(w-N)//2
    if x0>=0:out[N-(h-y0):]=big[y0:,x0:x0+N]
    else:out[N-(h-y0):,-x0:-x0+w]=big[y0:]
    return out.clip(0,1)
def grade(c,gain,sat,warm):
    a=c[...,3:];rgb=c[...,:3];g=(rgb*np.array([.25,.6,.15],'float32')).sum(-1,keepdims=True)
    rgb=(g+(rgb-g)*sat)*np.array(warm,'float32')*gain
    return np.concatenate([np.clip(rgb,0,a),a],-1).astype('float32')
def sheet(name,src,kind,seed,gain,sat,warm):
    sprs=[Sprite(q) for s in src for q in quads(load(s+'.png'))]
    rng=np.random.default_rng(seed);tiles=[grade(fit(bough(sprs,rng,kind)),gain,sat,warm) for _ in range(4)]
    a=np.concatenate([np.concatenate(tiles[:2],1),np.concatenate(tiles[2:],1)],0)
    save(tex/(name+'.png'),a);return a
if __name__=='__main__':
    sheet('fl_eiche',['drupe'],'oak',11,1.03,.90,(1.02,1.,.98))
    sheet('fl_birke',['silverleaf'],'birch',23,.92,.80,(.97,1.,1.06))
    sheet('fl_ahorn',['pseudoplatanus'],'maple',37,1.04,.90,(1.01,1.,1.))
