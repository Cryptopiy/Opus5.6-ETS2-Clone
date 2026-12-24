"""Бесшовные карты воды: спектр Филлипса -> высота -> уклоны. water_n.jpg: R dx, G dz, B высота."""
import os,numpy as np,cv2
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));N=1024;L=48.
rng=np.random.default_rng(5);k=np.fft.fftfreq(N,1/N)*2*np.pi/L;KX,KZ=np.meshgrid(k,k);K=np.hypot(KX,KZ);K[0,0]=1
wind=5.2;l=wind**2/9.81;c=(KX*.8+KZ*.6)/K
P=np.exp(-1/(K*l)**2)/K**4*(.18+.82*np.abs(c)**2.2)*np.exp(-(K*.018)**2);P[0,0]=0
H=np.real(np.fft.ifft2((rng.normal(size=(N,N))+1j*rng.normal(size=(N,N)))*np.sqrt(P)))
# сглаженная линейность волн: добавляем мелкую рябь без направления
Q=np.exp(-((np.log(K)-np.log(5.5))/.75)**2)/K**1.25;Q[0,0]=0;r=np.real(np.fft.ifft2((rng.normal(size=(N,N))+1j*rng.normal(size=(N,N)))*Q));H=H/H.std()+r/r.std()*.16
gx=(np.roll(H,-1,1)-np.roll(H,1,1));gz=(np.roll(H,-1,0)-np.roll(H,1,0));s=max(np.abs(gx).std(),np.abs(gz).std())*4.2
o=np.dstack([H/H.std()/7+.5,gz/s*.5+.5,gx/s*.5+.5]);cv2.imwrite(R+'/src/assets/claude/water_n.jpg',np.clip(o*255,0,255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,94,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,0x111111]);print('water',s)
