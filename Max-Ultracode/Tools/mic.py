"""Spectral measurements for editing field recordings and checking captured runs."""
import subprocess,sys
from pathlib import Path
import numpy as np
from scipy import signal
SRC=Path('Resources/Field')
RATE=44100
def read(name,rate=RATE,ch=1):
 f=Path(name) if '/' in str(name) or '\\' in str(name) else SRC/(str(name)+'.mp3')
 data=subprocess.check_output(['ffmpeg','-hide_banner','-loglevel','error','-i',str(f),'-f','f32le','-ac',str(ch),'-ar',str(rate),'-'],creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
 pcm=np.frombuffer(data,dtype='<f4').astype(np.float64)
 return pcm if ch==1 else pcm.reshape((-1,ch))
def db(x):return 20*np.log10(np.maximum(np.abs(x),.0000001))
def rms(x):return np.sqrt((x*x).mean())
def summary(name):
 x=read(str(name))
 print(Path(name).stem,len(x)/RATE,'s',round(db(rms(x)),2),'dB')
 code=' .:-=+*#%@'
 fmt=lambda a:''.join(code[int(min(9,max(0,(k+66)*.177)))] for k in a)
 stride=.1 if len(x)<18*RATE else .35 if len(x)<56*RATE else 1
 win=int(RATE*stride)
 k=len(x)//win
 level=np.sqrt(np.mean(np.square(x[:k*win].reshape((k,win))),axis=1))
 print(' RMS ',stride,fmt(db(level/max(level)*.1)))
 fft=signal.spectrogram(signal.decimate(x,6),fs=RATE/6,nperseg=3040,noverlap=1100,nfft=8192,mode='magnitude')
 f,t,s=fft
 a=s[(f>22)&(f<152)]
 i=np.argmax(a,axis=0)
 dom=f[(f>22)&(f<152)][i]
 print(' Low ',round(t[1]-t[0],3),' '.join(str(int(round(d))) for d in dom[:176]))
if __name__=='__main__':
 for key in sys.argv[1:] or list(sorted(SRC.glob('*.mp3'))):summary(key)
