"""Cross-section test of the actual exported mechanical assemblies.
Run after a fresh headless -- transfer=<workspace>/Temp/probes part=0123456.
Frame of reference is kingpin X,Z, wheels on Y=0, nominal suspension. This checks
both edge sets against the opposing surface, excluding the intended seat contact.
"""
from pathlib import Path
import numpy as np
from embreex import rtcore_scene, mesh_construction as mc
import argparse, time

src=Path(__file__).resolve().parents[1]/'Temp/probes'
names=['Veldra','Rovant','Brannar','Curtain','Tanker','Container','Lowbed']

class Assembly:
    def __init__(self,index):
        self.name=names[index]
        f=np.fromfile(src/f'{index}.faces','<f4').reshape(-1,3,3)
        if index<3:f[:,:,2]-=[3.40,3.41,3.6][index]
        # Include the longest edge spanning the test area, even if neither end lies inside.
        lo=f.min(axis=1)
        hi=f.max(axis=1)
        # Axial dimension of either chassis below the hitch stays within a radius of 2.6m.
        mask=((hi[:,2]>-2.67)&(lo[:,2]<2.67))
        if index<3:mask &= (hi[:,1]>.32)&((hi[:,1]>1.04)|(hi[:,2]>-1.6))
        else:mask &= (lo[:,1]<1.263)|(lo[:,2]<-.07)
        self.faces=f[mask].copy()
        self.bounds=self.faces.min(axis=(0,1)),self.faces.max(axis=(0,1))
        self.occ=rtcore_scene.EmbreeScene()
        self.mesh=mc.TriangleMesh(self.occ,self.faces)
        p=self.faces.reshape(-1,3)
        e=np.roll(self.faces,-1,axis=1).reshape(-1,3)-p
        l=np.linalg.norm(e,axis=1)
        live=l>1.e-5
        self.p=p[live]
        self.l=l[live]
        self.dir=e[live]/self.l[:,None]

    def hits(self,other,r):
        o=self.p@r
        d=self.dir@r
        l=self.l
        a,b=other.bounds
        g=o+d*l[:,None]
        live=(np.maximum(o,g)>=a).all(axis=1)&(np.minimum(o,g)<=b).all(axis=1)
        if not live.any():return np.empty((0,3),'f')
        p=o[live]
        d=d[live]
        l=l[live]
        at=other.occ.run(p,d,dists=l.copy(),query='DISTANCE')
        touched=(at>=0)&(at<l-.000004)
        hit=p[touched]+d[touched]*at[touched,None]
        # Greased saddle, bore and skid of the trailer intentionally touch.
        hit=hit[(hit[:,0]**2+hit[:,2]**2>.685**2)|(hit[:,1]<1.043)|(hit[:,1]>1.217)]
        return hit

def limits(f):
    return ' '.join(f'{v:+.3f}..{w:+.3f}' for v,w in zip(f.min(axis=0),f.max(axis=0)))

def test(i,j,angles):
    n=0
    worst=-1
    bad=[]
    for deg in angles:
        s=np.sin(np.deg2rad(deg))
        c=np.cos(np.deg2rad(deg))
        r=np.array([[c,0,s],[0,1,0],[-s,0,c]],'f')
        hits=np.concatenate([i.hits(j,r),j.hits(i,r.T)@r],axis=0)
        if not len(hits):continue
        n+=len(hits)
        bad.append(deg)
        if len(hits)>worst:
            worst=len(hits)
            worstdeg=deg
            area=limits(hits)
        if options.details:
            print(f'  {deg:6.1f}° {len(hits):5d}  semi '+limits(hits)+'  Tractor '+limits(hits@r.T))
    if n:print(f' {i.name:<9} {j.name:<10} {len(bad):3d}/{len(angles)}   first {min(bad,key=abs):+6.1f}°   peak {worstdeg:+6.1f}° {worst:5d}  semi '+area,flush=True)
    else:print(f' {i.name:<9} {j.name:<10}   0/{len(angles)} intersections',flush=True)
    return len(bad)

if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--tractors',default='012')
    args.add_argument('--trailers',default='3456')
    args.add_argument('--step',type=float,default=10)
    args.add_argument('--angles',type=str,default='')
    args.add_argument('--details',action='store_true')
    options=args.parse_args()
    clock=time.perf_counter()
    if options.angles:angles=[float(i) for i in options.angles.split(',')]
    else:
        positive=np.arange(options.step,np.rad2deg(1.28),options.step).tolist()+[np.rad2deg(1.28)]
        angles=[0.]+positive+[-s for s in positive]
    print('Tractor    Trailer    Contacts / orientations  XYZ in m',flush=True)
    fleet={k:Assembly(int(k)) for k in options.tractors+options.trailers}
    bad=sum(test(fleet[i],fleet[j],angles) for i in options.tractors for j in options.trailers)
    print(f'{time.perf_counter()-clock:.2f} s, {bad} out of {len(angles)*len(options.tractors)*len(options.trailers)} rig poses have overlaps')
