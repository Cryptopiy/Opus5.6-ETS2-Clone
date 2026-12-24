"""Запись звука игры по этапам и разбор спектра. Звук пишется с внутренней шины, колонки молчат.

python Tools/claude/listen.py ИМЯ [--src Source | --exe Claude/Kammweg.exe]   → Temp/claude/ИМЯ.wav, ИМЯ_звук.jpg, таблица
"""
import argparse,subprocess as sp,sys
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[2];tmp=root/'Temp/claude'
sys.path.insert(0,str(root/'Tools/pylib'))
# подпись, метка, скорость м/с, вид, погода, время
S=[('крейсер 80, кабина',1118,22,'cab',1,3),('тоннель, кабина',2180,20,'cab',1,3),('крейсер 80, снаружи',17000,22,'follow',1,3),
   ('гроза, кабина',7710,19,'cab',5,3),('гроза, снаружи',7710,19,'follow',5,3),('морось, кабина',8330,19,'cab',4,3),('ночь, кабина',17000,22,'cab',1,6)]
def bands(x,fs):
    from numpy.fft import rfft,rfftfreq
    m=x.mean(1);n=4096;w=np.hanning(n)
    p=np.mean([np.abs(rfft(m[i:i+n]*w))**2 for i in range(0,len(m)-n,n//2)],0);f=rfftfreq(n,1/fs)
    tot=p.sum();e=lambda a,b:10*np.log10(p[(f>=a)&(f<b)].sum()/tot+1e-9)
    return [e(20,120),e(120,500),e(500,2000),e(2000,8000),e(8000,20000)],(f*p).sum()/tot
def main():
    a=argparse.ArgumentParser();a.add_argument('name');a.add_argument('--src',default='Source');a.add_argument('--exe');a.add_argument('--truck',default='Veldra');a.add_argument('--only-read',action='store_true');a=a.parse_args()
    c=lambda i:','.join(str(s[i]) for s in S);frames=330
    if not a.only_read:
        where=['--exe',a.exe] if a.exe else ['--src',a.src]
        sp.run([sys.executable,str(root/'Tools/claude/run.py'),a.name,*where,'-r','640x360','-m','60','-n',str(len(S)*frames+120),'--',
            'drive','film','auto','listen','bench','traffic=2',f'truck={a.truck}','trailer=Curtain','points='+c(1),'v=20','views='+','.join('seat' if s[3]=='cab' else s[3] for s in S),
            'skies='+c(4),'hours='+c(5),f'frames={frames}'])
    from scipy.io import wavfile
    wav=next(p for p in (tmp/(a.name+'.wav'),) if p.exists());fs,x=wavfile.read(wav);x=x.astype(float)/32768
    print(f'{wav.name}: {len(x)/fs:.1f} с, {fs} Гц, пик {20*np.log10(abs(x).max()+1e-9):.1f} дБ, срезанных отсчётов {(abs(x)>.999).sum()}')
    from PIL import Image,ImageDraw,ImageFont
    n=2048;hop=512;m=x.mean(1);w=np.hanning(n)
    sg=np.array([np.abs(np.fft.rfft(m[i:i+n]*w)) for i in range(0,len(m)-n,hop)]).T;f=np.fft.rfftfreq(n,1/fs)
    rows=np.geomspace(25,16000,360);im=np.array([sg[np.searchsorted(f,r)] for r in rows[::-1]]);im=20*np.log10(im+1e-4);im=np.clip((im+45)/85,0,1)
    pic=Image.fromarray((np.stack([im**.8,im**1.6,im*.55+.2*(1-im)],-1)*255).astype(np.uint8)).resize((1800,520))
    d=ImageDraw.Draw(pic);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',15);step=len(x)/len(S)
    # Границы этапов берём из журнала кадров игры, а не поровну: тяжёлые сцены идут дольше.
    csv=tmp/(a.name+'.csv');cuts=[(step*i/fs,step*(i+1)/fs) for i in range(len(S))]
    if csv.exists():
        r=np.genfromtxt(csv,delimiter=',',names=True,encoding='utf-8-sig');t=np.cumsum(r['elapsed_ms'])*.001;t-=t[min(11,len(t)-1)]
        cuts=[(max(0,t[r['cut']==k][0]),t[r['cut']==k][-1]) for k in np.unique(r['cut'])][:len(S)]
    for i,(s,(t0,t1)) in enumerate(zip(S,cuts)):
        seg=x[int((t0+1.2)*fs):int((t1-.1)*fs)]
        b,cent=bands(seg,fs);r=20*np.log10(np.sqrt((seg**2).mean())+1e-9);side=20*np.log10(np.sqrt(((seg[:,0]-seg[:,1])**2).mean())+1e-9)
        print(f'{s[0]:22s} уровень {r:6.1f} дБ, разность каналов {side:6.1f}, полосы 20–120/–500/–2к/–8к/–20к: '+' '.join(f'{v:5.1f}' for v in b)+f', центр {cent:5.0f} Гц')
        d.line([(1800*i/len(S),0),(1800*i/len(S),520)],fill='white');d.text((1800*i/len(S)+5,5),s[0],font=font,fill='white')
    pic.save(tmp/(a.name+'_звук.jpg'),quality=90);print(tmp/(a.name+'_звук.jpg'))
if __name__=='__main__':main()
