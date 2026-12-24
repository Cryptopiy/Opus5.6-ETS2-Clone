"""Kammweg incremental sound-bank builder. Source recordings are CC0. Other cues
and engine harmonics are synthesized here from elementary sources at 44100 Hz.
PCM is packed into one resource for quick sample-accurate loop setup in Godot.
"""
import numpy as np
from scipy import signal
from scipy.interpolate import PchipInterpolator
from scipy.integrate import cumulative_trapezoid
from scipy.io import wavfile
from pathlib import Path
import json,struct,sys
from mic import read,db,rms,SRC,RATE

out=Path('Source/Audio')
out.mkdir(parents=True,exist_ok=True)
bank={}; rights={}
rng=np.random.default_rng(12878)
pi=np.pi
def axis(sec):return np.arange(int(sec*RATE))/RATE
def lin(x,*xy):return np.interp(x,*zip(*xy))
def gain(x,target=1):
 return x*(target/max(rms(x),.0000001))
def filt(x,cutoff,kind='lowpass',n=3):
 return signal.sosfilt(signal.butter(n,cutoff,fs=RATE,btype=kind,output='sos'),x)
def air(t,lo=25,hi=16500):
 return gain(filt(rng.normal(size=len(t)),[lo,hi],'bandpass'))
def sine(freq,t,offset=0):
 return np.sin(2*pi*freq*t+offset)
def tone(freq):
 return np.sin(np.cumsum(freq)*(2*pi/RATE))
def rise(t,start,width):
 x=np.clip((t-start)/width,0,1)
 return x*x*(3-2*x)
def fade(x,head=.003,tail=.043):
 t=np.arange(len(x))/RATE
 return x*rise(t,0,head)*rise(t[-1]-t,0,tail)
def cut(x,a,b):return x[int(a*RATE):int(b*RATE)]
def track(key):
 rights[str(key)]=json.loads((SRC/f'{key}.json').read_text('utf-8'))
 return read(str(key))
def loop(x,fade=.215):
 # Select the best seam by sliding a window against the uncut start.
 x=x-x.mean()
 n=int(fade*RATE)
 r=int(.045*RATE)
 ref=x[:n]
 region=x[-n-r:]
 corr=signal.correlate(region,ref,'valid',method='fft')
 energy=np.cumsum(np.r_[0,region*region])
 e=energy[n:]-energy[:-n]
 corr=corr/np.sqrt(np.dot(ref,ref)*e+1.e-11)
 off=np.argmax(corr)
 t=np.linspace(0,1,n)
 blend=.5-.5*np.cos(t*pi)
 a=x.copy()
 patch=region[off:off+n]
 final=(ref*blend+patch*(1.-blend))/np.sqrt(1.-2*blend*(1-blend)*(1.-max(0,corr[off])))
 return np.concatenate([a[n:len(a)-n-r+off],final])
def add(label,x,cycle=False,head=.003,tail=.045):
 x=gain(filt(x,21,'highpass',2),.153)
 if cycle:x=loop(x,cycle if type(cycle)==float else .18)
 else:x=fade(x,head,tail)
 x=.91*np.tanh(x*1.17)
 bank[label]=[x,cycle!=False]

def combustion(count,seed):
 # Two turns at 1200 rpm. The firing order and unequal pulse strengths
 # give individual half-order sidebands under the broad-band diesel clatter.
 t=axis(5.5)
 rate=count*10
 distance=t*rate+.016*sine(3.41,t)+.022*sine(1.34,t)
 sample=np.floor(distance).astype(int)
 f=(distance-sample)/rate
 amp=np.asarray(seed)[sample%count]
 piston=np.exp(-f*253)*np.sin(2*pi*(88+102*np.exp(-f*510))*f)*amp
 detonation=air(t,410,3230)*np.exp(-f*376)*.132*amp
 orders=sum((1/(j**1.19))*np.sin(2*pi*distance*j+np.sin(j*31.229)) for j in range(1,12))
 inner=air(t,85,365)*.14*np.exp(-f*143)*amp
 rumble=.19*np.sin(distance*pi+1.4)+.071*np.sin(distance*pi*1.5)
 return orders*.29+piston+detonation+inner+rumble

def engine():
 on=track(435656)
 add("starter",cut(on,.0,4.81),False,.004,.825)
 add("cold",cut(on,13.18,20.78),.44)
 add("iron",cut(track(637514),5.87,13.2),.32)
 # Re-sample a single accelerating pull at an equal increment of shaft angle.
 # The instantaneous dominant harmonic is measured with Tools/mic.py.
 arc=track(451935)
 x=cut(arc,3.54,5.87)
 f=np.array([56.8,58,58.4,59.55,61.1,62.98,64.4,65.82,67.26,69.12,71.22,72.55,74.18,75.66,77.86,79.7,81.79,84.06,86.61,89.41,92.88,95.7,96.9,97.3])
 curve=PchipInterpolator(3.6+np.arange(len(f))*.1,f)
 phase=cumulative_trapezoid(curve(np.arange(len(x))/RATE+3.54)/RATE,initial=0)
 theta=np.arange(0,phase[-1],72/RATE)
 y=np.interp(theta,phase,x)
 power=np.sqrt(np.clip(filt(y*y,4,'lowpass',2),.001,1))
 y=y/(power+.0144)
 add('pull',y[1312:],.217)
 add('knock6',combustion(6,[1,.91,1.26,.83,1.15,.88]),.23)
 add('knock8',combustion(8,[1.34,.81,.94,1.21,.84,.97,1.14,.91]),.21)
 shutdown=track(435667)
 add('kill',cut(shutdown,82.08,86.04),False,.249,.81)
 t=axis(4.5)
 diff=np.exp(-t*9)
 add('blower',tone(1318+2.6*sine(.82,t)+1.4*sine(3.2,t))*.075+air(t,3100,7350)*.195+air(t,1117,1712)*.167,.251)
 add('fan',air(t,192,1150)*.317+air(t,1020,7600)*.24+tone(179+1.61*sine(.71,t))*.116,.238)
 t=axis(3.18)
 x=0
 for a,f0 in [(1,169.7),(.76,220.1),(.41,287.3)]:
  freq=f0*(1.+.00154*sine(2.7,t)+.001*sine(4.72,t))
  ph=np.cumsum(freq)*2*pi/RATE
  for k in range(1,13):
   x+=a*np.sin(ph*k+1.24*k+.35)*np.exp(-k*.251)*(.55+.55*np.sin(k*.742)**2)
 add("trumpets",np.tanh(x*1.2)+.066*air(t,480,3100),.57)
 t=axis(.38)
 add("trumpet_tip",(air(t,981,4406)+.28*tone(2640-2328*t))*np.exp(-t*13.4),head=.009)

def coach():
 t=axis(.481)
 add('change',air(t,50,175)*np.exp(-t*24)+.34*air(t,474,3801)*np.exp(-t*18)+
        (1.14*air(t,64,329)+.56*air(t,2461,5604))*np.exp(-abs(t-.113)*32)+.28*air(t,972,1864)*np.exp(-t*4.4))
 add('relay',(air(t,1527,4360)*.75+sine(1941,t)*.35+air(t,412,1054))*np.exp(-t*124),
     head=.00055)
 t=axis(.99)
 vent=.75*air(t,301,3416)+.77*air(t,1386,7300)+.18*air(t,771,919)
 add('vent',vent*(.91*rise(t,0,.014)+.35*rise(t,.13,.019))*np.exp(-t*3.86)+.77*air(t,63,520)*np.exp(-t*49))
 add('shiftvent',(.42*air(t,213,1471)+.71*air(t,2260,9890))*np.exp(-t*11.54))
 for index in range(2):
  t=axis(.637)
  pivot=.532+.014*index
  band=np.sin(pi*np.clip(t/pivot,0,1))
  rub=air(t,78,516)+.52*air(t,479,2531)
  motor=tone(154+23*band+index*14)+.26*tone(882+72*band)
  squeak=tone(921+408*band-3.1*sine(18,t))
  turn=np.exp(-abs(t-pivot-.016)*71)*(air(t,51,190)*2.65+.54*air(t,419,1586))
  add('sweep'+str(index),(rub*.79+motor*.315+squeak*.032)*band+turn+.69*air(t,87,269)*np.exp(-t*33))
 t=axis(.226)
 add('latch',.67*air(t,331,9562)*np.exp(-t*83)+1.2*air(t,93,522)*np.exp(-abs(t-.044)*41),head=.001)
 add('select',.37*sine(391,t)*np.exp(-t*16)+.52*sine(587,t)*np.exp(-t*21)+.41*air(t,522,3128)*np.exp(-t*68))
 t=axis(.96)
 add('finish',sum(.66*sine(f,t)*rise(t,a,.026)*np.exp(-np.maximum(t-a,0)*5.82) for f,a in [(294,0),(392,.16),(588,.31)]))
 add('reverse',sine(1083,t)*rise(t,0,.01)*(1.-rise(t,.178,.028)))

def tour():
 rain=track(650775)
 add('roof',filt(cut(rain,8,19.5),95,'highpass',2),.38)
 add('wet',filt(cut(rain,29,39),479,'highpass',2),.34)
 thunder=track(570351)
 add('storm',cut(thunder,2.54,12.41),False,.012,2.71)
 t=axis(7.46)
 roll=air(t,51,100)+.59*air(t,103,431)+.234*air(t,816,3348)
 tread=signal.sawtooth(2*pi*(713*t+.03*sine(7,t)),.53)*.098
 surface=1+.088*sine(6.7,t)+.089*air(t,.76,8)
 add('asphalt',(roll+tread)*surface,.33)
 wind=(air(t,39,232)+.57*air(t,361,1141)+.188*air(t,1116,5261))*(1+.183*air(t,.146,4))
 add('wind',wind,.355)
 add('rubber',air(t,671,2293)*.65+air(t,3043,6775)*.59+.19*air(t,121,987),.359)
 add('axle',(tone(444.2+.63*sine(1.02,t))+.27*tone(888.4+1.26*sine(1.02,t)))*.29+.49*air(t,326,701),.17)
 add('nearby',air(t,85,354)+.7*air(t,833,6508)+.235*sine(129,t)*sine(1.78,t)+.18*air(t,381,556),.259)
 add('trees',(air(t,43,157)+air(t,416,1476)*.52+air(t,734,4934)*.33)*(1+.25*sine(.39,t)+.12*air(t,.64,9)),.46)
 t=axis(.717)
 add('bump',(air(t,41,134)+.24*air(t,274,633)+.17*air(t,1300,4470))*np.exp(-t*14.61))
 metal=track(587443)
 add('glass',cut(metal,.0,1.37),False,.001,.12)
 add('scrape',cut(metal,7.99,10.06),False,.004,.23)
 t=axis(2.49)
 blast=air(t,43,187)*.88+tone(94*np.exp(-t*4.68))*.48+air(t,90,320)*.31+air(t,248,1420)*.32
 shock=filt(air(t,110,4812),2100)*np.exp(-np.abs(t-.084)*31)*1.49
 breakage=air(t,64,489)*.3+air(t,1750,14702)*.27
 x=blast*1.72*np.exp(-t*4.2)+.457*shock+breakage*np.exp(-t*2.347)
 for i in range(41):
  center=rng.exponential(.27)
  x+=air(t,87,2810)*rng.uniform(.22,.6)*np.exp(-np.abs(t-center)*rng.uniform(51,102))
 add("slam",np.tanh(x*1.67),head=.001)
 
def export():
 pack=out/'kit.dat'
 with pack.open('wb') as f:
  f.write(struct.pack('<III',0x444d574b,len(bank),RATE))
  for name,(x,cycle) in bank.items():
   f.write(struct.pack('<20sII',name.encode('ascii'),len(x),int(cycle)))
   f.write((x*32767).astype('<i2').tobytes())
   print('%-15s %6.2f s  %5.1f dB peak %5.1f %s'%(name,len(x)/RATE,db(rms(x)),db(max(abs(x))),str(cycle)))
 Path('Resources/field_used.json').write_text(json.dumps(rights,ensure_ascii=False,indent=2),encoding='utf-8')
 print('Saved',pack.stat().st_size/1048576,'MiB')
 if '--check' in sys.argv:
  mixes=['starter','cold','iron','pull','knock6','knock8','blower','trumpets','vent','sweep0','change','roof','asphalt','slam']
  clip=np.concatenate([np.r_[fade(bank[k][0][:int(RATE*(2.5 if k=='starter' else .89))]),np.zeros(4980)] for k in mixes])
  wavfile.write('Temp/strings.wav',RATE,(clip*32767).astype('int16'))
if __name__=='__main__':
 engine()
 coach()
 tour()
 export()
