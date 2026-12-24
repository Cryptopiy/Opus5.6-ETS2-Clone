"""Motion and composition checks of tracking shots from a FrameMonitor CSV."""
import argparse, csv
from pathlib import Path
import numpy as np

def measure(name,station,join):
    f=Path(__file__).resolve().parents[1]/'Temp'/f'{name}.csv'
    data={}
    with f.open('r',encoding='utf-8-sig') as file:
        for record in csv.DictReader(file):
            data.setdefault(0 if join else int(record["cut"]),[]).append({k:float(v) for k,v in record.items() if v is not None})
    for cut,records in data.items():
        if len(records)<3:continue
        def cols(*names):return np.array([[r[k] for k in names] for r in records])
        at=cols('station').ravel()
        arm=cols('eyeX','eyeY','eyeZ')
        aim=cols('aimX','aimY','aimZ')
        heading=np.degrees(np.arccos(np.clip(np.einsum('ij,ij->i',aim[:-1],aim[1:]),-1,1)))
        jump=np.linalg.norm(np.diff(arm,axis=0),axis=-1)
        zoom=cols('fov').ravel()
        change=np.abs(np.diff(zoom))
        limit=cols('left','bottom','right','top')*np.array([-1,-1,1,1])
        print(f'{name} {cut}: {round(at[0])}…{round(at[-1])} m  {len(at)}fr  distal [{",".join("%.3f"%x for x in limit.max(axis=0))}] out={np.sum(limit.max(axis=1)>1)}   '
              f'lens {zoom.min():.1f}..{zoom.max():.1f}  peak step {change.max():.2f}° / {jump.max():.2f}m / {heading.max():.2f}°')
        if station:
            for title,val in (('lens',change),('eye',jump),('aim',heading)):
                j=np.argmax(val)
                print(' ',title,f'95% {np.percentile(val,95):.3f}, max. at {at[j]:.2f} frame {j} {arm[j].round(1)} -> {arm[j+1].round(1)} {zoom[j]:.2f}° -> {zoom[j+1]:.2f}°')

if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument('run',nargs='+')
    p.add_argument('-s',action="store_true")
    p.add_argument('-j',action="store_true")
    args=p.parse_args()
    for name in args.run:measure(name,args.s,args.j)
