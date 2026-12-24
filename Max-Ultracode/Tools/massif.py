"""An original skyline assembled in 3D from remapped elevation patches.
Source, including the registered orthoimage, © swisstopo. See credits in the game."""
import requests,hashlib,time,concurrent.futures,threading,sys,json
from pathlib import Path
from urllib.parse import urljoin,urlparse
import numpy as np
from PIL import Image
import cv2 as cv
base=Path('Resources/oberland');base.mkdir(exist_ok=True)
dest=Path('Source/Textures')
x0,y0,span=2636,1150,12
kinds=['swissalti3d','swissimage-dop10']
agent={'User-Agent':'KammwegStudy/1.0 (local game terrain development)'}
local=threading.local()
def get(url):
 if not getattr(local,'http',None):local.http=requests.Session()
 for count in range(4):
  try:
   if urlparse(url).hostname!='data.geo.admin.ch':raise ValueError(url)
   r=local.http.get(url,timeout=32,headers=agent)
   r.raise_for_status()
   return r
  except Exception:
   if count==3:raise
   time.sleep(2**count)
def fetch_index(kind):
 index=base/f'{kind}.json'
 if index.exists():return json.loads(index.read_bytes())
 book={}
 url=f'https://data.geo.admin.ch/api/stac/v0.9/collections/ch.swisstopo.{kind}/items?bbox=7.89,46.49,8.094,46.618&limit=100'
 while url:
  j=get(url).json()
  for f in j['features']:
   k,year,xy=f['id'].split('_')
   x,y=map(int,xy.split('-'))
   if x0<=x<x0+span and y0<=y<y0+span:
    for name,item in f['assets'].items():
     if name.endswith('.tif') and '_2_2056' in name and int(year)>book.get(xy,{}).get('year',0):
      book[xy]=dict(year=int(year),url=item['href'],sha256=item['checksum:multihash'][4:].lower())
  more=[l for l in j['links'] if l['rel']=='next']
  url=urljoin(url,more[0]['href']) if more else None
  print(kind,len(book),flush=True)
 if len(book)<span**2:raise ValueError(f'Tiles missing {len(book)}')
 index.write_text(json.dumps(book,indent=2))
 return book
def download(task):
 kind,xy,m=task
 file=base/f'{kind}_{xy}.tif'
 if file.exists():return
 data=get(m['url']).content
 if hashlib.sha256(data).hexdigest()!=m['sha256']:raise ValueError(m['url'])
 file.write_bytes(data)
 time.sleep(.095)
def main():
 meta={kind:fetch_index(kind) for kind in kinds}
 tasks=[(kind,xy,m) for kind in kinds for xy,m in meta[kind].items()]
 with concurrent.futures.ThreadPoolExecutor(3) as pool:
  for i,_ in enumerate(pool.map(download,tasks)):
   if i%24==23:print(i+1,'tiles',flush=True)
 # Build a registered 2 m grid. The game places several different outcrops from this data.
 res=span*500
 h=np.zeros((res,res),np.float32)
 rgb=np.zeros((res,res,3),np.uint8)
 for kind,xy,m in tasks:
  x,y=map(int,xy.split('-'))
  x=(x-x0)*500;y=(y0+span-1-y)*500
  path=base/f'{kind}_{xy}.tif'
  im=cv.imread(str(path),cv.IMREAD_UNCHANGED)
  if im is None:im=np.asarray(Image.open(path))
  if kind==kinds[0]:h[y:y+500,x:x+500]=im
  else:rgb[y:y+500,x:x+500]=im[:,:,:3]
 print('height',h.min(),h.max(),np.unravel_index(h.argmax(),h.shape))
 np.save(base/'alti.npy',h)
 cv.imwrite('Temp/oberland.jpg',cv.resize(rgb,(1200,1200),interpolation=cv.INTER_AREA))
 cv.imwrite(str(dest/'alpine.jpg'),rgb,[cv.IMWRITE_JPEG_QUALITY,94])
 from prepare import mipmap
 mipmap(dest/'alpine.jpg')
 # store 2-D vertex samples every 16 metres with one extra row along the boundary
 shape=751
 relief=cv.resize(h,(shape,shape),interpolation=cv.INTER_AREA)
 np.round(relief*8).astype('<u2').tofile(dest/'oberland.dat')
if __name__=='__main__':main()
