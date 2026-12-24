"""Синтез звуков Nordspur, версия Claude. Все дорожки собственные. Пишет game/sound/*.wav (44.1 кГц, моно, 16 бит)."""
import numpy as np, wave
from pathlib import Path
from scipy import signal as sg
out=Path(__file__).resolve().parents[1]/'game/sound';SR=44100;rng=np.random.default_rng(17)
def save(n,x,peak=.86):
    x=x-x.mean();x=x/np.abs(x).max()*peak
    with wave.open(str(out/(n+'.wav')),'wb') as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((x*32767).astype('<i2').tobytes())
def bp(x,a,b,o=2):return sg.sosfilt(sg.butter(o,[a,b],'band',fs=SR,output='sos'),x)
def lp(x,a,o=2):return sg.sosfilt(sg.butter(o,a,fs=SR,output='sos'),x)
def hp(x,a,o=2):return sg.sosfilt(sg.butter(o,a,'high',fs=SR,output='sos'),x)
def loopnoise(n,shape):
    """шум, бесшовный в петле: задаём спектр"""
    f=np.fft.rfftfreq(n,1/SR);s=shape(f)*np.exp(2j*np.pi*rng.random(f.size));s[0]=0
    x=np.fft.irfft(s,n);return x/np.abs(x).max()
def band(f,c,w):return np.exp(-(np.log((f+1)/c)/w)**2)
def loopres(x,c,q):
    """резонанс через спектр, петля остаётся бесшовной"""
    X=np.fft.rfft(x);f=np.fft.rfftfreq(x.size,1/SR);H=1/(1-(f/c)**2+1j*f/(c*q)+1e-9);return np.fft.irfft(X*H,x.size)
def diesel(load):
    # 720 об/мин, рядная шестёрка: 36 вспышек в секунду, цикл 1/6 с; петля 4 с = 24 цикла
    n=SR*4;x=np.zeros(n);t=np.arange(n)/SR;fire=36.
    cyl=np.array([1.,.93,1.05,.97,1.03,.95]);off=np.array([0,.0006,-.0004,.0008,-.0007,.0003])
    knock=np.zeros(n)
    for i in range(int(4*fire)):
        c=i%6;s=int((i/fire+off[c]+rng.normal(0,.00025))*SR);a=cyl[c]*(1+rng.normal(0,.05))
        L=int(.030*SR);k=np.arange(L)/SR
        pulse=np.exp(-k*(120 if load else 150))*np.sin(2*np.pi*(74 if load else 62)*k)*(1-np.exp(-k*2500))
        idx=(s+np.arange(L))%n;x[idx]+=a*pulse
        L2=int(.006*SR);k=np.arange(L2)/SR
        kn=rng.standard_normal(L2)*np.exp(-k*900)*(.9 if not load else .6)
        knock[(s+np.arange(L2))%n]+=a*kn
    body=loopres(x,82,2.2)*.8+loopres(x,148,3.)*.45+loopres(x,236,4.)*.30+x*1.2
    kn=loopres(knock,1450,3.)*.10+loopres(knock,2500,4.)*.07+loopres(knock,740,3.)*.14
    mech=loopnoise(n,lambda f:band(f,900,.9)+.5*band(f,3200,.5))*(.5+.5*np.sin(2*np.pi*fire/2*t)**2)
    gear=sum(np.sin(2*np.pi*f0*t+rng.random()*6)*a for f0,a in[(12*31,.05),(12*47,.035),(12*62,.02)])
    intake=loopnoise(n,lambda f:band(f,260,.7))*(.55+.45*np.sin(2*np.pi*fire*t))
    return np.tanh((body/np.abs(body).max()*1.25+kn/np.abs(kn).max()*(.34 if not load else .26)+mech*.10+gear*.6+intake*(.10 if not load else .34))*(1.0 if not load else 1.5))
save('diesel0',diesel(0),.8);save('diesel1',diesel(1),.88)
n=SR*4;t=np.arange(n)/SR
# качение шин и ветер
save('air',loopnoise(n,lambda f:band(f,180,.8)*1.+.55*band(f,820,.6)+.16*band(f,2600,.8))*(1+.10*np.sin(2*np.pi*.75*t)+.06*np.sin(2*np.pi*2.25*t)),.7)
save('turbo',(np.sin(2*np.pi*1980*t+1.1*np.sin(2*np.pi*3.*t))*.5+np.sin(2*np.pi*3960*t)*.12+loopnoise(n,lambda f:band(f,2000,.05)*2+band(f,5200,.35)*.35)*.6),.55)
# дождь по крыше: россыпь ударов капель по металлу плюс шорох
x=loopnoise(n,lambda f:band(f,3800,.8)*.5+band(f,900,.7)*.5)*.35
for i in range(5200):
    s=rng.integers(n);L=int(.012*SR);k=np.arange(L)/SR;f0=rng.choice([420,560,730,980,1300,2100])*rng.uniform(.8,1.25);x[(s+np.arange(L))%n]+=np.exp(-k*rng.uniform(300,900))*np.sin(2*np.pi*f0*k)*rng.exponential(.10)
save('rain',x,.75)
def horn():
    n=SR*3;t=np.arange(n)/SR;y=0
    for f0,a in[(196.,1.),(246.67,.85),(293.33,.6)]:
        f0=round(f0*3)/3;ph=2*np.pi*f0*t+.02*np.sin(2*np.pi*5*t);y=y+a*sum(np.sin(ph*h+h*.7)/h**.72 for h in range(1,16))
    return np.tanh(loopres(y,820,1.6)*.35+y*.35)+loopnoise(n,lambda f:band(f,2400,.8))*.05
save('horn',horn(),.9)
def env(n,a,d):k=np.arange(n)/SR;return (1-np.exp(-k/a))*np.exp(-k/d)
def ring(n,fs,d,amp):
    k=np.arange(n)/SR;return sum(np.sin(2*np.pi*f*k+rng.random()*6)*np.exp(-k/(d*rng.uniform(.6,1.4)))*a for f,a in zip(fs,amp))
m=int(1.1*SR);w=rng.standard_normal(m)
# пневматика: резкий сброс и затухающее шипение
save('brake',hp(w,1400)*env(m,.002,.16)*1.+bp(w,3000,9000)*env(m,.01,.36)*.7+lp(w,160)*env(m,.002,.05)*3.,.8)
m=int(.9*SR);w=rng.standard_normal(m)
save('shift',lp(w,230)*env(m,.001,.035)*5+ring(m,[140,310,520],.05,[1.,.5,.3])*.7+np.roll(hp(w,2200)*env(m,.004,.09)*.5,int(.11*SR))+np.roll(lp(w,400)*env(m,.001,.02)*2.5,int(.30*SR)),.72)
# запуск: стартер, схватывание
m=int(2.6*SR);k=np.arange(m)/SR;w=rng.standard_normal(m)
st=np.sin(2*np.pi*np.cumsum(11+2.2*np.sin(2*np.pi*11*k))/SR)
y=(bp(w,300,1700)*.5*(1+.8*st)+np.sin(2*np.pi*np.cumsum(330+70*st)/SR)*.30*(1+.5*st))*(k<1.05)*(1-np.exp(-k*30))
d=np.tile(diesel(1),1)[:m]*np.clip((k-.85)/.5,0,1)*np.exp(-np.clip(k-1.7,0,9)/.42)
save('on',y*.8+d*1.3,.85)
m=int(1.8*SR);k=np.arange(m)/SR;d=diesel(0)[:m];warp=np.interp(np.cumsum(np.clip(1-k/1.15,0,1)**.6),np.arange(m),d)
save('off',warp*np.clip(1-k/1.2,0,1)+hp(rng.standard_normal(m),2500)*env(m,.05,.3)*.10*(k>1.),.7)
# щётка: мотор, шорох резины, стук на развороте
m=int(.95*SR);k=np.arange(m)/SR;w=rng.standard_normal(m);sw=np.sin(np.pi*np.clip(k/.72,0,1))
save('wiper',bp(w,700,2600)*sw*.32+bp(w,170,360)*sw*.6+np.sin(2*np.pi*(148+20*sw)*k)*sw*.10+lp(rng.standard_normal(m),240)*env(m,.002,.03)*1.6+np.roll(lp(w,300)*env(m,.001,.025)*2.4,int(.70*SR)),.6)
# удар: низкий хлопок, рвущийся металл, звон стекла, падение деталей
m=int(3.4*SR);k=np.arange(m)/SR;w=rng.standard_normal(m)
y=lp(w,95)*env(m,.002,.16)*9+bp(w,180,900)*env(m,.003,.20)*3.
for i in range(26):
    s=int(abs(rng.normal(0,.16))*SR);L=min(m-s,int(.5*SR));f0=rng.uniform(180,1500);y[s:s+L]+=ring(L,[f0,f0*1.47,f0*2.31,f0*3.7],.09,[1,.7,.5,.3])*rng.uniform(.2,.8)*(1+.6*rng.standard_normal(L)*np.exp(-np.arange(L)/2200))
for i in range(240):
    s=int((.05+abs(rng.exponential(.42)))*SR)
    if s<m-2600:y[s:s+2600]+=ring(2600,[rng.uniform(2600,9500)],.012,[1.])*rng.uniform(.05,.36)
for i in range(9):
    s=int(rng.uniform(.7,2.6)*SR);L=min(m-s,6000);y[s:s+L]+=ring(L,[rng.uniform(300,900),rng.uniform(1000,2600)],.05,[1,.6])*rng.uniform(.2,.6)
save('impact',np.tanh(y*.55),.95)
# скрежет борта по отбойнику, петля
n=SR*2;t=np.arange(n)/SR;x=loopnoise(n,lambda f:band(f,1700,.35)+.8*band(f,3100,.2)+.5*band(f,620,.3))
gr=np.zeros(n);p=0
while p<n:
    L=int(rng.uniform(.004,.02)*SR);gr[p:p+L]=rng.uniform(.2,1.);p+=L
gr=np.fft.irfft(np.fft.rfft(gr)*np.exp(-(np.fft.rfftfreq(n,1/SR)/160)**2),n)
save('scrape',x*gr+sum(np.sin(2*np.pi*round(f*2)/2*t)*a for f,a in[(1240,.06),(1873,.05),(2711,.03)])*gr,.7)
save('skid',loopnoise(n,lambda f:band(f,1150,.10)+.5*band(f,2300,.08)+.25*band(f,700,.5))*(.8+.2*np.sin(2*np.pi*13*t)),.6)
# гром
m=int(6.5*SR);k=np.arange(m)/SR;w=rng.standard_normal(m);y=np.zeros(m)
for i in range(16):
    s=int(abs(rng.normal(0,1.1))*SR);L=m-s;y[s:]+=lp(rng.standard_normal(L),rng.uniform(60,210))*env(L,.02,rng.uniform(.25,1.1))*rng.uniform(.5,1.6)
y+=bp(w,300,3000)*env(m,.003,.07)*.22
save('thunder',np.tanh(y*1.4),.9)
print('ok')
