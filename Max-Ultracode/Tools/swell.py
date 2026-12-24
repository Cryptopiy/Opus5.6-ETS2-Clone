"""Directional wind sea, baking two slopes and height into a periodic texture.
Its phases are seeded per Fourier bin. Geometry and normal maps move in world metres."""
import numpy as np
from pathlib import Path
from PIL import Image
from prepare import mipmap
N=1024
x=np.fft.fftfreq(N)[:,None]*N
z=np.fft.fftfreq(N)[None,:]*N
k=np.maximum(.001,np.hypot(x,z))
a=(x*.946+z*.324)/k
energy=np.exp(-1/(.093*k)**2)*(.18+.82*(a*a)**2)*np.exp(-(k/314)**2)/k**4.33
amplitude=np.sqrt(energy)
source=np.random.default_rng(721748)
G=np.fft.fft2(source.standard_normal((N,N)))*amplitude
value=[]
for wave in [G*1j*z,G*1j*x,G]:
 noise=np.fft.ifft2(wave).real
 value.append((noise/noise.std()*39+127).clip(0,255).astype('uint8'))
target=Path('Source/Textures/swell.png')
Image.fromarray(np.stack(value,axis=-1)).save(target)
mipmap(target,True)
