"""Сборка решателя ткани."""
import sys,subprocess as sp
from pathlib import Path
root=Path(__file__).resolve().parents[3];sys.path.insert(0,str(root/'Tools/claude'))
from run import environment
r=sp.run(['dotnet','build','cloth.csproj','-c','Release','-o',str(root/'Temp/claude/people2_cloth'),f'-p:BaseIntermediateOutputPath={root}/Temp/claude/people2_obj/','--nologo','-v:q'],cwd=root/'Tools/claude/folk/cloth',env=environment('app'),capture_output=True,text=True,encoding='utf-8',errors='replace')
print('решатель',r.returncode,'' if r.returncode==0 else (r.stdout+r.stderr)[-1500:]);sys.exit(r.returncode)
