"""Evaluate the sun path against the actual in-game skyline along the high pass."""
import numpy as np
from pathlib import Path
src=Path(__file__).resolve().parents[1]
field=np.fromfile(src/'Source'/'Textures'/'limb.dat','<u2').reshape((3584,3584))*.1
path=np.loadtxt(src/'Temp'/'path.csv',delimiter=',',skiprows=1)
def horizon(st,ang,eye=2.64):
    x,y,z=path[st//10][1:4]
    angle=np.radians(ang)
    dist=np.arange(211,14400,7)
    i=np.int32(np.rint(((x+14336)-dist*np.sin(angle))/8))
    j=np.int32(np.rint(((z+16000)-dist*np.cos(angle))/8))
    h=field[np.clip(j,0,3583),np.clip(i,0,3583)]
    high=np.argmax((h-y-eye)/dist)
    slope=(h[high]-y-eye)/dist[high]
    return np.rad2deg(np.arctan(slope)),int(dist[high])
if __name__=="__main__":
    az=range(22,62,2)
    print(" km   ",*[f'{i:4}' for i in az])
    for s in [0,1060,1330,1500,1610,1660,1740,1860,1930,29500]:
        print(f'{s:5d} ',*[f'{horizon(s,a)[0]:4.1f}' for a in az])
