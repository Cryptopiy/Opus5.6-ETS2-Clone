"""Test the edges of actual assemblies of the lifting crane, in both directions.
Run Godot with -- machinery=<working root>/Temp/bogie first. 512 intervals per move.
"""
from pathlib import Path
import numpy as np
from embreex import rtcore_scene, mesh_construction as mc
import argparse

folder=Path(__file__).resolve().parents[1]/'Temp/bogie'
motion=np.fromfile(folder/'flight.bin','<f4').reshape(-1,7)
class Shape:
    def __init__(self,name,clip=None):
        data=np.fromfile(folder/(name+'.faces'),'<f4').reshape(-1,3,3)
        if clip is not None:
            lo,hi=clip
            data=data[((data.max(axis=1)>=lo)&(data.min(axis=1)<=hi)).all(axis=1)]
        self.bounds=data.min(axis=(0,1)),data.max(axis=(0,1))
        self.occ=rtcore_scene.EmbreeScene()
        self.faces=mc.TriangleMesh(self.occ,np.ascontiguousarray(data))
        ab=np.concatenate((data,np.roll(data,-1,axis=1)),axis=2).reshape(-1,6)
        ab=np.unique(ab,axis=0)
        live=np.max(np.abs(ab[:,3:]-ab[:,:3]),axis=1)>1.e-6
        self.a=ab[live,:3].copy()
        self.b=ab[live,3:].copy()
    def hits(self,other,r,t):
        a,b=self.a@r+t,self.b@r+t
        u,v=other.bounds
        mask=((np.minimum(a,b)<=v)&(np.maximum(a,b)>=u)).all(axis=1)
        if not mask.any():return np.empty((0,3),'f')
        a=a[mask]
        edge=b[mask]-a
        length=np.linalg.norm(edge,axis=1)
        dir=edge/length[:,None]
        ray=other.occ.run(a,dir,dists=length.copy(),query='DISTANCE')
        touched=(ray>1.e-6)&(ray<length-.00001)
        return a[touched]+dir[touched]*ray[touched,None]

def limits(pos):
    return ' '.join(f'{a:.3f}..{b:.3f}' for a,b in zip(pos.min(axis=0),pos.max(axis=0)))

def check(name,detail,step):
    visitor=Shape(name)
    if name=='cab':
        z=7.1
        lower,upper=24.63,30.558
    elif name=='falls':
        z=3.62
        lower,upper=8.616,29.3
    else:
        z=6.5
        lower,upper=4.8,24.63
    static=Shape('stand',([-22.1,lower,-z],[23.66,upper,z]))
    for bay in range(2):
        bad=[]
        n=0
        line=motion[motion[:,0]==bay][::step]
        for j,u,x,h,roll,bot,top in line:
            a=roll if name in ('yoke','box') else 0
            c=np.cos(a)
            s=np.sin(a)
            f=top-bot if name=='falls' else 1
            r=np.array([[c,s,0],[-s*f,c*f,0],[0,0,1]],'f')
            t=np.array([x,bot if name=='falls' else 0 if name=='cab' else h,0],'f')
            q=np.linalg.inv(r)
            first=visitor.hits(static,r,t)
            second=static.hits(visitor,q,-t@q)@r+t
            hits=np.concatenate([first,second])
            if not len(hits):continue
            bad.append(u)
            if detail and len(bad)<5:print(f'  span {u:6.4f}, {len(hits)} intersections, XYZ',limits(hits))
            if n<len(hits):n,where,p=len(hits),limits(hits),u
        if n:print(f'{name:6s} bay {bay}  {len(bad)}/{len(line)} impacted stations, peak {n} hits at {p:.4f}, XYZ {where}',flush=True)
        else:print(f'{name:6s} bay {bay}  {len(line)}/{len(line)} stations clear',flush=True)

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--step',type=int,default=1)
    args.add_argument('--detail',action='store_true')
    args.add_argument('assembly',nargs='*',default=['box','yoke','falls','cab'])
    opts=args.parse_args()
    for part in opts.assembly:check(part,opts.detail,opts.step)
