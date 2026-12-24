"""Check the game-only output recorded on one uninterrupted tunnel passage."""
from pathlib import Path
import numpy as np
import wave,re
folder=Path(__file__).resolve().parents[1]/"checks"
with wave.open(str(folder/"drive-mix.wav"),"rb") as f:
    assert f.getsampwidth()==2
    rate=f.getframerate()
    raw=np.frombuffer(f.readframes(f.getnframes()),dtype="<i2")
    x=raw.astype(float).reshape(-1,f.getnchannels()).mean(axis=1)/32768.
print("Sample rate",rate,"duration",round(len(x)/rate,3),"s","clipped",np.count_nonzero(np.abs(x)>.999))
log=(folder/"win-long.log").read_text(encoding="utf-8")
events=[float(y) for y in re.findall("seconds=([0-9.]+)",log)]
for name,a,b in [("cab before",.4,events[0]-.2),("cab in tunnel",events[3]+.25,events[4]-.25),("chase in tunnel",events[4]+.6,events[5]-.6),("cab in tunnel again",events[5]+.6,events[6]-.5),("cab outside",events[10]+.15,events[11]-.16)]:
    sample=x[int(a*rate):int(b*rate)]
    spec=abs(np.fft.rfft(sample*np.hanning(len(sample))))**2
    hz=np.fft.rfftfreq(len(sample),1./rate)
    level=10*np.log10(1e-14+np.mean(sample**2))
    ratio=10*np.log10(1e-14+spec[hz>3000].sum()/max(spec.sum(),1e-15))
    print(name,round(a,2),round(b,2),"RMS dBFS",round(level,2),"above 3 kHz dB rel.",round(ratio,2))
    assert level>-60

