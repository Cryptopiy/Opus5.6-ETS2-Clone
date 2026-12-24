"""Плитка мелкого рельефа ткани и кожи: r полотно, g вязка, b саржа, a поры -> work/people_out/weave.png (свой расчёт)."""
import numpy as np
from PIL import Image
from pathlib import Path
from scipy.ndimage import gaussian_filter
R = Path(__file__).resolve().parents[1]; N = 512; y, x = np.mgrid[0:N, 0:N]/N; T = 2*np.pi; r = np.random.default_rng(4)
nz = lambda s: (lambda a: (a-a.min())/np.ptp(a))(gaussian_filter(r.random((N, N)), s, mode='wrap'))
a, b = np.sin(T*64*x), np.sin(T*64*y); chk = np.sign(np.sin(T*32*x)*np.sin(T*32*y))
plain = np.where(chk > 0, np.abs(np.sin(T*32*x))**.6*(.75+.25*np.abs(b)), np.abs(np.sin(T*32*y))**.6*(.75+.25*np.abs(a)))*.75+nz(1.2)*.25
u = (x*28) % 1-.5; v = (y*36+np.abs(u)*1.1) % 1; knit = np.clip(1-((np.abs(u)-.24)/.22)**2, 0, 1)*np.sin(np.pi*v)**.5*.8+nz(1.)*.2
tw = (.5+.5*np.sin(T*(72*x+72*y)))**.7*(.7+.3*np.sin(T*36*(x-y)*1)**2)*.8+nz(.9)*.2
por = np.clip(nz(1.6)*.6+nz(.8)*.25+nz(4)*.25, 0, 1)
q = np.dstack([plain, knit, tw, .12+.88*por]); Image.fromarray((np.clip(q, 0, 1)*255).astype(np.uint8)).save(R/'work/people_out/weave.png')
