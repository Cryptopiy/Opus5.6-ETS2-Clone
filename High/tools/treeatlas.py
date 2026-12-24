# Packs 16-view impostors and leaf clusters, writes import settings
import cv2,numpy as np,os,json
from scipy import ndimage as nd
src=open('tools/textures.py',encoding='utf8').read(); exec(src[src.index('IMP='):src.index('names=')])
T='work/claude/tmp/'; O='game/nature/'; info=json.load(open(O+'trees.json'))
rd2=lambda p:cv2.imdecode(np.fromfile(p,'u1'),-1)
def dil(c,a): i=nd.distance_transform_edt(a<140,return_distances=False,return_indices=True); return c[i[0],i[1]]
def lift(a):  # keeps thin foliage when the mip chain averages it away
    return np.clip(a.astype('f')*1.25,0,255).astype('u1')
for t in info:
    if not os.path.exists(f'{T}imp_{t}_n15.png'): print('skip',t); continue
    for k in 'cn':
        v=[]
        for j in range(16):
            m=rd2(f'{T}imp_{t}_{k}{j:02d}.png'); al=m[...,3] if k=='c' else rd2(f'{T}imp_{t}_c{j:02d}.png')[...,3]; v.append(np.dstack([dil(m[...,:3],al),lift(al)]))
        o=np.hstack(v); f=O+f'imp_{t}_{k}.png'; cv2.imwrite(f,o if k=='c' else o[...,:3]); 
        if os.path.exists(f+'.import'): os.remove(f+'.import')
        imp(f,0)
    if os.path.exists(f'{T}leaf_{t}_0_c00.png'):
        for k in 'cn':
            q=[]
            for j in range(4): m=rd2(f'{T}leaf_{t}_{j}_{k}00.png'); al=rd2(f'{T}leaf_{t}_{j}_c00.png')[...,3]; q.append(np.dstack([dil(m[...,:3],al),al]))
            # tile order follows blender uv: v up
            o=np.vstack([np.hstack([q[2],q[3]]),np.hstack([q[0],q[1]])]); f=O+f'leaf_{t}{"" if k=="c" else "_n"}.png'; cv2.imwrite(f,o if k=='c' else o[...,:3]); 
            if os.path.exists(f+'.import'): os.remove(f+'.import')
            imp(f,0)
    print('ok',t,info[t])
