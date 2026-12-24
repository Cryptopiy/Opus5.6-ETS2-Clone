"""Generate original mono engine, mechanical and weather stems."""
from pathlib import Path
import numpy as np
from scipy import signal
from scipy.io.wavfile import write
d=Path("game/sound")
d.mkdir(exist_ok=True)
sr=44100
rng=np.random.default_rng(882)
def start(n):
 global t,N
 N=int(sr*n)
 t=np.arange(N)/sr
def n(lo=20,hi=16000):
 s=signal.sosfilt(signal.butter(3,[lo,hi],fs=sr,btype='bandpass',output='sos'),rng.normal(size=N))
 return s/s.std()
def osc(f):return np.sin(np.cumsum(np.broadcast_to(f,t.shape))*np.pi*2/sr)
def out(name,y,loop=True):
 if loop:
  L=int(.26*sr)
  if name.startswith('diesel'):L=int(.5*sr)
  f=np.linspace(0,1,L)
  y[-L:]=y[-L:]*(1-f)+y[:L]*f
  y=y[L:]
 else:y*=np.minimum(1,t*120)*np.minimum(1,(t[-1]-t)*15)
 write(d/(name+'.wav'),sr,(np.clip(y/np.max(np.abs(y))*.94,-1,1)*32767).astype('<i2'))
start(4.5)
for heavy in [False,True]:
 f=12
 base=np.zeros(N)
 for j in range(6):
  phase=(t*6+1-j/6+rng.uniform(-.002,.002))%1
  base+=np.exp(-phase*14)*rng.uniform(.8,1.3)*(np.sin(2*np.pi*phase*12)+.4*np.sin(2*np.pi*phase*32)+.33*np.sin(2*np.pi*phase*18))
 y=osc(36)*.56+osc(72)*.51+osc(108)*.24+osc(54)*.19+osc(18)*.14
 y+=base*(1.88 if heavy else .84)
 y+=n(40,119)*.14+n(230,2800)*(.018+.21*np.abs(base))* (1.7 if heavy else .7)
 out('diesel'+str(int(heavy)),np.tanh(.76*y))
start(2.26)
out('turbo',osc(993+osc(2)*2)*.49+n(770,1430)*.26+n(1820,4710)*.1)
out('air',n(60,290)+n(260,990)*.35+n(810,1880)*.14)
out('horn',np.tanh(1.09*(osc(146)+osc(194.3)+osc(291)*.61+osc(388)*.32))+n(210,2100)*.045)
start(4.26)
r=n(140,3100)*.12+n(4300,8000)*.032
for j in range(1680):
 a=rng.integers(0,N-620)
 f=rng.uniform(338,2300)
 r[a:a+616]+=rng.uniform(0,1)**4*(np.sin(t[:616]*f*6.28)+.26*rng.normal(size=616))*np.exp(-t[:616]*310)
out('rain',r)
start(1.32)
out('on',np.tanh(osc(42+9*osc(16)+t*18)+.6*osc(328+t*94))*np.minimum(1,2-t*1.52)*.36+np.clip(t-.43,0,.49)*(osc(94-t*31)+.36*n(47,186)),False)
out('off',(osc(65-t*45)+n(70,242)*.42)*np.exp(-t*1.6)+n(623,3422)*.16*np.exp(-np.abs(t-.76)*9),False)
out('brake',n(890,6810)*np.exp(-t*4)*np.minimum(1,t*60)+n(184,1231)*.38*np.exp(-t*8),False)
out('shift',(n(113,720)+osc(139))*np.exp(-t*16)+.64*n(120,331)*np.exp(-abs(t-.22)*23),False)
out('wiper',n(96,567)*.28*np.exp(-np.abs(t-.19)*11)+osc(132+osc(4)*68)*np.exp(-np.abs(t-.15)*48),False)
start(3)
out('impact',(n(25,139)+osc(52-t*22))*.75*np.exp(-t*2.7)+n(218,950)*np.exp(-abs(t-.17)*5)+n(2300,9760)*.61*np.exp(-abs(t-.231)*2.3)*(.63+.3*osc(14)),False)
out('thunder',n(26,132)*np.exp(-abs(t-.55)*1.3)+n(61,822)*.42*np.exp(-abs(t-.29)*5),False)

