"""Импорт новых текстур в рабочей копии. python Tools/claude/folk/imp.py [ветка]"""
import sys,subprocess as sp,time
from pathlib import Path
root=Path(__file__).resolve().parents[3];sys.path.insert(0,str(root/'Tools/claude'))
from run import environment
name=sys.argv[1] if len(sys.argv)>1 else 'people2';src=root/'Work/claude/ws'/name;engine=next((root/'Tools').glob('Godot_v4.8*win64/Godot*console.exe'));t=time.time()
r=sp.run([str(engine),'--headless','--path',str(src),'--import','--log-file',str(root/'Temp/claude/people2_import.log')],cwd=src,env=environment('app'),capture_output=True,text=True,encoding='utf-8',errors='replace')
bad=[l for l in (r.stdout+r.stderr).splitlines() if 'ERROR' in l or 'rror:' in l];print('импорт',r.returncode,round(time.time()-t),'с');print('\n'.join(bad[:12]))
