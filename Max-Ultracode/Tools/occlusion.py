"""Short range cosine-weighted visibility for static panels. All geometry is in metres.
Build with '-- transfer=<workspace>/Temp/probes part=0123456' in the headless game.
The Python tool and Embree acceleration are used for authoring only.
"""
import argparse, sys, time
from pathlib import Path
import numpy as np
from embreex import rtcore_scene, mesh_construction as mc
root=Path(__file__).resolve().parents[1]
src=root/'Temp/probes'
target=root/'Source/Textures'
args=argparse.ArgumentParser()
args.add_argument('parts',nargs='?',default='0123456')
args.add_argument('--rays',type=int,default=128)
args.add_argument('--reach',type=float,default=.825)
args.add_argument('--preview',action='store_true')
o=args.parse_args()
count=o.rays
i=np.arange(count,dtype=np.float32)+.5
angle=i*np.float32(2.39996323)
rad=np.sqrt(i/count)
cosine=np.stack([rad*np.cos(angle),rad*np.sin(angle),np.sqrt(1.-i/count)],axis=1)
def visible(query,points):
    size=len(points)
    p=points['pos'].copy()
    n=points['normal'].copy()
    n/=np.sqrt(np.sum(n*n,axis=1))[:,None]
    tangent=np.cross(np.eye(3,dtype=np.float32)[np.argmin(np.abs(n),axis=1)],n)
    tangent/=np.sqrt(np.sum(tangent*tangent,axis=1))[:,None]
    bitangent=np.cross(n,tangent)
    axes=np.stack([tangent,bitangent,n],axis=1)
    directions=np.matmul(cosine,axes).reshape(-1,3)
    # Offset roundoff and laminated layers. Chromed outlines in front of
    # a painted panel often have less than 2 mm relief.
    origins=np.repeat(p+n*.00158,count,axis=0)
    d=query.run(origins,directions,dists=np.full(size*count,o.reach,np.float32),query='DISTANCE')
    d=np.minimum(o.reach,d.reshape(size,count)) / o.reach
    curve=1.-(1.-d)**3.65
    # Secondary bounce in a closed recess.
    energy=np.clip(.203+.797*np.mean(curve,axis=1),0,1)
    return np.rint(255*energy).astype(np.uint8)
for part in o.parts:
    t=time.perf_counter()
    s=rtcore_scene.EmbreeScene()
    tris=np.fromfile(src/f'{part}.faces',np.float32).reshape(-1,3,3)
    mesh=mc.TriangleMesh(s, tris)
    vtx=np.fromfile(src/f'{part}.points',np.dtype([('index','<u8'),('pos','<f4',(3,)),('normal','<f4',(3,))]))
    print(f'{part} | {len(tris):,d} faces | {len(vtx):,d} sites | {count*len(vtx)/1e6:.2f} M rays',flush=True)
    lo=np.minimum(tris.min(axis=(0,1)),vtx['pos'].min(axis=0))
    coords=np.clip((vtx['pos']-lo)/.132,0,500).astype(np.int32)
    order=np.lexsort(coords.T)
    energy=np.empty(len(vtx),np.uint8)
    block=max(128,434176//count)
    for start in range(0,len(vtx),block):
        rows=order[start:start+block]
        energy[rows]=visible(s,vtx[rows])
    print(f'{part} | {time.perf_counter()-t:.2f} s | quantiles',np.percentile(energy,[0,10,25,50,75,90,100]).astype(int),flush=True)
    if not o.preview:
        dest=target/f'contact{part}.dat'
        tmp=src/f'contact{part}.tmp'
        with tmp.open('wb') as f:
            vtx['index'].tofile(f)
            energy.tofile(f)
        tmp.replace(dest)
    del mesh,s
