"""Identify isolated invalid dark fragments in a blown white glow on a QA fly-by."""
import argparse, cv2, numpy as np
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument('groups',nargs='+')
opts=p.parse_args()
cv2.setNumThreads(1)
for seq in opts.groups:
    batch=sorted(Path('Temp').glob(seq+'*.png'))
    total=0
    for f in batch:
        a=cv2.imread(str(f))
        if a is None:
            continue
        white=np.min(a,axis=2)>226
        black=np.max(a,axis=2)<9
        halo=cv2.blur(white.astype('float32'),(21,21))
        suspect=np.argwhere(black & (halo>.727))
        if len(suspect):
            print(f.stem,len(suspect),suspect[0][::-1].tolist())
            total+=1
    print(seq,len(batch),'flagged',total)
