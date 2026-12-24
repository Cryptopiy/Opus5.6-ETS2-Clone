"""Съёмка краш-теста: каждая строка плана это удар:скорость[:тягач:прицеп];вид+вид;небо;час;кадры через точку.
python Tools/claude/crash.py ИМЯ ПАПКА_ИСХОДНИКОВ тягач прицеп "Full:90;impact;1;6;6.10.20.40.80.120" ... [-- опции run.py]"""
import sys,subprocess as sp
from pathlib import Path
root=Path(__file__).resolve().parents[2]
a=sys.argv[1:];extra=[]
if '--' in a:k=a.index('--');extra=a[k+1:];a=a[:k]
name,snap,truck,trailer=a[:4];rows=[r.split(';') for r in a[4:]]
K=len(rows[0][4].split('.'));assert all(len(r[4].split('.'))==K for r in rows)
V=[];S=[];H=[];F=[];P=[];L=[]
def lens_of(v):
    """T:x:y:z:x:y:z:угол — камера в осях тягача, S:… — в осях прицепа."""
    if ':' not in v:L.append(['-1','0','0','0','0','0','0','50']);return v
    q=v.split(':');L.append([{'T':'1','S':'2'}[q[0]],*q[1:7],q[7]]);return 'circle'
for hit,view,sky,hour,fr in rows:
    P.append(hit);f=fr.split('.');vs=view.split('+')
    for i in range(K):V.append(lens_of(vs[min(i,len(vs)-1)]));S.append(sky);H.append(hour);F.append(f[i])
n=sum(map(int,F))+160+60*len(rows)
o=dict(r='1600x900',width='560',sheet=str(K),lead='.1')
for e in [e for e in extra if e.split('=')[0] in o]:o[e.split('=')[0]]=e.split('=',1)[1];extra.remove(e)
flags=[e for e in extra if e.startswith('--')];game=[e for e in extra if not e.startswith('--')]
cmd=[sys.executable,str(root/'Tools/claude/run.py'),name,'--src',snap,'-r',o['r'],'-m','60','-n',str(n),'--sheet',o['sheet'],'--width',o['width'],*flags,'--','drive','auto','traffic=0',
 'truck='+truck,'trailer='+trailer,'test=100','points=20200','views='+','.join(V),'skies='+','.join(S),'hours='+','.join(H),'frames='+','.join(F),'fixed=60','continuous','lead='+o['lead'],f'takes={K}','plan='+','.join(P),*([k+'='+','.join(l[i] for l in L) for i,k in enumerate(['attach','localx','localy','localz','aimx','aimy','aimz','fov'])] if any(l[0]!='-1' for l in L) else []),*(['film'] if 'nofilm' not in game else []),*[g for g in game if g!='nofilm']]
import os,json
if os.environ.get('DRY'):print(json.dumps(cmd));sys.exit()
r=sp.run(cmd,cwd=root,capture_output=True)
out=(r.stdout+r.stderr).decode('utf-8','replace')
(root/f'Temp/claude/{name}.out').write_text(out,encoding='utf-8')
log=root/f'Temp/claude/{name}.log'
print('\n'.join(l[:230] for l in out.splitlines() if 'жду' not in l)[-3500:])
if log.exists():
    for l in log.read_text(encoding='utf-8',errors='replace').splitlines():
        if l.startswith('Wreckage') or 'xception' in l or 'ERROR' in l:print(l[:240])
