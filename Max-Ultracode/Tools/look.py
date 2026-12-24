"""Private test runner. Uses a unique project profile, one game process per test."""
import subprocess as sp,sys,time,pathlib,os,argparse
from pathlib import Path
root=Path(__file__).resolve().parents[1]
os.chdir(root)
p=argparse.ArgumentParser()
p.add_argument('name');p.add_argument('options',nargs='*')
p.add_argument('-r','--resolution',default='1280x720')
p.add_argument('-b','--binary',action='store_true')
p.add_argument('-n','--limit',default='120')
p.add_argument('-m','--fps',default='40')
p.add_argument('-a','--audio',action='store_true')
p.add_argument('--driver',default='')
p.add_argument('--verbose',action='store_true')
p.add_argument('--timeout',type=int,default=120)
args=p.parse_intermixed_args()
assert os.getenv('APPDATA','').startswith(str(root)), 'dot-source Tools/Local.ps1 before look.py'
output=root/'Temp'/f'{args.name}.png'
log=output.with_suffix('.log')
if output.exists(): output.unlink()
cmd=[str(root/'Windows/Kammweg.exe')] if args.binary else [str(next((root/'Tools').glob('Godot*/*win64.exe'))),'--path',str(root/'Source')]
cmd+=['--log-file',str(log),'--windowed','--resolution',args.resolution,'--position','20,40','--max-fps',args.fps,'--disable-vsync']
if args.verbose or (root/'Temp'/'trace-load').exists():
 cmd.append("--verbose")
 os.environ["DOTNET_EnableDiagnostics"]="1"
if int(args.limit): cmd+=['--quit-after',args.limit]
if not args.audio:cmd+=['--audio-driver','Dummy']
if args.driver:cmd+=['--rendering-driver',args.driver]
cmd+=['--','shot='+str(output),*args.options]
begin=time.monotonic()
with output.with_suffix('.txt').open('w',encoding='utf-8') as out:
 game=sp.Popen(cmd,cwd=root/('Windows' if args.binary else 'Source'),stdout=out,stderr=out)
 output.with_suffix('.pid').write_text(str(game.pid),encoding='utf-8')
 print('Kammweg',game.pid,' '.join(args.options),flush=True)
 try:
  warned=False
  retired=0
  while game.poll() is None:
   try: game.wait(timeout=2)
   except sp.TimeoutExpired:
    if time.monotonic()-begin>args.timeout:raise
    if not retired and log.exists() and 'Scene exit' in log.read_text(encoding="utf-8",errors="replace")[-512:]:
     retired=time.monotonic()
    if retired and not warned and time.monotonic()-retired>9:
     warned=True
     import psutil
     try:
      own=psutil.Process(game.pid)
      snapshot=[f'{game.pid}   {own.name()}   memory={own.memory_info().rss}']
      snapshot.extend(str(u) for u in own.threads())
      output.with_suffix('.shutdown').write_text('\n'.join(snapshot))
     except psutil.Error: pass
     print("Scene retired. Waiting for native termination.",game.pid,flush=True)
     if game.poll() is not None:break
 except sp.TimeoutExpired:
  game.terminate();game.wait()
  print('Kammweg timed out')
s=log.read_text(encoding='utf-8',errors='replace') if log.exists() else output.with_suffix('.txt').read_text(encoding='utf-8',errors='replace')
print(s[:4400] if len(s)<4600 else s[:3300]+' ... '+s[-1100:])
print('Exit code',game.returncode,'in',round(time.monotonic()-begin,2),'s')
faults=[msg for msg in s.splitlines() if msg.startswith(('SHADER ERROR','ERROR:','SCRIPT ERROR:','Unhandled exception'))]
if faults:print('Game errors',len(faults),*faults[:3],sep=' | ')
sys.exit(1 if game.returncode or faults or not output.exists() else 0)
