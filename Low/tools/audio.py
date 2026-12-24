import glob,wave,numpy as np
for f in sorted(glob.glob('check/звук/*.wav')):
    w=wave.open(f); r=w.getframerate(); a=np.frombuffer(w.readframes(w.getnframes()),np.int16)/32768
    if not len(a): print(f,'пусто'); continue
    db=lambda x:20*np.log10(max(x,1e-6)); F=np.abs(np.fft.rfft(a*np.hanning(len(a))))**2; q=np.fft.rfftfreq(len(a),1/r); T=F.sum(); B=[(20,120),(120,500),(500,2000),(2000,8000),(8000,20000)]
    n=int(.05*r); env=[np.sqrt((a[i:i+n]**2).mean()) for i in range(0,len(a)-n,n)]
    print(f.split('звук')[-1][1:],f"{len(a)/r:.1f} с RMS {db(np.sqrt((a**2).mean())):.1f} дБ пик {db(abs(a).max()):.1f} клип {(abs(a)>.999).mean()*100:.2f}% центр {(q*F).sum()/T:.0f} Гц пик {q[F.argmax()]:.0f} Гц полосы",[float(round(100*F[(q>=l)&(q<h)].sum()/T,1)) for l,h in B],'огибающая дБ',[round(db(e)) for e in env[::max(1,len(env)//10)]])
