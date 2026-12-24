"""Звуки краш-теста: синтез с нуля, без чужих записей. Пишет Source/Textures/wreck_kit.dat (папка общая для всех рабочих веток).
Смятие листа считается как лавина щелчков со степенным законом энергии, каждый щелчок возбуждает
собственные частоты панели. Запуск: python Tools/claude/crashkit.py [--view]"""
import numpy as np,struct,sys
from pathlib import Path
from scipy import signal
root=Path(__file__).resolve().parents[2];R=44100
rng=np.random.default_rng(20311);bank={}
def T(d):return np.arange(int(d*R))/R
def bp(x,lo,hi,n=2):
    if lo<=0:return signal.sosfilt(signal.butter(n,hi,'lowpass',fs=R,output='sos'),x)
    return signal.sosfilt(signal.butter(n,[lo,min(hi,21500)],'bandpass',fs=R,output='sos'),x)
def noise(d,lo,hi,n=2):
    x=bp(rng.normal(size=int(d*R)+2000),lo,hi,n)[2000:];return x/np.sqrt(np.mean(x*x))
def ease(t,a,b):
    x=np.clip((t-a)/(b-a),0,1);return x*x*(3-2*x)
def unit(x,peak=1.):return x*(peak/np.max(np.abs(x)))
def body(count,lo,hi,long,short,tilt,d,seed=None):
    """Отклик детали: count затухающих тонов, верхние гаснут быстрее нижних."""
    g=np.random.default_rng(seed) if seed is not None else rng
    t=T(d);x=np.zeros(len(t));f=np.exp(g.uniform(np.log(lo),np.log(hi),count))
    for q in f:
        k=np.log(q/lo)/np.log(hi/lo);t60=np.exp(np.log(long)*(1-k)+np.log(short)*k)*g.uniform(.6,1.5)
        x+=np.sin(2*np.pi*q*t+g.uniform(0,6.28))*np.exp(-6.9*t/t60)*(q/lo)**tilt*g.uniform(.25,1)
    n=int(.0012*R);x[:n]*=np.linspace(0,1,n);return x/np.sqrt(np.sum(x*x))
def soft(x,width):
    """Удар не мгновенный: полуволна силы заданной длины срезает верх."""
    n=max(2,int(width*R));w=np.hanning(n+2)[1:-1];return np.convolve(x,w/w.sum())[:len(x)]
def conv(a,b,n):return signal.fftconvolve(a,b)[:n]
def crumple(d,rate,parts,alpha=1.25,most=45.):
    """Лавина щелчков: rate(t) в секунду, сила по степенному закону, каждый в своей детали."""
    n=int(d*R);t=T(d);p=np.clip(rate(t)/R,0,.6);hits=np.nonzero(rng.random(n)<p)[0]
    force=np.minimum(most,rng.random(len(hits))**(-1/alpha))*rng.choice([-1,1],len(hits));which=rng.integers(0,len(parts),len(hits))
    x=np.zeros(n)
    for i,q in enumerate(parts):
        train=np.zeros(n);np.add.at(train,hits[which==i],force[which==i]);x+=conv(train,q,n)
    return x
def ring(x,fade=.25):
    """Петля без шва."""
    n=int(fade*R);w=np.sin(np.linspace(0,np.pi/2,n));a=x[:n]*w+x[-n:]*w[::-1];return np.concatenate([a,x[n:-n]])
def level(x,win=.05):
    n=int(win*R);e=np.sqrt(signal.fftconvolve(x*x,np.ones(n)/n,'same').clip(1e-12));return x/(e+.12*e.mean())
def add(name,x,rms=None,peak=.89,loop=False,tail=.05,drive=0):
    x=x-x.mean() if loop else x
    x=signal.sosfilt(signal.butter(2,24,'highpass',fs=R,output='sos'),x) if not loop else x
    if drive:x=np.tanh(unit(x)*drive)
    if loop:x=x*(rms/np.sqrt(np.mean(x*x)));x=np.tanh(x*1.1)*.92
    else:
        n=int(tail*R);x=x.copy();x[-n:]*=np.cos(np.linspace(0,np.pi/2,n))**2;x=unit(x,peak)
    bank[name]=(x,loop)

def build():
    sheets=[soft(body(64,130+30*i,12500,.20,.016,.10,.34,90+i),.00006+.00009*(i%4)) for i in range(16)]
    thick=[soft(body(34,62+12*i,5200,.34,.02,-.14,.5,140+i),.0004) for i in range(8)]
    plastic=[soft(body(30,210+40*i,8200,.075,.008,-.02,.16,170+i),.00022) for i in range(8)]
    glass=[body(18,2300+160*i,14500,.05,.012,.1,.09,200+i) for i in range(12)]
    # Удар рамы о бетон: земля и рама звучат ниже 130 Гц, затем короткий отклик площадки.
    t=T(1.9)
    low=sum(np.sin(2*np.pi*(f*t+2.2*f*.02*(1-np.exp(-t*18)))+p)*np.exp(-t*k)*a for f,p,k,a in [(31,.2,3.6,.75),(43,1.2,4.8,1.),(58,2.1,6.4,.95),(77,.4,8.8,.7),(104,1.9,12,.5),(139,2.7,17,.33)])
    thud=low*ease(t,0,.0035)+noise(1.9,30,190)*np.exp(-t*11)*.6+noise(1.9,150,700)*np.exp(-t*24)*.34+noise(1.9,28,75)*np.exp(-t*2.3)*.16
    add('boom',thud,tail=.3,drive=1.5)
    t=T(.62);snap=noise(.62,420,12500)*np.exp(-t*62)
    for d,a in [(.0085,.55),(.021,.42),(.046,.25),(.083,.16)]:snap+=np.roll(noise(.62,700,7000)*np.exp(-t*80),int(d*R))*a*(t>=d)
    snap+=conv(np.eye(1,len(t))[0],thick[3],len(t))*5
    add('crack',snap,drive=1.3,tail=.12)
    # Три длины смятия: глубина растёт со скоростью, вместе с ней длится треск.
    for i,(d,hold,top) in enumerate([(1.1,.09,2300),(1.7,.17,3300),(2.5,.27,4300)]):
        x=crumple(d,lambda t:top*np.exp(-np.maximum(0,t-hold)*(9.5-2*i))*ease(t,-.004,.006)+26*np.exp(-t*2.2),sheets)
        x+=1.5*crumple(d,lambda t:top*.13*np.exp(-np.maximum(0,t-hold)*(8-1.5*i)),thick)+.35*crumple(d,lambda t:top*.5*np.exp(-np.maximum(0,t-hold*.6)*13),plastic)
        t=T(d);x+=np.sqrt(np.mean(x[:4000]**2))*.30*noise(d,170,4200)*np.exp(-np.maximum(0,t-hold)*14)
        add(f'crunch{i}',x,drive=1.35,tail=.2)
    x=crumple(4.1,lambda t:1150+0*t,sheets,1.4,26)+1.2*crumple(4.1,lambda t:120+0*t,thick,1.4,20)
    add('crush',ring(x[2000:],.4),rms=.16,loop=True)
    # Скрежет борта по бетону: зёрна бетона дёргают панель, несколько частот панели подхватывают и поют.
    d=5.4;t=T(d);wander=lambda f,a,s:np.cumsum(f*(1+a*bp(rng.normal(size=len(t)+4000),0,3.,1)[4000:]*s)/R)
    grains=rng.normal(size=len(t))*(rng.random(len(t))<.16)*(1+.8*np.clip(noise(d,.5,9,1),-1,2.5))
    x=sum(conv(grains,body(26,240+70*i,5200,.11,.016,.02,.2,300+i),len(t)) for i in range(4))
    x=x/x.std()+.55*noise(d,900,8200)*(1+.5*np.clip(noise(d,2,14,1),-1.4,2))
    for f,a in [(612,.5),(1187,.62),(1930,.42),(2875,.25)]:
        phase=2*np.pi*wander(f,.05,60);gate=np.clip(noise(d,.5,3.4,1)-.15,0,1.6)
        x+=a*gate*(np.sin(phase)+.5*np.sin(2*phase+1)+.27*np.sin(3*phase+2))*(1+.4*np.clip(noise(d,30,160,1),-1.5,1.5))
    add('screech',ring(x,.5),rms=.17,loop=True)
    # Ступица или рама волочится по асфальту: ниже и шершавее.
    d=4.3;t=T(d);grains=rng.normal(size=len(t))*(rng.random(len(t))<.05)
    x=sum(conv(grains,body(20,95+35*i,2400,.2,.03,-.1,.3,330+i),len(t)) for i in range(4));x=x/x.std()+.6*noise(d,500,5200)*(1+.5*np.clip(noise(d,3,22,1),-1.5,2))
    add('grind',ring(x,.4),rms=.15,loop=True)
    # Заблокированные колёса: протектор поёт пучком близких тонов.
    d=3.9;t=T(d);x=.55*noise(d,650,3900)
    for f,a in [(486,.35),(733,.8),(921,.62),(1108,.4),(1466,.28)]:
        ph=2*np.pi*wander(f,.03,60);x+=a*(np.sin(ph)+.42*np.sin(2*ph+.7)+.2*np.sin(3*ph))*(1+.45*np.clip(noise(d,2,17,1),-1.6,1.6))
    add('skid',ring(x,.4),rms=.14,loop=True)
    # Лобовое: два слоя хрустят и держатся на плёнке. Боковое рассыпается в крошку.
    x=crumple(1.5,lambda t:3600*np.exp(-t*17)+150*np.exp(-t*3.3),glass,1.5,24)+.9*crumple(1.5,lambda t:900*np.exp(-t*21),plastic,1.4,20)
    t=T(1.5);x+=noise(1.5,1500,9000)*np.exp(-t*48)*np.abs(x[:3000]).max()*.35;add('screen',x,tail=.3,drive=1.2)
    x=crumple(1.9,lambda t:5200*np.exp(-t*21)+900*np.exp(-np.abs(t-.36)*9)*(t>.16)+240*np.exp(-t*2.4),glass,1.35,30)
    t=T(1.9);x+=noise(1.9,2600,15000)*np.exp(-t*60)*np.abs(x[:3000]).max()*.5;add('crumbs',x,tail=.4,drive=1.15)
    # Падение деталей: сам удар и два-три отскока.
    def fall(part,d,first,ratio,times,rattle):
        n=int(d*R);tr=np.zeros(n);at=.002;gap=first;a=1.
        for _ in range(times):
            k=int(at*R)
            if k>=n:break
            tr[k]+=a
            for q in range(rattle):
                j=k+int(rng.uniform(.002,.03)*R)
                if j<n:tr[j]+=a*rng.uniform(-.5,.5)
            at+=gap;gap*=ratio;a*=ratio*.9
        return conv(tr,part,n)
    for i in range(3):
        add(f'panel{i}',fall(soft(body(34,190+90*i,8800,.09,.010,.02,.3,400+i),.0002),.62,.13+.03*i,.62,4,5)+.0,tail=.1)
        add(f'sheet{i}',fall(soft(body(56,150+60*i,12800,.55-.1*i,.045,.13,1.1,420+i),.00008),1.25,.17+.04*i,.6,5,4),tail=.3)
    for i in range(2):
        t=T(1.5);x=fall(soft(body(36,74+31*i,6800,.6,.05,-.08,1.3,440+i),.0003),1.5,.2,.5,3,2);x=unit(x)+.5*np.sin(2*np.pi*61*t)*np.exp(-t*22);add(f'steel{i}',x,tail=.3)
    t=T(.8);x=unit(np.sin(2*np.pi*(72*t-9*t*t))*np.exp(-t*13)+.4*noise(.8,60,420)*np.exp(-t*20));x+=.55*np.roll(x,int(.31*R))*(t>.31);add('tyre',x,tail=.15)
    # Пар из радиатора, воздух из порванных шлангов тормозов.
    d=4.4;x=noise(d,1300,12500)*(1+.2*np.clip(noise(d,.6,6,1),-2,2))+.32*noise(d,4200,6100)*(1+.6*np.clip(noise(d,6,28,1),-1.4,2))+.16*crumple(d,lambda t:60+0*t,[body(8,260,900,.05,.02,0,.1,500+i) for i in range(6)],1.6,8)
    add('steam',ring(x,.5),rms=.13,loop=True)
    t=T(3.4);x=noise(3.4,420,9800)*np.exp(-t*1.25)*(1+.28*np.sin(2*np.pi*(31*t-3.1*t*t)))+.9*noise(3.4,120,900)*np.exp(-t*4.4);add('hose',x*ease(t,0,.012),tail=.7)
    # Подушка: пиропатрон и хлопок ткани.
    t=T(.55);x=1.4*np.sin(2*np.pi*(120*t-95*t*t))*np.exp(-t*30)+noise(.55,140,2600)*np.exp(-t*55)+.5*noise(.55,900,6500)*np.exp(-np.abs(t-.032)*70)+.1*noise(.55,300,2600)*np.exp(-t*7);add('bag',x,tail=.12,drive=1.2)
    # Груз: рулоны бумаги, цистерна, контейнер.
    t=T(1.5);x=1.2*np.sin(2*np.pi*(47*t-3*t*t))*np.exp(-t*8)+noise(1.5,40,260)*np.exp(-t*12)+.4*np.roll(noise(1.5,40,330)*np.exp(-t*15),int(.17*R))*(t>.17)+.13*noise(1.5,300,2100)*np.exp(-t*10);add('load',x,tail=.3)
    t=T(3.6);x=8*body(44,49,3300,2.6,.16,-.24,3.6,600);x=x/np.abs(x).max()+.32*noise(3.6,60,520)*np.exp(-t*4)+.17*noise(3.6,160,1100)*np.clip(np.sin(2*np.pi*.62*t-.4),0,1)*np.exp(-t*.75);add('tank',x,tail=.8)
    x=fall(soft(body(60,58,6400,1.25,.07,-.05,2.2,610),.00028),2.4,.12,.72,5,6);add('box',x,tail=.6)
    # Тент: рвётся рядами нитей, потом хлопает.
    cloth=[body(12,420+60*i,5200,.016,.006,.0,.05,640+i) for i in range(8)]
    x=crumple(1.3,lambda t:700+2600*ease(t,0,.5)*(1-ease(t,.75,1.2)),cloth,2.2,9)*np.exp(-T(1.3)*1.2);t=T(1.3);x=unit(x)+.4*noise(1.3,240,2600)*np.exp(-t*9);add('rip',x,tail=.25)
    d=4.2;t=T(d);x=np.zeros(len(t));at=.02
    while at<d-.3:
        k=int(at*R);q=T(.22);w=(noise(.22,50,340)*np.exp(-q*26)+.5*noise(.22,350,2300)*np.exp(-q*44))*rng.uniform(.3,1);x[k:k+len(w)]+=w[:len(x)-k];at+=rng.gamma(3,.045)
    add('flap',ring(x+.05*noise(d,200,1500),.3),rms=.11,loop=True)
    # Огонь, струя и машина потока.
    d=4.6;x=.8*noise(d,38,240)*(1+.5*np.clip(noise(d,2,9,1),-1.5,2))+.2*noise(d,300,2400);x=x/x.std()+.55*(lambda y:y/y.std())(crumple(d,lambda t:34+0*t,[body(9,700+200*i,6500,.012,.004,.1,.03,660+i) for i in range(6)],1.1,30));add('fire',ring(x,.5),rms=.12,loop=True)
    d=3.8;x=noise(d,350,5200)*.5+crumple(d,lambda t:900+0*t,[body(5,500+140*i,2600,.02,.008,0,.05,680+i) for i in range(8)],1.7,8)*.22;add('pour',ring(x,.4),rms=.1,loop=True)
    x=.8*crumple(.95,lambda t:2300*np.exp(-t*24)+60*np.exp(-t*4),plastic,1.3,30);x=unit(x)+.8*unit(crumple(.95,lambda t:1500*np.exp(-t*19),sheets,1.3,30));t=T(.95);x+=.9*np.sin(2*np.pi*(83*t-20*t*t))*np.exp(-t*17);add('bump_car',x,tail=.15,drive=1.25)

def write(path):
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open('wb') as f:
        f.write(struct.pack('<III',0x444d574b,len(bank),R))
        for n,(x,loop) in bank.items():f.write(struct.pack('<20sII',n.encode(),len(x),int(loop)));f.write((np.clip(x,-1,1)*32767).astype('<i2').tobytes())
    print(path,round(path.stat().st_size/1e6,2),'МБ')
build()
for n,(x,loop) in bank.items():
    p=np.abs(np.fft.rfft(x*np.hanning(len(x))))**2;f=np.fft.rfftfreq(len(x),1/R);share=[10*np.log10(1e-9+p[(f>=a)&(f<b)].sum()/p.sum()) for a,b in [(0,150),(150,800),(800,3000),(3000,22000)]]
    print(f"{n:10} {len(x)/R:5.2f} с  rms {20*np.log10(np.sqrt(np.mean(x*x))):6.1f}  пик {np.abs(x).max():.2f}  полосы "+' '.join(f'{q:6.1f}' for q in share),'петля' if loop else '')
write(root/'Source/Textures/wreck_kit.dat')
if '--view' in sys.argv:
    import matplotlib;matplotlib.use('Agg');import matplotlib.pyplot as plt
    fig,ax=plt.subplots(6,6,figsize=(24,18));ax=ax.ravel()
    for a in ax:a.axis('off')
    for a,(n,(x,_)) in zip(ax,bank.items()):
        a.axis('on');f,t,s=signal.spectrogram(x,R,nperseg=512,noverlap=384);a.pcolormesh(t,f/1000,10*np.log10(s+1e-12),vmin=-110,vmax=-30,cmap='magma',shading='auto');a.set_yscale('symlog',linthresh=.5);a.set_ylim(.03,20);a.set_title(n,fontsize=11)
    plt.tight_layout();plt.savefig(root/'Temp/claude/wreck_kit.jpg',dpi=70)
