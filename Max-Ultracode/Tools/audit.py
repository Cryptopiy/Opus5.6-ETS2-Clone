"""Analyse a game bus recording, with a matching render timing table when present."""
import numpy as np
from pathlib import Path
from scipy.io import wavfile
from mic import rms,db
import sys
def measures(path):
 path=Path(path if '/' in path else 'Temp/'+path+'.wav')
 fs,pcm=wavfile.read(path)
 data=pcm.astype(float)/32768
 print(f'{path.stem} | {fs} Hz | {data.shape[1]} channels | {len(data)/fs:.2f} s | peak {db(data.max()):.2f} dB | rms {db(rms(data)):.2f} dB | clipped {np.sum(abs(data)>.999)}')
 def band(x):
  if len(x)<1024:return ''
  p=np.abs(np.fft.rfft(x.mean(axis=1)*np.hanning(len(x))))**2
  f=np.fft.rfftfreq(len(x),1/fs)
  ratio=lambda q:10*np.log10(1.e-10+np.sum(p[q])/max(np.sum(p),1.e-8))
  return 'rms %6.2f stereo(diff) %6.2f low250 %6.2f high3000 %6.2f'%(db(rms(x)),db(rms(x[:,1]-x[:,0])),ratio(f<250),ratio(f>=3000))
 csv=path.with_suffix('.csv')
 if csv.exists():
  report=np.genfromtxt(csv,delimiter=',',names=True,encoding='utf-8-sig')
  t=np.cumsum(report['elapsed_ms'])*.001
  t-=t[11]
  for k in np.unique(report['cut']):
   q=(report['cut']==k)
   begin=max(0,t[q][0]);end=t[q][-1]
   a=report[q]
   print('%02d %5.2f–%5.2f s %6.0f–%6.0f m T %.2f '%(k,begin,end,a['station'][0],a['station'][-1],a['tunnel'].mean())+band(data[int((begin+.4)*fs):int(end*fs)]))
 else:
  for i in range(len(data)//fs):print('%2ds'%i,band(data[fs*i:fs*(i+1)]))
for f in sys.argv[1:]:measures(f)
