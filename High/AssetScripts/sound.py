import numpy as np, wave,os

os.makedirs('game/audio',exist_ok=True)
np.random.seed(18)
sr=32000
def wavebank(name,length,fn,loop=False):
 t=np.arange(int(length*sr))/sr
 a=fn(t)
 if not loop:a*=np.minimum(1,t*120)*np.minimum(1,(length-t)*45)
 a=(np.clip(a/max(abs(a)),-1,1)*29800).astype('<i2')
 with wave.open("game/audio/"+name+".wav","wb") as w:
  w.setparams((1,2,sr,len(a),'NONE','not compressed'))
  w.writeframes(a.tobytes())
def tone(x):return np.sin(2*np.pi*x)
def noise(t,f):return np.fft.irfft(np.fft.rfft(np.random.randn(len(t)))/(1+(np.fft.rfftfreq(len(t),1/sr)/f)**4)**.5,n=len(t))
def motor(c,t):
 x=c+.006*tone(t*4)+.007*tone(c/3)
 s=sum((1+.43*tone(i*.86))*tone(i*x+.03*i*i)/(1+.19*i) for i in range(1,38))
 return np.tanh(.63*s+1.6*noise(t,2300)*(.33+.67*np.exp(-7*(x%1))))+.53*tone(c*.5)+.22*tone(c/6)
wavebank('idle',3,lambda t:motor(40*t,t),True)
wavebank('turbo',3,lambda t:tone(926*t+.23*tone(t*6))+.36*tone(1852*t)+1.2*noise(t,2280),True)
wavebank('road',4,lambda t:noise(t,680)+.21*noise(t,4700),True)
wavebank('rain',4,lambda t:noise(t,8900)*.24+noise(t,2420)*np.exp(-32*((t*17+.35*tone(9*t))%1)),True)
wavebank('horn',3,lambda t:sum(tone(t*f*j)*(.91**j) for f in [304,242,151] for j in range(1,13)),True)
wavebank('start',1.45,lambda t:motor(6*t+12*t*t,t)*(.33+t))
wavebank('end',1.,lambda t:motor(36*t-17*t*t,t)*(1-t))
wavebank('brake',.9,lambda t:noise(t,7200)*np.exp(-4*t))
wavebank('gear',.42,lambda t:(noise(t,1080)+.7*tone(95*t-30*t*t))*np.exp(-14*t))
wavebank('wiper',.38,lambda t:noise(t,690)+.083*tone(108*t+37*t*t))
wavebank('crash',2.,lambda t:(noise(t,210)*6+noise(t,8000))*np.exp(-3*t)+noise(t,12000)*np.exp(-7*abs(t-.42)))
wavebank('thunder',3.,lambda t:(noise(t,170)*5+noise(t,500))*np.exp(-1.3*t))

