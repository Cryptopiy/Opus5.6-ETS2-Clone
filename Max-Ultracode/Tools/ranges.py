"""Fetch public swisstopo survey data at 2 m. The 3-D game coordinates are fictional.
This script uses a small slate of finite collections and checks all digests from STAC."""
import massif as base
from pathlib import Path
import numpy as np
from PIL import Image
import cv2 as cv
import sys,json,time
from urllib.parse import urljoin
from concurrent.futures import ThreadPoolExecutor
from prepare import mipmap
cv.setNumThreads(2)
tiles={'alpstein':(2738,1228,12,9.343,47.249),
       'glarus':(2731,1190,12,9.245,46.902),
       'mischabel':(2626,1099,12,7.85235,46.09575),
       'chablais':(2556,1108,9,6.932,46.162)}
def sources(kind,x0,y0,n,latx,laty):
 dest=base.base/(kind+'.json')
 if dest.exists():return json.loads(dest.read_bytes())
 book={}
 xspan=(n*.5+1.)/74.;yspan=(n*.5+1.)/108.
 url=f'https://data.geo.admin.ch/api/stac/v0.9/collections/ch.swisstopo.{kind}/items?bbox={latx-xspan:.6f},{laty-yspan:.6f},{latx+xspan:.6f},{laty+yspan:.6f}&limit=100'
 cursor=set()
 while url and url not in cursor:
  cursor.add(url)
  j=base.get(url).json()
  for f in j['features']:
   k,year,xy=f['id'].split('_');x,y=map(int,xy.split('-'))
   if x0<=x<x0+n and y0<=y<y0+n:
    for name,item in f['assets'].items():
     if name.endswith('.tif') and '_2_2056' in name and int(year)>book.get(xy,{}).get('year',0):
      book[xy]=dict(year=int(year),url=item['href'],sha256=item['checksum:multihash'][4:].lower())
  more=[l for l in j['links'] if l['rel']=='next']
  url=urljoin(url,more[0]['href']) if more else None
  time.sleep(.15)
 print(kind,len(book),'of',n*n,flush=True)
 if len(book)<n*n:raise ValueError(f'Tiles missing {n*n-len(book)}')
 dest.write_text(json.dumps(book,indent=2))
 return book
def prepare(name):
 base.base=Path('Resources')/name
 base.base.mkdir(exist_ok=True)
 x0,y0,n,lon,lat=tiles[name]
 meta={kind:sources(kind,x0,y0,n,lon,lat)for kind in base.kinds}
 tasks=[(kind,xy,m) for kind in base.kinds for xy,m in meta[kind].items()]
 with ThreadPoolExecutor(3) as pool:
  for i,_ in enumerate(pool.map(base.download,tasks)):
   if i%24==23:print(name,i+1,'tiles',flush=True)
 res=n*500
 h=np.zeros((res,res),np.float32)
 rgb=np.zeros((res,res,3),np.uint8)
 for kind,xy,m in tasks:
  x,y=map(int,xy.split('-'))
  x=(x-x0)*500;y=(y0+n-1-y)*500
  path=base.base/f'{kind}_{xy}.tif'
  im=cv.imread(str(path),cv.IMREAD_UNCHANGED)
  if im is None:im=np.asarray(Image.open(path))
  if kind==base.kinds[0]:h[y:y+500,x:x+500]=im
  else:rgb[y:y+500,x:x+500]=im[:,:,:3]
 print('height',h.min(),h.max(),np.unravel_index(h.argmax(),h.shape),'gaps',np.mean(h<0))
 if np.mean(h<0)>.01:raise ValueError('incomplete coverage')
 np.save(base.base/'alti.npy',h)
 cv.imwrite('Temp/'+name+'.jpg',cv.resize(rgb,(1200,1200),interpolation=cv.INTER_AREA))
 p=base.dest/(name+'.jpg')
 cv.imwrite(str(p),rgb,[cv.IMWRITE_JPEG_QUALITY,94]);mipmap(p)
 relief=cv.resize(h,(751,751),interpolation=cv.INTER_AREA)
 np.round(np.maximum(0,relief)*8).astype('<u2').tofile(base.dest/(name+'.dat'))
if __name__=='__main__':
 for name in sys.argv[1:]:prepare(name)
