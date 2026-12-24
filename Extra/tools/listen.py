"""Разбор записи микшера: python tools/listen.py <mix.wav> <журнал с INFO mark>. Уровень RMS, пик, доля энергии по полосам."""
import sys,re,wave,numpy as np
with wave.open(sys.argv[1]) as f:sr=f.getframerate();ch=f.getnchannels();x=np.frombuffer(f.readframes(f.getnframes()),'<i2').astype('f8').reshape(-1,ch).mean(1)/32768
M=[(a,float(b)) for a,b in re.findall(r'INFO mark (\w+) ([\d.]+)',open(sys.argv[2],encoding='utf-8',errors='replace').read())]
print('длина %.1f с, пик %.3f, отсчётов у предела %d'%(len(x)/sr,np.abs(x).max(),(np.abs(x)>.995).sum()))
print('%-13s %7s %7s   %s'%('участок','RMS dB','пик dB','доли полос: <120, 120-500, 500-2k, 2-6k, >6k Гц, %'))
for i,(n,t) in enumerate(M):
    e=M[i+1][1] if i+1<len(M) else len(x)/sr;s=x[int((t+.35)*sr):int(e*sr)]
    if len(s)<sr*.3:s=x[int(t*sr):int(e*sr)]
    if not len(s):continue
    P=np.abs(np.fft.rfft(s*np.hanning(len(s))))**2;h=np.fft.rfftfreq(len(s),1/sr);T=P.sum()+1e-20
    b=[P[(h>=a)&(h<c)].sum()/T*100 for a,c in[(0,120),(120,500),(500,2000),(2000,6000),(6000,9e9)]]
    print('%-13s %7.1f %7.1f   %s'%(n,10*np.log10((s**2).mean()+1e-14),20*np.log10(np.abs(s).max()+1e-9),' '.join('%5.1f'%q for q in b)))
