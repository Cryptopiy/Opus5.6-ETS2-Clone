"""Уровни, спектр и щелчки звука по файлам: python tools/audio_check.py. Пишет tmp/claude/audio/*.wav и art/claude/звук.json."""
import os,sys,json,subprocess,wave,numpy as np
sys.stdout.reconfigure(encoding='utf8')
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));D=R+'/tmp/claude/audio';os.makedirs(D,exist_ok=True)
subprocess.run([R+'/node_modules/@esbuild/win32-x64/esbuild.exe',R+'/tests/audio.src.js','--bundle','--platform=node','--log-level=error','--outfile='+D+'/a.cjs'],check=True);subprocess.run([R+'/vendor/win64/node.exe',D+'/a.cjs',D],check=True);os.remove(D+'/a.cjs')
B=[(20,120),(120,500),(500,2000),(2000,8000),(8000,20000)];res={}
for f in sorted(os.listdir(D)):
    if not f.endswith('.wav'):continue
    w=wave.open(D+'/'+f);a=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,2).astype(float)/32768;m=a.mean(1);S=np.abs(np.fft.rfft(m*np.hanning(len(m))))**2;fr=np.fft.rfftfreq(len(m),1/48000);T=S[(fr>20)].sum();db=lambda x:float(round(20*np.log10(max(x,1e-6)),1));blk=np.abs(np.diff(m));edge=blk[959::960];sec=[db(np.sqrt((m[i:i+4800]**2).mean())) for i in range(0,len(m)-4800,4800)]
    res[f[:-4]]=dict(rms=db(np.sqrt((a**2).mean())),peak=db(np.abs(a).max()),clip=int((np.abs(a)>=.9985).sum()),dc=round(float(m.mean()),5),bands=[float(np.round(10*np.log10(S[(fr>=lo)&(fr<hi)].sum()/T),1)) for lo,hi in B],centroid=int((S*fr).sum()/S.sum()),seam=round(float(edge.mean()/blk[2::3].mean()),2),stereo=round(float(np.corrcoef(a.T)[0,1]),3),lo=min(sec),hi=max(sec));print(f[:-4].ljust(20),res[f[:-4]])
json.dump(res,open(R+'/art/claude/звук.json','w',encoding='utf8'),ensure_ascii=False,indent=1)
