"""Загрузка сканов листьев ambientCG (CC0) в work/dl_flora: python -I tools/leaves_fetch.py"""
import io,sys,zipfile,urllib.request as u,concurrent.futures as cf
from pathlib import Path
root=Path(__file__).resolve().parents[1];D=root/'work/dl_flora';D.mkdir(parents=True,exist_ok=True)
def get(i):
    d=D/i
    if d.exists():return i,'есть'
    try:
        z=zipfile.ZipFile(io.BytesIO(u.urlopen(u.Request(f'https://ambientcg.com/get?file={i}.zip',headers={'User-Agent':'asset-fetch/1.0'}),timeout=300).read()))
        d.mkdir()
        for n in z.namelist():
            if n.lower().endswith(('.jpg','.png')) and '/' not in n and '..' not in n:(d/n).write_bytes(z.read(n))
        return i,[f.name for f in d.iterdir()]
    except Exception as e:return i,repr(e)
L=['LeafSet%03d_2K-PNG'%k for k in(1,2,4,9,10,11,12,14,16,19,24)]
with cf.ThreadPoolExecutor(4) as ex:
    for r in ex.map(get,L):print(*r,flush=True)
