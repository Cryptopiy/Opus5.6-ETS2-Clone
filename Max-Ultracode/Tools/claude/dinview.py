"""Разбор записей краш-теста (режим din): уровень, пик, полосы, центр спектра и лист спектрограмм.
python Tools/claude/dinview.py ПАПКА [ВЫХОД.jpg]"""
import sys,numpy as np
from pathlib import Path
from scipy import signal
from scipy.io import wavfile
d=Path(sys.argv[1]);order={'Full':0,'Offset':1,'Oblique':2,'Glance':3}
def key(p):
    n=p.stem.split('_')[0];h=n.rstrip('0123456789');return ((p.stem.split('_',1)+[''])[1],order.get(h,9),int(n[len(h):]))
rows=sorted(d.glob('*.wav'),key=key);out=[]
def kweight(x,fs):
    # Приближение взвешивания К из BS.1770: полка вверх от 1,5 кГц и срез снизу.
    b,a=signal.iirfilter(2,38/(fs/2),btype='highpass',ftype='butter');y=signal.lfilter(b,a,x)
    sos=signal.butter(1,1500,'highpass',fs=fs,output='sos');return y+.585*signal.sosfilt(sos,y)
print(f"{'запись':26} пик дБ  срез  LUFS 0-0,4  0,4-1,5  1,5-4 | доли дБ <150  150-800  0,8-3к  >3к | центр Гц первые 0,4 с / хвост")
for p in rows:
    fs,x=wavfile.read(p);x=x.astype(float)/32768
    m=x.mean(axis=1) if x.ndim>1 else x
    on=np.argmax(np.abs(m)>.02);m=m[max(0,on-200):]
    y=kweight(m,fs);L=lambda a,b:-.691+10*np.log10(np.mean(y[int(a*fs):int(b*fs)]**2)+1e-10)
    q=np.abs(np.fft.rfft(m))**2;f=np.fft.rfftfreq(len(m),1/fs);sh=[10*np.log10(q[(f>=a)&(f<b)].sum()/q.sum()) for a,b in [(20,150),(150,800),(800,3000),(3000,20000)]]
    def cen(z):
        s=np.abs(np.fft.rfft(z*np.hanning(len(z))));g=np.fft.rfftfreq(len(z),1/fs);return (s*g).sum()/max(1e-9,s.sum())
    print(f"{p.stem:26} {20*np.log10(np.abs(x).max()+1e-9):6.2f} {int((np.abs(x)>.999).sum()):5} {L(0,.4):9.1f} {L(.4,1.5):9.1f} {L(1.5,3.6):7.1f} | {sh[0]:9.1f} {sh[1]:8.1f} {sh[2]:7.1f} {sh[3]:6.1f} | {cen(m[:int(.4*fs)]):6.0f} {cen(m[int(.4*fs):]):6.0f}")
    out.append((p.stem,m,fs))
if len(sys.argv)>2:
    import matplotlib;matplotlib.use('Agg');import matplotlib.pyplot as plt
    c=3;r=(len(out)+c-1)//c;fig,ax=plt.subplots(r,c,figsize=(21,3.1*r),squeeze=False)
    for a in ax.ravel():a.axis('off')
    for a,(n,m,fs) in zip(ax.ravel(),out):
        a.axis('on');f,t,s=signal.spectrogram(m,fs,nperseg=1024,noverlap=768);a.pcolormesh(t,f/1000,10*np.log10(s+1e-12),vmin=-105,vmax=-35,cmap='magma',shading='auto');a.set_yscale('symlog',linthresh=.3);a.set_ylim(.03,18);a.set_xlim(0,3.5);a.set_title(n)
    plt.tight_layout();plt.savefig(sys.argv[2],dpi=66)
