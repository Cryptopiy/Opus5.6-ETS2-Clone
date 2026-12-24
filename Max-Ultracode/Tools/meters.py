"""Report only measured game frames. The first interval after each camera jump includes capture."""
from pathlib import Path
import numpy as np
from argparse import ArgumentParser
p=ArgumentParser()
p.add_argument('logs',nargs='+')
p.add_argument('-s','--skip',type=int,default=42)
p.add_argument('-v','--verbose',action='store_true')
p.add_argument('-a','--all',action='store_true')
q=p.parse_args()
for name in q.logs:
    path=Path(name) if '/' in name or name.endswith('.csv') else Path('Temp')/(name+'.csv')
    data=np.genfromtxt(path,delimiter=',',names=True,encoding='utf-8-sig')
    print(path.name)
    recorded=data[(data['frame']>q.skip)&(data['elapsed_ms']>0)]
    def summary(a,zone):
        if len(a)==0:return
        ms=a['elapsed_ms'];avg=ms.mean()
        slow=ms[np.argsort(-ms)[:int(np.ceil(len(ms)*.01))]].mean()
        print(f'{zone:>3}  {len(a):4}f {ms.sum()/1000:6.1f}s  {a["station"][0]:.1f} -> {a["station"][-1]:.1f} m ({a["kmh"].mean():.0f} km/h)  {1000/avg:5.1f} fps, low1% {1000/slow:5.1f}  ms avg {avg:5.2f} p50 {np.percentile(ms,50):5.2f} p95 {np.percentile(ms,95):5.2f} max {ms.max():5.1f}   game {a["game_ms"].mean():.2f}  calls {a["calls"].mean():.0f} tri {a["primitives"].mean()/1e6:.2f}M VRAM {a["video_mb"].max():.0f}MB')
        if q.verbose:
            print('    mean view CPU / GPU ms', '  '.join(f'{k[:-4]} {a[k].mean():.2f}/{a[k[:-4]+"_gpu"].mean():.2f}' for k in a.dtype.names if k.endswith('_cpu')))
    if not q.all:
        for i in np.unique(recorded['cut']):
            summary(recorded[recorded['cut']==i],str(int(i)))
    if q.all or len(np.unique(recorded['cut']))>1:
        summary(recorded,'all')
