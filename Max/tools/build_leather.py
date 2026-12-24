"""Кожа без шва: из сканов fabric_leather_02 берётся участок между швами и делается бесшовным.
python tools/build_leather.py  (читает art/claude/raw/leather*.jpg, пишет src/assets/claude/leather*.jpg)"""
import os,cv2,numpy as np
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));A=R+'/art/claude/raw/';B=R+'/src/assets/claude/'
for n in ('leather.jpg','leather_n.jpg'):
    a=cv2.imread(A+n).astype(np.float32);H,W=a.shape[:2];x0=int(W*.43);N,E=int(W*.42),int(W*.10);c=a[:N+E,x0:x0+N+E]
    # Перекрёстное наложение краёв с плавным весом по обеим осям.
    w=np.linspace(0,1,E,dtype=np.float32);w=w*w*(3-2*w)
    t=c[:,:N].copy();t[:,:E]=c[:,:E]*w[None,:,None]+c[:,N:N+E]*(1-w)[None,:,None]
    q=t[:N].copy();q[:E]=t[:E]*w[:,None,None]+t[N:N+E]*(1-w)[:,None,None]
    q=cv2.resize(q,(512,512),interpolation=cv2.INTER_AREA);m=cv2.GaussianBlur(np.tile(q,(3,3,1)),(0,0),90)[512:1024,512:1024];q=np.clip(q-m+q.reshape(-1,3).mean(0),0,255)
    cv2.imwrite(B+n,q.astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,93]);print(n,q.shape,q.reshape(-1,3).mean(0).round(1))
