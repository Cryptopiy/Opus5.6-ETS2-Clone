"""Прогон игры Kammweg с кадрами.

python Tools/claude/run.py ИМЯ [-r 1600x900] [-m 48] [-n 300] [--exe Claude/Kammweg.exe]
       [--src Source] [--bench] [--headless] [--audio] [--sheet 3] -- опции RenderTest через пробел

Кадры, журнал и общий лист складываются в Temp/claude/ИМЯ*.  Код 1, если есть ошибки движка.
"""
import argparse,os,subprocess as sp,sys,time
from pathlib import Path
root=Path(__file__).resolve().parents[2]
for s in (sys.stdout,sys.stderr): s.reconfigure(encoding='utf-8',errors='replace',line_buffering=True)

def environment(profile):
    e=dict(os.environ);t=root/'Temp'
    e.update(TEMP=str(t),TMP=str(t),TMPDIR=str(t),PYTHONDONTWRITEBYTECODE='1',
        DOTNET_CLI_HOME=str(t/'dotnet'),NUGET_PACKAGES=str(root/'Tools/nuget'),NUGET_HTTP_CACHE_PATH=str(t/'nuget'),
        NUGET_PLUGINS_CACHE_PATH=str(t/'nuget-plugins'),DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1',
        APPDATA=str(root/'Profiles'/profile),LOCALAPPDATA=str(root/'Profiles/local'),XDG_CACHE_HOME=str(t/'cache'),
        DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER='1',MSBUILDDISABLENODEREUSE='1',DOTNET_PROCESSOR_COUNT='4',
        DOTNET_EnableDiagnostics='0',HOME=str(root/'Profiles'),GODOT_USER_HOME=str(root/'Profiles/Godot'),
        PYTHONIOENCODING='utf-8',PYTHONUTF8='1')
    Path(e['APPDATA']).mkdir(parents=True,exist_ok=True)
    return e

class OneGame:
    """Одна копия Kammweg на компьютер: она занимает 14–16 ГБ. Остальные прогоны ждут здесь."""
    def __enter__(s):
        # Очередь по времени прихода: билет с номером процесса, билет умершего процесса не считается.
        import msvcrt
        desk=root/'Temp/claude/tickets';desk.mkdir(exist_ok=True)
        first='0' if os.environ.get('KAMMWEG_FIRST') else '1'
        s.ticket=desk/f'{first}-{time.time():.2f}-{os.getpid()}';s.ticket.write_text('')
        s.f=open(root/'Temp/claude/game.lock','a+');t=time.time();said=0
        while True:
            if s.front(desk):
                try:s.f.seek(0);msvcrt.locking(s.f.fileno(),msvcrt.LK_NBLCK,1);break
                except OSError:pass
            if time.time()-t-said>120:said=time.time()-t;print(f'жду другую копию Kammweg {said:.0f} с')
            time.sleep(.6)
        try:s.ticket.unlink(missing_ok=True)
        except OSError:pass
        return s
    def front(s,desk):
        import ctypes
        k=ctypes.windll.kernel32
        try:queue=sorted(desk.iterdir(),key=lambda f:(f.name[0],float(f.name.split('-')[1])))
        except (OSError,IndexError,ValueError):return False
        for f in queue:
            if f==s.ticket:return True
            h=k.OpenProcess(0x1000,False,int(f.name.split('-')[2]))
            if h:
                code=ctypes.c_ulong();k.GetExitCodeProcess(h,ctypes.byref(code));k.CloseHandle(h)
                if code.value==259:return False
            try:f.unlink(missing_ok=True)
            except OSError:pass   # билет в этот же миг снимает другой процесс
        return True
    def __exit__(s,*a):
        import msvcrt
        s.f.seek(0);msvcrt.locking(s.f.fileno(),msvcrt.LK_UNLCK,1);s.f.close()

def main():
    argv=sys.argv[1:]
    extra=[]
    if '--' in argv:
        k=argv.index('--');extra=argv[k+1:];argv=argv[:k]
    p=argparse.ArgumentParser(description=__doc__,formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('name');p.add_argument('-r','--resolution',default='1600x900')
    p.add_argument('-m','--fps',default='48');p.add_argument('-n','--limit',default='400')
    p.add_argument('--exe');p.add_argument('--src',default='Source');p.add_argument('--profile',default='app')
    p.add_argument('--bench',action='store_true');p.add_argument('--headless',action='store_true')
    p.add_argument('--audio',action='store_true');p.add_argument('--sheet',type=int,default=0)
    p.add_argument('--width',type=int,default=640);p.add_argument('--max-min',type=float,default=8)
    p.add_argument('--keep',action='store_true')
    p.add_argument('--stop-after',type=int,default=0,help='закрыть свою игру, когда готово столько кадров')
    a=p.parse_args(argv)
    out=root/'Temp'/'claude';out.mkdir(parents=True,exist_ok=True)
    shot=out/f'{a.name}.png';log=out/f'{a.name}.log'
    for f in out.glob(f'{a.name}*.png'):
        tail=f.stem[len(a.name):]
        if tail=='' or (tail[0]=='-' and tail[1:].split('.')[0].isdigit()):f.unlink()
    if log.exists():log.unlink()
    engine=next((root/'Tools').glob('Godot_v4.8*win64/Godot*win64.exe'))
    src=(root/a.src).resolve()
    cmd=[str((root/a.exe).resolve())] if a.exe else [str(engine),'--path',str(src)]
    cwd=Path(cmd[0]).parent if a.exe else src
    if a.headless:cmd.append('--headless')
    else:cmd+=['--windowed','--resolution',a.resolution,'--position','20,40','--max-fps',a.fps,'--disable-vsync']
    if int(a.limit):cmd+=['--quit-after',a.limit]
    if not a.audio:cmd+=['--audio-driver','Dummy']
    cmd+=['--log-file',str(log),'--']
    if not a.headless:cmd.append('shot='+str(shot))
    cmd+=extra
    full=cmd
    t=time.time()
    info=sp.STARTUPINFO();info.dwFlags=sp.STARTF_USESHOWWINDOW;info.wShowWindow=4
    import contextlib
    with (contextlib.nullcontext() if a.headless else OneGame()),(out/f'{a.name}.txt').open('w',encoding='utf-8') as f:
        child=sp.Popen(full,cwd=cwd,env=environment(a.profile),stdout=f,stderr=sp.STDOUT,startupinfo=info)
        last=out/(a.name+(f'-{a.stop_after-1}' if a.stop_after>1 else '')+'.png')
        while child.poll() is None:
            time.sleep(.5)
            if a.stop_after and last.exists() and time.time()-last.stat().st_mtime>2.5:
                child.terminate();child.wait();child.returncode=0   # задание Windows закрывает игру вместе с очередью
                break
        code=child.returncode
    text=log.read_text(encoding='utf-8',errors='replace') if log.exists() else ''
    tail=(out/f'{a.name}.txt').read_text(encoding='utf-8',errors='replace')
    faults=[l for l in text.splitlines() if l.startswith(('SHADER ERROR','ERROR:','SCRIPT ERROR','Unhandled'))]
    shots=sorted((f for f in out.glob(f'{a.name}*.png') if '.' not in f.stem),key=lambda f:int(f.stem[len(a.name)+1:] or 0))
    for l in tail.splitlines():
        if l.startswith('[gpu]') and ('код' in l or 'ждал' in l):print(l)
    hubs=[l for l in text.splitlines() if l.startswith(('Hub','Impact ','Flow ','Contact '))]
    for l in hubs[:8]:print(l)
    print(f'{a.name}: код {code}, кадров {len(shots)}, ошибок {len(faults)}, {time.time()-t:.0f} с')
    for l in faults[:6]:print('  ',l[:300])
    if a.sheet and shots:print('лист',sheet(shots,out/f'{a.name}_sheet.jpg',a.sheet,a.width))
    return 1 if code or faults else 0

def sheet(files,target,columns,width):
    from PIL import Image,ImageDraw
    ims=[]
    for f in files:
        im=Image.open(f).convert('RGB');im=im.resize((width,round(im.height*width/im.width)),Image.LANCZOS)
        ImageDraw.Draw(im).text((6,4),f.stem,fill=(255,230,80),stroke_width=2,stroke_fill=(0,0,0));ims.append(im)
    h=ims[0].height;rows=(len(ims)+columns-1)//columns
    board=Image.new('RGB',(columns*width,rows*h))
    for i,im in enumerate(ims):board.paste(im,(i%columns*width,i//columns*h))
    board.save(target,quality=88);return target
if __name__=='__main__':sys.exit(main())
