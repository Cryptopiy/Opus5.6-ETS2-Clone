"""Компиляция C# в рабочей копии.  python Tools/claude/make.py [ИМЯ ветки, иначе Source]"""
import subprocess as sp,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from run import environment,root
name=sys.argv[1] if len(sys.argv)>1 else ''
src=root/'Work/claude/ws'/name if name else root/'Source'
r=sp.run(['dotnet','build','Kammweg.csproj','-c','Debug','-m:1','--disable-build-servers','-p:UseSharedCompilation=false','--nologo','-v:q'],
    cwd=src,env=environment('app'),capture_output=True,text=True,encoding='utf-8',errors='replace')
seen=set()
for l in (r.stdout+r.stderr).splitlines():
    if ('error' in l or 'warning' in l) and l not in seen:
        seen.add(l);print(l.replace(str(src),'').split(' [')[0][:300])
print('сборка',src.name,'успешна' if r.returncode==0 else 'НЕ ПРОШЛА')
sys.exit(r.returncode)
