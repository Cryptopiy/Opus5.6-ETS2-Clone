"""Рабочая копия исходников для одного направления.  python Tools/claude/ws.py ИМЯ [create|remove]

Код и шейдеры лежат в отдельной ветке git, текстуры, модели и импорт общие через junction.
"""
import _winapi,shutil,subprocess as sp,sys,os
from pathlib import Path
root=Path(__file__).resolve().parents[2];src=root/'Source'
def git(*a,cwd=src):return sp.run(['git',*a],cwd=cwd,check=True,capture_output=True,text=True,encoding='utf-8').stdout
def create(name):
    ws=root/'Work/claude/ws'/name
    if ws.exists():print('уже есть',ws);return
    ws.parent.mkdir(parents=True,exist_ok=True)
    git('worktree','add','-q','-b',name,str(ws),'main')
    for d in ('Textures','Outcrops','Fonts'):
        _winapi.CreateJunction(str(src/d),str(ws/d))
    for f in (src/'Audio').iterdir():
        if f.suffix in ('.dat','.wav'):shutil.copy2(f,ws/'Audio'/f.name)
    for f in src.glob('*.import'):shutil.copy2(f,ws/f.name)
    g=ws/'.godot';g.mkdir()
    for f in (src/'.godot').iterdir():
        if f.is_file():shutil.copy2(f,g/f.name)
    _winapi.CreateJunction(str(src/'.godot/imported'),str(g/'imported'))
    if (src/'override.cfg').exists() and not (ws/'override.cfg').exists():shutil.copy2(src/'override.cfg',ws/'override.cfg')
    print('готово',ws)
def remove(name):
    ws=root/'Work/claude/ws'/name
    for d in ('Textures','Outcrops','Fonts','.godot/imported'):
        p=ws/d
        if p.exists():os.rmdir(p)   # снимает только junction
    git('worktree','remove','--force',str(ws))
    print('убрано',ws)
if __name__=='__main__':
    n=sys.argv[1];(remove if 'remove' in sys.argv else create)(n)
