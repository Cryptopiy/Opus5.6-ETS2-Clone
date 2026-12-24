# Packs impostor views and plant textures: dilated colour, alpha kept
import cv2,numpy as np,os
from scipy import ndimage as nd
T='work/claude/tmp/'; A='work/claude/assets/'; O='game/nature/'
rd=lambda p:cv2.imdecode(np.fromfile(p,'u1'),-1)
def dil(c,a):
    i=nd.distance_transform_edt(a<150,return_distances=False,return_indices=True); return c[i[0],i[1]]
for t in ['fir_a','fir_b','fir_c','fir_d','fir_e','broad']:
    for k in 'cn':
        v=[]
        for j in range(8):
            m=rd(f'{T}imp_{t}_{k}{j}.png'); a=m[...,3]; c=m[...,:3].astype('f')
            if k=='c': al=a
            v.append(np.dstack([dil(m[...,:3],a),a]))
        out=np.hstack(v); out=cv2.resize(out,(4096,int(out.shape[0]*4096/out.shape[1])),interpolation=cv2.INTER_AREA)
        cv2.imwrite(O+f'imp_{t}_{k}.png',out if k=='c' else out[...,:3]) 
    print(t,out.shape)
import glob
for n in ['fir_tree_01/textures/fir_tree_01_twig']:
    c=rd(A+'mod/'+n+'_diff_1k.png')[...,:3]; a=rd(A+'mod/'+n+'_alpha_1k.png'); a=a if a.ndim==2 else a[...,0]
    if a.dtype=='uint16':a=(a>>8).astype('u1')
    if c.dtype=='uint16':c=(c>>8).astype('u1')
    cv2.imwrite(O+'twig.png',np.dstack([dil(c,a),a])); cv2.imwrite(O+'twig_n.png',rd(A+'mod/'+n+'_nor_gl_1k.png')[...,:3] if rd(A+'mod/'+n+'_nor_gl_1k.png').dtype=='u1' else (rd(A+'mod/'+n+'_nor_gl_1k.png')>>8).astype('u1')[...,:3])
