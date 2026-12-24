"""Съёмка набора неподвижных камер у дороги, машина стоит в стороне и в кадр не попадает.

python Tools/claude/cams.py ИМЯ камеры.json [-r ..] [--sheet 3] [--offset -39] [--extra "опции"] [--traffic 0]
Камера: [s, x, y, z, цельX, цельY, цельZ, fov, погода 0-7, время 0-6]
s — метка дороги, x вправо от оси, y вверх, z НАЗАД по ходу (вперёд — минус).
Погода: 0 Sun 1 Cloud 2 Overcast 3 Fog 4 Drizzle 5 Storm 6 Snow 7 After.  Файл может быть и строкой JSON.
"""
import json,sys,subprocess as sp
from pathlib import Path
a=sys.argv[1:]
def opt(k,d):
    if k in a:
        i=a.index(k);v=a[i+1];del a[i:i+2];return v
    return d
offset=float(opt('--offset','-39'));extra=opt('--extra','').split();traffic=opt('--traffic','0')
steps=int(opt('--frames','29'));name,src=a[0],a[1];rest=a[2:]
pts=json.loads(Path(src).read_text(encoding='utf-8') if Path(src).exists() else src)
c=lambda k:','.join(str(p[k]) for p in pts)
args=['drive','views=face','attach=3','shore=0','fixture='+c(0),'points='+','.join(str(p[0]+offset) for p in pts),
 'localx='+c(1),'localy='+c(2),'localz='+c(3),'aimx='+c(4),'aimy='+c(5),'aimz='+c(6),'fov='+c(7),
 'skies='+c(8),'hours='+c(9),'traffic='+traffic,'v=0','fixed=60',f'frames={steps}',*extra]
sys.exit(sp.call([sys.executable,str(Path(__file__).with_name('run.py')),name,'-n',str(len(pts)*steps+99),*rest,'--',*args]))
