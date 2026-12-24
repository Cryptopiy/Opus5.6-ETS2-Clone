# Synthesised game audio, 44.1 kHz mono 16 bit. Everything is generated here, no recordings
import numpy as np,wave,os
from scipy import signal as sg
O='game/audio/'; sr=44100; rs=np.random.default_rng(12)
def bp(x,a,b,o=2): return sg.sosfilt(sg.butter(o,[a,b],'bandpass',fs=sr,output='sos'),x)
def lp(x,f,o=2): return sg.sosfilt(sg.butter(o,f,'low',fs=sr,output='sos'),x)
def hp(x,f,o=2): return sg.sosfilt(sg.butter(o,f,'high',fs=sr,output='sos'),x)
def noise(n): return rs.standard_normal(n)
def loopify(x,f=.35):
    k=int(f*sr); w=np.linspace(0,1,k); y=x[:-k].copy(); y[:k]=x[:k]*np.sqrt(w)+x[-k:]*np.sqrt(1-w); return y
def save(n,x,peak=.86,loop=False):
    if loop:x=loopify(x)
    else:
        x=x*np.minimum(1,np.arange(len(x))/60)*np.minimum(1,np.arange(len(x))[::-1]/1500)
    x=x/np.abs(x).max()*peak; w=wave.open(O+n+'.wav','wb'); w.setparams((1,2,sr,0,'NONE','')); w.writeframes((x*32767).astype('<i2').tobytes()); w.close(); print(n,'%.2f s'%(len(x)/sr),'rms %.1f dB'%(20*np.log10(np.sqrt((x**2).mean()))))
def diesel(sec,rpm,load,seed=1):
    """six cylinders, firing order with small per-cylinder differences"""
    r=np.random.default_rng(seed); n=int(sec*sr); out=np.zeros(n+sr); fire=rpm/60*3; amp=1+r.normal(0,.10,6); lag=r.normal(0,.0009,6); t=0;i=0
    L=int(.16*sr); tt=np.arange(L)/sr
    body=sum(a*np.exp(-tt*d)*np.sin(2*np.pi*f*tt+p) for f,d,a,p in ((46,26,1.,0),(83,34,.8,.4),(131,46,.55,1.),(207,60,.34,.2),(338,90,.20,.9),(560,130,.10*(1+load),0.)))
    while t<sec:
        k=i%6; s=int((t+lag[k])*sr); 
        if s>=0:
            clat=bp(r.standard_normal(L),900,5200)*np.exp(-tt*(210-60*load))*(.30-.10*load)+bp(r.standard_normal(L),220,900)*np.exp(-tt*70)*(.22+.35*load)
            out[s:s+L]+=(body*(1+.5*load)+clat)*amp[k]*(1+r.normal(0,.04))
        t+=1/fire; i+=1
    out=out[:n]; T=np.arange(n)/sr
    gear=.05*np.sin(2*np.pi*rpm/60*17*T)*(1+.4*np.sin(2*np.pi*rpm/60*T)); intake=bp(noise(n),300,1400)*(.05+.12*load)
    return np.tanh((lp(out,5200)*.55+gear+intake)*(1.0+.9*load))
save('idle',diesel(4.2,800,.0),.8,True); save('load',diesel(4.2,800,1.,3),.85,True)
n=int(4*sr); T=np.arange(n)/sr; w=np.sin(2*np.pi*(1900*T+.35*np.sin(2*np.pi*5.1*T)))+.4*np.sin(2*np.pi*(3800*T+.5*np.sin(2*np.pi*5.1*T)))
save('turbo',w*.25*(1+.08*lp(noise(n),6)*20)+bp(noise(n),1500,5200)*.55,.7,True)
n=int(6*sr); T=np.arange(n)/sr; save('road',lp(noise(n),160)*2.6+bp(noise(n),180,760)*1.0+bp(noise(n),900,2600)*.20+.10*bp(noise(n),300,420)*np.sin(2*np.pi*11*T),.8,True)
g=lp(noise(n),.7); g=g/np.abs(g).max(); save('wind',bp(noise(n),240,1300)*(1+.55*g)+bp(noise(n),1800,5200)*.18*(1+.8*g),.7,True)
def rain(n):
    x=hp(noise(n),2500)*.05+bp(noise(n),400,1800)*.05
    for _ in range(int(n/sr*210)):
        s=rs.integers(0,n-3000); f=rs.uniform(260,1500); d=rs.uniform(60,260); L=2600; t=np.arange(L)/sr; x[s:s+L]+=rs.exponential(.20)*np.exp(-t*d)*(np.sin(2*np.pi*f*t)*.7+rs.standard_normal(L)*.35)
    return x
save('rain',np.tanh(rain(int(6*sr))*1.5),.8,True)
n=int(3*sr); T=np.arange(n)/sr; h=sum(np.sin(2*np.pi*f*k*T+.2*k+.004*np.sin(2*np.pi*5*T)*k)*a/k**.75 for f,a in((233,1.),(311,.85),(370,.5)) for k in range(1,16)); save('horn',np.tanh(h*.35)+bp(noise(n),2000,6000)*.05,.85,True)
def sweep(sec,f): 
    n=int(sec*sr); parts=[]; t=0
    while t<sec: r=f(t/sec); parts.append(diesel(.12,max(120,r),.3 if r>400 else 0,int(t*50))); t+=.10
    y=np.zeros(n+sr); 
    for i,p in enumerate(parts): s=int(i*.10*sr); y[s:s+len(p)]+=p*np.hanning(len(p))
    return y[:n]
n=int(1.9*sr);T=np.arange(n)/sr; st=bp(noise(n),300,2400)*.35*(1+np.sin(2*np.pi*9*T))*np.exp(-np.maximum(0,T-.75)*9)*(T<1.3)+.25*np.sin(2*np.pi*(210+60*np.sin(2*np.pi*9*T))*T)*np.exp(-np.maximum(0,T-.7)*10)
save('start',st+sweep(1.9,lambda u:150 if u<.38 else 150+900*min(1,(u-.38)*3)-150*max(0,u-.72)*3)*np.clip((T-.6)*3,0,1)); 
n=int(1.4*sr);T=np.arange(n)/sr; save('end',sweep(1.4,lambda u:800*(1-u)**1.2+60)*(1-T/1.4)+bp(noise(n),80,300)*np.exp(-np.abs(T-1.05)*18)*.7)
n=int(1.1*sr);T=np.arange(n)/sr; save('brake',hp(noise(n),2200)*np.exp(-T*4.2)*(1-np.exp(-T*160))+bp(noise(n),600,1600)*np.exp(-T*9)*.5)
n=int(.5*sr);T=np.arange(n)/sr; save('gear',np.sin(2*np.pi*(74-22*T)*T)*np.exp(-T*20)+bp(noise(n),900,3200)*np.exp(-T*42)*.5+hp(noise(n),3000)*np.exp(-np.abs(T-.16)*30)*.18)
n=int(.62*sr);T=np.arange(n)/sr; save('wiper',bp(noise(n),180,900)*np.sin(np.pi*T/.62)**.6*.6+bp(noise(n),1500,3400)*np.sin(np.pi*T/.62)**2*.12+np.sin(2*np.pi*88*T)*np.exp(-np.abs(T-.56)*70)*.8)
n=int(.09*sr);T=np.arange(n)/sr; save('tick',np.sin(2*np.pi*1500*T)*np.exp(-T*150)+bp(noise(n),2500,6000)*np.exp(-T*260)*.8+np.sin(2*np.pi*320*T)*np.exp(-T*90)*.4,.5)
n=int(3.4*sr);T=np.arange(n)/sr; c=lp(noise(n),130)*7*np.exp(-T*7)+np.sin(2*np.pi*(52-10*T)*T)*np.exp(-T*6)*1.6+bp(noise(n),300,2600)*np.exp(-T*5)*1.7
for f in (173,288,417,655,930,1480,2210): c+=np.sin(2*np.pi*f*T+f)*np.exp(-T*rs.uniform(5,13))*.22
for _ in range(260): s=int(rs.gamma(2.,.32)*sr)%(n-4000); t=np.arange(3600)/sr; c[s:s+3600]+=rs.exponential(.14)*np.sin(2*np.pi*rs.uniform(2600,8200)*t)*np.exp(-t*rs.uniform(30,120))
for _ in range(14): s=int(rs.uniform(.25,2.6)*sr); t=np.arange(9000)/sr; k=min(9000,n-s); c[s:s+k]+=(bp(rs.standard_normal(9000),200,1700)*np.exp(-t*26)*rs.uniform(.2,.8)*np.exp(-s/sr*.6))[:k]
save('crash',np.tanh(c*.8),.95)
n=int(3*sr);T=np.arange(n)/sr; save('scrape',bp(noise(n),700,3800)*(1+.7*np.sign(np.sin(2*np.pi*23*T+3*np.sin(2*np.pi*2.3*T))))+.35*np.sin(2*np.pi*(820+90*np.sin(2*np.pi*3.1*T))*T),.8,True)
n=int(6.5*sr);T=np.arange(n)/sr; e=np.exp(-T*.62)*(.35+.65*np.abs(lp(noise(n),2.2))/.03).clip(0,1.6); save('thunder',lp(noise(n),110)*5*e+lp(noise(n),420)*np.exp(-T*2.4)*1.6+hp(noise(n),1200)*np.exp(-T*22)*.8,.95)
